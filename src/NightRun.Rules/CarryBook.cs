using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum BookSay
    {
        Looking,
        LockedIn, Unknown, Already, NotHere,
        RoundsIn, ItemIn, FoundSum,
        RoundsOut, ItemOut, RoundsSlotted,
        RoundsMerged, ItemsMerged,
        CellsRebuilt,
        Used, Given, GivenElsewhere, Stolen, StolenElsewhere, BottleOut, Recounted,
        RoundsTaken, RoundsGone, RoundsEmpty, RoundsElsewhere, RoundsMissing, RoundsShort,
        ItemsSettled, RoundsSettled
    }


    public interface ICarryHost<T> where T : class
    {

        bool Count(T item, out ItemKind kind, out int key, out int units);

        int Rounds(T item);

        int RoundsOf(T item, int units);

        List<T> Tree(T item, string word);
        bool IsCell(T item);
        CellCharge Charge(T cell);
        PlaceQuery<T> Ask(PlaceRule rule);

        bool AnyCellGun();

        HeldItem OnHand(int hand);

        bool Hook(T item, ItemKind kind);

        int Units(T item);
        string Id(T item);

        void TakeUnits(T item, int units);

        bool TakeRounds(T item, int rounds, int key);
        void BeforePull(T item);

        T PullOne(T item);
        void Say(BookSay what, T item, int n, int key, string word);
    }





    public sealed partial class CarryBook<T> where T : class
    {
        private readonly Func<Loadout> _trip;
        private readonly Func<Battle> _room;
        private readonly ICarryHost<T> _host;

        private readonly Dictionary<ItemKind, List<T>> _itemStacks = new Dictionary<ItemKind, List<T>>();
        private readonly Dictionary<int, List<T>> _ammoStacks = new Dictionary<int, List<T>>();
        private readonly int[] _itemsAtStart = new int[ItemKinds.Count];
        private readonly Dictionary<int, int> _ammoAtStart = new Dictionary<int, int>();

        private readonly Dictionary<int, string> _ammoIds = new Dictionary<int, string>();

        private readonly List<T> _cellPool = new List<T>();

        private readonly HashSet<T> _cellsAway = new HashSet<T>();


        public Action RoomChanged;
        private void Told() { if (RoomChanged != null) RoomChanged(); }


        public CarryBook(Func<Loadout> trip, Func<Battle> room, ICarryHost<T> host) { _trip = trip; _room = room; _host = host; }




        public int Enter(List<T> items, BookRule how)
        {
            List<T> all = items;
            if (how.Tree)
            {
                all = new List<T>();
                foreach (T item in items) all.AddRange(_host.Tree(item, how.Log));
            }
            int n = EnterAll(all, how);
            if (how.Cells != null && all.Exists(x => x != null && _host.IsCell(x))) Cells(how.Cells);
            return n;
        }

        private int EnterAll(List<T> items, BookRule how)
        {
            PlaceQuery<T> here = _host.Ask(how.Place);
            int hooked = 0, counted = 0, salts = 0;
            foreach (T item in items)
            {
                ItemKind kind;
                int key, units;
                _host.Say(BookSay.Looking, item, 0, -1, null);
                PlaceNo no = here.Why(item);
                if (no == PlaceNo.Locked) { _host.Say(BookSay.LockedIn, item, 0, -1, null); continue; }
                if (!_host.Count(item, out kind, out key, out units)) { _host.Say(BookSay.Unknown, item, 0, -1, null); continue; }
                if (Has(item)) { _host.Say(BookSay.Already, item, 0, -1, null); continue; }
                if (no != PlaceNo.Counts) { _host.Say(BookSay.NotHere, item, 0, -1, null); continue; }
                counted++;
                if (key >= 0)
                {
                    AddRounds(key, units, how.Room);
                    StartRounds(key, units);
                    Stack(_ammoStacks, key).Add(item);
                    _host.Say(BookSay.RoundsIn, item, units, key, null);
                }
                else
                {
                    AddItems(kind, units, how.Room);
                    _itemsAtStart[(int)kind] += units;
                    Stack(_itemStacks, kind).Add(item);
                    if (kind == ItemKind.SmellingSalts) salts++;
                    else if (_host.Hook(item, kind)) hooked++;
                    _host.Say(BookSay.ItemIn, item, units, (int)kind, null);
                }
            }
            if (counted > 0) _host.Say(BookSay.FoundSum, null, hooked, salts, null);
            return counted;
        }


        public bool EnterUnits(T item, int units, BookRule how)
        {
            ItemKind kind;
            int key, n;
            if (item == null || units <= 0 || !_host.Count(item, out kind, out key, out n)) return false;
            if (key >= 0)
            {
                int rounds = _host.RoundsOf(item, units);
                AddRounds(key, rounds, how.Room);
                StartRounds(key, rounds);
                _host.Say(BookSay.RoundsMerged, item, rounds, key, units.ToString());
            }
            else
            {
                AddItems(kind, units, how.Room);
                _itemsAtStart[(int)kind] += units;
                _host.Say(BookSay.ItemsMerged, item, units, (int)kind, null);
            }
            return true;
        }




        public bool Leave(T item, BookRule how, string word = null)
        {
            if (item == null) return false;
            bool any = false, cells = false;
            foreach (T x in how.Tree ? _host.Tree(item, how.Log) : new List<T> { item })
            {
                if (x == null) continue;
                if (how.Cells != null && _host.IsCell(x)) cells = true;
                any |= LeaveOne(x, how, word ?? how.Log);
            }
            if (cells) Cells(how.Cells);
            return any;
        }


        public bool LeaveUnits(T item, int units, bool gone, BookRule how)
        {
            if (item == null || units <= 0) return false;
            foreach (KeyValuePair<int, List<T>> kv in _ammoStacks)
            {
                if (!kv.Value.Contains(item)) continue;
                LeaveRounds(item, kv.Key, _host.RoundsOf(item, units), how);
                if (gone) kv.Value.Remove(item);
                return true;
            }
            foreach (KeyValuePair<ItemKind, List<T>> kv in _itemStacks)
            {
                if (!kv.Value.Contains(item)) continue;
                _itemsAtStart[(int)kv.Key] = Math.Max(0, _itemsAtStart[(int)kv.Key] - units);
                AddItems(kv.Key, -units, how.Room);
                if (gone) kv.Value.Remove(item);
                _host.Say(BookSay.ItemOut, item, units, (int)kv.Key, how.Log);
                return true;
            }
            return false;
        }


        public void LeaveRounds(T item, int rounds, BookRule how)
        {
            foreach (KeyValuePair<int, List<T>> kv in _ammoStacks)
                if (kv.Value.Contains(item)) { LeaveRounds(item, kv.Key, rounds, how); return; }
        }

        private void LeaveRounds(T item, int key, int rounds, BookRule how)
        {
            StartRounds(key, -rounds);
            AddRounds(key, -rounds, how.Room);
            _host.Say(BookSay.RoundsOut, item, rounds, key, how.Log);
        }

        private bool LeaveOne(T item, BookRule how, string word)
        {
            int key, units;
            if (how.AmmoOnly)
            {
                if (!LeaveSlotted(item, out key, out units)) return false;
                AddRounds(key, -units, how.Room);
                return true;
            }
            foreach (KeyValuePair<int, List<T>> kv in _ammoStacks)
            {
                if (!kv.Value.Remove(item)) continue;
                units = _host.Rounds(item);
                StartRounds(kv.Key, -units);
                AddRounds(kv.Key, -units, how.Room);
                _host.Say(BookSay.RoundsOut, item, units, kv.Key, word);
                return true;
            }
            foreach (KeyValuePair<ItemKind, List<T>> kv in _itemStacks)
            {
                if (!kv.Value.Remove(item)) continue;
                ItemKind kind;
                if (!_host.Count(item, out kind, out key, out units)) units = 1;

                _itemsAtStart[(int)kv.Key] = Math.Max(0, _itemsAtStart[(int)kv.Key] - units);
                AddItems(kv.Key, -units, how.Room);
                _host.Say(BookSay.ItemOut, item, units, (int)kv.Key, word);
                return true;
            }
            return false;
        }

        private bool LeaveSlotted(T item, out int key, out int units)
        {
            foreach (KeyValuePair<int, List<T>> kv in _ammoStacks)
            {
                if (!kv.Value.Remove(item)) continue;
                key = kv.Key;
                units = _host.Rounds(item);
                StartRounds(key, -units);
                _host.Say(BookSay.RoundsSlotted, item, units, key, null);
                return true;
            }
            key = -1; units = 0;
            return false;
        }




        public void Cells(CellRule how)
        {
            Rebuild(how.Word, how.Away);
            if (how.Copy) CopyToRoom(how.HandShots);
        }

        private void Rebuild(string word, bool away)
        {
            Loadout lo = _trip();
            if (lo == null) return;
            var before = new List<T>(_cellPool);
            _cellPool.Clear();
            if (!_host.AnyCellGun()) { lo.Cells = null; return; }
            var cells = new List<CellCharge>();
            PlaceQuery<T> spare = _host.Ask(PlaceRules.SpareCell);
            List<T> now = spare.List(_host.IsCell);
            if (away) foreach (T old in before) if (!now.Contains(old)) _cellsAway.Add(old);
            foreach (T cell in now)
            {
                _cellsAway.Remove(cell);
                CellCharge charge = _host.Charge(cell);
                if (charge.Shots <= 0) continue;
                _cellPool.Add(cell);
                cells.Add(charge);
            }
            lo.Cells = cells;
            _host.Say(BookSay.CellsRebuilt, null, cells.Count, -1, word);
        }


        public void CopyToRoom(bool hands)
        {
            Battle b = _room();
            if (b == null || b.IsOver) return;
            Loadout lo = _trip();
            if (lo == null) return;
            bool same = !hands && SameCells(b.Hero.Cells, lo.Cells);
            b.Hero.Cells = lo.Cells == null ? null : new List<CellCharge>(lo.Cells);
            for (int h = 0; hands && h < 2; h++)
            {
                HeldItem mine = _host.OnHand(h), there = b.Hero.Hands[h];
                if (mine == null || mine.Weapon == null || !mine.Weapon.IsGun || !mine.Weapon.Cell || there == null || there.Weapon == null || there.Weapon.Id != mine.Weapon.Id) continue;
                there.Loaded = mine.Loaded; there.Cap = mine.Cap; there.CellType = mine.CellType;
            }
            if (!same) Told();
        }

        private static bool SameCells(List<CellCharge> a, List<CellCharge> b)
        {
            if (a == null || b == null) return a == b;
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (!a[i].Equals(b[i])) return false;
            return true;
        }



        private static readonly List<T> Nothing = new List<T>();


        public IReadOnlyList<T> Of(ItemKind kind)
        {
            List<T> l;
            return _itemStacks.TryGetValue(kind, out l) ? l : Nothing;
        }


        public IReadOnlyList<T> OfRounds(int key)
        {
            List<T> l;
            return _ammoStacks.TryGetValue(key, out l) ? l : Nothing;
        }


        public IReadOnlyCollection<ItemKind> Kinds { get { return _itemStacks.Keys; } }
        public IReadOnlyCollection<int> AmmoKeyList { get { return _ammoStacks.Keys; } }
        public IReadOnlyList<int> ItemsAtStart { get { return _itemsAtStart; } }
        public IReadOnlyDictionary<int, int> AmmoAtStart { get { return _ammoAtStart; } }
        public IReadOnlyDictionary<int, string> AmmoIds { get { return _ammoIds; } }
        public IReadOnlyList<T> Spare { get { return _cellPool; } }

        public bool CellCameBack()
        {
            if (_cellsAway.Count == 0) return false;

            List<T> now = _host.Ask(PlaceRules.SpareCell).List(_host.IsCell);
            foreach (T c in _cellsAway) if (now.Contains(c)) return true;
            return false;
        }


        public bool Has(T item)
        {
            if (item == null) return false;
            foreach (List<T> l in _itemStacks.Values) if (l.Contains(item)) return true;
            foreach (List<T> l in _ammoStacks.Values) if (l.Contains(item)) return true;
            return false;
        }




        private void AddItems(ItemKind kind, int n, bool room)
        {
            Loadout lo = _trip();
            Battle b = _room();
            if (lo != null) lo.Items[(int)kind] = Add(lo.Items[(int)kind], n);
            if (room && b != null) { b.Hero.Items[(int)kind] = Add(b.Hero.Items[(int)kind], n); Told(); }
        }

        private static int Add(int have, int n) { return n < 0 ? Math.Max(0, have + n) : have + n; }

        private void AddRounds(int key, int n, bool room)
        {
            Loadout lo = _trip();
            Battle b = _room();
            if (lo != null) AddRounds(lo.Ammo, key, n);
            if (room && b != null) { AddRounds(b.Hero.Ammo, key, n); Told(); }
        }

        private static void AddRounds(Dictionary<int, int> ammo, int key, int n)
        {
            if (ammo == null) return;
            int have;
            ammo.TryGetValue(key, out have);
            ammo[key] = have + n;
        }

        private void StartRounds(int key, int n)
        {
            int have;
            _ammoAtStart.TryGetValue(key, out have);
            _ammoAtStart[key] = Add(have, n);
        }

        private static List<T> Stack<K>(Dictionary<K, List<T>> stacks, K key)
        {
            List<T> l;
            if (!stacks.TryGetValue(key, out l)) stacks[key] = l = new List<T>();
            return l;
        }
    }
}
