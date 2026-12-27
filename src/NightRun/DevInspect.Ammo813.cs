#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static int _a8Store10, _a8Store12, _a8Last10, _a8Last12;

        private static string A8Line(string s) { ProbeLog.Line("[ammo813] " + s); return s; }


        private static int A8Items(int cal)
        {
            int n = 0, k;
            foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems())
                if (it != null && GameBridge.AmmoKeyOf(it, out k) && AmmoKeys.Caliber(k) == cal) n += GameBridge.AmmoRounds(it);
            return n;
        }


        private static int A8Store(int cal)
        {
            int n = 0;
            for (int k = 0; k < AmmoKeys.Count; k++) n += RfStoreRounds(AmmoKeys.Key(cal, (AmmoKind)k));
            return n;
        }




        private static string A8Op(string name, HeldItem held, Func<Dictionary<int, int>> ammo, Action reload)
        {
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return A8Line("不对：" + name + "：手上不是枪");
            int cal = held.Weapon.Caliber, loaded = held.Loaded;
            AmmoKind kind = held.Rounds;
            int items = A8Items(cal), spare = GnAmmoOf(ammo(), cal);
            reload();
            int items2 = A8Items(cal), spare2 = GnAmmoOf(ammo(), cal);
            int lost = items + loaded - items2 - held.Loaded;
            bool changed = held.Rounds != kind || held.Loaded != loaded;
            bool ok = changed && lost == 0 && items - spare == items2 - spare2;
            return A8Line((ok ? "对" : "不对") + "：" + name + "：弹匣 " + loaded + " " + AmmoKeys.Name(kind) + " → " + held.Loaded + " " + AmmoKeys.Name(held.Rounds)
                + "；身上物品 " + items + " → " + items2 + "（备弹数 " + spare + " → " + spare2 + "）；总数少了 " + lost + " 发");
        }

        private static void A8Set(HeldItem held, int loaded)
        {
            if (held != null) held.Loaded = loaded;
        }

        private static HeldItem A8Route() { Rules.Loadout s = RunSession.DevState; return s != null ? s.Hand(1) : null; }

        private static string A8RoutePick(string name, int loaded, AmmoKind kind)
        {
            HeldItem h = A8Route();
            A8Set(h, loaded < 0 && h != null ? h.Weapon.Magazine : loaded);
            return A8Op("路线图 " + name, h, () => RunSession.DevState.Ammo, () =>
            {
                RunSession.DevToggleAmmoPanel(1);
                RunSession.DevPickKind(kind);
            });
        }

        private static string A8BattlePick(string name, int loaded, AmmoKind kind)
        {
            Battle b = Cur();
            if (b == null) return "不对：房间没进成";
            HeldItem h = b.Player.Hands[1];
            A8Set(h, loaded < 0 && h != null ? h.Weapon.Magazine : loaded);
            b.Player.AP = b.Cfg.ActionPoints;
            return A8Op("战斗 " + name, h, () => b.Player.Ammo, () =>
            {
                BattleView.DevReset();
                BattleView.DevToggleAmmoMenu(1);
                BattleView.DevPickAmmo(kind);
                BattleView.DevSettle();
            });
        }

        private static void AddAmmo813Steps()
        {
            _room = "ammo813";
            KeepAfterLeave = true;
            MCheck("a8-setup", "摆装备：10mm 三种弹、12 号两种弹放进背包，右手铁铸10", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                _a8Store10 = A8Store(10);
                _a8Store12 = A8Store(12);
                GameItem pistol = GnSpawn("heavy_handmade_pistol", "pistol"), pack = PPack();
                if (pistol == null || pack == null) return "不对：手枪或背包没有";
                GraphUtils.TryAcceptAll(pack, pistol, -1);
                string[] ids = { "heavy_pistol_ammo", "heavy_pistol_ammo", "heavy_pistol_ammo", "heavy_pistol_ammo", "heavy_pistol_ammo_p", "heavy_pistol_ammo_p",
                    "heavy_pistol_ammo_p", "heavy_pistol_ammo_nl", "heavy_pistol_ammo_nl", SellerStock.Ammo12, SellerStock.Ammo12, "shotgun_ammo_p", "shotgun_ammo_p" };
                for (int i = 0; i < ids.Length; i++)
                {
                    GameItem a = GnSpawn(ids[i], "a8_" + i);
                    if (a == null) return "不对：" + ids[i] + " 生成不了";
                    GraphUtils.TryAcceptAll(pack, a, -1);
                }
                GnReread("ammo813", "pistol");
                string why;
                if (!RunSession.DevHoldGunId("heavy_handmade_pistol", "铁铸10", out why)) return "不对：右手拿不上手枪：" + why;
                return A8Line("对：身上 10mm " + A8Items(10) + " 发、12 号 " + A8Items(12) + " 发");
            });
            MCheck("a8-depart", "出发（手上的枪装一匣）", () =>
            {
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                int before = A8Items(10);
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Refill();
                HeldItem h = A8Route();
                if (h == null) return "不对：右手没有枪";
                int lost = before - A8Items(10) - h.Loaded;
                return A8Line((lost == 0 ? "对" : "不对") + "：出发装弹：弹匣 " + h.Loaded + "，总数少了 " + lost + " 发");
            });
            MCheck("a8-r1", "路线图：满匣普通弹换穿甲弹", () => A8RoutePick("满匣换穿甲", -1, AmmoKind.Piercing));
            MCheck("a8-r2", "路线图：满匣换回普通弹", () => A8RoutePick("满匣换回普通", -1, AmmoKind.Standard));
            MCheck("a8-r3", "路线图：半匣换穿甲弹", () => A8RoutePick("半匣换穿甲", 3, AmmoKind.Piercing));
            MCheck("a8-r4", "路线图：半匣换非致命弹", () => A8RoutePick("半匣换非致命", 3, AmmoKind.NonLethal));
            MCheck("a8-r5", "路线图：半匣同一种换弹", () =>
            {
                HeldItem h = A8Route();
                A8Set(h, 2);
                return A8Op("路线图 半匣补满（换弹按钮）", h, () => RunSession.DevState.Ammo, () => RunSession.DevHandReloadBtn(1));
            });
            ExpEnter("range-half", "战斗里换弹数子弹");
            MCheck("a8-b0", "战斗：右手铁铸10", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：房间没进成";
                HeldItem h = GnHoldInBattle(b, "pistol");
                return h == null ? "不对：右手拿不上手枪" : A8Line("对：弹匣 " + h.Loaded + "/" + h.Weapon.Magazine + " " + AmmoKeys.Name(h.Rounds));
            });
            MCheck("a8-b1", "战斗：满匣换穿甲弹", () => A8BattlePick("满匣换穿甲", -1, AmmoKind.Piercing));
            MCheck("a8-b2", "战斗：满匣换回普通弹", () => A8BattlePick("满匣换回普通", -1, AmmoKind.Standard));
            MCheck("a8-b3", "战斗：半匣换穿甲弹", () => A8BattlePick("半匣换穿甲", 3, AmmoKind.Piercing));
            MCheck("a8-b4", "战斗：半匣同一种换弹", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：房间没进成";
                HeldItem h = b.Player.Hands[1];
                A8Set(h, 2);
                b.Player.AP = b.Cfg.ActionPoints;
                return A8Op("战斗 半匣补满（换弹按钮）", h, () => b.Player.Ammo, () => { BattleView.DevReset(); BattleView.DevHandReload(1); BattleView.DevSettle(); });
            });
            MCheck("a8-b5", "战斗：双管猎枪，两发换穿甲弹、一发换回", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：房间没进成";
                string why;
                if (!RunSession.DevHoldGunId("double_barrel_shotgun", "双管猎枪", out why)) return "不对：" + why;
                HeldItem h = b.Player.Hands[1];
                if (h == null || h.Weapon == null || h.Weapon.Caliber != 12) return "不对：右手不是 12 号的枪";
                h.Rounds = AmmoKind.Standard;
                h.Weapon.Care = 1000;
                return A8BattlePick("双管两发换穿甲", -1, AmmoKind.Piercing) + "　" + A8BattlePick("双管一发换回普通", 1, AmmoKind.Standard);
            });
            MCheck("a8-box", "战斗：没背背包、一个口袋装着物资箱、一个占着，换下来的子弹进箱子（看板 1074）", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：房间没进成";
                HeldItem h = b.Player.Hands[1];
                if (h == null || h.Weapon == null || h.Weapon.Caliber != 12) return "不对：右手不是 12 号的枪";
                EmporiumEntry e = EmporiumEntry.Instance;
                GameSlotInventory left = e.afterhourPocketSlotInvLeft, right = e.afterhourPocketSlotInvRight;
                GameItem pack = PPack(), had = left.childItem, had2 = right.childItem;
                foreach (GameItem it in new[] { had, had2 }) A7IntoPack(it);
                if (pack == null || !GameBridge.DevToGround(pack, pack) || e.afterhourPocketSlotInvBackpack.childItem != null) return "不对：背包没卸下来";
                GameItem box = ModHelper.SpawnItem("sec_box"), full = ModHelper.SpawnItem("energy_credit");
                if (box != null) left.TryAcceptAll(box);
                if (full != null) right.TryAcceptAll(full);
                if (box == null || full == null || left.childItem != box || right.childItem != full) return "不对：物资箱、占位的东西没放进两个口袋";
                h.Rounds = AmmoKind.NonLethal;
                string line = A8BattlePick("物资箱换穿甲", 2, AmmoKind.Piercing);
                var made = new List<GameItem>();
                int k, inBox = 0, all = 0;
                foreach (GameItem it in ItemPlaces.List(PlaceRules.DevList))
                    if (it != null && GameBridge.AmmoKeyOf(it, out k) && k == AmmoKeys.Key(12, AmmoKind.NonLethal))
                    {
                        made.Add(it);
                        all += GameBridge.AmmoRounds(it);
                        if (it.parentInventory != null && it.parentInventory.GetParentItem() == box) inBox += GameBridge.AmmoRounds(it);
                    }
                string where = "";
                foreach (GameItem it in made) where += GameBridge.DevWhere(it) + " ";
                foreach (GameItem it in made) it.Destroy();
                box.Destroy();
                full.Destroy();
                e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                if (had != null) left.TryAcceptAll(had);
                if (had2 != null) right.TryAcceptAll(had2);
                if (e.afterhourPocketSlotInvBackpack.childItem != pack) return "不对：背包没装回去";
                return A8Line((inBox == 2 && all == 2 ? "对" : "不对") + "：物资箱里换下来的 " + inBox + " 发（预期 2），身上地上一共 " + all + " 发，在" + where) + "　" + line;
            });
            MCheck("a8-full", "战斗：背包、口袋塞满，换下来的子弹落到地面", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：房间没进成";
                HeldItem h = b.Player.Hands[1];
                if (h == null || h.Weapon == null || h.Weapon.Caliber != 12) return "不对：右手不是 12 号的枪";
                var filler = new List<GameItem>();
                for (int i = 0; i < 200; i++)
                {
                    GameItem it = ModHelper.SpawnItem("energy_credit");
                    if (it == null) return "不对：填背包的东西生成不了";
                    if (!GameBridge.DevIntoPack(it) && !GameBridge.DevIntoPocket(it)) { it.Destroy(); break; }
                    filler.Add(it);
                }
                h.Rounds = AmmoKind.NonLethal;
                string line = A8BattlePick("塞满后换穿甲", 2, AmmoKind.Piercing);
                var down = new List<GameItem>();
                int k, onGround = 0;
                foreach (GameItem it in EmporiumEntry.Instance.afterhourInventory.childItems)
                    if (it != null && GameBridge.AmmoKeyOf(it, out k) && k == AmmoKeys.Key(12, AmmoKind.NonLethal)) { down.Add(it); onGround += GameBridge.AmmoRounds(it); }
                bool said = BattleView.DevLogHas(Loc.T("nightrun.log.rounds_grounded"));
                foreach (GameItem it in filler) it.Destroy();
                foreach (GameItem it in down) A7IntoPack(it);
                return A8Line((onGround == 2 && said ? "对" : "不对") + "：塞了 " + filler.Count + " 件；地面上换下来的 " + onGround + " 发（预期 2）；记录" + (said ? "写了" : "没写") + "落地那句") + "　" + line;
            });
            _steps.Add(new Step
            {
                Slug = "a8-back", Name = "回店（原版回店流程）", Shot = false, Pause = 5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    _a8Last10 = A8Items(10);
                    _a8Last12 = A8Items(12);
                    var seen = new List<HeldItem>();
                    Carried c = RunSession.DevCarriedNow;
                    if (c != null)
                        foreach (HandOption o in c.Options)
                        {
                            HeldItem h = o.Held;
                            if (o.Item == null || h == null || h.Weapon == null || !h.Weapon.IsGun || seen.Contains(h)) continue;
                            seen.Add(h);
                            if (h.Weapon.Caliber == 10) _a8Last10 += h.Loaded;
                            if (h.Weapon.Caliber == 12) _a8Last12 += h.Loaded;

                            bool was = DevSpots.OnBody(o.Item);
                            if (!was) A7IntoPack(o.Item);
                            A8Line("回店前 " + o.Name + " 弹匣 " + h.Loaded + "，" + (was ? "在身上" : "不在身上，放回背包后在身上 " + DevSpots.OnBody(o.Item)));
                        }
                    RunSession.DevHomeDirect();
                    return true;
                }
            });
            MCheck("a8-shop", "回到店里：多出来的数 = 回店前身上加弹匣里的", () =>
            {
                int got10 = A8Store(10) - _a8Store10, got12 = A8Store(12) - _a8Store12;
                ProbeLog.Flush();
                return A8Line((!RunSession.Active && got10 == _a8Last10 && got12 == _a8Last12 ? "对" : "不对") + "：店里 10mm 多了 " + got10 + " 发（回店前 " + _a8Last10
                    + "）、12 号多了 " + got12 + " 发（回店前 " + _a8Last12 + "）");
            });
        }
    }
}
#endif
