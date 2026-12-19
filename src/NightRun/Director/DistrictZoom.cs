using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NightRun.Rules;
using UnityEngine;
using Grid=NightRun.Rules.Grid;

namespace NightRunRatDirector
{
    // FinishZoom sets _zoomAnchor and calls Build(), then Refresh(true).
    // Only replace the Build step. Native Refresh keeps control of units,
    // previews, tooltips and combat state. Regular Open/Reopen still build.
    internal static class DistrictZoom
    {
        delegate void Layout(Grid grid,float cell,out float ox,out float oy,out float maxX,out float maxY);
        static Layout layout;
        static Action applyPan;
        static Func<int> signature;
        static bool warned;
        static readonly ConditionalWeakTable<RectTransform,Board> boards=new ConditionalWeakTable<RectTransform,Board>();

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

        internal static bool Allow(Battle battle,bool bigRoom,bool panReset,bool playing,ref bool zoomAnchor,
            Vector2 zoomGrid,Vector2 zoomView,float zoomCell,float cellFit,float cellZoomMax,
            RectTransform view,RectTransform pan,RectTransform panFree,
            RectTransform floorLayer,RectTransform tintLayer,RectTransform clickLayer,
            bool lightOk,ref int globalSig,List<RectTransform> objS,List<RectTransform> topS,
            ref float sourceCell,ref float sourceOx,ref float sourceOy,ref float pxMax,ref float pyMax,
            ref float px,ref float py,ref float tpx,ref float tpy,ref string rangeSig)
        {
            if(!zoomAnchor || panReset || !bigRoom || playing ||
               !HiveCommand.InDistrict(battle) || HiveStrip.Playback!=0 || !Director.HiveAvailable)return true;
            if(pan==null || view==null || panFree==null || floorLayer==null ||
               tintLayer==null || clickLayer==null || pan.parent!=view || sourceCell<=0)return true;
            try{
                if(!boards.TryGetValue(pan,out var board)){
                    var outside=pan.Find("outside") as RectTransform;
                    if(outside==null || floorLayer.anchoredPosition!=Vector2.zero ||
                       tintLayer.anchoredPosition!=Vector2.zero || clickLayer.anchoredPosition!=Vector2.zero ||
                       floorLayer.localScale!=Vector3.one || tintLayer.localScale!=Vector3.one ||
                       clickLayer.localScale!=Vector3.one)return true;
                    var tip=pan.Find("Director.ChipHint") as RectTransform;
                    board=new Board{Room=battle,Floor=floorLayer,Tint=tintLayer,Click=clickLayer,
                        Cell=sourceCell,Origin=new Vector2(sourceOx,-sourceOy),ViewSize=view.rect.size,
                        Outside=outside,OutsideAt=outside.anchoredPosition,Tip=tip,
                        TipAt=tip==null?Vector2.zero:tip.anchoredPosition};
                    boards.Add(pan,board);
                }
                if(!ReferenceEquals(board.Room,battle) || board.ViewSize!=view.rect.size ||
                   !board.Valid(pan,floorLayer,tintLayer,clickLayer))return true;
                if(layout==null || applyPan==null || signature==null)Bind();
                float cell=Mathf.Clamp(Mathf.Round(zoomCell),cellFit,cellZoomMax);
                layout(battle.Grid,cell,out var ox,out var oy,out var maxX,out var maxY);
                float boardY=-view.anchoredPosition.y;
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
                if(lightOk && battle.Machines.Count==0 && objS.Count==battle.Grid.Count &&
                   topS.Count==objS.Count && globalSig==signature()){
                    var oldAt=new Vector2(sourceOx,-sourceOy);
                    var nextAt=new Vector2(ox,-oy);
                    int a=board.Resize(objS,sourceCell,oldAt,cell,nextAt);
                    int b=board.Resize(topS,sourceCell,oldAt,cell,nextAt);
                    if(a>=0 && b>=0)kept=a+b;
                }
                sourceCell=cell;sourceOx=ox;sourceOy=oy;pxMax=maxX;pyMax=maxY;
                if(kept>0){
                    globalSig=signature();
                }
                px=tpx=Mathf.Round(Mathf.Clamp(ox+zoomGrid.x*cell-zoomView.x,0,maxX));
                py=tpy=Mathf.Round(Mathf.Clamp(oy+zoomGrid.y*cell-boardY-zoomView.y,0,maxY));
                rangeSig=null;
                DistrictArt.For(battle)?.ResizeWalls(cell);
                applyPan();
                if(!panFree.gameObject.activeSelf)panFree.gameObject.SetActive(true);
                zoomAnchor=false;
                return false;
            }catch(Exception ex){
                if(!warned){warned=true;Director.Warn("地图缩放沿用原版重建 "+ex.GetType().Name);}
                return true;
            }
        }
    }
}
