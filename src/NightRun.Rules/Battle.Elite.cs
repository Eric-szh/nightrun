using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum EliteAffix
    {
        None = 0,

        Shield = 1,

        Pierce = 2,

        Retaliate = 3,

        Swift = 4,

        Frenzy = 5,

        Overwatch = 6,

        Cover = 7,

        LastStand = 8,
    }






    public sealed partial class Battle
    {

        public static bool IsElite(Unit u) { return u != null && !u.IsAlly && u.Tier >= 2; }


        public static bool HasAffix(Unit u, EliteAffix a) { return IsElite(u) && u.Affix == (int)a; }


        public static string AffixKey(int affix) { return "nightrun.elite.affix." + affix; }







        private int EliteShieldCut(Unit t, int dmg)
        {
            if (dmg <= 0 || !HasAffix(t, EliteAffix.Shield) || !AllyActing || ActingAlly == null) return dmg;
            if (!InFront(t, ActingAlly.Pos)) return dmg;
            return dmg * Cfg.EliteShieldFrontPct / 100;
        }


        private static bool ElitePierces(Unit shooter) { return HasAffix(shooter, EliteAffix.Pierce); }


        private int EliteSwiftBonus(Unit u) { return HasAffix(u, EliteAffix.Swift) ? Cfg.EliteSwiftCells : 0; }



        private bool _eliteRetorting;





        private void EliteRetort(Unit t)
        {
            if (_eliteRetorting || t == null || !HasAffix(t, EliteAffix.Retaliate) || t.Down || t.Surrendered || t.StunTurns > 0) return;
            if (t.Mood != Mood.Hostile || ActingAlly == null || ActingAlly.Down || !Grid.Adjacent(t.Pos, ActingAlly.Pos)) return;
            if (t.FeelsPain && PainStuck(t)) return;
            _eliteRetorting = true;
            try
            {
                EnemyAttack(t, ActingAlly, 0, 0);
            }
            finally { _eliteRetorting = false; }
        }




        private void EliteNoteFoeDown(Unit down)
        {
            if (down == null || down.IsAlly || down.Pest) return;
            foreach (Unit e in Units)
                if (e != down && HasAffix(e, EliteAffix.Frenzy) && !e.Down && e.Body == BodyState.Up && !e.Surrendered) e.ExtraActs++;
        }


        public int EliteExtraActs(Unit u)
        {
            if (!IsElite(u)) return 0;
            int n = u.ExtraActs;
            if (HasAffix(u, EliteAffix.LastStand) && u.MaxHp > 0 && u.Hp * 100 <= u.MaxHp * Cfg.EliteLastStandPct) n++;
            return Math.Min(2, n);
        }





        internal void EliteRunExtraActs(Unit u)
        {
            int n = EliteExtraActs(u);
            u.ExtraActs = 0;
            for (int i = 0; i < n && !IsOver; i++)
            {
                if (u.Down || u.Surrendered || u.Mood != Mood.Hostile || u.StunTurns > 0 || u.Brain == null || PainStuck(u)) return;
                CardState s = u.Cards;
                if (s != null && s.WindUp != 0) return;
                u.Intent = new Intent();
                if (s != null) { s.Drawn = 0; s.DrawnRound = 0; }
                u.Brain.Plan(this, u, _claimed);
                if (u.Intent.Card == CardKind.GunBand) ApplyCard(u, CardKind.SeekFire, _claimed);
                Emit(EventType.Intent, u.Id, u.Intent.TargetId, (int)u.Intent.Kind, u.Pos, u.Intent.Dest);
                _actingUnitId = u.Id;
                u.Brain.Act(this, u);
                _actingUnitId = -1;
            }
        }




        public bool UnderOverwatch(Unit u)
        {
            if (u == null || u.IsAlly || IsElite(u)) return false;
            foreach (Unit e in Units)
                if (HasAffix(e, EliteAffix.Overwatch) && !e.Down && e.Body == BodyState.Up && !e.Surrendered && e.StunTurns <= 0 && CanSee(e.Pos, u.Pos)) return true;
            return false;
        }


        private bool EliteHoldsOn(Unit u) { return IsElite(u) || UnderOverwatch(u); }





        private bool EliteShrugsStun(Unit victim)
        {
            if (!IsElite(victim) || victim.StunFreeRound <= 0 || victim.StunFreeRound != Round) return false;
            Emit(EventType.StunShrugged, victim.Id, 0, 0, victim.Pos, victim.Pos);
            return true;
        }







        public Unit LeaderOf(Unit u)
        {
            if (u == null || u.IsAlly || u.Pest || IsElite(u) || u.Down || u.Surrendered || u.Panicked || u.Mood != Mood.Hostile) return null;
            Unit best = null;
            int bestD = int.MaxValue;
            foreach (Unit e in Units)
            {
                if (!IsElite(e) || e.Down || e.Body != BodyState.Up || e.Surrendered || e.StunTurns > 0 || e.Mood != Mood.Hostile) continue;
                int d = Cheb(u.Pos, e.Pos);
                if (d < bestD || (d == bestD && e.Id < best.Id)) { best = e; bestD = d; }
            }
            return best;
        }


        private List<Unit> LedBy(Unit leader, bool gunners)
        {
            var list = new List<Unit>();
            foreach (Unit a in Units)
                if (LeaderOf(a) == leader && (a.Gun != null) == gunners && a.Body == BodyState.Up) list.Add(a);
            list.Sort((x, y) => x.Id.CompareTo(y.Id));
            return list;
        }





        public bool IsPinner(Unit u)
        {
            Unit leader = LeaderOf(u);
            if (leader == null || u.Gun == null) return false;
            List<Unit> g = LedBy(leader, true);
            return g.Count >= 2 && g[0] == u;
        }


        private bool Flanks(Unit u)
        {
            Unit leader = LeaderOf(u);
            if (leader == null || u.Gun == null) return false;
            List<Unit> g = LedBy(leader, true);
            return g.Count >= 2 && g[0] != u;
        }





        public bool MayAdvance(Unit u)
        {
            Unit leader = LeaderOf(u);
            if (leader == null || u.Gun == null) return true;
            List<Unit> g = LedBy(leader, true);
            if (g.Count < 2) return true;
            return g[Math.Abs(Round) % g.Count] == u;
        }


        public bool AllyOnLine(Unit shooter, Pos stand, Pos at)
        {
            int x0 = stand.X, y0 = stand.Y, x1 = at.X, y1 = at.Y;
            int dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx - dy;
            int guard = 0;
            while (guard++ < 200)
            {
                if (x0 == x1 && y0 == y1) return false;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
                if (x0 == x1 && y0 == y1) return false;
                var c = new Pos(x0, y0);
                foreach (Unit a in Units)
                    if (a != shooter && !a.IsAlly && !a.Down && a.Body == BodyState.Up && a.Pos == c) return true;
            }
            return false;
        }


        private bool AvoidsFriendlyLine(Unit u) { return u.Gun != null && (u.Tier >= 1 || LeaderOf(u) != null); }





        private bool FlankCell(Unit u, int[] dist, Pos playerAt, Func<Pos, bool> allowed, out Pos spot)
        {
            spot = u.Pos;
            Unit leader = LeaderOf(u);
            if (leader == null || u.Gun != null) return false;
            List<Unit> melee = LedBy(leader, false);
            if (melee.Count < 2) return false;
            Unit first = null;
            foreach (Unit m in melee) if (m != u && m.Id < u.Id && m.Intent.Dest != m.Pos && Grid.Adjacent(m.Intent.Dest, playerAt)) { first = m; break; }
            int best = -1, bestKey = int.MinValue, bestSteps = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                Pos c = Grid.At(i);
                if (!Grid.Adjacent(c, playerAt) || (dist[i] > 0 && IsOccupied(c)) || !allowed(c)) continue;

                int key = first != null ? Cheb(c, first.Intent.Dest) * 10 : -Cheb(c, Entry) * 10;
                if (key > bestKey || (key == bestKey && dist[i] < bestSteps)) { best = i; bestKey = key; bestSteps = dist[i]; }
            }
            if (best < 0) return false;
            spot = Grid.At(best);
            return true;
        }
    }
}
