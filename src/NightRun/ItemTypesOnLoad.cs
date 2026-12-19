using System;
using System.Collections.Generic;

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
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            var seen = new HashSet<GameItem>();
            foreach (List<GameItem> list in new[] { e.GetAllItems(), e.GetAllAfterhourOwnedItems() })
            {
                if (list == null) continue;
                foreach (GameItem it in list)
                {
                    string type;
                    if (it == null || !seen.Add(it) || string.IsNullOrEmpty(it.identifier) || !Added.TryGetValue(it.identifier, out type)) continue;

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
            }
            if (LastFixed > 0) ProbeLog.Line("[读档补类型] 补了 " + LastFixed + " 件");
        }
    }
}
