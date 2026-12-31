using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed class ShadeBoard : MonoBehaviour
    {

        internal delegate int RaysAt(float ax, float ay, ShadeKind kind, ShadeRay[] into);

        private const int Tile = 192, Margin = 96;

        private struct Key : IEquatable<Key>
        {
            public int Sprite; public long Rest;
            public bool Equals(Key o) { return Sprite == o.Sprite && Rest == o.Rest; }
            public override int GetHashCode() { return unchecked(Sprite * 397 ^ Rest.GetHashCode()); }
        }

        private sealed class Caster
        {
            public Image Image;
            public ShadeKind Kind;
            public ShadeStamp Stamp;
            public int X, Y;
        }

        private sealed class Cut { public Pix Pix; public int Low, High; }

        private readonly List<Caster> _casters = new List<Caster>();
        private readonly Dictionary<Key, ShadeStamp> _stamps = new Dictionary<Key, ShadeStamp>();
        private readonly Dictionary<Sprite, Cut> _cuts = new Dictionary<Sprite, Cut>();
        private readonly ShadeRay[] _rays = new ShadeRay[2];
        private RectTransform _rt;
        private float _ox, _oy, _art;
        private int _wide, _high;
        private Func<Sprite, Pix> _read;
        private RaysAt _light;

        internal Func<int, int, ShadeKind, bool> Hidden;
        private int _cols, _rows;
        private Texture2D[] _tex;
        private bool[] _dirty;

        internal int Version { get; private set; }
        private Color32[] _buf;

        internal void Begin(float ox, float oy, float cell, int gridW, int gridH, Func<Sprite, Pix> read, RaysAt light)
        {
            _rt = (RectTransform)transform;
            _ox = ox; _oy = oy; _art = cell / 48f; _read = read; _light = light;
            _wide = gridW * 48; _high = gridH * 48;
            _cols = (_wide + Margin * 2 + Tile - 1) / Tile;
            _rows = (_high + Margin * 2 + Tile - 1) / Tile;
            _tex = new Texture2D[_cols * _rows];
            _dirty = new bool[_cols * _rows];
            _buf = new Color32[Tile * Tile];
        }

        internal void Add(Image image, ShadeKind kind) { _casters.Add(new Caster { Image = image, Kind = kind }); }

        private void LateUpdate()
        {
            for (int i = _casters.Count - 1; i >= 0; i--)
            {
                Caster c = _casters[i];
                ShadeStamp now = null;
                int x = 0, y = 0;
                if (c.Image != null) now = Look(c, out x, out y);
                if (now != c.Stamp || now != null && (x != c.X || y != c.Y))
                {
                    Touch(c);
                    c.Stamp = now; c.X = x; c.Y = y;
                    Touch(c);
                }
                if (c.Image == null) _casters.RemoveAt(i);
            }
            for (int t = 0; t < _dirty.Length; t++)
                if (_dirty[t]) { _dirty[t] = false; Paint(t); }
        }


        private ShadeStamp Look(Caster c, out int x, out int y)
        {
            x = y = 0;
            Image img = c.Image;
            Sprite s = img.sprite;
            if (s == null || !img.isActiveAndEnabled || img.color.a < 0.5f || img.canvasRenderer.GetInheritedAlpha() < 0.5f) return null;
            Cut cut = CutOf(s);
            if (cut == null) return null;
            RectTransform rt = img.rectTransform;
            Rect r = rt.rect;
            Vector3 top = _rt.InverseTransformPoint(rt.TransformPoint(new Vector3(r.center.x, r.yMax)));
            Vector3 bottom = _rt.InverseTransformPoint(rt.TransformPoint(new Vector3(r.center.x, r.yMin)));
            Vector3 right = _rt.InverseTransformPoint(rt.TransformPoint(new Vector3(r.xMax, r.center.y)));
            if (Mathf.Abs(top.x - bottom.x) > 0.5f) { x = c.X; y = c.Y; return c.Stamp; }
            bool flip = right.x < top.x;
            int w = Mathf.RoundToInt(Mathf.Abs(right.x - top.x) * 2f / _art), h = Mathf.RoundToInt(Mathf.Abs(top.y - bottom.y) / _art);
            if (w <= 0 || h <= 0) return null;
            float px = h / (float)cut.Pix.H;
            x = Mathf.RoundToInt((top.x - _ox) / _art);
            y = Mathf.RoundToInt((-top.y - _oy) / _art + (cut.Low + 1) * px);
            if (x < 0 || x > _wide || y < 0 || y > _high) return null;
            if (Hidden != null && Hidden(x, y, c.Kind)) return null;
            int count = c.Kind == ShadeKind.Lying ? 0 : _light(x, y, c.Kind, _rays);
            long rest = (long)c.Kind | (flip ? 4L : 0L) | (long)w << 3 | (long)h << 15;
            for (int i = 0; i < count; i++) rest |= (long)Code(ref _rays[i]) << (27 + i * 12);
            var key = new Key { Sprite = s.GetInstanceID(), Rest = rest };
            ShadeStamp stamp;
            if (!_stamps.TryGetValue(key, out stamp)) _stamps[key] = stamp = ShadeStamp.Make(ShapeOf(cut, w, h, flip), c.Kind, _rays, count);
            return stamp;
        }


        private static int Code(ref ShadeRay r)
        {
            int dir = Mathf.RoundToInt(Mathf.Atan2(r.Dir.y, r.Dir.x) / (Mathf.PI / 8f)) & 15;
            int len = Mathf.RoundToInt((r.Long - 0.55f) / 0.075f);
            int dark = r.Dark > 0.55f ? 2 : r.Dark > 0.4f ? 1 : 0;
            float a = dir * Mathf.PI / 8f;
            r.Dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            r.Long = 0.55f + len * 0.075f;
            return 1 | dir << 1 | len << 5 | dark << 8;
        }

        private Cut CutOf(Sprite s)
        {
            Cut c;
            if (_cuts.TryGetValue(s, out c)) return c;
            Pix p = _read(s);
            if (p != null)
            {
                int low = -1, high = -1;
                for (int y = 0; y < p.H; y++)
                    for (int x = 0; x < p.W; x++)
                        if (p.Get(x, y).a > 100) { if (high < 0) high = y; low = y; break; }
                if (low >= 0) c = new Cut { Pix = p, Low = low, High = high };
            }
            return _cuts[s] = c;
        }


        private static ShadeStamp.Shape ShapeOf(Cut cut, int w, int h, bool flip)
        {
            Pix p = cut.Pix;
            float px = h / (float)p.H;
            var s = new ShadeStamp.Shape { Half = (w + 1) / 2, Tall = Mathf.Max(1, Mathf.RoundToInt((cut.Low + 1 - cut.High) * px)) };
            s.On = new bool[s.Half * 2 * s.Tall];
            float low = (cut.Low + 1) * px;
            for (int up = 0; up < s.Tall; up++)
            {
                int iy = Mathf.FloorToInt((low - up - 0.5f) / px);
                for (int x = -s.Half; x < s.Half; x++)
                {
                    float at = (flip ? -x - 0.5f : x + 0.5f) + w / 2f;
                    int ix = Mathf.FloorToInt(at * p.W / w);
                    s.On[up * s.Half * 2 + x + s.Half] = p.In(ix, iy) && p.Get(ix, iy).a > 100;
                }
            }
            return s;
        }


        private void Touch(Caster c)
        {
            ShadeStamp s = c.Stamp;
            if (s == null || s.W == 0) return;
            int x0 = c.X + s.X0 + Margin, y0 = c.Y + s.Y0 + Margin;
            for (int ty = Math.Max(0, y0 / Tile); ty <= Math.Min(_rows - 1, (y0 + s.H - 1) / Tile); ty++)
                for (int tx = Math.Max(0, x0 / Tile); tx <= Math.Min(_cols - 1, (x0 + s.W - 1) / Tile); tx++) _dirty[ty * _cols + tx] = true;
        }

        private void Paint(int t)
        {
            int left = t % _cols * Tile - Margin, up = t / _cols * Tile - Margin;
            Array.Clear(_buf, 0, _buf.Length);
            foreach (Caster c in _casters)
            {
                ShadeStamp s = c.Stamp;
                if (s == null) continue;
                int x0 = c.X + s.X0 - left, y0 = c.Y + s.Y0 - up;
                for (int y = Math.Max(0, -y0); y < s.H && y0 + y < Tile; y++)
                {
                    int row = (Tile - 1 - y0 - y) * Tile;
                    for (int x = Math.Max(0, -x0); x < s.W && x0 + x < Tile; x++)
                    {
                        byte a = s.A[y * s.W + x];
                        if (a > _buf[row + x0 + x].a) _buf[row + x0 + x] = new Color32(10, 8, 15, a);
                    }
                }
            }
            Version++;
            if (_tex[t] == null) Lay(t, left, up);
            _tex[t].SetPixels32(_buf);
            _tex[t].Apply(false, false);
        }

        private void Lay(int t, int left, int up)
        {
            var tex = new Texture2D(Tile, Tile, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var img = Ui.Rect(_rt, "shade", _ox + left * _art, _oy + up * _art, Tile * _art, Tile * _art).gameObject.AddComponent<RawImage>();
            img.texture = _tex[t] = tex;
            img.raycastTarget = false;
        }

        private void OnDestroy()
        {
            foreach (Texture2D t in _tex) if (t != null) Destroy(t);
        }
    }
}
