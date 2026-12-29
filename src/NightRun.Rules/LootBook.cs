using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    [Flags]
    public enum TheftUndo { None = 0, Hot = 1, Worth = 2 }


    public enum LootClear
    {

        NewTrip,

        Abandon,

        GoodsOnly,
    }


    public struct Theft
    {
        public long Worth;
        public int Hot;
    }







    public sealed class LootBook<T> where T : class
    {

        private sealed class Batch
        {
            public T First;
            public int Seq;
            public int Box;
            public long Worth;
            public int Hot;
            public int Taken;
            public int Returned;
            public readonly List<T> Out = new List<T>();
            public readonly Dictionary<T, int> Into = new Dictionary<T, int>();
            public readonly Dictionary<T, int> Mixed = new Dictionary<T, int>();
        }

        private readonly Func<T, int> _units;
        private readonly List<T> _all = new List<T>();
        private readonly Dictionary<T, Batch> _of = new Dictionary<T, Batch>();
        private readonly Dictionary<T, Theft> _thefts = new Dictionary<T, Theft>();

        private readonly List<T> _with = new List<T>();

        private readonly HashSet<T> _counted = new HashSet<T>();

        private readonly Dictionary<T, int> _deposit = new Dictionary<T, int>();

        private readonly Dictionary<T, int> _depositTaken = new Dictionary<T, int>();
        private Func<T, bool> _without;


        public LootBook(Func<T, int> units) { _units = units; }

        public IReadOnlyList<T> All { get { return _all; } }
        public IEnumerable<KeyValuePair<T, Theft>> Thefts { get { return _thefts; } }

        public IEnumerable<KeyValuePair<T, int>> Deposits { get { return _deposit; } }
        public long Stolen { get; private set; }
        public int Hot { get; private set; }


        public int Count { get { return Groups.Count(g => Live(g, false)); } }


        public int CountOut { get { return Groups.Count(g => Live(g, true)); } }





        public HashSet<object> LiveGroups(bool outOnly, Func<T, bool> without = null)
        {
            var r = new HashSet<object>();
            _without = without;
            try { foreach (Batch g in Groups) if (Live(g, outOnly)) r.Add(g); }
            finally { _without = null; }
            return r;
        }


        private bool Live(Batch g, bool outOnly)
        {
            return outOnly ? OutLive(g) || (MixedLive(g, true) && IntoLive(g) == 0) : OutLive(g) || IntoLive(g) > 0 || MixedLive(g, false);
        }


        public static int SettleCount(HashSet<object> dropBefore, HashSet<object> dropAfter, HashSet<object> afterUse)
        {
            var r = new HashSet<object>(afterUse);
            foreach (object g in dropBefore) if (!dropAfter.Contains(g)) r.Add(g);
            return r.Count;
        }

        public bool Has(T item) { return _all.Contains(item); }

        public bool NotMine(T item) { return _all.Contains(item) || _with.Contains(item); }
        public IReadOnlyList<T> With { get { return _with; } }


        public bool SameGroup(T a, T b)
        {
            Batch x, y;
            return a != null && (a.Equals(b) || (_of.TryGetValue(a, out x) && _of.TryGetValue(b, out y) && x == y));
        }


        public void CameWith(IEnumerable<T> inside, T host = null) { foreach (T x in inside) if (x != null && !_with.Contains(x)) { _with.Add(x); if (host != null) _host[x] = host; } }

        private readonly Dictionary<T, T> _host = new Dictionary<T, T>();


        public bool Pending(T item) { return item != null && _hand.Contains(item) && !_all.Contains(item); }
        private readonly HashSet<T> _hand = new HashSet<T>();




        public void Landed(T piece)
        {
            if (piece == null || !_hand.Remove(piece)) return;
            IntoToMixed(piece);
        }

        private readonly HashSet<T> _poured = new HashSet<T>();

        private readonly HashSet<T> _nothing = new HashSet<T>();
        private readonly HashSet<T> _kept = new HashSet<T>();

        private bool Grouped(T item) { return item != null && _of.ContainsKey(item) && !_kept.Contains(item); }


        public bool FromHere(T item, int box) { return box != 0 && _all.Contains(item) && _of[item].Box == box; }





        private readonly List<T> _inside = new List<T>();

        private readonly HashSet<T> _insideStolen = new HashSet<T>();
        public List<T> Inside { get { return new List<T>(_inside); } }
        public bool WentBack(T item) { return _inside.Contains(item); }


        public void GoInside(T item)
        {
            Batch g;
            if (_inside.Contains(item)) return;
            _inside.Add(item);
            if (_of.TryGetValue(item, out g) && _thefts.ContainsKey(g.First)) _insideStolen.Add(item);
        }


        public bool ComeOut(T item, out bool stolen)
        {
            stolen = _insideStolen.Remove(item);
            return _inside.Remove(item);
        }





        public List<T> NotPart(T item, IEnumerable<T> kids, Func<T, IEnumerable<T>> inside)
        {
            var r = new List<T>();
            foreach (T x in kids)
            {
                T host;
                if (_with.Contains(x) && _host.TryGetValue(x, out host) && host.Equals(item)) continue;
                if (!r.Contains(x)) r.Add(x);
                foreach (T y in inside(x)) if (!r.Contains(y)) r.Add(y);
            }
            return r;
        }





        private sealed class Fitted
        {
            public int Box;
            public long Owed;
            public readonly Dictionary<T, long> Price = new Dictionary<T, long>();
            public readonly Dictionary<T, int> Count = new Dictionary<T, int>();
            public readonly HashSet<T> Home = new HashSet<T>();
        }

        private readonly Dictionary<T, Fitted> _fitted = new Dictionary<T, Fitted>();
        public bool AnyFitted { get { return _fitted.Count > 0; } }


        public void NoteFitted(T host, int box, Func<T, IEnumerable<T>> inside, Func<T, long> worth)
        {
            T h;
            if (box == 0 || _fitted.ContainsKey(host) || !_host.ContainsValue(host)) return;
            var f = new Fitted { Box = box };
            foreach (T x in inside(host))
                if (_with.Contains(x) && _host.TryGetValue(x, out h) && h.Equals(host)) { f.Count[x] = Math.Max(1, Units(x)); f.Price[x] = worth(x) * f.Count[x]; f.Home.Add(x); }
            if (f.Price.Count > 0) _fitted[host] = f;
        }


        public bool PricedApart(T item) { return FittedOf(item) != null; }
        private Fitted FittedOf(T item) { return _fitted.Values.FirstOrDefault(f => f.Price.ContainsKey(item)); }





        public void SettleFitted(int box, ICollection<T> back, ICollection<T> here)
        {
            foreach (Fitted f in _fitted.Values)
            {
                long owed = 0;
                foreach (KeyValuePair<T, long> p in f.Price)
                {
                    bool home = here.Contains(p.Key) && (f.Home.Contains(p.Key) || (f.Box == box && back.Contains(p.Key)));
                    if (home) f.Home.Add(p.Key); else f.Home.Remove(p.Key);
                    owed += home ? p.Value * Missing(f, p.Key, 0) / f.Count[p.Key] : p.Value;
                }
                Stolen = Math.Max(0, Stolen + owed - f.Owed);
                f.Owed = owed;
            }
        }





        private void ShareFitted(T from, T to, int units, bool piece = false)
        {
            Fitted f = FittedOf(from);
            if (f == null) return;
            int dep;
            _deposit.TryGetValue(from, out dep);
            units = Math.Min(units - Math.Min(dep, units), f.Count[from]);
            if (units <= 0) return;
            long part = f.Price[from] * units / f.Count[from];
            f.Price[from] -= part;
            f.Count[from] -= units;
            bool home = f.Home.Contains(from);

            long off = home ? 0 : Math.Min(part, f.Owed);
            f.Owed -= off;
            Stolen = Math.Max(0, Stolen - off);

            bool fresh = !piece && FittedOf(to) == null && to != null && _with.Contains(to);
            Fitted g = piece || fresh ? f : FittedOf(to);
            if (f.Count[from] <= 0) { f.Price.Remove(from); f.Count.Remove(from); f.Home.Remove(from); }
            if (g == null) return;
            Grow(g, to, units, part);
            if (!piece && !fresh) return;

            if (home) f.Home.Add(to); else { f.Owed += off; Stolen += off; }
        }

        private static void Grow(Fitted g, T to, int units, long price)
        {
            long had;
            int n;
            g.Price.TryGetValue(to, out had);
            g.Count.TryGetValue(to, out n);
            g.Price[to] = had + price;
            g.Count[to] = n + units;
        }


        private int Missing(Fitted f, T item, int added)
        {
            return Math.Max(0, f.Count[item] - Math.Max(0, Units(item) - added - DepositIn(item)));
        }


        public void FittedBack(T from, T to, int units, int box)
        {
            Fitted f = FittedOf(from);
            if (f != null && f.Box == box) ShareFitted(from, to, units);
        }


        public void FittedGrew(T to, int units, long price)
        {
            Fitted g = FittedOf(to);
            if (g != null && price > 0) Grow(g, to, units, price);
        }


        public int DepositIn(T stack) { int k; return stack != null && _deposit.TryGetValue(stack, out k) ? k : 0; }


        public bool HeldInside(T item) { Fitted f = FittedOf(item); return _all.Contains(item) || (f != null ? !f.Home.Contains(item) : !(NotMine(item) || _inside.Contains(item) || Grouped(item))); }


        public List<T> Kin(T item)
        {
            Batch g;
            return _of.TryGetValue(item, out g) ? _of.Where(x => x.Value == g).Select(x => x.Key).ToList() : new List<T> { item };
        }


        public bool Take(T item, int box = 0)
        {
            if (_all.Contains(item)) return true;

            bool hand = _hand.Remove(item);
            if (_poured.Remove(item) && !hand && Units(item) <= 0) { _counted.Remove(item); _deposit.Remove(item); return false; }
            if (hand && Units(item) <= 0) { _of.Remove(item); _counted.Remove(item); _deposit.Remove(item); return false; }
            Batch g = BatchOf(item);

            int mine = UseDeposit(item, int.MaxValue);


            if (mine > 0 && Units(item) <= mine)
            {

                _kept.Add(item);
                _counted.Remove(item);
                return false;
            }
            if (mine > 0) AddMineTaken(item, mine);
            if (box != 0) g.Box = box;
            g.Out.Add(item);
            _all.Add(item);

            IntoToMixed(item);
            int own = Math.Max(0, OwnUnits(g, item) - mine);
            if (own > 0) _nothing.Remove(item); else _nothing.Add(item);
            if (_counted.Add(item)) g.Taken += own;
            return true;
        }

        private void IntoToMixed(T item)
        {
            Batch own;
            _of.TryGetValue(item, out own);
            foreach (Batch h in Groups)
            {
                int k;
                if (h == own || !h.Into.TryGetValue(item, out k)) continue;
                h.Into.Remove(item);
                int had;
                h.Mixed.TryGetValue(item, out had);
                h.Mixed[item] = had + k;
            }
        }

        public void Take(IEnumerable<T> items) { foreach (T x in items) Take(x); }





        public void Split(T from, T piece, bool inWindow)
        {
            if (_with.Contains(from)) { T host; CameWith(new[] { piece }, _host.TryGetValue(from, out host) ? host : null); ShareFitted(from, piece, Units(piece), true); }
            if (_counted.Contains(from)) _counted.Add(piece);
            if (Grouped(from) || inWindow)
            {
                Batch g = BatchOf(from);
                _of[piece] = g;
                if (_all.Contains(from)) { g.Out.Add(piece); _all.Add(piece); }
                else if (inWindow) _hand.Add(piece);
            }
            Stale(from, Units(piece));
            Shift(from, piece);
            MoveDeposit(from, piece, Units(piece));
            AddMine(piece, MineGone(from, Recorded(from)));
        }





        public int Pour(T from, int units, T into = null, int box = 0)
        {
            if (units <= 0) return 0;
            if (Units(from) <= 0) _poured.Add(from);
            Stale(from, units);
            Stale(into, -units);

            units -= Shift(from, into);
            if (units <= 0) return 0;
            Batch g = BatchOf(from);
            if (box != 0) g.Box = box;
            g.Taken += units;
            _nothing.Remove(from);
            AddRecord(g, into, units);
            return units;
        }





        public void PourInBox(T from, int units, T into, int box, long worth, bool theft)
        {
            if (from == null || into == null || units <= 0) return;
            units -= DepositOut(from, units, into);
            if (units <= 0) return;
            if (Pour(from, units, into, box) > 0 && theft) Stole(from, worth, 0);
        }





        public void Moved(T from, T to, int units)
        {
            if (from == null || to == null || from.Equals(to) || units <= 0) return;
            if (FittedOf(from) != null && FittedOf(from) == FittedOf(to)) ShareFitted(from, to, units);
            Shifted(from, to, units);
        }


        public void GoodsMerged(T from, T to, int units, long worth)
        {
            if (from == null || to == null || from.Equals(to) || units <= 0) return;
            int goods = units - Math.Min(units, DepositIn(from));
            if (FittedOf(from) != null) ShareFitted(from, to, units); else FittedGrew(to, goods, worth * goods / units);
            Shifted(from, to, units);
        }

        private void Shifted(T from, T to, int units)
        {
            Stale(from, units);
            Stale(to, -units);
            MoveDeposit(from, to, units);
            int carried = Shift(from, to);
            int mine = MineGone(from, Recorded(from));
            Batch own;
            if (!NotMine(from) && !Grouped(from)) mine += Math.Max(0, units - carried);
            else if (units > carried + mine && _all.Contains(from) && _of.TryGetValue(from, out own)) AddRecord(own, to, units - carried - mine);
            AddMine(to, mine);
        }





        private int MineGone(T from, int otherKeep)
        {
            int dt;
            if (from == null || !_depositTaken.TryGetValue(from, out dt)) return 0;
            int keep = Math.Min(dt, Math.Max(0, Units(from) - otherKeep));
            if (keep > 0) _depositTaken[from] = keep; else _depositTaken.Remove(from);
            return dt - keep;
        }





        private void Stale(T from, int moved)
        {
            if (from == null) return;
            int dt;
            _depositTaken.TryGetValue(from, out dt);
            int excess = Recorded(from) + dt - (Units(from) + moved);
            if (excess <= 0) return;
            int k = Math.Min(excess, dt);
            if (k > 0) { if (dt - k > 0) _depositTaken[from] = dt - k; else _depositTaken.Remove(from); excess -= k; }
            foreach (Batch g in Groups)
                foreach (bool into in new[] { false, true })
                {
                    int had;
                    if (excess <= 0 || !(into ? g.Into : g.Mixed).TryGetValue(from, out had) || had <= 0) continue;
                    int m = Math.Min(excess, had);
                    RemoveRecord(g, from, m, into);
                    excess -= m;
                }
        }

        private void AddMineTaken(T item, int units) { int had; _depositTaken.TryGetValue(item, out had); _depositTaken[item] = had + units; }


        private void AddMine(T to, int units)
        {
            if (units <= 0 || to == null || !_all.Contains(to)) return;
            int had;
            _depositTaken.TryGetValue(to, out had);
            _depositTaken[to] = had + units;
        }


        private int MineIn(Batch g, T item)
        {
            int dt;
            return _depositTaken.TryGetValue(item, out dt) ? Math.Min(dt, OwnUnits(g, item)) : 0;
        }




        public int DropExcess(T stack) { return stack == null ? 0 : Shift(stack, null); }


        public bool MixedBack(T into, int box, out Theft was)
        {
            bool r = MixedBack(into, Units(into), box, out was) > 0;

            if (into != null && box != 0)
                foreach (Batch g in Groups)
                {
                    int had;
                    if (g.Box == box && g.Mixed.TryGetValue(into, out had)) RemoveRecord(g, into, had, false);
                }
            return r;
        }





        public int MixedBack(T into, int units, int box, out Theft was) { return BackRecords(into, units, box, false, out was); }


        public int PourBack(T into, int units, int box, out Theft was) { return BackRecords(into, units, box, true, out was); }






        public void StackBack(T from, int units, int box, bool gone, out int mixed, out int poured, out int refunded)
        {
            int own;
            StackBack(from, units, box, gone, out mixed, out poured, out refunded, out own);
        }




        public void BackFromMine(T from, int units, T to, int box, bool gone)
        {

            bool goods = NotMine(from) || Grouped(from);
            Stale(from, units);
            Stale(to, -units);
            int mine = 0;
            if (goods)
            {
                MoveDeposit(from, to, units);

                int otherBox = 0;
                foreach (Batch h in Groups) { int k; if (h.Box != box && h.Mixed.TryGetValue(from, out k)) otherBox += k; }
                mine = MineGone(from, otherBox);
                if (mine > 0 && to != null) { int had0; _deposit.TryGetValue(to, out had0); _deposit[to] = had0 + mine; }
            }

            Fitted f = FittedOf(to);
            int lack = f != null && f.Home.Contains(to) ? Missing(f, to, units) : 0;
            long was = Stolen;
            int mixed, poured, refunded, own;
            StackBack(from, units - mine, box, gone, out mixed, out poured, out refunded, out own);
            own -= refunded;
            FittedGrew(to, mixed + poured + refunded, was - Stolen);
            own -= Math.Min(own, lack);
            if (goods || own <= 0 || to == null) return;
            int had;
            _deposit.TryGetValue(to, out had);
            _deposit[to] = had + own;
        }


        private void MoveDeposit(T from, T to, int units)
        {
            if (to == null || from == null || from.Equals(to)) return;
            int k = UseDeposit(from, units);
            if (k <= 0) return;
            int had;
            _deposit.TryGetValue(to, out had);
            _deposit[to] = had + k;
        }


        public int DepositOut(T from, int units, T to)
        {
            Stale(to, -units);
            if (Units(from) <= 0) _poured.Add(from);
            int k = UseDeposit(from, units);
            AddMine(to, k);
            return k;
        }


        public int UseDeposit(T stack, int units)
        {
            int had;
            if (stack == null || units <= 0 || !_deposit.TryGetValue(stack, out had)) return 0;
            int k = Math.Min(had, units);
            if (had - k > 0) _deposit[stack] = had - k; else _deposit.Remove(stack);
            return k;
        }

        private void StackBack(T from, int units, int box, bool gone, out int mixed, out int poured, out int refunded, out int own)
        {
            Theft t;
            int left = units;
            mixed = MixedBack(from, left, box, out t);
            left -= mixed;
            poured = left > 0 && !NotMine(from) ? PourBack(from, left, box, out t) : 0;
            left -= poured;
            left = Math.Max(0, left - DropExcess(from));
            own = left;
            refunded = left > 0 && FromHere(from, box) && RefundUnits(from, left, out t) ? left : 0;
            if (gone) Forget(from);
        }

        private int BackRecords(T stack, int units, int box, bool into, out Theft was)
        {
            was = default(Theft);
            if (stack == null || box == 0 || units <= 0) return 0;
            int took = 0;
            foreach (Batch g in Groups)
            {
                int had;
                if (units <= 0) break;
                if (g.Box != box || !(into ? g.Into : g.Mixed).TryGetValue(stack, out had) || had <= 0) continue;
                int k = Math.Min(units, had);
                units -= k;
                took += k;
                RemoveRecord(g, stack, k, into);
                Theft part;
                if (!Return(g, k, out part)) continue;
                was = new Theft { Worth = was.Worth + part.Worth, Hot = was.Hot + part.Hot };
            }
            return took;
        }





        public void Stole(T item, long worth, int hot)
        {
            Batch g = BatchOf(item);
            if (_nothing.Contains(item)) return;
            long worthMore = Math.Max(0, worth * Remaining(g) - g.Worth);
            int hotMore = Math.Max(0, hot - g.Hot);
            StoleLoose(worthMore, hotMore);
            g.Worth += worthMore;
            g.Hot += hotMore;
            _thefts[g.First] = new Theft { Worth = g.Worth, Hot = g.Hot };
        }


        public bool IsStolen(T item)
        {
            Batch own;
            if (_of.TryGetValue(item, out own) && _thefts.ContainsKey(own.First)) return true;
            foreach (Batch g in Groups) if (_thefts.ContainsKey(g.First) && g.Mixed.ContainsKey(item)) return true;
            return false;
        }


        public void StoleLoose(long worth, int hot)
        {
            Stolen += worth;
            Hot += hot;
        }





        public bool Refund(T item, out Theft was)
        {
            return Back(item, -1, out was);
        }


        public bool RefundUnits(T item, int units, out Theft was) { return Back(item, units, out was); }


        private bool Back(T item, int units, out Theft was)
        {
            was = default(Theft);
            int dep, restored = 0;
            Batch g;
            bool has = _of.TryGetValue(item, out g);
            if (units < 0) _counted.Remove(item);
            if (units < 0 && _depositTaken.TryGetValue(item, out dep))
            {

                _depositTaken.Remove(item);
                restored = Math.Min(dep, has ? OwnUnits(g, item) : Units(item));
                int had;
                _deposit.TryGetValue(item, out had);
                if (restored > 0) _deposit[item] = had + restored;
            }
            if (!has || !_thefts.ContainsKey(g.First)) return false;
            if (units < 0) units = Math.Max(0, OwnUnits(g, item) - restored);
            Theft part;
            Return(g, units, out part);
            was = new Theft { Worth = part.Worth, Hot = g.Hot + part.Hot };
            return true;
        }


        private bool Return(Batch g, int units, out Theft part)
        {
            part = default(Theft);
            units = Math.Min(Math.Max(0, units), Remaining(g));
            g.Returned += units;
            if (!_thefts.ContainsKey(g.First)) return false;
            int rest = Remaining(g);
            part = Share(g, units, rest);
            Drop(g, part);
            if (rest == 0) _thefts.Remove(g.First); else _thefts[g.First] = new Theft { Worth = g.Worth, Hot = g.Hot };
            return true;
        }






        public bool Forget(T item, TheftUndo undo = TheftUndo.None)
        {
            _with.Remove(item);
            if ((undo & TheftUndo.Worth) != 0) ForgetFitted(item);
            if (undo != TheftUndo.None) Stale(item, 0);
            Batch g = null;
            bool goods = _all.Remove(item);
            int own = 0;
            if (goods) { g = _of[item]; own = OwnUnits(g, item) - MineIn(g, item); g.Out.Remove(item); }
            if (undo != TheftUndo.None)
            foreach (Batch h in Groups)
                foreach (bool into in new[] { false, true })
                {
                    int had;
                    if (!(into ? h.Into : h.Mixed).TryGetValue(item, out had)) continue;
                    RemoveRecord(h, item, had, into);
                    Undo(h, had, undo);
                }
            if (goods) Undo(g, own, undo);
            return goods;
        }





        public long WorthIn(T item)
        {
            Batch g;
            long sum = 0;
            if (Grouped(item) && _of.TryGetValue(item, out g)) sum += PartOf(g, OwnUnits(g, item) - MineIn(g, item));
            foreach (Batch h in Groups) sum += PartOf(h, Kept(h, item, true) + Kept(h, item, false));
            Fitted f = FittedOf(item);
            if (f != null && !f.Home.Contains(item)) sum += Math.Min(f.Owed, f.Price[item]);
            return sum;
        }

        private static long PartOf(Batch g, int units)
        {
            units = Math.Min(units, Remaining(g));
            return units <= 0 ? 0 : Share(g, units, Remaining(g) - units).Worth;
        }


        private void ForgetFitted(T item)
        {
            Fitted f = FittedOf(item);
            if (f == null || f.Home.Contains(item)) return;
            long price = Math.Min(f.Owed, f.Price[item]);
            f.Price.Remove(item);
            f.Count.Remove(item);
            f.Owed -= price;
            Stolen = Math.Max(0, Stolen - price);
        }


        private void Undo(Batch g, int units, TheftUndo undo)
        {
            if (undo == TheftUndo.None) return;
            units = Math.Min(Math.Max(0, units), Remaining(g));
            Theft part = Share(g, units, Remaining(g) - units);
            Drop(g, new Theft { Worth = (undo & TheftUndo.Worth) != 0 ? part.Worth : 0, Hot = (undo & TheftUndo.Hot) != 0 ? part.Hot : 0 });
            if ((undo & TheftUndo.Worth) != 0) g.Returned += units;
        }


        public void Lend(T item) { if (_all.Remove(item)) _of[item].Out.Remove(item); }


        public void Cool() { Hot = 0; }

        public void Clear(LootClear what)
        {
            _all.Clear();
            _with.Clear();
            _host.Clear();
            _fitted.Clear();
            _inside.Clear();
            _insideStolen.Clear();
            _deposit.Clear();
            _depositTaken.Clear();
            _hand.Clear();
            _kept.Clear();
            _poured.Clear();
            _nothing.Clear();
            foreach (Batch g in _of.Values) { g.Out.Clear(); g.Into.Clear(); g.Mixed.Clear(); }
            if (what == LootClear.GoodsOnly) return;
            Stolen = 0;
            Hot = 0;
            _thefts.Clear();
            foreach (Batch g in _of.Values) { g.Worth = 0; g.Hot = 0; }
            if (what != LootClear.NewTrip) return;
            _of.Clear();
            _counted.Clear();
        }

        private IEnumerable<Batch> Groups { get { return _of.Values.Distinct().OrderBy(g => g.Seq); } }
        private int _seq;


        public string Peek(T item)
        {
            Batch g;
            if (item == null) return "";
            bool has = _of.TryGetValue(item, out g);
            int dt, dep;
            _depositTaken.TryGetValue(item, out dt);
            _deposit.TryGetValue(item, out dep);
            var rec = Groups.SelectMany(h => h.Into.Where(kv => kv.Key.Equals(item)).Select(kv => "入#" + h.Seq + "×" + kv.Value)
                .Concat(h.Mixed.Where(kv => kv.Key.Equals(item)).Select(kv => "混#" + h.Seq + "×" + kv.Value)));
            return (has ? "组#" + g.Seq + (g.Box != 0 ? "@箱" + g.Box : "") + " 拿" + g.Taken + "回" + g.Returned : "无组") + (_all.Contains(item) ? " 货" : "")
                + (has ? " 自" + OwnUnits(g, item) : "") + (dt > 0 ? " 你" + dt : "") + (dep > 0 ? " 存" + dep : "") + " " + string.Join(" ", rec);
        }


        public int GroupSeq(T item) { Batch g; return item != null && _of.TryGetValue(item, out g) ? g.Seq : -1; }

        private Batch BatchOf(T item)
        {
            Batch g;
            if (!_of.TryGetValue(item, out g)) _of[item] = g = new Batch { First = item, Seq = ++_seq };
            return g;
        }

        private int Units(T item) { return _without != null && _without(item) ? 0 : Math.Max(0, _units(item)); }


        private static int Remaining(Batch g) { return Math.Max(0, g.Taken - g.Returned); }


        private bool OutLive(Batch g) { return g.Out.Any(x => OwnUnits(g, x) - MineIn(g, x) > 0); }


        private int IntoLive(Batch g) { return g.Into.Sum(kv => Kept(g, kv.Key, true)); }


        private int Kept(Batch g, T item, bool into)
        {
            int excess = Math.Max(0, Recorded(item) - Units(item));
            foreach (Batch h in Groups)
                foreach (bool i in new[] { false, true })
                {
                    int had;
                    if (!(i ? h.Into : h.Mixed).TryGetValue(item, out had) || had <= 0) continue;
                    int gone = Math.Min(excess, had);
                    excess -= gone;
                    if (h == g && i == into) return had - gone;
                }
            return 0;
        }


        private bool MixedLive(Batch g, bool outOnly) { return g.Mixed.Any(kv => kv.Value > 0 && Kept(g, kv.Key, false) > 0 && (!outOnly || _all.Contains(kv.Key))); }


        private int OwnUnits(Batch g, T item)
        {
            int other = 0;
            foreach (Batch h in Groups)
            {
                int k;
                if (h != g && h.Mixed.TryGetValue(item, out k)) other += k;
            }
            return Math.Max(0, Units(item) - other);
        }


        private int Recorded(T stack)
        {
            int sum = 0;
            foreach (Batch g in Groups)
            {
                int k;
                if (g.Into.TryGetValue(stack, out k)) sum += k;
                if (g.Mixed.TryGetValue(stack, out k)) sum += k;
            }
            return sum;
        }


        private int Shift(T from, T to)
        {
            if (from == null || from.Equals(to)) return 0;
            int shift = Math.Max(0, Recorded(from) - Units(from));
            int carried = 0;
            foreach (Batch g in Groups)
            {
                if (shift <= 0) break;
                foreach (bool into in new[] { false, true })
                {
                    int had;
                    if (!(into ? g.Into : g.Mixed).TryGetValue(from, out had) || had <= 0 || shift <= 0) continue;
                    int k = Math.Min(shift, had);
                    RemoveRecord(g, from, k, into);
                    if (to != null) AddRecord(g, to, k);
                    shift -= k;
                    carried += k;
                }
            }
            return carried;
        }


        private void AddRecord(Batch g, T to, int units)
        {
            if (units <= 0 || to == null) return;
            Batch h;
            if (_all.Contains(to) && _of.TryGetValue(to, out h) && h == g) return;

            if (_of.ContainsKey(to) && !_all.Contains(to) && !_hand.Contains(to) && !_kept.Contains(to)) return;
            Dictionary<T, int> d = NotMine(to) ? g.Mixed : g.Into;
            int had;
            d.TryGetValue(to, out had);
            d[to] = had + units;
        }

        private static void RemoveRecord(Batch g, T from, int units, bool into)
        {
            Dictionary<T, int> d = into ? g.Into : g.Mixed;
            int had;
            d.TryGetValue(from, out had);
            if (had - units > 0) d[from] = had - units; else d.Remove(from);
        }





        public bool Counted(T item, bool outOnly)
        {
            Batch g;
            return _of.TryGetValue(item, out g) && Live(g, outOnly);
        }


        private static Theft Share(Batch g, int units, int rest)
        {
            return rest == 0 ? new Theft { Worth = g.Worth, Hot = g.Hot } : new Theft { Worth = units <= 0 ? 0 : g.Worth * units / (units + rest) };
        }

        private void Drop(Batch g, Theft part)
        {
            Stolen = Math.Max(0, Stolen - part.Worth);
            Hot = Math.Max(0, Hot - part.Hot);
            g.Worth -= part.Worth;
            g.Hot -= part.Hot;
        }
    }
}
