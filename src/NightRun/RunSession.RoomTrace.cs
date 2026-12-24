using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {

        static partial void RoomBegin(string part, RouteNode room, string what);

        static partial void RoomMark(string part, string step, int n = -1);

        static partial void RoomFacts(Battle b);

        static partial void RoomBig(string act, int room, int count, bool roll);

#if !NR_RELEASE
        private static bool _rtOn;
        private static int _rtLines, _rtSeq0;


        internal static void DevRoomTraceStart(string suite)
        {
            _rtOn = true;
            _rtLines = 0;
            _rtSeq0 = _corridorSeq;
            RtLine("组|" + suite);
        }


        internal static void DevRoomTraceTrip(string id) { _rtSeq0 = _corridorSeq; RtLine("趟|" + id); }


        internal static void DevRoomTraceEnd()
        {
            if (!_rtOn) return;
            ProbeLog.Line("[房间步骤] 完|" + _rtLines);
            _rtOn = false;
        }

        private static void RtLine(string s)
        {
            if (!_rtOn) return;
            _rtLines++;
            ProbeLog.Line("[房间步骤] " + s);
        }

        private static string RtId(int id) { return id > CorridorIdBase ? id.ToString() : "过" + (CorridorIdBase - id - _rtSeq0 + 1); }
        private static string RtRoom(RouteNode n) { return n == null ? "没有" : RtId(n.Id); }
        private static string RtRng() { return (_rng != null ? _rng.State.ToString("x16") : "-") + "|" + (_route != null ? RouteNet.AmbushRng(_route).State.ToString("x16") : "-"); }

        static partial void RoomBegin(string part, RouteNode room, string what)
        {
            if (_rtOn) RtLine("段|" + part + "|" + RtRoom(room) + (what == "" ? "" : "|" + what) + "|" + RtRng());
        }

        static partial void RoomMark(string part, string step, int n)
        {
            if (_rtOn) RtLine("步|" + part + "|" + step + "|" + RtRoom(OldNode) + "|" + (_battle != null ? "有对局" : "没对局") + (n >= 0 ? "|" + n + " 件" : "") + "|" + RtRng());
            if (_rtOn && step == "追兵结账" && _route != null && GateTrip.SquadsOf(_route).Count > 0) RtLine("追兵|" + DevChasers());
        }

        static partial void RoomBig(string act, int room, int count, bool roll)
        {
            if (_rtOn) RtLine("大件|" + act + "|" + RtId(room) + "|" + count + " 件" + (act == "取" ? roll ? "|掷" : "|不掷" : ""));
        }

        static partial void RoomFacts(Battle b)
        {
            if (!_rtOn) return;
            RouteNode node = OldNode;
            bool corridor = _rooms.Old != null && _rooms.Old.Corridor;
            RtLine("实|" + (!corridor ? "普通" : _move.Amb != null && _move.Amb.Gate >= 0 ? "闸门" : "过道") + "|" + RtRoom(node)
                + "|节点" + (node != null && node.Done ? "做完" : "没做完") + "|任务" + (b.ObjectiveDone ? "做完" : "没做完") + (b.WasDone ? "|本来就做完" : "")
                + (node != null && node.Memory != null ? "|进过" : "|头一次") + (b.ShedBag ? "|脱壳" : "") + "|" + b.Outcome + (b.LeftAtExit ? "|在出口格" : "")
                + (_move.Amb != null ? "|" + RtId(_move.Amb.A) + "到" + RtId(_move.Amb.B) + "|闸" + _move.Amb.Gate : ""));
            foreach (Unit u in b.Units)
                if (!u.IsAlly) RtLine("人|" + u.Id + "|" + u.Body + (u.Surrendered ? "|投降" : "") + (u.LeavesGun ? "|留枪" : "") + (u.LeavesGun2 ? "|留第二把枪" : "")
                    + (u.Escaped ? "|跑掉了" : "") + (u.Stolen >= 0 ? "|身上有偷的" : "") + (u.Grabbed != null ? "|身上有夺的" : "")

                    + (u.Down ? "|倒下" : "") + (u.Panicked ? "|恐慌" : ""));
            RtTaken("收尾前");
        }


        private static void RtTaken(string when)
        {
            var rows = new List<string>();
            foreach (KeyValuePair<long, GameItem> p in TakenItems.Book.Keyed())
            {

                long room = p.Key >= 0 ? p.Key / 100000L : -((-p.Key + 99999L) / 100000L);
                rows.Add(RtId((int)room) + "," + (p.Key - room * 100000L) + "," + (p.Value != null ? p.Value.identifier : "空") + (p.Value != null && TakenItems.Book.IsLoot(p.Value) ? ",货" : ""));
            }
            rows.Sort(string.CompareOrdinal);
            RtLine("夺走|" + when + "|" + (rows.Count == 0 ? "没有" : string.Join("；", rows.ToArray())));
        }


        internal static void DevRoomTraceRest(string where)
        {
            if (!_rtOn) return;
            var done = new List<string>();
            var gates = new List<string>();
            if (_route != null)
            {
                foreach (RouteNode n in _route.Nodes) if (n.Done) done.Add(n.Id.ToString());
                if (_route.Exits != null) foreach (RouteExit e in _route.Exits) gates.Add(e.Passed ? "过" : "没过");
            }
            RtLine("房|" + where + "|" + (Active ? "夜行中" : "结束了") + "|现在 " + RtRoom(OldNode) + "|地面 " + RtId(RoomGround.Owner) + "|站在 " + (_route != null ? RtId(RouteNet.Here(_route)) : "-")
                + "|追兵 " + (_route != null && GateTrip.SquadsOf(_route) != null && GateTrip.SquadsOf(_route).Count > 0 ? DevChasers() : "没有")
                + "|缴获 " + (CaptureWindow.IsOpen ? "开着 " + DevCaptureCount + " 件" : "没开") + "|做完 " + string.Join(",", done.ToArray()) + "|闸 " + string.Join(",", gates.ToArray())
                + "|提示 " + (_note ?? "空").Replace("\n", "／") + "|" + RtRng());
            RtTaken(where);
        }
#endif
    }
}
