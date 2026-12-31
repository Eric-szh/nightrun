using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;








    internal sealed class OwnUpperSite : SiteRows
    {
        private const string
            MedCabinet = "nightrun.box.med_cabinet",
            MedFridge = "nightrun.box.med_fridge",
            MedVault = "nightrun.box.med_vault",
            SecAmmo = "nightrun.box.sec_ammo",
            SecGear = "nightrun.box.sec_gear",
            SecVault = "nightrun.box.sec_vault",
            EngParts = "nightrun.box.eng_parts",
            EngModules = "nightrun.box.eng_modules",
            EngVault = "nightrun.box.eng_vault",
            SerDaily = "nightrun.box.ser_daily",
            SerFood = "nightrun.box.ser_food",
            SerVault = "nightrun.box.ser_vault",
            Security = "nightrun.box.security";

        internal static void Register(Action<string, Row> site)
        {
            site("nightrun.upper_storage", Site(
                "name", "nightrun.site.upper_storage_name", "who", "nightrun.board.upper_who", "dangers", "nightrun.board.upper_dangers", "loot_text", "nightrun.board.upper_loot", "story", "nightrun.board.upper_story",

                "picture", "nr_card_upper", "deck", "upper", "sweep", true,

                "unlock", new Row { { "upgrade", "nightrun.upper_storage" }, { "text", "nightrun.run.ins_unlock_hint" } },

                "tier", 2, "look", "upper", "ambience", "nightrun:amb_upper", "jobs", 0, "entry_door", new[] { "nr_door_gate_side", "nr_door_gate" },

                "save_name", "upper", "ref_days", Config("RefDayScavFrom", "RefDayScavTo", "TargetScavPct"), "challenge_extra_pct", "config:ChallengeExtraPctScav",
                "people", "mercs", "armed_swap", MeleePeople, "grunts", new Row { { "hp_gun", "config:GruntHpUpperGun" }, { "hp_melee", "config:GruntHpUpperMelee" }, { "guns", true } },
                "trip_items", new[] { "nightrun.gate_pass" },
                "maps", new[] { Map() },
                "rooms", new Row
                {
                    { "lobby", Group("前厅", "upper-lobby", LobbyRooms) },
                    { "med_out", Group("医疗区外面", "upper-med-out", MedOutRooms) },
                    { "med_core", Group("医疗区主题房", "upper-med-core", MedCoreRooms) },
                    { "sec_out", Group("治安区外面", "upper-sec-out", SecOutRooms) },
                    { "sec_core", Group("治安区主题房", "upper-sec-core", SecCoreRooms) },
                    { "eng_out", Group("工程区外面", "upper-eng-out", EngOutRooms) },
                    { "eng_core", Group("工程区主题房", "upper-eng-core", EngCoreRooms) },
                    { "ser_out", Group("服务区外面", "upper-ser-out", SerOutRooms) },
                    { "ser_core", Group("服务区主题房", "upper-ser-core", SerCoreRooms) },
                },
                "box_kinds", Kinds(),
                "loot", new Row { { "by_theme", true }, { "target_room", "none" } },
                "themes", Themes(),

                "boss", new Row { { "hp_expert", "config:CaptainHpMore" }, { "hp_master", "config:CaptainHpMore" } }));
        }




        private static Row St(int col, int row, int danger, string rooms, string theme) { return With(S(col, row, "clear", danger, rooms), "theme", "nightrun.theme.upper_" + theme); }

        private static Row Way(int col, int row) { return new Row { { "col", col }, { "row", row } }; }






        private static Row Map()
        {
            return new Row
            {
                { "id", "u1" }, { "log_name", "上层区" },
                { "stations", new[]
                    {
                        St(1, 4, 1, "lobby", "lobby"),
                        St(2, 3, 2, "med_out", "med_out"),
                        St(3, 2, 2, "med_out", "med_out"),
                        St(3, 0, 3, "med_core", "med"),
                        St(4, 1, 2, "sec_out", "sec_out"),
                        St(5, 3, 2, "sec_out", "sec_out"),
                        St(5, 4, 3, "sec_core", "sec"),
                        St(2, 5, 2, "ser_out", "ser_out"),
                        St(3, 6, 2, "ser_out", "ser_out"),
                        St(3, 7, 3, "ser_core", "ser"),
                        St(4, 6, 2, "eng_out", "eng_out"),
                        St(5, 6, 2, "eng_out", "eng_out"),
                        St(5, 8, 3, "eng_core", "eng"),
                    }
                },
                { "links", new[]
                    {
                        L("E0", 0),
                        L(1, 0, path: "hv"), L(7, 0, path: "hv"), L(1, 7), L(1, 2, path: "vh"), L(1, 5),
                        L(2, 3), L(2, 4, path: "hv"), L(3, 4, path: "hv"), L(4, 5, path: "hv"), L(5, 6),
                        L("X0", 3), L("X1", 6), L(6, 11),
                        L(7, 8, path: "vh"), L(7, 10, path: "hv"), L(8, 9), L(8, 10), L(10, 11),
                        L(9, 12, path: "vh"), L(11, 12, path: "vh"), L("X2", 12),
                    }
                },
                { "entries", new[] { P(0, 4) } },
                { "exits", new[] { Way(1, 0), Way(6, 4), Way(6, 8) } },
            };
        }



        private static Row[] Kinds()
        {
            return Array.ConvertAll(new[] { MedCabinet, MedFridge, MedVault, SecAmmo, SecGear, SecVault, EngParts, EngModules, EngVault, SerDaily, SerFood, SerVault, Security }, k => new Row
            {

                { "id", k }, { "name", k.Replace(".box.", ".boxkind.") }, { "picture", k.Replace("nightrun.box.", "nr_upbox_") }, { "standing", k == Security },
            });
        }

        private static Row[] Themes()
        {
            var all = new List<Row>
            {

                new Row
                {
                    { "id", "nightrun.theme.upper_lobby" }, { "name", "nightrun.theme.upper_lobby" }, { "look", "upper_lobby" }, { "table", "nightrun.upper_storage" }, { "carry", "lobby" }, { "item_box", SerBoxes },
                    { "loot", Sure(Stock(3, new[] { 8000, 2000, 0, 0 }, SerCommon, SerGood, null, null), 0) },
                },
            };
            Zone(all, "med", MedBoxes, 6, "cold", MedCommon, MedGood, MedHot, MedJackpot, MedGood, MedHot);
            Zone(all, "sec", SecBoxes, 6, null, SecCommon, SecGood, SecHot, SecJackpot, SecGood, SecHot);
            Zone(all, "eng", EngBoxes, 5, null, EngCommon, EngGood, EngHot, EngJackpot, EngGood, EngHot);
            Zone(all, "ser", SerBoxes, 4, "shelf_tip", SerCommon, SerGood, SerHot, SerJackpot, SerCoreGood, SerCoreHot);
            return all.ToArray();
        }





        private static void Zone(List<Row> all, string zone, Row boxes, int inVault, string rule, Dictionary<string, int> common, Dictionary<string, int> good, Dictionary<string, int> hot, Dictionary<string, int> jackpot,
            Dictionary<string, int> coreGood, Dictionary<string, int> coreHot)
        {
            string id = "nightrun.theme.upper_" + zone;
            all.Add(new Row
            {
                { "id", id + "_out" }, { "name", id + "_out" }, { "look", "upper_" + zone + "_out" }, { "table", "nightrun.upper." + zone + "_out" }, { "carry", zone }, { "item_box", boxes },
                { "loot", Sure(Stock(3, new[] { 8000, 2000, 0, 0 }, common, good, hot, jackpot), 0) },
            });
            var core = new Row
            {
                { "id", id }, { "name", id }, { "look", "upper_" + zone }, { "table", "nightrun.upper." + zone + "_core" }, { "carry", zone }, { "card", zone }, { "item_box", boxes },
                { "loot", Sure(Stock(4, new[] { 3000, 5900, 1000, 100 }, common, coreGood, coreHot, jackpot), 1) },
                { "vault", new Row
                    {
                        { "box", "nightrun.box." + zone + "_vault" }, { "table", "nightrun.upper." + zone + "_vault" },
                        { "loot", Stock(inVault, new[] { 0, 0, 9700, 300 }, null, null, coreHot, jackpot) },
                    }
                },
            };
            if (rule != null) core["rules"] = new[] { rule };
            all.Add(core);
        }


        private static Row Stock(int perBox, int[] odds, params Dictionary<string, int>[] tiers)
        {
            string[] names = { "common", "good", "hot", "jackpot" };
            var d = new Row { { "per_box", new[] { perBox, perBox, perBox } }, { "tier_basis", odds } };
            for (int i = 0; i < names.Length; i++) if (tiers[i] != null) d[names[i]] = tiers[i];
            return d;
        }


        private static Row Sure(Row stock, int hot)
        {
            foreach (string k in new[] { "core_hot", "boss_hot", "room_hot" }) stock[k] = hot;
            return With(stock, "normal_tier_pct", 100);
        }


        private static Row Into(Row boxes)
        {
            var d = new Row();
            foreach (KeyValuePair<string, object> b in boxes) foreach (string item in (string[])b.Value) d[item] = b.Key;
            return d;
        }





        private static readonly Dictionary<string, int> MedCommon = Weights("hemostatic_bandage_item", 10, "topical_bandage_item", 10, "common_medical", 10, "common_chemical", 8, "rubbing_alcohol", 8, "phagimycin_pill", 8, "caffeine_pill", 6, "smelling_salt", 6);
        private static readonly Dictionary<string, int> MedGood = Weights("pink_injector", 12, "pink_alt_injector", 12, "salve", 12, "restricted_chemical", 10, "blood_bag", 8, "pure_white_injector", 8, "large_purple_injector", 4);
        private static readonly Dictionary<string, int> MedHot = Weights("blue_blood_bag", 7, "surgery_tool", 7, "large_purple_injector", 7, "chem_scanner", 4, "crypto_module_med", 4, "black_injector", 6);
        private static readonly Dictionary<string, int> MedJackpot = Weights("nightrun.synaprest_auto", 5);
        private static readonly Row MedBoxes = Into(new Row
        {
            { MedCabinet, new[] { "hemostatic_bandage_item", "topical_bandage_item", "common_medical", "common_chemical", "rubbing_alcohol", "phagimycin_pill", "caffeine_pill", "smelling_salt" } },
            { MedFridge, new[] { "blood_bag", "pink_injector", "pink_alt_injector", "pure_white_injector", "salve", "large_purple_injector", "restricted_chemical" } },
        });


        private static readonly Dictionary<string, int> SecCommon = Weights("small_pistol_ammo", 10, "heavy_pistol_ammo", 10, "nightrun.ammo_762", 8, "nightrun.ammo_45", 8, "shotgun_ammo", 8, "heavy_pistol_ammo_nl", 4, "small_pistol_ammo_nl", 3, "shotgun_ammo_nl", 3);
        private static readonly Dictionary<string, int> SecGood = Weights("flashbang_grenade", 8, "smoke_grenade", 8, "heavy_pistol_ammo_p", 8, "shotgun_ammo_p", 6, "nightrun.mag_762", 6, "combat_knife", 6, "tazer", 6, "stun_baton", 5, "mag_10mm_smg_high", 4, "mag_10mm_ext", 4, "nightrun.plate_light", 4);
        private static readonly Dictionary<string, int> SecHot = Weights("glock_receiver", 4, "nightrun.ammo_carton", 8, "nightrun.gun_meridian_rifle", 3, "nightrun.gun_meridian_sniper", 3, "nightrun.gun_meridian_mg", 3, "stun_gun", 3, "nightrun.plate_standard", 5, "nightrun.plate_carrier", 4, "nightrun.plate_heavy", 3, "nightrun.plate_special", 1, "silencer2", 4, "laser2", 4, "scope_variable", 4, "sight_ar_reflex", 4);
        private static readonly Dictionary<string, int> SecJackpot = Weights("crypto_module_cmd", 5, "nightrun.plate_special", 5);
        private static readonly Row SecBoxes = Into(new Row
        {
            { SecAmmo, new[] { "small_pistol_ammo", "small_pistol_ammo_p", "small_pistol_ammo_nl", "heavy_pistol_ammo", "heavy_pistol_ammo_p", "heavy_pistol_ammo_nl", "shotgun_ammo", "shotgun_ammo_p", "shotgun_ammo_nl", "nightrun.ammo_45", "nightrun.ammo_762" } },
            { SecGear, new[] { "flashbang_grenade", "smoke_grenade", "nightrun.mag_762", "mag_10mm_smg_high", "mag_10mm_ext", "combat_knife", "tazer", "stun_baton", "nightrun.plate_light" } },
        });


        private static readonly Dictionary<string, int> EngCommon = Weights("common_electronic", 12, "wire", 8, "nuts_metal", 8, "gun_part", 8, "printer_plastic", 8, "energy_credit_ext", 6, "screwdriver", 4, "wire_cutter", 4);
        private static readonly Dictionary<string, int> EngGood = Weights("system_module_performance", 5, "system_module_efficiancy", 5, "system_module_quality", 5, "system_module_overclock", 4, "system_module_fineness", 4, "system_module_eco", 4, "system_module_streamlining", 4, "welder", 4, "metal_ingot", 4, "module_extractor", 3, "casing_box_10", 4, "casing_box_12", 3, "nightrun.casing_box_762", 3, "nightrun.projectile_762", 3);
        private static readonly Dictionary<string, int> EngHot = Weights("current_converter", 5, "module_bay_expansion_kit", 5, "printer", 2, "ammo_press", 5, "energy_credit_breeder", 5, "advanced_flux_agent", 5, "turbo_booster_adv", 5, "rare_electronic", 4, "module_extractor_advanced", 4, "system_capped_neural_core", 1, OwnTurret.LaserId, 1, OwnTurret.WheelId, 1);
        private static readonly Dictionary<string, int> EngJackpot = Weights("storage_bay", 4, "machine_bay", 4, "storage_bay_chem", 2, "storage_bay_gun", 2, "storage_bay_large", 1, "machine_bay_ext", 1);
        private static readonly Row EngBoxes = Into(new Row
        {
            { EngParts, new[] { "common_electronic", "wire", "nuts_metal", "gun_part", "printer_plastic", "energy_credit_ext", "screwdriver", "wire_cutter" } },
            { EngModules, new[] { "system_module_performance", "system_module_efficiancy", "system_module_quality", "system_module_overclock", "system_module_fineness", "system_module_eco", "system_module_streamlining", "welder", "metal_ingot", "module_extractor", "casing_box_10", "casing_box_12", "nightrun.casing_box_762", "nightrun.projectile_762" } },
        });


        private static readonly Dictionary<string, int> SerCommon = Weights("toilet_paper", 8, "paper_towel", 8, "shampoo", 8, "water_filter", 8, "nightrun.water_bottle", 8, "beis_icecream", 6, "processed_cheese", 6, "coffee_bean", 5, "energy_drink", 4, "toothpaste", 4);
        private static readonly Dictionary<string, int> SerGood = Weights("box_tampon", 8, "nudka", 8, "packet_red_cigarette", 8, "neuroactive_perfume", 6, "uv_filter", 6, "sturgeon_roe", 6, "scratcher_stack", 5, "aquascan", 3);
        private static readonly Dictionary<string, int> SerHot = Weights("pheromone_perfume", 7, "caviar", 7, "bottled_water_premium", 7, "portable_water_purifier", 6, "water_filter_adv", 5, "skincare_cream", 3);

        private static readonly Dictionary<string, int> SerCoreGood = new Dictionary<string, int>(SerGood) { { "nightrun.loot_wine_aged", 8 } };
        private static readonly Dictionary<string, int> SerCoreHot = new Dictionary<string, int>(SerHot) { { "nightrun.loot_wine_cellar", 8 } };
        private static readonly Dictionary<string, int> SerJackpot = Weights("self_refilling_neuroactive_perfume", 5);
        private static readonly Row SerBoxes = Into(new Row
        {
            { SerDaily, new[] { "toilet_paper", "paper_towel", "shampoo", "water_filter", "toothpaste", "box_tampon", "packet_red_cigarette", "uv_filter", "aquascan" } },
            { SerFood, new[] { "nightrun.water_bottle", "beis_icecream", "processed_cheese", "coffee_bean", "energy_drink", "nudka", "neuroactive_perfume", "sturgeon_roe", "scratcher_stack", "nightrun.loot_wine_aged" } },
        });





        private static readonly Row[] LobbyRooms =
        {

            Room(0,
                "################",
                "#...h.....h....#",
                "#.C.....m......#",
                "P..............E",
                "#....h......m..#",
                "#..............#",
                "################").Boxes(SerDaily),
        };

        private static readonly Row[] MedOutRooms =
        {

            Room(0,
                "################",
                "#.....h........#",
                "#..C..........p#",
                "P..............E",
                "#..h......C....#",
                "#..........p...#",
                "################").Patrols(Walk(14, 2, 8, 2), Walk(11, 5, 5, 5)).Boxes(MedCabinet, MedFridge),

            Room(0,
                "################",
                "#.C..........p.#",
                "#..............#",
                "P......hh......E",
                "#...........C..#",
                "#........p.....#",
                "################").Patrols(Walk(13, 1, 6, 1), Walk(9, 5, 4, 5)).Boxes(MedCabinet, MedFridge),
        };

        private static readonly Row[] MedCoreRooms =
        {

            Room(0,
                "##################",
                "#....p.......#CCC#",
                "#.#####.####.d...#",
                "#............#####",
                "P...........p....E",
                "#................#",
                "#..####.#####....#",
                "#........p.......#",
                "##################").Patrols(Walk(5, 1, 12, 1), Walk(12, 4, 4, 4), Walk(9, 7, 3, 7)).Boxes(MedCabinet, MedVault, MedFridge),

            Room(0,
                "##################",
                "#..........p.#CCC#",
                "#..#####.###.d...#",
                "#.........p..#####",
                "P................E",
                "#................#",
                "#.####.#####.#...#",
                "#............p...#",
                "##################").Patrols(Walk(10, 3, 4, 3), Walk(11, 1, 5, 1), Walk(13, 7, 6, 7)).Boxes(MedCabinet, MedVault, MedFridge),
        };

        private static readonly Row[] SecOutRooms =
        {

            Room(0,
                "################",
                "#..C........i..#",
                "#.....h........#",
                "P.......h.i....E",
                "#..C..h........#",
                "#...........I..#",
                "################").Boxes(SecAmmo, SecGear),

            Room(0,
                "################",
                "#.C.......h....#",
                "#............i.#",
                "P....h.....I...E",
                "#.......C....i.#",
                "#.........h....#",
                "################").Boxes(SecAmmo, SecGear),
        };

        private static readonly Row[] SecCoreRooms =
        {

            Room(0,
                "##################",
                "#..h...h...h.#CCC#",
                "#............d...#",
                "#.........i..#####",
                "P................E",
                "#.......I........#",
                "#...............j#",
                "#..h...h...h.....#",
                "##################").Boxes(SecVault, SecAmmo, SecGear),

            Room(0,
                "##################",
                "#...h...h...h#CCC#",
                "#............d...#",
                "#........i...#####",
                "P................E",
                "#......I........j#",
                "#................#",
                "#...h...h...h....#",
                "##################").Boxes(SecVault, SecAmmo, SecGear),
        };

        private static readonly Row[] EngOutRooms =
        {

            Room(0,
                "################",
                "#..C..#..m.....#",
                "#.....#........#",
                "P............v.E",
                "#..C.....#.....#",
                "#........#.m...#",
                "################").Boxes(EngParts, EngModules),

            Room(0,
                "################",
                "#.C.....m.#....#",
                "#.........#..v.#",
                "P..............E",
                "#....#..C...m..#",
                "#....#.........#",
                "################").Boxes(EngParts, EngModules),
        };

        private static readonly Row[] EngCoreRooms =
        {

            Room(0,
                "##################",
                "#............#CCC#",
                "#..##......#.d...#",
                "#....m.###.m.#####",
                "P................E",
                "#.......#........#",
                "#...###m#.##.....#",
                "#............v...#",
                "##################").Boxes(EngParts, EngVault, EngModules),

            Room(0,
                "##################",
                "#............#CCC#",
                "#.##....###..d...#",
                "#...........m#####",
                "P....m.#.........E",
                "#......#.........#",
                "#..###...###.....#",
                "#.......m.....v..#",
                "##################").Boxes(EngParts, EngVault, EngModules),
        };

        private static readonly Row[] SerOutRooms =
        {

            Room(0,
                "################",
                "#.C..#..h......#",
                "#....#....#.p..#",
                "P....#....#....E",
                "#....#.a..#...C#",
                "#.........#....#",
                "################").Boxes(SerDaily, SerFood),

            Room(0,
                "################",
                "#...h......#.C.#",
                "#.....#.a..#...#",
                "P.....#....#...E",
                "#.C...#....#...#",
                "#.....#......p.#",
                "################").Boxes(SerFood, SerDaily),
        };

        private static readonly Row[] SerCoreRooms =
        {

            Room(0,
                "##################",
                "#.h.F.......F#CCC#",
                "#...F...F.p..d...#",
                "#...F...F...F#####",
                "P...F...F...F....E",
                "#...F...F...F..a.#",
                "#...F.a.F...F....#",
                "#.......F......p.#",
                "##################").Boxes(SerDaily, SerVault, SerFood),

            Room(0,
                "##################",
                "#.h.....F....#CCC#",
                "#...F...F....d...#",
                "#...F...F...F#####",
                "P...F...F........E",
                "#...F.p.F.a.F....#",
                "#...F...F...F..p.#",
                "#...F.......F.a..#",
                "##################").Boxes(SerDaily, SerVault, SerFood),
        };
    }
}
