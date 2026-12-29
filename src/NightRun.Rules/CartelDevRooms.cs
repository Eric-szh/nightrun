using static NightRun.Rules.Placements;

namespace NightRun.Rules
{

    public static class CartelDevRooms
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
    }
}
