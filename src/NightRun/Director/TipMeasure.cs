using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRunRatDirector {
    // DevWrapCheck also invokes LayTip(false) to collect line diagnostics.
    // Only use scratch text for the two width probes inside a real tooltip.
    internal static class TipScope {
        internal sealed class Scope {
            internal TextMeshProUGUI Left,Right;
            internal readonly Dictionary<float,float> Heights=new Dictionary<float,float>(2);
            static void Release(TextMeshProUGUI t){
                if(t==null)return;
                t.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(t.gameObject);
            }
            internal void Clear(){Release(Left);Release(Right);Left=Right=null;}
        }
        [ThreadStatic] internal static Scope Current;

        internal static void Before(string text,Battle battle,out Scope state){
            state=Current;
            Current=Director.Layout353 && !TipMeasure.Failed && !string.IsNullOrEmpty(text) && text[0]=='\u0004'
                && HiveStrip.Playback==0 && HiveCommand.InDistrict(battle)?new Scope():null;
        }
        internal static void Restore(Scope state){
            var s=Current;Current=state;s?.Clear();
        }
    }

    internal static class TipMeasure {
        delegate TextMeshProUGUI Label(Transform parent,float x,float y,float w,float h,float size,
            TextAlignmentOptions align,Color ink,string text);
        delegate float Wrap(TextMeshProUGUI t,ref string s,float width);
        static Label label;
        static Wrap wrap;
        static Func<string,string> keep;
        static Func<TextMeshProUGUI,string,float,float> height;
        internal static bool Failed;
        internal static bool Supported(){
            var view=typeof(Battle).Assembly.GetType(Practice.View);
            return view!=null && AccessTools.DeclaredMethod(view,"EnemyTipBox")!=null &&
                AccessTools.DeclaredMethod(view,"LayTip",new[]{typeof(string),typeof(float),typeof(float),typeof(float),typeof(bool)})!=null &&
                AccessTools.DeclaredMethod(view,"WrapRow")!=null && AccessTools.Field(view,"_boxLayer")?.FieldType==typeof(RectTransform);
        }

        internal static void Bind(){
            label??=ModReflect.StaticMethod<Label>(NightRunTypes.Ui,"Text");
            wrap??=ModReflect.StaticMethod<Wrap>(NightRunTypes.View,"WrapRow");
            keep??=ModReflect.StaticMethod<Func<string,string>>(typeof(Battle).Assembly.GetType("NightRun.TipBox"),"NoBreak");
            height??=ModReflect.StaticMethod<Func<TextMeshProUGUI,string,float,float>>(NightRunTypes.Ui,"WrapH");
        }
        static void Fail(string message){
            if(!Failed)Director.Warn("提示测量回退 "+message);
            Failed=true;
        }
        internal static bool Allow(string text,float w,bool draw,RectTransform boxLayer,ref float result){
            var s=TipScope.Current;
            if(s==null || Failed || boxLayer==null)return true;
            if(draw){s.Clear();return true;}
            try{
                Bind();
                result=Measure(s,boxLayer,text,w);
                s.Heights[w]=result;
                return false;
            }catch(Exception ex){s.Clear();Fail(ex.GetType().Name);return true;}
        }
        internal static void After(float w,bool sourceDraw,float result){
            // Always let the native renderer draw the winning candidate, including
            // DevTipWraps. Check that its actual height agrees with measurement.
            var s=TipScope.Current;
            if(sourceDraw && s!=null && s.Heights.TryGetValue(w,out float expected)){
                if(Math.Abs(expected-result)>.01f)Fail("高度不一致");
            }
        }
        static float Measure(TipScope.Scope s,RectTransform layer,string text,float width){
            float inner=width-20f,at=8f;
            foreach(string row in text.Substring(1).Split('\n')){
                if(row=="\u0003"){at+=11f;continue;}
                int tab=row.IndexOf('\t');
                string left=keep(tab<0?row:row.Substring(0,tab)),value=tab<0?"":keep(row.Substring(tab+1));
                if(s.Left==null)s.Left=label(layer,10,at,inner,20,13,TextAlignmentOptions.BottomLeft,Color.white,left);
                var lt=s.Left;
                lt.rectTransform.sizeDelta=new Vector2(inner,20);
                lt.text=left;
                bool has=value.Length!=0,same=false;
                float vh=0;
                if(has){
                    if(s.Right==null){
                        s.Right=label(layer,10,at,inner,20,13,TextAlignmentOptions.BottomRight,Color.white,value);
                        s.Right.enableWordWrapping=false;
                    }
                    s.Right.rectTransform.sizeDelta=new Vector2(inner,20);
                    s.Right.text=value;
                    Vector2 vs=s.Right.GetPreferredValues(value,10000f,0f);
                    vh=Mathf.Ceil(vs.y);
                    same=lt.GetPreferredValues(left,10000f,0f).x+10f+vs.x<=inner;
                }
                float w=wrap(lt,ref left,inner);
                lt.rectTransform.sizeDelta=new Vector2(w,20);
                lt.text=left;
                float lh=height(lt,left,w);
                at+=(same?Mathf.Max(lh,vh):lh)+(has&&!same?vh:0f);
            }
            return at+8f;
        }
    }
}
