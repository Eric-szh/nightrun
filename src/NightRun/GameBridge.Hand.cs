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
                mat, StrTag(item, "HAND_CONDITION") == "DAMAGE", cfg);
            f.Known = item.IsTag(HandKnownTag) || ValueRevealedByOtherMod(item);
            return f;
        }





        private static bool ValueRevealedByOtherMod(GameItem item)
        {
            try
            {
                if (!item.IsTag("APPRAISAL_ITEM")) return false;
                int right = AppraisalHelper.GetCorrectBaseValue(item);
                if (right <= 0 || right == 100) return false;
                return item.GetTagReadonly("APPRAISAL_DEFAULT_VALUE").GetInt() == right;
            }
            catch (Exception) { return false; }
        }


        public static HandFx HandOfSlots(System.Collections.Generic.IEnumerable<GameItem> slots, RulesConfig cfg)
        {
            HandFx best = null;
            foreach (GameItem it in slots) best = HandFx.Better(best, HandFxOf(it, cfg));
            return best;
        }
    }
}
