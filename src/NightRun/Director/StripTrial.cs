using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // All state belongs to one Practice, never to RunSession or a preview clone.
    internal sealed class StripTrial {
        internal const int FinishId = 904217;
        const string V=Practice.View;
        internal const string Far="距离过远，请手动走到目标相邻一格（含斜向），再右键拆解。";
        readonly Dictionary<int,StripGrid> saved=new Dictionary<int,StripGrid>();
        internal Unit Target;
        float nextCheck;
        internal StripGrid Grid;
        internal bool Open=>Grid!=null;
        bool pending;
        
        internal Unit Resolving;
        bool confirming;

        internal static bool InReach(Pos a,Pos b)=>Math.Max(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y))==1;
        internal static bool Controlled(Unit t)=>t!=null && !t.Down && t.Hp>0 && t.StunTurns>0;
        internal static bool Eligible(Practice p,Unit t)=>p!=null && HiveStrip.Owns(p.Room) &&
            p.Looks!=null && Recovery.Candidate(p.Room,t);
        internal static bool Allowed(Practice p,Unit t)=>Eligible(p,t)&&Recovery.Ready(p.Room,t)&&
            (t.Down||!p.Strip.failed.Contains(t.Id));
        internal static bool Ready(Practice p)=>p!=null && HiveStrip.Owns(p.Room) && !p.Room.IsOver &&
            ReferenceEquals(p.Room,ModReflect.GetStatic<Battle>(NightRunTypes.View,"_b")) &&
            !ModReflect.GetStatic<bool>(NightRunTypes.View,"_playing") && !ModReflect.GetStatic<bool>(NightRunTypes.View,"_introOn");
        static void Hint(string s){
            ModReflect.SetStatic(NightRunTypes.View,"_hint",s);
            ModReflect.CallStatic(NightRunTypes.View,"Refresh",false);
        }
        const string Failure="你触发了防拆装置，拆解失败！";
        const string Countdown=" 自毁已启动，下回合敌方行动结束后原地自爆。无法中断！";
        readonly HashSet<int> failed=new HashSet<int>();
        bool abort;
        internal void MarkFailure(StripGrid grid){
            if(abort || grid==null || !ReferenceEquals(Grid,grid) || Target==null)return;
            var b=HiveStrip.Context?.Room;
            abort=true;pending=false;confirming=false;
            if(!Target.Down)failed.Add(Target.Id);
            HiveStrip.Tamper(b,Target);
        }
        internal void Restunned(int id)=>failed.Remove(id);
        // Slot removal callbacks run inside game inventory mutations. Release the
        // windows on the next UI tick, before input, dragging or completion checks.
        internal bool AbortFailed(Practice p){
            if(!abort)return false;
            string message=Failure+(MachineSelfDestruct.Armed(p.Room,Target)?Countdown:"");
            try{End(p);}
            finally{
                p.Bag.FailureNotice(message);
                Hint(message);
            }
            return true;
        }
        internal static bool Menu(Practice p,Unit u){
            if(!Eligible(p,u))return false;
            Action attack=()=>{
                if(!Ready(p)||u.Down||!Eligible(p,u))return;
                ModReflect.SetStatic(NightRunTypes.View,"_targetId",-1);
                ModReflect.CallStatic(NightRunTypes.View,"ClearPending","StripAttack");
                ModReflect.CallStatic(NightRunTypes.View,"Attack",u);
            };
            bool shorted=Recovery.Short(p.Room,u);
            bool stun=shorted||Controlled(u)&&!p.Strip.failed.Contains(u.Id)&&Machines.Of(p.Room,u)?.Restun!=true;
            // Pre-0.8.4.10 visits may still carry a one-round lock.
            if(shorted&&Machines.Of(p.Room,u).RetryRound==p.Room.Round){
                Hint("短路瘫痪 · 防拆装置已触发，下回合可继续拆解。");return true;
            }
            bool near=InReach(p.Room.Player.Pos,u.Pos);
            Action strip=()=>{
                if(!Ready(p))return;
                if(p.Exploring&&ModReflect.GetStatic<bool>(NightRunTypes.Loot,"IsOpen")){Hint("请先关闭搜查窗口。");return;}
                if(!Eligible(p,u)){Hint("机体状态已变化。");return;}
                if(!InReach(p.Room.Player.Pos,u.Pos)){Hint(Far);return;}
                if(!Allowed(p,u)){Hint(shorted?"下回合可继续拆解。":"请再次使目标眩晕后重试拆解。");return;}
                try{
                    ModReflect.CallStatic(NightRunTypes.View,"ClearPending","StripTrial");
                    p.Strip.Begin(p,u);
                }catch(Exception e){
                    p.Strip.End(p);
                    Hint((e is InvalidOperationException && e.Message.StartsWith("试战工具") ? e.Message : "拆机组件未就绪，"+e.GetType().Name)+"，未扣行动点。");
                    UnityEngine.Debug.LogWarning("[长夜指挥] 拆机初始化失败 "+e);
                }
            };
            bool blocked=!shorted&&(bool)ModReflect.CallStatic(NightRunTypes.View,"AttackBlockedByAp",u);
            ModReflect.SetStatic(NightRunTypes.View,"_endArmed",false);
            ModReflect.CallStatic(NightRunTypes.View,"OpenMenu",u.Pos,Frames.NameOf(p.Room,u)+(shorted?" · 短路瘫痪":stun?" · 眩晕":""),
                stun?(near?"拆解机体":"拆解 · 需靠近"):"攻击",stun?strip:attack,
                stun&&!shorted?"攻击":null,stun&&!shorted?attack:null,shorted?-1:u.Id,blocked);
            if(stun&&!near)Hint(Far);
            return true;
        }
        internal StripGrid State(Unit t){
            var b=HiveStrip.Context.Room;
            var m=Machines.Of(b,t);
            if(!saved.TryGetValue(t.Id,out var g))saved[t.Id]=g=new StripGrid{Model=m?.Kind??Frames.Model(b,t),Snapshot=m?.Panel};
            return g;
        }
        void Begin(Practice p,Unit u){
            if(Open||!Allowed(p,u))return;
            Target=u;Grid=State(u);pending=false;nextCheck=0;
            try{
                p.Bag.EnsureGround();
                if(p.Exploring)HiveStrip.StartItems();
                Grid.Show();
                Grid.Report(p,u,"打开");
            }catch{
                End(p);
                throw;
            }
        }
        internal void End(Practice p){
            bool tampered=abort;
            abort=false;
            var who=Target;var old=Grid;Grid=null;Target=null;confirming=false;pending=false;
            try{
                try{old?.Hide();}finally{old?.Collect(p.Bag);}
                var m=Machines.Of(p.Room,who);
                if(old!=null&&m?.Armed==true){
                    // The UI callback has finished. Only now may we release the failed grid.
                    saved.Remove(who.Id);
                    old.Report(p,who,"防拆失败");
                    old.Dispose();
                    return;
                }
                if(p.Exploring&&old!=null&&m!=null&&!m.Stripped)m.Panel=old.Save();
                old?.Report(p,who,tampered?"防拆失败":m?.Stripped==true?"已完成":"保留进度");
                if(!p.Exploring && m?.Stripped==true && p.Bag.Loadout?.Trash.Held!=null)
                    p.Bag.Notify("拆解完成，销毁槽物品已保留。请打开背包处理。",false);
            }
            finally{
                if(p.Exploring)HiveStrip.EndItems();
            }
        }
        internal void Close(Practice p){
            try{End(p);}finally{DisposeSaved();}
        }
        internal void DisposeSaved(){
                foreach(var g in saved.Values){
                    try{g.Dispose();}catch(Exception e){UnityEngine.Debug.LogWarning("[长夜指挥] 拆机清理 "+e);}
                }
                saved.Clear();failed.Clear();
        }
        internal void Tick(Practice p){
            if(!Open)return;
            try{
                if(!Allowed(p,Target)){End(p);return;}
                if(StripGrid.Dragging){
                    if(UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Escape))StripGrid.CancelDrag();
                    pending=false;return;
                }
                if(!Grid.Visible||UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Escape)){End(p);return;}
                Grid.KeepAboveShade();
                if(UnityEngine.Time.unscaledTime<nextCheck)return;
                nextCheck=UnityEngine.Time.unscaledTime+.12f;
                Grid.Collect(p.Bag);
                if(Grid.UpdateProgress())Grid.Report(p,Target,"第三层余量");
                if(!Grid.AllRemoved){pending=false;return;}
                // Let native slot callbacks and delayed releases finish.
                if(!pending){pending=true;return;}
                Finish(p);
            }catch(Exception e){
                End(p);
                UnityEngine.Debug.LogWarning("[长夜指挥] 拆机交互 "+e);
                Hint("拆机窗口已关闭，请重新右键检查。");
            }
        }
        // Only the machine owns completion requirements. The trial's trash
        // slot persists with the bag across targets and window transitions.
        internal void Finish(Practice p){
            if(!Open||!Allowed(p,Target)||!Grid.AllRemoved||TrialGroupDrag(p))return;
            var who=Target;
            confirming=true;
            try{ModReflect.CallStatic(NightRunTypes.View,"Do",BattleAction.Search(p.Exploring?HiveStrip.Base+who.Id:FinishId),"拆机条件已变化");}
            finally{confirming=false;}
            if(!Open)return; // battle may already have closed during dispatch
            End(p);
            if(who.Down && !Recovery.Short(p.Room,who) && saved.TryGetValue(who.Id,out var old)){
                saved.Remove(who.Id);old.Dispose();
            }else Hint("未结算，请重新右键确认。");
        }
        static bool TrialGroupDrag(Practice p)=>!p.Exploring && ItemMultiSelectHandler.current?.IsGroupDragging==true;
        internal bool Commit(Practice p, Unit actor,bool dry,out string why){
            why="target";
            if(!confirming||!ReferenceEquals(actor,p.Room.Player)||Resolving!=null||TrialGroupDrag(p)||
               !Allowed(p,Target)||Grid==null||!ReferenceEquals(State(Target),Grid)||!Grid.AllRemoved)return false;
            why=null;
            if(dry)return true;
            var t=Target;
            Resolving=t;
            try{
                // Resolve can trigger battle/window cleanup. Capture only text,
                // after validation and before committing, never on preview.
                var grid=Grid;
                grid.TrashAtCommit=StripGrid.TrashSnapshot(p);
                if(!Resolve(p.Room,t)){grid.TrashAtCommit=null;return false;}
                if(Grid==grid)grid.Collect(p.Bag); // End already collects a closed grid
                return true;
            }finally{Resolving=null;}
        }
        internal static bool Resolve(Battle b,Unit t){
            if(!Recovery.Ready(b,t))return false;
            var m=Machines.Of(b,t);
            if(!t.Down){
                t.LastHitByPlayer=true;t.HurtByPlayer=true;t.Hp=0;
                ModReflect.Call(b,"AfterHpLoss",t);
                if(!t.Down)return false;
            }
            if(m!=null){
                m.Stripped=true;m.Panel=null;
                Recovery.Stop(b,t,m);
            }
            return true;
        }
    }

    // Snapshot ownership while the parts still have parents. Only a true game
    // result is a failure. A harmless removal must leave normal progress intact.
    [HarmonyPatch(typeof(RuinedMachineHelper),"FireAntiTampers")]
    internal static class TrialTamper {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(List<GameItem> __0,out StripGrid __state){
            __state=null;
            var grid=HiveStrip.Context?.Strip.Grid;
            if(grid==null || __0==null)return;
            foreach(var part in __0)if(grid.ContainsPart(part)){__state=grid;break;}
        }
        static void Postfix(bool __result,StripGrid __state){
            if(__result && __state!=null)HiveStrip.Context?.Strip.MarkFailure(__state);
        }
    }
    [HarmonyPatch(typeof(Battle),"Emit")]
    internal static class TrialRestun {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,EventType __0,int __1){
            if(__0!=EventType.Flashed&&__0!=EventType.Stunned)return;
            var t=__instance.Find(__1);var m=Machines.Of(__instance,t);
            if(m?.Armed==true)return;
            if(m!=null&&StripTrial.Controlled(t))m.Restun=false;
            if(HiveStrip.Owns(__instance)&&StripTrial.Controlled(t))HiveStrip.Context.Strip.Restunned(__1);
        }
    }

    [HarmonyPatch(typeof(Battle),"SetBodyState")]
    internal static class StripDeath {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0){
            if(__0==null || (Machines.Of(__instance,__0)?.Detonated!=true && !ReferenceEquals(HiveStrip.Replaying,__0) &&
               (!HiveStrip.Owns(__instance)||!ReferenceEquals(HiveStrip.Context.Strip.Resolving,__0))))return true;
            if(Machines.Of(__instance,__0)?.Cal==true)ModReflect.Call(__instance,"RollGunLeft",__0);
            __0.Body=BodyState.Dead;__0.Bleeding=false;__0.BleedLeft=0;__0.BleedOutLeft=0;
            __0.StunTurns=0;__0.ShockStunned=false;
            return false;
        }
    }
    [HarmonyPatch("NightRun.BattleView","OnCellClick",MethodType.Normal)]
    internal static class StripMenu {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(int __0,int __1,bool __2,Battle ____b,bool ____playing,bool ____introOn,
                UnityEngine.GameObject ____menu,int ____pendTargetId,ItemKind? ____throwKind,bool ____laserPick,int ____trapMode){
            if(!HiveStrip.Owns(____b))return true;
            if(HiveFlash.Pending(____b)||HiveStrip.Context.StorageOpen)return false;
            if(HiveStrip.Context.Looks==null)return true;
            if(!__2||____playing||____introOn||____b.IsOver||____menu!=null||____pendTargetId>=0||
               ____throwKind.HasValue||____laserPick||____trapMode!=0)return true;
            var u=Recovery.At(____b,new Pos(__0,__1));
            if(!ClawLooks.Eligible(u)||(bool)ModReflect.CallStatic(NightRunTypes.View,"FanOn"))return true;
            if(u.Down&&MachineSelfDestruct.Armed(____b,u))return false;
            return !StripTrial.Menu(HiveStrip.Context,u);
        }
    }
    [HarmonyPatch("NightRun.BattleView","RealInputBlocked",MethodType.Getter)]
    internal static class StripInput {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(ref bool __result){
            if(HiveStrip.Context?.StorageOpen!=true)return true;
            __result=true;return false;
        }
    }
}
