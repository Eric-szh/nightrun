using System;
using UnityEngine;
using UnityEngine.UI;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Scope the override to this location, including the board's measurement pass.
    internal static class HiveAlertBoard {
        [ThreadStatic] internal static HiveAlertBoardData Current;

        internal static void Before(object card,int alert,RulesConfig cfg,out HiveAlertBoardData state){
            state=Current;
            Current=null;
            if(card==null||!HiveBoard.Is(card))return;
            int left=0;
            if(alert>0){
                var board=typeof(Battle).Assembly.GetType(HiveBoard.Target);
                int today=ModReflect.StaticMethod<Func<int>>(board,"Today")();
                int stored=ModHelper.GetModDataInt("nightrun",HiveSite.Id+".alert_day",0);
                left=ModReflect.StaticMethod<Func<int,int,int,int>>(board,"AlertDecayDaysLeft")(stored,today,cfg.AlertDecayDays);
            }
            Current=new HiveAlertBoardData(alert,left,cfg);
        }
        internal static void Restore(HiveAlertBoardData state)=>Current=state;
    }
    internal sealed class HiveAlertBoardData {
        internal readonly string Line,Tip;
        internal HiveAlertBoardData(int level,int left,RulesConfig cfg){
            int cut=HiveAlert.Cut(level,cfg),guards=Math.Min(3,level);
            string decay=left>0?$" · {left}天后降档":"";
            Line=level==0?"正常运转 · 0档":$"{level}档 · 守卫+{guards} · 普通物资−{cut}%{decay}";
            Tip="每次正式出发后戒备升一档，最高 "+cfg.AlertMax+" 档。"+
                (cfg.AlertDecayDays>0?$"每隔 {cfg.AlertDecayDays} 天未到访，降低一档。":"")+
                $"\n当前额外守卫 {guards} 名。外围普通物资预计减值 {cut}%，中枢普通物资预计减值 {cut/2}%。"+
                "\n钥匙卡、芯片、专属模块、保底奖励和拆解不受影响。";
        }
    }
    internal static class HiveAlertRow {
        delegate Image Box(Transform t,float x,float y,float w,float h,Color c,bool raycast);
        delegate void Show(RectTransform layer,string text,float x,float y,float w,float h,float ww,float wh,float? fx,bool above,float width);
        internal static void Before(int i,ref string sourceValue){
            if(i==3&&HiveAlertBoard.Current!=null)sourceValue=HiveAlertBoard.Current.Line;
        }
        internal static void After(Transform parent,float x,float y,float w,int i,float result){
            var data=HiveAlertBoard.Current;
            if(data==null||i!=3||parent==null)return;
            var asm=typeof(Battle).Assembly;
            float h=result-y-4;
            var hit=ModReflect.StaticMethod<Box>(asm.GetType("NightRun.Ui"),"Box")(parent,x,y,w,h,Color.clear,true);
            var hover=hit.gameObject.AddComponent(asm.GetType("NightRun.RowHover"));
            ModReflect.Set(hover,"OnHover",(Action<bool>)(on=>{
                var layer=ModReflect.GetStatic<RectTransform>(HiveBoard.Target,"_tip");
                if(layer==null)return;
                var tips=asm.GetType("NightRun.TipBox");
                if(!on){ModReflect.StaticMethod<Action<RectTransform>>(tips,"Clear")(layer);return;}
                ModReflect.StaticMethod<Show>(tips,"Show")(layer,data.Tip,x,y,w,h,
                    ModReflect.GetStatic<float>(HiveBoard.Target,"WinW"),ModReflect.GetStatic<float>(HiveBoard.Target,"WinH"),null,false,300f);
            }));
        }
    }
}
