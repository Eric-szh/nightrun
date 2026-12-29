using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct WaylayHit
    {
        public Pos Cell;
        public int UnitId;
    }













    public sealed partial class Battle
    {



        private bool CanWaylay(Unit u)
        {
            if (u == null || u.IsAlly || !u.Waylays || u.Down || u.Body != BodyState.Up) return false;
            if (u.Mood != Mood.Hostile || u.StunTurns > 0) return false;
            if (PainStuck(u)) return false;
            return u.WaylayRound != Round && !AttackBroken(u);
        }


        internal List<Unit> WaylayersAt(Pos prev, Pos cell, int skipId, HashSet<int> done)
        {
            List<Unit> list = null;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.Id == skipId || !CanWaylay(u) || (done != null && done.Contains(u.Id))) continue;
                if (!Grid.Adjacent(u.Pos, cell) || Grid.Adjacent(u.Pos, prev) || u.Pos == prev) continue;
                if (list == null) list = new List<Unit>();
                list.Add(u);
            }
            return list;
        }





        public List<WaylayHit> WaylayPreview(IList<Pos> path, int skipId = -1)
        {
            return path == null ? new List<WaylayHit>() : WhoStops(new BattleCtx(this, Player) { Walk = Walks.Mine, Skip = skipId }, path, "waylay");
        }


        public List<WaylayHit> WaylayPreviewTo(Pos dest, int maxCells, int skipId = -1)
        {
            int steps;
            List<Pos> path = PathTo(dest, maxCells, out steps);
            return path == null ? new List<WaylayHit>() : WaylayPreview(path, skipId);
        }

        internal bool AnyWaylayer()
        {
            for (int i = 0; i < Units.Count; i++) if (Units[i].Waylays && !Units[i].Down) return true;
            return false;
        }








        internal bool StepOn(BattleCtx c, Pos prev, Pos cell, ref Pos from, ref int steps)
        {
            Unit u = c.U;
            c.From = prev; c.To = cell; c.Whole = false; c.Stop = false; c.Cut = false; c.Acted = false; c.ModStop = null;
            object[] found = null;
            MomentStep<BattleCtx>[] all = Moments.Stepped.Steps;
            for (int i = 0; i < all.Length; i++)
            {
                object f = all[i].Look(c);
                if (f == null) continue;
                if (found == null) found = new object[all.Length];
                found[i] = f;
            }
            if (found == null) return false;
            if (u.Pos != cell)
            {
                u.Facing = DirUtil.Toward(prev, cell, u.Facing);
                u.Pos = cell;
            }
            Tape?.Release(u, HeldPart.Place);
            if (steps > 0) Emit(EventType.Moved, u.Id, 0, steps, from, cell);
            from = cell;
            steps = 0;
            Running.Stepping.Add(u.Id);
            try
            {
                for (int i = 0; i < all.Length && !c.Stop; i++)
                {
                    if (found[i] == null) continue;
                    c.Found = found[i];
                    all[i].Do(c);
                }
            }
            finally { Running.Stepping.RemoveAt(Running.Stepping.Count - 1); }
            c.Found = null;
            if (u.IsAlly && c.Acted) _undo = null;
            return u.IsAlly ? u.Down || IsOver : c.Cut;
        }


        private bool StepsMatter(BattleCtx c)
        {
            c.Whole = true;
            bool any = false;
            foreach (MomentStep<BattleCtx> s in Moments.Stepped.Steps) if (s.Look(c) != null) { any = true; break; }
            c.Whole = false;
            return any;
        }


        internal List<WaylayHit> WhoStops(BattleCtx c, IList<Pos> path, string only, bool first = false)
        {
            var hits = new List<WaylayHit>();
            MomentStep<BattleCtx> s = Moments.Stepped.Find(only);
            c.Whole = true;
            if (s == null || s.Look(c) == null) return hits;
            c.Whole = false;
            c.Asked = new HashSet<int>();
            c.From = c.U.Pos;
            for (int k = 0; k < path.Count; k++)
            {
                c.To = path[k];
                object f = s.Look(c);
                var many = f as List<Unit>;
                if (many != null) foreach (Unit w in many) { c.Asked.Add(w.Id); hits.Add(new WaylayHit { Cell = c.To, UnitId = w.Id }); }
                else if (f != null) { c.Asked.Add(((Unit)f).Id); hits.Add(new WaylayHit { Cell = c.To, UnitId = ((Unit)f).Id }); }
                if (first && hits.Count > 0) break;
                c.From = c.To;
            }
            return hits;
        }





        private int WaylayWalk(Unit walker, ref Pos from, List<Pos> path, ref int steps, int skipId)
        {
            int last = path.Count - 1, n = 0;
            var c = new BattleCtx(this, walker) { Walk = Walks.Mine, Skip = skipId };
            if (last < 0 || !StepsMatter(c)) return last;
            Pos prev = from;
            for (int k = 0; k <= last; k++)
            {
                n++;
                c.Cell = k;
                if (StepOn(c, prev, path[k], ref from, ref n)) { steps = 0; return k; }
                if (k < last && (IsOccupied(path[k + 1]) || !Grid.Walkable(path[k + 1]))) { steps = n; return k; }
                prev = path[k];
            }
            steps = n;
            return last;
        }


        internal bool WaylaySwings(List<Unit> who, Unit walker)
        {
            bool any = false;
            foreach (Unit u in who)
            {
                if (walker.Down || IsOver) break;
                if (!CanWaylay(u)) continue;
                any = true;
                WaylaySwing(u, walker);
            }
            return any;
        }


        private void WaylaySwing(Unit u, Unit p)
        {
            u.WaylayRound = Round;
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            Emit(EventType.Waylaid, u.Id, p.Id, 0, u.Pos, p.Pos);
            ResolveAttack(AttackSpecs.FoeKnife(this, u, p));
        }




        public int WaylayKnifeHand() { return WaylayKnifeHand(Player); }


        public int WaylayKnifeHand(Unit p)
        {
            for (int h = 0; h < p.Hands.Length; h++)
                if (Abilities.IsWaylayWeapon(WeaponInHand(p, h))) return h;
            return -1;
        }


        private bool KnifeTriggers(Unit p, Unit u, Pos prev, Pos cell)
        {
            if (u == null || u.IsAlly || u.Down || u.Mood != Mood.Hostile) return false;
            if (p.Down || IsOver || p.StunTurns > 0 || PainStuck(p)) return false;
            if (p.WaylayRound == Round || BothHandsOnGunOf(p)) return false;
            if (!Grid.Adjacent(cell, p.Pos) || Grid.Adjacent(prev, p.Pos)) return false;
            return WaylayKnifeHand(p) >= 0;
        }


        internal Unit KnifeAllyFor(Unit u, Pos prev, Pos cell)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && KnifeTriggers(Units[i], u, prev, cell)) return Units[i];
            return null;
        }


        internal bool AnyKnifeReady()
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && Units[i].WaylayRound != Round && WaylayKnifeHand(Units[i]) >= 0) return true;
            return false;
        }


        internal bool KnifeStrike(Unit p, Unit u)
        {
            int hand = WaylayKnifeHand(p);
            p.WaylayRound = Round;
            Emit(EventType.Waylay, p.Id, u.Id, hand, p.Pos, u.Pos);
            ResolveAttack(AttackSpecs.Reaction(this, p, WeaponInHand(p, hand), u));
            bool cut = this.Halts(u);
            if (cut && !u.Down) u.WaylayCut = Round;
            return cut || IsOver;
        }


        internal bool WaylayCutNow(Unit u) { return u != null && u.WaylayCut > 0 && u.WaylayCut == Round; }


        public bool AttackBroken(Unit u)
        {
            if (u == null) return false;
            for (int i = 0; i < u.States.Count; i++)
            {
                UnitState s = u.States[i] as UnitState;
                if (s != null && s.StopsAttack(this, u)) return true;
            }
            return false;
        }


        internal bool HandsStopped(Unit u) { return WaylayCutNow(u) || AttackBroken(u); }





        internal bool AttackStopped(AttackRule r, Unit u, Unit t, bool fires, Pos to)
        {
            if (AttackBroken(u)) return true;
            bool cut = r.Interrupt != Interrupt.Never && (u.Down || WaylayCutNow(u));
            if (!cut && fires) return r.Interrupt == Interrupt.KnifeAndWatch && SnipeNow(u);
            if (r.Void == VoidEvent.Says || r.Void == VoidEvent.IfCantFire && !cut) Emit(EventType.EnemyShotVoid, u.Id, t.Id, 0, u.Pos, to);
            return true;
        }






        internal bool WalkedInto(Unit u, Walks walk, ref Pos from, ref Pos to, int budget, ref int steps)
        {
            var c = new BattleCtx(this, u) { Walk = walk };
            if (from == to || !StepsMatter(c)) return false;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(from, this.WallsFor(u, _occupied), Math.Max(budget, 1), parent);
            int ti = Grid.Index(to), start = Grid.Index(from);
            if (dist[ti] <= 0) { to = from; steps = 0; return false; }
            var path = new List<Pos>();
            for (int i = ti; i != start && path.Count <= Grid.Count; i = parent[i]) path.Add(Grid.At(i));
            path.Reverse();
            Pos prev = from, was = from;
            int n = 0;
            for (int k = 0; k < path.Count; k++)
            {
                n++;
                c.Cell = k;
                if (StepOn(c, prev, path[k], ref from, ref n)) return true;
                if (k + 1 < path.Count && (IsOccupied(path[k + 1]) || !Grid.Walkable(path[k + 1]))) { to = path[k]; steps = n; return false; }
                prev = path[k];
            }
            if (from != was) steps = n;
            return false;
        }
    }
}
