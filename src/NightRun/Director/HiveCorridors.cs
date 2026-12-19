using System;
using System.Linq;
using System.Collections.Generic;
using NightRun.Rules;
using HarmonyLib;

namespace NightRunRatDirector {
    internal static partial class HiveRoad {
        internal sealed class Team {
            internal readonly CorridorDef Def;
            internal readonly HiveDistrict.Stop Stop;
            internal readonly int[][] Roster;
            internal readonly string[][] Maps;
            internal Team(string key,string title,string place,string[] floor,int[][] seats,params int[][] roster){
                Def=new CorridorDef{Slug="hive-road-"+key,Name=title,Map=floor,Fight=seats,
                    Sneak=Array.Empty<int[]>(),Talk=Array.Empty<int[]>()};
                Stop=new HiveDistrict.Stop(key,place,"截击",RoomKind.Clear,2,title,floor);
                Roster=roster;
                Maps=roster.Select(kinds=>{
                    var rows=floor.Select(line=>line.ToCharArray()).ToArray();
                    foreach(var p in seats.Take(kinds.Length)){
                        if(rows[p[1]][p[0]]!='.')throw new InvalidOperationException(key);
                        rows[p[1]][p[0]]='t';
                    }
                    return rows.Select(line=>new string(line)).ToArray();
                }).ToArray();
            }
        }
        static readonly string[] Conveyor={
            "###############",
            "#.....#.......#",
            "#..h.....h....#",
            "#.....#.......#",
            "P...h.....h...E",
            "#.......#.....#",
            "#..h..h....h..#",
            "#.............#",
            "###############"};
        static readonly string[] Yard={
            "###############",
            "#....#..C.....#",
            "#..h.#....h...#",
            "#......h......#",
            "P...h....#....E",
            "#.....h..#....#",
            "#..h.......h..#",
            "#.............#",
            "###############"};
        static readonly string[] Lock={
            "###############",
            "#....h......C.#",
            "#..#...##..h..#",
            "#..#..........#",
            "P....h...h....E",
            "#......#...#..#",
            "#..h...#...#..#",
            "#.............#",
            "###############"};
        internal static readonly Team[] Teams={
            new Team("patrol","流动巡逻队","废弃输送廊",Conveyor,new[]{new[]{8,3},new[]{11,5},new[]{12,2},new[]{9,7}},
                new[]{0,0},new[]{0,0,1},new[]{0,0,1,2}),
            new Team("search","搜索小队","废弃输送廊",Conveyor,new[]{new[]{7,2},new[]{9,6},new[]{12,4},new[]{11,1}},
                new[]{1,0},new[]{1,0,1},new[]{1,0,1,2}),
            new Team("salvage","物资回收队","废料回收间",Yard,new[]{new[]{10,3},new[]{8,6},new[]{12,5},new[]{7,1}},
                new[]{2,0},new[]{2,0,0},new[]{2,0,3,2}),
            new Team("block","母机截击队","紧急封锁通道",Lock,new[]{new[]{8,4},new[]{12,3},new[]{10,6},new[]{9,1}},
                new[]{3,0},new[]{3,0,1},new[]{3,2,1,3})
        };
        internal static readonly CorridorDef[] Defs=Teams.Select(t=>t.Def).ToArray();
        internal static Team Match(string[] map)=>map==null?null:Teams.FirstOrDefault(t=>t.Maps.Any(m=>m.SequenceEqual(map)));
        internal static CorridorRoom Build(int index,int difficulty){
            var t=Teams[index];
            // Resolve patrols through the resident AI. No target is supplied
            // until the patrol actually senses the player.
            int[][] patrols=index==0?new[]{new[]{8,3,3,3},new[]{11,5,11,1}}:
                index==2?new[]{new[]{10,3,13,3}}:null;
            return new CorridorRoom{SiteId=HiveSite.Id,Index=index,Def=t.Def,Kind=AmbushKind.Fight,
                People=t.Roster[difficulty].Length,Ambush=index==3,
                Layout=new RoomLayout(0,patrols,(string[])t.Maps[difficulty].Clone()){Corridor=true}};
        }
        // Native EnterCorridor uses a temporary one-node route without a SiteId.
        internal static bool Plan(Route temp,string site,int level,RulesConfig cfg,Rng rng){
            if(site!=HiveSite.Id||temp?.Nodes.Count!=1)return false;
            var n=temp.Nodes[0];
            if(n.Layout?.Corridor!=true||Match(n.Layout.Map) is not Team team)return false;
            if(n.Boxes!=null)return true;
            n.Boxes=new List<List<BoxItem>>();
            if(team==Teams[2]){
                int cut=HiveAlert.Cut(level,cfg);
                var supply=new List<BoxItem>{new BoxItem{Id=cut>=50?"scrap_metal":"common_electronic",Tier=0,Units=1}};
                if(new Rng(rng.State^0x860C0007UL).Percent(100-cut))
                    supply.Add(new BoxItem{Id="nuts_metal",Tier=0,Units=1});
                HiveLuckSwap.Supply(supply);n.Boxes.Add(supply);
            }else if(team==Teams[3]){
                // One material cache on the far side of the blockade. The road
                // never issues a chip, a pass, or an additional core roll.
                int cut=HiveAlert.Cut(level,cfg);
                var supply=new List<BoxItem>{new BoxItem{Id="metal_ingot",Tier=0,Units=1}};
                if(new Rng(rng.State^0x860C0008UL).Percent(100-cut))
                    supply.Add(new BoxItem{Id="common_electronic",Tier=0,Units=1});
                HiveLuckSwap.Supply(supply);n.Boxes.Add(supply);
            }
            return true;
        }
    }
    internal sealed partial class Frames {
        // The exact recorded layout identifies the team and tier, including on replay.
        internal static bool Corridor(Battle b,RoomSetup rs,ulong seed){
            if(!rs.Corridor||HiveRoad.Match(rs.Map) is not HiveRoad.Team team)return false;
            int index=Array.IndexOf(HiveRoad.Teams,team);
            int d=Array.FindIndex(team.Maps,m=>m.SequenceEqual(rs.Map));
            int[] roster=team.Roster[d];
            int[] skins=roster.Select((kind,i)=>Skin(kind,seed,7+index,i)).ToArray();
            var f=new Frames(Plan(seed,7+index,skins));
            for(int i=0;i<skins.Length;i++){
                int[] xy=team.Def.Fight[i];
                var u=b.UnitAt(new Pos(xy[0],xy[1]));
                if(!ClawLooks.Eligible(u))continue;
                if(u.Patrol!=null)u.Trait=Trait.Patrol;
                f.posts[u.Id]=i;f.skins[u.Id]=skins[i];
            }
            Live.Add(b,f);
            Machines.Attach(b,rs,f.posts,f.skins,seed,7+index);
            if(index==1)foreach(var u in b.Units){
                var m=Machines.Of(b,u);if(m==null)continue;
                m.Alerted=true;u.Mood=Mood.Hostile;
                Tracking.Learn(m,b.Entry,Cue.Dispatch);
            }
            return true;
        }
    }
}
