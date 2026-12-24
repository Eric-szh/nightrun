#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static bool SsHas(string key) { return GameBridge.IsRegistered(RunSession.DevCarriedNow, Ft(key)); }

        private static void SsTake(string key, string id)
        {
            string why;
            _ft[key] = GameBridge.DevStoreGive(id, out why);
            FtNeed(Ft(key) != null, key + "：" + why);
        }

        private static void AddSlotShelfSteps()
        {
            KeepAfterLeave = true;
            _room = "slotshelf";
            int slot = GearWindow.FirstUtilitySlot;
            FtCheck("ss-kit", "清空身上，只带一个背包", 0.5f, () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                if (!BkEmpty("slotshelf")) return;
                FtE.selectedBackpack = FtOwn("背包", "backpack_large", FtE.afterhourPocketSlotInvBackpack);
                RunSession.DevReloadCarried();
            });
            FtCheck("ss-back", "库存的能量饮料直接拖进辅助格，再拖回库存窗口，关窗口", 1f, () =>
            {
                SsTake("放回的饮料", Abilities.EnergyDrinkId);
                RunSession.OpenShelf();
                FtNeed(StoreShelf.IsOpen, "库存窗口没开");
                FtGear("放回的饮料", slot);
                FtNeed(SsHas("放回的饮料"), "放进辅助格没登记上");
                FtInto("放回的饮料", FtE.invElement);
                RunSession.DevCloseShelf();
                FtNeed(!SsHas("放回的饮料"), "放回库存了还算带着");
            });
            FtCheck("ss-bag", "库存的零嚼、能量饮料拿到背包，关窗口", 1f, () =>
            {
                SsTake("库存的零嚼", Abilities.ZeroChewId);
                SsTake("库存的饮料", Abilities.EnergyDrinkId);
                RunSession.OpenShelf();
                FtInto("库存的零嚼", BkBag);
                FtInto("库存的饮料", BkBag);
                RunSession.DevCloseShelf();
                FtNeed(SsHas("库存的零嚼") && SsHas("库存的饮料"), "关窗口时没登记上");
            });
            FtCheck("ss-slot", "两样挪进辅助格", 0.5f, () => { FtGear("库存的零嚼", slot); FtGear("库存的饮料", slot + 1); });
            FtCheck("ss-go", "出发去拾荒客营地", 2f, () => FtGo(new FtTrip { Id = "slotshelf", Stealth = true }));
            FtCheck("ss-use", "路线图上双击辅助格里的零嚼", 1f, () =>
            {
                RunSession.DevLooseTick();
                FtNeed(SsHas("库存的零嚼"), "出发后零嚼不算带着了");
                FtNeed(SsHas("库存的饮料"), "出发后能量饮料不算带着了");
                FtNeed(RunSession.DevState.Items[(int)ItemKind.ZeroChew] == 1, "带着的零嚼记成 " + RunSession.DevState.Items[(int)ItemKind.ZeroChew] + " 份");
                GameItem it = Ft("库存的零嚼");
                bool can = it.MayActivateSlotItem() && it.CanActivateSlotItem();
                FtNeed(can && GameBridge.IsHookedLive(it), "双击没接上");

                if (can) it.ActivateSlotItem();
                FtNeed(!FtDead(it), "这里不用吃喝，零嚼不该被吃掉");
                FtNeed(RunSession.DevState.Items[(int)ItemKind.ZeroChew] == 1, "双击后零嚼记成 " + RunSession.DevState.Items[(int)ItemKind.ZeroChew] + " 份");
            });
            FtPress("ss", Loc.T("nightrun.run.leave_abandon"));
            PkBack("ss");
            Pk("ss-settle", "等回店收完", () => true, 4f);
            FtCheck("ss-end", "收拾", 1f, () =>
            {
                FtNeed(!RunSession.Active && EmporiumEntry.Instance != null, "没回到店里");
                FtClean();
                CurrentSuite = "slotshelf";
                TargetBoard.DevTonight.Clear();
                TakePerks();
            });
        }
    }
}
#endif
