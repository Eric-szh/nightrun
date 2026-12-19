using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Only DrawTints consumes the result as a set. Do not change native
    // path selection, move costs, AI, replay or the order of rule queries.
    [HarmonyPatch("NightRun.BattleView","DrawTints",MethodType.Normal)]
    internal static class ReachPreview
    {
        static bool Prepare()=> !DirectorHost.UseLegacy && (AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"DrawTints")!=null);
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source){
            var reach=AccessTools.DeclaredMethod(typeof(Battle),nameof(Battle.ReachableTwoMoves));
            foreach(var part in source){
                if(reach!=null && part.Calls(reach))
                    yield return CodeInstruction.Call(typeof(ReachPreview),nameof(Two)).MoveLabelsFrom(part);
                else yield return part;
            }
        }
        internal static List<Pos> Two(Battle b){
            if(!HiveCommand.InDistrict(b)||HiveStrip.Playback!=0||!Director.Layout353)return b.ReachableTwoMoves();
            return Union(b);
        }
        // The possible starts of move two have the same radius and the same
        // blockers (the player's original square can be crossed). One BFS
        // seeded at all affordable starts produces the union of their floods.
        internal static List<Pos> Union(Battle b){
            int left=b.Player.AP-b.MoveCost();
            if(left<0)return new List<Pos>();
            int radius=b.MoveCellsOf(b.Player);
            var result=b.ReachableCells(radius);
            if(result.Count==0)return result;
            var grid=b.Grid;
            var seen=new byte[grid.Count];
            var queue=new int[grid.Count];
            int head=0,tail=0;
            foreach(var p in result){
                int index=grid.Index(p);
                seen[index]=1;
                if(left<b.MoveCostFrom(p))continue;
                seen[index]=2;queue[tail++]=index;
            }
            var steps=grid.Steps;
            for(int dist=0;dist<radius && head<tail;dist++){
                int last=tail;
                while(head<last){
                    var from=grid.At(queue[head++]);
                    foreach(var step in steps){
                        var q=from+step;
                        if(!grid.Walkable(q))continue;
                        int k=grid.Index(q);
                        if(seen[k]==2)continue;
                        bool listed=seen[k]==1;
                        seen[k]=2;
                        if(q!=b.Player.Pos){
                            if(b.IsOccupied(q))continue;
                            if(!listed)result.Add(q);
                        }
                        queue[tail++]=k;
                    }
                }
            }
            return result;
        }
    }
}

