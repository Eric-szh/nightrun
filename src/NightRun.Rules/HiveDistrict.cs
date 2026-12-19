using System;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Rules-only district definitions. Keep the workshop save identifiers and
    // draw from a separate stream so scouting never advances the trip RNG.
    internal static partial class HiveDistrict
    {
        internal static int[] AlertOrder(string map) =>
            map == "district09b" ? new[] { 4, 5, 1 } : new[] { 1, 2, 4 };

        internal static RouteMapDef Pick(SiteDef site, Rng rng)
        {
            var pick = new Rng(rng.State ^ 0x484956454D415084UL);
            return site.Maps[pick.Next(site.Maps.Length)];
        }

        internal sealed class Stop
        {
            internal readonly string Label, Tip;
            internal readonly LayoutGroup Group;
            internal Stop(string key, string name, string type, RoomKind kind, int danger,
                string description, params string[] rows)
            {
                bool core = key=="rotor", hard = key=="heart";
                Label=type+"·"+name;
                Tip=Label+"  /  "+rows[0].Length+"×"+rows.Length+"\n"+description;
                Group=new LayoutGroup {Key=key, Slug="hive-"+key, Name=name, Kind=kind,
                    Danger=danger,Core=core,Boss=hard,
                    Layouts=new[]{new RoomLayout(0,rows){Private=kind==RoomKind.Fetch && !hard}}};
            }
        }

        // Indexes are stable and shared by the graph and the editable Tiled set.
        internal static readonly Stop[] Stops = {
            new Stop("duct", "冷凝管廊", "潜行", RoomKind.Sneak, 1,
                "沿西侧管线绕过阀室，从东侧检修口离开。 视野内自动发现求救者，包扎可获得工程卡。",
                "#######################",
                "#.........##h.....#..C#",
                "#.........##......#...#",
                "#...####..##...#####L##",
                "#...#...........h##h..#",
                "#...#............##..##",
                "##.##..##..###...#h..##",
                "##.....##....##..#....#",
                "#C...........#......E.#",
                "#.........h..........##",
                "##........#.....h.....#",
                "#....###..#....###....#",
                "#.####....#...h###....#",
                "#..P.#....###.......hh#",
                "##...#.hh.............#",
                "##.....h#.......##....#",
                "#######################"),
            new Stop("dock", "卸货月台", "遭遇", RoomKind.Clear, 1,
                "从西南货梯进入，清场后从东北月台撤离。 视野内自动发现求救者，包扎可获得治安卡。",
                "#####################",
                "#........##.........#",
                "#...###..##.......E.#",
                "#...###..##..####...#",
                "#...h....##....h....#",
                "#.##...#............#",
                "#......#...###..##..#",
                "#......#h..###h.##..#",
                "#.h.............##..#",
                "#...###..#........h.#",
                "#...###..#.h........#",
                "#.##..h..#..##.C#####",
                "#.P......#......L..C#",
                "#...............#...#",
                "#####################"),
            new Stop("shelves", "封存货栈", "窃取", RoomKind.Fetch, 2,
                "取回西南和东北两件封存物，前往东侧出口。 视野内自动发现求救者，包扎可获得治安卡。",
                "#######################",
                "#.........#........#.C#",
                "#.........#........#..#",
                "#......#.....#..M..#L##",
                "#...#..#.....#.....#..#",
                "#.###..#..#..#h....#..#",
                "#..#...#..#h....##....#",
                "#.P#......##....#.....#",
                "#.##....hh......#..hE.#",
                "#...........C#..#..#..#",
                "#...####.....#.....#..#",
                "#...#..#..#..#.....#..#",
                "##..M..#..#..#.....h..#",
                "#...............#....##",
                "#...............#.....#",
                "#....h...###....#.....#",
                "#######################"),
            new Stop("cryo", "医材冷库", "窃取", RoomKind.Fetch, 2,
                "依次搜取西南、东北冷柜内的两件样本，由东侧离开。 视野内自动发现求救者，包扎可获得医疗卡。",
                "#####################",
                "#...................#",
                "#....C...#.....#....#",
                "#..####..#..#..#.M..#",
                "#..#...h.#..#.......#",
                "#..#..#.....#..####.#",
                "#..#..#...h.#....h..#",
                "#.h...#.#...........#",
                "#.P.....#.###.....E.#",
                "#.####..#.......h...#",
                "#....#..#.....####..#",
                "#....#.....#..#.....#",
                "#....#...h.#..#.C...#",
                "#..M...##..#..#.#####",
                "#..........#....#..C#",
                "#..........#....L...#",
                "#####################"),
            new Stop("rotor", "分拣转盘", "遭遇", RoomKind.Clear, 2,
                "清除分拣区的守卫，经过东侧闸口。 视野内自动发现求救者，包扎可获得工程卡。",
                "#######################",
                "#.....................#",
                "#.C.###........###....#",
                "#..............h......#",
                "#.......###.###.......#",
                "####.#..#.....#....####",
                "#....#..#h....#..#....#",
                "#....#.....#.....#..E.#",
                "#....#h.#....h#..#.h..#",
                "#.......#.....#..#....#",
                "#.......###.###.......#",
                "#...###............h..#",
                "#.###..h......h.#######",
                "#.P.#.....###.C...L..C#",
                "#.........###.....#...#",
                "#######################"),
            new Stop("relay", "静音机房", "潜行", RoomKind.Sneak, 2,
                "借机柜遮挡视线，从西南配线间潜入东北检修口。 视野内自动发现求救者，包扎可获得工程卡。",
                "#####################",
                "#.......##.C#...#...#",
                "#...##..##..#...#.E.#",
                "#.C.##h.##L###..#...#",
                "#...##......##..#..h#",
                "#...##..##h.##......#",
                "#.......##..##....###",
                "###.....##......#...#",
                "#...##..##......#...#",
                "#...##.h....##..#.h.#",
                "#...##.....h##.h#...#",
                "#.###...##..##......#",
                "#.P.#...##..##....C.#",
                "#.......##..........#",
                "#####################"),
            new Stop("heart", "母机中枢", "攻防", RoomKind.Fetch, 4,
                "携带密码解序器芯片（指挥），站到 L09，左键点击中央终端 装入芯片。准备 1 回合，守住 5 / 6 / 7 回合后南门自动开启。L15 中箱领取自学习芯片，搜齐三箱后撤离。",
                "#######################",
                "#.....................#",
                "#.....................#",
                "#.....................#",
                "#.......hhh.hhh.......#",
                "#......#.......#......#",
                "#.....................#",
                "#.......h.###.h.......#",
                "#..h...#.......#...h..#",
                "#......#.......#......#",
                "#....#...........#....#",
                "#.....................#",
                "#####..####L####......#",
                "#...#..#.......#......#",
                "#.P.#..#M..M..M#......#",
                "#......#...E...#......#",
                "#######################")
        };

        // Keep combat IDs in the same order for patrols, scouting, loot and recordings.
        // Each template owns independent station definitions. Only the layouts are shared.
        private static StationDef Room(int id,int x,int y) {
            var g=Stops[id].Group;
            return new StationDef {Col=x,Row=y,Core=g.Core,Boss=g.Boss,Side=g.Boss,
                Options=new[]{new StationOption(g.Kind,g.Danger,g.Key)}};
        }
        private static StationDef Rest(int x,int y) => new StationDef {
            Col=x,Row=y,Options=new[]{new StationOption(RoomKind.Rest,0,null)}
        };
        private static LinkDef Edge(int a,int b,EdgeKind kind=EdgeKind.Normal,LinkPath path=LinkPath.Auto) =>
            new LinkDef(a,b,kind,path,0);

        private static RouteMapDef Network(string id,string name,StationDef[] rooms,NetPoint[] entries,
            ExitDef[] exits,params LinkDef[] roads) => new RouteMapDef {
            Id=id,Name=name,Net=true,AlertOrder=AlertOrder(id),
            Stations=rooms,Entries=entries,Exits=exits,
            Links=new[]{
                Edge(RouteNet.EntryRef(0),0),Edge(RouteNet.EntryRef(1),1),Edge(RouteNet.EntryRef(2),2),
                Edge(3,RouteNet.ExitRef(0)),Edge(5,RouteNet.ExitRef(1)),Edge(4,6)
            }.Concat(roads).ToArray()
        };
        private static SiteDef BuildSite() => new SiteDef {
            Id=Sites.HiveId, Groups=Stops.Select(s=>s.Group).ToArray(),
            Maps=new[]{
                // Reuse the original map ID so existing core clears keep their shortcut.
                Network("district09","环形分拣区",
                    new[]{Room(0,1,1),Room(1,1,3),Room(2,1,5),Room(3,3,1),
                          Room(4,3,3),Room(5,3,5),Room(6,5,3),Rest(1,2)},
                    new[]{new NetPoint(0,1),new NetPoint(0,3),new NetPoint(0,5)},
                    new[]{new ExitDef(3,0,"nightrun.term.goods_medical"),new ExitDef(3,6,"nightrun.term.goods_material")},
                    Edge(0,7),Edge(7,1),Edge(1,2),Edge(0,3),Edge(2,5),
                    Edge(1,4,EdgeKind.Rubble),Edge(3,4,EdgeKind.Known),Edge(5,4)),
                Network("district09b","地下输送环",
                    new[]{Room(0,1,1),Room(1,3,1),Room(2,5,1),Room(3,1,3),
                          Room(4,3,3),Room(5,5,3),Room(6,3,5),Rest(1,6)},
                    new[]{new NetPoint(1,0),new NetPoint(3,0),new NetPoint(5,0)},
                    new[]{new ExitDef(0,3,"nightrun.term.goods_medical"),new ExitDef(6,3,"nightrun.term.goods_material")},
                    Edge(0,1),Edge(1,2),Edge(0,3),Edge(2,5),Edge(3,7),Edge(7,5,path:LinkPath.HV),
                    Edge(1,4),Edge(3,4,EdgeKind.Rubble),Edge(5,4,EdgeKind.Known))
            }
        };

        internal static readonly SiteDef Site = BuildSite();
    }
}
