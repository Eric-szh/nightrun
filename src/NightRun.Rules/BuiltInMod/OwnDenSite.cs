using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


















    internal sealed class OwnDenSite : SiteRows
    {
        internal static void Register(Action<string, Row> site)
        {
            site("nightrun.thieves_den", Site(
                "name", "nightrun.site.thieves_den_name", "who", "nightrun.board.den_who", "dangers", "nightrun.board.den_dangers", "loot_text", "nightrun.board.den_loot", "story", "nightrun.board.den_story",
                "picture", "nr_card_den", "picture_focus", new[] { 42, 50 },

                "tier", 1, "sweep", true, "look", "den", "ambience", "commissary", "jobs", 0,

                "ambient", "#BDC2DB",
                "lights", new[]
                {
                    new Row { { "picture", "nr_lamp_cold" }, { "size", 135 }, { "color", new[] { 116, 130, 134 } }, { "broken_every", 3 } },
                },
                "save_name", "den", "ref_days", Config("RefDayDenFrom", "RefDayDenTo", "TargetDenPct"),
                "people", "thieves", "grudge", "common", "grunts", new Row { { "hp_gun", "config:GruntHpDenGun" }, { "hp_melee", "config:GruntHpDenMelee" }, { "guns", true } },
                "normal_fewer", "config:NormalFewerDen", "alarm_pct", "config:AlarmChanceDen", "challenge_extra_pct", "config:ChallengeExtraPctDen", "erratic_pct", "config:ErraticDenTripPct",
                "armed_swap", MeleePeople,
                "challenges", new[] { "armed", "lookout", "firepower" },
                "tonight", new[] { "armed", "lower_blackout", "mob_justice", "new_guns", "gun_buyers", "pickpockets" },
                "maps", Maps(),
                "rooms", new Row
                {
                    { "clear", Group("清场", "den-clear", Clear) },
                    { "entry", With(Group("入口清场", "den-entry", Entry), "danger", 2) },
                    { "fetch", Group("取货", "den-fetch", Fetch) },
                    { "core", Group("核心·取货", "den-core", Core) },
                    { "den_boss", Group("难关·转移赃物", "den-boss", BossRooms) },
                },
                "loot", Loot(),
                "boss", new Row
                {
                    { "prize", "nightrun.waylay_knife" },

                    { "extras", new[]
                        {
                            new Row { { "pct", 50 }, { "either", new[]
                                {
                                    new[] { "crypto_module_cmd", "crypto_module_sec", "crypto_module_med", "crypto_module_eng", "crypto_module_ser" },
                                    new[] { "cmd_keycard", "sec_keycard", "med_keycard", "eng_keycard", "ser_keycard" },
                                } } },
                        }
                    },

                    { "gun_mods", new[] { "silencer", "compensator", "trigger_group", "mag_10mm_high", "mag_10mm_ext" } },
                },
                "ambush", new Row
                {
                    { "sneak", new[] { "thief", "thief_knife", "thief", "thief_knife", "thief", "thief_knife", "thief", "thief_knife" } },
                    { "fight", new[] { "thief_knife", "thief", "thief_gun" } },
                    { "fight_count", Config("AmbushFightMin", "AmbushFightMax") }, { "rooms", Corridors }, { "show_as", "fight" },
                },
                "budget", new Row
                {
                    { "on", "config:BudgetRoomsDen" }, { "base", "config:BudgetBaseDen" }, { "hiding", true },
                    { "room", new Row
                        {
                            { "kinds", new[]
                                {
                                    new Row { { "foe", "thief" }, { "weight", "config:BudgetDenPipeWeight" } },
                                    new Row { { "foe", "thief_knife" }, { "weight", "config:BudgetDenCleaverWeight" } },
                                    new Row { { "foe", "thief_gun" }, { "weight", "config:BudgetDenGunWeight" }, { "gun", true } },
                                }
                            },
                            { "also_drawn", "thief_gun_10mm" },
                        }
                    },

                    { "boss", new Row
                        {
                            { "kinds", new[]
                                {
                                    new Row { { "foe", "den_thug" }, { "weight", "config:BudgetThugPipeWeight" } },
                                    new Row { { "foe", "den_thug_knife" }, { "weight", "config:BudgetThugKnifeWeight" } },
                                }
                            },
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
                    { "id", "n1" }, { "log_name", "前后门" },
                    { "stations", new[]
                    {
                        S(1, 2, "clear", 1, "entry"),
                        S(1, 4, "clear", 1, "entry"),
                        S(4, 1, "clear", 1, "entry"),
                        S(6, 1, "clear", 1, "entry"),
                        S(2, 5, "clear", 1, "entry"),
                        S(3, 3, "fetch", 3, "core", "core"),
                        Rest(3, 2),
                        S(5, 3, "fetch", 2, "fetch"),
                        S(4, 4, "clear", 2, "clear"),
                        S(1, 1, "fetch", 2, "fetch", "side"),
                        Boss(4, 5, 4, "den_boss"),
                    } },
                    { "entries", new[] { P(0, 2), P(4, 0), P(2, 6) } },
                    { "exits", new[] { X(0, 4, "ammo"), X(7, 1, "medical") } },
                    { "links", new[]
                    {
                        L("E0", 0), L(0, 1), L("X0", 1), L("E1", 2), L(2, 3), L("X1", 3),
                        L("E2", 4), L(4, 1, "normal", "hv"), L(0, 6), L(6, 5), L(2, 6, "normal", "hv"),
                        L(5, 7), L(7, 3, "normal", "hv"), L(6, 7, "normal", "hv"),
                        L(4, 5, "rubble", "hv"), L(5, 1, "shortcut", "hvh", 4),
                        L(8, 7, "normal", "hv"), L(8, 10), L(0, 9),
                    } },
                },
















                new Row
                {
                    { "id", "n2" }, { "log_name", "货仓" },
                    { "stations", new[]
                    {
                        S(1, 3, "clear", 1, "entry"),
                        S(3, 5, "clear", 1, "entry"),
                        S(1, 1, "clear", 1, "entry"),
                        S(2, 1, "clear", 1, "entry"),
                        S(5, 5, "clear", 1, "entry"),
                        S(3, 3, "fetch", 3, "core", "core"),
                        Rest(3, 1),
                        S(5, 3, "fetch", 2, "fetch"),
                        S(5, 1, "fetch", 2, "fetch"),
                        Boss(6, 3, 4, "den_boss"),
                    } },
                    { "entries", new[] { P(0, 3), P(0, 1), P(6, 5) } },
                    { "exits", new[] { X(3, 6, "access_card"), X(2, 0, "ammo") } },
                    { "links", new[]
                    {
                        L("E0", 0), L(0, 1, "normal", "vh"), L("X0", 1), L("E1", 2), L(2, 3), L("X1", 3),
                        L("E2", 4), L(4, 1), L(2, 0),
                        L(0, 5, "rubble"), L(5, 1, "shortcut"),
                        L(3, 6), L(6, 5), L(6, 8), L(8, 7), L(5, 7), L(7, 4), L(7, 9),
                    } },
                },
            };
        }



        private static readonly Layout[] Clear =
        {

            Room(0,
                ".....#......C",
                "..h..#...t...",
                ".....#.......",
                "P............",
                "...h...#.....",
                ".......#..k..",
                ".......#.....")
                .Patrols(new[] { 9, 1, 9, 4 })
                .Spots(Who(9, 1, "plwe", At(12, 3, "left", "plwe", 8, 3), At(8, 2, "down", "lwe")),
                       Who(10, 5, "lwe", At(8, 5, "left", "lwe"), At(6, 6, "left", "lwe")))
                .Budget(Slot(3, 1, "lw", true), Slot(4, 4, "lw", true)),

            Room(0,
                "....h.......",
                "P.........t.",
                ".......#....",
                "..C....#....",
                "....h..#..k.",
                "............")
                .Patrols(new[] { 10, 1, 10, 0 })
                .Spots(Who(10, 1, "plwe", At(8, 0, "left", "plwe", 11, 0), At(6, 5, "left", "lwe")),
                       Who(10, 4, "lwe", At(11, 5, "left", "lwe"), At(8, 5, "left", "lwe")))
                .Budget(Slot(5, 0, "lw", true), Slot(5, 4, "lw", true)),

            Room(0,
                ".............C",
                "...h....#.....",
                "........#..t..",
                "P.............",
                "........#.....",
                "...h....#..k..",
                "..............")
                .Patrols(new[] { 11, 2, 13, 2 })
                .Spots(Who(11, 2, "plwe", At(10, 1, "left", "plwe", 13, 1), At(12, 6, "left", "lwe")),
                       Who(11, 5, "lwe", At(10, 6, "left", "lwe"), At(9, 3, "left", "lwe")))
                .Budget(Slot(4, 1, "lw", true), Slot(4, 5, "lw", true)),

            Room(0,
                "......................",
                "..h......#.......t....",
                ".........#............",
                "P........#.....h......",
                "......................",
                "..............#.......",
                "...h....k.....#.......",
                "..............#....t..",
                "..C...................",
                ".................C....")
                .Patrols(new[] { 17, 1, 17, 4 }, new[] { 19, 7, 15, 7 })
                .Spots(Who(17, 1, "plwe", At(12, 1, "left", "plwe", 12, 4), At(20, 2, "left", "lwe")),
                       Who(19, 7, "plwe", At(20, 5, "left", "plwe", 20, 8), At(11, 8, "left", "plwe", 11, 5)),
                       Who(8, 6, "lwe", At(6, 9, "up", "lwe"), At(13, 9, "left", "lwe")))
                .Budget(Slot(16, 3, "lw", true)),
        };







        private static readonly Layout[] Entry =
        {
            Armed(Clear[0], 11, 6),
            Armed(Clear[1], 11, 2),
            Armed(Clear[2], 12, 4),
            Armed(Clear[3], 18, 6),
        };


        private static Layout Armed(Layout l, int x, int y)
        {
            var map = (string[])((string[])l["map"]).Clone();
            map[y] = map[y].Substring(0, x - 1) + "hg" + map[y].Substring(x + 1);
            var more = new Layout(l);
            more["map"] = map;
            var people = new List<Row>((Row[])l["spots"]) { Who(x, y, "l") };
            return more.Spots(people.ToArray());
        }

        private static readonly Layout[] Fetch =
        {


            Room(0,
                ".......#....M",
                "..h....#.....",
                ".......#..hg.",
                "P............",
                ".......####..",
                "..C..........",
                ".....t.......")
                .Patrols(new[] { 5, 6, 1, 6 })
                .Spots(Who(11, 2, "l"),
                       Who(5, 6, "plwe", At(9, 5, "left", "plwe", 12, 5), At(5, 1, "down", "lwe")))
                .Budget(Slot(3, 5, "lw", true), Slot(9, 0, "lw"), Slot(12, 4, "lw"), Slot(8, 6, "plw", false, 12, 6)),

            Room(0,
                "..h.....#...",
                "P.......#...",
                "........#.hg",
                "...C........",
                "....###.....",
                ".k.........M")
                .Spots(Who(11, 2, "l"),
                       Who(1, 5, "lwe", At(6, 5, "left", "plwe", 9, 5), At(9, 3, "left", "lwe")))
                .Budget(Slot(4, 3, "lw", true), Slot(3, 0, "lw", true), Slot(10, 0, "lw"), Slot(11, 4, "plw", false, 7, 4)),


            Room(0,
                "...............",
                "..h.....t....M.",
                "P..............",
                "...##########..",
                "...C...........",
                "...........hg..",
                "..h............")
                .Patrols(new[] { 8, 1, 4, 1 })
                .Spots(Who(8, 1, "plwe", At(12, 0, "left", "plwe", 8, 0), At(6, 5, "left", "lwe")),
                       Who(12, 5, "l"))
                .Budget(Slot(3, 6, "lw", true), Slot(4, 4, "lw", true), Slot(14, 2, "lw"), Slot(9, 6, "plw", false, 14, 6)),
        };

        private static readonly Layout[] Core =
        {









            Room(0,
                "################",
                "#.....D......M.#",
                "#.....#.k..hG..#",
                "P.....#...####.#",
                "#####.#........#",
                "#.C.#........h.#",
                "#...L......t...#",
                "################")
                .Patrols(new[] { 11, 6, 6, 6 })
                .Spots(Who(8, 2, "lw", At(7, 3, "up", "lw"), At(9, 1, "left", "lw")),
                       Who(12, 2, "l"),

                       Who(11, 6, "pw", At(7, 5, "right", "pw", 12, 5), At(9, 6, "left", "w")))
                .Budget(Slot(14, 5, "l", true)),









            Room(0,
                "################",
                "#.......#.hG..M#",
                "#..h....#....t.#",
                "P..........h...#",
                "####....#####..#",
                "#.C.#..........#",
                "#...L....t.....#",
                "################")
                .Patrols(new[] { 9, 6, 13, 6 }, new[] { 13, 2, 9, 2 })
                .Spots(Who(11, 1, "l"),

                       Who(13, 2, "plw", At(12, 2, "left", "lw"), At(10, 2, "left", "l")),
                       Who(9, 6, "pw", At(7, 5, "left", "pw", 12, 5), At(14, 6, "left", "w")))
                .Budget(Slot(12, 3, "l", true)),





            Room(0,
                "################",
                "#.....D.......M#",
                "#.h...#.....hG.#",
                "P.....########.#",
                "###L#..........#",
                "#.C.#....t.....#",
                "#...#.....k....#",
                "################")
                .Patrols(new[] { 9, 5, 13, 5 })
                .Spots(Who(13, 2, "l"),
                       Who(9, 5, "plw", At(7, 4, "left", "plw", 13, 4), At(12, 6, "left", "lw")),
                       Who(10, 6, "lw", At(7, 6, "left", "lw"), At(13, 6, "left", "lw")))
                .Budget(Slot(9, 1, "lw"), Slot(10, 2, "lw")),
        };









        private static readonly Layout[] BossRooms =
        {

            Room(0, BossMap()).Budget(Cells(0, false, 4, 2, 4, 4, 4, 6, 3, 3, 5, 5, 3, 7)),
            Room(0, Flipped(BossMap())).Budget(Cells(8, false, 4, 2, 4, 4, 4, 6, 3, 3, 5, 5, 3, 7)),
        };

        private static string[] BossMap()
        {
            return new[]
            {
                "................",
                "...h...........X",
                "....K.......c...",
                "P.....C..c......",
                "....T...c...h...",
                "..h...c.........",
                "....K...h....h..",
                "................",
            };
        }



        private static readonly Row[] Corridors =
        {

            new Row
            {
                { "slug", "den-corridor-1" }, { "name", "过道 1" },
                { "map", new[]
                {
                    "......h.......",
                    "..#.......#...",
                    "P............E",
                    "..#....C..#...",
                    "......h.......",
                } },
                { "sneak", new[] { Walk(11, 0, 11, 4), Walk(7, 0, 9, 0), Walk(12, 3, 12, 1) } },
                { "fight", new[] { At(11, 1), At(11, 3), At(7, 0) } },
            },

            new Row
            {
                { "slug", "den-corridor-2" }, { "name", "过道 2" },
                { "map", new[]
                {
                    "  ..........  ",
                    " ...#....h... ",
                    "P............E",
                    " ...h....#... ",
                    "  ..........  ",
                } },
                { "sneak", new[] { Walk(7, 0, 7, 4), Walk(11, 1, 11, 3), Walk(10, 4, 5, 4) } },
                { "fight", new[] { At(10, 1), At(5, 3), At(5, 1) } },
            },

            new Row
            {
                { "slug", "den-corridor-3" }, { "name", "过道 3" },
                { "map", new[]
                {
                    ".......#.......",
                    "...h...#...C...",
                    "P.............E",
                    "...........#...",
                    "....h......#...",
                } },
                { "sneak", new[] { Walk(9, 0, 9, 4), Walk(13, 4, 13, 0), Walk(5, 4, 8, 4) } },
                { "fight", new[] { At(8, 1), At(12, 3), At(5, 4) } },
            },
        };








        private static Row Loot()
        {
            return new Row
            {
                { "common", Weights("cup_noodle", 6, "galaxy_blend", 3, "processed_meat", 6, "red_beer", 3, "shampoo", 6, "paper_towel", 6, "hemostatic_bandage_item", 8, "small_pistol_ammo", 10, "heavy_pistol_ammo", 8, "scratcher", 4, "ser_keycard", 1,
                    "nightrun.water_bottle", 8, "nightrun.loot_used_casing", 6,

                    "toothpaste", 5) },

                { "good", Weights("nightrun.ammo_45", 24, "shotgun_ammo", 24, "nightrun.ammo_762", 12, "med_keycard", 4, "eng_keycard", 4, "sec_keycard", 2, "common_chemical", 20, "box_tampon", 34, "nudka", 20, "packet_red_cigarette", 20, "pink_injector", 20, "salve", 16, "kitchen_cleaver", 12, "combat_knife", 12, "system_module_performance", 12, "system_module_efficiancy", 12, "system_module_quality", 12, "neuroactive_perfume", 24, "nightrun.lining", 20,




                    "flashbang_grenade", 1, "smoke_grenade", 1, "heavy_pistol_ammo_p", 1,

                    "nightrun.loot_grenade_25", 1,

                    "system_module_overclock", 6, "system_module_fineness", 6, "pink_alt_injector", 16, "common_medical", 12,

                    "nightrun.plate_light", 6, "nightrun.plate_standard", 6, "nightrun.plate_special", 1, "nightrun.plate_heavy", 1, "nightrun.plate_old", 1, "nightrun.tp_saver", 3, "nightrun.tp_plate", 3) },










                { "hot", Weights("stun_baton", 18, "pheromone_perfume", 18, "bottled_water_premium", 16, "loot_crate_evidence", 4, "loot_crate_medical", 4, "loot_crate_security", 4, "loot_crate_service", 4, "loot_crate_engineering", 4,
                    "crypto_module_ser", 4, "crypto_module_med", 2, "crypto_module_eng", 2, "crypto_module_sec", 2, "current_converter", 8, "blue_blood_bag", 10,
                    "crypto_module_cmd", 1, "nightrun.tp_speaker", 3) },
                { "jackpot", Weights("skincare_cream", 2, "system_capped_neural_core", 1) },
                { "per_box", "config:LootPerBoxDen" }, { "tier_basis", "config:LootTierBasisDen" }, { "junk_pct", "config:LootJunkDen" }, { "core_hot", "config:CoreHotDen" }, { "boss_hot", "config:BossHotDen" },
                { "normal_tier_pct", "config:LootNormalTierPctDen" }, { "boss_box_less", "config:BossBoxLessDen" }, { "backpack_pct", "config:DenBackpackChance" },
                { "classes", new Row
                    {

                        { "ammo", Goods("nightrun.term.goods_ammo", "small_pistol_ammo", "small_pistol_ammo_p", "heavy_pistol_ammo", "heavy_pistol_ammo_p", "shotgun_ammo", "nightrun.ammo_45", "nightrun.ammo_762",
                            "grenade_ammo", "grenade_ammo_p", "grenade_ammo_nl", "grenade_ammo_s", "nightrun.loot_grenade_25") },
                        { "medical", Goods("nightrun.term.goods_medical", "hemostatic_bandage_item", "pink_injector", "pink_alt_injector", "salve", "common_medical", "blue_blood_bag") },
                        { "access_card", Goods("nightrun.term.goods_access_card", "ser_keycard", "med_keycard", "eng_keycard", "sec_keycard", "crypto_module_ser", "crypto_module_med", "crypto_module_eng", "crypto_module_sec", "crypto_module_cmd") },
                    }
                },
            };
        }
    }
}
