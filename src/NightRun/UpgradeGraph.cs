using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed class UpgradeGraph
    {
        internal const float CardW = 200f, CardH = 136f, GapX = 36f, IconH = 64f;
        private const float LinkW = 4f;

        private const float FramePad = 8f, PlateW = 170f, PlateH = 22f;


        internal class Node
        {
            public string Key;
            public int Col;
            public float Row;
            public UpgradeNeed[] Needs;
            public readonly List<Node> From = new List<Node>();
            public string Fork, ForkText;
            internal GameObject Edge;
            internal CustomUIElement Panel, Button, Bar;
            internal readonly List<CustomUIElement> Counts = new List<CustomUIElement>();
            internal CanvasGroup Group;
            internal readonly List<KeyValuePair<Node, Image>> Links = new List<KeyValuePair<Node, Image>>();
        }


        internal struct Card
        {
            public string Text, Tip;
            public string[] Counts;
            public int Got, Total;
            public bool Open;
            public bool Clickable;
            public bool Passed;
            public bool On, Again;
        }

        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>();
        private const float PairIconW = 52f, CountW = 34f;
        private readonly string _windowId, _prefix;
        private readonly int _cols, _rows;
        private Vector2 _size;
        private float _gapY = 20f, _top;
        private readonly Action _closed;
        private readonly List<Node> _drawn = new List<Node>();
        private CustomUIWindow _window;
        private int _generation;




        public UpgradeGraph(string windowId, string prefix, int cols, int rows, Action closed)
        {
            _windowId = windowId;
            _prefix = prefix;
            _cols = cols;
            _rows = rows;
            _closed = closed;
            Measure(new Node[0]);
        }


        private void Measure(ICollection<Node> nodes)
        {
            float cols = _cols, rows = _rows;
            bool fork = false;
            foreach (Node n in nodes)
            {
                cols = Mathf.Max(cols, n.Col + 1);
                rows = Mathf.Max(rows, n.Row + 1);
                fork |= n.Fork != null;
            }
            _gapY = fork ? FramePad * 2 + PlateH : 20f;
            _top = fork ? FramePad + PlateH * 0.75f : 0f;
            _size = new Vector2(cols * CardW + (cols - 1) * GapX + (fork ? FramePad : 0f), rows * CardH + (rows - 1) * _gapY + (fork ? _top + FramePad : 0f));
        }

        public bool IsOpen { get { return Shown && _window != null && _window.IsAlive; } }


        public bool Shown { get { return CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(_windowId); } }


        public void Show(string title, ICollection<Node> nodes, Action<Node> click, Action<CustomUIBuilder> extra)
        {
            Measure(nodes);
            Names.Clear();
            Open(title, b =>
            {
                _drawn.AddRange(nodes);
                RectTransform graph = GraphArea(b.CurrentContainer, _size);
                foreach (Node n in _drawn)
                {
                    n.Links.Clear();
                    foreach (Node from in n.From) BuildLink(graph, from, n);
                }
                BuildForks(b, graph);
                var cards = new CustomUIBuilder(CustomUIManager.Instance, b.Handle, graph);
                foreach (Node n in _drawn) BuildCard(cards, n, click);
                if (extra != null) extra(cards);
            }, _size);
        }


        public void ShowPage(string title, Action<CustomUIBuilder> page, Vector2 size) { Open(title, page, size); }
        public Vector2 Size { get { return _size; } }

        private void Open(string title, Action<CustomUIBuilder> fill, Vector2 size)
        {
            Vector2? at = IsOpen && _window.Rect != null ? _window.Rect.anchoredPosition : (Vector2?)null;
            if (IsOpen) Close();
            int generation = ++_generation;
            CustomUIBuilder b = CustomUIManager.Instance.CreateWindow(_windowId, title, "paper", null, CustomUIManager.Style.Machinery);
            b.SetSize(size.x + 64f, size.y + 200f);
            b.SetDraggable(true);
            b.SetCloseOnEscape(true);
            b.OnClose((Action)(() => { if (generation == _generation) _closed(); }));
            _drawn.Clear();
            fill(b);
            _window = b.Show();
            Fit(_window, size.x);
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


        public void Paint(Func<Node, Card> card)
        {
            if (!IsOpen) return;
            var cards = new Dictionary<Node, Card>();
            foreach (Node n in _drawn) cards[n] = card(n);
            foreach (Node n in _drawn)
            {
                Card c = cards[n];
                bool full = c.Got >= c.Total;
                if (n.Group != null) n.Group.alpha = full && n.Fork != null && !c.On ? 0.55f : c.Open || full ? 1f : 0.6f;
                if (n.Edge != null) n.Edge.SetActive(c.On);
                if (n.Bar != null) n.Bar.SetProgress(Mathf.Clamp01((float)c.Got / c.Total));
                if (n.Button != null)
                {
                    n.Button.SetText(c.Text);
                    n.Button.SetInteractable(c.Clickable);
                    if (full && !c.Again && n.Button.button != null) n.Button.button.interactable = false;
                }
                for (int i = 0; c.Counts != null && i < n.Counts.Count; i++) n.Counts[i].SetText(c.Counts[i]);
                if (n.Panel != null) Retip(n.Panel, c.Tip);
                foreach (KeyValuePair<Node, Image> link in n.Links)
                {
                    Card from = cards[link.Key];
                    bool lit = from.Got >= from.Total || from.Passed;
                    if (link.Value == null) continue;
                    link.Value.color = lit ? MachineryStyle.PROGRESS_FILL : MachineryStyle.RULE;
                    if (lit && link.Key.Fork != null) link.Value.transform.SetAsLastSibling();
                }
            }
        }


        private static void Retip(CustomUIElement panel, string tip)
        {
            panel.SetTooltip(tip);
            var mine = panel.root.GetComponent<CustomUITooltipTrigger>();
            if (mine != null && ReferenceEquals(TipOwner.GetValue(CustomUIManager.Instance), mine)) CustomUIManager.Instance.ShowTooltip(tip, mine);
        }
        private static readonly System.Reflection.FieldInfo TipOwner = HarmonyLib.AccessTools.Field(typeof(CustomUIManager), "tooltipOwner");


        internal static void ItemImage(CustomUIBuilder b, GameItem item, float maxW)
        {
            Sprite icon = Looks.ItemIcon(item);
            if (icon == null) return;
            Vector2 size = icon.rect.size;
            float k = Mathf.Min(1f, Mathf.Min(IconH / size.y, maxW / size.x));
            b.BeginRow(0f, TextAnchor.MiddleCenter);
            FixHeight(b.CurrentContainer.gameObject, size.y * k);
            b.AddImage(icon, size.x * k, size.y * k);
            if (b.Last != null)
            {
                b.Last.SetFixedWidth(size.x * k);
                FixHeight(b.Last.root, size.y * k);
            }
            b.End();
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




        internal void BeginCard(CustomUIBuilder b, int col, float row)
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

        internal static void FixWidth(GameObject go, float w)
        {
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = w;
            le.flexibleWidth = 0f;
        }

        private Vector2 CellPosition(int col, float row) { return new Vector2(col * (CardW + GapX), _top + row * (CardH + _gapY)); }

        private static void Place(RectTransform rt, Vector2 topLeft, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            rt.sizeDelta = size;
        }

        internal static RectTransform GraphArea(RectTransform parent, Vector2 size)
        {
            var go = new GameObject("graph", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = size.x;
            le.minHeight = le.preferredHeight = size.y;
            le.flexibleWidth = le.flexibleHeight = 0f;
            return (RectTransform)go.transform;
        }


        private void Bounds(Node n, out Vector2 min, out Vector2 max)
        {
            min = max = CellPosition(n.Col, n.Row);
            if (n.Fork != null) foreach (Node x in _drawn) if (x.Fork == n.Fork) { Vector2 at = CellPosition(x.Col, x.Row); min = Vector2.Min(min, at); max = Vector2.Max(max, at); }
            float pad = n.Fork != null ? FramePad : 0f;
            min -= new Vector2(pad, pad);
            max += new Vector2(CardW + pad, CardH + pad);
        }


        private void BuildForks(CustomUIBuilder b, RectTransform graph)
        {
            var done = new HashSet<string>();
            foreach (Node n in _drawn)
            {
                if (n.Fork == null || !done.Add(n.Fork)) continue;
                List<Node> all = _drawn.FindAll(x => x.Fork == n.Fork);
                Vector2 min, max;
                Bounds(n, out min, out max);
                Frame(graph, "fork", min, max - min, 2f, MachineryStyle.LABEL_PLATE);
                Image plate = Box(graph, "fork_plate", new Vector2((min.x + max.x - PlateW) * 0.5f, min.y - PlateH * 0.75f), new Vector2(PlateW, PlateH), MachineryStyle.LABEL_PLATE);
                Write(b, plate.rectTransform, all.Find(x => x.ForkText != null) != null ? all.Find(x => x.ForkText != null).ForkText : Loc.T("nightrun.upgrade.one_of"), MachineryStyle.LABEL_TEXT);
                foreach (Node a in all)
                    if (all.Exists(x => x.Row == a.Row && x.Col == a.Col + 1))
                    {
                        RectTransform or = Area(graph, "fork_or", CellPosition(a.Col, a.Row) + new Vector2(CardW, 0f), new Vector2(GapX, CardH));
                        Write(b, or, Loc.T("nightrun.upgrade.or"), MachineryStyle.BODY_TEXT);
                    }
            }
        }

        internal static RectTransform Area(RectTransform parent, string name, Vector2 at, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, at, size);
            return (RectTransform)go.transform;
        }

        internal static Image Box(RectTransform parent, string name, Vector2 at, Vector2 size, Color color)
        {
            Image img = Area(parent, name, at, size).gameObject.AddComponent<Image>();
            img.sprite = MachineryStyle.White;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }


        internal static GameObject Frame(RectTransform parent, string name, Vector2 at, Vector2 size, float line, Color color)
        {
            RectTransform f = Area(parent, name, at, size);
            f.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Box(f, "t", Vector2.zero, new Vector2(size.x, line), color);
            Box(f, "b", new Vector2(0f, size.y - line), new Vector2(size.x, line), color);
            Box(f, "l", Vector2.zero, new Vector2(line, size.y), color);
            Box(f, "r", new Vector2(size.x - line, 0f), new Vector2(line, size.y), color);
            return f.gameObject;
        }


        internal static void Write(CustomUIBuilder b, RectTransform area, string text, Color color)
        {
            CustomUIElement label = new CustomUIBuilder(CustomUIManager.Instance, b.Handle, area).AddLabel(text).Last;
            Place(label.Rect, Vector2.zero, area.sizeDelta);
            label.SetTextColor(color);
            label.text.alignment = TMPro.TextAlignmentOptions.Center;
            label.text.enableWordWrapping = false;
        }


        private void BuildLink(RectTransform graph, Node from, Node to)
        {

            if (to.Fork != null && _drawn.Find(x => x.Fork == to.Fork && x.From.Contains(from)) != to) return;
            Vector2 min, max;
            Bounds(from, out min, out max);
            var a = new Vector2(max.x, (min.y + max.y) * 0.5f);
            Bounds(to, out min, out max);
            var b = new Vector2(min.x, (min.y + max.y) * 0.5f);
            if (Mathf.Approximately(a.y, b.y)) { Segment(graph, from, to, a, b); return; }
            float mid = a.x + GapX * 0.5f - (from.Fork != null ? FramePad : 0f);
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
            bool pair = n.Needs.Length > 1;
            b.BeginRow(pair ? 3f : 0f, TextAnchor.MiddleCenter);
            FixHeight(b.CurrentContainer.gameObject, IconH);
            n.Counts.Clear();
            for (int i = 0; i < n.Needs.Length; i++)
            {
                AddIcon(b, n.Needs[i].Item, pair ? PairIconW : CardW - 16f);
                if (!pair) continue;
                b.AddLabel("0/" + n.Needs[i].Count, _prefix + "_count_" + n.Key + "_" + i);
                if (b.Last == null) continue;
                b.Last.SetFixedWidth(CountW);
                n.Counts.Add(b.Last);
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
            if (n.Fork != null) n.Edge = Frame(b.CurrentContainer, "on", Vector2.zero, new Vector2(CardW, CardH), 3f, MachineryStyle.PROGRESS_FILL);
            b.End();
        }


        private void AddIcon(CustomUIBuilder b, string item, float maxW)
        {
            Sprite icon = Icon(item);
            Vector2 isz = icon != null ? icon.rect.size * 2f : new Vector2(maxW, IconH);
            if (icon != null && (isz.x > maxW || isz.y > IconH)) isz = icon.rect.size;
            if (isz.x > maxW || isz.y > IconH) isz *= Mathf.Min(maxW / isz.x, IconH / isz.y);
            b.AddImage(icon, isz.x, isz.y);
            if (b.Last == null) return;
            if (icon == null) b.Last.SetImageColor(Color.clear);
            b.Last.SetFixedWidth(isz.x);
            FixHeight(b.Last.root, isz.y);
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


        internal static string NameOf(string item)
        {
            string name;
            if (Names.TryGetValue(item, out name)) return name;
            GameItem it = DirectoryMaster.Item(item, true);
            if (it == null)
            {
                ProbeLog.Line("!! [升级图] 没有这件物品，这张卡升不了：" + item);
                Names[item] = item;
                return item;
            }
            name = DragRules.Name(it);
            GraphUtils.DestroyIfUnplaced(it, "nightrun.arm_icon");
            Names[item] = name;
            return name;
        }
    }
}
