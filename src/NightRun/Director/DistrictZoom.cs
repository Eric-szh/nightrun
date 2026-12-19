using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using Grid=NightRun.Rules.Grid;

namespace NightRunRatDirector
{
    // FinishZoom sets _zoomAnchor and calls Build(), then Refresh(true).
    // Only replace the Build step. Native Refresh keeps control of units,
    // previews, tooltips and combat state. Regular Open/Reopen still build.
    [HarmonyPatch("NightRun.BattleView","Build",MethodType.Normal)]
    internal static class DistrictZoom
    {
        delegate void Layout(Grid grid,float cell,out float ox,out float oy,out float maxX,out float maxY);
        static Layout layout;
        static Action applyPan;
        static Func<int> signature;
        static bool warned;
        static readonly ConditionalWeakTable<RectTransform,Board> boards=new ConditionalWeakTable<RectTransform,Board>();

        static bool Prepare(){
        if (DirectorHost.UseLegacy) return false;
            var view=typeof(Battle).Assembly.GetType(Practice.View);
            if(view==null || AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"Build",Type.EmptyTypes)==null ||
                AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"ApplyPan",Type.EmptyTypes)==null)return false;
            var f=typeof(float).MakeByRefType();
            if(AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"Layout",new[]{typeof(Grid),typeof(float),f,f,f,f})==null)return false;
            static bool Has(string name,Type type){
                var field=AccessTools.DeclaredField(typeof(Battle).Assembly.GetType(Practice.View),"_"+name);
                return field!=null && field.IsStatic && field.FieldType==type;
            }
            foreach(string field in new[]{"view","pan","panFree","floorLayer","tintLayer","clickLayer"})
                if(!Has(field,typeof(RectTransform)))return false;
            foreach(string field in new[]{"cell","cellFit","cellZoomMax","zoomCell","ox","oy","px","py","pxMax","pyMax","tpx","tpy"})
                if(!Has(field,typeof(float)))return false;
            foreach(string field in new[]{"zoomAnchor","panReset","bigRoom","playing"})
                if(!Has(field,typeof(bool)))return false;
            return Has("b",typeof(Battle)) && Has("rangeSig",typeof(string)) &&
                   Has("lightOk",typeof(bool)) && Has("globalSig",typeof(int)) &&
                   Has("objS",typeof(List<RectTransform>)) && Has("topS",typeof(List<RectTransform>)) &&
                   AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"GlobalSig",Type.EmptyTypes)?.ReturnType==typeof(int) &&
                   Has("zoomGrid",typeof(Vector2)) && Has("zoomView",typeof(Vector2));
        }

        // ModReflect is available only after registration, not at PatchAll.
        internal static void Bind(){
            var view=typeof(Battle).Assembly.GetType(Practice.View);
            layout??=ModReflect.StaticMethod<Layout>(view,"Layout");
            applyPan??=ModReflect.StaticMethod<Action>(view,"ApplyPan");
            signature??=ModReflect.StaticMethod<Func<int>>(view,"GlobalSig");
        }

        // Static entries share the top-left coordinate space of the board.
        // A native cell redraw creates fresh children with a fresh base pose.
        sealed class Pose {
            internal Vector2 At;
            internal Vector3 Scale;
            internal float Size;
        }
        sealed class Board {
            readonly ConditionalWeakTable<RectTransform,Pose> poses=new ConditionalWeakTable<RectTransform,Pose>();
            internal int Resize(List<RectTransform> slots,float before,Vector2 origin,float target,Vector2 next){
                int moved=0;
                for(int i=0;i<slots.Count;i++){
                    var parent=slots[i];
                    if(parent==null)return -1;
                    for(int j=parent.childCount-1;j>=0;j--){
                        var r=parent.GetChild(j) as RectTransform;
                        if(r==null || r.anchorMin!=Vector2.up || r.anchorMax!=Vector2.up)return -1;
                        if(!r.gameObject.activeSelf)continue;
                        if(!poses.TryGetValue(r,out var p)){
                            p=new Pose{At=r.anchoredPosition-origin,Scale=r.localScale,Size=before};
                            poses.Add(r,p);
                        }
                        float s=target/p.Size;
                        r.anchoredPosition=next+p.At*s;
                        r.localScale=new Vector3(p.Scale.x*s,p.Scale.y*s,p.Scale.z);
                        moved++;
                    }
                }
                return moved;
            }
            internal Battle Room;
            internal RectTransform Floor,Tint,Click,Outside,Tip;
            internal Vector2 Origin,OutsideAt,TipAt,ViewSize;
            internal float Cell;
            internal bool Valid(RectTransform pan,RectTransform floor,RectTransform tint,RectTransform click){
                return Floor==floor && Tint==tint && Click==click && Outside!=null &&
                    Floor.parent==pan && Tint.parent==pan && Click.parent==pan && Outside.parent==pan;
            }
            internal void Set(float scale,Vector2 offset){
                var size=new Vector3(scale,scale,1f);
                Floor.localScale=Tint.localScale=Click.localScale=Outside.localScale=size;
                Floor.anchoredPosition=Tint.anchoredPosition=Click.anchoredPosition=offset;
                Outside.anchoredPosition=OutsideAt*scale+offset;
                if(Tip!=null){
                    Tip.localScale=size;
                    Tip.anchoredPosition=TipAt*scale+offset;
                }
            }
        }

        static bool Prefix(Battle ____b,bool ____bigRoom,bool ____panReset,bool ____playing,ref bool ____zoomAnchor,
            Vector2 ____zoomGrid,Vector2 ____zoomView,float ____zoomCell,float ____cellFit,float ____cellZoomMax,
            RectTransform ____view,RectTransform ____pan,RectTransform ____panFree,
            RectTransform ____floorLayer,RectTransform ____tintLayer,RectTransform ____clickLayer,
            bool ____lightOk,ref int ____globalSig,List<RectTransform> ____objS,List<RectTransform> ____topS,
            ref float ____cell,ref float ____ox,ref float ____oy,ref float ____pxMax,ref float ____pyMax,
            ref float ____px,ref float ____py,ref float ____tpx,ref float ____tpy,ref string ____rangeSig)
        {
            if(!____zoomAnchor || ____panReset || !____bigRoom || ____playing ||
               !HiveCommand.InDistrict(____b) || HiveStrip.Playback!=0 || !Director.HiveAvailable)return true;
            if(____pan==null || ____view==null || ____panFree==null || ____floorLayer==null ||
               ____tintLayer==null || ____clickLayer==null || ____pan.parent!=____view || ____cell<=0)return true;
            try{
                if(!boards.TryGetValue(____pan,out var board)){
                    var outside=____pan.Find("outside") as RectTransform;
                    if(outside==null || ____floorLayer.anchoredPosition!=Vector2.zero ||
                       ____tintLayer.anchoredPosition!=Vector2.zero || ____clickLayer.anchoredPosition!=Vector2.zero ||
                       ____floorLayer.localScale!=Vector3.one || ____tintLayer.localScale!=Vector3.one ||
                       ____clickLayer.localScale!=Vector3.one)return true;
                    var tip=____pan.Find("Director.ChipHint") as RectTransform;
                    board=new Board{Room=____b,Floor=____floorLayer,Tint=____tintLayer,Click=____clickLayer,
                        Cell=____cell,Origin=new Vector2(____ox,-____oy),ViewSize=____view.rect.size,
                        Outside=outside,OutsideAt=outside.anchoredPosition,Tip=tip,
                        TipAt=tip==null?Vector2.zero:tip.anchoredPosition};
                    boards.Add(____pan,board);
                }
                if(!ReferenceEquals(board.Room,____b) || board.ViewSize!=____view.rect.size ||
                   !board.Valid(____pan,____floorLayer,____tintLayer,____clickLayer))return true;
                if(layout==null || applyPan==null || signature==null)Bind();
                float cell=Mathf.Clamp(Mathf.Round(____zoomCell),____cellFit,____cellZoomMax);
                layout(____b.Grid,cell,out var ox,out var oy,out var maxX,out var maxY);
                float boardY=-____view.anchoredPosition.y;
                // Always transform the original geometry. No cumulative rounding
                // error, including after repeated minimum/maximum zoom cycles.
                float scale=cell/board.Cell;
                var offset=new Vector2(ox,-oy)-board.Origin*scale;
                var pos=board.OutsideAt*scale+offset;
                var end=board.Outside.rect.size*scale;
                // A bag relayout can start a new board at a large zoom. If the
                // old outside mask cannot cover a smaller size, rebuild once.
                if(pos.x>0 || pos.y< -boardY || pos.x+end.x<board.ViewSize.x+maxX ||
                   end.y-pos.y<boardY+board.ViewSize.y+maxY)return true;
                board.Set(scale,offset);
                int kept=0;
                // Only advance the size component of an otherwise current
                // signature. Leave cell differences and all dynamic work to
                // the native Refresh. Machines also own a separate hood layer.
                if(____lightOk && ____b.Machines.Count==0 && ____objS.Count==____b.Grid.Count &&
                   ____topS.Count==____objS.Count && ____globalSig==signature()){
                    var oldAt=new Vector2(____ox,-____oy);
                    var nextAt=new Vector2(ox,-oy);
                    int a=board.Resize(____objS,____cell,oldAt,cell,nextAt);
                    int b=board.Resize(____topS,____cell,oldAt,cell,nextAt);
                    if(a>=0 && b>=0)kept=a+b;
                }
                ____cell=cell;____ox=ox;____oy=oy;____pxMax=maxX;____pyMax=maxY;
                if(kept>0){
                    ____globalSig=signature();
                }
                ____px=____tpx=Mathf.Round(Mathf.Clamp(ox+____zoomGrid.x*cell-____zoomView.x,0,maxX));
                ____py=____tpy=Mathf.Round(Mathf.Clamp(oy+____zoomGrid.y*cell-boardY-____zoomView.y,0,maxY));
                ____rangeSig=null;
                DistrictArt.For(____b)?.ResizeWalls(cell);
                applyPan();
                if(!____panFree.gameObject.activeSelf)____panFree.gameObject.SetActive(true);
                ____zoomAnchor=false;
                return false;
            }catch(Exception ex){
                if(!warned){warned=true;Director.Warn("地图缩放沿用原版重建 "+ex.GetType().Name);}
                return true;
            }
        }
    }
}
