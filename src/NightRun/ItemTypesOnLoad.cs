using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static class ItemTypesOnLoad
    {
        private static readonly Dictionary<string, string> Added = new Dictionary<string, string>
        {
            { ModItems.AmmoCarton, "AMMUNITION" },
            { ModItems.CartelPillbox, "MEDICAL" },
        };


        private static string[] Wanted(string id)
        {
            string one;
            return Added.TryGetValue(id, out one) ? new[] { one } : TurretItem.TypesOf(id);
        }


        private static bool Drop(GameItem it, string[] want)
        {
            if (TurretItem.PartOf(it) == null || Array.IndexOf(want, "TOOL") >= 0 || !it.IsGameItemType("TOOL") && !it.IsTag("TOOL")) return false;
            it.RemoveGameItemType("TOOL");
            return true;
        }


        internal static int LastFixed;


        internal static void Fix()
        {
            LastFixed = 0;
            if (EmporiumEntry.Instance == null) return;
            var seen = new HashSet<GameItem>();
            foreach (GameItem it in ItemPlaces.List(PlaceRules.LoadFix))
            {
                string[] want;
                if (!seen.Add(it) || string.IsNullOrEmpty(it.identifier) || (want = Wanted(it.identifier)) == null) continue;

                try
                {
                    bool changed = Drop(it, want);
                    foreach (string type in want)
                    {
                        if (it.IsGameItemType(type) && it.IsTag(type)) continue;
                        it.SetGameItemType(type);
                        changed = true;
                    }
                    if (changed) LastFixed++;
                }
                catch (Exception ex)
                {
                    ProbeLog.Line("!! [读档补类型] " + it.identifier + "（uid " + it.uniqueId + "）出错：" + ex.GetType().Name + ": " + ex.Message);
                }
            }
            if (LastFixed > 0) ProbeLog.Line("[读档补类型] 补了 " + LastFixed + " 件");
        }
    }
}
