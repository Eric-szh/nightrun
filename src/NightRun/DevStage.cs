#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Globalization;
using NightRun.Rules;
using NightRunShared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{













    internal static class DevStage
    {
        private static GameObject _go;
        private static StageInput _in;
        private static StageDriver _drv;
        private static StageModule _module;
        private static readonly List<Behaviour> _disabled = new List<Behaviour>();
        private static bool _oldBg;
        private static ShotOutcome _fate = ShotOutcome.None;

        internal static bool On { get { return _drv != null && _drv.enabled; } }


        internal static void HookVanillaInput() { StageVanillaInput.Hook(); }



        internal static string Cmd(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string sub = (r.P(0) ?? "").Trim().ToLowerInvariant();
            switch (sub)
            {
                case "on": return Start(r, out ok);
                case "off": return Stop();
                case "state": case "": return StateLine();
                case "ghost": return Ghost(r.P(1) ?? r.Get("to"), out ok);
                case "fate": return Fate(r.P(1) ?? r.Get("to"), out ok);
                case "cursor":
                    if (!Need(out ok)) return NotOn();
                    _drv.ShowCursor = (r.P(1) ?? "show") != "hide";
                    return StateLine();
            }
            if (!Need(out ok)) return NotOn();
            float speed = Num(r.Get("speed"), 1f);
            int button = ButtonOf(r.Get("button"));
            Vector2 a, b;
            switch (sub)
            {
                case "move":
                    if (!Point(r, 1, out a)) return Bad(out ok, "stage move <x> <y> [ms=]");
                    _drv.Queue(Step.Move(a, Num(r.Get("ms"), -1f), speed));
                    break;
                case "click":
                    if (Point(r, 1, out a)) _drv.Queue(Step.Move(a, Num(r.Get("ms"), -1f), speed), Step.Wait(Rand(90, 160)));
                    int n = r.Int("n", 1);
                    for (int i = 0; i < n; i++)
                    {
                        if (i > 0) _drv.Queue(Step.Wait(Rand(90, 140)));
                        _drv.Queue(Step.Down(button), Step.Wait(Rand(70, 110)), Step.Up(button));
                    }
                    _drv.Queue(Step.Wait(80));
                    break;
                case "down":
                    _drv.Queue(Step.Down(button), Step.Wait(60));
                    break;
                case "up":
                    _drv.Queue(Step.Up(button), Step.Wait(60));
                    break;
                case "drag":
                    if (!Point(r, 1, out a) || !Point(r, 3, out b)) return Bad(out ok, "stage drag <x1> <y1> <x2> <y2> [ms=]");
                    _drv.Queue(Step.Move(a, -1f, speed), Step.Wait(Rand(100, 160)), Step.Down(button), Step.Wait(120),
                               Step.Move(b, Num(r.Get("ms"), -1f), speed * 0.8f), Step.Wait(Rand(100, 160)), Step.Up(button), Step.Wait(80));
                    break;
                case "wait":
                    _drv.Queue(Step.Wait(Num(r.P(1) ?? r.Get("ms"), 500f)));
                    break;
                default:
                    return Bad(out ok, "stage 后面认 on|off|state|move|click|down|up|drag|wait|cursor show|hide|fate hit|cover|dodge|pass|off");
            }
            return StateLine();
        }

        private static string Start(ConsoleRequest r, out bool ok)
        {
            ok = true;
            if (_go == null)
            {
                _go = new GameObject("nightrun_stage");
                UnityEngine.Object.DontDestroyOnLoad(_go);
                _in = _go.AddComponent<StageInput>();
                _drv = _go.AddComponent<StageDriver>();
                _drv.Build();
                _drv.enabled = false;
            }
            if (!_drv.enabled)
            {
                _oldBg = Application.runInBackground;
                Application.runInBackground = true;
                _drv.enabled = true;
                Vector2 p;
                _in.Pos = Point(r, 1, out p) ? ToUnity(p) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }
            _drv.ShowCursor = r.Get("cursor") != "hide";
            Attach();
            BattleView.DevRedraw();
            ProbeLog.Line("[演出] 开演：换上假鼠标，" + (_module != null ? "输入模块已换" : "还没有 EventSystem，等它出来再换"));
            return StateLine();
        }

        private static string Stop()
        {
            if (_drv == null || !_drv.enabled) return "on=0（本来就没开演）";
            _drv.Clear();
            _in.ReleaseAll();
            _drv.enabled = false;
            Detach();
            Application.runInBackground = _oldBg;
            BattleView.DevRedraw();
            ProbeLog.Line("[演出] 收场：真鼠标恢复");
            return "on=0（收场，真鼠标恢复）";
        }

        private static string Ghost(string to, out bool ok)
        {
            int style;
            ok = int.TryParse((to ?? "").Trim(), out style) && style >= 0 && style <= 3;
            if (ok) BattleView.GhostStyle = style;
            return ok ? "ghost=" + style + "（0 关 1 轻 2 中 3 强）" : "stage ghost 后面认 0|1|2|3";
        }

        private static string Fate(string to, out bool ok)
        {
            ok = true;
            switch ((to ?? "").Trim().ToLowerInvariant())
            {
                case "hit": _fate = ShotOutcome.Hit; break;
                case "cover": _fate = ShotOutcome.Cover; break;
                case "dodge": _fate = ShotOutcome.Dodge; break;
                case "pass": case "miss": _fate = ShotOutcome.Pass; break;
                case "off": case "none": _fate = ShotOutcome.None; break;
                case "": return "fate=" + _fate;
                default: ok = false; return "stage fate 后面认 hit|cover|dodge|pass|off";
            }
            ApplyFate();
            return "fate=" + _fate + "（之后每一发开枪都落在这一档，换房间也一直生效，直到 stage fate off）";
        }


        internal static void ApplyFate()
        {
            Battle b = RunSession.Current;
            if (b != null && b.DevForceFate != _fate) b.DevForceFate = _fate;
        }




        internal static void Attach()
        {
            EventSystem es = EventSystem.current;
            if (es == null) return;
            if (_module != null && _module.gameObject == es.gameObject && _module.enabled) return;
            Detach();
            foreach (BaseInputModule m in es.GetComponents<BaseInputModule>())
                if (m.enabled) { m.enabled = false; _disabled.Add(m); }
            _module = es.gameObject.AddComponent<StageModule>();
            _module.inputOverride = _in;
        }

        private static void Detach()
        {
            if (_module != null) UnityEngine.Object.Destroy(_module);
            _module = null;
            foreach (Behaviour m in _disabled) if (m != null) m.enabled = true;
            _disabled.Clear();
        }



        private static bool Need(out bool ok) { ok = On; return ok; }
        private static string NotOn() { return "没开演：先 stage on"; }
        private static string Bad(out bool ok, string usage) { ok = false; return "写法：" + usage; }

        internal static string StateLine()
        {
            if (!On) return "on=0";
            Vector2 p = ToLayout(_in.Pos);
            return "on=1 busy=" + (_drv.Busy ? 1 : 0) + " left_ms=" + Mathf.RoundToInt(_drv.LeftMs) + " x=" + Mathf.RoundToInt(p.x) + " y=" + Mathf.RoundToInt(p.y)
                + " held=" + (_in.Held[0] ? "L" : "") + (_in.Held[1] ? "R" : "") + " module=" + (_module != null ? 1 : 0) + " fate=" + _fate
                + " cursor=" + (_drv.ShowCursor ? "show" : "hide") + " screen=" + Screen.width + "x" + Screen.height;
        }

        private static bool Point(ConsoleRequest r, int at, out Vector2 p)
        {
            p = Vector2.zero;
            float x, y;
            if (!float.TryParse(r.P(at) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out x)) return false;
            if (!float.TryParse(r.P(at + 1) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out y)) return false;
            p = new Vector2(x, y);
            return true;
        }

        private static float Num(string s, float fallback)
        {
            float v;
            return float.TryParse(s ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static int ButtonOf(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "right": case "r": case "1": return 1;
                case "middle": case "m": case "2": return 2;
                default: return 0;
            }
        }

        private static readonly System.Random _rng = new System.Random(1041);
        private static float Rand(int lo, int hi) { return _rng.Next(lo, hi + 1); }

        internal static Vector2 ToUnity(Vector2 layout) { return new Vector2(layout.x, Screen.height - layout.y); }
        internal static Vector2 ToLayout(Vector2 unity) { return new Vector2(unity.x, Screen.height - unity.y); }

        internal static StageInput Input { get { return _in; } }



        internal struct Step
        {
            public int Kind;
            public Vector2 To;
            public float Ms;
            public float Speed;
            public int Button;

            public static Step Move(Vector2 to, float ms, float speed) { return new Step { Kind = 0, To = to, Ms = ms, Speed = speed <= 0f ? 1f : speed }; }
            public static Step Down(int b) { return new Step { Kind = 1, Button = b }; }
            public static Step Up(int b) { return new Step { Kind = 2, Button = b }; }
            public static Step Wait(float ms) { return new Step { Kind = 3, Ms = ms }; }
        }
    }


    internal sealed class StageInput : BaseInput
    {
        internal Vector2 Pos;
        internal readonly bool[] Held = new bool[3];
        private readonly bool[] _down = new bool[3];
        private readonly bool[] _up = new bool[3];

        internal void Press(int b) { Held[b] = true; _down[b] = true; }
        internal void Release(int b) { Held[b] = false; _up[b] = true; }
        internal void ReleaseAll() { for (int i = 0; i < 3; i++) if (Held[i]) Release(i); }
        internal bool Pending { get { for (int i = 0; i < 3; i++) if (_down[i] || _up[i]) return true; return false; } }


        internal void Consumed() { for (int i = 0; i < 3; i++) { _down[i] = false; _up[i] = false; } }

        public override bool mousePresent { get { return true; } }
        public override Vector2 mousePosition { get { return Pos; } }
        public override Vector2 mouseScrollDelta { get { return Vector2.zero; } }
        public override bool GetMouseButtonDown(int button) { return button >= 0 && button < 3 && _down[button]; }
        public override bool GetMouseButtonUp(int button) { return button >= 0 && button < 3 && _up[button]; }
        public override bool GetMouseButton(int button) { return button >= 0 && button < 3 && Held[button]; }
        public override bool touchSupported { get { return false; } }
        public override int touchCount { get { return 0; } }
        public override float GetAxisRaw(string axisName) { return 0f; }
        public override bool GetButtonDown(string buttonName) { return false; }
    }





    internal sealed class StageModule : StandaloneInputModule
    {
        public override bool IsModuleSupported() { return true; }
        public override bool ShouldActivateModule() { return enabled && gameObject.activeInHierarchy; }
        public override void UpdateModule() { }
        public override void Process()
        {
            try
            {
                SendUpdateEventToSelectedObject();
                ProcessMouseEvent();
            }
            finally
            {
                StageInput si = DevStage.Input;
                if (si != null) si.Consumed();
            }
        }
    }


    internal sealed class StageDriver : MonoBehaviour
    {
        internal bool ShowCursor = true;
        private const int TopOrder = 32767;

        private readonly Queue<DevStage.Step> _q = new Queue<DevStage.Step>();
        private bool _hasCur;
        private DevStage.Step _cur;
        private float _t0;
        private float _dur;
        private Vector2 _from, _ctrl;
        private Canvas _canvas;
        private RectTransform _arrow;
        private float _lastAttach;

        internal bool Busy { get { return _hasCur || _q.Count > 0 || (DevStage.Input != null && DevStage.Input.Pending); } }


        internal float LeftMs
        {
            get
            {
                float ms = _hasCur ? Mathf.Max(0f, (_t0 + _dur - Time.unscaledTime) * 1000f) : 0f;
                Vector2 at = _hasCur && _cur.Kind == 0 ? _cur.To : DevStage.ToLayout(DevStage.Input.Pos);
                foreach (DevStage.Step s in _q)
                {
                    if (s.Kind == 3) ms += s.Ms;
                    else if (s.Kind == 0) { ms += MoveMs(at, s); at = s.To; }
                    else ms += 20f;
                }
                return ms;
            }
        }

        internal void Queue(params DevStage.Step[] steps) { foreach (DevStage.Step s in steps) _q.Enqueue(s); }
        internal void Clear() { _q.Clear(); _hasCur = false; }

        internal void Build()
        {
            var cgo = new GameObject("nightrun_stage_cursor");
            cgo.transform.SetParent(transform, false);
            _canvas = cgo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = TopOrder;
            var ago = new GameObject("arrow");
            ago.transform.SetParent(cgo.transform, false);
            var img = ago.AddComponent<RawImage>();
            img.texture = ArrowTexture();
            img.raycastTarget = false;
            _arrow = (RectTransform)ago.transform;
            _arrow.anchorMin = _arrow.anchorMax = Vector2.zero;
            _arrow.pivot = new Vector2(0f, 1f);
        }

        private void OnEnable() { if (_canvas != null) _canvas.gameObject.SetActive(true); }
        private void OnDisable() { if (_canvas != null) _canvas.gameObject.SetActive(false); }

        private void Update()
        {
            try
            {
                if (Time.unscaledTime - _lastAttach > 0.5f) { _lastAttach = Time.unscaledTime; DevStage.Attach(); }
                DevStage.ApplyFate();
                Advance();
                Draw();
            }
            catch (Exception e) { ProbeLog.Line("!! [演出] 每帧出错：" + e.GetType().Name + ": " + e.Message); }
        }

        private void Advance()
        {
            StageInput si = DevStage.Input;

            if (si.Pending) return;
            for (int guard = 0; guard < 8; guard++)
            {
                if (!_hasCur)
                {
                    if (_q.Count == 0) return;
                    _cur = _q.Dequeue();
                    _hasCur = true;
                    _t0 = Time.unscaledTime;
                    if (_cur.Kind == 0)
                    {
                        _from = DevStage.ToLayout(si.Pos);
                        _dur = MoveMs(_from, _cur) / 1000f;
                        Vector2 d = _cur.To - _from;

                        Vector2 perp = new Vector2(-d.y, d.x).normalized;
                        float bend = d.magnitude * (0.06f + 0.06f * (float)((_from.x * 7 + _from.y * 13) % 10) / 10f);
                        _ctrl = (_from + _cur.To) * 0.5f + perp * (d.x >= 0 ? bend : -bend);
                    }
                    else if (_cur.Kind == 3) _dur = _cur.Ms / 1000f;
                    else _dur = 0f;
                }
                float t = _dur <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - _t0) / _dur);
                switch (_cur.Kind)
                {
                    case 0:
                        float e = t * t * t * (10f + t * (-15f + 6f * t));
                        float u = 1f - e;
                        Vector2 p = u * u * _from + 2f * u * e * _ctrl + e * e * _cur.To;
                        si.Pos = DevStage.ToUnity(p);
                        break;
                    case 1: si.Press(_cur.Button); break;
                    case 2: si.Release(_cur.Button); break;
                }
                if (t < 1f) return;
                _hasCur = false;
                if (si.Pending) return;
            }
        }

        private static float MoveMs(Vector2 from, DevStage.Step s)
        {
            if (s.Ms >= 0f) return s.Ms / s.Speed;

            float dist = (s.To - from).magnitude * 1215f / Mathf.Max(1f, Screen.height);
            return Mathf.Clamp(220f + dist * 0.45f, 250f, 750f) / s.Speed;
        }

        private void Draw()
        {
            if (_arrow == null) return;

            if (_canvas.sortingOrder != TopOrder) _canvas.sortingOrder = TopOrder;
            _arrow.gameObject.SetActive(ShowCursor);
            if (!ShowCursor) return;

            float px = Mathf.Max(1f, Mathf.Round(2f * Screen.height / 1215f));
            float scale = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            _arrow.sizeDelta = new Vector2(ArrowW * px, ArrowH * px) / scale;
            _arrow.anchoredPosition = DevStage.Input.Pos / scale;
        }



        private const int ArrowW = 12, ArrowH = 19;
        private static readonly string[] ArrowRows =
        {
            "B...........",
            "BB..........",
            "BWB.........",
            "BWWB........",
            "BWWWB.......",
            "BWWWWB......",
            "BWWWWWB.....",
            "BWWWWWWB....",
            "BWWWWWWWB...",
            "BWWWWWWWWB..",
            "BWWWWWWWWWB.",
            "BWWWWWWBBBBB",
            "BWWWBWWB....",
            "BWWBBWWB....",
            "BWB..BWWB...",
            "BB...BWWB...",
            "B.....BWWB..",
            "......BWWB..",
            ".......BB...",
        };

        private static Texture2D ArrowTexture()
        {
            var tex = new Texture2D(ArrowW, ArrowH, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < ArrowH; y++)
            {
                string row = ArrowRows[ArrowH - 1 - y];
                for (int x = 0; x < ArrowW; x++)
                {
                    char c = row[x];
                    tex.SetPixel(x, y, c == 'B' ? Color.black : c == 'W' ? Color.white : new Color(0f, 0f, 0f, 0f));
                }
            }
            tex.Apply();
            return tex;
        }
    }





    internal static class StageVanillaInput
    {
        private static bool _hooked;
        private static int _frame = -1;
        private static readonly bool[] _now = new bool[3], _was = new bool[3];

        internal static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            var h = new HarmonyLib.Harmony("nightrun.stage.input");
            DevFakeMouse.Each((what, method) => ProbeLog.Try("演出：假鼠标接原版取值 " + what, () =>
            {
                string hook = what == DevFakeMouse.Read.Position ? nameof(Position) : what == DevFakeMouse.Read.Held ? nameof(Held) : what == DevFakeMouse.Read.Down ? nameof(Down) : nameof(Up);
                h.Patch(method(), postfix: new HarmonyLib.HarmonyMethod(typeof(StageVanillaInput), hook));
            }));
            ProbeLog.Line("[演出] 原版 Input 接上假鼠标（只在演出时生效）");
        }

        private static bool On { get { return DevStage.On && DevStage.Input != null; } }


        private static void Sample()
        {
            if (UnityEngine.Time.frameCount == _frame) return;
            _frame = UnityEngine.Time.frameCount;
            for (int i = 0; i < 3; i++) { _was[i] = _now[i]; _now[i] = DevStage.Input.Held[i]; }
        }

        private static bool Is(int b, int what)
        {
            if (b < 0 || b >= 3) return false;
            Sample();
            return what == 0 ? _now[b] : what == 1 ? _now[b] && !_was[b] : !_now[b] && _was[b];
        }

        private static void Position(ref UnityEngine.Vector3 __result) { if (On) __result = DevStage.Input.Pos; }
        private static void Held(UnityEngine.KeyCode __0, ref bool __result) { if (On && __0 >= UnityEngine.KeyCode.Mouse0 && __0 <= UnityEngine.KeyCode.Mouse6) __result = Is(__0 - UnityEngine.KeyCode.Mouse0, 0); }
        private static void Down(UnityEngine.KeyCode __0, ref bool __result) { if (On && __0 >= UnityEngine.KeyCode.Mouse0 && __0 <= UnityEngine.KeyCode.Mouse6) __result = Is(__0 - UnityEngine.KeyCode.Mouse0, 1); }
        private static void Up(UnityEngine.KeyCode __0, ref bool __result) { if (On && __0 >= UnityEngine.KeyCode.Mouse0 && __0 <= UnityEngine.KeyCode.Mouse6) __result = Is(__0 - UnityEngine.KeyCode.Mouse0, 2); }
    }
}
#endif
