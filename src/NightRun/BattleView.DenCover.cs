using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {



        internal static SiteLook Look { get { SiteDef s = Sites.ById(RunSession.LocationId); return s != null ? s.Look : SiteLook.Common; } }


        internal static bool InDen { get { return Look == SiteLook.Den; } }





        internal static string CoverKey(int x, int y)
        {
            if (_b.TippedShelves.Contains(new Pos(x, y))) return ShelfDownKey;
            if (InCartel) return CartelCoverKey(x, y);
            if (InUpper) return UpperFurnitureKey(x, y) ?? UpperCoverKey();
            if (!InDen) return "nr_cover";
            string k = "nr_cover_den" + DenCoverVariant(x, y);
            return Art.Get(k) != null ? k : "nr_cover";
        }

        private static string UpperCoverKey() { return Art.Get("nr_cover_upper") != null ? "nr_cover_upper" : "nr_cover"; }


        internal static int DenCoverVariant(int x, int y)
        {
            uint k = (uint)(x * 1640531527 ^ y * 3266489917u ^ 0x5bd1e995);
            k = (k * 2654435761u) >> 9;
            return (int)(k % 3);
        }

        private static bool IsRemains(int containerId) { return _b != null && containerId >= 0 && containerId < _b.Containers.Count && _b.Containers[containerId].Remains; }


        internal static string CrateKey(Container box)
        {
            if (box.Remains) return "nr_remains_" + RunSession.RemainsArt;
            if (LockKind(box) != null) return LockKey(box);
            string kind = KindCrateKey(box);
            if (kind != null) return kind;
            return PlainCrateKey(CrateTail(box));
        }


        private static string CrateTail(Container box) { return box.Searched ? "_open" : box.Marked ? "_target" : ""; }


        private static string PlainCrateKey(string tail)
        {
            if (InDen && Art.Get("nr_crate_den" + tail) != null) return "nr_crate_den" + tail;
            if (InCartel && Art.Get("nr_crate_cartel" + tail) != null) return "nr_crate_cartel" + tail;
            return "nr_crate" + tail;
        }


        private static bool FrontRun(int x, int y)
        {
            return (IsWall(x - 1, y) && !IsWall(x - 1, y + 1)) || (IsWall(x + 1, y) && !IsWall(x + 1, y + 1));
        }





        private static int WallVariant(int x, int y, out bool flipX)
        {
            uint k = (uint)(x * 83492791 ^ y * 2971215073u ^ 0x27d4eb2d);
            k = (k * 2246822519u) >> 7;
            flipX = ((k >> 3) & 1) != 0;
            return (int)(k % 4);
        }

        private static void TexturePart(Sprite s, float x, float y, float w, float h, float v0, float v1, Color color, bool flipX = false)
        {
            RectTransform rt = Ui.Rect(_objectLayer, "tex", x, y, w, h);
            var img = rt.gameObject.AddComponent<RawImage>();
            Texture2D tex = s.texture;
            tex.filterMode = FilterMode.Point;
            img.texture = tex;
            img.uvRect = PartUv(s, v0, v1, flipX);
            img.color = color;
            img.raycastTarget = false;
        }


        private static Rect PartUv(Sprite s, float v0, float v1, bool flipX)
        {
            Rect r = s.textureRect;
            float tw = s.texture.width, th = s.texture.height;
            return flipX
                ? new Rect((r.x + r.width) / tw, (r.y + r.height * v0) / th, -r.width / tw, r.height * (v1 - v0) / th)
                : new Rect(r.x / tw, (r.y + r.height * v0) / th, r.width / tw, r.height * (v1 - v0) / th);
        }


        private static bool Opening(Pos c)
        {
            return c == _b.Entry || (_b.HasExit && c == _b.Exit);
        }

        private static bool DoorAt(Pos c)
        {
            foreach (Door d in _b.Doors) if (d.Pos == c) return true;
            return false;
        }


        private static bool SideWalled(int x, int y) { return TallAt(x, y - 1) && TallAt(x, y + 1); }


        private static bool SideDoorAt(int x, int y)
        {
            return DoorAt(new Pos(x, y)) && SideWalled(x, y);
        }


        private static bool OverFloor(Pos c)
        {
            if (!_b.Grid.InBounds(c)) return false;
            Terrain t = _b.Grid.Get(c);
            return t != Terrain.FullCover && t != Terrain.Void;
        }




        private static void Block(float px, float py, float inset, float height, Color top, Color? front = null)
        {
            float w = _cell * (1f - 2f * inset), h = _cell * height, depth = _cell * (1f - 2f * inset);
            float x = px + _cell * inset, yTop = py + _cell * inset - h;
            Color f = front ?? new Color(top.r * 0.6f, top.g * 0.6f, top.b * 0.6f);
            Ui.Box(_objectLayer, x, yTop + depth, w, h, f);
            Ui.Box(_objectLayer, x, yTop, w, depth, top);
        }





        private static float NativeScale(string key)
        {
            Sprite s = Art.Get(key);
            return s == null ? 1f : ArtSize(s).x / _cell;
        }


        private static Vector2 ArtSize(Sprite s) { return new Vector2(s.rect.width, s.rect.height) * (_cell / (48f * 3f)); }


        private static bool Sprite(RectTransform layer, string key, float px, float py, bool flip, float scale = 1f, Color? tint = null)
        {
            return SpriteIn(layer, key, px, py, _cell, Ambient, flip, scale, tint);
        }


        private static bool SpriteIn(RectTransform layer, string key, float px, float py, float cell, Color light, bool flip, float scale, Color? tint)
        {
            Sprite s = Art.Get(key);
            if (s == null) return false;
            float w = cell * scale;
            float h = w * s.rect.height / s.rect.width;
            if (scale != 1f) px += (cell - w) / 2f;
            Color col = BalancedSprite(key) ? SpriteBalance * light : light;
            if (tint.HasValue) col *= tint.Value;
            Image img = Ui.Box(layer, px, py + cell - h, w, h, col);
            img.sprite = s;
            if (flip)
            {

                RectTransform rt = img.rectTransform;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(px + w / 2f, -(py + cell - h));
                rt.localScale = new Vector3(-1f, 1f, 1f);
            }
            return true;
        }


        internal static string DevPlayerLook = "";


        internal static void DevRedrawIfOpen()
        {
            if (!IsOpen || _playing || _objectLayer == null) return;
            ProbeLog.Try("换外观后重摆棋子", RebuildObjects);
        }









        private static void DrawDropped(RectTransform layer, LookToken t, Pos at)
        {
            if (t == null || t.Dropped.Count == 0) return;
            int[] dx = { 1, -1, 0, 0, 1, -1, 1, -1 }, dy = { 0, 0, 1, -1, 1, 1, -1, -1 };
            int i = 0;
            for (int k = 0; k < dx.Length && i < t.Dropped.Count; k++)
            {
                Pos n = new Pos(at.X + dx[k], at.Y + dy[k]);
                if (!_b.Grid.Walkable(n) || _b.UnitAt(n) != null || _b.BodyAt(n) != null) continue;
                HeldArt a = t.Dropped[i++];
                if (a == null || a.Sprite == null || a.Pix == null) continue;
                float w = a.Pix.W * _cell / Looks.W, h = a.Pix.H * _cell / Looks.W;
                float x0 = _ox + n.X * _cell + (_cell - w) / 2f, y0 = _oy + n.Y * _cell + _cell * 0.72f - h / 2f;
                Image img = Ui.Box(layer, x0, y0, w, h, SpriteBalance * Ambient);
                img.sprite = a.Sprite;
                img.raycastTarget = false;
            }
        }
    }
}
