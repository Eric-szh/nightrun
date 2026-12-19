using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using NightRun.Rules;

namespace NightRunRatDirector {
    // 0.3.6 invokes LuckSwap on the original list only on the first search.
    // Keep NightRun's own status checks, seed, duplicate limits, accounting and log.
    internal static class HiveLuckSwap {
        static readonly ConditionalWeakTable<List<BoxItem>,SiteLootTable> Tables=new ConditionalWeakTable<List<BoxItem>,SiteLootTable>();
        static readonly SiteLootTable Materials=new SiteLootTable(HiveSite.Id,Array.Empty<object>(),Array.Empty<object>(),Array.Empty<object>(),Array.Empty<object>());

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
        internal static void Before(List<BoxItem> box,ref SiteLootTable t){
            if(box!=null && Tables.TryGetValue(box,out var table))t=table;
        }
    }
}
