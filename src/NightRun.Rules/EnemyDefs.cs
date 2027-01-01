using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum EnemyFamily { None, Rat, Thief, Scav, Cartel, Merc }






    public sealed class EnemyDef
    {
        public readonly string Kind;
        public EnemyFamily Family;

        public bool Pest;

        public bool Carrier;

        public bool NoSecurityRep;



        public bool NoRep { get { return Theirs != null && Theirs.Rep == false || Family == EnemyFamily.Merc && !RepByIdentity; } }

        public bool RepByIdentity { get { return Theirs != null && Theirs.RepByIdentity; } }

        public bool UnderGrenade;


        public DeckKind MeleeDeck = DeckKind.ThiefPipe;

        public DeckKind GunDeck = DeckKind.ScavGun;

        public DeckKind ShotgunDeck = DeckKind.Shotgun;


        public Func<RulesConfig, int> Hp, Move, Damage, Hit, Bleed;

        internal Func<RulesConfig, BodySize> Size = BodySize.Man;
        public WeaponClass AttackClass;

        public string MeleeWeapon;
        public bool FeelsPain = true;
        public bool Sweeps;
        public Dir Facing = Dir.Left;


        public Identity Identity;
        public string FactionId;
        public Attitude Attitude;
        public Mood Mood;

        public bool Sees;
        public IEnemyBrain Brain;


        internal AuthorFoe Theirs;

        public EnemyDef Basis;


        internal AllyValue Body;

        public EnemyDef(string kind) { Kind = kind; Basis = this; }


        internal EnemyDef(string kind, EnemyDef like)
        {
            Kind = kind; Basis = like.Basis;
            Family = like.Family; Pest = like.Pest; Carrier = like.Carrier; NoSecurityRep = like.NoSecurityRep; UnderGrenade = like.UnderGrenade;
            MeleeDeck = like.MeleeDeck; GunDeck = like.GunDeck; ShotgunDeck = like.ShotgunDeck;
            Hp = like.Hp; Move = like.Move; Damage = like.Damage; Hit = like.Hit; Bleed = like.Bleed; Size = like.Size;
            AttackClass = like.AttackClass; MeleeWeapon = like.MeleeWeapon; FeelsPain = like.FeelsPain; Sweeps = like.Sweeps; Facing = like.Facing;
            Body = like.Body; Identity = like.Identity; FactionId = like.FactionId; Attitude = like.Attitude; Mood = like.Mood; Sees = like.Sees; Brain = like.Brain;
        }

        public bool IsThief { get { return Family == EnemyFamily.Thief; } }
        public bool IsCartel { get { return Family == EnemyFamily.Cartel; } }


        public DeckKind DeckFor(bool gun, bool ammo, bool shotgun)
        {
            if (Pest || Carrier || !(gun && ammo)) return MeleeDeck;
            return shotgun ? ShotgunDeck : GunDeck;
        }
    }


    public static class EnemyDefs
    {
        internal static AllyValue Look(string name) { return new AllyValue("body", "nightrun:" + name, x => x as string); }
        private static readonly AllyValue MercBody = new AllyValue("body", (Func<Dictionary<string, object>, object>)(x => (bool)x["plate"] ? "nightrun:merc_plate" : "nightrun:merc"), v => v as string);

        private static readonly AllyValue ThiefBody = new AllyValue("body", (Func<Dictionary<string, object>, object>)(x => (bool)x["gun"] ? "nightrun:thief_gun" : "nightrun:thief"), v => v as string);

        public static readonly EnemyDef Rat = new EnemyDef("rat")
        {
            Family = EnemyFamily.Rat, Pest = true, MeleeDeck = DeckKind.Rat,
            Size = c => BodySize.Of(c, c.RatHalfWidth, c.RatHeight),
            Hp = c => c.RatHp, Move = c => c.RatMoveCells, Damage = c => c.RatBiteDamage, Hit = c => c.RatBiteHit, Bleed = c => c.RatBleedChance,
            AttackClass = WeaponClass.Blade, FeelsPain = false, Brain = MeleeBrain.Instance, Body = Look("rat")
        };


        public static readonly EnemyDef MeatRat = new EnemyDef("rat_meat")
        {
            Family = EnemyFamily.Rat, Pest = true, MeleeDeck = DeckKind.MeatRat,
            Size = c => BodySize.Of(c, c.MeatRatHalfWidth, c.MeatRatHeight),
            Hp = c => c.MeatRatHp, Move = c => Math.Max(1, c.RatMoveCells - c.MeatRatSlower), Damage = c => c.RatBiteDamage, Hit = c => c.RatBiteHit, Bleed = c => c.RatBleedChance,
            AttackClass = WeaponClass.Blade, FeelsPain = false, Brain = MeleeBrain.Instance, Body = Look("rat_meat")
        };


        public static readonly EnemyDef Thief = new EnemyDef("thief")
        {
            Family = EnemyFamily.Thief, MeleeDeck = DeckKind.ThiefPipe, GunDeck = DeckKind.Gunman,
            Hp = c => c.ThiefHp, Move = c => c.ThiefMoveCells, Damage = c => c.ThiefDamage, Hit = c => c.ThiefHit, Body = ThiefBody,
            AttackClass = WeaponClass.Blunt, MeleeWeapon = "pipe_weapon", Sweeps = true,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Unaware, Sees = true, Brain = ResidentBrain.Instance
        };


        public static readonly EnemyDef KnifeThief = new EnemyDef("thief_knife")
        {
            Family = EnemyFamily.Thief, MeleeDeck = DeckKind.ThiefKnife, GunDeck = DeckKind.Gunman,
            Hp = c => c.ThiefHp, Move = c => c.ThiefMoveCells, Damage = c => c.ThiefKnifeDamage, Hit = c => c.ThiefHit, Bleed = c => c.ThiefKnifeBleedChance, Body = ThiefBody,
            AttackClass = WeaponClass.Blade, MeleeWeapon = "kitchen_cleaver", Sweeps = true,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Unaware, Sees = true, Brain = ResidentBrain.Instance
        };


        public static readonly EnemyDef GunThief10 = GunThiefRow("thief_gun10");
        public static readonly EnemyDef GunThief22 = GunThiefRow("thief_gun22");

        private static EnemyDef GunThiefRow(string kind)
        {
            return new EnemyDef(kind)
            {
                Family = EnemyFamily.Thief, MeleeDeck = DeckKind.ThiefPipe, GunDeck = DeckKind.Gunman,
                Hp = c => c.ThiefHp, Move = c => c.ThiefMoveCells, Damage = c => c.GunmanButtDamage, Hit = c => c.ThiefHit, Body = ThiefBody,
                AttackClass = WeaponClass.Blunt,
                Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Unaware, Sees = true, Brain = GunBrain.Instance
            };
        }


        public static readonly EnemyDef Carrier = new EnemyDef("thief_carrier")
        {
            Family = EnemyFamily.Thief, Carrier = true, MeleeDeck = DeckKind.None, GunDeck = DeckKind.None, ShotgunDeck = DeckKind.None,
            Hp = c => c.CarrierHp, Move = c => c.CarrierMoveCells, Damage = c => 0, Hit = c => 0, Body = Look("porter"),
            AttackClass = WeaponClass.Unarmed, Facing = Dir.Right,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Hostile, Sees = true, Brain = CarrierBrain.Instance
        };


        public static readonly EnemyDef Scavenger = new EnemyDef("scavenger")
        {
            Family = EnemyFamily.Scav, NoSecurityRep = true, MeleeDeck = DeckKind.Scav, GunDeck = DeckKind.ScavGun,
            Hp = c => c.ScavHp, Move = c => c.ScavMoveCells, Damage = c => c.ScavDamage, Hit = c => c.ScavHit, Body = Look("scav"),
            AttackClass = WeaponClass.Blunt,
            Identity = Identity.Bystander, FactionId = Factions.Lower, Attitude = Attitude.Territorial, Mood = Mood.Unaware, Sees = true, Brain = ResidentBrain.Instance
        };


        public static readonly EnemyDef ScavRaider = new EnemyDef("scav_raider")
        {
            Family = EnemyFamily.Scav, NoSecurityRep = true, MeleeDeck = DeckKind.Raider, GunDeck = DeckKind.CampBoss,
            Hp = c => c.ScavHp, Move = c => c.ScavMoveCells, Damage = c => c.ScavDamage, Hit = c => c.ScavHit, Body = Look("scav"),
            AttackClass = WeaponClass.Blunt,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Hostile, Sees = true, Brain = ResidentBrain.Instance
        };


        public static readonly EnemyDef CartelMelee = new EnemyDef("cartel_melee")
        {
            Family = EnemyFamily.Cartel, MeleeDeck = DeckKind.CartelMelee, GunDeck = DeckKind.CartelGun, ShotgunDeck = DeckKind.CartelShotgun,
            Hp = c => c.CartelHp, Move = c => c.CartelMoveCells, Damage = c => c.CartelDamage, Hit = c => c.CartelHit, Body = Look("cartel"),
            AttackClass = WeaponClass.Blunt, MeleeWeapon = "pipe_weapon", Sweeps = true,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Hostile, Sees = true, Brain = ResidentBrain.Instance
        };


        public static readonly EnemyDef CartelGun = new EnemyDef("cartel_gun")
        {
            Family = EnemyFamily.Cartel, UnderGrenade = true, MeleeDeck = DeckKind.CartelMelee, GunDeck = DeckKind.CartelGun, ShotgunDeck = DeckKind.CartelShotgun,
            Hp = c => c.CartelHp, Move = c => c.CartelMoveCells, Damage = c => c.GunmanButtDamage, Hit = c => c.CartelHit, Body = Look("cartel"),
            AttackClass = WeaponClass.Blunt,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Hostile, Sees = true, Brain = GunBrain.Instance
        };




        public static readonly EnemyDef MercMelee = new EnemyDef("merc_melee")
        {
            Family = EnemyFamily.Merc, MeleeDeck = DeckKind.ThiefPipe, GunDeck = DeckKind.Gunman,
            Hp = c => c.MercHp, Move = c => c.MercMoveCells, Damage = c => c.MercDamage, Hit = c => c.MercHit, Body = MercBody,
            AttackClass = WeaponClass.Blunt, MeleeWeapon = "pipe_weapon", Sweeps = true,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Unaware, Sees = true, Brain = ResidentBrain.Instance
        };


        public static readonly EnemyDef MercGun = new EnemyDef("merc_gun")
        {
            Family = EnemyFamily.Merc, MeleeDeck = DeckKind.ThiefPipe, GunDeck = DeckKind.Gunman,
            Hp = c => c.MercHp, Move = c => c.MercMoveCells, Damage = c => c.GunmanButtDamage, Hit = c => c.MercHit, Body = MercBody,
            AttackClass = WeaponClass.Blunt,
            Identity = Identity.Target, Attitude = Attitude.Hostile, Mood = Mood.Unaware, Sees = true, Brain = GunBrain.Instance
        };


        public static readonly EnemyDef[] All = { Rat, MeatRat, Thief, KnifeThief, GunThief10, GunThief22, Carrier, Scavenger, ScavRaider, CartelMelee, CartelGun, MercMelee, MercGun };


        public static readonly EnemyDef Unknown = new EnemyDef(null);

        private static readonly Dictionary<string, EnemyDef> _byKind = Index();

        private static Dictionary<string, EnemyDef> Index()
        {
            var d = new Dictionary<string, EnemyDef>(StringComparer.Ordinal);
            foreach (EnemyDef e in All) d.Add(e.Kind, e);
            return d;
        }


        public static EnemyDef Of(string kind)
        {
            EnemyDef d;
            if (kind == null) return Unknown;
            if (_byKind.TryGetValue(kind, out d)) return d;
            AuthorFoe f = ModFoes.Of(kind);
            return f != null ? f.Def : Unknown;
        }


        public static Unit Spawn(EnemyDef d, int id, Pos pos, RulesConfig c)
        {
            var u = new Unit
            {
                Id = id, Kind = d.Kind, Pos = pos, Facing = d.Facing,
                Hp = d.Hp(c), MaxHp = d.Hp(c),
                FeelsPain = d.FeelsPain,
                MoveCells = d.Move(c),
                AttackDamage = d.Damage(c), AttackHit = d.Hit(c), AttackBleedChance = d.Bleed != null ? d.Bleed(c) : 0,
                AttackClass = d.AttackClass,
                MeleeStyle = d.MeleeWeapon != null ? Weapons.MeleeStyle(d.MeleeWeapon, d.AttackClass, c) : 0,
                Sweeps = d.Sweeps,
                Identity = d.Identity, FactionId = d.FactionId, Attitude = d.Attitude, Mood = d.Mood,
                VisionCells = d.Sees ? c.VisionCells : 0,
                Brain = d.Brain
            };
            if (d.Pest)
            {
                u.ChargeCells = c.RatChargeCells;
                u.ChargeMinDist = c.RatChargeMinDist;
                u.DashesAfterBite = c.RatDashAfterBite;
            }
            return u;
        }
    }
}
