using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    // Native Wait has no action plate or hover target. Supply a real head
    // action and let the native view position, scale, and hide it on playback.
    [HarmonyPatch("NightRun.BattleView","HeadActs")]
    internal static class ResponseHead {
        static bool Prepare() => !DirectorHost.UseLegacy;

        // HeadAct is a value type. A copied row is reusable only if both
        // the native icon/colour data and the replacement text still match.
        sealed class LastLabel {internal object Before,After; internal string Text;}
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Unit,LastLabel> labels=
            new System.Runtime.CompilerServices.ConditionalWeakTable<Unit,LastLabel>();
        internal static string Label(Battle b,Unit u){
            var m=Machines.Of(b,u);
            if(m!=null&&CoreDefense.Paused(b)&&!u.Down&&u.StunTurns<=0)return "待机";
            if(m==null||!m.Committed||u.Down||u.StunTurns>0||u.Intent.Kind!=m.Locked.Kind||u.Intent.Card!=K.None)return null;
            if(m.Action==MachineAction.Cool)return "散热 "+m.Heat+"/2";
            if(m.Action==MachineAction.Advance)return "重型推进 "+CloseCombat.Budget(b,u,m)+" 格";
            if(m.Action==MachineAction.Chase)return "中枢追击";
            if(m.Action==MachineAction.Search)return "搜索";
            return null;
        }
        static void Prefix(Battle ____b,Unit __0,ref string __1,ref Color __4,out string __state){
            __state=Label(____b,__0);
            if(__state==null)return;
            bool cool=__0.Intent.Kind==IntentKind.Wait;
            __1=cool?"nr_icon_breathe":"nr_icon_question";
            __4=cool?new Color(.40f,.91f,1f):new Color(1f,.82f,.46f);
        }
        static void Postfix(object __result,string __state,Unit __0,Battle ____b){
            if(__state==null||!(__result is IList list)||list.Count==0)return;
            var row=list[0];
            if(__0!=null && row!=null && row.GetType().IsValueType && HiveCommand.InDistrict(____b)){
                var last=labels.GetOrCreateValue(__0);
                if(last.Text==__state && row.Equals(last.Before) && last.After!=null){
                    list[0]=last.After;
                    return;
                }
                var before=list[0]; // a separate boxed copy before Set
                ModReflect.Set(row,"Text",__state);
                list[0]=row;
                last.Before=before;last.After=row;last.Text=__state;
                return;
            }
            ModReflect.Set(row,"Text",__state);
            list[0]=row;
        }
    }

    // Only the Do() scope of the displayed battle emits messages. AI copies,
    // forecasts, and replay validation cannot write to live combat history.
    [HarmonyPatch("NightRun.BattleView","Do")]
    internal static class ResponseLog {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Combat == null);

        internal sealed class Batch {
            internal Battle Room;
            internal bool Moving;
            internal Batch Previous;
            internal readonly List<string> Status=new List<string>();
            internal readonly List<string> Cooled=new List<string>();
        }
        [ThreadStatic] internal static Batch Active;
        static void Prefix(Battle ____b,BattleAction __0,out Batch __state){
            __state=null;
            if(Machines.Active(____b))Active=__state=new Batch{Room=____b,Previous=Active,
                Moving=__0.Type==ActionType.Move};
        }
        internal static string Cell(Pos p)=>((char)('A'+p.X)).ToString()+(p.Y+1).ToString("D2");
        internal static string Reason(Machine m,Unit u,bool visible){
            if(u.Down)return "已倒地";
            if(u.StunTurns>0)return "眩晕";
            if(m.Arrival)return "入场待机";
            if(m.Action==MachineAction.Advance)return "重型推进，不追加攻击";
            if(m.Action==MachineAction.Cool)return "满热，强制散热";
            if(m.Action==MachineAction.Reload)return "换弹";
            if(m.Action==MachineAction.Clear)return "排除故障";
            if(m.Action==MachineAction.Emergency)return "应急近战";
            if(u.Intent.Kind==IntentKind.WindUp)return "蓄力";
            if(u.Intent.Card==K.Hesitate)return "神经迟滞";
            if(u.Intent.Kind==IntentKind.AlarmRun||u.Intent.Kind==IntentKind.AlarmPull)return "前往报警器";
            if(u.Mood!=Mood.Hostile)return "巡逻或观察";
            if(m.Action==MachineAction.Chase)return "中枢追击，接近目标";
            if(m.Lead==Cue.Core&&CorePursuit.Mobile(m))return "中枢锁定追击";
            if(m.Lead==Cue.Core)return "中枢交战";
            if(!visible&&m.Lead==Cue.Dispatch)return m.Sweep==0?"前往召援线索":"在召援线索附近搜索";
            if(!visible)return "失去视野，按线索搜索";
            if(m.Action==MachineAction.Search)return "没有合法牌，继续搜索";
            if(u.Intent.Card==K.GunFlash||u.Intent.Card==K.ThiefAsh)return "干扰";
            return "交战";
        }
        internal static string Describe(Battle b,Unit u,Machine m){
            if(CoreDefense.Paused(b))return Frames.NameOf(b,u)+u.Id+" "+Cell(u.Pos)+" 中枢准备 · 守卫待机";
            bool sees=Calibration.Visible(b,u);
            bool core=CorePursuit.Active(b);
            string lead=core?"中枢锁定":m.Lead==Cue.Sight?"目击":m.Lead==Cue.Report?"同伴报告":m.Lead==Cue.Signal?"呼叫":m.Lead==Cue.Sound?"声音":m.Lead==Cue.Dispatch?"召援":"本地";
            string target=core?Cell(b.TargetFor(u).Pos):sees?Cell(b.Player.Pos):m.HasClue?Cell(m.Clue):"无";
            return Frames.NameOf(b,u)+u.Id+" "+Cell(u.Pos)+" 热量="+m.Heat+"/2 线索="+lead+
                " 目标="+target+" 可见="+(sees?"是":"否")+" 意图="+u.Intent.Kind+" 牌="+(u.Intent.Card==K.None?"None":MachineTip.Name(u.Intent.Card))+
                (m.Cal||!m.Committed?"":" 有效步数="+CloseCombat.Budget(b,u,m))+
                (core&&CorePursuit.Mobile(m)?" 追击格="+Cell(u.Intent.PlanAt):u.Intent.Kind==IntentKind.Investigate?" 调查格="+Cell(u.Intent.Dest):"")+" 原因="+Reason(m,u,sees);
        }
        internal static string Cooling(Batch batch)=>batch.Cooled.Count==0?null:
            string.Join("、",batch.Cooled)+" 强制散热，热量 2/2 → 0/2，本次不攻击。";
        // Resolve once on the first live status, after the mod has been registered.
        static Action<string> logLine;
        internal static void PrepareLog()=>logLine??=ModReflect.StaticMethod<Action<string>>(typeof(Battle).Assembly.GetType(Practice.View),"LogLine");
        internal static void StatusLine(string text) {PrepareLog();logLine(text);}
        static void Finalizer(Batch __state,Battle ____b,bool __result){
            if(__state==null)return;
            Active=__state.Previous;
            if(!__result)return;
            try{
                if(!ReferenceEquals(__state.Room,____b))return;
                foreach(var note in __state.Status)StatusLine(note);
                string line=Cooling(__state);
                if(line!=null)StatusLine(line);
            }catch(Exception ex){Director.Warn("机体提示记录失败 "+ex.GetType().Name);}
        }
    }
    [HarmonyPatch(typeof(ResidentBrain),nameof(ResidentBrain.Act))]
    internal static class ResponseTrace {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [HarmonyPriority(Priority.First)]
        static void Prefix(Battle __0,Unit __1,out bool __state){
            __state=false;
            if(ResponseLog.Active?.Room!=__0)return;
            var m=Machines.Of(__0,__1);
            __state=m!=null && m.Committed && m.Action==MachineAction.Cool;
        }
        static void Postfix(Battle __0,Unit __1,bool __state){
            var batch=ResponseLog.Active;
            if(!__state||batch?.Room!=__0)return;
            var m=Machines.Of(__0,__1);
            if(m==null)return;
            if(m.Acted==__0.Round&&m.Heat==0)
                batch.Cooled.Add(Frames.NameOf(__0,__1)+__1.Id);
        }
    }
}
