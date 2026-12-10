using static NightRun.Rules.Placements;

namespace NightRun.Rules
{











    public static class ChainRooms
    {
        public static readonly RoomLayout Test = MakeTest();

        private static RoomLayout MakeTest()
        {
            var l = new RoomLayout(0,
                "################",
                "#.............C#",
                "#...t....t.....#",
                "P..............#",
                "#.....h........#",
                "#........t.t...#",
                "#.M............#",
                "################")
                .With(Who(4, 2, L), Who(9, 2, L), Who(9, 5, L), Who(11, 5, L));
            l.Chains = new[]
            {
                new ChainBatch(
                    ChainMember.Watcher(4, 2, 4, 2, 9, 2, Dir.Down),
                    ChainMember.Post(9, 2, 9, 2, Dir.Down),
                    ChainMember.Checker(9, 5, 9, 5, new[] { 9, 4, 9, 6, 13, 6, 13, 4 }, new Pos(11, 5)),
                    ChainMember.Post(11, 5, 11, 5, Dir.Down)),
                new ChainBatch(
                    ChainMember.Watcher(4, 2, 4, 2, 9, 2, Dir.Up),
                    ChainMember.Post(9, 2, 9, 2, Dir.Up),
                    ChainMember.Checker(9, 5, 12, 2, new[] { 8, 1, 8, 3, 12, 3, 12, 1 }, new Pos(9, 2)),
                    ChainMember.Post(11, 5, 11, 6, Dir.Left)),
            };
            return l;
        }
    }
}
