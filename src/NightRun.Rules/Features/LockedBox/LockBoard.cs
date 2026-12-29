using System;
using System.Collections.Generic;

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


        public bool Opens(int no) { return Parts[no].Kind == LockPartKind.Lock || Parts[no].Kind == LockPartKind.Cover; }


        public bool Powered(ulong off)
        {
            foreach (int i in Circuit(off)) if (Parts[i].Kind == LockPartKind.Battery) return true;
            return false;
        }


        public LockTouch Try(ulong off, int no)
        {
            LockPart p = no >= 0 && no < Parts.Length && !IsOff(off, no) ? Parts[no] : null;
            if (p == null) return LockTouch.Nothing;
            switch (p.Kind)
            {
                case LockPartKind.Screw: return Powered(off) && Circuit(off).Contains(no) ? LockTouch.Wrong : LockTouch.Off;
                case LockPartKind.Battery: if (Beside(off, no, LockPartKind.Screw) > 0) return LockTouch.Held; break;
                case LockPartKind.Lock:
                    if (Powered(off)) return LockTouch.Wrong;
                    return Beside(off, no, LockPartKind.Screw) + Beside(off, no, LockPartKind.Wire) > 0 ? LockTouch.Held : LockTouch.Off;
                case LockPartKind.Cover: return Beside(off, no, LockPartKind.Screw) > 0 ? LockTouch.Held : LockTouch.Off;
                case LockPartKind.Wire: break;
                default: return LockTouch.Nothing;
            }
            return Circuit(off).Contains(no) && Powered(off | 1UL << no) ? LockTouch.Wrong : LockTouch.Off;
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
            int door = Array.FindIndex(Parts, p => p.Kind == LockPartKind.Lock || p.Kind == LockPartKind.Cover);
            int around = 1 + Beside(0, door, LockPartKind.Screw) + Beside(0, door, LockPartKind.Wire);
            if (Parts[door].Kind == LockPartKind.Cover) return around;
            HashSet<int> live = Circuit(0);
            int best = -1;
            foreach (int i in live)
            {
                if (Parts[i].Kind != LockPartKind.Wire && Parts[i].Kind != LockPartKind.Battery || Powered(1UL << i)) continue;
                int cost = _near[door].Contains(i) && Parts[i].Kind == LockPartKind.Wire ? 0 : 1;
                if (Parts[i].Kind == LockPartKind.Battery)
                {
                    List<int> pins = _near[i].FindAll(k => Parts[k].Kind == LockPartKind.Screw);
                    if (pins.Exists(live.Contains)) continue;
                    cost += pins.Count;
                }
                if (best < 0 || cost < best) best = cost;
            }
            return best < 0 ? -1 : around + best;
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
                    if (Opens(no)) return path;
                    ulong next = off | 1UL << no;
                    if (!seen.ContainsKey(next)) { seen[next] = path; todo.Enqueue(next); }
                }
            }
            return null;
        }

        private int Beside(ulong off, int no, LockPartKind kind) { return _near[no].FindAll(i => Parts[i].Kind == kind && !IsOff(off, i)).Count; }


        private HashSet<int> Circuit(ulong off)
        {
            var got = new HashSet<int>();
            int door = Array.FindIndex(Parts, p => p.Kind == LockPartKind.Lock);
            if (door < 0 || IsOff(off, door)) return got;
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
            while (true)
            {
                var l = new Layer(big ? 10 : 9, big ? 8 : 7, rng);
                LockBoard b = cover ? l.CoverBoard(steps) : l.LockedBoard(steps);
                if (b != null) return b;
            }
        }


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

            internal LockBoard LockedBoard(int steps)
            {
                LockPart door = Put(LockPartKind.Lock, 2 + _rng.Next(_w - 5), 1 + _rng.Next(_h - 4), 2, 3);
                int kind = _rng.Next(3);
                bool fed = kind == 0 ? Battery(door) != null : kind == 1 ? Line(door) : Fork(door);
                if (!fed) return null;

                for (int i = _rng.Next(3); i > 0; i--) if (!Dead(door)) return null;
                int need = steps - new LockBoard(_w, _h, _parts).Steps();
                if (need < 0 || need > steps - LeastSteps) return null;
                List<LockPart> slots = Around(door);
                for (; need > 0; need--)
                {
                    if (slots.Count == 0) return null;
                    Put(LockPartKind.Screw, Draw(slots));
                }
                for (int i = 1 + _rng.Next(3); i > 0; i--) Circuits();
                var b = new LockBoard(_w, _h, _parts);
                return b.Powered(0) && b.Steps() == steps ? b : null;
            }


            private bool Line(LockPart door)
            {
                LockPart end = Walk(door, 1 + _rng.Next(3));
                if (end == null || Battery(end) == null) return false;
                if (_rng.Next(5) < 2) Battery(_parts.FindLast(p => p.Kind == LockPartKind.Wire));
                return true;
            }


            private bool Fork(LockPart door)
            {
                int side = _rng.Next(2) == 0 ? 1 : -1, x = side > 0 ? door.X + door.W : door.X - 1;
                foreach (int[] c in new[] { new[] { 0, 0 }, new[] { 0, 2 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 1, 2 } })
                    if (!Room(x + c[0] * side, door.Y + c[1], 1, 1)) return false; else Put(LockPartKind.Wire, x + c[0] * side, door.Y + c[1], 1, 1);
                LockPart end = _parts.Find(p => p.Has(x + side, door.Y + 1));
                if (_rng.Next(2) == 0) end = Walk(end, 1);
                return end != null && Battery(end) != null;
            }

            private bool Dead(LockPart door)
            {
                LockPart end = Walk(door, 1 + _rng.Next(2));
                return end != null && Beside(end, LockPartKind.Circuit, new[] { 2, 1 }) != null;
            }


            private LockPart Battery(LockPart from)
            {
                LockPart b = Beside(from, LockPartKind.Battery, new[] { 1, 2 });
                if (b == null) return null;
                b.Look = _rng.Next(2);
                List<LockPart> slots = Around(b);
                for (int i = _rng.Next(3); i > 0 && slots.Count > 0; i--) Put(LockPartKind.Screw, Draw(slots));
                return b;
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
