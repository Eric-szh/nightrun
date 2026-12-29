using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static class Art
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            Sprite s;
            if (Cache.TryGetValue(name, out s)) return s;
            try
            {
                s = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetSprite(name.IndexOf(':') > 0 ? name : NightRunMod.Id + ":" + name, true) : null;
            }
            catch (Exception)
            {
                s = null;
            }
            Cache[name] = s;
            return s;
        }
    }







    internal class HelpPulse : MonoBehaviour
    {
        public UiButton Btn;
        public const float Period = 1.6f, Peak = 0.45f;

        public static float Level;
        public static bool Live;

        private void Update()
        {
            if (Btn == null || Btn.Bg == null) return;
            if (Learn.HelpSeen)
            {
                Live = false;
                Level = 0f;
                Btn.Apply();
                Destroy(this);
                return;
            }
            float k = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / Period);
            Level = k;
            Live = true;
            Btn.Bg.color = Color.Lerp(Ui.Panel, Ui.Cyan, Peak * k);
            if (Btn.Frame != null)
                foreach (Image e in Btn.Frame) if (e != null) e.color = Color.Lerp(Ui.Cyan, Ui.Ink, 0.6f * k);
        }

        private void OnDestroy() { Live = false; }
    }


    internal class ClassPulse : MonoBehaviour
    {
        public Image Bg;
        public Image[] Frame;

        public static bool Live;

        private void Update()
        {
            if (Bg == null) return;
            if (Learn.ClassTipSeen)
            {
                Live = false;
                Paint(0f);
                Destroy(this);
                return;
            }
            Live = true;
            Paint(0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / HelpPulse.Period));
        }

        private void Paint(float k)
        {
            Bg.color = Color.Lerp(Ui.Panel, Ui.Cyan, HelpPulse.Peak * k);
            if (Frame != null)
                foreach (Image e in Frame) if (e != null) e.color = Color.Lerp(Ui.Cyan, Ui.Ink, 0.6f * k);
        }

        private void OnDestroy() { Live = false; }
    }

    internal class PlaybackTicker : MonoBehaviour
    {
        private void Update()
        {
            long perf = PerfMeter.Now();
            ProbeLog.Try("卡顿计时", () => Hitch.Frame(Time.unscaledDeltaTime, BattleView.Playing));
            long t0 = Hitch.Now();
            ProbeLog.Try("播动作", () => BattleView.Step(Time.unscaledDeltaTime));
            Hitch.Add(Hitch.Play, t0);
            ProbeLog.Try("进房开场", () => BattleView.IntroTick(Time.unscaledDeltaTime));
            ProbeLog.Try("意图卡收起", BattleView.AllCardsTick);
            ProbeLog.Try("人都打倒了自动结束回合", () => BattleView.AutoEndTick(Time.unscaledDeltaTime));
            ProbeLog.Try("拆解盘接着开", BattleView.LockResumeTick);
            ProbeLog.Try("弹对话框", BattleView.TalkTick);
            ProbeLog.Try("柜台", Counter.Tick);
            ProbeLog.Try("快捷键", BattleView.Keys);
            ProbeLog.Try("平移", () => BattleView.PanTick(Time.unscaledDeltaTime));
            ProbeLog.Try("槽里的电池变了就重画", () => BattleView.CellTick(Time.unscaledDeltaTime));
            ProbeLog.Try("底栏让开临时打开的背包", BattleView.PlaceBar);
            ProbeLog.Try("打完了没报就补报", () => BattleView.EndWatch(Time.unscaledDeltaTime));
            PerfMeter.Add("战斗画面每帧", perf);
        }



        private void LateUpdate()
        {
            ProbeLog.Try("鼠标换格后重画", BattleView.FlushHover);
            ProbeLog.Try("收暂停菜单", BattleView.UndoEscapeMenuIfAte);
        }
    }






    internal class Tracer : MonoBehaviour
    {
        private RectTransform _trail, _head;
        private Image _trailImg, _headImg;
        private Vector2 _a, _b;
        private float _t, _fly, _alpha = 0.75f;
        private const float Fade = 0.14f;


        public static float FlyTime(Vector2 a, Vector2 b, float cell) { return FlyTime(a, b, cell, false); }


        public static float FlyTime(Vector2 a, Vector2 b, float cell, bool pellet)
        {
            return pellet ? Mathf.Clamp(Vector2.Distance(a, b) / (cell * 30f), 0.06f, 0.20f) : Mathf.Clamp(Vector2.Distance(a, b) / (cell * 22f), 0.08f, 0.32f);
        }

#if !NR_RELEASE

        internal static readonly System.Collections.Generic.List<float> DevAngles = new System.Collections.Generic.List<float>();

        internal static RectTransform DevLastTrail;
#endif


        public static float Spawn(RectTransform layer, Vector2 a, Vector2 b, float cell) { return Spawn(layer, a, b, cell, false); }


        public static float Spawn(RectTransform layer, Vector2 a, Vector2 b, float cell, bool pellet)
        {
            float len = Vector2.Distance(a, b);
            float fly = FlyTime(a, b, cell, pellet);
            if (layer == null || len < 1f) return fly;
#if !NR_RELEASE
            DevAngles.Add(Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            if (DevAngles.Count > 500) DevAngles.RemoveAt(0);
#endif
            float alpha = pellet ? 0.6f : 0.75f;


            Image trail = Ui.Line(layer, a.x, a.y, b.x, b.y, pellet ? 2f : 3f, new Color(1f, 0.80f, 0.35f, alpha));
            trail.rectTransform.localScale = new Vector3(0f, 1f, 1f);
#if !NR_RELEASE
            DevLastTrail = trail.rectTransform;
#endif

            Vector2 dir = (b - a) / len;
            float headLen = Mathf.Min(len, cell * (pellet ? 0.16f : 0.38f));
            Image head = Ui.Line(layer, a.x, a.y, a.x + dir.x * headLen, a.y + dir.y * headLen, pellet ? 4f : 6f, new Color(1f, 0.98f, 0.85f, 1f));

            Tracer t = trail.gameObject.AddComponent<Tracer>();
            t._trail = trail.rectTransform; t._trailImg = trail;
            t._head = head.rectTransform; t._headImg = head;
            t._a = a; t._b = b - dir * headLen;
            t._fly = fly;
            t._alpha = alpha;
            return fly;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            if (_t < _fly)
            {
                float k = _t / _fly;
                if (_trail != null) _trail.localScale = new Vector3(k, 1f, 1f);
                Vector2 p = Vector2.Lerp(_a, _b, k);
                if (_head != null) _head.anchoredPosition = new Vector2(p.x, -p.y);
                return;
            }

            if (_headImg != null) { Destroy(_headImg.gameObject); _headImg = null; _head = null; }
            float f = Mathf.Clamp01((_t - _fly) / Fade);
            if (_trailImg != null)
            {
                _trail.localScale = Vector3.one;
                Color c = _trailImg.color; c.a = _alpha * (1f - f); _trailImg.color = c;
            }
            if (f >= 1f) Destroy(gameObject);
        }
    }









    internal class MuzzleFlash : MonoBehaviour
    {
        private readonly List<GameObject> _outer = new List<GameObject>();
        private float _t;
        private const float Full = 0.10f, Core = 0.04f;
        private static readonly Color Hot = new Color(1f, 0.98f, 0.86f, 1f);
        private static readonly Color Yellow = new Color(1f, 0.84f, 0.28f, 1f);
        private static readonly Color Flame = new Color(1f, 0.56f, 0.14f, 1f);

        private static readonly int[,] HotCells = { { 0, 0 }, { 1, 0 }, { 0, 1 }, { 0, -1 }, { 1, 1 }, { 1, -1 } };
        private static readonly int[,] YellowCells = { { -1, 0 }, { 2, 0 }, { 2, 1 }, { 2, -1 }, { 0, 2 }, { 0, -2 }, { 1, 2 }, { 1, -2 }, { 3, 0 } };
        private static readonly int[,] FlameCells = { { 4, 0 }, { 3, 1 }, { 3, -1 } };

        public static void Spawn(RectTransform layer, Vector2 from, Vector2 to, float cell) { Spawn(layer, from, to, cell, 1f); }


        public static void Spawn(RectTransform layer, Vector2 from, Vector2 to, float cell, float scale)
        {
            if (layer == null) return;
            Vector2 d = to - from;
            if (d.sqrMagnitude < 1f) return;
            d.Normalize();



            float px = Mathf.Max(3f, Mathf.Round(cell * 5f / 48f * scale));
            Vector2 c = from + d * (cell * 0.55f - px * 4.5f);
            float cx = Mathf.Round(c.x), cy = Mathf.Round(c.y);

            int fx = Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? (d.x > 0 ? 1 : -1) : 0, fy = fx == 0 ? (d.y > 0 ? 1 : -1) : 0;
            int gx = -fy, gy = fx;
            RectTransform root = Ui.Rect(layer, "nightrun_muzzle", 0f, 0f, 1f, 1f);
            MuzzleFlash f = root.gameObject.AddComponent<MuzzleFlash>();
            Action<int[,], Color, bool> put = (cells, col, outer) =>
            {
                for (int k = 0; k < cells.GetLength(0); k++)
                {
                    int i = cells[k, 0], j = cells[k, 1];
                    float x = Mathf.Round(cx + (i * fx + j * gx) * px - px / 2f), y = Mathf.Round(cy + (i * fy + j * gy) * px - px / 2f);
                    Image img = Ui.Box(root, x, y, px, px, col, true);
                    if (outer) f._outer.Add(img.gameObject);
                }
            };
            put(FlameCells, Flame, true);
            put(YellowCells, Yellow, true);
            put(HotCells, Hot, false);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            if (_t >= Full && _outer.Count > 0)
            {
                foreach (GameObject g in _outer) if (g != null) Destroy(g);
                _outer.Clear();
            }
            if (_t >= Full + Core) Destroy(gameObject);
        }
    }






    internal class Sparks : MonoBehaviour
    {
        private readonly List<RectTransform> _bits = new List<RectTransform>();
        private readonly List<Vector2> _from = new List<Vector2>(), _to = new List<Vector2>();
        private GameObject _core;
        private float _t;
        private const float Fly = 0.16f, Tail = 0.05f;
        private static readonly Color Hot = new Color(1f, 0.98f, 0.86f, 1f);
        private static readonly Color Yellow = new Color(1f, 0.84f, 0.28f, 1f);
        private static readonly Color Flame = new Color(1f, 0.56f, 0.14f, 1f);

        private static readonly float[] Ang = { -70f, -35f, -10f, 15f, 40f, 75f };
        private static readonly float[] Dist = { 0.22f, 0.32f, 0.26f, 0.34f, 0.28f, 0.20f };

        internal static int DevSpawned;


        public static void Spawn(RectTransform layer, Vector2 at, Vector2 from, float cell)
        {
            if (layer == null) return;
            DevSpawned++;
            Vector2 back = from - at;
            if (back.sqrMagnitude < 1f) back = new Vector2(0f, -1f);
            back.Normalize();
            float px = Mathf.Max(3f, Mathf.Round(cell * 5f / 48f));
            RectTransform root = Ui.Rect(layer, "nightrun_sparks", 0f, 0f, 1f, 1f);
            Sparks s = root.gameObject.AddComponent<Sparks>();
            Vector2 c = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            s._core = Ui.Box(root, c.x - px / 2f, c.y - px / 2f, px, px, Hot).gameObject;
            for (int k = 0; k < Ang.Length; k++)
            {
                float r = Ang[k] * Mathf.Deg2Rad;
                Vector2 d = new Vector2(back.x * Mathf.Cos(r) - back.y * Mathf.Sin(r), back.x * Mathf.Sin(r) + back.y * Mathf.Cos(r));
                Image img = Ui.Box(root, c.x - px / 2f, c.y - px / 2f, px, px, (k & 1) == 0 ? Yellow : Flame);
                s._bits.Add(img.rectTransform);
                s._from.Add(img.rectTransform.anchoredPosition);
                s._to.Add(img.rectTransform.anchoredPosition + new Vector2(d.x, -d.y) * (Dist[k] * cell));
            }
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            if (_t < Fly)
            {

                float k = _t / Fly;
                for (int i = 0; i < _bits.Count; i++)
                {
                    if (_bits[i] == null) continue;
                    Vector2 p = Vector2.Lerp(_from[i], _to[i], k);
                    _bits[i].anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
                }
                return;
            }
            if (_bits.Count > 0)
            {
                foreach (RectTransform r in _bits) if (r != null) Destroy(r.gameObject);
                _bits.Clear();
            }
            if (_t >= Fly + Tail) Destroy(gameObject);
        }
    }





    internal class Confetti : MonoBehaviour
    {
        private readonly List<RectTransform> _bits = new List<RectTransform>();
        private readonly List<Vector2> _to = new List<Vector2>();
        private Vector2 _from;
        private float _t;
        private const float Fly = 0.26f, Hold = 0.28f, Step = 0.02f;
        private const int Batches = 5;
        private static readonly Color32[] Paper =
        {
            new Color32(0x9c, 0x37, 0x38, 255), new Color32(0xe0, 0xd0, 0x9b, 255), new Color32(0x7a, 0xb0, 0x53, 255),
            new Color32(0xcc, 0xb9, 0x87, 255), new Color32(0x74, 0x31, 0x3b, 255)
        };

        internal static int DevBits;


        public static void Spawn(RectTransform layer, Vector2 from, List<Vector2> to, float cell)
        {
            if (layer == null || to.Count == 0) return;
            float px = Mathf.Max(3f, Mathf.Round(cell * 5f / 48f));
            RectTransform root = Ui.Rect(layer, "nightrun_confetti", 0f, 0f, 1f, 1f);
            Confetti c = root.gameObject.AddComponent<Confetti>();
            c._from = new Vector2(from.x - px / 2f, from.y - px / 2f);
            for (int k = 0; k < to.Count; k++)
            {
                c._bits.Add(Ui.Box(root, Mathf.Round(c._from.x), Mathf.Round(c._from.y), px, px, Paper[k % Paper.Length]).rectTransform);
                c._to.Add(new Vector2(to[k].x - px / 2f, to[k].y - px / 2f));
            }
            DevBits += to.Count;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            float k = Mathf.Clamp01(_t / Fly);
            k = 1f - (1f - k) * (1f - k);
            for (int i = 0; i < _bits.Count; i++)
            {
                if (_bits[i] == null) continue;
                if (_t >= Hold + Step * (i * 2 % Batches)) { Destroy(_bits[i].gameObject); _bits[i] = null; continue; }
                Vector2 p = Vector2.Lerp(_from, _to[i], k);
                _bits[i].anchoredPosition = new Vector2(Mathf.Round(p.x), -Mathf.Round(p.y));
            }
            if (_t >= Hold + Step * Batches) Destroy(gameObject);
        }
    }


    internal class PixelQuads : MaskableGraphic
    {
        private struct Quad { public float X, Y, W, H; public Color32 C; }
        private readonly List<Quad> _quads = new List<Quad>();
        internal float Unit = 1f;

        internal void Wipe() { _quads.Clear(); SetVerticesDirty(); }
        internal void Put(float x, float y, float w, float h, Color32 c) { _quads.Add(new Quad { X = x, Y = y, W = w, H = h, C = c }); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Quad q in _quads)
            {
                float x0 = q.X * Unit, x1 = (q.X + q.W) * Unit, y0 = -q.Y * Unit, y1 = -(q.Y + q.H) * Unit;
                int n = vh.currentVertCount;
                vh.AddVert(new Vector3(x0, y0), q.C, Vector2.zero);
                vh.AddVert(new Vector3(x1, y0), q.C, Vector2.zero);
                vh.AddVert(new Vector3(x1, y1), q.C, Vector2.zero);
                vh.AddVert(new Vector3(x0, y1), q.C, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }







    internal class CaneThrow : MonoBehaviour
    {
        internal const float Fly = 0.18f, Hold = 0.26f, Broken = 0.18f;
        private const float Fall = 0.10f, Longest = 1.5f, Turns = 4f;
        private static readonly Color32 Rim = new Color32(0x29, 0x22, 0x34, 255), Red = new Color32(0x9c, 0x37, 0x38, 255), RedDark = new Color32(0x74, 0x31, 0x3b, 255),
            White = new Color32(0xd5, 0xd2, 0xb8, 255), Grey = new Color32(0x88, 0x94, 0x8a, 255);

        private static readonly Vector2 Tail = new Vector2(4f, 20f);
        private static readonly Vector2[] Bits = { new Vector2(11f, -7f), new Vector2(17f, -2f), new Vector2(7f, -13f), new Vector2(21f, -10f) };

        private RectTransform _cane, _rest;
        private PixelQuads _px;
        private int _by, _who, _dx, _dy;
        private Pos _to;
        private float _t, _broke = -1f, _u;
        private bool _stays, _slid;
        private Vector2 _start, _at;


        internal static int DevThrown, DevHooked, DevBroke, DevRibbons;
        internal static float DevTailOff, DevHandOff;
        internal static void DevZero() { DevThrown = DevHooked = DevBroke = DevRibbons = 0; DevTailOff = DevHandOff = 0f; }


        public static void Spawn(RectTransform layer, int by, int who, Pos me, Pos from, Pos to, float ox, float oy, float cell)
        {
            Sprite whole = Art.Get("nightrun_candy_cane"), rest = Art.Get("nightrun_broken_candy_cane");
            if (layer == null || whole == null || rest == null) return;
            RectTransform root = Ui.Rect(layer, "nightrun_cane", ox, oy, layer.sizeDelta.x, layer.sizeDelta.y);
            CaneThrow c = root.gameObject.AddComponent<CaneThrow>();
            c._u = cell / 48f;
            c._by = by; c._who = who; c._to = to; c._stays = from == to;
            c._dx = Math.Sign(from.X - me.X); c._dy = Math.Sign(from.Y - me.Y);
            RectTransform px = Ui.Rect(root, "px", 0f, 0f, layer.sizeDelta.x, layer.sizeDelta.y);
            c._px = px.gameObject.AddComponent<PixelQuads>();
            c._px.raycastTarget = false;
            c._px.Unit = c._u;
            c._cane = c.Picture(root, whole);
            c._rest = c.Picture(root, rest);
            c._rest.gameObject.SetActive(false);
            bool there, still;
            Vector2 mine;
            BattleView.CaneSpots(by, who, to, out mine, out c._start, out there, out still);
            DevThrown++;
            c.Draw(mine, c._start, false);
        }

        private RectTransform Picture(RectTransform root, Sprite s)
        {
            Image img = Ui.Box(root, 0f, 0f, s.rect.width * _u, s.rect.height * _u, UnityEngine.Color.white);
            img.sprite = s;
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return img.rectTransform;
        }


        private void LateUpdate()
        {
            float was = _t;
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            bool there, still;
            Vector2 me, him;
            BattleView.CaneSpots(_by, _who, _to, out me, out him, out there, out still);
            if (!_stays && there && !still) _slid = true;
            if (was < Fly && _t >= Fly) DevHooked++;
            if (_broke < 0f && (_stays ? _t >= Hold : _slid && still)) { _broke = _t; DevBroke++; }
            if (!BattleView.Playing || _t >= Longest || (_broke >= 0f && _t - _broke >= Broken))
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Draw(me, him, there && !still);
        }

        private void Draw(Vector2 me, Vector2 him, bool sliding)
        {
            _px.Wipe();
            if (_broke >= 0f) { DrawBroken(Mathf.Min(1f, (_t - _broke) / Fall)); return; }
            Vector2 hand = Whole(me + new Vector2(_dx * 19f, _dy * 14f));

            Vector2 on = Whole(him - (_dx != 0 ? new Vector2(_dx * 13f, 0f) : new Vector2(0f, _dy * 13f)));
            int turn = _dx != 0 ? 1 : _dy < 0 ? 0 : 2;
            float sag = 0f;
            _at = on;
            if (_t < Fly)
            {
                float k = _t / Fly, up = 4f * k * (1f - k);
                _at = Whole(Vector2.Lerp(hand, on, k) - new Vector2(0f, 10f * up));
                turn += Mathf.Min((int)Turns - 1, (int)(k * Turns));
                sag = 7f;
            }
            else if (_t < Hold) sag = 3f * (1f - (_t - Fly) / (Hold - Fly));
            if (sliding) Dust(him);
            float side = _dx < 0 ? -1f : 1f;
            _cane.anchoredPosition = new Vector2(_at.x * _u, -_at.y * _u);
            _cane.localScale = new Vector3(side, 1f, 1f);
            _cane.localRotation = Quaternion.Euler(0f, 0f, -90f * turn * side);
            Vector2 tail = Tail;
            for (int n = 0; n < turn; n++) tail = new Vector2(-tail.y, tail.x);
            tail = _at + new Vector2(tail.x * side, tail.y);
            if (Vector2.Dot(tail - hand, new Vector2(_dx, _dy)) > 0f) Ribbon(me, hand, tail, sag);
        }


        private void Ribbon(Vector2 me, Vector2 a, Vector2 b, float sag)
        {
            bool tall = Mathf.Abs(b.y - a.y) > Mathf.Abs(b.x - a.x);
            int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y))));
            sag = Mathf.Min(sag, n / 6f);
            var at = new Vector2[n + 1];
            for (int k = 0; k <= n; k++)
            {
                float t = k / (float)n;
                at[k] = Whole(Vector2.Lerp(a, b, t) + new Vector2(0f, sag * 4f * t * (1f - t)));
            }
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k <= n; k++)
                {

                    float y0 = at[k].y, y1 = at[k].y;
                    if (k > 0) { if (at[k - 1].y < y0 - 1f) y0 = at[k - 1].y + 1f; else if (at[k - 1].y > y1 + 1f) y1 = at[k - 1].y - 1f; }
                    if (pass == 1) _px.Put(at[k].x, y0, 1f, y1 - y0 + 1f, (n - k) % 6 < 4 ? Red : RedDark);
                    else if (tall) _px.Put(at[k].x - 1f, y0, 3f, y1 - y0 + 1f, Rim);
                    else _px.Put(at[k].x, y0 - 1f, 1f, y1 - y0 + 3f, Rim);
                }
            DevRibbons++;

            Vector3 end = transform.InverseTransformPoint(_cane.TransformPoint(new Vector3(Tail.x * _u, -Tail.y * _u)));
            DevTailOff = Mathf.Max(DevTailOff, Vector2.Distance(at[n], new Vector2(end.x, -end.y) / _u));
            DevHandOff = Mathf.Max(DevHandOff, Vector2.Distance(at[0], me));
        }


        private void Dust(Vector2 him)
        {
            float gone = Mathf.Max(Mathf.Abs(him.x - _start.x), Mathf.Abs(him.y - _start.y));
            for (int k = 0; k < 5; k++)
            {
                float d = 20f + 6f * k;
                if (d > gone + 8f) break;
                Vector2 p = Whole(him + new Vector2(_dx * d, 21f + _dy * d - (k * 7 % 11) / 2));
                _px.Put(p.x, p.y, k < 2 ? 4f : 2f, k < 2 ? 2f : 1f, Grey);
            }
        }

        private void DrawBroken(float k)
        {
            if (_cane.gameObject.activeSelf) _cane.gameObject.SetActive(false);
            if (!_rest.gameObject.activeSelf) _rest.gameObject.SetActive(true);
            Vector2 p = Whole(_at + new Vector2(-3f, -2f + 20f * k * k));
            _rest.anchoredPosition = new Vector2(p.x * _u, -p.y * _u);
            Crumbs(_px, p, k, 1f);
        }


        internal static void Crumbs(PixelQuads px, Vector2 p, float k, float wide)
        {
            for (int i = 0; i < Bits.Length; i++)
            {
                Vector2 b = Whole(p + new Vector2(Bits[i].x * wide, 2f + Bits[i].y * (1f - k)));
                px.Put(b.x, b.y, 2f, 2f, (i & 1) == 0 ? White : Red);
            }
        }

        private static Vector2 Whole(Vector2 p) { return new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)); }
    }


    internal class CaneCrumbs : MonoBehaviour
    {
        internal const float Last = 0.2f;
        private const float Fall = 0.12f;
        private PixelQuads _px;
        private Vector2 _at;
        private float _t;

        internal static int DevSpawned;


        public static void Spawn(RectTransform layer, Vector2 at, float ox, float oy, float cell)
        {
            if (layer == null) return;
            CaneCrumbs c = Ui.Rect(layer, "nightrun_crumbs", ox, oy, layer.sizeDelta.x, layer.sizeDelta.y).gameObject.AddComponent<CaneCrumbs>();
            c._px = c.gameObject.AddComponent<PixelQuads>();
            c._px.raycastTarget = false;
            c._px.Unit = cell / 48f;
            c._at = at;
            DevSpawned++;
            c.Draw();
        }

        private void LateUpdate()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            if (BattleView.Playing && _t < Last) { Draw(); return; }
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Draw()
        {
            float k = Mathf.Min(1f, _t / Fall), wide = 0.3f + 0.7f * k;
            Vector2 p = _at + new Vector2(0f, 20f * k * k);
            _px.Wipe();
            CaneThrow.Crumbs(_px, p, k, wide);
            CaneThrow.Crumbs(_px, p, k, -wide);
        }
    }


    internal class HeadFollow : MonoBehaviour
    {
        private RectTransform _rt;
        private int _id;

        internal static int DevFrames;

        public static void Begin(RectTransform rt, int id)
        {
            HeadFollow f = rt.gameObject.AddComponent<HeadFollow>();
            f._rt = rt;
            f._id = id;
            f.LateUpdate();
        }


        private void LateUpdate()
        {
            Vector2 at = BattleView.HeadOffset(_id);
            if (at != Vector2.zero) DevFrames++;
            if (_rt.anchoredPosition != at) _rt.anchoredPosition = at;
        }
    }


    internal class PeekSlide : MonoBehaviour
    {
        private RectTransform _rt;
        private int _id;

        public static void Begin(RectTransform rt, int id)
        {
            PeekSlide m = rt.GetComponent<PeekSlide>();
            if (m != null && m._id == id) return;
            foreach (Motion o in rt.GetComponents<Motion>()) Destroy(o);
            if (m == null) m = rt.gameObject.AddComponent<PeekSlide>();
            m._rt = rt;
            m._id = id;
            rt.anchoredPosition = BattleView.PeekOffset(id);
        }

        private void Update()
        {
            if (_rt == null) { Destroy(this); return; }
            _rt.anchoredPosition = BattleView.PeekOffset(_id);
            if (!BattleView.Peeking(_id)) Destroy(this);
        }
    }










    internal class SoundRing : MonoBehaviour
    {
        private struct Cell { public Image Img; public int D; public float Base; }
        private readonly List<Cell> _cells = new List<Cell>();
        private readonly List<Image> _edge = new List<Image>();
        private int _radius;
        private float _t;
        private const float Step = 0.055f;
        private const float Lit = 1.0f, Dim = 2.4f;
        private const float EdgeHold = 0.30f;

        private static Color ColorOf(int kind)
        {
            if (kind == NoiseKind.Shout || kind == NoiseKind.Warn) return new Color(1f, 0.48f, 0.32f, 1f);

            if (kind == NoiseKind.Crowbar || kind == NoiseKind.Thud || kind == NoiseKind.Shutter) return new Color(0.86f, 0.86f, 0.90f, 1f);
            return new Color(1f, 0.86f, 0.45f, 1f);
        }

        public static void Spawn(RectTransform layer, Pos src, int radius, int kind, Grid g, Func<Pos, bool> hears, float ox, float oy, float cell)
        {
            if (layer == null || g == null) return;
            int far = 0;
            for (int i = 0; i < g.Count; i++) far = Math.Max(far, g.RangeCells(g.At(i), src));
            radius = Math.Min(radius, far);
            Color col = ColorOf(kind);
            float t = Mathf.Max(2f, Mathf.Round(cell / 48f) * 2f);
            float inset = t;
            RectTransform root = Ui.Rect(layer, "nightrun_sound", 0f, 0f, 1f, 1f);
            SoundRing r = root.gameObject.AddComponent<SoundRing>();
            r._radius = radius;
            var inRange = new HashSet<Pos>();
            for (int i = 0; i < g.Count; i++)
            {
                Pos c = g.At(i);
                int d = g.RangeCells(c, src);
                if (d > radius || g.Get(c) == Terrain.Void) continue;
                if (g.Get(c) != Terrain.FullCover && hears != null && !hears(c)) continue;
                inRange.Add(c);
                if (g.Get(c) == Terrain.FullCover) continue;
                float x0 = Mathf.Round(ox + c.X * cell), y0 = Mathf.Round(oy + c.Y * cell), s = Mathf.Round(cell);

                float k = radius <= 0 ? 0f : (float)d / radius;
                float a = k < 0.25f ? 0.42f : k < 0.5f ? 0.32f : k < 0.75f ? 0.22f : 0.14f;
                Image img = Ui.Box(root, x0 + inset, y0 + inset, s - 2f * inset, s - 2f * inset, new Color(col.r, col.g, col.b, 0f), true);
                r._cells.Add(new Cell { Img = img, D = d, Base = a });
            }

            foreach (Pos c in inRange)
            {
                if (g.Get(c) == Terrain.FullCover) continue;
                float x0 = Mathf.Round(ox + c.X * cell), y0 = Mathf.Round(oy + c.Y * cell), s = Mathf.Round(cell);
                Color ec = new Color(col.r, col.g, col.b, 0f);
                if (c.Y > 0 && !inRange.Contains(new Pos(c.X, c.Y - 1))) r._edge.Add(Ui.Box(root, x0, y0, s, t, ec, true));
                if (c.Y < g.H - 1 && !inRange.Contains(new Pos(c.X, c.Y + 1))) r._edge.Add(Ui.Box(root, x0, y0 + s - t, s, t, ec, true));
                if (c.X > 0 && !inRange.Contains(new Pos(c.X - 1, c.Y))) r._edge.Add(Ui.Box(root, x0, y0, t, s, ec, true));
                if (c.X < g.W - 1 && !inRange.Contains(new Pos(c.X + 1, c.Y))) r._edge.Add(Ui.Box(root, x0 + s - t, y0, t, s, ec, true));
            }
            r.Apply();
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            Apply();
            if (_t >= (_radius + Lit + Dim) * Step + EdgeHold) Destroy(gameObject);
        }

        private void Apply()
        {
            float front = _t / Step;
            foreach (Cell c in _cells)
            {
                if (c.Img == null) continue;
                float ph = front - c.D;
                float a = ph < 0f ? 0f : ph < Lit ? c.Base : ph < Lit + Dim ? c.Base * 0.5f : 0f;
                Color col = c.Img.color;
                if (col.a != a) { col.a = a; c.Img.color = col; }
            }

            float edgeAt = _radius * Step, ea = _t < edgeAt ? 0f : _t < edgeAt + EdgeHold ? 0.9f : 0.4f;
            foreach (Image i in _edge)
            {
                if (i == null) continue;
                Color col = i.color;
                if (col.a != ea) { col.a = ea; i.color = col; }
            }
        }
    }


    internal class Floater : MonoBehaviour
    {
        private RectTransform _rt;
        private TMPro.TextMeshProUGUI _text;
        private Vector2 _start;
        private float _t, _rise;
        internal float Rise { get { return _rise; } }
        private const float Life = 0.75f;

        internal static int Live;
        private void Awake() { Live++; }
        private void OnDestroy() { if (Live > 0) Live--; }


        internal static Rect Clip;

        internal static int DevClamped;






        internal static System.Func<List<Rect>> Icons;

        internal static int DevLifted;

        internal static readonly List<string> DevSeen = new List<string>();





        private static float LiftAboveIcons(float y, float h, float th, ref float rise, float x0, float x1)
        {
            List<Rect> icons = Icons != null ? Icons() : null;
            if (icons == null || icons.Count == 0) return y;
            float from = y;
            for (int pass = 0; pass < 4; pass++)
            {
                bool moved = false;
                float top = y + h / 2f - th / 2f, bot = y + h / 2f + th / 2f;
                foreach (Rect r in icons)
                {
                    if (r.xMax <= x0 + 1f || r.xMin >= x1 - 1f) continue;
                    if (r.yMax <= top - rise + 1f || r.yMin >= bot + 2f) continue;
                    float ny = r.yMin - 3f - h / 2f - th / 2f;
                    if (ny < y - 0.01f) { y = ny; moved = true; }
                }
                if (!moved) break;
            }


            float cell = rise / 0.45f;
            if (y >= from || Clip.width <= 0f || (y >= Clip.yMin + rise && from - y <= cell * 1.25f)) return y;
            float down = PushBelow(Mathf.Max(from, Clip.yMin + rise), h, th, rise, x0, x1);

            if (down <= from + cell) return down;
            rise = 0f;
            return Mathf.Min(PushBelow(Mathf.Max(from, Clip.yMin), h, th, rise, x0, x1), from + cell);
        }


        private static float PushBelow(float y, float h, float th, float rise, float x0, float x1)
        {
            List<Rect> icons = Icons();
            for (int pass = 0; pass < 4; pass++)
            {
                bool moved = false;
                float top = y + h / 2f - th / 2f, bot = y + h / 2f + th / 2f;
                foreach (Rect r in icons)
                {
                    if (r.xMax <= x0 + 1f || r.xMin >= x1 - 1f) continue;
                    if (r.yMax <= top - rise + 1f || r.yMin >= bot + 2f) continue;
                    float ny = r.yMax + 3f + rise - h / 2f + th / 2f;
                    if (ny > y + 0.01f) { y = ny; moved = true; }
                }
                if (!moved) break;
            }
            return y;
        }





        internal static Vector2 BaseAboveIcons(Vector2 at, float cell, float cellX0, float cellX1)
        {
            float h = cell * 0.5f, y = at.y - cell * 0.75f, rise = cell * 0.45f, th = Mathf.Max(16f, cell * 0.30f) * 1.3f;
            float ny = LiftAboveIcons(y, h, th, ref rise, cellX0, cellX1);
            return new Vector2(at.x, at.y + (ny - y));
        }





        public static Floater Spawn(RectTransform layer, Pos tile, Vector2 at, string text, Color color, float cell, bool pinned = false, float big = 1f, List<Spot> spots = null)
        {
            if (layer == null) return null;
            if (DevSeen.Count < 64) DevSeen.Add(text);
            float w = cell * 2.4f * big, h = cell * 0.5f * big;
            float x = at.x - w / 2f, y = at.y - cell * 0.75f, rise = pinned ? 0f : cell * 0.45f;
            float fs = Mathf.Round(Mathf.Max(16f, cell * 0.30f) * big);
            TMPro.TextMeshProUGUI t = Ui.Text(layer, x, y, w, h, fs, TMPro.TextAlignmentOptions.Center, color, "<b>" + text + "</b>");

            Vector2 pref = t.GetPreferredValues(t.text, w, 0f);
            float tw = Mathf.Min(w, pref.x), th = Mathf.Min(h * 2f, pref.y);
            float ly = pinned || spots != null ? y : LiftAboveIcons(y, h, th, ref rise, x + w / 2f - tw / 2f, x + w / 2f + tw / 2f);
            if (Mathf.Abs(ly - y) > 0.01f) { y = ly; DevLifted++; }
            int picked = 0;
            if (spots == null)
            {
                if (Clip.width > 0f)
                {

                    float x0 = x, y0 = y;
                    x = Mathf.Clamp(x, Clip.xMin, Mathf.Max(Clip.xMin, Clip.xMax - w));
                    y = Mathf.Clamp(y, Clip.yMin + rise, Mathf.Max(Clip.yMin + rise, Clip.yMax - h));
                    if (x != x0 || y != y0) DevClamped++;
                }

                if (Around != null && Busy(layer, x + w / 2f, y + h / 2f, tw, th * GlyphH, rise)) spots = Around(tile);
            }
            if (spots != null)
            {
                picked = Pick(layer, spots, cell, tw, th * GlyphH);
                rise = spots[picked].Rise;
                x = spots[picked].At.x - w / 2f;
                y = spots[picked].At.y - cell * 0.5f - h / 2f;
            }
            t.rectTransform.anchoredPosition = new Vector2(x, -y);
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(10, 8, 12, 255);
            Floater f = t.gameObject.AddComponent<Floater>();
            f._rt = t.rectTransform;
            f._text = t;
            f._start = f._rt.anchoredPosition;
            f._rise = rise;
            f._w = tw;
            f._h = th * GlyphH;
            f.Picked = picked + 1;
            _all.Add(f);
            DevLayoutExport.NoteFloat(t, rise);
            return f;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            float k = Mathf.Clamp01(_t / Life);
            if (_rt != null) _rt.anchoredPosition = _start + new Vector2(0f, _rise * (1f - (1f - k) * (1f - k)));
            if (_text != null) { Color c = _text.color; c.a = k < 0.6f ? 1f : Mathf.Clamp01(1f - (k - 0.6f) / 0.4f); _text.color = c; }
            if (_t >= Life) Destroy(gameObject);
        }

#if !NR_RELEASE

        private void LateUpdate() { DevMeasure(); }


        internal void DevRisen(float by)
        {
            if (_rise > 0f) _t = Life * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - by / _rise)));
            _rt.anchoredPosition = _start + new Vector2(0f, by);
        }


        internal static float DevOverlap;
        internal static string DevOverlapWho = "";

        internal static int DevPairs;

        internal static float DevOut;
        internal static void DevOverlapReset() { DevOverlap = 0f; DevOverlapWho = ""; DevPairs = 0; DevOut = -999f; }

        private void DevMeasure()
        {
            if (Clip.width > 0f)
            {
                Vector2 m = Mid();
                DevOut = Mathf.Max(DevOut, Mathf.Max(Mathf.Max(Clip.xMin - (m.x - _w / 2f), m.x + _w / 2f - Clip.xMax), Mathf.Max(Clip.yMin - (-m.y - _h / 2f), -m.y + _h / 2f - Clip.yMax)));
            }
            foreach (Floater o in _all)
            {
                if (o == null || o == this || o.transform.parent != transform.parent || _t > Life * Faded || o._t > Life * Faded) continue;
                DevPairs++;
                Vector2 a = Mid(), b = o.Mid();
                float wide = (_w + o._w) / 2f - Mathf.Abs(a.x - b.x), tall = (_h + o._h) / 2f - Mathf.Abs(a.y - b.y), low = Mathf.Min(_h, o._h);
                if (wide <= 2f || low <= 0f || tall / low <= DevOverlap) continue;
                DevOverlap = tall / low;
                DevOverlapWho = _text.text + "／" + o._text.text;
            }
        }
#endif


        internal static string Snapshot()
        {
            var sb = new System.Text.StringBuilder();
            foreach (Floater o in _all)
                if (o != null && o._rt != null)
                    sb.Append(' ').Append(o._text.text).Append(" (").Append(o.Mid().x.ToString("0")).Append(',').Append((-o.Mid().y).ToString("0"))
                      .Append(") ").Append(o._t.ToString("0.00")).Append("s #").Append(o.Picked).Append(';');
            return sb.ToString();
        }

        private float _w, _h;

        internal int Picked;
        private static readonly List<Floater> _all = new List<Floater>();

        private const float GlyphH = 0.75f, Faded = 0.8f;


        internal struct Spot { public Vector2 At; public float Rise; }


        internal static System.Func<Pos, List<Spot>> Around;


        private static bool Busy(RectTransform layer, float x, float y, float tw, float th, float rise)
        {
            _all.RemoveAll(o => o == null || o._rt == null);
            foreach (Floater o in _all) if (o.transform.parent == layer && Clash(o, x, y, tw, th, rise) > 0f) return true;
            return false;
        }


        private static int Pick(RectTransform layer, List<Spot> spots, float cell, float tw, float th)
        {
            _all.RemoveAll(o => o == null || o._rt == null);
            List<Rect> icons = Icons != null ? Icons() : null;
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < spots.Count; i++)
            {
                float x = spots[i].At.x, y = spots[i].At.y - cell * 0.5f, rise = spots[i].Rise;
                float cost = 0f;
                if (Clip.width > 0f)
                {

                    float x0 = x, y0 = y;
                    x = Mathf.Clamp(x, Clip.xMin + tw / 2f, Mathf.Max(Clip.xMin + tw / 2f, Clip.xMax - tw / 2f));
                    y = Mathf.Clamp(y, Clip.yMin + th / 2f + rise, Mathf.Max(Clip.yMin + th / 2f + rise, Clip.yMax - th / 2f));
                    if (x != x0 || y != y0) DevClamped++;
                    cost += 2f * (Mathf.Abs(x - x0) + Mathf.Abs(y - y0)) / cell;
                    spots[i] = new Spot { At = new Vector2(x, y + cell * 0.5f), Rise = rise };
                }
                foreach (Floater o in _all) if (o.transform.parent == layer) cost += 10f * Clash(o, x, y, tw, th, rise);
                if (icons != null)
                    foreach (Rect r in icons)
                        if (r.xMax > x - tw / 2f + 1f && r.xMin < x + tw / 2f - 1f && r.yMax > y - th / 2f - rise + 1f && r.yMin < y + th / 2f - 1f) { cost += 1f; break; }
                if (cost >= least) continue;
                least = cost;
                best = i;
                if (cost <= 0f) break;
            }
            return best;
        }


        private static float Clash(Floater o, float x, float y, float tw, float th, float rise)
        {
            if ((tw + o._w) / 2f - Mathf.Abs(x - o.Mid().x) <= 2f) return 0f;
            float most = 0f, low = Mathf.Min(th, o._h);
            for (float t = 0f; o._t + t <= Life * Faded; t += Life / 12f)
            {
                float mine = y - rise * Ease(t), his = -(o._start.y - o._rt.rect.height / 2f) - o._rise * Ease(o._t + t);
                most = Mathf.Max(most, ((th + o._h) / 2f - Mathf.Abs(mine - his)) / low);
            }
            return most <= 0.1f ? 0f : most;
        }

        private static float Ease(float t) { float k = 1f - Mathf.Clamp01(t / Life); return 1f - k * k; }

        private Vector2 Mid() { return _rt.anchoredPosition + new Vector2(_rt.rect.width / 2f, -_rt.rect.height / 2f); }
    }





    internal class Exclaim : MonoBehaviour
    {
        private RectTransform _rt;
        private Graphic _g;
        private Vector2 _end;
        private float _t, _drop;
        private const float Fall = 0.08f, Hold = 1.0f, Fade = 0.25f;
        internal static readonly Color Yellow = new Color(1f, 0.85f, 0.28f, 1f);

        internal static int Live;
        private void Awake() { Live++; }
        private void OnDestroy() { if (Live > 0) Live--; }

        public static void Spawn(RectTransform layer, float x, float y, float w, float h, Sprite sprite, float cell)
        {
            if (layer == null) return;
            Graphic g;
            if (sprite != null)
            {
                Image img = Ui.Box(layer, x, y, w, h, Yellow);
                img.sprite = sprite;
                g = img;
            }
            else
            {
                TMPro.TextMeshProUGUI t = Ui.Text(layer, x - w, y, w * 3f, h, Mathf.Max(18f, h), TMPro.TextAlignmentOptions.Center, Yellow, "<b>!</b>");
                t.outlineWidth = 0.3f;
                t.outlineColor = new Color32(30, 27, 33, 255);
                g = t;
            }
            Exclaim e = g.gameObject.AddComponent<Exclaim>();
            e._rt = g.rectTransform;
            e._g = g;
            e._end = e._rt.anchoredPosition;
            e._drop = Mathf.Round(h * 2f / 13f);
            e.Apply();
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            Apply();
            if (_t >= Fall + Hold + Fade) Destroy(gameObject);
        }

        private void Apply()
        {

            float up = _t < Fall ? Mathf.Round(_drop * (1f - _t / Fall)) : 0f;
            if (_rt != null) _rt.anchoredPosition = _end + new Vector2(0f, up);
            if (_g != null)
            {
                Color c = _g.color;
                c.a = _t < Fall + Hold ? 1f : Mathf.Clamp01(1f - (_t - Fall - Hold) / Fade);
                _g.color = c;
            }
        }
    }





    internal class Flash : MonoBehaviour
    {
        private readonly Dictionary<Image, Color> _was = new Dictionary<Image, Color>();
        private readonly List<Image> _now = new List<Image>();
        private float _t;
        private Color _hit = new Color(1f, 0.35f, 0.30f, 1f);
        private float _white;
        private const float Life = 0.22f;


        public static void Begin(RectTransform group, float white = 0f)
        {
            Flash f = group.GetComponent<Flash>();
            if (f == null) f = group.gameObject.AddComponent<Flash>();
            f._t = 0f;
            f._white = white;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            if (_t >= _white + Life) { Restore(); return; }
            Color hit = _t < _white ? Color.white : _hit;
            float k = _t < _white ? 0f : Mathf.Clamp01((_t - _white) / Life);
            GetComponentsInChildren(true, _now);
            foreach (Image img in _now)
            {
                Color was;
                if (!_was.TryGetValue(img, out was)) { was = img.color; _was[img] = was; }
                Color c = Color.Lerp(hit, was, k); c.a = was.a; img.color = c;
            }
        }


        public void Restore()
        {
            foreach (KeyValuePair<Image, Color> kv in _was) if (kv.Key != null) kv.Key.color = kv.Value;
            _was.Clear();
            Destroy(this);
        }
    }









    internal class Motion : MonoBehaviour
    {
        private RectTransform _rt;
        private Vector2 _from, _lunge;
        private float _t, _walk, _hop, _shake;
        private int _cells;
        private const float ActTime = 0.22f;

        private float _actTime = ActTime, _halfTurns = 6f;

        public const float GnawTime = 0.30f;


        public static void Gnaw(RectTransform rt, float amp)
        {
            Motion m = Begin(rt, Vector2.zero, 0, 0f, Vector2.zero, amp);
            m._actTime = GnawTime;
            m._halfTurns = 4f;
        }

        private Vector2[] _way;

        public static Motion Begin(RectTransform rt, Vector2 from, int cells, float hop, Vector2 lunge, float shake, Vector2[] way = null)
        {

            Motion m = rt.GetComponent<Motion>();
            if (m == null) m = rt.gameObject.AddComponent<Motion>();
            foreach (PeekSlide p in rt.GetComponents<PeekSlide>()) Destroy(p);
            m._t = 0f; m._actTime = ActTime; m._halfTurns = 6f;
            m._rt = rt;
            m._way = way != null && way.Length >= 2 ? way : null;
            m._from = m._way != null ? m._way[0] : from;
            m._cells = cells;
            m._walk = cells <= 0 ? 0f : Mathf.Min(0.60f, 0.13f * cells);
            m._hop = hop;
            m._lunge = lunge;
            m._shake = shake;
            rt.anchoredPosition = from;
            return m;
        }

        private void Update()
        {
            if (_rt == null) { Destroy(this); return; }
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            if (_t < _walk)
            {
                float k = _t / _walk;
                Vector2 p;
                if (_way != null)
                {

                    float total = 0f;
                    for (int j = 0; j + 1 < _way.Length; j++) total += Vector2.Distance(_way[j], _way[j + 1]);
                    float d = k * total;
                    int i = 0;
                    float seg = Vector2.Distance(_way[0], _way[1]);
                    while (i < _way.Length - 2 && d > seg) { d -= seg; i++; seg = Vector2.Distance(_way[i], _way[i + 1]); }
                    p = Vector2.Lerp(_way[i], _way[i + 1], seg > 0f ? Mathf.Clamp01(d / seg) : 1f);
                }
                else p = Vector2.Lerp(_from, Vector2.zero, k);
                p.y += Mathf.Abs(Mathf.Sin(k * _cells * Mathf.PI)) * _hop;
                _rt.anchoredPosition = p;
                return;
            }
            float a = (_t - _walk) / _actTime;
            bool acting = _lunge != Vector2.zero || _shake > 0f;
            if (!acting || a >= 1f)
            {
                _rt.anchoredPosition = Vector2.zero;
                Destroy(this);
                return;
            }
            Vector2 q = _lunge * Mathf.Sin(a * Mathf.PI);
            q.x += Mathf.Sin(a * Mathf.PI * _halfTurns) * _shake * (1f - a);
            _rt.anchoredPosition = q;
        }
    }






    internal class ClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        public Action OnClick;

        public Func<GameObject, bool> SkipPassThrough;

        public Func<GameObject, bool> KeepOpen;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (BattleView.BlockClick("菜单外")) return;

            GameObject under = null;
            bool keep = false;
            ProbeLog.Try("找垫层下面", () => under = FindUnder(eventData, out keep));
            if (OnClick != null && !keep) ProbeLog.Try("点菜单外", OnClick);
            if (under != null) ProbeLog.Try("点菜单外·转交", () => ExecuteEvents.Execute(under, eventData, ExecuteEvents.pointerClickHandler));
            ProbeLog.Flush();
        }


        private GameObject FindUnder(PointerEventData eventData, out bool keep)
        {
            keep = false;
            if (eventData == null || EventSystem.current == null) return null;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, hits);
            foreach (RaycastResult h in hits)
            {
                if (h.gameObject == null || h.gameObject == gameObject) continue;
                keep = KeepOpen != null && KeepOpen(h.gameObject);
                GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(h.gameObject);
                if (handler == null) return null;
                if (handler.GetComponent<BattleCell>() == null && handler.GetComponent<UiButton>() == null && handler.GetComponent<StatusIcon>() == null) return null;
                if (SkipPassThrough != null && SkipPassThrough(handler)) return null;
                return handler;
            }
            return null;
        }
    }


    internal class BattleCell : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public int X;
        public int Y;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (BattleView.BlockClick("格子")) return;
            bool right = eventData != null && eventData.button == PointerEventData.InputButton.Right;
            ProbeLog.Try("格子点击", () => BattleView.OnCellClick(X, Y, right));
            ProbeLog.Flush();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            ProbeLog.Try("格子悬停", () => BattleView.OnCellHover(X, Y, true));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ProbeLog.Try("格子离开", () => BattleView.OnCellHover(X, Y, false));
        }
    }




    internal class StatusIcon : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public string Tip;
        public int X, Y;
        public float TipX, TipY;




        public void OnPointerEnter(PointerEventData eventData)
        {
            ProbeLog.Try("状态图标悬停", () => BattleView.OnIconEnter(X, Y, Tip, TipX, TipY));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ProbeLog.Try("状态图标离开", () => BattleView.OnIconExit(X, Y));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (BattleView.BlockClick("头顶图标")) return;
            bool right = eventData != null && eventData.button == PointerEventData.InputButton.Right;
            ProbeLog.Try("状态图标点击", () => BattleView.OnCellClick(X, Y, right));
            ProbeLog.Flush();
        }
    }
}
