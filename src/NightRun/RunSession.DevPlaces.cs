#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {
        internal static List<GameItem> DevFcStashed() { return RoomGround.Rooms.All().ToList(); }
        internal static List<GameItem> DevFcLoot() { return _loot.All.ToList(); }


        internal static bool DevPlCaseDrop()
        {
            List<List<BoxItem>> boxes = _route.Nodes.Where(n => n.Boxes != null).SelectMany(n => n.Boxes).ToList();
            List<int> was = boxes.Select(b => b.Count).ToList();
            DevCaseDrops();
            int at = boxes.FindIndex(b => b.Count > was[boxes.IndexOf(b)]);
            if (at >= 0) boxes[at].RemoveAt(0);
            return at >= 0;
        }


        internal static bool DevPlRescue(GameItem holder)
        {
            List<GameItem> was = _loot.All.ToList();
            _loot.Clear(LootClear.GoodsOnly);
            _loot.Take(holder);
            int inside = GameBridge.Kids(holder, "位置快照").Count;
            try { DevEndItems().Do(EndStep.DownRescue); return GameBridge.Kids(holder, "位置快照").Count < inside; }
            finally { _loot.Clear(LootClear.GoodsOnly); _loot.Take(was); }
        }


        internal static bool DevPlRefund(GameItem gun)
        {
            var c = new Carried { Cfg = Cfg };
            HandOption o = GameBridge.RegisterHandLoot(c, null, gun, Cfg);
            o.Held.Loaded = 1;
            Carried was = _carried;
            _carried = c;
            try { RefundMagazines(); } finally { _carried = was; }
            return o.Held.Loaded == 0;
        }


        internal static bool DevPlShelfReal(GameItem it)
        {
            StoreShelf.TakeOut(it);
            SyncShelfCarried("位置快照");
            bool got = _shelfRegistered.Contains(it);
            StoreShelf.PutBack(it);
            SyncShelfCarried("位置快照还原");
            return got;
        }

        internal static bool DevPlGunShown(GameItem it) { return OnBodyGuns(new List<HandOption> { new HandOption { Item = it } }).Count > 0; }
        internal static bool DevPlCareRedraw(GameItem it, string where) { string s = CareState(new List<HandOption> { new HandOption { Item = it } }, true, where); return s != "" && !s.EndsWith("/", StringComparison.Ordinal); }
        internal static bool DevPlHas(string id) { return HasCarried(id); }
        internal static GameItem DevPlLoose(string id) { return FindLoose(id); }
        internal static string DevPlLight() { return Convert.ToString(LightCarried()); }
        internal static bool DevPlBayLetsGo() { return StorageBayLetsGo(); }

        internal static List<GameItem> DevPlRoots() { return ItemPlaces.List(PlaceRules.KeepsakeRoots).Concat(_loot.All).ToList(); }
        internal static void DevPlCollectPasses() { DevEndItems().Do(EndStep.GatePasses); }
        internal static void DevPlLoseCarried() { DevEndItems().LoseCarried(); }

        private static EndItems<GameItem> DevEndItems() { return new EndItems<GameItem>("开发", false, _loot, TakenItems.Book, new EndHost()); }


        internal static bool DevPlShelfIn(GameItem it) { return !GearWindow.Items().Contains(it) && DevSpots.OnBody(it); }


        internal static bool DevPlStash(GameItem it)
        {
            if (it == null) return false;
            if (it.parentInventory != null) it.parentInventory.Expel(it);
            if (it.parentInventory != null) return false;
            RoomGround.Rooms.Put(987654, new[] { it });
            return GroundStashed(it);
        }


        internal static bool DevServiceHand(int h) { return ServiceHandBetweenRooms(h, "开发"); }

        internal static void DevPlUnstash(GameItem it) { ForgetStashedLoot(it); }


        internal static void DevPlForgetTaken(GameItem it)
        {
            TakenItems.Book.RemoveItem(it);
            _loot.Forget(it);
        }
    }
}
#endif
