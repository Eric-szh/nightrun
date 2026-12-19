using System;
using System.Reflection;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // NightRun.TrashWindow is a singleton bound to RunSession. Share its
    // mouse hit test and refusal policy, never its slot, timers or PutBack.
    internal sealed class TrialTrash : IDisposable {
        static readonly Assembly Native=typeof(Battle).Assembly;
        static readonly Func<GameItem,string> Refusal=(Func<GameItem,string>)Native
            .GetType("NightRun.TrashWindow",true).GetMethod("RefuseKey",BindingFlags.Static|BindingFlags.NonPublic)
            .CreateDelegate(typeof(Func<GameItem,string>));
        internal PixelWindow Window;
        internal GameSlotInventory Slot;
        internal GameItem Held=>Slot?.childItem;
        TrialLoadout owner;
        MachineryButton button;
        GameItem armed;
        int units;
        internal string Hint=>Held==null?null:
            "销毁槽 · "+Held.name+" × "+Held.unitCount+(armed==Held?"　再次点击「确认销毁」永久移除，或拖出保留":"　点击「销毁」或拖出保留，不影响拆解结算");

        internal void Build(TrialLoadout kit){
            owner=kit;
            Window=new PixelWindow(false,"销毁",WindowStyle.Machinery);
            Slot=(GameSlotInventory)Activator.CreateInstance(Native.GetType("NightRun.DropAtMouseSlot",true),
                BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{3,3},null);
            Slot.SetTooltipName("拖入后点击销毁，可拖出保留");
            Slot.mayInventoryAddItemFunc=(i,inv)=>Accepts(i,Practice.Current?.Strip.Grid);
            Slot.onSlotAddItemEndFunc+=(i,inv,marker)=>Reset();
            Slot.onSlotRemoveItemEndFunc+=(i,inv,marker)=>Reset();
            var top=MachineHelper.Panel(null,Slot,"trial_trash",true);
            button=new MachineryButton("销毁",Press,-1,24);
            var bottom=new MachineryPanel((string)null,button,"trial_trash_button");
            top.SetMinWidth(80);bottom.SetMinWidth(80);
            Window.Attach(new MachineryPanelRow(new[]{top,bottom}).SetColumns(1));
            Window.Validate();
            Reset();
        }
        bool Allowed(GameItem item){
            if(item==null || !GeneralHelper.IsItemOwned(item) || owner.Protected(item) ||
               Refusal(item)!=null)return false;
            // A container cannot be used to discard a nested protected item.
            if(item.contentWindow!=null)
                foreach(var child in item.FindAllChildItems())
                    if(child!=null && child!=item)return false;
            return true;
        }
        internal bool Accepts(GameItem item,StripGrid grid)=>Held==null && item!=null &&
            (grid?.HandLoot(item)==true || owner.Owns(item.parentInventory)) && Allowed(item);

        internal void Reset(){
            armed=null;units=0;
            button?.SetText("销毁");
            button?.SetDisabled(Held==null);
        }
        void Press(){
            if(StripGrid.Dragging || Practice.Current?.Bag.Loadout!=owner || Window==null || !Window.IsVisible())return;
            try{
                var item=Held;
                if(item==null)return;
                string id=item.identifier,name=item.name;
                int count=item.unitCount;
                if(!Confirm()){
                    return;
                }
                Practice.Current.Bag.Notify("已销毁 "+name+" × "+count,false);
            }catch(Exception ex){
                Reset();
                Debug.LogWarning("[长夜指挥] 试战销毁失败 "+ex);
            }
        }
        internal bool Confirm(){
            var item=Held;
            if(!Allowed(item)||item.parentInventory!=Slot){Reset();return false;}
            if(armed!=item||units!=item.unitCount){
                armed=item;units=item.unitCount;
                button?.SetText("确认销毁");
                return false;
            }
            Reset();
            if(item.contentWindow!=null)item.CloseContentWindow(true);
            item.Destroy();
            return Held==null;
        }
        public void Dispose(){
            if(Slot!=null){
                Slot.mayInventoryAddItemFunc=null;
                Slot.onSlotAddItemEndFunc=null;
                Slot.onSlotRemoveItemEndFunc=null;
                Held?.Destroy(); // The entire temporary room is being discarded.
            }
            Window?.Destroy();
            Window=null;Slot=null;button=null;armed=null;owner=null;
        }
    }
}
