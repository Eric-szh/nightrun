using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{






    internal static class Ui
    {
        public static readonly Color Ink = new Color(0.93f, 0.90f, 0.84f);
        public static readonly Color Dim = new Color(0.62f, 0.58f, 0.55f);




        public static readonly Color Panel = new Color(0.192f, 0.165f, 0.227f);
        public static readonly Color PanelLight = new Color(0.262f, 0.231f, 0.310f);
        public static readonly Color PanelDark = new Color(0.137f, 0.118f, 0.165f);

        public static string Signed(long v) { return v > 0 ? "+" + v : v.ToString(); }
        public static Color GainColor(long v) { return v > 0 ? Good : v < 0 ? Bad : Dim; }
        public static readonly Color Cyan = new Color(0.541f, 0.749f, 0.733f);
        public static readonly Color CyanDim = new Color(0.30f, 0.37f, 0.40f);
        public static readonly Color Accent = new Color(0.86f, 0.52f, 0.30f);
        public static readonly Color Good = new Color(0.36f, 0.72f, 0.44f);
        public static readonly Color Bad = new Color(0.82f, 0.28f, 0.26f);
        public static readonly Color Warn = new Color(0.90f, 0.76f, 0.30f);
        public static readonly Color Off = new Color(0.27f, 0.24f, 0.27f);






        private static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f); }
        public static readonly Color WinBg = C(35, 31, 46);
        public static readonly Color WinEdge = C(30, 27, 33);



        public static readonly Color TitleBar = new Color(0.262f, 0.231f, 0.310f);
        public static readonly Color TitleInk = new Color(0.93f, 0.90f, 0.84f);
        public static readonly Color SecBg = C(42, 34, 53);
        public static readonly Color SecHead = C(58, 51, 67);
        public static readonly Color RowAlt = C(46, 41, 58);

        public static Color Rgb(int v) { return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f); }
        public static readonly Color White = C(225, 222, 230);
        public static readonly Color MapBg = C(41, 35, 52);
        public static readonly Color[] MapStripesFaint = { C(44, 36, 56), C(44, 36, 56), C(44, 36, 56) };
        public static readonly Color MapLine = C(148, 145, 141);
        public static readonly Color Ring = C(213, 210, 184);
        public static readonly Color CardBody = C(32, 30, 36);
        public static readonly Color CardHead = C(41, 39, 45);
        public static readonly Color CardEdge = C(60, 56, 66);
        public static readonly Color Tag = C(216, 213, 189);

        public static readonly Color[] MapStripes = { C(67, 52, 81), C(50, 64, 76), C(72, 52, 66) };





        public static readonly Color Rust = C(155, 74, 61);
        public static readonly Color RustLight = C(204, 119, 85);
        public static readonly Color RustDim = C(98, 58, 52);

        public const float TitleH = 40f;

        public const float WinPad = 8f;

        public const float WinTop = WinPad + TitleH + 6f;
        public const float SecHeadH = 32f;
        public const float RowH = 34f, RowGap = 4f, RowSize = 16f;
        public const float CardHeadH = 26f;

        private static TMP_FontAsset _font;





        public static void Prepare(CustomUIBuilder ui, float width, float height)
        {
            ui.AddLabel(" ", "nr_font");
            ui.AddImage((Sprite)null, width, height, "nr_canvas");
        }





        public static void EnsureFont()
        {
            if (_font != null || CustomUIManager.Instance == null) return;
            const string id = "nightrun_font_probe";
            CustomUIBuilder ui = CustomUIManager.Window(id, " ", "overlay");
            ui.SetSize(60f, 60f);
            Prepare(ui, 1f, 1f);
            ui.SetPosition(new Vector2(-5000f, 0f));
            Canvas(ui.Show());
            CustomUIManager.Instance.CloseWindow(id);
        }

        public static bool HasFont { get { return _font != null; } }

        public static TMP_FontAsset Font { get { return _font; } }

        private static RectTransform _host;
#if !NR_RELEASE

        internal static bool DevNoHost;

        internal static void DevForgetHost() { _host = null; _hostFailLast = null; }

        internal static string DevHostCanvas()
        {
            RectTransform h = Host();
            Canvas c = h != null ? h.GetComponentInParent<Canvas>() : null;
            return c != null ? c.rootCanvas.name + "（排序 " + c.rootCanvas.sortingOrder + "）" : "覆盖层";
        }
#endif












        internal static bool DevOverlayOnly;


        internal static string DevLeftovers()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (RectTransform t in UnityEngine.Object.FindObjectsOfType<RectTransform>())
                if (t.name.StartsWith("nightrun_") && t.Find("design") != null && t.name.IndexOf("toast", System.StringComparison.OrdinalIgnoreCase) < 0) names.Add(t.name);
            return string.Join("、", names.ToArray());
        }

        public static RectTransform Host()
        {
            if (DevOverlayOnly) return null;
            if (_host != null) return _host;



            string why;
            Canvas canvas = Usable(BagCanvas(), out why);
            if (canvas == null)
            {
                string why2;
                canvas = Usable(RenderHandler.current != null ? RenderHandler.current.windowUICanvas : null, out why2);
                if (canvas == null) { HostFail("!! 我们的画面只能留在覆盖层（会盖住原版的确认框）：外出窗口那边 " + why + "；原版窗口画布 " + why2); return null; }
                HostFail("[画布] 外出窗口那边 " + why + "，改用原版窗口画布 " + canvas.name);
            }
            var crt = (RectTransform)canvas.transform;
            float scale = crt.rect.height / 1080f;
            var go = new GameObject("nightrun_host", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(crt, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1920f, 1080f);
            rt.localScale = new Vector3(scale, scale, 1f);
            rt.SetAsFirstSibling();
            ProbeLog.Line("[画布] 我们的画面挂在 " + canvas.name + "（排序 " + canvas.sortingOrder + "），它的大小 " + crt.rect.size + "，缩放 " + scale);
            _host = rt;
            return rt;
        }

        private static string _hostFailLast;

        private static void HostFail(string line)
        {
            if (line == _hostFailLast) return;
            _hostFailLast = line;
            ProbeLog.Line(line);
        }


        private static Canvas BagCanvas()
        {
#if !NR_RELEASE
            if (DevNoHost) return null;
#endif
            PixelWindow bag = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
            RectTransform brt = bag != null ? bag.rectTransform : null;
            Canvas c = brt != null ? brt.GetComponentInParent<Canvas>(true) : null;
            return c != null ? c.rootCanvas : null;
        }


        private static Canvas Usable(Canvas c, out string why)
        {
            if (c == null) { why = "没找到画布"; return null; }
            c = c.rootCanvas;
            var crt = (RectTransform)c.transform;
            if (crt.rect.height < 1f || c.GetComponent<GraphicRaycaster>() == null)
            {
                why = c.name + " 不能用（大小 " + crt.rect.size + "，或者上面没有接鼠标的组件）";
                return null;
            }
            why = "";
            return c;
        }


        public static void Sink(CustomUIWindow window)
        {
            if (window == null || window.root == null) return;
            RectTransform host = Host();
            if (host == null) return;
            window.root.transform.SetParent(host, false);
        }

        public static RectTransform Canvas(CustomUIWindow window)
        {
            if (window == null) return null;
            ProbeLog.Try("窗口挪到原版那一层", () => Sink(window));
            CustomUIElement fontEl = window.Get("nr_font");
            if (fontEl != null)
            {
                if (fontEl.text != null && fontEl.text.font != null) _font = fontEl.text.font;
                fontEl.SetVisible(false);
            }
            CustomUIElement canvas = window.Get("nr_canvas");
            if (canvas == null || canvas.Rect == null) return null;
            if (canvas.image != null)
            {

                canvas.image.sprite = null;
                canvas.image.color = new Color(0f, 0f, 0f, 0f);
            }
            return canvas.Rect;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        public static Image Box(Transform parent, float x, float y, float w, float h, Color color, bool raycast = false)
        {
            Image img = Rect(parent, "box", x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, float x, float y, float w, float h, float size,
            TextAlignmentOptions align, Color color, string text = "")
        {
            TextMeshProUGUI t = Rect(parent, "text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.enableWordWrapping = true;


            t.overflowMode = TextOverflowModes.Overflow;
            t.text = text;
            return t;
        }





        public static Image[] Frame(Transform parent, float x, float y, float w, float h, float thick, Color color)
        {
            return new[]
            {
                Box(parent, x, y, w, thick, color),
                Box(parent, x, y + h - thick, w, thick, color),
                Box(parent, x, y + thick, thick, h - 2f * thick, color),
                Box(parent, x + w - thick, y + thick, thick, h - 2f * thick, color),
            };
        }

        public static UiButton Button(Transform parent, float x, float y, float w, float h, string label, float size, Action onClick)
        {
            Image bg = Box(parent, x, y, w, h, PanelLight, true);
            UiButton b = bg.gameObject.AddComponent<UiButton>();
            b.Bg = bg;
            b.Frame = Frame(bg.transform, 0f, 0f, w, h, 2f, Cyan);
            b.Label = Text(bg.transform, 4f, 0f, w - 8f, h, size, TextAlignmentOptions.Center, Ink, label);
            b.OnClick = onClick;
            b.Apply();
            return b;
        }


        public static void PonderArea(Transform parent, float x, float y, float w, float h, string tag)
        {
            UiButton b = Box(parent, x, y, w, h, new Color(0f, 0f, 0f, 0f), true).gameObject.AddComponent<UiButton>();
            b.Usable = false;
            b.Ponder = () => new[] { tag };
        }


        public static Image[] Pips(Transform parent, float x, float y, int count, float w, float h, float gap)
        {
            var pips = new Image[count];
            for (int i = 0; i < count; i++) pips[i] = Box(parent, x + i * (w + gap), y, w, h, Off);
            return pips;
        }

        public static void SetPips(Image[] pips, int filled, Color on)
        {
            for (int i = 0; i < pips.Length; i++) pips[i].color = i < filled ? on : Off;
        }


        public static Image Line(Transform parent, float x1, float y1, float x2, float y2, float thickness, Color color)
        {
            float dx = x2 - x1, dy = y2 - y1;
            RectTransform rt = Rect(parent, "line", x1, y1, Mathf.Sqrt(dx * dx + dy * dy), thickness);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x1, -y1);
            rt.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }




        public static float TextW(string s, float size)
        {
            float w = 0f;
            if (s == null) return 0f;
            bool tag = false;
            foreach (char c in s)
            {
                if (c == '<') tag = true;
                if (!tag) w += c >= '⺀' ? size * 1.04f : size * 0.58f;
                if (c == '>') tag = false;
            }
            return w;
        }






        public static void Cover(Graphic img)
        {
            img.raycastTarget = true;
            img.gameObject.AddComponent<TreeNodeRender>().enabled = false;
        }


        public static RectTransform TopLayer(string name, out GameObject holder)
        {
            RectTransform drt = Layer(name, out holder), host = Host();
            if (drt == null || host == null) return drt;
            holder.transform.SetParent(host.parent, false);
            holder.transform.SetAsLastSibling();
            drt.localScale = host.localScale;
            return drt;
        }






        public static RectTransform Layer(string name, out GameObject holder)
        {
            holder = null;
            EnsureFont();
            RectTransform layer = Host();
            if (layer == null && CustomUIManager.Instance != null) layer = CustomUIManager.Instance.GetLayerRoot(CustomUIManager.LAYER_OVERLAY);
            if (layer == null) { ProbeLog.Line("!! " + name + " 没拿到可画的层"); return null; }
            holder = new GameObject(name, typeof(RectTransform));
            var hrt = (RectTransform)holder.transform;
            hrt.SetParent(layer, false);
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = hrt.offsetMax = Vector2.zero;
            hrt.SetAsFirstSibling();
            var design = new GameObject("design", typeof(RectTransform));
            var drt = (RectTransform)design.transform;
            drt.SetParent(hrt, false);
            drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(1920f, 1080f);
            return drt;
        }








        public static RectTransform Window(Transform parent, string name, float x, float y, float w, float h, string title)
        {
            RectTransform win = Rect(parent, name, x, y, w, h);
            Image bg = win.gameObject.AddComponent<Image>();
            bg.color = WinBg;
            Cover(bg);
            Box(win, WinPad, WinPad, w - 2f * WinPad, TitleH, TitleBar);
            TextMeshProUGUI t = Text(win, WinPad + 10f, WinPad + 4f, w - 2f * WinPad - 20f, 30f, 16f, TextAlignmentOptions.Left, TitleInk, title);
            t.enableWordWrapping = false;

            Frame(win, 0f, 0f, w, h, 2f, Cyan);
            return win;
        }





        public static float Section(Transform parent, float x, float y, float w, float h, string title, string aside = null)
        {
            Box(parent, x, y, w, h, SecBg);
            Box(parent, x, y, w, SecHeadH, SecHead);

            float pad = aside == null ? 8f : 19f;
            TextMeshProUGUI t = Text(parent, x + pad, y, w - 2f * pad, SecHeadH, 16f, aside == null ? TextAlignmentOptions.Center : TextAlignmentOptions.Left, White, title);
            t.enableWordWrapping = false;
            if (aside != null) Text(parent, x + pad, y, w - 2f * pad, SecHeadH, 14f, TextAlignmentOptions.Right, Dim, aside).enableWordWrapping = false;
            return y + SecHeadH + 8f;
        }


        public static Image RowBg(Transform parent, float x, float y, float w, int i, float h = RowH)
        {
            return Box(parent, x, y, w, h, i % 2 == 0 ? WinBg : RowAlt);
        }







        public static float Row(Transform parent, float x, float y, float w, int i, string name, string value, Color valueColor, float size = RowSize, float h = RowH, float gap = RowGap)
        {
            TextMeshProUGUI n, v;
            return Row(parent, x, y, w, i, name, value, valueColor, out n, out v, size, h, gap);
        }

        public static float Row(Transform parent, float x, float y, float w, int i, string name, string value)
        {
            return Row(parent, x, y, w, i, name, value, White);
        }


        public static float Row(Transform parent, float x, float y, float w, int i, string name, string value, Color valueColor,
            out TextMeshProUGUI nameText, out TextMeshProUGUI valueText, float size = RowSize, float h = RowH, float gap = RowGap)
        {


            const float pad = 12f, gapNV = 12f, minValueSize = 12f;
            string nm = name ?? "", val = value ?? "";
            float rowH = h;
            Image bgImg = RowBg(parent, x, y, w, i, h);
            nameText = Text(parent, x + pad, y, w - 2f * pad, h, size, TextAlignmentOptions.Left, White, nm);
            nameText.enableWordWrapping = false;


            float avail = w - 2f * pad - gapNV;
            float namePref = Mathf.Ceil(nameText.GetPreferredValues(nm, 4000f, 0f).x) + 4f;
            valueText = Text(parent, x, y, 10f, h, size, TextAlignmentOptions.Right, valueColor, val);
            valueText.enableWordWrapping = false;
            float valPref = Mathf.Ceil(valueText.GetPreferredValues(val, 4000f, 0f).x);
            float nw = Mathf.Min(namePref, Mathf.Max(w * 0.5f, avail - valPref));
            nw = Mathf.Min(nw, Mathf.Max(0f, avail - 40f));
            nameText.rectTransform.sizeDelta = new Vector2(nw, h);
            if (namePref > nw + 0.5f)
            {
                nameText.enableWordWrapping = true;
                float nh = WrapH(nameText, nm, nw);
                rowH = Mathf.Max(rowH, nh + 8f);
                nameText.rectTransform.sizeDelta = new Vector2(nw, rowH);
            }
            float availV = Mathf.Max(40f, avail - nw);
            valueText.rectTransform.anchoredPosition = new Vector2(x + w - pad - availV, -y);
            valueText.rectTransform.sizeDelta = new Vector2(availV, rowH);
            float pw = valPref;
            if (pw > availV)
            {
                float vs = Mathf.Max(Mathf.Min(minValueSize, size), Mathf.Floor(size * availV / pw * 2f) / 2f);
                valueText.fontSize = vs;
                if (Mathf.Ceil(valueText.GetPreferredValues(val, 4000f, 0f).x) > availV)
                {
                    valueText.enableWordWrapping = true;
                    float th = Mathf.Ceil(valueText.GetPreferredValues(val, availV, 0f).y);
                    rowH = Mathf.Max(rowH, th + 8f);
                }
            }
            if (rowH > h)
            {

                valueText.rectTransform.sizeDelta = new Vector2(availV, rowH);
                nameText.rectTransform.sizeDelta = new Vector2(nw, rowH);
                bgImg.rectTransform.sizeDelta = new Vector2(w, rowH);
            }
            return y + rowH + gap;
        }






        internal static float WrapH(TextMeshProUGUI t, string text, float w)
        {
            float h = t.GetPreferredValues(text, w, 0f).y;
            if (text.IndexOf("<nobr>", StringComparison.Ordinal) >= 0)
            {
                t.rectTransform.sizeDelta = new Vector2(w, t.rectTransform.sizeDelta.y);
                t.ForceMeshUpdate();
                h = Mathf.Max(h, t.GetRenderedValues(false).y);
            }
            return Mathf.Ceil(h);
        }


        public static float NoteH(string text, float w, float size = 14f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            RectTransform host = Host();
            if (host == null) return Mathf.Ceil(TextW(text, size) / Mathf.Max(1f, w) + 1f) * size * 1.45f + 2f;
            TextMeshProUGUI t = Text(host, -5000f, 0f, w, 20f, size, TextAlignmentOptions.TopLeft, new Color(0f, 0f, 0f, 0f), text);
            float th = WrapH(t, text, w);
            UnityEngine.Object.Destroy(t.gameObject);
            return th + 2f;
        }





        public static RawImage CropPicture(Transform parent, Sprite s, float x, float y, float w, float h, float fullH, float from = -1f)
        {
            if (s == null || s.texture == null || fullH <= 0f) { Box(parent, x, y, w, h, PanelDark); return null; }
            Texture2D tex = s.texture;
            Rect r = s.textureRect;
            float f = Mathf.Clamp01(h / fullH);
            float ch = r.height * f, cy = from < 0f ? r.y + (r.height - ch) / 2f : r.y + r.height * (1f - Mathf.Clamp01(from / fullH)) - ch;
            RawImage img = Rect(parent, "pic_crop", x, y, w, h).gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.uvRect = new Rect(r.x / tex.width, cy / tex.height, r.width / tex.width, ch / tex.height);
            img.raycastTarget = false;
            return img;
        }

        public static float Note(Transform parent, float x, float y, float w, string text, Color color, float size = 14f)
        {
            if (string.IsNullOrEmpty(text)) return y;
            TextMeshProUGUI t = Text(parent, x, y, w, 20f, size, TextAlignmentOptions.TopLeft, color, text);
            float th = WrapH(t, text, w);
            t.rectTransform.sizeDelta = new Vector2(w, th);
            return y + th + 2f;
        }





        public static void Disc(Transform parent, float cx, float cy, float r, Color color, float px = 2f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(r / px));
            for (int j = -n; j < n; j++)
            {
                float yc = j + 0.5f;
                int hw = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, n * n - yc * yc)));
                if (hw <= 0) continue;
                Box(parent, cx - hw * px, cy + j * px, 2f * hw * px, px, color);
            }
        }





        public static void Station(Transform parent, float cx, float cy, float r, Color hole, float holeR = -1f, Color? ring = null, float px = 2f)
        {
            if (holeR < 0f) holeR = Mathf.Round(r * 0.5f / px) * px;
            Disc(parent, cx, cy, r, ring ?? Ring, px);
            if (holeR > 0f) Disc(parent, cx, cy, holeR, hole, px);
        }






        public static float Card(Transform parent, float x, float y, float w, float h, string title, bool selected, bool dim = false,
            float headH = CardHeadH, float size = 15f, float edge = 2f, Color? body = null, Color? head = null, Color? ink = null)
        {
            Box(parent, x, y, w, h, body ?? CardBody);
            Box(parent, x + edge, y + edge, w - 2f * edge, headH - edge, head ?? CardHead);
            TextMeshProUGUI t = Text(parent, x + 4f, y + edge, w - 8f, headH - edge, size, TextAlignmentOptions.Center,
                ink ?? (selected ? Cyan : dim ? Dim : White), title ?? "");
            if (ink.HasValue) t.fontStyle = FontStyles.Bold;
            t.enableWordWrapping = false;
            t.enableAutoSizing = true; t.fontSizeMin = Mathf.Min(10f, size); t.fontSizeMax = size;
            Frame(parent, x, y, w, h, edge, selected ? Cyan : CardEdge);
            return y + headH + 2f;
        }





        public static float Skulls(Transform parent, float x, float y, int level, float size = 22f)
        {
            Sprite sprite = Art.Get("nr_icon_skull");
            if (sprite == null) return 0f;
            float gap = Mathf.Max(1f, Mathf.Round(size / 11f));
            int n = SkullCount(level);
            for (int i = 0; i < n; i++)
            {
                Image img = Box(parent, x + i * (size + gap), y, size, size, i < level ? PixelUi.SkullOn : PixelUi.SkullOff);
                img.sprite = sprite;
            }
            return SkullsWidth(level, size);
        }


        public static int SkullCount(int level) { return Mathf.Max(3, level); }


        public static float SkullsWidth(int level, float size)
        {
            float gap = Mathf.Max(1f, Mathf.Round(size / 11f));
            int n = SkullCount(level);
            return n * size + (n - 1) * gap;
        }
    }





    internal class UiButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Image Bg;
        public TextMeshProUGUI Label;
        public Action OnClick;
        public Action OnRightClick;
        public Func<bool> Refuse;
        public bool Usable = true;
        public bool Primary;

        public Image Icon;
        public Image[] Frame;
        public Action<bool> OnHover;
        public Func<string[]> Ponder;
        internal static UiButton Pointed;
        public string DevName;


        public Color? EdgeOn, EdgeOff, IconOn, IconOff, PrimaryBg;
        public Color? Rest;
        private bool _down;
        private Vector2 _iconHome;
        private bool _iconHomeSet;

        private bool _hover;
        private static float _lastClick = -1f;

        public void Set(string label, bool usable, bool primary)
        {
            if (label != null) Label.text = label;
            Usable = usable;
            Primary = primary;
            Apply();
        }

        public void Apply()
        {
            if (Bg == null) return;

            Color on = IconOn ?? Ui.Cyan, off = IconOff ?? Ui.CyanDim;
            Color c = !Usable ? Ui.PanelDark : Primary ? (PrimaryBg ?? Ui.Cyan) : Ui.Panel;
            if (_down) c = Color.Lerp(c, Color.black, 0.45f);
            else if (_hover) c = Color.Lerp(c, Color.white, 0.18f);
            bool resting = Rest != null && !_down && !_hover;
            Bg.color = resting ? Rest.Value : c;
            if (Frame != null)
                foreach (Image edge in Frame) if (edge != null) edge.color = resting ? Color.clear : !Usable ? (EdgeOff ?? Ui.CyanDim) : (EdgeOn ?? Ui.Cyan);
            if (Icon != null)
            {

                RectTransform rt = Icon.rectTransform;
                if (!_iconHomeSet) { _iconHome = rt.anchoredPosition; _iconHomeSet = true; }
                rt.anchoredPosition = _iconHome + (_down ? new Vector2(0f, -2f) : Vector2.zero);
                Icon.color = !Usable ? off : Primary ? Ui.PanelDark : on;
            }
            Label.color = !Usable ? off : Primary ? Ui.PanelDark : on;
        }

        public void OnPointerClick(PointerEventData eventData)
        {

            if (BattleView.BlockClick("按钮")) return;
            float now = Time.unscaledTime;
            if (now - _lastClick < 0.25f) return;
            _lastClick = now;
            bool right = eventData != null && eventData.button == PointerEventData.InputButton.Right;
            Action a = right ? OnRightClick : OnClick;

            bool closedMenu = false;
            ProbeLog.Try("按钮·收菜单", () => closedMenu = BattleView.CloseMenuForOtherClick(gameObject));
            if (a != null && (Refuse == null || !Refuse())) ProbeLog.Try("按钮", a);
            if (closedMenu) ProbeLog.Try("按钮·收菜单刷新", BattleView.RefreshAfterMenuClose);
            ProbeLog.Flush();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            Pointed = this;
            Apply();
            if (Usable) NightSfx.Hover(transform);
            if (OnHover != null) ProbeLog.Try("按钮悬停", () => OnHover(true));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            _down = false;
            if (Pointed == this) Pointed = null;
            NightSfx.HoverEnd();
            Apply();
            if (OnHover != null) ProbeLog.Try("按钮悬停", () => OnHover(false));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _down = true;
            Apply();

            if (eventData == null || eventData.button == PointerEventData.InputButton.Left || OnRightClick != null) NightSfx.Press(Usable);
        }
        public void OnPointerUp(PointerEventData eventData) { _down = false; Apply(); }
    }
}
