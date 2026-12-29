using System;
using System.Collections.Generic;

namespace NightRun.Rules
{











    public sealed partial class Battle
    {
        private Rng _trait;
        private static Rng TraitRng(ulong seed) { return new Rng(seed ^ 0xBB67AE8584CAA73BUL); }


        public int PlacementFallbacks;







        private void ApplyPlacement(RoomPlacement pl, int layoutUnits)
        {
            if (pl == null || pl.People == null) return;
            var who = new Unit[pl.People.Length];
            for (int i = 0; i < who.Length; i++)
                foreach (Unit u in Units)
                    if (!u.IsAlly && u.Id <= layoutUnits && u.Pos == pl.People[i].Origin) { who[i] = u; break; }
            for (int i = 0; i < who.Length; i++)
            {
                Unit u = who[i];
                PlacedPerson pp = pl.People[i];
                if (u == null) continue;


                if (u.Gun != null) continue;
                Trait t = pp.Trait;
                if (pp.Pos != pp.Origin && !SpotFree(pp, u, layoutUnits))
                {
                    PlacementFallbacks++;
                    if (t == Trait.Patrol) t = Trait.None;
                    if (t == Trait.Watch || t == Trait.Check) t = Trait.Look;
                    if (t != Trait.None) { u.Patrol = null; u.PatrolOneWay = false; }
                    u.Trait = t;
                    if (t == Trait.Erratic) SetupErratic(u, pp.Erratic);
                    continue;
                }
                u.Pos = pp.Pos;
                u.Facing = pp.Facing;
                u.Trait = t;
                u.PatrolOneWay = false;
                if (t == Trait.Patrol && pp.Patrol != null)
                {
                    u.Patrol = new[] { new Pos(pp.Patrol[0], pp.Patrol[1]), new Pos(pp.Patrol[2], pp.Patrol[3]) };
                    u.PatrolIndex = 1;
                }
                else u.Patrol = null;
                if (t == Trait.Erratic) SetupErratic(u, pp.Erratic);
            }
            SetupChains(pl, who);
        }


        private bool SpotFree(PlacedPerson pp, Unit u, int layoutUnits)
        {
            Pos p = pp.Pos;
            if (!Grid.Walkable(p) || p == Entry || (HasExit && p == Exit) || DoorAt(p)) return false;
            foreach (Unit o in Units)
            {
                if (o == u || o.IsAlly) continue;
                if (o.Pos == p) return false;
                if (o.Id > layoutUnits && Math.Abs(o.Pos.X - p.X) <= 1 && Math.Abs(o.Pos.Y - p.Y) <= 1) return false;
            }
            if (Alarm != null && Math.Abs(Alarm.Cell.X - p.X) <= 1 && Math.Abs(Alarm.Cell.Y - p.Y) <= 1) return false;
            if (pp.Trait == Trait.Patrol && pp.Patrol != null)
                foreach (Pos c in Line(new Pos(pp.Patrol[0], pp.Patrol[1]), new Pos(pp.Patrol[2], pp.Patrol[3])))
                {
                    if (Alarm != null && c == Alarm.Cell) return false;
                    foreach (Unit o in Units) if (!o.IsAlly && o.Id > layoutUnits && o.Pos == c) return false;
                }
            return true;
        }

        private bool DoorAt(Pos p)
        {
            for (int i = 0; i < Doors.Count; i++) if (Doors[i].Pos == p) return true;
            return false;
        }


        internal static List<Pos> Line(Pos a, Pos b)
        {
            var list = new List<Pos>();
            if (a.X == b.X) for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++) list.Add(new Pos(a.X, y));
            else if (a.Y == b.Y) for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++) list.Add(new Pos(x, a.Y));
            else { list.Add(a); list.Add(b); }
            return list;
        }


        private void SetupErratic(Unit u, ErraticKind kind)
        {
            u.Trait = Trait.Erratic;
            u.ErraticKind = kind;
            u.ErraticFacing0 = u.Facing;
            var cells = new List<Pos> { u.Pos };
            if (kind != ErraticKind.Turn)
            {
                Pos step = kind == ErraticKind.Vertical ? new Pos(0, 1) : new Pos(1, 0);
                foreach (int sign in new[] { -1, 1 })
                    for (int d = 1; d <= Cfg.ErraticReach; d++)
                    {
                        Pos c = new Pos(u.Pos.X + step.X * d * sign, u.Pos.Y + step.Y * d * sign);
                        if (!Grid.Walkable(c) || DoorAt(c) || c == Entry || (HasExit && c == Exit) || (Alarm != null && c == Alarm.Cell)) break;
                        cells.Add(c);
                    }
            }
            cells.Sort((a, b) => Grid.Index(a).CompareTo(Grid.Index(b)));
            u.ErraticCells = cells.ToArray();
        }




        internal bool PlanTrait(Unit u)
        {
            if (u.Trait != Trait.Wander && u.Trait != Trait.Erratic) return false;
            u.HasNextFacing = false;
            u.TraitRound = Round;
            u.TraitTurns = false;
            u.TraitPath = null;
            if (u.Trait == Trait.Wander) PlanWander(u);
            else PlanErratic(u);
            return true;
        }


        private void PlanWander(Unit u)
        {
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, _occupied), Math.Max(0, Cfg.WanderCells), parent);
            var cands = new List<int>();
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 1) continue;
                Pos c = Grid.At(i);
                if (c == Entry || (HasExit && c == Exit)) continue;
                cands.Add(i);
            }
            u.Intent = new Intent { Kind = IntentKind.None, Dest = u.Pos };
            if (cands.Count == 0) { u.TraitPath = new List<Pos>(); return; }
            int pick = cands[_trait.Next(cands.Count)];
            u.TraitPath = PathFrom(parent, Grid.Index(u.Pos), pick);
            u.Intent.Dest = Grid.At(pick);
        }


        private List<Pos> PathFrom(int[] parent, int from, int to)
        {
            var path = new List<Pos>();
            for (int k = to; k != from && k >= 0 && path.Count <= Grid.Count; k = parent[k]) path.Add(Grid.At(k));
            path.Reverse();
            return path;
        }





        private void PlanErratic(Unit u)
        {
            if (u.ErraticCells == null) SetupErratic(u, u.ErraticKind);
            if (u.ErraticKind == ErraticKind.Turn)
            {
                u.TraitTurns = true;
                u.TraitFacing = (Dir)_trait.Next(4);
                u.TraitPath = new List<Pos>();
                return;
            }
            int here = Array.IndexOf(u.ErraticCells, u.Pos);
            if (here >= 0)
            {
                var opts = new List<Pos>();
                foreach (Pos c in u.ErraticCells)
                    if (Math.Abs(c.X - u.Pos.X) + Math.Abs(c.Y - u.Pos.Y) <= Math.Max(0, Cfg.ErraticCells)) opts.Add(c);
                Pos to = opts[_trait.Next(opts.Count)];
                var path = Line(u.Pos, to);
                if (path.Count > 0 && path[0] != u.Pos) path.Reverse();
                path.RemoveAt(0);
                u.TraitPath = path;
                return;
            }

            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, _occupied), 9999, parent);
            int best = -1;
            foreach (Pos c in u.ErraticCells)
            {
                int i = Grid.Index(c);
                if (dist[i] > 0 && (best < 0 || dist[i] < dist[best])) best = i;
            }
            var back = best < 0 ? new List<Pos>() : PathFrom(parent, Grid.Index(u.Pos), best);
            if (back.Count > Cfg.ErraticCells) back.RemoveRange(Cfg.ErraticCells, back.Count - Cfg.ErraticCells);
            u.TraitPath = back;
        }


        internal bool ActTrait(Unit u)
        {
            if (u.Trait != Trait.Wander && u.Trait != Trait.Erratic) return false;
            u.HasNextFacing = false;
            if (u.TraitRound != Round) return true;
            if (u.TraitTurns) { u.Facing = u.TraitFacing; u.TraitTurns = false; return true; }
            List<Pos> path = u.TraitPath;
            u.TraitPath = null;
            if (path != null && path.Count > 0) TraitWalk(u, path);
            return true;
        }





        private void TraitWalk(Unit u, List<Pos> path)
        {
            if (u.Down) return;
            Pos start = u.Pos;
            int steps = 0, seg = 0;
            Unit spotted = null;
            var walk = new BattleCtx(this, u) { Walk = Walks.Wander };
            foreach (Pos next in path)
            {
                if (!Grid.Walkable(next) || IsOccupied(next))
                {
                    if (steps == 0) u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                    break;
                }
                u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                Pos prev = u.Pos;
                u.Pos = next;
                steps++; seg++;
                if (StepOn(walk, prev, next, ref start, ref seg) || CasingWalkOf(u.Id) != null) return;
                if (u.Mood == Mood.Unaware && ((spotted = SeenAlly(u, false)) != null || AllySight.Draws(this, u))) break;
            }
            if (steps == 0) return;
            if (seg > 0) Emit(EventType.Moved, u.Id, 0, seg, start, u.Pos);
            AfterEnemyMove(u);
            if (spotted != null && !IsOver && !u.Down && u.Mood == Mood.Unaware) { Alert(u, spotted); Warn(u); }
        }







        public Trait TraitOf(Unit u)
        {
            if (u == null || u.IsAlly || u.Pest) return Trait.None;
            if (u.Trait != Trait.None) return u.Trait;
            if (u.Attitude == Attitude.Parley) return Trait.None;
            return u.Patrol != null ? Trait.Patrol : Trait.Look;
        }





        public List<Pos> WanderPath(Unit u)
        {
            if (u == null || u.Down || u.Trait != Trait.Wander || u.Mood != Mood.Unaware || Examining(u.Id) || u.TraitRound != Round || u.TraitPath == null || u.LureRound == Round) return null;
            return new List<Pos>(u.TraitPath);
        }


        public bool WanderDest(Unit u, out Pos dest)
        {
            dest = u == null ? default(Pos) : u.Pos;
            List<Pos> path = WanderPath(u);
            if (path == null) return false;
            if (path.Count > 0) dest = path[path.Count - 1];
            return true;
        }


        public List<Pos> ErraticRange(Unit u)
        {
            if (u == null || u.Down || u.Trait != Trait.Erratic || u.ErraticCells == null) return null;
            return new List<Pos>(u.ErraticCells);
        }





        public List<Pos> ErraticVision(Unit u)
        {
            if (u == null || u.Down || u.Trait != Trait.Erratic || u.ErraticCells == null) return null;
            var facings = new List<Dir>();
            if (u.ErraticKind == ErraticKind.Turn) facings.AddRange(new[] { Dir.Right, Dir.Down, Dir.Left, Dir.Up });
            else if (u.ErraticKind == ErraticKind.Vertical) facings.AddRange(new[] { Dir.Up, Dir.Down });
            else facings.AddRange(new[] { Dir.Left, Dir.Right });
            if (!facings.Contains(u.ErraticFacing0)) facings.Add(u.ErraticFacing0);
            var seen = new HashSet<int>();
            Pos oldPos = u.Pos;
            Dir oldFacing = u.Facing;
            try
            {
                foreach (Pos c in u.ErraticCells)
                    foreach (Dir f in facings)
                    {
                        u.Pos = c;
                        u.Facing = f;
                        foreach (Pos v in VisionOf(u)) seen.Add(Grid.Index(v));
                    }
            }
            finally { u.Pos = oldPos; u.Facing = oldFacing; }
            var list = new List<int>(seen);
            list.Sort();
            var cells = new List<Pos>(list.Count);
            foreach (int i in list) cells.Add(Grid.At(i));
            return cells;
        }
    }
}
