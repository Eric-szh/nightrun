using System;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector {
    internal static class HiveAlert {
        static readonly int[] Ring={1,2,4},Belt={4,5,1};
        internal static int[] Order(string map)=>map=="district09b"?Belt:Ring;
        static readonly int[] Guards={Frames.Claw,Frames.Tracker,Frames.Breaker};
        internal static int Kind(Route route,RouteNode n){
            if(route?.SiteId!=HiveSite.Id||n==null||n.Extra<=0)return -1;
            int i=Array.IndexOf(Order(route.MapId),n.Id);
            return i<0?-1:Guards[i];
        }
        internal static int Extra(Route r,RouteNode n)=>Kind(r,n)<0?0:1;
        internal static string Hint(Route r,RouteNode n){
            int kind=Kind(r,n);
            return kind<0?"":"\n戒备增援 · "+Frames.Label(kind)+" ×1（首次部署）";
        }
        internal static string CacheKey(Route r){
            int level=r.Nodes.Sum(n=>Extra(r,n));
            return level==0?"":"0850/"+r.MapId+"/"+level+"/";
        }
        internal static int Cut(int level,RulesConfig cfg)=>Math.Min(100,Math.Max(0,level*(cfg?.AlertLootCutPercent??0)));
    }
}
