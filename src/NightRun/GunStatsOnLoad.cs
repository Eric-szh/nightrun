using System;
using System.Collections.Generic;

namespace NightRun
{







    internal static class GunStatsOnLoad
    {
        private static readonly string[] Tags =
        {
            "GUN_CURRENT_FIREPOWER_TAG", "GUN_CURRENT_STYLE_TAG", "GUN_CURRENT_RELIABILITY_TAG",
            "GUN_CURRENT_RECOIL_TAG", "GUN_CURRENT_ERGONOMICS_TAG", "GUN_CURRENT_ACCURACY_TAG",
        };

        public static void Recalculate()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            int guns = 0, changed = 0;
            var seen = new HashSet<GameItem>();
            foreach (var list in new[] { e.GetAllItems(), e.GetAllAfterhourOwnedItems() })
            {
                if (list == null) continue;
                foreach (GameItem it in list)
                {
                    if (it == null || !seen.Add(it)) continue;

                    try
                    {
                        if (!it.IsTag("ADV_GUN_TAG") || !HasMod(it)) continue;
                        guns++;
                        string before = Stats(it);
                        GunHelper.UpdateCurrentGunStats(it);
                        string after = Stats(it);
                        if (after == before) continue;
                        changed++;
                        ProbeLog.Line("[读档枪] " + it.identifier + "（uid " + it.uniqueId + "）六项 " + before + " → " + after);
                    }
                    catch (Exception ex) { ProbeLog.Line("!! [读档枪] " + it.identifier + " 重算出错：" + ex.GetType().Name + ": " + ex.Message); }
                }
            }
            ProbeLog.Line("[读档枪] 装着配件的枪 " + guns + " 把，按品质重算后数变了 " + changed + " 把");
        }

        private static bool HasMod(GameItem gun)
        {
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && child.IsTag("WEAPON_MOD_TAG")) return true;
            return false;
        }

        private static string Stats(GameItem gun)
        {
            return string.Join("/", Array.ConvertAll(Tags, t => GameBridge.Tag(gun, t).ToString()));
        }
    }
}
