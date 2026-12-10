using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{





    [HarmonyPatch(typeof(GunHelper), "GetCaliberName")]
    internal static class CaliberNamePatch
    {
        private static bool _warned;

        private static void Postfix(int caliber, ref string __result)
        {
            try
            {
                if (caliber == 762) __result = Loc.T("nightrun.item.caliber_762");
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; ProbeLog.Line("!! 7.62 口径名补丁出错 " + e.GetType().Name + ": " + e.Message); }
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 7.62 口径名补丁装不上（GunHelper.GetCaliberName），提示框写成 762: " + ex.Message);
            return null;
        }
    }
}
