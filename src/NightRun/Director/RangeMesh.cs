using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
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

    [HarmonyPatch]
    internal static class RangeDrawing
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static readonly Type Ui=typeof(Battle).Assembly.GetType("NightRun.Ui");
        delegate Image NativeBox(Transform parent,float x,float y,float w,float h,Color ink,bool raycast);
        delegate Image NativeLine(Transform parent,float x,float y,float tx,float ty,float width,Color ink);
        static NativeBox box;
        internal static void PrepareBox()=>box??=ModReflect.StaticMethod<NativeBox>(Ui,"Box");
        internal static Image NativePanel(Transform parent,float x,float y,float w,float h,Color ink,bool raycast)=>
            (box??=ModReflect.StaticMethod<NativeBox>(Ui,"Box"))(parent,x,y,w,h,ink,raycast);
        static NativeLine line;
        delegate void NativeDisc(Transform parent,float cx,float cy,float radius,Color color,float px);
        static NativeDisc disc;
        internal static void PrepareDisc()=>disc??=ModReflect.StaticMethod<NativeDisc>(Ui,"Disc");

        // One mesh per disc, so numbered labels and overlapping stops retain
        // their exact sibling order. Keep the native pixel rounding per row.
        internal static void RouteDisc(Transform parent,float cx,float cy,float r,Color ink,float px,Battle b){
            if(!Director.Layout353 || HiveStrip.Playback!=0 || !HiveCommand.InDistrict(b) || !(parent is RectTransform)){
                PrepareDisc();
                disc(parent,cx,cy,r,ink,px);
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

        static IEnumerable<MethodBase> TargetMethods(){
            foreach(string name in new[]{"NextVisionDots","Outline","OutlineDashed","Dashed","Arrow","Stripes","ConeEdges","DrawMovePreview","DrawLookLeg"}){
                var method=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),name);
                if(method!=null)yield return method;
            }
        }
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,ILGenerator generator,MethodBase original){
            var code=instructions.ToList();
            var battle=AccessTools.Field(typeof(Battle).Assembly.GetType(Practice.View),"_b");
            var slot=generator.DeclareLocal(typeof(RangeMesh));
            for(int i=0;i<code.Count;i++){
                var op=code[i];
                if(original.Name=="DrawLookLeg" && battle!=null && op.opcode==OpCodes.Call && op.operand is MethodInfo d &&
                    d.Name=="Disc" && d.DeclaringType==Ui && d.ReturnType==typeof(void) &&
                    d.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(Transform),typeof(float),typeof(float),typeof(float),typeof(Color),typeof(float)})){
                    yield return new CodeInstruction(OpCodes.Ldsfld,battle).MoveLabelsFrom(op);
                    yield return CodeInstruction.Call(typeof(RangeDrawing),nameof(RouteDisc));
                    continue;
                }
                if(op.opcode==OpCodes.Call && op.operand is MethodInfo m && m.DeclaringType==Ui &&
                    (m.Name=="Box" || m.Name=="Line") && m.ReturnType==typeof(Image) &&
                    i+1<code.Count && code[i+1].opcode==OpCodes.Pop && battle!=null){
                    var helper=AccessTools.DeclaredMethod(typeof(RangeDrawing),m.Name);
                    if(m.GetParameters().Select(p=>p.ParameterType).SequenceEqual(
                        helper.GetParameters().Take(7).Select(p=>p.ParameterType))){
                        yield return new CodeInstruction(OpCodes.Ldsfld,battle).MoveLabelsFrom(op);
                        yield return new CodeInstruction(OpCodes.Ldloca,slot);
                        yield return new CodeInstruction(OpCodes.Call,helper);
                        continue;
                    }
                }
                yield return op;
            }
        }
        // Original call sites immediately discard the Image result. Keep the
        // original signature on the evaluation stack and never replace hit targets.
        static Image Box(Transform parent,float x,float y,float w,float h,Color ink,bool raycast,
            Battle b,ref RangeMesh mesh){
            if(raycast||!HiveCommand.InDistrict(b))
                return NativePanel(parent,x,y,w,h,ink,raycast);
            RangeMesh.For(ref mesh,parent).Add(RangeMesh.Quad.Box(x,y,w,h,ink));
            return null;
        }
        static Image Line(Transform parent,float x,float y,float tx,float ty,float width,Color ink,
            Battle b,ref RangeMesh mesh){
            if(!HiveCommand.InDistrict(b))
                return (line??=ModReflect.StaticMethod<NativeLine>(Ui,"Line"))(parent,x,y,tx,ty,width,ink);
            RangeMesh.For(ref mesh,parent).Add(RangeMesh.Quad.Line(x,y,tx,ty,width,ink));
            return null;
        }
    }
}
