using System;
using System.Collections.Generic;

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


        public static HashSet<GameItem> WithAttached(IEnumerable<GameItem> items)
        {
            var set = new HashSet<GameItem>();
            foreach (GameItem item in items)
            {
                if (!Is(item)) continue;
                foreach (GameItem g in GameBridge.SelfAndKids(item, "倒下不丢的东西")) if (g != null) set.Add(g);
            }
            return set;
        }





        public static int SendHome(IEnumerable<GameItem> roots, string why, Action<GameItem> moved = null)
        {
            var found = new List<GameItem>();
            foreach (GameItem root in new List<GameItem>(roots))
            {
                if (root == null) continue;
                foreach (GameItem g in GameBridge.SelfAndKids(root, "倒下不丢的东西"))
                    if (Is(g) && !found.Contains(g)) found.Add(g);
            }
            int n = 0;
            foreach (GameItem item in found)
            {
                string id = item.identifier, name = HomeReturn.NameOf(item), where = null;
                GameInventory from = item.parentInventory;
                HomeReturn.Kind kind = HomeReturn.Kind.Lost;
                try { kind = HomeReturn.SendToStore(item, x => x.parentInventory == from, false, out where); }
                catch (Exception ex) { ProbeLog.Line("!! [倒下不丢] " + id + " 送回店出错：" + ex.GetType().Name + ": " + ex.Message); }
                if (kind == HomeReturn.Kind.Lost) { ProbeLog.Line("!! [倒下不丢] " + id + " 送不回店里（" + why + "）"); continue; }
                HomeReturn.NoteName(name, kind, where);
                ProbeLog.Line("[倒下不丢] " + why + "：" + id + " 送回 " + where);
                if (moved != null) moved(item);
                n++;
            }
            return n;
        }
    }
}
