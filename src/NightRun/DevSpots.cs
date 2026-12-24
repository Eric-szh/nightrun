#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static class DevSpots
    {

        internal static int WhereSlot(GameItem it)
        {
            switch (ItemPlaces.Find(it))
            {
                case Spot.LeftHand: return 0;
                case Spot.RightHand: return 1;
                case Spot.Armor1:
                case Spot.Armor2:
                case Spot.Vest: return 2;
                case Spot.Backpack: return 3;
                case Spot.Pocket1: return 4;
                case Spot.Pocket2: return 5;
                case Spot.Ground: return 6;
                case Spot.Utility: return 7;
                default: return -1;
            }
        }

        internal static bool OnGround(GameItem it) { return ItemPlaces.Find(it) == Spot.Ground; }
        internal static bool StillHere(GameItem it) { return ItemPlaces.Find(it) != Spot.Nowhere; }
        internal static bool OnBody(GameItem it) { return StillHere(it) && !OnGround(it); }
        internal static bool InExtraPocket(GameItem it) { return ItemPlaces.Is(PlaceRules.ReturnSpot, it) && !OnBody(it); }
        internal static bool ComesHome(GameItem it) { return ItemPlaces.ReachesHome(it); }
        internal static List<GameSlotInventory> ExtraPockets() { return ItemPlaces.ExtraSlots(); }

        internal static bool LockedShut(GameItem box) { return ItemPlaces.LockedShut(box); }
        internal static bool BehindLock(GameItem it) { return ItemPlaces.Why(PlaceRules.NotLocked, it) == PlaceNo.Locked; }
        internal static bool InsideGear(GameItem it) { return ItemPlaces.Why(PlaceRules.NotLockedMain, it) == PlaceNo.Mounted; }
        internal static bool InGun(GameItem it) { return ItemPlaces.Why(PlaceRules.CellTakenOut, it) == PlaceNo.Mounted; }
        internal static bool InKnife(GameItem it) { return ItemPlaces.Why(PlaceRules.ShockSlotFree, it) == PlaceNo.Mounted; }


        internal static List<GameItem> CarriedOwned() { return ItemPlaces.List(PlaceRules.Bottles); }


        internal static HashSet<GameItem> CarriedNow() { return new HashSet<GameItem>(ItemPlaces.List(PlaceRules.CaseOwned)); }


        internal static int CountCarriedWeapons(out List<string> names)
        {
            names = ItemPlaces.List(PlaceRules.DataRecItems).Where(it => OnBody(it) && (GameBridge.IsGunItem(it) || GameBridge.IsMeleeItem(it)) && !BehindLock(it)
                && !(it.identifier == Abilities.CrowbarId && ItemPlaces.Find(it) == Spot.Utility)).Select(it => it.name).ToList();
            return names.Count;
        }
    }
}
#endif
