#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _p832Arm, _p832Common, _p832Common2, _p832Rare, _p832Hyper, _p832Other;
        private static int _p832C0, _p832R0, _p832H0;

        private static void AddPerk832Steps()
        {
            MCheck("p832-give", "挂上义体左臂，发开局的手", () =>
            {
                KeepAfterLeave = true;
                TakePerks();
                StartingPerk a = StartingPerkList.GetModPerk(Perks.Arm);
                if (a == null || a.cost != 2) return "不对：没登记或点数不是 2";
                GivePerks(Perks.Arm);
                Perks.GiveStart("dev");
                _p832Arm = MyArm.Find();
                if (_p832Arm == null) return "不对：店里没有装着的那只";
                HandFx f = GameBridge.HandFxOf(_p832Arm, RunSession.Config);
                bool ok = _p832Arm.IsTag("NOT_FOR_RESALE") && Keepsake.Is(_p832Arm) && f.Known && f.PainPct == RunSession.Config.HandPainUnspecified && f.Cut == 0 && f.ThornDmg == 0
                    && Tag(_p832Arm, "HAND_CONDITION") == "DAMAGE" && Tag(_p832Arm, "HAND_MATERIAL") == "ALUMINUM_ALLOY" && Tag(_p832Arm, "HAND_INTERFACE") == "UNSPECIFIED";
                return (ok ? "对" : "不对") + "：" + Tag(_p832Arm, "HAND_MATERIAL") + "、" + Tag(_p832Arm, "HAND_INTERFACE") + "、" + Tag(_p832Arm, "HAND_CONDITION") + "，不转售 " + _p832Arm.IsTag("NOT_FOR_RESALE") + "，痛 " + f.PainPct;
            }, 1f);
            Pk("p897-client", "柜台前要有一位顾客（放大镜估价不能被不相干的顾客挡住）", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                if (ps.currentClientInstance != null) return true;
                ps.storeClientManager.AddNextClient(ScarfSeller.CreateClient());
                if (!ps.CanNextClient()) return Fail("CanNextClient 为假");
                ps.TryCallNextClient();
                return true;
            }, 8f);
            _steps.Add(new Step
            {
                Slug = "p897-panel", Name = "放大镜看义体左臂", Look = "检查界面里这只手的图，加原版填估价的那块面板（输入框里 100、有确认按钮）",
                Stage = () =>
                {
                    InspectionUIManager ui = InspectionUIManager.Instance;
                    if (ui == null || _p832Arm == null) return Fail("没有检查界面或没有手");
                    ui.OnInspectItem(_p832Arm);
                    return true;
                },
                Pause = 1.5f
            });
            MCheck("p897-appraise","放大镜看自己的手：义体左臂、没估过的手都开估价面板，估对后两个标签关掉；顾客的手、鉴定顾客在场照原版", P897Check, 1f);
            MCheck("p832-short", "没有元件：只列修复，放不进", () =>
            {
                List<UpgradeTree.Step> s = MyArm.Steps(_p832Arm);
                bool ok = s.Count == 1 && s[0].Id == "repair" && s[0].Needs[0].Count == 2 && s[0].Needs[0].Item == Electronics.Common;
                P832Room();
                bool done = MyArm.Feed(_p832Arm, null, "repair");
                return (ok && !done && Tag(_p832Arm, "HAND_CONDITION") == "DAMAGE" ? "对" : "不对") + "：可升 " + s.Count + " 项，品相 " + Tag(_p832Arm, "HAND_CONDITION");
            }, 1f);
            MCheck("p855-part", "店里只有 1 个：放进去进度 1/2，还没升", () =>
            {
                P832Mat(Electronics.Common, 1);
                bool fed = MyArm.Feed(_p832Arm, null, "repair");
                UpgradeTree.Step s = MyArm.Steps(_p832Arm)[0];
                string line = MyArm.ProgressLine(_p832Arm);
                return (fed && s.Got == 1 && s.Needs[0].Count == 2 && P832Owned(Electronics.Common) == 0 && Tag(_p832Arm, "HAND_CONDITION") == "DAMAGE" && line != null ? "对" : "不对") + "：" + s.Got + "/" + s.Needs[0].Count + "，" + line;
            }, 1f);
            MCheck("p832-mats", "店里放进料（普通 60、稀有 8、超科技 4，别的照三条路要的）", () =>
            {
                _p832Common = P832Mat(Electronics.Common, 30);
                _p832Common2 = P832Mat(Electronics.Common, 30);
                _p832Rare = P832Mat(Electronics.Rare, 8);
                _p832Hyper = P832Mat(Electronics.Hyper, 4);
                foreach (var kv in new[] { new[] { "metal_ingot", "3" }, new[] { "printer_plastic", "9" }, new[] { "combat_knife", "1" }, new[] { "combat_knife", "1" }, new[] { "system_module_overclock", "1" },
                    new[] { "kotton_fabric", "3" }, new[] { "gun_part", "6" }, new[] { "advanced_flux_agent", "1" }, new[] { "welder", "3" } }) P832Mat(kv[0], int.Parse(kv[1]));
                _p832C0 = P832Owned(Electronics.Common); _p832R0 = P832Owned(Electronics.Rare); _p832H0 = P832Owned(Electronics.Hyper);
                var stacks = new List<string>();
                foreach (GameItem it in new[] { _p832Common, _p832Common2, _p832Rare, _p832Hyper })
                    stacks.Add(it.identifier + " ×" + it.unitCount + (it.parentInventory != null ? "" : "（没放下或并进别叠）"));
                return (_p832C0 >= 20 && _p832R0 >= 4 && _p832H0 >= 3 ? "对" : "不对") + "：" + _p832C0 + "、" + _p832R0 + "、" + _p832H0 + "（要够 20、4、3）；" + string.Join("，", stacks.ToArray());
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "p832-menu", Name = "普通元件拖到义体左臂上开的升级图（修复攒了 1/4）", Look = "照原版核反应堆的连线升级图：修复在最左写 1/4，其余 12 张半透明、连线是暗的；卡上有料的图、按钮、进度条，两样料的卡画两个图各写几个；字不出框，窗口不出屏幕，连线不穿过卡",
                Stage = () =>
                {
                    DragRules.Drop d = DragRules.Capture(_p832Common, _p832Arm);
                    string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                    return got == "做了" ? true : Fail(got);
                },
                Pause = 1f
            });
            MCheck("p1052-open", "开局那只：只有修复能点，写 1/4（放过 1 个）；店里没有别的手时左下更换卡压暗", () =>
            {
                foreach (GameItem it in new List<GameItem>(MyArm.Everything()))
                    if (it != null && !MyArm.Is(it) && GameBridge.IsHand(it) && GeneralHelper.IsItemOwned(it)) it.Destroy();
                MyArmGraph.It.Close();
                MyArmGraph.It.Open(_p832Arm, null, false);
                string st = MyArmGraph.It.DevState();
                bool ok = st.StartsWith("repair 1/4+、port 0/12锁、") && st.Split('+').Length == 2 && !MyArmGraph.It.DevPress("nra_swap");
                return (ok ? "对" : "不对") + "：" + st;
            });
            _steps.Add(new Step
            {
                Slug = "p1052-noswap", Name = "店里没有别的手", Look = "左下卡写'店里没有其他机械手'、按钮压暗，字不出框",
                Stage = () => true, Pause = 0.8f
            });
            _steps.Add(new Step
            {
                Slug = "p1052-tip-repair", Name = "修复卡的悬停说明", Look = "修复两小步各一行、要电子元件（普通）×4 还差 3；字不出框",
                Stage = () => MyArmGraph.It.DevShowTip("repair") ? true : Fail("悬停弹不出"),
                Pause = 1f
            });
            MCheck("p855-rest", "店里有 60 个：只拿缺的 1 个，升到磨损", () =>
            {
                int before = P832Owned(Electronics.Common);
                bool fed = MyArm.Feed(_p832Arm, P832Find(Electronics.Common), "repair");
                return (fed && P832Owned(Electronics.Common) == before - 1 && Tag(_p832Arm, "HAND_CONDITION") == "WEAR" && MyArm.Steps(_p832Arm)[0].Got == 0 ? "对" : "不对") + "：" + before + " → " + P832Owned(Electronics.Common) + "，品相 " + Tag(_p832Arm, "HAND_CONDITION");
            }, 1f);
            MCheck("p832-climb2", "修好、补齐到原版最好的手", () =>
            {
                UpgradeTrees.Close();
                var log = new List<string>();
                if (!P832Do("repair")) return "不对：第二步修复做不成";
                GeneralHelper.SetItemOwned(_p832Common, true);
                MyArmGraph.It.Open(_p832Arm, null, false);
                MachineSound.DevHeard.Clear();
                MyArmGraph.It.DevMove(new Vector2(60f, -40f));
                string before = MyArmGraph.It.DevState();
                bool pressed = MyArmGraph.It.DevPress("nra_port");
                bool still = MyArmGraph.It.DevAt == new Vector2(60f, -40f);
                string clicked = MyArmGraph.It.DevState(), heard = string.Join(",", MachineSound.DevHeard.ToArray());
                if (!pressed || !still || heard != "ratchet" || !clicked.Contains("port 3/12+"))
                    return "不对：点神经接口 " + pressed + "、窗口没动 " + still + "、声音 " + heard + "，" + before + " → " + clicked;
                foreach (string id in new[] { "port", "port", "armor", "blade" })
                {
                    if (!P832Do(id)) return "不对：" + id + " 做不成（做到 " + string.Join("、", log.ToArray()) + "）";
                    log.Add(id);
                }
                MyArmGraph.It.Close();
                HandFx f = GameBridge.HandFxOf(_p832Arm, RunSession.Config);
                RulesConfig c = RunSession.Config;
                bool ok = P832Owned(Electronics.Common) == _p832C0 - 15 && f.PainPct == -c.HandPainNeural && f.Cut == c.HandCut && f.ThornDmg == c.HandThornDmg;
                return (ok ? "对" : "不对") + "：剩普通元件 " + P832Owned(Electronics.Common) + "（应 " + (_p832C0 - 15) + "），痛 " + f.PainPct + "、减伤 " + f.Cut + "、反伤 " + f.ThornDmg;
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "p855-menu3", Name = "升级图（接口改造 I 的普通元件攒了 2/3）", Look = "修复、神经接口、加装装甲、加装刀刃满了，线变绿；三张改造 I 能点（接口 普通元件 2/3、超频模组 0/1），改造 II、III 半透明；满的卡按钮不发灰",
                Stage = () =>
                {
                    _p832Arm.ModifyTag(MyArm.ProgressTag("port"), x => x.Enable().SetInt(2), true);
                    _p832Arm.SyncModifiedState();
                    if (MyArm.ProgressLine(_p832Arm) == null) return Fail("提示框没有进度行");
                    DragRules.Drop d = DragRules.Capture(P832Find(Electronics.Common), _p832Arm);
                    string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                    return got == "做了" ? true : Fail(got);
                },
                Pause = 1f
            });
            _steps.Add(new Step
            {
                Slug = "p1052-tip-lv", Name = "接口改造 I 的悬停说明", Look = "名字、'受到的痛 现在的数 → 升完的数'、两样料各写要几个、还差几个、店里有几个；字不出框",
                Stage = () => MyArmGraph.It.DevShowTip("port1") ? true : Fail("悬停弹不出"),
                Pause = 1f
            });
            _steps.Add(new Step
            {
                Slug = "p1052-tip-lock", Name = "没解锁的接口改造 III 的悬停说明", Look = "名字、现在 → 升完、要超科技 1 个、'需先完成：接口改造 II'",
                Stage = () => MyArmGraph.It.DevShowTip("port3") ? true : Fail("悬停弹不出"),
                Pause = 1f
            });
            MCheck("p832-climb3", "接口、装甲、刀刃各改造到 3 级", () =>
            {
                UpgradeTrees.Close();
                for (int lv = 1; lv <= 3; lv++)
                    foreach (string id in new[] { "port", "armor", "blade" })
                        if (!P832Do(id)) return "不对：改造 " + lv + " 级 " + id + " 做不成";
                bool ok = P832Owned(Electronics.Common) == _p832C0 - 16 && P832Owned(Electronics.Rare) == _p832R0 - 4 && P832Owned(Electronics.Hyper) == _p832H0 - 3 && MyArm.Steps(_p832Arm).Count == 0;
                return (ok ? "对" : "不对") + "：剩 " + P832Owned(Electronics.Common) + "、" + P832Owned(Electronics.Rare) + "、" + P832Owned(Electronics.Hyper) + "（应 " + (_p832C0 - 16) + "、" + (_p832R0 - 4) + "、" + (_p832H0 - 3) + "），还能升 " + MyArm.Steps(_p832Arm).Count + " 项，" + MyArm.LevelLine(_p832Arm);
            }, 1f);
            MCheck("p832-table", "三种材质 3 级的数照手册那张表", () =>
            {
                var bad = new List<string>();
                foreach (string m in new[] { "CARBON_COMPOSITE", "ALUMINUM_ALLOY", "GOLD_PLATED" })
                {
                    _p832Arm.ModifyTag("HAND_MATERIAL", t => t.Enable().SetString(m), true);
                    _p832Arm.SyncModifiedState();
                    HandFx f = GameBridge.HandFxOf(_p832Arm, RunSession.Config);
                    bool ok = m == "CARBON_COMPOSITE" ? f.Hit == 20 && f.MeleePct == 30 && f.BladeDmg == 40 && f.BladeBleed == 30
                        : m == "ALUMINUM_ALLOY" ? f.PainPct == -40 && f.Cut == 14 && f.ThornDmg == 15 && f.ThornBleed == 30
                        : f.FocusStep == 8 && f.FocusCrit == 10 && f.WatchFree && f.WatchEase == 10 && f.ShotDmg == 75 && f.ShotBleed == 30;
                    if (!ok) bad.Add(m);
                }
                return bad.Count == 0 ? "对：三种材质都对" : "不对：" + string.Join("、", bad.ToArray());
            });
            _steps.Add(new Step
            {
                Slug = "p1052-full", Name = "全部升满的升级图", Look = "13 张卡全满、连线全绿、按钮不发灰",
                Stage = () => { MyArmGraph.It.Open(_p832Arm, null, true); return MyArmGraph.It.IsOpen ? true : Fail("没开"); },
                Pause = 1f
            });
            MCheck("p1052-toggle", "开着时再双击：关掉，响关窗声", () =>
            {
                MachineSound.DevHeard.Clear();
                _p832Arm.ActivateSlotItem();
                string heard = string.Join(",", MachineSound.DevHeard.ToArray());
                return (!MyArmGraph.It.IsOpen && heard == "close_machine" ? "对" : "不对") + "：开着 " + MyArmGraph.It.IsOpen + "，声音 " + heard;
            }, 1f);
            MCheck("p1052-double", "走原版双击：开升级图，只响一声开窗声", () =>
            {
                MachineSound.DevHeard.Clear();

                ItemMouseDoubleClickHandler.current.OpenExamineAction(_p832Arm, Vector2.zero);
                if (_p832Arm.MayActivateSlotItem() && _p832Arm.CanActivateSlotItem()) _p832Arm.ActivateSlotItem();
                string heard = string.Join(",", MachineSound.DevHeard.ToArray());
                bool ok = MyArmGraph.It.IsOpen && heard == "open_machine";
                return (ok ? "对" : "不对") + "：开着 " + MyArmGraph.It.IsOpen + "，声音 " + heard;
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "p1052-double-shot", Name = "双击以后的画面", Look = "只有升级图，没有另外弹出检视窗口",
                Stage = () => true, Pause = 0.8f
            });
            MCheck("p832-out", "出门（最后一种材质是镀金）", () => BdDo(0, "出门", "goto night") ? "对" : "不对", 6f);
            MCheck("p1052-left", "图开着出门：关掉了", () => (MyArmGraph.It.DevState() == "没开" && !CustomUIManager.Instance.IsOpen("nightrun_arm") ? "对" : "不对") + "：" + MyArmGraph.It.DevState());
            MCheck("p1052-night", "夜里双击：不开图", () =>
            {
                _p832Arm.ActivateSlotItem();
                return (!MyArmGraph.It.IsOpen ? "对" : "不对") + "：开着 " + MyArmGraph.It.IsOpen;
            }, 1f);
            MCheck("p832-slot", "进了第一个辅助格、拿不下来、别的弹回", () =>
            {
                GameItem here = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                GameSlotInventory slot = GearWindow.DevSlot(GearWindow.FirstUtilitySlot);
                if (here != _p832Arm || slot == null) return "不对：第一个辅助格里是 " + (here != null ? here.identifier : "空的");
                bool removable = slot.mayInventoryRemoveItemFunc(_p832Arm, slot);
                _p832Other = ModHelper.SpawnItem("flashlight");
                GeneralHelper.SetItemOwned(_p832Other, true);
                bool first = GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot, _p832Other), second = GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot + 1, _p832Other);
                return (!removable && !first && second ? "对" : "不对") + "：能拿下来 " + removable + "，手电进第一格 " + first + "，进第二格 " + second;
            }, 1f);
            PaTipStep("p832-tip", "义体左臂（镀金、各改造 3 级）", 0, "写出镀金三级的效果和一行级数'接口改造 3 级，装甲改造 3 级，刀刃改造 3 级'；字不出框",
                Loc.T("nightrun.skill.tip_hand_watch_ease", 10), Loc.T("nightrun.arm.lv_port", 3));
            _steps.Add(new Step
            {
                Slug = "p832-hint", Name = "往第一个辅助格拖别的东西的提示条", Look = "红色提示条'义体左臂占用此格。'，不压住窗口里的字",
                Stage = () => { MyArm.DevResetHint(); GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot, _p832Other); return true; },
                Pause = 0.8f
            });
            Pk("p832-room", "进房间，不投保", () => { string why; _p832Other.Destroy(); RunSession.DevInsured(false, out why); return BdDo(0, "进房间", "goto room " + RoomSlug()); }, 3f);
            Pk("p832-down", "倒下", () => { RunSession.DevDown(); return true; }, 8f);
            MCheck("p832-kept", "没投保倒下：手回到店里", () =>
            {
                bool home = EmporiumEntry.Instance.GetAllOwnedItems(false, false).Contains(_p832Arm);
                return (SummaryView.IsOpen && home && MyArm.Is(_p832Arm) ? "对" : "不对") + "：结算开着 " + SummaryView.IsOpen + "，手在店里 " + home;
            });
            PkBack("p832");
            MCheck("p1052-other", "店里放一只磨损、肌电增强、带装甲的手：左下更换卡能点", () =>
            {
                _p832Other = SkSpawn(Abilities.HandId, out _);
                if (_p832Other == null) return "不对：生成不出";
                GeneralHelper.SetItemOwned(_p832Other, true);
                GraphUtils.EmporiumTryAdd(_p832Other);
                foreach (var kv in new[] { new[] { "HAND_CONDITION", "WEAR" }, new[] { "HAND_INTERFACE", "EMG_PLUS" }, new[] { "HAND_ADDON_ARMORED", "ARMORED" }, new[] { "HAND_ADDON_BLADED", "NONE" }, new[] { "HAND_MATERIAL", "CARBON_COMPOSITE" } })
                {
                    string value = kv[1];
                    _p832Other.ModifyTag(kv[0], t => t.Enable().SetString(value), true);
                }
                _p832Other.SyncModifiedState();
                MyArmGraph.It.Open(_p832Arm, null, false);
                return MyArmGraph.It.DevPress("nra_swap") && MyArmGraph.It.DevState() == "别的页" ? "对" : "不对：" + MyArmGraph.It.DevState();
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "p1052-swap-page", Name = "更换页", Look = "当前装着和店里的手各一张卡，修复、接口、装甲、刀刃四行，店里的有'更换'，上面有'返回'，下面一行'级数与进度记录在各自的手上'；字不出框",
                Stage = () => true, Pause = 1f
            });
            MCheck("p832-swap", "另一只手拖上去：标签换过去，旧的变回普通的手", () =>
            {
                MyArmGraph.It.Close();
                DragRules.Drop d = DragRules.Capture(_p832Other, _p832Arm);
                string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                GameItem old = _p832Arm;
                bool ok = got == "做了" && !old.MayActivateSlotItem() && _p832Other.MayActivateSlotItem() && MyArm.Is(_p832Other) && Keepsake.Is(_p832Other) && !MyArm.Is(old) && !Keepsake.Is(old) && !old.IsTag("NOT_FOR_RESALE");
                _p832Arm = _p832Other;
                _p832Other = old;
                return (ok ? "对" : "不对") + "：" + got + "，旧手还是装着的 " + MyArm.Is(old) + "、不转售 " + old.IsTag("NOT_FOR_RESALE") + "，旧手级数 " + MyArm.Level(old, MyArm.LvPort);
            }, 1f);
            MCheck("p1052-swapped", "换上的那只：修复 2/4、神经接口 6/12、装甲 8/8，只有修复解锁；页上换回原来那只再换回去", () =>
            {
                MyArmGraph.It.Open(_p832Arm, null, false);
                string st = MyArmGraph.It.DevState();
                bool ok = st.Contains("repair 2/4") && st.Contains("port 6/12锁") && st.Contains("armor 8/8锁") && st.Split('锁').Length == 13;
                GameItem now = _p832Arm, old = _p832Other;
                ok &= MyArmGraph.It.DevPress("nra_swap") && MyArmGraph.It.DevPress("nra_swap1");
                ok &= MyArm.Is(old) && !MyArm.Is(now);
                string back = MyArmGraph.It.DevState();
                ok &= back.Contains("port3 1/1");
                ok &= MyArmGraph.It.DevPress("nra_swap") && MyArmGraph.It.DevPress("nra_swap1") && MyArm.Is(now);
                MyArmGraph.It.Close();
                return (ok ? "对" : "不对") + "：" + st + "；换回旧手 " + back;
            }, 1f);
            MCheck("p832-wrong-mat", "稀有元件拖到还没修好的手上：弹回", () =>
            {
                _p832Rare = P832Mat(Electronics.Rare, 1);
                int rare = P832Owned(Electronics.Rare);
                DragRules.Drop d = DragRules.Capture(_p832Rare, _p832Arm);
                string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                return (got.StartsWith("提示：") && P832Owned(Electronics.Rare) == rare ? "对" : "不对") + "：" + got + "（稀有 " + rare + " → " + P832Owned(Electronics.Rare) + "）";
            }, 1f);
            MCheck("p832-gone", "装着的那只销毁了：早上补一只开局那样的", () =>
            {
                _p832Arm.Destroy();
                _p832Other.Destroy();
                MyArm.OnShutterOpened();
                GameItem n = MyArm.Find();
                bool ok = n != null && n != _p832Arm && Tag(n, "HAND_CONDITION") == "DAMAGE" && Tag(n, "HAND_INTERFACE") == "UNSPECIFIED";
                _p832Arm = n;
                return ok ? "对" : "不对：" + (n == null ? "没补上" : Tag(n, "HAND_CONDITION"));
            }, 1f);
            MCheck("p832-done", "摘掉特质，清掉测试的东西", () =>
            {
                if (_p832Arm != null) _p832Arm.Destroy();
                foreach (GameItem it in new[] { _p832Common, _p832Common2, _p832Rare, _p832Hyper })
                    if (it != null && it.parentInventory != null) it.Destroy();
                TakePerks();
                KeepAfterLeave = false;
                return !Perks.Has(Perks.Arm) ? "对" : "不对";
            });
        }


        private static string P897Check()
        {
            PlayerStore ps = PlayerStore.Instance;
            InspectionUIManager ui = InspectionUIManager.Instance;
            if (ps.currentClientInstance == null || ui == null) return "不对：没有顾客或没有检查界面";
            StoreClient c = ps.currentClientInstance.GetClientBlueprint();
            var intent = c.clientIntent;
            var seen = new List<string>();
            bool ok = true;
            GameItem plain = SkSpawn(Abilities.HandId, out _), theirs = SkSpawn(Abilities.HandId, out _);
            try
            {
                if (plain == null || theirs == null) return "不对：生成不出机械手";
                GeneralHelper.SetItemOwned(plain, true);
                GeneralHelper.SetItemOwned(theirs, false);
                c.clientIntent = (StoreClient.ClientIntent)3;
                foreach (GameItem h in new[] { _p832Arm, plain })
                {
                    string who = h == plain ? "没估过的手" : "义体左臂";
                    bool insp = h.IsTag("INSPECTABLE_TAG");
                    ui.OnInspectItem(h);
                    ui.UpdateAppraisalPanel();
                    bool open = ui.appraisalPanel.activeSelf;
                    int right = AppraisalHelper.GetCorrectBaseValue(h);
                    if (open)
                    {
                        ui.apprisalServiceInputField.text = right.ToString();
                        ui.OnAppraisalServiceEstimated();
                    }
                    else ui.CloseUI();
                    bool done = !h.IsTag("APPRAISAL_ITEM") && !h.IsTag("INSPECTABLE_TAG");
                    bool known = GameBridge.HandFxOf(h, RunSession.Config).Known;
                    ok &= insp && open && done && known;
                    seen.Add(who + "：放大镜点得了 " + insp + "、面板开了 " + open + "、填 " + right + " 后标签关了 " + done + "、效果写得出 " + known);
                }
                ui.OnInspectItem(theirs);
                ui.UpdateAppraisalPanel();
                bool theirsOpen = ui.appraisalPanel.activeSelf;
                ui.CloseUI();
                ok &= !theirsOpen;
                seen.Add("顾客的手：面板开了 " + theirsOpen + "（预期不开）");
                plain.EnableTag("APPRAISAL_ITEM");
                c.clientIntent = (StoreClient.ClientIntent)14;
                ui.OnInspectItem(plain);
                bool own = HandAppraisal.OwnMode(ui);
                ui.CloseUI();
                ok &= !own;
                seen.Add("鉴定顾客在场：走长夜自己估 " + own + "（预期不走）");
            }
            finally
            {
                c.clientIntent = intent;
                if (plain != null) GraphUtils.DestroyIfUnplaced(plain, "nightrun.dev");
                if (theirs != null) GraphUtils.DestroyIfUnplaced(theirs, "nightrun.dev");
            }
            return (ok ? "对" : "不对") + "：" + string.Join("；", seen.ToArray());
        }


        private static void P832Room()
        {
            int gone = 0;
            foreach (GameItem it in new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false)))
            {
                if (gone >= 500) break;
                if (it == null || MyArm.Is(it) || it.parentInventory == null) continue;
                it.Destroy();
                gone++;
            }
        }

        private static int P832Owned(string material)
        {
            int n = 0;
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                if (it != null && it.identifier == material) n += Math.Max(1, it.unitCount);
            return n;
        }

        private static GameItem P832Find(string material)
        {
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                if (it != null && it.identifier == material && it.parentInventory != null) return it;
            return null;
        }


        private static bool P832Do(string id)
        {
            return MyArm.Feed(_p832Arm, null, id) && MyArm.Level(_p832Arm, MyArm.ProgressTag(id)) == 0 && MyArm.Level(_p832Arm, MyArm.ProgressTag(id, 1)) == 0;
        }


        internal static string DevArm(bool other, out bool ok)
        {
            ok = false;
            if (!PlayerStore.HasInstance || RunSession.Active) return "要在店里";
            GivePerks(Perks.Arm);
            Perks.GiveStart("dev");
            GameItem arm = MyArm.Find();
            if (arm == null) return "店里没有装着的那只";
            P832Mat(Electronics.Common, 12);
            P832Mat(Electronics.Rare, 2);
            P832Mat(Electronics.Hyper, 1);
            if (other)
            {
                GameItem second = SkSpawn(Abilities.HandId, out _);
                if (second == null) return "第二只手生成不出";
                GeneralHelper.SetItemOwned(second, true);
                GraphUtils.EmporiumTryAdd(second);
            }
            ok = true;
            return "义体左臂和元件放进店里了" + (other ? "，另有一只店里的手" : "");
        }

        private static GameItem P832Mat(string id, int count)
        {
            GameItem it = DirectoryMaster.Item(id, true);
            if (it == null) return null;
            GeneralHelper.SetItemOwned(it, true);
            it.SetUnitCount(count);
            GraphUtils.EmporiumTryAdd(it);
            return it;
        }
    }
}
#endif
