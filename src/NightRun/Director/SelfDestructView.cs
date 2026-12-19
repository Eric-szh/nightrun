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
    [HarmonyPatch("NightRun.BattleView","DrawAim",MethodType.Normal)]
    internal static class SelfDestructView {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static Overlay current;
        internal static string Warning(Battle b,Pos p)=>Machines.Preview(b)?.Hint(p);
        internal static void Pulse()=>current?.Pulse();
        internal static void Close(){
            var old=current;
            current=null;
            old?.Dispose();
        }
        static void Postfix(Battle ____b,RectTransform ____aimLayer,float ____cell,float ____ox,float ____oy){
            var plan=Machines.Preview(____b);
            if(plan==null||____cell<=0||____aimLayer==null){
                Close();
                return;
            }
            if(current==null||!ReferenceEquals(current.Aim,____aimLayer)||current.Root==null){
                Close();
                current=new Overlay(____aimLayer);
            }
            current.Sync(plan,____b.Grid,____cell,____ox,____oy);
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
    [HarmonyPatch("NightRun.BattleView","HoverInfo",MethodType.Normal)]
    internal static class SelfDestructHint {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle ____b,int ____hoverX,int ____hoverY,ref string __result){
            if(____hoverX<0||____hoverY<0)return;
            string text=SelfDestructView.Warning(____b,new Pos(____hoverX,____hoverY));
            if(text!=null)__result=string.IsNullOrEmpty(__result)?text:text+"\n"+__result;
        }
    }
    // In-place blasts have no projectile. Reuse the native landing flash, sound
    // and camera shake at the recorded origin even when the source is already down.
    [HarmonyPatch("NightRun.BattleView","PlayGrenade",MethodType.Normal)]
    internal static class SelfDestructFx {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle ____b,BattleEvent __0,ref float __result){
            if(__0.From!=__0.To||!Machines.Active(____b))return true;
            var m=Machines.Of(____b,____b.Find(__0.UnitId));
            if(m?.Detonated!=true||m.BlastOrigin!=__0.To)return true;
            ModReflect.CallStatic(NightRunTypes.View,"BlastLanded",__0.To,MachineSelfDestruct.Radius(m));
            __result=.35f;
            return false;
        }
    }
}
