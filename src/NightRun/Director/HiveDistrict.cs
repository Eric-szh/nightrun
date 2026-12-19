using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static partial class HiveDistrict
    {
        // KindName receives only a node. Keep the native null layout for rest and
        // identify it by instance so other sites' rest stops keep their own title.
        internal const string RestLabel="休整·废弃维护站";
        internal static readonly ConditionalWeakTable<RouteNode,object> RestStops=new ConditionalWeakTable<RouteNode,object>();

        internal static Stop Find(RouteNode node)
        {
            if(node?.Layout==null || node.Id<0 || node.Id>=Stops.Length) return null;
            var stop=Stops[node.Id];
            return ReferenceEquals(node.Layout,stop.Group.Layouts[0]) ? stop : null;
        }

        internal static void Prepare(RouteNode node,RoomSetup setup,int extra=0)
        {
            var stop=Find(node);
            if(stop==null) return;
            setup.SiteId=HiveSite.Id;
            // Heart remains a three-container objective, not an instant boss flag.
            setup.Boss=false;
            setup.Objective=node.Kind==RoomKind.Fetch ? RoomObjective.Fetch : node.Kind==RoomKind.Clear ? RoomObjective.Clear : RoomObjective.Sneak;
            setup.Dark=node.Kind==RoomKind.Sneak;
            setup.Private=node.Layout.Private;
            setup.Reinforcements=setup.TonightExtra=setup.Returners=0;
            setup.TonightToGun=setup.TonightToPipe=setup.TonightFewer=0;
            // Alarms.Setup has already applied the route's native follow-up alert.
            if(node.Id>=Station.All.Length || node.Alarm==null) {
                setup.Alarm=null; setup.SiteAlerted=false; setup.AlarmExtra=0;
            }
            setup.Wary=false;
            setup.Placement=null; setup.BudgetGuns=null;
            HivePatrol.Deploy(node.Id,setup,extra);
        }
    }

    [HarmonyPatch("NightRun.RunSession","KindName",MethodType.Normal)]
    internal static class HiveNodeTitle {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(RouteNode __0,ref string __result)
        {
            if(__0?.Kind==RoomKind.Rest && HiveDistrict.RestStops.TryGetValue(__0,out _)) {
                __result=HiveDistrict.RestLabel;
                return;
            }
            var s=HiveDistrict.Find(__0);
            if(s!=null) __result=s.Label;
        }
    }
    [HarmonyPatch("NightRun.RunSession","CardTip",MethodType.Normal)]
    internal static class HiveNodeTip {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Route __0,RouteNode __1,ref string __result)
        {
            if(__0?.SiteId!=HiveSite.Id) return;
            if(__1?.Kind==RoomKind.Rest) {
                __result=HiveDistrict.RestLabel+"\n"+(__1.Done ? "本趟已休整，可再次经过。" : "本趟首次到达可恢复生命、补满饱食和水分并领取补给。")
                    +(string.IsNullOrEmpty(__result) ? "" : "\n"+__result);
                return;
            }
            var s=HiveDistrict.Find(__1);
            if(s!=null) __result=s.Tip+"\n"+HivePatrol.Summary(__1.Id,__0.Difficulty)
                +HiveAlert.Hint(__0,__1)+HiveNews.For(__0).Hint(__1.Id)+Frames.ReplacementHint(__0,__1.Id)+(string.IsNullOrEmpty(__result) ? "" : "\n"+__result);
        }
    }
    [HarmonyPatch(typeof(Alarms),nameof(Alarms.Assign))]
    internal static class HiveRouteAlarm {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Route __0) {
            if(__0?.SiteId!=HiveSite.Id) return true;
            foreach(var node in __0.Nodes)
                if(node.Kind==RoomKind.Rest) HiveDistrict.RestStops.GetValue(node,_=>new object());
            Station.Assign(__0);
            return false;
        }
    }
}

