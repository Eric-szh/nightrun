using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class BattleView
    {
        private static readonly Color ColCrateMark = new Color(1f, 0.84f, 0.36f, 1f);
        private static readonly Color ColCoverMark = new Color(0.43f, 0.91f, 0.91f, 1f);


        internal static readonly Dictionary<Pos, string> DevCrateMarks = new Dictionary<Pos, string>();
        internal static readonly Dictionary<Pos, string> DevCoverMarks = new Dictionary<Pos, string>();

        private static void DrawCrateMark(Container box, string key, float px, float py)
        {
            DevCrateMarks.Remove(box.Pos);
            DevCoverMarks.Remove(box.Pos);
            if (BoxSpent(box)) { DrawCoverMark(box.Pos, key, px, py); return; }
            if (DrawMark(key, ColCrateMark, px, py)) DevCrateMarks[box.Pos] = key;
        }


        private static void DrawCoverMark(Pos at, string key, float px, float py)
        {
            DevCoverMarks.Remove(at);
            DevCrateMarks.Remove(at);

            if (Finds(at)) { if (DrawMark(key, ColCrateMark, px, py)) DevCrateMarks[at] = key; return; }
            if (DrawMark(key, ColCoverMark, px, py)) DevCoverMarks[at] = key;
        }


        private static void DrawMachineMark(Machine m, float px, float py)
        {
            DevCoverMarks.Remove(m.Pos);
            Sprite s = MachineSprite(m.Kind);
            if (s == null) return;
            string key = "machine:" + m.Kind;
            float unit = _cell / 48f, w = s.rect.width * unit, h = s.rect.height * unit;
            float x = Mathf.Round(px + (_cell - w) / 2f), y = Mathf.Round(py + _cell - h);
            if (DrawOutline(_objectLayer, key, s, ColCoverMark, x, y, w, h)) DevCoverMarks[m.Pos] = key;
        }





        private static bool DrawMark(string key, Color color, float px, float py)
        {
            return DrawMark(key, Art.Get(key), color, px, py, _cell);
        }


        private static void DrawGroundMark(PoolsState.Pool p, Sprite s, float px, float py, float w)
        {
            string picture = p.PictureName;
            float foot = py;

            if (HalfOfShelf(p.Pos, picture, "_low", -1, "_up")) return;
            if (HalfOfShelf(p.Pos, picture, "_up", 1, "_low"))
            {
                picture = picture.Substring(0, picture.Length - "_up".Length) + "_whole";
                s = ModPicture(p.Source, picture);
                foot += _cell;
            }
            string key = "ground:" + p.Source + ":" + picture;
            var cells = new List<Pos>(p.Cells);
            if (foot != py) cells.Add(new Pos(p.Pos.X, p.Pos.Y + 1));
            bool finds = cells.Exists(Finds), drawn = DrawMark(key, s, finds ? ColCrateMark : ColCoverMark, px, foot, w);
            foreach (Pos c in cells) { DevCoverMarks.Remove(c); DevCrateMarks.Remove(c); if (drawn) (finds ? DevCrateMarks : DevCoverMarks)[c] = key; }
        }


        private static bool HalfOfShelf(Pos at, string picture, string mine, int dy, string other)
        {
            if (picture == null || !picture.StartsWith("nr_shelf_down_") || !picture.EndsWith(mine)) return false;
            PoolsState.Pool? next = PoolsState.Thing(_b, new Pos(at.X, at.Y + dy));
            return next != null && next.Value.PictureName == picture.Substring(0, picture.Length - mine.Length) + other;
        }

        private static bool Finds(Pos at) { return _b.Containers.Exists(k => k.Cover && !k.Emptied && k.Pos == at); }


        private static bool DrawMark(string key, Sprite s, Color color, float px, float py, float w)
        {
            if (s == null) return false;
            float h = w * s.rect.height / s.rect.width;
            return DrawOutline(_objectLayer, key, s, color, px, py + _cell - h, w, h);
        }





        private static bool DrawOutline(RectTransform layer, string key, Sprite s, Color color, float x, float y, float w, float h)
        {
            if (s == null) return false;
            int k = Mathf.Max(1, Mathf.RoundToInt(_cell / 48f * s.rect.width / w));
            Sprite o = OutlineOf(key + "@" + k, s, k);
            if (o == null) return false;
            PlaceOutline(layer, s, o, color, x, y, w, h);
            return true;
        }


        private static Image PlaceOutline(RectTransform layer, Sprite s, Sprite o, Color color, float x, float y, float w, float h)
        {
            float dx = w / s.rect.width * ((o.rect.width - s.rect.width) / 2f), dy = h / s.rect.height * ((o.rect.height - s.rect.height) / 2f);
            Image img = Ui.Box(layer, x - dx, y - dy, w + 2f * dx, h + 2f * dy, color);
            img.sprite = o;
            return img;
        }
    }
}
