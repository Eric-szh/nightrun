using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    internal static class ModCardPlay
    {

        internal static bool Locked(Battle b, CardState s, CardKind k)
        {
            ModCard m = ModCards.Of(k);
            return m != null && m.Shaped && s != null && s.Drawn == (int)k && s.DrawnRound == b.Round && s.WindUpRound == b.Round && s.WindUpCells != null;
        }


        internal static bool Usable(Battle b, Unit u, ModCard m)
        {
            if (!m.Shaped) return true;
            Pos at = b.TargetFor(u).Pos;
            if (!b.CanSee(u.Pos, at) || Battle.Cheb(u.Pos, at) > m.Reach || m.WindUp && b.UltimateBusy(u)) return false;
            return m.Cells(b, u.Pos, at).Contains(at);
        }


        internal static bool Apply(Battle b, Unit u, CardKind k, HashSet<int> claimed)
        {
            ModCard m = ModCards.Of(k);
            if (m == null || !m.Shaped) return false;
            CardState s = b.CardsOf(u);
            Unit p = b.TargetFor(u);
            if (!Locked(b, s, k))
            {
                s.WindUpCells = m.Cells(b, u.Pos, p.Pos);
                s.WindUpAt = p.Pos;
                s.WindUpRound = b.Round;
                s.WindUp = m.WindUp ? (int)k : 0;
            }
            u.Facing = DirUtil.Toward(u.Pos, s.WindUpAt, u.Facing);
            u.Intent = new Intent { Kind = m.WindUp ? IntentKind.WindUp : IntentKind.Zone, Card = k, From = u.Pos, PlanAt = s.WindUpAt, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
            claimed.Add(b.Grid.Index(u.Pos));
            return true;
        }


        internal static List<Pos> Cells(Unit u) { return u.Cards != null && u.Cards.WindUpCells != null ? new List<Pos>(u.Cards.WindUpCells) : new List<Pos>(); }

        internal static void Act(Battle b, Unit u, ModCard m, CardDef c)
        {
            Unit p = b.TargetFor(u);
            if (u.Intent.Kind == IntentKind.WindUp) { u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing); return; }
            var hits = new List<int>();
            if (m.Shaped) Shape(b, u, m, c, hits); else Chase(b, u, m, c, p, hits);
            if (!u.Down && !b.IsOver && !b.WaylayCutNow(u)) b.Moments.CardPlayed.Run(new BattleCtx(b, u) { Found = hits });
        }

        private static void Chase(Battle b, Unit u, ModCard m, CardDef c, Unit p, List<int> hits)
        {
            bool reaches;
            b.EnemyMoveToward(u, b.CardLanding(u, p.Pos, out reaches), b.CardMove(u));
            if (u.Down || b.IsOver || !b.Grid.Adjacent(u.Pos, p.Pos)) return;
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            Strike(b, u, m, c, p, hits);
            if (hits.Count > 0 && m.Leave != null) PoolsState.Lay(b, new List<Pos> { p.Pos }, m);
        }

        private static void Shape(Battle b, Unit u, ModCard m, CardDef c, List<int> hits)
        {
            CardState s = u.Cards;
            try
            {
                if (b.WaylayCutNow(u)) return;
                List<Pos> cells = Cells(u);
                u.Facing = DirUtil.Toward(u.Pos, s.WindUpAt, u.Facing);
                b.Emit(EventType.HardCard, u.Id, -1, (int)m.Kind, u.Pos, s.WindUpAt);
                foreach (Unit t in b.Units.FindAll(x => x.IsAlly && !x.Down && cells.Contains(x.Pos)))
                {
                    if (m.Strike) Strike(b, u, m, c, t, hits); else hits.Add(t.Id);
                    if (u.Down || b.IsOver || b.WaylayCutNow(u)) return;
                }
                if (m.Leave != null) PoolsState.Lay(b, cells, m);
            }
            finally { s.WindUp = 0; s.WindUpCells = null; }
        }

        private static void Strike(Battle b, Unit u, ModCard m, CardDef c, Unit t, List<int> hits)
        {
            AttackResult r = b.EnemyAttack(u, t, c.HitBonus, 0);
            b.AfterCardHit(u, c, t, r);
            if (!r.MainLanded || !r.Struck) return;
            hits.Add(t.Id);
            if (m.Pain > 0 && !t.Down && !b.IsOver) b.ResolveAttack(AttackSpecs.FoeAche(b, u, t, m.Pain));
        }
    }





    public sealed class PoolsState : RoomState
    {
        public struct Pool { public Pos Pos; public int Left, Damage, Pain; public string Card; }

        private const int Width = 5;

        private int[] _data = new int[0];
        private string[] _cards = new string[0];

        public override string Id { get { return "pools"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _cards.Length == 0; } }
        public override BattleState Copy() { return new PoolsState { _data = (int[])_data.Clone(), _cards = (string[])_cards.Clone() }; }

        public override void Visit(RecVisitor v)
        {
            _data = v.IA("data", _data) ?? new int[0];
            _cards = v.SA("cards", _cards) ?? new string[0];
            if (_data.Length != _cards.Length * Width) throw new FormatException("地上的几片，格数和数对不上");
        }

        private Pool At(int i) { return new Pool { Pos = new Pos(_data[i * Width], _data[i * Width + 1]), Left = _data[i * Width + 2], Damage = _data[i * Width + 3], Pain = _data[i * Width + 4], Card = _cards[i] }; }

        public static List<Pool> All(Battle b)
        {
            var l = new List<Pool>();
            PoolsState s = b.States.Get<PoolsState>();
            for (int i = 0; s != null && i < s._cards.Length; i++) l.Add(s.At(i));
            return l;
        }

        public static Pool? On(Battle b, Pos c)
        {
            PoolsState s = b.States.Get<PoolsState>();
            for (int i = 0; s != null && i < s._cards.Length; i++) if (s._data[i * Width] == c.X && s._data[i * Width + 1] == c.Y) return s.At(i);
            return null;
        }

        private static void Set(Battle b, List<Pool> pools)
        {
            if (pools.Count == 0) { b.States.Drop<PoolsState>(); return; }
            var s = new PoolsState { _data = new int[pools.Count * Width], _cards = new string[pools.Count] };
            for (int i = 0; i < pools.Count; i++)
            {
                Pool p = pools[i];
                new[] { p.Pos.X, p.Pos.Y, p.Left, p.Damage, p.Pain }.CopyTo(s._data, i * Width);
                s._cards[i] = p.Card;
            }
            b.States.Put(s);
        }

        public static void Lay(Battle b, List<Pos> cells, ModCard m)
        {
            List<Pool> all = All(b).FindAll(p => !cells.Contains(p.Pos));
            foreach (Pos c in cells) if (!b.ClosedDoorAt(c)) all.Add(new Pool { Pos = c, Left = m.Leave.Rounds, Damage = m.Leave.Damage, Pain = m.Leave.Pain, Card = m.Id });
            Set(b, all);
        }


        internal static void Burn(Battle b, Unit t, Pos at)
        {
            Pool? on = On(b, at);
            if (on == null || t.Down || b.IsOver) return;
            Pool p = on.Value;
            b.Emit(EventType.PoolBurn, t.Id, -1, (int)ModCards.KindFor(p.Card), at, at);
            int rehearsed = b.Rehearsed != null ? b.Rehearsed.Count : 0;
            if (p.Damage > 0) b.ResolveAttack(AttackSpecs.Pool(b, t, at, p.Damage));
            if (p.Pain > 0 && !t.Down && !b.IsOver) b.ResolveAttack(AttackSpecs.PoolPain(b, t, at, p.Pain));

            for (int i = rehearsed; b.Rehearsed != null && i < b.Rehearsed.Count; i++) b.Rehearsed[i].Pool = true;
        }


        internal static void RoundEnd(Battle b)
        {
            if (b.States.Get<PoolsState>() == null || b.IsOver) return;
            foreach (Unit t in b.Units.FindAll(x => x.IsAlly && !x.Down)) Burn(b, t, t.Pos);
            var left = new List<Pool>();
            foreach (Pool p in All(b)) if (p.Left > 1) left.Add(new Pool { Pos = p.Pos, Left = p.Left - 1, Damage = p.Damage, Pain = p.Pain, Card = p.Card });
            Set(b, left);
        }
    }
}
