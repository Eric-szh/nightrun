using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public struct CoverShot
    {

        public bool Any;

        public double Hit;

        public double Stuck;

        public Pos StuckCell;

        public double CAng, Dist;

        public double Ring, Cx, Cy;

        public double HitLo, HitHi, StuckLo, StuckHi;
    }










    public static class CoverGeometry
    {
        private struct Solid { public double X0, Y0, X1, Y1, Top; public Pos Cell; }
        private struct Rect { public double X0, X1, Y0, Y1; }

        private static readonly Pos[] Orth = { new Pos(0, -1), new Pos(1, 0), new Pos(0, 1), new Pos(-1, 0) };


        public static bool Blocks(Grid g, Func<Pos, bool> doors, Pos p)
        {
            if (!g.InBounds(p)) return false;
            Terrain t = g.Get(p);
            return t == Terrain.FullCover || t == Terrain.Void || (doors != null && doors(p));
        }


        private static bool LeanWall(Grid g, Func<Pos, bool> doors, Pos p)
        {
            if (!g.InBounds(p)) return false;
            return g.Get(p) == Terrain.FullCover || (doors != null && doors(p));
        }


        public static bool Crouched(Grid g, Pos at)
        {
            foreach (Pos d in Orth)
            {
                Pos n = at + d;
                if (g.InBounds(n) && g.Get(n) == Terrain.HalfCover) return true;
            }
            return false;
        }


        public static void BodyCenter(RulesConfig c, Grid g, Func<Pos, bool> doors, Pos at, out double x, out double y)
        {
            x = at.X; y = at.Y;
            foreach (Pos d in Orth)
                if (LeanWall(g, doors, at + d)) { x += c.WallLean * d.X; y += c.WallLean * d.Y; }
        }


        public static List<Pos> BoxesBeside(Grid g, Pos at)
        {
            var list = new List<Pos>();
            foreach (Pos d in Orth)
            {
                Pos n = at + d;
                if (g.InBounds(n) && g.Get(n) == Terrain.HalfCover) list.Add(n);
            }
            return list;
        }




        public static double BoxEntry(RulesConfig c, Pos box, double ox, double oy, double dx, double dy)
        {
            double h = c.BoxSize / 2.0, tin = double.NegativeInfinity, tout = double.PositiveInfinity;
            double[] o = { ox, oy }, d = { dx, dy }, ctr = { box.X, box.Y };
            for (int k = 0; k < 2; k++)
            {
                if (Math.Abs(d[k]) < 1e-12) { if (Math.Abs(o[k] - ctr[k]) >= h) return double.PositiveInfinity; continue; }
                double a = (ctr[k] - h - o[k]) / d[k], b = (ctr[k] + h - o[k]) / d[k];
                if (a > b) { double s = a; a = b; b = s; }
                tin = Math.Max(tin, a); tout = Math.Min(tout, b);
            }
            if (tout - tin <= 1e-9 || tout <= 1e-9) return double.PositiveInfinity;
            return Math.Max(0, tin);
        }




        public static double RingFor(RulesConfig c, double p0)
        {
            double w = Ballistics.HalfWidth(c), H = c.StandHeight;
            if (p0 >= 100.0) return w * 100.0 / p0;
            if (p0 <= 1e-9) return 1e6;
            double want = p0 / 100.0, lo = w, hi = 1e4;
            var body = new[] { new Rect { X0 = -w, X1 = w, Y0 = 0, Y1 = H } };
            for (int i = 0; i < 100; i++)
            {
                double m = 0.5 * (lo + hi);
                if (Frac(0, H / 2.0, m, body) > want) lo = m; else hi = m;
            }
            return 0.5 * (lo + hi);
        }





        public static CoverShot Solve(RulesConfig c, Grid g, Func<Pos, bool> doors, double ox, double oy, Pos at, double p0, bool noBoxes)
        {
            var o = new CoverShot();
            var solids = new List<Solid>();
            var seen = new HashSet<Pos>();
            bool crouch = false;
            foreach (Pos d in Orth)
            {
                Pos n = at + d;
                if (!g.InBounds(n)) continue;
                if (g.Get(n) == Terrain.HalfCover)
                {
                    if (noBoxes) continue;
                    crouch = true;
                    double h = c.BoxSize / 2.0;
                    solids.Add(new Solid { X0 = n.X - h, X1 = n.X + h, Y0 = n.Y - h, Y1 = n.Y + h, Top = c.BoxHeight, Cell = n });
                    continue;
                }
                if (!Blocks(g, doors, n)) continue;
                AddWall(c, g, doors, n, solids, seen);
                foreach (Pos d2 in Orth)
                {
                    Pos m = n + d2;
                    if (m != at && Blocks(g, doors, m)) AddWall(c, g, doors, m, solids, seen);
                }
            }
            if (solids.Count == 0 && !crouch) return o;
            double bx, by;
            BodyCenter(c, g, doors, at, out bx, out by);
            double vx = bx - ox, vy = by - oy, D = Math.Sqrt(vx * vx + vy * vy);
            if (D < 1e-6) return o;
            o.Any = true;
            double ux = vx / D, uy = vy / D;
            o.CAng = Math.Atan2(vy, vx);
            o.Dist = D;
            double w = Ballistics.HalfWidth(c), H = crouch ? c.CrouchHeight : c.StandHeight;
            double pBody = Math.Min(100.0, p0);
            if (p0 <= 1e-9) { o.Hit = 0; o.Ring = 1e6; o.StuckCell = at; return o; }
            double r = RingFor(c, p0);
            o.Ring = r;


            var occ = new List<Solid>();
            foreach (Solid s in solids)
            {
                double lo, hi;
                if (!Project(s, ox, oy, ux, uy, D, out lo, out hi)) continue;
                occ.Add(new Solid { X0 = lo, X1 = hi, Top = s.Top, Cell = s.Cell });
            }

            List<Rect> body = Exposed(occ, w, H);
            double bestF = -1, bcx = 0, bcy = H / 2.0;
            const int N = 16;
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    double x = -w + 2 * w * i / N, y = H * j / N;
                    double f = Frac(x, y, r, body);
                    if (Better(f, x, y, bestF, bcx, bcy, H)) { bestF = f; bcx = x; bcy = y; }
                }
            double step = Math.Max(2 * w, H) / N;
            while (step > 1e-4)
            {
                bool moved = false;
                for (int k = 0; k < 4; k++)
                {
                    double x = bcx + (k == 0 ? step : k == 1 ? -step : 0), y = bcy + (k == 2 ? step : k == 3 ? -step : 0);
                    if (x < -w - 1e-12 || x > w + 1e-12 || y < -1e-12 || y > H + 1e-12) continue;
                    double f = Frac(x, y, r, body);
                    if (Better(f, x, y, bestF, bcx, bcy, H)) { bestF = f; bcx = x; bcy = y; moved = true; }
                }
                if (!moved) step /= 2;
            }
            o.Cx = bcx; o.Cy = bcy;
            double open = Frac(0, c.StandHeight / 2.0, r, new List<Rect> { new Rect { X0 = -w, X1 = w, Y0 = 0, Y1 = c.StandHeight } });

            o.Hit = bestF >= open - 1e-9 ? pBody : Math.Max(0, pBody - 100.0 * (open - bestF));

            double best = 0;
            o.StuckCell = at;
            var stuck = Columns(occ, bcx - r, bcx + r, double.PositiveInfinity, 0, true);
            o.Stuck = 100.0 * Frac(bcx, bcy, r, stuck);
            foreach (Solid s in occ)
            {
                double a = Frac(bcx, bcy, r, new List<Rect> { new Rect { X0 = s.X0, X1 = s.X1, Y0 = 0, Y1 = Math.Min(s.Top, bcy + r + 1) } });
                if (a > best + 1e-12) { best = a; o.StuckCell = s.Cell; o.StuckLo = Math.Max(s.X0, bcx - r); o.StuckHi = Math.Min(s.X1, bcx + r); }
            }
            o.HitLo = bcx; o.HitHi = bcx;
            bool anyRect = false;
            foreach (Rect q in body)
            {
                double lo = Math.Max(q.X0, bcx - r), hi = Math.Min(q.X1, bcx + r);
                if (hi <= lo) continue;
                if (!anyRect) { o.HitLo = lo; o.HitHi = hi; anyRect = true; }
                else { o.HitLo = Math.Min(o.HitLo, lo); o.HitHi = Math.Max(o.HitHi, hi); }
            }
            return o;
        }





        private static bool Better(double f, double x, double y, double bestF, double bx, double by, double H)
        {
            if (f > bestF + 1e-12) return true;
            if (f < bestF - 1e-12) return false;
            double c = H / 2.0;
            return x * x + (y - c) * (y - c) < bx * bx + (by - c) * (by - c) - 1e-12;
        }


        private static void AddWall(RulesConfig c, Grid g, Func<Pos, bool> doors, Pos p, List<Solid> solids, HashSet<Pos> seen)
        {
            if (!seen.Add(p)) return;
            double h = c.SightWallCore / 2.0;
            double x0 = Blocks(g, doors, new Pos(p.X - 1, p.Y)) ? p.X - 0.5 : p.X - h;
            double x1 = Blocks(g, doors, new Pos(p.X + 1, p.Y)) ? p.X + 0.5 : p.X + h;
            double y0 = Blocks(g, doors, new Pos(p.X, p.Y - 1)) ? p.Y - 0.5 : p.Y - h;
            double y1 = Blocks(g, doors, new Pos(p.X, p.Y + 1)) ? p.Y + 0.5 : p.Y + h;
            solids.Add(new Solid { X0 = x0, X1 = x1, Y0 = y0, Y1 = y1, Top = double.PositiveInfinity, Cell = p });
        }





        private static bool Project(Solid s, double ox, double oy, double ux, double uy, double D, out double lo, out double hi)
        {
            lo = double.PositiveInfinity; hi = double.NegativeInfinity;
            var poly = new List<double[]>
            {
                Local(s.X0, s.Y0, ox, oy, ux, uy), Local(s.X1, s.Y0, ox, oy, ux, uy),
                Local(s.X1, s.Y1, ox, oy, ux, uy), Local(s.X0, s.Y1, ox, oy, ux, uy),
            };
            poly = ClipDepth(poly, 1e-6, true);
            poly = ClipDepth(poly, D, false);
            foreach (double[] q in poly)
            {
                double u = D * q[1] / q[0];
                lo = Math.Min(lo, u); hi = Math.Max(hi, u);
            }
            return poly.Count > 0 && hi > lo;
        }


        private static double[] Local(double x, double y, double ox, double oy, double ux, double uy)
        {
            double qx = x - ox, qy = y - oy;
            return new[] { qx * ux + qy * uy, -qx * uy + qy * ux };
        }


        private static List<double[]> ClipDepth(List<double[]> poly, double cut, bool keepAbove)
        {
            var o = new List<double[]>();
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                double[] a = poly[i], b = poly[(i + 1) % n];
                bool ia = keepAbove ? a[0] >= cut : a[0] <= cut, ib = keepAbove ? b[0] >= cut : b[0] <= cut;
                if (ia) o.Add(a);
                if (ia != ib)
                {
                    double t = (cut - a[0]) / (b[0] - a[0]);
                    o.Add(new[] { cut, a[1] + t * (b[1] - a[1]) });
                }
            }
            return o;
        }


        private static List<Rect> Exposed(List<Solid> occ, double w, double H)
        {
            return Columns(occ, -w, w, H, 0, false);
        }





        private static List<Rect> Columns(List<Solid> occ, double x0, double x1, double H, double floor, bool stuck)
        {
            var xs = new List<double> { x0, x1 };
            foreach (Solid s in occ)
            {
                if (s.X0 > x0 && s.X0 < x1) xs.Add(s.X0);
                if (s.X1 > x0 && s.X1 < x1) xs.Add(s.X1);
            }
            xs.Sort();
            var o = new List<Rect>();
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                double a = xs[i], b = xs[i + 1];
                if (b - a < 1e-12) continue;
                double m = 0.5 * (a + b), top = floor;
                foreach (Solid s in occ)
                    if (s.X0 <= m && m <= s.X1) top = Math.Max(top, s.Top);
                if (stuck)
                {
                    if (top > floor) o.Add(new Rect { X0 = a, X1 = b, Y0 = floor, Y1 = top });
                }
                else if (top < H) o.Add(new Rect { X0 = a, X1 = b, Y0 = top, Y1 = H });
            }
            return o;
        }


        private static double Frac(double cx, double cy, double r, IList<Rect> rects)
        {
            double a = 0;
            foreach (Rect q in rects)
                a += DiscRect(q.X0 - cx, q.X1 - cx, Math.Min(q.Y0, 1e9) - cy, Math.Min(q.Y1, cy + r + 1) - cy, r);
            return a / (Math.PI * r * r);
        }


        private static double DiscRect(double x1, double x2, double y1, double y2, double r)
        {
            x1 = Math.Max(x1, -r); x2 = Math.Min(x2, r);
            if (x2 <= x1 || y2 <= y1) return 0;
            var bps = new List<double> { x1, x2 };
            foreach (double y in new[] { y1, y2 })
                if (Math.Abs(y) < r)
                {
                    double xx = Math.Sqrt(r * r - y * y);
                    if (xx > x1 && xx < x2) bps.Add(xx);
                    if (-xx > x1 && -xx < x2) bps.Add(-xx);
                }
            bps.Sort();
            double tot = 0;
            for (int i = 0; i + 1 < bps.Count; i++)
            {
                double a = bps[i], b = bps[i + 1];
                if (b - a <= 0) continue;
                double m = 0.5 * (a + b), s = Math.Sqrt(Math.Max(0, r * r - m * m));
                double top = Math.Min(s, y2), bot = Math.Max(-s, y1);
                if (top <= bot) continue;
                double sInt = Chord(b, r) - Chord(a, r);
                double hiI = s <= y2 ? sInt : y2 * (b - a);
                double loI = -s >= y1 ? -sInt : y1 * (b - a);
                tot += hiI - loI;
            }
            return tot;
        }


        private static double Chord(double x, double r)
        {
            double s = Math.Sqrt(Math.Max(0, r * r - x * x));
            return 0.5 * (x * s + r * r * Math.Asin(Math.Max(-1.0, Math.Min(1.0, x / r))));
        }
    }
}
