using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public interface IPlaceFacts<T> where T : class
    {

        T Gear(int slot);

        List<T> Vest();

        T Slot(Spot slot);

        List<T> Extra();

        List<T> GroundTops();

        List<T> Vanilla();
        T Trash();

        List<T> Stashed();
        List<T> Shop();
        List<T> ShopFind();

        T Parent(T item);

        List<T> Below(T item);

        List<T> Kids(T item);

        List<T> StashedKids(T item);
        bool Locked(T box);
        bool Gun(T item);
        bool Shock(T item);
        bool Knife(T item);

        bool Equipment(T item);

        bool Stored(T item);

        bool Machine(T item);
        bool Mine(T item);
        bool Dead(T item);

        bool Loose(T item);

        bool OnGroundGrid(T item);

        void Caught(PlaceRule ask, Exception e);
    }





    public sealed class PlaceQuery<T> where T : class
    {
        private const int GearSlots = 6, FirstArmor = 2, FirstUtility = 4, ClimbMax = 12, HomeClimbMax = 32;

        private readonly PlaceRule _rule;
        private readonly IPlaceFacts<T> _facts;
        private bool _read;
        private List<T> _vanilla;
        private HashSet<T> _owned;

        public PlaceQuery(PlaceRule rule, IPlaceFacts<T> facts) { _rule = rule; _facts = facts; }




        public bool Is(T item) { return Why(item) == PlaceNo.Counts; }


        public PlaceNo Why(T item)
        {
            if (item == null) return PlaceNo.WrongSpot;
            if (_rule.Fault == Fault.Throw) return Judge(item);
            try { return Judge(item); }
            catch (Exception e)
            {
                _facts.Caught(_rule, e);
                return _rule.Fault == Fault.Yes ? PlaceNo.Counts : PlaceNo.WrongSpot;
            }
        }

        private PlaceNo Judge(T item)
        {
            if (_rule.Owned == Owned.Mine && !_facts.Mine(item)) return PlaceNo.NotMine;
            if (_rule.Spots != null && !InSpots(item)) return PlaceNo.WrongSpot;
            if (_rule.Order == Order.LockFirst)
            {
                if (_rule.Locked == LockedIn.No && BehindLock(item)) return PlaceNo.Locked;
                if (Mounted(item)) return PlaceNo.Mounted;
            }
            else
            {
                if (Mounted(item)) return PlaceNo.Mounted;
                if (_rule.Locked == LockedIn.No && BehindLock(item)) return PlaceNo.Locked;
            }
            return InOwned(item) ? PlaceNo.Counts : PlaceNo.NotOwned;
        }


        public List<T> List(Func<T, bool> want = null)
        {
            IEnumerable<T> all = Gather();
            return all != null ? Judged(all, want).ToList() : null;
        }


        public T First(Func<T, bool> want = null)
        {
            IEnumerable<T> all = Gather();
            return all != null ? Judged(all, want).FirstOrDefault() : null;
        }

        private IEnumerable<T> Judged(IEnumerable<T> all, Func<T, bool> want)
        {
            foreach (T item in all) if ((want == null || want(item)) && Is(item)) yield return item;
        }


        public IEnumerable<T> Gather()
        {
            return _rule.Missing == Missing.Null && Vanilla() == null ? null : Pulled();
        }

        private IEnumerable<T> Pulled()
        {
            var seen = new HashSet<T>();
            foreach (From from in _rule.From)
                foreach (T item in Pull(from.Pool))
                    if (item != null && (seen.Add(item) || !from.SkipSeen)) yield return item;
        }

        private IEnumerable<T> Pull(Pool pool)
        {
            switch (pool)
            {
                case Pool.Vanilla: return Vanilla() ?? Enumerable.Empty<T>();
                case Pool.VanillaDeep: return Deep(Vanilla(), _facts.Kids);
                case Pool.VanillaDeepOrFail: return Deep(Vanilla(), _facts.Below);
                case Pool.OwnedVest: return Vanilla() != null ? _facts.Vest() : Enumerable.Empty<T>();
                case Pool.Vest: return _facts.Vest();
                case Pool.Gear: return Gear(GearSlots);
                case Pool.GearDeep: return Deep(Gear(GearSlots), _facts.Kids);
                case Pool.Trash: return new[] { _facts.Trash() };
                case Pool.TrashDeep: return Deep(new List<T> { _facts.Trash() }, _facts.Kids);
                case Pool.Stashed: return _facts.Stashed();
                case Pool.StashedDeep: return Deep(_facts.Stashed(), _facts.StashedKids);
                case Pool.Extra: return _facts.Extra();
                case Pool.ExtraDeep: return Deep(_facts.Extra(), _facts.Kids);
                case Pool.GroundDeep: return Deep(_facts.GroundTops(), _facts.Kids);
                case Pool.Shop: return _facts.Shop() ?? Enumerable.Empty<T>();
                case Pool.ShopDeep: return Deep(_facts.Shop(), _facts.Kids);
                case Pool.ShopFind: return _facts.ShopFind() ?? Enumerable.Empty<T>();
                default: throw new ArgumentOutOfRangeException(nameof(pool), pool, "没写怎么取");
            }
        }

        private List<T> Gear(int slots)
        {
            var list = new List<T>();
            for (int i = 0; i < slots; i++) list.Add(_facts.Gear(i));
            return list;
        }

        private static IEnumerable<T> Deep(List<T> tops, Func<T, List<T>> below)
        {
            if (tops == null) yield break;
            foreach (T top in tops)
            {
                if (top == null) continue;
                yield return top;
                foreach (T item in below(top)) yield return item;
            }
        }

        private List<T> Vanilla()
        {
            if (!_read) { _vanilla = _facts.Vanilla(); _read = true; }
            return _vanilla;
        }

        private bool InOwned(T item)
        {
            if (_rule.Owned == Owned.Any || _rule.Owned == Owned.Mine) return true;
            if (Vanilla() == null && _rule.Missing == Missing.AllIn) return true;
            if (_owned == null)
            {
                _owned = new HashSet<T>(Vanilla() ?? new List<T>());
                if (Vanilla() != null) _owned.UnionWith(Deep(_facts.Extra(), _facts.Kids));
                if (Vanilla() != null) _owned.UnionWith(_facts.Vest());
            }
            return _owned.Contains(item) || _rule.Owned == Owned.VanillaVestGear && InGear(item);
        }

        private bool InGear(T item)
        {
            for (int i = 0; i < GearSlots; i++) if (_facts.Gear(i) == item) return true;
            return false;
        }



        private bool InSpots(T item)
        {
            return _rule.Spots.Contains(Find(item, _facts)) || _rule.Spots.Contains(Spot.Extra) && _facts.Extra().Any(top => Inside(top, item, _facts));
        }


        public static Spot Find(T item, IPlaceFacts<T> facts)
        {
            if (item == null) return Spot.Nowhere;
            for (int i = 0; i < GearSlots; i++)
                if (facts.Gear(i) == item)
                    return i == 0 ? Spot.LeftHand : i < FirstArmor ? Spot.RightHand : i == FirstArmor ? Spot.Armor1 : i < FirstUtility ? Spot.Armor2 : Spot.Utility;
            if (facts.Vest().Contains(item)) return Spot.Vest;
            if (Inside(facts.Slot(Spot.Backpack), item, facts)) return Spot.Backpack;
            if (Inside(facts.Slot(Spot.Pocket1), item, facts)) return Spot.Pocket1;
            if (Inside(facts.Slot(Spot.Pocket2), item, facts)) return Spot.Pocket2;
            return facts.GroundTops().Any(top => Inside(top, item, facts)) ? Spot.Ground : Spot.Nowhere;
        }


        private static bool Inside(T top, T item, IPlaceFacts<T> facts)
        {
            return top != null && (top == item || facts.Below(top).Contains(item));
        }




        private IEnumerable<T> Above(T item)
        {
            T up = _facts.Parent(item);
            for (int i = 0; up != null && i < ClimbMax; i++, up = _facts.Parent(up)) yield return up;
        }

        private bool BehindLock(T item) { return Above(item).Any(_facts.Locked); }

        private bool Mounted(T item)
        {
            switch (_rule.Under)
            {
                case Under.Any: return false;
                case Under.NotInGun: return Above(item).Take(1).Any(up => _facts.Gun(up) || _facts.Shock(up));
                case Under.NotInKnife: return Above(item).Take(1).Any(_facts.Knife);
                case Under.NoGunAbove: return Above(item).Any(_facts.Gun);
                case Under.NotInGear: return Fitted(item);
                case Under.NotInGearOrMachine: return Above(item).Any(_facts.Machine) || Fitted(item);
                default: throw new ArgumentOutOfRangeException(nameof(_rule.Under), _rule.Under, "没写怎么判");
            }
        }


        private bool Fitted(T item)
        {
            T on = item;
            foreach (T up in Above(item))
            {
                if (_facts.Equipment(up) && !_facts.Stored(on)) return true;
                on = up;
            }
            return false;
        }





        public static bool ReachesHome(T item, IPlaceFacts<T> facts)
        {
            if (item == null || facts.Dead(item)) return false;
            T top = item;
            for (int i = 0; i < HomeClimbMax; i++)
            {
                T up = facts.Parent(top);
                if (up == null) break;
                top = up;
            }
            return !facts.Loose(top) && !facts.OnGroundGrid(top);
        }
    }
}
