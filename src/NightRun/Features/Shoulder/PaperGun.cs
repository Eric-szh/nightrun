using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightRun
{





    internal sealed class PaperGun
    {
        private const int N = NearFigure.Size, Samples = 3, Widest = 256;
        private const double AtX = 86, AtY = 64, Angle = NearFigure.Drawn, Away = 44, Roll = 15, PerPixel = 35.0 / 90, MaxLength = 44;
        private const double Half = 1.5, PistolHalf = 0.6, Along = 0.2, FrontAt = 0.6, TopTone = 0.4, BackTone = 0.45;
        private const int FrontWide = 8;
        private static readonly Color32 Glint = new Color32(150, 158, 150, 255);

        private readonly bool _pistol;
        private Pix _raw, _art;
        private double _gripX, _gripY, _muzzle, _ka, _kb, _half;
        private double[] _d, _u, _s;
        private int _row = -1;

        internal readonly Pix Picture = new Pix(N, N);

        internal Vector2Int? Front;
        internal bool Done { get { return _row > N; } }

        internal PaperGun(Pix item, bool pistol) { _raw = item; _pistol = pistol; }

        internal void Step()
        {
            if (_row < 0) { Prepare(); Hold(); Pose(); }
            else if (_row < N) Row(_row);
            else { Outline(); FindFront(); }
            _row++;
        }

        private bool Solid(int x, int y) { return _art.In(x, y) && _art.Get(x, y).a > 0; }
        private static int Sum(Color32 c) { return c.r + c.g + c.b; }



        private void Prepare()
        {
            int x0, y0, x1, y1;
            if (!HeldDownscale.Bounds(_raw, 127, out x0, out y0, out x1, out y1)) throw new ArgumentException("物品图是空的");
            int w = x1 - x0 + 1, h = y1 - y0 + 1, f = (w + Widest - 1) / Widest;
            _art = new Pix((w - f / 2 + f - 1) / f, (h - f / 2 + f - 1) / f);
            for (int y = 0; y < _art.H; y++) for (int x = 0; x < _art.W; x++)
            {
                Color32 c = _raw.Get(x0 + f / 2 + x * f, y0 + f / 2 + y * f);
                if (c.a > 127) _art.Set(x, y, new Color32(c.r, c.g, c.b, 255));
            }
            _raw = null;

            var line = new List<Vector2Int>();
            for (int y = 0; y < _art.H; y++) for (int x = 0; x < _art.W; x++)
                if (Solid(x, y) && Sum(_art.Get(x, y)) < 150 && !(Solid(x - 1, y) && Solid(x + 1, y) && Solid(x, y - 1) && Solid(x, y + 1))) line.Add(new Vector2Int(x, y));
            foreach (Vector2Int c in line) _art.Set(c.x, c.y, default(Color32));

            var calm = new Pix(_art.W, _art.H);
            var near = new List<Color32>();
            for (int y = 0; y < _art.H; y++) for (int x = 0; x < _art.W; x++)
            {
                if (!Solid(x, y)) continue;
                near.Clear();
                for (int j = y - 1; j <= y + 1; j++) for (int i = x - 1; i <= x + 1; i++) if (Solid(i, j)) near.Add(_art.Get(i, j));
                calm.Set(x, y, near.OrderBy(Sum).ElementAt(near.Count / 2));
            }
            _art = calm;
        }



        private void Hold()
        {
            int w = _art.W;
            var bottom = new int[w];
            for (int x = 0; x < w; x++) { bottom[x] = _art.H - 1; while (bottom[x] >= 0 && !Solid(x, bottom[x])) bottom[x]--; }
            int x0 = Array.FindIndex(bottom, b => b >= 0), x1 = Array.FindLastIndex(bottom, b => b >= 0), len = x1 - x0 + 1;
            _muzzle = x1;
            if (!ByGuard(x0, len) && !ByStick(bottom, x0, x1, len))
            {
                _gripX = (int)(x0 + len * 0.3);
                _gripY = bottom[(int)_gripX] - 2;
            }
        }


        private bool ByGuard(int x0, int len)
        {
            RectInt best = default(RectInt);
            foreach (KeyValuePair<RectInt, int> hole in Holes())
            {
                RectInt r = hole.Key;
                if (hole.Value < 4 || hole.Value > len * len * 0.008 || (r.xMin + r.xMax) / 2.0 >= x0 + len * 0.65) continue;
                int x = (r.xMin + r.xMax) / 2, y = r.yMax + 1, thick = 0;
                while (y < _art.H && !Solid(x, y)) y++;
                while (Solid(x, y)) { y++; thick++; }
                if (thick <= 2 && r.yMax > best.yMax) best = r;
            }
            if (best.yMax == 0) return false;
            int gy = Math.Min(_art.H - 1, best.yMax + 2), b = best.xMin, stop = Math.Max(x0, best.xMin - (int)(len * 0.1));
            while (b >= stop && !Solid(b, gy)) b--;
            if (!Solid(b, gy)) return false;
            int a = b;
            while (Solid(a - 1, gy) && b - a + 1 < len * 0.17) a--;
            _gripX = (a + b) / 2.0;
            _gripY = gy;
            return true;
        }


        private List<KeyValuePair<RectInt, int>> Holes()
        {
            var seen = new HashSet<Vector2Int>();
            Func<int, int, List<Vector2Int>> flood = (sx, sy) =>
            {
                var got = new List<Vector2Int>();
                var todo = new Stack<Vector2Int>();
                todo.Push(new Vector2Int(sx, sy));
                while (todo.Count > 0)
                {
                    Vector2Int c = todo.Pop();
                    if (c.x < -1 || c.y < -1 || c.x > _art.W || c.y > _art.H || Solid(c.x, c.y) || !seen.Add(c)) continue;
                    got.Add(c);
                    todo.Push(new Vector2Int(c.x + 1, c.y)); todo.Push(new Vector2Int(c.x - 1, c.y)); todo.Push(new Vector2Int(c.x, c.y + 1)); todo.Push(new Vector2Int(c.x, c.y - 1));
                }
                return got;
            };
            flood(-1, -1);
            var holes = new List<KeyValuePair<RectInt, int>>();
            for (int y = 0; y < _art.H; y++) for (int x = 0; x < _art.W; x++)
            {
                if (Solid(x, y) || seen.Contains(new Vector2Int(x, y))) continue;
                List<Vector2Int> all = flood(x, y);
                int left = all.Min(c => c.x), top = all.Min(c => c.y);
                holes.Add(new KeyValuePair<RectInt, int>(new RectInt(left, top, all.Max(c => c.x) - left, all.Max(c => c.y) - top), all.Count));
            }
            return holes;
        }


        private bool ByStick(int[] bottom, int x0, int x1, int len)
        {
            int win = Math.Max(2, (int)Math.Round(len * 0.12));
            var near = new int[bottom.Length];
            for (int x = x0; x <= x1; x++)
            {
                near[x] = int.MaxValue;
                for (int i = Math.Max(x0, x - win); i <= Math.Min(x1, x + win); i++) if (bottom[i] >= 0) near[x] = Math.Min(near[x], bottom[i]);
            }
            Func<int, int> stick = x => bottom[x] >= 0 ? bottom[x] - near[x] : 0;
            double rear = x0 + len * 0.6;
            int deep = Enumerable.Range(x0, (int)rear - x0 + 1).Max(stick);
            var found = new List<Vector2Int>();
            for (int x = x0; x <= x1; x++)
            {
                if (stick(x) < Math.Max(3.0, deep * 0.4)) continue;
                int from = x;
                while (x < x1 && stick(x + 1) >= Math.Max(3.0, deep * 0.4)) x++;
                if ((from + x) / 2.0 < rear) found.Add(new Vector2Int(from, x));
            }
            if (found.Count == 0) return false;
            int at = found.FindIndex(r => r.x > x0 + len * 0.06 && (r.y - r.x + 1) / (double)len <= 0.22);
            if (at < 0 && !_pistol) return false;
            Func<Vector2Int, IEnumerable<int>> cols = r => Enumerable.Range(r.x, r.y - r.x + 1);
            Vector2Int grip = at >= 0 ? found[at] : found.OrderByDescending(r => cols(r).Max(stick)).First();
            int top = cols(grip).Min(x => near[x]), gy = (int)Math.Round(top + (cols(grip).Max(x => bottom[x]) - top) * 0.4);
            _gripY = gy;
            _gripX = cols(grip).Where(x => Solid(x, gy)).Select(x => (double)x).DefaultIfEmpty((grip.x + grip.y) / 2.0).Average();
            return true;
        }



        private void Pose()
        {
            double th = Angle * Math.PI / 180, aw = Away * Math.PI / 180, ro = Roll * Math.PI / 180, reach = _muzzle - _gripX;
            double k = Math.Min(MaxLength, reach * PerPixel) / (reach * Math.Sin(aw));
            _ka = k * (_pistol ? 1.25 : 1);
            _kb = k * (_pistol ? 1.05 : 1.3);
            _half = Half * (_pistol ? PistolHalf : 1);
            double[] d = { Math.Cos(th) * Math.Sin(aw), Math.Sin(th) * Math.Sin(aw), Math.Cos(aw) };
            double[] u = { -d[1] * d[0], 1 - d[1] * d[1], -d[1] * d[2] };
            double n = Math.Sqrt(u[0] * u[0] + u[1] * u[1] + u[2] * u[2]);
            for (int i = 0; i < 3; i++) u[i] /= n;
            double[] s = { u[1] * d[2] - u[2] * d[1], u[2] * d[0] - u[0] * d[2], u[0] * d[1] - u[1] * d[0] };
            _d = d; _u = new double[3]; _s = new double[3];
            for (int i = 0; i < 3; i++) { _u[i] = u[i] * Math.Cos(ro) + s[i] * Math.Sin(ro); _s[i] = s[i] * Math.Cos(ro) - u[i] * Math.Sin(ro); }
        }



        private const int SideFace = 0, TopFace = 1, BackFace = 2, UnderFace = 3;

        private void Row(int y)
        {
            var hits = new List<Vector2Int>();
            for (int x = 0; x < N; x++)
            {
                hits.Clear();
                for (int j = 0; j < Samples; j++) for (int i = 0; i < Samples; i++)
                {
                    int face, at;
                    if (Look(x + (i + 0.5) / Samples - AtX, AtY - y - (j + 0.5) / Samples, out face, out at)) hits.Add(new Vector2Int(face, at));
                }
                if (hits.Count * 2 <= Samples * Samples) continue;
                int most = Most(hits.Select(h => h.x));
                Picture.Set(x, y, Shade(_art.P[Most(hits.Where(h => h.x == most).Select(h => h.y))], most));
            }
        }

        private static int Most(IEnumerable<int> of) { return of.GroupBy(v => v).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key; }

        private bool Look(double px, double py, out int face, out int at)
        {
            double a = px * _d[0] + py * _d[1], b = px * _u[0] + py * _u[1], c = px * _s[0] + py * _s[1], side = _half * Math.Sign(_s[2]);
            double z0 = (-side - c) / _s[2], z1 = (side - c) / _s[2];
            int wasY = 0;
            for (int i = 0; ; i++)
            {
                double z = Math.Min(z0 + i * Along, z1);
                int ix = (int)Math.Floor(_gripX + 0.5 + (a + z * _d[2]) / _ka), iy = (int)Math.Floor(_gripY + 0.5 - (b + z * _u[2]) / _kb);
                if (Solid(ix, iy))
                {
                    face = i == 0 ? SideFace : iy != wasY && !Solid(ix, wasY) ? (iy > wasY ? TopFace : UnderFace) : BackFace;
                    at = iy * _art.W + ix;
                    return true;
                }
                if (z >= z1) { face = at = 0; return false; }
                wasY = iy;
            }
        }

        private static Color32 Shade(Color32 c, int face)
        {
            if (face == SideFace) return c;
            Color32 to = face == TopFace ? Glint : NearFigure.Rim;
            double t = face == TopFace ? TopTone : BackTone;
            Func<byte, byte, byte> mix = (p, q) => (byte)(p + (q - p) * t);
            return new Color32(mix(c.r, to.r), mix(c.g, to.g), mix(c.b, to.b), 255);
        }



        private int Beside(int x, int y)
        {
            Func<int, int, int> on = (i, j) => Picture.In(i, j) && Picture.Get(i, j).a > 0 ? 1 : 0;
            return on(x - 1, y) + on(x + 1, y) + on(x, y - 1) + on(x, y + 1);
        }

        private void Outline()
        {
            foreach (Vector2Int c in Cells((x, y) => Picture.Get(x, y).a > 0 && Beside(x, y) < 2)) Picture.Set(c.x, c.y, default(Color32));
            foreach (Vector2Int c in Cells((x, y) => Picture.Get(x, y).a == 0 && Beside(x, y) > 0)) Picture.Set(c.x, c.y, NearFigure.Rim);
        }


        private static List<Vector2Int> Cells(Func<int, int, bool> which)
        {
            var got = new List<Vector2Int>();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) if (which(x, y)) got.Add(new Vector2Int(x, y));
            return got;
        }



        private void FindFront()
        {
            if (_pistol) return;
            double hand = _gripX + (_muzzle - _gripX) * FrontAt;
            int col = (int)Math.Round(hand), low = _art.H - 1;
            while (low >= 0 && !Solid(col, low)) low--;
            if (low < 0) return;
            double a = (hand - _gripX) * _ka, b = (_gripY - (low - 1)) * _kb, x = AtX + a * _d[0] + b * _u[0], y = AtY - (a * _d[1] + b * _u[1]);
            Func<bool> on = () => x >= 0 && y >= 0 && x < N && y < N && Picture.Get((int)x, (int)y).a > 0;
            if (!on()) return;
            double th = Angle * Math.PI / 180;
            while (on()) { x += Math.Sin(th) * 0.7; y += Math.Cos(th) * 0.7; }
            Front = new Vector2Int((int)(x - FrontWide / 2.0) / 2 * 2, (int)(y - 3) / 2 * 2);
        }
    }
}
