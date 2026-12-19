using System;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector
{
    // DrawRange can return on a cache hit without clearing its children. Keep
    // our markers under the same pan transform, outside that transient layer.
    [HarmonyPatch("NightRun.BattleView","DrawRange",MethodType.Normal)]
    internal static class FieldMarks
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static Overlay current;

        internal static int Visible(Battle b, Salvage s) =>
            ((s.HasVault?s.Gate(b).Open:b.Containers[s.DoorId].Searched) ? 0 : 1) |
            (s.Found && !s.Helped ? 2 : 0);

        internal static void CloseView()
        {
            Reset();
            SelfDestructView.Close();
            DistrictArt.Clear();
        }

        // DrawRange also runs immediately after the first wall pass. Rebinding
        // its overlay must not tear down the terminal that replaced K08:M08.
        private static void Reset()
        {
            var previous=current;
            current=null;
            previous?.Dispose();
        }

        static void Postfix(Battle ____b, RectTransform ____rangeLayer, float ____cell, float ____ox, float ____oy)
        {
            var s=Salvage.For(____b);
            var core=CoreDefense.For(____b);
            if((s==null&&core==null) || ReferenceEquals(____rangeLayer,null) || ____cell<=0) {
                if(current!=null) Reset();
                return;
            }
            if(current==null || !ReferenceEquals(current.Owner,(object)s??core) || !ReferenceEquals(current.Range,____rangeLayer)) {
                Reset();
                current=new Overlay((object)s??core,____rangeLayer);
            }
            current.Sync(core==null ? (Visible(____b,s)&1) | (Practice.Is(____b)&&Practice.Current.Drop?2:0) : (core.Gate(____b).Open?0:1)|(core.Elapsed<0?4:0),____cell,____ox,____oy);
        }

        private sealed class Overlay
        {
            internal readonly object Owner;
            internal readonly RectTransform Range;
            private readonly RectTransform[] frames=new RectTransform[3];
            private RectTransform layer;
            private float cell,ox,oy;
            private int visible;

            internal Overlay(object s, RectTransform range) { Owner=s; Range=range; }

            internal void Sync(int mask,float size,float x,float y)
            {
                bool moved=cell!=size || ox!=x || oy!=y;
                int changed=(visible^mask) | (moved ? mask : 0);
                if(changed==0) return;
                cell=size;ox=x;oy=y;
                for(int i=0;i<3;i++) {
                    int bit=1<<i;
                    if((changed&bit)==0) continue;
                    var p=Owner is Salvage site ? (i==0?site.Map.Door:site.Job) : (i==0?NorthPlan.Gate:NorthPlan.Center);
                    Render(i,(mask&bit)!=0,x+p.X*size,y+p.Y*size,size);
                }
                visible=mask;
            }

            private static RectTransform Rect(Transform parent,string name)
            {
                var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                r.SetParent(parent,false);
                r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
                return r;
            }

            private void Render(int slot,bool on,float x,float y,float size)
            {
                var frame=frames[slot];
                if(!on) {
                    if(frame!=null) frame.gameObject.SetActive(false);
                    return;
                }
                if(layer==null) {
                    layer=Rect(Range.parent,"Director.FieldMarks");
                    layer.anchoredPosition=Range.anchoredPosition;
                    layer.sizeDelta=Range.sizeDelta;
                    layer.SetSiblingIndex(Range.GetSiblingIndex()+1);
                }
                if(frame==null) {
                    frame=frames[slot]=Rect(layer,"mark");
                    Color ink=slot==0 ? new Color(.82f,.49f,1) : slot==1 ? new Color(.27f,1,.79f) :
                         new Color(1,.82f,.23f);
                    for(int i=0;i<4;i++) {
                        var edge=Rect(frame,"edge");
                        bool horizontal=i<2;
                        float side=i%2;
                        edge.anchorMin=horizontal ? new Vector2(0,side) : new Vector2(side,0);
                        edge.anchorMax=horizontal ? new Vector2(1,side) : new Vector2(side,1);
                        edge.pivot=horizontal ? new Vector2(.5f,side) : new Vector2(side,.5f);
                        edge.sizeDelta=horizontal ? new Vector2(0,3) : new Vector2(3,0);
                        edge.anchoredPosition=Vector2.zero;
                        var image=edge.gameObject.AddComponent<Image>();
                        image.raycastTarget=false;
                        image.color=ink;
                    }
                }
                float pad=Mathf.Round(size*.1f), width=size-2*pad;
                frame.anchoredPosition=new Vector2(x+pad,-y-pad);
                frame.sizeDelta=new Vector2(width,width);
                if(!frame.gameObject.activeSelf) frame.gameObject.SetActive(true);
            }

            internal void Dispose()
            {
                if(layer==null) return;
                layer.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(layer.gameObject);
            }
        }
    }
}
