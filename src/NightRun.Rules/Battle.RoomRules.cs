using System;
using System.Collections.Generic;

namespace NightRun.Rules
{









    public static class RoomRuleIds
    {
        public const string Cold = "cold", ShelfTip = "shelf_tip";

        public const char ShelfChar = 'F';
    }

    public sealed partial class Battle
    {

        public string[] RoomRules;


        public List<Pos> Shelves = new List<Pos>();

        public List<Pos> TippedShelves = new List<Pos>();

        public bool HasRule(string id)
        {
            if (RoomRules == null) return false;
            for (int i = 0; i < RoomRules.Length; i++) if (RoomRules[i] == id) return true;
            return false;
        }

        public bool IsShelf(Pos p) { return Shelves.Contains(p); }




        public int StepsThisRound(Unit u) { return u != null && u.StepsRoundNo == Round ? u.StepsRound : 0; }


        private void CountSteps(int unitId, int steps)
        {
            if (steps <= 0) return;
            Unit u = Find(unitId);
            if (u == null) return;
            if (u.StepsRoundNo != Round) { u.StepsRoundNo = Round; u.StepsRound = 0; }
            u.StepsRound += steps;
        }




        public bool HasHostile()
        {
            foreach (Unit o in Units) if (!o.IsAlly && !o.Down && !o.Pest && o.Mood == Mood.Hostile) return true;
            return false;
        }


        internal void ColdSettle()
        {
            if (!HasRule(RoomRuleIds.Cold)) return;
            if (!HasHostile()) return;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.Down || u.Pest || !u.FeelsPain) continue;
                if (!u.IsAlly && u.Mood != Mood.Hostile) continue;
                if (PainLocked(u) || IsNumb(u)) continue;
                int steps = StepsThisRound(u);
                if (steps >= Cfg.ColdSteps) continue;

                int decay = u.IsAlly || Cfg.EnemyPainDecay < 0 ? Cfg.PainDecay : Cfg.EnemyPainDecay;
                int before = u.Pain;
                u.Pain = Math.Min(Cfg.PainMax, u.Pain + Cfg.ColdPain + decay);
                if (IsYou(u) && u.Pain - decay > Stats.PeakPain) Stats.PeakPain = u.Pain - decay;
                Emit(EventType.ColdChill, u.Id, steps, Cfg.ColdPain, u.Pos, u.Pos);
            }
        }




        private void ShelvesStart(RoomSetup setup, RoomMemory mem)
        {
            RoomRules = setup.Rules;
            TippedStart(mem);
            BrokenStart(mem);
        }

        private void TippedStart(RoomMemory mem)
        {
            if (mem == null || mem.TippedShelves == null || mem.TippedShelves.Count == 0 || Shelves.Count == 0) return;
            var still = new List<Pos>();
            Grid g = null;
            foreach (Pos s in Shelves)
            {
                if (!mem.TippedShelves.Contains(Grid.Index(s))) { still.Add(s); continue; }
                if (g == null) g = Grid.Copy();
                g.Set(s, Terrain.HalfCover);
                TippedShelves.Add(s);
            }
            if (g != null) Grid = g;
            Shelves = still;
        }


        private void ShelvesRemember(RoomMemory m, RoomMemory prev)
        {
            if (prev != null && prev.TippedShelves != null) m.TippedShelves.UnionWith(prev.TippedShelves);
            foreach (Pos s in TippedShelves) m.TippedShelves.Add(Grid.Index(s));
            if (Grid.Broken.Length == 0) return;
            m.BrokenCover.UnionWith(Grid.Broken);
            m.TippedShelves.ExceptWith(Grid.Broken);
        }




        private void BrokenStart(RoomMemory mem)
        {
            if (mem == null) return;
            foreach (int i in mem.BrokenCover) BreakCover(Grid.At(i));
        }


        private void BreakCover(Pos c)
        {
            this.SetTerrain(c, Terrain.Floor);
            TippedShelves.Remove(c);
            int i = Grid.Index(c);
            if (Array.IndexOf(Grid.Broken, i) >= 0) return;
            var next = new int[Grid.Broken.Length + 1];
            Grid.Broken.CopyTo(next, 0);
            next[next.Length - 1] = i;
            Grid.Broken = next;
        }


        private void ShelvesCopy(Battle o)
        {
            RoomRules = o.RoomRules;
            Shelves = new List<Pos>(o.Shelves);
            TippedShelves = new List<Pos>(o.TippedShelves);
        }


        private void VisitShelves(RecVisitor v)
        {
            List<Pos> standing = v.PL("Shelves", Shelves.Count > 0 ? Shelves : null);
            List<Pos> tipped = v.PL("TippedShelves", TippedShelves.Count > 0 ? TippedShelves : null);
            int[] broken = v.IA("BrokenCover", Grid.Broken.Length > 0 ? Grid.Broken : null) ?? new int[0];
            if (!v.Reading) return;
            Shelves = standing ?? new List<Pos>();
            TippedShelves = tipped ?? new List<Pos>();
            Grid g = null;
            foreach (Pos s in TippedShelves) if (Grid.Get(s) != Terrain.HalfCover) { if (g == null) g = Grid.Copy(); g.Set(s, Terrain.HalfCover); }
            foreach (Pos s in Shelves) if (Grid.Get(s) != Terrain.FullCover) { if (g == null) g = Grid.Copy(); g.Set(s, Terrain.FullCover); }
            if (g != null) Grid = g;
            int[] was = Grid.Broken;
            foreach (int i in was) if (Array.IndexOf(broken, i) < 0 && Grid.Get(Grid.At(i)) == Terrain.Floor) this.SetTerrain(Grid.At(i), Terrain.HalfCover);
            foreach (int i in broken) if (Grid.Get(Grid.At(i)) == Terrain.HalfCover) this.SetTerrain(Grid.At(i), Terrain.Floor);
            if (!System.Linq.Enumerable.SequenceEqual(was, broken)) { g = Grid.Copy(); g.Broken = broken; Grid = g; }
        }

        private static bool CanFallOn(Grid g, Pos c)
        {
            if (!g.InBounds(c)) return false;
            Terrain t = g.Get(c);
            return t != Terrain.FullCover && t != Terrain.Void;
        }





        public bool TipCells(Pos stand, Pos shelf, out List<Pos> cells)
        {
            cells = new List<Pos>();
            if (!IsShelf(shelf)) return false;
            int dx = shelf.X - stand.X, dy = shelf.Y - stand.Y;
            if (Math.Abs(dx) + Math.Abs(dy) != 1) return false;
            Pos c1 = new Pos(shelf.X + dx, shelf.Y + dy), c2 = new Pos(shelf.X + 2 * dx, shelf.Y + 2 * dy);
            if (!CanFallOn(Grid, c1)) return false;
            cells.Add(c1);
            if (CanFallOn(Grid, c2)) cells.Add(c2);
            return true;
        }


        private void TipDown(Unit by, Pos shelf, List<Pos> cells)
        {
            this.SetTerrain(shelf, Terrain.HalfCover);
            Shelves.Remove(shelf);
            TippedShelves.Add(shelf);
            List<Unit> hit = TipHits(cells);
            Emit(EventType.ShelfTipped, by.Id, hit.Count, hit.Count, shelf, cells[0]);
            foreach (Unit v in hit) ResolveAttack(AttackSpecs.Shelf(this, by, v));
            MakeNoise(4, shelf, NoiseKind.Thud);
            if (by.IsAlly) foreach (Unit v in hit) if (!v.IsAlly && !v.Down) OnPlayerAttacked(v, by);
        }


        internal List<Unit> TipHits(List<Pos> cells)
        {
            var hit = new List<Unit>();
            foreach (Pos c in cells) { Unit v = UnitAt(c); if (v != null && !v.Down && !hit.Contains(v)) hit.Add(v); }
            return hit;
        }








        private bool ApplyRoomCard(Unit u, HashSet<int> claimed)
        {
            if (u == null || u.IsAlly || u.Down || u.Pest || EnemyDefs.Of(u.Kind).Family != EnemyFamily.Merc) return false;
            Unit p = TargetFor(u);
            if (p == null) return false;
            if (HasRule(RoomRuleIds.Cold) && u.Pain >= Cfg.RelocatePain && u.Pain - u.RelocatePain >= Cfg.RelocatePain)
            {
                Pos dest;
                if (RelocateSpot(u, p, claimed, out dest))
                {
                    u.Intent = new Intent { Kind = IntentKind.Relocate, Card = CardKind.Relocate, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = dest };
                    claimed.Add(Grid.Index(dest));
                    return true;
                }
            }
            if (HasRule(RoomRuleIds.ShelfTip) && Shelves.Count > 0)
            {
                Pos shelf, stand;
                if (TipPlan(u, p, claimed, out shelf, out stand))
                {
                    u.Intent = new Intent { Kind = IntentKind.TipShelf, Card = CardKind.ShelfTip, From = u.Pos, PlanAt = shelf, HasPlanAt = true, TargetId = p.Id, Dest = stand };
                    claimed.Add(Grid.Index(stand));
                    return true;
                }
            }
            return false;
        }

        private int RoomCardMove(Unit u) { return Math.Max(1, Cfg.RelocateCells); }


        private bool RelocateSpot(Unit u, Unit p, HashSet<int> claimed, out Pos dest)
        {
            dest = u.Pos;
            int[] dist = Grid.Flood(u.Pos, _occupied, RoomCardMove(u), null);
            int best = -1, bestSteps = 0, bestRange = 0;
            bool bestOpen = false;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] <= 0) continue;
                Pos q = Grid.At(i);
                if (claimed != null && claimed.Contains(i)) continue;
                if (!Grid.Walkable(q) || Grid.Get(q) != Terrain.Floor) continue;
                bool open = !CoverAgainst(p.Pos, q);
                int range = Grid.RangeCells(q, p.Pos);
                bool better = best < 0 || (open && !bestOpen) || (open == bestOpen && (dist[i] > bestSteps || (dist[i] == bestSteps && range < bestRange)));
                if (better) { best = i; bestOpen = open; bestSteps = dist[i]; bestRange = range; }
            }
            if (best < 0) return false;
            dest = Grid.At(best);
            return true;
        }


        private bool TipPlan(Unit u, Unit p, HashSet<int> claimed, out Pos shelf, out Pos stand)
        {
            shelf = u.Pos; stand = u.Pos;
            int[] dist = Grid.Flood(u.Pos, _occupied, Math.Max(1, Cfg.MercMoveCells), null);
            int best = int.MaxValue;
            for (int d = 0; d < 4; d++)
            {
                int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dy = d == 2 ? 1 : d == 3 ? -1 : 0;
                Pos s = new Pos(p.Pos.X + dx, p.Pos.Y + dy);
                if (!IsShelf(s)) continue;
                Pos q = new Pos(s.X + dx, s.Y + dy);
                if (!Grid.InBounds(q)) continue;
                int at = Grid.Index(q);
                int steps = q == u.Pos ? 0 : dist[at];
                if (steps < 0 || (steps == 0 && q != u.Pos)) continue;
                if (q != u.Pos && (claimed != null && claimed.Contains(at))) continue;
                if (Grid.Get(q) != Terrain.Floor) continue;

                List<Pos> cells;
                if (!TipCells(q, s, out cells) || !cells.Contains(p.Pos)) continue;
                if (steps < best) { best = steps; shelf = s; stand = q; }
            }
            return best != int.MaxValue;
        }


        private bool ActRoomCard(Unit u)
        {
            switch (u.Intent.Kind)
            {
                case IntentKind.Relocate:
                {
                    if (u.Intent.Card != CardKind.Relocate) return false;
                    EnemyMoveToward(u, u.Intent.Dest, RoomCardMove(u));
                    u.RelocatePain = u.Pain;
                    if (!u.Down && !IsOver) u.Facing = DirUtil.Toward(u.Pos, TargetFor(u).Pos, u.Facing);
                    return true;
                }
                case IntentKind.TipShelf:
                {
                    EnemyMoveToward(u, u.Intent.Dest, Math.Max(1, Cfg.MercMoveCells));
                    if (u.Down || IsOver || WaylayCutNow(u) || u.Pos != u.Intent.Dest) return true;
                    List<Pos> cells;
                    Pos shelf = u.Intent.PlanAt;
                    if (IsShelf(shelf) && TipCells(u.Pos, shelf, out cells))
                    {
                        u.Facing = DirUtil.Toward(u.Pos, shelf, u.Facing);
                        TipDown(u, shelf, cells);
                    }
                    return true;
                }
            }
            return false;
        }


        private bool RoomIntentCells(Unit u, List<Pos> cells)
        {
            switch (u.Intent.Kind)
            {
                case IntentKind.Relocate:
                    if (u.Intent.Card != CardKind.Relocate && u.Intent.Card != CardKind.Walk) return false;
                    cells.Add(u.Intent.Dest); return true;
                case IntentKind.TipShelf:
                {
                    List<Pos> fall;
                    if (TipCells(u.Intent.Dest, u.Intent.PlanAt, out fall)) cells.AddRange(fall);
                    return true;
                }
            }
            return false;
        }
    }
}
