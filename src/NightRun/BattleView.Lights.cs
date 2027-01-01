using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static partial class BattleView
    {

        private struct Glow
        {
            public int Cx, Cy, Pool; public float Scale; public Color Lit;

            public Pos? Own;
        }

        private static Pix _poolPix;
        private static bool _poolLoaded;


        private static Pix LightPool()
        {
            if (!_poolLoaded) { _poolLoaded = true; _poolPix = ReadLook("upper_pool.png"); }
            return _poolPix;
        }


        private static bool OpenGround(int x, int y)
        {
            Pos c = new Pos(x, y);
            if (!_b.Grid.InBounds(c)) return false;
            Terrain t = _b.Grid.Get(c);
            return t != Terrain.FullCover && t != Terrain.Void && !DoorAt(c);
        }


        private static void Pools(List<Glow> glows, int w, int h, out byte[] mask, out int[] who)
        {
            mask = new byte[w * h];
            who = new int[w * h];
            Pix pool = LightPool();
            for (int n = 0; pool != null && n < glows.Count; n++)
            {
                Glow g = glows[n];
                int sw = Mathf.RoundToInt(PoolW * g.Scale), sh = Mathf.RoundToInt(PoolH * g.Scale);
                int x0 = g.Cx - sw / 2, y0 = g.Cy - sh / 2;
                for (int dy = 0; dy < sh; dy++)
                {
                    int ty = y0 + dy;
                    if (ty < 0 || ty >= h) continue;
                    int sy = Mathf.Min(95, (int)(dy / g.Scale));
                    for (int dx = 0; dx < sw; dx++)
                    {
                        int tx = x0 + dx;
                        if (tx < 0 || tx >= w) continue;
                        byte v = pool.P[sy * pool.W + g.Pool * 128 + Mathf.Min(127, (int)(dx / g.Scale))].r;
                        if (v > mask[ty * w + tx]) { mask[ty * w + tx] = v; who[ty * w + tx] = n; }
                    }
                }
            }
        }


        private static Color32 Lift(Color32 c, Color lit, Color dim, float f)
        {

            float kr = lit.r / Mathf.Max(dim.r, 1f / 255f) - 1f, kg = lit.g / Mathf.Max(dim.g, 1f / 255f) - 1f, kb = lit.b / Mathf.Max(dim.b, 1f / 255f) - 1f;
            return new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(c.r * (1f + kr * f)), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * (1f + kg * f)), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * (1f + kb * f)), 0, 255), c.a);
        }


        private const int PoolW = 128, PoolH = 96;


        private static void BakeLight(Pix p, List<Glow> glows, Color dim)
        {
            byte[] mask; int[] who;
            Pools(glows, p.W, p.H, out mask, out who);
            for (int q = 0; q < mask.Length; q++)
            {
                if (mask[q] == 0 || !OpenGround(q % p.W / UpT, q / p.W / UpT)) continue;
                p.P[q] = Lift(p.P[q], glows[who[q]].Lit, dim, mask[q] / 255f);
            }
        }



        private sealed class Lamp
        {
            public SceneLight Def;

            public Pos At;
            public LightFlicker Flicker;

            public bool Out;

            public Terrain Stood;

            public bool Edge;
        }

        private static bool Gone(Lamp l) { return !l.Edge && _b.Grid.Get(l.At) != l.Stood; }


        private static bool Shines(Lamp l) { return !l.Out && l.Def.Size > 0 && !Gone(l); }


        private static SiteDef SceneSite { get { return Sites.ById(RunSession.LocationId); } }


        internal static Color SceneAmbient()
        {
            SiteDef s = SceneSite;
            return s == null ? Color.white : Ui.Rgb(s.AmbientIn(RunSession.ZoneNow));
        }



        private static List<Lamp> SceneLamps()
        {
            var list = new List<Lamp>();
            SiteDef s = SceneSite;
            if (s == null) return list;
            Grid g = _b.Grid;
            foreach (SceneLight d in s.LightsIn(RunSession.ZoneNow))
            {
                int count = 0;
                for (int y = 0; y < g.H; y++)
                    for (int x = 0; x < g.W; x++)
                    {
                        bool edge = d.At == "wall" && y == 0 && OpenGround(x, y) && Backed(d, x, -1);
                        bool here = d.At == "wall"
                            ? x % d.Every == d.Every / 2 && (edge || IsWall(x, y) && OpenGround(x, y + 1) && Backed(d, x, y))
                            : d.At.Length > 1 ? Placed(x, y, d.At)
                            : RoomMap != null && RoomMap.Length == g.H && x < RoomMap[y].Length && RoomMap[y][x] == d.At[0];
                        if (!here) continue;
                        count++;
                        LightFlicker f = d.BrokenEvery > 0 && count % d.BrokenEvery == 0 ? LightFlicker.Broken : d.Flicker;
                        list.Add(new Lamp { Def = d, At = new Pos(x, y), Stood = g.Get(new Pos(x, y)), Flicker = f, Edge = edge, Out = _b.Dark && d.Flicker != LightFlicker.Fire });
                    }
            }
            return list;
        }


        private static bool Backed(SceneLight d, int x, int y)
        {
            Sprite s = d.Picture == null ? null : ModPicture(SceneSite.Source, d.Picture);
            float half = s == null ? 0f : s.rect.width / 144f / 2f - 0.01f;
            for (int at = Mathf.FloorToInt(x + 0.5f - half); at <= Mathf.FloorToInt(x + 0.5f + half); at++)
                if (!(_b.Grid.InBounds(new Pos(at, y)) ? IsWall(at, y) : BoardScene.OutWall(at, y))) return false;
            return true;
        }


        private static bool Placed(int x, int y, string kind)
        {
            PoolsState.Pool? on = PoolsState.Thing(_b, new Pos(x, y));
            return on != null && on.Value.Kind.Id == kind && on.Value.Pos == new Pos(x, y);
        }


        private static int Hung(Lamp l) { return l.Edge ? l.At.Y - 1 : l.At.Y; }


        private static Glow GlowOf(Lamp l)
        {
            bool high = l.Edge || _b.Grid.Get(l.At) == Terrain.FullCover;
            int[] c = l.Def.Color;
            return new Glow
            {
                Cx = l.At.X * UpT + UpT / 2, Cy = high ? (Hung(l) + 1) * UpT + 16 : l.At.Y * UpT + 32, Pool = l.Def.FloorPool ? 0 : 1,
                Scale = l.Def.Size / 100f, Lit = new Color(c[0] / 100f, c[1] / 100f, c[2] / 100f, 1f), Own = l.Edge ? (Pos?)null : l.At,
            };
        }

        private static List<Lamp> _lamps = new List<Lamp>();

        private static List<Glow> _shining;




        private struct Shining { public Vector2 Away; public float Far; }


        private static void LightsOn(float ax, float ay, Pos? own, List<Shining> into)
        {
            into.Clear();
            for (int n = 0; n < _lamps.Count; n++)
            {
                Lamp l = _lamps[n];
                if (!Shines(l) || l.Flicker == LightFlicker.Broken && _sceneTicker.Off(n)) continue;
                Reaches(GlowOf(l), ax, ay, own, into);
            }
            if (_shining == null) return;
            foreach (Glow g in _shining) Reaches(g, ax, ay, own, into);
        }

        private static void Reaches(Glow g, float ax, float ay, Pos? own, List<Shining> into)
        {
            if (own != null && g.Own == own) return;
            float dx = ax - g.Cx, dy = ay - (g.Cy + 8), nx = dx / (PoolW / 2 * g.Scale), ny = dy / (PoolH / 2 * g.Scale), far = Mathf.Sqrt(nx * nx + ny * ny);
            if (far <= 1.15f && dx * dx + dy * dy >= 36f) into.Add(new Shining { Away = new Vector2(dx, dy), Far = far });
        }
        private static SceneLightsTicker _sceneTicker;
        private static Texture2D[] _litTex = new Texture2D[0];


        private static Pix SceneFloorArt()
        {
            Grid g = _b.Grid;
            var p = new Pix(g.W * UpT, g.H * UpT);
            var read = new Dictionary<Sprite, Pix>();
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                    if (g.Get(new Pos(x, y)) != Terrain.Void) FloorInto(p, read, x, y, x, y);
            return p;
        }




        private static Texture2D LitFloor(Pix floor, int x0, int y0, int w, int h, byte[] mask, int[] who, List<Glow> glows, int only, byte[] under, Color dim)
        {
            var p = new Pix(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int q = (y0 + y) * floor.W + x0 + x;
                    if (mask[q] == 0 || only >= 0 && (who[q] != only || mask[q] <= under[q]) || floor.P[q].a == 0 || !OpenGround((x0 + x) / UpT, (y0 + y) / UpT)) continue;
                    p.P[y * w + x] = Lift(floor.P[q], glows[who[q]].Lit, dim, mask[q] / 255f);
                }
            return p.ToTexture(false);
        }

        private static RectTransform _litLayer;
        private const float ShotLightTime = 0.1f;
        private static readonly Color ShotLit = new Color(1.5f, 1.22f, 0.84f, 1f);
        private static Pix _sceneFloor;

        private static readonly Dictionary<Pos, Texture2D> _shotLit = new Dictionary<Pos, Texture2D>();
        private static Pix _shotLitOn;
        private static int _shotLitSig;
        private static int _groundSig;


        private static void BuildSceneLights(RectTransform layer)
        {
            _litLayer = layer;
            _sceneTicker = layer.gameObject.AddComponent<SceneLightsTicker>();
            _sceneFloor = SceneFloorArt();
            _groundSig = GroundSig();
            BakeSceneLights();
        }

        private static int GroundSig()
        {
            Grid g = _b.Grid;
            int h = 17;
            for (int i = 0; i < g.Count; i++) h = unchecked(h * 7 + (int)g.Get(g.At(i)));
            return h;
        }


        private static void RelightIfGroundChanged()
        {
            if (_lamps.Count == 0) return;
            int now = GroundSig();
            if (now == _groundSig) return;
            _groundSig = now;
            for (int i = _litLayer.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_litLayer.GetChild(i).gameObject);
            BakeSceneLights();
        }


        private static void BakeSceneLights()
        {
            foreach (Texture2D t in _litTex) if (t != null) UnityEngine.Object.Destroy(t);
            var made = new List<Texture2D>();
            Pix floor = _sceneFloor;
            Color dim = Ambient;
            var steady = new List<Glow>();
            var blink = new List<Glow>();
            var blinkNo = new List<int>();
            for (int n = 0; n < _lamps.Count; n++)
            {
                Lamp l = _lamps[n];
                if (!Shines(l)) continue;
                if (l.Flicker == LightFlicker.None) { steady.Add(GlowOf(l)); continue; }
                blink.Add(GlowOf(l));
                blinkNo.Add(n);
            }
            _sceneTicker.Dead.Clear();
            for (int n = 0; n < _lamps.Count; n++) if (Gone(_lamps[n])) _sceneTicker.Dead.Add(n);
            GroupBlinking(blink, blinkNo);
            Action<Texture2D, int, int, int, int, int> show = (tex, x0, y0, w, h, n) =>
            {
                made.Add(tex);
                RawImage img = LayLit("lit_floor", tex, x0, y0, w, h);
                if (n >= 0) _sceneTicker.Floor(n, img, _lamps[n].Flicker);
            };
            byte[] under; int[] underWho;
            Pools(steady, floor.W, floor.H, out under, out underWho);
            if (steady.Count > 0) show(LitFloor(floor, 0, 0, floor.W, floor.H, under, underWho, steady, -1, null, dim), 0, 0, floor.W, floor.H, -1);
            byte[] mask; int[] who;
            Pools(blink, floor.W, floor.H, out mask, out who);
            for (int i = 0; i < blink.Count; i++)
            {
                int x0, y0, w, h;
                if (GlowRect(blink[i], floor, out x0, out y0, out w, out h)) show(LitFloor(floor, x0, y0, w, h, mask, who, blink, i, under, dim), x0, y0, w, h, blinkNo[i]);
            }
            _litTex = made.ToArray();
        }


        private static void GroupBlinking(List<Glow> blink, List<int> no)
        {
            Dictionary<int, int> phase = _sceneTicker.Phase;
            phase.Clear();
            for (int i = 0; i < blink.Count; i++)
            {
                if (_lamps[no[i]].Flicker != LightFlicker.Broken) continue;
                int mine = phase[no[i]] = no[i];
                for (int j = 0; j < i; j++)
                {
                    int other;
                    if (!phase.TryGetValue(no[j], out other) || other == mine) continue;
                    if (Mathf.Abs(blink[i].Cx - blink[j].Cx) >= PoolW / 2 * (blink[i].Scale + blink[j].Scale) || Mathf.Abs(blink[i].Cy - blink[j].Cy) >= PoolH / 2 * (blink[i].Scale + blink[j].Scale)) continue;
                    foreach (int k in new List<int>(phase.Keys)) if (phase[k] == mine) phase[k] = other;
                    mine = other;
                }
            }
        }


        private static void ShotLight(int unitId)
        {
            int x0, y0, w, h;
            Texture2D tex = ShotLitAt(PosOf(unitId), out x0, out y0, out w, out h);
            if (tex == null) return;
            RawImage img = LayLit("shot_floor", tex, x0, y0, w, h);
            UnityEngine.Object.Destroy(img.gameObject, ShotLightTime / Speed);
            RectTransform body;
            if (_uObj.TryGetValue(unitId, out body) && body != null) ShotBright.On(body, ShotLightTime / Speed);
        }


        private static Texture2D ShotLitAt(Pos at, out int x0, out int y0, out int w, out int h)
        {
            x0 = y0 = w = h = 0;
            if (_litLayer == null) return null;
            Glow g = new Glow { Cx = at.X * UpT + UpT / 2, Cy = at.Y * UpT + 32, Pool = 0, Scale = 1.6f, Lit = ShotLit };
            Pix floor = _sceneFloor;
            if (!GlowRect(g, floor, out x0, out y0, out w, out h)) return null;
            int ground = GroundSig();
            if (_shotLitOn != floor || _shotLitSig != ground)
            {
                foreach (Texture2D old in _shotLit.Values) UnityEngine.Object.Destroy(old);
                _shotLit.Clear();
                _shotLitOn = floor;
                _shotLitSig = ground;
            }
            Texture2D tex;
            if (!_shotLit.TryGetValue(at, out tex))
            {
                var one = new List<Glow> { g };
                byte[] mask; int[] who;
                Pools(one, floor.W, floor.H, out mask, out who);
                _shotLit[at] = tex = LitFloor(floor, x0, y0, w, h, mask, who, one, -1, null, Ambient);
            }
            return tex;
        }


        private static Color ByShot(Color c) { return new Color(Mathf.Min(1f, c.r * ShotLit.r), Mathf.Min(1f, c.g * ShotLit.g), Mathf.Min(1f, c.b * ShotLit.b), c.a); }


        private sealed class ShotBright : MonoBehaviour
        {
            private Graphic[] _parts;
            private Color[] _was;
            private float _until;

            public static void On(RectTransform body, float seconds)
            {
                ShotBright b = body.GetComponent<ShotBright>();
                if (b == null)
                {
                    b = body.gameObject.AddComponent<ShotBright>();
                    b._parts = body.GetComponentsInChildren<Graphic>();
                    b._was = new Color[b._parts.Length];
                    for (int i = 0; i < b._parts.Length; i++)
                    {
                        b._parts[i].color = ByShot(b._was[i] = b._parts[i].color);
                    }
                }
                b._until = Time.unscaledTime + seconds;
            }

            private void Update()
            {
                if (Time.unscaledTime < _until) return;
                for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) _parts[i].color = _was[i];
                Destroy(this);
            }
        }


        private static bool GlowRect(Glow g, Pix floor, out int x0, out int y0, out int w, out int h)
        {
            int sw = Mathf.RoundToInt(PoolW * g.Scale), sh = Mathf.RoundToInt(PoolH * g.Scale);
            x0 = Mathf.Max(0, g.Cx - sw / 2);
            y0 = Mathf.Max(0, g.Cy - sh / 2);
            w = Mathf.Min(floor.W, g.Cx - sw / 2 + sw) - x0;
            h = Mathf.Min(floor.H, g.Cy - sh / 2 + sh) - y0;
            return w > 0 && h > 0;
        }


        private static RawImage LayLit(string name, Texture2D tex, int x0, int y0, int w, int h)
        {
            float art = _cell / UpT;
            var img = Ui.Rect(_litLayer, name, _ox + x0 * art, _oy + y0 * art, w * art, h * art).gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.color = Ambient;
            img.raycastTarget = false;
            return img;
        }


        private static void BuildSteam(RectTransform layer)
        {
            for (int n = 0; n < _lamps.Count; n++)
                if (_lamps[n].Def.Steam) _sceneTicker.Vent(layer, _ox + (_lamps[n].At.X + 0.5f) * _cell, _oy + (Hung(_lamps[n]) + 0.5f) * _cell, _cell, n);
        }


        private static void DrawSceneLamps(Pos c, float px, float py)
        {
            for (int n = 0; n < _lamps.Count; n++)
            {
                Lamp l = _lamps[n];
                if (l.At != c || l.Def.Picture == null || Gone(l)) continue;
                Sprite s = ModPicture(SceneSite.Source, l.Def.Picture);
                if (s == null) continue;
                float w = ArtSize(s).x, h = ArtSize(s).y;
                Image img = Ui.Box(_objectLayer, px + (_cell - w) / 2f, py + (Hung(l) - l.At.Y + 1) * _cell - h, w, h, l.Out ? LampOff : Color.white);
                img.sprite = s;
                if (!l.Out && l.Flicker == LightFlicker.Broken) _sceneTicker.Glass(n, img);
            }
        }

        private static readonly Color LampOff = new Color(0.34f, 0.35f, 0.42f, 1f);


        private sealed class SceneLightsTicker : MonoBehaviour
        {
            private struct Lit { public int No; public Graphic Image; public LightFlicker Kind; public Color Base; public bool Glass; }
            private struct Puff { public int No; public Image Image; public float X, Y, Cell, Phase; }
            private readonly List<Lit> _lit = new List<Lit>();
            private readonly List<Puff> _puffs = new List<Puff>();

            public readonly Dictionary<int, int> Phase = new Dictionary<int, int>();
            public readonly HashSet<int> Dead = new HashSet<int>();


            public bool Off(int no)
            {
                int beat;
                return !BrokenOn(Time.unscaledTime + (Phase.TryGetValue(no, out beat) ? beat : no) * 0.73f);
            }

            public void Floor(int no, Graphic image, LightFlicker kind) { _lit.Add(new Lit { No = no, Image = image, Kind = kind, Base = image.color }); }
            public void Glass(int no, Graphic image) { _lit.Add(new Lit { No = no, Image = image, Kind = LightFlicker.Broken, Base = image.color, Glass = true }); }


            public void Vent(RectTransform layer, float x, float y, float cell, int no)
            {
                for (int i = 0; i < 5; i++)
                {
                    Image img = Ui.Box(layer, x, y, 1f, 1f, Color.clear);
                    _puffs.Add(new Puff { No = no, Image = img, X = x, Y = y, Cell = cell, Phase = no * 0.37f + i * 0.2f });
                }
            }


            private static bool BrokenOn(float t)
            {
                t %= 2f;
                return t < 1.35f || t >= 1.45f && t < 1.55f || t >= 1.75f && t < 1.83f || t >= 1.92f;
            }

            private void Update()
            {
                float now = Time.unscaledTime;
                for (int i = _lit.Count - 1; i >= 0; i--)
                {
                    Lit l = _lit[i];
                    if (l.Image == null) { _lit.RemoveAt(i); continue; }
                    if (l.Kind == LightFlicker.Fire)
                    {
                        float a = 0.86f + 0.14f * Mathf.PerlinNoise(now * 7f, l.No * 3.1f);
                        l.Image.color = new Color(l.Base.r, l.Base.g, l.Base.b, l.Base.a * Mathf.Round(a * 16f) / 16f);
                        continue;
                    }

                    bool on = !Off(l.No);
                    l.Image.canvasRenderer.SetColor(on ? Color.white : l.Glass ? LampOff : Color.clear);
                }
                foreach (Puff p in _puffs)
                {
                    if (p.Image == null) continue;

                    float t = (now + p.Phase) % 3.2f, k = t / 1.8f;
                    if (k >= 1f || Dead.Contains(p.No)) { p.Image.color = Color.clear; continue; }
                    float art = p.Cell / 48f, w = (5 + (int)(k * 9)) * art;
                    float x = p.X + (Mathf.Repeat(p.Phase * 7.3f, 1f) - 0.4f) * 0.5f * k * p.Cell + k * 0.15f * p.Cell, y = p.Y - 1.35f * k * p.Cell;
                    RectTransform r = p.Image.rectTransform;
                    r.anchoredPosition = new Vector2(Mathf.Round((x - w / 2f) / art) * art, -Mathf.Round((y - w / 2f) / art) * art);
                    r.sizeDelta = new Vector2(w, w);
                    p.Image.color = new Color(0.72f, 0.75f, 0.78f, k < 0.6f ? 0.5f : 0.26f);
                }
            }
        }
    }
}
