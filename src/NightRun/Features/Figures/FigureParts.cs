using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal sealed class FigureParts
    {

        private const int SheetH = 64;

        internal sealed class Piece
        {
            internal readonly int W, H;

            internal readonly uint[] Px;

            internal readonly List<int> Order = new List<int>();
            internal double[] A, B, At;

            internal Piece(int w, int h) { W = w; H = h; Px = new uint[w * h]; }
            internal uint Get(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H ? Px[y * W + x] : 0; }
            internal void Put(int x, int y, uint c) { int i = y * W + x; if (Px[i] == 0) Order.Add(i); Px[i] = c; }


            internal uint Fist()
            {
                int way = B[0] > A[0] ? -1 : 1;
                List<uint> far = Order.OrderBy(i => way * (i % W)).Take(24).Select(i => Px[i]).OrderBy(Lum).ToList();
                return far[far.Count * 2 / 3];
            }
        }

        internal readonly BodyDef Body;
        internal readonly SkeletonDef Bones;
        private readonly Dictionary<string, Piece>[] _pieces = new Dictionary<string, Piece>[Facings.Count];
        private readonly Dictionary<string, uint>[] _colors = new Dictionary<string, uint>[Facings.Count];

        internal readonly Piece[] Kneel = new Piece[Facings.Count];

        internal Piece Of(int facing, string name) { Piece p; return name != null && _pieces[facing].TryGetValue(name, out p) ? p : null; }
        internal uint Color(int facing, string name) { uint c; return _colors[facing].TryGetValue(name, out c) ? c : Ink; }
        internal bool Has(int facing, string color) { return _colors[facing].ContainsKey(color); }

        internal static readonly uint Ink = Pack(HeldDownscale.Outline);
        internal static uint Pack(Color32 c) { return 0xFF000000u | (uint)c.r << 16 | (uint)c.g << 8 | c.b; }
        internal static uint Rgb(int r, int g, int b) { return 0xFF000000u | (uint)r << 16 | (uint)g << 8 | (uint)b; }
        internal static double Lum(uint c) { return 0.299 * (c >> 16 & 0xFF) + 0.587 * (c >> 8 & 0xFF) + 0.114 * (c & 0xFF); }

        internal static uint Shade(uint c, double k) { return Rgb((int)((c >> 16 & 0xFF) * k), (int)((c >> 8 & 0xFF) * k), (int)((c & 0xFF) * k)); }


        internal FigureParts(BodyDef body, SkeletonDef bones, Func<string, Pix> sheet, bool bloody = false, bool cracked = false)
        {
            Body = body; Bones = bones;
            var sheets = new Dictionary<string, Pix>();
            Func<string, Pix> get = name =>
            {
                Pix p;
                if (sheets.TryGetValue(name, out p)) return p;
                p = sheet(name);
                if (p == null) throw new FormatException("没有 " + name + " 这张图");
                if (p.H % SheetH != 0) throw new FormatException("图 " + name + " 高 " + p.H + "，要 " + SheetH + " 或它的整数倍");
                return sheets[name] = p.H == SheetH ? p : Shrink(p, p.H / SheetH);
            };
            Func<FigurePart, Pix> from = part =>
            {
                string name;
                if (part.Src == null || !body.Pictures.TryGetValue(part.Src, out name)) throw new FormatException("没有 " + (part.Src ?? "src") + " 这张底图");
                return get(name);
            };
            for (int f = 0; f < Facings.Count; f++)
            {
                FrameDef frame = bones.Frames[f];
                if (frame == null) continue;
                _colors[f] = Colors(body, frame, body.Parts[f], from);
                _pieces[f] = new Dictionary<string, Piece>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, FigurePart> kv in body.Parts[f])
                {
                    FigurePart part = kv.Value;
                    if (part.Poly == null || part.A == null) throw new FormatException(Facings.Names[f] + " 的 " + kv.Key + " 没写全 poly、a");
                    Piece p = Cut(from(part), part.Poly, part.Dark == true, part.Soft != null ? Shade(Named(f, part.Soft), 0.72) : 0);
                    foreach (PartFill r in part.Fill ?? new PartFill[0])
                        for (int y = r.Y0; y < r.Y1; y++) for (int x = r.X0; x < r.X1; x++) if (x >= 0 && y >= 0 && x < p.W && y < p.H) p.Put(x, y, Named(f, r.Color));
                    if (p.Order.Count == 0) throw new FormatException(Facings.Names[f] + " 的 " + kv.Key + " 切不出东西");
                    p.A = part.A; p.B = part.B;
                    if (part.Mirror == true) p = Mirrored(p);
                    p.At = part.At;
                    FigureWounds.Paint(f, kv.Key, p, bloody, cracked);
                    _pieces[f][kv.Key] = p;
                }
                HoldDef hold = frame.Hold;
                foreach (KeyValuePair<string, LimbDef> l in frame.Limbs)
                    foreach (string part in l.Value.Parts)
                    {
                        Piece p = Of(f, part);
                        if (p != null && p.B == null) throw new FormatException(Facings.Names[f] + " 的 " + part + " 是手脚，没写 b");
                        if (p == null && hold != null && (l.Key == hold.Main || l.Key == hold.Off)) throw new FormatException(Facings.Names[f] + " 拿武器的手少了 " + part + " 这一块");
                    }
                Kneel[f] = f == Facings.Side ? null : Knees(body, f, get);
            }
        }

        private uint Named(int f, string color) { return color[0] == '#' ? Hex(color) : Color(f, color); }
        private static uint Hex(string s) { return 0xFF000000u | Convert.ToUInt32(s.Substring(1), 16); }

        private static Pix Shrink(Pix p, int k)
        {
            var o = new Pix(p.W / k, p.H / k);
            for (int y = 0; y < o.H; y++) for (int x = 0; x < o.W; x++) o.Set(x, y, p.Get(x * k + k / 2, y * k + k / 2));
            return o;
        }

        internal static bool Inside(double x, double y, double[] poly)
        {
            bool r = false;
            for (int i = 0, n = poly.Length; i < n; i += 2)
            {
                double x1 = poly[i], y1 = poly[i + 1], x2 = poly[(i + 2) % n], y2 = poly[(i + 3) % n];
                if ((y1 > y) != (y2 > y) && x < (x2 - x1) * (y - y1) / (y2 - y1) + x1) r = !r;
            }
            return r;
        }

        private static readonly int[] Nx = { 1, -1, 0, 0 }, Ny = { 0, 0, 1, -1 };


        private static Piece Cut(Pix s, double[] poly, bool dark, uint soft)
        {
            var p = new Piece(s.W, s.H);
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                {
                    Color32 c = s.Get(x, y);
                    if (c.a < 128 || !Inside(x + 0.5, y + 0.5, poly)) continue;
                    uint v = Pack(c);
                    double lum = Lum(v);
                    if (lum < 45 && (!dark && soft == 0 || Edge(s, x, y))) continue;
                    p.Put(x, y, soft != 0 && lum < 52 ? soft : v);
                }
            return p;
        }

        private static bool Edge(Pix s, int x, int y)
        {
            for (int i = 0; i < 4; i++) if (!s.In(x + Nx[i], y + Ny[i]) || s.Get(x + Nx[i], y + Ny[i]).a < 128) return true;
            return false;
        }


        private static Piece Mirrored(Piece a)
        {
            var m = new Piece(a.W, a.H) { A = new[] { a.W - a.A[0], a.A[1] }, B = a.B != null ? new[] { a.W - a.B[0], a.B[1] } : null };
            foreach (int i in a.Order) m.Put(a.W - 1 - i % a.W, i / a.W, a.Px[i]);
            return m;
        }


        private static Dictionary<string, uint> Colors(BodyDef body, FrameDef frame, Dictionary<string, FigurePart> parts, Func<FigurePart, Pix> from)
        {
            var d = new Dictionary<string, uint>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, KeyValuePair<string, double[]>> kv in frame.Colors)
            {
                FigurePart p;
                if (body.Colors.ContainsKey(kv.Key) || !parts.TryGetValue(kv.Value.Key, out p) || p.Poly == null) continue;
                bool area = kv.Value.Value != null;
                Piece cut = Cut(from(p), area ? kv.Value.Value : p.Poly, false, 0);
                List<uint> all = cut.Order.ConvertAll(i => cut.Px[i]), light = all.FindAll(c => Lum(c) > (area ? 30 : 55));
                if (all.Count > 0) d[kv.Key] = HeldDownscale.Mode(light.Count > 0 ? light : all);
            }
            foreach (KeyValuePair<string, string> kv in body.Colors) d[kv.Key] = Hex(kv.Value);
            return d;
        }




        private static Piece Knees(BodyDef body, int f, Func<string, Pix> get)
        {
            string name, step;
            if (!body.Pictures.TryGetValue(f == Facings.Front ? "kneel_front" : "kneel_back", out name) || !body.Pictures.TryGetValue(f == Facings.Front ? "step_front" : "step_back", out step)) return null;
            Pix sheet = get(name);
            var legs = new Piece(sheet.W, sheet.H);
            for (int y = 0; y < sheet.H; y++) for (int x = 0; x < sheet.W; x++) if (sheet.Get(x, y).a >= 128 && Pack(sheet.Get(x, y)) != Ink) legs.Put(x, y, Pack(sheet.Get(x, y)));
            string his = body.KneelStep[f];
            if (his == null || his == step) return legs;
            Pix a = get(his), b = get(step);
            var seen = new Dictionary<uint, List<uint>>();
            for (int y = 49; y < SheetH; y++)
                for (int x = 0; x < Math.Min(a.W, b.W); x++)
                {
                    Color32 c = a.Get(x, y), d = b.Get(x, y);
                    if (c.a <= 127 || d.a <= 127) continue;
                    List<uint> l;
                    if (!seen.TryGetValue(Pack(c), out l)) seen[Pack(c)] = l = new List<uint>();
                    l.Add(Pack(d));
                }
            var to = new List<KeyValuePair<uint, uint>>();
            foreach (KeyValuePair<uint, List<uint>> kv in seen) if (kv.Value.Count >= 6) to.Add(new KeyValuePair<uint, uint>(kv.Key, HeldDownscale.Mode(kv.Value)));
            if (to.Count == 0) return legs;
            foreach (int i in legs.Order) legs.Px[i] = Near(to, legs.Px[i]);
            return legs;
        }

        private static uint Near(List<KeyValuePair<uint, uint>> to, uint c)
        {
            int best = int.MaxValue; uint got = c;
            foreach (KeyValuePair<uint, uint> kv in to)
            {
                int r = (int)(kv.Key >> 16 & 0xFF) - (int)(c >> 16 & 0xFF), g = (int)(kv.Key >> 8 & 0xFF) - (int)(c >> 8 & 0xFF), b = (int)(kv.Key & 0xFF) - (int)(c & 0xFF);
                int d = r * r + g * g + b * b;
                if (d < best) { best = d; got = kv.Value; }
            }
            return got;
        }
    }
}
