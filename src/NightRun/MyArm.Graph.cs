using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    internal static class MyArmGraph
    {
        private const string WindowId = "nightrun_arm";
        private const float CardW = 200f, CardH = 136f, GapX = 36f, GapY = 20f, IconH = 64f, LinkW = 4f;
        private static readonly string[] Lines = { "repair", "port", "armor", "blade" };


        private sealed class Node
        {
            public string Line;
            public int Col, Row;
            public Node From;
            public CustomUIElement Panel, Button, Bar;
            public CanvasGroup Group;
            public readonly List<Image> Links = new List<Image>();
            public int Level { get { return Col - 1; } }
        }


        private struct State
        {
            public HandPort Port;
            public HandMaterial Mat;
            public bool Armored, Bladed, Damaged;
            public int Cond;
            public int PortLv, ArmorLv, BladeLv;
        }

        private static readonly List<Node> Nodes = new List<Node>();
        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
        private static CustomUIWindow _window;
        private static GameItem _arm, _dragged;
        private static bool _swapPage;
        private static int _generation;

        public static bool IsOpen { get { return CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(WindowId) && _window != null && _window.IsAlive; } }


        public static void Open(GameItem arm, GameItem dragged, bool toggle)
        {
            if (CustomUIManager.Instance == null || !MyArm.Is(arm)) return;
            if (IsOpen && _arm == arm)
            {
                if (toggle) { Close(); return; }
                _dragged = dragged;
                Refresh();
                return;
            }
            Close();
            _arm = arm;
            _dragged = dragged;
            _swapPage = false;
            Build(null);
            MyArm.Sound("open_machine");
            ProbeLog.Line("[义体左臂] 升级图开了：" + Summary());
        }

        private static void Build(Vector2? at)
        {
            var size = new Vector2(5 * CardW + 4 * GapX, 3 * CardH + 2 * GapY);
            int generation = ++_generation;
            CustomUIBuilder b = CustomUIManager.Instance.CreateWindow(WindowId, Loc.T("nightrun.arm.title"), "paper", null, CustomUIManager.Style.Machinery);
            b.SetSize(size.x + 64f, size.y + 200f);
            b.SetDraggable(true);
            b.SetCloseOnEscape(true);
            b.OnClose((Action)(() => { if (generation == _generation) OnClosed(); }));
            Nodes.Clear();
            if (_swapPage) BuildSwapPage(b, size);
            else
            {
                BuildNodes();
                b.AddLabel(HaveText(), "nra_have");
                b.AddSeparator(null, 0);
                RectTransform graph = GraphArea(b.CurrentContainer, size);
                foreach (Node n in Nodes) if (n.From != null) BuildLink(graph, n);
                var cards = new CustomUIBuilder(CustomUIManager.Instance, b.Handle, graph);
                foreach (Node n in Nodes) BuildCard(cards, n);
                BuildSwapCard(cards);
            }
            _window = b.Show();
            Fit(_window, size.x);
            if (at.HasValue) _window.SetPosition(at.Value);
            else _window.Center();
            if (!_swapPage) Refresh();
        }


        private static void Turn(bool swapPage)
        {
            Vector2? at = IsOpen && _window.Rect != null ? _window.Rect.anchoredPosition : (Vector2?)null;
            if (IsOpen) Drop();
            _swapPage = swapPage;
            Build(at);
        }



        private static List<GameItem> Others()
        {
            var list = new List<GameItem>();
            foreach (GameItem it in MyArm.Everything())
                if (it != null && it != _arm && GameBridge.IsHand(it) && !MyArm.Is(it) && it.parentInventory != null && GeneralHelper.IsItemOwned(it) && !list.Contains(it)) list.Add(it);
            return list;
        }


        private static void BuildSwapCard(CustomUIBuilder b)
        {
            int n = Others().Count;
            Vector2 at = new Vector2(0f, 2 * (CardH + GapY));
            b.BeginPanel(CardW, CardH, TextAnchor.MiddleCenter, 8f, 4f);
            Place(b.CurrentContainer, at, new Vector2(CardW, CardH));
            b.AddLabel(n > 0 ? Loc.T("nightrun.arm.swap_current", MaterialOf(_arm)) : Loc.T("nightrun.arm.swap_none"), "nra_swap_title");
            HandImage(b, _arm);
            b.AddButton(n > 0 ? Loc.T("nightrun.arm.swap_open", n) : Loc.T("nightrun.arm.swap"), () => ProbeLog.Try("义体左臂：换手页", () => Turn(true)), "nra_swap");
            CustomUIElement button = b.Last;
            if (button != null)
            {
                button.SetFlexible(1f, -1f);
                button.SetInteractable(n > 0);
            }
            b.End();
        }

        private static void HandImage(CustomUIBuilder b, GameItem hand)
        {
            Sprite icon = Looks.ItemIcon(hand);
            if (icon == null) return;
            Vector2 size = icon.rect.size;
            float k = Mathf.Min(1f, IconH / size.y);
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

        private static void BuildSwapPage(CustomUIBuilder b, Vector2 size)
        {
            b.BeginRow(8f, TextAnchor.MiddleLeft);
            b.AddLabel(Loc.T("nightrun.arm.swap_head"), "nra_swap_head");
            b.AddFlexibleSpace();
            b.AddButton(Loc.T("nightrun.arm.swap_back"), () => ProbeLog.Try("义体左臂：回升级图", () => Turn(false)), "nra_back");
            b.End();
            b.AddSeparator(null, 0);
            var hands = new List<GameItem> { _arm };
            hands.AddRange(Others());
            const int perRow = 4;
            for (int i = 0; i < hands.Count; i += perRow)
            {
                b.BeginRow(GapX, TextAnchor.UpperCenter);
                for (int j = i; j < i + perRow && j < hands.Count; j++) HandCard(b, hands[j], j);
                b.End();
            }
            b.AddLabel(Loc.T("nightrun.arm.swap_note"), "nra_swap_note");
        }

        private static void HandCard(CustomUIBuilder b, GameItem hand, int index)
        {
            bool mine = hand == _arm;
            b.BeginPanel(240f, -1f, TextAnchor.UpperCenter, 12f, 4f);
            b.AddLabel(Loc.T(mine ? "nightrun.arm.swap_equipped" : "nightrun.arm.swap_store", MaterialOf(hand)), "nra_hand_title" + index);
            HandImage(b, hand);
            int i = 0;
            foreach (string line in HandLines(hand)) b.AddLabel(line, "nra_hand" + index + "_" + (i++));
            if (!mine)
            {
                GameItem next = hand;
                b.AddButton(Loc.T("nightrun.arm.swap"), () => ProbeLog.Try("义体左臂：换手", () =>
                {
                    GameItem old = _arm;
                    if (!MyArm.Swap(next, old)) return;
                    _arm = next;
                    _dragged = null;
                    Turn(false);
                    ProbeLog.Flush();
                }), "nra_swap" + index);
                if (b.Last != null) b.Last.SetFlexible(1f, -1f);
            }
            b.End();
        }

        private static string MaterialOf(GameItem hand)
        {
            string m = MyArm.Str(hand, "HAND_MATERIAL");
            return Loc.T(m == "CARBON_COMPOSITE" ? "nightrun.arm.mat_carbon" : m == "GOLD_PLATED" ? "nightrun.arm.mat_gold" : "nightrun.arm.mat_aluminum");
        }


        private static List<string> HandLines(GameItem hand)
        {
            RulesConfig c = RunSession.Config;
            State s = Read(hand);
            var list = new List<string>();
            int repair = s.Cond == 2 ? 2 * c.ArmRepairCost : s.Cond * c.ArmRepairCost + MyArm.Level(hand, MyArm.ProgressTag("repair"));
            string cond = s.Cond == 2 ? "" : Loc.T(s.Cond == 0 ? "nightrun.arm.cond_damage" : "nightrun.arm.cond_wear") + " ";
            list.Add(Loc.T("nightrun.arm.hand_repair", cond + repair + "/" + 2 * c.ArmRepairCost));
            foreach (string line in new[] { "port", "armor", "blade" })
            {
                int pg = MyArm.Level(hand, MyArm.ProgressTag(line)), lv = Lv(s, line);
                string text;
                if (!BaseDone(s, line))
                {
                    if (line != "port") text = pg + "/" + c.ArmAddonCost;
                    else
                    {
                        int stage = Stage(s.Port);
                        string port = stage == 0 ? Loc.T("nightrun.arm.port_unknown") : stage == 1 ? "EMG" : "EMG+";
                        text = port + " " + (stage * c.ArmPortCost + pg) + "/" + (2 * c.ArmPortCost + c.ArmNeuralCost);
                    }
                }
                else
                {
                    text = Loc.T(line == "port" ? "nightrun.arm.hand_neural" : "nightrun.arm.hand_addon");
                    if (lv > 0) text += "　" + Loc.T("nightrun.arm.hand_lv", Roman(lv));
                    if (lv < c.ArmLevelCost.Length && pg > 0) text += "　" + Loc.T("nightrun.arm.hand_lv", Roman(lv + 1)) + " " + pg + "/" + c.ArmLevelCost[lv];
                }
                list.Add(Loc.T("nightrun.arm.hand_" + line, text));
            }
            return list;
        }

        private static string Roman(int level) { return level == 1 ? "I" : level == 2 ? "II" : "III"; }

        public static void Close()
        {
            if (CustomUIManager.Instance == null || _arm == null) return;

            if (!CustomUIManager.Instance.IsOpen(WindowId)) _arm = null;
            OnClosed();
            Drop();
        }

        private static void Drop()
        {
            _generation++;
            CustomUIManager.Instance.CloseWindow(WindowId);
        }

        private static void OnClosed()
        {
            _generation++;
            if (_arm != null) MyArm.Sound("close_machine");
            _arm = null;
            _dragged = null;
            Nodes.Clear();
        }



        private static void BuildNodes()
        {
            Nodes.Clear();
            var repair = new Node { Line = "repair", Col = 0, Row = 1 };
            Nodes.Add(repair);
            for (int row = 0; row < 3; row++)
            {
                Node prev = repair;
                for (int col = 1; col <= 4; col++)
                {
                    var n = new Node { Line = Lines[row + 1], Col = col, Row = row, From = prev };
                    Nodes.Add(n);
                    prev = n;
                }
            }
        }

        private static Vector2 CellPosition(Node n) { return new Vector2(n.Col * (CardW + GapX), n.Row * (CardH + GapY)); }

        private static void Place(RectTransform rt, Vector2 topLeft, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            rt.sizeDelta = size;
        }

        private static void FixHeight(GameObject go, float h)
        {
            if (go == null) return;
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;
            le.flexibleHeight = 0f;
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


        private static void BuildLink(RectTransform graph, Node to)
        {
            Vector2 a = CellPosition(to.From) + new Vector2(CardW, CardH * 0.5f);
            Vector2 b = CellPosition(to) + new Vector2(0f, CardH * 0.5f);
            if (Mathf.Approximately(a.y, b.y)) { Segment(graph, to, a, b); return; }
            float mid = a.x + GapX * 0.5f;
            Segment(graph, to, a, new Vector2(mid, a.y));
            Segment(graph, to, new Vector2(mid, a.y), new Vector2(mid, b.y));
            Segment(graph, to, new Vector2(mid, b.y), b);
        }

        private static void Segment(RectTransform graph, Node owner, Vector2 a, Vector2 b)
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
            owner.Links.Add(img);
        }

        private static void BuildCard(CustomUIBuilder b, Node n)
        {
            b.BeginPanel(CardW, CardH, TextAnchor.MiddleCenter, 8f, 4f);
            n.Panel = b.Last;
            Place(b.CurrentContainer, CellPosition(n), new Vector2(CardW, CardH));
            n.Group = b.CurrentContainer.gameObject.AddComponent<CanvasGroup>();
            b.BeginRow(0f, TextAnchor.MiddleCenter);
            FixHeight(b.CurrentContainer.gameObject, IconH);
            Sprite icon = Icon(Material(n));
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
            b.AddButton("", () => OnClick(node), "nra_" + Key(n));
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
            b.AddProgressBar(0f, "nra_bar_" + Key(n));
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



        private static void OnClick(Node n)
        {
            ProbeLog.Try("义体左臂升级", () =>
            {
                if (!MyArm.Is(_arm)) { Close(); return; }
                State s = Read(_arm);
                if (Full(s, n) || !Available(s, n)) return;
                if (MyArm.Feed(_arm, _dragged, n.Line)) Refresh();
            });
            ProbeLog.Flush();
        }

        public static void Refresh()
        {
            if (!IsOpen) return;
            if (!MyArm.Is(_arm)) { Close(); return; }
            if (_swapPage) { Turn(true); return; }
            State s = Read(_arm);
            CustomUIElement have = _window.Get("nra_have");
            if (have != null) have.SetText(HaveText());
            foreach (Node n in Nodes)
            {
                int total = Total(n), got = Have(s, n);
                bool full = got >= total, open = Available(s, n);
                if (n.Group != null) n.Group.alpha = open || full ? 1f : 0.6f;
                if (n.Bar != null) n.Bar.SetProgress(Mathf.Clamp01((float)got / total));
                if (n.Button != null)
                {
                    n.Button.SetText(Loc.T("nightrun.arm.menu_step", Name(n), got, total));
                    n.Button.SetInteractable(full || open && MyArm.Owned(Material(n)) > 0);
                    if (full && n.Button.button != null) n.Button.button.interactable = false;
                }
                if (n.Panel != null) n.Panel.SetTooltip(Tooltip(s, n));
                if (n.From != null)
                {
                    Color c = Full(s, n.From) ? MachineryStyle.PROGRESS_FILL : MachineryStyle.RULE;
                    foreach (Image img in n.Links) if (img != null) img.color = c;
                }
            }
        }

        private static string HaveText() { return Loc.T("nightrun.arm.graph_have", MyArm.Owned(MyArm.Common), MyArm.Owned(MyArm.Rare), MyArm.Owned(MyArm.Hyper)); }

#if !NR_RELEASE



        internal static string DevState()
        {
            if (!IsOpen) return "没开";
            if (_swapPage) return "换手页";
            State s = Read(_arm);
            var parts = new List<string>();
            foreach (Node n in Nodes)
                parts.Add(Key(n) + " " + Have(s, n) + "/" + Total(n) + (Available(s, n) ? "" : "锁")
                    + (n.Button != null && n.Button.button != null && n.Button.button.interactable ? "+" : ""));
            return string.Join("、", parts.ToArray());
        }

        internal static Vector2 DevAt { get { return IsOpen && _window.Rect != null ? _window.Rect.anchoredPosition : Vector2.zero; } }
        internal static void DevMove(Vector2 at) { if (IsOpen) _window.SetPosition(at); }


        internal static bool DevPress(string id)
        {
            CustomUIElement e = IsOpen ? _window.Get(id) : null;
            if (e == null || e.button == null || !e.button.interactable) return false;
            e.button.onClick.Invoke();
            return true;
        }

        internal static string DevTip(string key)
        {
            foreach (Node n in Nodes) if (Key(n) == key) return Tooltip(Read(_arm), n);
            return null;
        }


        internal static bool DevShowTip(string key)
        {
            foreach (Node n in Nodes)
                if (Key(n) == key && n.Panel != null)
                {
                    CustomUITooltipTrigger owner = n.Panel.root.GetComponent<CustomUITooltipTrigger>();
                    if (owner == null) return false;
                    CustomUIManager.Instance.ShowTooltip(Tooltip(Read(_arm), n), owner);
                    return true;
                }
            return false;
        }
#endif



        private static State Read(GameItem arm)
        {
            var s = new State();
            string cond = MyArm.Str(arm, "HAND_CONDITION"), port = MyArm.Str(arm, "HAND_INTERFACE"), mat = MyArm.Str(arm, "HAND_MATERIAL");
            s.Cond = cond == "DAMAGE" ? 0 : cond == "WEAR" ? 1 : 2;
            s.Damaged = s.Cond == 0;
            s.Port = port == "NEURAL" ? HandPort.Neural : port == "EMG_PLUS" ? HandPort.EmgPlus : port == "EMG" ? HandPort.Emg : HandPort.Unspecified;
            s.Mat = mat == "CARBON_COMPOSITE" ? HandMaterial.Carbon : mat == "GOLD_PLATED" ? HandMaterial.Gold : HandMaterial.Aluminum;
            s.Armored = MyArm.Str(arm, "HAND_ADDON_ARMORED") == "ARMORED";
            s.Bladed = MyArm.Str(arm, "HAND_ADDON_BLADED") == "BLADED";
            s.PortLv = MyArm.Level(arm, MyArm.LvPort);
            s.ArmorLv = MyArm.Level(arm, MyArm.LvArmor);
            s.BladeLv = MyArm.Level(arm, MyArm.LvBlade);
            return s;
        }

        private static int Stage(HandPort p) { return p == HandPort.Neural ? 3 : p == HandPort.EmgPlus ? 2 : p == HandPort.Emg ? 1 : 0; }

        private static int Lv(State s, string line) { return line == "port" ? s.PortLv : line == "armor" ? s.ArmorLv : s.BladeLv; }


        private static bool BaseDone(State s, string line) { return line == "port" ? s.Port == HandPort.Neural : line == "armor" ? s.Armored : s.Bladed; }

        private static int Total(Node n)
        {
            RulesConfig c = RunSession.Config;
            if (n.Line == "repair") return 2 * c.ArmRepairCost;
            if (n.Col > 1) return c.ArmLevelCost[n.Level - 1];
            return n.Line == "port" ? 2 * c.ArmPortCost + c.ArmNeuralCost : c.ArmAddonCost;
        }


        private static int Have(State s, Node n)
        {
            RulesConfig c = RunSession.Config;
            int pg = MyArm.Level(_arm, MyArm.ProgressTag(n.Line));
            if (n.Line == "repair") return s.Cond == 2 ? Total(n) : s.Cond * c.ArmRepairCost + pg;
            if (n.Col == 1)
            {
                if (BaseDone(s, n.Line)) return Total(n);
                return n.Line == "port" ? Stage(s.Port) * c.ArmPortCost + pg : pg;
            }
            if (Lv(s, n.Line) >= n.Level) return Total(n);
            return BaseDone(s, n.Line) && Lv(s, n.Line) == n.Level - 1 ? pg : 0;
        }

        private static bool Full(State s, Node n) { return Have(s, n) >= Total(n); }


        private static bool Available(State s, Node n)
        {
            if (n.From == null) return true;
            return s.Cond == 2 && Full(s, n.From);
        }

        private static string Material(Node n) { return n.Col <= 2 ? MyArm.Common : n.Col == 3 ? MyArm.Rare : MyArm.Hyper; }

        private static string Key(Node n) { return n.Col <= 1 ? n.Line : n.Line + n.Level; }

        private static string Name(Node n)
        {
            if (n.Line == "repair") return Loc.T("nightrun.arm.repair");
            if (n.Col == 1) return Loc.T(n.Line == "port" ? "nightrun.arm.card_neural" : n.Line == "armor" ? "nightrun.arm.add_armor" : "nightrun.arm.add_blade");
            return Loc.T("nightrun.arm.card_lv_" + n.Line, Roman(n.Level));
        }

        private static string Summary()
        {
            State s = Read(_arm);
            var parts = new List<string>();
            foreach (Node n in Nodes) parts.Add(Key(n) + " " + Have(s, n) + "/" + Total(n) + (Available(s, n) ? "" : "锁"));
            return string.Join("、", parts.ToArray());
        }



        private static State Apply(State s, Node n)
        {
            if (n.Line == "repair") { s.Damaged = false; s.Cond = 2; return s; }

            s.Damaged = false;
            s.Cond = 2;
            if (n.Line == "port") { s.Port = HandPort.Neural; if (n.Col > 1) s.PortLv = Math.Max(s.PortLv, n.Level); }
            else if (n.Line == "armor") { s.Armored = true; if (n.Col > 1) s.ArmorLv = Math.Max(s.ArmorLv, n.Level); }
            else { s.Bladed = true; if (n.Col > 1) s.BladeLv = Math.Max(s.BladeLv, n.Level); }
            return s;
        }

        private static State Without(State s, string line)
        {
            if (line == "port") { s.Port = HandPort.Emg; s.PortLv = 0; }
            else if (line == "armor") { s.Armored = false; s.ArmorLv = 0; }
            else if (line == "blade") { s.Bladed = false; s.BladeLv = 0; }
            return s;
        }

        private static HandFx Fx(State s)
        {
            return HandFx.From(s.Port, s.Armored, s.Bladed, s.Mat, s.Damaged, RunSession.Config, s.PortLv, s.ArmorLv, s.BladeLv);
        }

        private static string Pct(int v) { return (v > 0 ? "+" : "") + v + "%"; }
        private static string Num(int v) { return v.ToString(); }

        private static readonly string[] FxKeys = { "hit", "pain", "gunhit", "focus", "melee", "cut", "brace", "bracehit", "blade", "bladebleed", "thorn", "thornbleed", "shot", "shotbleed" };

        private static int[] Values(HandFx f)
        {
            return new[] { f.Hit, f.PainPct, f.GunHit, f.FocusStep, f.MeleePct, f.Cut, f.Brace, f.BraceHit, f.BladeDmg, f.BladeBleed, f.ThornDmg, f.ThornBleed, f.ShotDmg, f.ShotBleed };
        }

        private static string Value(int i, int v)
        {
            string k = FxKeys[i];
            if (k == "cut") return v > 0 ? "-" + v : "0";
            if (k == "brace") return v > 0 ? "+" + v : "0";
            if (k == "bladebleed" || k == "thornbleed" || k == "shotbleed") return v + "%";
            if (k == "blade" || k == "thorn" || k == "shot") return Num(v);
            return v == 0 ? "0%" : Pct(v);
        }


        private static List<string> Diff(State before, State after)
        {
            int[] a = Values(Fx(before)), b = Values(Fx(after));
            var list = new List<string>();
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) list.Add(Loc.T("nightrun.arm.fx_" + FxKeys[i], Loc.T("nightrun.arm.tip_change", Value(i, a[i]), Value(i, b[i]))));
            return list;
        }


        private static List<string> Current(State s, Node n)
        {
            var list = new List<string>();
            if (n.Line == "repair") return list;
            int[] a = Values(Fx(Without(s, n.Line))), b = Values(Fx(s));
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) list.Add(Loc.T("nightrun.arm.fx_" + FxKeys[i], Value(i, b[i])));
            return list;
        }

        private static string Green(string text) { return "<color=#" + ColorUtility.ToHtmlStringRGB(MachineryStyle.PROGRESS_FILL) + ">" + text + "</color>"; }

        private static string Tooltip(State s, Node n)
        {
            var lines = new List<string> { Name(n) };
            if (Full(s, n))
            {
                foreach (string t in Current(s, n)) lines.Add(Green(t));
                return string.Join("\n", lines.ToArray());
            }
            foreach (string t in Diff(s, Apply(s, n))) lines.Add(Green(t));
            if (n.Line == "repair") Steps(lines, s, new[] { "nightrun.arm.tip_repair_wear", "nightrun.arm.tip_repair_none" },
                new[] { RunSession.Config.ArmRepairCost, RunSession.Config.ArmRepairCost }, s.Cond, (x, i) => { x.Cond = i + 1; x.Damaged = false; return x; });
            else if (n.Line == "port" && n.Col == 1) Steps(lines, s, new[] { "nightrun.arm.port_emg", "nightrun.arm.port_emgplus", "nightrun.arm.port_neural" },
                new[] { RunSession.Config.ArmPortCost, RunSession.Config.ArmPortCost, RunSession.Config.ArmNeuralCost }, Stage(s.Port),
                (x, i) => { x.Port = i == 0 ? HandPort.Emg : i == 1 ? HandPort.EmgPlus : HandPort.Neural; x.Damaged = false; return x; });
            lines.Add(Loc.T("nightrun.arm.tip_need", MyArm.MaterialName(Material(n)), Total(n), Total(n) - Have(s, n)));
            if (!Available(s, n))
            {
                Node first = s.Cond != 2 ? Nodes[0] : n.From;
                lines.Add(Loc.T("nightrun.arm.tip_after", Name(first)));
            }
            return string.Join("\n", lines.ToArray());
        }


        private static void Steps(List<string> lines, State s, string[] keys, int[] costs, int done, Func<State, int, State> to)
        {
            State at = s;
            for (int i = 0; i < keys.Length; i++)
            {
                string line = Loc.T(keys[i]) + " ×" + costs[i];
                if (i < done) line += Loc.T("nightrun.arm.tip_done");
                else
                {
                    State next = to(at, i);
                    List<string> d = Diff(at, next);
                    if (d.Count > 0) line += "　" + string.Join(Loc.T("nightrun.arm.join"), d.ToArray());
                    at = next;
                }
                lines.Add(line);
            }
        }
    }
}
