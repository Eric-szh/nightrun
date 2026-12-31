using System;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal sealed class NearSheet : MaskableGraphic
    {
        private Texture _tex;
        private Rect _uv;
        private Vector2 _size;
        private int _cells = 1;

        private Func<Vector2, Vector2> _where;

        public override Texture mainTexture { get { return _tex != null ? _tex : s_WhiteTexture; } }


        internal void Show(Texture tex, Rect uv, Vector2 size, int cells, Func<Vector2, Vector2> where)
        {
            enabled = tex != null;
            if (tex == null) return;
            if (_tex != tex) { _tex = tex; SetMaterialDirty(); }
            _uv = uv; _size = size; _cells = cells; _where = where;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_where == null) return;
            int n = _cells + 1;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (float)x / _cells, v = (float)y / _cells;
                vh.AddVert(_where(new Vector2(u * _size.x, v * _size.y)), color, new Vector2(_uv.x + u * _uv.width, _uv.y + (1f - v) * _uv.height));
            }
            for (int y = 0; y < _cells; y++) for (int x = 0; x < _cells; x++)
            {
                int i = y * n + x;
                vh.AddTriangle(i, i + 1, i + n + 1);
                vh.AddTriangle(i, i + n + 1, i + n);
            }
        }
    }
}
