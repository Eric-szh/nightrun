using System;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {
        private static void OnKeyCardSwiped(int card)
        {
            if (card != KeyCards.GateCard) GameBridge.ConsumeKeyCard(card);
            RoomVisit v = _rooms.Now;
            if (_route == null || v == null || v.Corridor) return;
            RouteNode node = v.Node;
            if (KeyCards.DeptOfTheme(node.Theme) <= 0) return;
            int j = GateTrip.Drop(_route, node.Id);
            ProbeLog.Try("追兵来了", () => ChaseOnSwipe(_route, node.Id));
            if (j < 0)
            {
                ProbeLog.Line("[闸门] 刷开了隔间（#" + node.Id + "），不落闸：" + (GateTrip.On(_route) ? "已经落了两道或只剩一个开着" : "这个地点没有闸门"));
                return;
            }
            string name = Loc.T("nightrun.gate." + j);
            ProbeLog.Line("[闸门] 刷开了隔间（#" + node.Id + "，第 " + GateTrip.SwipedOf(_route) + " 张），出口 " + j + "（" + name + "）落闸");
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.gate.log_dropped", name));
            if (j == GateTrip.CaptainOf(_route))
            {
                ProbeLog.Line("[安保室] 队长那道闸落下，#" + GateTrip.SecurityRoomOf(_route) + " 的安保柜里放进门禁卡");
                if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.security.log_armed"));
                SyncSecurityCabinet();
                SecurityToast();
            }
        }


        private static void SwipeRoomEntered(RouteNode n)
        {
            if (_route == null || !GateTrip.On(_route) || GateTrip.SwipedOf(_route) > 0 || n == null || KeyCards.DeptOfTheme(n.Theme) <= 0) return;
            if (!GateTrip.Of(_route).SwipeToasted.Add(n.Id)) return;
            Notify(Loc.T("nightrun.gate.swipe_warn"), true);
        }


        internal static string DevClosedGates()
        {
            if (_route == null) return "";
            var list = new System.Collections.Generic.List<string>();
            foreach (RouteExit x in _route.Exits) if (x.Closed) list.Add(x.Index + (x.Passed ? "过" : ""));
            return string.Join(",", list.ToArray());
        }
    }
}
