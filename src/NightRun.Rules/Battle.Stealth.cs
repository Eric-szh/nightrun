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

        private List<Pos> _lastWalk;
        private int _lastWalkSkip = -1;

        internal List<Pos> WalkedJust { get { return _lastWalk; } }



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


        internal void HideBody(Unit t)
        {
            if (!Cfg.Stealth || _alertGrace >= 0 || _alertDowned || t.Pest) return;
            foreach (Unit u in Units) if (u != t && !u.IsAlly && !u.Pest && u.Down) return;
            WeaponSpec w = StruckState.GunOf(this, t);
            if (w != null && w.PartFx.HidesBody) _alertGrace = Math.Max(0, Cfg.AlertDownedGrace) + Cfg.HiddenBodyGrace;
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
            KeepSpill(mem.AlertSpill);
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
            m.AlertSpill = AlertSpill;
        }






        private int AlertSpill { get { return AlertSpillState.Of(States); } }

        private void KeepSpill(int units) { AlertSpillState.Keep(States, units); }


        private Unit AlertWho(int source) { return source == AlertSource.Clock || source == AlertSource.Missing || source == AlertSource.Gift ? Hero : Player; }

        private static Ways AlertWay(int source)
        {
            switch (source)
            {
                case AlertSource.Near: return Ways.AlertNear;
                case AlertSource.Crowbar:
                case AlertSource.Bash:
                case AlertSource.Switch: return Ways.AlertPry;
                case AlertSource.Miss:
                case AlertSource.Sniper:
                case AlertSource.Mate: return Ways.AlertMiss;
                case AlertSource.Junk:
                case AlertSource.Casing:
                case AlertSource.Laser:
                case AlertSource.Gift: return Ways.AlertLure;
                case AlertSource.Smoke: return Ways.AlertSmoke;
                case AlertSource.Missing: return Ways.AlertMissing;
                case AlertSource.Clock: return Ways.AlertClock;
                case AlertSource.Author: return Ways.AlertMod;
                default: throw new InvalidOperationException("没写这种来由归哪个场合：" + source);
            }
        }


        private long AlertUnits(int source, int amount, Unit who)
        {
            return amount <= 0 ? 0 : StatLines.Gain(Stat.AlertGain, new StatAsk(this, AlertWay(source), who, null), amount, StatLines.GainUnit);
        }


        private int AlertWhole(long units) { return (int)((AlertSpill + units) / StatLines.GainUnit); }


        public string AlertRateShown(int source, int amount)
        {
            return ((decimal)AlertUnits(source, amount, AlertWho(source)) / StatLines.GainUnit).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }


        public int AlertClockRise { get { return AlertWhole(AlertUnits(AlertSource.Clock, AlertClock, Hero)); } }


        private void RaiseAlert(int amount, bool soft, int source, int unitId)
        {
            if (AlertShown) RaiseAlert(AlertUnits(source, amount, AlertWho(source)), amount > 0, soft, source, unitId);
        }





        private void RaiseAlert(long units, bool meant, bool soft, int source, int unitId)
        {
            if (!AlertShown) return;
            int before = AlertLevel;
            int amount = AlertWhole(units);
            KeepSpill((int)((AlertSpill + units) % StatLines.GainUnit));
            if (amount == 0 && meant) return;
            if (soft) AlertSoft += amount; else AlertSolid += amount;

            Emit(EventType.AlertRose, unitId, source, amount, new Pos(Math.Min(AlertLevel, Cfg.AlertBarMax), AlertSoft), RoomEventPos);
            if (AlertLevel >= Cfg.AlertBarMax) { AlertFull(); return; }
            if (before < Cfg.AlertSuspectAt && AlertLevel >= Cfg.AlertSuspectAt) Dispatch();
        }





        internal void AuthorAlert(int lo, int hi, bool soft)
        {
            if (_rehearsal != null)
            {
                if (_rehearsal.AlertFrom < 0) { _rehearsal.AlertFrom = AlertLevel; _rehearsal.AlertFromSpill = AlertSpill; }
                long a = AlertUnits(AlertSource.Author, lo, Player), b = AlertUnits(AlertSource.Author, hi, Player);
                _rehearsal.AlertSlack += Math.Abs(b - a);
                int least = AlertLevel + AlertWhole(Math.Min(a, b)), most = AlertLevel + AlertWhole(Math.Min(a, b) + _rehearsal.AlertSlack);
                if (least < Cfg.AlertSuspectAt && most >= Cfg.AlertSuspectAt || least < Cfg.AlertBarMax && most >= Cfg.AlertBarMax) NoteChance();
                hi = lo;
                if (least >= Cfg.AlertBarMax) _rehearsal.AlertSlack = 0;
            }
            RaiseAlert(RollAlert(lo, hi), soft, AlertSource.Author, 0);
        }


        private int RollAlert(int lo, int hi)
        {
            if (hi <= lo) return lo;
            return lo + _alert.Next(hi - lo + 1);
        }


        private void AlertFull()
        {
            int back = Math.Max(0, AlertLevel - Cfg.AlertSuspectAt);
            int soft = Math.Min(back, AlertSoft);
            AlertSoft -= soft;
            AlertSolid = Math.Max(0, AlertSolid - (back - soft));
            Unit u = NearestUnaware(-1);
            if (u == null) { Tape?.Retake(this); return; }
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





        internal void AlertEndOfTurn()
        {
            AlertGraceSync();
            int tier = AlertTier;
            if (tier >= 2 || AnyoneDowned()) _alertDowned = true;
            if (AlertShown && tier == 1 && AlertSoft > 0 && FarFromAllUnaware())
            {
                int d = Math.Min(AlertSoft, Cfg.AlertSoftDecay);
                AlertSoft -= d;
                Emit(EventType.AlertFell, RoomUnit, 0, d, new Pos(AlertLevel, AlertSoft), RoomEventPos);
            }
            LookersSetOff();
        }


        private void LookersSetOff()
        {
            foreach (LookWalk w in CasingWalks) w.Wait = 0;
            FixInvestigation();
        }





        internal void AlertStartOfTurn()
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
                RaiseAlert(RollAlertOf(AlertSource.Clock), false, AlertSource.Clock, 0);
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
                if (InPlay(Units[i]) && !AllySight.Ignored(this, Units[i]) && !FarFromAllUnaware(Units[i].Pos)) return false;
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

            public KeyValuePair<int, long>[] Odds;

            internal Unit By;
        }



        private static AlertPart Span(int source, int lo, int hi) { return new AlertPart { Source = source, Lo = lo, Hi = hi }; }

        private static AlertPart Weighted(int source, params KeyValuePair<int, long>[] odds)
        {
            var p = new AlertPart { Source = source, Lo = int.MaxValue, Hi = int.MinValue, Odds = odds };
            foreach (var o in odds) { p.Lo = Math.Min(p.Lo, o.Key); p.Hi = Math.Max(p.Hi, o.Key); }
            return p;
        }

        private static KeyValuePair<int, long> Odd(int amount, long pct) { return new KeyValuePair<int, long>(amount, pct); }


        private AlertPart AlertOf(int source)
        {
            switch (source)
            {
                case AlertSource.Miss:
                case AlertSource.Mate: return Span(source, Cfg.AlertMissLo, Cfg.AlertMissHi);
                case AlertSource.Sniper: return Span(source, Cfg.QuietSniperAlertLo, Cfg.QuietSniperAlertHi);
                case AlertSource.Crowbar:
                case AlertSource.Bash:
                case AlertSource.Switch: return Span(source, Cfg.AlertCrowbarLo, Cfg.AlertCrowbarHi);
                case AlertSource.Smoke: return Span(source, Cfg.SmokeSeenLo, Cfg.SmokeSeenHi);
                case AlertSource.Laser: return Span(source, Cfg.LaserAlert, Cfg.LaserAlert);
                case AlertSource.Missing: return Span(source, Cfg.ChainMissLo, Cfg.ChainMissHi);
                case AlertSource.Clock: return Span(source, AlertClock, AlertClock);
                case AlertSource.Junk:
                {
                    long hi = Math.Max(0, Math.Min(100, Cfg.JunkAlertHiPct));
                    return Weighted(source, Odd(Cfg.JunkAlertHi, hi), Odd(Cfg.JunkAlertLo, 100 - hi));
                }
                case AlertSource.Casing:
                case AlertSource.Gift:
                {
                    long one = Math.Max(0, Math.Min(100, Cfg.CasingAlert1Pct));
                    long two = Math.Max(0, Math.Min(100 - one, Cfg.CasingAlert2Pct));
                    return Weighted(source, Odd(CasingAlertMin, one), Odd(CasingAlertMin + 1, two), Odd(CasingAlertMax, 100 - one - two));
                }
                default: throw new InvalidOperationException("没写这种来由涨几格：" + source);
            }
        }


        private int RollAlert(AlertPart p)
        {
            if (p.Odds == null) return RollAlert(p.Lo, p.Hi);
            long roll = _alert.Next(100), sum = 0;
            foreach (var o in p.Odds) if (roll < (sum += o.Value)) return o.Key;
            return p.Odds[p.Odds.Length - 1].Key;
        }

        internal int RollAlertOf(int source) { return RollAlert(AlertOf(source)); }


        private AlertPreview PreviewOf(int source)
        {
            return AlertShown ? PreviewParts(new List<AlertPart> { AlertOf(source) }) : new AlertPreview { From = AlertLevel, SuspectDen = 1, FullDen = 1 };
        }





        public List<AlertPart> MoveAlertParts(List<Pos> path, int skip = -1) { return MoveAlertParts(Player, path, skip); }


        public List<AlertPart> MoveAlertParts(Unit walker, List<Pos> path, int skip = -1)
        {
            var parts = new List<AlertPart>();
            if (!AlertShown || path == null || path.Count == 0 || AllySight.Ignored(this, walker)) return parts;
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
                    parts.Add(new AlertPart { Lo = (heavy ? Cfg.AlertNearHeavyLo : Cfg.AlertNearLo) / div, Hi = (heavy ? Cfg.AlertNearHeavyHi : Cfg.AlertNearHi) / div, UnitId = u.Id, Source = AlertSource.Near, Stop = true, By = walker });
                    continue;
                }
                for (int k = 0; k < path.Count; k++)
                    if (Grid.Within(path[k], u.Pos, Cfg.AlertPassRadius) && !InHood(path[k]))
                    {
                        parts.Add(new AlertPart { Lo = Cfg.AlertPassLo / div, Hi = Cfg.AlertPassHi / div, UnitId = u.Id, Source = AlertSource.Near, Stop = false, By = walker });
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
            long units = 0;
            foreach (AlertPart p in parts)
            {
                int rolled = RollAlert(p);
                sum += rolled;
                units += AlertUnits(p.Source, rolled, walker);
                if (p.Stop && who == 0) who = p.UnitId;
            }
            RaiseAlert(units, sum > 0, true, AlertSource.Near, who);
        }


        private void AlertAfterMiss()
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
            RaiseAlert(RollAlertOf(AlertSource.Miss), true, AlertSource.Miss, who);
        }




        private void CrowbarSound(Pos source)
        {
            int radius = CrowbarRadius(source);
            if (!Cfg.Stealth) { MakeNoise(Cfg.LockCrowbarNoise, source, NoiseKind.Crowbar); return; }
            if (radius <= 0) return;
            if (AnyoneCalmNear(source)) Emit(EventType.Noise, RoomUnit, NoiseKind.Crowbar, radius, source, source);
            if (!CrowbarHeard(source)) return;
            RaiseAlert(RollAlertOf(AlertSource.Crowbar), true, AlertSource.Crowbar, 0);
        }


        private int CrowbarRadius(Pos source) { return HoodRadius(source, Cfg.NoiseRadius(Cfg.LockCrowbarNoise)); }


        public bool CrowbarReaches(Pos source, Pos at)
        {
            int radius = CrowbarRadius(source);
            return radius > 0 && Hears(source, radius, at);
        }


        public bool CrowbarHeard(Pos source)
        {
            if (!AlertShown) return false;
            int radius = CrowbarRadius(source);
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
            return PreviewOf(AlertSource.Crowbar);
        }


        public AlertPreview CrowbarAlertAt(Door d) { return HasCrowbar && Grid.Adjacent(Player.Pos, d.Pos) ? PreviewCrowbarAlert() : new AlertPreview(); }


        public AlertPreview PreviewMissAlert()
        {
            if (!AlertShown) return new AlertPreview();
            return PreviewOf(AlertSource.Miss);
        }


        private static IEnumerable<KeyValuePair<int, long>> Amounts(AlertPart p)
        {
            if (p.Odds != null) { foreach (var o in p.Odds) yield return o; yield break; }
            for (int x = p.Lo; x <= p.Hi; x++) yield return Odd(x, 1);
        }


        public AlertPreview PreviewParts(List<AlertPart> parts) { return PreviewParts(parts, AlertLevel, AlertSpill, AlertShown); }


        private AlertPreview PreviewParts(List<AlertPart> parts, int level, int spill, bool shown)
        {
            var v = new AlertPreview { From = level, Parts = parts, SuspectDen = 1, FullDen = 1 };
            if (parts == null || parts.Count == 0 || !shown) return v;
            v.Shown = true;

            var dist = new Dictionary<long, long> { { 0, 1 } };
            long den = 1, lo = 0, hi = 0, nearLo = 0, nearHi = 0;
            foreach (AlertPart p in parts)
            {
                Unit who = p.By ?? AlertWho(p.Source);
                var next = new Dictionary<long, long>();
                long min = long.MaxValue, max = 0;
                foreach (var o in Amounts(p))
                {
                    long units = AlertUnits(p.Source, o.Key, who);
                    min = Math.Min(min, units); max = Math.Max(max, units);
                    foreach (var kv in dist)
                    {
                        long c;
                        next.TryGetValue(kv.Key + units, out c);
                        next[kv.Key + units] = c + kv.Value * o.Value;
                    }
                }
                dist = next;
                den *= p.Odds != null ? 100 : Math.Max(1, p.Hi - p.Lo + 1);
                lo += min; hi += max;
                if (p.Source == AlertSource.Near && p.Stop) { nearLo += min; nearHi += max; v.AnyNear = true; }
                if (p.Source == AlertSource.Near && !p.Stop) v.AnyPass = true;
            }
            v.Lo = level + (int)((spill + lo) / StatLines.GainUnit);
            v.Hi = level + (int)((spill + hi) / StatLines.GainUnit);
            v.NearLo = (int)((spill + nearLo) / StatLines.GainUnit);
            v.NearHi = (int)((spill + nearHi) / StatLines.GainUnit);
            if (v.Hi == level) v.Shown = false;
            long sus = 0, full = 0;
            foreach (var kv in dist)
            {
                int after = level + (int)((spill + kv.Key) / StatLines.GainUnit);
                if (after >= Cfg.AlertBarMax) full += kv.Value;
                else if (level < Cfg.AlertSuspectAt && after >= Cfg.AlertSuspectAt) sus += kv.Value;
            }
            if (level < Cfg.AlertSuspectAt) sus += full;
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


        internal bool InvestigatorBusy() { return StillLooks(Find(InvestigatorId)); }


        private void FixInvestigation()
        {
            if (InvestigatorId < 0 || InvestigateFixed) return;
            Unit u = Find(InvestigatorId);
            if (u == null || u.Down || u.Mood != Mood.Unaware) { EndInvestigation(0); return; }
            InvestigateTarget = AllyNear(u.Pos).Pos;
            InvestigateFixed = true;
            InvestigatePath = WallPath(u, InvestigateTarget);
            InvestigateIdx = 0;
            Emit(EventType.InvestigateStart, u.Id, 1, 0, u.Pos, InvestigateTarget);
        }


        private List<Pos> WallPath(Unit u, Pos b)
        {
            Pos a = u.Pos;
            var path = new List<Pos> { a };
            int[] parent = new int[Grid.Count];
            HashSet<Pos> shun = this.ShunnedBy(u, b);
            int[] dist = Grid.Flood(a, p => ClosedDoorAt(p) || AlarmBlocks(p) || p != b && shun != null && shun.Contains(p), 9999, parent);
            if (dist[Grid.Index(b)] > 0) path.AddRange(Grid.WayBack(parent, a, b));
            if (path.Count > 1 && shun != null && shun.Contains(b)) path.RemoveAt(path.Count - 1);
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
            Tape?.Retake(this);
        }


        internal bool Investigating(Unit u)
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


        internal void PlanInvestigate(Unit u)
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

            if (InvestigatorId != u.Id || !InvestigateFixed || InvestigatePath == null) return;
            var w = new LookWalk { UnitId = u.Id, Path = InvestigatePath, Idx = InvestigateIdx, Stage = InvestigateStage, Blocked = _investigateBlocked, Facing = _investigateFacing };
            WalkEnd end = StepWalk(u, w);
            if (end != WalkEnd.Going) { if (InvestigatorId == u.Id) EndInvestigation(end == WalkEnd.Back ? 1 : 0); return; }
            if (InvestigatorId != u.Id) return;
            InvestigatePath = w.Path; InvestigateIdx = w.Idx; InvestigateStage = w.Stage; _investigateBlocked = w.Blocked;
        }

        private enum WalkEnd { Going, Back, Dropped }






        private WalkEnd StepWalk(Unit u, LookWalk w)
        {
            if (w.Stage == 1)
            {

                if (w.Stay > 1 && ++w.Stood < w.Stay) return WalkEnd.Going;
                if (w.Done != 0 && AlertShown) RaiseAlert(RollAlertOf(w.Done), true, w.Done, u.Id);

                w.Stage = 2; w.Blocked = 0;
                return w.Idx <= 0 ? WalkEnd.Back : WalkEnd.Going;
            }
            int dir = w.Stage == 0 ? 1 : -1;
            Pos start = u.Pos;
            int steps = 0, seg = 0;
            Unit spotted = null;
            var walk = new BattleCtx(this, u) { Walk = Walks.Look };
            bool blocked = false;
            while (steps < Cfg.InvestigateCells)
            {
                int ni = w.Idx + dir;
                if (ni < 0 || ni >= w.Path.Count) break;
                Pos next = w.Path[ni];
#if !NR_RELEASE
                if (TellAt(next) != null && DevSpotFix < 0) { blocked = true; break; }
#endif
                Unit bump = TellAt(next);
                if (bump != null) { u.Facing = DirUtil.Toward(u.Pos, next, u.Facing); spotted = bump; break; }
                if (IsOccupied(next) || !Grid.Walkable(next)) { blocked = true; break; }
                u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                Pos prev = u.Pos;
                u.Pos = next;
                w.Idx = ni;
                steps++; seg++;
                if (StepOn(walk, prev, next, ref start, ref seg)) return u.Down || u.Mood != Mood.Unaware ? WalkEnd.Dropped : WalkEnd.Going;
                if ((spotted = SeenAlly(u, false)) != null) break;
            }
            if (steps > 0)
            {
                if (seg > 0) Emit(EventType.Moved, u.Id, 0, seg, start, u.Pos);
                AfterEnemyMove(u);
            }
            if (spotted != null && !IsOver && !u.Down && u.Mood == Mood.Unaware) { Alert(u, spotted); Warn(u); return WalkEnd.Dropped; }
            if (u.Down || u.Mood != Mood.Unaware) return WalkEnd.Dropped;
            if (w.Stage == 0)
            {
                if (w.Idx >= RouteOf(w).Count - 1 || blocked)
                {

                    w.Stage = 1;

                    if (w.Idx < w.Path.Count - 1) w.Path = w.Path.GetRange(0, w.Idx + 1);
                    if (w.About != 0 || w.Stay > 1) u.Facing = DirUtil.Toward(u.Pos, w.Spot, u.Facing);
                    if (w.Stay > 1 && !Grid.Adjacent(u.Pos, w.Spot)) { w.Stay = 1; w.Done = 0; }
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
            List<Pos> path = InvestigateFixed ? InvestigatePath : WallPath(u, AllyNear(u.Pos).Pos);
            return WalkSchedule(path, InvestigateFixed ? InvestigateIdx : 0, InvestigateFixed ? InvestigateStage : 0);
        }


        public List<Pos> WalkSchedule(List<Pos> path, int idx, int stage, int stay = 1, int stood = 0)
        {
            var list = new List<Pos>();
            if (path == null || path.Count == 0) return list;
            int n = Math.Max(1, Cfg.InvestigateCells);
            for (int guard = 0; guard < 200; guard++)
            {
                if (stage == 1) { for (int k = stood; k < Math.Max(1, stay); k++) list.Add(path[idx]); stage = 2; continue; }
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
            return InvestigateFixed ? InvestigatePath : WallPath(u, AllyNear(u.Pos).Pos);
        }
    }
}
