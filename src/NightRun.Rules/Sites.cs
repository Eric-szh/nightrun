#pragma warning disable CS0618
using System.Collections.Generic;
using static NightRun.Rules.SiteLoot;
using static NightRun.Rules.SiteCfg;

namespace NightRun.Rules
{



    public struct StationOption
    {
        public RoomKind Kind;
        public int Danger;
        public string Group;

        public StationOption(RoomKind kind, int danger, string group) { Kind = kind; Danger = danger; Group = group; }
    }





    public sealed class StationDef
    {
        public int Col;
        public float Row;
        public bool Core;
        public bool Side;




        public bool Boss;

        public string Theme;

        public string Zone;

        public bool? Vault;
        public StationOption[] Options;
    }





    public enum LinkPath { Auto, HV, VH, HVH, VHV }






    public struct LinkDef
    {
        public int A, B;
        public EdgeKind Kind;
        public LinkPath Path;

        public float Mid;

        public LinkDef(int a, int b, EdgeKind kind = EdgeKind.Normal) { A = a; B = b; Kind = kind; Path = LinkPath.Auto; Mid = 0f; }
        public LinkDef(int a, int b, EdgeKind kind, LinkPath path, float mid = 0f) { A = a; B = b; Kind = kind; Path = path; Mid = mid; }
    }


    public struct NetPoint
    {
        public int Col, Row;
        public NetPoint(int col, int row) { Col = col; Row = row; }
    }





    public struct ExitDef
    {
        public int Col, Row;
        public string Goods;
        public ExitDef(int col, int row, string goods) { Col = col; Row = row; Goods = goods; }
    }





    public sealed class RouteMapDef
    {
        public string Id;
        public string Name;
        public StationDef[] Stations;
        public LinkDef[] Links;

        public int[] AlertOrder;




        public bool Net;
        public NetPoint[] Entries;
        public ExitDef[] Exits;
    }


    public sealed class LayoutGroup
    {
        public string Key;
        public string Name;
        public string Slug;
        public RoomKind Kind;
        public int Danger;
        public bool Core;

        public bool Boss;
        public RoomLayout[] Layouts;
    }






    public static class Sites
    {

        private const string Named = "通用代码不点名地点：要的数、字、机制问 Sites.ById(id) 的 SiteDef，没有就加一栏（.claude/rules/sites.md）";

        [System.Obsolete(Named)] public const string RatId = "nightrun.rat_storage";
        [System.Obsolete(Named)] public const string ScavId = "nightrun.scav_camp";
        [System.Obsolete(Named)] public const string DenId = "nightrun.thieves_den";

        [System.Obsolete(Named)] public const string CartelId = "nightrun.cartel_stash";

        [System.Obsolete(Named)] public const string UpperId = "nightrun.upper_storage";


        public static string NameOf(string id)
        {
            SiteDef s = ById(id);
            return s != null ? Loc.T(s.NameKey) : id;
        }

        private static StationDef S(int col, float row, RoomKind kind, int danger, string group, bool core = false, bool side = false)
        {
            return new StationDef { Col = col, Row = row, Core = core, Side = side, Options = new[] { new StationOption(kind, danger, group) } };
        }


        internal static StationDef BossStation(int col, float row, int danger, string group)
        {
            return new StationDef { Col = col, Row = row, Side = true, Boss = true, Options = new[] { new StationOption(RoomKind.Clear, danger, group) } };
        }


        public static string BossLabel { get { return Loc.T("nightrun.route.boss"); } }


        public const int BossExtraDanger = 1;

        private static LinkDef L(int a, int b, EdgeKind kind = EdgeKind.Normal) { return new LinkDef(a, b, kind); }


        private static int En(int i) { return RouteNet.EntryRef(i); }
        private static int Ex(int j) { return RouteNet.ExitRef(j); }
        private static LinkDef LP(int a, int b, LinkPath path, EdgeKind kind = EdgeKind.Normal, float mid = 0f) { return new LinkDef(a, b, kind, path, mid); }
        private static NetPoint P(int col, int row) { return new NetPoint(col, row); }
        private static ExitDef X(int col, int row, string goods) { return new ExitDef(col, row, goods); }




        [System.Obsolete(Named)] public static readonly SiteDef Rat = new SiteDef
        {
            Id = RatId,
            Source = "nightrun", SourceName = "",
            Maps = RatNet(),
            Groups = new[]
            {
                new LayoutGroup { Key = "clear1", Name = "清场（第一层）", Slug = "rat-clear1", Kind = RoomKind.Clear, Danger = 1, Layouts = RatStorage.ClearEasy },
                new LayoutGroup { Key = "clear2", Name = "清场（第二层）", Slug = "rat-clear2", Kind = RoomKind.Clear, Danger = 2, Layouts = RatStorage.ClearMid },
                new LayoutGroup { Key = "fetch", Name = "取货（第二层）", Slug = "rat-fetch", Kind = RoomKind.Fetch, Danger = 2, Layouts = RatStorage.FetchMid },
                new LayoutGroup { Key = "core", Name = "核心·取货", Slug = "rat-core", Kind = RoomKind.Fetch, Danger = 3, Core = true, Layouts = RatStorage.FetchCore },
                new LayoutGroup { Key = "rat_boss", Name = "难关·废弃的养鼠间", Slug = "rat-boss", Kind = RoomKind.Clear, Danger = 3 + BossExtraDanger, Boss = true, Layouts = RatStorage.Boss },
            },
            NameKey = "nightrun.site.rat_storage_name",
            Tier = 0,
            People = SitePeople.Rats,
            Locals = "",
            Grudge = SiteGrudge.None,
            Grunts = SiteGrunts.None(),
            Ref = new SiteRefDays { From = Cfg(c => c.RefDayRatFrom), To = Cfg(c => c.RefDayRatTo), TargetPct = Cfg(c => c.TargetRatPct) },
            NormalFewer = Cfg(c => c.NormalFewerRat),
            AlarmChance = 0,
            ChallengeExtraPct = Cfg(c => c.ChallengeExtraPctRat),
            Loot = new SiteLootDef
            {
                TierBasis = Cfg(c => c.LootTierBasisRat), PerBox = Cfg(c => c.LootPerBoxRat), Junk = Cfg(c => c.LootJunkRat), CoreHot = Cfg(c => c.CoreHotRat), BossHot = Cfg(c => c.BossHotRat), TargetRoom = LootTargetRoom.Core,
                NormalTierPct = Cfg(c => c.LootNormalTierPctRat), BossBoxLess = Cfg(c => c.BossBoxLessRat), Themed = false, Table = RatLoot(), Classes = RatClasses(), Prices = new Dictionary<string, int>(),
                BackpackPct = 0, Purity = false, RatMeat = true,
            },
            Boss = new SiteBoss
            {
                Head = "R", HpExpert = Cfg(c => c.MeatRatHpExpert), HpMaster = Cfg(c => c.MeatRatHpMaster),
                Extras = new[] { BossDrop.Meat(Cfg(c => c.BossMeatMin), Cfg(c => c.BossMeatMax)), BossDrop.Fixed(Abilities.RatTrapId, Cfg(c => c.BossTraps)),
                    BossDrop.Fixed("rat", 1) },
                GunMods = BoxLoot.RatBossMods, Prize = Abilities.RatGuardId, PrizeKey = "nightrun.prize_rat", ClearedKey = "nightrun.boss_cleared_rat", WhyKey = "",
            },
            Ambush = new SiteAmbush
            {
                Rooms = Corridors.Rat, Sneak = "", Fight = "r", Question = "", Pass = "", FightMin = Cfg(c => c.AmbushRatsMin), FightMax = Cfg(c => c.AmbushRatsMax),
                FightIsAmbush = false, ShowAs = AmbushKind.Fight, TextKey = "nightrun.run.ambush_rats",
            },
            ArmedSwap = Tonight.Melee,
            Challenges = new string[0],
            Tonights = new[] { TonightKind.FreshTrash },
            TonightDescs = new Dictionary<TonightKind, string> { { TonightKind.Crowded, "_rat_desc" }, { TonightKind.Sparse, "_rat_desc" } },
            BoxTakenKey = "nightrun.log.box_taken_tonight_rat",
            Board = new SiteBoard
            {
                Deck = SiteDeck.Lower, Sweep = true, Owner = "", Rooms = 3, Picture = "nr_card_rats", FocusXPct = 45, FocusYPct = 75,
                WhoKey = "nightrun.board.rat_who", DangersKey = "nightrun.board.rat_dangers", LootKey = "nightrun.board.rat_loot", StoryKey = "nightrun.board.rat_story",
                Unlock = SiteUnlock.None, UnlockId = "", UnlockKey = "",
                DayOne = true,
            },
            Look = SiteLook.Common,
            Ambience = "dumping_ground",
            GroundJunk = 0,
            ExtraFromHoles = true,
            CalmPeople = false,
            ErraticPct = 0,
            RepWaiver = false,
            Bring = SiteBring.None(),
            HouseRule = SiteHouseRule.None(),
            TripItems = new string[0],

            Budget = new SiteBudget { On = Cfg(c => c.BudgetRoomsRat ? 1 : 0), Base = Cfg(c => c.BudgetBaseRat), Room = BudgetCast.None(), Boss = BudgetCast.None(), Hiding = false },
        };




        [System.Obsolete(Named)] public static readonly SiteDef Scav = new SiteDef
        {
            Id = ScavId,
            Source = "nightrun", SourceName = "",
            Maps = ScavNet(),
            Groups = new[]
            {
                new LayoutGroup { Key = "sneak", Name = "潜行", Slug = "scav-sneak", Kind = RoomKind.Sneak, Danger = 2, Layouts = ScavCamp.Sneak },
                new LayoutGroup { Key = "trade", Name = "交易", Slug = "scav-trade", Kind = RoomKind.Trade, Danger = 1, Layouts = ScavCamp.Trade },
                new LayoutGroup { Key = "core", Name = "核心·盗窃", Slug = "scav-core", Kind = RoomKind.Fetch, Danger = 2, Core = true, Layouts = ScavCamp.FetchCore },
                new LayoutGroup { Key = "scav_boss", Name = "难关·对同伴下手的人", Slug = "scav-boss", Kind = RoomKind.Clear, Danger = 2 + BossExtraDanger, Boss = true, Layouts = ScavCamp.Boss },
            },
            NameKey = "nightrun.site.scav_camp_name",
            Tier = 0,
            People = SitePeople.Scavengers,
            Locals = "",
            Grudge = SiteGrudge.None,
            Grunts = new SiteGrunts { Come = true, Guns = false, HpGun = Cfg(c => c.GruntHpCamp), HpMelee = Cfg(c => c.GruntHpCamp) },
            Ref = new SiteRefDays { From = Cfg(c => c.RefDayScavFrom), To = Cfg(c => c.RefDayScavTo), TargetPct = Cfg(c => c.TargetScavPct) },
            NormalFewer = Cfg(c => c.NormalFewerScav),
            AlarmChance = Cfg(c => c.AlarmChanceScav),
            ChallengeExtraPct = Cfg(c => c.ChallengeExtraPctScav),
            Loot = new SiteLootDef
            {
                TierBasis = Cfg(c => c.LootTierBasis), PerBox = Cfg(c => c.LootPerBoxScav), Junk = Cfg(c => c.LootJunkScav), CoreHot = Cfg(c => c.CoreHotScav), BossHot = Cfg(c => c.BossHotScav), TargetRoom = LootTargetRoom.Core,
                NormalTierPct = Cfg(c => c.LootNormalTierPctScav), BossBoxLess = Cfg(c => c.BossBoxLessScav), Themed = false, Table = ScavLoot(), Classes = ScavClasses(), Prices = new Dictionary<string, int>(),
                BackpackPct = 0, Purity = false, RatMeat = false,
            },
            Boss = new SiteBoss
            {
                Head = "B", HpExpert = Cfg(c => c.CampBossHpExpert), HpMaster = Cfg(c => c.CampBossHpMaster),
                Extras = new[] { BossDrop.Fixed(Abilities.ArmorLiningId, 1), BossDrop.Chance(Abilities.CrowbarId, Cfg(c => c.BossCrowbarChance)), BossDrop.Chance(BoxLoot.ScavScannerId, Cfg(c => c.BossScannerChance)) },
                GunMods = BoxLoot.ScavBossMods, Prize = Abilities.DivvyPistolId, PrizeKey = "nightrun.prize_scav", ClearedKey = "nightrun.boss_cleared_scav",
                WhyKey = "nightrun.route.raiders_why",
            },
            Ambush = new SiteAmbush
            {
                Rooms = Corridors.Scav, Sneak = "s", Fight = "s", Question = "s", Pass = "w", FightMin = Cfg(c => c.AmbushFightMin), FightMax = Cfg(c => c.AmbushFightMax),
                FightIsAmbush = true, ShowAs = AmbushKind.Sneak, TextKey = "",
            },
            ArmedSwap = "sw",
            Challenges = new[] { Challenge.Armed, Challenge.Lookout, Challenge.Firepower },
            Tonights = new[] { TonightKind.LowerBlackout, TonightKind.Barter, TonightKind.Relief },
            TonightDescs = new Dictionary<TonightKind, string>(),
            BoxTakenKey = "nightrun.log.box_taken_tonight",
            Board = new SiteBoard
            {
                Deck = SiteDeck.Lower, Sweep = false, Owner = Factions.Lower, Rooms = 3, Picture = "nr_card_scav", FocusXPct = 52, FocusYPct = 50,
                WhoKey = "nightrun.board.scav_who", DangersKey = "nightrun.board.scav_dangers", LootKey = "nightrun.board.scav_loot", StoryKey = "nightrun.board.scav_story",
                Unlock = SiteUnlock.None, UnlockId = "", UnlockKey = "",
                DayOne = false,
            },
            Look = SiteLook.Common,
            Ambience = "dumping_ground",
            GroundJunk = 0,
            ExtraFromHoles = false,
            CalmPeople = true,
            ErraticPct = 0,
            RepWaiver = false,
            Bring = SiteBring.None(),
            HouseRule = SiteHouseRule.None(),
            TripItems = new string[0],
            Budget = new SiteBudget
            {
                On = Cfg(c => c.BudgetRoomsScav ? 1 : 0), Base = Cfg(c => c.BudgetBaseScav), Room = BudgetCast.None(), Hiding = false,

                Boss = new BudgetCast
                {
                    Kinds = new[]
                    {
                        new BudgetKind(ThreatCost.RaiderPipe, 'b', Cfg(c => c.BudgetRaiderPipeWeight), false, "pipe_weapon"),
                        new BudgetKind(ThreatCost.RaiderCrowbar, 'b', Cfg(c => c.BudgetRaiderCrowbarWeight), false, "crowbar"),
                        new BudgetKind(ThreatCost.RaiderHatchet, 'b', Cfg(c => c.BudgetRaiderHatchetWeight), false, "hatchet"),
                    },
                    AlsoDrawn = "", FixedChar = "B", FixedKey = ThreatCost.CampBoss, GunBody = ThreatCost.ThiefGun, GunUser = GunUser.Other, GunFromTier = 0, GunToTier = 1,
                },
            },
        };









        [System.Obsolete(Named)] public static readonly SiteDef Den = new SiteDef
        {
            Id = DenId,
            Source = "nightrun", SourceName = "",
            Maps = DenNet(),
            Groups = new[]
            {
                new LayoutGroup { Key = "clear", Name = "清场", Slug = "den-clear", Kind = RoomKind.Clear, Danger = 2, Layouts = ThievesDen.Clear },
                new LayoutGroup { Key = "entry", Name = "入口清场", Slug = "den-entry", Kind = RoomKind.Clear, Danger = 2, Layouts = ThievesDen.Entry },
                new LayoutGroup { Key = "fetch", Name = "取货", Slug = "den-fetch", Kind = RoomKind.Fetch, Danger = 2, Layouts = ThievesDen.Fetch },
                new LayoutGroup { Key = "core", Name = "核心·取货", Slug = "den-core", Kind = RoomKind.Fetch, Danger = 3, Core = true, Layouts = ThievesDen.Core },
                new LayoutGroup { Key = "den_boss", Name = "难关·转移赃物", Slug = "den-boss", Kind = RoomKind.Clear, Danger = 3 + BossExtraDanger, Boss = true, Layouts = ThievesDen.Boss },
            },
            NameKey = "nightrun.site.thieves_den_name",
            Tier = 1,
            People = SitePeople.Thieves,
            Locals = "",
            Grudge = SiteGrudge.Plain,
            Grunts = new SiteGrunts { Come = true, Guns = true, HpGun = Cfg(c => c.GruntHpDenGun), HpMelee = Cfg(c => c.GruntHpDenMelee) },
            Ref = new SiteRefDays { From = Cfg(c => c.RefDayDenFrom), To = Cfg(c => c.RefDayDenTo), TargetPct = Cfg(c => c.TargetDenPct) },
            NormalFewer = Cfg(c => c.NormalFewerDen),
            AlarmChance = Cfg(c => c.AlarmChanceDen),
            ChallengeExtraPct = Cfg(c => c.ChallengeExtraPctDen),
            Loot = new SiteLootDef
            {
                TierBasis = Cfg(c => c.LootTierBasisDen), PerBox = Cfg(c => c.LootPerBoxDen), Junk = Cfg(c => c.LootJunkDen), CoreHot = Cfg(c => c.CoreHotDen), BossHot = Cfg(c => c.BossHotDen), TargetRoom = LootTargetRoom.Core,
                NormalTierPct = Cfg(c => c.LootNormalTierPctDen), BossBoxLess = Cfg(c => c.BossBoxLessDen), Themed = false, Table = DenLoot(), Classes = DenClasses(), Prices = new Dictionary<string, int>(),
                BackpackPct = Cfg(c => c.DenBackpackChance), Purity = false, RatMeat = false,
            },
            Boss = new SiteBoss
            {
                Head = "", HpExpert = 0, HpMaster = 0,
                Extras = new[] { BossDrop.OneOf(50, BoxLoot.DenBossChips, BoxLoot.DenBossKeycards) },
                GunMods = BoxLoot.DenBossMods, Prize = Abilities.WaylayKnifeId, PrizeKey = "nightrun.prize_den", ClearedKey = "nightrun.boss_cleared_den", WhyKey = "",
            },
            Ambush = new SiteAmbush
            {
                Rooms = Corridors.Den, Sneak = "tktktktk", Fight = "ktg", Question = "", Pass = "", FightMin = Cfg(c => c.AmbushFightMin), FightMax = Cfg(c => c.AmbushFightMax),
                FightIsAmbush = true, ShowAs = AmbushKind.Fight, TextKey = "",
            },
            ArmedSwap = Tonight.Melee,
            Challenges = new[] { Challenge.Armed, Challenge.Lookout, Challenge.Firepower },
            Tonights = new[] { TonightKind.Armed, TonightKind.LowerBlackout, TonightKind.MobJustice, TonightKind.NewGuns, TonightKind.GunBuyers, TonightKind.Pickpockets },
            TonightDescs = new Dictionary<TonightKind, string>(),
            BoxTakenKey = "nightrun.log.box_taken_tonight",
            Board = new SiteBoard
            {

                Deck = SiteDeck.Lower, Sweep = true, Owner = "", Rooms = 4, Picture = "nr_card_den", FocusXPct = 42, FocusYPct = 50,
                WhoKey = "nightrun.board.den_who", DangersKey = "nightrun.board.den_dangers", LootKey = "nightrun.board.den_loot", StoryKey = "nightrun.board.den_story",
                Unlock = SiteUnlock.None, UnlockId = "", UnlockKey = "",
                DayOne = false,
            },
            Look = SiteLook.Den,
            Ambience = "commissary",
            GroundJunk = 0,
            ExtraFromHoles = false,
            CalmPeople = false,
            ErraticPct = Cfg(c => c.ErraticDenTripPct),
            RepWaiver = false,
            Bring = SiteBring.None(),
            HouseRule = SiteHouseRule.None(),
            TripItems = new string[0],
            Budget = new SiteBudget
            {
                On = Cfg(c => c.BudgetRoomsDen ? 1 : 0), Base = Cfg(c => c.BudgetBaseDen), Hiding = true,

                Room = new BudgetCast
                {
                    Kinds = new[]
                    {
                        new BudgetKind(ThreatCost.ThiefPipe, 't', Cfg(c => c.BudgetDenPipeWeight)),
                        new BudgetKind(ThreatCost.ThiefKnife, 'k', Cfg(c => c.BudgetDenCleaverWeight)),
                        new BudgetKind(ThreatCost.ThiefGun, 'g', Cfg(c => c.BudgetDenGunWeight), true),
                    },
                    AlsoDrawn = "G", FixedChar = "", FixedKey = "", GunBody = ThreatCost.ThiefGun, GunUser = GunUser.Other, GunFromTier = 0, GunToTier = 1,
                },

                Boss = new BudgetCast
                {
                    Kinds = new[]
                    {
                        new BudgetKind(ThreatCost.ThugPipe, 'T', Cfg(c => c.BudgetThugPipeWeight)),
                        new BudgetKind(ThreatCost.ThugKnife, 'K', Cfg(c => c.BudgetThugKnifeWeight)),
                    },
                    AlsoDrawn = "", FixedChar = "", FixedKey = "", GunBody = ThreatCost.ThiefGun, GunUser = GunUser.Other, GunFromTier = 0, GunToTier = 1,
                },
            },
        };

















        private static RouteMapDef[] RatNet()
        {
            return new[]
            {















                new RouteMapDef
                {
                    Id = "n1", Name = "货架环", Net = true,
                    Stations = new[]
                    {
                        S(1, 1f, RoomKind.Clear, 1, "clear1"),
                        S(3, 1f, RoomKind.Clear, 1, "clear1"),
                        S(5, 2f, RoomKind.Clear, 1, "clear1"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(1, 3f, RoomKind.Clear, 2, "clear2"),
                        S(5, 4f, RoomKind.Fetch, 2, "fetch"),
                        S(2, 5f, RoomKind.Clear, 1, "clear1"),
                        S(4, 5f, RoomKind.Clear, 1, "clear1"),
                        S(1, 5f, RoomKind.Rest, 0, null),
                        S(6, 4f, RoomKind.Fetch, 2, "fetch", side: true),
                        BossStation(0, 3f, 3 + BossExtraDanger, "rat_boss"),
                    },
                    Entries = new[] { P(0, 1), P(6, 2), P(2, 6) },
                    Exits = new[] { X(3, 0, SiteLoot.ClassMaterial), X(4, 6, SiteLoot.ClassHousehold) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 1), L(Ex(0), 1), LP(1, 2, LinkPath.HV), L(En(1), 2),
                        L(0, 4), L(2, 5), L(4, 3), LP(5, 3, LinkPath.HV),
                        LP(2, 3, LinkPath.HVH, EdgeKind.Rubble, 4f), L(3, 1, EdgeKind.Known),
                        L(4, 8), L(8, 6), L(En(2), 6), L(6, 7), L(Ex(1), 7), LP(5, 7, LinkPath.VH),
                        L(5, 9), L(4, 10),
                    },
                    AlertOrder = new[] { 3, 5, 4, 9, 0, 2, 6, 1, 7 },
                },















                new RouteMapDef
                {
                    Id = "n2", Name = "长廊", Net = true,
                    Stations = new[]
                    {
                        S(1, 1f, RoomKind.Clear, 1, "clear1"),
                        S(5, 1f, RoomKind.Clear, 1, "clear1"),
                        S(1, 4f, RoomKind.Clear, 1, "clear1"),
                        S(2, 5f, RoomKind.Clear, 1, "clear1"),
                        S(5, 3f, RoomKind.Clear, 1, "clear1"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(1, 2f, RoomKind.Rest, 0, null),
                        S(4, 4f, RoomKind.Fetch, 2, "fetch"),
                        S(1, 0f, RoomKind.Fetch, 2, "fetch", side: true),
                        BossStation(0, 2f, 3 + BossExtraDanger, "rat_boss"),
                    },
                    Entries = new[] { P(0, 1), P(0, 4), P(6, 3) },
                    Exits = new[] { X(5, 0, SiteLoot.ClassHousehold), X(2, 6, SiteLoot.ClassMaterial) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 8), L(0, 1), L(Ex(0), 1), L(En(1), 2), LP(2, 3, LinkPath.VH), L(Ex(1), 3),
                        L(En(2), 4), L(4, 1), L(0, 6), L(6, 2), LP(6, 5, LinkPath.HV),
                        L(4, 5, EdgeKind.Rubble), LP(5, 3, LinkPath.HV, EdgeKind.Known),
                        LP(5, 7, LinkPath.VH), LP(7, 3, LinkPath.VH), L(6, 9),
                    },
                    AlertOrder = new[] { 5, 7, 4, 8, 0, 1, 2, 3 },
                },
            };
        }


        private static RouteMapDef[] ScavNet()
        {
            return new[]
            {















                new RouteMapDef
                {
                    Id = "n1", Name = "哨口", Net = true,
                    Stations = new[]
                    {
                        S(2, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 1f, RoomKind.Trade, 1, "trade"),
                        S(1, 3f, RoomKind.Sneak, 1, "sneak"),
                        S(1, 5f, RoomKind.Trade, 1, "trade"),
                        S(5, 3f, RoomKind.Sneak, 1, "sneak"),
                        S(3, 3f, RoomKind.Fetch, 2, "core", core: true),
                        S(3, 2f, RoomKind.Trade, 1, "trade"),
                        S(5, 4f, RoomKind.Trade, 1, "trade"),
                        S(4, 3f, RoomKind.Rest, 0, null),
                        BossStation(5, 5f, 2 + BossExtraDanger, "scav_boss"),
                    },
                    Entries = new[] { P(2, 0), P(0, 3), P(6, 3) },
                    Exits = new[] { X(4, 0, SiteLoot.ClassMedical), X(0, 5, SiteLoot.ClassHousehold) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 1), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), LP(4, 1, LinkPath.VH), LP(0, 6, LinkPath.VH), L(6, 5),
                        L(2, 5, EdgeKind.Rubble), LP(5, 3, LinkPath.VH, EdgeKind.Known),
                        L(4, 8), L(8, 5), L(4, 7), L(7, 9),
                    },
                },














                new RouteMapDef
                {
                    Id = "n2", Name = "后坡", Net = true,
                    Stations = new[]
                    {
                        S(1, 2f, RoomKind.Sneak, 1, "sneak"),
                        S(2, 1f, RoomKind.Trade, 1, "trade"),
                        S(3, 4f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 4f, RoomKind.Trade, 1, "trade"),
                        S(5, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 2f, RoomKind.Fetch, 2, "core", core: true),
                        S(3, 2f, RoomKind.Rest, 0, null),
                        S(5, 3f, RoomKind.Trade, 1, "trade"),
                        S(2, 3f, RoomKind.Trade, 1, "trade"),
                        S(6, 3f, RoomKind.Trade, 1, "trade", side: true),
                        BossStation(1, 3f, 2 + BossExtraDanger, "scav_boss"),
                    },
                    Entries = new[] { P(0, 2), P(3, 5), P(5, 0) },
                    Exits = new[] { X(2, 0, SiteLoot.ClassHousehold), X(4, 5, SiteLoot.ClassMedical) },
                    Links = new[]
                    {
                        L(En(0), 0), LP(0, 1, LinkPath.VH), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), L(4, 1), L(0, 6), L(6, 5),
                        LP(4, 5, LinkPath.VH, EdgeKind.Rubble), L(5, 3, EdgeKind.Known),
                        LP(7, 3, LinkPath.VH), L(7, 9), LP(2, 8, LinkPath.HV), LP(8, 6, LinkPath.HV), L(8, 10),
                    },
                },
            };
        }





        private static RouteMapDef[] DenNet()
        {
            return new[]
            {
















                new RouteMapDef
                {
                    Id = "n1", Name = "前后门", Net = true,
                    Stations = new[]
                    {
                        S(1, 2f, RoomKind.Clear, 1, "entry"),
                        S(1, 4f, RoomKind.Clear, 1, "entry"),
                        S(4, 1f, RoomKind.Clear, 1, "entry"),
                        S(6, 1f, RoomKind.Clear, 1, "entry"),
                        S(2, 5f, RoomKind.Clear, 1, "entry"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(3, 2f, RoomKind.Rest, 0, null),
                        S(5, 3f, RoomKind.Fetch, 2, "fetch"),
                        S(4, 4f, RoomKind.Clear, 2, "clear"),
                        S(1, 1f, RoomKind.Fetch, 2, "fetch", side: true),
                        BossStation(4, 5f, 3 + BossExtraDanger, "den_boss"),
                    },
                    Entries = new[] { P(0, 2), P(4, 0), P(2, 6) },
                    Exits = new[] { X(0, 4, SiteLoot.ClassAmmo), X(7, 1, SiteLoot.ClassMedical) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 1), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), LP(4, 1, LinkPath.HV), L(0, 6), L(6, 5), LP(2, 6, LinkPath.HV),
                        L(5, 7), LP(7, 3, LinkPath.HV), LP(6, 7, LinkPath.HV),
                        LP(4, 5, LinkPath.HV, EdgeKind.Rubble), LP(5, 1, LinkPath.HVH, EdgeKind.Known, 2f),
                        LP(8, 7, LinkPath.HV), L(8, 10), L(0, 9),
                    },
                },
















                new RouteMapDef
                {
                    Id = "n2", Name = "货仓", Net = true,
                    Stations = new[]
                    {
                        S(1, 3f, RoomKind.Clear, 1, "entry"),
                        S(3, 5f, RoomKind.Clear, 1, "entry"),
                        S(1, 1f, RoomKind.Clear, 1, "entry"),
                        S(2, 1f, RoomKind.Clear, 1, "entry"),
                        S(5, 5f, RoomKind.Clear, 1, "entry"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(3, 1f, RoomKind.Rest, 0, null),
                        S(5, 3f, RoomKind.Fetch, 2, "fetch"),
                        S(5, 1f, RoomKind.Fetch, 2, "fetch"),
                        BossStation(6, 3f, 3 + BossExtraDanger, "den_boss"),
                    },
                    Entries = new[] { P(0, 3), P(0, 1), P(6, 5) },
                    Exits = new[] { X(3, 6, SiteLoot.ClassAccessCard), X(2, 0, SiteLoot.ClassAmmo) },
                    Links = new[]
                    {
                        L(En(0), 0), LP(0, 1, LinkPath.VH), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), L(4, 1), L(2, 0),
                        L(0, 5, EdgeKind.Rubble), L(5, 1, EdgeKind.Known),
                        L(3, 6), L(6, 5), L(6, 8), L(8, 7), L(5, 7), L(7, 4), L(7, 9),
                    },
                },
            };
        }







        private static SiteLootTable RatLoot()
        {
            return new SiteLootTable(RatId,
                new object[] { "nuts_metal", 8, "wire", 8, "printer_plastic", 6, "common_ore", 6, "toilet_paper", 12, "paper_towel", 14, "shampoo", 10, "toothpaste", 6, "water_filter", 8, "cup_noodle", 6, "bandage_item", 4, WaterBottle, 6 },

                new object[] { "gun_part", 7, "common_electronic", 11, "kotton_fabric", 6, "turbo_booster", 6, "metal_ingot", 8, "rare_ore", 6, "pack_condom", 6, "box_tampon", 6, MeleeMods.BlackPaintId, 4,
                    "system_module_performance", 4, "system_module_efficiancy", 4, "system_module_quality", 4, "system_module_corrupt", 6,
                    TurretLoot.Capacitor, 3,
                    "rat", 18 },




                new object[] { "system_module_streamlining", 9, "farm_module_nutrifruit", 9, "module_extractor", 6, "printer_module_metal", 9, "loot_crate_engineering", 6,
                    "current_converter", 8, "furnace_module_blast", 8, "module_bay_expansion_kit", 8, "advanced_flux_agent", 8, "system_module_overclock", 6, TurretLoot.Charger, 3, "rare_electronic", 4 },

                new object[] { "turbo_booster_adv", 1 },


                new object[] { "scrap_metal", 3, "junk", 2 });
        }

        private static Dictionary<string, HashSet<string>> RatClasses()
        {
            return new Dictionary<string, HashSet<string>>
            {
                { ClassMaterial, new HashSet<string> { "nuts_metal", "wire", "printer_plastic", "gun_part", "common_electronic", "kotton_fabric", "advanced_flux_agent", "rare_electronic",
                    "common_ore", "metal_ingot", "rare_ore" } },
                { ClassHousehold, new HashSet<string> { "toilet_paper", "paper_towel", "shampoo", "water_filter", "toothpaste", "pack_condom", "box_tampon" } },
            };
        }


        private static SiteLootTable ScavLoot()
        {
            return new SiteLootTable(ScavId,

                new object[] { "cup_noodle", 8, "galaxy_blend", 10, "processed_meat", 10, "energy_drink", 6, "nutrifruit", 4, "hemostatic_bandage_item", 10, "topical_bandage_item", 8, "bandage_item", 2, "water_filter", 8, "smelling_salt", 4, "scratcher", 4,
                    WaterBottle, 10, "water_ration_small", 4, UsedCasingLoot, 6 },

                new object[] { "screwdriver", 6, "wire_cutter", 8, "crowbar", 8, "flashlight", 6, "welder", 6, "rubbing_alcohol", 8, "kotton_fiber", 6, "kotton_fabric", 8, "salve", 8, "packet_red_cigarette", 6, "nudka", 5, "nutrifruit_seed", 6, TabletBox, 8, Abilities.ArmorLiningId, 6,
                    "common_medical", 6, "blood_bag", 6, "tilapia_skin_graft", 4, "hatchet", 4, "kitchen_knife", 4, "box_cutter", 2, MeleeMods.QuickSheathId, 4, TurretLoot.Lining, 2 },



                new object[] { "aquascan", 22, "surgery_tool", 22, "portable_water_purifier", 18, "metal_scanner", 18, "uv_filter", 23, "blue_blood_bag", 18, "black_injector", 6, TurretLoot.Gun, 6, "rare_electronic", 5 },
                new object[] { "water_filter_adv", 1 });
        }

        private static Dictionary<string, HashSet<string>> ScavClasses()
        {
            return new Dictionary<string, HashSet<string>>
            {
                { ClassMedical, new HashSet<string> { "hemostatic_bandage_item", "topical_bandage_item", "smelling_salt", "rubbing_alcohol", "salve", "common_medical", "surgery_tool", "blue_blood_bag", "black_injector", "blood_bag", "tilapia_skin_graft" } },
                { ClassHousehold, new HashSet<string> { "water_filter", "kitchen_knife", "box_cutter", "aquascan", "portable_water_purifier", "water_filter_adv" } },
            };
        }






        private static SiteLootTable DenLoot()
        {
            return new SiteLootTable(DenId,
                new object[] { "cup_noodle", 6, "galaxy_blend", 3, "processed_meat", 6, "red_beer", 3, "shampoo", 6, "paper_towel", 6, "hemostatic_bandage_item", 8, "small_pistol_ammo", 10, "heavy_pistol_ammo", 8, "scratcher", 4, "ser_keycard", 1,
                    WaterBottle, 8, UsedCasingLoot, 6,

                    "toothpaste", 5 },

                new object[] { SellerStock.Ammo45, 24, SellerStock.Ammo12, 24, OwnGuns.Ammo762, 12, "med_keycard", 4, "eng_keycard", 4, "sec_keycard", 2, "common_chemical", 20, "box_tampon", 34, "nudka", 20, "packet_red_cigarette", 20, "pink_injector", 20, "salve", 16, "kitchen_cleaver", 12, "combat_knife", 12, "system_module_performance", 12, "system_module_efficiancy", 12, "system_module_quality", 12, "neuroactive_perfume", 24, Abilities.ArmorLiningId, 20,




                    "flashbang_grenade", 1, "smoke_grenade", 1, "heavy_pistol_ammo_p", 1,

                    Grenade25Loot, 1,

                    "system_module_overclock", 6, "system_module_fineness", 6, "pink_alt_injector", 16, "common_medical", 12,

                    ArmorDefs.PlateLight, 6, ArmorDefs.PlateStandard, 6, ArmorDefs.PlateSpecial, 1, ArmorDefs.PlateHeavy, 1, ArmorDefs.PlateOld, 1, TurretLoot.Saver, 3, TurretLoot.Plate, 3 },










                new object[] { "stun_baton", 18, "pheromone_perfume", 18, "bottled_water_premium", 16, "loot_crate_evidence", 4, "loot_crate_medical", 4, "loot_crate_security", 4, "loot_crate_service", 4, "loot_crate_engineering", 4,
                    "crypto_module_ser", 4, "crypto_module_med", 2, "crypto_module_eng", 2, "crypto_module_sec", 2, "current_converter", 8, "blue_blood_bag", 10,
                    "crypto_module_cmd", 1, TurretLoot.Speaker, 3 },
                new object[] { "skincare_cream", 2, "system_capped_neural_core", 1 });
        }

        private static Dictionary<string, HashSet<string>> DenClasses()
        {
            return new Dictionary<string, HashSet<string>>
            {

                { ClassAmmo, new HashSet<string>(AmmoDefs.GoodsIds()) { Grenade25Loot } },
                { ClassMedical, new HashSet<string> { "hemostatic_bandage_item", "pink_injector", "pink_alt_injector", "salve", "common_medical", "blue_blood_bag" } },
                { ClassAccessCard, new HashSet<string> { "ser_keycard", "med_keycard", "eng_keycard", "sec_keycard", "crypto_module_ser", "crypto_module_med", "crypto_module_eng", "crypto_module_sec", "crypto_module_cmd" } },
            };
        }


        [System.Obsolete(Named)] public static readonly SiteDef CartelSite = CartelStash.Site();


        [System.Obsolete(Named)] public static readonly SiteDef UpperSite = UpperStorage.Site();





        public static readonly SiteDef[] Own = { Rat, Scav, Den, CartelSite, UpperSite };


        private sealed class Roster
        {
            public SiteDef[] All;
            public readonly Dictionary<string, SiteDef> ById = new Dictionary<string, SiteDef>();

            public readonly Dictionary<string, int> Prices = new Dictionary<string, int>();
        }

        private static volatile Roster _now;

        static Sites() { _now = Make(Own); }


        private static Roster Make(SiteDef[] all)
        {
            var r = new Roster { All = all };
            foreach (SiteDef s in all)
            {
                List<string> bad = s.Problems();
                if (bad.Count > 0) throw new System.ArgumentException("地点 " + (s.Id ?? "（没有 id）") + " 的定义没填齐：" + string.Join("、", bad.ToArray()));
                if (r.ById.ContainsKey(s.Id)) throw new System.ArgumentException("地点 id 重复：" + s.Id);
                r.ById[s.Id] = s;
                foreach (KeyValuePair<string, int> e in s.Loot.Prices) if (!r.Prices.ContainsKey(e.Key)) r.Prices[e.Key] = e.Value;
            }
            return r;
        }


        public static SiteDef[] All { get { return _now.All; } }


        internal static bool Replace(List<SiteDef> others)
        {
            var all = new List<SiteDef>(Own);
            all.AddRange(others);
            SiteDef[] now = _now.All;
            bool same = now.Length == all.Count;
            for (int i = 0; same && i < now.Length; i++) same = now[i] == all[i];
            if (!same) _now = Make(all.ToArray());
            return !same;
        }


        [System.ThreadStatic] private static SiteDef _trying;


        internal static void Trying(SiteDef s, System.Action act)
        {
            SiteDef was = _trying;
            _trying = s;
            try { act(); }
            finally { _trying = was; }
        }


        internal static int OtherPrice(string id)
        {
            int v;
            if (_trying != null && _trying.Loot.Prices.TryGetValue(id, out v)) return v;
            Roster now = _now;
            return now != null && now.Prices.TryGetValue(id, out v) ? v : -1;
        }


        public static SiteDef Find(string id)
        {
            SiteDef s = ById(id);
            if (s == null) throw new System.ArgumentException("没有这个地点: " + id);
            return s;
        }


        public static SiteDef ById(string id)
        {
            if (id == null) return null;
            if (_trying != null && _trying.Id == id) return _trying;
            SiteDef s;
            return _now.ById.TryGetValue(id, out s) ? s : null;
        }


        public static bool FromHoles(string id) { SiteDef s = ById(id); return s != null && s.ExtraFromHoles == true; }


        public static SiteZone ZoneOf(string siteId, RouteNode n)
        {
            SiteDef s = ById(siteId);
            if (s == null || s.Zones.Length == 0 || n == null) return SiteZone.Whole;
            if (n.Zone == null && n.IsCorridor) return SiteZone.Whole;
            foreach (SiteZone z in s.Zones) if (z.Id == n.Zone) return z;
            throw new System.InvalidOperationException(siteId + " 的 #" + n.Id + " 不在哪一块里：" + (n.Zone ?? "空"));
        }


        public static bool Calm(string id) { SiteDef s = ById(id); return s != null && s.CalmPeople == true; }


        public static bool IsTripItem(string itemId)
        {
            foreach (SiteDef s in All) if (System.Array.IndexOf(s.TripItems, itemId) >= 0) return true;
            return false;
        }


        public static Route Generate(string siteId, Rng rng, int alert, RulesConfig c = null)
        {
            return GenerateNet(Find(siteId), rng, alert, c);
        }

        public static Route Generate(SiteDef site, Rng rng, int alert, RulesConfig c = null) { return GenerateNet(site, rng, alert, c); }


        public static RouteMapDef MapOf(Route r)
        {
            SiteDef site = r != null && r.SiteId != null ? ById(r.SiteId) : null;
            if (site == null || site.Maps == null) return null;
            foreach (RouteMapDef m in site.Maps) if (m.Id == r.MapId) return m;
            return null;
        }


        public static Route Build(SiteDef site, RouteMapDef m, Rng rng, int alert, RulesConfig c = null)
        {

            ulong tripSeed = rng.State;
            var r = new Route
            {
                SiteId = site.Id, MapId = m.Id, MapName = m.Name,
                ShortcutKey = site.Id + "." + m.Id + ".cleared",
                Seed = tripSeed
            };

            Rng bossRng = new Rng(tripSeed ^ 0xB0551B0551UL);
            foreach (StationDef st in m.Stations)
            {
                Rng pick = st.Boss ? bossRng : rng;
                StationOption o = st.Options.Length > 1 ? st.Options[pick.Next(st.Options.Length)] : st.Options[0];
                RoomLayout layout = null;
                if (o.Group != null)
                {
                    RoomLayout[] options = site.Group(o.Group).Layouts;
                    layout = options[pick.Next(options.Length)];
                }
                RouteNode n = r.Add(st.Col, st.Row, o.Kind, o.Danger, layout);
                n.Core = st.Core;
                n.Side = st.Side;
                n.Boss = st.Boss;
                n.Theme = st.Theme;
                n.Zone = st.Zone;
                n.VaultMark = st.Vault;

                if (st.Boss && Ledger.IsLedger(layout)) Ledger.Roll(layout.Map, pick, c ?? Placements.Default, out n.ShutterPhases, out n.LedgerSpawns);
            }

            foreach (LinkDef l in m.Links)
            {
                int a = l.A, b = l.B;
                if (b < 0) { int t = a; a = b; b = t; }
                r.LinkRef(a, b, l.Kind);
            }
            if (m.AlertOrder != null && m.AlertOrder.Length > 0)
                for (int i = 0; i < alert; i++) r.Nodes[m.AlertOrder[i % m.AlertOrder.Length]].Extra++;
            if (m.Net) SetUpNet(r, m, tripSeed);
            TripMoments.RouteBuilt.Run(new TripCtx(r, c));
            Placements.Assign(r, site.Id, tripSeed, c);
            LayoutParts.Assign(r, c);
            return r;
        }






        public static Route GenerateNet(SiteDef site, Rng rng, int alert, RulesConfig c = null)
        {
            if (site.Maps == null || site.Maps.Length == 0) throw new System.ArgumentException("地点 " + site.Id + " 没有路网图");
            RouteMapDef m = site.Maps[rng.Next(site.Maps.Length)];
            return BuildNet(site, m, rng, alert, c);
        }





        public static Route BuildNet(SiteDef site, RouteMapDef m, Rng rng, int alert, RulesConfig c = null)
        {
            if (!m.Net) throw new System.ArgumentException("图 " + m.Id + " 不是路网图");
            return Build(site, m, rng, alert, c);
        }


        private static void SetUpNet(Route r, RouteMapDef m, ulong tripSeed)
        {
            r.Net = true;
            foreach (NetPoint p in m.Entries) r.Entries.Add(new NetPoint(p.Col, p.Row));
            for (int j = 0; j < m.Exits.Length; j++)
            {
                int room = -1;
                foreach (LinkDef l in m.Links)
                {
                    if (l.A == RouteNet.ExitRef(j)) room = l.B;
                    else if (l.B == RouteNet.ExitRef(j)) room = l.A;
                }
                r.Exits.Add(new RouteExit { Index = j, Col = m.Exits[j].Col, Row = m.Exits[j].Row, Room = room, Goods = m.Exits[j].Goods });
            }

            r.SetEntry(new Rng(tripSeed ^ 0xE47A11CE5UL).Next(m.Entries.Length));
        }
    }
}
