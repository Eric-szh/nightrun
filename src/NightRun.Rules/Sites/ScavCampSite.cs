using System;
using System.Collections.Generic;
using OwnCamp = NightRunBuiltIn.OwnCamp;

namespace NightRun.Rules
{




    internal static class ScavCampSite
    {
        internal const string Square = "square", Homes = "homes", Alley = "alley", Wild = "wild";

        internal static SiteZone[] Zones()
        {
            SiteZone square = SiteZone.Whole.Copy(), homes = SiteZone.Whole.Copy(), wild = SiteZone.Whole.Copy();
            square.Id = Square; square.NameKey = ""; square.Color = 0x8F8B84; square.Tiles = "nr_square";
            square.Spotted = square.Crowd = square.Lookout = square.Scarf = square.Alarm = square.Needs = false; square.ScarfAnytime = true;
            homes.Id = Homes; homes.NameKey = "nightrun.camp.zone_homes"; homes.Color = 0x529A97; homes.Tiles = "nr_tent";
            SiteZone alley = homes.Copy();
            alley.Id = Alley; alley.NameKey = ""; alley.Alarm = false;
            wild.Id = Wild; wild.NameKey = "nightrun.camp.zone_wild"; wild.Color = 0xC87145; wild.Tiles = "nr_ruin";
            wild.Spotted = wild.Deaths = wild.Lookout = wild.Alarm = false; wild.Swap = "tk"; wild.Table = Sites.WildLoot();
            return new[] { square, homes, alley, wild };
        }



        private const int Sq = OwnCamp.Square, TentA = OwnCamp.TentA, TentB = OwnCamp.TentB, TentC = OwnCamp.TentC, Yard = OwnCamp.Yard, Stash = OwnCamp.Stash, Back = OwnCamp.Back,
            Scrap = OwnCamp.Scrap, Poison = OwnCamp.Poison, HeapA = OwnCamp.HeapA, HeapB = OwnCamp.HeapB, Event = OwnCamp.EventStop, Ruin = OwnCamp.Ruin;

        internal static RouteMapDef[] Maps() { return new[] { Map(1, 1), Map(1, 2), Map(2, 1), Map(2, 2) }; }












        private static RouteMapDef Map(int homes, int wild)
        {
            var st = new StationDef[Ruin + 1];
            var links = new List<LinkDef> { new LinkDef(RouteNet.EntryRef(0), Sq), new LinkDef(Back, Event), new LinkDef(Sq, Back, EdgeKind.Known) };
            st[Sq] = At(1, 3, RoomKind.Clear, 1, Square, "square", "square");
            st[Sq].NeverBlocks = true; st[Sq].CardText = "nightrun.camp.card_square";
            st[Sq].People = new[] { new PeopleAsk { Group = "regulars", N = 0 }, new PeopleAsk { Group = "vendor", N = 1 }, new PeopleAsk { Group = "barter", N = 1 } };
            st[Back] = At(3, 3, RoomKind.Sneak, 1, Alley, "alley", "alley");
            st[Event] = new StationDef { Col = 4, Row = 3, Zone = Alley, Side = true, Events = true, Name = "nightrun.camp.room_event", Options = new[] { new StationOption(RoomKind.Stop, 0, null) } };

            bool one = homes == 1;
            st[TentA] = At(one ? 2 : 4, 1, RoomKind.Sneak, 1, Homes, "tent_a", "tent");
            st[TentB] = At(3, one ? 1 : 2, RoomKind.Sneak, 1, Homes, "tent_b", "tent_owner");
            st[TentC] = At(4, one ? 1 : 2, RoomKind.Sneak, 1, Homes, "tent_c", "tent");
            st[Yard] = At(3, one ? 2 : 1, RoomKind.Sneak, 1, Homes, "yard", "yard");
            st[Stash] = At(5, one ? 1 : 2, RoomKind.Fetch, 2, Homes, "stash", "stash");
            st[Stash].Vault = true;
            links.Add(new LinkDef(TentC, Stash));
            links.Add(new LinkDef(TentB, TentC));
            if (one)
            {
                links.Add(new LinkDef(Sq, TentA, EdgeKind.Normal, LinkPath.VH));
                links.Add(new LinkDef(TentA, TentB));
                links.Add(new LinkDef(TentA, Yard, EdgeKind.Normal, LinkPath.VH));
                links.Add(new LinkDef(TentC, Yard, EdgeKind.Normal, LinkPath.VH));
                links.Add(new LinkDef(Yard, Back));
            }
            else
            {
                links.Add(new LinkDef(Sq, Yard, EdgeKind.Normal, LinkPath.VH));
                links.Add(new LinkDef(Yard, TentA));
                links.Add(new LinkDef(Yard, TentB));
                links.Add(new LinkDef(TentA, TentC));
                links.Add(new LinkDef(TentB, Back));
            }

            bool w1 = wild == 1;
            st[Poison] = At(3, w1 ? 4 : 5, RoomKind.Clear, 1, Wild, "poison", "poison_thief", "poison_rat");
            st[Scrap] = At(w1 ? 3 : 4, 5, RoomKind.Clear, 1, Wild, "scrap", "scrap_thief", "scrap_rat");
            st[HeapA] = At(w1 ? 4 : 3, w1 ? 5 : 4, RoomKind.Clear, 2, Wild, "heap_a", "heap_thief", "heap_rat");
            st[HeapB] = At(4, 4, RoomKind.Clear, 2, Wild, "heap_b", "heap_thief", "heap_rat");
            st[HeapA].Special = "dogs_heap";
            if (w1) st[Scrap].Special = "dogs_scrap"; else st[Poison].Special = "dogs_poison";
            st[Ruin] = Sites.BossStation(5, w1 ? 4 : 5, 2 + Sites.BossExtraDanger, "scav_boss");
            st[Ruin].Zone = Wild; st[Ruin].Name = "nightrun.camp.room_ruin";
            links.Add(new LinkDef(Sq, w1 ? Scrap : Poison, EdgeKind.Normal, LinkPath.VH));
            links.Add(new LinkDef(Back, w1 ? Poison : HeapA));
            links.Add(new LinkDef(HeapA, HeapB));
            links.Add(new LinkDef(Poison, w1 ? HeapB : HeapA));
            links.Add(new LinkDef(Scrap, w1 ? HeapA : HeapB));
            links.Add(new LinkDef(Scrap, Poison));
            links.Add(new LinkDef(w1 ? HeapB : Scrap, Ruin));
            links.Add(new LinkDef(RouteNet.ExitRef(0), w1 ? Poison : HeapB));

            return new RouteMapDef
            {
                Id = "c" + homes + wild, Name = "居民区" + homes + "危险地带" + wild, Net = true, EntryExit = true, Goal = MapGoal.Boss, Specials = 1,
                Stations = st, Links = links.ToArray(),
                Entries = new[] { new NetPoint(0, 3) },
                Exits = new[] { new ExitDef(w1 ? 2 : 5, 4, SiteLoot.ClassHousehold) },
            };
        }

        private static StationDef At(int col, float row, RoomKind kind, int danger, string zone, string name, params string[] groups)
        {
            return new StationDef { Col = col, Row = row, Zone = zone, Name = "nightrun.camp.room_" + name, Options = Array.ConvertAll(groups, g => new StationOption(kind, danger, g)) };
        }



        internal static LayoutGroup[] Groups()
        {
            string dog = ModFoes.CharFor("nightrun.wild_dog").ToString();
            return new[]
            {
                G("square", "广场", RoomKind.Clear, 1, Room(SquareLegend, SquareOne), Room(SquareLegend, SquareTwo)),
                G("tent", "帐篷", RoomKind.Sneak, 1, Home(TentOne, R(8, 2, 8, 5)), Home(TentTwo, R(7, 1, 4, 1)), Home(TentThree, R(7, 1, 7, 4), R(5, 6, 5, 4))),
                G("tent_owner", "箱主的帐篷", RoomKind.Sneak, 1, Twin(Home(OwnerOne, R(9, 2, 9, 5)), Home(OwnerTwo, R(7, 2, 7, 5)))),
                G("yard", "晾衣场", RoomKind.Sneak, 1, Twin(Home(YardOne, R(7, 2, 10, 2), R(9, 5, 6, 5)), Home(YardTwo, R(9, 5, 6, 5)))),
                G("alley", "后巷", RoomKind.Sneak, 1, Twin(Home(AlleyOne, R(6, 1, 11, 1), R(7, 4, 3, 4)), Home(AlleyTwo, R(10, 1, 5, 1), R(8, 4, 5, 4)))),
                G("stash", "私藏间", RoomKind.Fetch, 2, ScavCamp.Stash),
                G("poison_thief", "毒水坑·小偷", RoomKind.Clear, 1, Twin(Thieves(PoisonOne), Thieves(PoisonTwo))),
                G("poison_rat", "毒水坑·老鼠", RoomKind.Clear, 1, Twin(Rats(PoisonOne), Rats(PoisonTwo))),
                G("scrap_thief", "废料堆·小偷", RoomKind.Clear, 1, Twin(Thieves(ScrapOne), Thieves(ScrapTwo))),
                G("scrap_rat", "废料堆·老鼠", RoomKind.Clear, 1, Twin(Rats(ScrapOne), Rats(ScrapTwo))),
                G("heap_thief", "垃圾山·小偷", RoomKind.Clear, 2, Twin(Thieves(HeapOne), Thieves(HeapTwo))),
                G("heap_rat", "垃圾山·老鼠", RoomKind.Clear, 2, Twin(Rats(HeapOne), Rats(HeapTwo))),
                G("dogs_heap", "狗窝·垃圾山", RoomKind.Clear, 2, Twin(Dogs(DogsHeap, dog))),
                G("dogs_scrap", "狗窝·废料堆", RoomKind.Clear, 1, Twin(Dogs(DogsScrap, dog))),
                G("dogs_poison", "狗窝·毒水坑", RoomKind.Clear, 1, Twin(Dogs(DogsPoison, dog))),
                new LayoutGroup { Key = "scav_boss", Name = "难关·对同伴下手的人", Slug = "scav-boss", Kind = RoomKind.Clear, Danger = 2 + Sites.BossExtraDanger, Boss = true, Layouts = ScavCamp.Boss },
            };
        }

        private static LayoutGroup G(string key, string name, RoomKind kind, int danger, params RoomLayout[] all)
        {
            return new LayoutGroup { Key = key, Name = name, Slug = "scav-" + key.Replace('_', '-'), Kind = kind, Danger = danger, Layouts = all };
        }

        private static int[] R(int x, int y, int x2, int y2) { return new[] { x, y, x2, y2 }; }

        private static RoomLayout Home(string[] rows, params int[][] patrols)
        {
            RoomLayout l = Room(HomeLegend, rows, 0, patrols);
            l.Private = true;
            return Spots(l);
        }


        private static RoomLayout[] Twin(params RoomLayout[] all)
        {
            var twice = new List<RoomLayout>();
            foreach (RoomLayout l in all)
            {
                int low = l.Map.Length - 1;
                Func<Pos, Pos> over = p => new Pos(p.X, low - p.Y);
                var f = new RoomLayout(l.Reinforcements, l.Patrols == null ? null : Array.ConvertAll(l.Patrols, r => R(r[0], low - r[1], r[2], low - r[3])), RoomLayout.Flipped(l.Map))
                {
                    Private = l.Private, Locals = l.Locals,
                    Ground = l.Ground == null ? null : Array.ConvertAll(l.Ground, g => new GroundSpot { Kind = g.Kind, Pos = over(g.Pos) }),
                    LockedBoxes = l.LockedBoxes == null ? null : Array.ConvertAll(l.LockedBoxes, b => new LayoutBox(over(b.At), b.Kind)),
                    GuardAt = l.GuardAt == null ? null : new[] { l.GuardAt[0], low - l.GuardAt[1] },
                };
                twice.Add(l);
                twice.Add(l.People != null ? Spots(f) : f);
            }
            return twice.ToArray();
        }





        private static RoomLayout Spots(RoomLayout l)
        {
            var used = new HashSet<Pos>();
            if (l.Ground != null) foreach (GroundSpot g in l.Ground) { used.Add(g.Pos); used.Add(new Pos(g.Pos.X + 1, g.Pos.Y)); }
            if (l.Patrols != null)
                foreach (int[] r in l.Patrols)
                    for (int x = Math.Min(r[0], r[2]); x <= Math.Max(r[0], r[2]); x++)
                        for (int y = Math.Min(r[1], r[3]); y <= Math.Max(r[1], r[3]); y++) used.Add(new Pos(x, y));
            Pos door = default(Pos);
            var who = new List<Pos>();
            for (int y = 0; y < l.Map.Length; y++)
                for (int x = 0; x < l.Map[y].Length; x++)
                    if (l.Map[y][x] == 'P') door = new Pos(x, y);
                    else if ("stk".IndexOf(l.Map[y][x]) >= 0) who.Add(new Pos(x, y));
            var people = new List<PersonSlots>();
            foreach (Pos at in who)
            {
                Func<Pos, int> away = p => Math.Abs(p.X - door.X) + Math.Abs(p.Y - door.Y);
                Func<Pos, TraitMask> can = p => away(p) >= 9 ? TraitMask.Look | TraitMask.Wander : TraitMask.Look;
                var spots = new List<PersonSpot> { new PersonSpot { Pos = at, Can = TraitMask.Patrol | can(at) } };
                for (int far = 2; far <= 4 && spots.Count < 3; far++)
                    for (int i = 0; i < 4 && spots.Count < 3; i++)
                    {

                        var c = i < 2 ? new Pos(at.X + (i == 0 ? far - 1 : 1 - far), at.Y + (i == 0 ? -1 : 1)) : new Pos(at.X + (i == 2 ? far : 0), at.Y + (i == 2 ? 0 : far));
                        if (c.Y < 0 || c.Y >= l.Map.Length || c.X < 0 || c.X >= l.Map[c.Y].Length || l.Map[c.Y][c.X] != '.' || away(c) < 7 || !used.Add(c)) continue;
                        spots.Add(new PersonSpot { Pos = c, Facing = c.X * 2 > l.Map[c.Y].Length ? (c.Y > door.Y ? Dir.Up : Dir.Down) : Dir.Right, Can = can(c) });
                    }
                people.Add(new PersonSlots { Origin = at, Spots = spots.ToArray() });
            }
            return people.Count > 0 ? l.With(people.ToArray()) : l;
        }


        private static RoomLayout Thieves(string[] rows)
        {
            RoomLayout l = Room(WildLegend, Without(rows, "ro"));
            l.Locals = "tk";
            return Spots(l);
        }

        private static RoomLayout Rats(string[] rows)
        {
            RoomLayout l = Room(WildLegend, Without(rows, "tk"), RatsFromHoles);
            l.Locals = "r";
            return l;
        }

        private const int RatsFromHoles = 3;

        private static RoomLayout Dogs(string[] rows, string dog)
        {
            RoomLayout l = Room(WildLegend, rows);
            GroundSpot machine = Array.Find(l.Ground, g => g.Kind == "nightrun:camp_machine");
            l.GuardAt = new[] { machine.Pos.X, machine.Pos.Y };
            l.Locals = dog;
            return l;
        }

        private static string[] Without(string[] rows, string letters)
        {
            return Array.ConvertAll(rows, r => { foreach (char c in letters) r = r.Replace(c, '.'); return r; });
        }


        private static RoomLayout Room(Dictionary<char, string> legend, string[] rows, int fromHoles = 0, int[][] patrols = null)
        {
            var ground = new List<GroundSpot>();
            var boxes = new List<LayoutBox>();
            var people = new Dictionary<string, List<Pos>>();
            string[] map = RoomLayout.Rewrite(rows, (ch, at) =>
            {
                string what;
                if (!legend.TryGetValue(ch, out what)) return ch;
                string id = what.Substring(1);
                switch (what[0])
                {
                    case '@': List<Pos> l; if (!people.TryGetValue(id, out l)) people[id] = l = new List<Pos>(); l.Add(at); return '.';
                    case '!': return ModFoes.CharFor("nightrun." + id);
                    case '?': boxes.Add(new LayoutBox(at, "nightrun:" + id)); return 'h';
                    default: ground.Add(new GroundSpot { Kind = "nightrun:camp_" + id, Pos = at }); return '.';
                }
            });
            var spots = new List<PeopleSpots>();
            foreach (KeyValuePair<string, List<Pos>> p in people) spots.Add(new PeopleSpots { Group = p.Key, At = p.Value.ToArray() });
            return new RoomLayout(fromHoles, patrols != null && patrols.Length > 0 ? patrols : null, map)
            {
                Ground = ground.Count > 0 ? ground.ToArray() : null,
                LockedBoxes = boxes.Count > 0 ? boxes.ToArray() : null,
                PeopleAt = spots.Count > 0 ? spots.ToArray() : null,
            };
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
    }
}
