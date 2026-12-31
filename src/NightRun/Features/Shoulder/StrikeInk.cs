using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal sealed class StrikeInk : MaskableGraphic
    {

        internal static readonly Color32 Dark = new Color32(22, 18, 30, 255);

        private struct Quad { internal Vector2 A, B, C, D; internal Color32 K; }
        private readonly List<Quad> _quads = new List<Quad>();

        internal void Wipe() { if (_quads.Count > 0) { _quads.Clear(); SetVerticesDirty(); } }

        internal void Put(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color k) { _quads.Add(new Quad { A = a, B = b, C = c, D = d, K = k }); SetVerticesDirty(); }

        internal void Box(Vector2 mid, float w, float h, Color k) { var x = new Vector2(w / 2f, 0f); var y = new Vector2(0f, h / 2f); Put(mid - x + y, mid + x + y, mid + x - y, mid - x - y, k); }

        internal void Line(Vector2 a, Vector2 b, float wa, float wb, Color k)
        {
            Vector2 n = Vector2.Perpendicular((b - a).normalized) / 2f;
            Put(a + n * wa, b + n * wb, b - n * wb, a - n * wa, k);
        }

        internal void Ring(Vector2 mid, float r0, float r1, Color k)
        {
            const int n = 72;
            Vector2 was = Vector2.right;
            for (int i = 1; i <= n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                var now = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Put(mid + was * r0, mid + was * r1, mid + now * r1, mid + now * r0, k);
                was = now;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Quad q in _quads)
            {
                int n = vh.currentVertCount;
                vh.AddVert(q.A, q.K, Vector2.zero); vh.AddVert(q.B, q.K, Vector2.zero); vh.AddVert(q.C, q.K, Vector2.zero); vh.AddVert(q.D, q.K, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
