using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public enum Spot { Nowhere, LeftHand, RightHand, Armor1, Armor2, Vest, Utility, Backpack, Pocket1, Pocket2, Ground, Extra }


    public enum Pool
    {
        Vanilla, VanillaDeep, VanillaDeepOrFail,
        OwnedVest, Vest, Gear, GearDeep, Trash, TrashDeep, Stashed, StashedDeep, Extra, ExtraDeep, GroundDeep, Shop, ShopDeep, ShopFind
    }


    public struct From
    {
        public readonly Pool Pool;
        public readonly bool SkipSeen;
        public From(Pool pool, bool skipSeen) { Pool = pool; SkipSeen = skipSeen; }
    }

    public enum LockedIn { Counts, No }

    public enum Under { Any, NotInGun, NoGunAbove, NotInKnife, NotInGear, NotInGearOrMachine }
    public enum Order { LockFirst, UnderFirst }

    public enum Owned { Any, VanillaVest, VanillaVestGear, Mine }

    public enum Missing { Null, Empty, AllIn }
    public enum Fault { Throw, Yes, No }


    public enum PlaceNo { Counts, NotMine, WrongSpot, Locked, Mounted, NotOwned }


    public sealed class PlaceRule
    {
        public readonly string Name;
        public readonly IReadOnlyList<From> From;
        public readonly IReadOnlyList<Spot> Spots;
        public readonly LockedIn Locked;
        public readonly Under Under;
        public readonly Order Order;
        public readonly Owned Owned;
        public readonly Missing Missing;
        public readonly Fault Fault;
        public readonly string Basis;

        public PlaceRule(string name, IReadOnlyList<From> from, IReadOnlyList<Spot> spots, LockedIn locked, Under under, Order order, Owned owned, Missing missing, Fault fault, string basis)
        {
            Name = name; From = from; Spots = spots; Locked = locked; Under = under; Order = order; Owned = owned; Missing = missing; Fault = fault; Basis = basis;
        }

#if !NR_RELEASE

        public PlaceRule DevWith(string column, object value)
        {
            return new PlaceRule(Name, column == "From" ? (IReadOnlyList<From>)value : From, column == "Spots" ? (IReadOnlyList<Spot>)value : Spots, column == "Locked" ? (LockedIn)value : Locked,
                column == "Under" ? (Under)value : Under, column == "Order" ? (Order)value : Order, column == "Owned" ? (Owned)value : Owned, Missing, Fault, Basis);
        }
#endif
    }






    public static class PlaceRules
    {
        private static readonly From[] One = new From[0];
        private static readonly Spot[] Anywhere = null;
        private static readonly Spot[] Body = { Spot.LeftHand, Spot.RightHand, Spot.Armor1, Spot.Armor2, Spot.Vest, Spot.Utility, Spot.Backpack, Spot.Pocket1, Spot.Pocket2 };
        private static readonly Spot[] BodyGround = { Spot.LeftHand, Spot.RightHand, Spot.Armor1, Spot.Armor2, Spot.Vest, Spot.Utility, Spot.Backpack, Spot.Pocket1, Spot.Pocket2, Spot.Ground };
        private static readonly Spot[] BodyExtra = { Spot.LeftHand, Spot.RightHand, Spot.Armor1, Spot.Armor2, Spot.Vest, Spot.Utility, Spot.Backpack, Spot.Pocket1, Spot.Pocket2, Spot.Extra };
        private static readonly Spot[] BodyGroundExtra = { Spot.LeftHand, Spot.RightHand, Spot.Armor1, Spot.Armor2, Spot.Vest, Spot.Utility, Spot.Backpack, Spot.Pocket1, Spot.Pocket2, Spot.Extra, Spot.Ground };
        private static readonly Spot[] Packed = { Spot.Vest, Spot.Backpack, Spot.Pocket1, Spot.Pocket2, Spot.Extra };
        private static readonly Spot[] GroundOnly = { Spot.Ground };
        private static readonly Spot[] NotOnBody = { Spot.Nowhere, Spot.Ground };
        private static readonly Spot[] AtHandGround = { Spot.LeftHand, Spot.RightHand, Spot.Utility, Spot.Vest, Spot.Backpack, Spot.Pocket1, Spot.Pocket2, Spot.Extra, Spot.Ground };

        private static From Keep(Pool p) { return new From(p, false); }
        private static From Skip(Pool p) { return new From(p, true); }




        public static readonly PlaceRule GunShown = new PlaceRule("GunShown", One, Body, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.No, "手册 2726");

        public static readonly PlaceRule MagRefund = new PlaceRule("MagRefund", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.No, "现状");

        public static readonly PlaceRule GunOnBoard = new PlaceRule("GunOnBoard", One, BodyGround, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Yes, "现状");

        public static readonly PlaceRule GunCareBack = new PlaceRule("GunCareBack", One, BodyGroundExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Yes, "现状");

        public static readonly PlaceRule CareRedraw = new PlaceRule("CareRedraw", One, Body, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 2726：结算窗口、路线图只列身上的枪");
        public static readonly PlaceRule CareRedrawBoard = new PlaceRule("CareRedrawBoard", One, BodyGround, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "目标板列枪认地面，重画也认");

        public static readonly PlaceRule RoundsTopUp = new PlaceRule("RoundsTopUp", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule ShelfIn = new PlaceRule("ShelfIn", One, Packed, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule ShelfKeep = new PlaceRule("ShelfKeep", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule PresetFromStore = new PlaceRule("PresetFromStore", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule CleanOnBody = new PlaceRule("CleanOnBody", One, Body, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule CleanAnywhere = new PlaceRule("CleanAnywhere", One, BodyGround, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule CasePageBack = new PlaceRule("CasePageBack", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule ShelfSweep = new PlaceRule("ShelfSweep", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule CellTakenOut = new PlaceRule("CellTakenOut", One, Anywhere, LockedIn.Counts, Under.NotInGun, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule NotLocked = new PlaceRule("NotLocked", One, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule NotLockedMain = new PlaceRule("NotLockedMain", One, Anywhere, LockedIn.No, Under.NotInGear, Order.UnderFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule ShockSlotFree = new PlaceRule("ShockSlotFree", One, Anywhere, LockedIn.Counts, Under.NotInKnife, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule ReleaseQuiet = new PlaceRule("ReleaseQuiet", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule PresetDone = new PlaceRule("PresetDone", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule RescueHolder = new PlaceRule("RescueHolder", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 3539");

        public static readonly PlaceRule GoodsInside = new PlaceRule("GoodsInside", One, BodyGroundExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 3539");

        public static readonly PlaceRule Stealable = new PlaceRule("Stealable", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.VanillaVestGear, Missing.AllIn, Fault.Throw, "看板 593");

        public static readonly PlaceRule GiveOne = new PlaceRule("GiveOne", One, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.VanillaVestGear, Missing.AllIn, Fault.Throw, "现状");

        public static readonly PlaceRule CutPick = new PlaceRule("CutPick", One, BodyGroundExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 152");

        public static readonly PlaceRule PackGone = new PlaceRule("PackGone", One, BodyGroundExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule CasingUse = new PlaceRule("CasingUse", One, BodyExtra, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 457");

        public static readonly PlaceRule DoubleUse = new PlaceRule("DoubleUse", One, BodyGroundExtra, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 7.3，规格 1264 甲");

        public static readonly PlaceRule LaserUse = new PlaceRule("LaserUse", One, BodyExtra, LockedIn.No, Under.NoGunAbove, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 7.11 激光点，看板 456");

        public static readonly PlaceRule ReturnSpot = new PlaceRule("ReturnSpot", One, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 597");

        public static readonly PlaceRule ShelfOnGround = new PlaceRule("ShelfOnGround", One, GroundOnly, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 586");

        public static readonly PlaceRule OwnerOnGround = new PlaceRule("OwnerOnGround", One, GroundOnly, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule AmmoNext = new PlaceRule("AmmoNext", One, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.VanillaVest, Missing.AllIn, Fault.Throw, "看板 1637");

        public static readonly PlaceRule DangerStill = new PlaceRule("DangerStill", One, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.VanillaVest, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule FoundNow = new PlaceRule("FoundNow", One, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.VanillaVest, Missing.AllIn, Fault.Throw, "看板 001、902");



        private static readonly From[] FromOwned = { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.OwnedVest) };
        private static readonly From[] FromOwnedGear = { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.OwnedVest), Keep(Pool.Gear) };
        private static readonly From[] FromCarried = { Skip(Pool.GearDeep), Skip(Pool.VanillaDeep), Skip(Pool.ExtraDeep) };


        public static readonly PlaceRule KitAtDoor = new PlaceRule("KitAtDoor", FromOwned, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Null, Fault.Throw, "看板 001、902");

        public static readonly PlaceRule StartSet = new PlaceRule("StartSet", FromOwnedGear, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Null, Fault.Throw, "看板 552");

        public static readonly PlaceRule LooseNow = new PlaceRule("LooseNow", FromOwned, Anywhere, LockedIn.No, Under.NotInGear, Order.UnderFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 552");

        public static readonly PlaceRule Bottles = new PlaceRule("Bottles", FromOwned, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Null, Fault.Throw, "现状");

        public static readonly PlaceRule Fabric = new PlaceRule("Fabric", FromOwned, Anywhere, LockedIn.No, Under.NotInKnife, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 7.8 战斗中修衬垫；装在刀上的是改装，和线缆一样不拆（看板 711）");

        public static readonly PlaceRule KeyCard = new PlaceRule("KeyCard", FromOwned, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule Grenade25 = new PlaceRule("Grenade25", FromOwned, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule RubbleTool = new PlaceRule("RubbleTool", FromOwned, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule SpareCell = new PlaceRule("SpareCell", FromOwned, Anywhere, LockedIn.No, Under.NotInGun, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 2590");

        public static readonly PlaceRule PartsOnTrip = new PlaceRule("PartsOnTrip", FromOwned, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Mine, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule PartsInStore = new PlaceRule("PartsInStore", new[] { Skip(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.OwnedVest), Skip(Pool.ShopFind) }, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Mine, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule Casings = new PlaceRule("Casings", FromOwned, BodyExtra, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 457");

        public static readonly PlaceRule Tool = new PlaceRule("Tool", FromOwnedGear, Anywhere, LockedIn.No, Under.NotInKnife, Order.UnderFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 711、1054");

        public static readonly PlaceRule ClimbLight = new PlaceRule("ClimbLight", FromOwnedGear, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule LaserPens = new PlaceRule("LaserPens", FromOwned, BodyExtra, LockedIn.No, Under.NoGunAbove, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 7.11 激光点，看板 456");

        public static readonly PlaceRule MissCell = new PlaceRule("MissCell", FromCarried, Anywhere, LockedIn.No, Under.NotInGun, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 352");

        public static readonly PlaceRule MissAmmo = new PlaceRule("MissAmmo", FromCarried, Anywhere, LockedIn.No, Under.NotInGear, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule MissOther = new PlaceRule("MissOther", FromCarried, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static readonly PlaceRule AnyGear = new PlaceRule("AnyGear", FromCarried, Anywhere, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 001");

        public static HashSet<T> InsideOthers<T>(IEnumerable<T> items, Func<T, bool> backpack, Func<T, IEnumerable<T>> below)
        {
            return new HashSet<T>(items.Where(x => !backpack(x)).SelectMany(below));
        }





        public static HashSet<T> PresetInner<T>(IEnumerable<T> all, Func<T, bool> backpack, Func<T, IEnumerable<T>> below, IEnumerable<T> vest)
        {
            HashSet<T> inner = InsideOthers(all, backpack, below);
            inner.ExceptWith(vest.Except(InsideOthers(vest, backpack, below)));
            return inner;
        }


        public static readonly PlaceRule PresetSave = new PlaceRule("PresetSave", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.Gear), Skip(Pool.Vest) }, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule CaseOwned = new PlaceRule("CaseOwned", FromCarried, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 314");

        public static readonly PlaceRule Scanners = new PlaceRule("Scanners", FromOwned, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Null, Fault.Throw, "现状");

        public static readonly PlaceRule StorageBay = new PlaceRule("StorageBay", FromOwned, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule ScarfEver = new PlaceRule("ScarfEver", new[] { Keep(Pool.ShopDeep), Keep(Pool.VanillaDeep), Skip(Pool.ExtraDeep), Keep(Pool.GroundDeep), Keep(Pool.GearDeep) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule MentorPapers = new PlaceRule("MentorPapers", new[] { Skip(Pool.ShopDeep), Skip(Pool.VanillaDeep), Skip(Pool.ExtraDeep), Skip(Pool.GroundDeep), Skip(Pool.GearDeep) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 1.1");

        public static readonly PlaceRule LiningScan = new PlaceRule("LiningScan", FromOwnedGear, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule Premium = new PlaceRule("Premium", FromOwnedGear, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Null, Fault.Throw, "手册 3537");

        public static readonly PlaceRule LoseAll = new PlaceRule("LoseAll", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.Vest), Keep(Pool.Gear), Skip(Pool.Trash) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Null, Fault.Throw, "手册 3538");

        public static readonly PlaceRule KeepsakeRoots = new PlaceRule("KeepsakeRoots", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Keep(Pool.Gear), Keep(Pool.Trash), Keep(Pool.Stashed) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 143");

        public static readonly PlaceRule KeepsakeOnGround = new PlaceRule("KeepsakeOnGround", new[] { Keep(Pool.GroundDeep), Skip(Pool.StashedDeep), Skip(Pool.Trash) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 143");

        public static readonly PlaceRule GatePass = new PlaceRule("GatePass", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.StashedDeep), Skip(Pool.GearDeep), Skip(Pool.TrashDeep) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 1030：带不出这一趟");

        public static readonly PlaceRule KitHeld = new PlaceRule("KitHeld", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.GearDeep) }, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 3540：身上还带着");

        public static readonly PlaceRule AllyPacks = new PlaceRule("AllyPacks", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.GearDeep) }, BodyGroundExtra, LockedIn.No, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "需求单 1174 口子 9");

        public static readonly PlaceRule AuthorItems = new PlaceRule("AuthorItems", FromOwnedGear, AtHandGround, LockedIn.No, Under.NotInGear, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 1441");

        public static readonly PlaceRule ToyHeld = new PlaceRule("ToyHeld", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.GearDeep) }, BodyGroundExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 7.3，规格 1264 甲");

        public static readonly PlaceRule HonedOut = new PlaceRule("HonedOut", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.GearDeep) }, BodyExtra, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "手册 3763：磨了没带出门的一直留着");

        public static readonly PlaceRule Machines = new PlaceRule("Machines", new[] { Skip(Pool.GearDeep), Skip(Pool.VanillaDeep), Skip(Pool.ExtraDeep), Skip(Pool.StashedDeep) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "看板 081");

        public static readonly PlaceRule ShelfBaseline = new PlaceRule("ShelfBaseline", new[] { Keep(Pool.VanillaDeepOrFail), Skip(Pool.ExtraDeep), Skip(Pool.Vest), Keep(Pool.Gear) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule DataRecItems = new PlaceRule("DataRecItems", new[] { Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Skip(Pool.Gear) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule FateOutside = new PlaceRule("FateOutside", new[] { Keep(Pool.Vanilla), Keep(Pool.Extra) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule LoadFix = new PlaceRule("LoadFix", new[] { Keep(Pool.Shop), Keep(Pool.Vanilla), Skip(Pool.ExtraDeep) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule ArmOwned = new PlaceRule("ArmOwned", new[] { Keep(Pool.Shop), Keep(Pool.Vanilla), Skip(Pool.ExtraDeep), Keep(Pool.GearDeep) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "现状");

        public static readonly PlaceRule SpareMaterial = new PlaceRule("SpareMaterial", new[] { Keep(Pool.Shop) }, NotOnBody, LockedIn.No, Under.NotInGearOrMachine, Order.LockFirst, Owned.Mine, Missing.Empty, Fault.Throw, "规格 1565");

        public static readonly PlaceRule MaterialHeld = new PlaceRule("MaterialHeld", new[] { Skip(Pool.GearDeep), Skip(Pool.ExtraDeep), Skip(Pool.Vest) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Empty, Fault.Throw, "规格 1565");

        public static readonly PlaceRule DevList = new PlaceRule("DevList", new[] { Keep(Pool.Vanilla) }, Anywhere, LockedIn.Counts, Under.Any, Order.LockFirst, Owned.Any, Missing.Null, Fault.Throw, "现状");
    }
}
