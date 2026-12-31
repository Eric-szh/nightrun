using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{






    internal sealed class DialogBox : ModalBox
    {
        private const float Left = RouteView.LeftX, Width = RouteView.LeftRight - RouteView.LeftX, Bottom = 1068f;
        internal const float PlateH = 31f;
        private const float Pad = 22f, LineSize = 24f, MostTextH = 150f, TextX = 640f;
        private const float LookW = 720f, LookH = 660f;
        private static readonly Color Plate = new Color(0.66f, 0.68f, 0.65f), Reason = new Color(0.84f, 0.47f, 0.38f), Gray = new Color(0.44f, 0.46f, 0.49f);

        private static DialogBox _now;

        public static bool IsOpen { get { return _now != null; } }


        internal static Rect[] Free { get { return _now._free; } }
        private Rect[] _free;

        internal static void Drop() { if (IsOpen) _now.Shut(); }
        protected override void Gone() { _now = null; }


        internal static void Open(DialogDef def, Action<int> picked)
        {

            _now = Raise<DialogBox>("nightrun_dialog", 0f, def.Source + " 的对话框", (box, root) =>
            {
                box._picked = picked;
                box.Build(root, def);
            });
        }

        private Action<int> _picked;
        private Febucci.UI.TypewriterByCharacter _type;
        private readonly List<string> _pages = new List<string>();
        private int _page = -1;
        private GameObject _more, _buttons;
        private readonly List<UiButton> _choices = new List<UiButton>();



        private void Build(RectTransform root, DialogDef d)
        {
            Sprite look = d.Look == null ? null : Look(d.Source, d.Look);
            RectTransform box = Ui.Rect(root, "dialog", Left, 0f, Width, 100f);
            Rect seen = look != null ? Seen(look) : default(Rect);
            float zoom = look != null ? Zoom(seen) : 0f, lookX = Mathf.Max(12f, (TextX - seen.width * zoom) / 2f);
            float x = look != null ? Mathf.Max(TextX, lookX + seen.width * zoom + 8f) : Pad, w = Width - x - Pad;

            TextMeshProUGUI probe = Ui.Text(box, x, 0f, w, 20f, LineSize, TextAlignmentOptions.TopLeft, Ui.Ink);
            float textH = 0f;
            var lines = new List<string>(Array.ConvertAll(d.Lines, t => ModText.Of(d.Source, t)));
            foreach (string line in lines) foreach (string page in Pages(probe, line, w)) { _pages.Add(page); textH = Mathf.Max(textH, Ui.WrapH(probe, Plain(page), w)); }
            Destroy(probe.gameObject);

            string who = d.Who != null ? ModText.Of(d.Source, d.Who) : null;
            float textY = who != null ? 14f + PlateH + Pad : 28f, y = textY + Mathf.Max(75f, textH + 24f);
            _buttons = Ui.Rect(box, "choices", 0f, 0f, Width, 0f).gameObject;
            float gap = d.Choices.Count > 3 ? 10f : 16f;
            for (int i = 0; i < d.Choices.Count; i++) y += Choice(d, i, x, y, w, d.Choices.Count > 3 ? 48f : 62f) + gap;
            float h = Mathf.Ceil(y - gap + 28f);

            float right = look != null ? Left + lookX + seen.width * zoom : Left;
            float head = look != null ? Mathf.Min(Bottom - h, Bottom - 4f - seen.height * zoom) : Bottom - h;
            _free = new[] { Rect.MinMaxRect(right, 0f, Left + Width, Bottom - h), Rect.MinMaxRect(Left, 0f, Left + Width, head) };
            box.sizeDelta = new Vector2(Width, h);
            box.anchoredPosition = new Vector2(Left, h - Bottom);
            Paint(box, Width, h);
            if (look != null)
            {

                Image img = Ui.Box(box, Mathf.Round(lookX - seen.x * zoom), h - 4f - (look.rect.height - seen.y) * zoom, look.rect.width * zoom, look.rect.height * zoom, Color.white);
                img.sprite = look;
            }
            if (who != null) Name(box, who, x, 14f);
            _buttons.transform.SetAsLastSibling();
            _more = More(box, h);
            _type = Typewriter(box, x, textY, w, textH + 8f);
            ProbeLog.Line("[对话框] 弹出 " + d.Source + "：" + (who ?? "（没写谁）") + "，" + _pages.Count + " 页，按钮 " + string.Join("｜", _choices.ConvertAll(b => b.Label.text).ToArray()) + "，高 " + h);
            Turn();
        }


        internal static Sprite Look(string source, string name)
        {
            int at = name.IndexOf(':');
            if (at > 0) { source = name.Substring(0, at); name = name.Substring(at + 1); }
            Sprite s = BattleView.ModIcon(source, name);
            if (s != null) return s;
            if (SpriteDict.Instance.spriteDictionary.TryGetValue(name, out s) && s != null) return s;
            ProbeLog.Line("[对话框] " + source + "：没有叫 " + name + " 的立绘，不画");
            return null;
        }


        internal static Rect Seen(Sprite s)
        {
            Vector2 a = s.vertices[0], b = a;
            foreach (Vector2 v in s.vertices) { a = Vector2.Min(a, v); b = Vector2.Max(b, v); }
            a = a * s.pixelsPerUnit + s.pivot; b = b * s.pixelsPerUnit + s.pivot;
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }


        private float Zoom(Rect seen)
        {
            float px = GetComponentInParent<Canvas>().rootCanvas.scaleFactor, k = Mathf.Min(LookW / seen.width, LookH / seen.height);
            return k * px >= 1f ? Mathf.Floor(k * px) / px : k;
        }

        internal static void Name(RectTransform box, string who, float x, float y)
        {
            TextMeshProUGUI t = Ui.Text(box, x + 16f, y, 10f, PlateH, 18f, TextAlignmentOptions.Left, Ui.PanelDark, who);
            t.enableWordWrapping = false;
            float w = Mathf.Ceil(t.GetPreferredValues(who).x) + 32f;
            Ui.Box(box, x, y + 2f, w, PlateH - 4f, Plate);
            Ui.Box(box, x + 2f, y, w - 4f, PlateH, Plate);
            t.transform.SetAsLastSibling();
        }


        private float Choice(DialogDef d, int i, float x, float y, float w, float least)
        {
            const float size = 21f, small = 19f, inner = 16f, apart = 25f;
            DialogChoice c = d.Choices[i];
            string from = c.Ends ? ModApi.Id : d.Source, text = ModText.Of(from, c.Text), pays = c.Pays != null ? ModText.Of(from, c.Pays) : null, why = c.Broken ? Loc.T("nightrun.run.event_broken") : c.Can || c.Why == null ? null : ModText.Of(from, c.Why);
            UiButton b = Ui.Button(_buttons.transform, x, y, w, least, text, size, () => Pick(i));
            float room = w - 2f * inner, tw = b.Label.GetPreferredValues(text).x, top = 6f;
            TextMeshProUGUI p = pays == null ? null : Ui.Text(b.transform, inner, 0f, room, 10f, small, TextAlignmentOptions.Center, c.Can ? Ui.Ink : Gray, pays);
            float pw = p != null ? p.GetPreferredValues(pays).x : 0f;
            bool beside = p != null && tw + apart + pw <= room;
            var rows = new List<TextMeshProUGUI> { b.Label };
            if (p != null && !beside) rows.Add(p);
            if (why != null) rows.Add(Ui.Text(b.transform, inner, 0f, room, 10f, 18f, TextAlignmentOptions.Center, Reason, why));
            float all = 0f;
            List<float> tall = rows.ConvertAll(t => Ui.WrapH(t, t.text, room));
            foreach (float r in tall) all += r;
            float h = Mathf.Max(least, all + 2f * top), ry = (h - all) / 2f;
            for (int k = 0; k < rows.Count; k++) { Put(rows[k], inner, ry, room, tall[k]); ry += tall[k]; }
            if (beside)
            {
                float start = Mathf.Round((w - tw - apart - pw) / 2f), row = (h - all) / 2f;
                Put(b.Label, start, row, tw + 4f, tall[0]);
                Put(p, start + tw + apart, row, pw + 4f, tall[0]);
            }
            foreach (Image edge in b.Frame) Destroy(edge.gameObject);
            ((RectTransform)b.transform).sizeDelta = new Vector2(w, h);
            b.Frame = Ui.Frame(b.transform, 0f, 0f, w, h, 2f, Ui.Cyan);
            b.IconOff = Gray;
            b.Usable = c.Can;
            b.Apply();
            _choices.Add(b);
            return h;
        }

        private static void Put(TextMeshProUGUI t, float x, float y, float w, float h)
        {
            t.rectTransform.anchoredPosition = new Vector2(x, -y);
            t.rectTransform.sizeDelta = new Vector2(w, h);
        }


        private static GameObject More(RectTransform box, float h)
        {
            RectTransform r = Ui.Rect(box, "more", Width - 44f, h - 32f, 16f, 8f);
            for (int i = 0; i < 4; i++) Ui.Box(r, i * 2f, i * 2f, 16f - i * 4f, 2f, Ui.Cyan);
            return r.gameObject;
        }





        private static Febucci.UI.TypewriterByCharacter Typewriter(RectTransform box, float x, float y, float w, float h)
        {
            RectTransform at = Ui.Rect(box, "line", x, y, w, h);
            GameObject go = Instantiate(DialogUIManager.Instance.clientBubble.typewriter.gameObject, at, false);
            foreach (string loc in new[] { "TMPLocalizer", "LocalizeStringEvent" }) DestroyImmediate(go.GetComponent(loc));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = Ui.Font;
            t.fontSize = LineSize;
            t.enableAutoSizing = false;
            t.enableWordWrapping = true;
            t.overflowMode = TextOverflowModes.Overflow;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.color = Ui.Ink;
            t.margin = Vector4.zero;
            t.raycastTarget = false;
            var tw = go.GetComponent<Febucci.UI.TypewriterByCharacter>();
            tw.onTextShowed = new UnityEvent();
            tw.useTypeWriter = EmporiumOption.Instance.enableTypewriterEffect;
            go.SetActive(true);
            StoreUIManager ui = StoreUIManager.Instance;
            Febucci.UI.TypewriterByCharacter was = ui.clientTypewriter;
            ui.clientTypewriter = tw;
            try { ui.SetTypewriterSpeed(); }
            finally { ui.clientTypewriter = was; }
            return tw;
        }


        internal static void Rehearse()
        {
            GameObject holder;
            RectTransform root = Ui.TopLayer("nightrun_dialog", out holder);
            if (root == null) return;
            Febucci.UI.TypewriterByCharacter tw = Typewriter(root, 0f, 0f, 100f, 100f);
            tw.onCharacterVisible = new Febucci.UI.Core.CharacterEvent();
            tw.ShowText(Loc.T("nightrun.battle.btn_leave"));
            Pages(Ui.Text(root, 0f, 0f, 100f, 20f, LineSize, TextAlignmentOptions.TopLeft, Ui.Ink), Loc.T("nightrun.battle.btn_leave"), 100f);
            DestroyImmediate(holder);
        }



        private static string Plain(string s) { return System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>|\\{[^}]*\\}", ""); }


        private static List<string> Pages(TextMeshProUGUI probe, string text, float w)
        {
            var l = new List<string>();
            string page = "";
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, "[^。！？!?.…]*(?:[。！？!?.…]+[”」』\"')）]*(?:<[^>]*>)*\\s*|$)"))
            {
                if (m.Length == 0) continue;
                if (page.Length > 0 && Ui.WrapH(probe, Plain(page + m.Value), w) > MostTextH) { l.Add(page.Trim()); page = ""; }
                page += m.Value;
            }
            l.Add(page.Trim());
            return l;
        }

        private bool Last { get { return _page == _pages.Count - 1; } }

        private void Turn()
        {
            _page++;
            _type.ShowText(_pages[_page]);
            Ready();
        }


        private void Ready()
        {
            bool typed = !_type.isShowingText;
            if (_buttons.activeSelf != (typed && Last)) _buttons.SetActive(typed && Last);
            if (_more.activeSelf != (typed && !Last)) _more.SetActive(typed && !Last);
        }

        private void Advance()
        {
            if (_type.isShowingText) _type.SkipTypewriter();
            else if (!Last) Turn();
            Ready();
        }



        public override void OnPointerClick(PointerEventData e)
        {
            if (!BattleView.BlockClick("对话框")) ProbeLog.Try("对话框翻页", Advance);
        }

        protected override void Tick() { Ready(); }

        protected override void Keys()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) { Advance(); return; }
            for (int i = 0; i < _choices.Count; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Pick(i); return; }
        }

        private void Pick(int i)
        {
            if (!_buttons.activeSelf || !_choices[i].Usable) return;
            ProbeLog.Line("[对话框] 选了“" + _choices[i].Label.text + "”");
            long perf = PerfMeter.Now();
            Shut();
            ProbeLog.Try("对话框的选项", () => _picked(i));
            AskQueue.Next();
            PerfMeter.Add("选了对话框的一项", perf);
        }
    }
}
