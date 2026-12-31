using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal sealed class RegisteredTree : UpgradeTree
    {

        private const string MarksTag = "nightrun.upgrades";
        internal static readonly RegisteredTree It = new RegisteredTree();

        private sealed class Node : UpgradeGraph.Node { public UpgradeDef Def; }

        private RegisteredTree() : base("nightrun_upgrade", "nru", 2, 1) { }


        internal static string MarksOn(GameItem item) { return item.IsTag(MarksTag) ? MyArm.Str(item, MarksTag) : null; }
        internal static UpgradeMarks Read(GameItem item) { return UpgradeMarks.Parse(MarksOn(item)); }

        private static void Write(GameItem item, Action<UpgradeMarks> change)
        {
            UpgradeMarks m = Read(item);
            change(m);
            TurretItem.SetTag(item, MarksTag, m.ToString());
        }

        public override bool Is(GameItem item) { return item != null && ModRegistry.Now.TreeOf(item.identifier) != null; }
        protected override bool Mine(GameItem item) { return item.parentInventory != null && GeneralHelper.IsItemEffectivelyOwned(item); }
        protected override string Title(GameItem item) { UpgradeTreeDef t = ModRegistry.Now.TreeOf(item.identifier); return ModText.Of(t.Source, t.Title); }
        protected override bool NightView { get { return true; } }
        protected override string ShopOnly { get { return Loc.T("nightrun.upgrade.shop_only"); } }
        protected override string NoUse(GameItem item, GameItem material) { return Loc.T("nightrun.turret.no_node", DragRules.Name(item), DragRules.Name(material)); }

        public override IEnumerable<UpgradeNeed[]> Costs() { foreach (UpgradeDef u in ModRegistry.Now.Upgrades) yield return u.Cost; }

        protected override List<UpgradeGraph.Node> Layout(GameItem item)
        {
            var nodes = new List<UpgradeGraph.Node>();
            foreach (UpgradeDef u in ModRegistry.Now.UpgradesOf(item.identifier))
                nodes.Add(new Node { Def = u, Key = u.Id, Col = u.Col, Row = u.Row, Needs = Array.ConvertAll(u.Cost, x => new UpgradeNeed(x.Item, x.Count * u.Levels)), Fork = u.Fork, ForkText = u.ForkText != null ? ModText.Of(u.Source, u.ForkText) : null });
            foreach (UpgradeGraph.Node n in nodes) n.From.AddRange(nodes.FindAll(x => ((Node)n).Def.Follows(((Node)x).Def)));
            return nodes;
        }

        protected override Func<UpgradeGraph.Node, Look> LookAt(GameItem item)
        {
            UpgradeMarks m = Read(item);
            return x =>
            {
                UpgradeDef u = ((Node)x).Def;
                bool on = u.Fork != null && m.Works(u);
                var got = new int[u.Cost.Length];
                for (int i = 0; i < got.Length; i++) got[i] = m.Got(u, i);
                return new Look
                {
                    Name = ModText.Of(u.Source, u.Text), Tip = Tooltip(m, u), After = Before(m, u), Got = got, Open = m.Open(u), Passed = m.Passed(u),
                    On = on, Again = m.Level(u) > 0 && (u.Board != null || u.Fork != null && !on),
                };
            };
        }

        protected override Step Next(GameItem item, UpgradeGraph.Node n)
        {
            UpgradeDef u = ((Node)n).Def;
            UpgradeMarks m = Read(item);
            int level = m.Level(u) + 1;
            return new Step
            {
                Id = u.Id, Label = level == u.Levels ? ModText.Of(u.Source, u.Text) : null, Needs = u.Cost, Have = m.Have(u),
                Keep = (it, have) => Write(it, x => x.Keep(u, have)),
                Apply = it =>
                {
                    Write(it, x => x.Raise(u));
                    u.Upgraded(it, level);
                },
            };
        }


        protected override void Done(UpgradeGraph.Node n) { if (((Node)n).Def.Board != null && Array.TrueForAll(Read(Item).Have(((Node)n).Def), x => x == 0)) Shapes(((Node)n).Def); }


        protected override void Again(UpgradeGraph.Node n)
        {
            UpgradeDef u = ((Node)n).Def;
            GameItem item = Item;
            if (u.Fork != null && !Read(item).Works(u))
            {
                Write(item, m => m.Choose(u));
                ProbeLog.Line("[升级图] " + item.identifier + " 岔口 " + u.Fork + " 换成 " + u.Id);
            }
            if (u.Board != null) Shapes(u);
        }

        private void Shapes(UpgradeDef u)
        {
            var page = new TurretBoardPage(Item, Read(Item).Level(u), Refresh, () => Turn(null));
            Turn(page.Build, page.Size, ModText.Of(u.Source, u.Text));
        }


        internal static List<string> Working(string item, string marks)
        {
            UpgradeMarks m = UpgradeMarks.Parse(marks);
            var l = new List<string>();
            foreach (UpgradeDef u in ModRegistry.Now.UpgradesOf(item))
                if (m.Works(u)) l.Add(ModText.Of(u.Source, u.Text) + (u.Levels > 1 ? " " + m.Level(u) + "/" + u.Levels : ""));
            return l;
        }

        private static string Tooltip(UpgradeMarks m, UpgradeDef u)
        {
            var lines = new List<string> { ModText.Of(u.Source, u.Text) + (u.Levels > 1 ? " " + m.Level(u) + "/" + u.Levels : "") };
            if (u.Desc != null) lines.Add(UpgradeGraph.Green(ModText.Of(u.Source, u.Desc)));
            if (m.Full(u) && u.Fork != null && !m.Works(u)) lines.Add(Loc.T("nightrun.upgrade.idle"));
            return string.Join("\n", lines.ToArray());
        }


        private static string Before(UpgradeMarks m, UpgradeDef u)
        {
            List<UpgradeDef> first = m.Missing(u);
            if (first == null) return null;
            string names = null;
            foreach (UpgradeDef d in first) names = names == null ? ModText.Of(d.Source, d.Text) : Loc.T("nightrun.turret.either", names, ModText.Of(d.Source, d.Text));
            return names;
        }
    }
}
