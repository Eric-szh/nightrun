using System;

namespace NightRun
{

















    internal static class RevolverRail
    {
        public const string RevolverId = "revolver";

        private static readonly FactoryWrap _wrap = new FactoryWrap("左轮导轨", () => new[] { RevolverId }, (item, id) => AddRail(item), PatchLoaded);
        private static bool _loggedMade, _loggedFail;

        public static void OnDirectoryInit(ModItemDirectory dir) { _wrap.OnDirectoryInit(dir); }
        public static void OnGameLoadedInit() { _wrap.OnGameLoadedInit(); }
        public static void Uninstall() { _wrap.Uninstall(); }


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
            if (EmporiumEntry.Instance == null) return;
            int found = 0, patched = 0;
            var seen = new System.Collections.Generic.HashSet<GameItem>();
            foreach (GameItem it in ItemPlaces.List(Rules.PlaceRules.LoadFix))
            {
                if (it.identifier != RevolverId || !seen.Add(it)) continue;
                if (it.contentWindow != null || !_wrap.Installed(RevolverId)) continue;
                found++;
                if (AddRail(it)) patched++;
            }
            if (found == 0) { ProbeLog.Line("[左轮导轨] " + when + "：店里和带出去的东西里没有缺改枪窗口的左轮"); return; }
            ProbeLog.Line("!! [左轮导轨] " + when + "：换上创建函数之前造的左轮 " + found + " 把没有改枪窗口，补上了 " + patched
                + " 把；如果这是读档后才换上的，存档里装在左轮导轨上的红点这次没读回来（游戏日志里会有 child item load failure）");
        }
    }
}
