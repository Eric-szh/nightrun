using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static void TakeAllReport(int ground, int left)
        {
            if (ground <= 0 && left <= 0) return;
            string text = Cat(ground > 0 ? Loc.TN("nightrun.log.take_all_ground", ground, ground) : "",
                left > 0 ? Loc.TN("nightrun.log.take_all_left", left, left) : "");
            Notify(text, left > 0);
            if (BattleView.IsOpen) BattleView.LogLine(text);
        }
    }






    internal static class TakeAll
    {
        private const int ButtonH = 20;





        public static void Attach(PixelWindow window, MachineryPanel grid, Action onClick, string role)
        {
            Under(window, new MachineryPanelRow(new[] { grid }), new MachineryButton(Loc.T("nightrun.battle.take_all"), () => ProbeLog.Try("全部转移", onClick), -1, ButtonH), grid.widthPixels, role);
        }





        public static void Under(PixelWindow window, MachineryButton button, string role)
        {
            PixelElement top = window.childElement;
            window.Detach(top);
            window.Attach(new MachineryStack(true, 0).SetAlign(MachineryStack.Align.Center).Add(top).Add(new MachineryPanel((string)null, new MachineryStack(false, 0).SetMainAlign(MachineryStack.Align.Center).Add(button.SetSize(48).SetFillWidth(false)), role)));
        }

        private static void Under(PixelWindow window, MachineryPanelRow top, MachineryButton button, int width, string role)
        {
            var panel = new MachineryPanel((string)null, button, role);
            panel.SetMinWidth(width);
            var column = new GridPixelElement(1, 2);
            column.Attach(top, 0, 0);
            column.Attach(new MachineryPanelRow(new[] { panel }), 0, 1);
            window.Attach(column);
        }


        public static int Move(List<GameItem> items, GameInventory from, string tag, out int ground)
        {
            ground = 0;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return 0;
            var order = new List<GameItem>(items);
            order.Sort((a, b) => b.GetBaseValue().CompareTo(a.GetBaseValue()));
            int left = 0;
            foreach (GameItem it in order)
            {
                if (it == null || it.parentInventory != from) continue;
                string where = null;
                ProbeLog.Try("全部转移一件", () => where = MoveOne(e, it, from));
                if (where == null) left++;
                else if (where == "地面") ground++;
                ProbeLog.Line(tag + " 全部转移：" + it.identifier + " → " + (where ?? "放不下，留着"));
            }
            return left;
        }

        private static string MoveOne(EmporiumEntry e, GameItem it, GameInventory from)
        {
            if (!it.MayRemove()) return null;
            if (GameBridge.BackpackRefuses(it)) return ToGround(e, it, from);
            BodySpot spot = GameBridge.PutOnBody(it, rest => rest <= 0 && it.parentInventory != from);
            if (spot != BodySpot.None) return GameBridge.BodyName(spot);
            return ToGround(e, it, from);
        }

        private static string ToGround(EmporiumEntry e, GameItem it, GameInventory from)
        {
            if (e.afterhourInventory == null) return null;
            LiningArt.ApplyLogged(it, "放到地面（全部转移）");
            return GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1) <= 0 && it.parentInventory != from ? "地面" : null;
        }
    }
}
