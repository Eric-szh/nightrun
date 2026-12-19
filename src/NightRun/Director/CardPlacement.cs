using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Keep the native traversal and tie order, but discard a losing candidate
    // once its distance and overlaps cannot beat the incumbent.
    [HarmonyPatch("NightRun.BattleView","PlaceCard",MethodType.Normal)]
    internal static class CardPlacement {
        static bool Prepare(){
        if (DirectorHost.UseLegacy) return false;
            var v=typeof(Battle).Assembly.GetType(Practice.View);
            return v!=null && AccessTools.DeclaredMethod(v,"PlaceCard",new[]{typeof(Rect),typeof(float),typeof(float),
                typeof(float),typeof(float),typeof(List<Rect>),typeof(List<Rect>)})?.ReturnType==typeof(Rect) &&
                AccessTools.Field(v,"_px")!=null && AccessTools.Field(v,"_py")!=null && AccessTools.Field(v,"AreaH")!=null;
        }
        static float Cover(Rect a,Rect b){
            if(a.x>=b.xMax || a.xMax<=b.x || a.y>=b.yMax || a.yMax<=b.y)return 0f;
            return (Math.Min(a.xMax,b.xMax)-Math.Max(a.x,b.x))*(Math.Min(a.yMax,b.yMax)-Math.Max(a.y,b.y));
        }
        static bool Prefix(Rect __0,float __1,float __2,float __3,float __4,List<Rect> __5,List<Rect> __6,
            Battle ____b,float ____cell,float ____px,float ____py,float ___AreaH,ref Rect __result){
            if(!Director.Layout353 || !HiveCommand.InDistrict(____b) || HiveStrip.Playback!=0 ||
                __0.width<1 || __0.height<1 || ____cell<=0)return true;
            float w=__0.width,h=__0.height,x0=____px+2f,y0=40f+____py+2f;
            float xmax=Math.Max(x0,____px+1520f-w-2f),ymax=Math.Max(y0,40f+___AreaH+4f+____py-h-2f);
            Rect best=__0;
            float cost=float.MaxValue;
            void Test(float x,float y){
                Rect r=new Rect(Mathf.Clamp(x,x0,xmax),Mathf.Clamp(y,y0,ymax),w,h);
                float score=Vector2.Distance(r.center,new Vector2(__2,__3));
                if(score>=cost)return;
                for(int i=0;i<__5.Count;i++){
                    score+=10f*Cover(r,__5[i]);if(score>=cost)return;
                }
                for(int i=0;i<__6.Count;i++){
                    score+=Cover(r,__6[i]);if(score>=cost)return;
                }
                if(score<cost){best=r;cost=score;}
            }
            Test(__2-w/2f,__3-h-4f);Test(__2-w/2f,__4);
            Test(__1-w-4f,__3);Test(__1+____cell+4f,__3);
            for(float y=y0;y<=ymax;y+=h/2f)
                for(float x=x0;x<=xmax;x+=w/3f)Test(x,y);
            __result=best;return false;
        }
    }
}
