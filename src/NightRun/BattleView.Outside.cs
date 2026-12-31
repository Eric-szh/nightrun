using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class BattleView
    {





        private const int OutLift = (int)(UpT * WallLift + 0.5f);

        private static Texture2D _outTex;
        private static Battle _outFor;
        private static int _outX0, _outY0, _outCols, _outRows;
        private static bool[] _outWall;

        private static readonly Color OutBg = new Color(16f / 255f, 13f / 255f, 21f / 255f);


        private static void BuildOutside(RectTransform layer, float x, float y, int gx0, int gy0, int gx1, int gy1)
        {
            if (_outTex == null || _outFor != PlayScreen.Truth || _outX0 != gx0 || _outY0 != gy0 || _outCols != gx1 - gx0 || _outRows != gy1 - gy0)
            {
                float t0 = Time.realtimeSinceStartup;
                if (_outTex != null) UnityEngine.Object.Destroy(_outTex);
                _outX0 = gx0; _outY0 = gy0; _outCols = gx1 - gx0; _outRows = gy1 - gy0;
                _outFor = PlayScreen.Truth;
                _outTex = ComposeOutside().ToTexture(false);
                ProbeLog.Line("[战斗] 房间外面 " + _outCols + "×" + _outRows + " 格，合成用 " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " 毫秒");
            }
            Raw(layer, _outTex, x + gx0 * _cell, y + gy0 * _cell, _outCols * _cell, _outRows * _cell, Color.white);
        }





        private static bool OutsideLip(int x, int y, float px, float py, float h)
        {
            int col = x - _outX0, row = y - _outY0;
            if (!_outWall[(row + 1) * _outCols + col]) return false;
            RectTransform rt = Ui.Rect(_objectLayer, "outside_lip", px, py + _cell - h, _cell, h);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = _outTex;
            img.uvRect = new Rect(col / (float)_outCols, 1f - (row + 1f) / _outRows, 1f / _outCols, OutLift / (float)(_outRows * UpT));
            img.raycastTarget = false;
            return true;
        }



        private static Pix ComposeOutside()
        {
            Grid g = _b.Grid;
            bool[] floor;
            var props = new List<KeyValuePair<Pos, bool>>();
            PlanOutside(out floor, props);

            var p = new Pix(_outCols * UpT, _outRows * UpT);
            var black = new Color32(0, 0, 0, 255);
            for (int i = 0; i < p.P.Length; i++) p.P[i] = black;
            var art = new Dictionary<Sprite, Pix>();
            bool upper = InUpper && UpperFloorData();
            Pix slabs = upper ? UpperBase(_outX0, _outY0, _outCols, _outRows) : null;

            for (int row = 0; row < _outRows; row++)
                for (int col = 0; col < _outCols; col++)
                {
                    int x = _outX0 + col, y = _outY0 + row;
                    if (!floor[row * _outCols + col] || HasFloor(x, y)) continue;
                    if (upper)
                    {
                        for (int yy = row * UpT; yy < (row + 1) * UpT; yy++)
                            System.Array.Copy(slabs.P, yy * p.W + col * UpT, p.P, yy * p.W + col * UpT, UpT);
                        continue;
                    }
                    FloorInto(p, art, x, y, col, row);
                }

            _outWall = new bool[_outCols * _outRows];
            int next = 0;
            props.Sort((a, b) => a.Key.Y.CompareTo(b.Key.Y));
            for (int row = 0; row < _outRows; row++)
            {
                int y = _outY0 + row;
                for (int col = 0; col < _outCols; col++)
                {
                    int x = _outX0 + col;
                    if (floor[row * _outCols + col] || HasFloor(x, y)) continue;
                    _outWall[row * _outCols + col] = true;
                    Sprite top, front;
                    Color frontTint;
                    bool flip;
                    WallArt(x, y, out top, out front, out frontTint, out flip);
                    Stamp(p, Scaled(art, top, UpT), col * UpT, row * UpT - OutLift, flip, false, Color.white);
                    Stamp(p, Scaled(art, front, OutLift), col * UpT, (row + 1) * UpT - OutLift, flip, false, frontTint);
                }
                for (; next < props.Count && props[next].Key.Y <= y; next++)
                {
                    Pos at = props[next].Key;
                    Sprite s = Art.Get(props[next].Value ? PlainCrateKey("") : upper ? UpperCoverKey() : CoverKey(at.X, at.Y));
                    if (s == null) continue;
                    Pix pic = Scaled(art, s, Mathf.RoundToInt(UpT * s.rect.height / s.rect.width));
                    Stamp(p, pic, (at.X - _outX0) * UpT, (row + 1) * UpT - pic.H, false, false, Color.white);
                }
            }
            Dusk(p);
            return p;
        }





        private static void PlanOutside(out bool[] floor, List<KeyValuePair<Pos, bool>> props)
        {
            Grid g = _b.Grid;
            var open = new bool[_outCols * _outRows];
            var rnd = new System.Random((int)MapSalt());
            int x0 = _outX0, y0 = _outY0, x1 = x0 + _outCols, y1 = y0 + _outRows;
            System.Action<int, int> set = (x, y) => open[(y - y0) * _outCols + x - x0] = true;

            int pad = IsWall(1, 0) ? 0 : 1;
            int left = -pad, top = -pad, right = g.W + pad, bottom = g.H + pad;
            var rooms = new List<RectInt>();
            System.Action<int, int, int, int> split = null;
            split = (a, t, c, e) =>
            {
                int w = c - a, h = e - t;
                if (w > 12 && (w >= h || h <= 11)) { int k = rnd.Next(a + 6, c - 5); split(a, t, k, e); split(k, t, c, e); }
                else if (h > 11) { int k = rnd.Next(t + 5, e - 5); split(a, t, c, k); split(a, k, c, e); }
                else rooms.Add(new RectInt(a, t, w - 1, h - 1));
            };
            split(x0, y0, x1, top - 1);
            split(x0, bottom + 2, x1, y1);
            split(x0, top, left - 2, bottom + 1);
            split(right + 2, top, x1, bottom + 1);

            for (int x = left - 2; x < right + 2; x++) { set(x, top - 2); set(x, bottom + 1); }
            for (int y = top - 2; y < bottom + 2; y++) { set(left - 2, y); set(right + 1, y); }
            var ways = new List<Pos> { _b.Entry };
            if (_b.HasExit) ways.Add(_b.Exit);
            foreach (Pos w in ways)
            {

                int l = w.X, r = g.W - 1 - w.X, u = w.Y, d = g.H - 1 - w.Y, near = Mathf.Min(l, r, u, d);
                int dx = near == l ? -1 : near == r ? 1 : 0, dy = dx != 0 ? 0 : near == u ? -1 : 1;
                for (int k = 1; k <= near + 2 + pad; k++) set(w.X + dx * k, w.Y + dy * k);
            }

            foreach (RectInt m in rooms)
            {
                for (int x = m.xMin; x < m.xMax; x++)
                    for (int y = m.yMin; y < m.yMax; y++) set(x, y);
                int doorX = rnd.Next(m.xMin + 1, Mathf.Max(m.xMin + 2, m.xMax)), doorY = rnd.Next(m.yMin + 1, Mathf.Max(m.yMin + 2, m.yMax));
                if (m.xMax < x1 - 1) set(m.xMax, doorY);
                set(doorX, m.yMax);
                for (int n = rnd.Next(1, 4); n > 0; n--)
                {
                    var at = new Pos(rnd.Next(m.xMin, Mathf.Max(m.xMin + 1, m.xMax)), rnd.Next(m.yMin, Mathf.Max(m.yMin + 1, m.yMax)));
                    props.Add(new KeyValuePair<Pos, bool>(at, rnd.Next(2) == 0));
                }
            }
            floor = open;
        }


        private static void FloorInto(Pix p, Dictionary<Sprite, Pix> art, int x, int y, int col, int row)
        {
            bool fx, fy;
            Sprite s = FloorSprite(x, y, out fx, out fy);
            Stamp(p, Scaled(art, s, UpT), col * UpT, row * UpT, fx, fy, Color.white);
        }


        private static Pix Scaled(Dictionary<Sprite, Pix> cache, Sprite s, int h)
        {
            if (s == null) return null;
            Pix o;
            if (cache.TryGetValue(s, out o)) return o;
            Pix src = HeldDownscale.SpritePixels(s);
            if (src != null) o = HeldPicture.Resized(src, UpT, h);
            cache[s] = o;
            return o;
        }

        private static void Stamp(Pix dst, Pix src, int dx, int dy, bool flipX, bool flipY, Color tint)
        {
            if (src == null) return;
            bool plain = tint == Color.white;
            for (int y = 0; y < src.H; y++)
            {
                int ty = dy + y;
                if (ty < 0 || ty >= dst.H) continue;
                for (int x = 0; x < src.W; x++)
                {
                    Color32 c = src.P[(flipY ? src.H - 1 - y : y) * src.W + (flipX ? src.W - 1 - x : x)];
                    if (c.a < 128) continue;
                    dst.P[ty * dst.W + dx + x] = plain ? c : new Color32((byte)(c.r * tint.r), (byte)(c.g * tint.g), (byte)(c.b * tint.b), 255);
                }
            }
        }


        private static void Dusk(Pix p)
        {
            Grid g = _b.Grid;
            float[] far = { 0.92f, 0.72f, 0.54f, 0.40f };
            var table = new Color32[far.Length, 256];
            var lo = new Color(17f / 255f, 14f / 255f, 23f / 255f);
            var hi = new Color(62f / 255f, 55f / 255f, 78f / 255f);
            for (int v = 0; v < 256; v++)
            {
                Color c = Color.Lerp(lo, hi, (v / 255f - 0.08f) / 0.42f);
                for (int f = 0; f < far.Length; f++) table[f, v] = Color.Lerp(OutBg, c, far[f]);
            }
            for (int row = 0; row < _outRows; row++)
                for (int col = 0; col < _outCols; col++)
                {
                    int x = _outX0 + col, y = _outY0 + row;
                    int ax = Mathf.Max(0, -x, x - (g.W - 1)), ay = Mathf.Max(0, -y, y - (g.H - 1));
                    float d = Mathf.Max(ax, ay) + 0.42f * Mathf.Min(ax, ay);
                    int f = d < 4.2f ? 0 : d < 7.2f ? 1 : d < 10.5f ? 2 : 3;
                    for (int yy = row * UpT; yy < (row + 1) * UpT; yy++)
                        for (int i = yy * p.W + col * UpT, end = i + UpT; i < end; i++)
                        {
                            Color32 c = p.P[i];
                            p.P[i] = table[f, (c.r * 299 + c.g * 587 + c.b * 114) / 1000];
                        }
                }
        }
    }
}
