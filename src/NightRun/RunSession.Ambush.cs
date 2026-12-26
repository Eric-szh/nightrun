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


        internal sealed class AmbushState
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


        internal static bool AmbushBusy { get { return _move.Amb != null; } }

        private static void ResetAmbush(string why)
        {
            if (_move.Amb != null || _move.Plan != null) ProbeLog.Line("[截击] 清掉没收尾的" + (_move.Amb != null ? "截住" : "掷好的一步") + "（" + why + "）");
            TripFields.Clear(ClearAt.Ambush);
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
            if (!Active || _route == null || !_route.Net || _battle != null || _move.Amb != null) return null;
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
            _move.Plan = p;
            return p;
        }





        private static bool AmbushBeforeMove(int target)
        {
            if (_bypassAmbush) return false;
            if (_move.Amb != null) { ProbeLog.Line("[截击] 截住了、正要进过道房，不理这次去 " + NetName(target)); return true; }
            MovePlan p = _move.Plan;
            _move.Plan = null;
            _move.MoveRoll = null;
            _move.MoveRollFor = null;
            NetMove now = MoveTo(target);
            if (now.Path == null) return false;
            if (p == null || p.Route != _route || p.To != target || p.From != RouteNet.Here(_route) || !SamePath(p.Move.Path, now.Path))
            {
                p = PlanMove(target);
                _move.Plan = null;
                if (p == null) return false;
            }
            if (p.Roll.Stop < 0)
            {
                _move.MoveRoll = p.Roll;
                _move.MoveRollFor = p.Move;
                ChaseCommit(p.Chase);
                return false;
            }
            StartAmbush(p);
            return true;
        }


        private static AmbushRoll TakeMoveRoll(NetMove mv, int to)
        {
            AmbushRoll r = _move.MoveRoll != null && _move.MoveRollFor != null && mv != null && SamePath(_move.MoveRollFor.Path, mv.Path) ? _move.MoveRoll : null;
            _move.MoveRoll = null;
            _move.MoveRollFor = null;
            return r;
        }


        internal static void AmbushArrived()
        {
            MovePlan p = _move.Plan;
            _move.Plan = null;
            if (p == null || p.Route != _route || !Active || _battle != null || p.Roll == null || p.Roll.Stop < 0) { ProbeLog.Line("[截击] 走到了但这一步已经不作数（换了路线或开了别的房间），不进过道房"); return; }
            StartAmbush(p);
        }

        private static bool KindAllowed(string siteId, AmbushKind k)
        {

            return Corridors.Has(siteId, AmbushKind.Question) || Corridors.Has(siteId, k);
        }

        private static string AmbushText(string siteId, AmbushKind k)
        {
            SiteDef site = Sites.ById(siteId);
            if (site != null && site.Ambush.TextKey.Length > 0) return Loc.T(site.Ambush.TextKey);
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
            int stop = p.Roll.Stop;
            int k = p.Roll.Segs.IndexOf(stop);
            string site = _route.SiteId ?? LocationId;
            bool chaseCorridor = p.Chase != null && p.Chase.Hit != null && p.Chase.Hit.Corridor && p.Chase.Hit.Step == stop;
            if (k < 0 || (p.Gate < 0 && !chaseCorridor && Corridors.For(site) == null))
            {
                ProbeLog.Line("[截击] 这个地点（" + (site ?? "空") + "）没有过道房，当没截住");
                p.Roll.Stop = -1;
                _move.MoveRoll = p.Roll;
                _move.MoveRollFor = p.Move;
                if (p.To >= 0) { RouteNode n = _route.Nodes[p.To]; _move.Plan = null; EnterNodeAfterRoll(n); }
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
                st.Room = ChaseCorridor.Build(_route.SiteId);
                probs = new double[0];
                ProbeLog.Line("[追兵] 在 " + NetName(st.A) + "—" + NetName(st.B) + " 的路上碰上，进追兵的过道房");
            }
            else if (p.Gate >= 0)
            {

                st.Kind = AmbushKind.Fight;
                st.Room = GateCorridors.Build(p.Gate, _route.Difficulty, GateTrip.CaptainOf(_route) == p.Gate, _route.SiteId);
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
            _move.Amb = st;
            if (chaseCorridor) ChaseCommit(p.Chase);

            NetMove paid = RouteNet.Until(p.Move, stop, Cfg);
            string tollNote = NetToll(p.Move, paid, p.To, p.Options, p.Roll, st.Rec);
            RouteNet.InCorridor(_route, st.A, st.B);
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
                if (_move.Amb != st || _route != route || !Active) return;
                ProbeLog.Try("黑屏进过道房", () => FadeIntoCorridor(st));
                ProbeLog.Flush();
            });
            ProbeLog.Flush();
        }


        private static void EnterNodeAfterRoll(RouteNode n) { _bypassAmbush = true; try { RoomEntry.Go(n); } finally { _bypassAmbush = false; } }
        private static void ExitAfterRoll(int j) { _bypassAmbush = true; try { ExitFromMap(j); } finally { _bypassAmbush = false; } }
        private static bool _bypassAmbush;


        private static void FadeIntoCorridor(AmbushState st)
        {
            StoreUIManager ui = StoreUIManager.Instance;
            if (ui == null) { RoomEntry.Corridor(st); return; }
            Route route = _route;
            ProbeLog.Line("[过场] 黑屏进过道房");
            ui.StartBlackscreenSequence(true, () =>
            {
                if (_move.Amb != st || _route != route || !RouteView.IsOpen) { ProbeLog.Line("[过场] 全黑时截住已经不作数，不进过道房"); return; }
                ProbeLog.Try("黑屏中进过道房", () => RoomEntry.Corridor(st));
                ProbeLog.Flush();
            }, () => ProbeLog.Line("[过场] 淡出完"), FadeDark, FadeSeconds);
        }




        internal static bool DevWalkTo(int id)
        {
            if (!Active || _route == null || _battle != null) return false;
            return RouteMap.DevWalkTo(_route, id, EnterFromMap);
        }


        internal static bool DevAmbushSeg(out int a, out int b)
        {
            a = b = int.MinValue;
            if (_move.Amb == null) return false;
            a = _move.Amb.A; b = _move.Amb.B;
            return true;
        }


        internal static bool DevAmbushHold;


        internal static bool DevAmbushGo()
        {
            AmbushState st = _move.Amb;
            if (st == null || st.Battle != null || !Active) return false;
            FadeIntoCorridor(st);
            return true;
        }


        internal static int? DevCorridorIndex;


        internal static RouteNode DevCorridorNode { get { return _move.Amb != null ? _move.Amb.Node : null; } }


        internal static bool DevInCorridor { get { return _battle != null && _rooms.Now != null && _rooms.Now.Corridor; } }
    }
}
