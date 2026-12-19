using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum ShotOutcome
    {
        None = 0,

        Hit = 1,

        Cover = 2,

        Dodge = 3,

        Pass = 4,

        Blocked = 5,

        BlockedCover = 6,
    }





    public struct ShotLine
    {
        public Unit Shooter;

        public Unit Target;
        public WeaponSpec Gun;

        public Pos Stand, From, At;

        public bool Real;

        public bool OnlyTarget;
        public int Layers;

        public int All;

        public int Range;

        public double Theta;



        public double Body;

        public int Cover;
        public Pos CoverCell;

        public CoverShot Geo;

        public int P;

        public int Dodge;

        public int Chance;

        public double Aim;




        public bool Pellet;
        public double Cap;




        public double Muzzle;



        public double BX { get { return From == Stand ? From.X : 0.5 * (From.X + Stand.X); } }
        public double BY { get { return From == Stand ? From.Y : 0.5 * (From.Y + Stand.Y); } }

        public double OX { get { return BX + Muzzle * Math.Cos(Aim); } }
        public double OY { get { return BY + Muzzle * Math.Sin(Aim); } }
    }


    public struct BulletEnd
    {
        public ShotOutcome Kind;

        public Unit Victim;

        public Unit BlockedBy;

        public Unit PierceAt;
        public bool PierceHit;

        public double Reach, EndX, EndY;
        public Pos Cell;

        public bool Stuck;

        public int DodgeRoll;
    }












    public sealed partial class Battle
    {
        private sealed class Flight
        {
            public ShotLine L;
            public double Dir, Cos, Sin;
            public ShotOutcome Fate;
            public int DodgeRoll = -1;
            public double TargetT;
            public List<Touch> Ts;
            public double Reach = double.MaxValue;
            public Pos StopCell;
            public bool Pierce;
            public bool OnlyTarget;
            public int PiercePct;
        }

        private struct Touch
        {
            public Unit U;
            public double T;
            public bool IsTarget;
            public bool Box;
            public Pos CoverCell;
        }




        private bool IgnoresBoxes(Unit shooter, WeaponSpec w, Pos stand, Pos at)
        {
            if (CrossIgnoresBoxes(shooter, stand, at)) return true;
            if (ElitePierces(shooter)) return true;
            if (CalibratedFor(shooter, w, UnitAt(at))) return true;
            return shooter != null && w != null && w.PartFx.StillThroughCover && stand == shooter.Pos && shooter.WalkedRound != Round;
        }


        public static bool SinglePull(WeaponSpec w)
        {
            FireMode m = w.ModeNow;
            return m == FireMode.Single || (m == FireMode.Burst && w.ShotsPerAction == 1);
        }


        public bool CalibratedFor(Unit shooter, WeaponSpec w, Unit target)
        {
            if (shooter == null || !shooter.IsAlly || w == null || (w.Special & GunSpecial.Calibrate) == 0) return false;
            if (target == null || shooter.CalibratedId != target.Id || shooter.CalibratedGun != w.Id) return false;
            return SinglePull(w) || (w.ModeNow == FireMode.Triple && w.PartFx.TripleCalibrated);
        }


        public bool IsCalibrated(Unit u)
        {
            if (u == null || u.IsAlly || u.Down) return false;
            foreach (Unit a in Units) if (a.IsAlly && a.CalibratedId == u.Id) return true;
            return false;
        }


        private struct HitCalc
        {

            public int Raw, RawOpen;

            public int Open, OpenBare;

            public int All, Rmax;

            public double Body, Theta, P0, Dodge;
            public CoverShot Geo;
        }






        private HitCalc HitCalcFor(Unit shooter, Pos stand, Pos origin, WeaponSpec w, Pos at, int layers, int m)
        {
            var h = new HitCalc();
            int range, cover, pain;
            int hit = ShotPartsFrom(shooter, stand, w, at, out range, out cover, out pain);
            double bx = origin == stand ? stand.X : 0.5 * (stand.X + origin.X), by = origin == stand ? stand.Y : 0.5 * (stand.Y + origin.Y);
            double dx = at.X - bx, dy = at.Y - by, d = Math.Max(0.5, Math.Sqrt(dx * dx + dy * dy));
            double hw = Ballistics.HalfWidth(Cfg);
            h.Rmax = RangeMaxFor(shooter, w);
            h.All = m - pain - (w.HitPct - hit);
            Unit tu = UnitAt(at);
            int blind = NightBlindAt(shooter, stand, at);
            if (!Ballistics.Uses(w))
            {
                h.Raw = h.RawOpen = hit + (AimedHit(Cfg, w.HitPct, layers) - w.HitPct) - range - pain + m - blind;
                h.Body = h.P0 = Math.Max(0, Math.Min(100, h.Raw));
                h.Open = h.OpenBare = h.Raw;
                h.Dodge = DodgeTotal(tu, 0);
                if (h.Dodge != 0) h.Raw = h.RawOpen = (int)Math.Round(h.Body - h.Dodge);
                h.Theta = h.Body > 0 ? Math.Min(Math.PI, 100.0 * Math.Atan(hw / d) / h.Body) : Math.PI;
                return h;
            }
            h.P0 = Ballistics.BaseHitRaw(Cfg, Math.Max(0, w.HitPct + h.All), layers, h.Rmax, w.FalloffPerCell, d);
            if (blind > 0) h.P0 = Math.Max(0.0, h.P0 - blind);
            h.Body = Math.Min(100.0, h.P0);
            h.Dodge = DodgeTotal(tu, Ballistics.DodgeAt(Cfg, w, Grid.RangeCells(stand, at), layers));
            h.Theta = h.P0 > 1e-9 ? Math.Min(Math.PI, 100.0 * Math.Atan(hw / d) / h.P0) : Math.PI;
            if (w.ModeNow == FireMode.Pour)
            {

                double floor = Cfg.PourMinSpreadDeg * Math.PI / 180.0;
                if (h.Theta < floor)
                {
                    h.Theta = floor;
                    h.P0 = Math.Min(h.P0, 100.0 * Math.Atan(hw / d) / floor);
                    h.Body = Math.Min(100.0, h.P0);
                }
            }
            h.RawOpen = (int)Math.Round(h.Body - h.Dodge);
            h.Geo = CoverGeometry.Solve(Cfg, Grid, ClosedDoorAt, bx, by, at, h.P0, IgnoresBoxes(shooter, w, stand, at));
            h.Raw = h.Geo.Any ? (int)Math.Round(h.Geo.Hit - h.Dodge) : h.RawOpen;
            h.OpenBare = (int)Math.Round(h.Body);
            h.Open = h.Geo.Any ? (int)Math.Round(h.Geo.Hit) : h.OpenBare;
            return h;
        }




        private int HitParts(Unit shooter, Pos stand, WeaponSpec w, Pos at, int layers, int m, out double body, out double theta, out int cover, out int all, out int rmax)
        {
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, at, layers, m);
            body = h.Body; theta = h.Theta; all = h.All; rmax = h.Rmax;
            cover = h.OpenBare - h.Open;
            return h.Raw;
        }


        private int CoverRow(Unit shooter, Pos stand, WeaponSpec w, Pos at, int layers, int m)
        {
            if (!Ballistics.Uses(w)) return 0;
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, at, layers, m);
            return Math.Max(0, h.OpenBare - h.Open);
        }




        private double CoverKeep(Unit shooter, Pos stand, WeaponSpec w, Pos at, int layers, int m)
        {
            if (!Ballistics.Uses(w)) return 1.0;
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, at, layers, m);
            if (!h.Geo.Any || h.Body <= 1e-9) return 1.0;
            return Math.Max(0.0, Math.Min(1.0, h.Geo.Hit / h.Body));
        }





        private void SplitAtBody(Unit shooter, Pos stand, WeaponSpec w, Pos at, int layers, int m, out int body, out int dodge, out bool capped, out int accuracyCut, out int aimCut)
        {
            Ballistics.DodgeParts(Cfg, w, Grid.RangeCells(stand, at), layers, out accuracyCut, out aimCut);
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, at, layers, m);
            body = (int)Math.Round(h.Body);
            dodge = (int)Math.Round(h.Dodge);
            capped = h.P0 > 100.0;
        }


        private ShotLine LineFor(Unit shooter, Pos stand, Pos origin, WeaponSpec w, Unit target, Pos at, int layers, int m)
        {
            var L = new ShotLine { Shooter = shooter, Target = target, Gun = w, Stand = stand, From = origin, At = at, Layers = layers, Real = Ballistics.Uses(w) };
            HitCalc h = HitCalcFor(shooter, stand, origin, w, at, layers, m);
            L.Body = h.Body; L.Theta = h.Theta; L.All = h.All; L.Range = h.Rmax; L.Geo = h.Geo;
            HitOdds o = OddsFor(shooter, h.Open, h.Dodge, target);
            L.P = o.A; L.Dodge = o.G; L.Chance = o.P;
            L.Aim = Math.Atan2(at.Y - L.BY, at.X - L.BX);
            L.CoverCell = at;
            if (h.Geo.Any)
            {

                L.Cover = (int)Math.Round(h.Geo.Stuck);
                if (L.Cover > 0) L.CoverCell = h.Geo.StuckCell;
                L.Body = L.P + L.Cover;
            }
            return L;
        }


        internal ShotLine YourLine(int hand, Unit target, int shotIndex, bool switched, Pos origin, int pull = 0)
        {
            WeaponSpec w = WeaponInHand(hand);
            int layers = AimedAt(hand, target) && shotIndex == 0 ? AimLayers : 0;
            ShotLine L = LineFor(ActingAlly, ActingAlly.Pos, origin, w, target, target.Pos, layers, YourM(w, target, shotIndex, switched && shotIndex > 0 ? Cfg.SweepSwitchPenalty : 0, pull));
            L.OnlyTarget = OnlyHitsAim(w, ActingAlly.Hands[hand], shotIndex, pull);
            return L;
        }


        private static bool OnlyHitsAim(WeaponSpec w, HeldItem g, int shotIndex, int pull)
        {
            return w.PartFx.OnlyTarget && (g != null ? PullOf(g, shotIndex, pull) : Math.Max(pull, shotIndex + 1)) <= 1;
        }


        private ShotLine EnemyLine(Unit u, WeaponSpec w, Pos stand, Pos origin, Unit t, Pos at, int shotIndex, int pull = 0)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return EnemyLineBase(u, w, stand, origin, t, at, shotIndex, pull);
            ShotLine outcome = EnemyLineBase(u, w, stand, origin, t, at, shotIndex, pull);
            NRD.CalibrationShot.After(u, ref outcome);
            return outcome;
        }

        private ShotLine EnemyLineBase(Unit u, WeaponSpec w, Pos stand, Pos origin, Unit t, Pos at, int shotIndex, int pull)
#endif
        {
            ShotLine L = LineFor(u, stand, origin, w, t, at, 0, t.IsAlly ? EnemyM(u, w, shotIndex, pull) : AllyM(u, w, shotIndex, pull));
            L.OnlyTarget = OnlyHitsAim(w, u.Gun != null && u.Gun.Weapon == w ? u.Gun : u.Gun2 != null && u.Gun2.Weapon == w ? u.Gun2 : null, shotIndex, pull);
            return L;
        }


        public ShotLine YourShotLine(int hand, Unit t, int shotIndex)
        {
            return YourLine(hand, t, shotIndex, false, ShotOrigin(ActingAlly, ActingAlly.Pos, t.Pos));
        }


        public ShotLine EnemyShotLine(Unit u, Pos playerAt)
        {
            Pos from = ShotOrigin(u, u.Pos, playerAt, MovedAway(TargetFor(u), playerAt));
            return EnemyLine(u, u.Gun.Weapon, u.Pos, from, TargetFor(u), playerAt, 0);
        }


        private int BoxStickPct { get { return (int)Math.Round(100.0 * Cfg.BoxHeight / Math.Max(1e-9, Cfg.CrouchHeight)); } }


        private static ShotOutcome FateOf(ShotLine L, int r)
        {
            if (r < L.P) return ShotOutcome.Hit;
            if (r < L.P + L.Cover) return ShotOutcome.Cover;
            return ShotOutcome.Pass;
        }






        public static double PhiOf(ShotLine L, int r, int side)
        {
            if (L.Geo.Any && r < L.Body)
            {



                CoverShot G = L.Geo;
                double u;
                if (r >= L.P && r < L.P + L.Cover)
                {
                    double qs = Math.Max(0, Math.Min(1, (r - L.P + 0.5) / L.Cover));
                    u = side > 0 ? G.StuckLo + qs * (G.StuckHi - G.StuckLo) : G.StuckHi - qs * (G.StuckHi - G.StuckLo);
                }
                else
                {
                    double k = r < L.P ? r : r - L.Cover, span = Math.Max(1e-9, L.Body - L.Cover);
                    double q = Math.Max(0, Math.Min(1, (k + 0.5) / span));
                    u = (G.HitLo + G.HitHi) / 2.0 + side * q * (G.HitHi - G.HitLo) / 2.0;
                }
                return Wrap(G.CAng - L.Aim) + Math.Atan2(u, G.Dist);
            }

            if (L.Geo.Any) return Wrap(L.Geo.CAng - L.Aim) + side * (r + 0.5) / 100.0 * L.Theta;
            if (r < L.P && L.P > L.Body) return side * (r + 0.5) / L.P * L.Body / 100.0 * L.Theta;
            return side * (r + 0.5) / 100.0 * L.Theta;
        }

        private static double Wrap(double a)
        {
            while (a > Math.PI) a -= 2 * Math.PI;
            while (a < -Math.PI) a += 2 * Math.PI;
            return a;
        }


        private static double PhiSpan(ShotLine L)
        {
            if (!L.Geo.Any) return L.Theta;
            CoverShot G = L.Geo;
            double a = Math.Abs(Wrap(G.CAng - L.Aim));
            double u = Math.Max(Math.Max(Math.Abs(G.HitLo), Math.Abs(G.HitHi)), Math.Max(Math.Abs(G.StuckLo), Math.Abs(G.StuckHi)));
            return Math.Max(a + L.Theta, a + Math.Atan2(u, G.Dist));
        }


        private void BodyOf(ShotLine L, Unit u, out double x, out double y)
        {
            CoverGeometry.BodyCenter(Cfg, Grid, ClosedDoorAt, PosOf(L, u), out x, out y);
        }


        private List<Unit> LineCandidates(ShotLine L, double maxPhi)
        {
            var list = new List<Unit>();

            if (L.OnlyTarget && !(L.Shooter != null && L.Shooter.IsAlly && UtilFx().Pierce)) return list;
            double hw = Ballistics.HalfWidth(Cfg);
            foreach (Unit u in Units)
            {
                if (u.Down || u == L.Shooter || (u == L.Target && !L.Pellet)) continue;
                double ux, uy;
                BodyOf(L, u, out ux, out uy);
                double vx = ux - L.OX, vy = uy - L.OY, D = Math.Sqrt(vx * vx + vy * vy);
                if (D < 1e-9) continue;
                double a = Math.Atan2(vy, vx) - L.Aim;
                while (a > Math.PI) a -= 2 * Math.PI;
                while (a < -Math.PI) a += 2 * Math.PI;
                if (Math.Abs(a) > maxPhi + Math.Asin(Math.Min(1.0, hw / D)) + 1e-9) continue;
                list.Add(u);
            }
            return list;
        }


        private static Pos PosOf(ShotLine L, Unit u) { return L.Pellet && u == L.Target ? L.At : u.Pos; }


        private Flight MakeFlight(ShotLine L, List<Unit> cands, double phi, ShotOutcome fate, bool full)
        {
            var f = new Flight { L = L, Fate = fate, Dir = L.Aim + phi, Ts = new List<Touch>() };
            f.Cos = Math.Cos(f.Dir); f.Sin = Math.Sin(f.Dir);
            double hw = Ballistics.HalfWidth(Cfg);
            double maxT = 0;
            foreach (Unit u in cands)
            {
                Pos up = PosOf(L, u);
                double bx, by;
                BodyOf(L, u, out bx, out by);
                double vx = bx - L.OX, vy = by - L.OY;
                double t = vx * f.Cos + vy * f.Sin;
                if (t <= 1e-9) continue;
                double perp = Math.Abs(-vx * f.Sin + vy * f.Cos);
                if (perp >= hw) continue;
                var x = new Touch { U = u, T = t };

                double first = double.PositiveInfinity;

                if (!IgnoresBoxes(L.Shooter, L.Gun, L.Stand, up))
                foreach (Pos box in CoverGeometry.BoxesBeside(Grid, up))
                {
                    double tb = CoverGeometry.BoxEntry(Cfg, box, L.OX, L.OY, f.Cos, f.Sin);
                    if (tb < t && tb < first) { first = tb; x.Box = true; x.CoverCell = box; }
                }
                f.Ts.Add(x);
                maxT = Math.Max(maxT, t);
            }
            if (fate != ShotOutcome.None && L.Target != null)
            {
                f.TargetT = (L.At.X - L.OX) * f.Cos + (L.At.Y - L.OY) * f.Sin;
                f.Ts.Add(new Touch { U = L.Target, T = f.TargetT, IsTarget = true });
            }
            f.Ts.Sort((p, q) => p.T.CompareTo(q.T));
            if (full || maxT > 0 || L.Cap > 0)
            {
                double len = L.Cap > 0 ? L.Cap : full ? Math.Sqrt(Grid.W * Grid.W + Grid.H * Grid.H) + 2 : maxT + 1;
                bool wall;
                double reach;
                List<Pos> cells = Grid.BulletRay(L.From, f.Dir, len, ClosedDoorAt, out wall, out reach, L.OX - L.From.X, L.OY - L.From.Y);
                f.Reach = wall || full || L.Cap > 0 ? reach : double.MaxValue;
                f.StopCell = cells.Count > 0 ? cells[cells.Count - 1] : L.From;
            }
            f.Pierce = L.Shooter != null && L.Shooter.IsAlly && UtilFx().Pierce && L.Gun != null && !L.Gun.Shotgun;
            f.PiercePct = ClampYou(L.P - Cfg.PierceHitPenalty);
            f.OnlyTarget = L.OnlyTarget;
            return f;
        }

        private BulletEnd EndAt(Flight f, ShotOutcome kind, Unit victim, double t, Pos cell)
        {
            if (t > 1e6) t = 0;
            return new BulletEnd { Kind = kind, Victim = victim, Reach = t, Cell = cell, EndX = f.L.OX + f.Cos * t, EndY = f.L.OY + f.Sin * t };
        }

        private double Along(Flight f, Pos c) { return (c.X - f.L.OX) * f.Cos + (c.Y - f.L.OY) * f.Sin; }





        private BulletEnd CoverEnd(Flight f, ShotOutcome kind, Pos cell)
        {
            double ox = f.L.OX, oy = f.L.OY, dx = f.Cos, dy = f.Sin;
            double t0 = double.NegativeInfinity, t1 = double.PositiveInfinity;
            bool miss = false;
            double[] o = { ox, oy }, d = { dx, dy }, c = { cell.X, cell.Y };
            for (int k = 0; k < 2 && !miss; k++)
            {
                if (Math.Abs(d[k]) < 1e-12) { if (Math.Abs(o[k] - c[k]) > 0.5) miss = true; continue; }
                double a = (c[k] - 0.5 - o[k]) / d[k], b = (c[k] + 0.5 - o[k]) / d[k];
                if (a > b) { double s = a; a = b; b = s; }
                t0 = Math.Max(t0, a); t1 = Math.Min(t1, b);
            }
            if (!miss && t0 <= t1 && t1 > 0)
            {
                double t = Math.Min(Math.Max(t0, 0) + 0.1, (Math.Max(t0, 0) + t1) / 2);
                return EndAt(f, kind, null, t, cell);
            }
            BulletEnd e = EndAt(f, kind, null, Along(f, cell), cell);
            e.EndX = Math.Max(cell.X - 0.4, Math.Min(cell.X + 0.4, e.EndX));
            e.EndY = Math.Max(cell.Y - 0.4, Math.Min(cell.Y + 0.4, e.EndY));
            return e;
        }




        private void WalkLine(Flight f, int k, double weight, bool live, Action<double, BulletEnd> leaf)
        {
            ShotOutcome missKind = f.Fate == ShotOutcome.Dodge ? ShotOutcome.Dodge : ShotOutcome.Pass;
            bool hasTarget = f.Fate != ShotOutcome.None;
            for (; k < f.Ts.Count; k++)
            {
                Touch x = f.Ts[k];
                if (x.IsTarget)
                {
                    if (f.Fate == ShotOutcome.Hit)
                    {
                        int g = f.L.Dodge;
                        bool dodged = false;
                        if (g > 0 && live)
                        {
                            f.DodgeRoll = _spread.Next(100);
#if !NR_RELEASE
                            if (DevForceFate == ShotOutcome.Dodge) f.DodgeRoll = 0;
                            else if (DevForceFate == ShotOutcome.Hit) f.DodgeRoll = 99;
#endif
                            dodged = f.DodgeRoll < g;
                        }
                        else if (g > 0)
                        {
                            f.Fate = ShotOutcome.Dodge;
                            WalkLine(f, k + 1, weight * g / 100.0, false, leaf);
                            f.Fate = ShotOutcome.Hit;
                            weight *= (100 - g) / 100.0;
                        }
                        if (!dodged) { Land(f, k, ShotOutcome.Hit, x.U, null, x.T, f.L.At, weight, live, leaf); return; }
                        f.Fate = ShotOutcome.Dodge;
                        missKind = ShotOutcome.Dodge;
                        continue;
                    }
                    if (f.Fate == ShotOutcome.Cover) { leaf(weight, CoverEnd(f, ShotOutcome.Cover, f.L.CoverCell)); return; }
                    continue;
                }
                if (f.OnlyTarget) continue;
                bool before = hasTarget && x.T < f.TargetT;
                if (x.T >= f.Reach)
                {
                    if (before && (f.Fate == ShotOutcome.Hit || f.Fate == ShotOutcome.Cover)) continue;
                    break;
                }
                if (x.Box)
                {
                    int pct = Math.Max(0, Math.Min(100, BoxStickPct));
                    BulletEnd e = CoverEnd(f, before ? ShotOutcome.BlockedCover : missKind, x.CoverCell);
                    e.Stuck = true;
                    if (before) e.BlockedBy = x.U;
                    if (live)
                    {
                        if (_spread.Percent(pct)) { leaf(weight, e); return; }
                    }
                    else
                    {
                        if (pct > 0) leaf(weight * pct / 100.0, e);
                        weight *= (100 - pct) / 100.0;
                        if (weight <= 0) return;
                    }
                }
                if (IsComrade(f.L.Shooter, x.U) && Cfg.AllyDodgePct > 0)
                {
                    int pct = Math.Min(100, Cfg.AllyDodgePct);
                    if (live) { if (_spread.Percent(pct)) continue; }
                    else
                    {
                        WalkLine(f, k + 1, weight * pct / 100.0, false, leaf);
                        weight *= (100 - pct) / 100.0;
                        if (weight <= 0) return;
                    }
                }
                Land(f, k, before ? ShotOutcome.Blocked : missKind, x.U, before ? x.U : null, x.T, PosOf(f.L, x.U), weight, live, leaf);
                return;
            }
            leaf(weight, EndAt(f, hasTarget ? missKind : ShotOutcome.Pass, null, f.Reach, f.StopCell));
        }


        private void Land(Flight f, int k, ShotOutcome kind, Unit victim, Unit blocker, double t, Pos cell, double weight, bool live, Action<double, BulletEnd> leaf)
        {
            BulletEnd e = EndAt(f, kind, victim, t, cell);
            e.BlockedBy = blocker;
            if (!f.Pierce) { leaf(weight, e); return; }
            for (int j = k + 1; j < f.Ts.Count; j++)
            {
                Touch y = f.Ts[j];
                if (y.T > t + Cfg.PierceCells + 1e-9) break;
                if (y.IsTarget)
                {
                    if (f.Fate == ShotOutcome.Pass) continue;
                    if (f.Fate == ShotOutcome.Cover) break;
                }
                else if (y.T >= f.Reach) break;
                e.PierceAt = y.U;
                BulletEnd hit = e;
                hit.PierceHit = true;
                hit.Reach = y.T; hit.EndX = f.L.OX + f.Cos * y.T; hit.EndY = f.L.OY + f.Sin * y.T; hit.Cell = y.IsTarget ? f.L.At : y.U.Pos;

                int pp = !y.IsTarget && y.Box ? f.PiercePct * (100 - Math.Max(0, Math.Min(100, BoxStickPct))) / 100 : f.PiercePct;
                if (live) { leaf(weight, _pierce.Percent(pp) ? hit : e); return; }
                double q = Math.Max(0, Math.Min(100, pp)) / 100.0;
                if (q > 0) leaf(weight * q, hit);
                if (q < 1) leaf(weight * (1 - q), e);
                return;
            }
            leaf(weight, e);
        }






        private bool FireBullet(ShotLine L, int shotIndex, AmmoKind rounds, out BulletEnd be, out int roll)
        {
            bool gone = L.Target.Down;
            roll = gone ? _spread.Next(100) : GunRoll(L.Shooter, L.P);
            be = FlyLive(L, roll, SideRoll(), gone);
            if (!gone && be.Kind == ShotOutcome.Hit) return true;
            MissedBullet(L, be, shotIndex, gone ? 0 : roll, gone ? 0 : L.P, rounds);
            return false;
        }


        private BulletEnd FlyLive(ShotLine L, int r, int side, bool gone)
        {
#if !NR_RELEASE
            if (DevForceFate != ShotOutcome.None && !gone) r = DevRollFor(L, r);
#endif
            double phi = PhiOf(L, r, side);
            Flight f = MakeFlight(L, LineCandidates(L, Math.Abs(phi)), phi, gone ? ShotOutcome.None : FateOf(L, r), true);
            BulletEnd res = default(BulletEnd);
            WalkLine(f, 0, 1.0, true, (w, e) => res = e);
            res.DodgeRoll = f.DodgeRoll;
            return res;
        }


        private int SideRoll() { return _spread.Next(2) == 0 ? 1 : -1; }





        public double LineOdds(ShotLine L, Dictionary<int, double> others, Dictionary<int, double> blockers, Dictionary<int, double> pierced = null)
        {
            List<Unit> cands = LineCandidates(L, PhiSpan(L));
            if (cands.Count == 0) return L.P * (100 - L.Dodge) / 10000.0;
            double hit = 0;
            const double w0 = 1.0 / 200.0;
            for (int s = -1; s <= 1; s += 2)
                for (int r = 0; r < 100; r++)
                {
                    Flight f = MakeFlight(L, cands, PhiOf(L, r, s), FateOf(L, r), false);
                    WalkLine(f, 0, w0, false, (w, e) =>
                    {
                        if (e.Kind == ShotOutcome.Hit) hit += w;
                        else if (e.Victim != null && others != null) { double v; others.TryGetValue(e.Victim.Id, out v); others[e.Victim.Id] = v + w; }
                        if (e.PierceHit && e.PierceAt != null && others != null) { double v; others.TryGetValue(e.PierceAt.Id, out v); others[e.PierceAt.Id] = v + w; }
                        if (e.Kind == ShotOutcome.Hit && e.PierceHit && e.PierceAt != null && pierced != null) { double v; pierced.TryGetValue(e.PierceAt.Id, out v); pierced[e.PierceAt.Id] = v + w; }
                        if (e.BlockedBy != null && blockers != null) { double v; blockers.TryGetValue(e.BlockedBy.Id, out v); blockers[e.BlockedBy.Id] = v + w; }
                    });
                }
            return hit;
        }





        private int PierceOdds(ShotLine L, out int pct)
        {
            pct = 0;
            var pierced = new Dictionary<int, double>();
            double hit = LineOdds(L, null, null, pierced);
            int id = -1;
            double best = 1e-12;
            foreach (KeyValuePair<int, double> kv in pierced)
                if (kv.Value > best + 1e-12 || (id >= 0 && Math.Abs(kv.Value - best) <= 1e-12 && kv.Key < id)) { best = kv.Value; id = kv.Key; }
            if (id < 0 || hit <= 1e-12) return -1;
            pct = Math.Max(1, (int)Math.Round(best / hit * 100.0));
            return id;
        }





        public List<StrayOdds> BulletOdds(ShotLine[] lines, out int[] chances, out int blockerId)
        {
            chances = new int[lines.Length];
            blockerId = -1;
            var keep = new Dictionary<int, double>();
            for (int i = 0; i < lines.Length; i++)
            {
                var others = new Dictionary<int, double>();
                var blockers = i == 0 ? new Dictionary<int, double>() : null;
                double h = LineOdds(lines[i], others, blockers);
                chances[i] = (int)Math.Round(h * 100.0 + 1e-7, MidpointRounding.AwayFromZero);
                foreach (KeyValuePair<int, double> kv in others)
                {
                    if (kv.Value <= 1e-12) continue;
                    double k;
                    if (!keep.TryGetValue(kv.Key, out k)) k = 1.0;
                    keep[kv.Key] = k * (1.0 - Math.Min(1.0, kv.Value));
                }
                if (blockers != null)
                {
                    double best = 1e-12;
                    foreach (KeyValuePair<int, double> kv in blockers)
                        if (kv.Value > best || (Math.Abs(kv.Value - best) < 1e-12 && kv.Key < blockerId)) { best = kv.Value; blockerId = kv.Key; }
                }
            }
            var list = new List<StrayOdds>();
            foreach (KeyValuePair<int, double> kv in keep)
                list.Add(new StrayOdds { UnitId = kv.Key, Pct = Math.Max(1, (int)Math.Round((1.0 - kv.Value) * 100.0)) });
            list.Sort((a, b) => b.Pct != a.Pct ? b.Pct.CompareTo(a.Pct) : a.UnitId.CompareTo(b.UnitId));
            return list;
        }


        internal void StampShot(BulletEnd e)
        {
            if (!RecordEvents || Events.Count == 0) return;
            BattleEvent ev = Events[Events.Count - 1];
            ev.Outcome = (int)e.Kind;
            ev.EndX = (int)Math.Round(e.EndX * 1000.0);
            ev.EndY = (int)Math.Round(e.EndY * 1000.0);
            Events[Events.Count - 1] = ev;
        }






        private void MissedBullet(ShotLine L, BulletEnd be, int shotIndex, int roll, int chance, AmmoKind rounds)
        {
            Unit shooter = L.Shooter;
            WeaponSpec w = L.Gun;
            int shooterId = shooter.IsAlly ? 0 : shooter.Id;
            Unit target = L.Target;
            Unit victim = be.Victim;
            Emit(shooter.IsAlly ? EventType.ShotMiss : EventType.EnemyShotMiss, shooterId, target.Id, shotIndex, L.From, be.Cell);
            if (be.Kind == ShotOutcome.Dodge) target.DodgesTaken++;
            StampRoll(roll, chance);
            StampShot(be);
            if (shooter.IsAlly) NoteBullet(L.From, be.EndX, be.EndY, be.PierceHit && be.PierceAt != null ? be.PierceAt.Id : victim != null ? victim.Id : -1);
            if (victim != null)
            {
                Emit(EventType.StrayHit, shooterId, victim.Id, shotIndex, L.From, victim.Pos);
                StampShot(be);
                BulletHurts(shooter, w, victim, rounds);
            }
            PierceDone(L, be, rounds);
        }


        private void BulletHurts(Unit shooter, WeaponSpec w, Unit victim, AmmoKind rounds)
        {
            if (shooter.IsAlly)
            {
                Stats.StrayHits++;
                int d = Grid.RangeCells(shooter.Pos, victim.Pos);
                StrayHurt(victim, w, rounds, d);
                OnPlayerAttacked(victim);
                NoteSuppressHit(victim);
            }
            else
            {
                if (victim.IsAlly) Stats.EnemyHits++;
                HurtBy(victim, EnemyGunRaw(shooter, w, Grid.RangeCells(shooter.Pos, victim.Pos)), WeaponClass.Gun, EnemyStrike(shooter, w), shooter);
            }
        }





        private void PierceDone(ShotLine L, BulletEnd be, AmmoKind rounds)
        {
            if (be.PierceAt == null) return;
            Unit from = be.Victim ?? L.Target;
            Unit v = be.PierceAt;
            Emit(EventType.Pierced, from.Id, v.Id, be.PierceHit ? 1 : 0, from.Pos, v.Pos);
            if (!be.PierceHit) return;
            int d = Grid.RangeCells(ActingAlly.Pos, v.Pos);
            WeaponSpec w = L.Gun;
            StrayHurt(v, w, rounds, d);
            OnPlayerAttacked(v);
            NoteSuppressHit(v);
        }
    }
}
