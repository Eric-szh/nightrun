using System;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal struct SolidLook
    {
        private const float Art = 48f;

        internal SolidDef Def;

        internal float CoverHigh;

        internal Rect At;
        internal Texture Tex;

        internal Rect Uv;

        private Scene3D _scene;
        private Shot3D _shot;
        private Color _color;
        private Vector3 _foot;
        private float _half, _high, _deep;


        internal void Paint(Scene3D scene, Shot3D shot, float middle, Color color)
        {
            _scene = scene; _shot = shot; _color = color;
            float m = shot.Solid;
            SolidDef.Part f = Def.Front;
            float drawnDeep = Def.Top != null ? Def.Top.Value.H / Art : 0f, front = -(At.y + (f.Y + f.H) / Art);
            _half = Mathf.Lerp(f.W / Art, Def.Wide / 100f, m) / 2f;

            float high = CoverHigh <= 0f ? Def.High / 100f : Mathf.Max(0f, CoverHigh - (Def.Shape == SolidShape.Box && Def.Rise != null ? Rise().height : 0f));
            _high = Mathf.Lerp(f.H / Art, high, m);
            _deep = Def.Shape == SolidShape.Board ? 0f : Mathf.Lerp(drawnDeep, Def.Deep / 100f, m);
            _foot = new Vector3(Mathf.Lerp(At.x + (f.X + f.W / 2f) / Art, At.center.x, m), 0f, Mathf.Lerp(front + drawnDeep / 2f, middle, m));
            if (Def.Shape == SolidShape.Board) Board();
            else if (Def.Shape == SolidShape.Round) Round();
            else Box();
        }

        private Scene3D.Tile Tile(SolidDef.Part p)
        {
            float w = At.width * Art, h = At.height * Art;
            float x0 = Mathf.Clamp(p.X, 0f, w - 1f), x1 = Mathf.Clamp(p.X + p.W, x0 + 1f, w), y0 = Mathf.Clamp(p.Y, 0f, h - 1f), y1 = Mathf.Clamp(p.Y + p.H, y0 + 1f, h);
            return _scene.Of(Tex, Rect.MinMaxRect(Uv.x + Uv.width * x0 / w, Uv.yMax - Uv.height * y1 / h, Uv.x + Uv.width * x1 / w, Uv.yMax - Uv.height * y0 / h));
        }

        private Scene3D.Tile Top() { return Tile(Def.Top ?? new SolidDef.Part { X = Def.Front.X, Y = Def.Front.Y, W = Def.Front.W, H = 1 }); }

        private Color Dim(float k) { return new Color(_color.r * k, _color.g * k, _color.b * k, _color.a); }

        private Vector3 Corner(float x, float y, float z) { return _foot + new Vector3(x * _half, y * _high, z * _deep / 2f); }


        private Rect Rise()
        {
            SolidDef.Part up = Def.Rise.Value, f = Def.Front;
            float k = 2f * _half / f.W;
            return new Rect((up.X - f.X - f.W / 2f) * k, 0f, up.W * k, up.H * k);
        }

        private void Board() { _scene.Face(Corner(-1, 1, 0), Corner(1, 1, 0), Corner(-1, 0, 0), Tile(Def.Front), _color); }

        private void Box()
        {
            Scene3D.Tile front = Tile(Def.Front), side = Def.Side != null ? Tile(Def.Side.Value) : front;
            Side(-1, -1, 1, -1, front, 1f);
            Side(1, 1, -1, 1, front, 0.9f);
            Side(1, -1, 1, 1, side, 0.76f);
            Side(-1, 1, -1, -1, side, 0.8f);
            if (_shot.Sees(Corner(0, 1, 0), Vector3.up)) _scene.Face(Corner(-1, 1, 1), Corner(1, 1, 1), Corner(-1, 1, -1), Top(), _color);
            if (Def.Rise == null) return;
            Rect up = Rise();
            Vector3 low = _foot + new Vector3(up.x, _high, -_deep / 2f), high = low + Vector3.up * up.height;
            _scene.Face(high, high + Vector3.right * up.width, low, Tile(Def.Rise.Value), _color);
        }


        private void Side(int x0, int z0, int x1, int z1, Scene3D.Tile t, float dim)
        {
            Vector3 a = Corner(x0, 1, z0), b = Corner(x1, 1, z1);
            if (_shot.Sees(a, new Vector3(z1 - z0, 0f, x0 - x1))) _scene.Face(a, b, Corner(x0, 0, z0), t, Dim(dim));
        }


        private static readonly float[] From = { 0.29f, 0.71f, 1f, 0.71f, 0.29f, 0f, 0.29f, 0f }, To = { 0.71f, 1f, 0.71f, 0.29f, 0f, 0.29f, 0f, 0.29f };


        private Vector3 Edge(int i, float y) { float a = (i + 0.5f) * Mathf.PI / 4f; return Corner(Mathf.Sin(a), y, -Mathf.Cos(a)); }
        private static Vector2 OnTop(int i) { float a = (i + 0.5f) * Mathf.PI / 4f; return new Vector2(0.5f + 0.48f * Mathf.Sin(a), 0.5f - 0.48f * Mathf.Cos(a)); }

        private void Round()
        {
            Scene3D.Tile t = Tile(Def.Front), top = Top();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 l = Edge(i - 1, 1f), r = Edge(i, 1f), side = r - l;
                if (!_shot.Sees(l, new Vector3(side.z, 0f, -side.x))) continue;
                _scene.Face(l, r, Edge(i - 1, 0f), Edge(i, 0f), t, new Vector2(From[i], 1f), new Vector2(To[i], 1f), new Vector2(From[i], 0f), new Vector2(To[i], 0f), Dim(0.85f + 0.15f * Mathf.Cos(a)));
            }
            for (int i = 3; i > 0 && _shot.Sees(Corner(0, 1, 0), Vector3.up); i--)
                _scene.Face(Edge(7 - i, 1f), Edge(i, 1f), Edge(8 - i, 1f), Edge(i - 1, 1f), top, OnTop(7 - i), OnTop(i), OnTop(8 - i), OnTop(i - 1), _color);
            if (Def.Rise == null) return;
            Rect up = Rise();
            _scene.Card(_foot + Vector3.up * _high, new Vector2(up.xMin, up.yMax), new Vector2(up.xMax, up.yMax), new Vector2(up.xMin, 0f), Tile(Def.Rise.Value), _color);
        }
    }
}
