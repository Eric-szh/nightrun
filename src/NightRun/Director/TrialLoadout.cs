using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Data for isolated inventory checks. Live rooms use the player inventory.
    internal sealed class TrialLoadout : IDisposable {
        internal const string Extractor="module_extractor_advanced";
        internal static readonly string[] Tools={"parts_organizer","wire_spooler","scrap_compactor",Extractor};
        internal PixelWindow Floor=null;
        internal GameGridInventory Ground=null;
        internal GameItem Pack=null,Toolbox=null,Access;
        internal readonly TrialTrash Trash=new TrialTrash();
        internal readonly List<GameItem> Compressors=new List<GameItem>();
        internal const string AccessId="hacked_blank_keycard",Command="LOCK_ID_COMMAND";
        internal const int Uses=20;
        // Charge only the newly issued trial item. Reopening a panel reuses it.
        internal static void ChargeAccess(GameItem card){
            if(!HackedKeycardHelper.IsHackedKeycard(card) || card.identifier!=AccessId ||
               HackedKeycardHelper.GetTotalCharges(card)!=0)
                throw new InvalidOperationException("试战门禁卡初始化失败");
            HackedKeycardHelper.AddCharges(card,Command,Uses);
            if(HackedKeycardHelper.GetCharges(card,Command)!=Uses)
                throw new InvalidOperationException("试战门禁卡写入失败");
        }
        internal GameSlotInventory Left=null,Back=null,Right=null;
        readonly List<GameItem> issued=new List<GameItem>();
        internal bool Protected(GameItem item)=>issued.Contains(item)||flashes.Contains(item)||
            item==Access||item==Toolbox||item==Pack||item.identifier==AccessId;
        internal bool Owns(GameInventory source){
            if(source==null)return false;
            if(source==Ground||source==Left||source==Right||source==Back||source==Trash.Slot)return true;
            var parent=source.GetParentItem();
            return parent!=null && issued.Contains(parent);
        }
        GameItem Issue(string id){
            var item=DirectoryMaster.Create<GameItem>(id);
            if(item==null)throw new InvalidOperationException("试战物品缺失 "+id);
            issued.Add(item);
            GeneralHelper.SetItemOwned(item,true);
            return item;
        }
        internal static bool Accept(GameSlotInventory slot,GameItem item){
            return slot!=null && item!=null && slot.childItem==null && item.parentInventory==null &&
                GraphUtils.TryAcceptAll(slot,item,-1)==0 && ReferenceEquals(slot.childItem,item);
        }
        static void Put(GameSlotInventory slot,GameItem item){
            if(!Accept(slot,item))throw new InvalidOperationException("试战槽位无法接收 "+item.identifier);
        }
        internal void EquipAccess(GameItem card){
            ChargeAccess(card);
            Put(Right,card);
            Access=card;
        }
        // Keep a pending rescue reward outside the inventory until it fits.
        // A full bag must neither discard it nor mint another copy on retry.
        GameItem pendingCard;
        internal bool CollectCard(string id){
            if(pendingCard==null)pendingCard=Issue(id);
            var item=pendingCard;
            var pack=Back?.childItem;
            if(item.parentInventory==null && !(pack!=null && GraphUtils.TryAcceptAll(pack,item,-1)==0)
               && !Accept(Left,item) && !Accept(Right,item))return false;
            pendingCard=null;
            return true;
        }
        // Hitting the backpack sprite already targets the GameItem. A drop on
        // its slot margin targets the occupied GameSlotInventory instead.
        // Let the native slot search ask the same pack for space in either case.
        internal void BindGroupDrop(){
            Back.slotSearchPassthroughForItemFunc=(item,slot,marker,container)=>{
                var p=Practice.Current;
                var multi=ItemMultiSelectHandler.current;
                if(p?.StorageOpen!=true || p.Bag.Loadout!=this || slot!=Back ||
                   container!=Pack || Pack==null || Back.childItem!=Pack ||
                   multi?.IsGroupDraggingItem(item)!=true || multi.IsGroupDraggingItem(Pack) ||
                   item.parentInventory==null || !GeneralHelper.IsItemOwned(item))return false;
                return p.Strip.Grid?.HandLoot(item)==true || Owns(item.parentInventory);
            };
        }
        internal void TrackTool(GameItem tool){
            if(tool.IsTag("MATERIAL_COMPACTOR_TOOL_TAG") && tool.contentWindow!=null)
                Compressors.Add(tool);
        }
        readonly HashSet<GameItem> flashes=new HashSet<GameItem>();
        internal void BindFlash(GameItem item){
            if(item==null || !flashes.Add(item))return;
            item.forceDisableActivate=false;
            item.activateDefault=true;
            item.mayActivateSlotItemFunc=(it,inv,slot)=>flashes.Contains(it);
            item.canActivateSlotItemFunc=(it,inv,slot)=>CanFlash(Practice.Current,it);
            item.onActivateSlotItemFunc=(it,inv,slot)=>{
                var p=Practice.Current;
                if(CanFlash(p,it))p.Bag.RequestFlash(it);
            };
        }
        internal void SplitFlash(GameItem from,GameItem split){
            if(split==null || !flashes.Contains(from))return;
            issued.Add(split);BindFlash(split);
        }
        bool CanFlash(Practice p,GameItem item)=>p!=null && Practice.Is(p.Room) &&
            ReferenceEquals(p.Bag.Loadout,this) && p.Bag.Open && !p.Strip.Open &&
            flashes.Contains(item) && item.parentInventory!=null && item.unitCount>0 &&
            p.Room.Player.Items[(int)ItemKind.Flashbang]>0 && StripTrial.Ready(p);
        internal bool BeginFlash(Practice p,GameItem item){
            if(!CanFlash(p,item))return false;
            // The rules decrement the battle count. Only the successful native
            // completion callback consumes the corresponding inventory unit.
            int before=p.Room.Player.Items[(int)ItemKind.Flashbang];
            bool done=false;
            Action consume=()=>{
                if(done || !Practice.Is(p.Room) || !ReferenceEquals(p.Bag.Loadout,this) ||
                    !flashes.Contains(item) || item.parentInventory==null ||
                    p.Room.Player.Items[(int)ItemKind.Flashbang]!=before-1)return;
                done=true;
                if(item.unitCount>1)item.SetUnitCount(item.unitCount-1);
                else {flashes.Remove(item);item.Destroy();}
            };
            return (bool)ModReflect.CallStatic(Practice.View,"BeginThrow",ItemKind.Flashbang,consume,null);
        }
        GameItem lastTool;
        internal void RememberTool(GameItem item){
            lastTool=item!=null && issued.Contains(item) ? item : null;
        }
        internal void ResumeTool(){
            if(lastTool==null || ItemSelectHandler.current==null)return;
            if(lastTool is GameItemElement el && !el.IsDestroyed() && lastTool.parentInventory!=null)
                ItemSelectHandler.current.TryEquipItem(lastTool);
            lastTool=null;
        }
        public void Dispose(){
            flashes.Clear();
            try{Trash.Dispose();}finally{
                Compressors.Clear();
                if(Ground!=null)foreach(var i in Ground.childItems)i.Destroy();
                Left?.childItem?.Destroy();Right?.childItem?.Destroy();Back?.childItem?.Destroy();
                foreach(var i in issued)
                    if(i.parentInventory==null && i is GameItemElement el && !el.IsDestroyed())i.Destroy();
                issued.Clear();Floor?.Destroy();Floor=null;Ground=null;
            }
        }
    }
    [HarmonyPatch(typeof(GameItem),"GetSplitItem")]
    internal static class TrialFlashSplit {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(GameItem __instance,GameItem __result){
            Practice.Current?.Bag.Loadout?.SplitFlash(__instance,__result);
            HiveStrip.Split(__instance,__result);
        }
    }
}
