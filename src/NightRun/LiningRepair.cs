using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
















    internal static class LiningRepair
    {
        public const string FabricId = "kotton_fabric";


        internal sealed class Rule : DragRule
        {
            public override string Tag { get { return "修衬垫"; } }
            public override bool IsDragged(GameItem dragged) { return dragged.identifier == FabricId; }
            public override bool IsTarget(GameItem target) { return IsRepairable(target); }
            public override bool Can(GameItem dragged, GameItem target) { return CanRepair(dragged, target); }
            public override bool Do(GameItem dragged, GameItem target) { return Repair(dragged, target); }
            public override string Why(GameItem dragged, GameItem target) { return WhyNot(dragged, target); }
            public override bool Kept(GameItem target)
            {

                return target.uniqueId != _lastId || GameBridge.ArmorNow(target, RunSession.Config) >= _lastAfter;
            }

            public override string Refusal(GameItem dragged, GameItem target)
            {
                if (RunSession.Fighting) return Loc.T("nightrun.tip.drag_repair_fighting", DragRules.Name(target));
                if (!RepairableNow(target)) return Loc.T("nightrun.tip.drag_repair_shop", DragRules.Name(target));
                if (!NeedsRepair(target)) return Loc.T("nightrun.tip.drag_repair_full", DragRules.Name(target));
                if (dragged != null && FabricPct(dragged) <= 0) return Loc.T("nightrun.tip.drag_repair_used", DragRules.Name(dragged));
                return null;
            }
        }


        private static bool IsRepairable(GameItem item)
        {
            return ArmorDefs.IsLining(item.identifier) || item.identifier == Abilities.RatGuardId || item.identifier == Repute.HeadscarfId || item.identifier == Abilities.FirstAidVestId;
        }


        public static bool Has(GameItem lining) { return DragRules.Has(lining); }


        public static bool Attach(GameItem lining) { return DragRules.Attach(lining); }


        public static string WhyNot(GameItem fabric, GameItem lining)
        {
            RulesConfig cfg = RunSession.Config;
            string dur = "衬垫耐久 " + GameBridge.ArmorNow(lining, cfg) + "/" + GameBridge.ArmorMax(lining, cfg);
            if (!RepairableNow(lining)) return "这时候不能修（" + (RunSession.Fighting ? "战斗中" : RunSession.Active ? "夜行途中，这件只在店里修" : "不是能修的护甲") + "），" + dur;
            if (!NeedsRepair(lining)) return "衬垫是满的，" + dur;
            if (fabric != null && FabricPct(fabric) <= 0)
                return "织物耐久打光了（耐久 " + DurabilityHelper.GetRealDurability(fabric) + "/" + DurabilityHelper.GetMaxDurability(fabric) + "，显示 " + DurabilityHelper.GetFakeDurability(fabric) + "），" + dur;
            return "原因不明（" + dur + (fabric != null ? "，织物 " + fabric.identifier + " ×" + fabric.unitCount : "") + "）";
        }

        private static int _lastId = -1;
        private static int _lastAfter;


        public static int FabricPct(GameItem fabric)
        {
            if (fabric == null || !fabric.IsTag("DURABILITY_TAG")) return 100;
            return ArmorDefs.FabricPct(DurabilityHelper.GetRealDurability(fabric), DurabilityHelper.GetMaxDurability(fabric));
        }


        public static bool NeedsRepair(GameItem lining)
        {
            if (lining == null) return false;
            RulesConfig cfg = RunSession.Config;
            return GameBridge.ArmorNow(lining, cfg) < GameBridge.ArmorMax(lining, cfg);
        }





        public static bool RepairableNow(GameItem item)
        {
            if (item == null) return false;
            if (ArmorDefs.IsLining(item.identifier)) return !RunSession.Fighting;
            if (item.identifier == Abilities.RatGuardId) return !RunSession.Active;
            if (item.identifier == Repute.HeadscarfId) return !RunSession.Active;
            if (item.identifier == Abilities.FirstAidVestId) return !RunSession.Active;
            return false;
        }


        public static bool CanRepair(GameItem fabric, GameItem lining)
        {
            if (fabric == null || lining == null || fabric == lining) return false;
            if (fabric.identifier != FabricId || !RepairableNow(lining)) return false;
            return FabricPct(fabric) > 0 && NeedsRepair(lining);
        }


        public static bool Repair(GameItem fabric, GameItem lining)
        {
            if (!CanRepair(fabric, lining)) return false;
            if (!GeneralHelper.IsItemEffectivelyOwned(fabric) || !GeneralHelper.IsItemEffectivelyOwned(lining)) return false;
            RulesConfig cfg = RunSession.Config;
            int before = GameBridge.ArmorNow(lining, cfg);
            int pct = FabricPct(fabric);
            GameBridge.SetArmorNow(lining, ArmorDefs.FabricRepaired(before, GameBridge.ArmorMax(lining, cfg), pct));
            int after = GameBridge.ArmorNow(lining, cfg);
            _lastId = lining.uniqueId;
            _lastAfter = after;

            int have = Math.Max(1, fabric.unitCount);
            if (have > 1) fabric.SetUnitCount(have - 1);
            else fabric.Destroy();
            ProbeLog.Line("[修衬垫] 韧棉织物（剩 " + pct + "%）修" + lining.identifier + "：耐久 " + before + " → " + after + "/" + GameBridge.ArmorMax(lining, cfg) + "，织物用掉一份（原有 " + have + " 份）"
                + (RunSession.Active ? "，在路线图上" : "，在店里"));

            if (RunSession.Active && GearWindow.ArmorItems().Contains(lining)) RunSession.RereadArmorBetweenRooms("路线图上用韧棉织物修了护甲格里的衬垫");
            return true;
        }


        public static void Tip(TipSink b, GameItem lining)
        {
            if (b == null || lining == null || !RepairableNow(lining)) return;

            if (Attach(lining)) ProbeLog.Line("[修衬垫] 提示框读到没套回调的 " + lining.identifier + "，当场补上");
            if (NeedsRepair(lining)) b.AddLine(Loc.T("nightrun.tip.armor_repair_hint"), color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
            else b.AddLine(Loc.T("nightrun.tip.armor_repaired"), color: RenderHandler.ColorPalette.Cyan, keep: true);
            if (NeedsRepair(lining)) ProbeLog.Try("衬垫修理：记可修的护甲", () => NoteRepairable(lining));
        }



        private static readonly HashSet<string> _tipped = new HashSet<string>();

        private static void NoteRepairable(GameItem item)
        {
            RulesConfig cfg = RunSession.Config;
            bool owned = GeneralHelper.IsItemEffectivelyOwned(item);
            string line = item.identifier + "（" + item.uniqueId + "）耐久 " + GameBridge.ArmorNow(item, cfg) + "/" + GameBridge.ArmorMax(item, cfg)
                + (owned ? "，是玩家的" : "，原版不认是玩家的（拖织物上来原版直接拦掉）") + (RunSession.Active ? "，夜行途中" : "，在店里");
            if (_tipped.Count >= 96) _tipped.Clear();
            if (!_tipped.Add(line)) return;
            ProbeLog.Line("[修衬垫] 说明框读到可修的 " + line);
            ProbeLog.Flush();
        }
    }
}
