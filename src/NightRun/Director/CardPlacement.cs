using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Keep the native traversal and tie order, but discard a losing candidate
    // once its distance and overlaps cannot beat the incumbent.
    internal static class CardPlacement {
        static float Cover(Rect a,Rect b){
            if(a.x>=b.xMax || a.xMax<=b.x || a.y>=b.yMax || a.yMax<=b.y)return 0f;
            return (Math.Min(a.xMax,b.xMax)-Math.Max(a.x,b.x))*(Math.Min(a.yMax,b.yMax)-Math.Max(a.y,b.y));
        }
        internal static bool Allow(Rect sourceR,float left,float cx,float top,float foot,List<Rect> placed,List<Rect> bodies,
            Battle battle,float cell,float px,float py,float AreaH,ref Rect result){
            if(!Director.Layout353 || !HiveCommand.InDistrict(battle) || HiveStrip.Playback!=0 ||
                sourceR.width<1 || sourceR.height<1 || cell<=0)return true;
            float w=sourceR.width,h=sourceR.height,x0=px+2f,y0=40f+py+2f;
            float xmax=Math.Max(x0,px+1520f-w-2f),ymax=Math.Max(y0,40f+AreaH+4f+py-h-2f);
            Rect best=sourceR;
            float cost=float.MaxValue;
            void Test(float x,float y){
                Rect r=new Rect(Mathf.Clamp(x,x0,xmax),Mathf.Clamp(y,y0,ymax),w,h);
                float score=Vector2.Distance(r.center,new Vector2(cx,top));
                if(score>=cost)return;
                for(int i=0;i<placed.Count;i++){
                    score+=10f*Cover(r,placed[i]);if(score>=cost)return;
                }
                for(int i=0;i<bodies.Count;i++){
                    score+=Cover(r,bodies[i]);if(score>=cost)return;
                }
                if(score<cost){best=r;cost=score;}
            }
            Test(cx-w/2f,top-h-4f);Test(cx-w/2f,foot);
            Test(left-w-4f,top);Test(left+cell+4f,top);
            for(float y=y0;y<=ymax;y+=h/2f)
                for(float x=x0;x<=xmax;x+=w/3f)Test(x,y);
            result=best;return false;
        }
    }
}
