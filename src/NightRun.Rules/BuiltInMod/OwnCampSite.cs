using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal sealed class OwnCampSite : SiteRows
    {
        internal const string Homes = "homes", Alley = "alley", Wild = "wild";

        internal static void Register(Action<string, Row> site)
        {
            site(OwnCamp.Site, Site(
                "name", "nightrun.site.scav_camp_name", "who", "nightrun.board.scav_who", "dangers", "nightrun.board.scav_dangers", "loot_text", "nightrun.board.scav_loot", "story", "nightrun.board.scav_story",
                "picture", "nr_card_scav", "picture_focus", new[] { 52, 50 },
                "tier", 0, "owner", "lower", "ambience", "dumping_ground", "jobs", 2, "calm_people", true,

                "ambient", "#BDBDDB", "entry_door", "none",
                "lights", new[]
                {
                    new Row { { "at", "nightrun:camp_barrel_fire" }, { "pool", "floor" }, { "size", 250 }, { "color", new[] { 136, 104, 72 } }, { "flicker", "fire" } },
                    new Row { { "at", "nightrun:camp_lamp_post" }, { "pool", "floor" }, { "size", 135 }, { "color", new[] { 130, 103, 80 } } },
                    new Row { { "at", "nightrun:camp_lantern" }, { "pool", "floor" }, { "size", 100 }, { "color", new[] { 130, 103, 80 } } },
                },
                "save_name", "scav", "ref_days", Config("RefDayScavFrom", "RefDayScavTo", "TargetScavPct"),

                "people", "scavengers", "grunts", new Row { { "hp_gun", "config:GruntHpCamp" }, { "hp_melee", "config:GruntHpCamp" } },
                "normal_fewer", "config:NormalFewerScav", "alarm_pct", "config:AlarmChanceScav", "challenge_extra_pct", "config:ChallengeExtraPctScav",
                "armed_swap", new[] { "scavenger", "trader" }, "challenges", new[] { "armed", "lookout", "firepower" }, "tonight", new[] { "lower_blackout", "barter", "relief" },
                "box_taken", "nightrun.log.box_taken_tonight",
                "legend", Legend(), "zones", Zones(), "maps", new[] { Map(1, 1), Map(1, 2), Map(2, 1), Map(2, 2) },
                "rooms", new Row
                {
                    { "square", G("square", "广场", Drawn(SquareLegend, SquareOne), Drawn(SquareLegend, SquareTwo)) },
                    { "tent", G("tent", "帐篷", Home(TentOne, Walk(8, 2, 8, 5)), Home(TentTwo, Walk(7, 1, 4, 1)), Home(TentThree, Walk(7, 1, 7, 4), Walk(5, 6, 5, 4))) },
                    { "tent_owner", G("tent-owner", "箱主的帐篷", Twin(Home(OwnerOne, Walk(9, 2, 9, 5)), Home(OwnerTwo, Walk(7, 2, 7, 5)))) },
                    { "yard", G("yard", "晾衣场", Twin(Home(YardOne, Walk(7, 2, 10, 2), Walk(9, 5, 6, 5)), Home(YardTwo, Walk(9, 5, 6, 5)))) },
                    { "alley", G("alley", "后巷", Twin(Home(AlleyOne, Walk(6, 1, 11, 1), Walk(7, 4, 3, 4)), Home(AlleyTwo, Walk(10, 1, 5, 1), Walk(8, 4, 5, 4)))) },
                    { "stash", G("stash", "私藏间", StashRooms) },
                    { "poison_thief", G("poison-thief", "毒水坑·小偷", Twin(Thieves(PoisonOne), Thieves(PoisonTwo))) },
                    { "poison_rat", G("poison-rat", "毒水坑·老鼠", Twin(Rats(PoisonOne), Rats(PoisonTwo))) },
                    { "scrap_thief", G("scrap-thief", "废料堆·小偷", Twin(Thieves(ScrapOne), Thieves(ScrapTwo))) },
                    { "scrap_rat", G("scrap-rat", "废料堆·老鼠", Twin(Rats(ScrapOne), Rats(ScrapTwo))) },
                    { "heap_thief", G("heap-thief", "垃圾山·小偷", Twin(Thieves(HeapOne), Thieves(HeapTwo))) },
                    { "heap_rat", G("heap-rat", "垃圾山·老鼠", Twin(Rats(HeapOne), Rats(HeapTwo))) },
                    { "dogs_heap", G("dogs-heap", "狗窝·垃圾山", Twin(Dogs(DogsHeap))) },
                    { "dogs_scrap", G("dogs-scrap", "狗窝·废料堆", Twin(Dogs(DogsScrap))) },
                    { "dogs_poison", G("dogs-poison", "狗窝·毒水坑", Twin(Dogs(DogsPoison))) },
                    { "scav_boss", G("boss", "难关·对同伴下手的人", BossRooms) },
                },
                "loot", Loot(),
                "boss", new Row
                {
                    { "hp_expert", "config:CampBossHpExpert" }, { "hp_master", "config:CampBossHpMaster" }, { "prize", "nightrun.divvy_pistol" }, { "why", "nightrun.route.raiders_why" },
                    { "extras", new[]
                        {
                            new Row { { "item", "nightrun.lining" }, { "count", 1 } }, new Row { { "item", "crowbar" }, { "pct", "config:BossCrowbarChance" } },
                            new Row { { "item", "metal_scanner" }, { "pct", "config:BossScannerChance" } },
                        }
                    },

                    { "gun_mods", new[] { "rds", "match_barrel", "pistol_switch", "mag_22_ext", "laser" } },
                },
                "ambush", new Row
                {
                    { "sneak", "scavenger" }, { "fight", "scavenger" }, { "question", "scavenger" }, { "pass", "trader" },
                    { "fight_count", Config("AmbushFightMin", "AmbushFightMax") }, { "rooms", Corridors },
                },
                "budget", new Row
                {
                    { "on", "config:BudgetRoomsScav" }, { "base", "config:BudgetBaseScav" },

                    { "boss", new Row
                        {
                            { "kinds", new[]
                                {
                                    new Row { { "foe", "camp_crew" }, { "holds", "pipe_weapon" }, { "weight", "config:BudgetRaiderPipeWeight" } },
                                    new Row { { "foe", "camp_crew" }, { "holds", "crowbar" }, { "weight", "config:BudgetRaiderCrowbarWeight" } },
                                    new Row { { "foe", "camp_crew" }, { "holds", "hatchet" }, { "weight", "config:BudgetRaiderHatchetWeight" } },
                                }
                            },
                            { "fixed", "camp_boss" },
                        }
                    },
                }));
        }

        private static Row[] Zones()
        {
            return new[]
            {
                new Row
                {
                    { "id", "square" }, { "color", "#8F8B84" }, { "tiles", "nr_square" }, { "spotted", false }, { "crowd", false }, { "lookout", false }, { "alarm", false }, { "needs", false },
                    { "headscarf_wear", false }, { "headscarf_anytime", true },
                },
                new Row { { "id", Homes }, { "name", "nightrun.camp.zone_homes" }, { "color", "#529A97" }, { "tiles", "nr_tent" } },
                new Row { { "id", Alley }, { "color", "#529A97" }, { "tiles", "nr_tent" }, { "alarm", false } },
                new Row
                {
                    { "id", Wild }, { "name", "nightrun.camp.zone_wild" }, { "color", "#C87145" }, { "tiles", "nr_ruin" }, { "spotted", false }, { "deaths", false }, { "lookout", false }, { "alarm", false },
                    { "armed_swap", WildThieves }, { "ambush_who", new object[] { WildThieves, OwnCampWild.Dog, "rat" } }, { "loot", WildLoot() },
                },
            };
        }



        private const int Sq = OwnCamp.Square, TentA = OwnCamp.TentA, TentB = OwnCamp.TentB, TentC = OwnCamp.TentC, Yard = OwnCamp.Yard, Stash = OwnCamp.Stash, Back = OwnCamp.Back,
            Scrap = OwnCamp.Scrap, Poison = OwnCamp.Poison, HeapA = OwnCamp.HeapA, HeapB = OwnCamp.HeapB, Event = OwnCamp.EventStop, Ruin = OwnCamp.Ruin;













        internal static int FrontTent(string map) { return map.StartsWith("c1") ? TentA : -1; }

        private static Row Map(int homes, int wild)
        {
            var st = new Row[Ruin + 1];
            var links = new List<Row> { L("E0", Sq), L(Back, Event), L(Sq, Back, "shortcut") };
            st[Sq] = At(1, 3, "clear", 1, "square", "square", "square");
            st[Sq]["never_blocks"] = true; st[Sq]["card_text"] = "nightrun.camp.card_square";
            st[Sq]["people"] = new Row { { "regulars", 0 }, { "vendor", 1 }, { "barter", 1 } };
            st[Back] = At(3, 3, "sneak", 1, Alley, "alley", "alley");
            st[Event] = new Row { { "col", 4 }, { "row", 3 }, { "zone", Alley }, { "side", true }, { "events", true }, { "name", "nightrun.camp.room_event" }, { "kind", "stop" } };

            bool one = homes == 1;
            st[TentA] = At(one ? 2 : 4, 1, "sneak", 1, Homes, "tent_a", "tent");
            st[TentB] = At(3, one ? 1 : 2, "sneak", 1, Homes, "tent_b", "tent_owner");
            st[TentC] = At(4, one ? 1 : 2, "sneak", 1, Homes, "tent_c", "tent");
            st[Yard] = At(3, one ? 2 : 1, "sneak", 1, Homes, "yard", "yard");
            st[Stash] = With(At(5, one ? 1 : 2, "fetch", 2, Homes, "stash", "stash"), "vault", true);
            links.Add(L(TentC, Stash));
            links.Add(L(TentB, TentC));
            if (one)
            {
                links.Add(L(Sq, TentA, "normal", "vh"));
                links.Add(L(TentA, TentB));
                links.Add(L(TentA, Yard, "normal", "vh"));
                links.Add(L(TentC, Yard, "normal", "vh"));
                links.Add(L(Yard, Back));
            }
            else
            {
                links.Add(L(Sq, Yard, "normal", "vh"));
                links.Add(L(Yard, TentA));
                links.Add(L(Yard, TentB));
                links.Add(L(TentA, TentC));
                links.Add(L(TentB, Back));
            }

            bool w1 = wild == 1;
            st[Poison] = At(3, w1 ? 4 : 5, "clear", 1, Wild, "poison", "poison_thief", "poison_rat");
            st[Scrap] = At(w1 ? 3 : 4, 5, "clear", 1, Wild, "scrap", "scrap_thief", "scrap_rat");
            st[HeapA] = At(w1 ? 4 : 3, w1 ? 5 : 4, "clear", 2, Wild, "heap_a", "heap_thief", "heap_rat");
            st[HeapB] = At(4, 4, "clear", 2, Wild, "heap_b", "heap_thief", "heap_rat");
            st[HeapA]["special"] = "dogs_heap";
            if (w1) st[Scrap]["special"] = "dogs_scrap"; else st[Poison]["special"] = "dogs_poison";
            st[Ruin] = With(At(5, w1 ? 4 : 5, "clear", 3, Wild, "ruin", "scav_boss"), "boss", true);
            links.Add(L(Sq, w1 ? Scrap : Poison, "normal", "vh"));
            links.Add(L(Back, w1 ? Poison : HeapA));
            links.Add(L(HeapA, HeapB));
            links.Add(L(Poison, w1 ? HeapB : HeapA));
            links.Add(L(Scrap, w1 ? HeapA : HeapB));
            links.Add(L(Scrap, Poison));
            links.Add(L(w1 ? HeapB : Scrap, Ruin));
            links.Add(L("X0", w1 ? Poison : HeapB));

            return new Row
            {
                { "id", "c" + homes + wild }, { "log_name", "居民区" + homes + "危险地带" + wild }, { "entry_exit", true }, { "shortcut_after", "boss" }, { "specials", 1 },
                { "stations", st }, { "links", links }, { "entries", new[] { P(0, 3) } }, { "exits", new[] { X(w1 ? 2 : 5, 4, "household") } },
            };
        }


        private static Row At(int col, int row, string kind, int danger, string zone, string name, params string[] groups)
        {
            return new Row { { "col", col }, { "row", row }, { "kind", kind }, { "danger", danger }, { "rooms", groups }, { "zone", zone }, { "name", "nightrun.camp.room_" + name } };
        }



        private static Row G(string slug, string name, params Layout[] all) { return Group(name, "scav-" + slug, all); }

        private static Layout Home(string[] rows, params int[][] patrols) { return Scatter(Drawn(HomeLegend, rows).Private().Patrols(patrols)); }


        private static Layout[] Twin(params Layout[] all)
        {
            var twice = new List<Layout>();
            foreach (Layout l in all)
            {
                var map = (string[])l["map"];
                int low = map.Length - 1;
                var f = new Layout(l);
                f["map"] = Flipped(map);
                if (l.ContainsKey("patrols")) f.Patrols(Array.ConvertAll((int[][])l["patrols"], r => Walk(r[0], low - r[1], r[2], low - r[3])));
                if (l.ContainsKey("guard_at")) { var at = (int[])l["guard_at"]; f["guard_at"] = P(at[0], low - at[1]); }
                twice.Add(l);
                twice.Add(l.ContainsKey("spots") ? Scatter(f) : f);
            }
            return twice.ToArray();
        }





        private static Layout Scatter(Layout l)
        {
            var map = (string[])l["map"];
            var patrols = l.ContainsKey("patrols") ? (int[][])l["patrols"] : new int[0][];
            var used = new HashSet<string>();
            Func<int, int, string> cell = (x, y) => x + "," + y;
            foreach (int[] r in patrols)
                for (int x = Math.Min(r[0], r[2]); x <= Math.Max(r[0], r[2]); x++)
                    for (int y = Math.Min(r[1], r[3]); y <= Math.Max(r[1], r[3]); y++) used.Add(cell(x, y));
            int[] door = null;
            var who = new List<int[]>();
            for (int y = 0; y < map.Length; y++)
                for (int x = 0; x < map[y].Length; x++)
                    if (Meaning(map[y][x])[0] == '-') { used.Add(cell(x, y)); used.Add(cell(x + 1, y)); }
                    else if (map[y][x] == 'P') door = P(x, y);
                    else if ("stk".IndexOf(map[y][x]) >= 0) who.Add(P(x, y));
            Func<int, int, int> away = (x, y) => Math.Abs(x - door[0]) + Math.Abs(y - door[1]);
            Func<int, int, string> can = (x, y) => away(x, y) >= 9 ? "lw" : "l";
            var people = new List<Row>();
            foreach (int[] at in who)
            {
                var also = new List<Row>();
                for (int far = 2; far <= 4 && also.Count < 2; far++)
                    for (int i = 0; i < 4 && also.Count < 2; i++)
                    {

                        int x = at[0] + (i == 0 ? far - 1 : i == 1 ? 1 - far : i == 2 ? far : 0), y = at[1] + (i == 0 ? -1 : i == 1 ? 1 : i == 2 ? 0 : far);
                        if (y < 0 || y >= map.Length || x < 0 || x >= map[y].Length || map[y][x] != '.' || away(x, y) < 7 || !used.Add(cell(x, y))) continue;
                        also.Add(At(x, y, x * 2 > map[y].Length ? (y > door[1] ? "up" : "down") : "right", can(x, y)));
                    }
                bool walks = Array.Exists(patrols, r => r[0] == at[0] && r[1] == at[1]);
                people.Add(Who(at[0], at[1], (walks ? "p" : "") + can(at[0], at[1]), also.ToArray()));
            }
            return people.Count > 0 ? l.Spots(people.ToArray()) : l;
        }


        private static readonly string[] WildThieves = { "thief", "thief_knife" };


        private static Layout Thieves(string[] rows) { return Scatter((Layout)With(Drawn(WildLegend, Without(rows, "ro")), "extras", WildThieves)); }

        private static Layout Rats(string[] rows) { return (Layout)With(Drawn(WildLegend, Without(rows, "tk"), RatsFromHoles), "extras", "rat"); }

        private const int RatsFromHoles = 3;


        private static Layout Dogs(string[] rows)
        {
            Layout l = Drawn(WildLegend, rows);
            int y = Array.FindIndex(rows, r => r.IndexOf('*') >= 0);
            l["guard_at"] = P(rows[y].IndexOf('*'), y);
            l["extras"] = OwnCampWild.Dog;
            return l;
        }

        private static string[] Without(string[] rows, string letters)
        {
            return Array.ConvertAll(rows, r => { foreach (char c in letters) r = r.Replace(c, '.'); return r; });
        }




        private static Row Legend()
        {
            var all = new Row();
            for (int i = 0; i < Tables.Length; i++)
                foreach (KeyValuePair<char, string> s in Tables[i])
                {
                    string id = s.Value.Substring(1);
                    if (s.Value[0] != '@') all[Moved(i, s.Key).ToString()] = s.Value[0] == '-' ? "nightrun:camp_" + id : s.Value[0] == '!' ? "nightrun." + id : "nightrun:" + id;
                }
            return all;
        }

        private const int First = 0x4E00, Span = 0x100;
        private static char Moved(int table, char c) { return (char)(First + table * Span + c); }

        private static string Meaning(char c) { return c < First ? " " : Tables[(c - First) / Span][(char)((c - First) % Span)]; }


        private static Layout Drawn(Dictionary<char, string> legend, string[] rows, int holes = 0)
        {
            int table = Array.IndexOf(Tables, legend);
            var people = new Dictionary<string, List<int[]>>();
            var map = new string[rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                char[] line = rows[y].ToCharArray();
                for (int x = 0; x < line.Length; x++)
                {
                    string what;
                    if (!legend.TryGetValue(line[x], out what)) continue;
                    if (what[0] != '@') { line[x] = Moved(table, line[x]); continue; }
                    List<int[]> at;
                    if (!people.TryGetValue(what.Substring(1), out at)) people[what.Substring(1)] = at = new List<int[]>();
                    at.Add(P(x, y));
                    line[x] = '.';
                }
                map[y] = new string(line);
            }
            Layout l = Room(holes, map);
            if (people.Count == 0) return l;
            var stand = new Row();
            foreach (KeyValuePair<string, List<int[]>> p in people) stand[p.Key] = p.Value.ToArray();
            l["people_at"] = stand;
            return l;
        }


        private static readonly Dictionary<char, string> SquareLegend = new Dictionary<char, string>
        {
            { 'T', "-stall" }, { 'K', "-locker" }, { 'X', "-crates" }, { 'c', "-counter_tin" }, { 'u', "-counter_cloth" }, { 'F', "-locker_down" }, { 'f', "-barrel_fire" },
            { 'd', "-water_barrel" }, { 'l', "-spool_table" }, { 'q', "-parts_crate" }, { 'z', "-seat_crate" },
            { '1', "-sign" }, { '2', "-chair" }, { '3', "-lamp_post" }, { '7', "-rug_red" }, { '8', "-rug_ochre" }, { '9', "-pallet" }, { 'R', "@regulars" }, { 'V', "@vendor" }, { 'W', "@barter" },
        };

        private static readonly string[] SquareOne =
        {
            "KX.1.....3..d",
            ".9.....c8..9.",
            ".h.......VTTh",
            "......R...7..",
            "P...Rf2......",
            "....z7z......",
            ".2l..R...quWh",
            ".7.h......8..",
            ".........FV..",
            "...........3.",
        };

        private static readonly string[] SquareTwo =
        {
            "d..3.1.....XK",
            ".9.........9.",
            ".h..quW......",
            ".....8....R..",
            "P.....2f.....",
            "...R..z7z....",
            "........R...h",
            ".h...VTT..l2.",
            "......8...7..",
            ".3..FV.....h.",
        };

        private static readonly Dictionary<char, string> HomeLegend = new Dictionary<char, string>
        {
            { 'p', "-partition" }, { 'K', "-wardrobe" }, { 'Z', "-bed" }, { 'Y', "-bed_floor" }, { 'a', "-dresser" }, { 'i', "-can_shelf" }, { 'v', "-water_jar" }, { 'x', "-wash_stand" },
            { 'm', "-suitcases" }, { 'J', "-stool" }, { 'H', "-laundry" }, { 'G', "-stove" }, { 'd', "-water_barrel" },
            { '4', "-cushion" }, { '5', "-boots" }, { '6', "-bear" }, { '7', "-clothesline" }, { '8', "-plant" }, { '9', "-lantern" }, { '0', "-books" },
            { 'N', "!camp_keeper" }, { 'Q', "?camp_big_box" },
        };

        private static readonly string[] TentOne =
        {
            "K.....iZZ.v",
            "..5...p...6",
            "..a...p.N..",
            "P........4.",
            "......p...E",
            "...0..p....",
            "..H..s..h.a",
            "C.8........",
        };

        private static readonly string[] TentTwo =
        {
            "m.YY...a.v.",
            "5......N.i.",
            "...ppp...9.",
            "P.........E",
            "...ppp.....",
            ".H......4s.",
            "....G...h..",
            "8..0......C",
        };

        private static readonly string[] TentThree =
        {
            "...K...aZZ.",
            ".4.....N...",
            "....p.....6",
            "P...p.....E",
            "....p......",
            "..i....4...",
            "..m..s..h..",
            "...v..8..JC",
        };

        private static readonly string[] OwnerOne =
        {
            "K.iZZ....Q.",
            "..5...p....",
            "..4...p..N.",
            "P.........E",
            "......p....",
            "..a...p..9.",
            ".G..s...h.v",
            "C....H.J...",
        };

        private static readonly string[] OwnerTwo =
        {
            "v..K....Q.m",
            "0..........",
            "...pp..N...",
            "P.....i...E",
            "...pp......",
            ".5.....4...",
            "..ZZ..s.h..",
            "H...8....Ca",
        };

        private static readonly string[] YardOne =
        {
            "d..7.p..7..x",
            "............",
            "...H...s...J",
            "P..........E",
            "...7...7....",
            ".........sm.",
            "..H.....h...",
            "v.8.x......C",
        };

        private static readonly string[] YardTwo =
        {
            "..x.p..7...d",
            "....7.......",
            "........s...",
            "P....H.....E",
            "...7...J....",
            ".........s..",
            ".v......h..m",
            "C...7....6.x",
        };

        private static readonly string[] AlleyOne =
        {
            "....h.........",
            "......s.......",
            "P...#....#...E",
            "....#....#....",
            ".......s......",
            "..h.......h...",
        };

        private static readonly string[] AlleyTwo =
        {
            ".......h......",
            "..h.......s...",
            "P....##......E",
            ".........#....",
            "........s#....",
            "...h.......h..",
        };

        private static readonly Dictionary<char, string> WildLegend = new Dictionary<char, string>
        {
            { '~', "-poison" }, { '^', "-scrap" }, { 'O', "-heap" }, { '*', "-machine" }, { 'U', "-pipe" }, { 'I', "-shelf_down" }, { '&', "-slab" }, { '@', "-dumpster" },
            { '|', "-shell" }, { '%', "-tank" }, { '+', "-concrete" }, { '=', "-rubble_wall" }, { '-', "-tin_panel" }, { '_', "-sandbags" }, { '$', "-engine" }, { ':', "-tyres" },
            { ';', "-oil_drum" }, { '?', "-valve" }, { '1', "-warning" }, { '2', "-stones" }, { '3', "-rebar" }, { '4', "-cable" }, { 'n', "!wild_dog" },
        };

        private static readonly string[] PoisonOne =
        {
            "%..~~;UU...|",
            "...~..1..2..",
            ".-....~~o...",
            "P....+.~t.r.",
            "?.........o.",
            "..~~~._...k.",
            "...~....~~..",
            ";.4...tr~..C",
        };

        private static readonly string[] PoisonTwo =
        {
            "...~~....?..",
            ".;..~..=....",
            "..1...~.k...",
            "P..+..~~..ro",
            "......~.....",
            ".-.....t..k.",
            "...~~..&&.r.",
            "|..~..o.~~.C",
        };

        private static readonly string[] ScrapOne =
        {
            "|...^..$..^.",
            "..^.....t...",
            "...=..^....o",
            "P...^.:...r.",
            "..$....^.k..",
            ".^..-......^",
            "....o^..t...",
            "%..^.4..r..C",
        };

        private static readonly string[] ScrapTwo =
        {
            "..^...II....",
            "$....^....^.",
            "...^....k..o",
            "P....:.^...r",
            "..-.^....t..",
            ".......=..^.",
            "^..$.^..r.k.",
            ".|.2..o....C",
        };

        private static readonly string[] HeapOne =
        {
            "@@....O...$.",
            "...O.....t..",
            ".1...:...o..",
            "P...O...O.r.",
            "......O..-..",
            "..=....2.k..",
            ".....O..II..",
            "4..o..t.r..C",
        };

        private static readonly string[] HeapTwo =
        {
            "..O....=....",
            "....O....k..",
            ".$.....O..o.",
            "P....O....r.",
            "..:.....O...",
            "....O..t..2.",
            ".@@...r..O..",
            "%..o....k..C",
        };


        private static readonly string[] DogsHeap =
        {
            "@@..O.......",
            ".......n..:.",
            "..-.O..n....",
            "P....O...*n.",
            ".......n....",
            "..=.O....n..",
            ".1..........",
            ".$..O.....%.",
        };

        private static readonly string[] DogsScrap =
        {
            "|..^....$...",
            ".......n...^",
            "..=.^..n....",
            "P........*n.",
            "...^...n....",
            "..:......n..",
            ".^..^.....^.",
            "....-...^..%",
        };

        private static readonly string[] DogsPoison =
        {
            "%..~~...;...",
            ".1.~...n....",
            ".-.....n...~",
            "P........*n.",
            "...+...n....",
            "..~~.....n..",
            "...~......~.",
            "?...=....~~|",
        };

        private static readonly Dictionary<char, string>[] Tables = { SquareLegend, HomeLegend, WildLegend };




        private static readonly Layout[] StashRooms =
        {





            Room(0,
                "################",
                "#..........#.C.#",
                "#.....s....L...#",
                "#..........#####",
                "P......h.......#",
                "#..........#####",
                "#....s.....D.M.#",
                "#..........#...#",
                "################").Private()
                .Patrols(new[] { 6, 2, 10, 2 })
                .Spots(Who(6, 2, "plw", At(5, 1, "right", "plw", 9, 1), At(9, 3, "left", "lw")),
                       Who(5, 6, "lw", At(8, 7, "left", "plw", 8, 5), At(9, 6, "left", "lw"))),




            Room(0,
                "################",
                "#.......#......#",
                "#.......L...M..#",
                "P.......#......#",
                "#.......###..###",
                "#..h..........s#",
                "#.........s....#",
                "################").Private()
                .Spots(Who(14, 5, "lw", At(13, 6, "left", "lw"), At(12, 5, "up", "lw")),
                       Who(10, 6, "lw", At(7, 6, "right", "plw", 11, 6), At(9, 5, "right", "lw"))),

            Room(0,
                "################",
                "#.C.#..........#",
                "#...L....s.....#",
                "#####..........#",
                "P......h...#####",
                "#..........D.M.#",
                "#......s...#...#",
                "################").Private()
                .Patrols(new[] { 9, 2, 9, 6 })
                .Spots(Who(9, 2, "plw", At(13, 1, "left", "plw", 7, 1), At(10, 3, "down", "lw")),
                       Who(7, 6, "lw", At(10, 6, "left", "lw"), At(5, 5, "right", "lw"))),
        };






        private static readonly Layout[] BossRooms =
        {

            Room(0,
                "................",
                "...hb..........C",
                "......hb........",
                "P.........B.....",
                "......hb.......C",
                "...hb...........",
                "................",
                "...............C")

                .Budget(Cells(0, false, 4, 1, 7, 2, 7, 4, 4, 5, 9, 1, 9, 5, 5, 3, 12, 3)),

            Room(0,
                "................",
                "...h.hb.##.....C",
                "........#.......",
                "P.......hb......",
                "..h.....#....B.C",
                "....hb..##......",
                "...h............",
                "......hb.......C")
                .Budget(Cells(0, false, 6, 1, 9, 3, 5, 5, 7, 7, 4, 1, 4, 6, 3, 4, 11, 2, 11, 6)),
        };



        private static readonly Row[] Corridors =
        {

            new Row
            {
                { "slug", "scav-corridor-1" }, { "name", "过道 1" },
                { "map", new[]
                {
                    ".....#........",
                    "..h..#....h...",
                    "P............E",
                    "........#.....",
                    "...C....#.....",
                } },
                { "sneak", new[] { Walk(11, 0, 11, 4), Walk(6, 0, 9, 0), Walk(12, 3, 9, 3) } },
                { "fight", new[] { At(11, 1), At(6, 1), At(9, 4) } },
                { "talk", new[] { At(4, 2), At(5, 3) } },
                { "pass", At(7, 0) },
            },

            new Row
            {
                { "slug", "scav-corridor-2" }, { "name", "过道 2" },
                { "map", new[]
                {
                    "   ........   ",
                    "  ...h..#.... ",
                    "P............E",
                    " ....#..h...  ",
                    "  ..........  ",
                } },
                { "sneak", new[] { Walk(10, 0, 10, 4), Walk(9, 1, 12, 1), Walk(7, 4, 11, 4) } },
                { "fight", new[] { At(9, 3), At(6, 1), At(9, 1) } },
                { "talk", new[] { At(4, 2), At(3, 3) } },
                { "pass", At(6, 0) },
            },

            new Row
            {
                { "slug", "scav-corridor-3" }, { "name", "过道 3" },
                { "map", new[]
                {
                    "......#........",
                    "..h...#...C....",
                    "P.............E",
                    "...........h...",
                    "....#..........",
                } },
                { "sneak", new[] { Walk(8, 0, 8, 4), Walk(12, 4, 12, 0), Walk(13, 1, 13, 3) } },
                { "fight", new[] { At(12, 3), At(7, 1), At(11, 1) } },
                { "talk", new[] { At(4, 2), At(5, 1) } },
                { "pass", At(9, 4) },
            },
        };





        private static Row Loot()
        {
            return new Row
            {

                { "common", Weights("cup_noodle", 8, "galaxy_blend", 10, "processed_meat", 10, "energy_drink", 6, "nutrifruit", 4, "hemostatic_bandage_item", 10, "topical_bandage_item", 8, "bandage_item", 2, "water_filter", 8, "smelling_salt", 4, "scratcher", 4,
                    "nightrun.water_bottle", 10, "water_ration_small", 4, "nightrun.loot_used_casing", 6) },

                { "good", Weights("screwdriver", 6, "wire_cutter", 8, "crowbar", 8, "flashlight", 6, "welder", 6, "rubbing_alcohol", 8, "kotton_fiber", 6, "kotton_fabric", 8, "salve", 8, "packet_red_cigarette", 6, "nudka", 5, "nutrifruit_seed", 6, "full_water_purification_tablet_box", 8, "nightrun.lining", 6,
                    "common_medical", 6, "blood_bag", 6, "tilapia_skin_graft", 4, "hatchet", 4, "kitchen_knife", 4, "box_cutter", 2, "nightrun.quick_sheath", 4, "nightrun.tp_lining", 2) },



                { "hot", Weights("aquascan", 22, "surgery_tool", 22, "portable_water_purifier", 18, "metal_scanner", 18, "uv_filter", 23, "blue_blood_bag", 18, "black_injector", 6, "nightrun.tp_gun", 6, "rare_electronic", 5) },
                { "jackpot", Weights("water_filter_adv", 1) },
                { "per_box", "config:LootPerBoxScav" }, { "tier_basis", "config:LootTierBasis" }, { "junk_pct", "config:LootJunkScav" }, { "core_hot", "config:CoreHotScav" }, { "boss_hot", "config:BossHotScav" },
                { "normal_tier_pct", "config:LootNormalTierPctScav" }, { "boss_box_less", "config:BossBoxLessScav" },
                { "classes", new Row
                    {
                        { "medical", Goods("nightrun.term.goods_medical", "hemostatic_bandage_item", "topical_bandage_item", "smelling_salt", "rubbing_alcohol", "salve", "common_medical", "surgery_tool", "blue_blood_bag", "black_injector", "blood_bag", "tilapia_skin_graft") },
                        { "household", Goods("nightrun.term.goods_household", "water_filter", "kitchen_knife", "box_cutter", "aquascan", "portable_water_purifier", "water_filter_adv") },
                    }
                },
            };
        }





        private static Row WildLoot()
        {
            return new Row
            {
                { "common", Weights("gun_part", 24, "wire", 14, "common_ore", 12, "nuts_metal", 10, "printer_plastic", 8, "scrap_metal", 2, "nightrun.water_bottle", 8, "galaxy_blend", 6, "hemostatic_bandage_item", 4, "nightrun.loot_used_casing", 6) },
                { "good", Weights("metal_ingot", 22, "common_electronic", 14, "welder", 16, "crowbar", 12, "kotton_fabric", 17, "rare_ore", 5, "turbo_booster", 6, "wire_cutter", 8, "screwdriver", 6, "system_module_corrupt", 5, "hatchet", 4,
                    "nightrun.lining", 6, "nightrun.quick_sheath", 4, "nightrun.tp_lining", 2) },
                { "hot", Weights("metal_scanner", 27, "current_converter", 27, "advanced_flux_agent", 27, "module_bay_expansion_kit", 18, "furnace_module_blast", 17, "module_extractor", 11, "nightrun.tp_gun", 6, "rare_electronic", 5) },
                { "jackpot", Weights("turbo_booster_adv", 1) },
            };
        }
    }
}
