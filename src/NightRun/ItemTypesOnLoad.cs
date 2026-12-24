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


        internal static int LastFixed;


        internal static void Fix()
        {
            LastFixed = 0;
            if (EmporiumEntry.Instance == null) return;
            var seen = new HashSet<GameItem>();
            foreach (GameItem it in ItemPlaces.List(PlaceRules.LoadFix))
            {
                string type;
                if (!seen.Add(it) || string.IsNullOrEmpty(it.identifier) || !Added.TryGetValue(it.identifier, out type)) continue;

                try
                {
                    if (it.IsGameItemType(type) && it.IsTag(type)) continue;
                    it.SetGameItemType(type);
                    LastFixed++;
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
