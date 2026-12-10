using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static void TakeAllNoRoom(int left)
        {
            string text = Loc.TN("nightrun.log.take_all_left", left, left);
            Notify(text, true);
            if (BattleView.IsOpen) BattleView.LogLine(text);
        }
    }






    internal static class TakeAll
    {
        private const int ButtonH = 20;





        public static void Attach(PixelWindow window, MachineryPanel grid, Action onClick, string role)
        {
            var button = new MachineryButton(Loc.T("nightrun.battle.take_all"), () => ProbeLog.Try("全部转移", onClick), -1, ButtonH);
            var panel = new MachineryPanel((string)null, button, role);
            panel.SetMinWidth(grid.widthPixels);
            var column = new GridPixelElement(1, 2);
            column.Attach(new MachineryPanelRow(new[] { grid }), 0, 0);
            column.Attach(new MachineryPanelRow(new[] { panel }), 0, 1);
            window.Attach(column);
        }


        public static int Move(List<GameItem> items, GameInventory from, string tag)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return 0;
            var order = new List<GameItem>(items);
            order.Sort((a, b) => b.GetBaseValue().CompareTo(a.GetBaseValue()));
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            int left = 0;
            foreach (GameItem it in order)
            {
                if (it == null || it.parentInventory != from) continue;
                string where = null;
                ProbeLog.Try("全部转移一件", () => where = MoveOne(e, pack, it, from));
                if (where == null) left++;
                ProbeLog.Line(tag + " 全部转移：" + it.identifier + " → " + (where ?? "放不下，留着"));
            }
            return left;
        }

        private static string MoveOne(EmporiumEntry e, GameItem pack, GameItem it, GameInventory from)
        {
            if (!it.MayRemove()) return null;
            if (GameBridge.BackpackRefuses(it))
                return e.afterhourInventory != null && GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1) <= 0 && it.parentInventory != from ? "地面" : null;
            if (pack != null && pack != it && GraphUtils.TryAcceptAll(pack, it, -1) <= 0 && it.parentInventory != from) return "背包";
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (pocket != null && pocket.childItem == null) { pocket.TryAcceptAll(it); if (pocket.childItem == it) return "口袋"; }
            return null;
        }
    }
}
