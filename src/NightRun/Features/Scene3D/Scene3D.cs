using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightRun
{






    internal sealed class Scene3D
    {
        private const int AtlasSize = 4096, Pad = 8, Art = 48;


        internal sealed class Tile { internal Texture Tex; internal Rect Uv, Atlas; }


        internal struct Patch { internal Vector2 A, B, C; internal Texture Tex; internal Rect Uv; internal Color Color; }

        private struct Key : IEquatable<Key>
        {
            internal int Tex; internal Rect Uv;
            public bool Equals(Key o) { return Tex == o.Tex && Uv == o.Uv; }
            public override int GetHashCode() { return unchecked(Tex * 397 ^ Uv.GetHashCode()); }
        }

        private struct Quad { internal Vector3 A, B, C, D; internal Vector2 Ta, Tb, Tc, Td; internal Tile Tile; internal Color Color; internal Color Mark; internal float Fade; }
        private struct Heap { internal float Far; internal int No, From, To; }

        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);


        internal RenderTexture Out { get { return _shot.OnBoard ? _still : _moving; } }
        private readonly RenderTexture _still, _moving, _again, _skinned, _atlas;
        private RenderTexture _marks;
        private Texture2D _read;
        private readonly Material _solid = new Material(Canvas.GetDefaultCanvasMaterial());
        private readonly Material _paint = new Material(Canvas.GetDefaultCanvasMaterial()), _copy = new Material(Shader.Find("Hidden/BlitCopy"));
        private readonly CommandBuffer _cmd = new CommandBuffer { name = "nightrun.scene3d" };
        private readonly MaterialPropertyBlock _with = new MaterialPropertyBlock();
        private readonly Sheet _sheet = new Sheet(), _skin = new Sheet(), _onto = new Sheet(), _full = new Sheet(), _flat = new Sheet();


        internal Color Mark = Color.black;





        internal float Fade = 1f;
        private float _skinAt;

        private readonly Dictionary<Key, Tile> _tiles = new Dictionary<Key, Tile>();
        private int _x, _y, _rowHigh;
        private bool _fresh = true;

        private RenderTexture _ground;
        private RectInt _area;
        private readonly List<Patch> _patches = new List<Patch>();

        private Shot3D _shot;
        private readonly List<Quad> _quads = new List<Quad>();
        private readonly List<Heap> _heaps = new List<Heap>();
        private Patch? _backdrop;


        internal Scene3D(int w, int h, int board)
        {
            int smooth = Mathf.Max(1, QualitySettings.antiAliasing);
            _still = Rt(w, h, false, board); _moving = Rt(w, h, false, smooth); _again = Rt(w, h, false, smooth); _skinned = Rt(w, h, false, smooth); _atlas = Rt(AtlasSize, AtlasSize, true, 1);
            _full.Quad(null, new Vector3(-1f, 1f), new Vector3(2f, 0f), new Vector3(0f, -2f), Whole, Color.white);
            _full.Upload();
            _solid.SetVector("_TextureSampleAdd", new Vector4(1f, 1f, 1f, 0f));
        }


        internal bool Fits(int w, int h, int board) { return _still.width == w && _still.height == h && _still.antiAliasing == board && _moving.antiAliasing == Mathf.Max(1, QualitySettings.antiAliasing); }

        private static RenderTexture Rt(int w, int h, bool shrinks, int smooth)
        {
            var t = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                useMipMap = shrinks, autoGenerateMips = false, wrapMode = TextureWrapMode.Clamp,
                filterMode = shrinks ? FilterMode.Trilinear : FilterMode.Point, anisoLevel = shrinks ? 8 : 0,
                antiAliasing = smooth,
            };
            t.Create();
            return t;
        }

        internal void Drop()
        {
            foreach (RenderTexture t in new[] { _still, _moving, _again, _skinned, _atlas, _ground, _marks }) UnityEngine.Object.Destroy(t);
            foreach (Sheet s in new[] { _sheet, _skin, _onto, _full, _flat }) UnityEngine.Object.Destroy(s.Mesh);
            UnityEngine.Object.Destroy(_read);
            UnityEngine.Object.Destroy(_paint);
            UnityEngine.Object.Destroy(_solid);
            UnityEngine.Object.Destroy(_copy);
            _cmd.Release();
        }




        internal Tile Of(Texture tex, Rect uv)
        {
            var key = new Key { Tex = tex.GetInstanceID(), Uv = uv };
            Tile t;
            if (_tiles.TryGetValue(key, out t)) return t;
            int w = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(uv.width) * tex.width)), h = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(uv.height) * tex.height));
            int k = Mathf.Clamp(320 / Mathf.Max(w, h), 1, 4), tw = w * k, th = h * k;
            if (_x + tw + 2 * Pad > AtlasSize) { _x = 0; _y += _rowHigh; _rowHigh = 0; }
            if (_y + th + 2 * Pad > AtlasSize) throw new InvalidOperationException("大图放满了，" + _tiles.Count + " 张");
            float x = _x + Pad, y = _y + Pad;
            _x += tw + 2 * Pad;
            _rowHigh = Mathf.Max(_rowHigh, th + 2 * Pad);


            float ex = 0.02f * uv.width / w, ey = 0.02f * uv.height / h;
            float[] px = { x - Pad, x, x + tw, x + tw + Pad }, py = { y - Pad, y, y + th, y + th + Pad };
            float[] u = { uv.x + ex, uv.x + ex, uv.xMax - ex, uv.xMax - ex }, v = { uv.y + ey, uv.y + ey, uv.yMax - ey, uv.yMax - ey };
            for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
                _onto.Quad(tex, On(px[i], py[j + 1], AtlasSize, AtlasSize), new Vector3((px[i + 1] - px[i]) * 2f / AtlasSize, 0f), new Vector3(0f, (py[j] - py[j + 1]) * 2f / AtlasSize),
                    Rect.MinMaxRect(u[i], v[j], u[i + 1], v[j + 1]), Color.white);
            return _tiles[key] = new Tile { Tex = tex, Uv = uv, Atlas = new Rect(x / AtlasSize, y / AtlasSize, tw / (float)AtlasSize, th / (float)AtlasSize) };
        }

        private static Vector3 On(float x, float y, float w, float h) { return new Vector3(x / w * 2f - 1f, y / h * 2f - 1f); }


        internal void Forget()
        {
            _tiles.Clear();
            _onto.Clear();
            _x = _y = _rowHigh = 0;
            _fresh = true;
        }




        internal void Ground(RectInt area, List<Patch> patches)
        {
            int k = Mathf.Clamp(Mathf.Min(AtlasSize / (area.width * Art), AtlasSize / (area.height * Art)), 1, 4), w = area.width * Art * k, h = area.height * Art * k;
            if (_ground == null || _ground.width != w || _ground.height != h)
            {
                UnityEngine.Object.Destroy(_ground);
                _ground = Rt(w, h, true, 1);
            }
            _area = area;
            _patches.Clear();
            _patches.AddRange(patches);
            _sheet.Clear();
            foreach (Patch p in patches)
                _sheet.Quad(p.Tex, On(p.A.x - area.x, area.yMax - p.A.y, area.width, area.height), new Vector3((p.B.x - p.A.x) * 2f / area.width, (p.A.y - p.B.y) * 2f / area.height),
                    new Vector3((p.C.x - p.A.x) * 2f / area.width, (p.A.y - p.C.y) * 2f / area.height), p.Uv, p.Color);
            _sheet.Upload();
            _cmd.SetRenderTarget(_ground);
            _cmd.ClearRenderTarget(false, true, Color.clear);
            Lay(_sheet, _paint, Matrix4x4.identity);
            _cmd.GenerateMips(_ground);
            Send();
        }



        internal void Begin(Shot3D shot)
        {
            _shot = shot;
            _quads.Clear();
            _heaps.Clear();
            _backdrop = null;
            Mark = Color.black;
            Fade = 1f;
            if (_y > AtlasSize * 3 / 4) Forget();
        }


        internal void Backdrop(Patch p) { _backdrop = p; }


        internal void Pile(Vector3 foot) { _heaps.Add(new Heap { Far = _shot.Far(foot), No = _heaps.Count, From = _quads.Count }); }


        internal void Face(Vector3 a, Vector3 b, Vector3 c, Tile t, Rect part, Color color) { Put(_shot.Local(a), _shot.Local(b), _shot.Local(c), t, part, color); }





        internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Tile t, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td, Color color)
        {
            _quads.Add(new Quad { A = _shot.Local(a), B = _shot.Local(b), C = _shot.Local(c), D = _shot.Local(d), Ta = ta, Tb = tb, Tc = tc, Td = td, Tile = t, Color = color, Mark = Mark, Fade = Fade });
        }

        internal void Face(Vector3 a, Vector3 b, Vector3 c, Tile t, Color color) { Face(a, b, c, t, Whole, color); }


        internal void Card(Vector3 foot, Vector2 a, Vector2 b, Vector2 c, Tile t, Color color)
        {
            Vector3 o = _shot.Local(foot), r = _shot.Right, u = _shot.Up;
            Put(o + r * a.x + u * a.y, o + r * b.x + u * b.y, o + r * c.x + u * c.y, t, Whole, color);
        }


        internal void Pane(Vector2 a, Vector2 b, Vector2 c, Tile t, Color color) { Put(Glass(a), Glass(b), Glass(c), t, Whole, color); }

        private Vector3 Glass(Vector2 p) { return (_shot.Right * (p.x - _shot.Shift.x) + _shot.Up * (p.y - _shot.Shift.y)) / _shot.Ppu; }

        private void Put(Vector3 a, Vector3 b, Vector3 c, Tile t, Rect part, Color color) 
        {
            _quads.Add(new Quad
            {
                A = a, B = b, C = c, D = a + (b - a) + (c - a), Tile = t, Color = color, Mark = Mark, Fade = Fade,
                Ta = new Vector2(part.xMin, part.yMax), Tb = new Vector2(part.xMax, part.yMax), Tc = new Vector2(part.xMin, part.yMin), Td = new Vector2(part.xMax, part.yMin),
            });
        }


        internal void Draw(Color sky, params Shot3D[] also)
        {
            Fill();
            if (_onto.Runs.Count > 0)
            {
                _onto.Upload();
                _cmd.SetRenderTarget(_atlas);
                if (_fresh) _cmd.ClearRenderTarget(false, true, Color.clear);
                _fresh = false;
                Lay(_onto, _copy, Matrix4x4.identity);
                _cmd.GenerateMips(_atlas);
            }
            View(Out, sky, _shot.Matrix(Out.width, Out.height));
            for (int i = 0; i < also.Length; i++)
            {

                Shot3D s = also[i];
                s.Solid = _shot.Solid;
                View(_again, sky, s.Matrix(Out.width, Out.height) * Matrix4x4.Translate(s.Local(_shot.At)));
                _cmd.SetRenderTarget(Out);
                _cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.identity);
                Paint(_full, 0, _paint, _again, new Color(1f, 1f, 1f, 1f / (i + 2)));
            }
            Send();
            _onto.Clear();
        }





        internal NativeArray<Color32> Marks(int w, int h, RectInt part, Color? only)
        {
            if (_marks == null) { _marks = Rt(w, h, false, 1); _read = new Texture2D(w, h, TextureFormat.RGBA32, false); }
            _flat.Clear();
            foreach (Heap at in _heaps)
                for (int i = at.From; i < at.To; i++)
                {
                    Quad q = _quads[i];
                    Color c = q.Mark;
                    if (only != null && c != only.Value) continue;
                    c.a = q.Color.a * q.Fade;
                    Rect from = q.Tile.Atlas;
                    _flat.Quad(_atlas, q.A, q.B, q.C, q.D, In(from, q.Ta), In(from, q.Tb), In(from, q.Tc), In(from, q.Td), c, c, c, c);
                }
            _flat.Upload();
            _cmd.SetRenderTarget(_marks);
            _cmd.ClearRenderTarget(false, true, Color.black);
            Lay(_flat, _solid, _shot.Matrix(Out.width, Out.height));
            Send();
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = _marks;
            _read.ReadPixels(new Rect(part.x, part.y, part.width, part.height), 0, 0, false);
            RenderTexture.active = was;
            return _read.GetRawTextureData<Color32>();
        }

        private void View(RenderTexture to, Color sky, Matrix4x4 through)
        {
            _cmd.SetRenderTarget(to);
            _cmd.ClearRenderTarget(false, true, sky);
            Lay(_sheet, _paint, through);
            if (_skinAt <= 0f) return;
            _cmd.SetRenderTarget(_skinned);
            _cmd.ClearRenderTarget(false, true, sky);
            Lay(_skin, _paint, through);
            _cmd.SetRenderTarget(to);
            _cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.identity);
            Paint(_full, 0, _paint, _skinned, new Color(1f, 1f, 1f, _skinAt));
        }

        private void Fill()
        {
            _skinAt = 0f;
            foreach (Quad q in _quads) if (q.Fade < 1f) _skinAt = Mathf.Max(_skinAt, q.Fade);
            for (int i = 0; i < _heaps.Count; i++) { Heap h = _heaps[i]; h.To = i + 1 < _heaps.Count ? _heaps[i + 1].From : _quads.Count; _heaps[i] = h; }
            _heaps.Sort((a, b) => a.Far != b.Far ? b.Far.CompareTo(a.Far) : a.No.CompareTo(b.No));
            Fill(_sheet, false);
            if (_skinAt > 0f) Fill(_skin, true);
        }


        private void Fill(Sheet to, bool skin)
        {
            bool board = _shot.OnBoard;
            to.Clear();
            if (_backdrop != null) Floor(to, _backdrop.Value);
            if (board) foreach (Patch p in _patches) Floor(to, p);
            else Floor(to);
            foreach (Heap h in _heaps)
                for (int i = h.From; i < h.To; i++)
                {
                    Quad q = _quads[i];
                    Color c = q.Color;
                    if (q.Fade < 1f)
                    {
                        if (!skin) continue;
                        c.a *= q.Fade / _skinAt;
                    }
                    Rect from = board ? q.Tile.Uv : q.Tile.Atlas;
                    to.Quad(board ? q.Tile.Tex : _atlas, q.A, q.B, q.C, q.D, In(from, q.Ta), In(from, q.Tb), In(from, q.Tc), In(from, q.Td), c, c, c, c);
                }
            to.Upload();
        }

        private static Vector2 In(Rect r, Vector2 t) { return new Vector2(r.x + r.width * t.x, r.y + r.height * t.y); }

        private void Floor(Sheet to, Patch p)
        {
            Vector3 a = _shot.Local(new Vector3(p.A.x, 0f, -p.A.y));
            to.Quad(p.Tex, a, _shot.Local(new Vector3(p.B.x, 0f, -p.B.y)) - a, _shot.Local(new Vector3(p.C.x, 0f, -p.C.y)) - a, p.Uv, p.Color);
        }


        private void Floor(Sheet to)
        {
            float w = 1f / _area.width, h = 1f / _area.height;
            for (int y = 0; y < _area.height; y++) for (int x = 0; x < _area.width; x++)
            {
                Vector3 a = Corner(x, y), b = Corner(x + 1, y), c = Corner(x, y + 1), d = Corner(x + 1, y + 1);
                Vector3 o = _shot.Local(a);
                to.Quad(_ground, o, _shot.Local(b) - o, _shot.Local(c) - o, new Rect(x * w, 1f - (y + 1) * h, w, h), Grey(a), Grey(b), Grey(c), Grey(d));
            }
        }

        private Vector3 Corner(int x, int y) { return new Vector3(_area.x + x, 0f, -_area.y - y); }
        private Color Grey(Vector3 p) { float k = _shot.Lit(p); return new Color(k, k, k, 1f); }



        private void Lay(Sheet s, Material how, Matrix4x4 through)
        {
            _cmd.SetViewProjectionMatrices(Matrix4x4.identity, through);
            for (int i = 0; i < s.Runs.Count; i++) Paint(s, i, how, s.Runs[i].Tex, Color.white);
        }

        private void Paint(Sheet s, int run, Material how, Texture tex, Color tint)
        {
            _with.SetTexture("_MainTex", tex);
            _with.SetColor("_Color", tint);
            _cmd.DrawMesh(s.Mesh, Matrix4x4.identity, how, run, 0, _with);
        }

        private void Send()
        {
            Graphics.ExecuteCommandBuffer(_cmd);
            _cmd.Clear();
        }


        private sealed class Sheet
        {
            internal struct Run { internal Texture Tex; internal int From; }

            internal readonly Mesh Mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            internal readonly List<Run> Runs = new List<Run>();
            private readonly List<Vector3> _p = new List<Vector3>();
            private readonly List<Vector2> _t = new List<Vector2>();
            private readonly List<Color> _c = new List<Color>();
            private readonly List<int> _i = new List<int>();

            internal Sheet() { Mesh.MarkDynamic(); }

            internal void Clear() { Runs.Clear(); _p.Clear(); _t.Clear(); _c.Clear(); }

            internal void Quad(Texture tex, Vector3 o, Vector3 u, Vector3 v, Rect uv, Color c) { Quad(tex, o, u, v, uv, c, c, c, c); }


            internal void Quad(Texture tex, Vector3 o, Vector3 u, Vector3 v, Rect uv, Color c0, Color c1, Color c2, Color c3)
            {
                Quad(tex, o, o + u, o + v, o + u + v, new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), c0, c1, c2, c3);
            }

            internal void Quad(Texture tex, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td, Color c0, Color c1, Color c2, Color c3)
            {
                if (Runs.Count == 0 || Runs[Runs.Count - 1].Tex != tex) Runs.Add(new Run { Tex = tex, From = _p.Count / 4 });
                _p.Add(c); _p.Add(a); _p.Add(b); _p.Add(d);
                _t.Add(tc); _t.Add(ta); _t.Add(tb); _t.Add(td);
                _c.Add(c2); _c.Add(c0); _c.Add(c1); _c.Add(c3);
            }

            internal void Upload()
            {
                int n = _p.Count / 4;
                for (int k = _i.Count / 6 * 4; k < n * 4; k += 4) { _i.Add(k); _i.Add(k + 1); _i.Add(k + 2); _i.Add(k + 2); _i.Add(k + 3); _i.Add(k); }
                Mesh.Clear();
                Mesh.SetVertices(_p); Mesh.SetUVs(0, _t); Mesh.SetColors(_c);
                Mesh.subMeshCount = Runs.Count;
                for (int r = 0; r < Runs.Count; r++)
                {
                    int to = r + 1 < Runs.Count ? Runs[r + 1].From : n;
                    Mesh.SetTriangles(_i, Runs[r].From * 6, (to - Runs[r].From) * 6, r, false);
                }
            }
        }
    }
}
