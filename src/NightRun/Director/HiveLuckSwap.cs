using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // 0.3.6 invokes LuckSwap on the original list only on the first search.
    // Keep NightRun's own status checks, seed, duplicate limits, accounting and log.
    [HarmonyPatch(typeof(SiteLoot),"LuckSwap")]
    internal static class HiveLuckSwap {
        static readonly ConditionalWeakTable<List<BoxItem>,SiteLootTable> Tables=new ConditionalWeakTable<List<BoxItem>,SiteLootTable>();
        static readonly SiteLootTable Materials=new SiteLootTable(HiveSite.Id,Array.Empty<object>(),Array.Empty<object>(),Array.Empty<object>(),Array.Empty<object>());
        static bool Prepare()=> !DirectorHost.UseLegacy && (typeof(SiteLoot).GetMethod("LuckSwap",new[]{
            typeof(List<BoxItem>),typeof(SiteLootTable),typeof(Rng),typeof(LootTrip),typeof(RulesConfig)
        })!=null);

        static object[] Pool(HiveLoot.Entry[] entries)=>entries
            .Where(e=>!e.BaseOnly && !e.Ids.Any(id=>HiveSupplies.Exclusive(id)||id.Contains(".chip.")))
            .SelectMany(e=>new object[]{e.Key,e.Weight}).ToArray();

        internal static void Bind(HiveLoot.Trip trip) {
            foreach(var b in trip.Rules.Boxes){
                if(!trip.Stock.TryGetValue(b.Node,out var boxes)||b.Slot>=boxes.Count)continue;
                var box=boxes[b.Slot];
                b.LuckTable??=new SiteLootTable(b.Uid,Pool(b.Groups[0]),Pool(b.Groups[1]),Array.Empty<object>(),Array.Empty<object>());
                Tables.Remove(box);
                Tables.Add(box,b.LuckTable);
            }
        }
        internal static void Supply(List<BoxItem> box)=>Tables.Add(box,Materials);
        static void Prefix(List<BoxItem> __0,ref SiteLootTable __1){
            if(__0!=null && Tables.TryGetValue(__0,out var table))__1=table;
        }
    }
}
