using static NightRun.Rules.Placements;

namespace NightRun.Rules
{










    public static class CartelStash
    {






        public static readonly RoomLayout[] Retired =
        {


            new RoomLayout(0,
                "################",
                "#.........#..y.#",
                "#.....y...#...C#",
                "#.........#....#",
                "P....h....Z....E",
                "#.........#....#",
                "#######.###....#",
                "#S........#.hq.#",
                "################") { Private = true, Fold = true }
                .WithChains(
                    new ChainBatch(
                        ChainMember.Watcher(13, 1, 13, 1, 13, 7, Dir.Up),
                        ChainMember.Post(13, 7, 13, 7, Dir.Left)),
                    new ChainBatch(
                        ChainMember.Watcher(13, 1, 13, 1, 13, 7, Dir.Left),
                        ChainMember.Post(13, 7, 13, 7, Dir.Left),
                        ChainMember.Checker(6, 2, 6, 2, new[] { 6, 1, 9, 1, 9, 3, 6, 3 })))
                .With(Who(13, 1, L, At(12, 2, Dir.Left, L), At(11, 1, Dir.Down, L)), Who(6, 2, L | W, At(7, 3, Dir.Up, L | W), At(4, 1, Dir.Right, L | W)), Who(13, 7, L)),


            new RoomLayout(0,
                "###############",
                "P...........y.#",
                "#.......1....C#",
                "#....y........#",
                "###########...#",
                "#.............#",
                "#...........y.#",
                "#...###########",
                "#.............E",
                "#........y....#",
                "###############") { Private = true, Fold = true }
                .WithChains(
                    new ChainBatch(
                        ChainMember.Watcher(12, 6, 12, 6, 12, 1, Dir.Down),
                        ChainMember.Post(12, 1, 12, 1, Dir.Left),
                        ChainMember.Post(9, 9, 9, 9, Dir.Down)),
                    new ChainBatch(
                        ChainMember.Watcher(12, 6, 12, 6, 12, 1, Dir.Left),
                        ChainMember.Post(12, 1, 12, 1, Dir.Down),
                        ChainMember.Post(9, 9, 9, 9, Dir.Left)))
                .With(Who(12, 1, L, At(10, 1, Dir.Left, L), At(9, 3, Dir.Down, L)), Who(5, 3, L | W, At(7, 2, Dir.Down, L | W), At(3, 2, Dir.Right, L | W)),
                      Who(12, 6, L | W, At(10, 5, Dir.Left, L | W), At(8, 6, Dir.Left, L | W)), Who(9, 9, L, At(6, 9, Dir.Right, L), At(11, 8, Dir.Left, L))),
        };


        private static readonly RoomLayout SneakHall =
            new RoomLayout(0,
                "##############",
                "#.....y......#",
                "#..h.....h...#",
                "P............E",
                "#.C..1....hq.#",
                "#........y...#",
                "##############") { Private = true }
                .WithChains(
                    new ChainBatch(
                        ChainMember.Watcher(6, 1, 6, 1, 9, 5, Dir.Up),
                        ChainMember.Post(9, 5, 9, 5, Dir.Left)),
                    new ChainBatch(
                        ChainMember.Watcher(9, 5, 9, 5, 6, 1, Dir.Down),
                        ChainMember.Post(6, 1, 6, 1, Dir.Down)))
                .With(Who(6, 1, L | W, At(8, 1, Dir.Down, L | W), At(4, 1, Dir.Right, L | W)), Who(11, 4, L), Who(9, 5, L | W, At(7, 5, Dir.Up, L | W), At(11, 5, Dir.Left, L | W)));



        private static readonly RoomLayout SneakOpen =
            new RoomLayout(0,
                "################",
                "#.....h.....y..#",
                "#..........h...#",
                "P.....1........E",
                "#.Ch...........#",
                "#.......y....q.#",
                "################") { Private = true }
                .WithChains(
                    new ChainBatch(
                        ChainMember.Watcher(12, 1, 12, 1, 13, 5, Dir.Up),
                        ChainMember.Post(13, 5, 13, 5, Dir.Left)),
                    new ChainBatch(
                        ChainMember.Watcher(8, 5, 8, 5, 13, 5, Dir.Up),
                        ChainMember.Post(13, 5, 13, 5, Dir.Left),
                        ChainMember.Post(12, 1, 12, 1, Dir.Left)))
                .With(Who(12, 1, L, At(10, 1, Dir.Down, L)), Who(8, 5, L | W, At(9, 4, Dir.Up, L | W), At(6, 5, Dir.Right, L | W)), Who(13, 5, L));




        private static readonly RoomLayout SneakCloset =
            new RoomLayout(0,
                "################",
                "#.....y.1.#..C.#",
                "#.........Z....#",
                "#..h......######",
                "P..........y...#",
                "#.S.....h......E",
                "#...........q..#",
                "################") { Private = true }
                .WithChains(
                    new ChainBatch(
                        ChainMember.Watcher(6, 1, 6, 1, 11, 4, Dir.Left),
                        ChainMember.Post(11, 4, 11, 4, Dir.Down)),
                    new ChainBatch(
                        ChainMember.Watcher(12, 6, 12, 6, 11, 4, Dir.Right),
                        ChainMember.Post(11, 4, 11, 4, Dir.Left)))
                .With(Who(6, 1, L | W, At(5, 2, Dir.Right, L | W), At(7, 1, Dir.Down, L | W)), Who(11, 4, L, At(10, 4, Dir.Down, L)), Who(12, 6, L));






        internal static readonly RoomLayout[] Sneak = { SneakOpen, SneakCloset, SneakHall };

        internal static readonly RoomLayout[] Core =
        {


            new RoomLayout(0,
                "###################",
                "#.................#",
                "#.....y.....y.....#",
                "P..h..............#",
                "#.........y.......#",
                "################..#",
                "#.................#",
                "#.M....1.....y....#",
                "#............2....#",
                "###################") { Private = true, Fold = true }
                .WithChains(
                    new ChainBatch(
                        ChainMember.Watcher(6, 2, 6, 2, 10, 4, Dir.Up),
                        ChainMember.Post(10, 4, 10, 4, Dir.Down),
                        ChainMember.Checker(12, 2, 12, 2, new[] { 8, 2, 12, 2, 12, 3, 8, 3 }, new Pos(10, 4)),
                        ChainMember.Post(13, 7, 13, 7, Dir.Down)),
                    new ChainBatch(
                        ChainMember.Watcher(6, 2, 6, 2, 10, 4, Dir.Down),
                        ChainMember.Post(10, 4, 10, 4, Dir.Down),
                        ChainMember.Post(12, 2, 12, 2, Dir.Up),
                        ChainMember.Post(13, 7, 13, 7, Dir.Down)))
                .With(Who(6, 2, L, At(7, 1, Dir.Down, L), At(5, 4, Dir.Right, L)), Who(12, 2, L | W, At(14, 1, Dir.Down, L | W)),
                      Who(10, 4, L, At(11, 4, Dir.Left, L), At(8, 4, Dir.Right, L)), Who(13, 7, L, At(11, 6, Dir.Down, L), At(15, 7, Dir.Left, L))),


            new RoomLayout(0,
                "#################",
                "#.M.........3...#",
                "#..........y....#",
                "#...............#",
                "#############...#",
                "#.......y.......#",
                "#...h...........#",
                "P.........y.....#",
                "#...............#",
                "#################") { Private = true, Fold = true }
                .WithChains(
                    new ChainBatch(
                        ChainMember.Watcher(8, 5, 8, 5, 10, 7, Dir.Up),
                        ChainMember.Post(10, 7, 10, 7, Dir.Down),
                        ChainMember.Checker(11, 2, 11, 2, new[] { 9, 2, 13, 2, 13, 3, 9, 3 })),
                    new ChainBatch(
                        ChainMember.Watcher(10, 7, 10, 7, 8, 5, Dir.Down),
                        ChainMember.Post(8, 5, 8, 5, Dir.Up),
                        ChainMember.Post(11, 2, 11, 2, Dir.Up)))
                .With(Who(8, 5, L, At(6, 5, Dir.Right, L), At(9, 6, Dir.Up, L)), Who(10, 7, L, At(12, 7, Dir.Left, L), At(11, 8, Dir.Up, L)), Who(11, 2, L | W, At(9, 3, Dir.Up, L | W))),
        };









        internal static readonly RoomLayout[] Boss =
        {

            new RoomLayout(0, LedgerMap).Budget(RoomBudget.Spots(0, true, 1, 1, 8, 1, 15, 5, 8, 5, 14, 9, 3, 1, 9, 0, 9, 4, 13, 6, 13, 9)),
            new RoomLayout(0, Flip(LedgerMap)).Budget(RoomBudget.Spots(11, true, 1, 1, 8, 1, 15, 5, 8, 5, 14, 9, 3, 1, 9, 0, 9, 4, 13, 6, 13, 9)),
        };

        private static string[] LedgerMap
        {
            get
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
        }

        private static string[] Flip(string[] map)
        {
            var rows = (string[])map.Clone();
            System.Array.Reverse(rows);
            return rows;
        }


        public static readonly RoomLayout DevHood = new RoomLayout(0,
            "#############",
            "#....y......#",
            "#...........#",
            "P.....1.....E",
            "#.......y...#",
            "#...........#",
            "#############") { Private = true };

        public static readonly RoomLayout DevShutter = new RoomLayout(0,
            "#############",
            "#.....#.....#",
            "#.....#..y..#",
            "P.....Z.....E",
            "#.....#.....#",
            "#S....#.....#",
            "#############") { Private = true };

        public static readonly RoomLayout DevHoodSwitch = new RoomLayout(0,
            "#############",
            "#.....#.....#",
            "#..2..#..y..#",
            "P.....Z.....E",
            "#.....#.....#",
            "#....S#.....#",
            "#############") { Private = true };



        private static StationDef S(int col, float row, RoomKind kind, int danger, string group, bool core = false, bool side = false)
        {
            return new StationDef { Col = col, Row = row, Core = core, Side = side, Options = new[] { new StationOption(kind, danger, group) } };
        }


        private static StationDef AccountSlot(int col, int row)
        {
            return Sites.BossStation(col, row, 3 + Sites.BossExtraDanger, "cartel_boss");
        }

        private static LinkDef Ln(int a, int b, EdgeKind kind = EdgeKind.Normal) { return new LinkDef(a, b, kind); }
        private static LinkDef LP(int a, int b, LinkPath path, EdgeKind kind = EdgeKind.Normal, float mid = 0f) { return new LinkDef(a, b, kind, path, mid); }
        private static int En(int i) { return RouteNet.EntryRef(i); }
        private static int Ex(int j) { return RouteNet.ExitRef(j); }





        private static RouteMapDef[] Net()
        {
            return new[]
            {


                new RouteMapDef
                {
                    Id = "n1", Name = "装卸区", Net = true,
                    Stations = new[]
                    {
                        S(2, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(1, 3f, RoomKind.Sneak, 1, "sneak"),
                        S(1, 5f, RoomKind.Sneak, 1, "sneak"),
                        S(5, 3f, RoomKind.Sneak, 1, "sneak"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(3, 2f, RoomKind.Sneak, 2, "sneak"),
                        S(5, 4f, RoomKind.Sneak, 2, "sneak"),
                        S(4, 3f, RoomKind.Rest, 0, null),
                        AccountSlot(5, 5),
                    },
                    Entries = new[] { new NetPoint(2, 0), new NetPoint(0, 3), new NetPoint(6, 3) },
                    Exits = new[] { new ExitDef(4, 0, SiteLoot.ClassNarcotic), new ExitDef(0, 5, SiteLoot.ClassMedical) },
                    Links = new[]
                    {
                        Ln(En(0), 0), Ln(0, 1), Ln(Ex(0), 1), Ln(En(1), 2), Ln(2, 3), Ln(Ex(1), 3),
                        Ln(En(2), 4), LP(4, 1, LinkPath.VH), LP(0, 6, LinkPath.VH), Ln(6, 5),
                        Ln(2, 5, EdgeKind.Rubble), LP(5, 3, LinkPath.VH, EdgeKind.Known),
                        Ln(4, 8), Ln(8, 5), Ln(4, 7), Ln(7, 9),
                    },
                },


                new RouteMapDef
                {
                    Id = "n2", Name = "熬药间", Net = true,
                    Stations = new[]
                    {
                        S(1, 2f, RoomKind.Sneak, 1, "sneak"),
                        S(2, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(3, 4f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 4f, RoomKind.Sneak, 1, "sneak"),
                        S(5, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 2f, RoomKind.Fetch, 3, "core", core: true),
                        S(3, 2f, RoomKind.Rest, 0, null),
                        S(5, 3f, RoomKind.Sneak, 2, "sneak"),
                        S(2, 3f, RoomKind.Sneak, 2, "sneak"),
                        S(6, 3f, RoomKind.Sneak, 1, "sneak", side: true),
                        AccountSlot(1, 3),
                    },
                    Entries = new[] { new NetPoint(0, 2), new NetPoint(3, 5), new NetPoint(5, 0) },
                    Exits = new[] { new ExitDef(2, 0, SiteLoot.ClassMedical), new ExitDef(4, 5, SiteLoot.ClassNarcotic) },
                    Links = new[]
                    {
                        Ln(En(0), 0), LP(0, 1, LinkPath.VH), Ln(Ex(0), 1), Ln(En(1), 2), Ln(2, 3), Ln(Ex(1), 3),
                        Ln(En(2), 4), Ln(4, 1), Ln(0, 6), Ln(6, 5),
                        LP(4, 5, LinkPath.VH, EdgeKind.Rubble), Ln(5, 3, EdgeKind.Known),
                        LP(7, 3, LinkPath.VH), Ln(7, 9), LP(2, 8, LinkPath.HV), LP(8, 6, LinkPath.HV), Ln(8, 10),
                    },
                },
            };
        }




        public static SiteDef Site()
        {
            return new SiteDef
            {
                Id = Sites.CartelId,
                Maps = Net(),
                Groups = new[]
                {
                    new LayoutGroup { Key = "sneak", Name = "潜行", Slug = "cartel-sneak", Kind = RoomKind.Sneak, Danger = 2, Layouts = Sneak },
                    new LayoutGroup { Key = "core", Name = "核心·盗窃", Slug = "cartel-core", Kind = RoomKind.Fetch, Danger = 3, Core = true, Layouts = Core },
                    new LayoutGroup { Key = "cartel_boss", Name = "难关·账房", Slug = "cartel-boss", Kind = RoomKind.Clear, Danger = 3 + Sites.BossExtraDanger, Boss = true, Layouts = Boss },
                },
            };
        }
    }
}
