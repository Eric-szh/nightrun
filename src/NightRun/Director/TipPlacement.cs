using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Same candidate order and scoring as the 0.3.5.3 layout. Stop scoring
    // as soon as the nonnegative terms already exceed the best position.
    [HarmonyPatch("NightRun.BattleView","PlaceBoxScored",MethodType.Normal)]
    internal static class TipPlacement {
        struct Block {
            internal float L,T,R,B,Weight;
            internal Block(float x,float y,float w,float h,float weight=1){
                L=x;T=y;R=x+w;B=y+h;Weight=weight;
            }
            internal Block(Rect r,float pad):this(r.x-pad,r.y-pad,r.width+2*pad,r.height+2*pad){}
            internal float Area(float x,float y,float right,float bottom){
                if(x>=R || y>=B || right<=L || bottom<=T)return 0;
                return (Math.Min(right,R)-Math.Max(x,L))*(Math.Min(bottom,B)-Math.Max(y,T));
            }
        }
        struct Segment {
            internal float X,Y,DX,DY,Len;
            internal Segment(Vector2 a,Vector2 b){
                X=a.x;Y=a.y;DX=b.x-a.x;DY=b.y-a.y;
                Len=Mathf.Sqrt(DX*DX+DY*DY);
            }
            static bool Clip(float d,float gap,ref float from,ref float to){
                if(Math.Abs(d)<1e-6f)return gap>=0;
                float t=gap/d;
                if(d<0)from=Math.Max(from,t);else to=Math.Min(to,t);
                return from<to;
            }
            internal float Inside(float left,float top,float right,float bottom){
                float a=0,b=1;
                return Clip(-DX,X-left,ref a,ref b)&&Clip(DX,right-X,ref a,ref b)&&
                       Clip(-DY,Y-top,ref a,ref b)&&Clip(DY,bottom-Y,ref a,ref b)?(b-a)*Len:0;
            }
        }
        // Pure numeric scratch. No transforms or battle objects survive a call.
        static readonly List<Block> people=new List<Block>(32),tags=new List<Block>(32),cells=new List<Block>(128);
        static readonly List<Segment> lines=new List<Segment>(64);
        static readonly List<float> xs=new List<float>(80),ys=new List<float>(80);
        static void Lines(List<KeyValuePair<Vector2,Vector2>> input){
            foreach(var pair in input)lines.Add(new Segment(pair.Key,pair.Value));
        }
        static bool Prepare(){
        if (DirectorHost.UseLegacy) return false;
            var f=typeof(float).MakeByRefType();
            if(AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"PlaceBoxScored",
                new[]{typeof(Pos),typeof(float),typeof(float),typeof(Dictionary<Pos,float>),f,f})?.ReturnType!=typeof(float))return false;
            foreach(var name in new[]{"_b","_playing","_cell","_ox","_oy","_px","_py","AreaH","_badgeRect","_menuRect","_menu","_tagRects","_lineSegs","_aimSegs"})
                if(AccessTools.DeclaredField(typeof(Battle).Assembly.GetType(Practice.View),name)==null)return false;
            return true;
        }
        static bool Prefix(Pos __0,float __1,float __2,Dictionary<Pos,float> __3,ref float __4,ref float __5,ref float __result,
            Battle ____b,bool ____playing,float ____cell,float ____ox,float ____oy,float ____px,float ____py,float ___AreaH,
            Rect? ____badgeRect,Rect? ____menuRect,GameObject ____menu,List<Rect> ____tagRects,
            List<KeyValuePair<Vector2,Vector2>> ____lineSegs,List<KeyValuePair<Vector2,Vector2>> ____aimSegs){
            if(!Director.Layout353 || ____playing || ____cell<=0 || HiveStrip.Playback!=0 || !HiveCommand.InDistrict(____b))return true;
            float c=____cell;
            people.Clear();cells.Clear();tags.Clear();lines.Clear();
            foreach(var u in ____b.Units)if(!u.Down)
                people.Add(new Block(____ox+u.Pos.X*c-3,____oy+u.Pos.Y*c-c*.75f-3,c+6,c*1.75f+6));
            if(____badgeRect.HasValue)people.Add(new Block(____badgeRect.Value,3));
            if(____menu!=null && ____menuRect.HasValue)people.Add(new Block(____menuRect.Value,3));
            foreach(var r in ____tagRects)tags.Add(new Block(r,2));
            Lines(____lineSegs);Lines(____aimSegs);
            if(__3!=null)foreach(var kv in __3){
                if(!(kv.Value>=0))return true;
                cells.Add(new Block(____ox+kv.Key.X*c,____oy+kv.Key.Y*c,c,c,kv.Value));
            }
            __result=Solve(____ox+__0.X*c,____oy+__0.Y*c,__1,__2,c,____px,____py,___AreaH,out __4,out __5);
            return false;
        }
        static float Solve(float ax,float ay,float w,float h,float c,float px,float py,float areaH,out float x,out float y){
            float left=px+2,top=40+py+2,right=Math.Max(left,px+1520-w-2),bottom=Math.Max(top,40+areaH+4+py-h-4);
            float head=ay-c*.75f,foot=head+c*1.75f,area=c*c,best=float.MaxValue,bx=0,by=0;
            void Test(float tx,float ty,float bias){
                float l=Mathf.Clamp(tx,left,right),t=Mathf.Clamp(ty,top,bottom),r=l+w,b=t+h;
                float dx=Math.Max(0,Math.Max(ax-r,l-(ax+c))),dy=Math.Max(0,Math.Max(head-b,t-foot));
                float dist=Mathf.Sqrt(dx*dx+dy*dy)/c*5;
                if(dist+bias>=best)return;
                float hits=0;
                for(int i=0;i<people.Count;i++){
                    hits+=people[i].Area(l,t,r,b);
                    if(hits>0 && hits/area*100000>=best)return;
                }
                float penalty=hits/area*100000;
                if(penalty+dist+bias>=best)return;
                float soft=0;
                for(int i=0;i<tags.Count;i++)soft+=tags[i].Area(l,t,r,b)/area*40;
                for(int i=0;i<lines.Count;i++)soft+=lines[i].Inside(l,t,r,b)/c*3;
                float cover=soft*area;
                if(penalty+cover/area+dist+bias>=best)return;
                for(int i=0;i<cells.Count;i++){
                    Block k=cells[i];cover+=k.Area(l,t,r,b)*k.Weight;
                }
                float score=penalty+cover/area+dist+bias;
                if(score<best){best=score;bx=l;by=t;}
            }
            for(int i=0;i<16;i++){
                int j=i%8;
                float d=(i/8)*c;
                float tx=j==2||j==3?ax:j%2==0?ax+c+8+d:ax-w-8-d;
                float ty=j<2?ay:j==2||j==4||j==5?ay-h-8-d:ay+c+8+d;
                Test(tx,ty,i*.001f);
            }
            float step=Math.Max(16,Mathf.Round(c*.5f));
            for(float ty=top;ty<=bottom+step-1;ty+=step)
                for(float tx=2;tx<=right+step-1;tx+=step)Test(tx,ty,.02f);
            xs.Clear();ys.Clear();
            xs.Add(ax+c+8);xs.Add(ax-w-8);xs.Add(ax);xs.Add(ax+c-w);xs.Add(left);xs.Add(right);
            ys.Add(foot+8);ys.Add(head-h-8);ys.Add(ay);ys.Add(ay+c-h);ys.Add(top);ys.Add(bottom);
            foreach(var p in people){xs.Add(p.R);xs.Add(p.L-w);ys.Add(p.B);ys.Add(p.T-h);}
            foreach(float tx in xs)foreach(float ty in ys)Test(tx,ty,.03f);
            x=bx;y=by;
            return best;
        }
    }
}
