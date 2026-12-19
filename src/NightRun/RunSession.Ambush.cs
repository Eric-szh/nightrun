using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{









    internal static partial class RunSession
    {

        internal sealed class MovePlan
        {
            public Route Route;
            public int From, To;
            public NetMove Move;
            public List<int> Options;
            public AmbushRoll Roll;

            public bool Forced;
            public AmbushKind? ForceKind;

            public int Gate = -1;

            public ChasePlan Chase;
        }


        private sealed class AmbushState
        {
            public Route Route;
            public MovePlan Plan;
            public int Stop, A, B;

            public int Gate = -1;
            public AmbushScore Score;
            public AmbushKind Kind;
            public CorridorRoom Room;
            public RouteNode Node;
            public Battle Battle;

            public Dictionary<string, object> Rec;
            public string Text;
        }

        private static MovePlan _plan;
        private static AmbushRoll _moveRoll;
        private static NetMove _moveRollFor;
        private static AmbushState _amb;
        private static int _corridorSeq;


        private const int CorridorIdBase = -1000;


        internal static AmbushKind? DevAmbushNext;




        internal static bool? DevAmbushOff;
        internal static string DevAmbushLast = "";

        internal static string DevAmbushEndKey = "", DevAmbushEndNote = "";

        private static bool AmbushSuppressed
        {
            get { return NightRunMod.Dev && (DevAmbushOff ?? (DevInspect.Running || DevAutoTest.Active)); }
        }


        internal static bool AmbushBusy { get { return _amb != null; } }

        private static bool IsCorridorBattle(Battle b) { return b != null && _amb != null && ReferenceEquals(_amb.Battle, b); }

        private static void ResetAmbush(string why)
        {
            if (_amb != null || _plan != null) ProbeLog.Line("[截击] 清掉没收尾的" + (_amb != null ? "截住" : "掷好的一步") + "（" + why + "）");
            _plan = null;
            _moveRoll = null;
            _moveRollFor = null;
            _amb = null;
            _chaseFight = null;
            RouteMap.ClearHalt();
        }

        private static bool SamePath(List<int> a, List<int> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static NetMove MoveTo(int target)
        {
            return target >= 0 ? RouteNet.Move(_route, target, Cfg) : RouteNet.ExitMove(_route, RouteNet.ExitIndex(target), Cfg);
        }





        internal static MovePlan PlanMove(int target)
        {
            if (!Active || _route == null || !_route.Net || _battle != null || _amb != null) return null;
            NetMove mv = MoveTo(target);
            if (mv.Path == null) return null;
            ChasePlan chase = PlanChase(ref target, ref mv);
            var p = new MovePlan { Route = _route, From = RouteNet.Here(_route), To = target, Move = mv, Options = RouteNet.Options(_route, Cfg) };
            if (NightRunMod.Dev && DevAmbushNext.HasValue && mv.Known.Count > 0)
            {
                p.Roll = RouteNet.ForceFirst(_route, mv, Cfg);
                p.Forced = true;
                p.ForceKind = DevAmbushNext;
                DevAmbushNext = null;
                ProbeLog.Line("[截击] 开发开关：这一步在第一段熟路截住，类型 " + p.ForceKind);
            }
            else
            {
                p.Roll = RouteNet.Roll(_route, mv, RouteNet.AmbushRng(_route), Cfg);
                if (p.Roll.Stop >= 0 && AmbushSuppressed)
                {

                    ProbeLog.Line("[截击] 掷中了第 " + p.Roll.Stop + " 段，但开发开关（无人测试、巡检时默认）不截：照没截住走");
                    p.Roll.Stop = -1;
                    foreach (int i in mv.Known)
                    {
                        if (p.Roll.Segs.Contains(i)) continue;
                        p.Roll.Segs.Add(i);
                        p.Roll.Scores.Add(RouteNet.Score(_route, mv.Path[i], mv.Path[i + 1], Cfg));
                        p.Roll.Rolls.Add(RouteNet.AmbushRng(_route).Next(10000));
                    }
                }
            }

            if (RouteNet.IsExit(target) && p.Roll.Stop < 0)
            {
                RouteExit gx = _route.Exits[RouteNet.ExitIndex(target)];
                if (gx.Blocked && mv.Path.Count >= 2)
                {
                    int seg = mv.Path.Count - 2;
                    p.Roll.Stop = seg;
                    p.Roll.Segs.Add(seg);
                    p.Roll.Scores.Add(RouteNet.Score(_route, mv.Path[seg], mv.Path[seg + 1], Cfg));
                    p.Roll.Rolls.Add(0);
                    p.Gate = gx.Index;
                }
            }
            ChaseOverride(p, chase);
            var parts = new List<string>();
            for (int k = 0; k < p.Roll.Segs.Count; k++)
                parts.Add(NetName(p.Roll.Scores[k].A) + "—" + NetName(p.Roll.Scores[k].B) + " 掷 " + p.Roll.Rolls[k] + "/" + p.Roll.Scores[k].Bp);
            ProbeLog.Line("[截击] 去 " + NetName(target) + "：路 " + NetPathText(mv.Path) + "，熟路 " + mv.Known.Count + " 段" + (parts.Count > 0 ? "（" + string.Join("；", parts.ToArray()) + "）" : "")
                + (p.Roll.Stop >= 0 ? "，截在第 " + p.Roll.Stop + " 段" : "，没截住"));
            _plan = p;
            return p;
        }





        private static bool AmbushBeforeMove(int target)
        {
            if (_bypassAmbush) return false;
            if (_amb != null) { ProbeLog.Line("[截击] 截住了、正要进过道房，不理这次去 " + NetName(target)); return true; }
            MovePlan p = _plan;
            _plan = null;
            _moveRoll = null;
            _moveRollFor = null;
            NetMove now = MoveTo(target);
            if (now.Path == null) return false;
            if (p == null || p.Route != _route || p.To != target || p.From != RouteNet.Here(_route) || !SamePath(p.Move.Path, now.Path))
            {
                p = PlanMove(target);
                _plan = null;
                if (p == null) return false;
            }
            if (p.Roll.Stop < 0)
            {
                _moveRoll = p.Roll;
                _moveRollFor = p.Move;
                ChaseCommit(p.Chase);
                return false;
            }
            StartAmbush(p);
            return true;
        }


        private static AmbushRoll TakeMoveRoll(NetMove mv, int to)
        {
            AmbushRoll r = _moveRoll != null && _moveRollFor != null && mv != null && SamePath(_moveRollFor.Path, mv.Path) ? _moveRoll : null;
            _moveRoll = null;
            _moveRollFor = null;
            return r;
        }


        internal static void AmbushArrived()
        {
            MovePlan p = _plan;
            _plan = null;
            if (p == null || p.Route != _route || !Active || _battle != null || p.Roll == null || p.Roll.Stop < 0) { ProbeLog.Line("[截击] 走到了但这一步已经不作数（换了路线或开了别的房间），不进过道房"); return; }
            StartAmbush(p);
        }

        private static bool KindAllowed(string siteId, AmbushKind k)
        {
            if (!NRD.DirectorHost.Native) return KindAllowedBase(siteId, k);
            bool outcome = KindAllowedBase(siteId, k);
            NRD.HiveRoad.Allowed.After(siteId, k, ref outcome);
            return outcome;
        }

        private static bool KindAllowedBase(string siteId, AmbushKind k)
        {
            if (siteId == Sites.RatId) return k == AmbushKind.Fight;
            if (siteId == Sites.DenId) return k == AmbushKind.Sneak || k == AmbushKind.Fight;
            return true;
        }

        private static string AmbushText(string siteId, AmbushKind k)
        {
            if (NRD.DirectorHost.Native)
            {
                string outcome = default;
                if (!NRD.HiveRoad.Message.Allow(siteId, ref outcome)) return outcome;
            }
            if (siteId == Sites.RatId) return Loc.T("nightrun.run.ambush_rats");
            switch (k)
            {
                case AmbushKind.Sneak: return Loc.T("nightrun.run.ambush_sneak");
                case AmbushKind.Fight: return Loc.T("nightrun.run.ambush_fight");
                case AmbushKind.Question: return Loc.T("nightrun.run.ambush_question");
                default: return Loc.T("nightrun.run.ambush_pass");
            }
        }





        private static void StartAmbush(MovePlan p)
        {
            if (!NRD.DirectorHost.Native)
            {
                StartAmbushBase(p);
                return;
            }
            (Route, NRD.HiveRoad.Team) startState = default;
            try
            {
                NRD.HiveRoad.Start.Before(_route, out startState);
                StartAmbushBase(p);
            }
            finally
            {
                NRD.HiveRoad.Start.Restore(startState);
            }
        }

        private static void StartAmbushBase(MovePlan p)
        {
            int stop = p.Roll.Stop;
            int k = p.Roll.Segs.IndexOf(stop);
            string site = _route.SiteId ?? LocationId;
            bool chaseCorridor = p.Chase != null && p.Chase.Hit != null && p.Chase.Hit.Corridor && p.Chase.Hit.Step == stop;
            if (k < 0 || (p.Gate < 0 && !chaseCorridor && Corridors.For(site) == null))
            {
                ProbeLog.Line("[截击] 这个地点（" + (site ?? "空") + "）没有过道房，当没截住");
                p.Roll.Stop = -1;
                _moveRoll = p.Roll;
                _moveRollFor = p.Move;
                if (p.To >= 0) { RouteNode n = _route.Nodes[p.To]; _plan = null; EnterNodeAfterRoll(n); }
                else ExitAfterRoll(RouteNet.ExitIndex(p.To));
                return;
            }
            var st = new AmbushState { Route = _route, Plan = p, Stop = stop, A = p.Move.Path[stop], B = p.Move.Path[stop + 1], Score = p.Roll.Scores[k], Gate = p.Gate };
            Rng rng = RouteNet.AmbushRng(_route);
            double[] probs;

            CorridorVisit seen;
            if (_route.CorridorVisits.TryGetValue(Corridors.SegKey(st.A, st.B), out seen))
            {
                st.Kind = seen.Kind;
                st.Room = seen.Room;
                st.Node = seen.Node;
                probs = new double[0];
                ProbeLog.Line("[截击] 这一段进过过道房 #" + seen.Node.Id + "（" + seen.Room.Def.Slug + "，" + seen.Kind + "），还是那一间" + (p.ForceKind.HasValue && p.ForceKind.Value != seen.Kind ? "，开发开关要的类型 " + p.ForceKind.Value + " 不用" : ""));
            }
            else if (chaseCorridor)
            {

                st.Kind = AmbushKind.Fight;
                st.Room = ChaseCorridor.Build();
                probs = new double[0];
                ProbeLog.Line("[追兵] 在 " + NetName(st.A) + "—" + NetName(st.B) + " 的路上碰上，进追兵的过道房");
            }
            else if (p.Gate >= 0)
            {

                st.Kind = AmbushKind.Fight;
                st.Room = GateCorridors.Build(p.Gate, _route.Difficulty, _route.CaptainGate == p.Gate);
                probs = new double[0];
                ProbeLog.Line("[闸门] 去出口 " + p.Gate + "（" + GateCorridors.NameOf(p.Gate) + "）：闸落着，进闸门过道，" + st.Room.People + " 个守闸的人");
            }
            else
            {
                st.Kind = RouteNet.PickKind(site, st.Score, rng, Cfg, out probs);
                if (p.ForceKind.HasValue)
                {
                    if (KindAllowed(site, p.ForceKind.Value)) st.Kind = p.ForceKind.Value;
                    else ProbeLog.Line("[截击] 开发开关要的类型 " + p.ForceKind.Value + " 这个地点不出，照抽的 " + st.Kind);
                }
                st.Room = Corridors.Roll(site, st.Kind, rng, Cfg);
                if (NightRunMod.Dev && DevCorridorIndex.HasValue)
                {
                    st.Room = Corridors.Build(site, DevCorridorIndex.Value, st.Kind, st.Room.People);
                    ProbeLog.Line("[截击] 开发开关：过道房定成第 " + DevCorridorIndex.Value + " 张");
                    DevCorridorIndex = null;
                }
            }
            st.Text = chaseCorridor ? Loc.T("nightrun.chase.run_enter") : p.Gate >= 0 ? Loc.T("nightrun.gate.run_enter", Loc.T("nightrun.gate." + p.Gate)) : AmbushText(site, st.Kind);
            var pr = new List<object>();
            foreach (double x in probs) pr.Add(x);
            st.Rec = DataRec.Obj("seg", stop, "a", st.A, "b", st.B, "score", st.Score.S, "p", st.Score.P, "roll", p.Roll.Rolls[k], "forced", p.Forced,
                "kind", st.Kind.ToString(), "kind_probs", pr, "layout", st.Room.Def.Slug, "layout_index", st.Room.Index, "people", st.Room.People, "from_right", st.Room.FromRight,
                "revisit", st.Node != null, "end", null);
            _amb = st;
            if (chaseCorridor) ChaseCommit(p.Chase);

            NetMove paid = RouteNet.Until(p.Move, stop, Cfg);
            string tollNote = NetToll(p.Move, paid, p.To, p.Options, p.Roll, st.Rec);
            DevAmbushLast = st.Kind + "|" + st.Room.Def.Slug + "|" + st.Room.People + "|" + st.A + "|" + st.B;
            ProbeLog.Section("截住：" + NetName(st.A) + "—" + NetName(st.B) + "（第 " + stop + " 段，几率 " + (st.Score.P * 100).ToString("0.#") + "%，掷 " + p.Roll.Rolls[k] + (p.Forced ? "，开发开关" : "") + "）");
            ProbeLog.Line("[截击] 类型 " + st.Kind + "（潜行/开打/盘问/过路 = " + string.Join("/", Array.ConvertAll(probs, x => (x * 100).ToString("0.#") + "%")) + "），过道房 " + st.Room.Def.Slug
                + "，" + st.Room.People + " 人，埋伏 " + st.Room.Ambush);
            RouteMap.Halt(_route, st.A, st.B);
            _note = Cat(tollNote, st.Text);
            ShowRoute();
            Notify(st.Text, true);
            Route route = _route;
            if (NightRunMod.Dev && DevAmbushHold) { ProbeLog.Line("[截击] 开发开关：停在线上等 DevAmbushGo 再黑屏"); ProbeLog.Flush(); return; }
            ModHelper.Delay(NightRunMod.Id, 0.7f, () =>
            {
                if (_amb != st || _route != route || !Active) return;
                ProbeLog.Try("黑屏进过道房", () => FadeIntoCorridor(st));
                ProbeLog.Flush();
            });
            ProbeLog.Flush();
        }


        private static void EnterNodeAfterRoll(RouteNode n) { _bypassAmbush = true; try { EnterNode(n); } finally { _bypassAmbush = false; } }
        private static void ExitAfterRoll(int j) { _bypassAmbush = true; try { ExitFromMap(j); } finally { _bypassAmbush = false; } }
        private static bool _bypassAmbush;


        private static void FadeIntoCorridor(AmbushState st)
        {
            StoreUIManager ui = StoreUIManager.Instance;
            if (ui == null) { EnterCorridor(st); return; }
            Route route = _route;
            ProbeLog.Line("[过场] 黑屏进过道房");
            ui.StartBlackscreenSequence(true, () =>
            {
                if (_amb != st || _route != route || !RouteView.IsOpen) { ProbeLog.Line("[过场] 全黑时截住已经不作数，不进过道房"); return; }
                ProbeLog.Try("黑屏中进过道房", () => EnterCorridor(st));
                ProbeLog.Flush();
            }, () => ProbeLog.Line("[过场] 淡出完"), FadeDark, FadeSeconds);
        }






        private static void EnterCorridor(AmbushState st)
        {
            if (_amb != st || st.Battle != null || _battle != null) return;
            if (!Active || _route != st.Route) { ResetAmbush("进过道房时这一趟已经换了"); return; }
            string site = _route.SiteId ?? LocationId;
            bool again = st.Node != null;
            RouteNode cn = st.Node;
            if (!again)
            {
                cn = new RouteNode { Id = CorridorIdBase - _corridorSeq++, Layer = -1, Kind = RoomKind.Sneak, Danger = Corridors.Danger(st.Kind), Layout = st.Room.Layout };
                st.Node = cn;
                _route.CorridorVisits[Corridors.SegKey(st.A, st.B)] = new CorridorVisit { Kind = st.Kind, Room = st.Room, Node = cn };
            }
            if (!again && st.Gate >= 0) ProbeLog.Try("头奖箱", () => PlanPrizeBox(cn, st.Gate));
            Rng rng = RouteNet.AmbushRng(_route);
            if (again) ProbeLog.Line("[箱子] 过道房 #" + cn.Id + " 再进：箱子照旧 " + (cn.Boxes != null ? cn.Boxes.Count : 0) + " 个，搜过的 " + (cn.Memory != null ? cn.Memory.SearchedContainers.Count : 0) + " 个");
            else if (st.Gate < 0) ProbeLog.Try("过道房的箱子", () =>
            {
                var tmp = new Route();
                tmp.Nodes.Add(cn);
                RoomGoods.Assign(tmp, n =>
                {
                    string[] t = _location != null ? _location.LootTables : null;
                    return t != null && t.Length > 0 ? t : GameBridge.LootTables;
                }, rng);
                if (_lootTrip == null) _lootTrip = new LootTrip();
                BoxLoot.Plan(tmp, site, _alert, _lootTrip, Cfg, rng, null);
                if (cn.Boxes != null) ProbeLog.Line("[箱子] 过道房 " + cn.Boxes.Count + " 个箱子：" + string.Join("；", cn.Boxes.ConvertAll(b => string.Join("、", b.ConvertAll(x => x.Id).ToArray())).ToArray()));
            });
            string captureNote = CloseCapture();
            _node = cn;
            if (DataRec.Current != null) ProbeLog.Try("数据记录：进过道房", () => DataRec.RoomIn(DataRec.Obj(
                "node", null, "corridor", st.Rec, "kind", "Corridor", "danger", cn.Danger, "revisit", cn.Memory != null, "before", DrState(_state))));
            ProbeLog.Section("进过道房 " + st.Room.Def.Slug + "（" + st.Kind + "，" + st.Room.People + " 人）");
            OpenRoomBattle(cn, false, captureNote, "", "", Loc.T("nightrun.run.kind_corridor"), s =>
            {
                s.Alarm = null;
                s.AlarmExtra = 0;
                s.SiteAlerted = false;
                s.Core = false;
                s.Boss = false;
                s.Objective = RoomObjective.Sneak;
                s.Corridor = true;
                s.Ambush = st.Room.Ambush;
                if (st.Gate >= 0) s.MercZone = MercZones.Gate;
            }, () => rng.NextU64());
            st.Battle = _battle;
            if (_battle != null && BattleView.IsOpen) BattleView.LogLine(st.Text);
            ProbeLog.Flush();
        }





        private static void CorridorEnded(Battle b)
        {
            AmbushState st = _amb;
            _amb = null;
            RouteNode room = _node;
            _node = null;
            RouteMap.ClearHalt();
            if (st == null) { ShowRoute(); return; }
            string end = b.Outcome == Outcome.PlayerDown ? "downed" : b.LeftAtExit ? "passed" : "back";
            st.Rec["end"] = end;
            st.Rec["rounds"] = b.Stats.Rounds;
            ProbeLog.Try("记截击要看的几项（过道房）", () =>
            {
                RouteNet.NoteCorridor(_route, st.A, st.B, b);
                ProbeLog.Line("[截击] 过道房记到 " + NetName(st.A) + "、" + NetName(st.B) + "：交火 " + (b.Stats.EnemyAttacks > 0 || b.HitAware) + "，没消音的枪响 " + b.LoudShots + "，离开时警觉 " + b.AlertLevel + " 格");
            });
            ProbeLog.Line("[截击] 过道房收场：" + end);
            if (b.Outcome == Outcome.PlayerDown)
            {
                ProbeLog.Try("夺械：你倒下了，被摸走的那件没了", () => SettleDisarmed(b, null, "你倒下了"));
                FinishRun(true);
                return;
            }
            if (st.Gate >= 0 && end == "passed")
            {


                _route.Exits[st.Gate].Passed = true;
                RouteNet.Land(_route, st.A);
                string gateName = Loc.T("nightrun.gate." + st.Gate);
                _note = Loc.T("nightrun.gate.run_passed", gateName);
                DevAmbushEndKey = "nightrun.gate.run_passed";
                DevAmbushEndNote = _note;
                ProbeLog.Line("[闸门] 过了出口 " + st.Gate + " 的闸，站在 " + NetName(RouteNet.Here(_route)));
                bool capture = false;
                ProbeLog.Try("缴获窗口", () => capture = OpenCapture(b, room));
                if (!capture) { int gj = st.Gate; ExitAfterRoll(gj); }
                else
                {
                    _gateExitAfter = st.Gate;
                    _gateExitRoute = _route;
                    _note = DevAmbushEndNote = Loc.T("nightrun.gate.run_passed_capture", gateName);
                    DevAmbushEndKey = "nightrun.gate.run_passed_capture";
                    ShowRoute();
                }
                ProbeLog.Flush();
                return;
            }
            int land = end == "passed" ? st.B : st.A;
            RouteNet.Land(_route, land);
            string place = land >= 0 ? KindName(_route.Nodes[land]) : Loc.T("nightrun.route.entry");
            DevAmbushEndKey = end == "passed" ? "nightrun.run.ambush_passed" : "nightrun.run.ambush_back";
            _note = Loc.T(DevAmbushEndKey, place);
            DevAmbushEndNote = _note;
            ProbeLog.Line("[路线] 现在站在 " + NetName(RouteNet.Here(_route)) + (_route.AtEntry ? "（入口上）" : ""));
            ShowRoute();
            ProbeLog.Try("缴获窗口", () => OpenCapture(b, room));
            ProbeLog.Flush();
        }




        internal static bool DevWalkTo(int id)
        {
            if (!Active || _route == null || _battle != null) return false;
            return RouteMap.DevWalkTo(_route, id, EnterFromMap);
        }


        internal static bool DevAmbushSeg(out int a, out int b)
        {
            a = b = int.MinValue;
            if (_amb == null) return false;
            a = _amb.A; b = _amb.B;
            return true;
        }


        internal static bool DevAmbushHold;


        internal static bool DevAmbushGo()
        {
            AmbushState st = _amb;
            if (st == null || st.Battle != null || !Active) return false;
            FadeIntoCorridor(st);
            return true;
        }


        internal static int? DevCorridorIndex;


        internal static RouteNode DevCorridorNode { get { return _amb != null ? _amb.Node : null; } }


        internal static bool DevInCorridor { get { return _battle != null && IsCorridorBattle(_battle); } }
    }
}
