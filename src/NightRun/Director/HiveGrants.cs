using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Only touch a newly generated reward. Never scan or remove carried inventory.
    internal static class HiveGrants {
        static readonly HashSet<string> Cache=new HashSet<string>(HiveLoot.Data["gates"]["normalCacheAllowed"].Select(o=>o.ToString()));
        internal static bool Blocked(int d,string id,bool cache=false){
            if(string.IsNullOrEmpty(id)||id.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal))return true;
            return (cache&&d==0&&!Cache.Contains(id))||HiveLoot.Tables[d].Banned.Contains(id)||
                HiveSupplies.Exclusive(id)||(d==0&&id=="skincare_cream");
        }
        internal static bool Start(){
            try {
                var table=HiveLoot.Tables[(int)HivePatrol.level];
                foreach(int k in HiveLoot.Order)
                    HiveLoot.CheckMap(k,HiveDistrict.Stops[k].Group.Layouts[0].Map,table);
                if(HiveLearningChips.All.Count!=4)throw new InvalidOperationException("自学习芯片未注册");
                return true;
            }catch(Exception e){
                Director.Warn("据点战利品校验失败 "+e);
                Director.Notify("据点物资配置与地图不符，已取消出发。");return false;
            }
        }
    }
    [HarmonyPatch("NightRun.RunSession","OpenBox")]
    internal static class HiveBoxScope {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [ThreadStatic] internal static HiveLoot.Table Current;
        static void Prefix(Route ____route,RouteNode ____node,Battle ____battle,bool ____abandonedRun,bool ____devRoute,int __0,out HiveLoot.Table __state){
            __state=Current;Current=null;
            if(____route?.SiteId!=HiveSite.Id||____node?.Boxes==null||__0<0||__0>=____node.Boxes.Count)return;
            var tbl=HiveLoot.Tables[(int)____route.Difficulty];
            var chest=tbl.Boxes.FirstOrDefault(b=>b.Node==____node.Id&&b.Slot==__0);
            if(chest==null)return;
            Current=tbl;
            bool planned=HiveLoot.Nodes.TryGetValue(____node,out var trip);
            if(planned)HiveSupplies.Open(trip,____route.Entry,chest,____node.Boxes[__0]);
            bool center=planned&&chest.Uid=="heart-L15";
            int seen=0;
            ____node.Boxes[__0].RemoveAll(e=>{
                if(e.Foreign)return false;
                if(center&&e.Id!=null&&e.Id.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal))
                    return !HiveChipSettlement.Keep(trip,e,ref seen);
                if(planned&&HiveSupplies.Permitted(tbl.Level,chest.Uid,e.Id))return false;
                if(tbl.Level==0&&chest.Uid=="heart-O15"&&e.Id=="skincare_cream"&&e.Tier==3)return false;
                return HiveGrants.Blocked(tbl.Level,e.Id);
            });
            if(center)HiveChipSettlement.Open(trip,____route,____node,____battle,____abandonedRun,____devRoute);
        }
        static void Finalizer(HiveLoot.Table __state)=>Current=__state;
    }
    [HarmonyPatch(typeof(PreBuiltItemHelper),"TryAdd")]
    internal static class HiveCrateContents {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(ref GameItem __1){
            var table=HiveBoxScope.Current;
            if(table==null||__1==null||__1.parentInventory!=null||!HiveGrants.Blocked(table.Level,__1.identifier))return;
            var replacement=ModHelper.SpawnItem("bottled_water_premium");
            if(replacement==null)return;
            __1.Destroy();__1=replacement;
        }
    }
    [HarmonyPatch("NightRun.GameBridge","SpawnById")]
    internal static class HiveCrateValidation {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(string __0,ref GameItem __result){
            var table=HiveBoxScope.Current;
            if(table==null||__0==null||!__0.StartsWith("loot_crate_",StringComparison.Ordinal))return;
            try{
                if(__result!=null&&__result.FindAllChildItems().All(i=>i!=null&&!HiveGrants.Blocked(table.Level,i.identifier)))return;
            }catch(Exception e){Director.Warn("据点封箱核验 "+e.GetType().Name);}
            var fallback=ModHelper.SpawnItem("bottled_water_premium");
            if(fallback!=null)ModHelper.SetItemOwnerShip(fallback,true);
            if(__result!=null&&__result.parentInventory==null)__result.Destroy();
            __result=fallback;
        }
    }
    [HarmonyPatch(typeof(RuinedMachineHelper),"PopulateCache")]
    internal static class HiveCacheScope {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [ThreadStatic] internal static int Active;
        static void Prefix(GameGridInventory __0,out int __state){
            __state=Active;Active=0;
            var live=HiveStrip.Live;
            if(live?.Room!=null&&HiveStrip.Playback==0&&live.Strip.Grid?.Section(__0)=="第三层")
                Active=1+(int)live.Room.Difficulty;
        }
        static void Finalizer(int __state)=>Active=__state;
    }
    [HarmonyPatch(typeof(RuinedMachineHelper),"RollCacheLoot")]
    internal static class HiveCacheLoot {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(List<GameItem> __result){
            int d=HiveCacheScope.Active-1;
            if(d<0||__result==null)return;
            for(int i=__result.Count-1;i>=0;i--){
                var item=__result[i];
                if(item==null||item.parentInventory!=null||!HiveGrants.Blocked(d,item.identifier,true))continue;
                var replacement=ModHelper.SpawnItem("common_electronic");
                item.Destroy();
                if(replacement==null)__result.RemoveAt(i);else __result[i]=replacement;
            }
        }
    }
}