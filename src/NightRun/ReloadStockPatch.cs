using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{








    [HarmonyPatch(typeof(StoreClientListSpec), "GetReloadingStockIds")]
    internal static class ReloadStockPatch
    {
        private static bool _warned;

        private static void Postfix(List<string> __result)
        {
            try
            {
                if (__result == null || __result.Count == 0) return;
                int permit = StoreClientListSpec.GetGunPermitLevel();
                if (permit < 2) return;
                Add(__result, Abilities.CasingBox45, ModItems.Projectiles45, permit);
                if (ModSettings.OwnGuns) Add(__result, Abilities.CasingBox762, ModItems.Projectiles762, permit);
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; ProbeLog.Line("!! 军需商店加复装零件出错 " + e.GetType().Name + ": " + e.Message); }
            }
        }

        private static void Add(List<string> list, string casingBox, string[] projectiles, int permit)
        {
            for (int i = 0; i < permit - 1; i++) list.Add(casingBox);
            for (int i = 0; i < 2; i++) list.Add(RNG.GetRandomElement(projectiles));
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 军需商店复装零件补丁装不上（StoreClientListSpec.GetReloadingStockIds），只卖原版那几样: " + ex.Message);
            return null;
        }
    }


    [HarmonyPatch(typeof(StoreClientListSpec), "GetReloadingChipIds")]
    internal static class ReloadChipStockPatch
    {
        private static bool _warned;

        private static void Postfix(List<string> __result)
        {
            try
            {
                if (__result == null || __result.Count == 0) return;
                if (StoreClientListSpec.GetGunPermitLevel() < 2) return;
                __result.AddRange(ModItems.Chips45);
                if (ModSettings.OwnGuns) __result.AddRange(ModItems.Chips762);
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; ProbeLog.Line("!! 军需商店加打印芯片出错 " + e.GetType().Name + ": " + e.Message); }
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 打印芯片上货补丁装不上（StoreClientListSpec.GetReloadingChipIds）: " + ex.Message);
            return null;
        }
    }
}
