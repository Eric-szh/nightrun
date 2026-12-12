using System;
using HarmonyLib;

namespace NightRun
{





    [HarmonyPatch(typeof(ArmorHelper), "CreateArmorItemTooltip")]
    internal static class ArmorTipPatch
    {
        private static bool _warned;

        private static bool Prefix(GameItem item)
        {
            try
            {
                return !GameBridge.HasNightArmorTip(item, RunSession.Config);
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; ProbeLog.Line("!! 护甲提示补丁出错 " + e.GetType().Name + ": " + e.Message); }
                return true;
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 护甲提示补丁装不上（ArmorHelper.CreateArmorItemTooltip），提示框里多出原版那几行: " + ex.Message);
            return null;
        }
    }
}
