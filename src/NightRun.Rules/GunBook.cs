using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class BareList
    {
        public static readonly BareList None = new BareList(null, null);
        public readonly WeaponSpec[] Guns;

        public readonly string[] Missing;

        public BareList(IEnumerable<WeaponSpec> guns, IEnumerable<string> missing)
        {
            var l = new List<WeaponSpec>();
            if (guns != null) foreach (WeaponSpec w in guns) if (w != null && w.IsGun) l.Add(w.Clone());
            Guns = l.ToArray();
            var m = missing != null ? new List<string>(missing) : new List<string>();
            m.Sort(StringComparer.Ordinal);
            Missing = m.ToArray();
        }
    }




    public sealed class GunBook
    {
        public readonly RulesConfig Cfg;
        public readonly GunTable Table;
        public readonly BareList Bare;
        public ModBook Mods { get; private set; }
#if !NR_RELEASE

        public void DevMods(ModBook m) { Mods = m; }
#endif

        internal bool OwnModes { get; private set; }

        private string _ponder;
        internal bool Ponder { get { return _ponder != null; } }
        private GunPool _pool;
        private bool _drawn;


        public GunBook(RulesConfig c, GunTable table, BareList bare, ModBook mods = null) { Cfg = c; Table = table; Bare = bare; Mods = mods ?? ModRegistry.Basic; OwnModes = mods == null || FireModes.IsBasic; }


        public static GunBook For(RulesConfig c) { return new GunBook(c, GunRegistry.For(c), GunPool.Bare, ModRegistry.Now); }

        public static GunBook Trial(RulesConfig c) { return new GunBook(c, GunRegistry.For(c), GunPool.Bare); }

        internal static GunBook Show(RulesConfig c, string source, PonderSide you)
        {
            return new GunBook(c, GunRegistry.For(c), GunPool.Bare, ModRegistry.Beside(source)) { _ponder = source, Pockets = new Pockets(you.Pockets), Purse = new Purse(you.Cash) };
        }

        internal FireModeDef ModeOf(FireMode m) { return OwnModes ? FireModes.OwnOf(m) : _ponder != null ? FireModes.OneOf(_ponder, m) : FireModes.Of(m); }
        internal GunBook Trial() { return new GunBook(Cfg, Table, Bare) { _pool = _pool, _drawn = _drawn }; }

        public static GunBook Basic(RulesConfig c, IEnumerable<string> missing = null) { return new GunBook(c, GunRegistry.Basic(c), missing == null ? BareList.None : new BareList(null, missing)); }


        public GunBook Copy()
        {
            bool shares = Busy;
            if (shares && _off == null && !(Mods.IsBasic && OwnModes)) _off = new HashSet<object>();
            return new GunBook(Cfg, Table, Bare, Mods) { Pockets = Pockets.Copy(), Purse = Purse.Copy(), OwnModes = OwnModes, _ponder = _ponder, _pool = _pool, _drawn = _drawn, _deep = shares ? 1 : 0, _off = shares || _off == null ? _off : new HashSet<object>(_off) };
        }




        private HashSet<object> _off;
        private int _deep;


        internal ActMemo Acts;


        public Pockets Pockets { get; private set; } = new Pockets();

        public Purse Purse { get; private set; } = new Purse();


        internal bool Busy { get { return _deep > 0; } }
        internal void Enter() { _deep++; }
        internal void Leave() { _deep--; }

        internal int Aside() { int was = _deep; _deep = 0; return was; }
        internal void Back(int was) { _deep = was; }

        internal void Settle()
        {
            _deep = 0;
            if (_off != null) _off = new HashSet<object>(_off);
        }

        internal bool IsOff(object line) { return _off != null && _off.Contains(line); }


        internal void Failed(object line, string what, Exception e)
        {
            string kind = (Busy ? "出错，这间房剩下的不叫它：" : "出错，这一次不算：") + e.GetType().Name;
            if (Busy || ModRegistry.First(what + kind)) ModRegistry.Say(what, kind + " " + e.Message);
            if (Busy) (_off ?? (_off = new HashSet<object>())).Add(line);
        }


        public GunPool Pool { get { return _pool ?? (_pool = GunPool.For(Cfg, Table, Bare)); } }

        public GunPool Draw { get { GunPool p = Pool; if (p.HasBare) _drawn = true; return p; } }


        public bool Modded { get { return !Table.IsBasic || !Mods.IsBasic || !OwnModes || _drawn; } }

        public WeaponSpec Spec(string gunId, string[] mods) { return GunMods.Spec(gunId, mods, Cfg, Table); }




        public WeaponSpec Fixed(Func<GunTable, WeaponSpec> make)
        {
            WeaponSpec w = make(Table);
            if (w == null || Table.RowKey(w.Id) == "" || (!w.EatsCells && GunScores.Of(w, Table, Cfg) > 0)) return w;
            GunRegistry.Say("[登记枪] " + w.Id + "：登成了敌人打不出的样子，敌人手里照长夜自己的造");
            return make(GunRegistry.Basic(Cfg));
        }
    }
}
