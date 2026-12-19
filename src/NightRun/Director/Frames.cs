using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NightRun.Rules;
using HarmonyLib;

namespace NightRunRatDirector {
    // Version 8301 carries identity only. Never equip previously recorded rooms.
    internal sealed partial class Frames {
        internal const int Claw=0, Tracker=1, Calibrator=2, Breaker=3;
        static readonly string[] Names={"裂爪","寻迹者","校准者","破障者"};
        internal static string Label(int kind)=>Names[kind];
        // 0..4 claws, 5..7 trackers, 8..10 calibrators, 11..13 breakers.
        internal static int Kind(int skin)=>skin<5?Claw:skin<8?Tracker:skin<11?Calibrator:Breaker;
        static int Skin(int kind,ulong seed,int room,int slot)=>kind==Claw?
            (slot+(int)(Roll(seed,room,0,12)%5))%5: 2+3*kind+(slot+(int)(Roll(seed,room,0,12+kind)%3))%3;
        static ulong Roll(ulong seed,int room,int slot,int channel){
            unchecked{
                ulong z=seed+0x9e3779b97f4a7c15UL*(ulong)(1+slot+room*4096+channel*65536);
                z=(z^(z>>30))*0xbf58476d1ce4e5b9UL;
                z=(z^(z>>27))*0x94d049bb133111ebUL;
                return z^(z>>31);
            }
        }
        static bool Reserved(int room,int slot)=>room==1&&slot==0; // F07 damaged patrol
        // Early deployment reserves one existing post before calibrator replacement.
        static bool ReserveBreaker(ulong seed,int room,HiveOptions rules)=>
            rules.Early && room<6 && Roll(seed,room,0,3)%100<(ulong)(room==1||room==4?50:20);
        // One quota per trip. Take the floor of each room's proportional share,
        // then assign the remaining places in descending order of the remainder.
        // The seed breaks equal remainders and picks posts, never the quota.
        sealed class Allocation {
            internal readonly int[] Eligible=new int[7],Assigned=new int[7];
            internal readonly bool[] Breakers=new bool[7];
            internal readonly int Total,Replaced;
            internal readonly HiveNews News;
            internal Allocation(ulong seed,int difficulty,HiveOptions rules,HiveNews news=null){
                News=news??HiveNews.None;
                for(int room=0;room<7;room++){
                    Breakers[room]=ReserveBreaker(seed,room,rules);
                    int posts=HivePatrol.Count(room,(RunDifficulty)difficulty)+(News.Code==5?News.Extra(room):0);
                    int free=Enumerable.Range(0,posts).Count(i=>!Reserved(room,i));
                    Eligible[room]=free-(Breakers[room]?1:0);
                    Total+=Eligible[room];
                }
                Replaced=(Total*rules.Percent+50)/100;
                if(Replaced==0)return;
                int left=Replaced;
                for(int room=0;room<7;room++){
                    Assigned[room]=Replaced*Eligible[room]/Total;
                    left-=Assigned[room];
                }
                if(left>0)foreach(int room in Enumerable.Range(0,7)
                    .OrderByDescending(i=>Replaced*Eligible[i]%Total)
                    .ThenBy(i=>Roll(seed,i,0,5)).Take(left))Assigned[room]++;
            }
        }
        internal static int[] Draw(ulong seed,int room,int difficulty,HiveOptions p,int forced)=>
            DrawRoom(seed,room,difficulty,forced<0?new Allocation(seed,difficulty,p):null,forced);
        static int[] DrawRoom(ulong seed,int room,int difficulty,Allocation allocation,int forced){
            int length=HivePatrol.Count(room,(RunDifficulty)difficulty);
            var news=allocation?.News??HiveNews.None;
            if(news.Code==5)length+=news.Extra(room);
            var slots=new int[length];
            var available=Enumerable.Range(0,length).Where(i=>!Reserved(room,i)).ToList();
            if(forced>=0){
                slots[available[0]]=forced;
            }else{
                if(allocation.Breakers[room]){
                    int slot=available[(int)(Roll(seed,room,0,4)%(ulong)available.Count)];
                    slots[slot]=Breaker;available.Remove(slot);
                }
                foreach(int i in available.OrderBy(x=>Roll(seed,room,x,2)).Take(allocation.Assigned[room]))
                    slots[i]=Calibrator;
            }
            if(news.Code==3){Array.Resize(ref slots,++length);slots[length-1]=Calibrator;}
            for(int i=0;i<length;i++)slots[i]=Skin(slots[i],seed,room,i);
            return slots;
        }
        sealed class Trip {
            internal readonly HiveOptions Rules;
            internal readonly Allocation Distribution;
            internal readonly int[][] Plans=new int[7][];
            internal Trip(Route route,HiveOptions rules){
                Rules=rules;
                Distribution=new Allocation(route.Seed,(int)route.Difficulty,rules,HiveNews.For(route));
            }
        }
        static readonly ConditionalWeakTable<Route,Trip> Trips=new ConditionalWeakTable<Route,Trip>();
        static readonly ConditionalWeakTable<RoomSetup,int[]> Plans=new ConditionalWeakTable<RoomSetup,int[]>();
        static readonly ConditionalWeakTable<RoomMemory,int[]> Saved=new ConditionalWeakTable<RoomMemory,int[]>();
        static readonly ConditionalWeakTable<Battle,Frames> Live=new ConditionalWeakTable<Battle,Frames>();
        // A compact, versioned extension of the native setup and room memory.
        // [version,room,seed low,seed high,count, skins..., (slot,id,x,y,dir,patrolIndex)...]
        // 8302 replays must retain the former unaware patrol and wave layout.
        const int Version=8303,Header=5,Stride=6;
        static int[] Plan(ulong seed,int room,int[] kinds){
            var a=new int[Header+kinds.Length];
            a[0]=Version;a[1]=room;a[2]=unchecked((int)seed);a[3]=unchecked((int)(seed>>32));a[4]=kinds.Length;
            kinds.CopyTo(a,Header);
            return a;
        }
        static bool Valid(int[] a){
            if(a==null||a.Length<Header||(a[0]!=Version&&a[0]!=8302&&a[0]!=8301)||a[1]<0||a[1]>=7||a[4]<1||a[4]>9||
                a.Length<Header+a[4]||(a.Length-Header-a[4])%Stride!=0||a.Length>Header+9*(1+Stride))return false;
            for(int i=0;i<a[4];i++)if(a[Header+i]<0||a[Header+i]>13)return false;
            return true;
        }
        internal static void Begin(Route r,HiveOptions p){
            if(r!=null&&r.SiteId==HiveSite.Id)Trips.GetValue(r,route=>new Trip(route,p));
        }
        internal static string ReplacementHint(Route r,int room){
            if(!Trips.TryGetValue(r,out var t)||room<0||room>=7)return "";
            var a=t.Distribution;
            return "\n校准者替换 "+t.Rules.Percent+"% · 本站 "+a.Assigned[room]+"/"+a.Eligible[room]+
                " · 七站 "+a.Replaced+"/"+a.Total+" 个可替换岗"+(t.Rules.Early?"（破障者优先）":"");
        }
        internal static void Prepare(Route r,RouteNode n,RoomSetup rs){
            if(n==null||n.Id<0||n.Id>=7||rs.SiteId!=HiveSite.Id)return;
            int[] a;
            if(rs.Memory!=null){
                // Missing metadata means a legacy room. Do not reroll on revisit.
                if(!Saved.TryGetValue(rs.Memory,out a))return;
            }else{
                if(!Trips.TryGetValue(r,out var t))return;
                a=t.Plans[n.Id];
                if(a==null){
                    var skins=DrawRoom(r.Seed,n.Id,(int)r.Difficulty,t.Distribution,-1);
                    int kind=HiveAlert.Kind(r,n);
                    if(kind>=0){
                        int index=skins.Length;
                        Array.Resize(ref skins,index+1);
                        skins[index]=Skin(kind,r.Seed,n.Id,index);
                    }
                    t.Plans[n.Id]=a=Plan(r.Seed,n.Id,skins);
                }
            }
            Plans.Remove(rs);Plans.Add(rs,a);
        }
        internal static void Trial(RoomSetup rs,int room,ulong seed,int forced){
            Plans.Add(rs,Plan(seed,room,Draw(seed,room,(int)rs.Difficulty,HiveOptions.At((int)rs.Difficulty),forced)));
        }
        internal static void Codec(RecVisitor visitor,RoomSetup rs){
            if(rs.SiteId==HiveSite.Id){HiveModifiers.Codec(visitor,rs);HiveNews.Codec(visitor,rs);}
            if(rs.SiteId!=HiveSite.Id)return;
            if(visitor.Reading){
                var a=visitor.IA("NRD083",null);
                Plans.Remove(rs);if(Valid(a))Plans.Add(rs,a);
            }else if(Plans.TryGetValue(rs,out var a))visitor.IA("NRD083",a);
        }
        internal static void Memory(RecVisitor visitor,RoomMemory mem){
            WaveCodec(visitor,mem);
            Salvage.Visit(visitor,mem);
            if(visitor.Reading){
                var a=visitor.IA("NRD083",null);
                Saved.Remove(mem);if(Valid(a))Saved.Add(mem,a);
            }else if(Saved.TryGetValue(mem,out var a))visitor.IA("NRD083",a);
        }
        readonly int[] plan;
        readonly Dictionary<int,int> skins=new Dictionary<int,int>(),posts=new Dictionary<int,int>();
        readonly ulong seed;
        int peak,attempts,trackers;
        Frames(int[] a){plan=a;seed=unchecked((uint)a[2]|((ulong)(uint)a[3]<<32));}
        internal static void Attach(Battle b,RoomSetup rs){
            if(Live.TryGetValue(b,out _)||rs==null||!Plans.TryGetValue(rs,out var a)||!HiveCommand.InDistrict(b))return;
            int room=a[1],count=a[4];
            // The saved skin list owns the original guard count on a revisit or replay.
            int extra=count-HivePatrol.Count(room,b.Difficulty);
            int news=HiveNews.For(b).Extra(room);
            if(extra<news||extra>news+1||!HivePatrol.Matches(HiveDistrict.Stops[room],rs.Map))return;
            var f=new Frames(a);
            var slots=HivePatrol.Posted(room,b.Difficulty,extra,b.Grid.H);
            if(slots.Length!=count)return;
            var targets=new Dictionary<Unit,Pos>();
            for(int i=0;i<count;i++){
                var s=slots[i];
                var u=b.UnitAt(s.Cells[s.Start]);
                if(!ClawLooks.Eligible(u))continue;
                f.skins[u.Id]=a[Header+i];f.posts[u.Id]=i;
                for(int j=Header+count;j<a.Length;j+=Stride){
                    if(a[j]!=i||a[j+1]!=u.Id)continue;
                    var pos=new Pos(a[j+2],a[j+3]);
                    if(pos.X<0||pos.Y<0||pos.X>=b.Grid.W||pos.Y>=b.Grid.H||!b.Grid.Walkable(pos)||b.AlarmBlocks(pos)||b.BodyAt(pos)!=null)break;
                    targets[u]=pos;
                    if(a[j+4]>=0&&a[j+4]<4)u.Facing=(Dir)a[j+4];
                    if(u.Patrol!=null && a[j+5]>=0&&a[j+5]<u.Patrol.Length)u.PatrolIndex=a[j+5];
                    break;
                }
            }
            // Apply moves together, including swapped positions. Never displace a player or NPC.
            bool changed;
            do{
                changed=false;
                foreach(var pair in targets.ToArray()){
                    var occupant=b.UnitAt(pair.Value);
                    if((occupant!=null&&!targets.ContainsKey(occupant))||targets.Count(x=>x.Value==pair.Value)>1){
                        targets.Remove(pair.Key);changed=true;
                    }
                }
            }while(changed);
            foreach(var pair in targets)pair.Key.Pos=pair.Value;
            Live.Add(b,f); f.RestoreWave(b,rs.Memory);
            if(a[0]>=8302) Machines.Attach(b,rs,f.posts,f.skins,f.seed,room);
            // TurnFromDoor precedes the first native StartRound on a revisit.
            if(room==6&&rs.Memory!=null)CoreDefense.Attach(b,rs.Memory);
        }
        internal static void Remember(Battle b,RoomMemory mem){
            if(mem==null||!Live.TryGetValue(b,out var f))return;
            var a=new List<int>(f.plan.Take(Header+f.plan[4]));
            foreach(var u in b.Units){
                if(!f.posts.TryGetValue(u.Id,out int post)||u.Down||u.Escaped||u.Hp<=0)continue;
                a.AddRange(new[]{post,u.Id,u.Pos.X,u.Pos.Y,(int)u.Facing,u.PatrolIndex});
            }
            Saved.Remove(mem);Saved.Add(mem,a.ToArray());f.SaveWave(b,mem);
        }
        internal static void Copy(Battle b,Battle copy){
            if(copy!=null)HiveModifiers.Copy(b,copy);
            if(copy==null||!Live.TryGetValue(b,out var f))return;
            var c=new Frames(f.plan){peak=f.peak,attempts=f.attempts,trackers=f.trackers,
                patrolClue=f.patrolClue,alarmClue=f.alarmClue};
            foreach(var p in f.skins)c.skins.Add(p.Key,p.Value);
            foreach(var p in f.posts)c.posts.Add(p.Key,p.Value);
            c.opened.UnionWith(f.opened);c.arrivals.AddRange(f.arrivals);
            Live.Add(copy,c); Machines.Clone(b,copy);
        }
        internal static int SkinOf(Battle b,int id)=>b!=null&&Live.TryGetValue(b,out var f)&&f.skins.TryGetValue(id,out int i)?i:-1;
        internal static int Model(Battle b,Unit u)=>u==null?Claw:Kind(SkinOf(b,u.Id));
        internal static string NameOf(Battle b,Unit u)=>Names[Model(b,u)];
        internal static void RemovedCover(Battle b,Pos p){
            if(Live.TryGetValue(b,out var f))f.opened.Add(b.Grid.Index(p));
        }
        readonly HashSet<int> opened=new HashSet<int>();
        internal static void Observe(Battle b){
            if(Live.TryGetValue(b,out var f))f.peak=Math.Max(f.peak,b.AlertLevel);
        }
        internal static bool Guard(int d,int round,int gate)=>
            d==0?round==3&&gate==0:d==1?(round==3&&gate==1)||(round==6&&gate==2):
            (round==2&&gate==0)||(round==4&&gate==3)||(round==7&&gate==1);
        internal static void Defense(Battle b,Unit u,int round,int gate){
            if(!Live.TryGetValue(b,out var f))return;
            int kind=Guard((int)b.Difficulty,round,gate)?Breaker:Claw;
            f.skins[u.Id]=Skin(kind,f.seed,6,round*6+gate); Machines.Join(b,u,kind);
            var m=Machines.Of(b,u);
            if(m!=null){m.Reinforcement=true;Tracking.Learn(m,NorthPlan.Center,Cue.Signal);}
        }
    }
    [HarmonyPatch(typeof(RecCodec),nameof(RecCodec.Setup))]
    internal static class FrameRecord {
        static bool Prepare() => !DirectorHost.UseLegacy;
static void Postfix(RecVisitor __0,RoomSetup __1)=>Frames.Codec(__0,__1);}
    [HarmonyPatch(typeof(RecCodec),nameof(RecCodec.Memory))]
    internal static class FrameMemory {
        static bool Prepare() => !DirectorHost.UseLegacy;
static void Postfix(RecVisitor __0,RoomMemory __1)=>Frames.Memory(__0,__1);}
    [HarmonyPatch(typeof(Battle),nameof(Battle.Remember))]
    internal static class FrameRemember {
        static bool Prepare() => !DirectorHost.UseLegacy;
static void Postfix(Battle __instance,RoomMemory __result)=>Frames.Remember(__instance,__result);}
}
