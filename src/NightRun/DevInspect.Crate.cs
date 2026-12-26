#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static List<string> _crateRows;
        private static GameItem _crateGun;


        private static bool CratePack()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || !RunSession.Active) return Fail("没到夜行地点");
            OverflowCrate.ClearAll("测试开头");
            foreach (GameItem g in new List<GameItem>(e.afterhourInventory.childItems)) if (g != null) g.Destroy();
            RunSession.DevReloadCarried();
            string why;
            if (!RunSession.DevHoldGunId("smg", "“和平使者”冲锋枪", out why)) return Fail("冲锋枪拿不到手上：" + why);
            _crateGun = new[] { GearWindow.ItemIn(0), GearWindow.ItemIn(1) }.FirstOrDefault(x => x != null && x.identifier == "smg");
            if (_crateGun == null) return Fail("装备窗口手上不是冲锋枪");
            int n = HlFillUp(e.backInvinvElement) + HlFillUp(e.invElement) + HlFillUp(e.showcaseElement);
            foreach (GameItem bay in new List<GameItem>(e.GetAllOwnedItemsShallow(false)))
                if (bay != null && bay.IsGameItemType("STORAGE")) n += HlFillUp(bay);
            ProbeLog.Line("[crate] 手上 " + HlWhere(_crateGun) + "；店里塞了 " + n + " 件螺丝");
            return n > 0 || Fail("店里一件螺丝都没塞进去");
        }


        private static string CrateLeftOut()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            var slots = new List<GameSlotInventory> { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight };
            slots.AddRange(ItemPlaces.ExtraSlots());
            return string.Join("、", slots.Where(s => s != null && s.childItem != null).Select(s => s.childItem.identifier + "（" + HomeReturn.PlaceName(s) + "）").ToArray());
        }


        private static List<string> CrateRows()
        {
            var rows = new List<string>();
            if (!OverflowCrate.IsOpen) return rows;
            foreach (GameItem it in GraphUtils.FindAllChildrenType<GameItem>(OverflowCrate.Inner()))
            {
                string on = string.Join("+", it.itemFeatures.Select(f => f.GetCategory() + ":" + f.GetCurrentValueMod() + "@" + f.parentItemUniqueId).OrderBy(x => x, StringComparer.Ordinal).ToArray());
                bool top = it.parentInventory == OverflowCrate.Inner();
                rows.Add(it.uniqueId + " " + it.identifier + " ×" + it.unitCount + (top ? "" : " 装在里面") + (on == "" ? "" : " [" + on + "]"));
            }
            rows.Sort(StringComparer.Ordinal);
            return rows;
        }

        private static void AddCrateSteps(bool reload)
        {
            _room = "crate";
            KeepAfterLeave = true;

            if (!reload) _steps.Add(new Step { Slug = "crate-pack", Name = "手上拿冲锋枪，店里塞满", Shot = false, Pause = 1f, Stage = CratePack });
            _steps.Add(new Step
            {
                Slug = "crate-home", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });

            if (reload) { AddCrateReloadSteps(); return; }

            MCheck("crate-full", "店里放不下：手上的枪在临时储藏区，背包槽、口袋都空着", () =>
            {
                string left = CrateLeftOut();
                bool ok = _crateGun != null && OverflowCrate.IsOpen && _crateGun.parentInventory == OverflowCrate.Inner() && left == "";
                string line = (ok ? "对" : "不对") + "：冲锋枪 " + (_crateGun == null ? "没有" : HomeReturn.PlaceName(_crateGun.parentInventory)) + "；临时储藏区 " + OverflowCrate.Items().Count + " 件；留在外出格子里的 " + (left == "" ? "没有" : left);

                foreach (GameItem it in new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false))) if (it != null && it.identifier == HlFiller) it.Destroy();
                foreach (GameItem it in OverflowCrate.Items()) if (it != _crateGun) it.Destroy();
                return line;
            });

            MCheck("crate-save", "临时储藏区接着放一把装红点的枪、一瓶净水、一个装着刀的背包，存两次：存档里记着，格子里的一件没动，借来挂特征的垃圾桶还了原样", () =>
            {
                int had = CrateRows().Count;
                GameItem gun = GameBridge.SpawnPlain("smg"), water = GameBridge.SpawnById(SiteLoot.WaterBottle), pack = GameBridge.SpawnPlain("backpack_large");
                PreBuiltItemHelper.FitGunMod(gun, "rds");
                int left = GraphUtils.TryAcceptAll(pack, GameBridge.SpawnPlain("kitchen_knife"), -1);
                foreach (GameItem it in new[] { gun, water, pack }) if (OverflowCrate.TryPut(it, x => x.parentInventory == null) == null) return "不对：放不进 " + it.identifier;
                _crateRows = CrateRows();
                int bin = EmporiumEntry.Instance.trashcan.itemFeatures.Count;
                PlayerStore.Instance.SaveGame();
                PlayerStore.Instance.SaveGame();
                List<string> now = CrateRows();
                int binNow = EmporiumEntry.Instance.trashcan.itemFeatures.Count;
                bool ok = left <= 0 && had > 0 && _crateRows.Count == had + 5 && _crateRows.Any(x => x.Contains("[")) && now.SequenceEqual(_crateRows) && OverflowSave.DevKept && bin == binNow;
                return (ok ? "对" : "不对") + "：" + string.Join("；", _crateRows.ToArray()) + "；存后 " + now.Count + " 件、存档里" + (OverflowSave.DevKept ? "有" : "没有") + "；垃圾桶特征 " + bin + " → " + binNow;
            });
        }


        private static string CrateFace()
        {
            if (!OverflowCrate.IsOpen) return "没有|0";
            return (OverflowCrate.DevWindow.rectTransform.gameObject.activeInHierarchy ? "露着" : "藏着") + "|" + CrateRows().Count;
        }

        private static string CrateWant(string want) { string now = CrateFace(); return (now == want ? "对" : "不对") + "：" + now + "（该是 " + want + "）"; }

        private static int _cnCount;


        private static string CrateGrow()
        {
            string before = OverflowCrate.DevGridSize;
            for (int i = 0; i < 40 && OverflowCrate.DevGridSize == before; i++, _cnCount++)
                if (OverflowCrate.TryPut(GameBridge.SpawnPlain("smg"), x => x.parentInventory == null) == null) return "不对：放不进 smg";
            if (OverflowCrate.DevGridSize == before) return "不对：格子一直是 " + before;
            return CrateWant("藏着|" + _cnCount);
        }


        private static void AddCrateNightSteps(bool down)
        {
            _room = "crate-night";
            KeepAfterLeave = true;
            MCheck("cn-board", "目标板上临时储藏区照常露着", () =>
            {
                OverflowCrate.ClearAll("测试开头");
                foreach (string id in new[] { SiteLoot.WaterBottle, HlFiller })
                    if (OverflowCrate.TryPut(GameBridge.SpawnById(id), x => x.parentInventory == null) == null) return "不对：放不进 " + id;
                return CrateWant("露着|2");
            }, 1f);
            MCheck("cn-depart", "出发后藏起来", () =>
            {
                RunSession.DevDenSeen = true;
                if (!RunSession.DevGo(Sites.All[0].Id)) return "不对：出发不了";
                return CrateWant("藏着|2");
            }, 2f);
            MCheck("cn-night-open", "夜里新开的临时储藏区窗口也藏着", () =>
            {
                OverflowCrate.ClearAll("测试：夜里新开");
                _cnCount = 0;
                foreach (string id in new[] { SiteLoot.WaterBottle, HlFiller })
                {
                    if (OverflowCrate.TryPut(GameBridge.SpawnById(id), x => x.parentInventory == null) == null) return "不对：放不进 " + id;
                    _cnCount++;
                }
                return CrateWant("藏着|2");
            }, 1f);
            MCheck("cn-night-grow", "夜里换大格子以后也藏着", CrateGrow, 1f);
            if (down)
            {
                MCheck("cn-room", "进一间有人的房", () =>
                {
                    Route r = RunSession.DevRoute;
                    foreach (RouteNode n in r.Nodes)
                        if (n.Layout != null && n.Kind != RoomKind.Rest && RunSession.DevEnterAny(n.Id)) return CrateWant("藏着|" + _cnCount);
                    return "不对：没有进得去的房";
                }, 2f);
                MCheck("cn-down", "倒下，结算窗口上还藏着", () => { RunSession.DevDown(); return "对：结束回合让自己倒下"; }, 8f);
                MCheck("cn-summary", "倒下结算时还藏着", () => SummaryView.IsOpen ? CrateWant("藏着|" + _cnCount) : "不对：结算没开");
            }
            else MCheck("cn-summary", "放弃返回的结算上还藏着", () => { RunSession.DevFinish(); return SummaryView.IsOpen ? CrateWant("藏着|" + _cnCount) : "不对：结算没开"; }, 3f);
            MCheck("cn-summary-grow", "结算窗口开着时换大格子也藏着", CrateGrow, 1f);
            MCheck("cn-back", "返回店铺", () => { SummaryView.DevBack(); return "对：点了返回店铺"; }, 5f);
            MCheck("cn-home", "回店后露出来，一件不少", () =>
            {
                string line = RunSession.Active ? "不对：还在外面" : CrateWant("露着|" + _cnCount);
                OverflowCrate.ClearAll("测试结束");
                RunSession.DevDenSeen = null;
                KeepAfterLeave = false;
                return line;
            });
        }

        private static void AddCrateReloadSteps()
        {
            MCheck("crate-loaded", "读档后临时储藏区开着，每件都在、和存前一样，店里没有多出一份", () =>
            {
                if (_crateRows == null) return "不对：要接在 crate 后面连着跑（unattended.py crate,crate-reload）";
                List<string> now = CrateRows();
                var store = new HashSet<int>(EmporiumEntry.Instance.GetAllItems().Select(x => x.uniqueId));
                List<GameItem> inside = OverflowCrate.IsOpen ? GraphUtils.FindAllChildrenType<GameItem>(OverflowCrate.Inner()) : new List<GameItem>();
                int twice = inside.Count(x => store.Contains(x.uniqueId));
                string face = CrateFace();
                bool ok = OverflowCrate.IsOpen && now.SequenceEqual(_crateRows) && twice == 0 && face.StartsWith("露着", StringComparison.Ordinal);
                return (ok ? "对" : "不对") + "：" + face + "；" + string.Join("；", now.ToArray()) + "；店里又有一份的 " + twice + " 件";
            });

            MCheck("crate-taken", "拿走一件再存：存着的跟着少一件；全拿走再存：存档里不留", () =>
            {
                List<GameItem> top = OverflowCrate.Items();
                if (top.Count != 4) return "不对：里面 " + top.Count + " 件，该 4 件（手上带回来的枪、装红点的枪、水、背包）";
                top[0].Destroy();
                PlayerStore.Instance.SaveGame();
                int three = OverflowSave.DevCount;
                foreach (GameItem it in OverflowCrate.Items()) it.Destroy();
                PlayerStore.Instance.SaveGame();
                KeepAfterLeave = false;
                return (three == 3 && !OverflowSave.DevKept ? "对" : "不对") + "：拿走一件后记着 " + three + " 件；全拿走后存档里" + (OverflowSave.DevKept ? "还有" : "没有");
            });
        }
    }
}
#endif
