using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // All dimensions are in BattleView canvas units. The view starts below
    // the 40-unit header. The action bar's backing panel starts at BarY - 6,
    // two units above the view bottom, and rises when the bag opens.
    internal static class HiveMoveView
    {
        private const float BoardTop=40f, BarOverlap=2f, Gap=12f;

        internal static float Limit(Grid grid,float cell,float oy,float height,float lift)
        {
            float bottom=oy-BoardTop+grid.H*cell;
            // Preserve full-map fit. Keep extra drag space for a scrolling board.
            float tail=bottom>height ? cell : 0f;
            return Math.Max(0f,bottom+tail-height+lift);
        }

        internal static void Reveal(Battle battle,float cell,float oy,float height,float lift,
            float limit,ref float target)
        {
            if(cell<=0 || height<=0 || battle.Player==null || battle.IsOver) return;
            int y=battle.Player.Pos.Y, first=y, last=y;
            // Match the single-move highlight. Do not reserve room for the
            // second-move hint or for destinations behind walls or actors.
            int reach=battle.MoveReachNow;
            // On the last AP, frame the next ordinary move now so the enemy
            // playback can leave the camera untouched through the next turn.
            if(reach<=0) reach=battle.MoveCellsOf(battle.Player);
            if(reach>0)
                foreach(var p in battle.ReachableCells(reach)) {
                    first=Math.Min(first,p.Y);
                    last=Math.Max(last,p.Y);
                }

            float usable=height-lift-BarOverlap;
            if(usable<cell) return;
            float top=oy-BoardTop+first*cell, bottom=oy-BoardTop+(last+1)*cell;
            float free=usable-(bottom-top);
            if(free>=0) {
                float inset=Math.Min(Gap,(float)Math.Floor(free/2));
                // Move the minimum distance, leaving manual pan alone when safe.
                target=Math.Max(bottom+inset-usable,Math.Min(top-inset,target));
            } else {
                // Preserve deliberate zoom. Balance the visible rows, keeping
                // the shopkeeper on screen even in a very short viewport.
                float actor=oy-BoardTop+y*cell;
                target=Math.Max(actor+cell-usable,Math.Min(actor,(top+bottom-usable)/2));
            }
            target=Math.Max(0f,Math.Min(limit,(float)Math.Round(target)));
        }
    }

    [HarmonyPatch("NightRun.BattleView","FitCell",MethodType.Normal)]
    internal static class HiveOpeningScale
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static void Postfix(Battle ____b,bool ____panReset,ref float ____zoomCell,float __result)
        {
            if(!____panReset || ____zoomCell>0 || !HiveCommand.InDistrict(____b) || ____b.Player==null) return;
            // Open both expedition and practice at NightRun's full-map fit.
            // Later rebuilds keep the player's zoom.
            ____zoomCell=__result;
        }
    }

    [HarmonyPatch("NightRun.BattleView","Layout",MethodType.Normal)]
    internal static class HiveEdgeSpace
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static void Postfix(Battle ____b,Grid __0,float __1,ref float __3,ref float __5,
            float ___AreaH,float ____barLift)
        {
            if(!HiveCommand.InDistrict(____b) || !ReferenceEquals(__0,____b.Grid)) return;
            if(__5>0) __3=Math.Max(__3,40f+__1);
            __5=HiveMoveView.Limit(__0,__1,__3,___AreaH,____barLift);
        }
    }

    [HarmonyPatch("NightRun.BattleView","EnsureVisible",MethodType.Normal)]
    internal static class HiveFollowMoves
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static void Postfix(bool __runOriginal,Battle ____b,Pos __0,float ____cell,float ____oy,
            float ___AreaH,float ____barLift,float ____pyMax,ref float ____tpy)
        {
            if(!__runOriginal || !HiveCommand.InDistrict(____b) || ____b.Player==null ||
               __0!=____b.Player.Pos || ReferenceEquals(HiveCameraFinish.Hold,____b)) return;
            HiveMoveView.Reveal(____b,____cell,____oy,___AreaH,____barLift,____pyMax,ref ____tpy);
        }
    }

    [HarmonyPatch("NightRun.BattleView","OnMoveButton",MethodType.Normal)]
    internal static class HiveSelectMoves
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static void Postfix(Battle ____b,bool ____moveMode,bool ____playing,float ____cell,float ____oy,
            float ___AreaH,float ____barLift,float ____pyMax,ref float ____tpy)
        {
            if(!____moveMode || ____playing || !HiveCommand.InDistrict(____b)) return;
            HiveMoveView.Reveal(____b,____cell,____oy,___AreaH,____barLift,____pyMax,ref ____tpy);
        }
    }

    // PanTick checks Pannable even when the full map fitted before the bar
    // rose. Recompute the limit from the current layout, never by accumulation.
    [HarmonyPatch("NightRun.BattleView","Pannable",MethodType.Getter)]
    internal static class HiveRaisedBar
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static void Prefix(Battle ____b,bool ____playing,bool ____dragging,bool ____zoomAnim,
            float ____cell,float ____oy,float ___AreaH,float ____barLift,ref float ____pyMax,ref float ____tpy)
        {
            if(!HiveCommand.InDistrict(____b) || ____cell<=0 || ___AreaH<=0) return;
            float max=HiveMoveView.Limit(____b.Grid,____cell,____oy,___AreaH,____barLift);
            if(max==____pyMax) return;
            bool raised=max>____pyMax && ____barLift>0;
            ____pyMax=max;
            ____tpy=Math.Max(0f,Math.Min(max,____tpy));
            if(!raised || ____playing || ____dragging || ____zoomAnim) return;
            HiveMoveView.Reveal(____b,____cell,____oy,___AreaH,____barLift,max,ref ____tpy);
        }

        // When the panel closes at full-map zoom, let the normal easing finish.
        private static void Postfix(Battle ____b,float ____py,float ____pyMax,ref bool __result)
        {
            if(!__result && ____py>____pyMax && HiveCommand.InDistrict(____b)) __result=true;
        }
    }
}

