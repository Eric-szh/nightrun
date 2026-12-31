using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;










    internal sealed class OwnRatSite : SiteRows
    {
        internal static void Register(Action<string, Row> site)
        {
            site("nightrun.rat_storage", Site(
                "name", "nightrun.site.rat_storage_name", "who", "nightrun.board.rat_who", "dangers", "nightrun.board.rat_dangers", "loot_text", "nightrun.board.rat_loot", "story", "nightrun.board.rat_story",
                "picture", "nr_card_rats", "picture_focus", new[] { 45, 75 },
                "tier", 0, "sweep", true, "day_one", true, "ambience", "dumping_ground", "jobs", 0,
                "ambient", "#A8ABC7", "entry_door", "none",
                "lights", new[]
                {
                    new Row { { "picture", "nr_lamp_warm" }, { "size", 135 }, { "color", new[] { 130, 103, 80 } }, { "broken_every", 2 } },
                    new Row { { "picture", "nr_leak_pipe" }, { "every", 9 }, { "size", 0 }, { "steam", true } },
                },
                "save_name", "rat", "ref_days", Config("RefDayRatFrom", "RefDayRatTo", "TargetRatPct"),
                "people", "rats", "extra_from_holes", true, "normal_fewer", "config:NormalFewerRat", "challenge_extra_pct", "config:ChallengeExtraPctRat",
                "armed_swap", MeleePeople,
                "tonight", new[] { "fresh_trash" },
                "tonight_text", new Row { { "crowded", "nightrun.board.tonight_crowded_rat_desc" }, { "sparse", "nightrun.board.tonight_sparse_rat_desc" } },
                "box_taken", "nightrun.log.box_taken_tonight_rat",
                "maps", Maps(),
                "rooms", new Row
                {
                    { "clear1", Group("清场（第一层）", "rat-clear1", ClearEasy) },
                    { "clear2", Group("清场（第二层）", "rat-clear2", ClearMid) },
                    { "fetch", Group("取货（第二层）", "rat-fetch", FetchMid) },
                    { "core", Group("核心·取货", "rat-core", FetchCore) },
                    { "rat_boss", Group("难关·废弃的养鼠间", "rat-boss", BossRooms) },
                },
                "loot", Loot(),
                "boss", new Row
                {
                    { "hp_expert", "config:MeatRatHpExpert" }, { "hp_master", "config:MeatRatHpMaster" }, { "prize", "nightrun.ratkeeper_guard" },
                    { "extras", new[]
                        {
                            new Row { { "item", "config:RatMeatId" }, { "count", Config("BossMeatMin", "BossMeatMax") } }, new Row { { "item", "mouse_trap" }, { "count", "config:BossTraps" } },
                            new Row { { "item", "rat" }, { "count", 1 } },
                        }
                    },

                    { "gun_mods", new[] { "rds_makeshift", "silencer_makeshift", "laser_toy", "mag_22_high", "internal_springs_improved" } },
                },

                "ambush", new Row { { "fight", "rat" }, { "fight_count", Config("AmbushRatsMin", "AmbushRatsMax") }, { "surprise", false }, { "text", "nightrun.run.ambush_rats" }, { "rooms", Corridors } },
                "budget", new Row { { "on", "config:BudgetRoomsRat" }, { "base", "config:BudgetBaseRat" } }));
        }







        private static Row[] Maps()
        {
            return new[]
            {















                new Row
                {
                    { "id", "n1" }, { "log_name", "货架环" },
                    { "stations", new[]
                    {
                        S(1, 1, "clear", 1, "clear1"),
                        S(3, 1, "clear", 1, "clear1"),
                        S(5, 2, "clear", 1, "clear1"),
                        S(3, 3, "fetch", 3, "core", "core"),
                        S(1, 3, "clear", 2, "clear2"),
                        S(5, 4, "fetch", 2, "fetch"),
                        S(2, 5, "clear", 1, "clear1"),
                        S(4, 5, "clear", 1, "clear1"),
                        Rest(1, 5),
                        S(6, 4, "fetch", 2, "fetch", "side"),
                        Boss(0, 3, 4, "rat_boss"),
                    } },
                    { "entries", new[] { P(0, 1), P(6, 2), P(2, 6) } },
                    { "exits", new[] { X(3, 0, "material"), X(4, 6, "household") } },
                    { "links", new[]
                    {
                        L("E0", 0), L(0, 1), L("X0", 1), L(1, 2, "normal", "hv"), L("E1", 2),
                        L(0, 4), L(2, 5), L(4, 3), L(5, 3, "normal", "hv"),
                        L(2, 3, "rubble", "hvh", 8), L(3, 1, "shortcut"),
                        L(4, 8), L(8, 6), L("E2", 6), L(6, 7), L("X1", 7), L(5, 7, "normal", "vh"),
                        L(5, 9), L(4, 10),
                    } },
                    { "alert_order", new[] { 3, 5, 4, 9, 0, 2, 6, 1, 7 } },
                },















                new Row
                {
                    { "id", "n2" }, { "log_name", "长廊" },
                    { "stations", new[]
                    {
                        S(1, 1, "clear", 1, "clear1"),
                        S(5, 1, "clear", 1, "clear1"),
                        S(1, 4, "clear", 1, "clear1"),
                        S(2, 5, "clear", 1, "clear1"),
                        S(5, 3, "clear", 1, "clear1"),
                        S(3, 3, "fetch", 3, "core", "core"),
                        Rest(1, 2),
                        S(4, 4, "fetch", 2, "fetch"),
                        S(1, 0, "fetch", 2, "fetch", "side"),
                        Boss(0, 2, 4, "rat_boss"),
                    } },
                    { "entries", new[] { P(0, 1), P(0, 4), P(6, 3) } },
                    { "exits", new[] { X(5, 0, "household"), X(2, 6, "material") } },
                    { "links", new[]
                    {
                        L("E0", 0), L(0, 8), L(0, 1), L("X0", 1), L("E1", 2), L(2, 3, "normal", "vh"), L("X1", 3),
                        L("E2", 4), L(4, 1), L(0, 6), L(6, 2), L(6, 5, "normal", "hv"),
                        L(4, 5, "rubble"), L(5, 3, "shortcut", "hv"),
                        L(5, 7, "normal", "vh"), L(7, 3, "normal", "vh"), L(6, 9),
                    } },
                    { "alert_order", new[] { 5, 7, 4, 8, 0, 1, 2, 3 } },
                },
            };
        }




        private static readonly Row[] ClearEasy =
        {
            Room(1,
                "........",
                "..h...o.",
                "P....C.r",
                "..h.....",
                ".....r.."),
            Room(1,
                ".......",
                ".h...o.",
                "P.....r",
                "....C..",
                ".h.....",
                "....r.."),

            Room(1,
                "  .......",
                " ..h...o.",
                "P.......r",
                "...C.....",
                "..h...r..",
                "........."),
        };


        private static readonly Row[] ClearMid =
        {
            Room(3,
                "......C..",
                "..h....o.",
                "P...#...r",
                "....#.C..",
                "..h....o.",
                "......r.."),
            Room(3,
                "..........",
                "..h...C..o",
                "P....#...r",
                "..h..C...o",
                ".......r.."),

            Room(2,
                ".....#...",
                "..h..#.o.",
                "P....D..r",
                ".....#.C.",
                "..h..#.o.",
                ".....#r.."),

            Room(3,
                "...........",
                "..h..#..o..",
                "P.......r..",
                "..#.....C..",
                "..h..#..o..",
                "......r...."),

            Room(4,
                "......................",
                "..h.....#.......o.....",
                "........#.............",
                "P.......#.....h....r..",
                ".............C........",
                "...h..........#.......",
                "..............#....r..",
                ".....o........#.......",
                "..C...........h.......",
                "...........o.........."),
        };


        private static readonly Row[] FetchMid =
        {
            Room(1,
                "....    ",
                ".h..    ",
                "P.......",
                "....#.r.",
                ".h....oM",
                "...C..r."),
            Room(1,
                "...........",
                "P..h..#..rM",
                "...h..C.o..",
                ".......r..."),

            Room(1,
                "P....#.....",
                "..h..#..r..",
                ".....#.....",
                "..C.....#.M",
                "........#o.",
                "   ...r...."),
        };


        private static readonly Row[] FetchCore =
        {
            Room(4,
                "..........",
                "..h....o.C",
                "....#....r",
                "P...#...M.",
                "....#....r",
                "..h....o.C",
                ".........."),
            Room(4,
                "  .....  ",
                " ..h.o.C ",
                "....#...r",
                "P...#.M..",
                "....#...r",
                " ..h.o.C ",
                "  .....  "),

            Room(4,
                "..........",
                "..h...####",
                "......#.C.",
                "P.....D.MC",
                "......#...",
                "..h.o.####",
                "....r....."),

            Room(4,
                "   ######   ",
                "   #.C.M#   ",
                "   #....#   ",
                "...##D###...",
                "..h.......o.",
                "P....r......",
                "..h.....#...",
                "....o...#.r."),
        };







        private static readonly Row[] BossRooms =
        {

            Room(12,
                "....r.......",
                ".o.h....hh..",
                "..r........C",
                "P....R......",
                "..r....R...o",
                ".o.hh.......",
                "....r.....C.",
                "..........C."),

            Room(12,
                "  ....r.....",
                " .o.hh..hh..",
                "...r.......C",
                "P...R.......",
                "..h...R..C..",
                "...r........",
                ".o..hh..hh.o",
                "....r.....C."),
        };



        private static readonly Row[] Corridors =
        {

            new Row
            {
                { "slug", "rat-corridor-1" }, { "name", "过道 1" },
                { "map", new[]
                {
                    "............",
                    "...h....C...",
                    "P..........E",
                    ".....h......",
                    "............",
                } },
                { "fight", new[] { At(6, 1), At(8, 3), At(9, 0), At(10, 4) } },
            },

            new Row
            {
                { "slug", "rat-corridor-2" }, { "name", "过道 2" },
                { "map", new[]
                {
                    "  .........  ",
                    " ....#....h. ",
                    "P...........E",
                    " .h....#.... ",
                    "  .........  ",
                } },
                { "fight", new[] { At(8, 1), At(10, 3), At(11, 2), At(9, 4) } },
            },

            new Row
            {
                { "slug", "rat-corridor-3" }, { "name", "过道 3" },
                { "map", new[]
                {
                    "....#.......",
                    "....#...C...",
                    "P..........E",
                    ".......#....",
                    ".h.....#....",
                } },
                { "fight", new[] { At(9, 0), At(10, 3), At(6, 0), At(11, 4) } },
            },
        };





        private static Row Loot()
        {
            return new Row
            {
                { "common", Weights("nuts_metal", 8, "wire", 8, "printer_plastic", 6, "common_ore", 6, "toilet_paper", 12, "paper_towel", 14, "shampoo", 10, "toothpaste", 6, "water_filter", 8, "cup_noodle", 6, "bandage_item", 4, "nightrun.water_bottle", 6) },

                { "good", Weights("gun_part", 7, "common_electronic", 11, "kotton_fabric", 6, "turbo_booster", 6, "metal_ingot", 8, "rare_ore", 6, "pack_condom", 6, "box_tampon", 6, "nightrun.black_paint", 4,
                    "system_module_performance", 4, "system_module_efficiancy", 4, "system_module_quality", 4, "system_module_corrupt", 6,
                    "nightrun.tp_capacitor", 3,
                    "rat", 18) },




                { "hot", Weights("system_module_streamlining", 9, "farm_module_nutrifruit", 9, "module_extractor", 6, "printer_module_metal", 9, "loot_crate_engineering", 6,
                    "current_converter", 8, "furnace_module_blast", 8, "module_bay_expansion_kit", 8, "advanced_flux_agent", 8, "system_module_overclock", 6, "nightrun.tp_charger", 3, "rare_electronic", 4) },

                { "jackpot", Weights("turbo_booster_adv", 1) },


                { "junk", Weights("scrap_metal", 3, "junk", 2) },
                { "per_box", "config:LootPerBoxRat" }, { "tier_basis", "config:LootTierBasisRat" }, { "junk_pct", "config:LootJunkRat" }, { "core_hot", "config:CoreHotRat" }, { "boss_hot", "config:BossHotRat" },
                { "normal_tier_pct", "config:LootNormalTierPctRat" }, { "boss_box_less", "config:BossBoxLessRat" }, { "rat_meat", true },
                { "classes", new Row
                    {
                        { "material", Goods("nightrun.term.goods_material", "nuts_metal", "wire", "printer_plastic", "gun_part", "common_electronic", "kotton_fabric", "advanced_flux_agent", "rare_electronic",
                            "common_ore", "metal_ingot", "rare_ore") },
                        { "household", Goods("nightrun.term.goods_household", "toilet_paper", "paper_towel", "shampoo", "water_filter", "toothpaste", "pack_condom", "box_tampon") },
                    }
                },
            };
        }
    }
}
