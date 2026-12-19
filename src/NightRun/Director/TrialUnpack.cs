using System;
using HarmonyLib;
using UnityEngine;

namespace NightRunRatDirector {
    // Native TakeOneOut first tries the compactor itself, then EmporiumTryAdd,
    // whose spill chain can reach the real shop even when its UI is hidden.
    [HarmonyPatch(typeof(MaterialCompactorHelper),nameof(MaterialCompactorHelper.TakeOneOut))]
    internal static class TrialUnpack {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(GameItem __0){
            var practice=Practice.Current;
            var kit=practice?.Bag.Loadout;
            if(kit==null || practice.Exploring || __0==null)return true;
            try{
                if(!kit.Owns(__0.parentInventory) && practice.Strip.Grid?.HandLoot(__0)!=true)return true;
                if(__0.parentInventory==kit.Trash.Slot || !GeneralHelper.IsItemOwned(__0) ||
                   MaterialCompactorHelper.KindOfCompacted(__0)==null)return false;
                var id=__0.identifier;
                int before=MaterialCompactorHelper.GetCount(__0);
                var destination=Extract(kit,__0,before);
                Report(practice.Bag,id,before,destination);
            }catch(Exception ex){
                Debug.LogWarning("[长夜指挥] 试战解压失败 "+ex);
            }
            return false;
        }
        static string Extract(TrialLoadout kit,GameItem bundle,int count){
            var item=DirectoryMaster.Item(MaterialCompactorHelper.MaterialIdOf(bundle),true);
            try{
                item.unitValue=bundle.unitValue/count;
                // TryAcceptAll also returns zero after a full stack merge,
                // in which case the temporary item has no parent.
                string where;
                if(kit.Ground!=null && GraphUtils.TryAcceptAll(kit.Ground,item,1)==0)where="地面";
                else if(kit.Pack!=null && GraphUtils.TryAcceptAll(kit.Pack,item,1)==0)where="背包";
                else return null;
                MaterialCompactorHelper.ConsumeUnit(bundle);
                return where;
            }finally{
                if(item.parentInventory==null)item.Destroy();
            }
        }
        static void Report(TrialBag bag,string id,int before,string destination){
            bag.Notify(destination==null?"地面和背包均放不下，压缩包未消耗。请先腾出空间。":
                "已取出 1 件，放入"+destination+"，压缩包剩余 "+(before-1)+" 件",destination==null);
        }
    }
}
