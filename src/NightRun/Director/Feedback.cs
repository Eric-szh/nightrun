using System;
using System.Linq;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    // Native Wait has no action plate or hover target. Supply a real head
    // action and let the native view position, scale, and hide it on playback.
    internal static class ResponseHead {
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
        internal static void Before(Battle battle,Unit u,ref string icon,ref Color color,out string state){
            state=Label(battle,u);
            if(state==null)return;
            bool cool=u.Intent.Kind==IntentKind.Wait;
            icon=cool?"nr_icon_breathe":"nr_icon_question";
            color=cool?new Color(.40f,.91f,1f):new Color(1f,.82f,.46f);
        }
        internal static void After(List<NightRun.BattleView.HeadAct> rows,string label){
            if(label==null || rows==null || rows.Count==0)return;
            var row=rows[0];
            row.Text=label;
            rows[0]=row;
        }
    }

    // Only the Do() scope of the displayed battle emits messages. AI copies,
    // forecasts, and replay validation cannot write to live combat history.
    internal static class ResponseLog {
        internal sealed class Batch {
            internal Battle Room;
            internal bool Moving;
            internal Batch Previous;
            internal readonly List<string> Status=new List<string>();
            internal readonly List<string> Cooled=new List<string>();
        }
        [ThreadStatic] internal static Batch Active;
        internal static void Before(Battle battle,BattleAction a,out Batch state){
            state=null;
            if(Machines.Active(battle))Active=state=new Batch{Room=battle,Previous=Active,
                Moving=a.Type==ActionType.Move};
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
        internal static void Restore(Batch state,Battle battle,bool result){
            if(state==null)return;
            Active=state.Previous;
            if(!result)return;
            try{
                if(!ReferenceEquals(state.Room,battle))return;
                foreach(var note in state.Status)StatusLine(note);
                string line=Cooling(state);
                if(line!=null)StatusLine(line);
            }catch(Exception ex){Director.Warn("机体提示记录失败 "+ex.GetType().Name);}
        }
    }
    internal static class ResponseTrace {
        internal static void Before(Battle battle,Unit u,out bool state){
            state=false;
            if(ResponseLog.Active?.Room!=battle)return;
            var m=Machines.Of(battle,u);
            state=m!=null && m.Committed && m.Action==MachineAction.Cool;
        }
        internal static void After(Battle battle,Unit u,bool state){
            var batch=ResponseLog.Active;
            if(!state||batch?.Room!=battle)return;
            var m=Machines.Of(battle,u);
            if(m==null)return;
            if(m.Acted==battle.Round&&m.Heat==0)
                batch.Cooled.Add(Frames.NameOf(battle,u)+u.Id);
        }
    }
}
