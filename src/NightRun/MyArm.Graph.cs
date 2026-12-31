using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal sealed class MyArmGraph : UpgradeTree
    {
        internal static readonly MyArmGraph It = new MyArmGraph();
        private static readonly string[] Lines = { "repair", "port", "armor", "blade" };


        private sealed class Node : UpgradeGraph.Node
        {
            public string Line;
            public int Level { get { return Col - 1; } }
        }


        private struct State
        {
            public GameItem Arm;
            public HandPort Port;
            public HandMaterial Mat;
            public bool Armored, Bladed, Damaged;
            public int Cond;
            public int PortLv, ArmorLv, BladeLv;
        }

        private MyArmGraph() : base("nightrun_arm", "nra", 5, 3) { }

        public override bool Is(GameItem item) { return MyArm.Is(item); }
        protected override bool Mine(GameItem item) { return MyArm.Is(item); }
        protected override string Title(GameItem item) { return Loc.T("nightrun.arm.title"); }
        protected override string ShopOnly { get { return Loc.T("nightrun.arm.shop_only"); } }
        protected override string NoUse(GameItem item, GameItem material) { return Loc.T("nightrun.arm.no_step", DragRules.Name(material)); }
        protected override Step Next(GameItem item, UpgradeGraph.Node n) { return MyArm.Steps(item).Find(s => s.Id == ((Node)n).Line); }



        private List<GameItem> Others()
        {
            var list = new List<GameItem>();
            foreach (GameItem it in MyArm.Everything())
                if (it != null && it != Item && GameBridge.IsHand(it) && !MyArm.Is(it) && it.parentInventory != null && GeneralHelper.IsItemOwned(it) && !list.Contains(it)) list.Add(it);
            return list;
        }


        protected override void Extra(CustomUIBuilder b)
        {
            int n = Others().Count;
            Graph.BeginCard(b, 0, 2);
            b.AddLabel(n > 0 ? Loc.T("nightrun.arm.swap_current", MaterialOf(Item)) : Loc.T("nightrun.arm.swap_none"), "nra_swap_title");
            HandImage(b, Item);
            b.AddButton(n > 0 ? Loc.T("nightrun.arm.swap_open", n) : Loc.T("nightrun.arm.swap"), () => ProbeLog.Try("义体左臂：换手页", () => Turn(BuildSwapPage)), "nra_swap");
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

        private void BuildSwapPage(CustomUIBuilder b)
        {
            b.BeginRow(8f, TextAnchor.MiddleLeft);
            b.AddLabel(Loc.T("nightrun.arm.swap_head"), "nra_swap_head");
            b.AddFlexibleSpace();
            b.AddButton(Loc.T("nightrun.arm.swap_back"), () => ProbeLog.Try("义体左臂：回升级图", () => Turn(null)), "nra_back");
            b.End();
            var hands = new List<GameItem> { Item };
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

        private void HandCard(CustomUIBuilder b, GameItem hand, int index)
        {
            bool mine = hand == Item;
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
                    if (!MyArm.Swap(next, Item)) return;
                    Switch(next);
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
            int repair = s.Cond == 2 ? 2 * c.ArmRepairCost : s.Cond * c.ArmRepairCost + Pending(hand, "repair", c.ArmRepairCost);
            string cond = s.Cond == 2 ? "" : Loc.T(s.Cond == 0 ? "nightrun.arm.cond_damage" : "nightrun.arm.cond_wear") + " ";
            list.Add(Loc.T("nightrun.arm.hand_repair", cond + repair + "/" + 2 * c.ArmRepairCost));
            foreach (string line in new[] { "port", "armor", "blade" })
            {
                int lv = Lv(s, line);
                string text;
                if (!BaseDone(s, line))
                {
                    if (line != "port")
                    {
                        UpgradeNeed[] addon = MyArm.AddonNeeds(line);
                        text = UpgradeCost.Sum(MyArm.Progress(hand, line, addon)) + "/" + UpgradeCost.Sum(addon);
                    }
                    else
                    {
                        int stage = Stage(s.Port);
                        string port = stage == 0 ? Loc.T("nightrun.arm.port_unknown") : stage == 1 ? "EMG" : "EMG+";
                        int pg = Pending(hand, line, stage == 2 ? c.ArmNeuralCost : c.ArmPortCost);
                        text = port + " " + (stage * c.ArmPortCost + pg) + "/" + (2 * c.ArmPortCost + c.ArmNeuralCost);
                    }
                }
                else
                {
                    text = Loc.T(line == "port" ? "nightrun.arm.hand_neural" : "nightrun.arm.hand_addon");
                    if (lv > 0) text += "　" + Loc.T("nightrun.arm.hand_lv", Roman(lv));
                    if (lv < MyArm.Levels)
                    {
                        UpgradeNeed[] next = MyArm.LevelNeeds(line, lv + 1);
                        int pg = UpgradeCost.Sum(MyArm.Progress(hand, line, next));
                        if (pg > 0) text += "　" + Loc.T("nightrun.arm.hand_lv", Roman(lv + 1)) + " " + pg + "/" + UpgradeCost.Sum(next);
                    }
                }
                list.Add(Loc.T("nightrun.arm.hand_" + line, text));
            }
            return list;
        }

        private static string Roman(int level) { return level == 1 ? "I" : level == 2 ? "II" : "III"; }



        public override IEnumerable<UpgradeNeed[]> Costs()
        {
            foreach (string line in new[] { "armor", "blade" }) yield return MyArm.AddonNeeds(line);
            foreach (string line in new[] { "port", "armor", "blade" })
                for (int lv = 1; lv <= MyArm.Levels; lv++) yield return MyArm.LevelNeeds(line, lv);
        }

        protected override List<UpgradeGraph.Node> Layout(GameItem item)
        {
            var repair = new Node { Line = "repair", Key = "repair", Col = 0, Row = 1 };
            repair.Needs = Needs(repair);
            var nodes = new List<UpgradeGraph.Node> { repair };
            for (int row = 0; row < 3; row++)
            {
                Node prev = repair;
                for (int col = 1; col <= 4; col++)
                {
                    string line = Lines[row + 1];
                    var n = new Node { Line = line, Key = col == 1 ? line : line + (col - 1), Col = col, Row = row };
                    n.Needs = Needs(n);
                    n.From.Add(prev);
                    nodes.Add(n);
                    prev = n;
                }
            }
            return nodes;
        }

        protected override Func<UpgradeGraph.Node, Look> LookAt(GameItem item)
        {
            State s = Read(item);
            return x =>
            {
                var n = (Node)x;
                string first = Full(s, n) || Available(s, n) ? null : s.Cond != 2 ? Loc.T("nightrun.arm.repair") : Name((Node)n.From[0]);
                return new Look { Name = Name(n), Tip = Tooltip(s, n), After = first, Got = Have(s, n), Open = Available(s, n) };
            };
        }



        private static State Read(GameItem arm)
        {
            var s = new State { Arm = arm };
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


        private static UpgradeNeed[] Needs(Node n)
        {
            RulesConfig c = RunSession.Config;
            if (n.Line == "repair") return MyArm.Electrons(2 * c.ArmRepairCost);
            if (n.Col > 1) return MyArm.LevelNeeds(n.Line, n.Level);
            return n.Line == "port" ? MyArm.Electrons(2 * c.ArmPortCost + c.ArmNeuralCost) : MyArm.AddonNeeds(n.Line);
        }


        private static int[] Have(State s, Node n)
        {
            RulesConfig c = RunSession.Config;
            UpgradeNeed[] needs = Needs(n);
            var full = Array.ConvertAll(needs, x => x.Count);
            if (n.Line == "repair") return s.Cond == 2 ? full : new[] { s.Cond * c.ArmRepairCost + Pending(s.Arm, n.Line, c.ArmRepairCost) };
            if (n.Col == 1)
            {
                if (BaseDone(s, n.Line)) return full;
                if (n.Line != "port") return MyArm.Progress(s.Arm, n.Line, needs);
                return new[] { Stage(s.Port) * c.ArmPortCost + Pending(s.Arm, n.Line, s.Port == HandPort.EmgPlus ? c.ArmNeuralCost : c.ArmPortCost) };
            }
            if (Lv(s, n.Line) >= n.Level) return full;
            return BaseDone(s, n.Line) && Lv(s, n.Line) == n.Level - 1 ? MyArm.Progress(s.Arm, n.Line, needs) : new int[needs.Length];
        }


        private static int Pending(GameItem arm, string line, int step) { return MyArm.Progress(arm, line, MyArm.Electrons(step))[0]; }


        private static bool Full(State s, Node n) { return UpgradeCost.Sum(Have(s, n)) >= UpgradeCost.Sum(Needs(n)); }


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
