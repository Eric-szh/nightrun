using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class GuardState : RoomState
    {
        private string[] _packs = new string[0];
        private int[] _at = new int[0];
        internal bool Stirred { get; private set; }

        public override string Id { get { return "guards"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _packs.Length == 0; } }
        public override BattleState Copy() { return new GuardState { _packs = (string[])_packs.Clone(), _at = (int[])_at.Clone(), Stirred = Stirred }; }
        public override void Visit(RecVisitor v)
        {
            _packs = v.SA("packs", _packs) ?? new string[0];
            _at = v.IA("at", _at) ?? new int[0];
            Stirred = v.B("stirred", Stirred);
            if (_at.Length != _packs.Length * 2) throw new System.FormatException("守着的几窝，格数和窝数对不上");
        }

        internal void Stir(bool on) { Stirred = on; }

        internal bool At(string pack, out Pos at)
        {
            int i = System.Array.IndexOf(_packs, pack);
            at = i < 0 ? default(Pos) : new Pos(_at[i * 2], _at[i * 2 + 1]);
            return i >= 0;
        }

        internal static void Set(Battle b, Pos? at)
        {
            var packs = new List<string>();
            var cells = new List<int>();
            foreach (Unit u in b.Units)
            {
                if (!Packs.Guarding(u) || packs.Contains(Packs.PackOf(u))) continue;
                Pos c = at ?? Middle(b, u);
                packs.Add(Packs.PackOf(u));
                cells.Add(c.X);
                cells.Add(c.Y);
            }
            if (packs.Count > 0) b.States.Put(new GuardState { _packs = packs.ToArray(), _at = cells.ToArray() });
        }

        private static Pos Middle(Battle b, Unit u)
        {
            int x = 0, y = 0, n = 0;
            foreach (Unit o in b.Units) if (Packs.SamePack(u, o)) { x += o.Pos.X; y += o.Pos.Y; n++; }
            return new Pos((2 * x + n) / (2 * n), (2 * y + n) / (2 * n));
        }
    }







    public static class Packs
    {

        internal static string PackOf(Unit u)
        {
            AuthorFoe f = u.Def.Theirs;
            return f == null ? null : f.Pack != null ? f.Source + ":" + f.Pack : f.Guard != null ? f.Id : null;
        }

        internal static bool SamePack(Unit a, Unit b) { string p = PackOf(a); return p != null && !b.IsAlly && p == PackOf(b); }


        public static bool Neutral(Unit u) { return u.Attitude == Attitude.Neutral && u.Mood == Mood.Pacified && !u.Down; }


        public static bool Guarding(Unit u) { return !u.IsAlly && !u.Down && u.Mood == Mood.Pacified && u.Def.Theirs != null && u.Def.Theirs.Guard != null; }

        private static bool Kin(Unit a, Unit b) { return SamePack(a, b) || a.Attitude == Attitude.Neutral && b.Attitude == Attitude.Neutral; }


        internal static void Spread(Battle b, Unit u, Unit at)
        {
            if (PackOf(u) == null && u.Attitude != Attitude.Neutral) return;
            foreach (Unit o in b.Units.ToArray()) if (o != u && !o.IsAlly && o.Mood != Mood.Hostile && Kin(u, o)) b.BecomeHostile(o, at);
        }




        public static HashSet<Pos> GuardCells(this Battle b)
        {
            GuardState s = b.States.Get<GuardState>();
            if (s == null) return null;
            HashSet<Pos> all = null;
            foreach (Unit u in b.Units)
            {
                Pos at;
                if (!Guarding(u) || !s.At(PackOf(u), out at)) continue;
                if (all == null) all = new HashSet<Pos>();
                Ring(b, at, u.Def.Theirs.Guard.Value, all);
            }
            return all;
        }

        private static void Ring(Battle b, Pos at, int cells, HashSet<Pos> into)
        {
            for (int y = at.Y - cells; y <= at.Y + cells; y++)
                for (int x = at.X - cells; x <= at.X + cells; x++)
                {
                    var c = new Pos(x, y);
                    if (b.Grid.InBounds(c) && b.Grid.Within(at, c, cells) && b.Grid.Get(c) != Terrain.FullCover && b.Grid.Get(c) != Terrain.Void) into.Add(c);
                }
        }

        internal static bool InRing(Battle b, Pos c) { HashSet<Pos> ring = b.GuardCells(); return ring != null && ring.Contains(c); }


        internal static void Trespass(Battle b, Unit who, Pos c)
        {
            GuardState s = b.States.Get<GuardState>();
            if (s == null) return;
            foreach (Unit u in b.Units.ToArray())
            {
                Pos at;
                if (!Guarding(u) || !s.At(PackOf(u), out at) || !b.Grid.Within(at, c, u.Def.Theirs.Guard.Value)) continue;
                b.BecomeHostile(u, who);
            }
        }


        internal static void Stir(Battle b)
        {
            GuardState s = b.States.Get<GuardState>();
            if (s != null) s.Stir(true);
        }


        internal static void Look(Battle b)
        {
            GuardState s = b.States.Get<GuardState>();
            if (s == null) return;
            foreach (Unit u in b.Units.ToArray()) if (Guarding(u) && (s.Stirred || u.HurtByPlayer)) b.BecomeHostile(u);
            s.Stir(false);
            foreach (Unit a in b.Allies) if (!a.Down) Trespass(b, a, a.Pos);
        }




        internal static bool Routed(Battle b, Unit u)
        {
            AuthorFoe f = u.Def.Theirs;
            if (f == null || f.RoutPct == null || PackOf(u) == null) return false;
            int all = 0, down = 0;
            foreach (Unit o in b.Units) if (SamePack(u, o)) { all++; if (o.Down) down++; }
            return down > 0 && down * 100 >= f.RoutPct.Value * all;
        }


        internal static bool Bolts(Battle b, Unit u)
        {
            return u.Def.Theirs != null && u.Mood == Mood.Hostile && !u.Panicked && (u.Def.Theirs.RunsWhenAlerted || Routed(b, u));
        }


        internal static bool PlansBolt(BattleCtx c)
        {
            if (!Bolts(c.B, c.U)) return false;
            c.B.PlanPanic(c.U, c.Claimed);
            return true;
        }


        internal static void Fell(Battle b, Unit u)
        {
            if (u.Def.Theirs == null) return;
            if (u.LastHitByPlayer) Stir(b);
            foreach (Unit o in b.Units.ToArray()) if (o != u && SamePack(u, o)) b.BecomeHostile(o);
            if (!u.Panicked && !u.Surrendered) Drop(b, u);
            Scatter(b, u);
        }


        internal static void Scatter(Battle b, Unit u)
        {
            foreach (Unit o in b.Units.ToArray()) if (o != u && !o.Down && SamePack(u, o) && Routed(b, o))
                {
                    if (o.Id == b.AlarmRunnerId) b.AlarmRunnerId = -1;
                    b.Replan(o);
                }
        }




        internal static void Drop(Battle b, Unit u)
        {
            AuthorFoe f = u.Def.Theirs;
            if (f != null && (f.CarriesItem != null || f.CarriesMoney > 0)) b.Moments.Dropped.Run(new BattleCtx(b, u));
        }
    }
}
