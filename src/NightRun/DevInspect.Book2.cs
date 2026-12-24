#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static void AddBook2Steps()
        {
            KeepAfterLeave = true;
            _room = "book2";
            MCheck("bk-list", "记下店里原有的", () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                _bkRows = 0;
                _bkOther.Clear();
                DevBookSpy.Set(true, "book2");
                return "对";
            });
            Bk2Board();
            Bk2Route();
            Bk2Room();
            Bk2Exit();
        }

        private static void Bk2Board()
        {
            BkDo("kit", "清空身上，摆带出门的，重读一遍", () =>
            {
                if (!BkEmpty("book2")) return;
                EmporiumEntry e = FtE;
                e.selectedBackpack = FtOwn("背包", "backpack_large", e.afterhourPocketSlotInvBackpack);
                BkStack(FtOwn("前面的绷带", "bandage_item", null), 3);
                FtInto("前面的绷带", BkBag);
                BkStack(FtOwn("后面的绷带", "bandage_item", null), 3);
                FtInto("后面的绷带", BkBag);
                FtOwn("普通弹", "small_pistol_ammo", BkBag);
                FtOwn("低致命弹", "small_pistol_ammo_nl", BkBag);
                FtEnergy(FtOwn("备用电池", "energy_credit_ext", BkBag), 130);
                FtEnergy(FtOwn("要销毁的电池", "energy_credit_ext", BkBag), 80);
                FtOwn("要销毁的啤酒", "red_beer", BkBag);
                FtOwn("要销毁的子弹", "small_pistol_ammo", BkBag);
                GameBridge.SetReloadUses(FtOwn("弹壳", Abilities.UsedCasing45, null), 3);
                FtInto("弹壳", BkBag);
                FtOwn("手枪", "handmade_pistol", null);
                FtGround("手枪");
                GameItem zap = FtOwn("电击枪", "stun_gun", null), cell = FtOwn("电击枪里的电池", "energy_credit", null);
                if (zap != null && cell != null) FtInto("电击枪里的电池", Bk2CellSlot());
                FtGround("电击枪");
                RunSession.DevReloadCarried();
            });
            BkDo("wear", "手枪、电击枪上手", () => { FtGear("手枪", 0); FtGear("电击枪", 1); });
            BkDo("shelf", "从库存拿一把枪到背包，不上手", () =>
            {
                string why;
                _ft["库存的枪"] = GameBridge.DevStoreGive("handmade_pistol", out why);
                FtNeed(Ft("库存的枪") != null, "库存的枪：" + why);
                RunSession.OpenShelf();
                FtNeed(StoreShelf.IsOpen, "库存窗口没开");
                FtInto("库存的枪", BkBag);
                RunSession.DevCloseShelf();
            });
            BkDo("go", "出发去拾荒客营地", () => FtGo(new FtTrip { Id = "book2", Stealth = true }));
        }

        private static GameSlotInventory Bk2CellSlot()
        {
            GameSlotInventory s = null;
            if (Ft("电击枪") == null || !ShockSlots.DevCellSlots.TryGetValue(Ft("电击枪"), out s)) _ftBad.Add("电击枪没有电池槽");
            return s;
        }



        private static void Bk2Route()
        {
            BkDo("r-reload", "打剩两发，路线图上换弹", () =>
            {
                HeldItem g = Bk2Hand();
                if (g == null) return;
                g.Loaded = 2;
                RunSession.DevServiceHand(0);
                FtNeed(g.Loaded > 2 && g.Rounds == AmmoKind.Standard, "没装上：" + g.Loaded + " 发 " + g.Rounds);
            });
            BkDo("r-kind", "打剩三发，换成低致命弹", () => Bk2Kind(3, AmmoKind.NonLethal));
            BkDo("r-kind-back", "打剩四发，换回普通弹", () => Bk2Kind(4, AmmoKind.Standard));
        }

        private static HeldItem Bk2Hand()
        {
            HeldItem g = RunSession.DevState != null ? RunSession.DevState.Hand(0) : null;
            FtNeed(g != null && g.Weapon != null && g.Weapon.IsGun, "左手没有枪");
            return g;
        }

        private static void Bk2Kind(int left, AmmoKind kind)
        {
            HeldItem g = Bk2Hand();
            if (g == null) return;
            g.Loaded = left;
            RunSession.DevToggleAmmoPanel(0);
            FtNeed(RunSession.DevPickKind(kind), "换子弹面板没开");
            FtNeed(g.Rounds == kind && g.Loaded > 0, "没换成：" + g.Loaded + " 发 " + g.Rounds);
        }



        private static void Bk2Room()
        {
            BkDo("a-enter", "进一间房", () => FtEnter(_ftA));
            BkDo("a-barter", "给了吃的，换来一件落在地上", () => FtNeed(RunSession.DevBartered(1) != null && !BattleView.BarterHeld, "没落到地上"));
            BkDo("a-pour", "水配给包倒进空瓶", () =>
            {
                string why;
                GameItem pack = _ft["配给包"] = RunSession.DevFound("water_ration_small", out why);
                GameItem bottle = _ft["瓶子"] = GameBridge.DevSpawnFound("bottled_water", 0);
                if (pack == null || bottle == null) { _ftBad.Add("放不出来：" + why); return; }
                FtNeed(pack.MayTarget(bottle) && pack.CanTarget(bottle), "原版不让倒");
                pack.Target(bottle);
                RunSession.DevLooseNow();
                FtNeed(Provisions.Ml(bottle) > 0 && GameBridge.IsRegistered(RunSession.DevCarriedNow, bottle), "瓶子没登记上");
            });
            BkDo("a-drink", "把瓶子喝空", () =>
            {
                string why = "";
                Unit me = RunSession.Current.Player;
                Needs was = me.Needs;
                me.Needs = Needs.Start(RunSession.Current.Cfg);
                for (int i = 0; i < 6 && Provisions.Ml(Ft("瓶子")) > 0; i++)
                {
                    Ready(RunSession.Current);
                    if (!RunSession.DevUseThis(Ft("瓶子"), out why)) break;
                    BattleView.DevSettle();
                }
                me.Needs = was;
                FtNeed(Provisions.Ml(Ft("瓶子")) <= 0, "没喝空，还剩 " + Provisions.Ml(Ft("瓶子")) + "：" + why);
            });
            BkDo("a-stack", "登记以后绷带多了两份，再双击用一卷", () =>
            {
                Battle b = RunSession.Current;
                GameItem it = Ft("前面的绷带");
                int was = it.unitCount;
                it.SetUnitCount(was + 2);
                Ready(b);
                b.Player.States.Put(new BleedState(true, 0));
                string why;
                FtNeed(RunSession.DevUseThis(it, out why), "双击没用成：" + why);
                BattleView.DevSettle();
                b.Player.States.Drop<BleedState>();
                FtNeed(it.unitCount == was + 1, "该剩 " + (was + 1) + " 份，剩 " + it.unitCount);
            });
            BkDo("a-give2", "点登记在后面的那叠绷带给人", () =>
            {
                int was = Ft("后面的绷带").unitCount;
                GameBridge.GivingItem = Ft("后面的绷带");
                GameBridge.ConsumeGiven(RunSession.DevCarriedNow, ItemKind.BasicBandage);
                GameBridge.GivingItem = null;
                FtNeed(Ft("后面的绷带").unitCount == was - 1, "扣的不是点的那叠");
            });
            BkDo("a-casing", "弹壳少了一把，重数", () => { GameBridge.SetReloadUses(Ft("弹壳"), 2); RunSession.SyncCasings(); });
            BkDo("a-hand-new", "手枪收进背包，换上没登记过的那把", () =>
            {
                Ready(RunSession.Current);
                FtInto("手枪", BkBag);
                Ready(RunSession.Current);
                FtGear("库存的枪", 0);
            });
            BkDo("a-hand-back", "再换回手枪", () => { Ready(RunSession.Current); FtInto("库存的枪", BkBag); Ready(RunSession.Current); FtGear("手枪", 0); });
            BkDo("a-zap", "电一下", () => FtStrike(RunSession.Current, "电", u => BattleAction.Zap(1, u.Id), () => RunSession.Current.Player.Hands[1].Loaded));
            BkDo("a-zap-off", "电击枪收进背包", () => { Ready(RunSession.Current); FtInto("电击枪", BkBag); });
            BkDo("a-zap-on", "电击枪再拿到手上", () => { Ready(RunSession.Current); FtGear("电击枪", 1); });
            BkDo("a-cell-out", "拔下电击枪里的电池", () => { Ready(RunSession.Current); FtInto("电击枪里的电池", BkBag); });
            BkDo("a-cell-in", "插上另一块电池", () => { Ready(RunSession.Current); FtInto("备用电池", Bk2CellSlot()); });
            BkDo("a-trash-cell", "销毁一块电池", () => { BkTrash("要销毁的电池"); Bk2Destroy("要销毁的电池"); });
            BkDo("a-trash-box", "箱子装着啤酒、子弹，整个销毁", () =>
            {
                FtOwn("要销毁的箱子", "sec_box", null);
                FtInto("要销毁的啤酒", Ft("要销毁的箱子"));
                FtInto("要销毁的子弹", Ft("要销毁的箱子"));
                BkTrash("要销毁的箱子");
                Bk2Destroy("要销毁的箱子");
                FtNeed(FtDead(Ft("要销毁的啤酒")) && FtDead(Ft("要销毁的子弹")), "里面的还在");
            });
            BkDo("a-leave", "放倒全屋，离开，开缴获窗口（里面有两份一样的子弹）", () =>
            {
                foreach (string k in new[] { "缴获的子弹一", "缴获的子弹二" })
                {
                    GameItem it = FtOwn(k, "small_pistol_ammo", null);
                    BkStack(it, 2);
                    RunSession.DevFateBarter(it);
                }
                FtDone();
                DevCmds.DownAll(false);
                FtLeaveRoom();
                FtNeed(CaptureWindow.IsOpen, "缴获窗口没开");
            });
            FtWait("bk-cap-wait", TillCapture);
            BkDo("c-close", "关窗口：第二份子弹并进先落地的那一叠", () =>
            {
                _bkStacking = true;
                try { RunSession.DevCloseCapture(); } finally { _bkStacking = false; }
                FtNeed(new[] { Ft("缴获的子弹一"), Ft("缴获的子弹二") }.Count(x => x.parentInventory == null) == 1, "没并成一叠");
            });
        }

        private static void Bk2Destroy(string key)
        {
            TrashWindow.DestroyHeld();
            FtNeed(FtDead(Ft(key)), key + " 没销毁");
        }



        private static void Bk2Exit()
        {
            BkDo("x-exit", "走到挂货的撤离点撤出来", () =>
            {
                Route r = RunSession.DevRoute;
                Func<int> near = () => Enumerable.Range(0, r.Exits.Count).Where(j => !r.Exits[j].FromEntry && !string.IsNullOrEmpty(r.Exits[j].Goods) && RouteNet.ExitMove(r, j, RunSession.Config).Path != null).DefaultIfEmpty(-1).First();
                int at = near();
                if (at < 0) { foreach (RouteNode n in r.Nodes) n.Done = true; at = near(); }
                FtNeed(at >= 0, "没有走得到的挂货撤离点");
                if (at >= 0) FtNeed(RunSession.DevExit(at), "没撤出来");
            }, TillSummary);
            FtCheck("bk-sum", "结算：哪些还在", 0f, () =>
            {
                FtNeed(!RunSession.Active && SummaryView.IsOpen, "没走到结算窗口");
                foreach (KeyValuePair<string, GameItem> kv in _ft) BkLine("末|" + kv.Key + "|" + (kv.Value == null ? "没摆上" : BkName(kv.Value)));
                BkSnap("sum|当下");
            });
            BkHome("book2");
        }
    }
}
#endif
