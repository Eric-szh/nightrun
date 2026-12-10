using System;

namespace NightRun
{






















    internal static class RevolverRail
    {
        public const string RevolverId = "revolver";

        private static Func<GameItem> _orig;
        private static Func<GameItem> _wrapped;
        private static ModItemDirectory _dir;
        private static bool _loggedMade, _loggedFail;
        private static int _retries;


        public static void OnDirectoryInit(ModItemDirectory dir)
        {
            _dir = dir;
            _retries = 0;
            if (Install("物品目录初始化")) return;

            Retry();
        }

        private static void Retry()
        {
            if (_retries >= 2) { ProbeLog.Line("!! [左轮导轨] 两次重试都没拿到原版左轮的创建函数，左轮照原版不能改装"); ProbeLog.Flush(); return; }
            float delay = _retries == 0 ? 0.01f : 1f;
            _retries++;
            ModHelper.Delay(NightRunMod.Id, delay, () => ProbeLog.Try("左轮导轨：重试", () =>
            {
                Func<GameItem> cur = DirectoryMaster.GetFactory<GameItem>(RevolverId);
                if (_wrapped != null && cur == _wrapped) { ProbeLog.Flush(); return; }
                if (!Install("重试 " + _retries)) Retry();

                else ProbeLog.Try("左轮导轨：补窗口", () => PatchLoaded("重试 " + _retries + " 换上后"));
                ProbeLog.Flush();
            }));
        }


        private static bool Install(string when)
        {
            if (_dir == null) return false;
            Func<GameItem> cur = DirectoryMaster.GetFactory<GameItem>(RevolverId);
            if (cur == null)
            {
                ProbeLog.Line("[左轮导轨] " + when + "：目录里还没有 " + RevolverId + " 的创建函数");
                return false;
            }
            if (_wrapped != null && cur == _wrapped) return true;
            _orig = cur;
            _wrapped = Make;

            for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(RevolverId); i++) { }
            bool ok = _dir.Add(RevolverId, _wrapped);
            Func<GameItem> now = DirectoryMaster.GetFactory<GameItem>(RevolverId);
            if (!ok || now != _wrapped)
            {

                ProbeLog.Line("!! [左轮导轨] " + when + "：登记换过的创建函数失败（Add 返回 " + ok + "），放回原函数");
                if (now == null) _dir.Add(RevolverId, _orig);
                _wrapped = null;
                return false;
            }
            ProbeLog.Line("[左轮导轨] " + when + "：换了 " + RevolverId + " 的创建函数（原函数 + 改枪窗口 + 只开导轨槽）");
            return true;
        }


        public static void Uninstall()
        {
            if (_dir == null || _orig == null || _wrapped == null) return;
            if (DirectoryMaster.GetFactory<GameItem>(RevolverId) != _wrapped) return;
            for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(RevolverId); i++) { }
            _dir.Add(RevolverId, _orig);
            _wrapped = null;
            ProbeLog.Line("[左轮导轨] 放回了原版左轮的创建函数");
        }


        private static GameItem Make()
        {
            GameItem item = _orig != null ? _orig() : null;
            if (item == null) return null;
            AddRail(item);
            return item;
        }


        private static bool AddRail(GameItem item)
        {
            if (item.contentWindow != null) return false;
            PixelWindow built = null;
            try
            {
                var w = GunModHelper.CreateGunModWindow(true, true, 5);
                built = w.Item1;

                item.SetContentWindow(w.Item1);
                GunModHelper.EnableRailSlot(w.Item3);
                Func<GameItem, GameInventory, bool> none = (it, inv) => false;
                w.Item2.mayInventoryAddItemFunc = none;
                w.Item4.mayInventoryAddItemFunc = none;
                w.Item5.mayInventoryAddItemFunc = none;
                w.Item6.mayInventoryAddItemFunc = none;
                w.Item7.mayInventoryAddItemFunc = none;
                w.Rest.Item1.mayInventoryAddItemFunc = none;
                w.Rest.Item2.mayInventoryAddItemFunc = none;
                if (!_loggedMade) { _loggedMade = true; ProbeLog.Line("[左轮导轨] 造了第一把带改枪窗口的左轮"); }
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
                if (!_loggedFail) { _loggedFail = true; ProbeLog.Line("!! [左轮导轨] 给左轮建改枪窗口出错，这一把照原版：" + e.GetType().Name + ": " + e.Message + undo); }
                return false;
            }
        }






        private static void PatchLoaded(string when)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            int found = 0, patched = 0;
            var seen = new System.Collections.Generic.HashSet<GameItem>();
            foreach (var list in new[] { e.GetAllItems(), e.GetAllAfterhourOwnedItems() })
            {
                if (list == null) continue;
                foreach (GameItem it in list)
                {
                    if (it == null || it.identifier != RevolverId || !seen.Add(it)) continue;
                    if (it.contentWindow != null) continue;
                    found++;
                    if (AddRail(it)) patched++;
                }
            }
            if (found == 0) { ProbeLog.Line("[左轮导轨] " + when + "：店里和带出去的东西里没有缺改枪窗口的左轮"); return; }
            ProbeLog.Line("!! [左轮导轨] " + when + "：换上创建函数之前造的左轮 " + found + " 把没有改枪窗口，补上了 " + patched
                + " 把；如果这是读档后才换上的，存档里装在左轮导轨上的红点这次没读回来（游戏日志里会有 child item load failure）");
        }




        public static void OnGameLoadedInit()
        {
            if (_dir == null) return;
            Func<GameItem> cur = DirectoryMaster.GetFactory<GameItem>(RevolverId);
            if (_wrapped != null && cur == _wrapped) return;
            Install("读档前");
        }
    }
}
