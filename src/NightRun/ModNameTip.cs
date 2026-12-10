using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{









    [HarmonyPatch(typeof(ModSourceHelper), "GetItemModName")]
    internal static class ModNameTipPatch
    {
        private static bool _warned;

        private static void Postfix(ref string __result)
        {
            try
            {
                if (!string.IsNullOrEmpty(__result) && __result == ModSourceHelper.GetModDisplayName("nightrun"))
                    __result = Loc.T("nightrun.tip.mod_short");
            }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! 提示框模组名换短名出错，之后照原版: " + e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 提示框模组名的补丁没装上，照原版写全名: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }
}
