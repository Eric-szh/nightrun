using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public sealed partial class Battle
    {

        public static bool SnipeCandidate(Unit t) { return t != null && !t.IsAlly && !t.Down && (t.Mood == Mood.Hostile || t.Pest); }


        public int SnipeHandFor(Unit by, int prefer = -1)
        {
            if (HasSnipeGun(by, prefer)) return prefer;
            for (int h = 0; h < by.Hands.Length; h++) if (HasSnipeGun(by, h)) return h;
            return -1;
        }
        public int SnipeHandFor(int prefer = -1) { return SnipeHandFor(Player, prefer); }

        private bool HasSnipeGun(Unit by, int hand) { return HasWatchGun(by, hand) && by.Hands[hand].Weapon.PartFx.Snipe; }





        public bool PreviewSnipe(int hand, Unit t, out Pos cell, out ShotPreview shot)
        {
            cell = default(Pos);
            shot = default(ShotPreview);
            int h = SnipeHandFor(hand);
            if (h < 0 || !SnipeCandidate(t)) return false;
            if (t.StunTurns > 0 || PainStuck(t)) return false;

            Battle sim = Clone(1UL, true);
            Unit p = sim.Player, st = sim.Find(t.Id);
            if (st == null) return false;
            st.DodgesTaken = 0;
            if (!sim.Apply(BattleAction.Snipe(h, t.Id))) { p.Watching = true; p.WatchHand = h; p.WatchTarget = t.Id; WatchStance.Note(p, sim.Round); }
            List<Pos> cells = sim.SnipeCells(st, sim.SnipePath(st));
            SmokeCloud coming = sim.ComingSmoke(st);
            int best = sim.BestSnipeCell(p, st, cells, coming, out shot);
            if (best < 0) return false;
            cell = cells[best];
            if (ByPellets(p)) shot = sim.CardAt(p, st, cell, best > 0 ? coming : null);
            return true;
        }


        public List<Pos> SnipePath(Unit u) { return IntentDef.PathOf(this, u); }


        internal List<Pos> CellsOnWay(Unit u, Pos to) { return FloodPath(u, u.Pos, to, Grid.Count); }


        internal List<Pos> RunAhead(Unit u, Dir dir, int cells)
        {
            var ahead = new List<Pos>();
            Pos v = DirUtil.ToVec(dir);
            for (Pos c = u.Pos + v; ahead.Count < cells && Grid.Walkable(c) && !ClosedDoorAt(c) && !AlarmBlocks(c) && !BlockerAt(c); c = c + v)
            {
                ahead.Add(c);
                if (ArmedTrapFor(u, c) != null) break;
            }
            return ahead;
        }


        private List<Pos> FloodPath(Unit u, Pos from, Pos to, int budget)
        {
            if (from == to || !Grid.InBounds(to)) return null;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(from, this.WallsFor(u, _occupied), Math.Max(budget, 1), parent);
            int ti = Grid.Index(to), start = Grid.Index(from);
            if (dist[ti] <= 0) return null;
            var path = new List<Pos>();
            for (int i = ti; i != start && path.Count <= Grid.Count; i = parent[i]) path.Add(Grid.At(i));
            path.Reverse();
            return path;
        }





        private int BestSnipeCell(Unit p, Unit u, List<Pos> cells, SmokeCloud coming, out ShotPreview shot)
        {
            shot = default(ShotPreview);
            int best = -1;
            double bestScore = -1;
            Pos keep = u.Pos;
            try
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    if (i == 1 && coming != null) Smoke.Add(coming);
                    u.Pos = cells[i];
                    if (!WatchTriggers(p, u, true, true)) continue;
                    ShotPreview v = default(ShotPreview);
                    double score;
                    if (ByPellets(p)) score = SnipePellets(p, u);
                    else
                    {
                        v = GunCardNow(new Hitter(p, 0), p.WatchHand, u, Penalty(p));
                        score = v.Shots == 0 ? -1 : v.Chance;
                    }
                    if (score < 0) continue;
                    if (score > bestScore) { bestScore = score; best = i; shot = v; }
                }
            }
            finally { if (coming != null) Smoke.Remove(coming); u.Pos = keep; }
            return best;
        }

        private static bool ByPellets(Unit p)
        {
            HeldItem h = p.WatchHand >= 0 && p.WatchHand < p.Hands.Length ? p.Hands[p.WatchHand] : null;
            return h != null && h.Weapon != null && h.Weapon.IsGun && h.Weapon.Shotgun && !h.Weapon.FiresGrenade;
        }


        private int Penalty(Unit p) { return WatchStance.Penalty(p, Cfg); }


        private double SnipePellets(Unit p, Unit u)
        {
            WeaponSpec w = p.Hands[p.WatchHand].Weapon;
            int shots = AttackResolver.PlanOf(this, new Hitter(p, 0), p.WatchHand, u, Penalty(p), false).Shots;
            if (shots == 0) return -1;
            double q;
            PelletOdds(PelletLine(p, p.Pos, ShotOrigin(p, p.Pos, u.Pos), w, u, u.Pos)).TryGetValue(u.Id, out q);
            return q * (PelletCount(p, w) * shots);
        }


        private ShotPreview CardAt(Unit p, Unit u, Pos cell, SmokeCloud coming)
        {
            Pos keep = u.Pos;
            try
            {
                if (coming != null) Smoke.Add(coming);
                u.Pos = cell;
                return GunCardNow(new Hitter(p, 0), p.WatchHand, u, Penalty(p));
            }
            finally { if (coming != null) Smoke.Remove(coming); u.Pos = keep; }
        }


        private Unit SniperOn(Unit u)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && WatchStance.On(Units[i], Round) && Units[i].WatchTarget == u.Id) return Units[i];
            return null;
        }






        internal bool SnipeMidway(Unit u, ref Pos from, List<Pos> path, ref int steps)
        {
            if (IsOver || u.IsAlly || path == null || path.Count == 0) return false;
            Unit p = SniperOn(u);
            if (p == null) return false;
            List<Pos> cells = SnipeCells(u, path);
            ShotPreview shot;
            int best = BestSnipeCell(p, u, cells, null, out shot);
            if (best < 0) return false;
            Pos prev = best > 0 ? cells[best - 1] : u.Pos;
            if (best > 0)
            {
                u.Facing = DirUtil.Toward(cells[best - 1], cells[best], u.Facing);
                u.Pos = cells[best];
                Emit(EventType.Moved, u.Id, 0, best, from, u.Pos);
                from = u.Pos;
                steps = path.Count - best;
            }
            React(p, u);
            if (u.Down || IsOver) return true;
            if (best == 0) return false;
            Trap trap = ArmedTrapFor(u, u.Pos);
            if (trap != null) { Spring(u, trap); return true; }
            int walked = 0;
            return StepOn(new BattleCtx(this, u) { Walk = Walks.Move }, prev, u.Pos, ref from, ref walked);
        }


        private List<Pos> SnipeCells(Unit u, List<Pos> path)
        {
            var cells = new List<Pos> { u.Pos };
            List<WaylayHit> knife = WhoStops(new BattleCtx(this, u) { Walk = Walks.Move }, path, "knife", true);
            List<WaylayHit> ground = WhoStops(new BattleCtx(this, u) { Walk = Walks.Move }, path, "ground", true);
            foreach (Pos c in path)
            {
                cells.Add(c);
                if (knife.Count > 0 && knife[0].Cell == c || ground.Count > 0 && ground[0].Cell == c) break;
            }
            return cells;
        }




        internal void SnipeAtStart(Unit u)
        {
            Unit p = SniperOn(u);
            if (p != null && WatchTriggers(p, u, true, true) && SnipePath(u).Count == 0) React(p, u);
        }


        private bool SnipeBeforeSmoke(Unit u, SmokeCloud coming)
        {
            Unit p = SniperOn(u);
            ShotPreview shot;
            if (p != null && BestSnipeCell(p, u, SnipeCells(u, SnipePath(u)), coming, out shot) == 0) React(p, u);
            return u.Down || IsOver;
        }


        internal bool SnipeNow(Unit u)
        {
            if (IsOver || u.IsAlly) return u.Down;
            Unit p = SniperOn(u);
            if (p != null && WatchTriggers(p, u, true, true)) React(p, u);
            return u.Down;
        }
    }
}
