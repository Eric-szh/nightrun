using System;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Only the inventory path gives BeginThrow a consumption callback. Leave it
    // with BattleView so cancelling and retrying a bad cell remain native.
    internal static class HiveFlash {
        const string Dock="NightRun.BagDock";
        static Battle waiting;
        internal static bool Folded {get;private set;}
        internal static bool Pending(Battle room)=>waiting!=null && waiting==room;
        internal static void After(Battle battle,ItemKind kind,Action done,bool result){
            if(!result || kind!=ItemKind.Flashbang || done==null || Practice.Current!=null)return;
            var p=HiveStrip.Live;
            if(p!=null && p.Room==battle && !p.StorageOpen)waiting=battle;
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

    internal static class HiveFlashDock {
        // The private return enum BagDock.Mode defaults to Collapsed (0).
        internal static bool Allow()=>!HiveFlash.Folded;
    }
    internal static class HiveFlashEnd {
        internal static void After()=>HiveFlash.End();
    }
}
