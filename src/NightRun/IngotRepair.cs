using System;
using NightRun.Rules;

namespace NightRun
{






    internal static class IngotRepair
    {
        public const string IngotId = "metal_ingot";

        internal sealed class Rule : DragRule
        {
            public override string Tag { get { return "修护甲板"; } }
            public override bool IsDragged(GameItem dragged) { return dragged.identifier == IngotId; }
            public override bool IsTarget(GameItem target) { return IsRepairable(target); }
            public override bool Can(GameItem dragged, GameItem target) { return CanRepair(dragged, target); }
            public override bool Do(GameItem dragged, GameItem target) { return Repair(dragged, target); }
            public override string Why(GameItem dragged, GameItem target) { return WhyNot(target); }
            public override bool Kept(GameItem target) { return !NeedsRepair(target); }

            public override string Refusal(GameItem dragged, GameItem target)
            {
                if (RunSession.Fighting) return Loc.T("nightrun.tip.drag_repair_fighting", DragRules.Name(target));
                if (!RepairableHere) return Loc.T("nightrun.tip.drag_repair_rest", DragRules.Name(target));
                if (!NeedsRepair(target)) return Loc.T("nightrun.tip.drag_repair_full", DragRules.Name(target));
                return null;
            }
        }


        private static bool IsRepairable(GameItem item) { return item != null && (GearWindow.IsPlate(item) || GearWindow.IsVest(item)); }


        private static bool RepairableHere { get { return !RunSession.Fighting && (!RunSession.Active || RunSession.AtRest); } }


        public static bool NeedsRepair(GameItem item)
        {
            if (item == null) return false;
            RulesConfig cfg = RunSession.Config;
            return GameBridge.ArmorNow(item, cfg) < GameBridge.ArmorMax(item, cfg) && GameBridge.ArmorMax(item, cfg) > 1;
        }

        public static bool CanRepair(GameItem ingot, GameItem target)
        {
            return ingot != null && target != null && ingot != target && ingot.identifier == IngotId && IsRepairable(target) && RepairableHere && NeedsRepair(target);
        }

        private static string WhyNot(GameItem target)
        {
            RulesConfig cfg = RunSession.Config;
            string dur = target.identifier + " 耐久 " + GameBridge.ArmorNow(target, cfg) + "/" + GameBridge.ArmorMax(target, cfg);
            if (!RepairableHere) return "这时候不能修（" + (RunSession.Fighting ? "战斗中" : "夜行途中，只在休整房修") + "），" + dur;
            if (!NeedsRepair(target)) return "已经是满的，" + dur;
            return "原因不明（" + dur + "）";
        }





        internal static int Spend(GameItem ingot, out int had)
        {
            bool perfect = IngotPurityHelper.GetPurity(ingot) == IngotPurityHelper.INGOT_PURITY_PERFECT;
            had = DragRules.UseOne(ingot);
            return perfect ? 0 : 1;
        }


        internal static void HowTip(TipSink b)
        {
            b.AddLine(Loc.T("nightrun.tip.armor_ingot_hint"), color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
            b.AddLine(Loc.T("nightrun.tip.armor_ingot_cost"), color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
        }


        public static bool Repair(GameItem ingot, GameItem target)
        {
            if (!CanRepair(ingot, target)) return false;
            if (!GeneralHelper.IsItemEffectivelyOwned(ingot) || !GeneralHelper.IsItemEffectivelyOwned(target)) return false;
            RulesConfig cfg = RunSession.Config;
            int was = GameBridge.ArmorNow(target, cfg), wasMax = GameBridge.ArmorMax(target, cfg);
            int have;
            int lost = Spend(ingot, out have);
            if (lost == 0) GameBridge.SetArmorNow(target, wasMax);
            else
            {
                ArmorHelper.RepairArmorWithLoss(target);
                ProbeLog.Try("护甲卖价", () => GameBridge.RefreshArmorValue(target));
                ProbeLog.Try("护甲受损图", () => OwnArmorArt.Refresh(target));
            }
            ProbeLog.Line("[修护甲板] 金属锭修" + target.identifier + "：耐久 " + was + "/" + wasMax + " → " + GameBridge.ArmorNow(target, cfg) + "/" + GameBridge.ArmorMax(target, cfg)
                + (lost == 0 ? "，完美纯度" : "") + "，锭用掉一块（原有 " + have + " 块）" + (RunSession.Active ? "，在休整房" : "，在店里"));

            if (RunSession.Active && GearWindow.ArmorPieceItems().Contains(target)) RunSession.RereadArmorBetweenRooms("休整房里用金属锭修了身上的护甲");
            return true;
        }


        public static void Tip(TipSink b, GameItem item)
        {
            if (b == null || !IsRepairable(item) || !RepairableHere) return;
            if (DragRules.Attach(item)) ProbeLog.Line("[修护甲板] 提示框读到没套回调的 " + item.identifier + "，当场补上");
            if (NeedsRepair(item)) HowTip(b);
            else DragRules.RepairedTip(b);
        }
    }
}
