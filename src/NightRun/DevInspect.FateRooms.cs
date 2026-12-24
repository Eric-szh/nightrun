#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static int _ftFrom = -1, _ftNext = -1, _ftExit = -1;
        private static bool _ftStolenIntro;
        private static GameItem _ftPilfered;



        private static void FtKitC()
        {
            EmporiumEntry e = FtE;
            string why;
            GameItem bag = FtOwn("背包-自己的大背包", "backpack_large", e.afterhourPocketSlotInvBackpack);
            e.selectedBackpack = bag;
            GameItem band = FtOwn("背包里-自己的两卷绷带", "bandage_item", null);
            if (band != null) band.SetUnitCount(2);
            FtInto("背包里-自己的两卷绷带", bag);
            SetRounds(FtOwn("背包里-开了封的子弹", "small_pistol_ammo", bag), 5);
            FtOwn("背包里-自己的螺丝刀", "screwdriver", bag);
            FtKeepsake("背包里-倒下不丢的左轮", "revolver", bag);
            GameItem g = FtOwn("手-左-自己的手枪", "handmade_pistol", null);
            if (g != null && !GameBridge.DevFitMod(g, "silencer", out why)) _ftBad.Add("消音器：" + why);
            FtGround("手-左-自己的手枪");
            FtOwn("手-右-自己的匕首", "combat_knife", null);
            FtGround("手-右-自己的匕首");

            string id = new[] { "kitchen_knife", "combat_machete", "wire_cutter" }.FirstOrDefault(x => !FtAll().Any(i => i.identifier == x));
            FtNeed(id != null, "店里三种都有，补齐装备那件要换一种");
            if (id == null) return;
            _ft["背包里-补齐装备拿来的"] = GameBridge.DevStoreGive(id, out why);
            FtNeed(Ft("背包里-补齐装备拿来的") != null, "店里放不下 " + id + "：" + why);
        }


        private static void FtGearC()
        {
            FtGear("手-左-自己的手枪", 0);
            FtGear("手-右-自己的匕首", 1);
            GameItem cut = Ft("背包里-补齐装备拿来的");
            if (cut == null) return;
            string said = RunSession.DevPullPreset(cut.identifier + "=1");
            FtNeed(DevSpots.OnBody(cut), "补齐装备没拿上 " + cut.identifier + "：" + said);
        }



        private static void AddFaterMiddle(FtTrip t)
        {
            string p = t.Id;
            switch (t.Plot)
            {
                case "next": AddFaterNext(p); break;
                case "hall": AddFaterHall(t); break;
                case "theft":
                    FtCheck(p + "-a", "进第一间，摆搜到的工具箱，搜有主人的箱子", TillRoom, FtTheftRoom);
                    FtWait(p + "-boxwait", TillBox);
                    FtCheck(p + "-box", "箱子里的全拿走，再放回一件", TillRoom, FtTheftTake);
                    if (!t.InRoom) FtCheck(p + "-a2", "离开第一间", TillRoute, () => { FtDone(); FtLeaveRoom(); RunSession.DevCloseCapture(); });
                    break;
                case "strand":
                    FtCheck(p + "-a", "进第一间，搜到一件，离开", TillRoute, () =>
                    {
                        FtEnter(_ftA);
                        if (RunSession.Current == null) return;
                        FtFound("背包里-搜到的坚果", "nuts_metal", Ft("背包-自己的大背包"));

                        RunSession.DevMarkMachine(FtFound("地上-奇物机器", "fridge", null), "fridge");
                        FtOwn("口袋1-自己的螺丝刀", "screwdriver", FtE.afterhourPocketSlotInvLeft);
                        FtDone();
                        FtLeaveRoom();
                        RunSession.DevCloseCapture();
                    });
                    break;
                default: AddEndMiddle(t); break;
            }
        }

        private static void FtWait(string slug, Till till)
        {
            WaitStep(slug, "等揭晓完", till);
        }


        private static void FtNameCapture(string head)
        {
            FtNeed(CaptureWindow.IsOpen, "缴获窗口没开");
            foreach (GameItem x in CaptureWindow.DevItems()) if (x != null && x.identifier.StartsWith("used_casing")) GameBridge.SetReloadUses(x, 2);
            var n = new Dictionary<string, int>();
            foreach (GameItem x in CaptureWindow.DevItems())
            {
                if (x == null || _ft.ContainsValue(x)) continue;
                int i;
                n.TryGetValue(x.identifier, out i);
                n[x.identifier] = i + 1;
                _ft[head + "-" + x.identifier + i] = x;
            }
        }

        private static List<Unit> FtFoes(int want)
        {
            List<Unit> l = RunSession.Current == null ? new List<Unit>() : RunSession.Current.Units.Where(u => !u.IsAlly && !u.Down).OrderBy(u => u.Id).ToList();
            FtNeed(l.Count >= want, "这间房的人不到 " + want + " 个");
            return l.Count >= want ? l : null;
        }


        private static void FtDisarm(Unit foe, int hand, string key)
        {
            Unit you = RunSession.Current.Player;
            HeldItem held = you.Hands[hand];
            if (held == null) { _ftBad.Add("第 " + hand + " 只手是空的"); return; }
            if (held.Weapon != null && held.Weapon.IsGun) { held.Loaded = 1; held.Weapon.Care = 640; }
            you.Hands[hand] = null;
            foe.Grabbed = held;
            RunSession.TakeDisarmed(foe.Id, hand);
            FtNeed(RunSession.DevDisarmedItem(foe.Id) == Ft(key), key + " 没记在他身上");
        }

        private static void FtSteal(Unit foe, ItemKind kind)
        {
            Unit you = RunSession.Current.Player;
            FtNeed(you.Items[(int)kind] > 0, "规则里没有能偷的 " + kind);
            you.Items[(int)kind]--;
            foe.Stolen = (int)kind;
            RunSession.TakeStolen(foe.Id, kind);
            GameItem got = RunSession.DevDisarmedItem(foe.Id);
            FtNeed(got != null, "没偷走 " + kind);
            _ftPilfered = got;
        }



        private static void AddFaterNext(string p)
        {
            FtCheck(p + "-a", "进第一间：一个人夺走手枪，拿枪的另一个人带着搜到的匕首，都放倒，离开", TillRoute, () =>
            {
                FtEnter(_ftA);
                List<Unit> foes = FtFoes(2);
                if (foes == null) return;
                Battle b = RunSession.Current;
                FtDisarm(foes[1], 0, "手-左-自己的手枪");
                FtFound("被夺-搜到的匕首", "combat_knife", null);
                if (Ft("被夺-搜到的匕首") != null) RunSession.DevFateTakeAway(Ft("被夺-搜到的匕首"), foes[0].Id);
                foes[0].Grabbed = new HeldItem { IsLight = true };

                foes[0].Gun = HeldItem.Of(GunMods.Spec("handmade_pistol", new[] { "silencer" }, b.Cfg));
                foes[0].Gun2 = null;
                foes[0].GunMods = new[] { "silencer" };
                foes[0].Gun.Loaded = 2;
                foes[0].Gun.Weapon.Care = 650;
                foes[0].SpareMags = 1;
                FtDone();
                DevCmds.DownAll(false);
                foes[0].LeavesGun = true;
                FtLeaveRoom();
            });
            FtWait(p + "-capwait", TillCapture);
            FtCheck(p + "-cap", "缴获里拿一件又放回，再把缴获的枪拿走，其余留着", TillRoute, () =>
            {
                FtNameCapture("缴获1");
                FtNeed(CaptureWindow.DevItems().Contains(Ft("手-左-自己的手枪")) && CaptureWindow.DevItems().Contains(Ft("被夺-搜到的匕首")), "夺走的两件没进缴获窗口");
                int loot = RunSession.DevLootCount;
                string where;
                GameItem one = CaptureWindow.DevDragFirstOut(out where);
                FtNeed(one != null && one.parentInventory != (GameInventory)CaptureWindow.DevGrid, "缴获里没拿出来");
                if (one != null)
                {
                    GraphUtils.TryAcceptAll(CaptureWindow.DevGrid, one, -1);
                    FtNeed(one.parentInventory == (GameInventory)CaptureWindow.DevGrid, one.identifier + " 放不回缴获窗口");
                    FtNeed(RunSession.DevLootCount == loot, "放回缴获以后货的件数没退回去");
                }
                FtNeed(Ft("缴获1-handmade_pistol0") != null, "没有缴获的枪");
                if (Ft("缴获1-handmade_pistol0") != null) FtInto("缴获1-handmade_pistol0", Ft("背包-自己的大背包"));
            });
            FtCheck(p + "-b", "缴获窗口开着，直接点第二间：没拿的落在第二间地上", TillRoom, () =>
            {
                FtNeed(CaptureWindow.IsOpen, "缴获窗口没开着");
                FtRawEnter(_ftB);
            });
            FtCheck(p + "-bsnap", "拍：刚进第二间", 0f, () => FtSnap("2进第二间"));
            FtCheck(p + "-b2", "第二间：一个人夺走匕首跑了，一个人偷了绷带还站着，离开", TillRoute, () =>
            {
                List<Unit> foes = FtFoes(2);
                if (foes == null) return;
                FtDisarm(foes[0], 1, "手-右-自己的匕首");
                foes[0].Down = true;
                foes[0].Escaped = true;
                FtSteal(foes[1], ItemKind.BasicBandage);
                FtLeaveRoom();
                FtNeed(!foes[1].Down, "偷东西的人倒了");
                RunSession.DevCloseCapture();
            });
            FtCheck(p + "-b2snap", "拍：离开第二间，偷东西的人还站着", 0f, () => FtSnap("2离开第二间"));
            FtCheck(p + "-b3", "再进第二间，把他放倒，离开，缴获窗口开着", TillRoute, () =>
            {
                FtRawEnter(_ftB);
                if (RunSession.Current == null) return;
                FtNeed(RunSession.Current.Units.Any(u => !u.IsAlly && !u.Down && u.Stolen >= 0), "再进来他身上没有偷的东西");
                FtDone();
                FtLeaveRoom();
            });
            FtWait(p + "-capwait2", TillCapture);
            FtCheck(p + "-cap2", "绷带回到缴获窗口，留着不拿", TillRoute, () =>
            {
                FtNameCapture("缴获2");
                FtNeed(_ftPilfered != null && CaptureWindow.DevItems().Contains(_ftPilfered), "偷走的绷带没进缴获窗口");
            });
        }


        private static void FtRawEnter(RouteNode n)
        {
            RunSession.DevGroundLossPct = 0;
            RunSession.DevBigLossPct = 0;
            Refill();
            if (!RunSession.DevEnterAny(n.Id)) { _ftBad.Add("进不了 #" + n.Id); return; }
            BattleView.DevSettle();
            _roomOk = true;
            FtNeed(Ready(RunSession.Current), _why);
            RunSession.DevFateSeen(false);
        }



        private static void AddFaterHall(FtTrip t)
        {
            string p = t.Id;
            FtCheck(p + "-halt", t.Way == FtWay.Gate ? "从撤离点前那间走出去，路上被截住" : "走向撤离点前那间，路上被截住", TillHalted, () =>
            {
                Route r = RunSession.DevRoute;
                _ftFrom = _ftNext = _ftExit = -1;
                foreach (RouteExit x in r.Exits)
                {
                    foreach (RouteEdge e in r.Edges)
                    {
                        if (e.Kind != EdgeKind.Normal || x.Room < 0) continue;
                        int to = e.A == x.Room ? e.B : e.B == x.Room ? e.A : -1;
                        if (to < 0) continue;
                        _ftFrom = x.Room; _ftNext = to; _ftExit = r.Exits.IndexOf(x);
                        break;
                    }
                    if (_ftNext >= 0) break;
                }
                FtNeed(_ftNext >= 0, "撤离点旁边找不到两间挨着的房");
                if (_ftNext < 0) return;
                if (t.Way != FtWay.Gate) { int x = _ftFrom; _ftFrom = _ftNext; _ftNext = x; }
                RunSession.DevSetHere(_ftNext);
                RunSession.DevSetHere(_ftFrom);
                FtNeed(AmWalk(_ftNext, AmbushKind.Fight), _why);
            });
            FtCheck(p + "-hall", "黑屏进过道", TillCorridor, () => FtNeed(RunSession.DevAmbushGo(), "没有停在线上的截住"));
            FtCheck(p + "-room", "过道里：一个人夺走手枪，捡到两件", TillRoom, () =>
            {
                FtNeed(RunSession.DevInCorridor && RunSession.Current != null, "不在过道里");
                if (RunSession.Current == null) return;
                AmResetSwitches();
                Ready(RunSession.Current);
                List<Unit> foes = FtFoes(1);
                if (foes == null) return;
                FtDisarm(foes[0], 0, "手-左-自己的手枪");
                FtFound("背包里-搜到的坚果", "nuts_metal", Ft("背包-自己的大背包"));
                FtFound("地上-搜到的啤酒", "red_beer", null);
                FtOwn("地上-自己的药膏", "salve", null);
                FtGround("地上-自己的药膏");
            });
            if (t.InRoom) return;
            bool gate = t.Way == FtWay.Gate;
            FtCheck(p + "-out", gate ? "当成撤离点的闸门过道：放倒全部，从那头走出去" : "放倒全部，从那头走出过道", TillCaptureOpen, () =>
            {
                if (RunSession.Current == null) { _ftBad.Add("不在过道里"); return; }
                DevCmds.DownAll(false);
                if (gate) FtNeed(RunSession.DevFateGate(_ftExit), "改不成闸门过道");
                FtNeed(AmLeave(true), _why);
            });
            FtWait(p + "-capwait", TillCapture);
            FtCheck(p + "-cap", "缴获窗口里有夺回的手枪，留着不拿", TillRoute, () =>
            {
                FtNameCapture("缴获");
                FtNeed(CaptureWindow.DevItems().Contains(Ft("手-左-自己的手枪")), "夺走的手枪没进缴获窗口");
            });
        }




        private static void FtTheftRoom()
        {
            FtEnter(_ftA);
            if (RunSession.Current == null) return;
            RunSession.Current.Private = true;
            if (PlayerStore.Instance != null) PlayerStore.Instance.isStolenItemIntroduced = true;
            if (_ftTrip.Perk != Perks.Cut)
            {
                FtFound("口袋2-搜到的工具箱", "toolbox", FtE.afterhourPocketSlotInvRight);
                FtInto("背包里-自己的螺丝刀", Ft("口袋2-搜到的工具箱"));
            }
            FtOpenBox(new[] { "satchel", "fridge", "nuts_metal", "red_beer" });
        }

        private static void FtTheftTake()
        {
            if (!LootWindow.IsOpen) { _ftBad.Add("箱子窗口没开着"); return; }
            string where;
            for (int n = 0; n < 8; n++)
            {
                GameItem got = LootWindow.DevDragFirstOut(out where);
                if (got == null) break;
                _ft["偷的-" + got.identifier] = got;
            }
            foreach (string id in new[] { "satchel", "fridge", "nuts_metal", "red_beer" }) FtNeed(_ft.ContainsKey("偷的-" + id), "没拿到 " + id);

            GameItem back = Ft(_ftTrip.Perk == Perks.Cut ? "偷的-satchel" : "偷的-nuts_metal");
            if (back != null) GraphUtils.TryAcceptAll(LootWindow.DevGrid, back, -1);
            FtNeed(back != null && back.parentInventory == (GameInventory)LootWindow.DevGrid, "放不回箱子");
            FtNeed(PlayerStore.Instance.dumpingGroundSatchelFound == (_ftTrip.Perk != Perks.Cut), "挎包的\"捡过了\"标记不对");
            if (_ftTrip.Id == "r-theft-ext")
            {
                GameItem sat = Ft("偷的-satchel");
                if (sat != null && _ftExtra != null && _ftExtra.childItem != sat) _ftExtra.TryAcceptAll(sat);
                FtNeed(sat != null && _ftExtra != null && _ftExtra.childItem == sat, "搜到的挎包没放进额外口袋");
            }
            LootWindow.Close();
        }



        private static void FtStrand(string p)
        {
            FtCheck(p + "-noleave", "摘掉回店收尾：点返回店铺以后人在店里、结算窗口还开着", 0.5f, () =>
            {
                _ssStubbed = ModHelper.GetAfterhourLocation(NightRunMod.LocationId) as DelegateAfterhourLocation;
                if (_ssStubbed == null) { _ftBad.Add("拿不到夜行地点"); return; }
                _ssLeave = _ssStubbed.onLeave;
                _ssStubbed.onLeave = null;
                RunSession.DevStrandExpected = true;
            });
        }
    }
}
#endif
