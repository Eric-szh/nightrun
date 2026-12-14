using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{






    internal static class ItchyPenalty
    {
        public const string BuyId = "nightrun.itchy_buy", SellId = "nightrun.itchy_sell";

        private static bool _warned;


        public static void Apply(GameItem item, bool weighted)
        {
            try
            {
                if (item == null || !Perks.ItchyNow) return;
                PlayerStore ps = PlayerStore.Instance;
                if (ps == null || ps.currentClientInstance == null) return;

                int intent = (int)ps.currentClientInstance.GetClientBlueprint().clientIntent;
                bool owned = GeneralHelper.IsItemOwned(item);
                int pct = RunSession.Config.ItchyPenaltyPct;
                if (!owned && (intent == 2 || intent == 3)) item.AddItemFeature(Make(BuyId, ItemFeature.FeatureType.TemporaryBuying, pct));
                if (weighted && owned && (intent == 1 || intent == 3)) item.AddItemFeature(Make(SellId, ItemFeature.FeatureType.TemporarySelling, -pct));
            }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! [手痒] 给物品挂惩罚出错，之后不再记: " + e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
        }

        private static ItemFeature Make(string id, ItemFeature.FeatureType type, int mod)
        {
            var f = new ItemFeature(type);
            f.identifier = id;
            f.category = id;
            f.valueStage = (ItemFeature.ValueStage)1;
            string name = Loc.T("nightrun.perk.itchy_name");
            f.SetPublicDisplay(name);
            f.SetActualDisplay(name);
            f.isFeatureMatch = true;
            f.SetPreExposedValueMod(mod, true);
            return f;
        }
    }

    [HarmonyPatch(typeof(GameItem), "OnAddedToClientArea")]
    internal static class ItchyClientAreaPatch
    {
        private static void Postfix(GameItem __instance) { ItchyPenalty.Apply(__instance, false); }
        private static Exception Cleanup(Exception ex) { return PerkPatchFail.Report("手痒（顾客区）", ex); }
    }

    [HarmonyPatch(typeof(GameItem), "OnAddedToWeightedArea")]
    internal static class ItchyWeightedAreaPatch
    {
        private static void Postfix(GameItem __instance) { ItchyPenalty.Apply(__instance, true); }
        private static Exception Cleanup(Exception ex) { return PerkPatchFail.Report("手痒（计价区）", ex); }
    }




    [HarmonyPatch(typeof(StartingPerkContent), "IsAgoraphobiaResting")]
    internal static class SoftHeartRestPatch
    {
        private static void Postfix(ref bool __result)
        {
            try { if (!__result && Perks.SoftHeartNow) __result = true; }
            catch (Exception e) { PerkPatchFail.Report("心软（拦门）出错", e); }
        }

        private static Exception Cleanup(Exception ex) { return PerkPatchFail.Report("心软（拦门）", ex); }
    }

    [HarmonyPatch(typeof(StoreDoor), "GetTooltip")]
    internal static class SoftHeartTipPatch
    {
        private static void Postfix(ref string __result)
        {
            try
            {
                if (!Perks.SoftHeartNow || HealthData.IsSeriouslyWounded()) return;
                PlayerStore ps = PlayerStore.Instance;
                if (ps == null || (Convert.ToInt32(ps.storeState) == 0 && ps.visitLeftTonight == 0)) return;

                if (StartingPerk.IsAgoraphobia() && StoreStation.Instance.dayCounter < StartingPerkContent.GetAgoraphobiaReadyDay()) return;
                __result = Loc.T("nightrun.perk.softheart_door");
            }
            catch (Exception e) { PerkPatchFail.Report("心软（门上的字）出错", e); }
        }

        private static Exception Cleanup(Exception ex) { return PerkPatchFail.Report("心软（门上的字）", ex); }
    }

    internal static class PerkPatchFail
    {
        private static readonly System.Collections.Generic.HashSet<string> _seen = new System.Collections.Generic.HashSet<string>();

        public static Exception Report(string what, Exception ex)
        {
            if (ex != null && _seen.Add(what))
            {
                ProbeLog.Line("!! 特质的补丁 " + what + " 没装上或出错: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }
}
