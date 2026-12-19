using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static class HivePatrol
    {
        internal sealed class Slot {
            internal readonly string Name;
            internal readonly Pos[] Cells;
            internal readonly int Start;
            internal readonly Dir Facing;
            internal Slot(string name,int arg,params int[] route) {
                Name=name;
                int x=route[0],y=route[1];
                var cells=new List<Pos>{new Pos(x,y)};
                for(int i=2;i<route.Length;i+=2) {
                    int nx=route[i],ny=route[i+1];
                    if(nx!=x && ny!=y) throw new ArgumentException(name);
                    while(nx!=x || ny!=y) {
                        x+=Math.Sign(nx-x); y+=Math.Sign(ny-y);
                        cells.Add(new Pos(x,y));
                    }
                }
                Cells=cells.ToArray();
                Start=cells.Count==1 ? 0 : arg;
                Facing=cells.Count==1 ? (Dir)arg : DirUtil.Toward(Cells[Start],Cells[Start+1],Dir.Right);
            }
            // Immutable after initialization. The native StepDown accepts only
            // adjacent values differing by one. Off-route tiles must never read as zero.
            private int[] toStart,toEnd;
            internal int[] Field(Grid grid,bool reverse) {
                var existing=reverse?toStart:toEnd;
                if(existing!=null) return existing;
                var costs=new int[grid.W*grid.H];
                Array.Fill(costs,-1);
                for(int i=0;i<Cells.Length;i++) costs[grid.Index(Cells[i])]=reverse?i:Cells.Length-1-i;
                if(reverse) toStart=costs; else toEnd=costs;
                return costs;
            }
            internal PlacedPerson Place() {
                var a=Cells[0]; var z=Cells[Cells.Length-1];
                return new PlacedPerson{Origin=Cells[Start],Pos=Cells[Start],Facing=Facing,
                    Trait=Cells.Length==1?Trait.Look:Trait.Patrol,
                    Patrol=Cells.Length==1?null:new[]{a.X,a.Y,z.X,z.Y}};
            }
        }
        // Zero-based tile coordinates. Patrols use a starting offset, observers a Dir.
        internal static readonly Slot[][] Stations={
            new Slot[]{ // 冷凝管廊
                new Slot("巡逻1",4,3,10,3,9,3,8,4,8,5,8,6,8,6,7,6,6,6,5,7,5,8,5,9,5,10,5),
                new Slot("观察哨2",3,11,9),
                new Slot("巡逻3",5,14,4,14,5,14,6,15,6,15,7,15,8,15,9,16,9,17,9,18,9,19,9,19,10,19,11,19,12),
                new Slot("观察哨4",1,8,2),
                new Slot("巡逻5",9,8,12,8,11,9,11,9,12,9,13,9,14,10,14,11,14,12,14,13,14,14,14,15,14,16,14,17,14),
            },
            new Slot[]{ // 卸货月台
                new Slot("巡逻1",3,3,7,4,7,4,6,5,6,6,6,6,5,6,4),
                new Slot("观察哨2",1,10,6),
                new Slot("巡逻3",3,14,5,15,5,16,5,17,5,18,5,18,6,18,7,18,8),
                new Slot("观察哨4",3,12,9),
                new Slot("巡逻5",2,11,2,12,2,13,2,14,2,15,2,16,2,16,1),
                new Slot("观察哨6",1,16,10),
            },
            new Slot[]{ // 封存货栈
                new Slot("巡逻1",6,2,10,2,11,2,12,2,13,3,13,4,13,5,13,6,13,6,12,6,11),
                new Slot("观察哨2",2,15,4),
                new Slot("巡逻3",4,8,5,8,6,8,7,7,7,7,8,7,9,8,9,9,9,10,9,11,9,11,10,11,11,11,12),
                new Slot("观察哨4",3,18,10),
                new Slot("巡逻5",3,5,2,6,2,7,2,8,2,8,3,9,3,10,3,11,3,12,3,12,2,13,2,14,2,15,2,16,2,17,2),
            },
            new Slot[]{ // 医材冷库
                new Slot("巡逻1",3,2,10,2,11,2,12,2,13,2,14,3,14,4,14,5,14,6,14),
                new Slot("观察哨2",1,7,6),
                new Slot("巡逻3",2,9,5,9,6,9,7,10,7,11,7),
                new Slot("观察哨4",2,16,4),
                new Slot("巡逻5",2,15,11,16,11,17,11,18,11,18,12),
                new Slot("观察哨6",0,13,9),
            },
            new Slot[]{ // 分拣转盘
                new Slot("巡逻1",3,3,11,3,10,3,9,3,8,3,7,4,7),
                new Slot("观察哨2",2,11,3),
                new Slot("巡逻3",3,9,8,9,9,10,9,11,9,12,9,13,9),
                new Slot("观察哨4",1,18,7),
                new Slot("巡逻5",4,8,13,8,12,9,12,10,12,11,12,12,12,12,11),
                new Slot("观察哨6",0,4,3),
                new Slot("巡逻7",3,18,2,18,3,18,4,19,4,20,4),
            },
            new Slot[]{ // 静音机房
                new Slot("巡逻1",2,3,7,4,7,5,7,6,7,6,8,6,9,6,10),
                new Slot("观察哨2",0,10,7),
                new Slot("巡逻3",4,14,4,14,5,15,5,15,6,15,7,15,8,15,9),
                new Slot("观察哨4",2,7,2),
                new Slot("巡逻5",3,14,12,14,11,15,11,16,11,17,11),
                new Slot("观察哨6",1,18,4),
            },
            new Slot[]{ // 母机中枢
                new Slot("巡逻1",2,3,6,3,5,3,4,3,3,4,3,5,3,6,3),
                new Slot("观察哨2",0,6,4),
                new Slot("巡逻3",3,19,6,19,5,19,4,19,3,18,3,17,3,16,3),
                new Slot("观察哨4",0,16,4),
                new Slot("巡逻5",2,6,2,7,2,8,2,9,2,10,2),
                new Slot("巡逻6",2,16,2,15,2,14,2,13,2,12,2),
                new Slot("巡逻7",2,4,9,4,8,4,7,5,7,6,7),
                new Slot("巡逻8",2,18,9,18,8,18,7,17,7,16,7),
            },
        };
        internal static int Count(int station,RunDifficulty level) =>
            Stations[station].Length-(level==RunDifficulty.Master?0:level==RunDifficulty.Expert?1:2);
        internal static string Summary(int station,RunDifficulty level) {
            int count=Count(station,level);
            int p=Stations[station].Take(count).Count(x=>x.Cells.Length>1);
            return $"巡逻 {p} 人 · 原地观察 {count-p} 人";
        }

        // Additional sentries never consume normal patrol slots, even on Master.
        static readonly Slot[][] ExtraPosts={
            new[]{new Slot("增援",3,13,3)},new[]{new Slot("增援",3,14,4),new Slot("戒备哨",3,12,8)},
            new[]{new Slot("增援",3,15,5),new Slot("戒备哨",3,14,10)},new[]{new Slot("增援",3,13,7),new Slot("增援",1,6,11)},
            new[]{new Slot("增援",3,15,6),new Slot("戒备哨",3,17,3)},new[]{new Slot("增援",3,16,5),new Slot("戒备哨",3,15,6)},new[]{new Slot("增援",3,13,6)}
        };
        internal static Slot[] Posted(int room,RunDifficulty difficulty,int extra,int height=0)=>
            Slots(room,height).Take(Count(room,difficulty)).Concat(ExtraPosts[room].Take(extra)).ToArray();
        internal static void Prepare(int station,RoomSetup setup)=>Deploy(station,setup,0);
        internal static void Deploy(int station,RoomSetup setup,int extra) {
            var slots=Posted(station,setup.Difficulty,extra);
            var map=(string[])HiveDistrict.Stops[station].Group.Layouts[0].Map.Clone();
            foreach(var u in slots) {
                var p=u.Cells[u.Start];
                if(map[p.Y][p.X]!='.') throw new InvalidOperationException(u.Name);
                var row=map[p.Y].ToCharArray();
                row[p.X]='t'; map[p.Y]=new string(row);
            }
            setup.Map=map;
            setup.Patrols=null;
            setup.Placement=new RoomPlacement{People=slots.Select(x=>x.Place()).ToArray()};
        }


        // Old recordings include their original grid. Match only whole revisions.
        internal static bool Same(string[] map,string[] expected) {
            if(map.Length!=expected.Length)return false;
            for(int i=0;i<map.Length;i++)
                if(map[i].Replace('t','.')!=expected[i])return false;
            return true;
        }
        static string[] Before25(HiveDistrict.Stop s) {
            var rows=(string[])s.Group.Layouts[0].Map.Clone();
            switch(s.Group.Key) {
                case "duct":
                    rows[6]="#####..##..###...#h..##";
                    rows[10]="##h.......#.....h.....#";
                    break;
                case "dock":
                    rows[11]="####..h..#..##.C#####";
                    break;
                case "shelves":
                    rows[5]="#####..#..#..#h....#..#";
                    rows[13]="#h..............#...h##";
                    break;
                case "cryo":
                    rows[1]="#........#..........#";
                    rows[7]="#.h...#.#....h......#";
                    rows[9]="######..#.......h...#";
                    break;
                case "rotor":
                    rows=rows.Take(2).Concat(new[]{"#...###........###....#"}).Concat(rows.Skip(2)).ToArray();
                    rows[4]="#......h.......h......#";
                    rows[13]="#####..h......h.#######";
                    rows[14]="#.P.#.....###..C..L..C#";
                    break;
                case "relay":
                    rows[11]="#####...##..##......#";
                    break;
            }
            return rows;
        }
        internal static bool Matches(HiveDistrict.Stop s,string[] map) {
            if(Same(map,s.Group.Layouts[0].Map))return true;
            if(s.Group.Key=="heart" || map[0].Length!=s.Group.Layouts[0].Map[0].Length)return false;
            var old=Before25(s);
            if(Same(map,old))return true;
            switch(s.Group.Key) {
                case "duct":
                    old[8]="#........C...#......E.#";
                    break;
                case "dock":
                    old[5]="#.##...#..h.........#";
                    break;
                case "shelves":
                    old[9]="#..h........C#..#..#..#";
                    old[5]="#####..#..#..#hh...#..#";
                    break;
                case "cryo":
                    old[10]="#....#h.#...h.####..#";
                    old[14]="#..........#...h#..C#";
                    break;
                case "rotor":
                    old[5]="#..h....###.###.......#";
                    break;
                case "relay":
                    old[6]="#..h....##..##h...###";
                    break;
                default:return false;
            }
            if(Same(map,old))return true;
            if(s.Group.Key!="rotor")return false;
            // Before 0.8.2.23 the center wall spanned three cells.
            old[8]="#....#....###....#..E.#";
            return Same(map,old);
        }
        // Pre-0.8.3.25 rotor has one extra row above every patrol. Keep its
        // distance fields separate, since each slot caches costs by grid index.
        static readonly Slot[] OldRotor=Stations[4].Select(s=>new Slot(s.Name,
            s.Cells.Length==1?(int)s.Facing:s.Start,
            s.Cells.SelectMany(p=>new[]{p.X,p.Y+1}).ToArray())).ToArray();
        internal static Slot[] Slots(int index,int height)=>
            index==4&&height==17?OldRotor:Stations[index];
        private static readonly ConditionalWeakTable<Battle,Slot[]> Tracks=new ConditionalWeakTable<Battle,Slot[]>();
        internal static void Attach(Battle b,HiveDistrict.Stop stop) {
            int j=Array.IndexOf(HiveDistrict.Stops,stop);
            Tracks.GetValue(b,_=>Slots(j,b.Grid.H));
        }
        internal static void Copy(Battle old,Battle copy) {
            if(copy!=null && Tracks.TryGetValue(old,out var slots)) Tracks.GetValue(copy,_=>slots);
        }
        // Supply only a distance field. ResidentBrain still handles reversal, speed,
        // blocked tiles, line of sight on every step, events and transitions to combat.
        internal static int[] Distances(Battle b,Unit u,Pos end) {
            if(u.PatrolOneWay || u.Patrol==null || u.Patrol.Length!=2 || u.Def!=EnemyDefs.Thief ||
               u.Trait!=Trait.Patrol || !Tracks.TryGetValue(b,out var slots)) return null;
            foreach(var slot in slots) {
                var p=slot.Cells;
                if(p.Length<2 || p[0]!=u.Patrol[0] || p[p.Length-1]!=u.Patrol[1]) continue;
                if((end!=p[0] && end!=p[p.Length-1]) || Array.IndexOf(p,u.Pos)<0) return null;
                return slot.Field(b.Grid,end==p[0]);
            }
            return null;
        }
        internal static RunDifficulty level;
        internal static string LevelName=>level==RunDifficulty.Master?"大师":level==RunDifficulty.Expert?"专家":"普通";
        internal static void Cycle()=>level=(RunDifficulty)(((int)level+1)%3);
        [ThreadStatic] internal static object Departing;
        internal static List<string> Keys()=>HiveProgress.Keys(level);
    }
    [HarmonyPatch("NightRun.TargetBoard","ReadChallenge")]
    internal static class HiveRead {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(object __0,ref List<string> __result){
            if(__0==null||(!ReferenceEquals(__0,HivePatrol.Departing)&&!HiveBoard.Is(__0)))return true;
            HiveOptions.Load();
            __result=HivePatrol.Keys();
            return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.Clone))]
    internal static class HivePreview {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Battle __result){ HivePatrol.Copy(__instance,__result); Frames.Copy(__instance,__result); }
    }
    [HarmonyPatch(typeof(Battle),"PatrolWalk")]
    internal static class HiveWaypoint {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle __instance,Unit __0,Pos __1,ref int[] __3) {
            if(__3==null) __3=HivePatrol.Distances(__instance,__0,__1);
        }
    }
}


