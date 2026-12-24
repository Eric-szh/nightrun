using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public static class EnemyBand
    {

        public static bool Showing(Unit u)
        {
            return u != null && !u.IsAlly && !u.Down && u.Intent.Kind == IntentKind.Zone && u.Intent.Card == CardKind.GunBand;
        }


        public static List<Pos> Cells(Unit u)
        {
            if (u == null || u.Intent.Card != CardKind.GunBand || u.Cards == null || u.Cards.WindUpCells == null) return new List<Pos>();
            return new List<Pos>(u.Cards.WindUpCells);
        }


        public static int FullShots(RulesConfig c, WeaponSpec w)
        {
            return w.ShotsPerAction * c.Class(w.Kind).BandShotsMult;
        }





        public static List<Pos> Line(Battle b, Unit u, Pos at)
        {
            double angle = Math.Atan2(at.Y - u.Pos.Y, at.X - u.Pos.X);
            int oct = (int)Math.Round(angle / (Math.PI / 4));
            double snapped = oct * (Math.PI / 4);
            int fx = (int)Math.Round(Math.Cos(snapped)), fy = (int)Math.Round(Math.Sin(snapped));
            var side = new Pos(-fy, fx);
            var back = new Pos(fy, -fx);
            int want = Math.Max(1, b.Cfg.EnemyBandCells);
            int half = (want - 1) / 2;
            int plus = Run(b, u, at, side, want - 1), minus = Run(b, u, at, back, want - 1);
            int p = Math.Min(plus, want - 1 - half), m = Math.Min(minus, half);
            p = Math.Min(plus, want - 1 - m);
            m = Math.Min(minus, want - 1 - p);
            var rest = new List<Pos>();
            for (int i = 1; i <= p; i++) rest.Add(new Pos(at.X + side.X * i, at.Y + side.Y * i));
            for (int i = 1; i <= m; i++) rest.Add(new Pos(at.X + back.X * i, at.Y + back.Y * i));
            rest.Sort((x, y) =>
            {
                int d = Dist2(u.Pos, x).CompareTo(Dist2(u.Pos, y));
                return d != 0 ? d : b.Grid.Index(x).CompareTo(b.Grid.Index(y));
            });
            var cells = new List<Pos> { at };
            cells.AddRange(rest);
            return cells;
        }

        private static int Run(Battle b, Unit u, Pos at, Pos step, int max)
        {
            int n = 0;
            while (n < max && Fits(b, u, new Pos(at.X + step.X * (n + 1), at.Y + step.Y * (n + 1)))) n++;
            return n;
        }

        private static bool Fits(Battle b, Unit u, Pos c)
        {
            if (c == u.Pos || !b.Grid.InBounds(c)) return false;
            Terrain t = b.Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || b.ClosedDoorAt(c)) return false;
            return b.CanSee(b.ShotOrigin(u, u.Pos, c), c);
        }

        private static int Dist2(Pos a, Pos b) { int dx = a.X - b.X, dy = a.Y - b.Y; return dx * dx + dy * dy; }


        internal static bool Usable(Battle b, Unit u)
        {
            HeldItem g = u.Gun;
            if (g == null || g.Weapon == null || !g.Weapon.IsGun || g.Weapon.Shotgun || g.Weapon.Grenade || g.Jammed) return false;
            if (g.Loaded < FullShots(b.Cfg, g.Weapon)) return false;
            Pos at = b.TargetFor(u).Pos;
            return b.CanShoot(u, u.Pos, at) && Line(b, u, at).Count >= b.Cfg.Class(g.Weapon.Kind).BandMinCells;
        }


        internal static bool LockedThisRound(Battle b, CardState s)
        {
            return s != null && s.Drawn == (int)CardKind.GunBand && s.DrawnRound == b.Round && s.WindUp == 0 && s.WindUpRound == b.Round && s.WindUpCells != null;
        }

        internal static void Apply(Battle b, Unit u, HashSet<int> claimed)
        {
            CardState s = b.CardsOf(u);
            Unit p = b.TargetFor(u);
            if (!LockedThisRound(b, s))
            {
                s.WindUpCells = Line(b, u, p.Pos);
                s.WindUpAt = p.Pos;
                s.WindUpRound = b.Round;
            }
            u.Intent = new Intent { Kind = IntentKind.Zone, Card = CardKind.GunBand, From = u.Pos, PlanAt = s.WindUpAt, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
            u.Facing = DirUtil.Toward(u.Pos, s.WindUpAt, u.Facing);
            if (b.Grid.InBounds(u.Pos)) claimed.Add(b.Grid.Index(u.Pos));
        }




        internal static HashSet<int> AvoidFor(Battle b, Unit u)
        {
            if (u == null || u.IsAlly || !(u.Tier >= 1 || b.LeaderOf(u) != null)) return null;
            HashSet<int> set = null;
            foreach (Unit o in b.Units)
            {
                if (o == u || !Showing(o) || o.StunTurns > 0 || o.Cards == null || o.Cards.WindUpCells == null) continue;
                if (set == null) set = new HashSet<int>();
                foreach (Pos c in o.Cards.WindUpCells) set.Add(b.Grid.Index(c));
            }
            return set;
        }


        internal static void Mask(Battle b, Unit u, int[] dist)
        {
            HashSet<int> avoid = AvoidFor(b, u);
            if (avoid == null) return;
            bool any = false;
            for (int i = 0; i < dist.Length && !any; i++) any = dist[i] >= 0 && !avoid.Contains(i);
            if (!any) return;
            foreach (int i in avoid) dist[i] = -1;
        }


        internal static bool MustLeave(Battle b, Unit u, int[] dist)
        {
            return dist[b.Grid.Index(u.Pos)] < 0;
        }


        internal static int ShotsAt(Battle b, Unit u, Pos at)
        {
            if (u.Gun == null || u.Gun.Weapon == null) return 0;
            var fed = Fed(b, u);
            int i = fed.IndexOf(at);
            return i < 0 ? 0 : Split(Math.Min(FullShots(b.Cfg, u.Gun.Weapon), u.Gun.Loaded), fed.Count)[i];
        }

        private static List<Pos> Fed(Battle b, Unit u)
        {
            var fed = new List<Pos>();
            foreach (Pos c in Cells(u)) if (Fits(b, u, c)) fed.Add(c);
            return fed;
        }

        private static int[] Split(int total, int cells)
        {
            var per = new int[cells];
            for (int i = 0; i < cells; i++) per[i] = total / cells + (i < total % cells ? 1 : 0);
            return per;
        }





        internal static void Fire(Battle b, Unit u)
        {
            Unit t = b.TargetFor(u);
            HeldItem g = u.Gun;
            if (b.AttackStopped(AttackRules.FoeBand, u, t, Battle.CanFire(g), t.Pos)) return;
            List<Pos> fed = Fed(b, u);
            if (fed.Count == 0) { b.Emit(EventType.EnemyShotVoid, u.Id, t.Id, 0, u.Pos, t.Pos); return; }
            u.Facing = DirUtil.Toward(u.Pos, fed[0], u.Facing);
            b.ResolveAttack(AttackSpecs.FoeBand(b, u, Plan(b, u, fed), fed[0]));
        }


        private static BandPlan Plan(Battle b, Unit u, List<Pos> fed)
        {
            var plan = new BandPlan { Total = Math.Min(FullShots(b.Cfg, u.Gun.Weapon), u.Gun.Loaded) };
            int[] per = Split(plan.Total, fed.Count);
            foreach (Unit v in b.Units)
            {
                if (v == u || v.Down || !fed.Contains(v.Pos)) continue;
                plan.Victims.Add(new BandVictim { UnitId = v.Id, Cell = v.Pos, Shots = per[fed.IndexOf(v.Pos)], Odds = v.IsAlly ? b.EnemyShotOdds(u, v, u.Pos, v.Pos, 0) : b.AllyShotOdds(u, v, 0) });
            }
            var order = new List<int>();
            for (int i = 0; i < fed.Count; i++) order.Add(i);
            order.Sort((x, y) =>
            {
                int d = Dist2(u.Pos, fed[x]).CompareTo(Dist2(u.Pos, fed[y]));
                return d != 0 ? d : x.CompareTo(y);
            });
            foreach (int i in order) { plan.Fed.Add(fed[i]); plan.Shots.Add(per[i]); }
            return plan;
        }
    }
}
