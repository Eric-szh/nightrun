using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NightRun.Rules;
using HarmonyLib;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    internal enum Cue { None, Sound, Signal, Report, Sight, Core, Dispatch }

    internal static class Tracking {
        internal static bool LootCard(K k)=>k==K.Snatch||k==K.Flee||k==K.ThiefDisarm||k==K.ScavPilfer;
        static bool Ready(Unit u)=>!u.Down&&!u.Escaped&&!u.Surrendered&&u.Hp>0&&u.Mood==Mood.Hostile;
        // High alert alone does not disclose the player's current cell. Use
        // evidence already available in the room when the patrol is called.
        internal static Pos PatrolClue(Battle b){
            Machine source=null;
            foreach(var u in b.Units){
                var m=Machines.Of(b,u);
                if(m==null||m.Armed||!Ready(u)||u.StunTurns>0)continue;
                if(Calibration.Visible(b,u))return b.Player.Pos;
                if(m.HasClue && (source==null||m.Lead>source.Lead))source=m;
            }
            if(b.InvestigatorId>=0 && b.Grid.Walkable(b.InvestigateTarget))return b.InvestigateTarget;
            return source!=null?source.Clue:b.Entry;
        }
        internal static void Learn(Machine m,Pos at,Cue source){
            if(!m.HasClue||m.Clue!=at){
                m.Sweep=0;
                if(m.Committed&&m.Action==MachineAction.Search)m.Retarget=true;
            }
            m.Alerted=true;m.Clue=at;m.HasClue=true;m.Lead=source;
        }
        // Keep the vanilla sound event and wake-up checks. Hostile listeners can
        // still hear a player's action after the last unaware unit is alerted.
        internal static void Hear(Battle b,Pos at,int radius,int kind,Unit caller,int actingAlly,List<Unit> calm){
            if(calm==null||CoreDefense.For(b)?.Elapsed>=0)return;
            bool signal=kind==NoiseKind.Warn||kind==NoiseKind.Shout;
            bool player=!signal&&caller==null&&(actingAlly>=0||b.UnitAt(at)?.IsAlly==true);
            radius=b.HoodRadius(at,radius);
            if(radius<=0)return;
            foreach(var u in b.Units){
                var m=Machines.Of(b,u);
                if(m==null||m.Armed||u==caller||!Ready(u))continue;
                bool woke=calm.Contains(u);
                if(!woke&&!player&&!signal)continue;
                if(!b.Hears(at,radius,u.Pos))continue;
                if(Calibration.Visible(b,u))Learn(m,b.Player.Pos,Cue.Sight);
                else{
                    Learn(m,at,signal?Cue.Signal:Cue.Sound);
                    if(woke)u.Facing=DirUtil.Toward(u.Pos,at,u.Facing);
                }
            }
        }
        // Only a direct witness can relay a sighting. A relayed clue never
        // grants visibility, wakes patrols, or generates another sound event.
        internal static void Observe(Battle b,bool refresh){
            if(!Machines.Active(b)||b.IsOver||b.Player==null||b.Player.Down)return;
            if(CoreDefense.Paused(b))return;
            if(CorePursuit.Active(b)){if(refresh)CorePursuit.Refresh(b);return;}
            var witnesses=new List<Unit>();
            foreach(var u in b.Units){
                var m=Machines.Of(b,u);
                if(m==null||m.Armed||!Ready(u)||u.StunTurns>0||!Calibration.Visible(b,u))continue;
                Learn(m,b.Player.Pos,Cue.Sight);
                if(!u.Silenced&&b.Cfg.ThiefWarns)witnesses.Add(u);
            }
            foreach(var u in b.Units){
                var m=Machines.Of(b,u);
                if(m==null||m.Armed||!Ready(u)||u.StunTurns>0)continue;
                bool sees=Calibration.Visible(b,u);
                if(!sees)foreach(var w in witnesses){
                    int radius=b.HoodRadius(w.Pos,SignalCheck.Radius(b));
                    if(radius>0&&b.Hears(w.Pos,radius,u.Pos)){
                        Learn(m,Machines.Of(b,w).Clue,Cue.Report);break;
                    }
                }
                if(!refresh||u.Id==b.AlarmRunnerId||m.Charging||m.Acted==b.Round)continue;
                // Replace only a search or empty patrol intent. Commitments
                // already shown to the player keep their original cost and aim.
                bool search=m.Committed&&m.Action==MachineAction.Search;
                bool idle=!m.Committed&&u.Intent.Kind==IntentKind.None;
                if((search&&(sees||m.Retarget))||(idle&&sees))
                    ModReflect.Call(b,"Replan",u);
            }
        }
        internal static bool ReplaceSearch(Machine m,bool seen){
            if(!m.Committed||m.Action!=MachineAction.Search||(!seen&&!m.Retarget))return false;
            m.Committed=false;m.Retarget=false;m.Action=MachineAction.None;return true;
        }

        // The first free clue cell goes to one investigator. The others take
        // different reachable cells nearby. Further checks expand outwards.
        internal static Pos Destination(Battle b,Unit u,Machine m,HashSet<int> claims){
            var g=b.Grid;
            Pos at=m.HasClue?m.Clue:u.Pos;
            // A hidden ally must not change the planned destination. Actual
            // movement still respects every occupied tile in Landing().
            int[] dist=g.Flood(u.Pos,p=>b.ClosedDoorAt(p)||b.AlarmBlocks(p)||b.UnitAt(p)?.IsAlly==false,g.Count,null);
            var taken=new HashSet<int>();
            foreach(var t in b.Units){
                if(t==u||!Ready(t))continue;
                var other=Machines.Of(b,t);
                if(other!=null&&other.Committed&&other.Action==MachineAction.Search)
                    taken.Add(g.Index(other.Locked.Dest));
            }
            int center=g.Index(at);
            if(m.Sweep==0&&dist[center]>0&&!taken.Contains(center)&&claims?.Contains(center)!=true)
                return at;
            int ring=1+Math.Min(4,m.Sweep);
            Pos[] dirs=g.Steps;
            var dir=dirs[(u.Id+3*m.Sweep)%dirs.Length];
            var preferred=new Pos(at.X+dir.X*ring,at.Y+dir.Y*ring);
            int best=int.MaxValue;Pos result=u.Pos;
            for(int i=0;i<dist.Length;i++){
                if(dist[i]<=0||taken.Contains(i)||claims?.Contains(i)==true)continue;
                Pos p=g.At(i);
                int gap=g.Distance(p,at);
                int score=12*Math.Abs(gap-ring)+4*g.Distance(p,preferred)+dist[i];
                if(score>=best)continue;
                result=p;best=score;
            }
            return result;
        }
        // Backtrack the native flood field so an investigator can round corners
        // even when every first step increases the straight-line distance.
        internal static Pos Landing(Battle b,Unit u,Pos goal,int budget){
            var g=b.Grid;if(budget<=0||goal==u.Pos)return u.Pos;
            int[] parent=new int[g.Count];
            int[] d=g.Flood(u.Pos,b.IsOccupied,g.Count,parent);
            int pick=g.Index(goal);
            if(d[pick]<0){
                pick=g.Index(u.Pos);
                for(int i=0;i<d.Length;i++){
                    if(d[i]<=0)continue;
                    int a=g.Distance(g.At(i),goal),z=g.Distance(g.At(pick),goal);
                    if(a<z||a==z&&d[i]<d[pick])pick=i;
                }
            }
            while(d[pick]>budget)pick=parent[pick];
            return g.At(pick);
        }
    }

    [HarmonyPatch(typeof(Battle),"PickAlarmRunner")]
    internal static class ReportAtStart {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance)=>Tracking.Observe(__instance,false);
    }
    // The native Apply calls this after detection on every successful
    // non-end-turn action, before UndoSafe and the enemy-first rule.
    [HarmonyPatch(typeof(Battle),"AlertAfterMiss")]
    internal static class ReportAfterAction {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance)=>Tracking.Observe(__instance,true);
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.Apply))]
    internal static class RememberBeforeMove {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static readonly ConditionalWeakTable<Battle,List<Machine>> Undo=new ConditionalWeakTable<Battle,List<Machine>>();
        static void Prefix(Battle __instance,BattleAction __0){
            if(__0.Type!=ActionType.Move||!__instance.RecordEvents||!Machines.Active(__instance))return;
            var list=Undo.GetOrCreateValue(__instance);
            list.Clear();
            foreach(var u in __instance.Units){
                var m=Machines.Of(__instance,u);
                if(m!=null&&!u.Down&&u.Mood==Mood.Hostile)list.Add(m.Copy());
            }
        }
        internal static void Restore(Battle b){
            if(!Undo.TryGetValue(b,out var list))return;
            // Native undo permits only an uneventful move. Any actual intent
            // change emits an Intent event and is handled by UndoSafe.
            foreach(var before in list){
                var m=Machines.Of(b,b.Find(before.Id));
                if(m==null)continue;
                m.Clue=before.Clue;m.HasClue=before.HasClue;m.Lead=before.Lead;
                m.Sweep=before.Sweep;m.Retarget=before.Retarget;m.Alerted=before.Alerted;
            }
            list.Clear();
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.UndoMove))]
    internal static class ForgetUndoneMove {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,bool __result){
            if(__result)RememberBeforeMove.Restore(__instance);
        }
    }
    [HarmonyPatch(typeof(Battle),"FullDeck")]
    internal static class MachineDeckFilter {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,List<int> __result){
            if(Machines.Of(__instance,__0)!=null)__result.RemoveAll(k=>Tracking.LootCard((K)k));
        }
    }
    // PlanCard unconditionally forces Flee when old saved loot exists, before
    // CanDraw runs. Mask those two fields for planning only, even on exceptions.
    [HarmonyPatch(typeof(Battle),"PlanCard")]
    internal static class KeepSalvage {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal sealed class Saved {internal HeldItem Item;internal int Id;}
        static void Prefix(Battle __instance,Unit __0,out Saved __state){
            __state=null;
            if(Machines.Of(__instance,__0)==null)return;
            var c=__0.Cards;
            if(c!=null){
                c.Pile?.RemoveAll(k=>Tracking.LootCard((K)k));
                if(Tracking.LootCard((K)c.Drawn))c.Drawn=0;
            }
            if(__0.Grabbed==null&&__0.Stolen<0)return;
            __state=new Saved{Item=__0.Grabbed,Id=__0.Stolen};
            __0.Grabbed=null;__0.Stolen=-1;
        }
        static void Finalizer(Unit __0,Saved __state){
            if(__state!=null){__0.Grabbed=__state.Item;__0.Stolen=__state.Id;}
        }
    }
}

