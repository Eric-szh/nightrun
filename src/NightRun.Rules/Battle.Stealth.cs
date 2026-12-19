using System;
using System.Collections.Generic;

namespace NightRun.Rules
{











    public sealed partial class Battle
    {

        public int AlertSolid, AlertSoft;

        private bool _alertDowned;

        private int _alertGrace = -1;

        private int _alertIdle;

        private bool _alertMoved;
        private Rng _alert;
        private static Rng AlertRng(ulong seed) { return new Rng(seed ^ 0x6A09E667F3BCC909UL); }


        private readonly List<int> _missedUnaware = new List<int>();

        private int _trackStruckId = -1;
        private bool _trackStruck;

        private List<Pos> _lastWalk;
        private int _lastWalkSkip = -1;



        public int InvestigatorId = -1;

        public Pos InvestigateTarget;
        public bool InvestigateFixed;

        public List<Pos> InvestigatePath;

        public int InvestigateIdx;

        public int InvestigateStage;
        private Dir _investigateFacing;
        private int _investigateBlocked;

        public int AlertLevel { get { return AlertSolid + AlertSoft; } }




        public bool AlertShown
        {
            get
            {
                if (!Cfg.Stealth || Dummies) return false;
                for (int i = 0; i < Units.Count; i++)
                {
                    Unit u = Units[i];
                    if (!u.IsAlly && !u.Down && !u.Pest && u.Mood == Mood.Unaware) return true;
                }
                return false;
            }
        }


        public int AlertTier
        {
            get
            {
                if (AnyoneFighting()) return 3;
                return AnyoneDowned() && GraceNow <= 0 ? 2 : 1;
            }
        }


        public int AlertGraceLeft { get { return AnyoneDowned() && !AnyoneFighting() ? GraceNow : 0; } }

        private int GraceNow { get { return _alertGrace < 0 ? Math.Max(0, Cfg.AlertDownedGrace) : _alertGrace; } }

        private bool AnyoneFighting()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.IsAlly && !u.Pest && !u.Down && u.Mood == Mood.Hostile) return true;
            }
            return false;
        }

        private bool AnyoneDowned()
        {
            if (_alertDowned) return true;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.IsAlly && !u.Pest && u.Down) return true;
            }
            return false;
        }


        private void EndAlertGrace() { _alertGrace = 0; _alertDowned = true; }


        private void AlertGraceSync() { if (Cfg.Stealth && AnyoneFighting()) _alertGrace = 0; }

        private void EmitGraceOver()
        {
            if (!AlertShown || AlertTier != 2) return;
            Emit(EventType.AlertGraceOver, RoomUnit, 0, Cfg.AlertClockDowned, RoomEventPos, RoomEventPos);
        }


        public int AlertClock { get { int t = AlertTier; return t == 3 ? Cfg.AlertClockCombat : t == 2 ? Cfg.AlertClockDowned : Cfg.AlertClockCalm; } }

        private void AlertSetup(RoomMemory mem)
        {
            if (mem == null) return;
            AlertSolid = Math.Max(0, mem.AlertSolid);
            AlertSoft = Math.Max(0, mem.AlertSoft);
            _alertDowned = mem.AlertDowned || mem.GoneUnits.Count > 0;
            _alertGrace = mem.AlertGrace;
            _alertIdle = mem.AlertIdle;
        }

        private void AlertCopy(Battle o)
        {
            AlertSolid = o.AlertSolid; AlertSoft = o.AlertSoft; _alertDowned = o._alertDowned; _alertGrace = o._alertGrace; _alertIdle = o._alertIdle; _alertMoved = o._alertMoved;
            InvestigatorId = o.InvestigatorId; InvestigateTarget = o.InvestigateTarget; InvestigateFixed = o.InvestigateFixed;
            InvestigatePath = o.InvestigatePath;
            InvestigateIdx = o.InvestigateIdx; InvestigateStage = o.InvestigateStage;
            _investigateFacing = o._investigateFacing; _investigateBlocked = o._investigateBlocked;
            CasingWalks = new List<LookWalk>();
            foreach (LookWalk w in o.CasingWalks) CasingWalks.Add(w.Clone());
            EjectedCasings = o.EjectedCasings;
            EjectedByCaliber = new Dictionary<int, int>(o.EjectedByCaliber);
        }

        private void AlertRemember(RoomMemory m)
        {
            m.AlertSolid = AlertSolid;
            m.AlertSoft = AlertSoft;
            m.AlertDowned = AnyoneDowned() || AnyoneFighting();
            m.AlertGrace = AnyoneFighting() ? 0 : _alertGrace;
            m.AlertIdle = _alertIdle;
        }






        private void RaiseAlert(int amount, bool soft, int source, int unitId)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                RaiseAlertBase(amount, soft, source, unitId);
                return;
            }
            RaiseAlertBase(amount, soft, source, unitId);
            NRD.Frames.PeakAfterAlert.After(this);
        }

        private void RaiseAlertBase(int amount, bool soft, int source, int unitId)
#endif
        {
            if (!AlertShown) return;
            int before = AlertLevel;
            amount = Math.Max(0, amount);
            if (soft) AlertSoft += amount; else AlertSolid += amount;

            Emit(EventType.AlertRose, unitId, source, amount, new Pos(Math.Min(AlertLevel, Cfg.AlertBarMax), AlertSoft), RoomEventPos);
            if (AlertLevel >= Cfg.AlertBarMax) { AlertFull(); return; }
            if (before < Cfg.AlertSuspectAt && AlertLevel >= Cfg.AlertSuspectAt) Dispatch();
        }


        private int RollAlert(int lo, int hi)
        {
            if (hi <= lo) return lo;
            return lo + _alert.Next(hi - lo + 1);
        }


        private void AlertFull()
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.Frames.PeakBeforeReset.Before(this);
#endif
            int back = Math.Max(0, AlertLevel - Cfg.AlertSuspectAt);
            int soft = Math.Min(back, AlertSoft);
            AlertSoft -= soft;
            AlertSolid = Math.Max(0, AlertSolid - (back - soft));
            Unit u = NearestUnaware(-1);
            if (u == null) return;
#if !NR_RELEASE
            if (DevSpotFix < 0) { if (InvestigatorId < 0) Dispatch(); return; }
#endif
            Unit seen = AllyNear(u.Pos);
            Emit(EventType.AlertSpotted, u.Id, seen.Id, AlertLevel, u.Pos, seen.Pos);
            Alert(u, seen);
            Warn(u);
            if (InvestigatorId >= 0 && !InvestigatorBusy()) EndInvestigation(0);
            if (InvestigatorId < 0) Dispatch();
        }


        private Unit NearestUnaware(int except, bool skipWalking = false)
        {
            Unit best = null;
            long bestD = long.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Unaware || u.Id == except || Dazed(u) || skipWalking && CasingWalkOf(u.Id) != null) continue;
                long d = AllyDist2(u.Pos);
                if (d < bestD || d == bestD && best != null && u.Id < best.Id) { best = u; bestD = d; }
            }
            return best;
        }





        private void AlertEndOfTurn()
        {
            AlertGraceSync();
            int tier = AlertTier;
            if (tier >= 2 || AnyoneDowned()) _alertDowned = true;
            if (!AlertShown) return;
            if (tier == 1 && AlertSoft > 0 && FarFromAllUnaware())
            {
                int d = Math.Min(AlertSoft, Cfg.AlertSoftDecay);
                AlertSoft -= d;
                Emit(EventType.AlertFell, RoomUnit, 0, d, new Pos(AlertLevel, AlertSoft), RoomEventPos);
            }
            FixInvestigation();
        }





        private void AlertStartOfTurn()
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                AlertStartOfTurnBase();
                return;
            }
            AlertStartOfTurnBase();
            NRD.TickSalvage.After(this);
        }

        private void AlertStartOfTurnBase()
#endif
        {
            AlertGraceSync();
            bool moved = _alertMoved;
            _alertMoved = false;
            int tier = AlertTier;
            bool grace = AlertGraceLeft > 0;
            if (tier >= 2 || AnyoneDowned()) _alertDowned = true;
            if (!AlertShown) { if (grace) _alertGrace = GraceNow - 1; return; }

            if (tier == 1 && !grace && !moved && Cfg.AlertIdleEvery > 1 && ++_alertIdle < Cfg.AlertIdleEvery)
                Emit(EventType.AlertRose, RoomUnit, AlertSource.Idle, 0, new Pos(Math.Min(AlertLevel, Cfg.AlertBarMax), AlertSoft), RoomEventPos);
            else
            {
                if (tier == 1 && !grace && !moved) _alertIdle = 0;
                RaiseAlert(AlertClock, false, AlertSource.Clock, 0);
            }

            if (grace && GraceNow > 0)
            {
                _alertGrace = GraceNow - 1;
                if (_alertGrace == 0) EmitGraceOver();
            }
        }


        public bool FarFromAllUnaware()
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && !FarFromAllUnaware(Units[i].Pos)) return false;
            return true;
        }

        public bool FarFromAllUnaware(Pos at)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Unaware || Dazed(u)) continue;
                if (Grid.Within(at, u.Pos, Cfg.AlertCalmRadius)) return false;
            }
            return true;
        }




        public struct AlertPart
        {
            public int Lo, Hi, UnitId, Source;

            public bool Stop;
        }





        public List<AlertPart> MoveAlertParts(List<Pos> path, int skip = -1) { return MoveAlertParts(Player, path, skip); }


        public List<AlertPart> MoveAlertParts(Unit walker, List<Pos> path, int skip = -1)
        {
            var parts = new List<AlertPart>();
            if (!AlertShown || path == null || path.Count == 0) return parts;
            Pos dest = path[path.Count - 1];
            bool heavy = walker.ArmorWeight == ArmorWeight.Heavy;

            int div = UtilFx(walker).QuietSteps ? 2 : 1;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Unaware || u.Id == skip || Dazed(u)) continue;
                if (Grid.Adjacent(dest, u.Pos))
                {
                    if (InHood(dest)) continue;
                    parts.Add(new AlertPart { Lo = (heavy ? Cfg.AlertNearHeavyLo : Cfg.AlertNearLo) / div, Hi = (heavy ? Cfg.AlertNearHeavyHi : Cfg.AlertNearHi) / div, UnitId = u.Id, Source = AlertSource.Near, Stop = true });
                    continue;
                }
                for (int k = 0; k < path.Count; k++)
                    if (Grid.Within(path[k], u.Pos, Cfg.AlertPassRadius) && !InHood(path[k]))
                    {
                        parts.Add(new AlertPart { Lo = Cfg.AlertPassLo / div, Hi = Cfg.AlertPassHi / div, UnitId = u.Id, Source = AlertSource.Near, Stop = false });
                        break;
                    }
            }
            return parts;
        }


        private void AlertAfterWalk(Unit walker)
        {
            List<Pos> path = _lastWalk;
            int skip = _lastWalkSkip;
            _lastWalk = null; _lastWalkSkip = -1;
            if (path == null || IsOver) return;
            List<AlertPart> parts = MoveAlertParts(walker, path, skip);
            if (parts.Count == 0) return;
            int sum = 0, who = 0;
            foreach (AlertPart p in parts) { sum += RollAlert(p.Lo, p.Hi); if (p.Stop && who == 0) who = p.UnitId; }
            RaiseAlert(sum, true, AlertSource.Near, who);
        }


        private void AlertAfterMiss()
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                AlertAfterMissBase();
                return;
            }
            AlertAfterMissBase();
            NRD.ReportAfterAction.After(this);
        }

        private void AlertAfterMissBase()
#endif
        {
            if (_missedUnaware.Count == 0) return;
            int who = 0;
            foreach (int id in _missedUnaware)
            {
                Unit u = Find(id);
                if (u != null && !u.Down && u.Mood == Mood.Unaware && !Dazed(u)) { who = id; break; }
            }
            _missedUnaware.Clear();
            if (who == 0 || IsOver) return;
            RaiseAlert(RollAlert(Cfg.AlertMissLo, Cfg.AlertMissHi), true, AlertSource.Miss, who);
        }




        private void CrowbarSound(Pos source)
        {
            int radius = HoodRadius(source, Cfg.NoiseRadius(Cfg.LockCrowbarNoise));
            if (!Cfg.Stealth) { MakeNoise(Cfg.LockCrowbarNoise, source, NoiseKind.Crowbar); return; }
            if (radius <= 0) return;
            if (AnyoneCalmNear(source)) Emit(EventType.Noise, RoomUnit, NoiseKind.Crowbar, radius, source, source);
            if (!CrowbarHeard(source)) return;
            RaiseAlert(RollAlert(Cfg.AlertCrowbarLo, Cfg.AlertCrowbarHi), true, AlertSource.Crowbar, 0);
        }


        public bool CrowbarHeard(Pos source)
        {
            if (!AlertShown) return false;
            int radius = HoodRadius(source, Cfg.NoiseRadius(Cfg.LockCrowbarNoise));
            if (radius <= 0) return false;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Unaware || Dazed(u)) continue;
                if (Hears(source, radius, u.Pos)) return true;
            }
            return false;
        }




        public struct AlertPreview
        {
            public bool Shown;
            public int From, Lo, Hi;

            public int NearLo, NearHi;
            public bool AnyNear, AnyPass;
            public long SuspectNum, SuspectDen, FullNum, FullDen;
            public List<AlertPart> Parts;
        }


        public AlertPreview PreviewMoveAlert(Pos dest)
        {
            int steps;
            List<Pos> path = PathTo(dest, MoveCellsOf(Player), out steps);
            return PreviewParts(path == null ? null : MoveAlertParts(path));
        }


        public AlertPreview PreviewCrowbarAlert()
        {
            if (!Cfg.Stealth || !CrowbarHeard(Player.Pos)) return new AlertPreview();
            return PreviewParts(new List<AlertPart> { new AlertPart { Lo = Cfg.AlertCrowbarLo, Hi = Cfg.AlertCrowbarHi, Source = AlertSource.Crowbar } });
        }


        public AlertPreview PreviewMissAlert()
        {
            if (!AlertShown) return new AlertPreview();
            return PreviewParts(new List<AlertPart> { new AlertPart { Lo = Cfg.AlertMissLo, Hi = Cfg.AlertMissHi, Source = AlertSource.Miss } });
        }


        private AlertPreview PreviewWeighted(int source, KeyValuePair<int, long>[] amounts)
        {
            var v = new AlertPreview { From = AlertLevel, SuspectDen = 1, FullDen = 1 };
            if (!AlertShown) return v;
            v.Shown = true;
            int lo = amounts[0].Key, hi = amounts[amounts.Length - 1].Key;
            v.Lo = AlertLevel + lo; v.Hi = AlertLevel + hi;
            v.Parts = new List<AlertPart> { new AlertPart { Lo = lo, Hi = hi, Source = source } };
            long sus = 0, full = 0;
            foreach (var kv in amounts)
            {
                int after = AlertLevel + kv.Key;
                if (after >= Cfg.AlertBarMax) full += kv.Value;
                if (AlertLevel < Cfg.AlertSuspectAt && after >= Cfg.AlertSuspectAt) sus += kv.Value;
            }
            v.SuspectNum = sus; v.SuspectDen = 100; Reduce(ref v.SuspectNum, ref v.SuspectDen);
            v.FullNum = full; v.FullDen = 100; Reduce(ref v.FullNum, ref v.FullDen);
            return v;
        }


        public AlertPreview PreviewParts(List<AlertPart> parts)
        {
            var v = new AlertPreview { From = AlertLevel, Parts = parts, SuspectDen = 1, FullDen = 1 };
            if (parts == null || parts.Count == 0 || !AlertShown) return v;
            v.Shown = true;

            var dist = new Dictionary<int, long> { { 0, 1 } };
            long den = 1;
            foreach (AlertPart p in parts)
            {
                var next = new Dictionary<int, long>();
                foreach (var kv in dist)
                    for (int x = p.Lo; x <= p.Hi; x++)
                    {
                        long c;
                        next.TryGetValue(kv.Key + x, out c);
                        next[kv.Key + x] = c + kv.Value;
                    }
                dist = next;
                den *= Math.Max(1, p.Hi - p.Lo + 1);
                v.Lo += p.Lo; v.Hi += p.Hi;
                if (p.Source == AlertSource.Near && p.Stop) { v.NearLo += p.Lo; v.NearHi += p.Hi; v.AnyNear = true; }
                if (p.Source == AlertSource.Near && !p.Stop) v.AnyPass = true;
            }
            v.Lo += AlertLevel; v.Hi += AlertLevel;
            long sus = 0, full = 0;
            foreach (var kv in dist)
            {
                int after = AlertLevel + kv.Key;
                if (after >= Cfg.AlertBarMax) full += kv.Value;
                else if (AlertLevel < Cfg.AlertSuspectAt && after >= Cfg.AlertSuspectAt) sus += kv.Value;
            }
            if (AlertLevel < Cfg.AlertSuspectAt) sus += full;
            v.SuspectNum = sus; v.SuspectDen = den; Reduce(ref v.SuspectNum, ref v.SuspectDen);
            v.FullNum = full; v.FullDen = den; Reduce(ref v.FullNum, ref v.FullDen);
            return v;
        }

        private static void Reduce(ref long num, ref long den)
        {
            if (num == 0) { den = 1; return; }
            long a = num, b = den;
            while (b != 0) { long t = a % b; a = b; b = t; }
            num /= a; den /= a;
        }




        private void Dispatch()
        {
            if (InvestigatorId >= 0 && InvestigatorBusy()) return;
            Unit u = NearestUnaware(-1, true);
            if (u == null) return;
            Unit t = AllyNear(u.Pos);
            InvestigatorId = u.Id;
            InvestigateFixed = false;
            InvestigateTarget = t.Pos;
            InvestigatePath = null;
            InvestigateIdx = 0;
            InvestigateStage = 0;
            _investigateBlocked = 0;
            _investigateFacing = u.Facing;
            u.HasNextFacing = false;
            u.Intent = new Intent { Kind = IntentKind.Investigate, Dest = u.Pos, TargetId = t.Id };
            Emit(EventType.InvestigateStart, u.Id, 0, 0, u.Pos, InvestigateTarget);
        }


        private bool InvestigatorBusy()
        {
            Unit u = Find(InvestigatorId);
            return u != null && !u.Down && u.Mood == Mood.Unaware;
        }


        private void FixInvestigation()
        {
            if (InvestigatorId < 0 || InvestigateFixed) return;
            Unit u = Find(InvestigatorId);
            if (u == null || u.Down || u.Mood != Mood.Unaware) { EndInvestigation(0); return; }
            InvestigateTarget = AllyNear(u.Pos).Pos;
            InvestigateFixed = true;
            InvestigatePath = WallPath(u.Pos, InvestigateTarget);
            InvestigateIdx = 0;
            Emit(EventType.InvestigateStart, u.Id, 1, 0, u.Pos, InvestigateTarget);
        }


        private List<Pos> WallPath(Pos a, Pos b)
        {
            var path = new List<Pos>();
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(a, p => ClosedDoorAt(p) || AlarmBlocks(p), 9999, parent);
            int bi = Grid.Index(b);
            if (b == a || dist[bi] < 0) { path.Add(a); return path; }
            int ai = Grid.Index(a);
            for (int i = bi; i != ai && path.Count <= Grid.Count; i = parent[i]) path.Add(Grid.At(i));
            path.Add(a);
            path.Reverse();
            return path;
        }


        private void EndInvestigation(int done)
        {
            if (InvestigatorId < 0) return;
            Unit u = Find(InvestigatorId);
            Emit(EventType.InvestigateEnd, InvestigatorId, 0, done, u != null ? u.Pos : RoomEventPos, u != null ? u.Pos : RoomEventPos);
            if (u != null && done == 1 && u.Mood == Mood.Unaware) u.Facing = _investigateFacing;
            InvestigatorId = -1;
            InvestigatePath = null;
            InvestigateFixed = false;
        }


        private bool Investigating(Unit u)
        {
            if (!Examining(u.Id)) return false;
            if (u.Down || u.Mood != Mood.Unaware)
            {
                if (u.Id == InvestigatorId) EndInvestigation(0);
                EndCasingWalk(u.Id, false);
                return false;
            }
            return true;
        }


        private void PlanInvestigate(Unit u)
        {
            LookWalk w = CasingWalkOf(u.Id);
            if (w != null) { PlanCasingWalk(u, w); return; }
            u.HasNextFacing = false;
            List<Pos> s = InvestigateSchedule();
            u.Intent = new Intent { Kind = IntentKind.Investigate, Dest = s.Count > 0 ? s[0] : u.Pos, TargetId = AllyNear(u.Pos).Id };
        }


        private void ActInvestigate(Unit u)
        {
            LookWalk c = CasingWalkOf(u.Id);
            if (c != null) { ActCasingWalk(u, c); return; }
            if (!InvestigateFixed) FixInvestigation();
            if (InvestigatorId != u.Id || InvestigatePath == null) return;
            var w = new LookWalk { UnitId = u.Id, Path = InvestigatePath, Idx = InvestigateIdx, Stage = InvestigateStage, Blocked = _investigateBlocked, Facing = _investigateFacing };
            WalkEnd end = StepWalk(u, w);
            if (end != WalkEnd.Going) { EndInvestigation(end == WalkEnd.Back ? 1 : 0); return; }
            if (InvestigatorId != u.Id) return;
            InvestigatePath = w.Path; InvestigateIdx = w.Idx; InvestigateStage = w.Stage; _investigateBlocked = w.Blocked;
        }

        private enum WalkEnd { Going, Back, Dropped }






        private WalkEnd StepWalk(Unit u, LookWalk w)
        {
            if (w.Stage == 1)
            {

                w.Stage = 2; w.Blocked = 0;
                return w.Idx <= 0 ? WalkEnd.Back : WalkEnd.Going;
            }
            int dir = w.Stage == 0 ? 1 : -1;
            Pos start = u.Pos;
            int steps = 0;
            Unit spotted = null;
            bool blocked = false;
            while (steps < Cfg.InvestigateCells)
            {
                int ni = w.Idx + dir;
                if (ni < 0 || ni >= w.Path.Count) break;
                Pos next = w.Path[ni];
#if !NR_RELEASE
                if (AllyAt(next) && DevSpotFix < 0) { blocked = true; break; }
#endif
                if (AllyAt(next)) { u.Facing = DirUtil.Toward(u.Pos, next, u.Facing); spotted = AllyNear(next); break; }
                if (IsOccupied(next) || !Grid.Walkable(next)) { blocked = true; break; }
                u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                u.Pos = next;
                w.Idx = ni;
                steps++;
                if ((spotted = SeenAlly(u, false)) != null) break;
            }
            if (steps > 0)
            {
                Emit(EventType.Moved, u.Id, 0, steps, start, u.Pos);
                AfterEnemyMove(u);
            }
            if (spotted != null && !IsOver && !u.Down && u.Mood == Mood.Unaware) { Alert(u, spotted); Warn(u); return WalkEnd.Dropped; }
            if (u.Down || u.Mood != Mood.Unaware) return WalkEnd.Dropped;
            if (w.Stage == 0)
            {
                if (w.Idx >= w.Path.Count - 1 || blocked)
                {

                    w.Stage = 1;

                    if (w.Idx < w.Path.Count - 1) w.Path = w.Path.GetRange(0, w.Idx + 1);
                }
                return WalkEnd.Going;
            }
            if (w.Idx <= 0) return WalkEnd.Back;
            if (blocked && steps == 0 && ++w.Blocked >= 2) return WalkEnd.Back;
            if (steps > 0) w.Blocked = 0;
            return WalkEnd.Going;
        }





        public List<Pos> InvestigateSchedule()
        {
            Unit u = Find(InvestigatorId);
            if (u == null || u.Down || u.Mood != Mood.Unaware) return new List<Pos>();
            List<Pos> path = InvestigateFixed ? InvestigatePath : WallPath(u.Pos, AllyNear(u.Pos).Pos);
            return WalkSchedule(path, InvestigateFixed ? InvestigateIdx : 0, InvestigateFixed ? InvestigateStage : 0);
        }


        public List<Pos> WalkSchedule(List<Pos> path, int idx, int stage)
        {
            var list = new List<Pos>();
            if (path == null || path.Count == 0) return list;
            int n = Math.Max(1, Cfg.InvestigateCells);
            for (int guard = 0; guard < 200; guard++)
            {
                if (stage == 1) { list.Add(path[idx]); stage = 2; continue; }
                if (stage == 0)
                {
                    idx = Math.Min(path.Count - 1, idx + n);
                    list.Add(path[idx]);
                    if (idx >= path.Count - 1) stage = 1;
                    continue;
                }
                if (idx <= 0) break;
                idx = Math.Max(0, idx - n);
                list.Add(path[idx]);
                if (idx <= 0) break;
            }
            return list;
        }


        public List<Pos> InvestigateRoute()
        {
            Unit u = Find(InvestigatorId);
            if (u == null || u.Down || u.Mood != Mood.Unaware) return null;
            return InvestigateFixed ? InvestigatePath : WallPath(u.Pos, AllyNear(u.Pos).Pos);
        }
    }
}
