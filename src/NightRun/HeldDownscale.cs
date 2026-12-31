using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{









    internal static class HeldDownscale
    {

        public enum Style { Gun, Blade, Diag }


        public static readonly Color32 Outline = new Color32(0x29, 0x22, 0x34, 255);


        private static readonly uint[] Palette =
        {
            0x64343B, 0x74313B, 0x853737, 0x6A454C, 0x9C3738, 0x645355, 0x7D4F4A, 0x904453, 0xA24043, 0x9B4A3D, 0x8A5C54, 0x955C4B,
            0xBE514C, 0xAD696B, 0xC0A0A4, 0x8F6B5A, 0xA96847, 0xB26B4E, 0xA4715D, 0xCC7755, 0xBA8953, 0xBB8A65, 0xB68B74, 0xBB9165,
            0xBE9D86, 0xD59F75, 0xC5AC96, 0xCCB987, 0x413F2D, 0x4D5438, 0x848552, 0xAAA982, 0xE0D09B, 0x30332B, 0x2F3623, 0x5C6F46,
            0x84A251, 0x7AB053, 0x84BA51, 0xA8BB7F, 0x41603F, 0x3D823F, 0x324638, 0x275654, 0x435A5F, 0x2F756F, 0x45918B, 0x67AAA5,
            0x8ABFBB, 0x21282B, 0x273456, 0x303A41, 0x333941, 0x3E464F, 0x355271, 0x3E6979, 0x5D7C89, 0x80929B, 0x8397BB, 0xA8BECF,
            0x2D2A3A, 0x362A61, 0x373248, 0x373541, 0x413D78, 0x4F5390, 0x6372A4, 0x292234, 0x2B2537, 0x2F2B3A, 0x3B2C38, 0x392E3C,
            0x453943, 0x743D70, 0x6B5269, 0x955699, 0xA272AC, 0x4A2F38, 0x493341, 0x5E2B45, 0x5A3D4C, 0x9F526D, 0x79746E, 0xC4C4B0,
            0xD5D2B8, 0xA8AEA5, 0x475349, 0x6C786E, 0x88948A, 0xA3AFA5, 0x5F6868, 0x44464C, 0x53585B, 0xC6D6DF, 0x161617, 0x232325,
            0x2C2C2E, 0x777081, 0x4F464B,
        };


        private const float Dark = 52f;

        public const int MinOpaque = 12;

        private static readonly Dictionary<uint, uint> _near = new Dictionary<uint, uint>();

        private static float Lum(uint c) { return 0.299f * (c >> 16 & 0xFF) + 0.587f * (c >> 8 & 0xFF) + 0.114f * (c & 0xFF); }


        private static uint Nearest(uint c)
        {
            uint best;
            if (_near.TryGetValue(c, out best)) return best;
            int r = (int)(c >> 16 & 0xFF), g = (int)(c >> 8 & 0xFF), b = (int)(c & 0xFF);
            double bd = double.MaxValue;
            best = Palette[0];
            foreach (uint p in Palette)
            {
                int pr = (int)(p >> 16 & 0xFF), pg = (int)(p >> 8 & 0xFF), pb = (int)(p & 0xFF);
                double rm = (r + pr) / 2.0;
                double d = (2 + rm / 256.0) * (r - pr) * (r - pr) + 4.0 * (g - pg) * (g - pg) + (2 + (255 - rm) / 256.0) * (b - pb) * (b - pb);
                if (d < bd) { best = p; bd = d; }
            }
            _near[c] = best;
            return best;
        }




        public static Pix SpritePixels(Sprite s)
        {
            if (s == null || s.texture == null) return null;
            Texture2D tex = s.texture;
            Rect r;
            try { r = s.textureRect; } catch (Exception) { r = s.rect; }
            int x = Mathf.Clamp(Mathf.FloorToInt(r.x + 0.01f), 0, tex.width - 1), y = Mathf.Clamp(Mathf.FloorToInt(r.y + 0.01f), 0, tex.height - 1);
            int w = Mathf.Clamp(Mathf.RoundToInt(r.width), 1, tex.width - x), h = Mathf.Clamp(Mathf.RoundToInt(r.height), 1, tex.height - y);
            Color32[] raw = null;
            if (tex.isReadable)
            {
                Color[] c = tex.GetPixels(x, y, w, h);
                raw = new Color32[c.Length];
                for (int i = 0; i < c.Length; i++) raw[i] = c[i];
            }
            else
            {
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                RenderTexture prev = RenderTexture.active;
                Texture2D t = null;
                try
                {
                    Graphics.Blit(tex, rt, new Vector2(w / (float)tex.width, h / (float)tex.height), new Vector2(x / (float)tex.width, y / (float)tex.height));
                    RenderTexture.active = rt;
                    t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    t.ReadPixels(new Rect(0f, 0f, w, h), 0, 0, false);
                    raw = t.GetPixels32();
                }
                finally
                {
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);
                    if (t != null) UnityEngine.Object.Destroy(t);
                }
            }
            if (raw == null || raw.Length != w * h) return null;
            var p = new Pix(w, h);
            for (int yy = 0; yy < h; yy++) Array.Copy(raw, (h - 1 - yy) * w, p.P, yy * w, w);
            return p;
        }









        public static Pix Make(Pix src, Style style, int target, out int gx, out int gy, Pix bare = null, int bareX = 0, int bareY = 0)
        {
            gx = gy = 0;
            if (src == null) return null;
            Pix im = CropAlpha(src, 40);
            if (im == null) return null;
            if (style == Style.Diag)
            {
                im = Rotate45(Upscale(im, 4));
                im = CropAlpha(im, 40);
                if (im == null) return null;
            }
            int body = target - 2;
            double s = body / (double)Math.Max(im.W, im.H);

            int ax = 0, ay = 0, aw = 0, ah = 0;
            if (bare != null && style == Style.Gun)
            {
                int sx0, sy0, sx1, sy1, bx0, by0, bx1, by1;
                if (Bounds(src, 40, out sx0, out sy0, out sx1, out sy1) && Bounds(bare, 40, out bx0, out by0, out bx1, out by1))
                {
                    aw = bx1 - bx0 + 1; ah = by1 - by0 + 1;
                    ax = bareX + bx0 - sx0; ay = bareY + by0 - sy0;
                    s = body / (double)Math.Max(aw, ah);
                }
            }
            int tw = Math.Max(1, (int)Math.Round(im.W * s)), th = Math.Max(1, (int)Math.Round(im.H * s));
            Pix small = AlgoD(im, tw, th);
            int n = 0;
            foreach (Color32 c in small.P) if (c.a > 0) n++;
            if (n < MinOpaque) return null;
            Pix o = Outlined(small);
            Grip(o, style, out gx, out gy);
            if (aw > 0)
            {

                gx = (int)Math.Round(ax * s) + (int)Math.Round((Math.Max(1, (int)Math.Round(aw * s)) + 2) * 0.3);
                gy = (int)Math.Round(ay * s) + (int)Math.Round((Math.Max(1, (int)Math.Round(ah * s)) + 2) * 0.62);
            }
            return o;
        }


        internal static bool Bounds(Pix p, int thr, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = p.W; y0 = p.H; x1 = -1; y1 = -1;
            for (int y = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++)
                    if (p.P[y * p.W + x].a > thr) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            return x1 >= 0;
        }


        internal static Pix CropAlpha(Pix p, int thr)
        {
            int x0, y0, x1, y1;
            if (!Bounds(p, thr, out x0, out y0, out x1, out y1)) return null;
            var r = new Pix(x1 - x0 + 1, y1 - y0 + 1);
            for (int y = 0; y < r.H; y++) Array.Copy(p.P, (y + y0) * p.W + x0, r.P, y * r.W, r.W);
            return r;
        }

        private static Pix Upscale(Pix p, int k)
        {
            var r = new Pix(p.W * k, p.H * k);
            for (int y = 0; y < r.H; y++)
                for (int x = 0; x < r.W; x++)
                    r.P[y * r.W + x] = p.P[(y / k) * p.W + x / k];
            return r;
        }


        private static Pix Rotate45(Pix p)
        {
            double c = Math.Cos(Math.PI / 4), sn = Math.Sin(Math.PI / 4);
            int nw = (int)Math.Ceiling(p.W * c + p.H * sn), nh = (int)Math.Ceiling(p.W * sn + p.H * c);
            var r = new Pix(nw, nh);
            double ocx = nw / 2.0, ocy = nh / 2.0, icx = p.W / 2.0, icy = p.H / 2.0;
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nw; x++)
                {

                    double dx = x + 0.5 - ocx, dy = y + 0.5 - ocy;
                    double sx = dx * c - dy * sn + icx, sy = dx * sn + dy * c + icy;
                    int ix = (int)Math.Floor(sx), iy = (int)Math.Floor(sy);
                    if (ix < 0 || iy < 0 || ix >= p.W || iy >= p.H) continue;
                    r.P[y * nw + x] = p.P[iy * p.W + ix];
                }
            return r;
        }





        internal static Pix Turned(Pix src, int w, int h, int r, int ox, int oy, double ang, out int left, out int top)
        {
            double a = ang * (Math.PI / 180.0), c = Math.Round(Math.Cos(a), 15), s = Math.Round(Math.Sin(a), 15), m = r / 2.0;
            Func<double, int> fix = v => (int)Math.Floor(v * 65536.0 + 0.5);
            int a0 = fix(c), a1 = fix(s), a3 = fix(-s), a4 = fix(c);
            int a2 = fix(-m * c + -m * s + m + c * 0.5 + s * 0.5), a5 = fix(m * s + -m * c + m - s * 0.5 + c * 0.5);
            int[] xs = Picks(src.W, w), ys = Picks(src.H, h);

            double hw = (Math.Abs(w * c) + Math.Abs(h * s)) / 2 + 2, hh = (Math.Abs(w * s) + Math.Abs(h * c)) / 2 + 2;
            int x0 = Math.Max(0, (int)(m - hw)), x1 = Math.Min(r, (int)(m + hw) + 1), y0 = Math.Max(0, (int)(m - hh)), y1 = Math.Min(r, (int)(m + hh) + 1);
            var o = new Pix(x1 - x0, y1 - y0);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int ix = (a2 + a0 * x + a1 * y >> 16) - ox, iy = (a5 + a3 * x + a4 * y >> 16) - oy;
                    if (ix >= 0 && iy >= 0 && ix < w && iy < h) o.P[(y - y0) * o.W + x - x0] = src.P[ys[iy] * src.W + xs[ix]];
                }
            int bx0, by0, bx1, by1;
            Bounds(o, 0, out bx0, out by0, out bx1, out by1);
            left = x0 + bx0; top = y0 + by0;
            return CropAlpha(o, 0);
        }


        private static int[] Picks(int n, int to)
        {
            var r = new int[to];
            double step = n / (double)to, at = step * 0.5;
            for (int i = 0; i < to; i++, at += step) r[i] = Math.Min(n - 1, (int)at);
            return r;
        }

        private static uint Rgb(Color32 c) { return ((uint)c.r << 16) | ((uint)c.g << 8) | c.b; }


        internal static uint Mode(List<uint> cols)
        {
            var count = new Dictionary<uint, int>();
            var order = new List<uint>();
            foreach (uint c in cols)
            {
                int n;
                if (count.TryGetValue(c, out n)) count[c] = n + 1;
                else { count[c] = 1; order.Add(c); }
            }
            uint best = order[0];
            int bn = 0;
            foreach (uint c in order) if (count[c] > bn) { best = c; bn = count[c]; }
            return best;
        }





        private static Pix AlgoD(Pix src, int tw, int th)
        {
            Pix o = Snapped(src, tw, th);

            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    if (o.P[y * tw + x].a == 0) continue;
                    bool nb = (x + 1 < tw && o.P[y * tw + x + 1].a > 0) || (x > 0 && o.P[y * tw + x - 1].a > 0)
                           || (y + 1 < th && o.P[(y + 1) * tw + x].a > 0) || (y > 0 && o.P[(y - 1) * tw + x].a > 0);
                    if (!nb) o.P[y * tw + x] = new Color32(0, 0, 0, 0);
                }
            return o;
        }


        internal static Pix Snapped(Pix src, int tw, int th)
        {
            var o = new Pix(tw, th);
            var pq = new List<uint>();
            var dk = new List<uint>();
            var lt = new List<uint>();
            var hi = new List<uint>();
            for (int j = 0; j < th; j++)
            {
                int y0 = (int)Math.Floor(j * (double)src.H / th), y1 = Math.Max(y0 + 1, (int)Math.Ceiling((j + 1) * (double)src.H / th));
                for (int i = 0; i < tw; i++)
                {
                    int x0 = (int)Math.Floor(i * (double)src.W / tw), x1 = Math.Max(x0 + 1, (int)Math.Ceiling((i + 1) * (double)src.W / tw));
                    pq.Clear(); dk.Clear(); lt.Clear(); hi.Clear();
                    int n = 0;
                    for (int y = y0; y < Math.Min(y1, src.H); y++)
                        for (int x = x0; x < Math.Min(x1, src.W); x++)
                        {
                            n++;
                            Color32 c = src.P[y * src.W + x];
                            if (c.a >= 128) pq.Add(Nearest(Rgb(c)));
                        }
                    n = Math.Max(n, 1);
                    if (pq.Count == 0 || pq.Count / (double)n < 0.3) continue;
                    foreach (uint c in pq) { if (Lum(c) <= Dark) dk.Add(c); else lt.Add(c); }
                    uint pick;
                    if (dk.Count / (double)pq.Count >= 0.4 || lt.Count == 0) pick = Mode(dk);
                    else
                    {
                        uint mode = Mode(lt);
                        float ml = Lum(mode) + 25f;
                        foreach (uint c in lt) if (Lum(c) > ml) hi.Add(c);
                        pick = hi.Count > 0 && hi.Count / (double)pq.Count >= 0.15 ? Mode(hi) : mode;
                    }
                    o.P[j * tw + i] = new Color32((byte)(pick >> 16 & 0xFF), (byte)(pick >> 8 & 0xFF), (byte)(pick & 0xFF), 255);
                }
            }
            return o;
        }


        internal static Pix Outlined(Pix p)
        {
            var o = new Pix(p.W + 2, p.H + 2);
            for (int y = 0; y < p.H; y++) Array.Copy(p.P, y * p.W, o.P, (y + 1) * o.W + 1, p.W);
            var filled = new bool[o.P.Length];
            for (int i = 0; i < o.P.Length; i++) filled[i] = o.P[i].a > 0;
            for (int y = 0; y < o.H; y++)
                for (int x = 0; x < o.W; x++)
                {
                    int i = y * o.W + x;
                    if (filled[i]) continue;
                    if ((x + 1 < o.W && filled[i + 1]) || (x > 0 && filled[i - 1]) || (y + 1 < o.H && filled[i + o.W]) || (y > 0 && filled[i - o.W]))
                        o.P[i] = Outline;
                }
            return o;
        }


        internal static Pix Halo(Pix p, int k)
        {
            int w = p.W + 2 * k, h = p.H + 2 * k;
            var solid = new bool[w * h];
            for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++) solid[(y + k) * w + x + k] = p.Get(x, y).a > 40;
            var o = new Pix(w, h);
            var white = new Color32(255, 255, 255, 255);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (solid[y * w + x]) continue;
                    bool near = false;
                    for (int d = 1; d <= k && !near; d++)
                        near = (x - d >= 0 && solid[y * w + x - d]) || (x + d < w && solid[y * w + x + d])
                            || (y - d >= 0 && solid[(y - d) * w + x]) || (y + d < h && solid[(y + d) * w + x]);
                    if (near) o.Set(x, y, white);
                }
            return o;
        }


        internal const double GunGripX = 0.3, GunGripY = 0.62;


        private static void Grip(Pix o, Style style, out int gx, out int gy)
        {
            if (style == Style.Gun) { gx = (int)Math.Round(o.W * GunGripX); gy = (int)Math.Round(o.H * GunGripY); return; }
            if (style == Style.Blade) { gx = 4; gy = o.H / 2; return; }
            int bx = 0, by = 0, best = int.MaxValue;
            for (int y = 0; y < o.H; y++)
                for (int x = 0; x < o.W; x++)
                    if (o.P[y * o.W + x].a > 0 && x - y < best) { best = x - y; bx = x; by = y; }
            gx = bx + 3; gy = by - 3;
        }
    }
}
