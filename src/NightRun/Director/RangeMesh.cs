using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector
{
    // The native range signature still owns invalidation. Only batch runs of
    // noninteractive primitives. Each native helper keeps its own layer order.
    internal sealed class RangeMesh : MaskableGraphic
    {
        internal struct Quad
        {
            internal Vector2 A,B,C,D;
            internal Color32 Ink;

            internal static Quad Box(float x,float y,float w,float h,Color color) => new Quad{
                A=new Vector2(x,-y-h),B=new Vector2(x,-y),
                C=new Vector2(x+w,-y),D=new Vector2(x+w,-y-h),Ink=color
            };
            internal static Quad Line(float x,float y,float tx,float ty,float width,Color color){
                var a=new Vector2(x,-y);
                var b=new Vector2(tx,-ty);
                var d=b-a;
                var half=new Vector2(-d.y,d.x)*(width*.5f/Math.Max(.00001f,d.magnitude));
                return new Quad{A=a-half,B=a+half,C=b+half,D=b-half,Ink=color};
            }
        }
        readonly List<Quad> shapes=new List<Quad>(32);
        internal static RangeMesh For(ref RangeMesh mesh,Transform parent){
            if(!ReferenceEquals(mesh,null)&&mesh.shapes.Count<15000)return mesh;
            var layer=(RectTransform)parent;
            var bounds=layer.rect.size;
            var root=DistrictArt.Rect(parent,"Director.Range",0,0,bounds.x,bounds.y);
            mesh=root.gameObject.AddComponent<RangeMesh>();
            mesh.raycastTarget=false;
            return mesh;
        }
        internal void Add(Quad q){
            shapes.Add(q);
            if(shapes.Count==1)SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh){
            mesh.Clear();
            foreach(var q in shapes){
                int n=mesh.currentVertCount;
                mesh.AddVert(q.A,q.Ink,Vector4.zero);
                mesh.AddVert(q.B,q.Ink,Vector4.zero);
                mesh.AddVert(q.C,q.Ink,Vector4.zero);
                mesh.AddVert(q.D,q.Ink,Vector4.zero);
                mesh.AddTriangle(n,n+1,n+2);
                mesh.AddTriangle(n+2,n+3,n);
            }
        }
    }

    internal static class RangeDrawing
    {
        internal static Image NativePanel(Transform parent,float x,float y,float w,float h,Color ink,bool raycast) =>
            NightRun.Ui.Box(parent,x,y,w,h,ink,raycast);

        // One mesh per disc, so numbered labels and overlapping stops retain
        // their exact sibling order. Keep the native pixel rounding per row.
        internal static void RouteDisc(Transform parent,float cx,float cy,float r,Color ink,float px,Battle b){
            if(!DirectorHost.Native || !Director.Layout353 || HiveStrip.Playback!=0 || !HiveCommand.InDistrict(b) || !(parent is RectTransform)){
                NightRun.Ui.Disc(parent,cx,cy,r,ink,px);
                return;
            }
            RangeMesh mesh=null;
            int n=Mathf.Max(1,Mathf.RoundToInt(r/px));
            for(int j=-n;j<n;j++){
                float y=j+.5f;
                int span=Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f,n*n-y*y)));
                if(span>0)RangeMesh.For(ref mesh,parent).Add(RangeMesh.Quad.Box(cx-span*px,cy+j*px,2f*span*px,px,ink));
            }
        }

        // Only noninteractive lines and boxes can share a mesh.
        internal static Image Box(Transform parent,float x,float y,float w,float h,Color ink,bool raycast,
            Battle b,ref RangeMesh mesh){
            if(!DirectorHost.Native || raycast || !HiveCommand.InDistrict(b))
                return NativePanel(parent,x,y,w,h,ink,raycast);
            RangeMesh.For(ref mesh,parent).Add(RangeMesh.Quad.Box(x,y,w,h,ink));
            return null;
        }
        internal static Image Line(Transform parent,float x,float y,float tx,float ty,float width,Color ink,
            Battle b,ref RangeMesh mesh){
            if(!DirectorHost.Native || !HiveCommand.InDistrict(b))
                return NightRun.Ui.Line(parent,x,y,tx,ty,width,ink);
            RangeMesh.For(ref mesh,parent).Add(RangeMesh.Quad.Line(x,y,tx,ty,width,ink));
            return null;
        }
    }
}
