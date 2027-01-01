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

        internal PierceRule Pierce;
        public int Layers;

        public int All;

        public int Range;

        public double Theta;

        public double P0;

        public int CoverCut;

        public int Cover;
        public Pos CoverCell;

        public CoverShot Geo;

        public int P;

        internal int Through;

        public int Dodge;

        public int Chance;

        internal HitOdds Odds { get { return new HitOdds { A = P, G = Dodge, P = Chance }; } }

        public double Aim;




        public bool Pellet;
        public double Cap;




        public double Muzzle;



        public double BX { get { return Battle.MuzzleAt(Stand.X, From.X); } }
        public double BY { get { return Battle.MuzzleAt(Stand.Y, From.Y); } }

        public double OX { get { return BX + Muzzle * Math.Cos(Aim); } }
        public double OY { get { return BY + Muzzle * Math.Sin(Aim); } }
    }


    public struct BulletEnd
    {
        public ShotOutcome Kind;

        public bool PinsCover { get { return Victim == null && (Stuck || Kind == ShotOutcome.Cover); } }

        public Unit Victim;

        public Unit BlockedBy;

        public BodyPart On;

        public List<PierceStep> Pierced;

        public double Reach, EndX, EndY;

        public double High;
        public Pos Cell;

        public bool Stuck;

        public int DodgeRoll;
    }

    internal sealed class Flight
    {
        public ShotLine L;
        public double Dir, Cos, Sin;
        public ShotOutcome Fate;
        public int DodgeRoll = -1;

        public Heading Aimed;
        public double TargetT;
        public List<Touch> Ts;
        public double Reach = double.MaxValue;
        public Pos StopCell;
        public bool OnlyTarget;
    }

    internal struct Touch
    {
        public Unit U;
        public double T;
        public bool IsTarget;
        public double Top;
        public bool Box;
        public double Shade;
        public Pos CoverCell;
    }












    public sealed partial class Battle
    {




        internal List<Pos> BoxesCover(Unit shooter, WeaponSpec w, Pos stand, Pos at) { return IgnoresBoxes(shooter, w, stand, at) ? new List<Pos>() : CoverGeometry.BoxesBeside(Grid, at); }

        private bool IgnoresBoxes(Unit shooter, WeaponSpec w, Pos stand, Pos at)
        {
            if (CrossIgnoresBoxes(shooter, stand, at)) return true;
            if (ElitePierces(shooter)) return true;
            if (CalibratedFor(shooter, w, UnitAt(at))) return true;
            if (SharedSightOn(shooter, w, at)) return true;
            if (w != null && w.ThroughCover) return true;
            if (shooter != null && Lines.Has(Stat.Boxes) && StatLines.Add(Stat.Boxes, new StatAsk(this, Ways.Gun, shooter, UnitAt(at)) { W = w, Stand = stand, At = at }) > 0) return true;
            return shooter != null && w != null && w.PartFx.StillThroughCover && stand == shooter.Pos && shooter.WalkedRound != Round;
        }





        private bool SharedSightOn(Unit shooter, WeaponSpec w, Pos at)
        {
            if (shooter == null || !shooter.IsAlly || w == null || !w.PartFx.SharedSight) return false;
            foreach (Unit a in Units)
                if (a != shooter && a.IsAlly && !a.Down && !a.Escaped && a.Pos != at && CanSee(a.Pos, at)) return true;
            return false;
        }


        private int SharedAimFree(Unit by, WeaponSpec w)
        {
            foreach (Unit u in Units)
                if (!u.IsAlly && !u.Down && !u.Escaped && !u.Surrendered && (u.Mood == Mood.Hostile || (u.Mood == Mood.Unaware && u.Attitude == Attitude.Hostile)) && SharedSightOn(by, w, u.Pos)) return 1;
            return 0;
        }


        internal bool SinglePull(WeaponSpec w)
        {
            FireModeDef d = ModeOf(w);
            return d.OnePull || (d.OnePullIfOne && w.ShotsPerAction == 1);
        }


        public bool CalibratedFor(Unit shooter, WeaponSpec w, Unit target)
        {
            if (shooter == null || !shooter.IsAlly || w == null || (w.Special & GunSpecial.Calibrate) == 0) return false;
            if (target == null || shooter.CalibratedId != target.Id || shooter.CalibratedGun != w.Id) return false;
            return SinglePull(w) || (w.PartFx.TripleCalibrated && ModeOf(w).PartCalibrates);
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

            public int CoverCut { get { return Math.Max(0, OpenBare - Open); } }

            public int Spill;

            public int All, Rmax;

            public double Body, P0, Dodge;
            public CoverShot Geo;
        }







        private HitCalc HitCalcFor(Unit shooter, Pos stand, Pos origin, WeaponSpec w, Unit target, Pos at, int layers, int all)
        {
            var h = new HitCalc();
            int range;
            ShotPartsFrom(shooter, stand, w, at, out range);
            double bx = MuzzleAt(stand.X, origin.X), by = MuzzleAt(stand.Y, origin.Y);
            double dx = at.X - bx, dy = at.Y - by, d = Math.Max(0.5, Math.Sqrt(dx * dx + dy * dy));
            double hw = Ballistics.HalfWidth(Cfg);
            h.Rmax = RangeMaxFor(shooter, w);
            h.All = all;
            Unit tu = UnitAt(at);
            int late = StatLines.Late(Stat.Hit, new StatAsk(this, Ways.Gun, shooter, tu) { W = w, Stand = stand, At = at });
            if (!Ballistics.Uses(w))
            {
                h.Raw = h.RawOpen = AimedHit(Cfg, w.HitPct, layers) - range + all + late;
                h.Body = h.P0 = Math.Max(0, Math.Min(100, h.Raw));
                h.Open = h.OpenBare = h.Raw;
                h.Dodge = DodgeOf(w, stand, tu, at, layers);
                if (h.Dodge != 0) h.Raw = h.RawOpen = (int)Math.Round(h.Body - h.Dodge);
                return h;
            }
            h.P0 = Ballistics.BaseHitRaw(Cfg, Math.Max(0, w.HitPct + h.All), layers, h.Rmax, w.FalloffPerCell, d);
            if (late != 0) h.P0 = Math.Max(0.0, h.P0 + late);
            h.Body = Math.Min(100.0, h.P0);
            h.Dodge = DodgeOf(w, stand, tu, at, layers);
            int least = (shooter == null || shooter.IsAlly ? ModeOf(w) : FireModes.OwnOf(w.ModeNow) ?? ModeOf(w)).MinSpreadOf(Cfg);
            if (least > 0)
            {

                h.P0 = Math.Min(h.P0, 100.0 * Math.Atan(hw / d) / (least * Math.PI / 180.0));
                h.Body = Math.Min(100.0, h.P0);
            }
            BodyPart part = BodyParts.Aimed(this, shooter, w, tu).Part;

            if (part != BodyPart.None && !CoverGeometry.Shows(Cfg, Grid, ClosedDoorAt, bx, by, at, SizeOf(target), IgnoresBoxes(shooter, w, stand, at), part)) part = BodyPart.None;
            int neg = Math.Min(0, (int)Math.Round(h.Dodge));
            if (part != BodyPart.None)
            {
                h.P0 = Math.Max(h.P0, Cfg.HitMin + neg);
                h.Body = Math.Min(100.0, h.P0);
            }
            h.RawOpen = (int)Math.Round(h.Body - h.Dodge);
            h.Geo = BodyCover(shooter, w, stand, origin, at, target, part == BodyPart.None ? h.P0 : h.P0 - neg, part);
            h.Raw = h.Geo.Any ? (int)Math.Round(h.Geo.Hit - h.Dodge) : h.RawOpen;
            h.OpenBare = (int)Math.Round(h.Body);
            h.Open = h.Geo.Any ? (int)Math.Round(h.Geo.Hit) : h.OpenBare;
            if (part == BodyPart.None) return h;
            int bare = (int)Math.Round(h.Geo.Bare);
            h.Spill = Math.Max(0, bare - Math.Min(100, h.OpenBare - neg));
            h.OpenBare += h.Spill;
            h.Open = h.OpenBare - (bare - (int)Math.Round(h.Geo.Hit));
            h.RawOpen = (int)Math.Round(h.OpenBare - h.Dodge);
            h.Raw = (int)Math.Round(h.Open - h.Dodge);
            return h;
        }




        private int HitParts(Unit shooter, Pos stand, WeaponSpec w, Unit target, Pos at, int layers, int m, out double body, out int cover, out int all, out int rmax)
        {
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, target, at, layers, m);
            body = h.Body; all = h.All; rmax = h.Rmax;
            cover = h.OpenBare - h.Open;
            return h.Raw;
        }


        private int CoverRow(Unit shooter, Pos stand, WeaponSpec w, Unit target, Pos at, int layers, int m)
        {
            if (!Ballistics.Uses(w)) return 0;
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, target, at, layers, m);
            return h.CoverCut;
        }




        private double CoverKeep(Unit shooter, Pos stand, WeaponSpec w, Unit target, Pos at, int layers, int m)
        {
            if (!Ballistics.Uses(w)) return 1.0;
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, target, at, layers, m);
            if (!h.Geo.Any || h.Geo.Bare <= 1e-9) return 1.0;
            return Math.Max(0.0, Math.Min(1.0, h.Geo.Hit / h.Geo.Bare));
        }





        private void SplitAtBody(Unit shooter, Pos stand, WeaponSpec w, Unit target, Pos at, int layers, int m, out int body, out bool capped, out int accuracyCut, out int aimCut)
        {
            Ballistics.DodgeParts(Cfg, w, Grid.RangeCells(stand, at), layers, out accuracyCut, out aimCut);
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, target, at, layers, m);
            body = (int)Math.Round(h.Body);
            capped = h.P0 > 100.0;
        }


        private ShotLine LineFor(Unit shooter, Pos stand, Pos origin, WeaponSpec w, Unit target, Pos at, int layers, int m)
        {
            var L = new ShotLine { Shooter = shooter, Target = target, Gun = w, Stand = stand, From = origin, At = at, Layers = layers, Real = Ballistics.Uses(w), Pierce = PierceRule.For(Cfg, UtilFx(shooter).Pierce, w) };
            HitCalc h = HitCalcFor(shooter, stand, origin, w, target, at, layers, m);
            L.P0 = h.P0; L.CoverCut = h.CoverCut; L.All = h.All; L.Range = h.Rmax; L.Geo = h.Geo;
            HitOdds o = OddsFor(shooter, h);
            L.P = o.A; L.Dodge = o.G; L.Chance = o.P;
            h.Dodge = 0;
            L.Through = OddsFor(shooter, h).A;
            L.Aim = Math.Atan2(at.Y - L.BY, at.X - L.BX);
            L.CoverCell = at;
            if (h.Geo.Any)
            {

                L.Cover = (int)Math.Round(h.Geo.Stuck);
                if (L.Cover > 0) L.CoverCell = h.Geo.StuckCell;
            }
            return L;
        }


        internal ShotLine YourLine(Hitter h, int hand, Unit target, int shotIndex, int extra, Pos origin, int pull = 0, bool lead = true) { return YourLine(h, h.By.Hands[hand], hand, target, shotIndex, extra, origin, pull, lead); }

        internal ShotLine YourLine(Hitter h, HeldItem g, int hand, Unit target, int shotIndex, int extra, Pos origin, int pull, bool lead)
        {
            WeaponSpec w = g.Weapon;
            int layers = lead && shotIndex == 0 && AimedAt(h.By, hand, target) ? AimLayersOf(h.By) : 0;
            ShotLine L = LineFor(h.By, h.By.Pos, origin, w, target, target.Pos, layers, StatLines.Add(Stat.Hit, AskYourShot(h, w, target, shotIndex, extra, pull)));
            L.OnlyTarget = OnlyHitsAim(h.By, w, g, shotIndex, pull);
            return L;
        }
        internal ShotLine YourLine(int hand, Unit target, int shotIndex, int extra, Pos origin, int pull = 0) { return YourLine(NowHitting, hand, target, shotIndex, extra, origin, pull); }


        private bool OnlyHitsAim(Unit by, WeaponSpec w, HeldItem g, int shotIndex, int pull)
        {
            return w.PartFx.OnlyTarget && (g != null ? PullOf(by, g, shotIndex, pull) : Math.Max(pull, shotIndex + 1)) <= 1;
        }


        internal ShotLine EnemyLine(Unit u, WeaponSpec w, Pos stand, Pos origin, Unit t, Pos at, int shotIndex, int pull = 0, bool sure = false)
        {
            ShotLine L = LineFor(u, stand, origin, w, t, at, 0, StatLines.Add(Stat.Hit, AskFoeShot(u, t, w, stand, at, shotIndex, pull)));
            L.OnlyTarget = OnlyHitsAim(u, w, u.Gun != null && u.Gun.Weapon == w ? u.Gun : u.Gun2 != null && u.Gun2.Weapon == w ? u.Gun2 : null, shotIndex, pull);
            if (sure) { L.P = L.Through = L.Chance = 100; L.Dodge = 0; }
            return L;
        }


        public ShotLine YourShotLine(int hand, Unit t, int shotIndex)
        {
            return YourLine(hand, t, shotIndex, 0, ShotOrigin(Player, Player.Pos, t.Pos));
        }


        public ShotLine EnemyShotLine(Unit u, Pos playerAt)
        {
            Pos from = ShotOrigin(u, u.Pos, playerAt, MovedAway(TargetFor(u), playerAt));
            return EnemyLine(u, u.Gun.Weapon, u.Pos, from, TargetFor(u), playerAt, 0);
        }


        private int BoxStickPct(Touch y) { return (int)Math.Round(100.0 * y.Shade / SizeOf(y.U).Crouch); }


        internal static ShotOutcome FateOf(ShotLine L, int r)
        {
            if (r < L.P) return ShotOutcome.Hit;
            if (r < L.P + L.Cover) return ShotOutcome.Cover;
            return ShotOutcome.Pass;
        }

        internal static double Wrap(double a)
        {
            while (a > Math.PI) a -= 2 * Math.PI;
            while (a < -Math.PI) a += 2 * Math.PI;
            return a;
        }


        private void BodyOf(ShotLine L, Unit u, out double x, out double y)
        {
            BodyCenter(PosOf(L, u), out x, out y);
        }


        internal List<Unit> LineCandidates(ShotLine L, double maxPhi)
        {
            var list = new List<Unit>();

            if (L.OnlyTarget && L.Pierce == null) return list;
            foreach (Unit u in Units)
            {
                if (u.Down || u == L.Shooter || (u == L.Target && !L.Pellet)) continue;
                double ux, uy;
                BodyOf(L, u, out ux, out uy);
                double vx = ux - L.OX, vy = uy - L.OY, D = Math.Sqrt(vx * vx + vy * vy);
                if (D < 1e-9) continue;
                double a = Wrap(Math.Atan2(vy, vx) - L.Aim);
                if (Math.Abs(a) > maxPhi + Math.Asin(Math.Min(1.0, SizeOf(u).Half / D)) + 1e-9) continue;
                list.Add(u);
            }
            return list;
        }


        private static Pos PosOf(ShotLine L, Unit u) { return L.Pellet && u == L.Target ? L.At : u.Pos; }


        internal Flight MakeFlight(ShotLine L, List<Unit> cands, Heading aimed, ShotOutcome fate, bool full)
        {
            var f = new Flight { L = L, Aimed = aimed, Fate = fate, Dir = L.Aim + aimed.Phi, Ts = new List<Touch>() };
            f.Cos = Math.Cos(f.Dir); f.Sin = Math.Sin(f.Dir);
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
                BodySize size = SizeOf(u);
                if (perp >= size.Half) continue;

                List<Pos> boxes = BoxesCover(L.Shooter, L.Gun, L.Stand, up);
                var x = new Touch { U = u, T = t, Top = size.Tall(boxes.Count > 0) };

                double first = double.PositiveInfinity;
                foreach (Pos box in boxes)
                {
                    double back, tb = CoverGeometry.BoxEntry(Cfg, box, L.OX, L.OY, f.Cos, f.Sin, out back);
                    if (tb < t && tb < first) { first = tb; x.Box = true; x.CoverCell = box; x.Shade = CoverGeometry.BoxShade(Cfg, Math.Min(back, t), t); }
                }
                f.Ts.Add(x);
                maxT = Math.Max(maxT, t);
            }
            if (fate != ShotOutcome.None && L.Target != null)
            {
                f.TargetT = (L.At.X - L.OX) * f.Cos + (L.At.Y - L.OY) * f.Sin;
                f.Ts.Add(new Touch { U = L.Target, T = f.TargetT, IsTarget = true, Top = SizeOf(L.Target).Tall(L.Geo.Crouch) });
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
            f.OnlyTarget = L.OnlyTarget;
            return f;
        }

        private BulletEnd EndAt(Flight f, ShotOutcome kind, Unit victim, double t, Pos cell)
        {
            if (t > 1e6) t = 0;
            return new BulletEnd { Kind = kind, Victim = victim, Reach = t, Cell = cell, EndX = f.L.OX + f.Cos * t, EndY = f.L.OY + f.Sin * t, High = ShotHeight.Upon(this, f, t) };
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




        internal void WalkLine(Flight f, int k, double weight, LineDice dice, Action<double, BulletEnd> leaf)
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
                        if (g > 0 && dice != null)
                        {
                            f.DodgeRoll = dice.DodgeRoll();
                            dodged = f.DodgeRoll < g;
#if !NR_RELEASE
                            DevTape.Roll(this, TapeKind.Dodge, g, 100, dodged, f.L.Target);
#endif
                        }
                        else if (g > 0)
                        {
                            f.Fate = ShotOutcome.Dodge;
                            WalkLine(f, k + 1, weight * g / 100.0, null, leaf);
                            f.Fate = ShotOutcome.Hit;
                            weight *= (100 - g) / 100.0;
                        }
                        if (!dodged) { Land(f, k, ShotOutcome.Hit, x.U, null, x.T, f.L.At, weight, dice, leaf); return; }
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
                double high = ShotHeight.Upon(this, f, x.T);
                if (high < 0 || high > x.Top) continue;
                if (x.Box && high < x.Shade)
                {
                    BulletEnd e = CoverEnd(f, before ? ShotOutcome.BlockedCover : missKind, x.CoverCell);
                    e.Stuck = true;
                    if (before) e.BlockedBy = x.U;
                    leaf(weight, e);
                    return;
                }
                if (IsComrade(f.L.Shooter, x.U) && Cfg.AllyDodgePct > 0)
                {
                    int pct = Math.Min(100, Cfg.AllyDodgePct);
                    if (dice != null) { if (dice.ComradeDodges(pct)) continue; }
                    else
                    {
                        WalkLine(f, k + 1, weight * pct / 100.0, null, leaf);
                        weight *= (100 - pct) / 100.0;
                        if (weight <= 0) return;
                    }
                }
                Land(f, k, before ? ShotOutcome.Blocked : missKind, x.U, before ? x.U : null, x.T, PosOf(f.L, x.U), weight, dice, leaf);
                return;
            }
            leaf(weight, EndAt(f, hasTarget ? missKind : ShotOutcome.Pass, null, f.Reach, f.StopCell));
        }





        internal void Land(Flight f, int k, ShotOutcome kind, Unit victim, Unit blocker, double t, Pos cell, double weight, LineDice dice, Action<double, BulletEnd> leaf)
        {
            BulletEnd e = EndAt(f, kind, victim, kind == ShotOutcome.Hit ? f.Aimed.At : t, cell);
            e.BlockedBy = blocker;
            if (kind == ShotOutcome.Hit) e.On = f.Aimed.On;
            PierceRule rule = f.L.Pierce;
            double got = 1.0;
            int damage = 100;
            for (int j = k + 1; rule != null && j < f.Ts.Count; j++)
            {
                Touch y = f.Ts[j];
                if (y.T > t + rule.Cells + 1e-9) break;
                if (y.IsTarget)
                {
                    if (f.Fate == ShotOutcome.Pass) continue;
                    if (f.Fate == ShotOutcome.Cover) break;
                }
                else if (y.T >= f.Reach) break;
                if (e.Pierced == null) e.Pierced = new List<PierceStep>();
                int nth = e.Pierced.Count + 1;
                damage = Math.Min(GunFields.MaxPct, damage * rule.DamagePct / 100);
                int own = (int)Math.Round(DodgeOf(f.L.Gun, f.L.Stand, y.U, y.U.Pos, 0));
                int pp = OddsFor(f.L.Shooter, f.L.Through - rule.HitLoss * nth, Math.Min(0, own)).A;

                if (!y.IsTarget && y.Box) pp = pp * (100 - Math.Max(0, Math.Min(100, BoxStickPct(y)))) / 100;
                if (rule.Dodge) pp = pp * (100 - PierceDodge(f.L, y.U, own)) / 100;
                bool hit = dice != null && dice.Pierces(pp);
                double q = dice != null ? hit ? 1 : 0 : Math.Max(0, Math.Min(100, pp)) / 100.0;
                got *= q;
                e.Pierced.Add(new PierceStep { U = y.U, Odds = got, DamagePct = damage });
                if (hit) { e.Reach = y.T; e.EndX = f.L.OX + f.Cos * y.T; e.EndY = f.L.OY + f.Sin * y.T; e.Cell = y.IsTarget ? f.L.At : y.U.Pos; }
                if (nth == rule.People || got <= 0) break;
                t = y.T;
            }
            leaf(weight, e);
        }


        private int PierceDodge(ShotLine L, Unit u, int own)
        {
            return Math.Max(0, Math.Min(100, IsComrade(L.Shooter, u) ? Cfg.AllyDodgePct : own));
        }


        private double DodgeOf(WeaponSpec w, Pos stand, Unit u, Pos at, int layers)
        {
            return DodgeTotal(u, Ballistics.CloseDodge(Cfg, w, Grid.RangeCells(stand, at), layers));
        }





        internal Func<double, Func<double, bool>> FrontStops(ShotLine L)
        {
            var ring = new RingDrop(this, L, false);
            List<Unit> cands = LineCandidates(L, ring.Span);
            if (cands.Count == 0) return null;
            return side =>
            {
                Flight f = MakeFlight(L, cands, ring.Toward(side, 0), ShotOutcome.Hit, false);
                bool front = false;
                Action<double, BulletEnd> leaf = (w, e) => { if (e.BlockedBy != null) front = true; };
                return up =>
                {
                    f.Aimed.High = up;
                    front = false;
                    WalkLine(f, 0, 1.0, null, leaf);
                    return front;
                };
            };
        }







        public double LineOdds(ShotLine L, Dictionary<int, double> others, Dictionary<int, double> blockers, Action<double, BulletEnd, PierceStep> pierce = null, double[] parts = null)
        {
            var ring = new RingDrop(this, L, false);
            List<Unit> cands = LineCandidates(L, ring.Span);
            double hit = 0;
            if (cands.Count == 0)
            {
                hit = L.P * (100 - L.Dodge) / 10000.0;
                if (parts != null) ring.Split(hit, parts);
                return hit;
            }
            EachWalk(L, ring, cands, (w, e) =>
                    {
                        if (e.Kind == ShotOutcome.Hit) { hit += w; if (parts != null) parts[(int)e.On] += w; }
                        else if (e.Victim != null && others != null) { double v; others.TryGetValue(e.Victim.Id, out v); others[e.Victim.Id] = v + w; }
                        if (e.Pierced != null)
                            foreach (PierceStep s in e.Pierced)
                            {
                                if (s.Odds <= 0) continue;
                                if (others != null) { double v; others.TryGetValue(s.U.Id, out v); others[s.U.Id] = v + w * s.Odds; }
                                if (pierce != null) pierce(w * s.Odds, e, s);
                            }
                        if (e.BlockedBy != null && blockers != null) { double v; blockers.TryGetValue(e.BlockedBy.Id, out v); blockers[e.BlockedBy.Id] = v + w; }
                    });
            return hit;
        }





        private int PierceOdds(ShotLine L, out int pct)
        {
            pct = 0;
            var pierced = new Dictionary<int, double>();
            double hit = LineOdds(L, null, null, (w, e, s) => { if (e.Kind == ShotOutcome.Hit) { double v; pierced.TryGetValue(s.U.Id, out v); pierced[s.U.Id] = v + w; } });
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
                chances[i] = Pct(h);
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
            return StrayList(keep);
        }


        public int PartChance(BandVictim v)
        {
            double[] parts = PartsOf(v.Line, v.Odds.A * (100 - v.Odds.G) / 10000.0);
            return parts == null ? 0 : Pct(parts[(int)v.Line.Geo.Aimed]);
        }


        internal double[] PartsOf(ShotLine L, double hit)
        {
            if (L.Geo.Aimed == BodyPart.None) return null;
            var parts = new double[BodyParts.All.Length];
            new RingDrop(this, L, false).Split(hit, parts);
            return parts;
        }


        private static int Pct(double odds) { return (int)Math.Round(odds * 100.0 + 1e-7, MidpointRounding.AwayFromZero); }


        private static List<StrayOdds> StrayList(Dictionary<int, double> keep)
        {
            var list = new List<StrayOdds>();
            foreach (KeyValuePair<int, double> kv in keep)
                list.Add(new StrayOdds { UnitId = kv.Key, Pct = Math.Max(1, (int)Math.Round((1.0 - kv.Value) * 100.0)) });
            list.Sort((a, b) => b.Pct != a.Pct ? b.Pct.CompareTo(a.Pct) : a.UnitId.CompareTo(b.UnitId));
            return list;
        }




        public List<StrayOdds> FoePierces(Unit u)
        {
            var keep = new Dictionary<int, double>();
            if (!GunPierces(u.Gun) && !GunPierces(u.Gun2)) return StrayList(keep);
            var all = new List<HitForecast>();
            foreach (RehearsedAttack a in FoeForecast(u)) all.AddRange(a.Hits);
            foreach (HitForecast h in all)
                if (h.Rule == AttackRules.FoePierceHit.Name && !keep.ContainsKey(h.OnId)) keep[h.OnId] = 1.0 - HitForecast.AnyOf(all.FindAll(o => o.OnId == h.OnId));
            return StrayList(keep);
        }

        private static bool GunPierces(HeldItem g) { return g != null && g.Weapon != null && g.Weapon.GunPierce != null; }


        internal void StampShot(BulletEnd e)
        {
            if (!RecordEvents || Events.Count == 0) return;
            BattleEvent ev = Events[Events.Count - 1];
            ev.Outcome = (int)e.Kind;
            PutEnd(ref ev, e);
            Events[Events.Count - 1] = ev;
        }


        internal static void PutEnd(ref BattleEvent ev, BulletEnd e)
        {
            ev.EndX = (int)Math.Round(e.EndX * 1000.0);
            ev.EndY = (int)Math.Round(e.EndY * 1000.0);
            ev.EndHigh = (int)Math.Round(e.High * 1000.0);
        }

    }
}
