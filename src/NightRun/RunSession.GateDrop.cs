using System;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {
        private static void OnKeyCardSwiped(int card)
        {
            if (card != KeyCards.GateCard) GameBridge.ConsumeKeyCard(card);
            if (_route == null || _node == null || IsCorridorBattle(_battle)) return;
            if (KeyCards.DeptOfTheme(_node.Theme) <= 0) return;
            int j = _route.DropGate(_node.Id);
            ProbeLog.Try("追兵来了", () => ChaseOnSwipe(_route, _node.Id));
            if (j < 0)
            {
                ProbeLog.Line("[闸门] 刷开了隔间（#" + _node.Id + "），不落闸：" + (_route.GateRun ? "已经落了两道或只剩一个开着" : "这个地点没有闸门"));
                return;
            }
            string name = Loc.T("nightrun.gate." + j);
            ProbeLog.Line("[闸门] 刷开了隔间（#" + _node.Id + "，第 " + _route.CardsSwiped + " 张），出口 " + j + "（" + name + "）落闸");
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.gate.log_dropped", name));
            if (j == _route.CaptainGate)
            {
                ProbeLog.Line("[安保室] 队长那道闸落下，#" + _route.SecurityRoom + " 的安保柜里放进门禁卡");
                if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.security.log_armed"));
                SyncSecurityCabinet();
                SecurityToast();
            }
        }

        private static Route _swipeToastRoute;
        private static readonly System.Collections.Generic.HashSet<int> _swipeToasted = new System.Collections.Generic.HashSet<int>();


        private static void SwipeRoomEntered(RouteNode n)
        {
            if (_route == null || !_route.GateRun || _route.CardsSwiped > 0 || n == null || KeyCards.DeptOfTheme(n.Theme) <= 0) return;
            if (!ReferenceEquals(_swipeToastRoute, _route)) { _swipeToastRoute = _route; _swipeToasted.Clear(); }
            if (!_swipeToasted.Add(n.Id)) return;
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
