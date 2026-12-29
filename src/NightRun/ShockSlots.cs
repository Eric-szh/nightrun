using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
















    internal static class ShockSlots
    {
        public static readonly string[] Ids = { "stun_baton", "tazer", "stun_gun" };


        public static bool IsShockId(string id) { return id == "stun_baton" || id == "tazer" || id == "stun_gun"; }

        private static readonly FactoryWrap _wrap = new FactoryWrap("电击电池槽", () => Ids, (item, id) => AddSlot(item, id), PatchLoaded);
        private static bool _loggedMade, _loggedFail;

        public static void OnDirectoryInit(ModItemDirectory dir) { _wrap.OnDirectoryInit(dir); }
        public static void OnGameLoadedInit() { _wrap.OnGameLoadedInit(); }
        public static void Uninstall() { _wrap.Uninstall(); }





        internal static readonly Dictionary<GameItem, GameSlotInventory> DevCellSlots = new Dictionary<GameItem, GameSlotInventory>();

        private static bool AddSlot(GameItem item, string id)
        {
            if (item.contentWindow != null) return false;
            PixelWindow built = null;
            try
            {
                var slot = new GameSlotInventory();

                int mods = id == MeleeDefs.StunBatonId ? RunSession.Config.MeleeSlotsBatonTop : 0;

                if (mods > 0 && KnifeSlots.AddSlots(item, mods, MachineHelper.PowerPanel(slot))) built = item.contentWindow;
                else
                {
                    if (mods > 0) slot = new GameSlotInventory();
                    built = MachineHelper.CreateMachineryWindow(true, new[] { MachineHelper.PowerPanel(slot) });

                    item.SetContentWindow(built);
                }

                slot.mayInventoryAddItemFunc = (it, inv) => GameBridge.IsCellItem(it) && GeneralHelper.IsItemOwned(it) && ItemPlaces.Why(PlaceRules.ShockSlotFree, inv.GetParentItem()) != PlaceNo.Mounted;
                DevCellSlots[item] = slot;
                slot.SetBackgroundFadeSprite("Items/items_tool", "battery100", 0.5f, 0.5f);
                slot.onSlotAddItemFunc += (it, inv, at) => { if (AudioManager.Instance != null) AudioManager.Instance.Play3("battery_insert"); };
                slot.onSlotRemoveItemFunc += (it, inv, at) => { if (AudioManager.Instance != null) AudioManager.Instance.Play3("battery_removed"); };
                if (!_loggedMade) { _loggedMade = true; ProbeLog.Line("[电击电池槽] 造了第一件带电池槽的 " + item.identifier); }
                return true;
            }
            catch (Exception e)
            {

                string undo = "";
                try
                {
                    if (built != null && item.contentWindow == built) item.SetContentWindow(null);
                    if (built != null) built.Destroy();
                }
                catch (Exception e2) { undo = "；拆窗口也出错：" + e2.GetType().Name + ": " + e2.Message; }
                if (!_loggedFail) { _loggedFail = true; ProbeLog.Line("!! [电击电池槽] 给 " + item.identifier + " 建电池槽出错，这一件照原版：" + e.GetType().Name + ": " + e.Message + undo); }
                return false;
            }
        }




        private static void PatchLoaded(string when)
        {
            if (EmporiumEntry.Instance == null) return;
            int found = 0, patched = 0;
            var seen = new HashSet<GameItem>();
            foreach (GameItem it in ItemPlaces.List(PlaceRules.LoadFix))
            {
                if (!IsShockId(it.identifier) || !seen.Add(it)) continue;
                if (it.contentWindow != null || !_wrap.Installed(it.identifier)) continue;
                found++;
                if (AddSlot(it, it.identifier)) patched++;
            }
            if (found == 0) { ProbeLog.Line("[电击电池槽] " + when + "：店里和带出去的东西里没有缺电池槽的电击武器"); return; }
            ProbeLog.Line("!! [电击电池槽] " + when + "：换上创建函数之前造的电击武器 " + found + " 件没有电池槽，补上了 " + patched
                + " 件；如果这是读档后才换上的，存档里插在槽里的电池这次没读回来（游戏日志里会有 child item load failure）");
        }
    }
}
