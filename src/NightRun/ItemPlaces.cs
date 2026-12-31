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


        internal static List<GameItem> Stored() { return new Facts("储物格里的").Vest(); }


        internal sealed class Look
        {
            private readonly Facts _facts = new Facts("身上有什么");
            internal Spot Find(GameItem item) { return PlaceQuery<GameItem>.Find(item, _facts); }

            internal string Grid(GameItem item) { return _facts.Others.NameOf(item); }
        }




        private sealed class OtherGrids
        {
            private readonly List<KeyValuePair<string, object>> _all = ModRegistry.Grids();

            internal bool Has(GameInventory grid) { return _all.Exists(g => ReferenceEquals(g.Value, grid)); }


            internal string NameOf(GameItem item)
            {
                for (GameItem at = item; _all.Count > 0 && at != null && at.parentInventory != null; at = at.parentInventory.GetParentItem())
                    foreach (KeyValuePair<string, object> g in _all) if (ReferenceEquals(g.Value, at.parentInventory)) return g.Key;
                return "";
            }


            internal IEnumerable<GameInventory> Worn()
            {
                if (_all.Count == 0) return Enumerable.Empty<GameInventory>();
                List<GameItem> gear = GearWindow.Items();
                return _all.Select(g => (GameInventory)g.Value).Where(g => gear.Contains(Top(g.GetParentItem())));
            }
        }


        private sealed class Facts : IPlaceFacts<GameItem>
        {
            private readonly string _kids;
            private OtherGrids _others;
            internal OtherGrids Others { get { return _others ?? (_others = new OtherGrids()); } }
            public Facts(string kids) { _kids = kids; }

            private static EmporiumEntry Entry { get { return EmporiumEntry.Instance; } }

            public GameItem Gear(int slot) { return GearWindow.ItemIn(slot); }

            private static IEnumerable<GameInventory> OwnGrids()
            {
                return GearWindow.ArmorItems().Where(GearWindow.HasMedGrid).SelectMany(vest => GraphUtils.FindAllChildrenType<GameInventory>(vest, g => g.GetParentItem() == vest, g => false));
            }

            public List<GameItem> Vest()
            {
                return OwnGrids().Concat(Others.Worn()).SelectMany(g => g.childItems).SelectMany(it => GameBridge.SelfAndKids(it, "储物格里的")).Distinct().ToList();
            }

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
            public bool Stored(GameItem item) { return GearWindow.HasMedGrid(Parent(item)) || Others.Has(item.parentInventory); }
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
