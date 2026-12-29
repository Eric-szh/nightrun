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


        public static readonly RoomLayout Turret = new RoomLayout(0, new[]
        {
            ".............",
            ".......g.....",
            "......g......",
            ".....g.......",
            "...P.........",
            ".............",
            ".............",
            ".............",
        });

        public static readonly RoomLayout Mark = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            ".............",
            "...P...hg....",
            ".............",
            ".............",
            ".............",
            ".............",
        });

        public static readonly RoomLayout Rats = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            ".............",
            "...P....t....",
            ".............",
            ".............",
            ".............",
            ".............",
        });


        public static readonly RoomLayout XGift = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            "..........###",
            "...PC.....#t#",
            "..........###",
            ".............",
            ".............",
            ".............",
        });

        public static readonly RoomLayout XPopper = new RoomLayout(0, new[]
        {
            ".............",
            "....t........",
            ".............",
            "...Pt...t....",
            ".............",
            ".....t..#....",
            ".............",
            ".............",
        });

        public static readonly RoomLayout XCane = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            ".............",
            "...P....t....",
            ".............",
            "..........g..",
            ".............",
            ".............",
        });

        public static readonly RoomLayout XBroken = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            ".............",
            "...Pt........",
            ".............",
            ".............",
            ".............",
            ".............",
        });

        public static readonly RoomLayout XLure = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            "...#.........",
            ".P.#....t....",
            "...#.........",
            ".............",
            ".............",
            ".............",
        });

        public static readonly RoomLayout XHat = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            ".............",
            "..P#..t......",
            ".............",
            ".............",
            ".............",
            ".............",
        });

        public static readonly RoomLayout XSight = new RoomLayout(0, new[]
        {
            ".............",
            ".............",
            ".............",
            "...P...ht....",
            ".............",
            ".............",
            ".............",
            ".............",
        });

        public static LayoutEntry[] Entries(string site)
        {
            return new[]
            {
                new LayoutEntry { Site = site, Name = "视频 · 搜礼物", Slug = "video-gift", Kind = RoomKind.Clear, Danger = 1, Layout = XGift },
                new LayoutEntry { Site = site, Name = "视频 · 礼花筒", Slug = "video-popper", Kind = RoomKind.Clear, Danger = 1, Layout = XPopper },
                new LayoutEntry { Site = site, Name = "视频 · 拐杖糖", Slug = "video-cane", Kind = RoomKind.Clear, Danger = 1, Layout = XCane },
                new LayoutEntry { Site = site, Name = "视频 · 断掉的拐杖糖", Slug = "video-broken", Kind = RoomKind.Clear, Danger = 1, Layout = XBroken },
                new LayoutEntry { Site = site, Name = "视频 · 空礼物盒", Slug = "video-lure", Kind = RoomKind.Clear, Danger = 1, Layout = XLure },
                new LayoutEntry { Site = site, Name = "视频 · 圣诞帽", Slug = "video-hat", Kind = RoomKind.Clear, Danger = 1, Layout = XHat },
                new LayoutEntry { Site = site, Name = "视频 · 反射式瞄准镜", Slug = "video-sight", Kind = RoomKind.Clear, Danger = 1, Layout = XSight },
                new LayoutEntry { Site = site, Name = "视频 · 炮塔激光", Slug = "video-turret", Kind = RoomKind.Clear, Danger = 1, Layout = Turret },
                new LayoutEntry { Site = site, Name = "视频 · 标记器", Slug = "video-mark", Kind = RoomKind.Clear, Danger = 1, Layout = Mark },
                new LayoutEntry { Site = site, Name = "视频 · 鼠群", Slug = "video-rats", Kind = RoomKind.Clear, Danger = 1, Layout = Rats },
                new LayoutEntry { Site = site, Name = "视频 · 步枪出墙打侧翼", Slug = "video-flank", Kind = RoomKind.Clear, Danger = 1, Layout = Flank },
                new LayoutEntry { Site = site, Name = "视频 · 机枪压一线四人", Slug = "video-mg", Kind = RoomKind.Clear, Danger = 1, Layout = Mg },
            };
        }
    }
}
