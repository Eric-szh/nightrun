using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    public struct Pos : IEquatable<Pos>
    {
        public int X;
        public int Y;

        public Pos(int x, int y) { X = x; Y = y; }

        public bool Equals(Pos o) { return X == o.X && Y == o.Y; }
        public override bool Equals(object o) { return o is Pos && Equals((Pos)o); }
        public override int GetHashCode() { return X * 397 ^ Y; }
        public override string ToString() { return "(" + X + "," + Y + ")"; }

        public static bool operator ==(Pos a, Pos b) { return a.X == b.X && a.Y == b.Y; }
        public static bool operator !=(Pos a, Pos b) { return !(a == b); }
        public static Pos operator +(Pos a, Pos b) { return new Pos(a.X + b.X, a.Y + b.Y); }
        public static Pos operator -(Pos a, Pos b) { return new Pos(a.X - b.X, a.Y - b.Y); }
    }


    public enum Dir { Right = 0, Down = 1, Left = 2, Up = 3 }

    public static class DirUtil
    {
        private static readonly Pos[] Vec = { new Pos(1, 0), new Pos(0, 1), new Pos(-1, 0), new Pos(0, -1) };

        public static Pos ToVec(Dir d) { return Vec[(int)d]; }


        public static Dir Toward(Pos from, Pos to, Dir fallback)
        {
            int dx = to.X - from.X, dy = to.Y - from.Y;
            if (dx == 0 && dy == 0) return fallback;
            if (Math.Abs(dx) >= Math.Abs(dy)) return dx > 0 ? Dir.Right : Dir.Left;
            return dy > 0 ? Dir.Down : Dir.Up;
        }
    }



    public enum Terrain : byte { Floor = 0, HalfCover = 1, FullCover = 2, Void = 3 }


    public enum Sight { Clear, Grazed, Blocked }


    public sealed class Grid
    {
        private static readonly Pos[] N4 = { new Pos(1, 0), new Pos(0, 1), new Pos(-1, 0), new Pos(0, -1) };
        private static readonly Pos[] N8 =
        {
            new Pos(1, 0), new Pos(0, 1), new Pos(-1, 0), new Pos(0, -1),
            new Pos(1, 1), new Pos(-1, 1), new Pos(-1, -1), new Pos(1, -1)
        };

        public readonly int W;
        public readonly int H;
        public readonly bool Diagonal;
        private readonly Terrain[] _cells;

        public Grid(int w, int h, bool diagonal)
        {
            W = w; H = h; Diagonal = diagonal;
            _cells = new Terrain[w * h];
        }

        public int Count { get { return _cells.Length; } }
        public Pos[] Steps { get { return Diagonal ? N8 : N4; } }

        public bool InBounds(Pos p) { return p.X >= 0 && p.Y >= 0 && p.X < W && p.Y < H; }
        public int Index(Pos p) { return p.Y * W + p.X; }
        public Pos At(int index) { return new Pos(index % W, index / W); }

        public Terrain Get(Pos p) { return _cells[Index(p)]; }
        public void Set(Pos p, Terrain t) { _cells[Index(p)] = t; }


        public int[] Broken = new int[0];


        public Grid Copy()
        {
            var g = new Grid(W, H, Diagonal) { WallCore = WallCore, Broken = Broken };
            Array.Copy(_cells, g._cells, _cells.Length);
            return g;
        }

        public bool Walkable(Pos p) { return InBounds(p) && _cells[Index(p)] == Terrain.Floor; }





        public int Distance(Pos a, Pos b)
        {
            int dx = Math.Abs(a.X - b.X), dy = Math.Abs(a.Y - b.Y);
            return Diagonal ? Math.Max(dx, dy) : dx + dy;
        }




        public static bool PointBlank(Pos a, Pos b)
        {
            return Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) <= 1;
        }






        public bool Within(Pos a, Pos b, int r)
        {
            if (r < 0) return false;
            return WithinHalves(a, b, 2 * r);
        }


        public bool WithinHalves(Pos a, Pos b, int halves)
        {
            if (halves < 0) return false;
            long dx = a.X - b.X, dy = a.Y - b.Y, k = halves + 1;
            return 4 * (dx * dx + dy * dy) <= k * k;
        }






        public int RangeCells(Pos a, Pos b)
        {
            long dx = a.X - b.X, dy = a.Y - b.Y, d2 = dx * dx + dy * dy;
            int r = (int)Math.Sqrt(d2);
            while (4 * d2 > (2L * r + 1) * (2L * r + 1)) r++;
            while (r > 0 && 4 * d2 <= (2L * r - 1) * (2L * r - 1)) r--;
            return r;
        }


        public bool Touches(Pos a, Pos b) { return a == b || Adjacent(a, b); }


        public bool Reaches(Pos a, Pos b, int r) { return r == 1 ? Touches(a, b) : Within(a, b, r); }






        public bool Adjacent(Pos a, Pos b)
        {
            if (Diagonal) return Distance(a, b) == 1;
            int dx = Math.Abs(a.X - b.X), dy = Math.Abs(a.Y - b.Y);
            if (Math.Max(dx, dy) != 1) return false;
            if (dx == 1 && dy == 1 && Solid(new Pos(a.X, b.Y)) && Solid(new Pos(b.X, a.Y))) return false;
            return true;
        }

        private bool Solid(Pos p)
        {
            if (!InBounds(p)) return true;
            Terrain t = _cells[Index(p)];
            return t == Terrain.FullCover || t == Terrain.Void;
        }





        public int[] Flood(Pos start, Func<Pos, bool> blocked, int maxSteps, int[] parent)
        {
            int n = _cells.Length;
            int[] dist = new int[n];
            for (int i = 0; i < n; i++) dist[i] = -1;
            int[] queue = new int[n];
            int head = 0, tail = 0;
            int s = Index(start);
            dist[s] = 0;
            if (parent != null) parent[s] = -1;
            queue[tail++] = s;
            Pos[] steps = Steps;
            while (head < tail)
            {
                int cur = queue[head++];
                if (dist[cur] >= maxSteps) continue;
                Pos cp = At(cur);
                for (int k = 0; k < steps.Length; k++)
                {
                    Pos np = cp + steps[k];
                    if (!Walkable(np)) continue;
                    int ni = Index(np);
                    if (dist[ni] >= 0) continue;
                    if (blocked != null && blocked(np)) continue;
                    dist[ni] = dist[cur] + 1;
                    if (parent != null) parent[ni] = cur;
                    queue[tail++] = ni;
                }
            }
            return dist;
        }


        public List<Pos> WayBack(int[] parent, Pos from, Pos to)
        {
            var path = new List<Pos>();
            int start = Index(from);
            for (int i = Index(to); i != start; i = parent[i]) path.Add(At(i));
            path.Reverse();
            return path;
        }




        public List<Pos> LeastBad(Pos from, Func<Pos, bool> there, Func<Pos, bool> blocked, HashSet<Pos> bad, int maxSteps)
        {
            if (there(from)) return new List<Pos>();
            int n = _cells.Length;
            var open = new bool[n];
            var goal = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Pos p = At(i);
                open[i] = Walkable(p) && (blocked == null || !blocked(p));
                goal[i] = open[i] && there(p);
            }

            int[] cost = new int[n], best = new int[n];
            for (int i = 0; i < n; i++) cost[i] = best[i] = int.MaxValue;
            cost[Index(from)] = best[Index(from)] = 0;
            bool better = true;
            var back = new List<int[]>();
            int end = -1, endAt = 0, least = int.MaxValue;
            for (int k = 1; k <= maxSteps && better && least > 0; k++)
            {
                int[] next = new int[n], parent = new int[n];
                for (int i = 0; i < n; i++) next[i] = int.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (cost[i] >= least) continue;
                    foreach (Pos d in Steps)
                    {
                        Pos p = At(i) + d;
                        if (!InBounds(p) || !open[Index(p)]) continue;
                        int j = Index(p), c = cost[i] + (bad.Contains(p) ? 1 : 0);
                        if (c >= next[j]) continue;
                        next[j] = c;
                        parent[j] = i;
                    }
                }
                back.Add(parent);
                cost = next;
                better = false;
                for (int i = 0; i < n; i++)
                {
                    if (cost[i] < best[i]) { best[i] = cost[i]; better = true; }
                    if (goal[i] && cost[i] < least) { least = cost[i]; end = i; endAt = k; }
                }
            }
            if (end < 0) return null;
            var path = new List<Pos>();
            for (int k = endAt, i = end; k > 0; i = back[--k][i]) path.Add(At(i));
            path.Reverse();
            return path;
        }





        public void Spread(Pos start, Func<Pos, bool> blocked, int maxSteps, int[] best, List<int> found)
        {
            int s = Index(start);
            if (best[s] == int.MaxValue) found.Add(s);
            best[s] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(s);
            Pos[] steps = Steps;
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int next = best[cur] + 1;
                if (next > maxSteps) continue;
                Pos cp = At(cur);
                for (int k = 0; k < steps.Length; k++)
                {
                    Pos np = cp + steps[k];
                    if (!Walkable(np)) continue;
                    int ni = Index(np);
                    if (best[ni] <= next || (blocked != null && blocked(np))) continue;
                    if (best[ni] == int.MaxValue) found.Add(ni);
                    best[ni] = next;
                    queue.Enqueue(ni);
                }
            }
        }






        public double WallCore = 0.5;


        public bool LineOfSight(Pos a, Pos b) { return LineOfSight(a, b, null); }


        public bool LineOfSight(Pos a, Pos b, Func<Pos, bool> blocks)
        {
            Pos at;
            return Trace(a, b, blocks, out at) != Sight.Blocked;
        }




        public bool TraceSight(Pos a, Pos b, Func<Pos, bool> blocks, out Pos blockedAt)
        {
            return Trace(a, b, blocks, out blockedAt) != Sight.Blocked;
        }









        public Sight Trace(Pos a, Pos b, Func<Pos, bool> blocks, out Pos blockedAt)
        {
            return Trace(a, b, blocks, out blockedAt, null);
        }


        public Sight Trace(Pos a, Pos b, Func<Pos, bool> blocks, out Pos blockedAt, List<Pos> grazedCells)
        {
            blockedAt = b;
            if (a == b) return Sight.Clear;
            double ax = a.X + 0.5, ay = a.Y + 0.5;
            double dx = b.X - a.X, dy = b.Y - a.Y;
            int x0 = Math.Min(a.X, b.X), x1 = Math.Max(a.X, b.X);
            int y0 = Math.Min(a.Y, b.Y), y1 = Math.Max(a.Y, b.Y);
            double half = WallCore / 2.0, bestT = double.MaxValue;
            bool grazed = false, blocked = false;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if ((x == a.X && y == a.Y) || (x == b.X && y == b.Y)) continue;
                    if (!BlocksSight(x, y, blocks)) continue;
                    double tin, tout;



                    double cx0 = BlocksSight(x - 1, y, blocks) ? x : x + 0.5 - half;
                    double cx1 = BlocksSight(x + 1, y, blocks) ? x + 1 : x + 0.5 + half;
                    double cy0 = BlocksSight(x, y - 1, blocks) ? y : y + 0.5 - half;
                    double cy1 = BlocksSight(x, y + 1, blocks) ? y + 1 : y + 0.5 + half;
                    if (Clip(ax, ay, dx, dy, cx0, cy0, cx1, cy1, out tin, out tout) && tout - tin > 1e-9)
                    {
                        blocked = true;
                        if (tin < bestT) { bestT = tin; blockedAt = new Pos(x, y); }
                    }

                    else if (Clip(ax, ay, dx, dy, x, y, x + 1, y + 1, out tin, out tout) && tout - tin >= -1e-9)
                    {
                        grazed = true;
                        if (grazedCells != null) grazedCells.Add(new Pos(x, y));
                    }
                }
            if (blocked) return Sight.Blocked;
            return grazed ? Sight.Grazed : Sight.Clear;
        }







        public List<Pos> BulletPath(Pos a, Pos aim, int beyond, Func<Pos, bool> blocks, out bool wall)
        {
            wall = false;
            if (a == aim) return new List<Pos>();
            double len = Math.Sqrt((aim.X - a.X) * (aim.X - a.X) + (aim.Y - a.Y) * (aim.Y - a.Y));
            double maxT = (len + Math.Max(0, beyond)) / len;
            return SegmentCells(a, (aim.X - a.X) * maxT, (aim.Y - a.Y) * maxT, blocks, out wall);
        }







        public List<Pos> BulletRay(Pos a, double angle, double length, Func<Pos, bool> blocks, out bool wall, out double reach, double offX = 0, double offY = 0)
        {
            wall = false;
            reach = 0;
            if (length <= 0) return new List<Pos>();
            double dx = Math.Cos(angle) * length, dy = Math.Sin(angle) * length, stop;
            List<Pos> cells = SegmentCells(a, dx, dy, blocks, out wall, out stop, offX, offY);
            if (wall) { reach = stop * length; return cells; }
            double tin, tout;
            reach = Clip(a.X + 0.5 + offX, a.Y + 0.5 + offY, dx, dy, 0, 0, W, H, out tin, out tout) ? Math.Max(0, tout) * length : 0;
            return cells;
        }

        private List<Pos> SegmentCells(Pos a, double dx, double dy, Func<Pos, bool> blocks, out bool wall)
        {
            double stop;
            return SegmentCells(a, dx, dy, blocks, out wall, out stop);
        }


        private List<Pos> SegmentCells(Pos a, double dx, double dy, Func<Pos, bool> blocks, out bool wall, out double stop, double offX = 0, double offY = 0)
        {
            var cells = new List<Pos>();
            wall = false;
            double ax = a.X + 0.5 + offX, ay = a.Y + 0.5 + offY;
            int x0 = (int)Math.Floor(Math.Min(ax, ax + dx)), x1 = (int)Math.Floor(Math.Max(ax, ax + dx));
            int y0 = (int)Math.Floor(Math.Min(ay, ay + dy)), y1 = (int)Math.Floor(Math.Max(ay, ay + dy));
            double half = WallCore / 2.0;
            var hits = new List<KeyValuePair<double, Pos>>();
            double stopAt = double.MaxValue;
            Pos stopCell = a;
            for (int y = Math.Max(0, y0); y <= Math.Min(H - 1, y1); y++)
                for (int x = Math.Max(0, x0); x <= Math.Min(W - 1, x1); x++)
                {
                    if (x == a.X && y == a.Y) continue;
                    double tin, tout;
                    if (!Clip(ax, ay, dx, dy, x, y, x + 1, y + 1, out tin, out tout) || tout - tin <= 1e-9) continue;
                    if (BlocksSight(x, y, blocks))
                    {
                        double cx0 = BlocksSight(x - 1, y, blocks) ? x : x + 0.5 - half;
                        double cx1 = BlocksSight(x + 1, y, blocks) ? x + 1 : x + 0.5 + half;
                        double cy0 = BlocksSight(x, y - 1, blocks) ? y : y + 0.5 - half;
                        double cy1 = BlocksSight(x, y + 1, blocks) ? y + 1 : y + 0.5 + half;
                        double cin, cout;
                        if (Clip(ax, ay, dx, dy, cx0, cy0, cx1, cy1, out cin, out cout) && cout - cin > 1e-9 && cin < stopAt)
                        {
                            stopAt = cin;
                            stopCell = new Pos(x, y);
                        }
                        continue;
                    }
                    hits.Add(new KeyValuePair<double, Pos>(tin, new Pos(x, y)));
                }
            hits.Sort((p, q) => p.Key.CompareTo(q.Key));
            foreach (KeyValuePair<double, Pos> h in hits)
            {
                if (h.Key >= stopAt) break;
                cells.Add(h.Value);
            }
            if (stopAt < double.MaxValue) { cells.Add(stopCell); wall = true; }
            stop = stopAt < double.MaxValue ? stopAt : 1.0;
            return cells;
        }


        private bool BlocksSight(int x, int y, Func<Pos, bool> blocks)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return false;
            Terrain t = _cells[y * W + x];
            return t == Terrain.FullCover || t == Terrain.Void || (blocks != null && blocks(new Pos(x, y)));
        }


        private static bool Clip(double ax, double ay, double dx, double dy, double minX, double minY, double maxX, double maxY, out double tin, out double tout)
        {
            tin = 0; tout = 1;
            return Slab(ax, dx, minX, maxX, ref tin, ref tout) && Slab(ay, dy, minY, maxY, ref tin, ref tout) && tout - tin >= -1e-9;
        }

        private static bool Slab(double a, double d, double lo, double hi, ref double tin, ref double tout)
        {
            const double eps = 1e-9;
            if (Math.Abs(d) < eps) return a >= lo - eps && a <= hi + eps;
            double t1 = (lo - a) / d, t2 = (hi - a) / d;
            if (t1 > t2) { double tmp = t1; t1 = t2; t2 = tmp; }
            if (t1 > tin) tin = t1;
            if (t2 < tout) tout = t2;
            return tout - tin >= -eps;
        }


        private static readonly Pos[] Orth = { new Pos(0, -1), new Pos(1, 0), new Pos(0, 1), new Pos(-1, 0) };










        public Pos ShotOrigin(Pos stand, Pos at, Func<Pos, bool> blocks, Func<Pos, bool> occupied)
        {
            Pos blockedAt;
            if (Trace(stand, at, blocks, out blockedAt) != Sight.Blocked) return stand;
            foreach (Pos c in PeekCells(stand, blocks))
            {
                if (c == at || (occupied != null && occupied(c))) continue;


                if (Trace(c, at, blocks, out blockedAt) == Sight.Clear) return c;
            }
            return stand;
        }


        public List<Pos> PeekCells(Pos stand, Func<Pos, bool> blocks)
        {
            var list = new List<Pos>();
            foreach (Pos d in Orth)
            {
                Pos c = stand + d, side = new Pos(d.Y, d.X);

                if (!WallAt(stand + side, blocks) && !WallAt(stand - side, blocks)) continue;
                if (!Walkable(c) || (blocks != null && blocks(c))) continue;
                list.Add(c);
            }
            return list;
        }


        private bool WallAt(Pos p, Func<Pos, bool> blocks)
        {
            if (!InBounds(p)) return false;
            return Get(p) == Terrain.FullCover || (blocks != null && blocks(p));
        }
    }
}
