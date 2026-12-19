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
            if (u.FeelsPain && u.Pain >= Cfg.PainMax && !IsNumb(u)) return false;
            return u.WaylayRound != Round;
        }


        private List<Unit> WaylayersAt(Pos prev, Pos cell, int skipId, HashSet<int> done)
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
            var hits = new List<WaylayHit>();
            if (path == null || !AnyWaylayer()) return hits;
            var done = new HashSet<int>();
            Pos prev = ActingAlly.Pos;
            for (int k = 0; k < path.Count; k++)
            {
                List<Unit> at = WaylayersAt(prev, path[k], skipId, done);
                if (at != null)
                    foreach (Unit u in at) { done.Add(u.Id); hits.Add(new WaylayHit { Cell = path[k], UnitId = u.Id }); }
                prev = path[k];
            }
            return hits;
        }


        public List<WaylayHit> WaylayPreviewTo(Pos dest, int maxCells, int skipId = -1)
        {
            int steps;
            List<Pos> path = PathTo(dest, maxCells, out steps);
            return path == null ? new List<WaylayHit>() : WaylayPreview(path, skipId);
        }

        private bool AnyWaylayer()
        {
            for (int i = 0; i < Units.Count; i++) if (Units[i].Waylays && !Units[i].Down) return true;
            return false;
        }





        private int WaylayWalk(Unit walker, ref Pos from, List<Pos> path, ref int steps, int skipId)
        {
            int last = path.Count - 1;
            bool merc = walker.IsAlly && AnyMercTrap();
            if (last < 0 || (!AnyWaylayer() && !merc)) return last;
            Pos prev = from;
            int segStart = 0;
            for (int k = 0; k <= last; k++)
            {
                Pos cell = path[k];
                List<Unit> at = WaylayersAt(prev, cell, skipId, null);
                List<Unit> traps = merc ? MercTrapsAt(walker, cell) : null;
                prev = cell;
                if (at == null && traps == null) continue;
                walker.Facing = DirUtil.Toward(k >= 1 ? path[k - 1] : from, cell, walker.Facing);
                walker.Pos = cell;
                Emit(EventType.Moved, walker.Id, 0, k + 1 - segStart, from, cell);
                from = cell;
                segStart = k + 1;
                if (at != null)
                    foreach (Unit u in at)
                    {
                        if (walker.Down || IsOver) break;
                        if (!CanWaylay(u)) continue;
                        WaylaySwing(u, walker);
                    }
                if (traps != null && !walker.Down && !IsOver) MercTrapFire(traps, walker, cell);
                if (walker.Down || IsOver) { steps = 0; return k; }
            }
            steps = last + 1 - segStart;
            return last;
        }


        private void WaylaySwing(Unit u, Unit p)
        {
            u.WaylayRound = Round;
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            Emit(EventType.Waylaid, u.Id, p.Id, 0, u.Pos, p.Pos);
            Stats.EnemyAttacks++;
            Stats.Spotted++;
            NoteSawYou(u);
            int roll, dodgeRoll;
            if (!RollBothSeen(u, p, EnemyMeleeOdds(u, 0, p), out roll, out dodgeRoll))
            {
                Emit(EventType.EnemyMiss, u.Id, p.Id, 0, u.Pos, p.Pos);
                MarkDodged(dodgeRoll);
                Counter(u, p);
                return;
            }
            int critP = EnemyMeleeCrit(u, p);
            Stats.EnemyHits++;
            Emit(EventType.EnemyHit, u.Id, p.Id, 0, u.Pos, p.Pos);
            int absorbed, guarded;
            ArmorStrike ms = MeleeStrikeOf(u);
            int dmg = Incoming(p, DamageCalc.Of(u.AttackDamage).Pct(EnemyDamagePct).Pct(RollCrit(critP, u, p, 0)), ms, out absorbed, out guarded, u);
            int toHp;
            bool took = HurtCore(out toHp, p, dmg, u.AttackClass, false, absorbed, guarded, false, false, ms);
            if (took && toHp > 0 && !p.Down && _rng.Percent(u.AttackBleedChance)) StartBleed(p);
            if (took) HandThorn(u, p);
            Counter(u, p);
        }




        public int WaylayKnifeHand() { return WaylayKnifeHand(ActingAlly); }


        public int WaylayKnifeHand(Unit p)
        {
            for (int h = 0; h < p.Hands.Length; h++)
                if (Abilities.IsWaylayWeapon(WeaponInHand(p, h))) return h;
            return -1;
        }


        private bool KnifeTriggers(Unit p, Unit u, Pos prev, Pos cell)
        {
            if (u == null || u.IsAlly || u.Down || u.Mood != Mood.Hostile) return false;
            if (p.Down || IsOver || p.StunTurns > 0 || (p.FeelsPain && p.Pain >= Cfg.PainMax)) return false;
            if (p.WaylayRound == Round || BothHandsOnGunOf(p)) return false;
            if (!Grid.Adjacent(cell, p.Pos) || Grid.Adjacent(prev, p.Pos)) return false;
            return WaylayKnifeHand(p) >= 0;
        }


        private Unit KnifeAllyFor(Unit u, Pos prev, Pos cell)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && KnifeTriggers(Units[i], u, prev, cell)) return Units[i];
            return null;
        }


        private bool AnyKnifeReady()
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && Units[i].WaylayRound != Round && WaylayKnifeHand(Units[i]) >= 0) return true;
            return false;
        }


        private bool KnifeStrike(Unit p, Unit u)
        {
            int hand = WaylayKnifeHand(p);
            p.WaylayRound = Round;
            Emit(EventType.Waylay, p.Id, u.Id, hand, p.Pos, u.Pos);
            int acting = _actingAllyId;
            _actingAllyId = p.Id;
            try { Strike(WeaponInHand(p, hand), u); }
            finally { _actingAllyId = acting; }
            bool cut = u.Down || u.StunTurns > 0 || (u.FeelsPain && u.Pain >= Cfg.PainMax && !IsNumb(u));
            if (cut && !u.Down) u.WaylayCut = Round;
            return cut || IsOver;
        }


        internal bool WaylayCutNow(Unit u) { return u != null && u.WaylayCut > 0 && u.WaylayCut == Round; }





        internal bool KnifeStep(Unit u, Pos prev, ref Pos from, ref int steps)
        {
            Unit p = KnifeAllyFor(u, prev, u.Pos);
            if (p == null) return false;
            if (steps > 0) Emit(EventType.Moved, u.Id, 0, steps, from, u.Pos);
            from = u.Pos;
            steps = 0;
            return KnifeStrike(p, u);
        }





        internal bool KnifeMidway(Unit u, ref Pos from, Pos to, int budget, ref int steps)
        {
            if (from == to || !AnyKnifeReady() || u.Mood != Mood.Hostile || u.IsAlly) return false;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(from, _occupied, Math.Max(budget, 1), parent);
            int ti = Grid.Index(to), start = Grid.Index(from);
            if (dist[ti] <= 0) return false;
            var path = new List<Pos>();
            for (int i = ti; i != start && path.Count <= Grid.Count; i = parent[i]) path.Add(Grid.At(i));
            path.Reverse();
            Pos prev = from;
            for (int k = 0; k < path.Count; k++)
            {
                Unit p = KnifeAllyFor(u, prev, path[k]);
                if (p != null)
                {
                    u.Facing = DirUtil.Toward(prev, path[k], u.Facing);
                    u.Pos = path[k];
                    Emit(EventType.Moved, u.Id, 0, k + 1, from, path[k]);
                    from = path[k];
                    steps = path.Count - (k + 1);
                    return KnifeStrike(p, u);
                }
                prev = path[k];
            }
            return false;
        }
    }
}
