using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{












    internal static class Toast
    {
        private const int MaxShown = 3;
        private const float FontScale = 1.5f;

        private const int SortOrder = 30000;
        private static readonly List<ToastBar> Shown = new List<ToastBar>();


        internal static string DevLast { get; private set; }
        internal static bool DevLastBad { get; private set; }

        internal static float DevLastTextW { get; private set; }
        internal static string DevLastFont { get; private set; }
        internal static int DevShownCount { get { Prune(); return Shown.Count; } }

        internal static readonly List<string> DevRecent = new List<string>();
        internal static bool DevSaw(string part)
        {
            foreach (string s in DevRecent) if (s.Contains(part)) return true;
            return false;
        }
        internal static string DevRecentText { get { return string.Join(" | ", DevRecent.ToArray()); } }

        public static void Info(string text) { Show(text, false); }
        public static void Bad(string text) { Show(text, true); }

        public static void Show(string text, bool bad)
        {
            if (string.IsNullOrEmpty(text)) return;
            DevLast = text;
            DevLastBad = bad;
            bool done = false;
            ProbeLog.Try("弹提示条", () => done = ShowBar(text, bad));
            if (!done)
            {
                Remember(text, bad);
                ProbeLog.Try("退回原版提示条", () => { if (StoreUIManager.Instance != null) StoreUIManager.Instance.Notify(text, bad ? "sec" : "default"); });
            }
        }

        private static void Remember(string text, bool bad)
        {
            ProbeLog.Line("[提示条] " + (bad ? "（红）" : "") + text);
            DevRecent.Add(text);
            if (DevRecent.Count > 16) DevRecent.RemoveAt(0);
        }

        private static void Prune()
        {
            for (int i = Shown.Count - 1; i >= 0; i--)
                if (Shown[i] == null || Shown[i].Gone) Shown.RemoveAt(i);
        }

        private static bool ShowBar(string text, bool bad)
        {
            ReputationUIManager rep = ReputationUIManager.Instance;
            if (rep == null || rep.reputationNotifier == null || rep.reputationNotifierImage == null || rep.reputationNotifierTMP == null) return false;
            if (StoreUIManager.Instance == null || StoreUIManager.Instance.dialogBubbleList == null) return false;
            Canvas root = rep.reputationNotifier.GetComponentInParent<Canvas>(true);
            if (root == null) return false;
            RectTransform host = root.rootCanvas.transform as RectTransform;
            if (host == null) return false;

            Prune();
            foreach (ToastBar s in Shown)
                if (s.Text == text && s.Bad == bad) { s.Again(Hold(bad)); return true; }
            Remember(text, bad);
            while (Shown.Count >= MaxShown) { Shown[0].Leave(); Shown.RemoveAt(0); }

            Sprite sprite = StoreUIManager.Instance.dialogBubbleList.GetSprite(bad ? "secp" : "defaultp");
            ToastBar bar = Build(host, rep, sprite, text, bad);
            bar.Hold = Hold(bad);
            Shown.Add(bar);
            Arrange(host, rep);
            bar.Snap();
            return true;
        }


        private static float Hold(bool bad)
        {
            float t = 5f + (bad ? 1f : 0f);
            if (EmporiumOption.Instance != null && !EmporiumOption.Instance.autoNextDialog) t += 3f;
            return t;
        }

        private static ToastBar Build(RectTransform host, ReputationUIManager rep, Sprite sprite, string text, bool bad)
        {
            Image vImg = rep.reputationNotifierImage;
            TextMeshProUGUI vTmp = rep.reputationNotifierTMP;

            var go = new GameObject("nightrun.toast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(host, false);
            rt.SetAsLastSibling();


            var cv = go.AddComponent<Canvas>();
            cv.overrideSorting = true;
            cv.sortingOrder = SortOrder;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float scale = VanillaScale(host, rep);
            var cg = go.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : vImg.sprite;
            img.type = vImg.type;
            img.pixelsPerUnitMultiplier = vImg.pixelsPerUnitMultiplier;
            img.color = vImg.color;
            img.raycastTarget = false;


            var flashGo = new GameObject("flash", typeof(RectTransform), typeof(Image));
            var frt = (RectTransform)flashGo.transform;
            frt.SetParent(rt, false);
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            var flash = flashGo.GetComponent<Image>();
            flash.sprite = img.sprite;
            flash.type = img.type;
            flash.pixelsPerUnitMultiplier = img.pixelsPerUnitMultiplier;
            flash.color = new Color(1f, 1f, 1f, 0f);
            flash.raycastTarget = false;

            var textGo = new GameObject("text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var trt = (RectTransform)textGo.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            var tmp = textGo.GetComponent<TextMeshProUGUI>();


            TMP_FontAsset font = vTmp.font;
            uint[] missing;
            if (font == null || !font.HasCharacters(text, out missing, true, true))
            {
                Ui.EnsureFont();
                if (Ui.Font != null) font = Ui.Font;
            }
            tmp.font = font;
            if (font == vTmp.font) tmp.fontSharedMaterial = vTmp.fontSharedMaterial;
            tmp.color = vTmp.color;
            tmp.fontStyle = vTmp.fontStyle;
            tmp.fontSize = Mathf.Round(vTmp.fontSize * FontScale);
            tmp.enableAutoSizing = false;
            tmp.enableWordWrapping = false;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.text = text;

            float fs = tmp.fontSize;
            Vector2 pref = tmp.GetPreferredValues(text);
            float padX = Mathf.Round(fs * 0.9f), padY = Mathf.Round(fs * 0.45f);
            float maxW = host.rect.width * 0.8f / scale;
            float w = Mathf.Min(maxW, Mathf.Ceil(pref.x) + padX * 2f);
            if (pref.x + padX * 2f > maxW)
            {
                tmp.enableWordWrapping = true;
                pref = tmp.GetPreferredValues(text, maxW - padX * 2f, 0f);
            }
            float h = Mathf.Ceil(pref.y) + padY * 2f;
            DevLastTextW = pref.x;
            DevLastFont = font != null ? font.name : "空";
            if (NightRunMod.Dev)
                ProbeLog.Line("[提示条·量] 字体 " + (tmp.font != null ? tmp.font.name : "空") + "（原版那条 " + (vTmp.font != null ? vTmp.font.name : "空") + "，原版那条开着 " + rep.reputationNotifier.activeInHierarchy
                    + "）字号 " + fs + "，字宽高 " + pref + "，host " + host.name + " " + host.rect.size + " 开着 " + host.gameObject.activeInHierarchy + "，缩放 " + scale);
            rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            trt.offsetMin = new Vector2(padX, padY);
            trt.offsetMax = new Vector2(-padX, -padY);

            var bar = go.AddComponent<ToastBar>();
            bar.Init(text, bad, rt, cg, flash, scale);
            return bar;
        }


        private static void Arrange(RectTransform host, ReputationUIManager rep)
        {
            const float gap = 6f;
            float y = VanillaBottom(host, rep) - 10f;
            for (int i = Shown.Count - 1; i >= 0; i--)
            {
                ToastBar b = Shown[i];
                float hh = b.Rect.sizeDelta.y * b.Scale;
                float mid = host.rect.width * 0.5f, x = mid, half = b.Rect.sizeDelta.x * b.Scale * 0.5f;

                foreach (PixelWindow w in new[] { LootWindow.Window, CaptureWindow.Window })
                {
                    if (w == null) continue;
                    Vector2? lo = WindowArea.PointIn(b.Rect, w.rectTransform, Vector2.zero);
                    Vector2? hi = WindowArea.PointIn(b.Rect, w.rectTransform, new Vector2(w.rectTransform.rect.width, 0f));
                    if (!lo.HasValue || !hi.HasValue || y - hh >= lo.Value.y || x + half <= lo.Value.x || x - half >= hi.Value.x) continue;
                    x = lo.Value.x - gap - half;
                    if (x < half) x = Mathf.Min(hi.Value.x + gap + half, host.rect.width - half);
                }
                b.Target = new Vector2(x - mid, y - hh * 0.5f);
                y -= hh + gap;
            }
        }


        private static float VanillaScale(RectTransform host, ReputationUIManager rep)
        {
            Transform v = rep.reputationNotifier.transform;
            float k = host.lossyScale.x > 0f ? v.lossyScale.x / host.lossyScale.x : 1f;
            return k > 0.1f && k < 20f ? k : 1f;
        }


        private static float VanillaBottom(RectTransform host, ReputationUIManager rep)
        {
            var vrt = rep.reputationNotifier.transform as RectTransform;
            if (vrt == null) return -host.rect.height * 0.12f;
            var c = new Vector3[4];
            vrt.GetWorldCorners(c);
            float bottom = host.InverseTransformPoint(c[0]).y;
            return bottom - host.rect.height * (1f - host.pivot.y);
        }


        internal static void DevClear()
        {
            foreach (ToastBar b in Shown) if (b != null) Object.Destroy(b.gameObject);
            Shown.Clear();
            DevRecent.Clear();
        }


        internal static string DevShownText()
        {
            Prune();
            var parts = new List<string>();
            for (int i = Shown.Count - 1; i >= 0; i--)
                parts.Add(Shown[i].Text + "（" + (Shown[i].Bad ? "红" : "灰") + "）@" + Shown[i].Target.y.ToString("0"));
            return string.Join("；", parts.ToArray());
        }


        internal static string DevVanillaInfo()
        {
            ReputationUIManager rep = ReputationUIManager.Instance;
            if (rep == null || rep.reputationNotifier == null) return "原版那条没有";
            var vrt = rep.reputationNotifier.transform as RectTransform;
            Canvas root = rep.reputationNotifier.GetComponentInParent<Canvas>(true);
            var host = root != null ? root.rootCanvas.transform as RectTransform : null;
            string s = "父节点 " + (vrt.parent != null ? vrt.parent.name : "无") + "，根画布 " + (root != null ? root.rootCanvas.name + "（排序 " + root.rootCanvas.sortingOrder + "，" + root.rootCanvas.renderMode + "）" : "无")
                + "，根画布大小 " + (host != null ? host.rect.size.ToString() : "?") + "，缩放 " + (host != null ? host.localScale.x.ToString("0.###") : "?")
                + "；原版那条 大小 " + vrt.rect.size + " 锚 " + vrt.anchorMin + "-" + vrt.anchorMax + " 位置 " + vrt.anchoredPosition
                + "，下沿 " + (host != null ? VanillaBottom(host, rep).ToString("0") : "?")
                + "，自己缩放 " + vrt.localScale.x.ToString("0.###") + "，相对根画布 " + (host != null ? VanillaScale(host, rep).ToString("0.###") : "?");
            Image img = rep.reputationNotifierImage;
            if (img != null) s += "；底图 " + (img.sprite != null ? img.sprite.name + " 边 " + img.sprite.border : "无") + "，切法 " + img.type + "，倍数 " + img.pixelsPerUnitMultiplier;
            TextMeshProUGUI t = rep.reputationNotifierTMP;
            if (t != null) s += "；字框 " + t.rectTransform.rect.size + " 缩放 " + t.transform.localScale.x.ToString("0.###") + "；字 " + (t.font != null ? t.font.name : "无") + " 字号 " + t.fontSize + " 色 " + t.color;
            return s;
        }
    }


    internal sealed class ToastBar : MonoBehaviour
    {
        internal string Text;
        internal bool Bad;
        internal RectTransform Rect;
        internal Vector2 Target;
        internal float Hold, Scale = 1f;
        internal bool Gone;

        private CanvasGroup _cg;
        private Image _flash;
        private float _t, _pulse, _leave = -1f;
        private Vector2 _pos;

        private const float In = 0.18f, Out = 0.35f, FlashTime = 0.3f, ShakeTime = 0.36f, RepulseAfter = 1f;

        internal void Init(string text, bool bad, RectTransform rt, CanvasGroup cg, Image flash, float scale)
        {
            Text = text; Bad = bad; Rect = rt; _cg = cg; _flash = flash; Scale = scale;
            _cg.alpha = 0f;
            Rect.localScale = new Vector3(Scale, Scale, 1f);
        }


        internal void Snap()
        {
            _pos = Target + new Vector2(0f, 14f);
            Rect.anchoredPosition = _pos;
        }


        internal void Again(float hold)
        {
            Hold = hold;
            _t = In;
            _leave = -1f;
            if (_pulse > RepulseAfter) _pulse = 0f;
        }

        internal void Leave() { if (_leave < 0f) _leave = 0f; }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            _pulse += dt;
            if (_leave < 0f && _t > In + Hold) _leave = 0f;

            float a = Mathf.Clamp01(_t / In);
            if (_leave >= 0f)
            {
                _leave += dt;
                a = Mathf.Min(a, 1f - Mathf.Clamp01(_leave / Out));
                if (_leave >= Out) { Gone = true; Destroy(gameObject); return; }
            }
            _cg.alpha = a;

            _pos = Vector2.Lerp(_pos, Target, 1f - Mathf.Exp(-dt * 18f));
            Vector2 p = _pos;
            if (Bad && _pulse < ShakeTime)
            {
                float k = 1f - _pulse / ShakeTime;
                p.x += Mathf.Round(Mathf.Sin(_pulse * Mathf.PI * 2f * 3f / ShakeTime) * 7f * k);
            }
            Rect.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));

            float f = _pulse < FlashTime ? 0.45f * (1f - _pulse / FlashTime) : 0f;
            Color c = _flash.color;
            if (c.a != f) { c.a = f; _flash.color = c; }
        }

        private void OnDestroy() { Gone = true; }
    }
}
