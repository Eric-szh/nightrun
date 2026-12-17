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
                List<MyArm.Step> s = MyArm.Steps(_p832Arm);
                bool ok = s.Count == 1 && s[0].Id == "repair" && s[0].Count == 2 && s[0].Material == MyArm.Common;
                P832Room();
                bool done = MyArm.Feed(_p832Arm, null, "repair");
                return (ok && !done && Tag(_p832Arm, "HAND_CONDITION") == "DAMAGE" ? "对" : "不对") + "：可升 " + s.Count + " 项，品相 " + Tag(_p832Arm, "HAND_CONDITION");
            }, 1f);
            MCheck("p855-part", "店里只有 1 个：放进去进度 1/2，还没升", () =>
            {
                P832Mat(MyArm.Common, 1);
                bool fed = MyArm.Feed(_p832Arm, null, "repair");
                MyArm.Step s = MyArm.Steps(_p832Arm)[0];
                string line = MyArm.ProgressLine(_p832Arm);
                return (fed && s.Have == 1 && s.Count == 2 && P832Owned(MyArm.Common) == 0 && Tag(_p832Arm, "HAND_CONDITION") == "DAMAGE" && line != null ? "对" : "不对") + "：" + s.Have + "/" + s.Count + "，" + line;
            }, 1f);
            MCheck("p832-mats", "店里放进元件（普通 60、稀有 8、超科技 4）", () =>
            {
                _p832Common = P832Mat(MyArm.Common, 30);
                _p832Common2 = P832Mat(MyArm.Common, 30);
                _p832Rare = P832Mat(MyArm.Rare, 8);
                _p832Hyper = P832Mat(MyArm.Hyper, 4);
                _p832C0 = P832Owned(MyArm.Common); _p832R0 = P832Owned(MyArm.Rare); _p832H0 = P832Owned(MyArm.Hyper);
                var stacks = new List<string>();
                foreach (GameItem it in new[] { _p832Common, _p832Common2, _p832Rare, _p832Hyper })
                    stacks.Add(it.identifier + " ×" + it.unitCount + (it.parentInventory != null ? "" : "（没放下或并进别叠）"));
                return (_p832C0 >= 43 && _p832R0 >= 6 && _p832H0 >= 3 ? "对" : "不对") + "：" + _p832C0 + "、" + _p832R0 + "、" + _p832H0 + "（要够 43、6、3）；" + string.Join("，", stacks.ToArray());
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "p832-menu", Name = "普通元件拖到义体左臂上开的小窗（修复攒了 1/2）", Look = "原版样式的小窗口：标题义体左臂，写手上这叠几个，一行'修复（电子元件（普通））'、进度条上写 1/2、按钮'放入'，有关闭；字不出框、不压住",
                Stage = () =>
                {
                    DragRules.Drop d = DragRules.Capture(_p832Common, _p832Arm);
                    string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                    return got == "做了" ? true : Fail(got);
                },
                Pause = 1f
            });
            MCheck("p855-rest", "店里有 60 个：只拿缺的 1 个，升到磨损", () =>
            {
                int before = P832Owned(MyArm.Common);
                bool fed = MyArm.Feed(_p832Arm, P832Find(MyArm.Common), "repair");
                return (fed && P832Owned(MyArm.Common) == before - 1 && Tag(_p832Arm, "HAND_CONDITION") == "WEAR" && MyArm.Steps(_p832Arm)[0].Have == 0 ? "对" : "不对") + "：" + before + " → " + P832Owned(MyArm.Common) + "，品相 " + Tag(_p832Arm, "HAND_CONDITION");
            }, 1f);
            MCheck("p832-climb2", "修好、补齐到原版最好的手", () =>
            {
                MyArm.CloseMenu();
                var log = new List<string>();
                foreach (string id in new[] { "repair", "port", "port", "port", "armor", "blade" })
                {
                    if (!P832Do(id)) return "不对：" + id + " 做不成（做到 " + string.Join("、", log.ToArray()) + "）";
                    log.Add(id);
                }
                HandFx f = GameBridge.HandFxOf(_p832Arm, RunSession.Config);
                RulesConfig c = RunSession.Config;
                bool ok = P832Owned(MyArm.Common) == _p832C0 - 27 && f.PainPct == -c.HandPainNeural && f.Cut == c.HandCut && f.ThornDmg == c.HandThornDmg;
                return (ok ? "对" : "不对") + "：剩普通元件 " + P832Owned(MyArm.Common) + "（应 " + (_p832C0 - 27) + "），痛 " + f.PainPct + "、减伤 " + f.Cut + "、反伤 " + f.ThornDmg;
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "p855-menu3", Name = "三项各一条进度条（接口改造攒了 3/5）", Look = "小窗三行：接口改造 1 级 3/5、装甲改造 1 级 0/5、刀刃改造 1 级 0/5，各有'放入'；进度条长短对得上数字，字不出框、窗口不盖住按钮",
                Stage = () =>
                {
                    _p832Arm.ModifyTag(MyArm.ProgressTag("port"), x => x.Enable().SetInt(3), true);
                    _p832Arm.SyncModifiedState();
                    if (MyArm.ProgressLine(_p832Arm) == null) return Fail("提示框没有进度行");
                    DragRules.Drop d = DragRules.Capture(P832Find(MyArm.Common), _p832Arm);
                    string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                    return got == "做了" ? true : Fail(got);
                },
                Pause = 1f
            });
            MCheck("p832-climb3", "接口、装甲、刀刃各改造到 3 级", () =>
            {
                MyArm.CloseMenu();
                for (int lv = 1; lv <= 3; lv++)
                    foreach (string id in new[] { "port", "armor", "blade" })
                        if (!P832Do(id)) return "不对：改造 " + lv + " 级 " + id + " 做不成";
                bool ok = P832Owned(MyArm.Common) == _p832C0 - 39 && P832Owned(MyArm.Rare) == _p832R0 - 6 && P832Owned(MyArm.Hyper) == _p832H0 - 3 && MyArm.Steps(_p832Arm).Count == 0;
                return (ok ? "对" : "不对") + "：剩 " + P832Owned(MyArm.Common) + "、" + P832Owned(MyArm.Rare) + "、" + P832Owned(MyArm.Hyper) + "（应 " + (_p832C0 - 39) + "、" + (_p832R0 - 6) + "、" + (_p832H0 - 3) + "），还能升 " + MyArm.Steps(_p832Arm).Count + " 项，" + MyArm.LevelLine(_p832Arm);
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
                        : f.FocusStep == 8 && f.Brace == 1 && f.BraceHit == 10 && f.ShotDmg == 75 && f.ShotBleed == 30;
                    if (!ok) bad.Add(m);
                }
                return bad.Count == 0 ? "对：三种材质都对" : "不对：" + string.Join("、", bad.ToArray());
            });
            MCheck("p832-out", "出门（最后一种材质是镀金）", () => BdDo(0, "出门", "goto night") ? "对" : "不对", 6f);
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
                Loc.T("nightrun.skill.tip_hand_bracehit", 10), Loc.T("nightrun.arm.lv_port", 3));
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
            MCheck("p832-swap", "另一只手拖上去：标签换过去，旧的变回普通的手", () =>
            {
                _p832Other = SkSpawn(Abilities.HandId, out _);
                if (_p832Other == null) return "不对：生成不出";
                GeneralHelper.SetItemOwned(_p832Other, true);
                GraphUtils.EmporiumTryAdd(_p832Other);
                _p832Other.ModifyTag("HAND_CONDITION", t => t.Enable().SetString("WEAR"), true);
                _p832Other.SyncModifiedState();
                DragRules.Drop d = DragRules.Capture(_p832Other, _p832Arm);
                string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                GameItem old = _p832Arm;
                bool ok = got == "做了" && MyArm.Is(_p832Other) && Keepsake.Is(_p832Other) && !MyArm.Is(old) && !Keepsake.Is(old) && !old.IsTag("NOT_FOR_RESALE");
                _p832Arm = _p832Other;
                _p832Other = old;
                return (ok ? "对" : "不对") + "：" + got + "，旧手还是装着的 " + MyArm.Is(old) + "、不转售 " + old.IsTag("NOT_FOR_RESALE") + "，旧手级数 " + MyArm.Level(old, MyArm.LvPort);
            }, 1f);
            MCheck("p832-wrong-mat", "稀有元件拖到还没修好的手上：弹回", () =>
            {
                _p832Rare = P832Mat(MyArm.Rare, 1);
                int rare = P832Owned(MyArm.Rare);
                DragRules.Drop d = DragRules.Capture(_p832Rare, _p832Arm);
                string got = d != null ? DragRules.Finish(d) : "没有这条拖放";
                return (got.StartsWith("提示：") && P832Owned(MyArm.Rare) == rare ? "对" : "不对") + "：" + got + "（稀有 " + rare + " → " + P832Owned(MyArm.Rare) + "）";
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
            return MyArm.Feed(_p832Arm, null, id) && MyArm.Level(_p832Arm, MyArm.ProgressTag(id)) == 0;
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
