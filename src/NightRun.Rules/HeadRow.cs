using System;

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

        public struct Stack
        {
            public float Down;

            public Box Armor, Bar, Acts, Status;

            public float Top;
        }


        public const float Design = 144f, Wide = 136f, ArmorH = 18f, BarH = 18f, MeBarH = 24f, ActsH = 24f, StatusH = 21f, Gap = 1f, BodyGap = 8f;






        public static Stack Of(float cellX, float cell, float bodyTop, bool armor, float bar, bool acts, bool status, float mapTop)
        {
            float k = cell / Design, x = cellX + (Design - Wide) / 2f * k, w = Wide * k;
            float y = bodyTop - BodyGap * k;
            var s = new Stack();
            s.Status = Row(ref y, x, w, status ? StatusH * k : 0f, k);
            s.Acts = Row(ref y, x, w, acts ? ActsH * k : 0f, k);
            s.Bar = Row(ref y, x, w, bar * k, k);
            s.Armor = Row(ref y, x, w, armor ? ArmorH * k : 0f, k);
            s.Top = y + Gap * k;
            float down = mapTop - s.Top;
            if (down > 0f)
            {
                s.Down = down;
                s.Status.Y += down; s.Acts.Y += down; s.Bar.Y += down; s.Armor.Y += down; s.Top += down;
            }
            return s;
        }

        private static Box Row(ref float y, float x, float w, float h, float k)
        {
            if (h <= 0f) return new Box(x, y, w, 0f);
            y -= h;
            var b = new Box(x, y, w, h);
            y -= Gap * k;
            return b;
        }

        public struct Icons
        {
            public float X0, Step;
            public int Shown;
            public bool More;
            public float W;
        }





        public static Icons Fit(Box row, int count, float step, float tail)
        {
            var r = new Icons { Step = step, Shown = count };
            float room = row.W - tail;
            if (count * step > room)
            {
                float tight = step * 0.8f;
                r.Step = Math.Max(tight, room / count);
                if (count * r.Step > room + 0.01f)
                {
                    r.Shown = Math.Max(0, (int)Math.Floor(room / tight + 0.001f) - 1);
                    r.More = true;
                }
            }
            r.W = (r.Shown + (r.More ? 1 : 0)) * r.Step + tail;
            r.X0 = row.X + (row.W - r.W) / 2f;
            return r;
        }
    }
}
