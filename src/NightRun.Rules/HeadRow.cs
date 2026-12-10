using System;
using System.Collections.Generic;

namespace NightRun.Rules
{










    public static class HeadRow
    {
        public struct Box
        {
            public float X, Y, W, H;
            public Box(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
            public float Right { get { return X + W; } }
            public float Bottom { get { return Y + H; } }
            public bool Overlaps(Box o) { return X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom; }
        }

        public struct Result
        {
            public float X0, Y;
            public int Shown;
            public bool More;
            public string Side;
        }


        public const float Pad = 3f;











        public static Result Place(float cellX, float cell, Box pips, float size, float gap, int count, float tailW,
            float mapLeft, float mapRight, float mapTop, IList<Box> obstacles, float columnTop)
        {
            var r = new Result();
            if (count <= 0) { r.Side = "none"; return r; }
            float y = pips.Bottom - size;
            if (pips.W <= 0f)
            {

                int capC = Cap(cell - 2f, size, gap, tailW);
                Fill(ref r, count, capC);
                float w = Width(r, size, gap, tailW);
                r.X0 = (float)Math.Round(pips.X - w / 2f);
                r.Y = Math.Max(mapTop + 1f, y);
                r.Side = "center";
                return r;
            }
            float bandTop = y - 1f, bandBottom = y + size + 1f;




            float cellR = cellX + cell;
            float startR = pips.Right + Pad;
            bool blockedR = false;
            for (int guard = 0; guard < 8 && !blockedR; guard++)
            {
                bool moved = false;
                foreach (Box o in obstacles)
                    if (o.Y < bandBottom && o.Bottom > bandTop && o.X <= startR && o.Right > startR)
                    {
                        if (!Mine(o, cellX, cellR)) { blockedR = true; break; }
                        startR = o.Right + Pad; moved = true;
                    }
                if (!moved) break;
            }
            float limitR = mapRight - 1f;
            foreach (Box o in obstacles)
                if (o.Y < bandBottom && o.Bottom > bandTop && o.X >= startR && o.X - 1f < limitR) limitR = o.X - 1f;
            int capR = blockedR ? 0 : Cap(limitR - startR, size, gap, tailW);


            float endL = pips.X - Pad;
            bool blockedL = false;
            for (int guard = 0; guard < 8 && !blockedL; guard++)
            {
                bool moved = false;
                foreach (Box o in obstacles)
                    if (o.Y < bandBottom && o.Bottom > bandTop && o.X < endL && o.Right >= endL)
                    {
                        if (!Mine(o, cellX, cellR)) { blockedL = true; break; }
                        endL = o.X - Pad; moved = true;
                    }
                if (!moved) break;
            }
            float limitL = mapLeft + 1f;
            foreach (Box o in obstacles)
                if (o.Y < bandBottom && o.Bottom > bandTop && o.Right <= endL && o.Right + 1f > limitL) limitL = o.Right + 1f;
            int capL = blockedL ? 0 : Cap(endL - limitL, size, gap, tailW);

            if (capR >= 1 || capL >= 1)
            {
                bool right = capR >= count || (capL < count && capR >= capL);
                Fill(ref r, count, right ? capR : capL);
                float w = Width(r, size, gap, tailW);
                r.X0 = (float)Math.Round(right ? startR : endL - w);
                r.Y = y;
                r.Side = right ? "right" : "left";
                return r;
            }


            float yAbove = columnTop - Pad - size;
            if (yAbove >= mapTop + 1f)
            {
                Fill(ref r, count, Cap(cell - 2f, size, gap, tailW));
                float w = Width(r, size, gap, tailW);
                r.X0 = (float)Math.Round(cellX + (cell - w) / 2f);
                r.Y = yAbove;
                r.Side = "above";
                return r;
            }

            bool rr = limitR - startR >= endL - limitL;
            Fill(ref r, count, 1);
            r.X0 = (float)Math.Round(rr ? startR : endL - size);
            r.Y = y;
            r.Side = rr ? "right" : "left";
            return r;
        }


        public static Box Span(Result r, float size, float gap, float tailW)
        {
            return new Box(r.X0, r.Y, Width(r, size, gap, tailW), size);
        }






        public static Box TraitSpot(Box intent, float w, float h, float gap, IList<Box> obstacles, float mapLeft, float mapRight)
        {
            float y = (float)Math.Round(intent.Y + (intent.H - h) / 2f);
            var left = new Box((float)Math.Round(intent.X - gap - w), y, w, h);
            if (left.X >= mapLeft && !Hits(left, obstacles)) return left;
            var right = new Box((float)Math.Round(intent.Right + gap), y, w, h);
            if (right.Right <= mapRight && !Hits(right, obstacles)) return right;
            return left;
        }

        private static bool Hits(Box b, IList<Box> obstacles)
        {
            if (obstacles != null) foreach (Box o in obstacles) if (b.Overlaps(o)) return true;
            return false;
        }

        public struct Shift { public float Dx, Lift; }







        public static Shift[] StackBars(IList<Box> bars, float step, float pad, float mapLeft, float mapRight, int maxLift = 3)
        {
            int n = bars.Count;
            var res = new Shift[n];
            var order = new List<int>();
            for (int i = 0; i < n; i++)
            {
                Box b = bars[i];
                float dx = 0f;
                if (b.W <= mapRight - mapLeft)
                {
                    if (b.X < mapLeft) dx = mapLeft - b.X;
                    else if (b.Right > mapRight) dx = mapRight - b.Right;
                }
                res[i].Dx = dx >= 0f ? (float)Math.Ceiling(dx) : -(float)Math.Ceiling(-dx);
                order.Add(i);
            }
            order.Sort((a, c) =>
            {
                int k = (bars[a].X + res[a].Dx).CompareTo(bars[c].X + res[c].Dx);
                return k != 0 ? k : bars[c].Y.CompareTo(bars[a].Y);
            });
            var placed = new List<Box>();
            foreach (int i in order)
            {
                Box b = bars[i];
                Box at = b;
                for (int lift = 0; lift <= maxLift; lift++)
                {
                    at = new Box(b.X + res[i].Dx, b.Y - lift * step, b.W, b.H);
                    res[i].Lift = lift * step;
                    bool hit = false;
                    foreach (Box o in placed)
                        if (at.X - pad < o.Right && o.X < at.Right + pad && at.Y < o.Bottom && o.Y < at.Bottom) { hit = true; break; }
                    if (!hit) break;
                }
                placed.Add(at);
            }
            return res;
        }


        private static bool Mine(Box o, float cellL, float cellR)
        {
            float mid = o.X + o.W / 2f;
            return mid >= cellL && mid < cellR;
        }

        private static int Cap(float room, float size, float gap, float tailW)
        {
            if (room <= 0f) return 0;
            return Math.Max(0, (int)Math.Floor((room - tailW + gap) / (size + gap)));
        }

        private static void Fill(ref Result r, int count, int cap)
        {
            cap = Math.Max(1, cap);
            if (count <= cap) { r.Shown = count; r.More = false; }
            else { r.Shown = cap - 1; r.More = true; }
        }

        private static float Width(Result r, float size, float gap, float tailW)
        {
            int n = r.Shown + (r.More ? 1 : 0);
            return n * size + Math.Max(0, n - 1) * gap + tailW;
        }
    }
}
