using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{






    internal static partial class BattleView
    {
        private struct UpDecor { public Pos At; public string Key; }
        private static List<UpDecor> _upWall;
        private static Battle _upWallFor;
        private static List<Pos> _upRugs;
        private static Battle _upRugsFor;
        private static readonly Dictionary<string, Pix> _upRugPix = new Dictionary<string, Pix>();


        private static bool BareBelow(Pos c)
        {
            if (_b.Grid.Get(c) != Terrain.Floor || Opening(c) || DoorAt(c)) return false;
            if (_b.Alarm != null && _b.Alarm.Cell == c) return false;
            foreach (Container k in _b.Containers) if (k.Pos == c) return false;
            foreach (UpProp p in UpperProps()) if (p.At == c) return false;
            return true;
        }

        private static List<UpDecor> UpperWallDecor()
        {
            if (_upWall != null && _upWallFor == PlayScreen.Truth) return _upWall;
            _upWallFor = PlayScreen.Truth;
            _upWall = new List<UpDecor>();
            if (!InUpper) return _upWall;
            Grid g = _b.Grid;
            var cand = new List<Pos>();
            for (int y = 0; y + 1 < g.H; y++)
                for (int x = 1; x + 1 < g.W; x++)
                {
                    if (!IsWall(x, y) || !IsWall(x - 1, y) || !IsWall(x + 1, y)) continue;
                    if (BareBelow(new Pos(x, y + 1))) cand.Add(new Pos(x, y));
                }
            cand.Sort((a, b) => UpHash(a.X, a.Y, 51).CompareTo(UpHash(b.X, b.Y, 51)));
            string[] kinds = Zone.Wall;
            int want = Mathf.Clamp(g.W / 4, 2, 5);
            int start = (int)(UpHash(g.W, g.H, 52) % (uint)kinds.Length);
            foreach (Pos c in cand)
            {
                if (_upWall.Count >= want) break;
                bool close = false;
                foreach (UpDecor d in _upWall) if (d.At.Y == c.Y && Mathf.Abs(d.At.X - c.X) < 3) close = true;
                if (close) continue;
                string key = "nr_upwall_" + kinds[(start + _upWall.Count) % kinds.Length];
                if (Art.Get(key) == null) continue;
                _upWall.Add(new UpDecor { At = c, Key = key });
            }
            return _upWall;
        }


        private static void DrawUpperWallDecor(Pos c, float px, float py)
        {
            if (!InUpper) return;
            foreach (UpDecor d in UpperWallDecor())
                if (d.At == c) Sprite(_objectLayer, d.Key, px, py, false);
        }


        private static List<Pos> UpperRugs()
        {
            if (_upRugs != null && _upRugsFor == PlayScreen.Truth) return _upRugs;
            _upRugsFor = PlayScreen.Truth;
            _upRugs = new List<Pos>();
            if (!InUpper) return _upRugs;
            Grid g = _b.Grid;
            var cand = new List<Pos>();
            for (int y = 1; y + 1 < g.H; y++)
                for (int x = 1; x + 2 < g.W; x++)
                    if (RugGround(new Pos(x, y)) && RugGround(new Pos(x + 1, y))) cand.Add(new Pos(x, y));
            cand.Sort((a, b) => UpHash(a.X, a.Y, 61).CompareTo(UpHash(b.X, b.Y, 61)));
            int want = Mathf.Clamp(g.W / 7, 1, 2);
            foreach (Pos c in cand)
            {
                if (_upRugs.Count >= want) break;
                bool close = false;
                foreach (Pos r in _upRugs) if (Mathf.Abs(r.Y - c.Y) < 2 && Mathf.Abs(r.X - c.X) < 4) close = true;
                if (!close) _upRugs.Add(c);
            }
            return _upRugs;
        }

        private static bool RugGround(Pos c)
        {
            if (_b.Grid.Get(c) != Terrain.Floor || Opening(c) || DoorAt(c)) return false;
            if (IsWall(c.X, c.Y + 1)) return false;
            foreach (Container k in _b.Containers) if (k.Pos == c) return false;
            return true;
        }


        private static void BakeRugs(Pix p)
        {
            string zone = UpperZone(RoomLook);
            Pix rug;
            if (!_upRugPix.TryGetValue(zone, out rug)) _upRugPix[zone] = rug = ReadUpperLook("upper_rug_" + zone + ".png");
            if (rug == null) return;
            foreach (Pos c in UpperRugs())
            {
                int x0 = (c.X + 1) * UpT - rug.W / 2, y0 = c.Y * UpT + (UpT - rug.H) / 2;
                for (int y = 0; y < rug.H; y++)
                    for (int x = 0; x < rug.W; x++)
                    {
                        Color32 col = rug.P[y * rug.W + x];
                        int tx = x0 + x, ty = y0 + y;
                        if (col.a > 0 && tx >= 0 && tx < p.W && ty >= 0 && ty < p.H) p.P[ty * p.W + tx] = col;
                    }
            }
        }

#if !NR_RELEASE

        private static string DevDecorInfo()
        {
            if (_b == null || !InUpper) return "墙上 无";
            var wall = new List<string>();
            foreach (UpDecor d in UpperWallDecor()) wall.Add(d.Key.Replace("nr_upwall_", "") + d.At);
            var rugs = new List<string>();
            foreach (Pos c in UpperRugs()) rugs.Add(c.ToString());
            return "墙上 " + wall.Count + " 件：" + string.Join("、", wall.ToArray()) + "；地毯 " + rugs.Count + " 块：" + string.Join("、", rugs.ToArray());
        }
#endif
    }
}
