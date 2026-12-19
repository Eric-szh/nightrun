using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector
{
    // NightRun keeps the unit transform for animations, but normally destroys
    // every child on every beat. Keep only the two passive gauges. The native
    // setters still apply the playback HP, armour and temporary HP every time.
    [HarmonyPatch("NightRun.BattleView","DrawUnitNow",MethodType.Normal)]
    internal static class UnitBars
    {

        static readonly Type View=typeof(Battle).Assembly.GetType(Practice.View);
        static readonly ConditionalWeakTable<RectTransform,Pair> Pairs=new ConditionalWeakTable<RectTransform,Pair>();
        internal static readonly ConditionalWeakTable<GameObject,object> Retained=new ConditionalWeakTable<GameObject,object>();
        static readonly ConditionalWeakTable<Transform,Image> Shadows=new ConditionalWeakTable<Transform,Image>();
        static Func<Unit,int> shownTemp;
        static Func<RectTransform,float> pixels;
        internal static void PrepareScale()=>pixels??=ModReflect.StaticMethod<Func<RectTransform,float>>(View,"HdPx");
        internal static void PrepareTemp()=>shownTemp??=ModReflect.StaticMethod<Func<Unit,int>>(View,"ShownTemp");
        internal static float Scale(RectTransform layer){PrepareScale();return pixels(layer);}
        internal static int Temp(Unit unit){PrepareTemp();return shownTemp(unit);}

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

        static readonly MethodInfo MakeHp=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"DrawHpBar");
        static readonly MethodInfo MakeArmor=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"DrawArmorBar");
        static readonly MethodInfo SetHp=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"HpBarSet");
        static readonly MethodInfo SetArmor=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"ArmorBarSet");

        static bool Prepare()=> !DirectorHost.UseLegacy && (MakeArmor!=null && MakeHp!=null && SetArmor!=null && SetHp!=null &&
            AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"ShownTemp")!=null && AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"HdPx")!=null &&
            AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"DrawUnitNow")!=null);

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
            var code=instructions.ToList();
            var battle=AccessTools.Field(typeof(Battle).Assembly.GetType(Practice.View),"_b");
            var cell=AccessTools.Field(typeof(Battle).Assembly.GetType(Practice.View),"_cell");
            for(int i=0;i<code.Count;i++){
                var op=code[i];
                if(op.opcode==OpCodes.Call && op.operand is MethodInfo draw && draw.DeclaringType==View &&
                   draw.Name=="DrawMeBar" && PlayerGauge.Supported()){
                    yield return new CodeInstruction(OpCodes.Ldsfld,battle).MoveLabelsFrom(op);
                    yield return new CodeInstruction(OpCodes.Ldsfld,cell);
                    yield return new CodeInstruction(OpCodes.Ldsfld,AccessTools.Field(typeof(Battle).Assembly.GetType(Practice.View),"_meApFill"));
                    yield return new CodeInstruction(OpCodes.Ldsfld,AccessTools.Field(typeof(Battle).Assembly.GetType(Practice.View),"_meApFlash"));
                    yield return CodeInstruction.Call(typeof(PlayerGauge),nameof(PlayerGauge.Draw));
                    continue;
                }
                // Only the passive ground shadow. Never pool a clickable box,
                // an animated body, or the coloured fallback for missing art.
                if(i>=2 && i+1<code.Count && op.opcode==OpCodes.Call && op.operand is MethodInfo method &&
                    method.DeclaringType?.FullName=="NightRun.Ui" && method.Name=="Box" && method.ReturnType==typeof(Image) &&
                    code[i-2].opcode==OpCodes.Ldsfld && code[i-2].operand is FieldInfo f && f.Name=="ColShadow" &&
                    code[i-1].opcode==OpCodes.Ldc_I4_0 && code[i+1].opcode==OpCodes.Pop &&
                    method.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(Transform),typeof(float),
                        typeof(float),typeof(float),typeof(float),typeof(Color),typeof(bool)})){
                    yield return new CodeInstruction(OpCodes.Ldsfld,battle).MoveLabelsFrom(op);
                    yield return CodeInstruction.Call(typeof(UnitBars),nameof(Shadow));
                    continue;
                }
                // DrawMeBar retains its own native structures. Only the two
                // unused return values at the end of the enemy path are safe.
                if((op.Calls(MakeArmor)||op.Calls(MakeHp)) && i+1<code.Count && code[i+1].opcode==OpCodes.Pop){
                    yield return new CodeInstruction(OpCodes.Ldsfld,battle).MoveLabelsFrom(op);
                    yield return new CodeInstruction(OpCodes.Ldsfld,cell);
                    yield return new CodeInstruction(op.Calls(MakeArmor)?OpCodes.Ldc_I4_1:OpCodes.Ldc_I4_0);
                    yield return CodeInstruction.Call(typeof(UnitBars),nameof(Draw));
                }else yield return op;
            }
        }
        static object Draw(RectTransform parent,Unit u,HeadRow.Box box,Battle b,float cell,bool armor){
            var create=armor?MakeArmor:MakeHp;
            if(!HiveCommand.InDistrict(b)||u.IsAlly||!BarCleanup.Installed)
                return create.Invoke(null,new object[]{parent,u,box});

            var pair=Pairs.GetValue(parent,_=>new Pair());
            var bar=armor?pair.Armor:pair.Hp;
            if(box.H<=0f){bar.Drop();return null;}
            PrepareScale();
            if(!armor)PrepareTemp();
            float scale=pixels(parent);
            int capacity=armor?0:u.MaxHp+shownTemp(u);
            if(bar.Root!=null && bar.State!=null && Matches(bar.Owner,u,bar.Original,box,bar.Cell,cell,
                                                            bar.Scale,scale,bar.Capacity,capacity)){
                bar.Root.anchoredPosition=new Vector2(box.X-bar.Original.X,bar.Original.Y-box.Y);
                bar.Root.SetAsLastSibling();
                (armor?SetArmor:SetHp).Invoke(null,new[]{bar.State,u});
                return bar.State;
            }
            bar.Drop();
            var size=parent.rect.size;
            bar.Root=DistrictArt.Rect(parent,armor?"Director.Armor":"Director.HP",0,0,size.x,size.y);
            bar.Owner=u;bar.Original=box;bar.Cell=cell;bar.Scale=scale;bar.Capacity=capacity;
            bar.State=create.Invoke(null,new object[]{bar.Root,u,box});
            Retained.Add(bar.Root.gameObject,bar);
            return bar.State;
        }
        static Image Shadow(Transform parent,float x,float y,float w,float h,Color ink,bool raycast,Battle b){
            if(!BarCleanup.Installed || raycast || !HiveCommand.InDistrict(b))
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
        static Action<Unit> update;
        internal static void PrepareSet()=>update??=ModReflect.StaticMethod<Action<Unit>>(typeof(Battle).Assembly.GetType(Practice.View),"MeBarSet");
        internal static bool Supported(){
            var view=typeof(Battle).Assembly.GetType(Practice.View);
            return AccessTools.DeclaredMethod(view,"DrawMeBar",new[]{typeof(RectTransform),typeof(Unit),typeof(HeadRow.Stack)})!=null &&
                AccessTools.DeclaredMethod(view,"MeBarSet",new[]{typeof(Unit)})!=null &&
                AccessTools.Field(view,"_meApFill")!=null && AccessTools.Field(view,"_meApFlash")!=null;
        }
        static Action<RectTransform,Unit,HeadRow.Stack> draw;
        internal static void PrepareDraw()=>draw??=ModReflect.StaticMethod<Action<RectTransform,Unit,HeadRow.Stack>>(typeof(Battle).Assembly.GetType(Practice.View),"DrawMeBar");
        internal static void Draw(RectTransform parent,Unit player,HeadRow.Stack stack,Battle battle,float cell,Image fill,Image flash){
            if(Begin(ref parent,player,stack,battle,cell,fill,flash)){
                PrepareDraw();
                draw(parent,player,stack);
            }
        }
        static bool Begin(ref RectTransform parent,Unit player,HeadRow.Stack stack,Battle battle,float cell,
                           Image fill,Image flash){
            if(!BarCleanup.Installed || !HiveCommand.InDistrict(battle) || !ReferenceEquals(battle.Player,player) ||
               HiveStrip.Playback!=0 || Practice.Current!=null || parent==null)return true;
            var layer=parent;
            float scale;
            int temp;
            try{PrepareSet();scale=UnitBars.Scale(layer);temp=UnitBars.Temp(player);}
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
                update(player);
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
    [HarmonyPatch("NightRun.BattleView","FacingMark",MethodType.Normal)]
    internal static class FacingLines
    {

        internal sealed class Pair {
            internal RectTransform A,B;
            internal float X,Y,Cell;
            internal Dir Facing;
        }
        static readonly ConditionalWeakTable<RectTransform,Pair> ByLayer=new ConditionalWeakTable<RectTransform,Pair>();
        static bool Prepare()=> !DirectorHost.UseLegacy && (AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"FacingMark",
            new[]{typeof(RectTransform),typeof(float),typeof(float),typeof(Dir)})!=null);
        static void Release(RectTransform part){
            if(part==null)return;
            UnitBars.Retained.Remove(part.gameObject);
            DistrictArt.Remove(part);
        }
        static void Show(RectTransform part){
            part.SetAsLastSibling();
            part.gameObject.SetActive(true);
        }
        static bool Prefix(RectTransform __0,float __1,float __2,Dir __3,Battle ____b,float ____cell,out int __state){
            __state=-1;
            if(!BarCleanup.Installed || !HiveCommand.InDistrict(____b) || __0==null)return true;
            if(ByLayer.TryGetValue(__0,out var p)){
                if(p.A!=null && p.B!=null && p.A.parent==__0 && p.B.parent==__0 &&
                   p.Cell==____cell && p.X==__1 && p.Y==__2 && p.Facing==__3){
                    Show(p.A); Show(p.B);
                    return false;
                }
                ByLayer.Remove(__0);
                Release(p.A); Release(p.B);
            }
            __state=__0.childCount;
            return true;
        }
        static bool IsLine(RectTransform part){
            if(part==null || part.name!="line")return false;
            var image=part.GetComponent<UnityEngine.UI.Image>();
            return image!=null && !image.raycastTarget && image.sprite==null;
        }
        static void Postfix(RectTransform __0,float __1,float __2,Dir __3,float ____cell,int __state){
            if(__state<0 || __0.childCount!=__state+2)return;
            var a=__0.GetChild(__state) as RectTransform;
            var b=__0.GetChild(__state+1) as RectTransform;
            if(!IsLine(a)||!IsLine(b))return;
            var p=new Pair{A=a,B=b,X=__1,Y=__2,Cell=____cell,Facing=__3};
            ByLayer.Add(__0,p);
            UnitBars.Retained.Add(a.gameObject,p);UnitBars.Retained.Add(b.gameObject,p);
        }
    }

    [HarmonyPatch("NightRun.BattleView","UnitBox",MethodType.Normal)]
    internal static class BarCleanup
    {
        internal static bool Installed;
        static bool Prepare()=> !DirectorHost.UseLegacy && (AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"UnitBox")!=null);
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
            var code=instructions.ToList();
            var disable=AccessTools.Method(typeof(GameObject),"SetActive",new[]{typeof(bool)});
            var destroy=AccessTools.Method(typeof(UnityEngine.Object),"Destroy",new[]{typeof(UnityEngine.Object)});
            Installed=false;
            for(int i=3;i<code.Count;i++){
                if(!code[i].Calls(destroy)||!code[i-1].Calls(disable)||
                    code[i-2].opcode!=OpCodes.Ldc_I4_0||code[i-3].opcode!=OpCodes.Dup)continue;
                for(int j=i-3;j<i;j++){code[j].opcode=OpCodes.Nop;code[j].operand=null;}
                code[i].operand=AccessTools.Method(typeof(UnitBars),nameof(UnitBars.ClearChild));
                Installed=true;
                break;
            }
            return code;
        }
    }
}
