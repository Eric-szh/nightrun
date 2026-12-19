using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector {
    // Only BattleView owns these objects. No writes to Grid, units, containers or session state.
    internal sealed class DistrictArt {
        static DistrictArt current;
        // Art.Cache is a readonly dictionary in all three supported builds.
        // Only the dictionary is shared. Aliases are still removed at room exit.
        static Dictionary<string,Sprite> sprites;
        internal static Dictionary<string,Sprite> Sprites=>sprites??=
            ModReflect.GetStatic<Dictionary<string,Sprite>>(typeof(Battle).Assembly.GetType("NightRun.Art"),"Cache");
        readonly Battle owner;
        float cell;
        // The floor and terminal are on the scaled floor plane. Walls are
        // redrawn in the live object layer and need the new cell size.
        internal void ResizeWalls(float size)=>cell=size;
        readonly byte[] panels;
        readonly Sprite atlas;
        readonly Dictionary<string,Sprite> cache;
        readonly Dictionary<string,Sprite> additions=new Dictionary<string,Sprite>();
        readonly string cover,crate,goal,opened;
        readonly Color ambient;
        RectTransform layer;
        ChipConsole console;

        internal static int StationOf(Battle b) {
            if(!HiveCommand.InDistrict(b))return -1;
            if(CoreDefense.For(b)!=null)return 6;
            var map=Salvage.For(b)?.Map;
            return map==null?-1:Station.Index(map);
        }
        internal static string Theme(int index)=>index==6?"c":index>=0&&index<6?"b":null;

        internal static Sprite Load(string key,int w,int h) {
            var ui=CustomUIManager.Instance;
            var spr=ui==null?null:ui.GetSprite("nightrun:"+key,true);
            if(spr==null||spr.rect.width!=w||spr.rect.height!=h)
                throw new InvalidOperationException("缺少贴图或尺寸不符 "+key);
            return spr;
        }
        static string Alias(string kind,string theme)=>"nr_"+kind+"_hive_"+theme;
        static Func<string,Sprite,int,Sprite> outline;
        internal static void PrepareOutline()=>outline??=
            ModReflect.StaticMethod<Func<string,Sprite,int,Sprite>>(typeof(Battle).Assembly.GetType(Practice.View),"OutlineOf");
        internal static void WarmProp(string kind,int height,string theme="b"){
            // Use the real source sprite and alias without installing room art.
            string key=Alias(kind,theme);
            if(Sprites.ContainsKey(key))return;
            PrepareOutline();
            outline(key,Load("hive_"+theme+"_"+kind,144,height),0);
        }
        string Add(string theme,string kind,int height) {
            var name=Alias(kind,theme);
            if(cache.ContainsKey(name))throw new InvalidOperationException("重复贴图 "+name);
            additions.Add(name,Load("hive_"+theme+"_"+kind,144,height));
            return name;
        }
        DistrictArt(Battle b,int index,float size,Color light) {
            owner=b;cell=size;
            var theme=Theme(index);
            var key=HiveCommand.ArtKey(owner,index);
            panels=StationPaint.Panels[key];
            if(panels.Length!=b.Grid.W*b.Grid.H)throw new InvalidOperationException("地图尺寸不符 "+key);
            atlas=Load("hive_panels",480,((StationPaint.Count+7)/8)*87);
            cache=Sprites;
            cover=Add(theme,"cover",108);
            crate=Add(theme,"crate",111);
            goal=Add(theme,"crate_target",111);
            opened=Add(theme,"crate_open",111);
            // Practice sets Ambient to white even for stealth rooms.
            ambient=light;
            if(b.Dark&&light.r>.95f&&light.g>.95f&&light.b>.95f)
                ambient=new Color(.75f,.75f,.75f,1);
        }

        internal static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h) {
            var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.up;
            rt.anchoredPosition=new Vector2(x,-y);
            rt.sizeDelta=new Vector2(w,h);
            return rt;
        }
        internal static Image Picture(RectTransform box,Sprite sprite,Color color) {
            var img=box.gameObject.AddComponent<Image>();
            img.raycastTarget=false;img.sprite=sprite;img.color=color;
            return img;
        }
        void Attach(int index,RectTransform floor,RectTransform objects,float ox,float oy) {
            int w=owner.Grid.W,h=owner.Grid.H;
            string key=HiveCommand.ArtKey(owner,index);
            Sprite surface=Load("hive_floor_"+key,w*40,h*40);
            int count=floor.childCount;
            layer=Rect(floor,"Director."+key,ox,oy,w*cell,h*cell);
            Picture(layer,surface,Color.white);
            if(index==6)console=new ChipConsole(owner,layer,objects,ox,oy,cell);
            foreach(var pair in additions)cache.Add(pair.Key,pair.Value);
            // Only multiply existing floor images. The grid, highlights and click plane are separate.
            var shade=ambient*(index==6?new Color(.78f,.72f,.89f):new Color(.76f,.95f,1.062f));
            for(int n=0;n<count;n++){
                var img=floor.GetChild(n).GetComponent<Image>();
                if(img!=null&&img.sprite!=null)img.color=shade;
            }
        }
        internal static void Build(Battle b,RectTransform floor,RectTransform objects,float size,float x,float y,Color light) {
            Clear();
            if(size<=0||ReferenceEquals(floor,null))return;
            try{
                int index=StationOf(b);
                if(index<0)return;
                current=new DistrictArt(b,index,size,light);
                current.Attach(index,floor,objects,x,y);
            }catch(Exception e){
                Clear();Director.Warn("据点场景保留原貌 "+e.Message);
            }
        }
        internal static void Clear() {
            var old=current;current=null;
            if(old==null)return;
            foreach(var p in old.additions)
                if(old.cache.TryGetValue(p.Key,out var s)&&ReferenceEquals(s,p.Value))old.cache.Remove(p.Key);
            old.console?.Close();
            Remove(old.layer);
        }
        internal static void Remove(RectTransform rt){
            if(rt==null)return;
            rt.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(rt.gameObject);
        }
        internal static DistrictArt For(Battle b)=>current!=null&&ReferenceEquals(b,current.owner)?current:null;
        internal string Prop(string original){
            switch(original){
                case "nr_cover":return cover;
                case "nr_crate":return crate;
                case "nr_crate_target":return goal;
                case "nr_crate_open":return opened;
                default:return original; // includes remains and special containers
            }
        }
        internal void Refresh(bool playing) {
            if(console!=null)console.Refresh(playing);
        }

        // Called only for real full-cover cells the native view elects to redraw.
        // Preserve the native per-cell sort order and don't obscure a doorway above.
        internal bool DrawWall(int x,int y,float px,float py,RectTransform parent) {
            if(layer==null||atlas==null||parent==null)return false;
            int index=panels[y*owner.Grid.W+x];
            if(index==255)return console!=null;
            if(index<1||index>StationPaint.Count)return false;
            var above=new Pos(x,y-1);
            bool cut=above==owner.Entry || (owner.HasExit&&above==owner.Exit);
            int sx=(index-1)%8*60, sy=(index-1)/8*87;
            int height=cut?60:87;
            var rect=Rect(parent,"Director.Panel",px,py-(cut?0:.45f*cell),cell,cell*height/60f);
            var img=rect.gameObject.AddComponent<RawImage>();
            img.raycastTarget=false;
            var tex=atlas.texture;
            img.texture=tex;img.color=ambient;
            img.uvRect=new Rect((float)sx/tex.width,1f-(sy+87f)/tex.height,60f/tex.width,(float)height/tex.height);
            return true;
        }
    }

    [HarmonyPatch("NightRun.BattleView","BuildMap",MethodType.Normal)]
    internal static class StationBuild {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle ____b,RectTransform ____floorLayer,RectTransform ____objectLayer,
                            float ____cell,float ____ox,float ____oy,Color ___Ambient,Dictionary<int,Dir> ____visFacing){
            DistrictArt.Build(____b,____floorLayer,____objectLayer,____cell,____ox,____oy,___Ambient);
            // Open calls Close, then BuildMap, PumpEvents and Refresh(true).
            // Attach aliases after Close but before the only scene pass needed.
            if(____floorLayer!=null && HiveCommand.InDistrict(____b) && ReferenceEquals(BattleOpened.Opening,____b))
                HiveStrip.Bind(____b,____visFacing);
        }
    }
    [HarmonyPatch("NightRun.BattleView","Wall",MethodType.Normal)]
    internal static class StationWall {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle ____b,RectTransform ____objectLayer,int __0,int __1,float __2,float __3)=>
            DistrictArt.For(____b)?.DrawWall(__0,__1,__2,__3,____objectLayer)!=true;
    }
    [HarmonyPatch("NightRun.BattleView","CoverKey",MethodType.Normal)]
    internal static class StationCover {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle ____b,ref string __result){
            var art=DistrictArt.For(____b);
            if(art!=null)__result=art.Prop(__result);
        }
    }
    [HarmonyPatch("NightRun.BattleView","CrateKey",MethodType.Normal)]
    internal static class StationCrate {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle ____b,ref string __result){
            var art=DistrictArt.For(____b);
            if(art!=null)__result=art.Prop(__result);
        }
    }
}
