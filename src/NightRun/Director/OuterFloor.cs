using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace NightRunRatDirector
{
    // Outside tiles never overlap and have no input or dynamic tint. Group
    // them by texture under the original RectMask2D. The native generator
    // still selects the exact sprite and both reflection flags.
    internal sealed class OuterFloor : MaskableGraphic
    {
        struct Tile {internal Vector4 Rect,UV;}
        readonly List<Tile> tiles=new List<Tile>(64);
        Texture sheet;
        public override Texture mainTexture=>sheet!=null?sheet:base.mainTexture;
        internal sealed class Batch {
            internal RectTransform Mask;
            internal Vector2 Origin;
            internal readonly Dictionary<Texture,OuterFloor> Layers=new Dictionary<Texture,OuterFloor>();
        }
        internal static Sprite Emit(Sprite sprite,int x,int y,bool flipX,bool flipY,Battle b,RectTransform pan,
                                    float ox,float oy,float cell,ref Batch batch){
            if(sprite==null || !HiveCommand.InDistrict(b) || HiveStrip.Playback!=0)return sprite;
            if(batch==null){
                batch=new Batch();
                var outer=pan!=null?pan.Find("outside") as RectTransform:null;
                if(outer==null || outer.GetComponent<RectMask2D>()==null)return sprite;
                batch.Mask=outer;
                batch.Origin=new Vector2(ox-outer.anchoredPosition.x,oy+outer.anchoredPosition.y);
            }
            if(batch.Mask==null || sprite.packed || sprite.associatedAlphaSplitTexture!=null ||
               DataUtility.GetPadding(sprite)!=Vector4.zero)return sprite;
            var tex=sprite.texture;
            if(tex==null)return sprite;
            if(!batch.Layers.TryGetValue(tex,out var layer)){
                var size=batch.Mask.rect.size;
                var panel=DistrictArt.Rect(batch.Mask,"Director.Outer",0,0,size.x,size.y);
                layer=panel.gameObject.AddComponent<OuterFloor>();
                layer.sheet=tex;layer.raycastTarget=false;
                batch.Layers.Add(tex,layer);
            }
            if(layer.tiles.Count>=15000)return sprite;
            float px=batch.Origin.x+x*cell,py=-batch.Origin.y-y*cell;
            var uv=DataUtility.GetOuterUV(sprite);
            if(flipX)(uv.x,uv.z)=(uv.z,uv.x);
            if(flipY)(uv.y,uv.w)=(uv.w,uv.y);
            layer.tiles.Add(new Tile{Rect=new Vector4(px,py-cell,px+cell,py),UV=uv});
            return null;
        }
        protected override void OnPopulateMesh(VertexHelper mesh){
            mesh.Clear();
            Color32 dark=new Color(.30f,.29f,.34f);
            foreach(var t in tiles){
                int i=mesh.currentVertCount;
                var r=t.Rect;var u=t.UV;
                mesh.AddVert(new Vector2(r.x,r.y),dark,new Vector2(u.x,u.y));
                mesh.AddVert(new Vector2(r.x,r.w),dark,new Vector2(u.x,u.w));
                mesh.AddVert(new Vector2(r.z,r.w),dark,new Vector2(u.z,u.w));
                mesh.AddVert(new Vector2(r.z,r.y),dark,new Vector2(u.z,u.y));
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i+2,i+3,i);
            }
        }
    }

}
