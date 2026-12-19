using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector
{
    // Prepare blank, single-use UI parts. No live child is ever returned to
    // this store. NightRun owns the part and all of its teardown after Take.
    internal static class RoomParts
    {
        const int Pairs=800, Pictures=1344, Reserve=128;
        internal static int ReadyCells=>statics.Count+dynamicParts.Count;
        internal static int ReadyImages=>images.Count;
        static readonly Stack<RectTransform> statics=new Stack<RectTransform>(Pairs);
        static readonly Stack<RectTransform> dynamicParts=new Stack<RectTransform>(Pairs);
        static readonly Stack<Image> images=new Stack<Image>(Pictures);
        static RectTransform root, boxes, panels;
        static bool route,failed;
        static readonly WeakReference<Battle> owner=new WeakReference<Battle>(null);
        internal static void Route(bool district){
            if(!district){Cancel();return;}
            if(route)return;
            route=true;owner.SetTarget(null);
        }
        internal static void Enter(Battle battle){
            route=false;owner.SetTarget(battle);
        }
        internal static void Cancel(){
            route=failed=false;owner.SetTarget(null);

            statics.Clear();dynamicParts.Clear();images.Clear();
            if(!ReferenceEquals(root,null)&&root!=null)UnityEngine.Object.Destroy(root.gameObject);
            root=boxes=panels=null;
        }
        static void Init(){
            root=(RectTransform)new GameObject("Director.Pending",typeof(RectTransform)).transform;
            root.gameObject.SetActive(false);
            boxes=DistrictArt.Rect(root,"cells",0,0,0,0);
            panels=DistrictArt.Rect(root,"images",0,0,0,0);
        }
        internal static void Tick(Battle visible){
            if(failed || !Director.HiveAvailable || HiveStrip.Playback!=0)return;
            if(route){
                if(visible!=null || statics.Count+dynamicParts.Count>=Pairs*2 && images.Count>=Pictures)return;
            }else if(images.Count>=Reserve || visible==null || !HiveCommand.InDistrict(visible) ||
                     !owner.TryGetTarget(out var active) || !ReferenceEquals(visible,active))return;
            Slice();
        }
        // Bounded both by work and elapsed time. No catch-up at entry.
        internal static void Slice(){
            long start=Stopwatch.GetTimestamp(), budget=Stopwatch.Frequency/(route?500:4000);
            try{
                if(root==null){
                    statics.Clear();dynamicParts.Clear();images.Clear();
                    Init();
                }
                int limit=route?64:4;
                for(int i=0;i<limit && Stopwatch.GetTimestamp()-start<budget;i++){
                    if(route && statics.Count+dynamicParts.Count<Pairs*2 &&
                       (images.Count>=Pictures || statics.Count+dynamicParts.Count<=images.Count)){
                        bool first=statics.Count<=dynamicParts.Count;
                        (first?statics:dynamicParts).Push(DistrictArt.Rect(boxes,first?"cs":"cd",0,0,0,0));
                    }else if(images.Count<(route?Pictures:Reserve)){
                        var part=DistrictArt.Rect(panels,"box",0,0,0,0).gameObject.AddComponent<Image>();
                        part.raycastTarget=false;
                        images.Push(part);
                    }else break;
                }
            }catch(Exception ex){
                Cancel();failed=true;
                Director.Warn("界面预备停用，沿用原版创建 "+ex.GetType().Name);
                return;
            }
        }
        static bool Available(Battle b){
            return DirectorHost.Native && owner.TryGetTarget(out var active)
                && root!=null && HiveCommand.InDistrict(b) && ReferenceEquals(b,active);
        }
        internal static RectTransform Cell(Transform parent,string name,float x,float y,float w,float h,Battle b){
            if((name=="cs"?statics.Count:dynamicParts.Count)==0 || !Available(b)){
                return NightRun.Ui.Rect(parent,name,x,y,w,h);
            }
            var part=(name=="cs"?statics:dynamicParts).Pop();
            part.sizeDelta=new Vector2(w,h);
            part.anchoredPosition=new Vector2(x,-y);
            part.SetParent(parent,false);
            return part;
        }
        internal static Image Panel(Transform parent,float x,float y,float w,float h,Color ink,bool raycast,Battle b){
            if(images.Count==0 || !Available(b))return RangeDrawing.NativePanel(parent,x,y,w,h,ink,raycast);
            var part=images.Pop();
            var rect=part.rectTransform;
            rect.sizeDelta=new Vector2(w,h);
            rect.anchoredPosition=new Vector2(x,-y);
            part.color=ink;
            if(raycast)part.raycastTarget=true;
            rect.SetParent(parent,false);
            return part;
        }
    }

    // Insert a fast path only at recognized NightRun calls. Delegate to the native
    // implementation for cold or unrelated views.
    internal static class PreparedDrawing
    {
        // Native DrawActs creates the plate first, then an image for each
        // icon. It recalculates tips, icon sprites and text on every pass.
        // A slot is a blank drawing surface, never a cached combat decision.
        internal sealed class Strip { internal readonly List<Image> Slots=new List<Image>(4); }
        static readonly ConditionalWeakTable<Transform,Strip> strips=new ConditionalWeakTable<Transform,Strip>();
        internal static Image ActionPart(Transform parent,float x,float y,float w,float h,Color ink,bool raycast,
                                Battle battle,ref int index){
            if(raycast || !District(battle))
                return RangeDrawing.NativePanel(parent,x,y,w,h,ink,raycast);
            var strip=strips.GetOrCreateValue(parent);
            int i=index++;
            if(i==strip.Slots.Count)strip.Slots.Add(null);
            var img=strip.Slots[i];
            if(img==null || img.transform.parent!=parent){
                img=RoomParts.Panel(parent,x,y,w,h,ink,false,battle);
                strip.Slots[i]=img;
                UnitBars.Retained.Add(img.gameObject,strip);
            }else{
                var rt=img.rectTransform;
                rt.anchoredPosition=new Vector2(x,-y);
                rt.sizeDelta=new Vector2(w,h);
                rt.SetAsLastSibling();
                img.color=ink;
                img.gameObject.SetActive(true);
            }
            return img;
        }

        static bool District(Battle b)=>DirectorHost.Native && HiveCommand.InDistrict(b)&&HiveStrip.Playback==0;
        internal static Image Grid(Transform parent,float x,float y,float w,float h,Color ink,bool raycast,
                          Battle b,float cell,ref RangeMesh mesh){
            if(raycast || !District(b))return RangeDrawing.NativePanel(parent,x,y,w,h,ink,raycast);
            var previous=mesh;
            var group=RangeMesh.For(ref mesh,parent);
            // RectMask2D culls the whole graphic from its RectTransform. The
            // map can be panned further than the original canvas dimensions.
            if(!ReferenceEquals(group,previous)){
                group.rectTransform.sizeDelta+=new Vector2(b.Grid.W*cell,b.Grid.H*cell);
            }
            group.Add(RangeMesh.Quad.Box(x,y,w,h,ink));
            return null;
        }

    }
}
