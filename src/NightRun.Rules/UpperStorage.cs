#pragma warning disable CS0618
using System.Collections.Generic;
using static NightRun.Rules.SiteCfg;

namespace NightRun.Rules
{








    public static partial class UpperStorage
    {


        public const string UnlockUpgradeId = "nightrun.upper_storage";
        public const string KMedCabinet = "nightrun.box.med_cabinet", KMedFridge = "nightrun.box.med_fridge", KMedVault = "nightrun.box.med_vault";
        public const string KSecAmmo = "nightrun.box.sec_ammo", KSecGear = "nightrun.box.sec_gear", KSecVault = "nightrun.box.sec_vault";
        public const string KEngParts = "nightrun.box.eng_parts", KEngModules = "nightrun.box.eng_modules", KEngVault = "nightrun.box.eng_vault";
        public const string KSerDaily = "nightrun.box.ser_daily", KSerFood = "nightrun.box.ser_food", KSerVault = "nightrun.box.ser_vault";


        public const string AmmoCarton = "nightrun.ammo_carton", SynapsAuto = "nightrun.synaprest_auto";


        public const string ThemeLobby = "nightrun.theme.upper_lobby";
        public const string ThemeMedOut = "nightrun.theme.upper_med_out", ThemeMed = "nightrun.theme.upper_med";
        public const string ThemeSecOut = "nightrun.theme.upper_sec_out", ThemeSec = "nightrun.theme.upper_sec";
        public const string ThemeEngOut = "nightrun.theme.upper_eng_out", ThemeEng = "nightrun.theme.upper_eng";
        public const string ThemeSerOut = "nightrun.theme.upper_ser_out", ThemeSer = "nightrun.theme.upper_ser";


        public const string RuleCold = RoomRuleIds.Cold, RuleShelfTip = RoomRuleIds.ShelfTip;


        public const char CardDoorChar = 'd';

        private static bool _registered;
        private static readonly object _lock = new object();


        public static void Register()
        {
            lock (_lock)
            {
                if (_registered) return;
                _registered = true;
            }

            var prices = new Dictionary<string, int>
            {
                { "beis_icecream", 40 }, { "glock_receiver", 200 }, { "machine_bay", 300 }, { "machine_bay_ext", 1200 },
                { "mag_10mm_smg_high", 70 }, { "module_extractor_advanced", 350 }, { "phagimycin_pill", 25 }, { "printer", 350 }, { "processed_cheese", 20 },
                { "self_refilling_neuroactive_perfume", 1000 }, { "storage_bay", 300 }, { "storage_bay_chem", 400 }, { "storage_bay_gun", 400 },
                { "storage_bay_large", 850 }, { "stun_gun", 250 }, { "system_module_eco", 100 }, { "tazer", 100 },
                { "caviar", 100 }, { "sturgeon_roe", 60 }, { "energy_credit_breeder", 150 }, { "energy_credit_ext", 60 }, { "ammo_press", 400 },
                { "scope_variable", 150 }, { "sight_ar_reflex", 120 },
            };
            lock (SiteLoot.Prices)
                foreach (KeyValuePair<string, int> e in prices)
                    if (!SiteLoot.Prices.ContainsKey(e.Key)) SiteLoot.Prices[e.Key] = e.Value;

            string[] kinds = { KMedCabinet, KMedFridge, KMedVault, KSecAmmo, KSecGear, KSecVault, KEngParts, KEngModules, KEngVault, KSerDaily, KSerFood, KSerVault, UpperSecurity.BoxKind };
            foreach (string k in kinds) RoomThemes.RegisterKind(new BoxKindDef { Id = k, NameKey = k.Replace("nightrun.box.", "nightrun.boxkind."), Standing = k == UpperSecurity.BoxKind });



            RegisterZone(MercZones.Med, 2, ThemeMedOut, ThemeMed, UpperStorageLoot.MedOut(), UpperStorageLoot.MedCore(), UpperStorageLoot.MedVault(), UpperStorageLoot.MedKinds(), KMedVault, 6, new[] { RuleCold });
            RegisterZone(MercZones.Sec, 1, ThemeSecOut, ThemeSec, UpperStorageLoot.SecOut(), UpperStorageLoot.SecCore(), UpperStorageLoot.SecVault(), UpperStorageLoot.SecKinds(), KSecVault, 6, new string[0]);
            RegisterZone(MercZones.Eng, 3, ThemeEngOut, ThemeEng, UpperStorageLoot.EngOut(), UpperStorageLoot.EngCore(), UpperStorageLoot.EngVault(), UpperStorageLoot.EngKinds(), KEngVault, 5, new string[0]);
            RegisterZone(MercZones.Ser, 4, ThemeSerOut, ThemeSer, UpperStorageLoot.SerOut(), UpperStorageLoot.SerCore(), UpperStorageLoot.SerVault(), UpperStorageLoot.SerKinds(), KSerVault, 4, new[] { RuleShelfTip });


            var lobbyTable = new SiteLootTable(Sites.UpperId, Objs(UpperStorageLoot.SerOut(), LootTier.Common), Objs(UpperStorageLoot.SerOut(), LootTier.Good), new object[0], new object[0]);
            var lobby = new RoomTheme
            {
                Id = ThemeLobby, NameKey = "nightrun.theme.upper_lobby", Look = "upper_lobby", Table = lobbyTable, Row = LobbyRow(),
                ItemKind = UpperStorageLoot.SerKinds(), MercZone = MercZones.Lobby
            };
            RoomThemes.Register(lobby);
        }

        internal static RulesConfig.SiteLootRow LobbyRow()
        {
            return new RulesConfig.SiteLootRow { TierBasis = new[] { 0, 2000, 0, 0 }, Junk = 0, CoreHot = 0, BossHot = 0, NormalTierPct = 100, PerBox = new[] { 3, 3, 3 }, BossBoxLess = 0 };
        }


        private static SiteLootDef LobbyLoot()
        {
            RulesConfig.SiteLootRow r = LobbyRow();
            return new SiteLootDef
            {
                TierBasis = r.TierBasis, PerBox = r.PerBox, Junk = r.Junk, CoreHot = r.CoreHot, BossHot = r.BossHot, TargetRoom = LootTargetRoom.None, NormalTierPct = r.NormalTierPct, BossBoxLess = r.BossBoxLess,
                Themed = true, Classes = new Dictionary<string, HashSet<string>>(), Prices = new Dictionary<string, int>(),
                BackpackPct = 0, Purity = false, RatMeat = false
            };
        }

        private static object[] Objs(SiteLootTable t, LootTier tier)
        {
            var list = new List<object>();
            foreach (KeyValuePair<string, int> e in t.Tier(tier)) { list.Add(e.Key); list.Add(e.Value); }
            return list.ToArray();
        }


        private static void RegisterZone(int zone, int dept, string outTheme, string coreTheme, SiteLootTable outT, SiteLootTable coreT, SiteLootTable vaultT, Dictionary<string, string> kinds, string vaultKind, int vaultCount, string[] rules)
        {
            RoomThemes.Register(new RoomTheme
            {
                Id = outTheme, NameKey = outTheme, Look = outTheme.Replace("nightrun.theme.", ""), Table = outT, ItemKind = kinds, MercZone = zone, Outside = true,
                Row = new RulesConfig.SiteLootRow { TierBasis = new[] { 0, 2000, 0, 0 }, Junk = 0, CoreHot = 0, BossHot = 0, NormalTierPct = 100, PerBox = new[] { 3, 3, 3 }, BossBoxLess = 0 }
            });
            RoomThemes.Register(new RoomTheme
            {
                Id = coreTheme, NameKey = coreTheme, Look = coreTheme.Replace("nightrun.theme.", ""), Table = coreT, ItemKind = kinds, Rules = rules, MercZone = zone, CardDept = dept,
                Row = new RulesConfig.SiteLootRow { TierBasis = new[] { 0, 5900, 1000, 100 }, Junk = 0, CoreHot = 1, BossHot = 1, NormalTierPct = 100, PerBox = new[] { 4, 4, 4 }, BossBoxLess = 0, RoomHot = 1 },
                VaultKind = vaultKind, VaultTable = vaultT,
                VaultRow = new RulesConfig.SiteLootRow { TierBasis = new[] { 0, 0, 9700, 300 }, Junk = 0, CoreHot = 0, BossHot = 0, NormalTierPct = 100, PerBox = new[] { vaultCount, vaultCount, vaultCount }, BossBoxLess = 0 }
            });
        }





        internal static readonly RoomLayout Lobby =

            new RoomLayout(0,
                "################",
                "#...h.....h....#",
                "#.C.....m......#",
                "P..............E",
                "#....h......m..#",
                "#..............#",
                "################")
                .WithBoxKinds(KSerDaily);

        internal static readonly RoomLayout MedOutA =

            new RoomLayout(0, new[] { new[] { 14, 2, 8, 2 }, new[] { 11, 5, 5, 5 } },
                "################",
                "#.....h........#",
                "#..C..........p#",
                "P..............E",
                "#..h......C....#",
                "#..........p...#",
                "################")
                .WithBoxKinds(KMedCabinet, KMedFridge);

        internal static readonly RoomLayout MedOutB =

            new RoomLayout(0, new[] { new[] { 13, 1, 6, 1 }, new[] { 9, 5, 4, 5 } },
                "################",
                "#.C..........p.#",
                "#..............#",
                "P......hh......E",
                "#...........C..#",
                "#........p.....#",
                "################")
                .WithBoxKinds(KMedCabinet, KMedFridge);

        internal static readonly RoomLayout MedThemeA =

            new RoomLayout(0, new[] { new[] { 5, 1, 12, 1 }, new[] { 12, 4, 4, 4 }, new[] { 9, 7, 3, 7 } },
                "##################",
                "#....p.......#CCC#",
                "#.#####.####.d...#",
                "#............#####",
                "P...........p....E",
                "#................#",
                "#..####.#####....#",
                "#........p.......#",
                "##################")
                .WithBoxKinds(KMedCabinet, KMedVault, KMedFridge);

        internal static readonly RoomLayout MedThemeB =

            new RoomLayout(0, new[] { new[] { 10, 3, 4, 3 }, new[] { 11, 1, 5, 1 }, new[] { 13, 7, 6, 7 } },
                "##################",
                "#..........p.#CCC#",
                "#..#####.###.d...#",
                "#.........p..#####",
                "P................E",
                "#................#",
                "#.####.#####.#...#",
                "#............p...#",
                "##################")
                .WithBoxKinds(KMedCabinet, KMedVault, KMedFridge);

        internal static readonly RoomLayout SecOutA =

            new RoomLayout(0,
                "################",
                "#..C........i..#",
                "#.....h........#",
                "P.......h.i....E",
                "#..C..h........#",
                "#...........I..#",
                "################")
                .WithBoxKinds(KSecAmmo, KSecGear);

        internal static readonly RoomLayout SecOutB =

            new RoomLayout(0,
                "################",
                "#.C.......h....#",
                "#............i.#",
                "P....h.....I...E",
                "#.......C....i.#",
                "#.........h....#",
                "################")
                .WithBoxKinds(KSecAmmo, KSecGear);

        internal static readonly RoomLayout SecThemeA =

            new RoomLayout(0,
                "##################",
                "#..h...h...h.#CCC#",
                "#............d...#",
                "#.........i..#####",
                "P................E",
                "#.......I........#",
                "#...............j#",
                "#..h...h...h.....#",
                "##################")
                .WithBoxKinds(KSecVault, KSecAmmo, KSecGear);

        internal static readonly RoomLayout SecThemeB =

            new RoomLayout(0,
                "##################",
                "#...h...h...h#CCC#",
                "#............d...#",
                "#........i...#####",
                "P................E",
                "#......I........j#",
                "#................#",
                "#...h...h...h....#",
                "##################")
                .WithBoxKinds(KSecVault, KSecAmmo, KSecGear);

        internal static readonly RoomLayout EngOutA =

            new RoomLayout(0,
                "################",
                "#..C..#..m.....#",
                "#.....#........#",
                "P............v.E",
                "#..C.....#.....#",
                "#........#.m...#",
                "################")
                .WithBoxKinds(KEngParts, KEngModules);

        internal static readonly RoomLayout EngOutB =

            new RoomLayout(0,
                "################",
                "#.C.....m.#....#",
                "#.........#..v.#",
                "P..............E",
                "#....#..C...m..#",
                "#....#.........#",
                "################")
                .WithBoxKinds(KEngParts, KEngModules);

        internal static readonly RoomLayout EngThemeA =

            new RoomLayout(0,
                "##################",
                "#............#CCC#",
                "#..##......#.d...#",
                "#....m.###.m.#####",
                "P................E",
                "#.......#........#",
                "#...###m#.##.....#",
                "#............v...#",
                "##################")
                .WithBoxKinds(KEngParts, KEngVault, KEngModules);

        internal static readonly RoomLayout EngThemeB =

            new RoomLayout(0,
                "##################",
                "#............#CCC#",
                "#.##....###..d...#",
                "#...........m#####",
                "P....m.#.........E",
                "#......#.........#",
                "#..###...###.....#",
                "#.......m.....v..#",
                "##################")
                .WithBoxKinds(KEngParts, KEngVault, KEngModules);

        internal static readonly RoomLayout SerOutA =

            new RoomLayout(0,
                "################",
                "#.C..#..h......#",
                "#....#....#.p..#",
                "P....#....#....E",
                "#....#.a..#...C#",
                "#.........#....#",
                "################")
                .WithBoxKinds(KSerDaily, KSerFood);

        internal static readonly RoomLayout SerOutB =

            new RoomLayout(0,
                "################",
                "#...h......#.C.#",
                "#.....#.a..#...#",
                "P.....#....#...E",
                "#.C...#....#...#",
                "#.....#......p.#",
                "################")
                .WithBoxKinds(KSerFood, KSerDaily);

        internal static readonly RoomLayout SerThemeA =

            new RoomLayout(0,
                "##################",
                "#.h.F.......F#CCC#",
                "#...F...F.p..d...#",
                "#...F...F...F#####",
                "P...F...F...F....E",
                "#...F...F...F..a.#",
                "#...F.a.F...F....#",
                "#.......F......p.#",
                "##################")
                .WithBoxKinds(KSerDaily, KSerVault, KSerFood);

        internal static readonly RoomLayout SerThemeB =

            new RoomLayout(0,
                "##################",
                "#.h.....F....#CCC#",
                "#...F...F....d...#",
                "#...F...F...F#####",
                "P...F...F........E",
                "#...F.p.F.a.F....#",
                "#...F...F...F..p.#",
                "#...F.......F.a..#",
                "##################")
                .WithBoxKinds(KSerDaily, KSerVault, KSerFood);




        private static LayoutGroup G(string key, string name, string slug, int danger, params RoomLayout[] layouts)
        {
            return new LayoutGroup { Key = key, Name = name, Slug = slug, Kind = RoomKind.Clear, Danger = danger, Layouts = layouts };
        }



        private static StationDef St(int col, float row, int danger, string group, string theme)
        {
            return new StationDef { Col = col, Row = row, Theme = theme, Options = new[] { new StationOption(RoomKind.Clear, danger, group) } };
        }

        private static LinkDef L(int a, int b) { return new LinkDef(a, b); }
        private static LinkDef LP(int a, int b, LinkPath path) { return new LinkDef(a, b, EdgeKind.Normal, path); }






        private static RouteMapDef[] Net()
        {
            int en = RouteNet.EntryRef(0), xa = RouteNet.ExitRef(0), xb = RouteNet.ExitRef(1), xc = RouteNet.ExitRef(2);
            return new[]
            {
                new RouteMapDef
                {
                    Id = "u1", Name = "上层区", Net = true,
                    Stations = new[]
                    {
                        St(1, 4, 1, "lobby", ThemeLobby),
                        St(2, 3, 2, "med_out", ThemeMedOut),
                        St(3, 2, 2, "med_out", ThemeMedOut),
                        St(3, 0, 3, "med_core", ThemeMed),
                        St(4, 1, 2, "sec_out", ThemeSecOut),
                        St(5, 3, 2, "sec_out", ThemeSecOut),
                        St(5, 4, 3, "sec_core", ThemeSec),
                        St(2, 5, 2, "ser_out", ThemeSerOut),
                        St(3, 6, 2, "ser_out", ThemeSerOut),
                        St(3, 7, 3, "ser_core", ThemeSer),
                        St(4, 6, 2, "eng_out", ThemeEngOut),
                        St(5, 6, 2, "eng_out", ThemeEngOut),
                        St(5, 8, 3, "eng_core", ThemeEng),
                    },
                    Links = new[]
                    {
                        L(en, 0),
                        LP(1, 0, LinkPath.HV), LP(7, 0, LinkPath.HV), L(1, 7), LP(1, 2, LinkPath.VH), L(1, 5),
                        L(2, 3), LP(2, 4, LinkPath.HV), LP(3, 4, LinkPath.HV), LP(4, 5, LinkPath.HV), L(5, 6),
                        L(xa, 3), L(xb, 6), L(6, 11),
                        LP(7, 8, LinkPath.VH), LP(7, 10, LinkPath.HV), L(8, 9), L(8, 10), L(10, 11),
                        LP(9, 12, LinkPath.VH), LP(11, 12, LinkPath.VH), L(xc, 12),
                    },
                    Entries = new[] { new NetPoint(0, 4) },
                    Exits = new[] { new ExitDef(1, 0, null), new ExitDef(6, 4, null), new ExitDef(6, 8, null) },
                },
            };
        }


        public static SiteDef Site()
        {
            Register();
            return new SiteDef
            {
                Id = Sites.UpperId,
                Source = "nightrun", SourceName = "", Was = "",
                Maps = Net(),
                Groups = new[]
                {
                    G("lobby", "前厅", "upper-lobby", 1, Lobby),
                    G("med_out", "医疗区外面", "upper-med-out", 2, MedOutA, MedOutB),
                    G("med_core", "医疗区主题房", "upper-med-core", 3, MedThemeA, MedThemeB),
                    G("sec_out", "治安区外面", "upper-sec-out", 2, SecOutA, SecOutB),
                    G("sec_core", "治安区主题房", "upper-sec-core", 3, SecThemeA, SecThemeB),
                    G("eng_out", "工程区外面", "upper-eng-out", 2, EngOutA, EngOutB),
                    G("eng_core", "工程区主题房", "upper-eng-core", 3, EngThemeA, EngThemeB),
                    G("ser_out", "服务区外面", "upper-ser-out", 2, SerOutA, SerOutB),
                    G("ser_core", "服务区主题房", "upper-ser-core", 3, SerThemeA, SerThemeB),
                },
                NameKey = "nightrun.site.upper_storage_name",
                Tier = 2,
                People = SitePeople.Mercs,
                Locals = "",
                Grudge = SiteGrudge.None,
                Grunts = new SiteGrunts { Come = true, Guns = true, HpGun = Cfg(c => c.GruntHpUpperGun), HpMelee = Cfg(c => c.GruntHpUpperMelee) },

                Ref = new SiteRefDays { From = Cfg(c => c.RefDayScavFrom), To = Cfg(c => c.RefDayScavTo), TargetPct = Cfg(c => c.TargetScavPct) },
                NormalFewer = 0,
                AlarmChance = 0,

                ChallengeExtraPct = Cfg(c => c.ChallengeExtraPctScav),
                Loot = LobbyLoot(),
                Boss = new SiteBoss
                {
                    Head = "", HpExpert = Cfg(c => c.CaptainHp - c.CaptainHpNormal), HpMaster = Cfg(c => c.CaptainHp - c.CaptainHpNormal), Extras = new BossDrop[0], GunMods = new string[0],
                    Prize = "",
                    PrizeKey = "nightrun.prize_upper", ClearedKey = "nightrun.boss_cleared_upper", WhyKey = "",
                },
                Ambush = SiteAmbush.None(),
                ArmedSwap = Tonight.Melee,
                Challenges = new string[0],
                Tonights = new TonightKind[0],
                TonightDescs = new Dictionary<TonightKind, string>(),
                BoxTakenKey = "nightrun.log.box_taken_tonight",
                Board = new SiteBoard
                {

                    Deck = SiteDeck.Upper, Sweep = true, Owner = "", Rooms = 13, Picture = "nr_card_upper", FocusXPct = 50, FocusYPct = 50,
                    WhoKey = "nightrun.board.upper_who", DangersKey = "nightrun.board.upper_dangers", LootKey = "nightrun.board.upper_loot", StoryKey = "nightrun.board.upper_story",
                    Unlock = SiteUnlock.Contacts, UnlockId = UnlockUpgradeId, UnlockKey = "nightrun.run.ins_unlock_hint",
                    DayOne = false,
                },
                Look = SiteLook.Upper,

                Ambience = "nightrun:amb_upper",
                GroundJunk = 0,
                JobOffers = 0,
                ExtraFromHoles = false,
                CalmPeople = false,
                ErraticPct = 0,
                RepWaiver = false,
                Bring = SiteBring.None(),
                HouseRule = SiteHouseRule.None(),
                TripItems = new[] { KeyCards.PassId },
                Budget = SiteBudget.Off(),
            };
        }
    }
}
