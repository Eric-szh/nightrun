using System;
using System.Collections.Generic;

namespace NightRun
{

    internal enum BodySpot { None, Pack, PocketBox, Pocket }

    internal static partial class GameBridge
    {








        internal static BodySpot PutOnBody(GameItem item, Func<int, bool> took = null, Action<BodySpot, Action> run = null)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || item == null) return BodySpot.None;
            if (run == null) run = (spot, put) => put();
            foreach (BodyPlace p in BodyPlaces(e, item))
            {
                if (p.Pocket != null)
                {
                    run(p.Spot, () => p.Pocket.TryAcceptAll(item));
                    if (p.Pocket.childItem == item) return p.Spot;
                    continue;
                }
                int left = 1;
                run(p.Spot, () => left = GraphUtils.TryAcceptAll(p.Box, item, -1));
                if (took != null ? took(left) : left <= 0) return p.Spot;
            }
            return BodySpot.None;
        }


        internal static bool BodyHasRoomFor(GameItem item)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || item == null) return false;
            foreach (BodyPlace p in BodyPlaces(e, item))
                if (p.Pocket != null ? GraphUtils.CanAccept(p.Pocket, item) : GraphUtils.CanAccept(p.Box, item)) return true;
            return false;
        }


        private struct BodyPlace
        {
            public BodySpot Spot;
            public GameItem Box;
            public GameSlotInventory Pocket;
        }


        private static List<BodyPlace> BodyPlaces(EmporiumEntry e, GameItem item)
        {
            var list = new List<BodyPlace>();
            var pockets = new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight };
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null && pack != item) list.Add(new BodyPlace { Spot = BodySpot.Pack, Box = pack });

            if (!BackpackRefuses(item))
                foreach (GameSlotInventory pocket in pockets)
                {
                    GameItem box = pocket != null ? pocket.childItem : null;
                    if (box != null && box != item && IsStorageBox(box)) list.Add(new BodyPlace { Spot = BodySpot.PocketBox, Box = box });
                }
            foreach (GameSlotInventory pocket in pockets)
                if (pocket != null && pocket.childItem == null) list.Add(new BodyPlace { Spot = BodySpot.Pocket, Pocket = pocket });
            return list;
        }





        private static bool IsStorageBox(GameItem box)
        {
            if (!box.IsTag("CONTAINER_TAG") || box.IsGameItemType("MACHINE") || ItemPlaces.LockedShut(box)) return false;
            return box.IsTag("BACKPACK_TAG") || box.IsTag("POUCH_TAG") || box.IsTag("LOCKED_CONTAINER_TAG")
                || box.IsGameItemType("STORAGE") || box.IsGameItemType("DOCUMENT");
        }


        internal static string BodyName(BodySpot spot)
        {
            return spot == BodySpot.Pack ? "背包" : spot == BodySpot.PocketBox ? "口袋里的容器" : spot == BodySpot.Pocket ? "口袋" : "";
        }
    }
}
