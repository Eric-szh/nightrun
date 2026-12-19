using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static class HiveDistrict
    {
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
            Id=id,Name=name,Net=true,AlertOrder=HiveAlert.Order(id),
            Stations=rooms,Entries=entries,Exits=exits,
            Links=new[]{
                Edge(RouteNet.EntryRef(0),0),Edge(RouteNet.EntryRef(1),1),Edge(RouteNet.EntryRef(2),2),
                Edge(3,RouteNet.ExitRef(0)),Edge(5,RouteNet.ExitRef(1)),Edge(4,6)
            }.Concat(roads).ToArray()
        };
        internal static SiteDef Build() => new SiteDef {
            Id=HiveSite.Id, Groups=Stops.Select(s=>s.Group).ToArray(),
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

        // KindName receives only a node. Keep the native null layout for rest and
        // identify it by instance so other sites' rest stops keep their own title.
        internal const string RestLabel="休整·废弃维护站";
        internal static readonly ConditionalWeakTable<RouteNode,object> RestStops=new ConditionalWeakTable<RouteNode,object>();

        internal static Stop Find(RouteNode node)
        {
            if(node?.Layout==null || node.Id<0 || node.Id>=Stops.Length) return null;
            var stop=Stops[node.Id];
            return ReferenceEquals(node.Layout,stop.Group.Layouts[0]) ? stop : null;
        }

        internal static void Prepare(RouteNode node,RoomSetup setup,int extra=0)
        {
            var stop=Find(node);
            if(stop==null) return;
            setup.SiteId=HiveSite.Id;
            // Heart remains a three-container objective, not an instant boss flag.
            setup.Boss=false;
            setup.Objective=node.Kind==RoomKind.Fetch ? RoomObjective.Fetch : node.Kind==RoomKind.Clear ? RoomObjective.Clear : RoomObjective.Sneak;
            setup.Dark=node.Kind==RoomKind.Sneak;
            setup.Private=node.Layout.Private;
            setup.Reinforcements=setup.TonightExtra=setup.Returners=0;
            setup.TonightToGun=setup.TonightToPipe=setup.TonightFewer=0;
            // Alarms.Setup has already applied the route's native follow-up alert.
            if(node.Id>=Station.All.Length || node.Alarm==null) {
                setup.Alarm=null; setup.SiteAlerted=false; setup.AlarmExtra=0;
            }
            setup.Wary=false;
            setup.Placement=null; setup.BudgetGuns=null;
            HivePatrol.Deploy(node.Id,setup,extra);
        }
    }

    // Rng.Next(1) did not advance the trip stream in the single-map district.
    // Draw from a separate stream so existing scouting, patrol and loot seeds
    // keep their meanings. BuildNet still owns entry selection and route setup.
    [HarmonyPatch(typeof(Sites),nameof(Sites.GenerateNet))]
    internal static class HiveMapDraw {
        static bool Prefix(SiteDef __0,Rng __1,int __2,RulesConfig __3,ref Route __result) {
            if(__0?.Id!=HiveSite.Id) return true;
            var pick=new Rng(__1.State ^ 0x484956454D415084UL);
            var map=__0.Maps[pick.Next(__0.Maps.Length)];
            __result=Sites.BuildNet(__0,map,__1,__2,__3);
            return false;
        }
    }

    [HarmonyPatch("NightRun.RunSession","KindName",MethodType.Normal)]
    internal static class HiveNodeTitle {
        static void Postfix(RouteNode __0,ref string __result)
        {
            if(__0?.Kind==RoomKind.Rest && HiveDistrict.RestStops.TryGetValue(__0,out _)) {
                __result=HiveDistrict.RestLabel;
                return;
            }
            var s=HiveDistrict.Find(__0);
            if(s!=null) __result=s.Label;
        }
    }
    [HarmonyPatch("NightRun.RunSession","CardTip",MethodType.Normal)]
    internal static class HiveNodeTip {
        static void Postfix(Route __0,RouteNode __1,ref string __result)
        {
            if(__0?.SiteId!=HiveSite.Id) return;
            if(__1?.Kind==RoomKind.Rest) {
                __result=HiveDistrict.RestLabel+"\n"+(__1.Done ? "本趟已休整，可再次经过。" : "本趟首次到达可恢复生命、补满饱食和水分并领取补给。")
                    +(string.IsNullOrEmpty(__result) ? "" : "\n"+__result);
                return;
            }
            var s=HiveDistrict.Find(__1);
            if(s!=null) __result=s.Tip+"\n"+HivePatrol.Summary(__1.Id,__0.Difficulty)
                +HiveAlert.Hint(__0,__1)+HiveNews.For(__0).Hint(__1.Id)+Frames.ReplacementHint(__0,__1.Id)+(string.IsNullOrEmpty(__result) ? "" : "\n"+__result);
        }
    }
    [HarmonyPatch(typeof(Tonight),nameof(Tonight.Apply))]
    internal static class HiveQuietNight {
        static void Prefix(Route __0,ref TonightKind __1) {
            if(__0?.SiteId==HiveSite.Id) __1=TonightKind.None;
        }
    }
    [HarmonyPatch(typeof(Alarms),nameof(Alarms.Assign))]
    internal static class HiveRouteAlarm {
        static bool Prefix(Route __0) {
            if(__0?.SiteId!=HiveSite.Id) return true;
            foreach(var node in __0.Nodes)
                if(node.Kind==RoomKind.Rest) HiveDistrict.RestStops.GetValue(node,_=>new object());
            Station.Assign(__0);
            return false;
        }
    }
}

