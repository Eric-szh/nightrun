using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // GiveExitGoods looks up the *adjacent room's* goods, not the exit's
    // category. The district's legacy "thieves_den" key has no native table.
    // Use a classified native pool only during the payout, never during rolls
    // for room chests, scout snapshots, abandoned runs or entry exits.
    [HarmonyPatch("NightRun.RunSession","GiveExitGoods")]
    internal static class HiveExitGoods {
        static bool Prepare(){
            var session=typeof(Sites).Assembly.GetType("NightRun.RunSession");
            return session!=null && AccessTools.DeclaredMethod(session,"GiveExitGoods",Type.EmptyTypes)!=null
                && AccessTools.DeclaredField(session,"Cfg")?.FieldType==typeof(RulesConfig)
                && AccessTools.DeclaredField(session,"_route")?.FieldType==typeof(Route)
                && AccessTools.DeclaredField(session,"_exitRoute")?.FieldType==typeof(Route)
                && AccessTools.DeclaredField(session,"_exitUsed")?.FieldType==typeof(int);
        }
        static void Prefix(Route ____route,Route ____exitRoute,int ____exitUsed,RulesConfig ___Cfg,out (RouteNode node,string goods) __state){
            __state=default;
            var r=____route;
            if(r?.SiteId!=HiveSite.Id || r!=____exitRoute || ____exitUsed<0 || ____exitUsed>=r.Exits.Count)return;
            var x=r.Exits[____exitUsed];
            if(x.FromEntry || x.Room<0 || x.Room>=r.Nodes.Count)return;
            string table=x.Goods==SiteLoot.ClassMaterial?Sites.RatId:
                         x.Goods==SiteLoot.ClassMedical?Sites.ScavId:null;
            if(table==null)return;
            NewsRow.EnsureLoot(___Cfg);
            var node=r.Nodes[x.Room];
            __state=(node,node.Goods);
            node.Goods=table;
        }
        static void Finalizer((RouteNode node,string goods) __state){
            if(__state.node!=null)__state.node.Goods=__state.goods;
        }
    }
}
