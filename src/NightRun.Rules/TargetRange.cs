using System.Collections.Generic;

namespace NightRun.Rules
{






    public static class TargetRange
    {
        public sealed class Entry
        {
            public string Name;
            public string Slug;
            public RoomLayout Layout;
        }

        private static RoomLayout Make(params string[] map) { return new RoomLayout(0, map) { Dummies = true }; }






        public static readonly RoomLayout OuterCorner = Make(
            "..........g.....",
            "..g.............",
            ".....g..........",
            "......#P....G...",
            "......#.........",
            "..g...#.........",
            "......#...hg....",
            "......#G........",
            "......#.........");




        public static readonly RoomLayout WallEnd = Make(
            "................",
            ".........g......",
            "................",
            ".......G.....g..",
            "..G...P######...",
            "................",
            "................",
            "..gh......g.....",
            "................");


        public static readonly RoomLayout Doorway = Make(
            ".......#........",
            "..g....#....G...",
            ".......#........",
            ".......#P..hg...",
            "................",
            "......G#.....g..",
            "...g...#........",
            ".......#........",
            ".......#........");


        public static readonly RoomLayout HalfCover = Make(
            "....g...........",
            "........g.......",
            "................",
            "................",
            "....Ph...G......",
            "................",
            ".......#hG......",
            ".g.....#........",
            ".......#.g......");

        public static readonly Entry[] All =
        {
            new Entry { Name = "外墙角", Slug = "range-outer", Layout = OuterCorner },
            new Entry { Name = "墙尽头", Slug = "range-wallend", Layout = WallEnd },
            new Entry { Name = "门边", Slug = "range-door", Layout = Doorway },
            new Entry { Name = "半掩体后", Slug = "range-half", Layout = HalfCover },
        };
    }


    public sealed class DummyBrain : IEnemyBrain
    {
        public static readonly DummyBrain Instance = new DummyBrain();

        public void Plan(Battle b, Unit u, HashSet<int> claimed)
        {
            Unit p = b.TargetFor(u);
            claimed.Add(b.Grid.Index(u.Pos));
            u.Intent = b.CanShoot(u, u.Pos, p.Pos)
                ? new Intent { Kind = IntentKind.Fire, Dest = u.Pos, TargetId = p.Id }
                : new Intent { Kind = IntentKind.None, Dest = u.Pos, TargetId = p.Id };
        }

        public void Act(Battle b, Unit u)
        {
            if (u.Intent.Kind == IntentKind.Fire) b.EnemyShoot(u);
        }
    }
}
