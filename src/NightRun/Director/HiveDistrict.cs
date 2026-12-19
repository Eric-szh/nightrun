using System;
using System.Linq;
using System.Runtime.CompilerServices;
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

    internal static class HiveNodeTitle {
        internal static void After(RouteNode n,ref string result)
        {
            if(n?.Kind==RoomKind.Rest && HiveDistrict.RestStops.TryGetValue(n,out _)) {
                result=HiveDistrict.RestLabel;
                return;
            }
            var s=HiveDistrict.Find(n);
            if(s!=null) result=s.Label;
        }
    }
    internal static class HiveNodeTip {
        internal static void After(Route route,RouteNode sourceN,ref string result)
        {
            if(route?.SiteId!=HiveSite.Id) return;
            if(sourceN?.Kind==RoomKind.Rest) {
                result=HiveDistrict.RestLabel+"\n"+(sourceN.Done ? "本趟已休整，可再次经过。" : "本趟首次到达可恢复生命、补满饱食和水分并领取补给。")
                    +(string.IsNullOrEmpty(result) ? "" : "\n"+result);
                return;
            }
            var s=HiveDistrict.Find(sourceN);
            if(s!=null) result=s.Tip+"\n"+HivePatrol.Summary(sourceN.Id,route.Difficulty)
                +HiveAlert.Hint(route,sourceN)+HiveNews.For(route).Hint(sourceN.Id)+Frames.ReplacementHint(route,sourceN.Id)+(string.IsNullOrEmpty(result) ? "" : "\n"+result);
        }
    }
    internal static class HiveRouteAlarm {
        internal static bool Allow(Route route) {
            if(route?.SiteId!=HiveSite.Id) return true;
            foreach(var node in route.Nodes)
                if(node.Kind==RoomKind.Rest) HiveDistrict.RestStops.GetValue(node,_=>new object());
            Station.Assign(route);
            return false;
        }
    }
}
