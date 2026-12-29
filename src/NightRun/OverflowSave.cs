using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NightRun
{










    internal static class OverflowSave
    {

        private const string ItemsKey = "nightrun.crate.items", MetaKey = "nightrun.crate.meta";
        private const string Bag = "save_bag";

        private static readonly List<ItemFeature> _hung = new List<ItemFeature>();
        private static GameItem _hook;
        private static GameItem _bag;


        public static void Hook()
        {
            ModHook.OnGameSaving += () => { ProbeLog.Try("存档前收摊", () => Counter.Close("存档")); ProbeLog.Try("临时储藏区：存", Save); };
            ModHook.OnGameSaved += () => ProbeLog.Try("临时储藏区：存完", Unhang);
            ModHook.OnGameLoadedInit += () => { _bag = null; _hung.Clear(); _hook = null; };
            ModHook.OnGameLoadedNormal += () => ProbeLog.Try("临时储藏区：读", Load);

            ModHook.OnGameLoadedLate += () => { if (_bag != null) ModHelper.Delay(NightRunMod.Id, 0.05f, () => ProbeLog.Try("临时储藏区：放回", Settle)); };
        }



        private static void Save()
        {
            Unhang();
            Settle();
            Forget();
            List<GameItem> items = OverflowCrate.Items();
            if (items.Count == 0) return;
            PlayerStore ps = PlayerStore.Instance;
            List<ItemFeature> was = ps.savedItemFeatureList, mine = new List<ItemFeature>();
            List<SaveItemNode> nodes;
            GameItem bag = GameBridge.SpawnPlain(Bag);
            try
            {
                List<SaveItemNode> shell = SaveManager.EncodeNodes(bag);
                ps.savedItemFeatureList = mine;
                nodes = SaveManager.EncodeNodes(OverflowCrate.Inner());
                var inside = new HashSet<long>();
                foreach (SaveItemNode n in nodes) foreach (long c in n.childItems) inside.Add(c);
                int slot = InventoryIndex(bag);
                SaveItemNode root = shell[0];
                root.uuid = -1;
                foreach (SaveItemNode n in nodes) if (!inside.Contains(n.uuid)) { root.childItems.Add(n.uuid); root.childItemInventoryNode.Add(slot); }
                if (root.childItems.Count != items.Count) ProbeLog.Line("!! [临时储藏区] 里面 " + items.Count + " 件，编出来 " + root.childItems.Count + " 件");
                nodes.Insert(0, root);
            }
            finally
            {
                ps.savedItemFeatureList = was;
                bag.Destroy();
            }
            GridShape size = OverflowCrate.Inner() is GameGridInventory ? ((GameGridInventory)OverflowCrate.Inner()).inventoryShape : null;
            ModHelper.SetModData(NightRunMod.Id, ItemsKey, JsonUtility.ToJson(new SaveState { saveItems = nodes }));
            ModHelper.SetModData(NightRunMod.Id, MetaKey, string.Join("|", new[] { Text(items.Count), Text(size != null ? size.width : OverflowCrate.BaseW), Text(size != null ? size.height : OverflowCrate.BaseH), Text(Today) }));
            _hook = EmporiumEntry.Instance.trashcan;
            _hung.AddRange(mine);
            _hook.itemFeatures.AddRange(mine);
            ProbeLog.Line("[临时储藏区] 跟着存档记下 " + items.Count + " 件（连里面的 " + (nodes.Count - 1) + " 件、特征 " + mine.Count + " 条）");
        }

        private static void Unhang()
        {
            if (_hook != null && _hook.itemFeatures != null) foreach (ItemFeature f in _hung) _hook.itemFeatures.Remove(f);
            _hung.Clear();
            _hook = null;
        }

        private static void Forget()
        {
            ModHelper.RemoveModData(NightRunMod.Id, ItemsKey);
            ModHelper.RemoveModData(NightRunMod.Id, MetaKey);
        }


        private static int InventoryIndex(GameItem bag)
        {
            GraphNodeStorage want = bag.contentWindow.child;
            var seen = new List<GraphNodeStorage>();
            var queue = new Queue<GraphNodeStorage>(bag.children);
            while (queue.Count > 0)
            {
                GraphNodeStorage n = queue.Dequeue();
                if (n is GameItem || seen.Contains(n)) continue;
                if (n == want) return seen.Count;
                seen.Add(n);
                foreach (GraphNodeStorage c in n.children) queue.Enqueue(c);
            }
            throw new InvalidOperationException("存档袋里没找到格子");
        }

#if !NR_RELEASE

        internal static bool DevKept { get { return ModHelper.HasModData(NightRunMod.Id, ItemsKey); } }
        internal static int DevCount { get { return DevKept ? JsonUtility.FromJson<SaveState>(ModHelper.GetModData(NightRunMod.Id, ItemsKey, "")).saveItems[0].childItems.Count : 0; } }
#endif



        private static int _count, _w, _h;

        private static void Load()
        {
            _bag = null;
            if (!ModHelper.HasModData(NightRunMod.Id, ItemsKey)) return;
            string[] f = ModHelper.GetModData(NightRunMod.Id, MetaKey, "").Split('|');
            int day = -1;
            if (f.Length != 4 || !Int(f[0], out _count) || !Int(f[1], out _w) || !Int(f[2], out _h) || !Int(f[3], out day) || day != Today)
            {
                ProbeLog.Line("[临时储藏区] 存档里记着的不是今天的（第 " + day + " 天，今天第 " + Today + " 天），不放回");
                Forget();
                return;
            }
            GameItem bag = GameBridge.SpawnPlain(Bag);
            if (!GameBridge.PlaceOnGround(bag))
            {
                ProbeLog.Line("!! [临时储藏区] 存档袋放不上外出地面，读回来的东西贴不上特征、补不了图");
                bag = GameBridge.SpawnPlain(Bag);
            }
            _bag = bag;
            PlayerStore.Instance.DecodeSaveItem(ModHelper.GetModData(NightRunMod.Id, ItemsKey, ""), (GameInventory)bag.contentWindow.child);
        }

        private static void Settle()
        {
            GameItem bag = _bag;
            _bag = null;
            if (bag == null) return;
            var from = (GameInventory)bag.contentWindow.child;
            var items = new List<GameItem>();
            foreach (GraphNodeStorage c in from.children) if (c is GameItem) items.Add((GameItem)c);
            int put = OverflowCrate.Restore(items, from, _w, _h);
            ProbeLog.Line((put == _count ? "" : "!! ") + "[临时储藏区] 读档放回 " + put + " 件，存的时候 " + _count + " 件");
            if (put == items.Count) bag.Destroy();
            else ProbeLog.Line("!! [临时储藏区] 有 " + (items.Count - put) + " 件放不回，留在外出窗口的地面上（袋子里）");
        }

        private static int Today { get { return StoreStation.Instance.dayCounter; } }

        private static string Text(int v) { return v.ToString(CultureInfo.InvariantCulture); }

        private static bool Int(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }
    }
}
