using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector
{
    // NightRun keeps the unit transform for animations, but normally destroys
    // every child on every beat. Keep only the two passive gauges. The native
    // setters still apply the playback HP, armour and temporary HP every time.
    internal static class UnitBars
    {
        static readonly ConditionalWeakTable<RectTransform,Pair> Pairs=new ConditionalWeakTable<RectTransform,Pair>();
        internal static readonly ConditionalWeakTable<GameObject,object> Retained=new ConditionalWeakTable<GameObject,object>();
        static readonly ConditionalWeakTable<Transform,Image> Shadows=new ConditionalWeakTable<Transform,Image>();
        sealed class Pair { internal readonly Gauge Armor=new Gauge(), Hp=new Gauge(); }
        sealed class Gauge {
            internal RectTransform Root;
            internal Unit Owner;
            internal HeadRow.Box Original;
            internal float Scale,Cell;
            internal int Capacity;
            internal object State;

            internal void Drop(){
                if(Root!=null){
                    Retained.Remove(Root.gameObject);
                    DistrictArt.Remove(Root);
                }
                Root=null;State=null;Owner=null;
            }
        }
        internal static bool Matches(Unit previous,Unit next,HeadRow.Box initial,HeadRow.Box latest,
            float oldCell,float cell,float oldScale,float scale,int oldCapacity,int capacity) =>
            ReferenceEquals(previous,next) && initial.W==latest.W && initial.H==latest.H &&
            cell==oldCell && oldScale==scale && oldCapacity==capacity;

        static object Create(RectTransform parent, Unit unit, HeadRow.Box box, bool armor)
        {
            if (armor) return NightRun.BattleView.DrawArmorBar(parent, unit, box);
            return NightRun.BattleView.DrawHpBar(parent, unit, box);
        }

        internal static object Draw(RectTransform parent,Unit u,HeadRow.Box box,Battle b,float cell,bool armor){
            if(!HiveCommand.InDistrict(b)||u.IsAlly||!DirectorHost.Native)
                return Create(parent, u, box, armor);

            var pair=Pairs.GetValue(parent,_=>new Pair());
            var bar=armor?pair.Armor:pair.Hp;
            if(box.H<=0f){bar.Drop();return null;}
            float scale=NightRun.BattleView.HdPx(parent);
            int capacity=armor?0:u.MaxHp+NightRun.BattleView.ShownTemp(u);
            if(bar.Root!=null && bar.State!=null && Matches(bar.Owner,u,bar.Original,box,bar.Cell,cell,
                                                            bar.Scale,scale,bar.Capacity,capacity)){
                bar.Root.anchoredPosition=new Vector2(box.X-bar.Original.X,bar.Original.Y-box.Y);
                bar.Root.SetAsLastSibling();
                if (armor) NightRun.BattleView.ArmorBarSet((NightRun.BattleView.ArmorUi)bar.State, u);
                else NightRun.BattleView.HpBarSet((NightRun.BattleView.HpUi)bar.State, u);
                return bar.State;
            }
            bar.Drop();
            var size=parent.rect.size;
            bar.Root=DistrictArt.Rect(parent,armor?"Director.Armor":"Director.HP",0,0,size.x,size.y);
            bar.Owner=u;bar.Original=box;bar.Cell=cell;bar.Scale=scale;bar.Capacity=capacity;
            bar.State=Create(bar.Root, u, box, armor);
            Retained.Add(bar.Root.gameObject,bar);
            return bar.State;
        }
        internal static Image Shadow(Transform parent,float x,float y,float w,float h,Color ink,bool raycast,Battle b){
            if(!DirectorHost.Native || raycast || !HiveCommand.InDistrict(b))
                return RangeDrawing.NativePanel(parent,x,y,w,h,ink,raycast);
            if(Shadows.TryGetValue(parent,out var image)){
                if(image!=null && image.transform.parent==parent){
                    var rt=image.rectTransform;
                    rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);
                    rt.SetAsLastSibling();
                    return image;
                }
                Shadows.Remove(parent);
            }
            image=RangeDrawing.NativePanel(parent,x,y,w,h,ink,false);
            Shadows.Add(parent,image);
            Retained.Add(image.gameObject,image);
            return image;
        }
        internal static void ClearChild(GameObject child){
            if(Retained.TryGetValue(child,out var kind)){
                if(kind is FacingLines.Pair || kind is PlayerGauge.Group || kind is PreparedDrawing.Strip)child.SetActive(false);
                return;
            }
            child.SetActive(false);
            UnityEngine.Object.Destroy(child);
        }
    }

    // Keep the actual native gauges together. MeBarSet still reads staged HP,
    // armour and AP from the live battle on every draw, including movement.

    internal static class PlayerGauge
    {
        internal sealed class Group {
            internal RectTransform Root;
            internal Unit Player;
            internal HeadRow.Box Bar,Armor;
            internal float Cell,Scale;
            internal int MaxHp,Temp,Slots;
        }
        static readonly ConditionalWeakTable<RectTransform,Group> Groups=new ConditionalWeakTable<RectTransform,Group>();
        internal static void Draw(RectTransform parent,Unit player,HeadRow.Stack stack,Battle battle,float cell,Image fill,Image flash){
            if(Begin(ref parent,player,stack,battle,cell,fill,flash)){
                NightRun.BattleView.DrawMeBar(parent,player,stack);
            }
        }
        static bool Begin(ref RectTransform parent,Unit player,HeadRow.Stack stack,Battle battle,float cell,
                           Image fill,Image flash){
            if(!DirectorHost.Native || !HiveCommand.InDistrict(battle) || !ReferenceEquals(battle.Player,player) ||
               HiveStrip.Playback!=0 || Practice.Current!=null || parent==null)return true;
            var layer=parent;
            float scale;
            int temp;
            try{scale=NightRun.BattleView.HdPx(layer);temp=NightRun.BattleView.ShownTemp(player);}
            catch(Exception){return true;}
            var group=Groups.GetOrCreateValue(layer);
            int slots=Math.Max(battle.Cfg.ActionPoints,player.AP);
            var bar=stack.Bar;var armor=stack.Armor;
            float dx=bar.X-group.Bar.X,dy=bar.Y-group.Bar.Y;
            if(group.Root!=null && group.Root.parent==layer && fill!=null && fill.transform.parent==group.Root &&
               flash!=null && flash.transform.parent==group.Root && !flash.enabled &&
               UnitBars.Matches(group.Player,player,group.Bar,bar,group.Cell,cell,group.Scale,scale,group.MaxHp,player.MaxHp) &&
               group.Temp==temp && group.Slots==slots && group.Armor.W==armor.W && group.Armor.H==armor.H &&
               (armor.H<=0 || Mathf.Abs(armor.X-group.Armor.X-dx)<.001f && Mathf.Abs(armor.Y-group.Armor.Y-dy)<.001f)){
                group.Root.anchoredPosition=new Vector2(dx,-dy);
                group.Root.SetAsLastSibling();
                group.Root.gameObject.SetActive(true);
                NightRun.BattleView.MeBarSet(player);
                return false;
            }
            if(group.Root!=null){
                UnitBars.Retained.Remove(group.Root.gameObject);
                DistrictArt.Remove(group.Root);
            }
            var size=layer.rect.size;
            group.Root=DistrictArt.Rect(layer,"Director.Player",0,0,size.x,size.y);
            group.Player=player;group.Scale=scale;group.Cell=cell;
            group.Bar=bar;group.Armor=armor;group.MaxHp=player.MaxHp;group.Temp=temp;group.Slots=slots;
            UnitBars.Retained.Add(group.Root.gameObject,group);
            parent=group.Root;
            return true;
        }
    }

    // Keep only the two passive lines created by the native FacingMark.
    // Park them on cleanup so a downed unit cannot retain a visible arrow.
    internal static class FacingLines
    {
        internal sealed class Pair {
            internal RectTransform A,B;
            internal float X,Y,Cell;
            internal Dir Facing;
        }
        static readonly ConditionalWeakTable<RectTransform,Pair> ByLayer=new ConditionalWeakTable<RectTransform,Pair>();

        static void Release(RectTransform part){
            if(part==null)return;
            UnitBars.Retained.Remove(part.gameObject);
            DistrictArt.Remove(part);
        }
        static void Show(RectTransform part){
            part.SetAsLastSibling();
            part.gameObject.SetActive(true);
        }
        internal static bool Allow(RectTransform layer,float px,float py,Dir facing,Battle battle,float cell,out int state){
            state=-1;
            if(!DirectorHost.Native || !HiveCommand.InDistrict(battle) || layer==null)return true;
            if(ByLayer.TryGetValue(layer,out var p)){
                if(p.A!=null && p.B!=null && p.A.parent==layer && p.B.parent==layer &&
                   p.Cell==cell && p.X==px && p.Y==py && p.Facing==facing){
                    Show(p.A); Show(p.B);
                    return false;
                }
                ByLayer.Remove(layer);
                Release(p.A); Release(p.B);
            }
            state=layer.childCount;
            return true;
        }
        static bool IsLine(RectTransform part){
            if(part==null || part.name!="line")return false;
            var image=part.GetComponent<UnityEngine.UI.Image>();
            return image!=null && !image.raycastTarget && image.sprite==null;
        }
        internal static void After(RectTransform layer,float px,float py,Dir facing,float cell,int state){
            if(state<0 || layer.childCount!=state+2)return;
            var a=layer.GetChild(state) as RectTransform;
            var b=layer.GetChild(state+1) as RectTransform;
            if(!IsLine(a)||!IsLine(b))return;
            var p=new Pair{A=a,B=b,X=px,Y=py,Cell=cell,Facing=facing};
            ByLayer.Add(layer,p);
            UnitBars.Retained.Add(a.gameObject,p);UnitBars.Retained.Add(b.gameObject,p);
        }
    }

}
