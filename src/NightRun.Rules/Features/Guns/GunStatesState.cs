using System.Collections.Generic;

namespace NightRun.Rules
{

    public readonly struct GunRef
    {
        internal readonly string Id;
        internal readonly int No;
        public GunRef(string id, int no) { Id = id; No = no; }
        internal static GunRef Of(WeaponSpec w) { return w != null ? new GunRef(w.Id, w.No) : default(GunRef); }
    }


    public sealed class GunStatesState : UnitState
    {
        private sealed class Entry
        {
            internal int No;
            internal StateBag Bag = new StateBag();

            internal static void Visit(RecVisitor v, Entry e)
            {
                e.No = v.I("No", e.No);
                v.States("states", e.Bag);
            }
        }

        private readonly List<Entry> _all = new List<Entry>();

        public override string Id { get { return "gun_states"; } }
        public override Ends Ends { get { return Ends.Trip; } }
        public override bool Blank { get { return _all.Count == 0; } }

        public override BattleState Copy() { return Each(b => b.Copy()); }


        internal override BattleState Carry() { return Each(b => b.Carry()); }

        private GunStatesState Each(System.Func<StateBag, StateBag> f)
        {
            var s = new GunStatesState();
            foreach (Entry e in _all)
            {
                StateBag b = f(e.Bag);
                if (b.Count > 0) s._all.Add(new Entry { No = e.No, Bag = b });
            }
            return s;
        }

        public override void Visit(RecVisitor v)
        {
            List<Entry> l = v.LO("Guns", v.Reading ? new List<Entry>() : _all, Entry.Visit);
            if (!v.Reading) return;
            _all.Clear();
            if (l != null) _all.AddRange(l);
        }

        internal void Mix(ref ulong h) { foreach (Entry e in _all) { ActMemo.Mix(ref h, e.No); ActMemo.Bag(ref h, e.Bag); } }


        public static StateBag Of(StateBag hero, int no)
        {
            GunStatesState s = hero != null ? hero.Get<GunStatesState>() : null;
            Entry e = s != null ? s._all.Find(x => x.No == no) : null;
            return e != null ? e.Bag : null;
        }


        public static StateBag Open(StateBag hero, int no)
        {
            StateBag b = Of(hero, no);
            if (b != null) return b;
            GunStatesState s = hero.Get<GunStatesState>();
            if (s == null) { hero.Put(new GunStatesState()); s = hero.Get<GunStatesState>(); }
            var e = new Entry { No = no };
            s._all.Add(e);
            return e.Bag;
        }


        internal void Sweep(StateBag hero, Ends when)
        {
            foreach (Entry e in _all) e.Bag.EndMods(when);
            Tidy(hero);
        }


        internal static void Tidy(StateBag hero)
        {
            GunStatesState s = hero.Get<GunStatesState>();
            if (s == null) return;
            s._all.RemoveAll(e => e.Bag.Count == 0);
            if (s.Blank) hero.Drop<GunStatesState>();
        }
    }
}
