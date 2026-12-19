using System;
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

    internal static class HiveOpeningScale
    {
        internal static void After(Battle battle,bool panReset,ref float zoomCell,float result)
        {
            if(!panReset || zoomCell>0 || !HiveCommand.InDistrict(battle) || battle.Player==null) return;
            // Open both expedition and practice at NightRun's full-map fit.
            // Later rebuilds keep the player's zoom.
            zoomCell=result;
        }
    }

    internal static class HiveEdgeSpace
    {
        internal static void After(Battle battle,Grid g,float cell,ref float oy,ref float pyMax,
            float AreaH,float barLift)
        {
            if(!HiveCommand.InDistrict(battle) || !ReferenceEquals(g,battle.Grid)) return;
            if(pyMax>0) oy=Math.Max(oy,40f+cell);
            pyMax=HiveMoveView.Limit(g,cell,oy,AreaH,barLift);
        }
    }

    internal static class HiveFollowMoves
    {
        internal static void After(bool ranBase,Battle battle,Pos c,float cell,float oy,
            float AreaH,float barLift,float pyMax,ref float tpy)
        {
            if(!ranBase || !HiveCommand.InDistrict(battle) || battle.Player==null ||
               c!=battle.Player.Pos || ReferenceEquals(HiveCameraFinish.Hold,battle)) return;
            HiveMoveView.Reveal(battle,cell,oy,AreaH,barLift,pyMax,ref tpy);
        }
    }

    internal static class HiveSelectMoves
    {
        internal static void After(Battle battle,bool moveMode,bool playing,float cell,float oy,
            float AreaH,float barLift,float pyMax,ref float tpy)
        {
            if(!moveMode || playing || !HiveCommand.InDistrict(battle)) return;
            HiveMoveView.Reveal(battle,cell,oy,AreaH,barLift,pyMax,ref tpy);
        }
    }

    // PanTick checks Pannable even when the full map fitted before the bar
    // rose. Recompute the limit from the current layout, never by accumulation.
    internal static class HiveRaisedBar
    {
        internal static void Before(Battle battle,bool playing,bool dragging,bool zoomAnim,
            float cell,float oy,float AreaH,float barLift,ref float pyMax,ref float tpy)
        {
            if(!HiveCommand.InDistrict(battle) || cell<=0 || AreaH<=0) return;
            float max=HiveMoveView.Limit(battle.Grid,cell,oy,AreaH,barLift);
            if(max==pyMax) return;
            bool raised=max>pyMax && barLift>0;
            pyMax=max;
            tpy=Math.Max(0f,Math.Min(max,tpy));
            if(!raised || playing || dragging || zoomAnim) return;
            HiveMoveView.Reveal(battle,cell,oy,AreaH,barLift,max,ref tpy);
        }

        // When the panel closes at full-map zoom, let the normal easing finish.
        internal static void After(Battle battle,float py,float pyMax,ref bool result)
        {
            if(!result && py>pyMax && HiveCommand.InDistrict(battle)) result=true;
        }
    }
}
