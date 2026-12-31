using System;
using UnityEngine;

namespace NightRun
{

    internal enum ShadeKind { Body, Thing, Lying }


    internal struct ShadeRay
    {
        public Vector2 Dir;
        public float Long, Dark;
    }





    internal sealed class ShadeStamp
    {
        public const float Core = 0.62f, Rim = 0.36f;
        public int X0, Y0, W, H;
        public byte[] A;


        internal sealed class Shape
        {
            public int Half, Tall;
            public bool[] On;

            public bool Solid(int x, int up)
            {
                return x >= -Half && x < Half && up >= 0 && up < Tall && On[up * Half * 2 + x + Half];
            }
        }

        public static ShadeStamp Make(Shape s, ShadeKind kind, ShadeRay[] rays, int count)
        {
            int reach = s.Tall + 8;
            var c = new Canvas(s.Half + reach, reach);
            if (kind == ShadeKind.Lying) c.Drag(s, s.Tall * 2, new Vector2(0f, 3f), Core, Rim);
            else if (kind == ShadeKind.Thing)
            {
                c.Drag(s, s.Tall, new Vector2(0f, 4f), Core, Rim);
                for (int i = 0; i < count; i++) c.Drag(s, s.Tall, rays[i].Dir * rays[i].Long * s.Tall * 0.6f, rays[i].Dark, rays[i].Dark * 0.62f);
            }
            else
            {
                c.Feet(s);
                for (int i = 0; i < count; i++) c.Cast(s, rays[i]);
            }
            return c.Cut();
        }

        private sealed class Canvas
        {
            private readonly int _hx, _hy;
            private readonly float[] _a;

            public Canvas(int hx, int hy) { _hx = hx; _hy = hy; _a = new float[hx * hy * 4]; }

            private void Dot(int x, int y, float v)
            {
                x += _hx; y += _hy;
                if (x < 0 || y < 0 || x >= _hx * 2 || y >= _hy * 2) return;
                if (v > _a[y * _hx * 2 + x]) _a[y * _hx * 2 + x] = v;
            }


            public void Feet(Shape s)
            {
                int lo = int.MaxValue, hi = int.MinValue;
                for (int up = 0; up < 7; up++)
                    for (int x = -s.Half; x < s.Half; x++)
                        if (s.Solid(x, up)) { lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x); }
                if (lo > hi) return;
                float rx = (hi - lo + 1) / 2f + 3f, ry = Mathf.Clamp(rx * 0.36f, 3f, 8f), cx = (lo + hi + 1) / 2f, cy = -1.5f;
                for (int y = Mathf.FloorToInt(cy - ry); y <= cy + ry + 1; y++)
                    for (int x = Mathf.FloorToInt(cx - rx); x <= cx + rx + 1; x++)
                    {
                        float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry, d = nx * nx + ny * ny;
                        if (d <= 1f) Dot(x, y, d <= 0.55f ? Core : Rim);
                    }
            }


            public void Cast(Shape s, ShadeRay r)
            {
                float ly = r.Dir.y * r.Long, lx = r.Dir.x * r.Long;
                if (Mathf.Abs(ly) < 0.16f) ly = ly < 0f ? -0.16f : 0.16f;
                int far = Mathf.CeilToInt(s.Tall * Mathf.Abs(ly));
                for (int i = 0; i <= far; i++)
                {
                    float up = (i + 0.5f) / Mathf.Abs(ly);
                    float v = up > s.Tall * 0.62f ? r.Dark * 0.62f : r.Dark;
                    int row = Mathf.FloorToInt(up);
                    for (int x = -_hx; x < _hx; x++)
                        if (s.Solid(Mathf.FloorToInt(x + 0.5f - up * lx), row)) Dot(x, ly > 0f ? i : -i - 1, v);
                }
            }


            public void Drag(Shape s, int tall, Vector2 v, float dark, float farDark)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y))));
                int foot = Mathf.Min(s.Tall, Mathf.Max(6, Mathf.RoundToInt(tall * 0.5f)));
                for (int k = 1; k <= steps; k++)
                {
                    int ox = Mathf.RoundToInt(v.x * k / steps), oy = Mathf.RoundToInt(v.y * k / steps);
                    float a = k > steps * 0.66f ? farDark : dark;
                    for (int up = 0; up < foot; up++)
                        for (int x = -s.Half; x < s.Half; x++)
                            if (s.Solid(x, up)) Dot(x + ox, -up - 1 + oy, a);
                }
            }


            public ShadeStamp Cut()
            {
                int w = _hx * 2, x0 = w, y0 = _hy * 2, x1 = -1, y1 = -1;
                for (int i = 0; i < _a.Length; i++)
                {
                    if (_a[i] <= 0f) continue;
                    x0 = Math.Min(x0, i % w); x1 = Math.Max(x1, i % w);
                    y0 = Math.Min(y0, i / w); y1 = Math.Max(y1, i / w);
                }
                if (x1 < 0) return new ShadeStamp { A = new byte[0] };
                var s = new ShadeStamp { X0 = x0 - _hx, Y0 = y0 - _hy, W = x1 - x0 + 1, H = y1 - y0 + 1 };
                s.A = new byte[s.W * s.H];
                for (int y = 0; y < s.H; y++)
                    for (int x = 0; x < s.W; x++) s.A[y * s.W + x] = (byte)(_a[(y0 + y) * w + x0 + x] * 255f);
                return s;
            }
        }
    }
}
