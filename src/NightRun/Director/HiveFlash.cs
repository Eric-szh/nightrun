using System;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Only the inventory path gives BeginThrow a consumption callback. Leave it
    // with BattleView so cancelling and retrying a bad cell remain native.
    [HarmonyPatch("NightRun.BattleView","BeginThrow",MethodType.Normal)]
    internal static class HiveFlash {
        static bool Prepare() => !DirectorHost.UseLegacy;

        const string Dock="NightRun.BagDock";
        static Battle waiting;
        internal static bool Folded {get;private set;}
        internal static bool Pending(Battle room)=>waiting!=null && waiting==room;
        static void Postfix(Battle ____b,ItemKind __0,Action __1,bool __result){
            if(!__result || __0!=ItemKind.Flashbang || __1==null || Practice.Current!=null)return;
            var p=HiveStrip.Live;
            if(p!=null && p.Room==____b && !p.StorageOpen)waiting=____b;
        }

        // Keep the activation click off the board through Unity's event pass.
        internal static void Tick(){
            if(waiting!=null)Advance(MouseHeld());
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static bool MouseHeld()=>Input.GetMouseButton(0)||Input.GetMouseButton(1);
        static void Advance(bool held){
            if(waiting==null||held)return;
            var room=waiting;
            waiting=null;
            if(Practice.Current!=null || HiveStrip.Live?.Room!=room || room.IsOver || HiveStrip.Live.StorageOpen)return;
            try{
                ModReflect.CallStatic(Dock,"ClearManual","据点闪光弹选格");
                // Suppress automatic holds and pinned mode only while aiming.
                // Do not toggle a closed bag or clear other windows' hold tokens.
                Folded=Convert.ToInt32(ModReflect.CallStatic(Dock,"get_Current"))!=0;
                ModReflect.CallStatic(Dock,"Sync","据点闪光弹选格");
                HideContents();
            }catch(Exception e){
                End();
                Director.Warn("据点选格收起背包 "+e.Message);
            }
        }
        static void HideContents(){
            if(ItemContextHandler.current!=null)ItemContextHandler.current.Stop(false);
            var owned=EmporiumEntry.Instance?.GetAllAfterhourOwnedItems();
            if(owned==null)return;
            foreach(var item in owned){
                var window=item?.contentWindow;
                if(window!=null && window.IsVisible())window.Hide();
            }
        }
        internal static void End(){
            waiting=null;
            if(!Folded)return;
            Folded=false;
            try{ModReflect.CallStatic(Dock,"Sync","据点闪光弹选格结束");}
            catch(Exception e){Director.Warn("据点选格恢复背包 "+e.Message);}
        }
    }

    [HarmonyPatch("NightRun.BagDock","Current",MethodType.Getter)]
    internal static class HiveFlashDock {
        static bool Prepare() => !DirectorHost.UseLegacy;

        // The private return enum BagDock.Mode defaults to Collapsed (0).
        static bool Prefix()=>!HiveFlash.Folded;
    }
    [HarmonyPatch("NightRun.BattleView","ClearPending",MethodType.Normal)]
    internal static class HiveFlashEnd {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix()=>HiveFlash.End();
    }
}
