#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _p831Bag, _p831InBag, _p831Pocket;

        private static void AddPerk831Steps()
        {
            MCheck("p831-defs", "金蝉脱壳登记上了（1 点）", () =>
            {
                StartingPerk p = StartingPerkList.GetModPerk(Perks.Shed);
                return p != null && p.cost == 1 ? "对" : "不对：" + (p != null ? p.cost.ToString() : "没登记");
            });
            Pk("p831-out", "只挂金蝉脱壳，出门", () => { KeepAfterLeave = true; TakePerks(); GivePerks(Perks.Shed); return BdDo(0, "出门", "goto night"); }, 6f);
            Pk("p831-room", "进房间", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 3f);
            MCheck("p831-pack", "背包里放一件搜到的、口袋里放一件自己的", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e.afterhourPocketSlotInvBackpack.childItem == null)
                    e.afterhourPocketSlotInvBackpack.TryAcceptAll(ModHelper.SpawnItem("backpack_medium"));
                _p831Bag = e.afterhourPocketSlotInvBackpack.childItem;
                _p831InBag = ModHelper.SpawnItem("empty_beer_bottle");
                if (_p831Bag == null || !GameBridge.DevIntoPack(_p831InBag)) return "不对：背包没装上或放不下";
                RunSession.DevLootAdd(_p831InBag);
                if (e.afterhourPocketSlotInvLeft.childItem == null)
                    e.afterhourPocketSlotInvLeft.TryAcceptAll(ModHelper.SpawnItem("flashlight"));
                _p831Pocket = e.afterhourPocketSlotInvLeft.childItem;
                return _p831Pocket != null ? "对：背包 " + _p831Bag.identifier + "，口袋 " + _p831Pocket.identifier : "不对：口袋放不进";
            }, 1f);
            Shot831("p831-bar", "行动点满：底栏多一个金蝉脱壳按钮，亮着", "“离开”右边多一个按钮，亮着；提示行讲解不出界、不压按钮", () =>
            {
                BattleView.DevHoverBar("nr_icon_shed");
                return BattleView.DevBarUsable("nr_icon_shed") ? "对：按钮亮着" : "不对：按钮是灰的";
            });
            Pk("p831-move", "走一步", () =>
            {
                BattleView.DevHoverEnd();
                Battle b = RunSession.Current;
                if (b == null) return Fail("不在房间里");
                foreach (Pos d in new[] { new Pos(1, 0), new Pos(0, 1), new Pos(-1, 0), new Pos(0, -1) })
                    if (BattleView.DevDo(BattleAction.Move(new Pos(b.Player.Pos.X + d.X, b.Player.Pos.Y + d.Y)))) return true;
                return Fail("四边都走不动");
            }, 2f);
            Shot831("p831-grey", "用过行动点：按钮灰着，讲解写原因", "金蝉脱壳按钮变灰，提示行写行动点不满", () =>
            {
                BattleView.DevHoverBar("nr_icon_shed");
                return !BattleView.DevBarUsable("nr_icon_shed") ? "对：按钮灰了" : "不对：按钮还亮着";
            });
            Pk("p831-undo", "撤销，点金蝉脱壳", () =>
            {
                BattleView.DevHoverEnd();
                if (!BattleView.DevPressBar("nr_icon_undo")) return Fail("没有撤销按钮");
                return BattleView.DevPressBar("nr_icon_shed") || Fail("没有金蝉脱壳按钮");
            }, 2f);
            Shot831("p831-ask", "原版确认框", "确认框盖在战斗画面上面，字是中文、两个按钮是“撤离”和取消，不压字不出框", () =>
                ConfirmOpen() ? "对：确认框开着" : "不对：没有确认框");
            Pk("p831-ok", "点撤离", () => { if (!ConfirmOpen()) return Fail("没有确认框"); GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 4f);
            Shot831("p831-summary", "结算窗口：写着背包内物品已遗弃", "结算窗口有“金蝉脱壳 背包内物品已遗弃”一行；左下背包还在、里面是空的，口袋里那件还在", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                bool bagKept = e.afterhourPocketSlotInvBackpack.childItem == _p831Bag, inGone = _p831InBag.parentInventory == null;
                bool kept = e.afterhourPocketSlotInvLeft.childItem == _p831Pocket;
                bool said = SummaryView.DevTexts.Contains(Loc.T("nightrun.perk.shed_row"));
                return (bagKept && inGone && kept && said ? "对" : "不对") + "：空背包还在 " + bagKept + "，包里的没了 " + inGone + "，口袋里的还在 " + kept + "，结算有这一行 " + said;
            });
            PkBack("p831");
            MCheck("p831-bag-home", "回店后背包还在", () => _p831Bag != null && _p831Bag.parentInventory != null ? "对：背包在" : "不对：背包没带回来");
            Pk("p831-again", "第二晚出门", () =>
            {
                TakePerks();
                return BdDo(0, "出门", "goto night");
            }, 6f);
            MCheck("p831-again-check", "照常出门", () => RunSession.Active ? "对：出门了" : "不对：没出成门");
            Pk("p831-end", "不进房间直接回", () => { RunSession.DevFinish(); return true; }, 3f);
            PkBack("p831-end");
            MCheck("p831-done", "摘掉特质", () => { TakePerks(); KeepAfterLeave = false; return !Perks.Has(Perks.Shed) ? "对" : "不对"; });
        }

        private static void Shot831(string slug, string name, string look, Func<string> check)
        {

            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Pause = 1f, Check = check,
                Stage = () => { if (slug == "p831-bar" || slug == "p831-grey") BattleView.DevHoverBar("nr_icon_shed"); return true; }
            });
        }
    }
}
#endif
