using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector {
    // DrawAim clears its children even on a hover-only refresh. Stay on the
    // same pan transform but outside the native layer's destruction cycle.
    internal static class SelfDestructView {
        static Overlay current;
        internal static string Warning(Battle b,Pos p)=>Machines.Preview(b)?.Hint(p);
        internal static void Pulse()=>current?.Pulse();
        internal static void Close(){
            var old=current;
            current=null;
            old?.Dispose();
        }
        internal static void After(Battle battle,RectTransform aimLayer,float cell,float ox,float oy){
            var plan=Machines.Preview(battle);
            if(plan==null||cell<=0||aimLayer==null){
                Close();
                return;
            }
            if(current==null||!ReferenceEquals(current.Aim,aimLayer)||current.Root==null){
                Close();
                current=new Overlay(aimLayer);
            }
            current.Sync(plan,battle.Grid,cell,ox,oy);
        }

        sealed class Overlay {
            internal readonly RectTransform Aim,Root;
            readonly BlastTiles next,urgent;
            readonly List<Badge> badges=new List<Badge>();
            BlastPreview shown;
            float cell,ox,oy;
            bool flashing;

            internal Overlay(RectTransform aim){
                Aim=aim;
                Root=DistrictArt.Rect(aim.parent,"Director.SelfDestruct",0,0,0,0);
                Root.SetSiblingIndex(aim.GetSiblingIndex()+1);
                next=Layer("next",new Color(1,.48f,.03f,.20f));
                urgent=Layer("due",new Color(1,.08f,.04f,1));
            }
            BlastTiles Layer(string name,Color ink){
                var tiles=DistrictArt.Rect(Root,name,0,0,0,0).gameObject.AddComponent<BlastTiles>();
                tiles.raycastTarget=false;
                tiles.color=ink;
                return tiles;
            }
            internal void Sync(BlastPreview plan,Grid grid,float size,float x,float y){
                if(ReferenceEquals(shown,plan)&&cell==size&&ox==x&&oy==y)return;
                Root.anchoredPosition=Aim.anchoredPosition+new Vector2(x,-y);
                Root.sizeDelta=new Vector2(grid.W*size,grid.H*size);
                next.Set(plan,false,size,Root.sizeDelta);
                urgent.Set(plan,true,size,Root.sizeDelta);
                flashing=urgent.Visible;
                Pulse();
                for(int i=0;i<plan.Fuses.Count;i++){
                    if(i==badges.Count)badges.Add(new Badge(Root));
                    badges[i].Show(plan.Fuses[i],size);
                }
                for(int i=plan.Fuses.Count;i<badges.Count;i++)badges[i].Hide();
                shown=plan;cell=size;ox=x;oy=y;
            }
            internal void Pulse(){
                // Tint the single red batch without rebuilding its vertices or the text.
                if(flashing&&urgent!=null)
                    urgent.canvasRenderer.SetAlpha(.23f+.09f*Mathf.Sin(Time.unscaledTime*8));
            }
            internal void Dispose(){
                if(Root==null)return;
                Root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(Root.gameObject);
            }
        }

        sealed class Badge {
            delegate TextMeshProUGUI MakeText(Transform parent,float x,float y,float w,float h,float size,
                TextAlignmentOptions align,Color ink,string text);
            static readonly MakeText Text=(MakeText)AccessTools.Method(typeof(Battle).Assembly.GetType("NightRun.Ui",true),"Text")
                .CreateDelegate(typeof(MakeText));
            readonly Image background;
            readonly TextMeshProUGUI label;
            internal Badge(RectTransform parent){
                var rect=DistrictArt.Rect(parent,"fuse",0,0,0,0);
                background=DistrictArt.Picture(rect,null,Color.white);
                label=Text(rect,0,0,1,1,1,TextAlignmentOptions.Center,Color.white,"");
                label.raycastTarget=false;
            }
            internal void Show(BlastPreview.Fuse fuse,float cell){
                var rect=background.rectTransform;
                rect.anchoredPosition=new Vector2(fuse.Origin.X*cell,-fuse.Origin.Y*cell);
                rect.sizeDelta=label.rectTransform.sizeDelta=new Vector2(cell,.38f*cell);
                background.color=fuse.Due?new Color(.78f,.045f,.02f,.96f):new Color(.65f,.28f,.015f,.96f);
                label.fontSize=.218f*cell;
                label.text=fuse.Due?"本轮自爆":"下轮自爆";
                rect.gameObject.SetActive(true);
            }
            internal void Hide()=>background.gameObject.SetActive(false);
        }
    }

    // One UGUI mesh per urgency level, independent of the number of affected cells.
    internal sealed class BlastTiles : MaskableGraphic {
        readonly List<Pos> cells=new List<Pos>();
        float size;
        internal bool Visible=>cells.Count!=0;
        internal void Set(BlastPreview plan,bool due,float cell,Vector2 bounds){
            cells.Clear();
            foreach(var entry in plan.Tiles)if(entry.Value==due)cells.Add(entry.Key);
            size=cell;
            rectTransform.sizeDelta=bounds;
            gameObject.SetActive(Visible);
            if(Visible)SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh){
            mesh.Clear();
            Color32 ink=color;
            foreach(var p in cells){
                float x=p.X*size+1,y=-p.Y*size-1,w=size-2;
                int n=mesh.currentVertCount;
                mesh.AddVert(new Vector3(x,y-w),ink,Vector4.zero);
                mesh.AddVert(new Vector3(x,y),ink,Vector4.zero);
                mesh.AddVert(new Vector3(x+w,y),ink,Vector4.zero);
                mesh.AddVert(new Vector3(x+w,y-w),ink,Vector4.zero);
                mesh.AddTriangle(n,n+1,n+2);
                mesh.AddTriangle(n+2,n+3,n);
            }
        }
    }
    internal static class SelfDestructHint {
        internal static void After(Battle battle,int hoverX,int hoverY,ref string result){
            if(hoverX<0||hoverY<0)return;
            string text=SelfDestructView.Warning(battle,new Pos(hoverX,hoverY));
            if(text!=null)result=string.IsNullOrEmpty(result)?text:text+"\n"+result;
        }
    }
    // In-place blasts have no projectile. Reuse the native landing flash, sound
    // and camera shake at the recorded origin even when the source is already down.
    internal static class SelfDestructFx {
        internal static bool Allow(Battle battle,BattleEvent e,ref float result){
            if(e.From!=e.To||!Machines.Active(battle))return true;
            var m=Machines.Of(battle,battle.Find(e.UnitId));
            if(m?.Detonated!=true||m.BlastOrigin!=e.To)return true;
            ModReflect.CallStatic(NightRunTypes.View,"BlastLanded",e.To,MachineSelfDestruct.Radius(m));
            result=.35f;
            return false;
        }
    }
}
