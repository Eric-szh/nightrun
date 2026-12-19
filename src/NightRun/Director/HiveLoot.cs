using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;
using Newtonsoft.Json.Linq;

namespace NightRunRatDirector {
    // Frozen R16 data. The statistics in reference are never inputs to a roll.
    internal static class HiveLoot {
        internal static readonly JObject Data = Read();
        static JObject Read() {
            using(var stream=typeof(HiveLoot).Assembly.GetManifestResourceStream("HiveLootPlan.json"))
            using(var reader=new StreamReader(stream)){
                var data=JObject.Parse(reader.ReadToEnd());
                if((int)data["schema"]!=9 || (string)data["document"]!="0.8.4.16 · R16")throw new InvalidDataException("HiveLootPlan");
                data.Remove("reference");
                return data;
            }
        }
        internal static readonly string[] Grades={"Common","Good","Hot","Jackpot"};
        internal static readonly int[] Order=Data["policy"]["nodeOrder"].Values<int>().ToArray();
        internal sealed class Entry {
            internal string Key;
            internal string[] Ids;
            internal int Weight,Price;
            internal bool Exempt,BaseOnly;
        }
        internal sealed class Chest {
            internal int Node,Slot,Draws,Floor,CardCount,ModuleChance;
            internal string Uid,At;
            internal int[] Percent;
            internal KeyValuePair<string,int>[] Cards;
            internal Entry[][] Groups;
            internal SiteLootTable LuckTable;
            internal HiveSupplies.Choice[] Local;
            internal bool Gate=>Cards!=null;
        }
        internal sealed class Table {
            internal readonly int Level,Cap;
            internal readonly Chest[] Boxes;
            internal readonly HashSet<string> Banned;
            internal readonly JToken Config;
            internal Table(int d){
                Level=d;
                Config=Data["difficultyPlans"][new[]{"Normal","Expert","Master"}[d]];
                Cap=(int)Config["jackpotCap"]-(d==2?1:0);
                Banned=new HashSet<string>(Config["deniedPoolKeys"].Values<string>());
                Banned.UnionWith(Data["gates"]["allLevelsExcluded"].Values<string>());
                if(d==0)Banned.UnionWith(Data["gates"]["normalAdditionalDeny"].Values<string>());
                Banned.Add("system_uncapped_neural_core");
                var list=new List<Chest>();
                foreach(var node in Order)
                    foreach(var b in Config["boxes"].Where(x=>(int)x["node"]==node))list.Add(Parse(b,false));
                foreach(var b in Config["gateBoxes"])list.Add(Parse(b,true));
                Boxes=list.ToArray();
                if(Data["regional"].Any(r=>!Boxes.Any(b=>b.Uid==(string)r["uid"]&&!b.Gate))||HiveSupplies.Entrances.Where((uid,i)=>!Boxes.Any(b=>b.Uid==uid&&b.Node==i&&!b.Gate)).Any())throw new InvalidDataException("据点物资坐标");
                if(Cap!=(d==0?1:2)||list.Count!=22||list.Count(b=>b.Gate)!=6||
                    list.Select(x=>x.Uid).Distinct().Count()!=22||list.Count(b=>b.Floor==3)!=(d==2?1:0))
                    throw new InvalidDataException("据点箱表不完整");
            }
            Chest Parse(JToken box,bool gate){
                var spec=gate?box["supply"]:box;
                var pool=gate?spec["eligible"]:Config["pools"][(string)spec["pool"]];
                var b=new Chest{Node=(int)box["node"],Slot=(int)box["index"],At=(string)box["at"],Uid=(string)box["uid"],
                    Draws=(int)spec["draws"],Floor=(int)spec["firstDrawMinimum"],Percent=spec["percent"].Values<int>().ToArray(),
                    Groups=new Entry[4][]};
                b.Local=HiveSupplies.LocalChoices(b,Level,Banned);
                if(gate){
                    b.Cards=((JObject)box["cardWeights"]).Properties().Select(x=>new KeyValuePair<string,int>(x.Name,(int)x.Value)).ToArray();
                    b.CardCount=(int)box["cardDraws"];b.ModuleChance=(int)box["bonusModule"]["baseChanceBp"];
                    if(b.CardCount!=Level+2||b.Cards.Sum(x=>x.Value)!=100||b.Floor!=1)throw new InvalidDataException(b.Uid);
                }
                if(b.Percent.Length!=4||b.Percent.Sum()!=100||b.Draws<1||b.Percent.Any(x=>x<0))throw new InvalidDataException(b.Uid);
                for(int t=0;t<4;t++){
                    var arr=new List<Entry>();
                    foreach(var raw in pool[Grades[t]]??new JArray()){
                        string key=(string)raw["id"];
                        var info=Data["catalog"][key];
                        var e=new Entry{Key=key,Weight=(int)raw["weight"],Price=(int)info["baseValue"],Exempt=(bool)info["repeatExempt"],
                            Ids=info["resolveTo"]?.Values<string>().ToArray()??new[]{key}};
                        if(e.Weight<=0||Banned.Contains(key)||e.Ids.Length==0||e.Ids.Any(Banned.Contains)||
                           info["fixedBoxOnly"]!=null || (Level==0&&key=="skincare_cream"&&b.Uid!="heart-O15"))
                            throw new InvalidDataException(b.Uid+" "+key);
                        // Service cards remain in the original stock, never in a challenge roll.
                        e.BaseOnly=e.Ids.Any(id=>id.EndsWith("_keycard",StringComparison.Ordinal)||
                            id==CoreDefense.Module||Config["specialRolls"].Any(x=>(string)x["id"]==id));
                        arr.Add(e);
                    }
                    b.Groups[t]=arr.ToArray();
                    if(b.Percent[t]>0&&arr.Count==0)throw new InvalidDataException(b.Uid+" "+t);
                }
                return b;
            }
        }
        internal static readonly Table[] Tables={new Table(0),new Table(1),new Table(2)};
        internal static readonly ConditionalWeakTable<RouteNode,object> Legacy=new ConditionalWeakTable<RouteNode,object>();
        internal static readonly ConditionalWeakTable<Route,Trip> Trips=new ConditionalWeakTable<Route,Trip>();
        internal static readonly ConditionalWeakTable<RouteNode,Trip> Nodes=new ConditionalWeakTable<RouteNode,Trip>();
        internal sealed class Trip {
            internal readonly Table Rules;
            internal readonly HiveRates Rates;
            internal readonly ulong Seed;
            internal bool LiveAdopted;
            internal bool Formal,Defended,ProgressRecorded,Legacy,Supplemented;
            internal string BonusSlots;
            internal int KitState=1;
            internal HiveScore Score;
            internal int Added,Missed;
            internal HiveBudget.Result Budget;
            readonly Dictionary<Chest,Dictionary<string,int>> perChest=new Dictionary<Chest,Dictionary<string,int>>();
            internal int ChipMask;
            internal int Jackpots,Downgrades;
            internal readonly Dictionary<int,List<List<BoxItem>>> Stock=new Dictionary<int,List<List<BoxItem>>>();
            readonly Dictionary<string,int> seen=new Dictionary<string,int>();
            internal Trip(int d,HiveRates rates,ulong seed){Rules=Tables[d];Rates=rates;Seed=seed;}
            internal string Key=>Rules.Level+"."+Seed.ToString("X16");
            internal void Generate(int alert,LootTrip loot,RulesConfig cfg){
                var roll=new Rng(Seed);
                var cards=new Rng(Seed^0xA53AB13F09DA17C1UL);
                var resolve=new Rng(Seed^0x7DC36C908FA106B5UL);
                var randomUsed=0;
                foreach(int n in Order)Stock[n]=Rules.Boxes.Where(x=>x.Node==n).Select(_=>new List<BoxItem>()).ToList();
                foreach(var b in Rules.Boxes){
                    var result=Stock[b.Node][b.Slot];
                    var rng=b.Gate?new Rng(Seed^(0xC4BC942600EA9D3BUL+(ulong)b.Node)):roll;
                    int value=Rates.V;
                    if(b.Gate){
                        for(int k=0;k<b.CardCount;k++){
                            int pick=cards.Next(100);
                            foreach(var card in b.Cards)if((pick-=card.Value)<0){
                                result.Add(new BoxItem{Id=card.Key,Units=1,Tier=1});break;
                            }
                        }
                        if(cards.Next(10000)<b.ModuleChance*value/100)result.Add(new BoxItem{Id=CoreDefense.Module,Units=1,Tier=2});
                    }
                    int count=LootCountMult.Apply(b.Draws,Rates.C,rng);
                    var local=perChest[b]=new Dictionary<string,int>();
                    for(int j=0;j<count;j++){
                        int floor=j==0?b.Floor:0;
                        int t=Tier(b.Percent,value,randomUsed<Rules.Cap,floor,rng.Next(10000),alert,loot,cfg);
                        Entry e;
                        while((e=Pick(b,t,rng,local,alert,cfg))==null){
                            if(floor>0||t==0)throw new InvalidDataException("无合法物资 "+b.Uid);
                            t--;Downgrades++;
                        }
                        if(t==3){Jackpots++;if(floor!=3)randomUsed++;}
                        local.TryGetValue(e.Key,out int n);local[e.Key]=n+1;
                        seen.TryGetValue(e.Key,out n);seen[e.Key]=n+1;
                        result.Add(new BoxItem{Id=e.Ids.Length==1?e.Key:e.Ids[resolve.Next(e.Ids.Length)],Tier=t});
                    }
                    HiveSupplies.Regional(this,b,result);
                    if(b.Uid=="heart-L15"){
                        int i=0;
                        foreach(var special in Rules.Config["specialRolls"]){
                            var specialRng=new Rng(Seed^(0x66AC91A0F30DE8B9UL*(ulong)(++i)));
                            if(specialRng.Next(10000)<(int)special["chanceBp"]*value/100)
                                result.Add(new BoxItem{Id=(string)special["id"],Tier=3,Units=1});
                        }
                    }
                }
            }
            // BoxLoot.Plan is common to scouting and departure. Finish all 22 base
            // rolls before spending any remaining jackpot quota on challenge items.
            internal void Supplement(int alert,LootTrip loot,RulesConfig cfg,Func<string,int> cells=null,int capacity=0){
                if(Supplemented||Legacy)return;
                Supplemented=true;
                if(Score.Paid==0)return;
                int reserved=Rules.Level==2?1:0;
                // Compute the percentage once. Keep the established box order and per-box streams.
                int pct=Score.Hundredths(Rates.C,cfg);
                bool odd=Score.Paid>=cfg.ChallengeOddityFromPoints;
                foreach(var b in Rules.Boxes.OrderBy(x=>x.Node==6)){
                    var rng=new Rng(Seed^0xC4A11E6E9E3779B9UL^((ulong)b.Node<<32)^(ulong)(b.Slot+1));
                    int count=pct/100+(pct%100>0&&rng.Percent(pct%100)?1:0);
                    var list=Stock[b.Node][b.Slot];
                    int used=cells==null?0:list.Where(x=>!x.Filler).Sum(x=>cells(x.Id));
                    var local=perChest[b];
                    for(int j=0;j<count;j++){
                        int tier=Tier(b.Percent,Rates.V,Jackpots-reserved<Rules.Cap,0,rng.Next(10000),alert,loot,cfg);
                        Entry item=null;
                        for(;tier>=0;tier--){
                            item=Pick(b,tier,rng,local,alert,cfg,odd,true);
                            if(item!=null)break;
                        }
                        if(item==null){Missed++;continue;}
                        string id=item.Ids.Length==1?item.Key:item.Ids[rng.Next(item.Ids.Length)];
                        int need=cells==null?0:cells(id);
                        if(cells!=null&&used+need>capacity){Missed++;continue;}
                        used+=need;
                        local.TryGetValue(item.Key,out int n);local[item.Key]=n+1;
                        seen.TryGetValue(item.Key,out n);seen[item.Key]=n+1;
                        list.Add(new BoxItem{Id=id,Tier=tier,ChallengeKind=2});
                        if(tier==3)Jackpots++;
                        Added++;
                    }
                }
            }
            Entry Pick(Chest b,int tier,Rng rng,Dictionary<string,int> local,int alert,RulesConfig cfg,bool odd=true,bool supplement=false){
                var entries=b.Groups[tier];
                double Weight(Entry e){
                    if(supplement&&e.BaseOnly)return 0;
                    if(local.TryGetValue(e.Key,out var c)&&c>=2)return 0;
                    if(!odd&&(Challenge.IsOddity(e.Key)||e.Ids.Any(Challenge.IsOddity)))return 0;
                    if(e.Exempt||(Rules.Level==0&&tier==3&&b.Uid=="heart-O15")||!seen.TryGetValue(e.Key,out c))return e.Weight;
                    return e.Weight*Math.Pow(0.5,c);
                }
                Entry Draw(double total,int max){
                    double r=total*rng.Next(1<<26)/(1<<26);
                    foreach(var e in entries)if(e.Price<=max && (r-=Weight(e))<0)return e;
                    throw new InvalidDataException(b.Uid);
                }
                double sum=0;foreach(var e in entries)sum+=Weight(e);
                if(sum<=0)return null;
                return Draw(sum,int.MaxValue);
            }
        }
        internal static int Tier(int[] pct,int value,bool free,int floor,int roll,int alert,LootTrip loot,RulesConfig cfg){
            if(floor==3)return 3;
            int g=pct[1]*value,h=pct[2]*value,j=free?pct[3]*value:0;
            if(cfg!=null){
                double m=Luck.LootMulPct(loot?.PlayerLuck??0,cfg)/100.0;
                h=(int)Math.Round(h*m*(loot?.LuckPct??100)/100.0);j=(int)Math.Round(j*m);
            }
            int n=g+h+j;
            if(n>10000){h=(int)(10000L*h/n);j=(int)(10000L*j/n);g=10000-h-j;}
            return Math.Max(floor,roll<j?3:roll<j+h?2:roll<j+h+g?1:0);
        }
        static void Validate(Route r,Table tbl){
            foreach(var key in Order){
                var node=r.Nodes.Single(x=>x.Id==key);
                CheckMap(key,node.Layout.Map,tbl);
            }
        }
        internal static void CheckMap(int key,string[] map,Table tbl){
                var cells=new List<string>();
                for(int y=0;y<map.Length;y++)for(int x=0;x<map[y].Length;x++)
                    if(map[y][x]=='C'||map[y][x]=='M')cells.Add(((char)('A'+x)).ToString()+(y+1).ToString("00"));
                var expected=tbl.Boxes.Where(b=>b.Node==key).OrderBy(b=>b.Slot).Select(b=>b.At);
                if(!cells.SequenceEqual(expected))throw new InvalidDataException("据点箱位不符 "+key);
        }
        internal static void Bind(Route route,Trip plan){
            Trips.Add(route,plan);
            HiveLuckSwap.Bind(plan);
            foreach(var n in route.Nodes)if(plan.Stock.TryGetValue(n.Id,out var stock)){
                Nodes.Remove(n);Nodes.Add(n,plan);n.Boxes=stock;
            }
        }
        internal static bool Prepare(Route r,int alert,LootTrip loot,RulesConfig cfg,ulong seed){
            if(r?.SiteId!=HiveSite.Id)return false;
            // Stations 0..6 own all boxes. Rest uses the native supply window.
            int rooms=HiveDistrict.Stops.Length;
            if(r.Nodes.Count<rooms || r.Nodes.Take(rooms).Any(n=>HiveDistrict.Find(n)==null) ||
               r.Nodes.Skip(rooms).Any(n=>n.Kind!=RoomKind.Rest || n.Layout!=null))return false;
            if(Trips.TryGetValue(r,out _))return true;
            var trip=new Trip((int)r.Difficulty,HiveRates.ForRoute(r),seed);
            if(cfg!=null)trip.Score=HiveScore.Of(r,trip.Rates,cfg);
            Validate(r,trip.Rules);
            trip.Generate(alert,loot,cfg);
            if(cfg!=null)trip.Supplement(alert,loot,cfg);
            trip.Budget=HiveBudget.Apply(trip,HiveAlert.Cut(alert,cfg),cfg);
            Bind(r,trip);
            if(cfg!=null)BoxLoot.AssignConditions(r,new Rng(seed^0xE5D1990300B7DF19UL),cfg);
            if(cfg!=null&&trip.Score.Paid>0)BoxLoot.AssignPurity(r,new Rng(seed^0x375A9D1C4E6B2F83UL),cfg);
            if(trip.Missed>0)Director.Warn("据点挑战未放入 "+trip.Missed+" 件");
            if(loot!=null)loot.Jackpots=trip.Jackpots;
            if(trip.Downgrades>0)Director.Warn("据点本趟同箱候选耗尽，降档 "+trip.Downgrades+" 次");
            return true;
        }
    }
    [HarmonyPatch(typeof(BoxLoot),nameof(BoxLoot.Plan))]
    internal static class HivePlan {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Route __0,string __1,int __2,LootTrip __3,RulesConfig __4,Rng __5){
            if(HiveRoad.Plan(__0,__1,__2,__4,__5))return false;
            if(__0?.SiteId!=HiveSite.Id)return true;
            try{return !HiveLoot.Prepare(__0,__2,__3,__4,__5.State);}
            catch(Exception ex){Director.Warn("拒绝生成据点物资 "+ex.Message);throw;}
        }
    }
    [HarmonyPatch(typeof(Challenge),nameof(Challenge.ApplyBoxes))]
    internal static class HiveExtra {
        static bool Prepare() => !DirectorHost.UseLegacy;

        // Native per-room tables cannot represent station/gate pools. The shared
        // planner above already used ExtraPct; never append a second batch here.
        static bool Prefix(Route __0,ref int __result){
            if(__0?.SiteId!=HiveSite.Id)return true;
            __result=0;
            return false;
        }
    }
    [HarmonyPatch(typeof(Luck),nameof(Luck.EmptyBoxes))]
    internal static class HiveLuck {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Route __0,Rng __2,RulesConfig __3,int __1,ref int __result){
            if(__0==null||!HiveLoot.Trips.TryGetValue(__0,out var plan))return true;
            int pct=Luck.BadEmptyPct(__1,__3);
            __result=0;
            foreach(var box in plan.Rules.Boxes)if(box.Floor==0&&!box.Gate&&__2.Percent(pct)){
                plan.Stock[box.Node][box.Slot].Clear();__result++;
            }
            return false;
        }
    }
}
