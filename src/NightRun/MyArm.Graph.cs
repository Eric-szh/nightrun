using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static class MyArmGraph
    {
        private const string WindowId = "nightrun_arm";
        private static readonly string[] Lines = { "repair", "port", "armor", "blade" };


        private sealed class Node : UpgradeGraph.Node
        {
            public string Line;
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
        private static readonly UpgradeGraph Graph = new UpgradeGraph(WindowId, "nra", 5, 3, OnClosed);
        private static GameItem _arm, _dragged;
        private static bool _swapPage;

        public static bool IsOpen { get { return Graph.IsOpen; } }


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
            Build();
            MyArm.Sound("open_machine");
            ProbeLog.Line("[义体左臂] 升级图开了：" + Summary());
        }


        private static void Build()
        {
            string title = Loc.T("nightrun.arm.title");
            if (_swapPage)
            {
                Nodes.Clear();
                Graph.ShowPage(title, BuildSwapPage);
                return;
            }
            BuildNodes();
            Graph.Show(title, HaveText(), Nodes, n =>OnClick((Node)n), BuildSwapCard);
            Refresh();
        }

        private static void Turn(bool swapPage)
        {
            _swapPage = swapPage;
            Build();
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
            UpgradeGraph.BeginCard(b, 0, 2);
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
            float k = Mathf.Min(1f, UpgradeGraph.IconH / size.y);
            b.BeginRow(0f, TextAnchor.MiddleCenter);
            UpgradeGraph.FixHeight(b.CurrentContainer.gameObject, size.y * k);
            b.AddImage(icon, size.x * k, size.y * k);
            if (b.Last != null)
            {
                b.Last.SetFixedWidth(size.x * k);
                UpgradeGraph.FixHeight(b.Last.root, size.y * k);
            }
            b.End();
        }

        private static void BuildSwapPage(CustomUIBuilder b)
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
                b.BeginRow(UpgradeGraph.GapX, TextAnchor.UpperCenter);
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

            if (!Graph.Shown) _arm = null;
            OnClosed();
            Graph.Close();
        }

        private static void OnClosed()
        {
            Graph.Forget();
            if (_arm != null) MyArm.Sound("close_machine");
            _arm = null;
            _dragged = null;
            Nodes.Clear();
        }



        private static void BuildNodes()
        {
            Nodes.Clear();
            var repair = new Node { Line = "repair", Key = "repair", Col = 0, Row = 1, Material = MyArm.Common };
            Nodes.Add(repair);
            for (int row = 0; row < 3; row++)
            {
                Node prev = repair;
                for (int col = 1; col <= 4; col++)
                {
                    string line = Lines[row + 1], material = col <= 2 ? MyArm.Common : col == 3 ? MyArm.Rare : MyArm.Hyper;
                    var n = new Node { Line = line, Key = col == 1 ? line : line + (col - 1), Col = col, Row = row, Material = material };
                    n.From.Add(prev);
                    Nodes.Add(n);
                    prev = n;
                }
            }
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
            Graph.Paint(HaveText(), n => CardOf(s, (Node)n));
        }

        private static UpgradeGraph.Card CardOf(State s, Node n)
        {
            int total = Total(n), got = Have(s, n);
            bool full = got >= total, open = Available(s, n);
            return new UpgradeGraph.Card
            {
                Text = Loc.T("nightrun.arm.menu_step", Name(n), got, total),
                Tip = Tooltip(s, n),
                Got = got,
                Total = total,
                Open = open,
                Clickable = full || open && MyArm.Owned(n.Material) > 0,
            };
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
                parts.Add(n.Key + " " + Have(s, n) + "/" + Total(n) + (Available(s, n) ? "" : "锁")
                    + (UpgradeGraph.DevClickable(n) ? "+" : ""));
            return string.Join("、", parts.ToArray());
        }

        internal static Vector2 DevAt { get { return Graph.DevAt; } }
        internal static void DevMove(Vector2 at) { Graph.DevMove(at); }
        internal static bool DevPress(string id) { return Graph.DevPress(id); }

        internal static string DevTip(string key)
        {
            var n = (Node)Graph.DevFind(key);
            return n == null ? null : Tooltip(Read(_arm), n);
        }

        internal static bool DevShowTip(string key)
        {
            var n = (Node)Graph.DevFind(key);
            return n != null && UpgradeGraph.DevShowTip(n, Tooltip(Read(_arm), n));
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
            if (n.From.Count == 0) return true;
            return s.Cond == 2 && Full(s, (Node)n.From[0]);
        }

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
            foreach (Node n in Nodes) parts.Add(n.Key + " " + Have(s, n) + "/" + Total(n) + (Available(s, n) ? "" : "锁"));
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

        private static readonly string[] FxKeys = { "hit", "pain", "gunhit", "focus", "focuscrit", "melee", "cut", "watch", "watchease", "blade", "bladebleed", "thorn", "thornbleed", "shot", "shotbleed" };

        private static int[] Values(HandFx f)
        {
            return new[] { f.Hit, f.PainPct, f.GunHit, f.FocusStep, f.FocusCrit, f.MeleePct, f.Cut, f.WatchFree ? 1 : 0, f.WatchEase, f.BladeDmg, f.BladeBleed, f.ThornDmg, f.ThornBleed, f.ShotDmg, f.ShotBleed };
        }

        private static string Value(int i, int v)
        {
            string k = FxKeys[i];
            if (k == "cut") return v > 0 ? "-" + v : "0";
            if (k == "watch") return "";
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

        private static string Tooltip(State s, Node n)
        {
            var lines = new List<string> { Name(n) };
            if (Full(s, n))
            {
                foreach (string t in Current(s, n)) lines.Add(UpgradeGraph.Green(t));
                return string.Join("\n", lines.ToArray());
            }
            foreach (string t in Diff(s, Apply(s, n))) lines.Add(UpgradeGraph.Green(t));
            if (n.Line == "repair") Steps(lines, s, new[] { "nightrun.arm.tip_repair_wear", "nightrun.arm.tip_repair_none" },
                new[] { RunSession.Config.ArmRepairCost, RunSession.Config.ArmRepairCost }, s.Cond, (x, i) => { x.Cond = i + 1; x.Damaged = false; return x; });
            else if (n.Line == "port" && n.Col == 1) Steps(lines, s, new[] { "nightrun.arm.port_emg", "nightrun.arm.port_emgplus", "nightrun.arm.port_neural" },
                new[] { RunSession.Config.ArmPortCost, RunSession.Config.ArmPortCost, RunSession.Config.ArmNeuralCost }, Stage(s.Port),
                (x, i) => { x.Port = i == 0 ? HandPort.Emg : i == 1 ? HandPort.EmgPlus : HandPort.Neural; x.Damaged = false; return x; });
            lines.Add(Loc.T("nightrun.arm.tip_need", MyArm.MaterialName(n.Material), Total(n), Total(n) - Have(s, n)));
            if (!Available(s, n))
            {
                Node first = s.Cond != 2 ? Nodes[0] : (Node)n.From[0];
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
