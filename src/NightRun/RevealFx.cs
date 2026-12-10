using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed class RevealFx : MonoBehaviour
    {
        private const float Time_ = 0.15f, Peak = 0.1f;

        internal static int DevPlayed;

        private CanvasGroup _group;
        private bool _ownGroup;
        private Vector3 _pos, _scale, _center;
        private float _start;

        public static void Play(Transform target, CanvasGroup group, bool ownGroup, Vector3 worldCenter)
        {
            if (target == null || target.parent == null) { if (ownGroup && group != null) Destroy(group); return; }
            RevealFx f = target.gameObject.AddComponent<RevealFx>();
            f._group = group;
            f._ownGroup = ownGroup;
            f._pos = target.localPosition;
            f._scale = target.localScale;
            f._center = target.parent.InverseTransformPoint(worldCenter);
            f._start = Time.unscaledTime;
            if (group != null) group.alpha = 0f;
            DevPlayed++;
        }

        private void Update()
        {
            float t = (Time.unscaledTime - _start) / Time_;
            if (t >= 1f) { Destroy(this); return; }
            float k = 1f + Peak * Mathf.Sin(Mathf.PI * t);
            transform.localScale = _scale * k;
            transform.localPosition = _center + (_pos - _center) * k;
            if (_group != null) _group.alpha = t;
        }

        private void OnDestroy()
        {
            transform.localScale = _scale;
            transform.localPosition = _pos;
            if (_group == null) return;
            _group.alpha = 1f;
            if (_ownGroup) Destroy(_group);
        }
    }


    internal sealed class RingFlash : MonoBehaviour
    {
        private const float Life = 0.6f;
        private CanvasGroup _group;
        private float _start;

        public static void Show(RectTransform at, float w, float h)
        {
            var go = new GameObject("nightrun_ring", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(at.parent, false);
            rt.anchorMin = at.anchorMin;
            rt.anchorMax = at.anchorMax;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = at.anchoredPosition;
            rt.sizeDelta = new Vector2(w, h);
            rt.SetAsLastSibling();
            RingFlash f = go.AddComponent<RingFlash>();
            f._group = go.AddComponent<CanvasGroup>();
            f._group.ignoreParentGroups = true;
            f._group.blocksRaycasts = false;
            f._group.interactable = false;
            f._start = Time.unscaledTime;
            var gold = new Color(1f, 0.86f, 0.45f);
            Ui.Box(rt, 0f, 0f, w, 1f, gold);
            Ui.Box(rt, 0f, h - 1f, w, 1f, gold);
            Ui.Box(rt, 0f, 1f, 1f, h - 2f, gold);
            Ui.Box(rt, w - 1f, 1f, 1f, h - 2f, gold);
        }

        private void Update()
        {
            float t = (Time.unscaledTime - _start) / Life;
            if (t >= 1f) { Destroy(gameObject); return; }
            _group.alpha = 1f - t * t;
        }
    }





    internal sealed class SummaryIntro : MonoBehaviour
    {
        private const float Fade = 0.2f, Step = 0.12f;
        private static float _start = -1f;
        private static int _ticked;
        private static bool _done;

        private CanvasGroup _window;
        private List<List<CanvasGroup>> _items;


        public static void Reset() { _start = -1f; _ticked = 0; _done = false; }


        internal static string DevNote { get { return (_done ? "出完" : "在出") + " 嗒 " + _ticked; } }

        public static void Attach(RectTransform window, List<List<CanvasGroup>> items)
        {
            if (_done) return;
            if (_start < 0f) _start = Time.unscaledTime;
            SummaryIntro s = window.gameObject.AddComponent<SummaryIntro>();
            s._window = window.gameObject.AddComponent<CanvasGroup>();
            s._items = items;
            s.Update();
        }

        private void Update()
        {
            float t = Time.unscaledTime - _start;
            _window.alpha = Mathf.Clamp01(t / Fade);
            int shown = Mathf.Clamp(Mathf.FloorToInt((t - Fade) / Step) + 1, 0, _items.Count);
            for (int i = 0; i < _items.Count; i++)
                foreach (CanvasGroup g in _items[i])
                    if (g != null) g.alpha = i < shown ? 1f : 0f;
            if (shown > _ticked) { _ticked = shown; NightSfx.Vanilla("结算一项", "click_vintage"); }
            if (shown >= _items.Count && t >= Fade + _items.Count * Step)
            {
                _done = true;
                NightSfx.Vanilla("结算总计", "PING_SONAR2");
                Destroy(this);
            }
        }
    }
}
