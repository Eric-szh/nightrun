using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class BattleView
    {


        private static bool SeeThrough(Pos p)
        {
            if (!_b.Grid.InBounds(p) || _b.IsShelf(p) || (IsWall(p.X, p.Y) && !DoorAt(p))) return false;
            return DoorAt(p) || _b.Grid.Get(p) != Terrain.Floor || StandingAt(p).Count > 0 || _b.BodyAt(p) != null || PoolsState.Thing(_b, p) != null
                || _b.IsShelf(new Pos(p.X, p.Y - 1)) || _b.Containers.Exists(k => k.Pos == p) || _b.Traps.Exists(t => t.Pos == p) || _b.FoeTraps.Exists(t => t.Pos == p);
        }

        private static void DrawShelf(int x, int y, float px, float py)
        {
            Pos above = new Pos(x, y - 1), below = new Pos(x, y + 1);
            char up = _b.IsShelf(above) ? 's' : 'o';
            char down = _b.IsShelf(below) ? 's' : IsWall(x, y + 1) || DoorAt(below) ? 'w' : 'f';
            string key = "nr_shelf_" + up + down + (_b.IsShelf(new Pos(x - 1, y)) ? "1" : "0") + (_b.IsShelf(new Pos(x + 1, y)) ? "1" : "0");
            if (!Sprite(_objectLayer, key, px, py, false, 1f, SeeThrough(above) ? (Color?)new Color(1f, 1f, 1f, 0.45f) : null)) Wall(x, y, px, py);
            else if (down == 'f') FootLine(x, y, px, py);
        }




        private const float TipFor = 0.3f, TipRest = 0.15f;


        private static readonly HashSet<Pos> _tipping = new HashSet<Pos>();





        private static float TipBeat(BattleEvent e, int index)
        {
            if (!FeelOn) return TipRest;
            Pos c = e.From, d = new Pos(e.To.X - c.X, e.To.Y - c.Y);

            List<Pos> under;
            using (PlayScreen.Before()) _b.TipCells(new Pos(c.X - d.X, c.Y - d.Y), c, out under);
            var hidden = new List<Pos> { c };
            foreach (Pos at in under)
            {
                if (PoolsState.Thing(_b, at) == null) continue;
                bool was;
                using (PlayScreen.Before()) was = PoolsState.Thing(_b, at) != null;
                if (!was) hidden.Add(at);
            }

            RectTransform g = Ui.Rect(_fxLayer, "shelf_fall", 0f, 0f, CanvasW, CanvasH);
            var up = new List<Image>();
            using (PlayScreen.Before()) DrawWhole(g, c, up);
            if (up.Count == 0) { UnityEngine.Object.Destroy(g.gameObject); return TipRest; }
            bool shelf;
            using (PlayScreen.Before()) shelf = _b.IsShelf(c);
            if (shelf) TipShelf(g, up[0], c, d, under);
            else TipHeap(g, up, c, d, under, hidden);
            g.gameObject.AddComponent<FadeFx>().BeginGroup(TipFor + TipRest, 0.05f);
            _tipping.UnionWith(hidden);
            After(TipFor, () =>
            {
                _tipping.ExceptWith(hidden);
                RebuildSoon();
                Shake();
                foreach (Pos at in under)
                    FxDust(FxOver(Center(at), at.Y), FxOver(Center(c), c.Y));
            });
            return TipFor + TipRest;
        }




        private static void TipShelf(RectTransform g, Image stand, Pos c, Pos d, List<Pos> under)
        {
            List<PoolsState.Pool> pieces;
            using (PlayScreen.Before()) pieces = _b.ShelfPieces(c, d, under);
            var down = new List<Image>();
            foreach (PoolsState.Pool p in pieces) down.Add(DrawGroundUpright(g, p, GroundPicture(p), _ox + p.Pos.X * _cell, _oy + p.Pos.Y * _cell));
            Rect from = Around(new List<Image> { stand });

            stand.gameObject.AddComponent<TipHinge>().Begin(from, down.Count > 0 ? Around(down) : Flat(from, under), d, _cell, TipFor);
            foreach (Image img in down)
            {
                img.canvasRenderer.SetAlpha(0f);
                Image shown = img;
                After(TipFor, () => { if (shown != null) shown.canvasRenderer.SetAlpha(1f); });
            }
        }


        private static void TipHeap(RectTransform g, List<Image> up, Pos c, Pos d, List<Pos> under, List<Pos> hidden)
        {
            var down = new List<Image>();
            foreach (Pos at in hidden) DrawWhole(g, at, down);
            Rect from = Around(up), to = down.Count > 0 ? Around(down) : Flat(from, under.FindAll(p => _b.UnitAt(p) == null));
            foreach (Image img in up) img.gameObject.AddComponent<TipWarp>().Begin(from, from, to, d, _cell, TipFor, false, down.Count > 0);
            foreach (Image img in down) img.gameObject.AddComponent<TipWarp>().Begin(to, from, to, d, _cell, TipFor, true, true);
        }


        private static void DrawWhole(RectTransform layer, Pos c, List<Image> into)
        {
            float px = _ox + c.X * _cell, py = _oy + c.Y * _cell;
            int had = layer.childCount;
            if (_b.IsShelf(c)) SpriteIn(layer, "nr_shelf_of00", px, py, _cell, Ambient, false, 1f, null);
            else
            {
                PoolsState.Pool? on = PoolsState.Thing(_b, c);
                if (on != null && on.Value.Pos.Equals(c))
                {
                    Sprite s = GroundPicture(on.Value);
                    if (s != null) DrawGroundUpright(layer, on.Value, s, px, py);
                }
            }
            for (int i = had; i < layer.childCount; i++) into.Add(layer.GetChild(i).GetComponent<Image>());
        }


        private static Rect Flat(Rect from, List<Pos> under)
        {
            if (under.Count == 0) return from;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (Pos p in under) { x0 = Mathf.Min(x0, p.X); y0 = Mathf.Min(y0, p.Y); x1 = Mathf.Max(x1, p.X); y1 = Mathf.Max(y1, p.Y); }
            float bottom = _oy + (y1 + 1) * _cell, height = y1 > y0 ? (y1 - y0 + 1) * _cell : _cell * 0.7f;
            return new Rect(_ox + x0 * _cell, bottom - height, (x1 - x0 + 1) * _cell, height);
        }


        private static Rect Around(List<Image> all)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (Image img in all)
            {
                RectTransform t = img.rectTransform;
                float x = t.anchoredPosition.x + t.rect.xMin, y = -t.anchoredPosition.y - t.rect.yMax;
                x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x + t.rect.width); y1 = Mathf.Max(y1, y + t.rect.height);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
    }
}
