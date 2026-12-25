using System.Collections.Generic;

namespace NightRun.Rules
{



    public sealed class LookedState : UnitState
    {
        private List<Pos> _cells = new List<Pos>();

        public override string Id { get { return "looked_at"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _cells.Count == 0; } }
        public override BattleState Copy() { return new LookedState { _cells = new List<Pos>(_cells) }; }
        public override void Visit(RecVisitor v) { _cells = v.PL("Cells", _cells) ?? new List<Pos>(); }

        internal static bool Has(Unit u, Pos c) { LookedState s = u.State<LookedState>(); return s != null && s._cells.Contains(c); }

        internal static void Saw(Unit u, Pos c)
        {
            LookedState s = u.State<LookedState>();
            if (s == null) s = new LookedState();
            if (!s._cells.Contains(c)) s._cells.Add(c);
            u.States.Put(s);
        }
    }





    internal static class AllySight
    {
        private static AllyUnseen Of(Battle b, Unit a)
        {
            if (a.Id == Battle.HeroId) return AllyUnseen.You;
            AllyDef d = AllyRules.Of(b, a);
            return d != null ? d.Unseen : AllyUnseen.You;
        }


        internal static bool GivesAway(Battle b, Unit a) { return Of(b, a) == AllyUnseen.You; }


        internal static bool Ignored(Battle b, Unit a) { return Of(b, a) == AllyUnseen.Ignore; }





        internal static void LookAround(Battle b, bool foesMoving)
        {
            for (int i = b.CasingWalks.Count - 1; i >= 0; i--)
                if (b.CasingWalks[i].About != 0 && !Walking(b, b.CasingWalks[i])) b.EndCasingWalk(b.CasingWalks[i].UnitId, false);
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit a = b.Units[i];
                Pos at;
                Unit u = Viewer(b, a, out at);
                if (u != null) b.SendToFriend(u, a, at, foesMoving);
            }
        }


        internal static bool Draws(Battle b, Unit u)
        {
            Pos at;
            for (int i = 0; i < b.Units.Count; i++) if (Viewer(b, b.Units[i], out at) == u) return true;
            return false;
        }

        private static bool Walking(Battle b, LookWalk w)
        {
            Unit u = b.Find(w.UnitId);
            return u != null && !u.Down && u.Mood == Mood.Unaware;
        }

        private static Unit Viewer(Battle b, Unit a, out Pos at)
        {
            at = a.Pos;
            if (!a.IsAlly || a.Id == Battle.HeroId || !Battle.InPlay(a) || Of(b, a) != AllyUnseen.Look) return null;
            foreach (LookWalk w in b.CasingWalks) if (w.About != 0 && (w.About == a.Id || w.Spot == a.Pos) && Walking(b, w)) return null;
            return Nearest(b, a, ref at);
        }


        private static Unit Nearest(Battle b, Unit a, ref Pos at)
        {
            Pos c = a.Pos;
            Unit u = b.NearestLurable(c, x => !LookedState.Has(x, c) && b.SeesAlly(x, a, false));
            List<Pos> path = b.WalkedJust;
            if (u != null || path == null || path.Count < 2 || path[path.Count - 1] != a.Pos) return u;
            for (int k = path.Count - 2; k >= 0 && u == null; k--)
            {
                c = at = path[k];
                u = b.NearestLurable(c, x => !LookedState.Has(x, c) && b.SeesAllyAt(x, a, c, false) && !b.SeesAlly(x, a, false));
            }
            return u;
        }
    }
}
