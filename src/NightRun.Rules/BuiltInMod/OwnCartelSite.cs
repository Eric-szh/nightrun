using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;












    internal sealed class OwnCartelSite : SiteRows
    {
        internal static void Register(Action<string, Row> site)
        {
            site("nightrun.cartel_stash", Site(
                "name", "nightrun.site.cartel_stash_name", "who", "nightrun.cartel.board_cartel_who", "dangers", "nightrun.cartel.board_cartel_dangers", "loot_text", "nightrun.cartel.board_cartel_loot", "story", "nightrun.cartel.board_cartel_story",
                "picture", "nr_card_cartel",

                "tier", 1, "owner", "black_market", "cartel_free", true, "look", "cartel", "ambience", "dr_jackson", "jobs", 0, "ground_junk", 3,
                "ambient", "#C2D1D6", "entry_door", new[] { "nr_door_side_cartel", "nr_door_cartel" },
                "lights", new[]
                {
                    new Row { { "picture", "nr_lamp_green" }, { "size", 135 }, { "color", new[] { 104, 122, 106 } } },
                    new Row { { "picture", "nr_leak_pipe" }, { "every", 9 }, { "size", 0 }, { "steam", true } },
                },

                "save_name", "cartel", "ref_days", Config("RefDayScavFrom", "RefDayScavTo", "TargetScavPct"),

                "people", "cartel", "grudge", "cartel", "grunts", new Row { { "hp_gun", "config:GruntHpDenGun" }, { "hp_melee", "config:GruntHpDenMelee" }, { "guns", true } },
                "normal_fewer", "config:NormalFewerCartel", "challenge_extra_pct", "config:ChallengeExtraPctCartel",
                "armed_swap", MeleePeople, "challenges", new[] { "firepower" },
                "tonight", new[] { "armed", "packed", "testing" }, "tonight_text", new Row { { "armed", "nightrun.board.tonight_armed_cartel_desc" } },
                "box_taken", "nightrun.log.box_taken_tonight",
                "bring", new Row { { "items", new[] { "empty_beer_bottle", "glass_shard", "scrap_metal", "nuts_metal", "junk" } }, { "board", "nightrun.term.item_junk" }, { "route", "nightrun.cartel.no_junk" } },
                "house_rule", new Row { { "title", "nightrun.cartel.row_alarm" }, { "text", "nightrun.cartel.report_rule" } },
                "maps", Maps(),
                "rooms", new Row
                {
                    { "sneak", With(Group("潜行", "cartel-sneak", Sneak), "danger", 2) },
                    { "core", Group("核心·盗窃", "cartel-core", Core) },
                    { "cartel_boss", Group("难关·账房", "cartel-boss", BossRooms) },
                },
                "loot", Loot(),
                "boss", new Row
                {
                    { "hp_expert", "config:LedgerBossHpExpert" }, { "hp_master", "config:LedgerBossHpMaster" }, { "prize", "nightrun.cartel_pillbox" }, { "why", "nightrun.route.ledger_why" },

                    { "gun_mods", new[] { "silencer2", "laser2", "ammo_display", "grip_gel", "internal_springs" } },
                },
                "ambush", new Row
                {
                    { "sneak", "cartel_melee" }, { "question", "cartel_melee" },
                    { "fight", new[] { "cartel_melee", "cartel_melee", "cartel_gun" } },
                    { "fight_count", Config("AmbushFightMin", "AmbushFightMax") }, { "rooms", Corridors }, { "show_as", "fight" },
                },
                "budget", new Row
                {
                    { "on", "config:BudgetRoomsCartel" }, { "base", "config:BudgetBaseCartel" },

                    { "boss", new Row
                        {
                            { "kinds", new[]
                                {
                                    new Row { { "foe", "cartel_melee" }, { "weight", "config:BudgetCartelMeleeWeight" } },
                                    new Row { { "foe", "cartel_gun" }, { "weight", "config:BudgetCartelGunWeight" }, { "gun", true } },
                                }
                            },
                            { "fixed", "ledger_boss" }, { "gun_tiers", Config("CartelGunTier", "CartelGunTier") },
                        }
                    },
                }));
        }







        private static Row[] Maps()
        {
            return new[]
            {


                new Row
                {
                    { "id", "n1" }, { "log_name", "装卸区" },
                    { "stations", new[]
                    {
                        S(2, 1, "sneak", 1, "sneak"),
                        S(4, 1, "sneak", 1, "sneak"),
                        S(1, 3, "sneak", 1, "sneak"),
                        S(1, 5, "sneak", 1, "sneak"),
                        S(5, 3, "sneak", 1, "sneak"),
                        S(3, 3, "fetch", 3, "core", "core"),
                        S(3, 2, "sneak", 2, "sneak"),
                        S(5, 4, "sneak", 2, "sneak"),
                        Rest(4, 3),
                        Boss(5, 5, 4, "cartel_boss"),
                    } },
                    { "entries", new[] { P(2, 0), P(0, 3), P(6, 3) } },
                    { "exits", new[] { X(4, 0, "narcotic"), X(0, 5, "medical") } },
                    { "links", new[]
                    {
                        L("E0", 0), L(0, 1), L("X0", 1), L("E1", 2), L(2, 3), L("X1", 3),
                        L("E2", 4), L(4, 1, "normal", "vh"), L(0, 6, "normal", "vh"), L(6, 5),
                        L(2, 5, "rubble"), L(5, 3, "shortcut", "vh"),
                        L(4, 8), L(8, 5), L(4, 7), L(7, 9),
                    } },
                },


                new Row
                {
                    { "id", "n2" }, { "log_name", "熬药间" },
                    { "stations", new[]
                    {
                        S(1, 2, "sneak", 1, "sneak"),
                        S(2, 1, "sneak", 1, "sneak"),
                        S(3, 4, "sneak", 1, "sneak"),
                        S(4, 4, "sneak", 1, "sneak"),
                        S(5, 1, "sneak", 1, "sneak"),
                        S(4, 2, "fetch", 3, "core", "core"),
                        Rest(3, 2),
                        S(5, 3, "sneak", 2, "sneak"),
                        S(2, 3, "sneak", 2, "sneak"),
                        S(6, 3, "sneak", 1, "sneak", "side"),
                        Boss(1, 3, 4, "cartel_boss"),
                    } },
                    { "entries", new[] { P(0, 2), P(3, 5), P(5, 0) } },
                    { "exits", new[] { X(2, 0, "medical"), X(4, 5, "narcotic") } },
                    { "links", new[]
                    {
                        L("E0", 0), L(0, 1, "normal", "vh"), L("X0", 1), L("E1", 2), L(2, 3), L("X1", 3),
                        L("E2", 4), L(4, 1), L(0, 6), L(6, 5),
                        L(4, 5, "rubble", "vh"), L(5, 3, "shortcut"),
                        L(7, 3, "normal", "vh"), L(7, 9), L(2, 8, "normal", "hv"), L(8, 6, "normal", "hv"), L(8, 10),
                    } },
                },
            };
        }




        private static readonly Layout SneakHall =
            Room(0,
                "##############",
                "#.....y......#",
                "#..h.....h...#",
                "P............E",
                "#.C..1....hq.#",
                "#........y...#",
                "##############").Private()
                .Watch(
                    Set(
                        Watches(6, 1, 9, 5, "up"),
                        Post(9, 5, "left")),
                    Set(
                        Watches(9, 5, 6, 1, "down"),
                        Post(6, 1, "down")))
                .Spots(Who(6, 1, "lw", At(8, 1, "down", "lw"), At(4, 1, "right", "lw")), Who(11, 4, "l"), Who(9, 5, "lw", At(7, 5, "up", "lw"), At(11, 5, "left", "lw")));



        private static readonly Layout SneakOpen =
            Room(0,
                "################",
                "#.....h.....y..#",
                "#..........h...#",
                "P.....1........E",
                "#.Ch...........#",
                "#.......y....q.#",
                "################").Private()
                .Watch(
                    Set(
                        Watches(12, 1, 13, 5, "up"),
                        Post(13, 5, "left")),
                    Set(
                        Watches(8, 5, 13, 5, "up"),
                        Post(13, 5, "left"),
                        Post(12, 1, "left")))
                .Spots(Who(12, 1, "l", At(10, 1, "down", "l")), Who(8, 5, "lw", At(9, 4, "up", "lw"), At(6, 5, "right", "lw")), Who(13, 5, "l"));




        private static readonly Layout SneakCloset =
            Room(0,
                "################",
                "#.....y.1.#..C.#",
                "#.........Z....#",
                "#..h......######",
                "P..........y...#",
                "#.S.....h......E",
                "#...........q..#",
                "################").Private()
                .Watch(
                    Set(
                        Watches(6, 1, 11, 4, "left"),
                        Post(11, 4, "down")),
                    Set(
                        Watches(12, 6, 11, 4, "right"),
                        Post(11, 4, "left")))
                .Spots(Who(6, 1, "lw", At(5, 2, "right", "lw"), At(7, 1, "down", "lw")), Who(11, 4, "l", At(10, 4, "down", "l")), Who(12, 6, "l"));






        private static readonly Layout[] Sneak = { SneakOpen, SneakCloset, SneakHall };

        private static readonly Layout[] Core =
        {


            Room(0,
                "###################",
                "#.................#",
                "#.....y.....y.....#",
                "P..h..............#",
                "#.........y.......#",
                "################..#",
                "#.................#",
                "#.M....1.....y....#",
                "#............2....#",
                "###################").Private().Fold()
                .Watch(
                    Set(
                        Watches(6, 2, 10, 4, "up"),
                        Post(10, 4, "down"),
                        Checks(12, 2, new[] { P(10, 4) }, P(8, 2), P(12, 2), P(12, 3), P(8, 3)),
                        Post(13, 7, "down")),
                    Set(
                        Watches(6, 2, 10, 4, "down"),
                        Post(10, 4, "down"),
                        Post(12, 2, "up"),
                        Post(13, 7, "down")))
                .Spots(Who(6, 2, "l", At(7, 1, "down", "l"), At(5, 4, "right", "l")), Who(12, 2, "lw", At(14, 1, "down", "lw")),
                      Who(10, 4, "l", At(11, 4, "left", "l"), At(8, 4, "right", "l")), Who(13, 7, "l", At(11, 6, "down", "l"), At(15, 7, "left", "l"))),


            Room(0,
                "#################",
                "#.M.........3...#",
                "#..........y....#",
                "#...............#",
                "#############...#",
                "#.......y.......#",
                "#...h...........#",
                "P.........y.....#",
                "#...............#",
                "#################").Private().Fold()
                .Watch(
                    Set(
                        Watches(8, 5, 10, 7, "up"),
                        Post(10, 7, "down"),
                        Checks(11, 2, new int[0][], P(9, 2), P(13, 2), P(13, 3), P(9, 3))),
                    Set(
                        Watches(10, 7, 8, 5, "down"),
                        Post(8, 5, "up"),
                        Post(11, 2, "up")))
                .Spots(Who(8, 5, "l", At(6, 5, "right", "l"), At(9, 6, "up", "l")), Who(10, 7, "l", At(12, 7, "left", "l"), At(11, 8, "up", "l")), Who(11, 2, "lw", At(9, 3, "up", "lw"))),
        };









        private static readonly Layout[] BossRooms =
        {

            Room(0, LedgerMap()).Budget(Cells(0, true, 1, 1, 8, 1, 15, 5, 8, 5, 14, 9, 3, 1, 9, 0, 9, 4, 13, 6, 13, 9)),
            Room(0, Flipped(LedgerMap())).Budget(Cells(11, true, 1, 1, 8, 1, 15, 5, 8, 5, 14, 9, 3, 1, 9, 0, 9, 4, 13, 6, 13, 9)),
        };

        private static string[] LedgerMap()
        {
            return new[]
            {
                ".....#.....#CC.Q.",
                ".y...Z..q..Z..hh.",
                "...h.#.....#.....",
                "##Z#####Z#####Z##",
                ".....#.....#.....",
                ".h...Z..y..Z...q.",
                ".....#.h...#.....",
                "##Z#####Z#####Z##",
                ".....#.....#.....",
                "P....Z..h..Z..y..",
                ".....#.....#.h...",
            };
        }







        private static readonly Row[] Corridors =
        {

            new Row
            {
                { "slug", "cartel-corridor-1" }, { "name", "过道 1" },
                { "map", new[]
                {
                    "..............",
                    "...h.....h..C.",
                    "P............E",
                    "......h.......",
                    "..............",
                } },
                { "sneak", new[] { Walk(10, 0, 10, 4), Walk(7, 4, 11, 4), Walk(12, 4, 12, 2) } },
                { "fight", new[] { At(10, 2), At(7, 3), At(10, 0) } },
                { "talk", new[] { At(4, 2), At(4, 3) } },
            },

            new Row
            {
                { "slug", "cartel-corridor-2" }, { "name", "过道 2" },
                { "map", new[]
                {
                    "  ..........  ",
                    " .....#...... ",
                    "P............E",
                    " ...1.....h.. ",
                    "  ..........  ",
                } },
                { "sneak", new[] { Walk(9, 0, 9, 4), Walk(11, 1, 11, 3), Walk(6, 4, 3, 4) } },
                { "fight", new[] { At(11, 3), At(7, 1), At(5, 3) } },
                { "talk", new[] { At(4, 2), At(5, 1) } },
            },

            new Row
            {
                { "slug", "cartel-corridor-3" }, { "name", "过道 3" },
                { "map", new[]
                {
                    "..C........#...",
                    "...........#...",
                    "P.............E",
                    "....#..........",
                    "....#....h.....",
                } },
                { "sneak", new[] { Walk(8, 0, 8, 4), Walk(13, 4, 13, 0), Walk(6, 4, 6, 3) } },
                { "fight", new[] { At(10, 4), At(9, 1), At(13, 3) } },
                { "talk", new[] { At(3, 2), At(5, 1) } },
            },
        };





        private static Row Loot()
        {
            return new Row
            {
                { "common", Weights("dream_dust", 14, "fanta_pill", 12, "caffeine_pill", 12, "hemostatic_bandage_item", 8, "topical_bandage_item", 4, "blood_bag", 10, "smelling_salt", 6, "nightrun.water_bottle", 6) },

                { "good", Weights("pink_injector", 50, "pink_alt_injector", 50, "common_medical", 40, "rubbing_alcohol", 30, "salve", 40, "tilapia_skin_graft", 30, "restricted_chemical", 40, "packet_red_cigarette", 30, "pure_white_injector", 20,
                    "nightrun.loot_grenade_25", 1,

                    "nightrun.ammo_762", 30,


                    "nightrun.plate_light", 2, "nightrun.plate_standard", 2, "nightrun.plate_special", 1, "nightrun.plate_heavy", 1, "nightrun.plate_old", 1, "nightrun.tp_booster", 5) },




                { "hot", Weights("large_purple_injector", 12, "blue_blood_bag", 12, "chem_module", 8, "evaporator_module_solvent_recovery", 8, "1ml_dropper", 8,
                    "farm_module_dream_cap", 4, "farm_module_nightmare_cap", 4, "farm_module_smuggler", 4,

                    "serum_red", 8, "pheromone_perfume", 8, "surgery_tool", 8, "scratcher_stack", 8, "crypto_module_ser", 8,

                    "hand", 4,
                    "nightrun.gun_meridian_rifle", 2, "nightrun.gun_meridian_sniper", 2, "nightrun.gun_meridian_mg", 2, "nightrun.tp_marker", 4,
                    "nightrun.mag_762", 2, "nightrun.mag_762_high", 2, "nightrun.mag_762_ext", 2, "nightrun.mag_762_drum", 2, "nightrun.mag_762_belt", 1,

                    "nightrun.plate_carrier", 8) },


                { "jackpot", Weights("black_injector", 2, "chem_scanner", 1, "current_converter", 2) },
                { "per_box", "config:LootPerBoxCartel" }, { "tier_basis", "config:LootTierBasisCartel" }, { "core_hot", "config:CoreHotCartel" }, { "boss_hot", "config:BossHotCartel" },
                { "normal_tier_pct", "config:LootNormalTierPctCartel" }, { "boss_box_less", "config:BossBoxLessCartel" }, { "purity", true },
                { "classes", new Row
                    {
                        { "medical", Goods("nightrun.term.goods_medical", "hemostatic_bandage_item", "topical_bandage_item", "blood_bag", "smelling_salt", "caffeine_pill", "common_medical", "rubbing_alcohol", "salve",
                            "tilapia_skin_graft", "large_purple_injector", "blue_blood_bag", "black_injector") },
                        { "narcotic", Goods("nightrun.term.goods_narcotic", "dream_dust", "fanta_pill", "pink_injector", "pink_alt_injector", "pure_white_injector") },
                    }
                },
            };
        }
    }
}
