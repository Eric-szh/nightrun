using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed class FoePlacing
    {
        public readonly Battle B;
        public readonly RoomSetup Setup;

        public int Raiders, KnifeThugs;

        public FoePlacing(Battle b, RoomSetup setup) { B = b; Setup = setup; }

        public string[] BudgetGuns { get { return Setup != null ? Setup.BudgetGuns : null; } }
        public string SiteId { get { return Setup != null ? Setup.SiteId : null; } }

        public bool NormalBoss { get { return BudgetGuns == null && B.Boss && B.Difficulty == RunDifficulty.Normal; } }
    }


    public sealed class MapFoe
    {

        public readonly string Name;
        public readonly char Ch;
        public readonly string Zh, En;

        public bool BossOnly, Copy = true;

        public bool Chief;

        public bool Heads = true, Alarm = true;

        public EnemyDef Def;

        public string Faction;

        internal Func<FoePlacing, bool> Skip;
        internal readonly Func<FoePlacing, int, Pos, Unit> Make;

        internal Func<FoePlacing, int, Pos, Unit> MakeCopy;

        internal string Called;

        internal Func<Unit, bool> Is;


        internal MapFoe As(string called, EnemyDef def, Func<Unit, bool> isIt) { Called = called; Def = def; Is = isIt; return this; }

        internal MapFoe(string name, char ch, string zh, string en, Func<FoePlacing, int, Pos, Unit> make) { Name = name; Ch = ch; Zh = zh; En = en; Make = make; }
    }





    public static class MapFoes
    {
        public static readonly MapFoe[] Own =
        {
            new MapFoe("rat", 'r', "老鼠", "Rat", (a, id, p) => Enemies.Rat(id, p, a.B.Cfg)) { Def = EnemyDefs.Rat },
            new MapFoe("scavenger", 's', "拾荒客", "Scavenger", (a, id, p) => Enemies.Scavenger(id, p, a.B.Cfg, false)) { Def = EnemyDefs.Scavenger },
            new MapFoe("trader", 'w', "等着和你谈的拾荒客", "Scavenger waiting to talk", (a, id, p) => Enemies.Scavenger(id, p, a.B.Cfg, true)) { Def = EnemyDefs.Scavenger, Called = "scavenger" },
            new MapFoe("thief", 't', "小偷", "Thief", (a, id, p) => Enemies.Thief(id, p, a.B.Cfg)) { Def = EnemyDefs.Thief },
            new MapFoe("thief_knife", 'k', "拿刀的小偷", "Thief with a knife", (a, id, p) => Enemies.KnifeThief(id, p, a.B.Cfg)) { Def = EnemyDefs.KnifeThief },

            new MapFoe("thief_gun", 'g', "拿枪的小偷", "Thief with a gun", (a, id, p) =>
            {
                string[] mods;
                WeaponSpec gun = RoomBudget.GunAt(a.BudgetGuns, p, a.B.Cfg, out mods, a.B.Guns);
                return gun != null ? a.B.DenGunThief(id, p, gun, mods) : a.B.DenGunThief(id, p, Enemies.Nestfire(a.B.Cfg, a.B.Guns));
            }) { Def = EnemyDefs.GunThief22 },
            Merc_("merc_melee", Merc.MeleeChar, "雇佣兵，近战", "Mercenary, melee"),
            Merc_("merc_pistol", Merc.PistolChar, "雇佣兵，手枪", "Mercenary, pistol"),
            Merc_("merc_smg", Merc.SmgChar, "雇佣兵，冲锋枪", "Mercenary, SMG"),
            Merc_("merc_rifle", Merc.RifleChar, "雇佣兵，步枪", "Mercenary, rifle"),
            Merc_("merc_shotgun", Merc.ShotgunChar, "雇佣兵，霰弹枪", "Mercenary, shotgun"),
            Merc_("merc_sniper", Merc.SniperChar, "雇佣兵，狙击枪", "Mercenary, sniper rifle"),
            Merc_("merc_plate", Merc.RifleStdChar, "雇佣兵，步枪，穿标准板", "Mercenary, rifle, standard plate"),
            Merc_("merc_heavy", Merc.RifleHeavyChar, "雇佣兵，步枪，穿重型板", "Mercenary, rifle, heavy plate"),
            new MapFoe("cartel_melee", Cartel.MeleeChar, "卡特尔，拿刀棍的", "Cartel, melee", (a, id, p) => { a.B.LocalsCartel(); return Cartel.Soldier(id, p, a.B.Cfg, false, a.B.Rng, guns: a.B.Guns); }) { Def = EnemyDefs.CartelMelee, Faction = Factions.BlackMarket },

            new MapFoe("cartel_gun", Cartel.GunChar, "卡特尔，拿枪的", "Cartel, gun", (a, id, p) =>
            {
                string[] mods;
                WeaponSpec gun = RoomBudget.GunAt(a.BudgetGuns, p, a.B.Cfg, out mods, a.B.Guns);
                a.B.LocalsCartel();
                return Cartel.Soldier(id, p, a.B.Cfg, true, a.B.Rng, a.B.GunSeedFor(id), a.B.Firepower, gun, mods, guns: a.B.Guns);
            }) { Def = EnemyDefs.CartelGun, Faction = Factions.BlackMarket },

            new MapFoe("meat_rat", 'R', "肉鼠，只许放在难关房，可以几只", "Meat rat, boss rooms only, more than one is fine", (a, id, p) => a.B.WithMeatRatHp(Enemies.MeatRat(id, p, a.B.Cfg), a.SiteId)) { Def = EnemyDefs.MeatRat, BossOnly = true, Chief = true, Copy = false, Heads = false },

            new MapFoe("camp_boss", 'B', "营地头儿，只许放在难关房，最多一个", "Camp boss, boss rooms only, at most one", (a, id, p) => a.B.ArmCampBoss(Enemies.CampBoss(id, p, a.B.Cfg, a.B.Guns), a.SiteId)) { Def = EnemyDefs.ScavRaider, BossOnly = true, Chief = true, Copy = false, Heads = false, Is = u => u.Shields },
            new MapFoe("camp_crew", 'b', "营地头儿的手下，只许放在难关房", "The camp boss's crew, boss rooms only", (a, id, p) =>
            {
                string[] none;
                string weapon = RoomBudget.GunIdAt(a.BudgetGuns, p, out none) ?? Enemies.RaiderWeapons[a.Raiders % Enemies.RaiderWeapons.Length];
                a.Raiders++;
                return Enemies.ScavRaider(id, p, a.B.Cfg, weapon, 0);
            }) { Def = EnemyDefs.ScavRaider, BossOnly = true, Copy = false, Heads = false, Skip = a => a.NormalBoss && a.Raiders >= a.B.Cfg.CampNormalRaiders },

            Fixed("ledger_boss", 'Q', "账房头目，只许放在难关房；那间要画成三行三列九个隔间", "The counting room's boss, boss rooms only; the room must be drawn as nine cells, three by three", (a, id, p) => { a.B.LocalsCartel(); return a.B.MakeLedgerBoss(id, p, a.SiteId); }, false, false, chief: true).As("ledger_boss", EnemyDefs.CartelGun, u => u.LedgerBoss),
            Fixed("thief_gun_10mm", 'G', "拿 10 毫米手枪的小偷", "Thief with a 10mm pistol", (a, id, p) => a.B.DenGunThief(id, p, Enemies.Ironcraft(a.B.Cfg, a.B.Guns)), true, true).As("thief_gun", EnemyDefs.GunThief10, null),

            Fixed("den_thug", 'T', "贼窝的打手，拿铅管", "Thug from the thieves' den, lead pipe", (a, id, p) => Enemies.WaylayThug(id, p, a.B.Cfg, false), false, false),
            Fixed("den_thug_knife", 'K', "贼窝的打手，拿切肉刀", "Thug from the thieves' den, cleaver", (a, id, p) => { a.KnifeThugs++; return Enemies.WaylayThug(id, p, a.B.Cfg, true); }, false, false, a => a.NormalBoss && a.KnifeThugs >= a.B.Cfg.DenNormalKnifeThugs),
            Fixed("den_carrier", 'c', "搬运工：扛着一箱货往后门 X 跑，布局里要有 X；没有后门的房里来了他（people、extras 写了他）只站着", "Carrier: runs for the back door X with a crate, so the layout needs an X; if he turns up in a room without one (from people or extras) he just stands there", (a, id, p) => Enemies.Carrier(id, p, a.B.Cfg, Enemies.Crates[a.B.Rng.Next(Enemies.Crates.Length)]), true, false),
        };


        private static MapFoe Merc_(string name, char ch, string zh, string en)
        {
            Func<FoePlacing, int, Pos, bool, Unit> make = (a, id, p, rolls) =>
            {
                Battle b = a.B;
                if (b.RadioId < 0) b.RadioId = id;
                int tier = rolls ? Merc.RollTier(b.Cfg, b.Difficulty, b.GunSeedFor(id)) : FoeTiers.Normal.Id;
                return Merc.Soldier(id, p, b.Cfg, ch, b.Rng, b.GunSeedFor(id), tier, b.Guns);
            };
            GunKind kind;
            bool armed = Merc.GunKindOf(ch, out kind);
            return new MapFoe(name, ch, zh, en, (a, id, p) => make(a, id, p, true))
            {
                Def = ch == Merc.MeleeChar ? EnemyDefs.MercMelee : EnemyDefs.MercGun, MakeCopy = (a, id, p) => make(a, id, p, false),
                Called = armed && kind == GunKind.Rifle ? "merc_rifle" : null, Is = !armed || kind == GunKind.Rifle ? (Func<Unit, bool>)null : u => u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Kind == kind
            };
        }


        private static MapFoe Fixed(string name, char ch, string zh, string en, Func<FoePlacing, int, Pos, Unit> make, bool heads, bool alarm, Func<FoePlacing, bool> skip = null, bool chief = false)
        {
            return new MapFoe(name, ch, zh, en, make) { Copy = false, BossOnly = chief, Heads = heads, Alarm = alarm, Skip = skip, Chief = chief };
        }

        private static readonly Dictionary<char, MapFoe> _own = Index();

        private static Dictionary<char, MapFoe> Index()
        {
            var d = new Dictionary<char, MapFoe>();
            foreach (MapFoe f in Own) d.Add(f.Ch, f);
            return d;
        }


        public static MapFoe At(char ch)
        {
            MapFoe f;
            if (_own.TryGetValue(ch, out f)) return f;
            AuthorFoe theirs = ModFoes.At(ch);
            return theirs != null ? theirs.Map : null;
        }


        public static MapFoe Named(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (MapFoe f in Own) if (f.Name == name) return f;
            return null;
        }




        internal static MapFoe Ours(string name)
        {
            return SiteApi.OwnEnemy(name) ? new MapFoe(name, ModFoes.CharFor(name), name, name, null) : null;
        }


        public static MapFoe Written(string name)
        {
            MapFoe own = Named(name);
            AuthorFoe theirs = own == null ? ModFoes.Of(name) : null;
            return theirs != null ? theirs.Map : own;
        }


        internal static bool IsChief(Unit u) { return Array.Exists(Own, f => f.Chief && f.Def == u.Def && (f.Is == null || f.Is(u))); }


        public static string CalledOf(Unit u)
        {
            if (u.IsAlly) return null;
            EnemyDef d = u.Def;
            if (d.Theirs != null) return d.Theirs.Id;
            string rest = null;
            foreach (MapFoe f in Own)
            {
                string called = f.Called ?? f.Name;
                if (called == null || f.Def != d) continue;
                if (f.Is == null) rest = rest ?? called;
                else if (f.Is(u)) return called;
            }
            return rest;
        }


        internal static string CalledOf(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (MapFoe f in Own) if (f.Def != null && (f.Name == name || f.Called == name)) return f.Called ?? f.Name;
            return name.IndexOf('.') > 0 ? name : null;
        }


        public static string[] CalledNames()
        {
            var l = new List<string>();
            foreach (MapFoe f in Own) { string n = f.Called ?? f.Name; if (f.Def != null && !l.Contains(n)) l.Add(n); }
            return l.ToArray();
        }

        public static string[] Names() { return Array.ConvertAll(Own, f => f.Name); }
        public static string[] CopyNames() { return Array.ConvertAll(Array.FindAll(Own, f => f.Copy), f => f.Name); }


        public static int Heads(RoomLayout l)
        {
            int n = 0;
            if (l == null || l.Map == null) return 0;
            foreach (string row in l.Map) foreach (char ch in row) { MapFoe f = At(ch); if (f != null && f.Heads) n++; }
            return n;
        }
    }
}
