using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using NightRun.Rules;

namespace NightRun
{




    internal static class ItemPlaces
    {
        internal static bool Is(PlaceRule ask, GameItem item) { return Ask(ask).Is(item); }


        internal static List<GameItem> List(PlaceRule ask) { return Ask(ask).List(); }


        internal static PlaceQuery<GameItem> Ask(PlaceRule ask, string kids = "身上有什么") { return new PlaceQuery<GameItem>(ask, new Facts(kids)); }

        internal static PlaceNo Why(PlaceRule ask, GameItem item) { return Ask(ask).Why(item); }

        internal static Spot Find(GameItem item) { return PlaceQuery<GameItem>.Find(item, new Facts("身上有什么")); }


        internal static GameItem Holder(GameItem item) { return item != null ? new Facts("身上有什么").Parent(item) : null; }


        internal static GameItem Top(GameItem item)
        {
            var f = new Facts("身上有什么");
            GameItem top = item;
            for (int i = 0; top != null && i < 16; i++)
            {
                GameItem up;
                try { up = f.Parent(top); } catch (System.Exception) { break; }
                if (up == null) break;
                top = up;
            }
            return top;
        }

        internal static bool ReachesHome(GameItem item) { return PlaceQuery<GameItem>.ReachesHome(item, new Facts("身上有什么")); }









        internal static bool LockedShut(GameItem box)
        {
            if (box == null) return false;

            try { if (AmmoBoxHelper.IsAmmoBox(box)) return false; }
            catch (Exception) { }
            try
            {
                if (box.IsTag("LOCKED_CONTAINER_TAG"))
                {
                    TagState t = box.GetTagReadonly("LOCK_STATUS");


                    PixelWindow cw = box.contentWindow;
                    if (t != null && t.GetBool() && (cw == null || cw.isLocked)) return true;
                }
            }
            catch (Exception) { }
            try
            {
                PixelWindow w = box.contentWindow;
                if (w != null && w.isLocked && box.IsTag("LOCK_TYPE")) return true;
            }
            catch (Exception) { }
            return false;
        }





        internal static List<GameSlotInventory> ExtraSlots()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourWindow == null) return new List<GameSlotInventory>();
            return GraphUtils.FindAllChildrenType<GameSlotInventory>(e.afterhourWindow,
                s => s != e.afterhourPocketSlotInvLeft && s != e.afterhourPocketSlotInvRight && s != e.afterhourPocketSlotInvBackpack && s.GetParentItem() == null,
                s => false);
        }


        internal static bool ExtraSlot(GameInventory slot) { return ExtraSlots().Any(s => slot == (GameInventory)s); }


        internal static List<GameItem> GroundTops()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return e != null && e.afterhourInventory != null && e.afterhourInventory.childItems != null ? new List<GameItem>(e.afterhourInventory.childItems) : new List<GameItem>();
        }


        private sealed class Facts : IPlaceFacts<GameItem>
        {
            private readonly string _kids;
            public Facts(string kids) { _kids = kids; }

            private static EmporiumEntry Entry { get { return EmporiumEntry.Instance; } }

            public GameItem Gear(int slot) { return GearWindow.ItemIn(slot); }
            public List<GameItem> Vest() { return GearWindow.StoredItems(); }

            public GameItem Slot(Spot slot)
            {
                if (Entry == null) return null;
                GameSlotInventory s = slot == Spot.Backpack ? Entry.afterhourPocketSlotInvBackpack : slot == Spot.Pocket1 ? Entry.afterhourPocketSlotInvLeft : Entry.afterhourPocketSlotInvRight;
                return s != null ? s.childItem : null;
            }

            public List<GameItem> Extra() { return ExtraSlots().Where(s => s != null && s.childItem != null).Select(s => s.childItem).ToList(); }

            public List<GameItem> GroundTops() { return ItemPlaces.GroundTops(); }

            public List<GameItem> Vanilla() { return Entry != null ? Entry.GetAllAfterhourOwnedItems() : null; }
            public GameItem Trash() { return TrashWindow.Item; }
            public List<GameItem> Stashed() { return RunSession.GroundStashedTops(); }
            public List<GameItem> Shop() { return Entry != null ? Entry.GetAllItems() : null; }
            public List<GameItem> ShopFind() { return PlayerStore.Instance != null ? PlayerStore.Instance.FindAllItem(true) : null; }

            public GameItem Parent(GameItem item) { return item.parentInventory != null ? item.parentInventory.GetParentItem() : null; }
            public List<GameItem> Below(GameItem item) { return item.FindAllChildItems(); }
            public List<GameItem> Kids(GameItem item) { return GameBridge.Kids(item, _kids); }
            public List<GameItem> StashedKids(GameItem item) { return GameBridge.Kids(item, "房间地面存着的"); }

            public bool Locked(GameItem box) { return LockedShut(box); }
            public bool Gun(GameItem item) { return GameBridge.IsGunItem(item); }
            public bool Shock(GameItem item) { return ShockSlots.IsShockId(item.identifier); }
            public bool Knife(GameItem item) { return KnifeSlots.IsKnife(item); }
            public bool Equipment(GameItem item) { return GameBridge.CanEquip(item) || GameBridge.IsGunItem(item) || item.IsTag("WEAPON_MOD_TAG"); }
            public bool MedGrid(GameItem item) { return GearWindow.HasMedGrid(item); }
            public bool Machine(GameItem item) { return item.IsGameItemType("MACHINE") || item.IsTag("FILTER_CONTAINER_TAG"); }
            public bool Mine(GameItem item) { return GeneralHelper.IsItemOwned(item); }

            public bool Dead(GameItem item)
            {
                GameItemElement el = item as GameItemElement;
                return el != null && el.IsDestroyed();
            }

            public bool Loose(GameItem item) { return item.parentInventory == null; }
            public bool OnGroundGrid(GameItem item) { return Entry != null && Entry.afterhourInventory != null && (object)item.parentInventory == (object)Entry.afterhourInventory; }


            public void Caught(PlaceRule ask, Exception e)
            {
                ProbeLog.Try(ask.Fault == Fault.Yes ? "看枪还在不在" : "看枪在不在身上", () => ExceptionDispatchInfo.Capture(e).Throw());
            }
        }
    }
}
