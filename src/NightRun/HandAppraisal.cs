using System;
using HarmonyLib;

namespace NightRun
{









    internal static class HandAppraisal
    {





        internal static bool OwnMode(InspectionUIManager ui)
        {
            GameItem it = ui != null ? ui.currentInspectingItem : null;
            if (it == null || !GameBridge.IsHand(it) || !it.IsTag("APPRAISAL_ITEM")) return false;
            if (!GeneralHelper.IsItemOwned(it)) return false;
            PlayerStore ps = PlayerStore.Instance;
            StoreClientInstance client = ps != null ? ps.currentClientInstance : null;
            return client == null || (int)client.GetClientBlueprint().clientIntent != 14;
        }

        [HarmonyPatch(typeof(InspectionUIManager), "UpdateAppraisalPanel")]
        internal static class PanelPatch
        {
            private static bool _warned;

            private static bool Prefix(InspectionUIManager __instance)
            {
                try
                {
                    if (!OwnMode(__instance)) return true;
                    __instance.appraisalPanel.SetActive(true);
                    if (!__instance.isEditingAppraisalField)
                        __instance.apprisalServiceInputField.text = __instance.currentInspectingItem.GetTagReadonly("APPRAISAL_DEFAULT_VALUE").GetInt().ToString();
                    return false;
                }
                catch (Exception e)
                {
                    if (!_warned) { _warned = true; ProbeLog.Line("!! 自己估机械手：面板补丁出错 " + e.GetType().Name + ": " + e.Message); }
                    return true;
                }
            }

            private static Exception Cleanup(Exception ex)
            {
                if (ex != null) ProbeLog.Line("!! 估价面板补丁装不上（InspectionUIManager.UpdateAppraisalPanel），自己的机械手估不了价: " + ex.Message);
                return null;
            }
        }

        [HarmonyPatch(typeof(InspectionUIManager), "OnAppraisalServiceEstimated")]
        internal static class EstimatePatch
        {
            private static bool _warned;

            private static bool Prefix(InspectionUIManager __instance)
            {
                try
                {
                    if (!OwnMode(__instance)) return true;
                    int value;
                    if (!int.TryParse(__instance.apprisalServiceInputField.text, out value)) return false;
                    GameItem it = __instance.currentInspectingItem;
                    int right = AppraisalHelper.GetCorrectBaseValue(it);

                    bool exact = right > 0 && value >= right * 95 / 100 && value <= right * 105 / 100;
                    ProbeLog.Line("[机械手估价] 估 " + value + "，正确价 " + right + "，" + (exact ? "估对" : "没估对"));
                    if (exact)
                    {
                        it.ModifyTag(GameBridge.HandKnownTag, t => t.Enable().SetInt(1));

                        it.DisableTag("APPRAISAL_ITEM");
                        it.DisableTag("INSPECTABLE_TAG");
                    }
                    __instance.CloseUI();
                    return false;
                }
                catch (Exception e)
                {
                    if (!_warned) { _warned = true; ProbeLog.Line("!! 自己估机械手：估价补丁出错 " + e.GetType().Name + ": " + e.Message); }
                    return true;
                }
            }

            private static Exception Cleanup(Exception ex)
            {
                if (ex != null) ProbeLog.Line("!! 估价补丁装不上（InspectionUIManager.OnAppraisalServiceEstimated），自己的机械手估不了价: " + ex.Message);
                return null;
            }
        }
    }
}
