using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal class TipWarp : BaseMeshEffect
    {
        private const int Rows = 4, Cols = 4;
        private Rect _own, _from, _to;
        private Pos2 _d;
        private float _cell, _dur, _t;
        private bool _lying, _swap;

        private struct Pos2 { public int X, Y; }

        public void Begin(Rect own, Rect from, Rect to, NightRun.Rules.Pos d, float cell, float dur, bool lying, bool swap)
        {
            _own = own; _from = from; _to = to; _d = new Pos2 { X = d.X, Y = d.Y }; _cell = cell; _dur = dur; _lying = lying; _swap = swap;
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
            float show = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, Done));
            graphic.canvasRenderer.SetAlpha(_lying ? show : _swap ? 1f - show * show : 1f);
            graphic.SetVerticesDirty();
        }


        private Vector2 At(float u, float v)
        {
            float e = Done;

            float toward = _d.X > 0 ? u : _d.X < 0 ? 1f - u : 0.5f;
            float pv = Mathf.Lerp(e * e, Mathf.Min(1f, e * 1.6f), toward), px = e;

            float slide = v <= 0f ? Mathf.Lerp(e * e * e, e, toward) : px;
            float x = Mathf.Lerp(_from.x + u * _from.width, _to.x + u * _to.width, slide);
            float y = Mathf.Lerp(_from.yMax - v * _from.height, _to.yMax - v * _to.height, pv);
            float bump = Mathf.Sin(Mathf.PI * px) * v;
            x += _d.X * _cell * 0.35f * bump;
            x += _d.Y * (u - 0.5f) * _cell * 0.45f * bump;
            if (_d.Y != 0) y += (pv - px) * _cell * 0.15f * v;
            return new Vector2(x, y);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount != 4) return;
            UIVertex a = default(UIVertex), b = default(UIVertex);
            vh.PopulateUIVertex(ref a, 0);
            vh.PopulateUIVertex(ref b, 2);
            vh.Clear();
            Vector2 org = ((RectTransform)transform).anchoredPosition;
            for (int row = 0; row < Rows; row++)
                for (int col = 0; col < Cols; col++)
                {
                    int n = vh.currentVertCount;
                    for (int k = 0; k < 4; k++)
                    {
                        float fx = (col + (k == 2 || k == 3 ? 1 : 0)) / (float)Cols, fy = (row + (k == 1 || k == 2 ? 1 : 0)) / (float)Rows;
                        UIVertex p = a;
                        float lx = Mathf.Lerp(a.position.x, b.position.x, fx), ly = Mathf.Lerp(a.position.y, b.position.y, fy);
                        float u = (org.x + lx - _own.x) / _own.width, v = (_own.yMax + org.y + ly) / _own.height;
                        Vector2 q = At(u, v);
                        p.position = new Vector3(q.x - org.x, -q.y - org.y, 0f);
                        p.uv0 = new Vector2(Mathf.Lerp(a.uv0.x, b.uv0.x, fx), Mathf.Lerp(a.uv0.y, b.uv0.y, fy));
                        vh.AddVert(p);
                    }
                    vh.AddTriangle(n, n + 1, n + 2);
                    vh.AddTriangle(n + 2, n + 3, n);
                }
        }
    }
}
