using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{








    internal static partial class RouteMap
    {
        private sealed class KeyTarget
        {
            public string Key;
            public Vector2 At;
            public Rect Frame;
            public Action Go;
            public Action<bool> Hover;
        }

        private static readonly List<KeyTarget> _keyTargets = new List<KeyTarget>();
        private static string _keySel;
        private static Route _keyRoute;
        private static RectTransform _selLayer;
        private static float _lastKeyGo = -1f;


        internal static string DevKeySel { get { return _keySel; } }


        internal static string DevKeyTargets
        {
            get
            {
                var keys = new List<string>();
                foreach (KeyTarget t in _keyTargets) keys.Add(t.Key);
                return string.Join(",", keys.ToArray());
            }
        }


        private static void KeysBegin(Route route)
        {
            _keyTargets.Clear();
            _selLayer = null;
            if (_keyRoute != route) { _keySel = null; _keyRoute = route; }
        }

        private static void KeyAdd(string key, Vector2 at, Rect frame, Action go, Action<bool> hover)
        {
            if (go == null) return;
            _keyTargets.Add(new KeyTarget { Key = key, At = at, Frame = frame, Go = go, Hover = hover });
        }


        private static void KeysEnd(RectTransform root, float w, float h)
        {
            _selLayer = Ui.Rect(root, "nightrun_keysel", 0f, 0f, w, h);
            _selLayer.gameObject.AddComponent<RouteKeys>();
            if (_keySel != null && Find(_keySel) == null) _keySel = null;
            DrawSel();
        }

        private static KeyTarget Find(string key)
        {
            foreach (KeyTarget t in _keyTargets) if (t.Key == key) return t;
            return null;
        }


        private static void DrawSel()
        {
            if (_selLayer == null) return;
            for (int i = _selLayer.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_selLayer.GetChild(i).gameObject);
            KeyTarget t = _keySel != null ? Find(_keySel) : null;
            if (t == null) return;
            const float pad = 4f, thick = 4f;
            Rect r = t.Frame;
            Ui.Frame(_selLayer, Even(r.x - pad - thick), Even(r.y - pad - thick), Even(r.width + 2f * (pad + thick)), Even(r.height + 2f * (pad + thick)), thick, Ui.Ring);
        }


        internal static void TickKeys()
        {
            if (_selLayer == null || !RouteView.IsOpen || BattleView.IsOpen || !_selLayer.gameObject.activeInHierarchy) return;
            if (KeyBindHelper.SuppressHotkeys || BattleView.RealInputBlocked || AskQueue.IsOpen || VanillaModalOpen()) return;
            Vector2 dir = Vector2.zero;
            if (Input.GetKeyDown(KeyCode.UpArrow)) dir = new Vector2(0f, -1f);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) dir = new Vector2(0f, 1f);
            else if (Input.GetKeyDown(KeyCode.LeftArrow)) dir = new Vector2(-1f, 0f);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) dir = new Vector2(1f, 0f);
            if (dir != Vector2.zero) { ProbeLog.Try("路线图方向键", () => Step(dir)); return; }
            bool ok = KeyBinds.Down(KeyBinds.Confirm) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
            if (ok) ProbeLog.Try("路线图确认键", KeyGo);
        }


        private static bool VanillaModalOpen()
        {
            bool open = false;
            ProbeLog.Try("看原版确认框开没开", () =>
            {
                GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
                if (g != null && g.panel != null && g.panel.activeInHierarchy) open = true;
            });
            return open;
        }


        private static void Step(Vector2 dir)
        {
            if (_keyTargets.Count == 0) return;
            KeyTarget cur = _keySel != null ? Find(_keySel) : null;
            Vector2 from;
            if (cur != null) from = cur.At;
            else
            {
                Vector2 dot;
                if (DevDotAt(out dot)) from = dot;
                else
                {

                    from = Vector2.zero;
                    foreach (KeyTarget t in _keyTargets) from += t.At;
                    from /= _keyTargets.Count;
                }
            }
            KeyTarget best = null; float bestScore = float.MaxValue;
            foreach (KeyTarget t in _keyTargets)
            {
                if (t == cur) continue;
                Vector2 v = t.At - from;
                float along = Vector2.Dot(v, dir), side = Mathf.Abs(v.x * dir.y - v.y * dir.x);
                if (along <= 4f || side > along * 1.75f) continue;
                float score = v.magnitude + 1.5f * side;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            if (best == null) { ProbeLog.Line("[路线] 方向键 " + DirName(dir) + "：那边没有能去的地方，选中的不变（" + (_keySel ?? "没选") + "）"); return; }
            Select(best);
        }

        private static void Select(KeyTarget t)
        {
            KeyTarget old = _keySel != null ? Find(_keySel) : null;
            if (old != null && old.Hover != null) old.Hover(false);
            _keySel = t.Key;
            DrawSel();
            NightSfx.Hover(_selLayer);
            if (t.Hover != null) t.Hover(true);
            ProbeLog.Line("[路线] 方向键选中 " + t.Key);
        }


        private static void KeyGo()
        {
            KeyTarget t = _keySel != null ? Find(_keySel) : null;
            if (t == null) return;
            float now = Time.unscaledTime;
            if (now - _lastKeyGo < 0.25f) return;
            _lastKeyGo = now;
            if (t.Hover != null) t.Hover(false);
            Action go = t.Go;
            string key = t.Key;
            _keySel = null;
            DrawSel();
            NightSfx.Press(true);
            ProbeLog.Line("[路线] 确认键：去 " + key);
            ModHelper.Delay(NightRunMod.Id, 0.02f, () =>
            {
                ProbeLog.Try("路线图确认键走", go);
                ProbeLog.Flush();
            });
        }

        private static string DirName(Vector2 d) { return d.y < 0f ? "上" : d.y > 0f ? "下" : d.x < 0f ? "左" : "右"; }


        internal static string DevKey(string k)
        {
            switch (k)
            {
                case "上": Step(new Vector2(0f, -1f)); break;
                case "下": Step(new Vector2(0f, 1f)); break;
                case "左": Step(new Vector2(-1f, 0f)); break;
                case "右": Step(new Vector2(1f, 0f)); break;
                case "确认": _lastKeyGo = -1f; KeyGo(); break;
            }
            return _keySel;
        }
    }


    internal sealed class RouteKeys : MonoBehaviour
    {
        private void Update() { RouteMap.TickKeys(); }
    }
}
