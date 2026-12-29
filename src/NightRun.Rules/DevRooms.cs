#if !NR_RELEASE
#pragma warning disable CS0618
using System.Collections.Generic;

namespace NightRun.Rules
{

    public static partial class LayoutCatalog
    {
        public const string RatSite = Sites.RatId;
        public const string ScavSite = Sites.ScavId;
        public const string DenSite = Sites.DenId;





        public static List<LayoutEntry> Dev()
        {
            var videoRooms = VideoRooms.Entries(DenSite);
            var list = new List<LayoutEntry>
            {
                new LayoutEntry { Site = DenSite, Name = "开发 · 视野链测试房", Slug = "dev-chains-1", Kind = RoomKind.Fetch, Danger = 3, Layout = ChainRooms.Test },

                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔机器罩", Slug = "dev-cartel-hood", Kind = RoomKind.Sneak, Danger = 1, Layout = CartelDevRooms.DevHood },
                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔卷帘门", Slug = "dev-cartel-shutter", Kind = RoomKind.Sneak, Danger = 1, Layout = CartelDevRooms.DevShutter },
                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔罩里的开关", Slug = "dev-cartel-switch", Kind = RoomKind.Sneak, Danger = 1, Layout = CartelDevRooms.DevHoodSwitch },

                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔旧潜行 1", Slug = "dev-cartel-sneak-old-1", Kind = RoomKind.Sneak, Danger = 2, Layout = CartelDevRooms.Retired[0] },
                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔旧潜行 2", Slug = "dev-cartel-sneak-old-2", Kind = RoomKind.Sneak, Danger = 2, Layout = CartelDevRooms.Retired[1] },
            };
            list.AddRange(videoRooms);
            return list;
        }
    }
}
#endif
