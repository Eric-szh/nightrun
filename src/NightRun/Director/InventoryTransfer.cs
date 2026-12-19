using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace NightRunRatDirector {
    // Observe native drag release only. A vanished source does not prove that
    // anything entered the pack (a tool can consume a target on release).
    internal sealed class InventoryTransfer {
        sealed class Row {
            internal GameItem Item;
            internal GameInventory Home;
            internal string From,Id;
            internal int Requested,Moved,ToPack;
            internal readonly List<string> Places=new List<string>();
        }
        [ThreadStatic] static InventoryTransfer active;
        readonly InventoryTransfer previous;
        readonly Practice context;
        readonly bool group;
        readonly List<Row> rows=new List<Row>();
        readonly GameItem pack;
        readonly GameInventory ground,trash;
        InventoryTransfer(Practice p,bool many){
            context=p;group=many;previous=active;
            if(p.Exploring){
                var game=EmporiumEntry.Instance;
                pack=game?.afterhourPocketSlotInvBackpack?.childItem;
                ground=game?.afterhourInventory;
                trash=ModReflect.GetStatic<GameSlotInventory>("NightRun.TrashWindow","Slot");
            }else{
                var kit=p.Bag.Loadout;
                pack=kit?.Back?.childItem;ground=kit?.Ground;trash=kit?.Trash.Slot;
            }
        }
        string Where(GameInventory inv){
            if(inv==null)return "无容器";
            var section=context.Strip.Grid?.Section(inv);
            if(section!=null)return section;
            if(inv==ground)return "地面";
            if(inv==trash)return "销毁槽";
            var owner=inv.GetParentItem();
            for(int i=0;i<12&&owner!=null;i++){
                if(owner==pack)return "背包";
                owner=owner.parentInventory?.GetParentItem();
            }
            return "其他容器";
        }
        internal static InventoryTransfer Begin(List<GameItemElement> items,GameItem single=null,int requested=0){
            try{
                var p=HiveStrip.Context;
                if(p==null||HiveStrip.Playback!=0||(!p.Exploring&&!p.StorageOpen))return null;
                var a=new InventoryTransfer(p,items!=null);
                if(items!=null){foreach(var item in items)a.Add(item,0);}
                else a.Add(single,requested);
                if(a.rows.Count==0)return null;
                active=a;return a;
            }catch(Exception e){Director.Warn("库存转移采样失败 "+e.GetType().Name);return null;}
        }
        void Add(GameItem item,int count){
            if(item?.parentInventory==null||item.unitCount<=0)return;
            var origin=item.parentInventory;
            rows.Add(new Row{Item=item,Home=origin,From=Where(origin),
                Id=(item.identifier??"?").Replace('\n',' ').Replace('\r',' '),
                Requested=count>0?Math.Min(count,item.unitCount):item.unitCount});
        }
        static void Accept(Row r,string dest,int n){
            n=Math.Min(n,r.Requested-r.Moved);
            if(n<=0)return;
            r.Moved+=n;
            if(dest=="背包")r.ToPack+=n;
            r.Places.Add(dest+"×"+n);
        }
        internal static void Accepted(SlotMarker slot,int count){
            if(active==null||count<=0||slot?.item==null)return;
            try{
                var row=active.rows.Find(x=>x.Item==slot.item);
                var dest=slot.targetItem?.parentInventory??slot.inventory;
                if(row!=null&&dest!=null&&dest!=row.Home)Accept(row,active.Where(dest),count);
            }catch(Exception){/* telemetry cannot fail a game action */}
        }
        [System.Diagnostics.Conditional("DIRECTOR_TEST_TRACE")] static void Write(string text){}
        internal void Finish(Exception error){
            active=previous;
            try{
                foreach(var r in rows){
                    // Precise placement can bypass TryAcceptOnce entirely.
                    var now=r.Item.parentInventory;
                    if(now!=null&&now!=r.Home&&r.Moved==0)Accept(r,Where(now),r.Item.unitCount);
                }
                int asked=rows.Sum(r=>r.Requested),moved=rows.Sum(r=>r.Moved);
                // A transfer records where items went. The final loot receipt is
                // emitted separately, only for new items registered on panel close.
                if(context.Exploring&&error==null&&moved>0)
                    foreach(var row in rows)if(row.Moved>0)
                        HiveLog.Write(context.Room,"[库存] "+row.Id+" 从"+row.From+"移至"+string.Join("、",row.Places));
                Write("[长夜指挥][库存转移] "+(context.Exploring?"正式":"试战")+" 第"+(context.Room?.Round??0)+"回合"+
                    (group?" 框选":" 单拖")+" 选中="+rows.Count+" 总数量="+asked+" 转移数量="+moved+
                    " 背包实收="+rows.Sum(r=>r.ToPack)+" 未转移="+(asked-moved)+
                    (error==null?"":" 中断="+error.GetType().Name)+" 明细="+
                    string.Join("，",rows.Select(r=>r.Id+"×"+r.Requested+" "+r.From+"→"+
                        (r.Moved==0?"未转移":string.Join("+",r.Places)))));
            }catch(Exception e){Director.Warn("库存转移日志失败 "+e.GetType().Name);}
        }
    }
    [HarmonyPatch(typeof(ItemMultiSelectHandler),"EndGroupDrag")]
    internal static class GroupTransfer {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(List<GameItemElement> ___selectedItems,out InventoryTransfer __state)=>
            __state=InventoryTransfer.Begin(___selectedItems);
        static void Finalizer(InventoryTransfer __state,Exception __exception)=>__state?.Finish(__exception);
    }
    [HarmonyPatch(typeof(ItemMouseDragHandler),"EndDrag")]
    internal static class SingleTransfer {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(GameItemElement ___currentItem,int ___currentRemove,out InventoryTransfer __state)=>
            __state=InventoryTransfer.Begin(null,___currentItem,___currentRemove);
        static void Finalizer(InventoryTransfer __state,Exception __exception)=>__state?.Finish(__exception);
    }
    [HarmonyPatch(typeof(SlotMarker),nameof(SlotMarker.TryAcceptOnce),new[]{typeof(int)})]
    internal static class TransferAccepted {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(SlotMarker __instance,int __result)=>InventoryTransfer.Accepted(__instance,__result);
    }
}
