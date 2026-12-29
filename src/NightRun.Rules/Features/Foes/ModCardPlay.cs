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
            if (!u.Down && !b.IsOver && !b.HandsStopped(u)) b.Moments.CardPlayed.Run(new BattleCtx(b, u) { Found = hits });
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
}
