using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed class UpgradeGraph
    {
        internal const float CardW = 200f, CardH = 136f, GapX = 36f, IconH = 64f;
        private const float GapY = 20f, LinkW = 4f;


        internal class Node
        {
            public string Key;
            public int Col;
            public float Row;
            public string Material;
            public readonly List<Node> From = new List<Node>();
            internal CustomUIElement Panel, Button, Bar;
            internal CanvasGroup Group;
            internal readonly List<KeyValuePair<Node, Image>> Links = new List<KeyValuePair<Node, Image>>();
        }


        internal struct Card
        {
            public string Text, Tip;
            public int Got, Total;
            public bool Open;
            public bool Clickable;
        }

        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
        private readonly string _windowId, _prefix;
        private readonly Vector2 _size;
        private readonly Action _closed;
        private readonly List<Node> _drawn = new List<Node>();
        private CustomUIWindow _window;
        private int _generation;




        public UpgradeGraph(string windowId, string prefix, int cols, int rows, Action closed)
        {
            _windowId = windowId;
            _prefix = prefix;
            _size = new Vector2(cols * CardW + (cols - 1) * GapX, rows * CardH + (rows - 1) * GapY);
            _closed = closed;
        }

        public bool IsOpen { get { return Shown && _window != null && _window.IsAlive; } }


        public bool Shown { get { return CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(_windowId); } }


        public void Show(string title, string have, IEnumerable<Node> nodes,Action<Node> click, Action<CustomUIBuilder> extra)
        {
            Open(title, b =>
            {
                _drawn.AddRange(nodes);
                b.AddLabel(have, _prefix + "_have");
                b.AddSeparator(null, 0);
                RectTransform graph = GraphArea(b.CurrentContainer, _size);
                foreach (Node n in _drawn)
                {
                    n.Links.Clear();
                    foreach (Node from in n.From) BuildLink(graph, from, n);
                }
                var cards = new CustomUIBuilder(CustomUIManager.Instance, b.Handle, graph);
                foreach (Node n in _drawn) BuildCard(cards, n, click);
                if (extra != null) extra(cards);
            });
        }


        public void ShowPage(string title, Action<CustomUIBuilder> page) { Open(title, page); }

        private void Open(string title, Action<CustomUIBuilder> fill)
        {
            Vector2? at = IsOpen && _window.Rect != null ? _window.Rect.anchoredPosition : (Vector2?)null;
            if (IsOpen) Close();
            int generation = ++_generation;
            CustomUIBuilder b = CustomUIManager.Instance.CreateWindow(_windowId, title, "paper", null, CustomUIManager.Style.Machinery);
            b.SetSize(_size.x + 64f, _size.y + 200f);
            b.SetDraggable(true);
            b.SetCloseOnEscape(true);
            b.OnClose((Action)(() => { if (generation == _generation) _closed(); }));
            _drawn.Clear();
            fill(b);
            _window = b.Show();
            Fit(_window, _size.x);
            if (at.HasValue) _window.SetPosition(at.Value);
            else _window.Center();
        }


        public void Close()
        {
            _generation++;
            CustomUIManager.Instance.CloseWindow(_windowId);
        }


        public void Forget()
        {
            _generation++;
            _drawn.Clear();
        }


        public void Paint(string have, Func<Node, Card> card)
        {
            if (!IsOpen) return;
            CustomUIElement label = _window.Get(_prefix + "_have");
            if (label != null) label.SetText(have);
            var cards = new Dictionary<Node, Card>();
            foreach (Node n in _drawn) cards[n] = card(n);
            foreach (Node n in _drawn)
            {
                Card c = cards[n];
                bool full = c.Got >= c.Total;
                if (n.Group != null) n.Group.alpha = c.Open || full ? 1f : 0.6f;
                if (n.Bar != null) n.Bar.SetProgress(Mathf.Clamp01((float)c.Got / c.Total));
                if (n.Button != null)
                {
                    n.Button.SetText(c.Text);
                    n.Button.SetInteractable(c.Clickable);
                    if (full && n.Button.button != null) n.Button.button.interactable = false;
                }
                if (n.Panel != null) n.Panel.SetTooltip(c.Tip);
                foreach (KeyValuePair<Node, Image> link in n.Links)
                {
                    Card from = cards[link.Key];
                    if (link.Value != null) link.Value.color = from.Got >= from.Total ? MachineryStyle.PROGRESS_FILL : MachineryStyle.RULE;
                }
            }
        }


        internal static string Green(string text) { return "<color=#" + ColorUtility.ToHtmlStringRGB(MachineryStyle.PROGRESS_FILL) + ">" + text + "</color>"; }

#if !NR_RELEASE


        internal Node DevFind(string key)
        {
            foreach (Node n in _drawn) if (n.Key == key) return n;
            return null;
        }

        internal static bool DevClickable(Node n) { return n.Button != null && n.Button.button != null && n.Button.button.interactable; }

        internal Vector2 DevAt { get { return IsOpen && _window.Rect != null ? _window.Rect.anchoredPosition : Vector2.zero; } }
        internal void DevMove(Vector2 at) { if (IsOpen) _window.SetPosition(at); }


        internal bool DevPress(string id)
        {
            CustomUIElement e = IsOpen ? _window.Get(id) : null;
            if (e == null || e.button == null || !e.button.interactable) return false;
            e.button.onClick.Invoke();
            return true;
        }


        internal static bool DevShowTip(Node n, string tip)
        {
            if (n.Panel == null) return false;
            CustomUITooltipTrigger owner = n.Panel.root.GetComponent<CustomUITooltipTrigger>();
            if (owner == null) return false;
            CustomUIManager.Instance.ShowTooltip(tip, owner);
            return true;
        }
#endif




        internal static void BeginCard(CustomUIBuilder b, int col, float row)
        {
            b.BeginPanel(CardW, CardH, TextAnchor.MiddleCenter, 8f, 4f);
            Place(b.CurrentContainer, CellPosition(col, row), new Vector2(CardW, CardH));
        }

        internal static void FixHeight(GameObject go, float h)
        {
            if (go == null) return;
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;
            le.flexibleHeight = 0f;
        }

        private static Vector2 CellPosition(int col, float row) { return new Vector2(col * (CardW + GapX), row * (CardH + GapY)); }

        private static void Place(RectTransform rt, Vector2 topLeft, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            rt.sizeDelta = size;
        }

        private static RectTransform GraphArea(RectTransform parent, Vector2 size)
        {
            var go = new GameObject("graph", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = size.x;
            le.minHeight = le.preferredHeight = size.y;
            le.flexibleWidth = le.flexibleHeight = 0f;
            return (RectTransform)go.transform;
        }


        private static void BuildLink(RectTransform graph, Node from, Node to)
        {
            Vector2 a = CellPosition(from.Col, from.Row) + new Vector2(CardW, CardH * 0.5f);
            Vector2 b = CellPosition(to.Col, to.Row) + new Vector2(0f, CardH * 0.5f);
            if (Mathf.Approximately(a.y, b.y)) { Segment(graph, from, to, a, b); return; }
            float mid = a.x + GapX * 0.5f;
            Segment(graph, from, to, a, new Vector2(mid, a.y));
            Segment(graph, from, to, new Vector2(mid, a.y), new Vector2(mid, b.y));
            Segment(graph, from, to, new Vector2(mid, b.y), b);
        }

        private static void Segment(RectTransform graph, Node from, Node owner, Vector2 a, Vector2 b)
        {
            var go = new GameObject("link", typeof(RectTransform));
            go.transform.SetParent(graph, false);
            float half = LinkW * 0.5f;
            bool across = Mathf.Approximately(a.y, b.y);
            var min = new Vector2(Mathf.Min(a.x, b.x) - (across ? 0f : half), Mathf.Min(a.y, b.y) - half);
            var max = new Vector2(Mathf.Max(a.x, b.x) + (across ? 0f : half), Mathf.Max(a.y, b.y) + half);
            Place((RectTransform)go.transform, min, max - min);
            Image img = go.AddComponent<Image>();
            img.sprite = MachineryStyle.White;
            img.type = Image.Type.Simple;
            img.color = MachineryStyle.RULE;
            img.raycastTarget = false;
            owner.Links.Add(new KeyValuePair<Node, Image>(from, img));
        }

        private void BuildCard(CustomUIBuilder b, Node n, Action<Node> click)
        {
            BeginCard(b, n.Col, n.Row);
            n.Panel = b.Last;
            n.Group = b.CurrentContainer.gameObject.AddComponent<CanvasGroup>();
            b.BeginRow(0f, TextAnchor.MiddleCenter);
            FixHeight(b.CurrentContainer.gameObject, IconH);
            Sprite icon = Icon(n.Material);
            Vector2 isz = icon != null ? icon.rect.size * 2f : new Vector2(IconH, IconH);
            if (icon != null && (isz.x > CardW - 16f || isz.y > IconH)) isz = icon.rect.size;
            b.AddImage(icon, isz.x, isz.y);
            if (b.Last != null)
            {
                if (icon == null) b.Last.SetImageColor(Color.clear);
                b.Last.SetFixedWidth(isz.x);
                FixHeight(b.Last.root, isz.y);
            }
            b.End();
            Node node = n;
            b.AddButton("", () => click(node), _prefix + "_" + n.Key);
            n.Button = b.Last;
            if (n.Button != null)
            {
                n.Button.SetFlexible(1f, -1f);
                if (n.Button.text != null)
                {
                    n.Button.text.fontSizeMax = n.Button.text.fontSize;
                    n.Button.text.fontSizeMin = 9f;
                    n.Button.text.enableAutoSizing = true;
                }
            }
            b.AddProgressBar(0f, _prefix + "_bar_" + n.Key);
            n.Bar = b.Last;
            b.End();
        }


        private static void Fit(CustomUIWindow w, float graphWidth)
        {
            RectTransform content = w != null && w.frame != null ? w.frame.contentRoot : null;
            if (content == null || w.Rect == null) return;
            float padX = w.Rect.rect.width - content.rect.width, padY = w.Rect.rect.height - content.rect.height;
            float width = Mathf.Ceil(graphWidth + padX);
            w.SetSize(width, w.Rect.rect.height);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            w.SetSize(width, Mathf.Ceil(LayoutUtility.GetPreferredHeight(content) + padY));
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        private static Sprite Icon(string material)
        {
            Sprite s;
            if (Icons.TryGetValue(material, out s) && s != null) return s;
            GameItem it = DirectoryMaster.Item(material, true);
            if (it == null) return null;
            s = Looks.ItemIcon(it);
            GraphUtils.DestroyIfUnplaced(it, "nightrun.arm_icon");
            Icons[material] = s;
            return s;
        }
    }
}
