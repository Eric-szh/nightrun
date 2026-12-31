using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed class PaperBook
    {



        internal const float PaperW = 314f, PaperH = 402f, Left = 40f, Right = 24f;
        internal const float BodyW = PaperW - Left - Right;
        private const string HeaderBlue = "#355271";
        private const float HeaderY = 14f, TitleY = 34f, TabH = 15f, TabGap = 2f, FlowGap = 14f;

        private readonly string _id, _tag;
        private PaperUI _paper;



        public PaperBook(string id, string tag) { _id = id; _tag = tag; }

        public PaperUI Paper { get { return _paper; } }
        public bool IsOpen { get { return _paper != null && _paper.IsAlive && _paper.IsVisible; } }

        public int Page { get { return IsOpen ? _paper.CurrentPage : -1; } }


        public bool Open(Action<PaperUI> fill, int page, string why, bool arrows = false)
        {
            Close();
            if (CustomUIManager.Instance == null || !CustomUIManager.HasLayer(PaperUI.LAYER))
            {
                ProbeLog.Line("!! " + _tag + "：没有纸面那一层（不在店里的场景），不开");
                return false;
            }
            PaperUI p = PaperUI.Create(_id, "notebook_manual", 0f, 0f, NightRunMod.Id);
            p.SetChrome(true, true, arrows, arrows);
            fill(p);
            p.Show();
            ProbeLog.Try(_tag + "：换上原版的图", () => Skin(p));
            int n = p.PageCount;
            int to = Math.Max(0, Math.Min(page, n - 1));
            if (to != p.CurrentPage) p.FlipTo(to);
            _paper = p;
            ProbeLog.Line("[" + _tag + "] 打开（" + why + "），" + n + " 页，翻到第 " + (to + 1) + " 页");
            ProbeLog.Flush();
            return p.IsVisible;
        }

        public void Close()
        {
            PaperUI p = _paper;
            _paper = null;
            if (p != null && p.IsAlive) ProbeLog.Try(_tag + "：关上", p.Close);
        }


        public bool Flip(int i)
        {
            if (_paper == null || !_paper.IsAlive) return false;
            ProbeLog.Try(_tag + "：翻页", () => _paper.FlipTo(i));
            return true;
        }





        internal static GameItem NewItem(string id, string name, string desc, string why, System.Action open)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(id);
            item.name = name;
            item.shortDescription = desc;
            item.EnableTag("DOCUMENT");
            item.SetGameItemType("DOCUMENT");
            item.EnableTag("IMPORTANT_TAG");
            item.EnableTag("GUIDE_PAPER_TAG");
            BookHelper.InitPaperGuide(item);
            item.canActivateSlotItemFunc = (it, inv, slot) => HealthData.CanRead();
            item.mayActivateSlotItemFunc = (it, inv, slot) => HealthData.CanRead();
            item.onActivateSlotItemFunc = (it, inv, slot) => ProbeLog.Try(why, open);
            return item;
        }


        internal static void Heading(PaperUI p, int page, string header, string title)
        {
            p.AddText(0f, HeaderY, PaperW, 18f, header, "header", "header_" + page, "center");

            if (p.Last != null) p.Last.color = HeaderBlue;
            p.AddText(0f, TitleY, PaperW, 18f, title, "title", "title_" + page, "center");
        }


        internal static Rect[] Grid(int count, float y, int perRow)
        {
            int across = Math.Min(count, perRow);
            float tabW = (BodyW - TabGap * (across - 1)) / across;
            var at = new Rect[count];
            for (int j = 0; j < count; j++)
                at[j] = new Rect(Left + (j % perRow) * (tabW + TabGap), y + (j / perRow) * (TabH + TabGap), tabW, TabH);
            return at;
        }





        internal static Rect[] Grouped(PaperUI p, int page, IList<string> labels, IList<string> groups, float y)
        {
            float indent = 0f;
            foreach (string g in groups) indent = Math.Max(indent, WidthOf(g));
            float first = Left + indent + FlowGap;
            var at = new Rect[labels.Count];
            float x = first, ty = y;
            int row = 0;
            for (int j = 0; j < labels.Count; j++)
            {
                float w = WidthOf(labels[j]);
                bool head = j == 0 || groups[j] != groups[j - 1];
                if (j > 0 && (head || x + w > Left + BodyW)) { x = first; ty += TabH + TabGap; }
                if (head)
                {
                    p.AddText(Left, ty, indent, TabH, groups[j], "label", "group_" + page + "_" + row++, "left");
                    SetSize(p, 7f);
                    Middle(p);
                    if (p.Last != null) p.Last.color = HeaderBlue;
                }
                at[j] = new Rect(x, ty, w, TabH);
                x += w + FlowGap;
            }
            return at;
        }

        private static float WidthOf(string s)
        {
            float w = 2f;
            foreach (char ch in s) w += ch >= 0x2E80 ? 7f : 3.8f;
            return w;
        }




        internal static float Tabs(PaperUI p, int page, int current, IList<string> labels, Rect[] at, Action<int> flip)
        {
            float bottom = 0f;
            for (int j = 0; j < labels.Count; j++)
            {
                float x = at[j].x, ty = at[j].y, tabW = at[j].width;
                bottom = Math.Max(bottom, ty + TabH + TabGap);
                if (j == current)
                {


                    p.AddText(x - FlowGap / 2f, ty, tabW + FlowGap, TabH, labels[j], "label", "tab_" + page + "_" + j, "center");
                    SetSize(p, 7f);
                    Middle(p);
                    p.AddLine(x + 2f, ty + TabH, x + tabW - 2f, ty + TabH, 1.5f, "", "none", "tabline_" + page + "_" + j);
                }
                else
                {
                    int to = j;
                    p.AddButton(x, ty, tabW, TabH, labels[j], () => flip(to), "tab_" + page + "_" + j);
                    SetSize(p, 7f);
                }
            }
            return bottom;
        }




        internal static void Fit(PaperUI p, string flow, IList<string> ids)
        {
            CustomUIElement box = p != null ? p.Get(flow) : null;
            RectTransform frame = box != null ? box.Rect : null;
            if (frame == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            foreach (string id in ids)
            {
                CustomUIElement e = p.Get(id);
                TMPro.TMP_Text t = e != null && e.Rect != null ? e.Rect.GetComponent<TMPro.TMP_Text>() : null;
                LayoutElement size = t != null ? e.Rect.GetComponent<LayoutElement>() : null;
                if (size == null) continue;
                t.ForceMeshUpdate();
                int n = t.textInfo.lineCount;
                if (n == 0) continue;
                float h = Mathf.Ceil(t.textInfo.lineInfo[0].ascender - t.textInfo.lineInfo[n - 1].descender);
                size.minHeight = h;
                size.preferredHeight = h;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
        }




        internal static List<int> Breaks(PaperUI p, string flow, IList<string> ids)
        {
            var starts = new List<int> { 0 };
            CustomUIElement box = p != null ? p.Get(flow) : null;
            RectTransform frame = box != null ? box.Rect : null;
            if (frame == null) return starts;
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            var corners = new Vector3[4];
            float top = 0f;
            for (int k = 0; k < ids.Count; k++)
            {
                CustomUIElement e = p.Get(ids[k]);
                if (e == null || e.Rect == null) continue;
                e.Rect.GetWorldCorners(corners);
                float hi = frame.InverseTransformPoint(corners[1]).y, lo = frame.InverseTransformPoint(corners[0]).y;
                if (k == 0) top = hi;
                else if (top - lo > frame.rect.height) { starts.Add(k); top = hi; }
            }
            return starts;
        }







        internal static string Dress(PaperUI p, string buttons, Color ink, out Dictionary<string, Sprite> have)
        {
            have = new Dictionary<string, Sprite>();
            MultiPageUIManager mp = MultiPageUIManager.Instance;
            GameObject book = mp != null ? mp.panel : null;
            if (book != null)
            {
                Image own = book.GetComponent<Image>();
                if (own != null && own.sprite != null) have[own.sprite.name] = own.sprite;
                foreach (Transform t in book.transform)
                {
                    Image im = t.GetComponent<Image>();
                    if (im != null && im.sprite != null && !have.ContainsKey(im.sprite.name)) have[im.sprite.name] = im.sprite;
                }
            }
            var missing = new List<string>();
            CustomUIElement close = p.Get("close"), zoom = p.Get("zoom");
            Put(p.Root != null ? p.Root.GetComponent<Image>() : null, have, "notebook_manual", missing);
            Put(close != null ? close.image : null, have, "paper_buttons_close1", missing);
            Put(zoom != null ? zoom.image : null, have, "paper_buttons_screen_0", missing);


            Nudge(close, -6f, 10f);
            Nudge(zoom, -6f, 10f);
            int n = 0;
            if (p.Root != null)
                foreach (Button b in p.Root.GetComponentsInChildren<Button>(true))
                {
                    if (b.gameObject.name.IndexOf(buttons, StringComparison.Ordinal) < 0) continue;
                    Image im = b.targetGraphic as Image;
                    if (im != null) im.color = new Color(1f, 1f, 1f, 0f);
                    TMPro.TMP_Text label = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                    if (label != null) label.color = ink;
                    n++;
                }
            return "换图：原版指南本上找到 " + have.Count + " 张，" + (missing.Count == 0 ? "纸、关闭、放大都换上了" : "没换上 " + string.Join("、", missing.ToArray())) + "；按钮 " + n + " 个藏了底图";
        }


        private void Skin(PaperUI p)
        {
            Dictionary<string, Sprite> have;
            string said = Dress(p, "tab_", TabInk, out have);
            FrameButtons(p, FramedId);

            CustomUIElement close = p.Get("close"), left = p.Get("flip_left"), right = p.Get("flip_right");
            var missing = new List<string>();
            if (left != null) Put(left.image, have, "paper_buttons_l_1", missing);
            if (right != null) Put(right.image, have, "paper_buttons1", missing);

            float unit = close != null && close.Rect != null ? close.Rect.rect.width / 28f : 0f;
            if (left != null && left.Rect != null) left.Rect.anchoredPosition += new Vector2(-32f * unit, 0f);
            if (right != null && right.Rect != null) right.Rect.anchoredPosition += new Vector2(32f * unit, 0f);
            ProbeLog.Line("[" + _tag + "] " + said + (missing.Count == 0 ? "" : "；箭头没换上 " + string.Join("、", missing.ToArray())));
        }


        internal const string FramedId = "ponder_";


        private static void FrameButtons(PaperUI p, string named)
        {
            if (p.Root == null) return;
            CustomUIElement close = p.Get("close");
            float unit = close != null && close.Rect != null ? close.Rect.rect.width / 28f : 1f;
            foreach (Button b in p.Root.GetComponentsInChildren<Button>(true))
            {
                if (b.gameObject.name.IndexOf(named, StringComparison.Ordinal) < 0) continue;
                Image im = b.targetGraphic as Image;
                if (im == null) continue;
                im.sprite = null;
                im.color = Color.white;
                ColorBlock c = b.colors;
                c.normalColor = c.selectedColor = new Color(PaperDeep.r, PaperDeep.g, PaperDeep.b, 0f);
                c.highlightedColor = PaperDeep;
                c.pressedColor = PaperDeep;
                c.colorMultiplier = 1f;
                b.transition = Selectable.Transition.ColorTint;
                b.colors = c;
                Edge((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, unit));
                Edge((RectTransform)b.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, unit));
                Edge((RectTransform)b.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(unit, 0f));
                Edge((RectTransform)b.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(unit, 0f));
                TMPro.TMP_Text label = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null) label.color = Ink;
            }
        }


        private static void Edge(RectTransform button, Vector2 from, Vector2 to, Vector2 size)
        {
            Image line = Ui.Box(button, 0f, 0f, 0f, 0f, Ink);
            RectTransform rt = line.rectTransform;
            rt.anchorMin = from;
            rt.anchorMax = to;
            rt.pivot = from;
            if (from.x == 1f) rt.pivot = new Vector2(1f, 0f);
            if (from.y == 1f) rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }


        private static void Nudge(CustomUIElement e, float dx, float dy)
        {
            RectTransform rt = e != null ? e.Rect : null;
            if (rt == null || rt.rect.width < 1f) return;
            float k = rt.rect.width / 28f;
            rt.anchoredPosition += new Vector2(dx * k, -dy * k);
        }

        private static void Put(Image im, Dictionary<string, Sprite> have, string name, List<string> missing)
        {
            Sprite s;
            if (im == null || !have.TryGetValue(name, out s)) { missing.Add(name); return; }
            im.sprite = s;
            im.type = Image.Type.Simple;
            im.color = Color.white;
        }


        internal static readonly Color Ink = new Color(0.13f, 0.11f, 0.10f);

        private static readonly Color PaperDeep = new Color32(174, 173, 153, 255);


        private static readonly Color TabInk = new Color(Ink.r, Ink.g, Ink.b, 0.55f);


        private static void Middle(PaperUI p)
        {
            PaperElementData e = p.Last;
            if (e != null) e.valign = "middle";
        }


        internal static void SetSize(PaperUI p, float size)
        {
            PaperElementData e = p.Last;
            if (e != null) e.fontSize = size;
        }
    }
}
