using System;
using UnityEngine;

namespace NightRun
{

    internal sealed class FlatPen : IShotPen
    {
        private readonly PonderPaint _paint;
        private readonly float _ox, _oy, _cell, _unit;

        internal FlatPen(PonderPaint paint, float ox, float oy, float cell, float unit) { _paint = paint; _ox = ox; _oy = oy; _cell = cell; _unit = unit; }

        public ShotDot At(ShotSpot s) { return new ShotDot { At = Put(s, _ox, _oy, _cell), Cell = _cell, Unit = _unit }; }
        public ShotSpot Stop(ShotSpot from, ShotSpot end) { return end.OnChest; }
        public void Line(Vector2 a, Vector2 b, float thick, Color c) { _paint.Line(a, b, thick, c); }
        public void Box(Vector2 corner, float size, Color c) { _paint.Box(corner.x, corner.y, size, size, c); }

        internal static Vector2 Put(ShotSpot s, float ox, float oy, float cell) { return new Vector2(ox + (s.X + 0.5f) * cell, oy + (s.Y + 1f - s.High) * cell); }

        internal static ShotSpot Spot(Vector2 at, float row, float ox, float oy, float cell) { return new ShotSpot((at.x - ox) / cell - 0.5f, row, row + 1f - (at.y - oy) / cell); }
    }


    internal sealed class ShotFx : MonoBehaviour
    {
        private PonderPaint _paint;
        private FlatPen _pen;
        private Func<IShotPen, float, bool> _draw;
        private float _t;

        internal static void Spawn(RectTransform layer, string name, float ox, float oy, float cell, Func<IShotPen, float, bool> draw)
        {
            if (layer == null) return;
            RectTransform root = Ui.Rect(layer, name, 0f, 0f, 1f, 1f);
            ShotFx f = root.gameObject.AddComponent<ShotFx>();
            f._paint = new PonderPaint(root);
            f._pen = new FlatPen(f._paint, ox, oy, cell, 1f);
            f._draw = draw;
            f.Draw();
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            Draw();
        }

        private void Draw()
        {
            _paint.Begin();
            bool on = _draw(_pen, _t);
            _paint.End();
            if (!on) Destroy(gameObject);
        }
    }
}
