using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRun.Rules
{

    internal abstract class MomentNews
    {
        internal GunRef Gun;
        internal abstract void Write(Row d, ModBook book, string source);
    }


    internal abstract class LoadNews : MomentNews
    {
        protected readonly HeldItem Held;
        protected readonly bool Under;

        protected LoadNews(HeldItem held, bool under) { Held = held; Under = under; Gun = GunRef.Of(held.Weapon); }

        protected int InGun { get { return Under ? Held.Weapon.UnderLoaded : Held.Loaded; } }
        protected AmmoKind Kind { get { return Under ? Held.Weapon.UnderKind : Held.Rounds; } }
    }


    internal sealed class FiredNews : LoadNews
    {
        private sealed class Mark { internal Unit U; internal int Hits, Lost; }

        internal readonly Unit By;
        private readonly string _mode;
        private readonly AmmoKind _rounds;
        private readonly int _before;
        private readonly List<Mark> _marks = new List<Mark>();
        private readonly List<Pos> _cells = new List<Pos>();

        internal int Went;
        internal bool Jammed;

        internal FiredNews(Unit by, HeldItem held, string mode, bool under) : base(held, under) { By = by; _mode = mode; _rounds = Kind; _before = InGun; }


        internal void Hit(Unit u, int pellets, int hp)
        {
            Mark m = _marks.Find(x => x.U == u);
            if (m == null) _marks.Add(m = new Mark { U = u });
            m.Hits += Math.Max(1, pellets);
            m.Lost += hp;
        }


        internal void Through(Battle b, ShotLine L, BulletEnd e)
        {
            double dx = e.EndX - L.OX, dy = e.EndY - L.OY, reach;
            bool wall;
            List<Pos> path = b.Grid.BulletRay(L.From, Math.Atan2(dy, dx), Math.Sqrt(dx * dx + dy * dy), b.ClosedDoorAt, out wall, out reach, L.OX - L.From.X, L.OY - L.From.Y);
            Along(path, path.Count - (wall ? 1 : 0));
            if (e.Victim != null) Add(e.Cell);
        }


        internal void Along(List<Pos> path, int n) { for (int i = 0; i < n; i++) Add(path[i]); }


        internal void Through(Battle b, Pos from, Pos to)
        {
            bool wall;
            List<Pos> path = b.Grid.BulletPath(from, to, 0, b.ClosedDoorAt, out wall);
            Along(path, path.Count - (wall ? 1 : 0));
        }


        internal void Blast(List<Pos> cells) { Along(cells, cells.Count); }

        private void Add(Pos c) { if (c != By.Pos && !_cells.Contains(c)) _cells.Add(c); }

        internal override void Write(Row d, ModBook book, string source)
        {
            d["mode"] = _mode; d["rounds"] = ModStats.Snake(_rounds.ToString()); d["under"] = Under;
            d["before"] = _before; d["loaded"] = InGun; d["shots"] = Went; d["jammed"] = Jammed;
            d["hits"] = _marks.ConvertAll(m => new Row(3) { { "who", ModFacts.Person(book, source, m.U) }, { "hits", m.Hits }, { "hp", m.Lost } }).ToArray();
            d["cells"] = _cells.ConvertAll(AuthorCalls.Cell).ToArray();
        }


        internal static void Tell(Battle b, List<FiredNews> all)
        {
            foreach (FiredNews n in all) b.Moments.Fired.Run(new BattleCtx(b, n.By) { News = n });
        }
    }


    internal sealed class ReloadedNews : LoadNews
    {
        private ReloadedNews(HeldItem held, bool under) : base(held, under) { }

        internal override void Write(Row d, ModBook book, string source)
        {
            bool cell = !Under && Held.Weapon.EatsCells;
            d["what"] = Under ? "under" : cell ? "cell" : "magazine";
            d["loaded"] = InGun;
            if (!cell) d["rounds"] = ModStats.Snake(Kind.ToString());
        }


        internal static void Tell(Battle b, Unit who, HeldItem held, bool under)
        {
            if (held.Weapon.No != 0 && b.Moments.Reloaded.Steps.Length > 0) b.Moments.Reloaded.Run(new BattleCtx(b, who) { News = new ReloadedNews(held, under) });
        }
    }


    internal class HurtNews : MomentNews
    {
        private readonly HitSource _from;
        private readonly int _hp;
        private readonly bool _extra;

        protected HurtNews(in HitSource from, int hp, WeaponSpec w, Battle b) { _from = from; _hp = hp; _extra = b.Running.Inside(b.Moments.Fired); Gun = GunRef.Of(w); }

        internal override void Write(Row d, ModBook book, string source)
        {
            if (_from.By != null) d["by"] = ModFacts.Person(book, source, _from.By);
            d["hp"] = _hp;
            d["way"] = ModStats.Snake(_from.From.ToString());
            d["extra"] = _extra;
        }


        internal static void Tell(Battle b, Unit t, int hp, in HitSource from, WeaponSpec w)
        {
            if (hp > 0 && b.Moments.Hurt.Steps.Length > 0) b.Moments.Hurt.Run(new BattleCtx(b, t) { News = new HurtNews(from, hp, w, b) });
        }
    }


    internal sealed class StruckNews : HurtNews
    {
        private readonly bool _crit;

        private readonly int _absorbed;

        private StruckNews(int hp, Blow h, Battle b) : base(h.Cause, hp, h.Weapon, b) { _crit = h.Crit != 100; _absorbed = h.Absorbed; }

        internal override void Write(Row d, ModBook book, string source)
        {
            base.Write(d, book, source);
            d["crit"] = _crit;
            d["absorbed"] = _absorbed;
        }

        internal static void Tell(Battle b, Unit t, int hp, Blow h)
        {
            if (b.Moments.Struck.Steps.Length > 0) b.Moments.Struck.Run(new BattleCtx(b, t) { News = new StruckNews(hp, h, b) });
        }
    }


    internal sealed class DodgedNews : MomentNews
    {
        internal readonly Unit Who;
        private readonly Unit _by;
        private readonly HitFrom _way;
        internal int Times;

        internal DodgedNews(Unit who, Unit by, HitFrom way) { Who = who; _by = by; _way = way; }

        internal override void Write(Row d, ModBook book, string source)
        {
            d["by"] = ModFacts.Person(book, source, _by);
            d["way"] = ModStats.Snake(_way.ToString());
            d["times"] = Times;
        }


        internal static void Tell(Battle b, List<DodgedNews> all)
        {
            foreach (DodgedNews n in all) b.Moments.Dodged.Run(new BattleCtx(b, n.Who) { News = n });
        }
    }
}
