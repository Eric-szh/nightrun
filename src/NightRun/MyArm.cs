using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static class MyArm
    {
        public const string Tag = "nightrun.my_arm";
        public const string LvPort = "nightrun.hand_lv_port", LvArmor = "nightrun.hand_lv_armor", LvBlade = "nightrun.hand_lv_blade";

        public static bool Is(GameItem item) { return item != null && item.IsTag(Tag); }


        public static GameItem Find()
        {
            foreach (GameItem it in Everything()) if (Is(it)) return it;
            return null;
        }

        internal static IEnumerable<GameItem> Everything() { return ItemPlaces.Ask(PlaceRules.ArmOwned, "义体左臂").Gather(); }




        public static GameItem Make()
        {
            GameItem hand = DirectoryMaster.Item(Abilities.HandId, true);
            if (hand == null) return null;
            Set(hand, "HAND_MATERIAL", "ALUMINUM_ALLOY");
            Set(hand, "HAND_INTERFACE", "UNSPECIFIED");
            Set(hand, "HAND_CONDITION", "DAMAGE");
            Set(hand, "HAND_ADDON_ARMORED", "NONE");
            Set(hand, "HAND_ADDON_BLADED", "NONE");
            ProbeLog.Try("义体左臂：换贴图", () => AppHandHelper.RefreshSpriteForMaterial(hand));
            Wear(hand);
            return hand;
        }



        private static void Set(GameItem item, string tag, string value) { item.ModifyTag(tag, t => t.Enable().SetString(value), true); item.SyncModifiedState(); }
        private static void SetLv(GameItem item, string tag, int value) { item.ModifyTag(tag, t => t.Enable().SetInt(value), true); item.SyncModifiedState(); }


        internal static void Wear(GameItem hand)
        {
            hand.DisableTag(MindPerks.WasArm, true);
            hand.EnableTag(Tag, true);
            hand.EnableTag(GameBridge.HandKnownTag, true);
            Keepsake.Mark(hand);
            hand.SyncModifiedState();
            DragRules.Attach(hand);
        }


        public static void Give()
        {
            GameItem hand = Make();
            if (hand == null) { ProbeLog.Line("!! [义体左臂] 造不出机械手"); return; }
            GraphUtils.EmporiumTryAdd(hand);
            ProbeLog.Line("[义体左臂] 发了开局那只，uniqueId " + hand.uniqueId);
        }


        public static void OnShutterOpened()
        {
            if (!Perks.Has(Perks.Arm)) return;
            GameItem have = Find();
            if (have != null) { DragRules.Attach(have); return; }
            GameItem hand = Make();
            bool ok = hand != null && Mentor.Place(hand);
            ProbeLog.Line("[义体左臂] 装着的那只没了，柜台上补一只：" + (ok ? "放上了" : "没放上，下一个早上再给"));
            ProbeLog.Flush();
        }

        public static void OnGameLoaded()
        {
            GameItem arm = Find();
            if (arm != null) DragRules.Attach(arm);
        }


        public static void PutOn()
        {
            if (!Perks.Has(Perks.Arm)) return;
            GameItem arm = Find();
            if (arm == null) { ProbeLog.Line("[义体左臂] 出门时店里、身上都没找到装着的那只"); return; }
            if (GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == arm) return;
            HomeReturn.Remember(arm);
            bool ok = GearWindow.PutInSlot(GearWindow.FirstUtilitySlot, arm);
            ProbeLog.Line("[义体左臂] 出门装进第一个辅助格：" + (ok ? "装上了" : "!! 格子没收下"));
        }

        private static float _hintAt = -10f;

#if !NR_RELEASE

        internal static void DevResetHint() { _hintAt = -10f; }
#endif


        public static void OccupiedHint()
        {
            if (Time.unscaledTime - _hintAt < 2f) return;
            _hintAt = Time.unscaledTime;
            Toast.Bad(Loc.T("nightrun.arm.occupied"));
        }




        public static bool Swap(GameItem next, GameItem old)
        {
            if (RunSession.Active || next == null || !GameBridge.IsHand(next) || Is(next) || !Is(old)) return false;
            TakeOff(old);
            Wear(next);
            Toast.Show(Loc.T("nightrun.arm.replaced"), false);
            ProbeLog.Line("[义体左臂] 更换：" + old.uniqueId + " → " + next.uniqueId);
            ProbeLog.Flush();
            return true;
        }


        internal static void TakeOff(GameItem hand)
        {
            hand.DisableTag(Tag, true);
            UpgradeTree.UnhookOpen(hand);
            Keepsake.Unmark(hand);
            hand.SyncModifiedState();
        }



        internal static string Str(GameItem item, string tag) { return item.IsTag(tag) ? item.GetTagReadonly(tag).GetString() : ""; }
        public static int Level(GameItem item, string tag) { return item != null && item.IsTag(tag) ? item.GetTagReadonly(tag).GetInt() : 0; }


        public static List<UpgradeTree.Step> Steps(GameItem arm)
        {
            List<UpgradeTree.Step> steps = Open(arm);
            foreach (UpgradeTree.Step s in steps)
            {
                string id = s.Id;
                s.Have = Progress(arm, id, s.Needs);
                s.Keep = (a, have) => { for (int i = 0; i < have.Length; i++) SetLv(a, ProgressTag(id, i), have[i]); };
            }
            return steps;
        }

        private static List<UpgradeTree.Step> Open(GameItem arm)
        {
            var list = new List<UpgradeTree.Step>();
            RulesConfig c = RunSession.Config;
            string cond = Str(arm, "HAND_CONDITION");
            if (cond == "DAMAGE" || cond == "WEAR")
            {
                string to = cond == "DAMAGE" ? "WEAR" : "NONE";
                list.Add(New("repair", Loc.T("nightrun.arm.repair"), Electrons(c.ArmRepairCost), a => Set(a, "HAND_CONDITION", to)));
                return list;
            }
            string port = Str(arm, "HAND_INTERFACE");
            bool armored = Str(arm, "HAND_ADDON_ARMORED") == "ARMORED", bladed = Str(arm, "HAND_ADDON_BLADED") == "BLADED";
            if (port == "NEURAL") AddLevel(list, arm, LvPort, "port", "nightrun.arm.lv_port");
            else if (port == "EMG_PLUS") list.Add(New("port", Loc.T("nightrun.arm.port_neural"), Electrons(c.ArmNeuralCost), a => Set(a, "HAND_INTERFACE", "NEURAL")));
            else if (port == "EMG") list.Add(New("port", Loc.T("nightrun.arm.port_emgplus"), Electrons(c.ArmPortCost), a => Set(a, "HAND_INTERFACE", "EMG_PLUS")));
            else list.Add(New("port", Loc.T("nightrun.arm.port_emg"), Electrons(c.ArmPortCost), a => Set(a, "HAND_INTERFACE", "EMG")));
            if (!armored) list.Add(New("armor", Loc.T("nightrun.arm.add_armor"), AddonNeeds("armor"), a => Set(a, "HAND_ADDON_ARMORED", "ARMORED")));
            else AddLevel(list, arm, LvArmor, "armor", "nightrun.arm.lv_armor");
            if (!bladed) list.Add(New("blade", Loc.T("nightrun.arm.add_blade"), AddonNeeds("blade"), a => Set(a, "HAND_ADDON_BLADED", "BLADED")));
            else AddLevel(list, arm, LvBlade, "blade", "nightrun.arm.lv_blade");
            return list;
        }




        internal const int Levels = 3;

        internal static UpgradeNeed[] Electrons(int n) { return UpgradeCost.Of(Electronics.Common, n); }


        internal static UpgradeNeed[] AddonNeeds(string line)
        {
            return line == "armor" ? UpgradeCost.Of("metal_ingot", 3, "printer_plastic", 5) : UpgradeCost.Of("combat_knife", 2, "printer_plastic", 4);
        }


        internal static UpgradeNeed[] LevelNeeds(string line, int level)
        {
            if (level == 3) return UpgradeCost.Of(Electronics.Hyper, 1);
            if (line == "port") return level == 1 ? UpgradeCost.Of(Electronics.Common, 3, "system_module_overclock", 1) : UpgradeCost.Of(Electronics.Rare, 2);
            if (line == "armor") return level == 1 ? UpgradeCost.Of("kotton_fabric", 3) : UpgradeCost.Of(Electronics.Rare, 1, "advanced_flux_agent", 1);
            return level == 1 ? UpgradeCost.Of("gun_part", 6) : UpgradeCost.Of(Electronics.Rare, 1, "welder", 3);
        }

        private static UpgradeTree.Step New(string id, string label, UpgradeNeed[] needs, Action<GameItem> apply)
        {
            return new UpgradeTree.Step { Id = id, Label = label, Needs = needs, Apply = apply };
        }

        private static void AddLevel(List<UpgradeTree.Step> list, GameItem arm, string tag, string id, string key)
        {
            int next = Level(arm, tag) + 1;
            if (next > Levels) return;
            list.Add(New(id, Loc.T(key, next), LevelNeeds(id, next), a => SetLv(a, tag, next)));
        }


        public static string ProgressTag(string stepId, int kind = 0) { return "nightrun.hand_pg_" + stepId + (kind == 0 ? "" : "_" + (kind + 1)); }


        internal static int[] Progress(GameItem arm, string stepId, UpgradeNeed[] needs)
        {
            return UpgradeCost.Spread(needs, Level(arm, ProgressTag(stepId)), Level(arm, ProgressTag(stepId, 1)));
        }


        public static bool Feed(GameItem arm, GameItem dragged, string stepId)
        {
            UpgradeTree.Step s = Steps(arm).Find(x => x.Id == stepId);
            return s != null && UpgradeTree.Put(arm, s, dragged);
        }


        public static string ProgressLine(GameItem item)
        {
            if (!Is(item) && !AnyProgress(item)) return null;
            var parts = new List<string>();
            foreach (UpgradeTree.Step s in Steps(item))
                if (s.Got > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.slot_" + s.Id) + " " + s.Got + "/" + UpgradeCost.Sum(s.Needs) + "</nobr>");
            return parts.Count == 0 ? null : Loc.T("nightrun.arm.progress", string.Join(Loc.T("nightrun.arm.join"), parts.ToArray()));
        }

        private static bool AnyProgress(GameItem item)
        {
            foreach (string id in new[] { "repair", "port", "armor", "blade" })
                if (Level(item, ProgressTag(id)) > 0 || Level(item, ProgressTag(id, 1)) > 0) return true;
            return false;
        }


        public static string LevelLine(GameItem item)
        {
            var parts = new List<string>();
            if (Level(item, LvPort) > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.lv_port", Level(item, LvPort)) + "</nobr>");
            if (Level(item, LvArmor) > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.lv_armor", Level(item, LvArmor)) + "</nobr>");
            if (Level(item, LvBlade) > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.lv_blade", Level(item, LvBlade)) + "</nobr>");
            return parts.Count == 0 ? null : string.Join(Loc.T("nightrun.arm.join"), parts.ToArray());
        }




        internal sealed class SwapRule : DragRule
        {
            public override string Tag { get { return "换义体"; } }
            public override bool IsDragged(GameItem d) { return GameBridge.IsHand(d) && !Is(d); }
            public override bool IsTarget(GameItem t) { return Is(t); }
            public override bool Can(GameItem d, GameItem t) { return !RunSession.Active; }
            public override bool Do(GameItem d, GameItem t) { return Swap(d, t); }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "原因不明"; }
            public override string Refusal(GameItem d, GameItem t) { return RunSession.Active ? Loc.T("nightrun.arm.shop_only") : null; }
        }
    }
}
