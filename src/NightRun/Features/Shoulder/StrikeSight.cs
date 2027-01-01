using System;
using System.Collections.Generic;
using NightRun.Rules;
using Unity.Collections;
using UnityEngine;

namespace NightRun
{

    internal enum SightKind : byte { Empty, Body, Cover, Other }


    internal sealed class StrikeSight
    {
        private const int High = 540;

        private readonly int _w, _x0, _y0, _cw, _ch;
        private readonly SightKind[] _at;


        private static readonly SightKind[][] Spare = new SightKind[3][];
        private static int _next;
        private static bool[] _body = new bool[0], _all = _body, _cover = _body;
        private static readonly Stack<int> Todo = new Stack<int>();

        private static T[] Room<T>(ref T[] have, int n) { if (have == null || have.Length < n) have = new T[n]; return have; }
        private const float K = High / 270f;

        private static readonly Color32 Green = new Color32(120, 226, 196, 255), Orange = new Color32(240, 150, 70, 255), Ink = StrikeInk.Dark;


        internal StrikeSight(Scene3D scene, Rect area, bool whole = false)
        {
            _w = Mathf.RoundToInt(High * (float)scene.Out.width / scene.Out.height);
            _x0 = Mathf.Clamp(Mathf.FloorToInt(area.xMin * K + _w / 2f), 0, _w - 2); _y0 = Mathf.Clamp(Mathf.FloorToInt(area.yMin * K + High / 2f), 0, High - 2);
            _cw = Mathf.Clamp(Mathf.CeilToInt(area.xMax * K + _w / 2f), _x0 + 1, _w) - _x0; _ch = Mathf.Clamp(Mathf.CeilToInt(area.yMax * K + High / 2f), _y0 + 1, High) - _y0;
            NativeArray<Color32> raw = scene.Marks(_w, High, new RectInt(_x0, _y0, _cw, _ch), whole ? Color.red : (Color?)null);
            _at = Room(ref Spare[_next = (_next + 1) % Spare.Length], _cw * _ch);
            for (int y = 0; y < _ch; y++) for (int x = 0; x < _cw; x++)
            {
                Color32 c = raw[y * _w + x];
                _at[y * _cw + x] = c.r > 127 ? SightKind.Body : c.g > 127 ? SightKind.Cover : c.b > 127 ? SightKind.Other : SightKind.Empty;
            }
        }






        internal Texture2D Fill(Vector2 mid, float r, AimRing ring, Vector2 foot, float one, bool covered, StrikeSight whole, out bool any, out bool behind, out Rect box)
        {
            int n = Mathf.CeilToInt(r * K) * 2 + 2, x0 = Mathf.RoundToInt(mid.x * K + _w / 2f) - n / 2, y0 = Mathf.RoundToInt(mid.y * K + High / 2f) - n / 2;
            bool[] body = Room(ref _body, n * n), all = Room(ref _all, n * n), cover = Room(ref _cover, n * n);
            Array.Clear(body, 0, n * n); Array.Clear(all, 0, n * n); Array.Clear(cover, 0, n * n);
            int first = -1; float near = float.MaxValue, half = n / 2f, wide = r * K * r * K;
            behind = false;
            Func<double, Func<double, bool>> fronts = ring.Fronts();
            if (fronts != null)
                for (int x = 0; x < n; x += 2)
                {
                    Func<double, bool> column = fronts(Upright(x0 + x + 1f, 0f, foot, one).x);
                    for (int y = 0; y < n; y += 2)
                    {
                        float dx = x + 1f - half, dy = y + 1f - half;
                        if (dx * dx + dy * dy >= wide || !column(Upright(0f, y0 + y + 1f, foot, one).y)) continue;
                        for (int i = 0; i < 4; i++) if (x + i % 2 < n && y + i / 2 < n) cover[(y + i / 2) * n + x + i % 2] = true;
                    }
                }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half, d = dx * dx + dy * dy;
                if (d >= wide) continue;
                SightKind k = Get(x0 + x, y0 + y);
                if (covered && k == SightKind.Cover) cover[y * n + x] = true;
                if (k != SightKind.Body) continue;
                if (cover[y * n + x]) { behind = true; continue; }
                Vector2 at = Upright(x0 + x + 0.5f, y0 + y + 0.5f, foot, one);
                if (ring.Stops(at.x, at.y)) { cover[y * n + x] = true; continue; }
                all[y * n + x] = true;
                if (d < near) { near = d; first = y * n + x; }
            }
            any = first >= 0;
            Stack<int> todo = Todo;
            if (first >= 0) { body[first] = true; todo.Push(first); }
            while (todo.Count > 0)
            {
                int i = todo.Pop(), x = i % n;
                for (int k = 0; k < 4; k++)
                {
                    int j = k == 0 ? x > 0 ? i - 1 : i : k == 1 ? x < n - 1 ? i + 1 : i : k == 2 ? i - n : i + n;
                    if (j >= 0 && j < n * n && all[j] && !body[j]) { body[j] = true; todo.Push(j); }
                }
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            NativeArray<Color32> px = t.GetRawTextureData<Color32>();
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                int i = y * n + x;
                px[i] = default(Color32);
                if (body[i])
                {
                    bool edge = x < 2 || y < 2 || x >= n - 2 || y >= n - 2 || !body[i - 2] || !body[i + 2] || !body[i - 2 * n] || !body[i + 2 * n];
                    px[i] = Faint(Green, edge ? 1f : 0.2f);
                }
                else if (whole != null && whole.Rim(x0 + x, y0 + y) && (x + y) / 5 % 2 == 0 && Vector2.Distance(new Vector2(x, y), new Vector2(n, n) / 2f) < r * K) px[i] = Faint(Green, 0.9f);
                else if (cover[i]) px[i] = (x0 + x + y0 + y) / 4 % 3 == 0 ? Faint(Orange, 0.8f) : Faint(Ink, 0.22f);
            }
            t.Apply();
            box = new Rect((x0 - _w / 2f) / K, (y0 - High / 2f) / K, n / K, n / K);
            return t;
        }


        private Vector2 Upright(float x, float y, Vector2 foot, float one) { return new Vector2(((x - _w / 2f) / K - foot.x) / one, ((y - High / 2f) / K - foot.y) / one); }

        private bool Rim(int x, int y)
        {
            return Get(x, y) == SightKind.Body && (Get(x - 2, y) != SightKind.Body || Get(x + 2, y) != SightKind.Body || Get(x, y - 2) != SightKind.Body || Get(x, y + 2) != SightKind.Body);
        }

        private static Color32 Faint(Color32 c, float a) { c.a = (byte)(a * 255f); return c; }

        private SightKind Get(int x, int y) { x -= _x0; y -= _y0; return x < 0 || y < 0 || x >= _cw || y >= _ch ? SightKind.Empty : _at[y * _cw + x]; }
    }
}
