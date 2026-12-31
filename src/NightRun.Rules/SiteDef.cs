using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public enum SitePeople { Unset, Rats, Scavengers, Thieves, Cartel, Mercs }


    public enum SiteGrudge { Unset, None, Plain, Cartel }


    public enum SiteLook { Unset, Common, Den, Cartel, Upper }


    public enum SiteDeck { Unset, Lower, Upper }


    public enum SiteUnlock { Unset, None, Contacts }





    public struct SiteNum
    {
        private readonly bool _literal;
        private readonly int _value;
        private readonly Func<RulesConfig, int> _read;

        private SiteNum(bool literal, int value, Func<RulesConfig, int> read) { _literal = literal; _value = value; _read = read; }
        public static implicit operator SiteNum(int v) { return new SiteNum(true, v, null); }
        internal static SiteNum Of(Func<RulesConfig, int> read) { return new SiteNum(false, 0, read); }

        internal static SiteNum Named(string key) { return Of(c => Whole(ConfigKeys.Get(c, key)).Value); }

        internal static string ConfigKey(string v) { return v != null && v.StartsWith("config:", StringComparison.Ordinal) ? v.Substring("config:".Length) : null; }

        internal static int? Whole(object v) { return v is int ? (int)v : v is bool ? ((bool)v ? 1 : 0) : (int?)null; }

        public bool IsSet { get { return _literal || _read != null; } }

        public bool Never { get { return _literal && _value == 0; } }
        public int Of(RulesConfig c) { return _literal ? _value : _read(c); }
        public override string ToString() { return _literal ? _value.ToString() : _read != null ? "读配置" : "没填"; }
    }


    public struct SiteNums
    {
        private readonly int[] _literal;
        private readonly Func<RulesConfig, int[]> _read;

        private SiteNums(int[] literal, Func<RulesConfig, int[]> read) { _literal = literal; _read = read; }
        public static implicit operator SiteNums(int[] v) { return new SiteNums(v, null); }
        internal static SiteNums Of(Func<RulesConfig, int[]> read) { return new SiteNums(null, read); }
        internal static SiteNums Named(string key) { return Of(c => (int[])ConfigKeys.Get(c, key)); }

        public bool IsSet { get { return _literal != null || _read != null; } }
        public int[] Of(RulesConfig c) { return _literal != null ? (int[])_literal.Clone() : _read(c); }
    }


    public sealed class BossDrop
    {
        private enum How { Count, Range, Chance, OneOf }
        private How _how;
        private string _id;
        private SiteNum _a, _b;
        private string[] _first, _second;


        public static BossDrop Fixed(string id, SiteNum count) { return new BossDrop { _how = How.Count, _id = id, _a = count }; }

        public static BossDrop Range(string id, SiteNum min, SiteNum max) { return new BossDrop { _how = How.Range, _id = id, _a = min, _b = max }; }

        public static BossDrop Chance(string id, SiteNum pct) { return new BossDrop { _how = How.Chance, _id = id, _a = pct }; }

        public static BossDrop OneOf(SiteNum firstPct, string[] first, string[] second) { return new BossDrop { _how = How.OneOf, _a = firstPct, _first = first, _second = second }; }

        internal void Roll(List<string> into, RulesConfig c, Rng rng)
        {
            string id = IdOf(c);
            int n;
            switch (_how)
            {
                case How.Count:
                    n = _a.Of(c);
                    break;
                case How.Range:
                    int lo = Math.Max(0, _a.Of(c)), hi = Math.Max(lo, _b.Of(c));
                    n = lo + rng.Next(hi - lo + 1);
                    break;
                case How.Chance:
                    n = rng.Percent(_a.Of(c)) ? 1 : 0;
                    break;
                default:
                    string[] pick = LootGone.Keep(rng.Percent(_a.Of(c)) ? _first : _second);
                    if (pick.Length > 0) into.Add(pick[rng.Next(pick.Length)]);
                    return;
            }
            for (int i = 0; i < n && !LootGone.Has(id); i++) into.Add(id);
        }

        private string IdOf(RulesConfig c) { string key = SiteNum.ConfigKey(_id); return key == null ? _id : (string)ConfigKeys.Get(c, key); }


        public IEnumerable<string> Ids()
        {
            if (_id != null) yield return IdOf(Placements.Default);
            if (_first != null) foreach (string s in _first) yield return s;
            if (_second != null) foreach (string s in _second) yield return s;
        }
    }


    public sealed class SiteGrunts
    {

        public bool? Come;

        public bool? Guns;
        public SiteNum HpGun, HpMelee;


        internal static bool CanBe(SitePeople p) { return p != SitePeople.Unset && SitePeopleDefs.Of(p).Grunt != null; }

        public static SiteGrunts None() { return new SiteGrunts { Come = false, Guns = false, HpGun = 0, HpMelee = 0 }; }
    }


    public sealed class SiteRefDays { public SiteNum From, To, TargetPct; }


    public enum LootTargetRoom
    {

        None,

        Core
    }


    public sealed class SiteLootDef : GoodsRow
    {
        public LootTargetRoom? TargetRoom;

        public bool? Themed;

        public Dictionary<string, HashSet<string>> Classes;

        public Dictionary<string, int> Prices;

        public SiteNum BackpackPct;

        public bool? Purity;

        public bool? RatMeat;
    }


    public sealed class SiteBoss
    {

        public string Head;

        public SiteNum HpExpert, HpMaster;
        public int HpBonus(RunDifficulty d, RulesConfig c) { return d == RunDifficulty.Master ? HpMaster.Of(c) : d == RunDifficulty.Expert ? HpExpert.Of(c) : 0; }
        public BossDrop[] Extras;

        public string[] GunMods;

        public string Prize;

        public string PrizeKey;

        public string ClearedKey;

        public string WhyKey;
    }


    public sealed class SiteAmbush
    {
        public CorridorDef[] Rooms;

        public string Sneak, Fight, Question, Pass;

        public SiteNum FightMin, FightMax;

        public bool? FightIsAmbush;

        public AmbushKind? ShowAs;

        public string TextKey;

        public string Chars(AmbushKind k)
        {
            switch (k)
            {
                case AmbushKind.Sneak: return Sneak;
                case AmbushKind.Fight: return Fight;
                case AmbushKind.Question: return Question;
                default: return Pass;
            }
        }

        public static SiteAmbush None()
        {
            return new SiteAmbush
            {
                Rooms = new CorridorDef[0], Sneak = "", Fight = "", Question = "", Pass = "", FightMin = SiteNum.Named("AmbushFightMin"), FightMax = SiteNum.Named("AmbushFightMax"),
                FightIsAmbush = true, ShowAs = AmbushKind.Fight, TextKey = ""
            };
        }
    }


    public sealed class SiteBoard
    {
        public SiteDeck Deck;

        public bool? Sweep;

        public string Owner;
        public string WhoKey, DangersKey, LootKey, StoryKey;




        public int? Rooms;

        public string Picture;

        public int? FocusXPct, FocusYPct;
        public SiteUnlock Unlock;

        public string UnlockId;

        public string UnlockKey;

        public bool? DayOne;
    }


    public sealed class SiteBring
    {

        public string[] Ids;

        public string BoardKey, RouteKey;
        public bool Wants(string id) { return Array.IndexOf(Ids, id) >= 0; }
        public static SiteBring None() { return new SiteBring { Ids = new string[0], BoardKey = "", RouteKey = "" }; }
    }


    public sealed class SiteHouseRule
    {
        public string TitleKey, TextKey;
        public bool Any { get { return !string.IsNullOrEmpty(TextKey); } }
        public static SiteHouseRule None() { return new SiteHouseRule { TitleKey = "", TextKey = "" }; }
    }


    public sealed class SiteDef
    {
        public string Id;

        public string Source;

        public string Was;

        public string SaveId { get { return string.IsNullOrEmpty(Was) ? Id : Was; } }

        public string SourceName;

        public string NameKey;

        public string Name { get { return Sites.NameOf(Id); } }




        public RouteMapDef[] Maps;
        public LayoutGroup[] Groups;


        public int? Tier;
        public SitePeople People;

        public string Locals;

        internal void NameLocals(string chars) { Locals = chars; People = SitePeople.Scavengers; }
        public SiteGrudge Grudge;
        public SiteGrunts Grunts;
        public SiteRefDays Ref;

        public SiteNum NormalFewer;

        public SiteNum AlarmChance;

        public SiteNum ChallengeExtraPct;
        public SiteLootDef Loot;

        public RoomTheme[] Themes;

        public BoxKindDef[] BoxKinds;
        public SiteBoss Boss;
        public SiteAmbush Ambush;

        public string ArmedSwap;

        public string[] Challenges;

        public TonightKind[] Tonights;

        public Dictionary<TonightKind, string> TonightDescs;

        public string BoxTakenKey;
        public SiteBoard Board;
        public SiteLook Look;

        public string Ambience;

        public int? Ambient;

        public SceneLight[] Lights;

        public string[] EntryDoor;


        public int AmbientIn(SiteZone z) { return z.Ambient ?? Ambient.Value; }
        public SceneLight[] LightsIn(SiteZone z) { return z.Lights ?? Lights; }
        public string[] EntryDoorIn(SiteZone z) { return z.EntryDoor ?? EntryDoor; }

        public int? GroundJunk;

        public int? JobOffers;

        public bool? ExtraFromHoles;

        public bool? CalmPeople;

        public SiteNum ErraticPct;

        public bool? RepWaiver;
        public SiteBring Bring;
        public SiteHouseRule HouseRule;

        public string[] TripItems;

        public SiteZone[] Zones = new SiteZone[0];

        public SiteBudget Budget;

        public LayoutGroup Group(string key)
        {
            foreach (LayoutGroup g in Groups) if (g.Key == key) return g;
            throw new ArgumentException("地点 " + Id + " 没有布局组 " + key);
        }


        private void Zoned(List<string> bad)
        {
            var ids = new HashSet<string>();
            foreach (SiteZone z in Zones)
            {
                string at = "Zones." + z.Id;
                Need(bad, "zones 里 " + z.Id + " 这一块：要有名字、不重名", !string.IsNullOrEmpty(z.Id) && ids.Add(z.Id));
                Need(bad, at + "：是非的几格要写全", z.Spotted != null && z.Deaths != null && z.Crowd != null && z.Lookout != null && z.Scarf != null
                    && z.ScarfAnytime != null && z.Alarm != null && z.Needs != null);
            }
            if (Maps == null) return;
            foreach (RouteMapDef m in Maps)
                for (int i = 0; i < m.Stations.Length; i++)
                {
                    StationDef st = m.Stations[i];
                    Need(bad, "图 " + m.Id + " 的 stations[" + i + "].zone：" + (st.Zone == null ? "写了 zones，每一站都要写属于哪一块" : "zones 里没有 " + st.Zone), Zones.Length == 0 ? st.Zone == null : st.Zone != null && ids.Contains(st.Zone));
                }
        }

        private static void NeedCast(List<string> bad, string name, BudgetCast k)
        {
            if (!Need(bad, name, k != null)) return;
            Need(bad, name + ".Kinds", k.Kinds != null && Array.TrueForAll(k.Kinds, x => !string.IsNullOrEmpty(x.Key) && x.Weight.IsSet));
            Need(bad, name + ".AlsoDrawn", k.AlsoDrawn != null);
            Need(bad, name + ".FixedChar", k.FixedChar != null);
            Need(bad, name + ".FixedKey", k.FixedKey != null);
            Need(bad, name + ".GunBody", k.GunBody != null);
            Need(bad, name + ".GunUser", k.GunUser != null);
            Need(bad, name + ".GunFromTier", k.GunFromTier.IsSet);
            Need(bad, name + ".GunToTier", k.GunToTier.IsSet);
        }


        public List<string> Problems()
        {
            var bad = new List<string>();
            Need(bad, "Id", !string.IsNullOrEmpty(Id));
            Need(bad, "Source", !string.IsNullOrEmpty(Source));
            Need(bad, "SourceName", SourceName != null);
            Need(bad, "Was", Was != null);
            Need(bad, "NameKey", !string.IsNullOrEmpty(NameKey));
            Need(bad, "Maps", Maps != null && Maps.Length > 0);
            Need(bad, "Groups", Groups != null && Groups.Length > 0);
            Need(bad, "Tier", Tier != null);
            Need(bad, "People", People != SitePeople.Unset);
            Need(bad, "Locals", Locals != null);
            Need(bad, "Grudge", Grudge != SiteGrudge.Unset);
            if (Need(bad, "Grunts", Grunts != null))
            {
                Need(bad, "Grunts.Come", Grunts.Come != null);
                Need(bad, "Grunts.Guns", Grunts.Guns != null);
                Need(bad, "Grunts.HpGun", Grunts.HpGun.IsSet);
                Need(bad, "Grunts.HpMelee", Grunts.HpMelee.IsSet);
                Need(bad, "People：会来莽夫的地点，这种人要造得出莽夫（Battle.BuildGrunt）", Grunts.Come != true || SiteGrunts.CanBe(People));
            }
            if (Need(bad, "Ref", Ref != null))
            {
                Need(bad, "Ref.From", Ref.From.IsSet);
                Need(bad, "Ref.To", Ref.To.IsSet);
                Need(bad, "Ref.TargetPct", Ref.TargetPct.IsSet);
            }
            Need(bad, "NormalFewer", NormalFewer.IsSet);
            Need(bad, "AlarmChance", AlarmChance.IsSet);
            Need(bad, "ChallengeExtraPct", ChallengeExtraPct.IsSet);
            if (Need(bad, "Loot", Loot != null))
            {
                Loot.Problems(bad, "Loot.");
                Need(bad, "Loot.TargetRoom", Loot.TargetRoom != null);
                Need(bad, "Loot.Themed", Loot.Themed != null);
                Need(bad, "Loot.Table", (Loot.Table != null) != (Loot.Themed == true));
                Need(bad, "Loot.Table.Id", Loot.Table == null || Loot.Table.Id == Id);
                Need(bad, "Loot.Classes", Loot.Classes != null);
                Need(bad, "Loot.Prices", Loot.Prices != null);
                Need(bad, "Loot.BackpackPct", Loot.BackpackPct.IsSet);
                Need(bad, "Loot.Purity", Loot.Purity != null);
                Need(bad, "Loot.RatMeat", Loot.RatMeat != null);
            }
            Need(bad, "BoxKinds", BoxKinds != null);
            if (Need(bad, "Themes", Themes != null && (Themes.Length > 0 || Loot == null || Loot.Themed != true)))
                foreach (RoomTheme t in Themes)
                {
                    t.Loot.Problems(bad, "Themes." + t.Id + ".Loot.");
                    if (t.Vault != null) t.Vault.Problems(bad, "Themes." + t.Id + ".Vault.");
                }
            if (Need(bad, "Boss", Boss != null))
            {
                Need(bad, "Boss.Head", Boss.Head != null);
                Need(bad, "Boss.HpExpert", Boss.HpExpert.IsSet);
                Need(bad, "Boss.HpMaster", Boss.HpMaster.IsSet);
                Need(bad, "Boss.Extras", Boss.Extras != null);
                Need(bad, "Boss.GunMods", Boss.GunMods != null);
                Need(bad, "Boss.Prize", Boss.Prize != null);
                Need(bad, "Boss.PrizeKey", !string.IsNullOrEmpty(Boss.PrizeKey));
                Need(bad, "Boss.ClearedKey", !string.IsNullOrEmpty(Boss.ClearedKey));
                Need(bad, "Boss.WhyKey", Boss.WhyKey != null);
            }
            if (Need(bad, "Ambush", Ambush != null))
            {
                Need(bad, "Ambush.Rooms", Ambush.Rooms != null);
                Need(bad, "Ambush.Sneak", Ambush.Sneak != null);
                Need(bad, "Ambush.Fight", Ambush.Fight != null);
                Need(bad, "Ambush.Question", Ambush.Question != null);
                Need(bad, "Ambush.Pass", Ambush.Pass != null);
                Need(bad, "Ambush.FightMin", Ambush.FightMin.IsSet);
                Need(bad, "Ambush.FightMax", Ambush.FightMax.IsSet);
                Need(bad, "Ambush.FightIsAmbush", Ambush.FightIsAmbush != null);
                Need(bad, "Ambush.ShowAs", Ambush.ShowAs != null);
                Need(bad, "Ambush.TextKey", Ambush.TextKey != null);
                bool rooms = Ambush.Rooms != null && Ambush.Rooms.Length > 0;
                bool people = !string.IsNullOrEmpty(Ambush.Sneak + Ambush.Fight + Ambush.Question + Ambush.Pass);
                Need(bad, "Ambush：有过道房就要有人，没有过道房就不能写人", rooms == people);
            }
            Need(bad, "ArmedSwap", ArmedSwap != null);
            Need(bad, "Challenges", Challenges != null);
            Need(bad, "Tonights", Tonights != null);
            Need(bad, "TonightDescs", TonightDescs != null);
            Need(bad, "BoxTakenKey", !string.IsNullOrEmpty(BoxTakenKey));
            if (Need(bad, "Board", Board != null))
            {
                Need(bad, "Board.Deck", Board.Deck != SiteDeck.Unset);
                Need(bad, "Board.Sweep", Board.Sweep != null);
                Need(bad, "Board.Owner", Board.Owner != null);
                Need(bad, "Board.WhoKey", !string.IsNullOrEmpty(Board.WhoKey));
                Need(bad, "Board.DangersKey", !string.IsNullOrEmpty(Board.DangersKey));
                Need(bad, "Board.LootKey", !string.IsNullOrEmpty(Board.LootKey));
                Need(bad, "Board.StoryKey", !string.IsNullOrEmpty(Board.StoryKey));
                Need(bad, "Board.Rooms", Board.Rooms != null);
                Need(bad, "Board.Picture", !string.IsNullOrEmpty(Board.Picture));
                Need(bad, "Board.FocusXPct", Board.FocusXPct != null);
                Need(bad, "Board.FocusYPct", Board.FocusYPct != null);
                Need(bad, "Board.Unlock", Board.Unlock != SiteUnlock.Unset);
                Need(bad, "Board.UnlockId", Board.UnlockId != null && (Board.UnlockId.Length > 0) == (Board.Unlock == SiteUnlock.Contacts));
                Need(bad, "Board.DayOne", Board.DayOne != null);
                Need(bad, "Board.UnlockKey", Board.UnlockKey != null && (Board.UnlockKey.Length > 0) == (Board.Unlock == SiteUnlock.Contacts));
            }
            Need(bad, "Look", Look != SiteLook.Unset);
            Need(bad, "Ambience", Ambience != null);
            Need(bad, "Ambient", Ambient != null);
            Need(bad, "Lights", Lights != null);
            Need(bad, "EntryDoor", EntryDoor != null && (EntryDoor.Length == 1 || EntryDoor.Length == 2));
            Need(bad, "GroundJunk", GroundJunk != null);
            Need(bad, "JobOffers", JobOffers != null);
            Need(bad, "ExtraFromHoles", ExtraFromHoles != null);
            Need(bad, "CalmPeople", CalmPeople != null);
            Need(bad, "ErraticPct", ErraticPct.IsSet);
            Need(bad, "RepWaiver", RepWaiver != null);
            if (Need(bad, "Bring", Bring != null))
            {
                bool any = Bring.Ids != null && Bring.Ids.Length > 0;
                Need(bad, "Bring.Ids", Bring.Ids != null);
                Need(bad, "Bring.BoardKey", Bring.BoardKey != null && (Bring.BoardKey.Length > 0) == any);
                Need(bad, "Bring.RouteKey", Bring.RouteKey != null && (Bring.RouteKey.Length > 0) == any);
            }
            if (Need(bad, "HouseRule", HouseRule != null))
            {
                Need(bad, "HouseRule.TitleKey", HouseRule.TitleKey != null && (HouseRule.TitleKey.Length > 0) == HouseRule.Any);
                Need(bad, "HouseRule.TextKey", HouseRule.TextKey != null);
            }
            Need(bad, "TripItems", TripItems != null);
            if (Need(bad, "Zones", Zones != null)) Zoned(bad);
            if (Need(bad, "Budget", Budget != null))
            {
                Need(bad, "Budget.On", Budget.On.IsSet);
                Need(bad, "Budget.Base", Budget.Base.IsSet);
                Need(bad, "Budget.Hiding", Budget.Hiding != null);
                NeedCast(bad, "Budget.Room", Budget.Room);
                NeedCast(bad, "Budget.Boss", Budget.Boss);
            }
            return bad;
        }

        private static bool Need(List<string> bad, string what, bool ok)
        {
            if (!ok) bad.Add(what);
            return ok;
        }
    }
}
