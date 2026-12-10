using System.Collections.Generic;

namespace NightRun.Rules
{








    public sealed class RoomStash<T>
    {
        private readonly Dictionary<int, List<T>> _rooms = new Dictionary<int, List<T>>();


        public void Put(int room, IEnumerable<T> items)
        {
            List<T> l;
            if (!_rooms.TryGetValue(room, out l)) { l = new List<T>(); _rooms[room] = l; }
            l.AddRange(items);
        }


        public List<T> Take(int room)
        {
            List<T> l;
            if (!_rooms.TryGetValue(room, out l)) return new List<T>();
            _rooms.Remove(room);
            return l;
        }


        public int Count(int room)
        {
            List<T> l;
            return _rooms.TryGetValue(room, out l) ? l.Count : 0;
        }


        public List<T> All()
        {
            var all = new List<T>();
            foreach (List<T> l in _rooms.Values) all.AddRange(l);
            return all;
        }

        public bool Contains(T item)
        {
            foreach (List<T> l in _rooms.Values) if (l.Contains(item)) return true;
            return false;
        }


        public bool Remove(T item)
        {
            foreach (List<T> l in _rooms.Values) if (l.Remove(item)) return true;
            return false;
        }

        public void Clear() { _rooms.Clear(); }




        public static bool[] Roll(IList<bool> exempt, int pct, Rng rng)
        {
            var lost = new bool[exempt.Count];
            for (int i = 0; i < exempt.Count; i++) lost[i] = !exempt[i] && rng.Percent(pct);
            return lost;
        }
    }
}
