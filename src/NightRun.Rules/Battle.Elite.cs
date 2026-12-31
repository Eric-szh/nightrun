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

        Wrecker = 9,
    }






    public sealed partial class Battle
    {

        public static bool HasAffix(Unit u, EliteAffix a) { EliteAffixDef d = AffixOf(u); return d != null && d.Gives(a); }


        public static EliteAffixDef AffixOf(Unit u) { return u.Affix != null && FoeTiers.Of(u).Affixes ? EliteAffixes.Of(u.Affix) : null; }




        private static bool ElitePierces(Unit shooter) { return HasAffix(shooter, EliteAffix.Pierce); }


        internal int EliteSwiftBonus(Unit u) { return HasAffix(u, EliteAffix.Swift) ? Cfg.EliteSwiftCells : 0; }



        private bool _eliteRetorting;





        private void EliteRetort(Unit by, Unit t)
        {
            if (_eliteRetorting || t == null || !HasAffix(t, EliteAffix.Retaliate) || t.Down || t.Surrendered || t.StunTurns > 0) return;
            if (t.Mood != Mood.Hostile || by == null || by.Down || !Grid.Adjacent(t.Pos, by.Pos)) return;
            if (PainStuck(t)) return;
            _eliteRetorting = true;
            try
            {
                EnemyAttack(t, by, 0, 0);
            }
            finally { _eliteRetorting = false; }
        }




        internal void EliteNoteFoeDown(Unit down)
        {
            if (down == null || down.IsAlly || down.Pest) return;
            foreach (Unit e in Units)
                if (e != down && HasAffix(e, EliteAffix.Frenzy) && !e.Down && e.Body == BodyState.Up && !e.Surrendered) EliteHandsState.Add(e);
        }


        public int EliteExtraActs(Unit u)
        {
            if (!FoeTiers.Of(u).Affixes) return 0;
            int n = EliteHandsState.Of(u) + (u.Grudge ? 1 : 0);
            if (HasAffix(u, EliteAffix.LastStand) && u.MaxHp > 0 && u.Hp * 100 <= u.MaxHp * Cfg.EliteLastStandPct) n++;
            return Math.Min(2, n);
        }





        internal void EliteRunExtraActs(Unit u)
        {
            int n = EliteExtraActs(u);
            EliteHandsState.Clear(u);
            for (int i = 0; i < n && !IsOver; i++)
            {
                if (u.Intent.Kind == IntentKind.Struggle) return;
                if (u.Down || u.Surrendered || u.Mood != Mood.Hostile || u.StunTurns > 0 || u.Brain == null || PainStuck(u)) return;
                CardState s = u.Cards;
                if (s != null && s.WindUp != 0) return;
                if (s != null) { s.Drawn = 0; s.DrawnRound = 0; }
                IntentPlan.Make(this, u, PlanWhen.Extra, _claimed);
                if (u.Intent.Kind == IntentKind.Struggle) { u.Intent = new Intent(); return; }
                if (u.Intent.Card == CardKind.GunBand) ApplyCard(u, CardKind.SeekFire, _claimed);
                EmitIntent(u);
                SnipeAtStart(u);
                if (u.Down || IsOver) return;
                _actingUnitId = u.Id;
                u.Brain.Act(this, u);
                _actingUnitId = -1;
            }
        }




        public bool UnderOverwatch(Unit u)
        {
            if (u == null || u.IsAlly || FoeTiers.Of(u).Firm) return false;
            foreach (Unit e in Units)
                if (HasAffix(e, EliteAffix.Overwatch) && !e.Down && e.Body == BodyState.Up && !e.Surrendered && e.StunTurns <= 0 && CanSee(e.Pos, u.Pos)) return true;
            return false;
        }





        internal bool EliteShrugsStun(Unit victim)
        {
            if (!StunFreeNow(victim)) return false;
            Emit(EventType.StunShrugged, victim.Id, 0, 0, victim.Pos, victim.Pos);
            return true;
        }


        public List<Unit> FlashStunnedBy(Pos c, Unit thrower, int radius)
        {
            List<Unit> list = FlashedBy(c, thrower, radius);
            list.RemoveAll(u => (!u.IsAlly && StunFreeNow(u)) || !AttackResolver.Stunnable(this, u));
            return list;
        }


        internal bool StunFreeNow(Unit u) { return FoeTiers.Of(u).WakesFree && JustWoke(u); }


        internal bool JustWoke(Unit u, int ahead = 0) { return u.StunFreeRound > 0 && u.StunFreeRound == Round + ahead; }


        internal bool StunFreeNext(Unit u) { return FoeTiers.Of(u).WakesFree && (u.StunTurns > 0 || JustWoke(u, 1)); }







        public Unit LeaderOf(Unit u)
        {
            if (u == null || u.IsAlly || u.Pest || FoeTiers.Of(u).Leads || u.Down || u.Surrendered || u.Panicked || u.Mood != Mood.Hostile) return null;
            Unit best = null;
            int bestD = int.MaxValue;
            foreach (Unit e in Units)
            {
                if (!FoeTiers.Of(e).Leads || e.Down || e.Body != BodyState.Up || e.Surrendered || e.StunTurns > 0 || e.Mood != Mood.Hostile) continue;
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





        internal bool Knows(Unit u, FoeHabit h)
        {
            if ((FoeTiers.Of(u).Habits & h) != 0) return true;
            Unit leader = LeaderOf(u);
            if (leader == null) return false;
            FoeTier t = FoeTiers.Of(leader);
            return (t.Lends & h) != 0 || (t.LendsFlanker & h) != 0 && Flanks(u);
        }


        private bool AvoidsFriendlyLine(Unit u) { return u.Gun != null && Knows(u, FoeHabit.ClearLine); }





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
