using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{














    internal sealed class LootCover : MonoBehaviour
    {
        private static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f); }

        public static readonly Color Fill = C(48, 46, 54);
        public static readonly Color EdgeIdle = C(88, 86, 96);
        public static readonly Color EdgeOn = C(196, 194, 184);
        public static readonly Color DotIdle = C(78, 76, 86);
        public static readonly Color DotOn = C(214, 212, 200);
        public static readonly Color TextIdle = C(112, 110, 120);

        private readonly List<Image> _edges = new List<Image>();
        private readonly List<Image> _dots = new List<Image>();
        private TextMeshProUGUI _text;
        private float _start = -1f, _dur = 1f;
        private RectTransform _rect;
        private Vector2 _size;
        private readonly List<KeyValuePair<CanvasGroup, bool>> _hidden = new List<KeyValuePair<CanvasGroup, bool>>();


        public static LootCover Attach(GameItem item)
        {
            GameItemElement el = item as GameItemElement;
            RectTransform mid = el != null ? el.rectTransform : null;
            if (mid == null) { ProbeLog.Line("!! [箱子] " + item.identifier + " 没有渲染节点，盖不上载入中"); return null; }
            int g = 16;
            try { if (UISettings.current != null && UISettings.current.gridSize > 0) g = UISettings.current.gridSize; } catch (System.Exception) { }

            GridShape s = null;
            try { s = item.modifiedShape; } catch (System.Exception) { }
            int gw = 1, gh = 1, x0 = 0, y0 = 0;
            if (s != null) { gw = Mathf.Max(1, s.globalWidth); gh = Mathf.Max(1, s.globalHeight); x0 = s.minX; y0 = s.minY; }
            var on = new bool[gw, gh];
            int count = 0;
            for (int i = 0; i < gw; i++)
                for (int j = 0; j < gh; j++)
                {
                    bool o = true;
                    if (s != null) { try { o = s.Get(x0 + i, y0 + j) != 0; } catch (System.Exception) { o = true; } }
                    on[i, j] = o;
                    if (o) count++;
                }
            if (count == 0) for (int i = 0; i < gw; i++) for (int j = 0; j < gh; j++) on[i, j] = true;


            RectTransform parent = mid.parent as RectTransform ?? mid;
            var go = new GameObject("nightrun_loading", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            if (parent == mid) { rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.anchoredPosition = Vector2.zero; }
            else { rt.anchorMin = mid.anchorMin; rt.anchorMax = mid.anchorMax; rt.anchoredPosition = mid.anchoredPosition; }
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(gw * g, gh * g);
            rt.localScale = Vector3.one;
            rt.SetAsLastSibling();
            CanvasGroup own = go.AddComponent<CanvasGroup>();
            own.ignoreParentGroups = true;
            own.blocksRaycasts = false;
            own.interactable = false;
            own.alpha = 1f;

            LootCover c = go.AddComponent<LootCover>();
            c._rect = rt;
            c._size = new Vector2(gw * g, gh * g);
            c.Build(rt, on, gw, gh, g, item);
            c.Hide(el, mid);
            return c;
        }

        private void Build(RectTransform rt, bool[,] on, int gw, int gh, int g, GameItem item)
        {

            for (int i = 0; i < gw; i++)
                for (int j = 0; j < gh; j++)
                {
                    if (!on[i, j]) continue;
                    bool l = i == 0 || !on[i - 1, j], r = i == gw - 1 || !on[i + 1, j];
                    bool t = j == 0 || !on[i, j - 1], b = j == gh - 1 || !on[i, j + 1];
                    float x = i * g + (l ? 1 : 0), y = j * g + (t ? 1 : 0);
                    float w = g - (l ? 1 : 0) - (r ? 1 : 0), h = g - (t ? 1 : 0) - (b ? 1 : 0);
                    Ui.Box(rt, x, y, w, h, Fill);
                    if (t) _edges.Add(Ui.Box(rt, x, y, w, 1f, EdgeIdle));
                    if (b) _edges.Add(Ui.Box(rt, x, y + h - 1f, w, 1f, EdgeIdle));
                    if (l) _edges.Add(Ui.Box(rt, x, y, 1f, h, EdgeIdle));
                    if (r) _edges.Add(Ui.Box(rt, x + w - 1f, y, 1f, h, EdgeIdle));
                }



            int bx = 0, by = 0, bw = 0, bh = 0;
            for (int x0 = 0; x0 < gw; x0++)
                for (int y0 = 0; y0 < gh; y0++)
                    for (int x1 = x0; x1 < gw; x1++)
                        for (int y1 = y0; y1 < gh; y1++)
                        {
                            int area = (x1 - x0 + 1) * (y1 - y0 + 1);
                            if (area <= bw * bh) continue;
                            bool full = true;
                            for (int i = x0; i <= x1 && full; i++)
                                for (int j = y0; j <= y1 && full; j++)
                                    if (!on[i, j]) full = false;
                            if (full) { bx = x0; by = y0; bw = x1 - x0 + 1; bh = y1 - y0 + 1; }
                        }
            if (bw == 0) { bw = gw; bh = gh; }
            bool wide = bw >= 3 && bh >= 2 && Ui.HasFont;
            float cx = bx * g + bw * g / 2f;
            float cy = by * g + bh * g / 2f;

            float dotY = wide ? cy + 2f : cy - 1f;
            for (int k = 0; k < 3; k++) _dots.Add(Ui.Box(rt, Mathf.Round(cx - 5f) + k * 4f, Mathf.Round(dotY), 2f, 2f, DotIdle));
            if (wide)
            {
                _text = Ui.Text(rt, bx * g + 2f, Mathf.Round(cy - 12f), bw * g - 4f, 11f, 8f, TextAlignmentOptions.Center, TextIdle, Rules.Loc.T("nightrun.battle.box_loading"));
                _text.enableWordWrapping = false;
            }
        }


        private void Hide(GameItemElement el, RectTransform mid)
        {
            var roots = new List<Transform>();
            Transform h = el.handler != null ? el.handler.transform : null;
            if (h != null && mid.IsChildOf(h)) roots.Add(h);
            else
            {
                roots.Add(mid);
                Transform bg = el.background != null ? el.background.transform : null;
                if (bg != null && !bg.IsChildOf(mid)) roots.Add(bg);
            }
            foreach (Transform t in roots)
            {
                CanvasGroup g = t.GetComponent<CanvasGroup>();
                bool added = g == null;
                if (added) g = t.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                g.blocksRaycasts = false;
                g.interactable = false;
                _hidden.Add(new KeyValuePair<CanvasGroup, bool>(g, added));
            }
        }


        public void Begin(float start, float dur)
        {
            _start = start;
            _dur = Mathf.Max(0.05f, dur);
        }




        public void Reveal(bool ring)
        {
            Vector3 center = _rect.TransformPoint(new Vector3(_size.x / 2f, -_size.y / 2f, 0f));
            if (ring && ModSettings.FlashFx) ProbeLog.Try("亮圈", () => RingFlash.Show(_rect, _size.x, _size.y));
            var shown = new List<KeyValuePair<CanvasGroup, bool>>(_hidden);
            foreach (KeyValuePair<CanvasGroup, bool> kv in shown)
            {
                CanvasGroup g = kv.Key;
                if (g == null) continue;
                g.blocksRaycasts = true;
                g.interactable = true;
                g.alpha = 1f;
                ProbeLog.Try("揭晓动效", () => RevealFx.Play(g.transform, g, kv.Value, center));
            }
            _hidden.Clear();
            Destroy(gameObject);
        }


        public void Remove()
        {
            foreach (KeyValuePair<CanvasGroup, bool> kv in _hidden)
            {
                CanvasGroup g = kv.Key;
                if (g == null) continue;
                g.alpha = 1f;
                g.blocksRaycasts = true;
                g.interactable = true;
                if (kv.Value) Destroy(g);
            }
            _hidden.Clear();
            Destroy(gameObject);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            bool active = _start >= 0f && now >= _start;
            int lit = active ? (int)((now - _start) / 0.3f) % 4 : 0;
            for (int k = 0; k < _dots.Count; k++) if (_dots[k] != null) _dots[k].color = active && k < lit ? DotOn : DotIdle;
            Color edge = active ? EdgeOn : EdgeIdle;
            foreach (Image e in _edges) if (e != null && e.color != edge) e.color = edge;
            if (_text != null) _text.color = active ? DotOn : TextIdle;
        }
    }
}
