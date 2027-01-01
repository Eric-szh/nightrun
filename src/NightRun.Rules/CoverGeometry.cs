using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public struct CoverShot
    {

        public bool Any;

        public bool Crouch;

        public double Hit;

        public bool Shut;

        public double Bare;

        public BodyPart Aimed;

        public bool Solved { get { return Any || Aimed != BodyPart.None; } }

        public double Stuck;

        public Pos StuckCell;

        public double CAng, Dist;

        public double Ring, Cx, Cy;

        public double OpenLo, OpenHi;

        internal List<CoverGeometry.Solid> Occ;
    }












    public static class CoverGeometry
    {
        internal struct Solid { public double X0, Y0, X1, Y1, Top; public Pos Cell; }
        internal struct Rect { public double X0, X1, Y0, Y1; }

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





        internal static double BoxShade(RulesConfig c, double back, double far)
        {
            return Math.Max(0, c.MuzzleHeight - (c.MuzzleHeight - c.BoxHeight) * far / back);
        }




        public static double BoxEntry(RulesConfig c, Pos box, double ox, double oy, double dx, double dy, out double back)
        {
            back = double.PositiveInfinity;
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
            back = tout;
            return Math.Max(0, tin);
        }




        public static double RingFor(RulesConfig c, BodySize size, double p0, BodyPart part = BodyPart.None)
        {
            double x, y, snug;
            List<Limb> man = Upright(c, size, part, out x, out y, out snug);
            return RingFor(On(man, part), x, y, snug, p0);
        }


        private static double RingFor(List<Rect> aim, double x, double y, double snug, double p0)
        {
            if (p0 >= 100.0) return snug * 100.0 / p0;
            if (p0 <= 1e-9) return 1e6;
            double want = p0 / 100.0, lo = snug, hi = 1e4;
            for (int i = 0; i < 100; i++)
            {
                double m = 0.5 * (lo + hi);
                if (Frac(x, y, m, aim) > want) lo = m; else hi = m;
            }
            return 0.5 * (lo + hi);
        }


        private static double RingLike(RulesConfig c, BodySize size, double radius, double far)
        {
            BodySize man = BodySize.Man(c);
            if (size.Half == man.Half && size.Stand == man.Stand) return radius;
            double x, y, snug, mx, my, fit;
            Upright(c, man, BodyPart.None, out mx, out my, out fit);
            Upright(c, size, BodyPart.None, out x, out y, out snug);
            double want = radius <= fit ? fit / radius : 2 * Frac(mx, my, radius, Struck(c, man, far));
            if (want >= 1) return snug / want;
            List<Rect> half = Struck(c, size, far);

            double area = 0;
            foreach (Rect q in half) area += 2 * (q.X1 - q.X0) * (q.Y1 - q.Y0);
            double lo = snug, hi = Math.Max(snug, Math.Sqrt(area / (Math.PI * want)));
            double a = 2 * Frac(x, y, lo, half) - want, b = 2 * Frac(x, y, hi, half) - want, r = hi, was;
            if (a <= 0) return lo;
            int side = 0;
            do
            {
                was = r;
                r = (lo * b - hi * a) / (b - a);
                double m = 2 * Frac(x, y, r, half) - want;
                if (m > 0) { lo = r; a = m; if (side > 0) b *= 0.5; side = 1; }
                else { hi = r; b = m; if (side < 0) a *= 0.5; side = -1; }
            }
            while (hi - lo > 1e-7 && Math.Abs(r - was) > 1e-7);
            return r;
        }





        private static List<Rect> Struck(RulesConfig c, BodySize size, double far)
        {
            const int N = 12;
            double s = Math.Min(0.99, size.Half / far), w = size.Half / Math.Sqrt(1 - s * s);
            var l = new List<Rect>();
            for (int i = 0; i < N; i++)
            {
                double x0 = w * i / N, x1 = w * (i + 1) / N, u = 0.5 * (x0 + x1) / far, k = u * u;
                l.Add(new Rect { X0 = x0, X1 = x1, Y0 = -c.MuzzleHeight * k, Y1 = size.Stand * (1 + k) - c.MuzzleHeight * k });
            }
            return l;
        }


        private static List<Limb> Upright(RulesConfig c, BodySize size, BodyPart part, out double x, out double y, out double snug)
        {
            List<Limb> man = BodyParts.Split(c, size, size.Stand, part != BodyPart.None);
            Rect a = man.Find(l => l.Part == part).Area;
            x = 0.5 * (a.X0 + a.X1); y = 0.5 * (a.Y0 + a.Y1);
            snug = 0.5 * Math.Min(a.X1 - a.X0, a.Y1 - a.Y0);
            return man;
        }


        private static List<Rect> On(List<Limb> limbs, BodyPart part) { return limbs.FindAll(l => l.Part == part).ConvertAll(l => l.Area); }


        internal static List<Limb> Open(List<Solid> occ, List<Limb> limbs)
        {
            var o = new List<Limb>();
            foreach (Limb l in limbs)
                foreach (Rect r in Columns(occ, l.Area.X0, l.Area.X1, l.Area.Y1, l.Area.Y0, false)) o.Add(new Limb { Part = l.Part, Area = r });
            return o;
        }


        internal static bool Shows(RulesConfig c, Grid g, Func<Pos, bool> doors, double ox, double oy, Pos at, BodySize size, bool noBoxes, BodyPart part)
        {
            CoverShot o = View(c, g, doors, ox, oy, at, noBoxes);
            double x, y;
            return CenterOn(o.Occ, BodyParts.Split(c, size, size.Tall(o.Crouch), true), part, out x, out y) >= c.PartOpenLeast;
        }


        private static double CenterOn(List<Solid> occ, List<Limb> man, BodyPart part, out double x, out double y)
        {
            double most = 0, share = 0;
            x = y = 0;
            foreach (Limb l in man)
            {
                if (l.Part != part) continue;
                List<Rect> open = On(Open(occ, new List<Limb> { l }), part);
                double all = 0;
                foreach (Rect r in open) all += (r.X1 - r.X0) * (r.Y1 - r.Y0);
                if (all <= most + 1e-9) continue;
                most = all;
                share = all / ((l.Area.X1 - l.Area.X0) * (l.Area.Y1 - l.Area.Y0));
                Middle(open, 0, out x, out y);
            }
            return share;
        }


        private static CoverShot View(RulesConfig c, Grid g, Func<Pos, bool> doors, double ox, double oy, Pos at, bool noBoxes)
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
            double bx, by;
            BodyCenter(c, g, doors, at, out bx, out by);
            double vx = bx - ox, vy = by - oy, D = Math.Sqrt(vx * vx + vy * vy);
            o.Occ = new List<Solid>();
            o.CAng = Math.Atan2(vy, vx);
            o.Dist = D;
            o.Crouch = crouch;
            if (D < 1e-6 || solids.Count == 0) return o;
            o.Any = true;
            double ux = vx / D, uy = vy / D;
            foreach (Solid s in solids)
            {
                double lo, hi, back;
                if (!Project(s, ox, oy, ux, uy, D, out lo, out hi, out back)) continue;
                o.Occ.Add(new Solid { X0 = lo, X1 = hi, Top = double.IsInfinity(s.Top) ? s.Top : BoxShade(c, back, D), Cell = s.Cell });
            }
            return o;
        }






        internal static CoverShot Cone(RulesConfig c, Grid g, Func<Pos, bool> doors, double ox, double oy, Pos at, BodySize size, bool man, double theta, bool noBoxes)
        {
            CoverShot o;
            if (man) o = View(c, g, doors, ox, oy, at, noBoxes);
            else o = new CoverShot { Occ = new List<Solid>(), CAng = Math.Atan2(at.Y - oy, at.X - ox), Dist = Math.Sqrt((at.X - ox) * (at.X - ox) + (at.Y - oy) * (at.Y - oy)) };
            o.Any = true;
            o.Ring = RingLike(c, size, o.Dist * Math.Tan(theta), o.Dist);
            double H = size.Tall(o.Crouch);
            Middle(Exposed(o.Occ, size.Half, H), H, out o.Cx, out o.Cy);
            return o;
        }





        public static CoverShot Solve(RulesConfig c, Grid g, Func<Pos, bool> doors, double ox, double oy, Pos at, BodySize size, double p0, bool noBoxes, BodyPart part = BodyPart.None)
        {
            CoverShot o = View(c, g, doors, ox, oy, at, noBoxes);
            o.Aimed = part;
            if (!o.Solved) return o;
            List<Solid> occ = o.Occ;
            double w = size.Half, H = size.Tall(o.Crouch);
            double pBody = Math.Min(100.0, p0);
            List<Limb> man = BodyParts.Split(c, size, H, part != BodyPart.None);
            List<Rect> body = Open(occ, man).ConvertAll(l => l.Area);
            o.Shut = body.Count == 0;
            if (p0 <= 1e-9) { o.Hit = 0; o.Ring = 1e6; o.StuckCell = at; return o; }
            double r = RingFor(c, size, p0, part);
            o.Ring = r;

            List<Rect> trunk = Exposed(occ, w, H);
            if (trunk.Count > 0) { o.OpenLo = trunk[0].X0; o.OpenHi = trunk[trunk.Count - 1].X1; }
            double bestF, bcx, bcy, sx, sy, snug;
            if (part == BodyPart.None) bestF = Search(body, w, H, r, out bcx, out bcy);
            else
            {
                CenterOn(occ, man, part, out bcx, out bcy);
                bestF = Frac(bcx, bcy, r, body);
            }
            o.Cx = bcx; o.Cy = bcy;
            List<Limb> upright = Upright(c, size, part, out sx, out sy, out snug);
            double open = Frac(sx, sy, r, upright.ConvertAll(l => l.Area));
            o.Bare = part == BodyPart.None ? pBody : Math.Max(pBody, 100.0 * open);

            o.Hit = bestF >= open - 1e-9 ? o.Bare : Math.Max(0, o.Bare - 100.0 * (open - bestF));

            double best = 0;
            o.StuckCell = at;
            var stuck = Columns(occ, bcx - r, bcx + r, double.PositiveInfinity, 0, true);
            o.Stuck = 100.0 * Frac(bcx, bcy, r, stuck);
            foreach (Solid s in occ)
            {
                double a = Frac(bcx, bcy, r, new List<Rect> { new Rect { X0 = s.X0, X1 = s.X1, Y0 = 0, Y1 = Math.Min(s.Top, bcy + r + 1) } });
                if (a > best + 1e-12) { best = a; o.StuckCell = s.Cell; }
            }
            return o;
        }


        private static double Search(List<Rect> body, double w, double H, double r, out double bcx, out double bcy)
        {
            double mx, my;
            Middle(body, H, out mx, out my);
            double bestF = -1;
            bcx = mx; bcy = my;
            const int N = 16;
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    double x = -w + 2 * w * i / N, y = H * j / N;
                    double f = Frac(x, y, r, body);
                    if (Better(f, x, y, bestF, bcx, bcy, mx, my)) { bestF = f; bcx = x; bcy = y; }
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
                    if (Better(f, x, y, bestF, bcx, bcy, mx, my)) { bestF = f; bcx = x; bcy = y; moved = true; }
                }
                if (!moved) step /= 2;
            }
            return bestF;
        }





        private static bool Better(double f, double x, double y, double bestF, double bx, double by, double mx, double my)
        {
            if (f > bestF + 1e-12) return true;
            if (f < bestF - 1e-12) return false;
            return (x - mx) * (x - mx) + (y - my) * (y - my) < (bx - mx) * (bx - mx) + (by - my) * (by - my) - 1e-12;
        }


        private static void Middle(List<Rect> body, double H, out double x, out double y)
        {
            double all = 0;
            x = 0; y = 0;
            foreach (Rect q in body)
            {
                double a = (q.X1 - q.X0) * (q.Y1 - q.Y0);
                all += a; x += a * (q.X0 + q.X1) / 2.0; y += a * (q.Y0 + q.Y1) / 2.0;
            }
            if (all > 0) { x /= all; y /= all; } else y = H / 2.0;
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





        private static bool Project(Solid s, double ox, double oy, double ux, double uy, double D, out double lo, out double hi, out double back)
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
            back = 0;
            if (poly.Count == 0 || hi <= lo) return false;
            double k = Math.Max(lo, Math.Min(hi, 0)) / D;
            for (int i = 0; i < poly.Count; i++)
            {
                double[] a = poly[i], b = poly[(i + 1) % poly.Count];
                double p = a[1] - k * a[0], q = b[1] - k * b[0];
                if (Math.Abs(p) < 1e-9) back = Math.Max(back, a[0]);
                else if (p * q < 0) back = Math.Max(back, a[0] + (b[0] - a[0]) * p / (p - q));
            }
            return true;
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


        internal static List<Rect> Exposed(List<Solid> occ, double w, double H)
        {
            return Columns(occ, -w, w, H, 0, false);
        }





        internal static List<Rect> Columns(List<Solid> occ, double x0, double x1, double H, double floor, bool stuck)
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
                double top = TopAt(occ, 0.5 * (a + b), floor);
                if (stuck)
                {
                    if (top > floor) o.Add(new Rect { X0 = a, X1 = b, Y0 = floor, Y1 = top });
                }
                else if (top < H) o.Add(new Rect { X0 = a, X1 = b, Y0 = top, Y1 = H });
            }
            return o;
        }


        internal static double TopAt(List<Solid> occ, double u, double floor)
        {
            foreach (Solid s in occ)
                if (s.X0 <= u && u <= s.X1) floor = Math.Max(floor, s.Top);
            return floor;
        }


        private static double Frac(double cx, double cy, double r, IList<Rect> rects)
        {
            double a = 0;
            foreach (Rect q in rects)
                a += DiscRect(q.X0 - cx, q.X1 - cx, Math.Min(q.Y0, 1e9) - cy, Math.Min(q.Y1, cy + r + 1) - cy, r);
            return a / (Math.PI * r * r);
        }




        internal struct Slice
        {
            public double A, B, Y0, Y1, R;

            public bool Dome, Bowl;
            public double Area;

            public BodyPart On;

            private double Upto(double x)
            {
                double arc = Chord(x, R) - Chord(A, R);
                double hiI = Dome ? arc : Y1 * (x - A);
                double loI = Bowl ? -arc : Y0 * (x - A);
                return hiI - loI;
            }

            internal Slice Measured() { Area = Upto(B); return this; }


            internal void Pick(double area, double part, out double x, out double y)
            {
                double lo = A, hi = B;
                for (int i = 0; i < 40; i++)
                {
                    double m = 0.5 * (lo + hi);
                    if (Upto(m) < area) lo = m; else hi = m;
                }
                x = 0.5 * (lo + hi);
                double s = Math.Sqrt(Math.Max(0, R * R - x * x)), top = Dome ? s : Y1, bot = Bowl ? -s : Y0;
                y = bot + part * (top - bot);
            }
        }


        private static double DiscRect(double x1, double x2, double y1, double y2, double r)
        {
            var parts = new List<Slice>();
            CutDisc(x1, x2, y1, y2, r, parts);
            double tot = 0;
            foreach (Slice s in parts) tot += s.Area;
            return tot;
        }


        internal static void CutDisc(double x1, double x2, double y1, double y2, double r, List<Slice> parts)
        {
            x1 = Math.Max(x1, -r); x2 = Math.Min(x2, r);
            if (x2 <= x1 || y2 <= y1) return;
            var bps = new List<double> { x1, x2 };
            foreach (double y in new[] { y1, y2 })
                if (Math.Abs(y) < r)
                {
                    double xx = Math.Sqrt(r * r - y * y);
                    if (xx > x1 && xx < x2) bps.Add(xx);
                    if (-xx > x1 && -xx < x2) bps.Add(-xx);
                }
            bps.Sort();
            for (int i = 0; i + 1 < bps.Count; i++)
            {
                double a = bps[i], b = bps[i + 1];
                if (b - a <= 0) continue;
                double m = 0.5 * (a + b), s = Math.Sqrt(Math.Max(0, r * r - m * m));
                if (Math.Min(s, y2) <= Math.Max(-s, y1)) continue;
                parts.Add(new Slice { A = a, B = b, Y0 = y1, Y1 = y2, R = r, Dome = s <= y2, Bowl = -s >= y1 }.Measured());
            }
        }


        private static double Chord(double x, double r)
        {
            double s = Math.Sqrt(Math.Max(0, r * r - x * x));
            return 0.5 * (x * s + r * r * Math.Asin(Math.Max(-1.0, Math.Min(1.0, x / r))));
        }
    }
}
