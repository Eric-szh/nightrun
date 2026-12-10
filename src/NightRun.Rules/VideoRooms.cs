namespace NightRun.Rules
{




    public static class VideoRooms
    {




        public static readonly RoomLayout Flank = new RoomLayout(0, new[]
        {
            "................",
            "................",
            "................",
            "................",
            "....P#hg........",
            ".....#..........",
            "................",
            "................",
            "................",
        });





        public static readonly RoomLayout Mg = new RoomLayout(0, new[]
        {
            "................",
            "................",
            "................",
            ".....gggg.......",
            "................",
            "................",
            "......h.........",
            "......P.........",
            "................",
        });

        public static LayoutEntry[] Entries(string site)
        {
            return new[]
            {
                new LayoutEntry { Site = site, Name = "视频 · 步枪出墙打侧翼", Slug = "video-flank", Kind = RoomKind.Clear, Danger = 1, Layout = Flank },
                new LayoutEntry { Site = site, Name = "视频 · 机枪压一线四人", Slug = "video-mg", Kind = RoomKind.Clear, Danger = 1, Layout = Mg },
            };
        }
    }
}
