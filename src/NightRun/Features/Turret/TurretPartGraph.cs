using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal sealed class TurretPartGraph : UpgradeTree
    {

        private static readonly int[] Cols = { 0, 1, 1, 2 };
        private static readonly float[] Rows = { 0.5f, 0f, 1f, 0.5f };
        internal static readonly TurretPartGraph It = new TurretPartGraph();


        private static string ProgressTag(int node, int kind) { return "nightrun.tp_pg" + node + "_" + kind; }

        private sealed class Node : UpgradeGraph.Node
        {
            public int Index;
        }

        private TurretPartGraph() : base("nightrun_turret_up", "nrt", 3, 2) { }

        public override bool Is(GameItem item)
        {
            TurretPartDef d = TurretItem.PartOf(item);
            return d != null && d.Nodes != null;
        }

        protected override bool Mine(GameItem part) { return part.parentInventory != null && GeneralHelper.IsItemEffectivelyOwned(part); }
        protected override string Title(GameItem part) { return DragRules.Name(part); }
        protected override string ShopOnly { get { return Loc.T("nightrun.turret.upgrade_shop"); } }
        protected override string NoUse(GameItem part, GameItem material) { return Loc.T("nightrun.turret.no_node", DragRules.Name(part), DragRules.Name(material)); }

        public override IEnumerable<UpgradeNeed[]> Costs()
        {
            foreach (TurretPartDef d in TurretParts.All)
                if (d.Nodes != null) foreach (TurretNode n in d.Nodes) yield return n.Cost;
        }

        protected override List<UpgradeGraph.Node> Layout(GameItem part)
        {
            TurretPartDef d = TurretItem.PartOf(part);
            var nodes = new List<UpgradeGraph.Node>();
            for (int i = 0; i < Cols.Length; i++)
            {
                TurretNode up = d.Nodes[i];
                nodes.Add(new Node { Index = i, Key = "n" + i, Col = Cols[i], Row = Rows[i], Needs = Array.ConvertAll(up.Cost, x => new UpgradeNeed(x.Item, x.Count * up.Max)) });
            }
            nodes[1].From.Add(nodes[0]);
            nodes[2].From.Add(nodes[0]);
            nodes[3].From.Add(nodes[1]);
            nodes[3].From.Add(nodes[2]);
            return nodes;
        }


        private static int[] Pending(GameItem part, TurretPart p, int i)
        {
            UpgradeNeed[] cost = p.Def.Nodes[i].Cost;
            if (p.NodeLevel(i) >= p.Def.Nodes[i].Max) return new int[cost.Length];
            return UpgradeCost.Spread(cost, MyArm.Level(part, ProgressTag(i, 0)), MyArm.Level(part, ProgressTag(i, 1)));
        }

        protected override Func<UpgradeGraph.Node, Look> LookAt(GameItem part)
        {
            TurretPart p = TurretItem.Read(part);
            return x =>
            {
                int i = ((Node)x).Index, level = p.NodeLevel(i);
                int[] got = Pending(part, p, i);
                UpgradeNeed[] cost = p.Def.Nodes[i].Cost;
                for (int k = 0; k < got.Length; k++) got[k] += level * cost[k].Count;
                return new Look { Name = Loc.T(p.Def.Nodes[i].Text), Tip = Tooltip(p, i), After = Before(p, (Node)x), Got = got, Open = p.NodeOpen(i) };
            };
        }

        protected override Step Next(GameItem part, UpgradeGraph.Node n)
        {
            TurretPart p = TurretItem.Read(part);
            int i = ((Node)n).Index;
            TurretNode node = p.Def.Nodes[i];
            var digits = new char[p.Nodes.Length];
            for (int k = 0; k < digits.Length; k++) digits[k] = (char)('0' + p.NodeLevel(k) + (k == i ? 1 : 0));
            return new Step
            {
                Id = n.Key, Label = p.NodeLevel(i) + 1 >= node.Max ? Loc.T(node.Text) : null, Needs = node.Cost, Have = Pending(part, p, i),
                Keep = (it, have) => { for (int k = 0; k < have.Length; k++) TurretItem.SetTag(it, ProgressTag(i, k), have[k]); },
                Apply = it => TurretItem.SetTag(it, TurretItem.NodesTag, new string(digits)),
            };
        }

        private static string Tooltip(TurretPart p, int i)
        {
            TurretNode node = p.Def.Nodes[i];
            return Loc.T(node.Text) + "\n" + UpgradeGraph.Green(Loc.T(node.Text + "_desc", node.Step));
        }


        private static string Before(TurretPart p, Node n)
        {
            if (p.NodeOpen(n.Index) || p.NodeLevel(n.Index) >= p.Def.Nodes[n.Index].Max) return null;
            string first = Loc.T(p.Def.Nodes[((Node)n.From[0]).Index].Text);
            return n.From.Count > 1 ? Loc.T("nightrun.turret.either", first, Loc.T(p.Def.Nodes[((Node)n.From[1]).Index].Text)) : first;
        }
    }
}
