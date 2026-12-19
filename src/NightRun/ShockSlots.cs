using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{


















    internal static class ShockSlots
    {
        public static readonly string[] Ids = { "stun_baton", "tazer", "stun_gun" };


        public static bool IsShockId(string id) { return id == "stun_baton" || id == "tazer" || id == "stun_gun"; }

        private sealed class Entry
        {
            public string Id;
            public Func<GameItem> Orig;
            public Func<GameItem> Wrapped;
        }

        private static readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private static ModItemDirectory _dir;
        private static bool _loggedMade, _loggedFail;
        private static int _retries;


        public static void OnDirectoryInit(ModItemDirectory dir)
        {
            _dir = dir;
            _retries = 0;
            if (InstallAll("物品目录初始化")) return;

            Retry();
        }


        private static bool InstallAll(string when)
        {
            bool all = true;
            foreach (string id in Ids) all &= Install(id, when);
            return all;
        }

        private static bool Installed(string id)
        {
            Entry e;
            return _entries.TryGetValue(id, out e) && e.Wrapped != null && DirectoryMaster.GetFactory<GameItem>(id) == e.Wrapped;
        }

        private static void Retry()
        {
            if (_retries >= 2) { ProbeLog.Line("!! [电击电池槽] 两次重试都没把三件的创建函数全换上，没换上的照原版没有电池槽"); ProbeLog.Flush(); return; }
            float delay = _retries == 0 ? 0.01f : 1f;
            _retries++;
            ModHelper.Delay(NightRunMod.Id, delay, () => ProbeLog.Try("电击电池槽：重试", () =>
            {
                bool before = true;
                foreach (string id in Ids) before &= Installed(id);
                if (before) { ProbeLog.Flush(); return; }
                bool ok = InstallAll("重试 " + _retries);

                ProbeLog.Try("电击电池槽：补槽", () => PatchLoaded("重试 " + _retries + " 换上后"));
                if (!ok) Retry();
                ProbeLog.Flush();
            }));
        }


        private static bool Install(string id, string when)
        {
            if (_dir == null) return false;
            Func<GameItem> cur = DirectoryMaster.GetFactory<GameItem>(id);
            if (cur == null)
            {
                ProbeLog.Line("[电击电池槽] " + when + "：目录里还没有 " + id + " 的创建函数");
                return false;
            }
            Entry e;
            if (_entries.TryGetValue(id, out e) && e.Wrapped != null && cur == e.Wrapped) return true;
            e = new Entry { Id = id, Orig = cur };
            Entry captured = e;
            e.Wrapped = () => Make(captured);
            _entries[id] = e;

            for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(id); i++) { }
            bool ok = _dir.Add(id, e.Wrapped);
            Func<GameItem> now = DirectoryMaster.GetFactory<GameItem>(id);
            if (!ok || now != e.Wrapped)
            {

                ProbeLog.Line("!! [电击电池槽] " + when + "：登记 " + id + " 换过的创建函数失败（Add 返回 " + ok + "），放回原函数");
                if (now == null) _dir.Add(id, e.Orig);
                e.Wrapped = null;
                return false;
            }
            ProbeLog.Line("[电击电池槽] " + when + "：换了 " + id + " 的创建函数（原函数 + 一格电池槽）");
            return true;
        }


        public static void Uninstall()
        {
            if (_dir == null) return;
            foreach (Entry e in _entries.Values)
            {
                if (e.Orig == null || e.Wrapped == null) continue;
                if (DirectoryMaster.GetFactory<GameItem>(e.Id) != e.Wrapped) continue;
                for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(e.Id); i++) { }
                _dir.Add(e.Id, e.Orig);
                e.Wrapped = null;
                ProbeLog.Line("[电击电池槽] 放回了原版 " + e.Id + " 的创建函数");
            }
        }


        private static GameItem Make(Entry e)
        {
            GameItem item = e.Orig != null ? e.Orig() : null;
            if (item == null) return null;
            AddSlot(item, e.Id);
            return item;
        }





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

                slot.mayInventoryAddItemFunc = (it, inv) => GameBridge.IsCellItem(it) && GeneralHelper.IsItemOwned(it) && !KnifeSlots.InKnife(inv.GetParentItem());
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
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            int found = 0, patched = 0;
            var seen = new HashSet<GameItem>();
            foreach (var list in new[] { e.GetAllItems(), e.GetAllAfterhourOwnedItems() })
            {
                if (list == null) continue;
                foreach (GameItem it in list)
                {
                    if (it == null || !IsShockId(it.identifier) || !seen.Add(it)) continue;
                    if (it.contentWindow != null || !Installed(it.identifier)) continue;
                    found++;
                    if (AddSlot(it, it.identifier)) patched++;
                }
            }
            if (found == 0) { ProbeLog.Line("[电击电池槽] " + when + "：店里和带出去的东西里没有缺电池槽的电击武器"); return; }
            ProbeLog.Line("!! [电击电池槽] " + when + "：换上创建函数之前造的电击武器 " + found + " 件没有电池槽，补上了 " + patched
                + " 件；如果这是读档后才换上的，存档里插在槽里的电池这次没读回来（游戏日志里会有 child item load failure）");
        }


        public static void OnGameLoadedInit()
        {
            if (_dir == null) return;
            foreach (string id in Ids) if (!Installed(id)) Install(id, "读档前");
        }
    }
}
