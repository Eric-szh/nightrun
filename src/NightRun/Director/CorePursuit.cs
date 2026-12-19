using System.Collections.Generic;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    // Activation is persistent. Clearing the last wave stops spawning, not pursuit.
    internal static class CorePursuit {
        internal static bool Active(Battle b)=>CoreDefense.For(b) is CoreDefense core&&core.Elapsed>=0&&core.Prep==0;
        internal static bool Mobile(Machine m)=>m.Action==MachineAction.Advance||m.Action==MachineAction.Chase||
            (m.Action==MachineAction.Card&&(m.Locked.Card==K.Pursue||m.Locked.Card==K.LockOn));
        internal static void Refresh(Battle b){
            foreach(var u in b.Units){
                if(u.IsAlly||u.Down||u.Escaped||u.Surrendered||u.Hp<=0||u.StunTurns>0)continue;
                var m=Machines.Of(b,u);
                if(m==null||m.Armed||u.Mood!=Mood.Hostile||m.Charging||m.Acted==b.Round||m.Arrival)continue;
                // Replan uses the native isolated RNG and emits an intent event. Never
                // reroll a committed attack, reload, windup, advance or cooling action.
                if(!m.Committed||m.Action==MachineAction.Search||
                    (Mobile(m)&&m.Locked.PlanAt!=b.TargetFor(u).Pos))
                    ModReflect.Call(b,"Replan",u);
            }
        }
        internal static void Prepare(Battle b,Unit u,Machine m){
            Tracking.Learn(m,b.TargetFor(u).Pos,Cue.Core);
            m.Retarget=false;
            if(m.Action==MachineAction.Search){m.Committed=false;m.Action=MachineAction.None;}
            if(!m.Committed)return;
            if(Mobile(m))Update(b,u,m);
        }
        internal static void Update(Battle b,Unit u,Machine m){
            var target=b.TargetFor(u);
            var it=m.Locked;
            it.TargetId=target.Id;it.PlanAt=target.Pos;it.HasPlanAt=true;
            it.Dest=Step(b,u,target.Pos,CloseCombat.Budget(b,u,m));
            u.Intent=m.Locked=it;
        }
        // A blocked contact ring must not send the whole wave on a search.
        // Queue on reachable tiles along the route, without passing through units.
        internal static Pos Step(Battle b,Unit u,Pos goal,int budget){
            if(budget<=0)return u.Pos;
            if(CloseCombat.Route(b,u,goal,true,budget,out var dest)>=0)return dest;
            var g=b.Grid;
            int[] remain=g.Flood(goal,p=>b.ClosedDoorAt(p)||b.AlarmBlocks(p),g.Count,null);
            int best=remain[g.Index(u.Pos)];
            if(best<=1)return u.Pos;
            int[] reach=g.Flood(u.Pos,p=>b.IsOccupied(p)||b.ClosedDoorAt(p)||b.AlarmBlocks(p),budget,null);
            for(int i=0;i<reach.Length;i++){
                if(reach[i]<=0||reach[i]>budget||remain[i]<1||remain[i]>=best)continue;
                dest=g.At(i);best=remain[i];
            }
            return dest;
        }
        // No legal attack or no firing line. Keep the current deck and move only.
        internal static void Approach(Battle b,Unit u,Machine m,HashSet<int> claims){
            m.Limit=b.MoveOf(u);m.Reacquiring=true;
            Calibration.Commit(b,u,m,new Intent{Kind=IntentKind.Pursue,From=u.Pos},MachineAction.Chase);
            Update(b,u,m);claims?.Add(b.Grid.Index(m.Locked.Dest));
        }
    }
}
