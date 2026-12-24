using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct TakenUnit
    {
        public int Id;
        public bool Left, Escaped;
        public TakenUnit(int id, bool left, bool escaped) { Id = id; Left = left; Escaped = escaped; }
    }


    public enum TakenFate { Back, Gone, Stays, Waits }

    public struct TakenSettled<T>
    {
        public int Who;
        public T Item;
        public TakenFate Fate;

        public bool Own;
    }


    public struct TakenEntry<T>
    {
        public int Room, Who;
        public T Item;
    }





    public sealed class TakenBook<T> where T : class
    {
        private readonly Dictionary<long, TakenEntry<T>> _items = new Dictionary<long, TakenEntry<T>>();

        private readonly HashSet<T> _loot = new HashSet<T>();

        private readonly List<T> _waiting = new List<T>();

        private static long Key(int room, int who) { return (long)room * 100000L + who; }

        public int Count { get { return _items.Count; } }

        public bool Has(int room, int who) { return _items.ContainsKey(Key(room, who)); }


        public T Of(int room, int who) { TakenEntry<T> e; return _items.TryGetValue(Key(room, who), out e) ? e.Item : null; }


        public void Hold(int room, int who, T item, bool wasLoot)
        {
            long k = Key(room, who);
            if (_items.ContainsKey(k)) throw new InvalidOperationException("房间 " + room + " 的 #" + who + " 名下已经有一件");
            _items[k] = new TakenEntry<T> { Room = room, Who = who, Item = item };
            if (wasLoot) _loot.Add(item);
        }


        public bool IsLoot(T item) { return _loot.Contains(item); }





        public List<TakenSettled<T>> Settle(int room, IEnumerable<TakenUnit> units, Func<T, bool> keep)
        {
            var r = new List<TakenSettled<T>>();
            foreach (TakenUnit u in units)
            {
                long k = Key(room, u.Id);
                TakenEntry<T> e;
                if (!_items.TryGetValue(k, out e)) continue;
                T it = e.Item;
                if (it != null && u.Left)
                {
                    _items.Remove(k);
                    bool own = !_loot.Remove(it);
                    r.Add(new TakenSettled<T> { Who = u.Id, Item = it, Fate = TakenFate.Back, Own = own });
                    continue;
                }
                if (u.Escaped || it == null)
                {
                    _items.Remove(k);
                    if (it != null) _loot.Remove(it);
                    bool waits = it != null && keep(it);
                    if (waits) _waiting.Add(it);
                    r.Add(new TakenSettled<T> { Who = u.Id, Item = it, Fate = waits ? TakenFate.Waits : TakenFate.Gone });
                    continue;
                }
                r.Add(new TakenSettled<T> { Who = u.Id, Item = it, Fate = TakenFate.Stays });
            }
            return r;
        }


        public List<TakenEntry<T>> All() { return new List<TakenEntry<T>>(_items.Values); }


        public IReadOnlyList<T> Waiting { get { return _waiting; } }


        public void Remove(int room, int who) { _items.Remove(Key(room, who)); }

        public void Clear() { _items.Clear(); _loot.Clear(); _waiting.Clear(); }

#if !NR_RELEASE



        public void RemoveItem(T item)
        {
            var ks = new List<long>();
            foreach (KeyValuePair<long, TakenEntry<T>> kv in _items) if (kv.Value.Item == item) ks.Add(kv.Key);
            foreach (long k in ks) _items.Remove(k);
        }


        public IEnumerable<KeyValuePair<long, T>> Keyed()
        {
            foreach (KeyValuePair<long, TakenEntry<T>> kv in _items) yield return new KeyValuePair<long, T>(kv.Key, kv.Value.Item);
        }


        public IEnumerable<T> LootItems() { return _loot; }


        public int LootCount { get { return _loot.Count; } }


        public IEnumerable<T> Items()
        {
            foreach (TakenEntry<T> e in _items.Values) yield return e.Item;
        }
#endif
    }
}
