using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class FoeDrop
    {
        public string ItemId;
        public int Pct;
    }


    public sealed class FoeDeck
    {

        public EnemyDef Like;

        public DeckDef Own;

        public readonly Dictionary<CardKind, string> Names = new Dictionary<CardKind, string>();
    }






    public sealed class AuthorFoe
    {
        public string Id, Source;

        public string Print;

        public MapFoe Like;

        public char Ch;

        public EnemyDef Def;

        public MapFoe Map;

        public string NameKey, DescKey, Picture;

        internal AllyValue Body;

        public int? BodyWidth, BodyHeight;
        public int? Hp, HpExpert, HpMaster, Move, Damage, Hit, Bleed;
        public WeaponClass? Attack;
        public string Weapon, Gun, Armor, Faction;
        public string[] GunMods;
        public Identity? Identity;
        public Attitude? Attitude;
        public bool? Rep, Awake, FeelsPain, Dash;

        public string Affix;

        public bool Firm;

        public bool Mute;

        public string Pack;
        public int? Guard, RoutPct;

        public string Head;

        public string CarriesItem;
        public int CarriesMoney;
        public bool RunsWhenAlerted;
        public FoeDrop[] Drops = new FoeDrop[0];
        public FoeDeck Deck, GunDeck;


        public bool RepByIdentity { get { return Rep == true || Identity != null; } }


        internal static AuthorFoe Neutral(string id, string source, MapFoe own, AuthorFoe theirs)
        {
            AuthorFoe f = theirs != null ? (AuthorFoe)theirs.MemberwiseClone() : new AuthorFoe { Like = own };
            f.Id = id;
            f.Source = source;
            f.Single = true;
            f.Attitude = Rules.Attitude.Neutral;
            f.Awake = null;
            f.Guard = f.RoutPct = null;
            f.Pack = null;
            f.Bind(ModFoes.CharFor(id));
            return f;
        }


        public bool Single { get; private set; }

        internal void Bind(char ch)
        {
            Ch = ch;
            Def = new EnemyDef(Id, Like.Def) { Theirs = this, Size = Size };
            Map = new MapFoe(Id, ch, Id, Id, Make) { Copy = false, Heads = Like.Heads, Alarm = Like.Alarm, Def = Def };
        }

        private BodySize Size(RulesConfig c)
        {
            BodySize like = Like.Def.Size(c);
            return BodySize.Of(c, BodyWidth / 200.0 ?? like.Half, BodyHeight / 100.0 ?? like.Stand);
        }

        private Unit Make(FoePlacing a, int id, Pos p)
        {
            int radio = a.B.RadioId;
            Unit u = (Like.MakeCopy ?? Like.Make)(a, id, p);
            a.B.RadioId = radio;
            Dress(a.B, u);
            return u;
        }


        public bool BareHands { get { return Weapon == null && Attack == WeaponClass.Unarmed; } }


        private void Dress(Battle b, Unit u)
        {
            RulesConfig c = b.Cfg;
            u.Kind = Id;
            if (Affix != null) Promote(u);
            int? hp = b.Difficulty == RunDifficulty.Master ? HpMaster ?? HpExpert ?? Hp : b.Difficulty == RunDifficulty.Expert ? HpExpert ?? Hp : Hp;
            if (hp != null) u.Hp = u.MaxHp = hp.Value;
            if (Move != null) u.MoveCells = Move.Value;
            if (Damage != null) u.AttackDamage = Damage.Value;
            if (Hit != null) u.AttackHit = Hit.Value;
            if (Attack != null) u.AttackClass = Attack.Value;
            if (Weapon != null) u.MeleeId = Weapon;
            if (Weapon != null || Attack != null)
            {
                string held = BareHands ? null : u.MeleeId ?? u.Def.MeleeWeapon;
                u.MeleeStyle = u.Gun == null && held != null ? Weapons.MeleeStyle(held, u.AttackClass, c) : 0;
            }
            if (Bleed != null) u.AttackBleedChance = Bleed.Value;
            if (Gun != null) Arm(b, u);
            if (Armor != null)
            {
                ArmorPiece plate = ArmorDefs.New(Armor, c);
                if (plate != null) { u.Kit = ArmorKit.Of(new[] { plate }); u.ArmorWeight = u.Kit.Weight(c); }
            }
            if (FeelsPain != null) u.FeelsPain = FeelsPain.Value;
            if (Dash == false) u.DashesAfterBite = false;
            if (Charges(Deck) && u.ChargeCells <= 0) { u.ChargeCells = c.RatChargeCells; u.ChargeMinDist = c.RatChargeMinDist; }
            u.CarriedCrate = CarriesItem ?? u.CarriedCrate;
            if (Guard != null && Awake != true) u.Mood = Mood.Pacified;
            if (u.Pest) return;
            if (Identity != null) { u.Identity = Identity.Value; u.FactionId = Identity.Value == Rules.Identity.Faction ? Faction ?? u.FactionId : Identity.Value == Rules.Identity.Bystander ? Factions.Lower : u.FactionId; }
            if (Attitude != null) { u.Attitude = Attitude.Value; if (u.Mood == Mood.Waiting) u.Mood = Mood.Unaware; }
            if (Awake != null) { u.Mood = Awake.Value ? Mood.Hostile : u.Mood == Mood.Waiting ? Mood.Waiting : Mood.Unaware; if (Awake.Value && u.Attitude == Rules.Attitude.Parley) u.Attitude = Rules.Attitude.Hostile; }
            if ((Guard != null || u.Attitude == Rules.Attitude.Neutral) && Awake != true) u.Mood = Mood.Pacified;
        }


        private void Promote(Unit u)
        {
            EliteAffixDef d = EliteAffixes.Named(Source, Affix);
            if (d == null)
            {
                string why = "affix 写的 " + Affix + " 没用 register_elite_affix 登过，当普通人";
                if (ModRegistry.First(Id + why)) ModRegistry.Say(Id, why);
                return;
            }
            u.Tier = FoeTiers.Elite.Id;
            Merc.PutAffix(u, d.Key);
        }


        private void Arm(Battle b, Unit u)
        {
            RulesConfig c = b.Cfg;
            WeaponSpec w = b.Guns.Fixed(t => GunMods_(t, c));
            if (w == null) return;
            u.AttackDamage = c.GunmanButtDamage;
            if (Attack == null) u.AttackClass = WeaponClass.Blunt;
            if (Bleed == null) u.AttackBleedChance = 0;
            u.MeleeStyle = 0;
            int min = Math.Min(c.GunmanLoadedMin, w.Magazine);
            u.Gun = new HeldItem { Weapon = w, Loaded = min + b.Rng.Next(w.Magazine - min + 1) };
            u.GunMods = GunMods != null && GunMods.Length > 0 ? GunMods : null;
            u.SpareMags = c.GunmanSpareMags;
            u.Brain = GunBrain.Instance;
        }

        internal WeaponSpec GunMods_(GunTable t, RulesConfig c) { return Rules.GunMods.Spec(Gun, GunMods, c, t); }


        private static bool Charges(FoeDeck d)
        {
            if (d == null) return false;
            if (d.Own == null) return d.Like != null && d.Like.Pest;
            foreach (CardDef x in d.Own.Cards) if (x.Mode == CardMode.Charge) return true;
            return false;
        }


        internal bool OwnDeck(bool armed, ref EnemyDef d, out DeckKind own)
        {
            FoeDeck mine = armed ? GunDeck : Deck;
            own = DeckKind.None;
            if (mine == null) { if (armed && Deck != null && Deck.Own == null && d.Pest) d = Like.Def; return false; }
            if (mine.Own != null) { own = mine.Own.Deck; return true; }
            d = mine.Like;
            return false;
        }


        internal CardDef HeldOver(DeckKind now, CardKind k)
        {
            foreach (FoeDeck d in new[] { Deck, GunDeck })
            {
                if (d == null || d.Own == null || d.Own.Deck == now) continue;
                foreach (CardDef x in d.Own.Cards) if (x.Kind == k) return x;
            }
            return null;
        }


        public string CardName(CardKind k)
        {
            string key;
            if (GunDeck != null && GunDeck.Names.TryGetValue(k, out key)) return key;
            return Deck != null && Deck.Names.TryGetValue(k, out key) ? key : null;
        }
    }





    public static class ModFoes
    {

        public const char FirstChar = '\uE000', LastChar = '\uF8FF';

        internal sealed class FoeSet
        {
            public readonly Dictionary<string, AuthorFoe> ById = new Dictionary<string, AuthorFoe>(StringComparer.Ordinal);
            public readonly Dictionary<char, AuthorFoe> ByChar = new Dictionary<char, AuthorFoe>();
            public readonly Dictionary<int, DeckDef> Decks = new Dictionary<int, DeckDef>();

            public void Add(AuthorFoe f)
            {
                ById[f.Id] = f;
                ByChar[f.Ch] = f;
                foreach (FoeDeck d in new[] { f.Deck, f.GunDeck }) if (d != null && d.Own != null) Decks[(int)d.Own.Deck] = d.Own;
            }
        }

        private static FoeSet _now = new FoeSet();
        [ThreadStatic] private static FoeSet _trying;
        private static readonly Dictionary<string, char> _chars = new Dictionary<string, char>(StringComparer.Ordinal);

        private static FoeSet Now { get { return _trying ?? _now; } }

        public static bool IsFoeChar(char ch) { return ch >= FirstChar && ch <= LastChar; }


        internal static char CharFor(string id)
        {
            char ch;
            if (!_chars.TryGetValue(id, out ch)) _chars[id] = ch = (char)(FirstChar + _chars.Count);
            return ch;
        }

        public static AuthorFoe Of(string id)
        {
            AuthorFoe f;
            return id != null && Now.ById.TryGetValue(id, out f) ? f : null;
        }

        public static AuthorFoe At(char ch)
        {
            AuthorFoe f;
            return IsFoeChar(ch) && Now.ByChar.TryGetValue(ch, out f) ? f : null;
        }


        internal static DeckDef Deck(DeckKind k)
        {
            DeckDef d;
            return Now.Decks.TryGetValue((int)k, out d) ? d : null;
        }

        public static ICollection<string> Ids { get { return _now.ById.Keys; } }

        internal static void Replace(IEnumerable<AuthorFoe> foes)
        {
            var r = new FoeSet();
            foreach (AuthorFoe f in foes) r.Add(f);
            _now = r;
        }


        internal static void Trying(AuthorFoe f, Action act)
        {
            FoeSet was = _trying;
            var r = new FoeSet();
            r.Add(f);
            _trying = r;
            try { act(); }
            finally { _trying = was; }
        }
    }
}
