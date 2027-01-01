using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal class TipHinge : BaseMeshEffect
    {
        private Rect _stand, _land;
        private int _dx, _dy;
        private float _cell, _dur, _t;

        public void Begin(Rect stand, Rect land, NightRun.Rules.Pos d, float cell, float dur)
        {
            _stand = stand; _land = land; _dx = d.X; _dy = d.Y; _cell = cell; _dur = dur;
            if (_dx != 0)
            {
                var r = (RectTransform)transform;
                r.pivot = new Vector2(_dx > 0 ? 1f : 0f, 0f);
                r.sizeDelta = stand.size;
            }
            Apply();
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.FeelSpeed;
            Apply();
        }

        private float Done { get { float k = Mathf.Clamp01(_t / _dur); return k * k; } }

        private void Apply()
        {
            float e = Done;
            graphic.canvasRenderer.SetAlpha(e < 1f ? 1f : 0f);
            if (_dx == 0) { graphic.SetVerticesDirty(); return; }
            var r = (RectTransform)transform;
            float hinge = _dx > 0 ? _stand.xMax : _stand.xMin, near = _dx > 0 ? _land.xMin : _land.xMax;
            r.anchoredPosition = new Vector2(Mathf.Lerp(hinge, near, e), -Mathf.Lerp(_stand.yMax, _land.yMax, e));
            r.localEulerAngles = new Vector3(0f, 0f, -90f * _dx * e);

            float far = _dx > 0 ? _land.xMax : _land.xMin, reach = Mathf.Abs(far - r.anchoredPosition.x), sin = Mathf.Sin(e * Mathf.PI / 2f);
            float length = Mathf.Lerp(_stand.height, _land.width, e);
            if (length * sin > reach) length = reach / sin;
            r.localScale = new Vector3(1f, length / _stand.height, 1f);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || _dx != 0 || vh.currentVertCount != 4) return;
            float e = Done;
            float foot = Mathf.Lerp(_stand.yMax, _dy > 0 ? _land.yMin : _land.yMax, e);
            float head = Mathf.Lerp(_stand.yMin, _dy > 0 ? _land.yMax : _land.yMin, e);
            float narrow = _cell * 0.1f * Mathf.Sin(Mathf.PI * e);
            Vector2 org = ((RectTransform)transform).anchoredPosition;
            var v = default(UIVertex);
            for (int i = 0; i < 4; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                bool top = i == 1 || i == 2, right = i >= 2;
                float x = (right ? _stand.xMax : _stand.xMin) + (top ? (right ? -narrow : narrow) : 0f);
                v.position = new Vector3(x - org.x, -(top ? head : foot) - org.y, 0f);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
