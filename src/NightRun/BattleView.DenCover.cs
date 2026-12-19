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



        internal static bool InDen { get { return RunSession.LocationId == Sites.DenId; } }





        internal static string CoverKey(int x, int y)
        {
            if (!NRD.DirectorHost.Native) return CoverKeyBase(x, y);
            string outcome = CoverKeyBase(x, y);
            NRD.StationCover.After(_b, ref outcome);
            return outcome;
        }

        private static string CoverKeyBase(int x, int y)
        {
            if (InCartel) return CartelCoverKey(x, y);
            if (InUpper) return UpperFurnitureKey(x, y) ?? (Art.Get("nr_cover_upper") != null ? "nr_cover_upper" : "nr_cover");
            if (!InDen) return "nr_cover";
            string k = "nr_cover_den" + DenCoverVariant(x, y);
            return Art.Get(k) != null ? k : "nr_cover";
        }


        internal static int DenCoverVariant(int x, int y)
        {
            uint k = (uint)(x * 1640531527 ^ y * 3266489917u ^ 0x5bd1e995);
            k = (k * 2654435761u) >> 9;
            return (int)(k % 3);
        }

        private static bool IsRemains(int containerId) { return _b != null && containerId >= 0 && containerId < _b.Containers.Count && _b.Containers[containerId].Remains; }


        internal static string CrateKey(Container box)
        {
            if (!NRD.DirectorHost.Native) return CrateKeyBase(box);
            string outcome = CrateKeyBase(box);
            NRD.StationCrate.After(_b, ref outcome);
            return outcome;
        }

        private static string CrateKeyBase(Container box)
        {
            if (box.Remains) return "nr_remains_" + RunSession.RemainsArt;
            string up = UpperCrateKey(box);
            if (up != null) return up;
            string tail = box.Searched ? "_open" : box.Marked ? "_target" : "";
            if (InDen && Art.Get("nr_crate_den" + tail) != null) return "nr_crate_den" + tail;
            if (InCartel && Art.Get("nr_crate_cartel" + tail) != null) return "nr_crate_cartel" + tail;
            return "nr_crate" + tail;
        }





        private static readonly Dictionary<string, Vector2> ShadowSpan = new Dictionary<string, Vector2>
        {
            { "nr_cover", new Vector2(2f, 46f) },
            { "nr_crate", new Vector2(3f, 45f) },
            { "nr_crate_target", new Vector2(3f, 45f) },
            { "nr_crate_open", new Vector2(3f, 45f) },

            { "nr_cover_den0", new Vector2(6f, 41f) },
            { "nr_cover_den1", new Vector2(2f, 46f) },
            { "nr_cover_den2", new Vector2(4f, 44f) },
            { "nr_crate_den", new Vector2(3f, 45f) },
            { "nr_crate_den_target", new Vector2(3f, 45f) },
            { "nr_crate_den_open", new Vector2(3f, 45f) },

            { "nr_cover_cartel0", new Vector2(2f, 46f) },
            { "nr_cover_cartel1", new Vector2(6f, 41f) },
            { "nr_cover_cartel2", new Vector2(2f, 46f) },
            { "nr_crate_cartel", new Vector2(3f, 45f) },
            { "nr_crate_cartel_target", new Vector2(3f, 45f) },
            { "nr_crate_cartel_open", new Vector2(3f, 45f) },

            { "nr_cover_upper", new Vector2(1f, 47f) },
            { "nr_upbox_med_fridge", new Vector2(11f, 37f) }, { "nr_upbox_med_cabinet", new Vector2(9f, 38f) },
            { "nr_upbox_sec_ammo", new Vector2(6f, 42f) }, { "nr_upbox_sec_gear", new Vector2(9f, 38f) },
            { "nr_upbox_eng_parts", new Vector2(7f, 41f) }, { "nr_upbox_eng_modules", new Vector2(9f, 38f) },
            { "nr_upbox_ser_daily", new Vector2(11f, 37f) }, { "nr_upbox_ser_food", new Vector2(5f, 42f) },
            { "nr_upbox_med_vault", new Vector2(7f, 41f) }, { "nr_upbox_sec_vault", new Vector2(9f, 39f) },
            { "nr_upbox_eng_vault", new Vector2(9f, 38f) }, { "nr_upbox_ser_vault", new Vector2(8f, 40f) },
            { "nr_upbox_prize", new Vector2(2f, 45f) }, { "nr_upbox_security", new Vector2(3f, 44f) }, { "nr_upbox_security_sealed", new Vector2(3f, 44f) },
            { "nr_upprop_iv", new Vector2(10f, 38f) }, { "nr_upprop_cart", new Vector2(6f, 41f) },
            { "nr_upprop_oxy", new Vector2(8f, 39f) }, { "nr_upprop_plant", new Vector2(6f, 42f) },
            { "nr_upprop_pdesk", new Vector2(1f, 47f) }, { "nr_upprop_pbust", new Vector2(13f, 35f) },
            { "nr_upprop_psofa", new Vector2(1f, 47f) }, { "nr_upprop_prope", new Vector2(5f, 43f) },
            { "nr_upprop_pmon", new Vector2(2f, 46f) }, { "nr_upprop_prack", new Vector2(6f, 42f) },
            { "nr_upprop_pspool", new Vector2(4f, 44f) }, { "nr_upprop_ptool", new Vector2(5f, 43f) },
            { "nr_upprop_pgen", new Vector2(4f, 44f) }, { "nr_upprop_pchair", new Vector2(6f, 41f) },
            { "nr_upprop_pdrink", new Vector2(6f, 42f) }, { "nr_upprop_plamp", new Vector2(10f, 37f) },
        };

        private static void ShadowFor(string key, float px, float py)
        {
            Vector2 s;
            if (!ShadowSpan.TryGetValue(key, out s) && !(key.StartsWith("nr_upbox_") && key.EndsWith("_open") && ShadowSpan.TryGetValue(key.Substring(0, key.Length - 5), out s))) s = key.StartsWith("nr_cover") ? new Vector2(2f, 46f) : new Vector2(3f, 45f);
            FootShadow(px, py, s.x / 48f, s.y / 48f);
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
            Rect r = s.textureRect;
            float tw = tex.width, th = tex.height;
            img.texture = tex;

            img.uvRect = flipX
                ? new Rect((r.x + r.width) / tw, (r.y + r.height * v0) / th, -r.width / tw, r.height * (v1 - v0) / th)
                : new Rect(r.x / tw, (r.y + r.height * v0) / th, r.width / tw, r.height * (v1 - v0) / th);
            img.color = color;
            img.raycastTarget = false;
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


        private static bool SideDoorAt(int x, int y)
        {
            return DoorAt(new Pos(x, y)) && IsWall(x, y - 1) && IsWall(x, y + 1);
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
            return s == null ? 1f : s.rect.width / (48f * 3f);
        }
        private static readonly Color CoverShadow = new Color(0.04f, 0.03f, 0.06f, 0.47f);
        private static readonly Color CoverShadowSoft = new Color(0.04f, 0.03f, 0.06f, 0.27f);






        private static void FootShadow(float px, float py, float x0, float x1)
        {
            float foot = 1f - 3f / 48f;
            NRD.RoomParts.Panel(_objectLayer, px + _cell * x0, py + _cell * (foot - 0.04f), _cell * (x1 - x0), _cell * 0.10f, CoverShadow, false, _b);
            NRD.RoomParts.Panel(_objectLayer, px + _cell * (x0 + 0.04f), py + _cell * (foot + 0.06f), _cell * (x1 - x0 - 0.08f), _cell * 0.04f, CoverShadowSoft, false, _b);
        }



        private static bool Sprite(RectTransform layer, string key, float px, float py, bool flip, float scale = 1f, Color? tint = null)
        {
            Sprite s = Art.Get(key);
            if (s == null) return false;
            float w = _cell * scale;
            float h = w * s.rect.height / s.rect.width;
            if (scale != 1f) px += (_cell - w) / 2f;
            Color col = BalancedSprite(key) ? SpriteBalance * Ambient : Ambient;
            if (tint.HasValue) col *= tint.Value;
            Image img = NRD.RoomParts.Panel(layer, px, py + _cell - h, w, h, col, false, _b);
            img.sprite = s;
            if (flip)
            {

                RectTransform rt = img.rectTransform;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(px + w / 2f, -(py + _cell - h));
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
