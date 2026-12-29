using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{











    internal static partial class BattleView
    {

        internal static bool InUpper { get { return Look == SiteLook.Upper; } }


        internal static string RoomLook;

        internal static string[] RoomBoxKinds;

        internal static string BoxKindName(Container box)
        {
            LockedBoxKind lk = box != null ? LockKind(box) : null;
            if (lk != null) return Loc.T(lk.Name);
            if (box == null || box.Remains || RoomBoxKinds == null || box.Id < 0 || box.Id >= RoomBoxKinds.Length || RoomBoxKinds[box.Id] == null) return null;
            return Loc.T(RoomThemes.Kind(RoomBoxKinds[box.Id]).NameKey);
        }

        internal static string[] RoomMap;





        private static void UpperRoomOpened(RouteNode n)
        {
            RoomLook = n != null && n.Theme != null ? RoomThemes.Get(n.Theme).Look : null;
            RoomBoxKinds = n != null && n.Layout != null ? n.Layout.BoxKinds : null;
            RoomMap = n != null && n.Layout != null ? n.Layout.Map : null;
#if !NR_RELEASE
            _upDoorKeys.Clear();
#endif
            if (!InUpper) return;
            Color z = UpperAmbient(RoomLook);
            Ambient = new Color(Ambient.r * z.r, Ambient.g * z.g, Ambient.b * z.b, Ambient.a);
        }

        private sealed class UpZone
        {
            public Color Base;
            public Color Lit;
            public Color Card;
            public string[] Props;
            public string[] Furniture;
            public string[] Wall;
        }

        private static readonly Color DimK = new Color(0.88f, 0.87f, 0.88f, 1f);


        private static readonly Dictionary<string, UpZone> UpZones = new Dictionary<string, UpZone>
        {
            { "ser", new UpZone { Base = new Color(0.92f, 0.87f, 0.81f), Lit = new Color(1.07f, 1.03f, 0.93f), Card = new Color32(48, 31, 33, 255), Props = new[] { "pdrink", "plamp" }, Furniture = new[] { "pchair" }, Wall = new[] { "shelf", "neon" } } },
            { "med", new UpZone { Base = new Color(0.84f, 0.90f, 0.92f), Lit = new Color(0.97f, 1.05f, 1.08f), Card = new Color32(27, 40, 46, 255), Props = new[] { "iv", "cart", "oxy", "plant" }, Wall = new[] { "aid", "xray" } } },
            { "sec", new UpZone { Base = new Color(0.94f, 0.87f, 0.74f), Lit = new Color(1.10f, 1.03f, 0.84f), Card = new Color32(44, 41, 23, 255), Props = new[] { "prope", "prack" }, Furniture = new[] { "pmon" }, Wall = new[] { "monitor", "board" } } },
            { "eng", new UpZone { Base = new Color(0.97f, 0.85f, 0.72f), Lit = new Color(1.13f, 0.99f, 0.80f), Card = new Color32(52, 35, 21, 255), Props = new[] { "pspool", "ptool", "pgen" }, Wall = new[] { "fuse", "tools" } } },
            { "lobby", new UpZone { Base = new Color(0.95f, 0.92f, 1.00f), Lit = new Color(1.10f, 1.06f, 1.12f), Card = new Color32(42, 36, 56, 255), Props = new[] { "pbust", "plant" }, Furniture = new[] { "psofa", "pdesk" }, Wall = new[] { "painting", "clock" } } },
        };


        internal static string UpperZone(string look)
        {
            if (string.IsNullOrEmpty(look)) return "lobby";
            string z = look.StartsWith("upper_") ? look.Substring(6) : look;
            if (z.EndsWith("_out")) z = z.Substring(0, z.Length - 4);
            return UpZones.ContainsKey(z) ? z : "lobby";
        }

        private static UpZone Zone { get { return UpZones[UpperZone(RoomLook)]; } }


        internal static Color UpperAmbient(string look)
        {
            Color b = UpZones[UpperZone(look)].Base;
            return new Color(b.r * DimK.r, b.g * DimK.g, b.b * DimK.b, 1f);
        }


        internal static Color? UpperCardBody(string themeId)
        {
            RoomTheme t = RoomThemes.Find(themeId);
            if (t == null || t.Look.Length == 0) return null;
            return UpZones[UpperZone(t.Look)].Card;
        }



        private static uint UpHash(int x, int y, uint salt)
        {
            uint k = (uint)x * 73856093u ^ (uint)y * 19349663u ^ salt * 2654435761u ^ _upSalt;
            k ^= k >> 13; k *= 0x5bd1e995u; k ^= k >> 15; k *= 0x27d4eb2du; k ^= k >> 16;
            return k;
        }

        private static uint _upSalt;


        private static uint MapSalt()
        {
            uint h = 2166136261u;
            if (RoomMap != null) foreach (string row in RoomMap) foreach (char ch in row) { h ^= ch; h *= 16777619u; }
            else { h ^= (uint)_b.Grid.W * 31u + (uint)_b.Grid.H; h *= 16777619u; }
            return h;
        }


        private static int Pair(uint a, uint b) { return a == 0 ? (b == 0 ? 0 : 1) : (b == 1 ? 2 : 3); }




        private static Sprite UpperWallTop(int x, int y)
        {
            int i = Pair(UpHash(x, y, 21) & 1, UpHash(x + 1, y, 21) & 1), j = Pair(UpHash(x, y, 22) & 1, UpHash(x, y + 1, 22) & 1);
            return Art.Get("nr_up_wtop_" + i + j);
        }


        private static Sprite UpperWallFront(int x)
        {
            return Art.Get("nr_up_front_" + UpperZone(RoomLook) + (((x % 3) + 3) % 3));
        }




        private static string KindCrateKey(Container box)
        {
            if (box.Remains) return null;
            if (_b != null && _b.CaptainCardRoom)
            {
                string p = box.Searched ? "nr_upbox_prize_open" : "nr_upbox_prize";
                return Art.Get(p) != null ? p : null;
            }
            if (RoomBoxKinds == null || box.Id < 0 || box.Id >= RoomBoxKinds.Length || RoomBoxKinds[box.Id] == null) return null;
            if (RoomBoxKinds[box.Id] == UpperSecurity.BoxKind && RunSession.RouteNow != null && !GateTrip.DroppedOf(RunSession.RouteNow) && Art.Get("nr_upbox_security_sealed") != null) return "nr_upbox_security_sealed";
            string k = RoomThemes.Kind(RoomBoxKinds[box.Id]).Picture;
            if (k.Length == 0) return null;
            if (box.Searched) k += "_open";
            k = ModPictureKey(Sites.Find(RunSession.LocationId).Source, k);
            return Art.Get(k) != null ? k : null;
        }


        private static string DoorKey(string key, Door d)
        {
            if (d != null && d.CardDept > 0 && InUpper)
            {
                string kind = KeyCards.IsGateDept(d.CardDept) ? "gate" : "vault";
                bool side = key.StartsWith("nr_door_side");
                string k = "nr_door_" + kind + (side ? "_side" : "") + (key.EndsWith("_open") ? "_open" : "");
                if (Art.Get(k) != null)
                {
#if !NR_RELEASE
                    _upDoorKeys.Add(k);
#endif
                    return k;
                }
            }
            return DoorKey(key);
        }

#if !NR_RELEASE
        private static readonly HashSet<string> _upDoorKeys = new HashSet<string>();


        internal static string DevUpperInfo()
        {
            return "区 " + (InUpper ? UpperZone(RoomLook) : "（不在上层区）") + "，地板合成 " + (_upRoomTex != null && _upTexFor == _b ? "是" : "否")
                + "，环境光 " + Ambient + "，画过的门 " + string.Join("、", new List<string>(_upDoorKeys).ToArray()) + "，" + DevPropInfo() + "，" + DevDecorInfo();
        }


        private static string DevPropInfo()
        {
            if (_b == null || !InUpper) return "摆设 无";
            var parts = new List<string>();
            int bad = 0;
            foreach (UpProp p in UpperProps())
            {
                bool under = p.At.Y + 1 >= _b.Grid.H || IsWall(p.At.X, p.At.Y + 1);
                if (under) bad++;
                parts.Add(p.Key.Replace("nr_upprop_", "") + p.At + (under ? "（下面是墙）" : ""));
            }
            var furn = new List<string>();
            for (int y = 1; y < _b.Grid.H; y++)
                for (int x = 0; x < _b.Grid.W; x++)
                    if (_b.Grid.Get(new Pos(x, y)) == Terrain.HalfCover && UpperFurnitureKey(x, y) != null)
                        furn.Add(UpperFurnitureKey(x, y).Replace("nr_upprop_", "") + new Pos(x, y));
            return "摆设 " + parts.Count + " 件：" + string.Join("、", parts.ToArray()) + "；下面是墙的 " + bad + " 件；家具掩体 " + furn.Count + " 件：" + string.Join("、", furn.ToArray());
        }
#endif

        private static Door DoorOn(Pos c)
        {
            foreach (Door d in _b.Doors) if (d.Pos == c) return d;
            return null;
        }



        private struct UpProp { public Pos At; public string Key; }
        private static List<UpProp> _upProps;
        private static Battle _upPropsFor;





        private static List<UpProp> UpperProps()
        {
            if (_upProps != null && _upPropsFor == PlayScreen.Truth) return _upProps;
            _upPropsFor = PlayScreen.Truth;
            _upProps = new List<UpProp>();
            if (!InUpper) return _upProps;
            Grid g = _b.Grid;
            bool mapOk = RoomMap != null && RoomMap.Length == g.H;
            var cand = new List<Pos>();
            for (int y = 1; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                {
                    var c = new Pos(x, y);

                    if (g.Get(c) != Terrain.Floor || !IsWall(x, y - 1) || y + 1 >= g.H || IsWall(x, y + 1)) continue;
                    if (mapOk && (RoomMap[y].Length != g.W || RoomMap[y][x] != '.')) continue;
                    if (!mapOk) { bool busy = false; foreach (Unit u in _b.Units) if (u.Pos == c) busy = true; if (busy) continue; }
                    if (_b.Alarm != null && _b.Alarm.Cell == c) continue;
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1 && !near; dx++)
                        {
                            var n = new Pos(x + dx, y + dy);
                            if (Opening(n) || DoorAt(n)) near = true;
                            foreach (Container k in _b.Containers) if (k.Pos == n && dx == 0 && dy == 0) near = true;
                        }
                    if (!near) cand.Add(c);
                }
            cand.Sort((a, b) => UpHash(a.X, a.Y, 31).CompareTo(UpHash(b.X, b.Y, 31)));
            string[] kinds = Zone.Props;
            int want = Mathf.Min(Mathf.Clamp(g.W / 5, 2, 4), kinds.Length);

            int start = cand.Count > 0 ? (int)(UpHash(g.W, g.H, 32) % (uint)kinds.Length) : 0;
            foreach (Pos c in cand)
            {
                if (_upProps.Count >= want) break;
                bool close = false;
                foreach (UpProp p in _upProps) if (p.At.Y == c.Y && Mathf.Abs(p.At.X - c.X) < 3) close = true;
                if (close) continue;
                string key = "nr_upprop_" + kinds[(start + _upProps.Count) % kinds.Length];
                if (Art.Get(key) == null) continue;
                _upProps.Add(new UpProp { At = c, Key = key });
            }
            return _upProps;
        }




        private static string UpperFurnitureKey(int x, int y)
        {
            string[] kinds = InUpper ? Zone.Furniture : null;
            if (kinds == null || RoomMap == null || RoomMap.Length != _b.Grid.H) return null;
            if (RoomMap[y][x] != 'h' || !IsWall(x, y - 1)) return null;
            int before = 0;
            for (int i = 0; i < x; i++) if (RoomMap[y][i] == 'h' && IsWall(i, y - 1)) before++;
            string key = "nr_upprop_" + kinds[before % kinds.Length];
            return Art.Get(key) != null ? key : null;
        }

        private const float PropLift = 0.3f;


        private static void DrawUpperProp(Pos c, float px, float py)
        {
            if (!InUpper) return;
            foreach (UpProp p in UpperProps())
            {
                if (p.At != c) continue;

                float y = py - _cell * PropLift;
                ShadowFor(p.Key, px, y);
                Sprite(_objectLayer, p.Key, px, y, false);
            }
        }


        private static readonly Color UpFloorTint = new Color(0.66f, 0.66f, 0.78f, 1f);
        private static readonly Color UpWallTint = new Color(1.06f, 1.06f, 1.06f, 1f);



        private const int UpT = 48;
        private static Pix _upFloor, _upGrout, _upGold, _upPool;
        private static bool _upLoaded;
        private static Texture2D _upOutTex, _upRoomTex;
        private static string _upTexKey;
        private static Battle _upTexFor;
        private static int[] _upStack = new int[0];
        private static readonly int[] SlabDark = { 0, 0, 0, -12, -12, -24 };

        private static Pix ReadUpperLook(string name)
        {
            string path = Looks.Folder + name;
            if (!ModHelper.ModFileExists(NightRunMod.Id, path)) { ProbeLog.Line("[上层区] 缺 " + path + "，地板照老样子"); return null; }
            try { return Pix.Decode(ModHelper.ReadModFileBytes(NightRunMod.Id, path)); }
            catch (Exception e) { ProbeLog.Line("[上层区] 解 " + name + " 出错：" + e.GetType().Name + ": " + e.Message); return null; }
        }

        private static bool UpperFloorData()
        {
            if (!_upLoaded)
            {
                _upLoaded = true;
                _upFloor = ReadUpperLook("upper_floor.png");
                _upGrout = ReadUpperLook("upper_grout.png");
                _upGold = ReadUpperLook("upper_gold.png");
                _upPool = ReadUpperLook("upper_pool.png");
            }
            return _upFloor != null && _upGrout != null && _upGold != null && _upPool != null
                && _upFloor.W == 8 * UpT && _upFloor.H == 4 * UpT && _upGrout.W == _upFloor.W && _upGrout.H == _upFloor.H;
        }





        private static bool UpperFloor(RectTransform outside, float ex, float ey, int gx0, int gy0, int gx1, int gy1, Color dark)
        {
            if (!InUpper) return false;
            _upSalt = MapSalt();
            if (!UpperFloorData()) return false;
            Grid g = _b.Grid;
            string key = gx0 + "," + gy0 + "," + gx1 + "," + gy1 + "," + RoomLook;
            if (_upTexFor != PlayScreen.Truth || _upTexKey != key || _upOutTex == null || _upRoomTex == null)
            {
                float t0 = Time.realtimeSinceStartup;
                if (_upOutTex != null) UnityEngine.Object.Destroy(_upOutTex);
                if (_upRoomTex != null) UnityEngine.Object.Destroy(_upRoomTex);
                Pix all = UpperBase(gx0, gy0, gx1 - gx0, gy1 - gy0);
                _upOutTex = all.ToTexture(false);
                _upRoomTex = UpperRoom(all, -gx0, -gy0).ToTexture(false);
                _upTexFor = PlayScreen.Truth; _upTexKey = key;
                ProbeLog.Line("[上层区] 地板 " + UpperZone(RoomLook) + " 铺 " + (gx1 - gx0) + "×" + (gy1 - gy0) + " 格，用 " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " 毫秒");
            }
            Raw(outside, _upOutTex, ex + _ox + gx0 * _cell, ey + _oy - BoardY + gy0 * _cell, (gx1 - gx0) * _cell, (gy1 - gy0) * _cell, dark);
            Raw(_floorLayer, _upRoomTex, _ox, _oy, g.W * _cell, g.H * _cell, Ambient * UpFloorTint);
            return true;
        }

        private static void Raw(RectTransform layer, Texture2D tex, float x, float y, float w, float h, Color color)
        {
            RectTransform rt = Ui.Rect(layer, "upper_floor", x, y, w, h);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.color = color;
            img.raycastTarget = false;
        }


        private static Pix UpperBase(int cx0, int cy0, int cw, int ch)
        {
            var p = new Pix(cw * UpT, ch * UpT);
            int n = p.W * p.H;
            var slab = new bool[n];
            for (int cy = 0; cy < ch; cy++)
                for (int cx = 0; cx < cw; cx++)
                {
                    int gx = cx0 + cx, gy = cy0 + cy;
                    int i = Pair(UpHash(gx, gy, 11) & 1, UpHash(gx + 1, gy, 11) & 1), j = Pair(UpHash(gx, gy, 12) & 1, UpHash(gx, gy + 1, 12) & 1);
                    int sx = (int)(UpHash(gx, gy, 13) & 1) * 4 * UpT + i * UpT, sy = j * UpT;
                    for (int yy = 0; yy < UpT; yy++)
                    {
                        int src = (sy + yy) * _upFloor.W + sx, dst = (cy * UpT + yy) * p.W + cx * UpT;
                        Array.Copy(_upFloor.P, src, p.P, dst, UpT);
                        for (int xx = 0; xx < UpT; xx++) slab[dst + xx] = _upGrout.P[src + xx].r > 127;
                    }
                }

            if (_upStack.Length < n) _upStack = new int[n];
            var seen = new bool[n];
            for (int s = 0; s < n; s++)
            {
                if (seen[s] || !slab[s]) continue;
                int d = SlabDark[UpHash(cx0 * UpT + s % p.W, cy0 * UpT + s / p.W, 14) % (uint)SlabDark.Length];
                int top = 0;
                _upStack[top++] = s; seen[s] = true;
                while (top > 0)
                {
                    int q = _upStack[--top];
                    if (d != 0)
                    {
                        Color32 c = p.P[q];
                        p.P[q] = new Color32((byte)Mathf.Max(0, c.r + d), (byte)Mathf.Max(0, c.g + d), (byte)Mathf.Max(0, c.b + d), c.a);
                    }
                    int qx = q % p.W;
                    if (qx > 0 && slab[q - 1] && !seen[q - 1]) { seen[q - 1] = true; _upStack[top++] = q - 1; }
                    if (qx < p.W - 1 && slab[q + 1] && !seen[q + 1]) { seen[q + 1] = true; _upStack[top++] = q + 1; }
                    if (q >= p.W && slab[q - p.W] && !seen[q - p.W]) { seen[q - p.W] = true; _upStack[top++] = q - p.W; }
                    if (q + p.W < n && slab[q + p.W] && !seen[q + p.W]) { seen[q + p.W] = true; _upStack[top++] = q + p.W; }
                }
            }
            return p;
        }


        private static bool UpGround(int x, int y)
        {
            Pos c = new Pos(x, y);
            if (!_b.Grid.InBounds(c)) return false;
            Terrain t = _b.Grid.Get(c);
            return t != Terrain.FullCover && t != Terrain.Void && !DoorAt(c);
        }


        private static Pix UpperRoom(Pix all, int ox, int oy)
        {
            Grid g = _b.Grid;
            var p = new Pix(g.W * UpT, g.H * UpT);
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                {
                    if (g.Get(new Pos(x, y)) == Terrain.Void) continue;
                    for (int yy = 0; yy < UpT; yy++)
                        Array.Copy(all.P, ((oy + y) * UpT + yy) * all.W + (ox + x) * UpT, p.P, (y * UpT + yy) * p.W + x * UpT, UpT);
                }
            int[,] gold = GoldLines();
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                {
                    int m = gold[x, y];
                    if (m == 0) continue;
                    for (int yy = 0; yy < UpT; yy++)
                        for (int xx = 0; xx < UpT; xx++)
                        {
                            Color32 c = _upGold.P[yy * _upGold.W + m * UpT + xx];
                            if (c.a > 0) p.P[(y * UpT + yy) * p.W + x * UpT + xx] = c;
                        }
                }
            BakeRugs(p);
            BakeLight(p);
            return p;
        }





        private static int[,] GoldLines()
        {
            Grid g = _b.Grid;
            var m = new int[g.W, g.H];
            for (int y = 1; y < g.H - 1; y++)
            {
                if (UpHash(0, y, 41) % 3 != 0) continue;
                Runs(g.W, x => UpGround(x, y), (a, b) => { for (int x = a; x < b; x++) { m[x, y] |= 2; m[x + 1, y] |= 8; } }, y, 42);
            }
            for (int x = 1; x < g.W - 1; x++)
            {
                if (UpHash(x, 0, 43) % 4 != 0) continue;
                Runs(g.H, y => UpGround(x, y), (a, b) => { for (int y = a; y < b; y++) { m[x, y] |= 4; m[x, y + 1] |= 1; } }, x, 44);
            }
            return m;
        }


        private static void Runs(int len, Func<int, bool> ground, Action<int, int> draw, int line, uint salt)
        {
            int i = 0;
            while (i < len)
            {
                if (!ground(i)) { i++; continue; }
                int a = i;
                while (i < len && ground(i)) i++;
                int b = i - 1, L = b - a + 1;
                if (L < 4) continue;
                int cut = Mathf.Max(1, L / 4);
                int s = a + (int)(UpHash(line, a, salt) % (uint)cut), e = b - (int)(UpHash(line, b, salt + 100) % (uint)cut);
                if (e - s >= 2) draw(s, e);
            }
        }


        private static void BakeLight(Pix p)
        {
            Grid g = _b.Grid;
            var mask = new byte[p.W * p.H];
            for (int y = 1; y < g.H; y++)
                for (int x = 1; x < g.W; x++)
                    if (x % 2 == 0 && UpGround(x, y) && UpGround(x - 1, y) && IsWall(x, y - 1) && IsWall(x - 1, y - 1))
                        Pool(mask, p.W, p.H, 1, x * UpT, y * UpT + 16, 1f);
            foreach (UpProp pr in UpperProps())
                if (pr.Key == "nr_upprop_plamp") Pool(mask, p.W, p.H, 0, pr.At.X * UpT + UpT / 2, (pr.At.Y + 1) * UpT - 14 - Mathf.RoundToInt(UpT * PropLift), 1.5f);
            UpZone z = Zone;
            Color dim = UpperAmbient(RoomLook);
            float kr = z.Lit.r / dim.r - 1f, kg = z.Lit.g / dim.g - 1f, kb = z.Lit.b / dim.b - 1f;
            for (int q = 0; q < mask.Length; q++)
            {
                if (mask[q] == 0) continue;
                int x = q % p.W, y = q / p.W;
                if (!UpGround(x / UpT, y / UpT)) continue;
                float f = mask[q] / 255f;
                Color32 c = p.P[q];
                p.P[q] = new Color32((byte)Mathf.Min(255, Mathf.RoundToInt(c.r * (1f + kr * f))), (byte)Mathf.Min(255, Mathf.RoundToInt(c.g * (1f + kg * f))),
                    (byte)Mathf.Min(255, Mathf.RoundToInt(c.b * (1f + kb * f))), c.a);
            }
        }


        private static void Pool(byte[] mask, int w, int h, int which, int cx, int cy, float scale)
        {
            int sw = Mathf.RoundToInt(128 * scale), sh = Mathf.RoundToInt(96 * scale);
            int x0 = cx - sw / 2, y0 = cy - sh / 2;
            for (int dy = 0; dy < sh; dy++)
            {
                int ty = y0 + dy;
                if (ty < 0 || ty >= h) continue;
                int sy = Mathf.Min(95, (int)(dy / scale));
                for (int dx = 0; dx < sw; dx++)
                {
                    int tx = x0 + dx;
                    if (tx < 0 || tx >= w) continue;
                    byte v = _upPool.P[sy * _upPool.W + which * 128 + Mathf.Min(127, (int)(dx / scale))].r;
                    if (v > mask[ty * w + tx]) mask[ty * w + tx] = v;
                }
            }
        }
    }
}
