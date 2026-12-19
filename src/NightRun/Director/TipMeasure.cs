using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRunRatDirector {
    // DevWrapCheck also invokes LayTip(false) to collect line diagnostics.
    // Only use scratch text for the two width probes inside a real tooltip.
    [HarmonyPatch("NightRun.BattleView","EnemyTipBox",MethodType.Normal)]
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
        static bool Prepare()=> !DirectorHost.UseLegacy && (TipMeasure.Supported());
        static void Prefix(string __1,Battle ____b,out Scope __state){
            __state=Current;
            Current=Director.Layout353 && !TipMeasure.Failed && !string.IsNullOrEmpty(__1) && __1[0]=='\u0004'
                && HiveStrip.Playback==0 && HiveCommand.InDistrict(____b)?new Scope():null;
        }
        static void Finalizer(Scope __state){
            var s=Current;Current=__state;s?.Clear();
        }
    }

    [HarmonyPatch("NightRun.BattleView","LayTip",MethodType.Normal)]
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
        static bool Prepare()=> !DirectorHost.UseLegacy && (Supported());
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
        static bool Prefix(string __0,float __3,bool __4,RectTransform ____boxLayer,ref float __result){
            var s=TipScope.Current;
            if(s==null || Failed || ____boxLayer==null)return true;
            if(__4){s.Clear();return true;}
            try{
                Bind();
                __result=Measure(s,____boxLayer,__0,__3);
                s.Heights[__3]=__result;
                return false;
            }catch(Exception ex){s.Clear();Fail(ex.GetType().Name);return true;}
        }
        static void Postfix(float __3,bool __4,float __result){
            // Always let the native renderer draw the winning candidate, including
            // DevTipWraps. Check that its actual height agrees with measurement.
            var s=TipScope.Current;
            if(__4 && s!=null && s.Heights.TryGetValue(__3,out float expected)){
                if(Math.Abs(expected-__result)>.01f)Fail("高度不一致");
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
