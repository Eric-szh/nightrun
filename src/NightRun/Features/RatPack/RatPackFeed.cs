using System;
using HarmonyLib;

namespace NightRun
{





    [HarmonyPatch(typeof(HusbandryHelper), "TryFeed")]
    internal static class RatPackFeed
    {
        private static bool _outside, _warned;

        private static void Prefix(GameItem item, out float __state)
        {
            __state = float.NaN;
            try { if (!_outside && RatPackItem.PackOf(item) != null) __state = Hunger(item); }
            catch (Exception e) { Warn(e); }
        }

        private static void Postfix(GameItem item, float __state)
        {
            if (float.IsNaN(__state)) return;
            try
            {
                GameItem pack = RatPackItem.PackOf(item);
                if (pack == null || pack.parentInventory == null || Hunger(item) != __state) return;
                _outside = true;
                HusbandryHelper.TryFeed(item, pack.parentInventory);
            }
            catch (Exception e) { Warn(e); }
            finally { _outside = false; }
        }

        private static float Hunger(GameItem item) { return item.GetTagReadonly(HusbandryHelper.ANIMAL_HUNGER_TAG).GetFloat(); }

        private static void Warn(Exception e)
        {
            if (!_warned) { _warned = true; ProbeLog.Line("!! 鼠群喂食补丁出错 " + e.GetType().Name + ": " + e.Message); }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 鼠群喂食补丁装不上（HusbandryHelper.TryFeed），鼠群只吃得到自己格子里的: " + ex.Message);
            return null;
        }
    }
}
