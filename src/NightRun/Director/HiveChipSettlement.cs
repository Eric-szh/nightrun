using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;
using Newtonsoft.Json;

namespace NightRunRatDirector {
    internal static class HiveChipSettlement {
        const string Ledger="hive.loot.settlement.v1", Session="NightRun.RunSession";
        internal sealed class Receipt {
            public string Trip {get;set;}
            public string Id {get;set;}
            public string Serial {get;set;}
            public bool Delivered;
        }
        // The three objectives are counted as the player searches. Waiting for
        // ObjectiveDone or Left would miss the first/second box in the vault.
        internal static bool Eligible(HiveLoot.Trip trip,bool ready,bool live,bool down,bool abandoned,bool dev)=>
            trip!=null&&trip.Formal&&!trip.Legacy&&ready&&live&&!down&&!abandoned&&!dev;
        internal static string[] Rewards(HiveLoot.Trip trip)=>trip.Rules.Config["fixedRewards"]
            .Where(item=>(trip.LiveAdopted?1:0)>=(int)item["liveAdoptedRoundsAtLeast"]).Select(item=>(string)item["id"]).ToArray();
        // Bits represent the difficulty award and the additional GPT award.
        // A taken item stays issued even when the box becomes completely empty.
        internal static bool Keep(HiveLoot.Trip trip,BoxItem item,ref int seen){
            if(trip==null||trip.ChipMask==0||item.Tier!=3||item.Units!=1||item.Filler||item.ChallengeKind!=0)return false;
            int i=Array.IndexOf(Rewards(trip),item.Id);
            if(i<0||(trip.ChipMask&(1<<i))==0||(seen&(1<<i))!=0)return false;
            seen|=1<<i;
            return true;
        }
        internal static void Open(HiveLoot.Trip trip,Route route,RouteNode node,Battle b,bool abandoned,bool dev){
            var core=CoreDefense.For(b);
            if(core==null||node.Id!=6||b.Containers.Count<=1||b.Containers[1].Pos!=new Pos(11,14)||
                !b.Containers[1].Marked||!route.Nodes.Contains(node)||!HiveLoot.Trips.TryGetValue(route,out var bound)||bound!=trip||
                !Eligible(trip,core.Ready&&core.Gate(b).Open,!Practice.Is(b)&&HiveStrip.Playback==0,
                    b.IsOver||b.Player.Down,abandoned,dev))return;
            var rewards=Rewards(trip);
            for(int i=0;i<rewards.Length;i++){
                if((trip.ChipMask&(1<<i))!=0)continue;
                node.Boxes[1].Add(new BoxItem{Id=rewards[i],Tier=3,Units=1});
                trip.ChipMask|=1<<i;
            }
        }
        internal static void Applied(Battle b,CardSchedule draw,CardSchedule moves){
            if(draw==null||draw.IsFixture||draw.Origin==LedgerOrigin.Playback||HiveStrip.Playback!=0||Practice.Is(b))return;
            var r=ModReflect.GetStatic<Route>(Session,"_route");
            var node=ModReflect.GetStatic<RouteNode>(Session,"_node");
            if(r==null||node==null||!ReferenceEquals(b,ModReflect.GetStatic<Battle>(Session,"_battle"))||
               !HiveLoot.Trips.TryGetValue(r,out var trip)||!trip.Formal||
               !r.Nodes.Contains(node)||!AiParticipation.Applied(b,draw,moves))return;
            if(trip.Rules.Level!=2||trip.LiveAdopted||trip.Legacy)return;
            trip.LiveAdopted=true;
            // An order may first take effect after the player emptied L15.
            if(node.Id==6&&trip.ChipMask==1&&CoreDefense.For(b)?.Ready==true){
                b.SetEmptied(1,false);
                Director.Notify("母机中枢 · 再次打开南库 L15 中箱可领取 GPT 芯片");
            }
        }
        static List<Receipt> Read()=>JsonConvert.DeserializeObject<List<Receipt>>(AiParticipation.Read(Ledger,"[]"))??new List<Receipt>();
        internal static int PriorClear(){
            int stage=0;
            foreach(var r in Read()){
                if(r==null||string.IsNullOrEmpty(r.Trip)||string.IsNullOrEmpty(r.Serial))continue;
                for(int d=0;d<3;d++)
                    if(r.Trip.StartsWith(d+".",StringComparison.Ordinal)&&r.Id==(string)HiveLoot.Tables[d].Config["fixedRewards"][0]["id"])
                        stage=Math.Max(stage,d+1);
            }
            return stage;
        }
        static void Write(List<Receipt> q)=>ModHelper.SetModData(AiParticipation.ModId,Ledger,JsonConvert.SerializeObject(q));
        // Receipt compatibility only. No new trip writes a shop payout.
        static bool delivering;
        internal static void DeliverLegacy(){
            if(delivering)return;
            delivering=true;
            try {
                var shop=EmporiumEntry.Instance;
                if(shop?.backInvinvElement==null)return;
                var receipts=Read();
                foreach(var x in receipts.Where(o=>o!=null&&!o.Delivered&&o.Id!=null&&HiveLearningChips.All.ContainsKey(o.Id)&&!string.IsNullOrEmpty(o.Serial))){
                    var existing=shop.GetAllItems().FirstOrDefault(i=>i?.identifier==x.Id&&i.GetTagReadonly(HiveLearningChips.Serial)?.GetString()==x.Serial);
                    if(existing==null){
                        var item=ModHelper.SpawnItem(x.Id);
                        if(item==null){Director.Warn("未能生成已登记芯片");continue;}
                        try{
                            ModHelper.SetItemOwnerShip(item,true);
                            item.ModifyTag(HiveLearningChips.Serial,t=>t.SetString(x.Serial),false);
                            ModHelper.MoveItemToBackCounter(item);
                            if(item.parentInventory==null){
                                Director.Notify("后柜空间不足，芯片保留至下次开店或回店");continue;
                            }
                        }finally {if(item.parentInventory==null)item.Destroy();}
                    }
                    x.Delivered=true;Write(receipts);
                    Director.Notify("旧版母机遗产已交付 · "+HiveLearningChips.All[x.Id].Name);
                }
            }catch(Exception e){Director.Warn("芯片交付待重试 "+e.GetType().Name);}
            finally{delivering=false;}
        }
    }
    [HarmonyPatch("NightRun.RunSession","PlanBoxes")]
    internal static class HiveFormalRun {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Route ____route,bool ____devRoute,LootTrip ____lootTrip){
            if(____route?.SiteId!=HiveSite.Id||____devRoute||HiveStrip.Playback!=0||
                !HiveLoot.Trips.TryGetValue(____route,out var trip))return;
            if(ModReflect.GetStatic<bool>("NightRun.DevInspect","Running")||ModReflect.GetStatic<bool>("NightRun.DevAutoTest","Active"))return;
            if(____lootTrip!=null)____lootTrip.Jackpots=trip.Jackpots;
            if(trip.Formal)return;
            trip.Formal=true;
            Director.Notify("改造体据点 · "+HiveChallenge.Name(____route.Difficulty)+" · "+"基础"+trip.Rates.Summary+HiveRoad.AlertNote(____route)+" · "+trip.Score.Total+" 点 · 补给 "+trip.Added+" 件");
        }
    }
    [HarmonyPatch("NightRun.RunSession","OnRoomEnded")]
    internal static class HiveObjective {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Route ____route,RouteNode ____node,Battle ____battle,bool ____devRoute,bool ____abandonedRun){
            if(____devRoute||____abandonedRun||____route?.SiteId!=HiveSite.Id||____node?.Id!=6||____battle==null||
                !HiveLoot.Trips.TryGetValue(____route,out var trip))return;
            if(CoreDefense.For(____battle)?.Elapsed>=0)HiveRoad.State(____route).Core=true;
            if(____battle.Outcome==Outcome.Left&&____battle.ObjectiveDone&&CoreDefense.For(____battle)?.Ready==true&&
                !Practice.Is(____battle)&&HiveStrip.Playback==0){
                trip.Defended=true;
                HiveProgress.Cleared(trip,____battle.Cfg);
            }
        }
    }
}
