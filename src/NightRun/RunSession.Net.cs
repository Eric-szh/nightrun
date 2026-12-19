using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {

        private static int _exitUsed = -1;
        private static Route _exitRoute;


        private static int ExitUsed { get { return _exitRoute == _route && _route != null ? _exitUsed : -1; } }


        internal static string NetName(int r)
        {
            if (r >= 0) return "#" + r;
            if (RouteNet.IsEntry(r)) return "入口 " + RouteNet.EntryIndex(r);
            if (RouteNet.IsExit(r)) return "撤离点 " + RouteNet.ExitIndex(r);
            return r == -1 ? "入口" : "站 " + r;
        }

        private static string NetPathText(List<int> path)
        {
            if (path == null) return "走不通";
            var parts = new List<string>();
            foreach (int r in path) parts.Add(NetName(r));
            return string.Join(" → ", parts.ToArray());
        }






        private static string NetToll(NetMove mv, int to, List<int> options)
        {
            string outcome = NetToll(mv, mv, to, options, TakeMoveRoll(mv, to), null);
            if (NRD.DirectorHost.Native) NRD.HiveRoad.Paid.After(_route, mv);
            return outcome;
        }





        private static string NetToll(NetMove planned, NetMove paid, int to, List<int> options, AmbushRoll roll, Dictionary<string, object> ambush)
        {
            if (planned == null || planned.Path == null || paid == null) return "";
            int fed = 0, water = 0;
            if (_state != null && _state.Needs != null && (paid.Food > 0 || paid.Water > 0)) _state.Needs.Toll(paid.Food, paid.Water, out fed, out water);
            ProbeLog.Line("[路线] 走 " + NetPathText(planned.Path) + (ambush != null ? "（截在 " + NetPathText(paid.Path) + " 最后一段）" : "") + "：熟路 " + paid.Known.Count + " 段，路费饱食 " + paid.Food + "、水分 " + paid.Water
                + (_state != null && _state.Needs != null ? "，实扣 " + fed + "、" + water + "（剩 " + _state.Needs.Fed + "、" + _state.Needs.Water + "）" : "，这个地点不启用饱食水分，不扣")
                + (planned.IntoNew && ambush == null ? "；最后一段进新房间，进房那笔照旧" : ""));
            foreach (int i in planned.Known)
            {
                AmbushScore s = RouteNet.Score(_route, planned.Path[i], planned.Path[i + 1], Cfg);
                int k = roll != null ? roll.Segs.IndexOf(i) : -1;
                ProbeLog.Line("[截击] " + NetName(s.A) + "—" + NetName(s.B) + "：分数 " + s.S.ToString("0.###") + "（底子 " + s.Base.ToString("0.###") + "，交火 " + s.Fight.ToString("0.###")
                    + "，枪响 " + s.Shots.ToString("0.###") + "，警报 " + s.Alarm.ToString("0.###") + "，警觉 " + s.Alert.ToString("0.###") + "），几率 " + (s.P * 100).ToString("0.#") + "%，" + s.Band
                    + (roll == null ? "（没掷）" : k < 0 ? "（前面截住了，不掷）" : "，掷出 " + roll.Rolls[k] + "（小于 " + s.Bp + " 算中）" + (roll.Stop == i ? "：截住" : "：没截住")));
            }
            DataRecMove(planned, paid, to, options, fed, water, roll, ambush);
            return fed > 0 || water > 0 ? Loc.T("nightrun.run.toll_note", paid.Known.Count, fed, water) : "";
        }





        internal static void ExitFromMapNow(int j) { ProbeLog.Try("撤离点撤离", () => ExitFromMap(j)); }

        private static void ExitFromMap(int j)
        {
            if (!Active || _route == null || _battle != null || !_route.Net) return;
            List<int> opts = RouteNet.Options(_route, Cfg);
            NetMove mv = RouteNet.ExitMove(_route, j, Cfg);
            if (mv.Path == null) { ProbeLog.Line("[路线] 撤离点 " + j + " 现在走不到（前面那间没做完或路不通），不撤"); return; }
            if (AmbushBeforeMove(RouteNet.ExitRef(j))) return;
            NetToll(mv, RouteNet.ExitRef(j), opts);
            RouteExit x = _route.Exits[j];
            if (RouteNet.HereRoom(_route) != x.Room) _route.Enter(_route.Nodes[x.Room]);
            _exitUsed = j;
            _exitRoute = _route;
            ProbeLog.Line("[路线] 从撤离点 " + j + "（" + (x.FromEntry ? "没抽到的入口 " + x.Entry : SiteLoot.ClassName(x.Goods)) + "，前面那间 #" + x.Room + "）撤离");
            FinishRun(false);
        }





        private static bool AnyTimeExtractSetting { get { return ModSettings.AnyTimeExtract; } }


        private static Extraction.Leave LeaveState(out int exitHere)
        {
            exitHere = _route.Net ? RouteNet.ExitHere(_route) : -1;
            int points = Challenge.Total(_route.Challenge, _route.SiteId, Cfg);
            return Extraction.State(_route.Current >= 0, _roomsDone, AmbushBusy || _battle != null, exitHere >= 0, _route.Difficulty, points, AnyTimeExtractSetting, Cfg, _route.CardsSwiped > 0);
        }








        private static RouteLine LeaveLine()
        {
            if (_route.Current < 0)
                return new RouteLine
                {
                    Buttons = new List<RouteBtn> { new RouteBtn { Label = Loc.T("nightrun.run.leave_abandon"), OnClick = () => ConfirmLeave(Loc.T("nightrun.run.abandon_confirm_empty"), Loc.T("nightrun.run.abandon_confirm_ok"), () => FinishRun(false)) } },
                    Text = Loc.T("nightrun.run.leave_abandon_line"), Color = Ui.Dim,
                };
            var abandon = new RouteBtn { Label = Loc.T("nightrun.run.leave_abandon"), Tip = Loc.T("nightrun.run.leave_abandon_tip"), Usable = !AmbushBusy,
                OnClick = () => ConfirmLeave(Loc.T("nightrun.run.abandon_confirm"), Loc.T("nightrun.run.abandon_confirm_ok"), AbandonRun) };
            int j;
            Extraction.Leave s = LeaveState(out j);
            if (s == Extraction.Leave.AtExit)
                return new RouteLine
                {
                    Buttons = new List<RouteBtn> { abandon, new RouteBtn { Label = Loc.T("nightrun.run.leave_extract"), Primary = true, OnClick = () => ConfirmExtract(() => ExitFromMap(j)) } },
                    Text = AtExitLine(j), Color = Ui.Good,
                };
            if (s == Extraction.Leave.AnyTime)
                return new RouteLine
                {
                    Buttons = new List<RouteBtn> { abandon, new RouteBtn { Label = Loc.T("nightrun.run.leave_extract"), Primary = true, OnClick = () => ConfirmExtract(ExtractAnyTime) } },
                    Text = Loc.T("nightrun.run.leave_anytime_line"), Color = Ui.Dim,
                };

            bool anyTimeRegime = Extraction.AnyTime(_route.Difficulty, Challenge.Total(_route.Challenge, _route.SiteId, Cfg), AnyTimeExtractSetting, Cfg) && !(_route.CardsSwiped > 0 && !AnyTimeExtractSetting);
            string why = _route.CardsSwiped > 0 && !AnyTimeExtractSetting && s == Extraction.Leave.Dark ? Loc.T("nightrun.gate.go_open_exit_line")
                : s == Extraction.Leave.DarkPoints ? Loc.T("nightrun.run.go_exit_points_line", Cfg.ChallengeExtractFromPoints)
                : anyTimeRegime && _roomsDone < 1 ? Loc.T("nightrun.run.anytime_after_room_line")
                : Loc.T("nightrun.run.go_exit_line");
            return new RouteLine
            {
                Buttons = new List<RouteBtn> { abandon, new RouteBtn { Label = Loc.T("nightrun.run.leave_extract"), Usable = false, Tip = why, OnClick = () => { } } },
                Text = why, Color = Ui.Dim,
            };
        }






        internal static string DevLastConfirm = "";

        internal static void ConfirmLeave(string body, string ok, Action go)
        {
            DevLastConfirm = body;
            GenericConfirmationUIManager g = null;
            ProbeLog.Try("拿原版确认框", () => g = GenericConfirmationUIManager.Instance);
            if (g == null) { ProbeLog.Line("[路线] 原版确认框拿不到，不确认直接走"); go(); return; }
            ProbeLog.Line("[路线] 弹确认框：" + body.Replace("\n", " "));
            g.OpenPanel(body, ok, Loc.T("nightrun.run.confirm_cancel"), () => ProbeLog.Try("确认后离开", go), () => ProbeLog.Line("[路线] 确认框点了取消，留在路线图"));
        }


        internal static void ConfirmExtract(Action go) { ConfirmLeave(Loc.T("nightrun.run.extract_confirm"), Loc.T("nightrun.run.leave_extract"), go); }


        internal static void ConfirmExit(Route route, int j, Action go)
        {
            if (route != null && j >= 0 && j < route.Exits.Count && route.Exits[j].Blocked)
                ConfirmLeave(Loc.T("nightrun.gate.enter_confirm", Loc.T("nightrun.gate." + j)), Loc.T("nightrun.gate.enter_confirm_ok"), go);
            else ConfirmExtract(go);
        }


        private static string AtExitLine(int j)
        {
            RouteExit x = _route.Exits[j];
            if (x.FromEntry) return Loc.T("nightrun.run.at_entry_exit_line");
            return Loc.T("nightrun.run.at_exit_line", SiteLoot.ClassName(x.Goods) ?? Loc.T("nightrun.gate." + j));
        }


        private static void ExtractAnyTime()
        {
            if (!Active || _route == null || _battle != null) return;
            int j;
            if (LeaveState(out j) != Extraction.Leave.AnyTime) { ProbeLog.Line("[路线] 现在不能随时撤离，不撤"); return; }
            ProbeLog.Line("[路线] 随时撤离（" + _route.Difficulty + "，" + Challenge.Total(_route.Challenge, _route.SiteId, Cfg) + " 点，做完 " + _roomsDone + " 间）");
            FinishRun(false);
        }





        private static void AbandonRun()
        {
            if (!Active || _route == null || _battle != null || AmbushBusy) return;

            _abandonedRun = true;
            try { FinishRun(false); }
            finally { _abandonedRun = false; }
        }


        private static bool _abandonedRun;


        internal static string MoveTip(Route route, RouteNode n)
        {
            if (route == null || n == null || !route.Net || _state == null || _state.Needs == null) return null;
            NetMove mv = RouteNet.Move(route, n.Id, Cfg);
            if (mv.Path == null) return null;
            int fed = mv.Food, water = mv.Water;
            if (mv.IntoNew) { fed += _state.Needs.RoomFed(Cfg); water += _state.Needs.RoomWater(Cfg); }
            return Loc.T("nightrun.route.move_tip", fed, water, mv.Known.Count);
        }





        internal static string CardTip(Route route, RouteNode n)
        {
            if (!NRD.DirectorHost.Native) return CardTipBase(route, n);
            string outcome = CardTipBase(route, n);
            NRD.HiveNodeTip.After(route, n, ref outcome);
            return outcome;
        }

        private static string CardTipBase(Route route, RouteNode n)
        {
            string tip = MoveTip(route, n);
            string key = route != null && n != null && n.Boss ? (route.SiteId == Sites.CartelId ? "nightrun.route.ledger_why" : route.SiteId == Sites.ScavId ? "nightrun.route.raiders_why" : null) : null;
            if (key != null) tip = Join(tip, Loc.T(key));

            if (route != null && n != null && route.GateRun && KeyCards.DeptOfTheme(n.Theme) > 0)
            {
                int gj = route.WouldDrop(n.Id);
                if (gj >= 0) tip = Join(tip, Loc.T("nightrun.gate.route_would_drop", Loc.T("nightrun.gate." + gj)));
            }
            return Join(ZoneTip(n), Join(SecurityTip(route, n), Join(tip, ScoutCardTip(n))));
        }


        internal static string CaptainTip(Route route, int j)
        {
            return Loc.T(route.Exits[j].Blocked ? "nightrun.captain.route_closed_tip" : "nightrun.captain.route_tip", Loc.T("nightrun.gate." + j));
        }


        private static string SecurityTip(Route route, RouteNode n)
        {
            if (route == null || n == null || !route.GateRun || n.Id != route.SecurityRoom) return null;
            return Loc.T(UpperSecurity.CardState(route) == 2 ? "nightrun.security.route_tip_taken" : "nightrun.security.route_tip");
        }


        internal static RouteNode RoomNode { get { return _node; } }


        internal static string ZoneTip(RouteNode n)
        {
            if (n == null || n.Theme == null) return null;
            return Loc.T(RoomThemes.Get(n.Theme).NameKey);
        }


        internal static string HoverOnlyTip(RouteNode n)
        {
            return Join(ZoneTip(n), Join(SecurityTip(RouteNow, n), ScoutCardTip(n)));
        }

        private static string Join(string a, string b)
        {
            if (string.IsNullOrEmpty(b)) return a;
            return string.IsNullOrEmpty(a) ? b : a + "\n" + b;
        }


        internal static string ExitTip(Route route, int j)
        {
            if (route == null || !route.Net) return null;
            NetMove mv = RouteNet.ExitMove(route, j, Cfg);
            if (mv.Path == null)
            {
                string far = Loc.T("nightrun.run.go_exit_line");
                return j >= 0 && j == route.CaptainGate && route.GateRun ? Join(CaptainTip(route, j), far) : far;
            }
            if (j >= 0 && j == route.CaptainGate && route.GateRun)
            {
                return Join(CaptainTip(route, j), _state != null && _state.Needs != null ? Loc.T("nightrun.route.move_tip", mv.Food, mv.Water, mv.Known.Count) : null);
            }
            if (j >= 0 && j < route.Exits.Count && route.Exits[j].Blocked) return Join(Loc.T("nightrun.gate.route_closed_tip", Loc.T("nightrun.gate." + j)), _state != null && _state.Needs != null ? Loc.T("nightrun.route.move_tip", mv.Food, mv.Water, mv.Known.Count) : null);
            if (_state == null || _state.Needs == null) return null;
            return Loc.T("nightrun.route.move_tip", mv.Food, mv.Water, mv.Known.Count);
        }



        private static List<object> Ints(List<int> l)
        {
            var o = new List<object>();
            if (l != null) foreach (int x in l) o.Add(x);
            return o;
        }





        private static void DataRecMove(NetMove mv, NetMove paid, int to, List<int> options, int fedSpent, int waterSpent, AmbushRoll roll, Dictionary<string, object> ambush)
        {
            if (DataRec.Current == null || _route == null || mv == null || mv.Path == null) return;
            ProbeLog.Try("数据记录：移动", () =>
            {

                var segs = new List<object>();
                foreach (int i in mv.Known)
                {
                    AmbushScore s = RouteNet.Score(_route, mv.Path[i], mv.Path[i + 1], Cfg);
                    int k = roll != null ? roll.Segs.IndexOf(i) : -1;
                    segs.Add(DataRec.Obj("seg", i, "a", s.A, "b", s.B, "base", s.Base, "fight", s.Fight, "shots", s.Shots, "alarm", s.Alarm, "alert", s.Alert,
                        "score", s.S, "p", s.P, "band", s.Band.ToString(), "roll", k >= 0 ? (object)roll.Rolls[k] : null, "stopped", k >= 0 ? (object)(roll.Stop == i) : null));
                }

                DataRec.Current.Moves.Add(DataRec.Obj("from", mv.Path[0], "to", to, "path", Ints(mv.Path), "options", Ints(options), "known", mv.Known.Count,
                    "toll_food", paid.Food, "toll_water", paid.Water, "food_spent", fedSpent, "water_spent", waterSpent, "into_new", mv.IntoNew && ambush == null,
                    "after_rooms", DataRec.Current.Rooms.Count, "segs", segs,
                    "rolled", roll != null, "stopped_seg", roll != null ? (object)roll.Stop : null, "ambush", ambush));
            });
        }


        private static void DrNet(Dictionary<string, object> d)
        {
            if (_route == null || !_route.Net) return;
            d["map_name"] = _route.MapName;
            d["entry"] = _route.Entry;
            var entries = new List<object>();
            foreach (NetPoint p in _route.Entries) entries.Add(DataRec.Obj("col", p.Col, "row", p.Row));
            d["entries"] = entries;
            var exits = new List<object>();
            foreach (RouteExit x in _route.Exits) exits.Add(DataRec.Obj("index", x.Index, "room", x.Room, "goods", x.Goods, "col", x.Col, "row", x.Row, "entry", x.Entry));
            d["exits"] = exits;
        }




        internal static bool DevExit(int j)
        {
            if (!Active || _route == null || _battle != null) return false;
            ExitFromMap(j);
            return !Active;
        }


        internal static string DevLeaveButtons()
        {
            if (!Active || _route == null) return "";
            RouteLine l = LeaveLine();
            var parts = new List<string>();
            if (l.Buttons != null) foreach (RouteBtn b in l.Buttons) parts.Add(b.Label + (b.Usable ? "(亮)" : "(暗)"));
            return string.Join("、", parts.ToArray());
        }


        internal static bool DevPressLeaveButton(string label)
        {
            if (!Active || _route == null) return false;
            RouteLine l = LeaveLine();
            if (l.Buttons == null) return false;
            foreach (RouteBtn b in l.Buttons)
                if (b.Label == label && b.Usable && b.OnClick != null) { b.OnClick(); return true; }
            return false;
        }


        internal static string DevLeaveText()
        {
            if (!Active || _route == null) return "";
            RouteLine l = LeaveLine();
            return l.Text ?? "";
        }


        internal static bool DevExtractAnyTime()
        {
            if (!Active || _route == null || _battle != null) return false;
            ExtractAnyTime();
            return !Active;
        }


        internal static bool DevAbandonRun()
        {
            if (!Active || _route == null || _battle != null) return false;
            if (_route.Current < 0) FinishRun(false); else AbandonRun();
            return !Active;
        }


        internal static int DevExitUsed { get { return _exitUsed; } }
    }
}
