using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static class Keepsake
    {
        public const string Tag = "nightrun.keepsake";
        private const string NotForResale = "NOT_FOR_RESALE";

        public static void Mark(GameItem item)
        {
            if (item == null) return;
            item.EnableTag(Tag, true);
            item.EnableTag(NotForResale, true);
        }

        public static void Unmark(GameItem item)
        {
            if (item == null) return;
            item.DisableTag(Tag, true);
            item.DisableTag(NotForResale, true);
        }

        public static bool Is(GameItem item) { return item != null && item.IsTag(Tag); }


        public static bool Keeps(GameItem item) { return item != null && (Is(item) || ModRegistry.Keeps(item)); }


        public static HashSet<GameItem> WithAttached(IEnumerable<GameItem> items)
        {
            var set = new HashSet<GameItem>();
            foreach (GameItem item in items)
            {
                if (set.Contains(item) || !Keeps(item)) continue;
                foreach (GameItem g in GameBridge.SelfAndKids(item, "倒下不丢的东西")) if (g != null) set.Add(g);
            }
            return set;
        }

    }
}
