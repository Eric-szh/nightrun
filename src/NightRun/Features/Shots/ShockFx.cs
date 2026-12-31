using UnityEngine;

namespace NightRun
{




    internal sealed class ShockFx : MonoBehaviour
    {

        private sealed class QuadPen : IShotPen
        {
            private readonly PixelQuads _on;
            internal QuadPen(PixelQuads on) { _on = on; }
            public ShotDot At(ShotSpot s) { return new ShotDot { Cell = 48f, Unit = 1f }; }
            public ShotSpot Stop(ShotSpot from, ShotSpot end) { return end; }
            public void Line(Vector2 a, Vector2 b, float thick, Color c) { }
            public void Box(Vector2 corner, float size, Color c) { _on.Put(corner.x, corner.y, size, size, c); }
        }

        private RectTransform _rt;
        private PixelQuads _board;
        private QuadPen _pen;
        private float _amp;


        internal float Age { get; private set; }
        internal float Left { get { return Mathf.Max(0f, ShotArt.ShockTime - Age); } }


        internal static void Begin(RectTransform body, RectTransform layer, Vector2 at, float cell)
        {
            ShockFx s = body.gameObject.AddComponent<ShockFx>();
            s._rt = body;
            s._amp = Mathf.Max(1f, Mathf.Round(cell * 0.05f));
            s._board = Ui.Rect(layer, "nightrun_shock", at.x, at.y, 1f, 1f).gameObject.AddComponent<PixelQuads>();
            s._board.raycastTarget = false;
            s._board.Unit = cell / 48f;
            s._pen = new QuadPen(s._board);
        }

        private void Update()
        {
            Age += Time.unscaledDeltaTime * BattleView.Speed;
            _board.Wipe();
            if (!ShotArt.Shock(_pen, default(ShotSpot), Age)) { _rt.anchoredPosition = Vector2.zero; Destroy(this); return; }
            _rt.anchoredPosition = new Vector2((int)(Age / 0.03f) % 2 == 0 ? _amp : -_amp, 0f);
        }

        private void OnDestroy() { if (_board != null) Destroy(_board.gameObject); }
    }
}
