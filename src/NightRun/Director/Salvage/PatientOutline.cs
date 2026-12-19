using System;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // DrawCells selects the dynamic cell layer before BodyKey, then paints the
    // body over it. The native redraw therefore removes the mark with the body.
    [HarmonyPatch("NightRun.BattleView","BodyKey",MethodType.Normal)]
    internal static class PatientOutline {
        static Func<string,Color,float,float,bool> drawMark;
        static Func<string,float> nativeScale;
        static Func<string,Sprite> outline;
        static readonly Type View=typeof(Battle).Assembly.GetType(Practice.View);
        internal static bool Ready {get;private set;}
        internal static void PrepareScale()=>nativeScale??=ModReflect.StaticMethod<Func<string,float>>(View,"NativeScale");
        internal static void PrepareMark()=>drawMark??=ModReflect.StaticMethod<Func<string,Color,float,float,bool>>(View,"DrawMark");
        internal static void PrepareOutline()=>outline??=ModReflect.StaticMethod<Func<string,Sprite>>(View,"OutlineOf");
        internal static void WarmBody(){
            // Only populate NightRun's own sprite cache. No display objects,
            // visibility changes, simulated rescue or early discovery.
            PrepareOutline();
            Ready=outline("nr_body")!=null;
        }

        static bool Prepare(){
        if (DirectorHost.UseLegacy) return false;
            var view=typeof(Battle).Assembly.GetType(Practice.View);
            return AccessTools.DeclaredMethod(view,"BodyKey")!=null&&AccessTools.Field(view,"ColCrateMark")!=null&&
                   AccessTools.DeclaredMethod(view,"DrawMark")!=null&&AccessTools.DeclaredMethod(view,"NativeScale")!=null;
        }

        static void Postfix(Unit __0,string __result,Battle ____b,RectTransform ____objectLayer,
                            Color ___ColCrateMark,float ____ox,float ____oy,float ____cell){
            if(__0?.Id!=Vault.PatientId||HiveStrip.Playback!=0)return;
            var site=Salvage.For(____b);
            if(site?.Waiting!=true||!ReferenceEquals(site.Patient,__0)||____objectLayer==null)return;
                PrepareScale();PrepareMark();
                Draw(__result,___ColCrateMark,____objectLayer,____cell,
                    ____ox+site.Job.X*____cell,____oy+site.Job.Y*____cell);

        }
        static void Draw(string __result,Color ___ColCrateMark,RectTransform ____objectLayer,float ____cell,float x,float y){
            int index=____objectLayer.childCount;
            if(!drawMark(__result,___ColCrateMark,x,y)||____objectLayer.childCount!=index+1)return;
            // DrawMark fits a crate to one tile. Sprite scales the body about
            // the bottom center of the tile, including art wider than 144 px.
            float scale=nativeScale(__result);
            if(scale==1||!(____objectLayer.GetChild(index) is RectTransform edge))return;
            var foot=new Vector2(x+____cell*.5f,-y-____cell);
            edge.anchoredPosition=foot+(edge.anchoredPosition-foot)*scale;
            edge.sizeDelta*=scale;
        }
    }
}
