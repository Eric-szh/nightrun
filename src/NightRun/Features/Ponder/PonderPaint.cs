using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    internal sealed class PonderPaint
    {
        internal const float W = 1280f, H = 720f;

        private sealed class Piece { internal RectTransform At; internal CanvasGroup Fade; internal string State; internal bool Used; }

        private readonly RectTransform _root;
        private readonly List<Image> _boxes = new List<Image>();
        private readonly List<TextMeshProUGUI> _texts = new List<TextMeshProUGUI>();
        private readonly Dictionary<string, Piece> _groups = new Dictionary<string, Piece>();
        private int _box, _text, _order;


        internal float Alpha = 1f;

        internal PonderPaint(RectTransform root) { _root = root; }

        internal void Begin()
        {
            _box = _text = _order = 0;
            Alpha = 1f;
            foreach (Piece p in _groups.Values) p.Used = false;
        }

        internal void End()
        {
            for (int i = _box; i < _boxes.Count; i++) Show(_boxes[i].gameObject, false);
            for (int i = _text; i < _texts.Count; i++) Show(_texts[i].gameObject, false);
            foreach (Piece p in _groups.Values) if (!p.Used) Show(p.At.gameObject, false);
        }

        private static void Show(GameObject go, bool on) { if (go.activeSelf != on) go.SetActive(on); }

        private void Next(Transform t)
        {
            Show(t.gameObject, true);
            if (t.GetSiblingIndex() != _order) t.SetSiblingIndex(_order);
            _order++;
        }

        private Color Faded(Color c) { c.a *= Alpha; return c; }

        internal void Box(float x, float y, float w, float h, Color c, Sprite s = null)
        {
            Put(new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), 0f, c, s);
        }

        internal void Box(Rect r, Color c, Sprite s = null) { Box(r.x, r.y, r.width, r.height, c, s); }


        internal void Picture(Rect r, Sprite s, Color c)
        {
            float k = Mathf.Min(r.width / s.rect.width, r.height / s.rect.height), w = s.rect.width * k, h = s.rect.height * k;
            Box(r.center.x - w / 2f, r.center.y - h / 2f, w, h, c, s);
        }

        internal void Frame(Rect r, float thick, Color c)
        {
            Box(r.x, r.y, r.width, thick, c);
            Box(r.x, r.yMax - thick, r.width, thick, c);
            Box(r.x, r.y + thick, thick, r.height - 2f * thick, c);
            Box(r.xMax - thick, r.y + thick, thick, r.height - 2f * thick, c);
        }


        internal void Plate(Rect r, Color fill, Color edge, float thick = 2f) { Box(r, fill); Frame(r, thick, edge); }

        internal void Line(Vector2 a, Vector2 b, float thick, Color c)
        {
            Vector2 d = b - a;
            Put(new Vector2(0f, 0.5f), new Vector2(a.x, -a.y), new Vector2(d.magnitude, thick), -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, c, null);
        }

        private void Put(Vector2 pivot, Vector2 at, Vector2 size, float turn, Color c, Sprite s)
        {
            if (_box == _boxes.Count) _boxes.Add(Ui.Box(_root, 0f, 0f, 1f, 1f, Color.white));
            Image img = _boxes[_box++];
            Next(img.transform);
            RectTransform rt = img.rectTransform;
            rt.pivot = pivot;
            rt.anchoredPosition = at;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, turn);
            img.sprite = s;
            img.color = Faded(c);
        }

        internal void Text(Rect r, float size, TextAlignmentOptions align, Color c, string text, bool wrap = false)
        {
            if (_text == _texts.Count) _texts.Add(Ui.Text(_root, 0f, 0f, 1f, 1f, size, align, c, ""));
            TextMeshProUGUI t = _texts[_text++];
            Next(t.transform);
            t.rectTransform.anchoredPosition = new Vector2(r.x, -r.y);
            t.rectTransform.sizeDelta = r.size;
            t.fontSize = size;
            t.alignment = align;
            t.enableWordWrapping = wrap;
            t.color = Faded(c);
            if (t.text != text) t.text = text;
        }


        internal Vector2 Measure(string text, float size, float maxW)
        {
            if (_texts.Count == 0) _texts.Add(Ui.Text(_root, 0f, 0f, 1f, 1f, size, TextAlignmentOptions.TopLeft, Color.white, ""));
            TextMeshProUGUI t = _texts[0];
            t.fontSize = size;
            t.enableWordWrapping = true;
            return t.GetPreferredValues(text, maxW, 0f);
        }


        internal RectTransform Group(string key, string state, float x, float y, float scale, Action<RectTransform> build)
        {
            Piece p;
            if (!_groups.TryGetValue(key, out p) || p.State != state)
            {
                if (p != null) { p.At.gameObject.SetActive(false); UnityEngine.Object.Destroy(p.At.gameObject); }
                p = new Piece { At = Ui.Rect(_root, key, 0f, 0f, 1f, 1f), State = state };
                p.Fade = p.At.gameObject.AddComponent<CanvasGroup>();
                p.Fade.blocksRaycasts = false;
                _groups[key] = p;
                build(p.At);
            }
            p.Used = true;
            Next(p.At);
            p.At.anchoredPosition = new Vector2(x, -y);
            p.At.localScale = new Vector3(scale, scale, 1f);
            p.Fade.alpha = Alpha;
            return p.At;
        }


        internal Rect Where(RectTransform t) { return Where(t, t.rect); }

        internal Rect Where(RectTransform t, Rect part)
        {
            Vector3 a = _root.InverseTransformPoint(t.TransformPoint(part.min)), b = _root.InverseTransformPoint(t.TransformPoint(part.max));
            return Rect.MinMaxRect(a.x, -b.y, b.x, -a.y);
        }
    }
}
