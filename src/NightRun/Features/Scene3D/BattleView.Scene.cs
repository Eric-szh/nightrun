using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class BattleView
    {





        private sealed class BoardScene
        {
            internal const float WallHigh = 3f, BodyScale = 1.4f;
            internal const float WallFar = 6.5f;
            private const float RingIn = 0.3f;
            private const int PlateRows = 7;
            private const float SeamHigh = 1f / 48f;
            private static readonly Color SeamDark = new Color(0.10f, 0.09f, 0.13f), SeamLight = new Color(0.24f, 0.23f, 0.28f);
            private const int OutReach = 6;
            private const float FeetAt = 44f / 48f;

            private struct Bit
            {
                public Graphic From; public Color Fixed;
                public Vector2 A, B, C;
                public Texture Tex; public Rect Uv; public Sprite Sprite;
                public StandKind Kind;
                public bool Hint;
                public bool Shade;
                public bool Low;
                public Rect Whole, WholeUv;
                public SolidDef Solid;
                public RectTransform Person;
                public bool Plain { get { return Tex == Texture2D.whiteTexture; } }
            }

            private sealed class Spot { public int X, Y; public bool Wall, Door, Ring, Solid; public float Dim = 1f;
                public float Box, Stretch = 1f;
                public readonly List<Bit> Bits = new List<Bit>(); public Pos At { get { return new Pos(X, Y); } } }


            internal readonly Shot3D Board;

            internal readonly RectTransform Pane;

            internal Func<Pos, bool, float> Shows;


            internal Func<Pos, bool> Crouches;


            internal Func<Pos, bool, Vector3> Stands;


            internal Func<Pos, float> Grows;

            internal float WallTop = WallHigh;

            internal Func<bool> SeeThrough;

            internal Func<Pos, float> Glass;
            private Pos _drawing;
            private const float GlassLeft = 0.3f, RimHigh = 0.03f;
            private static readonly Color Rim = new Color(0.82f, 0.86f, 1f);


            internal Func<Pos, bool, Color> Mark;


            internal Action<Scene3D> Also;

            internal Scene3D Scene { get { return _scene; } }


            internal readonly float Scale;

            private readonly Scene3D _scene;
            private readonly RawImage _image;
            private readonly Dictionary<Sprite, SolidDef> _solids = new Dictionary<Sprite, SolidDef>();
            private static readonly Dictionary<Sprite, float> _blank = new Dictionary<Sprite, float>();
            private readonly List<Spot> _spots = new List<Spot>();
            private Spot[] _cells;
            private readonly List<Bit> _floor = new List<Bit>(), _person = new List<Bit>();
            private readonly List<KeyValuePair<Transform, int>> _boxes = new List<KeyValuePair<Transform, int>>();
            private readonly List<KeyValuePair<Transform, Transform>> _people = new List<KeyValuePair<Transform, Transform>>();
            private readonly List<Scene3D.Patch> _patches = new List<Scene3D.Patch>();
            private int _floorSig;
            private Shot3D _shot;
            private float _m, _lit;

            internal BoardScene()
            {
                Camera cam = WindowArea.CamOf(_window.GetComponentInParent<Canvas>());
                var corner = new Vector3[4];
                _window.GetWorldCorners(corner);
                Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corner[0]), b = RectTransformUtility.WorldToScreenPoint(cam, corner[2]);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(a.x)), y0 = Mathf.Max(0, Mathf.FloorToInt(a.y)), x1 = Mathf.Min(Screen.width, Mathf.CeilToInt(b.x)), y1 = Mathf.Min(Screen.height, Mathf.CeilToInt(b.y));

                _scene = SceneShelf.Of(_window).Take(x1 - x0, y1 - y0, cam == null ? 1 : Mathf.Max(1, QualitySettings.antiAliasing));

                Scale = (y1 - y0) / 270f;

                Vector2 l0, l1;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_window, new Vector2(x0, y1), cam, out l0);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_window, new Vector2(x1, y0), cam, out l1);
                Pane = Ui.Rect(_window, "scene3d", l0.x, -l0.y, l1.x - l0.x, l0.y - l1.y);
                _image = Pane.gameObject.AddComponent<RawImage>();
                _image.raycastTarget = false;
                var end = Pane.gameObject.AddComponent<PaneEnd>();
                end.Scene = _scene; end.Shelf = SceneShelf.Of(_window);


                Vector2 o = RectTransformUtility.WorldToScreenPoint(cam, _pan.TransformPoint(new Vector3(_ox, -_oy))), e = RectTransformUtility.WorldToScreenPoint(cam, _pan.TransformPoint(new Vector3(_ox + 10f * _cell, -_oy)));
                float ppu = (e.x - o.x) / 10f;
                Board = Shot3D.Board(new Vector3(((x0 + x1) / 2f - o.x) / ppu, 0f, ((y0 + y1) / 2f - o.y) / ppu), ppu);

                foreach (SolidDef d in SolidDef.All())
                {
                    Sprite s = ModPicture(d.Source, d.Picture);
                    if (s != null) _solids[s] = d;
                }
                ReadBoard();
            }

            internal void Drop() { UnityEngine.Object.Destroy(Pane.gameObject); }


            private sealed class PaneEnd : MonoBehaviour
            {
                internal Scene3D Scene; internal SceneShelf Shelf;
                private void OnDestroy() { Shelf.Back(Scene); }
            }


            private sealed class SceneShelf : MonoBehaviour
            {
                private Scene3D _kept;
                private bool _shut;

                internal static SceneShelf Of(RectTransform window)
                {
                    var s = window.GetComponent<SceneShelf>();
                    return s != null ? s : window.gameObject.AddComponent<SceneShelf>();
                }

                internal Scene3D Take(int w, int h, int board)
                {
                    Scene3D s = _kept;
                    _kept = null;
                    if (s != null && s.Fits(w, h, board)) return s;
                    if (s != null) s.Drop();
                    return new Scene3D(w, h, board);
                }

                internal void Back(Scene3D s)
                {
                    if (_shut || _kept != null) s.Drop(); else _kept = s;
                }

                private void OnDestroy()
                {
                    _shut = true;
                    if (_kept != null) _kept.Drop();
                }
            }



            private void ReadBoard()
            {
                Grid g = _b.Grid;
                _spots.Clear(); _floor.Clear(); _boxes.Clear(); _people.Clear();
                _floorSig = 0;
                foreach (Transform t in new Transform[] { _floorLayer, _markLayer }) Read(t, _floor, StandKind.Flat);
                int shade = _floor.Count;
                Read(_shade.transform, _floor, StandKind.Flat);
                for (int i = shade; i < _floor.Count; i++) { Bit b = _floor[i]; b.Shade = true; _floor[i] = b; }
                Read(_standLayer, _floor, StandKind.Card);
                Read(_hoodLayer, _floor, StandKind.Flat);
                int hint = _floor.Count;
                foreach (Transform t in new Transform[] { _tintLayer, _rangeLayer, _squadMarks }) Read(t, _floor, StandKind.Flat);
                for (int i = hint; i < _floor.Count; i++) { Bit b = _floor[i]; b.Hint = true; _floor[i] = b; }

                _cells = new Spot[g.W * g.H];
                for (int i = 0; i < _cells.Length; i++)
                {
                    var s = _cells[i] = new Spot { X = i % g.W, Y = i / g.W };
                    s.Door = DoorAt(s.At);
                    s.Wall = BareWall(s.At);
                    s.Box = (float)_b.BoxHeightAt(s.At);
                    foreach (RectTransform box in new[] { _objS[i], _objD[i] })
                    {
                        _boxes.Add(new KeyValuePair<Transform, int>(box, box.childCount));
                        for (int k = 0; k < box.childCount; k++)
                        {
                            Transform t = box.GetChild(k);
                            if (!t.gameObject.activeSelf) continue;
                            if (_uKeep.Contains(t)) { s.Bits.Add(new Bit { Person = (RectTransform)t }); _people.Add(new KeyValuePair<Transform, Transform>(t, box)); }
                            else Read(t, s.Bits, StandMark.Of(t));
                        }
                    }
                    _spots.Add(s);
                }

                foreach (Bit one in _floor)
                {
                    Bit b = one;
                    if (b.Kind != StandKind.Card) continue;
                    b.Low = true;
                    Vector2 mid = b.Whole.center;
                    _cells[Mathf.Clamp(Mathf.FloorToInt(mid.y), 0, g.H - 1) * g.W + Mathf.Clamp(Mathf.FloorToInt(mid.x), 0, g.W - 1)].Bits.Insert(0, b);
                }
                foreach (Spot s in _spots)
                {
                    s.Solid = s.Bits.Exists(b => b.Solid != null);
                    if (s.Box > 0f && !s.Solid) s.Stretch = StretchTo(s);
                }


                for (int y = Mathf.Max(-OutReach, _outY0); y < Mathf.Min(g.H + OutReach, _outY0 + _outRows); y++) for (int x = Mathf.Max(-OutReach, _outX0); x < Mathf.Min(g.W + OutReach, _outX0 + _outCols); x++)
                {
                    if (g.InBounds(new Pos(x, y))) continue;
                    int away = Mathf.Max(Mathf.Max(-x, x - g.W + 1), Mathf.Max(-y, y - g.H + 1));
                    if (away < OutReach && !OutWall(x, y)) continue;
                    Sprite top, front; Color tint; bool flip;
                    WallArt(x, y, out top, out front, out tint, out flip);
                    var s = new Spot { X = x, Y = y, Wall = true, Ring = true, Dim = away == 1 ? 1f : 0.6f - 0.04f * away };
                    s.Bits.Add(Slab(x, y - WallLift, 1f, top, Ambient, flip));
                    s.Bits.Add(Slab(x, y + 1 - WallLift, WallLift, front, tint * Ambient, flip));
                    _spots.Add(s);
                }
            }






            private float StretchTo(Spot s)
            {
                float high = 0f;
                foreach (Bit b in s.Bits)
                    if (b.Kind == StandKind.Box && b.Sprite != null) high = Mathf.Max(high, s.Y + FeetAt - (b.Whole.yMin + Blank(b.Sprite) * b.Whole.height));
                return high > 0f ? Mathf.Max(0.85f, s.Box / high) : 1f;
            }


            private float Blank(Sprite s)
            {
                float blank;
                if (_blank.TryGetValue(s, out blank)) return blank;
                Pix p = Framed(s);
                if (p != null)
                {
                    int i = 0;
                    while (i < p.P.Length && p.P[i].a <= 100) i++;
                    blank = i / p.W / (float)p.H;
                }
                return _blank[s] = blank;
            }

            private static Bit Slab(float x, float y, float high, Sprite s, Color c, bool flip = false)
            {
                return new Bit { A = new Vector2(x, y), B = new Vector2(x + 1, y), C = new Vector2(x, y + high), Tex = s.texture, Uv = PartUv(s, 0f, 1f, flip), Fixed = c, Kind = StandKind.Wall };
            }


            private void Read(Transform t, List<Bit> into, StandKind kind)
            {
                if (t == null || !t.gameObject.activeSelf) return;
                var g = t.GetComponent<MaskableGraphic>();
                Bit b;
                if (g == null) _boxes.Add(new KeyValuePair<Transform, int>(t, t.childCount));
                else if (Picture(g, null, default(Rect), out b)) { b.Kind = kind; into.Add(b); }
                for (int i = 0; i < t.childCount; i++) Read(t.GetChild(i), into, kind);
            }


            private bool Picture(MaskableGraphic g, Sprite instead, Rect box, out Bit b)
            {
                b = new Bit { From = g, Tex = Texture2D.whiteTexture, Uv = new Rect(0f, 0f, 1f, 1f) };
                var img = g as Image; var raw = g as RawImage;
                if (img == null && raw == null) return false;
                Sprite s = instead ?? (img != null ? img.sprite : null);
                Rect r = instead != null ? new Rect(box.x, -box.y - box.height, box.width, box.height) : g.rectTransform.rect, whole = r;
                Transform t = instead != null ? g.transform.parent : g.transform;
                b.WholeUv = b.Uv;
                if (raw != null) { b.Tex = raw.texture ?? b.Tex; b.Uv = raw.uvRect; }
                if (s != null)
                {

                    Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(s), pad = UnityEngine.Sprites.DataUtility.GetPadding(s);
                    Vector2 size = s.rect.size;
                    b.Tex = s.texture; b.Sprite = s;
                    b.Uv = Rect.MinMaxRect(uv.x, uv.y, uv.z, uv.w);
                    r = Rect.MinMaxRect(r.x + r.width * (pad.x / size.x), r.y + r.height * (pad.y / size.y), r.x + r.width * ((size.x - pad.z) / size.x), r.y + r.height * ((size.y - pad.w) / size.y));
                    float u = b.Uv.width / (size.x - pad.x - pad.z), v = b.Uv.height / (size.y - pad.y - pad.w);
                    b.WholeUv = new Rect(b.Uv.x - pad.x * u, b.Uv.y - pad.y * v, size.x * u, size.y * v);
                    _solids.TryGetValue(s, out b.Solid);
                }
                b.A = At(t, r.xMin, r.yMax); b.B = At(t, r.xMax, r.yMax); b.C = At(t, r.xMin, r.yMin);
                Vector2 p = At(t, whole.xMin, whole.yMax), q = At(t, whole.xMax, whole.yMin);
                b.Whole = Rect.MinMaxRect(p.x, p.y, q.x, q.y);
                return true;
            }

            private static Vector2 At(Transform t, float x, float y)
            {
                Vector3 v = _pan.InverseTransformPoint(t.TransformPoint(new Vector3(x, y)));
                return new Vector2((v.x - _ox) / _cell, (-v.y - _oy) / _cell);
            }


            private static Color Now(ref Bit b)
            {
                if (b.From == null) return b.Fixed;
                CanvasRenderer on = b.From.canvasRenderer;
                Color by = on.GetColor();
                by.a *= on.GetInheritedAlpha();
                return b.From.enabled ? b.From.color * by : Color.clear;
            }


            private bool Redrawn()
            {
                foreach (KeyValuePair<Transform, int> k in _boxes) if (k.Key == null || k.Key.childCount != k.Value) return true;
                foreach (KeyValuePair<Transform, Transform> k in _people) if (k.Key.parent != k.Value) return true;
                foreach (Spot s in _spots) if (!s.Ring && s.Bits.Exists(Gone)) return true;
                return _floor.Exists(Gone);
            }

            private static bool Gone(Bit b) { return b.Person == null && (b.From == null || !b.From.gameObject.activeSelf); }


            private void LayFloor()
            {
                bool board = _shot.OnBoard;

                int step = Mathf.RoundToInt((FeetAt - 0.5f) * _m * 48f);
                Vector2 slide = Vector2.down * (step / 48f);
                int sig = (_shade.Version * 2 + (board ? 1 : 0)) * 31 + step;
                List<Scene3D.Patch> patches = _patches;
                patches.Clear();
                for (int i = 0; i < _floor.Count; i++)
                {
                    Bit b = _floor[i];
                    if (!board && (b.Hint || b.Kind == StandKind.Card)) continue;
                    if (b.Shade) { b.A += slide; b.B += slide; b.C += slide; }
                    Color c = Now(ref b);
                    sig = unchecked(sig * 31 + c.GetHashCode());
                    if (c.a > 0f) patches.Add(new Scene3D.Patch { A = b.A, B = b.B, C = b.C, Tex = b.Tex, Uv = b.Uv, Color = c });
                }
                if (sig == _floorSig) return;
                _floorSig = sig;
                _scene.Ground(new RectInt(-1, -1, _b.Grid.W + 2, _b.Grid.H + 2), patches);
            }




            internal void Paint(Shot3D shot, params Shot3D[] also)
            {
                if (Redrawn()) ReadBoard();
                _shot = shot;
                _m = shot.Solid;
                LayFloor();
                _scene.Begin(shot);
                _scene.Backdrop(new Scene3D.Patch
                {
                    A = new Vector2(_outX0, _outY0), B = new Vector2(_outX0 + _outCols, _outY0), C = new Vector2(_outX0, _outY0 + _outRows),
                    Tex = _outTex, Uv = new Rect(0f, 0f, 1f, 1f), Color = Color.white,
                });
                foreach (Spot s in _spots)
                {
                    var foot = new Vector3(s.X + 0.5f, 0f, -s.Y - 0.5f);
                    float shows = ShowsNow(s.At, false), props = ShowsNow(s.At, true);
                    _scene.Pile(foot);
                    if (Mark != null) _scene.Mark = Mark(s.At, false);
                    _lit = shot.Lit(foot) * s.Dim;
                    if (s.Ring && (shows *= Mathf.Clamp01(_m / RingIn)) <= 0f) continue;
                    if (!shot.OnBoard && (s.Wall || s.Door)) Walls(s, shows * Seen(s.At));
                    for (int i = 0; i < s.Bits.Count; i++)
                    {
                        Bit b = s.Bits[i];
                        if (b.Person != null)
                        {
                            if (Mark != null) _scene.Mark = Mark(s.At, true);
                            Person(b.Person, s, shows);
                            _scene.Pile(foot);
                            if (Mark != null) _scene.Mark = Mark(s.At, false);
                        }
                        else if (shot.OnBoard) { if (!b.Low) Card(b, foot, 1f); }
                        else
                        {
                            float seen = b.Kind == StandKind.Card ? props : HungAbove(b, s) ? ShowsNow(new Pos(s.X, s.Y - 1), false) * Seen(new Pos(s.X, s.Y - 1)) : shows;
                            if (seen <= 0f) continue;

                            bool skin = HungAbove(b, s) || b.Kind == StandKind.Box || b.Solid != null;
                            if (skin) _scene.Fade = seen;
                            Stand(b, s, foot, skin ? 1f : seen);
                            _scene.Fade = 1f;
                        }
                    }
                }
                if (Also != null && !shot.OnBoard) { if (Mark != null) _scene.Mark = Color.black; Also(_scene); }
                Color sky = Color.Lerp(OutBg, new Color(0.035f, 0.03f, 0.05f), _m);
                sky.a = 1f;
                _scene.Draw(sky, also);
                _image.texture = _scene.Out;
            }

            private Color Shaded(ref Bit b, float k, float alpha = 1f) { Color c = Now(ref b); return new Color(c.r * k, c.g * k, c.b * k, c.a * alpha); }

            private float ShowsNow(Pos at, bool prop) { return Shows != null && !_shot.OnBoard ? Shows(at, prop) : 1f; }

            private float GlassAt(Pos wall) { return Glass != null && !_shot.OnBoard ? Glass(wall) : 0f; }

            private float Seen(Pos wall) { return Mathf.Lerp(1f, GlassLeft, GlassAt(wall) * _m); }


            private static bool HungAbove(Bit b, Spot s) { return !s.Wall && !s.Door && (b.Kind == StandKind.Wall || b.Kind == StandKind.Lamp) && b.C.y <= s.Y + 0.02f; }

            private void Stand(Bit b, Spot s, Vector3 foot, float shows)
            {
                if (b.Kind == StandKind.Board) return;
                bool onWall = s.Wall || s.Door;
                if (b.Kind == StandKind.Body)
                {
                    Sprite sprite; Rect box;
                    b.From.GetComponent<FigureLies>().Turned(_shot.Yaw, out sprite, out box);
                    Picture((MaskableGraphic)b.From, sprite, box, out b);
                    Card(b, foot, shows, Mathf.Lerp(1f, BodyScale, _m), AsideIn(s.At, false));
                }
                else if (b.Kind == StandKind.Flat || onWall && b.Plain && Now(ref b).a < 0.99f) Lie(b, 0f, 0f, Shaded(ref b, _lit, shows));
                else if (onWall) return;
                else if (HungAbove(b, s))
                {
                    float grow = GrowAt(new Pos(s.X, s.Y - 1));
                    if (grow >= 0f && _shot.Sees(new Vector3(b.A.x, 0f, -s.Y), Vector3.back)) OnFront(b, s.Y, grow, Shaded(ref b, _lit, shows));
                }
                else
                {
                    if (b.Solid != null)
                        new SolidLook { Def = b.Solid, CoverHigh = s.Box, At = b.Whole, Tex = b.Tex, Uv = b.WholeUv }.Paint(_scene, _shot, foot.z, Shaded(ref b, b.Solid.Glow ? 1f : _lit, shows));

                    float fade = s.Solid || b.Plain ? Mathf.Clamp01(1f - _m / 0.15f) : 1f;
                    if (fade > 0f) Card(b, new Vector3(b.Whole.center.x, 0f, foot.z), shows * fade, tall: Mathf.Lerp(1f, s.Stretch, _m));
                }
            }

            private float GrowAt(Pos wall) { return Grows != null ? Grows(wall) : 1f; }


            private void OnFront(Bit b, float foot, float grow, Color c)
            {
                float up = b.Kind == StandKind.Lamp ? HungAt * grow * Mathf.SmoothStep(0f, 1f, _m) : 0f;
                Upright(new Vector3(b.A.x, foot - b.C.y + up, -foot), new Vector3(b.B.x - b.A.x, 0f, 0f), 0f, b.C.y - b.A.y, b.C.y - b.A.y, b, c);
            }
            private const float HungAt = 0.75f;


            private void Lie(Bit b, float high, float lift, Color c, Vector3 aside = default(Vector3))
            {
                aside.y += high;
                _scene.Face(new Vector3(b.A.x, 0f, -b.A.y - lift) + aside, new Vector3(b.B.x, 0f, -b.B.y - lift) + aside, new Vector3(b.C.x, 0f, -b.C.y - lift) + aside, _scene.Of(b.Tex, b.Uv), c);
            }


            private void Card(Bit b, Vector3 foot, float alpha, float scale = 1f, Vector3 aside = default(Vector3), float tall = 1f)
            {
                float line = foot.z + 0.5f - FeetAt;
                foot.z = Mathf.Lerp(line, foot.z, _m);
                Func<Vector2, Vector2> off = q => new Vector2(q.x - foot.x, (-q.y - line) * tall) * scale;
                _scene.Card(foot + aside, off(b.A), off(b.B), off(b.C), _scene.Of(b.Tex, b.Uv), Shaded(ref b, _lit, alpha));
            }

            private void Person(RectTransform box, Spot s, float shows)
            {
                if (shows <= 0f || !box.gameObject.activeSelf) return;
                _person.Clear();
                var actor = box.GetComponent<FigureActor>();
                bool? crouch = _m < 0.5f ? (bool?)null : Crouches != null ? Crouches(s.At) : _b.CrouchesAt(s.At);
                for (int i = 0; i < box.childCount; i++) ReadPerson(box.GetChild(i), actor, crouch);

                Vector2 slide = box.anchoredPosition / _cell;
                var foot = new Vector3(s.X + 0.5f + slide.x, 0f, -s.Y - 0.5f + slide.y);
                Vector3 aside = AsideIn(s.At, actor != null && actor.Walks);
                if (!_shot.OnBoard) _scene.Pile(foot + aside);
                foreach (Bit b in _person)
                {
                    Bit p = b;
                    if (p.Plain && !_shot.OnBoard) Lie(p, 0f, -Mathf.Lerp(0f, FeetAt - 0.5f, _m), Shaded(ref p, _lit, shows), aside);
                    else Card(p, foot, shows, Mathf.Lerp(1f, BodyScale, _m), aside);
                }
            }


            private Vector3 AsideIn(Pos at, bool walks) { return _shot.OnBoard ? Vector3.zero : ((Stands != null ? Stands(at, walks) : walks ? Foot(at) : BodyFoot(at)) - Foot(at)) * _m; }

            private void ReadPerson(Transform t, FigureActor actor, bool? crouch)
            {
                if (!t.gameObject.activeSelf) return;
                var g = t.GetComponent<MaskableGraphic>();
                Sprite s = null; var at = default(Rect); Bit b;
                if (g != null)
                {

                    if (!_shot.OnBoard && actor != null && actor.Turned(g, _shot.Yaw, crouch, out s, out at)) at.position += actor.Tuck * (1f - _m);
                    if (Picture(g, s, at, out b)) _person.Add(b);
                }
                for (int i = 0; i < t.childCount; i++) ReadPerson(t.GetChild(i), actor, crouch);
            }



            internal static bool OutWall(int x, int y)
            {
                int col = x - _outX0, row = y - _outY0;
                return x <= -OutReach || y <= -OutReach || x >= _b.Grid.W + OutReach - 1 || y >= _b.Grid.H + OutReach - 1 || col < 0 || row < 0 || col >= _outCols || row >= _outRows || _outWall[row * _outCols + col];
            }


            private bool Tall(int x, int y, bool door)
            {
                if (!_b.Grid.InBounds(new Pos(x, y))) return OutWall(x, y);
                Spot s = _cells[y * _b.Grid.W + x];
                return s.Wall || door && s.Door;
            }


            private void Walls(Spot s, float shows)
            {
                if (shows <= 0f) return;
                _scene.Fade = shows;
                shows = 1f;
                _drawing = s.At;
                var corner = new Vector3(s.X, 0f, -s.Y - 1f);
                if (s.Bits.Count == 0 && !Faces(s, 0, 1, corner, Vector3.back) && !Faces(s, 1, 0, corner + Vector3.right, Vector3.right) && !Faces(s, -1, 0, corner, Vector3.left) && !Faces(s, 0, -1, corner + Vector3.forward, Vector3.forward) && GlassAt(s.At) == 0f) { _scene.Fade = 1f; return; }
                Sprite top, front; Color tint; bool flip;
                WallArt(s.X, s.Y, out top, out front, out tint, out flip);
                Bit face = Slab(0f, 0f, WallLift, front, Raised(tint) * Ambient, flip), door = default(Bit);
                var plates = new Bit[PlateRows];
                for (int i = 0; i < Mathf.CeilToInt(WallTop - WallLift); i++)
                {
                    Color dark; bool turned;
                    Sprite plate = WallPlate(s.X, s.Y, i, out dark, out turned);
                    plates[i] = Slab(0f, 0f, 1f, plate, dark * Ambient, turned);
                }
                bool shut = false;
                if (s.Door)
                {
                    Sprite leaf = Art.Get(DoorFront(_b.Doors.First(d => d.Pos == s.At)));
                    shut = !_b.Doors.First(d => d.Pos == s.At).Open;
                    door = Slab(0f, 0f, leaf.rect.height / leaf.rect.width, leaf, Raised(Color.white) * Ambient);
                }
                float high = HighOf(s.At), z = -s.Y - 1f, bright = _lit * Mathf.Lerp(1f, 2.2f, _m);
                bool across = !s.Door || SideWalled(s.X, s.Y), frontOpen = Edge(s.X, s.Y + 1, new Vector3(s.X, 0f, z), Vector3.right, Vector3.back, high, face, plates, door, shut, bright, shows);
                Edge(s.X + 1, s.Y, new Vector3(s.X + 1f, 0f, z), Vector3.forward, Vector3.right, high, face, plates, door, shut, bright * 0.86f, shows);
                Edge(s.X - 1, s.Y, new Vector3(s.X, 0f, z + 1f), Vector3.back, Vector3.left, high, face, plates, door, shut, bright * 0.86f, shows);
                Edge(s.X, s.Y - 1, new Vector3(s.X + 1f, 0f, z + 1f), Vector3.left, Vector3.forward, high, face, plates, door, shut, bright, shows);
                foreach (Bit one in s.Bits)
                {
                    Bit b = one;
                    if (b.Person != null || b.Kind == StandKind.Flat || b.Kind == StandKind.Body || b.Kind == StandKind.Board || b.Plain && Now(ref b).a < 0.99f) continue;
                    if (b.Tex == _outTex) Lie(b, 0f, 0f, Shaded(ref b, 1f, shows * Mathf.Clamp01(1f - _m / RingIn)));
                    else if (across && (s.Door || b.C.y <= s.Y + 0.6f)) Lie(b, high, WallLift, Shaded(ref b, _lit * Mathf.Lerp(1f, 0.55f, _m), shows));
                    else if (across && frontOpen && high >= WallLift && b.Tex != front.texture)
                        OnFront(b, s.Y + 1f, GrowAt(s.At), Shaded(ref b, bright * Raised(Color.white).r, shows));
                }
                if (s.Ring || s.Wall || shut) Holes(s.At, shows);
                _scene.Fade = 1f;
                float glass = GlassAt(s.At) * _m;
                if (glass <= 0f) return;
                Outline(s, 0, 1, new Vector3(s.X, 0f, z), Vector3.right, Vector3.back, high, glass);
                Outline(s, 1, 0, new Vector3(s.X + 1f, 0f, z), Vector3.forward, Vector3.right, high, glass);
                Outline(s, -1, 0, new Vector3(s.X, 0f, z + 1f), Vector3.back, Vector3.left, high, glass);
                Outline(s, 0, -1, new Vector3(s.X + 1f, 0f, z + 1f), Vector3.left, Vector3.forward, high, glass);
            }


            private void Holes(Pos wall, float shows)
            {
                foreach (WallHole h in _wallHoles)
                {
                    if (h.Wall != wall || h.At.y < 0f || !_shot.Sees(h.At, h.Out)) continue;
                    uint no;
                    Sprite pic = MarkPicture(_b.Guns.Mods.MarkOf(GunRegistry.BuiltInSource + ":" + NightRunBuiltIn.OwnMarks.Hole), wall, h.Mark, out no);
                    Vector2 half = ArtSize(pic) * (0.5f * BodyScale / _cell);
                    Vector3 mid = h.At, along = Vector3.Cross(Vector3.up, h.Out) * -half.x, up = Vector3.up * half.y;
                    mid.y = Mathf.Lerp(h.Low, h.At.y, Mathf.SmoothStep(0f, 1f, _m));
                    Color c = Ambient; c.a = shows;
                    _scene.Face(mid - along + up, mid + along + up, mid - along - up, _scene.Of(pic.texture, PartUv(pic, 0f, 1f, false)), c);
                }
            }


            private void Outline(Spot s, int dx, int dy, Vector3 foot, Vector3 along, Vector3 outward, float high, float glass)
            {
                if (SameGlass(s.X + dx, s.Y + dy, s)) return;

                float thick = RimHigh * Mathf.Clamp(_shot.Project(foot + along * 0.5f + Vector3.up * high).z, 0.15f, 1f);
                Line(foot + Vector3.up * high, along, -thick, 0f, Rim, _lit * 1.3f, 0.6f * glass);
                if (!_shot.Sees(foot, outward)) return;
                Line(foot, along, 0f, thick, Rim, _lit * 1.3f, 0.4f * glass);
                int ax = Mathf.RoundToInt(along.x), ay = -Mathf.RoundToInt(along.z);
                if (!SameGlass(s.X - ax, s.Y - ay, s)) Line(foot, along * thick, 0f, high, Rim, _lit * 1.3f, 0.45f * glass);
                if (!SameGlass(s.X + ax, s.Y + ay, s)) Line(foot + along * (1f - thick), along * thick, 0f, high, Rim, _lit * 1.3f, 0.45f * glass);
            }


            private bool SameGlass(int x, int y, Spot s) { return Tall(x, y, s.Door) && GlassAt(new Pos(x, y)) > 0f; }


            private float HighOf(Pos wall)
            {
                float grow = Mathf.SmoothStep(0f, 1f, _m) * GrowAt(wall);
                return grow < 0f ? WallLift * (1f + grow) : Mathf.Lerp(WallLift, WallTop, grow);
            }


            private float Covers(Pos self, Pos wall) { return SeeThrough != null && SeeThrough() ? float.MaxValue : ShowsNow(wall, false) >= 1f && (GlassAt(wall) == 0f || GlassAt(self) > 0f) ? HighOf(wall) : 0f; }


            private bool Faces(Spot s, int dx, int dy, Vector3 foot, Vector3 outward) { return (!Tall(s.X + dx, s.Y + dy, s.Door) || Covers(s.At, new Pos(s.X + dx, s.Y + dy)) < HighOf(s.At)) && _shot.Sees(foot, outward); }


            private Color Raised(Color tint)
            {
                float k = Mathf.Lerp(1f, Mathf.Min(1f, 0.55f / tint.maxColorComponent), _m);
                return new Color(tint.r * k, tint.g * k, tint.b * k, tint.a);
            }


            private bool Edge(int nx, int ny, Vector3 foot, Vector3 along, Vector3 outward, float high, Bit face, Bit[] plates, Bit door, bool shut, float bright, float shows)
            {
                bool wall = Tall(nx, ny, door.Tex != null);
                float under = wall ? Covers(_drawing, new Pos(nx, ny)) : 0f;
                if (wall && under >= high || !_shot.Sees(foot, outward)) return false;
                if (wall) door = default(Bit);
                float leaf = 0f;
                if (door.Tex != null) leaf = door.C.y * Mathf.Lerp(1f, BodyScale, _m);
                float from = Mathf.Max(under, shut ? 0f : leaf);
                if (from < Mathf.Min(high, WallLift)) Upright(foot, along, from, Mathf.Min(high, WallLift), WallLift, face, Shaded(ref face, bright, shows));
                for (int i = 0; i < PlateRows; i++)
                {
                    float low = WallLift + i, up = Mathf.Min(high, low + 1f);
                    if (up <= Mathf.Max(from, low)) continue;
                    Upright(foot + Vector3.up * low, along, Mathf.Max(0f, from - low), up - low, 1f, plates[i], Shaded(ref plates[i], bright, shows));
                    if (i == 0 || from > low) continue;
                    Line(foot + Vector3.up * low, along, -SeamHigh, 0f, SeamDark, bright, shows);
                    Line(foot + Vector3.up * low, along, -2f * SeamHigh, -SeamHigh, SeamLight, bright, shows);
                }
                if (leaf > 0f) Upright(foot, along, 0f, leaf, leaf, door, Shaded(ref door, bright, shows));
                return true;
            }


            private void Upright(Vector3 foot, Vector3 along, float from, float to, float whole, Bit b, Color c)
            {
                Vector3 low = foot + Vector3.up * from, top = foot + Vector3.up * to;
                _scene.Face(top, top + along, low, _scene.Of(b.Tex, b.Uv), Rect.MinMaxRect(0f, from / whole, 1f, to / whole), c);
            }


            private void Line(Vector3 foot, Vector3 along, float from, float to, Color c, float bright, float shows)
            {
                Vector3 low = foot + Vector3.up * from, top = foot + Vector3.up * to;
                c = c * Ambient * bright; c.a = shows;
                _scene.Face(top, top + along, low, _scene.Of(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f)), c);
            }
        }
    }
}
