using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public enum LockPartKind { Screw, Wire, Battery, Lock, Cover, Plate, Circuit }


    public enum LockTouch { Off, Held, Wrong, Nothing }


    public sealed class LockPart
    {
        public int No, X, Y, W, H;
        public LockPartKind Kind;

        public int Look;

        public bool Has(int x, int y) { return x >= X && x < X + W && y >= Y && y < Y + H; }


        internal bool Touches(LockPart o)
        {
            bool sameRow = Y < o.Y + o.H && o.Y < Y + H, sameCol = X < o.X + o.W && o.X < X + W;
            return sameRow && (X + W == o.X || o.X + o.W == X) || sameCol && (Y + H == o.Y || o.Y + o.H == Y);
        }
    }







    public sealed class LockBoard
    {

        public const int LeastSteps = 2, MostSteps = 10;

        private const int MostPins = 4;

        private const int CutBoards = 8;

        public readonly int W, H;
        public readonly LockPart[] Parts;
        private readonly List<int>[] _near;

        private LockBoard(int w, int h, List<LockPart> parts)
        {
            W = w; H = h; Parts = parts.ToArray();
            _near = new List<int>[Parts.Length];
            for (int i = 0; i < Parts.Length; i++)
            {
                Parts[i].No = i;
                _near[i] = new List<int>();
                for (int k = 0; k < Parts.Length; k++) if (k != i && Parts[i].Touches(Parts[k])) _near[i].Add(k);
            }
        }

        public static bool IsOff(ulong off, int no) { return (off >> no & 1UL) != 0; }


        public LockPart At(int x, int y) { return Array.Find(Parts, p => p.Has(x, y)); }


        public bool Opens(ulong off, int no) { return Parts[no].Kind == LockPartKind.Cover || Parts[no].Kind == LockPartKind.Lock && LocksLeft(off | 1UL << no) == 0; }


        public int LocksLeft(ulong off) { return Parts.Count(p => p.Kind == LockPartKind.Lock && !IsOff(off, p.No)); }


        public bool Powered(ulong off, int door)
        {
            foreach (int i in Circuit(off, door)) if (Parts[i].Kind == LockPartKind.Battery) return true;
            return false;
        }


        private bool Live(ulong off, ulong after, int no)
        {
            return Parts.Any(d => d.Kind == LockPartKind.Lock && Circuit(off, d.No).Contains(no) && Powered(after, d.No));
        }


        public LockTouch Try(ulong off, int no)
        {
            LockPart p = no >= 0 && no < Parts.Length && !IsOff(off, no) ? Parts[no] : null;
            if (p == null) return LockTouch.Nothing;
            switch (p.Kind)
            {
                case LockPartKind.Screw: return Live(off, off, no) ? LockTouch.Wrong : LockTouch.Off;
                case LockPartKind.Battery: if (Beside(off, no, LockPartKind.Screw) > 0) return LockTouch.Held; break;
                case LockPartKind.Lock: return Powered(off, no) ? LockTouch.Wrong : LockTouch.Off;
                case LockPartKind.Cover: return Beside(off, no, LockPartKind.Screw) > 0 ? LockTouch.Held : LockTouch.Off;
                case LockPartKind.Wire: break;
                default: return LockTouch.Nothing;
            }
            return Live(off, off | 1UL << no, no) ? LockTouch.Wrong : LockTouch.Off;
        }


        public int Links(ulong off, int no)
        {
            LockPart p = Parts[no];
            int links = 0;
            foreach (int i in _near[no])
            {
                if (IsOff(off, i)) continue;
                LockPart o = Parts[i];
                links |= o.Has(p.X, p.Y - 1) ? 1 : o.Has(p.X, p.Y + 1) ? 2 : o.Has(p.X - 1, p.Y) ? 4 : 8;
            }
            return links;
        }


        public int Steps()
        {
            int cover = Array.FindIndex(Parts, p => p.Kind == LockPartKind.Cover);
            if (cover >= 0) return 1 + Beside(0, cover, LockPartKind.Screw);
            var locks = Array.FindAll(Parts, p => p.Kind == LockPartKind.Lock);
            int total = 0;
            foreach (LockPart d in locks)
            {
                int best = -1;
                foreach (int i in Circuit(0, d.No))
                {
                    if (Parts[i].Kind != LockPartKind.Wire && Parts[i].Kind != LockPartKind.Battery || Powered(1UL << i, d.No)) continue;
                    int cost = 1;
                    if (Parts[i].Kind == LockPartKind.Battery) cost += Beside(0, i, LockPartKind.Screw);
                    if (best < 0 || cost < best) best = cost;
                }
                if (best < 0) return -1;
                total += 1 + best;
            }
            return total;
        }


        public int[] ShortestPath(ulong from)
        {
            var seen = new Dictionary<ulong, int[]> { { from, new int[0] } };
            var todo = new Queue<ulong>(seen.Keys);
            while (todo.Count > 0)
            {
                ulong off = todo.Dequeue();
                for (int no = 0; no < Parts.Length; no++)
                {
                    if (Try(off, no) != LockTouch.Off) continue;
                    var path = new List<int>(seen[off]) { no }.ToArray();
                    if (Opens(off, no)) return path;
                    ulong next = off | 1UL << no;
                    if (!seen.ContainsKey(next)) { seen[next] = path; todo.Enqueue(next); }
                }
            }
            return null;
        }

        private int Beside(ulong off, int no, LockPartKind kind) { return _near[no].FindAll(i => Parts[i].Kind == kind && !IsOff(off, i)).Count; }


        private HashSet<int> Circuit(ulong off, int door)
        {
            var got = new HashSet<int>();
            if (IsOff(off, door)) return got;
            var todo = new Queue<int>();
            todo.Enqueue(door);
            while (todo.Count > 0)
                foreach (int i in _near[todo.Dequeue()])
                    if (i != door && !IsOff(off, i) && got.Add(i) && Parts[i].Kind == LockPartKind.Wire) todo.Enqueue(i);
            return got;
        }




        public static LockBoard Make(ulong seed, bool cover, bool big, int lo, int hi)
        {
            var rng = new Rng(seed);
            int steps = lo + rng.Next(hi - lo + 1);
            bool cut = rng.Next(10) < CutBoards;
            while (true)
            {
                var l = new Layer(big ? 10 : 9, big ? 8 : 7, rng);
                LockBoard b = cover ? l.CoverBoard(steps) : l.LockedBoard(steps, cut);
                if (b != null) return b;
            }
        }




        private bool Fair(int steps)
        {
            var locks = Array.FindAll(Parts, p => p.Kind == LockPartKind.Lock);
            var circuits = Array.ConvertAll(locks, d => Circuit(0, d.No));
            if (locks.Any(d => !Powered(0, d.No)) || locks.Length > 1 && circuits[0].Overlaps(circuits[1])) return false;
            var live = new HashSet<int>(circuits.SelectMany(c => c));
            foreach (LockPart p in Parts)
            {
                if (p.Kind != LockPartKind.Screw) continue;
                int batteries = _near[p.No].Count(k => Parts[k].Kind == LockPartKind.Battery);
                if (batteries > 1 || batteries == 1 && live.Contains(p.No)) return false;
            }
            return Steps() == steps;
        }


        private bool MustCut(int door) { return Circuit(0, door).All(i => Parts[i].Kind != LockPartKind.Battery || Beside(0, i, LockPartKind.Screw) > 0 || Powered(1UL << i, door)); }


        private sealed class Layer
        {
            private readonly int _w, _h;
            private readonly Rng _rng;
            private readonly List<LockPart> _parts = new List<LockPart>();

            internal Layer(int w, int h, Rng rng) { _w = w; _h = h; _rng = rng; }

            internal LockBoard CoverBoard(int steps)
            {
                LockPart cover = Put(LockPartKind.Cover, 2 + _rng.Next(_w - 6), 2 + _rng.Next(_h - 6), 3, 3);
                List<LockPart> slots = Around(cover);
                for (int i = 1; i < steps; i++) Put(LockPartKind.Screw, Draw(slots));
                for (int i = 0; i < 4; i++) Scatter(LockPartKind.Plate, _rng.Next(2) == 0 ? new[] { 2, 3 } : new[] { 3, 2 }, 0);
                return new LockBoard(_w, _h, _parts);
            }





            internal LockBoard LockedBoard(int steps, bool wantCut)
            {
                int locks = steps >= 4 ? 2 : 1, extra = steps - 2 * locks;
                int cut = wantCut && locks == 2 && extra <= MostPins ? _rng.Next(2) : -1;
                int first = locks == 1 ? extra : cut >= 0 ? (cut == 0 ? 0 : extra)
                    : Math.Max(0, extra - MostPins) + _rng.Next(Math.Min(MostPins, extra) - Math.Max(0, extra - MostPins) + 1);
                var doors = new List<LockPart>();
                for (int i = 0; i < locks; i++)
                {
                    int x = locks == 1 ? 2 + _rng.Next(_w - 5) : i == 0 ? 1 + _rng.Next(2) : _w - 4 + _rng.Next(2);
                    int y = 1 + _rng.Next(_h - 4);
                    if (!Room(x, y, 2, 3)) return null;
                    doors.Add(Put(LockPartKind.Lock, x, y, 2, 3));
                }
                for (int i = 0; i < locks; i++) if (!Feed(doors[i], i == 0 ? first : extra - first, i == cut)) return null;

                foreach (LockPart door in doors) for (int i = _rng.Next(locks == 1 ? 3 : 2); i > 0; i--) if (!Dead(door)) return null;
                for (int i = 1 + _rng.Next(3); i > 0; i--) Circuits();
                var b = new LockBoard(_w, _h, _parts);
                return b.Fair(steps) && (cut < 0 || b.MustCut(doors[cut].No)) ? b : null;
            }


            private bool Feed(LockPart door, int pins, bool cut)
            {
                if (cut)
                {
                    int held = 1 + _rng.Next(2);
                    return _rng.Next(2) == 0 ? Line(door, held) : Fork(door, held);
                }
                if (pins == 0)
                {
                    int kind = _rng.Next(3);
                    return kind == 0 ? Battery(door, 0) != null : kind == 1 ? Line(door, _rng.Next(3)) : Fork(door, _rng.Next(3));
                }
                if (_rng.Next(2) == 0) return Battery(door, pins) != null;
                return Twin(door, pins);
            }


            private bool Twin(LockPart door, int pins)
            {
                int side = _rng.Next(2) == 0 ? 1 : -1, x = side > 0 ? door.X + door.W : door.X - 1, y = door.Y + _rng.Next(2), n = 1 + _rng.Next(2);
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        if (!Room(x + i * side, y + k, 1, 1)) return false;
                        Put(LockPartKind.Wire, x + i * side, y + k, 1, 1);
                    }
                if (!Room(x + n * side, y, 1, 2)) return false;
                LockPart battery = Put(LockPartKind.Battery, x + n * side, y, 1, 2);
                Dress(battery, pins);
                return true;
            }


            private bool Line(LockPart door, int pins)
            {
                LockPart end = Walk(door, 1 + _rng.Next(3));
                if (end == null || Battery(end, pins) == null) return false;
                if (_rng.Next(5) < 2) Battery(_parts.FindLast(p => p.Kind == LockPartKind.Wire), pins);
                return true;
            }


            private bool Fork(LockPart door, int pins)
            {
                int side = _rng.Next(2) == 0 ? 1 : -1, x = side > 0 ? door.X + door.W : door.X - 1;
                foreach (int[] c in new[] { new[] { 0, 0 }, new[] { 0, 2 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 1, 2 } })
                    if (!Room(x + c[0] * side, door.Y + c[1], 1, 1)) return false; else Put(LockPartKind.Wire, x + c[0] * side, door.Y + c[1], 1, 1);
                LockPart end = _parts.Find(p => p.Has(x + side, door.Y + 1));
                if (_rng.Next(2) == 0) end = Walk(end, 1);
                return end != null && Battery(end, pins) != null;
            }

            private bool Dead(LockPart door)
            {
                LockPart end = Walk(door, 1 + _rng.Next(2));
                return end != null && Beside(end, LockPartKind.Circuit, new[] { 2, 1 }) != null;
            }


            private LockPart Battery(LockPart from, int pins)
            {
                LockPart b = Beside(from, LockPartKind.Battery, new[] { 1, 2 });
                if (b == null) return null;
                Dress(b, pins);
                return b;
            }


            private void Dress(LockPart battery, int pins)
            {
                battery.Look = _rng.Next(2);
                List<LockPart> slots = Around(battery);
                slots.RemoveAll(c => _parts.Exists(p => (p.Kind == LockPartKind.Lock || p.Kind == LockPartKind.Wire) && p.Touches(c)));
                for (; pins > 0 && slots.Count > 0; pins--) Put(LockPartKind.Screw, Draw(slots));
            }


            private LockPart Walk(LockPart from, int n)
            {
                for (; n > 0; n--)
                {
                    List<LockPart> slots = Around(from);
                    if (slots.Count == 0) return null;
                    from = Put(LockPartKind.Wire, Draw(slots));
                }
                return from;
            }

            private void Circuits() { Scatter(LockPartKind.Circuit, _rng.Next(2) == 0 ? new[] { 3, 2 } : new[] { 2, 2 }, 1); }


            private void Scatter(LockPartKind kind, int[] size, int gap)
            {
                for (int i = 0; i < 20; i++)
                {
                    int x = _rng.Next(_w - size[0] + 1), y = _rng.Next(_h - size[1] + 1);
                    if (!Room(x, y, size[0], size[1])) continue;
                    var at = new LockPart { X = x, Y = y, W = size[0], H = size[1] };
                    if (gap > 0 && _parts.Exists(p => p.Kind == LockPartKind.Wire && p.Touches(at))) continue;
                    Put(kind, x, y, size[0], size[1]);
                    return;
                }
            }


            private LockPart Beside(LockPart from, LockPartKind kind, int[] size)
            {
                var ok = new List<LockPart>();
                for (int y = from.Y - size[1]; y <= from.Y + from.H; y++)
                    for (int x = from.X - size[0]; x <= from.X + from.W; x++)
                    {
                        var p = new LockPart { X = x, Y = y, W = size[0], H = size[1] };
                        if (Room(x, y, size[0], size[1]) && p.Touches(from)) ok.Add(p);
                    }
                return ok.Count == 0 ? null : Put(kind, Draw(ok));
            }


            private List<LockPart> Around(LockPart p)
            {
                var l = new List<LockPart>();
                for (int y = p.Y - 1; y <= p.Y + p.H; y++)
                    for (int x = p.X - 1; x <= p.X + p.W; x++)
                    {
                        var c = new LockPart { X = x, Y = y, W = 1, H = 1 };
                        if (Room(x, y, 1, 1) && c.Touches(p)) l.Add(c);
                    }
                return l;
            }

            private bool Room(int x, int y, int w, int h)
            {
                return x >= 0 && y >= 0 && x + w <= _w && y + h <= _h && !_parts.Exists(p => x < p.X + p.W && p.X < x + w && y < p.Y + p.H && p.Y < y + h);
            }

            private LockPart Draw(List<LockPart> from)
            {
                int i = _rng.Next(from.Count);
                LockPart p = from[i];
                from.RemoveAt(i);
                return p;
            }

            private LockPart Put(LockPartKind kind, LockPart at) { return Put(kind, at.X, at.Y, at.W, at.H); }

            private LockPart Put(LockPartKind kind, int x, int y, int w, int h)
            {
                var p = new LockPart { Kind = kind, X = x, Y = y, W = w, H = h };
                _parts.Add(p);
                return p;
            }
        }
    }
}
