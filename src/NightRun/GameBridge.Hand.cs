using System;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class GameBridge
    {

        public const string HandKnownTag = "nightrun.hand_known";


        public static bool IsHand(GameItem item)
        {
            return item != null && item.identifier == Abilities.HandId && item.IsTag("HAND_TAG");
        }


        public static HandFx HandFxOf(GameItem item, RulesConfig cfg)
        {
            if (!IsHand(item)) return null;
            HandPort port;
            switch (StrTag(item, "HAND_INTERFACE"))
            {
                case "NEURAL": port = HandPort.Neural; break;
                case "EMG_PLUS": port = HandPort.EmgPlus; break;
                case "EMG": port = HandPort.Emg; break;
                default: port = HandPort.Unspecified; break;
            }
            HandMaterial mat;
            switch (StrTag(item, "HAND_MATERIAL"))
            {
                case "CARBON_COMPOSITE": mat = HandMaterial.Carbon; break;
                case "GOLD_PLATED": mat = HandMaterial.Gold; break;
                default: mat = HandMaterial.Aluminum; break;
            }
            HandFx f = HandFx.From(port, StrTag(item, "HAND_ADDON_ARMORED") == "ARMORED", StrTag(item, "HAND_ADDON_BLADED") == "BLADED",
                mat, StrTag(item, "HAND_CONDITION") == "DAMAGE", cfg,
                MyArm.Level(item, MyArm.LvPort), MyArm.Level(item, MyArm.LvArmor), MyArm.Level(item, MyArm.LvBlade));
            f.Known = item.IsTag(HandKnownTag) || ValueRevealedByOtherMod(item);
            return f;
        }







        private static bool ValueRevealedByOtherMod(GameItem item)
        {
            try
            {
                if (!item.IsTag("APPRAISAL_ITEM")) return false;
                int right = AppraisalHelper.GetCorrectBaseValue(item);
                if (right <= 0 || item.GetTagReadonly("APPRAISAL_DEFAULT_VALUE").GetInt() != right) return false;
                return right != 100 || (item.IsTag("WEAPON") && GeneralHelper.IsItemOwned(item));
            }
            catch (Exception) { return false; }
        }

        private static string Signed(int v) { return v > 0 ? "+" + v : v.ToString(); }


        public static HandFx HandOfSlots(System.Collections.Generic.IEnumerable<GameItem> slots, RulesConfig cfg)
        {
            foreach (GameItem it in slots)
                if (IsHand(it)) return HandFxOf(it, cfg);
            return null;
        }
    }
}
