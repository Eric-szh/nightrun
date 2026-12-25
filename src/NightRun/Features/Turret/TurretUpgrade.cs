using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static class TurretUpgrade
    {
        private const string WindowId = "nightrun_turret_up";

        private static readonly int[] Cols = { 0, 1, 1, 2 };
        private static readonly float[] Rows = { 0.5f, 0f, 1f, 0.5f };
        private static readonly string[] Materials = { MyArm.Common, MyArm.Rare, MyArm.Rare, MyArm.Hyper };

        private sealed class Node : UpgradeGraph.Node
        {
            public int Index;
        }

        private static readonly List<Node> Nodes = new List<Node>();
        private static readonly UpgradeGraph Graph = new UpgradeGraph(WindowId, "nrt", 3, 2, OnClosed);
        private static GameItem _part, _dragged;

        public static bool IsWeaponPart(GameItem item)
        {
            TurretPartDef d = TurretItem.PartOf(item);
            return d != null && d.IsWeapon;
        }

        private static bool Mine(GameItem part) { return part != null && part.parentInventory != null && GeneralHelper.IsItemEffectivelyOwned(part); }

        private static string Name(TurretPartDef d) { return Loc.T(d.Text + "_name"); }




        private static bool UpgradeSmall(GameItem part, GameItem dragged)
        {
            TurretPart p = TurretItem.Read(part);
            if (RunSession.Active || p == null || p.Level >= p.Def.MaxLevel) return false;
            int units = Math.Max(1, dragged.unitCount);
            if (units > 1) dragged.SetUnitCount(units - 1);
            else dragged.Destroy();
            int level = p.Level + 1;
            TurretItem.SetTag(part, TurretItem.LevelTag, level);

            int now = p.Now, max = p.Max;
            p.Level = level;
            if (p.Dur > 0) TurretItem.SetTag(part, TurretItem.DurTag, now + p.Max - max);
            MyArm.Ratchet();
            Toast.Show(Loc.T("nightrun.arm.upgraded", Name(p.Def) + " " + level + "/" + p.Def.MaxLevel), false);
            ProbeLog.Line("[炮塔升级] " + p.Def.Id + " 升到 " + level + "/" + p.Def.MaxLevel);
            ProbeLog.Flush();
            return true;
        }


        private static bool Upgradable(TurretPart p, int i) { return p.NodeOpen(i) && p.NodeLevel(i) < p.Def.Nodes[i].Max; }


        private static bool UpgradeNode(GameItem part, int i, GameItem dragged)
        {
            TurretPart p = TurretItem.Read(part);
            if (RunSession.Active || p == null || !p.Def.IsWeapon || !Mine(part) || !Upgradable(p, i)) return false;
            if (MyArm.Take(Materials[i], dragged, 1) == 0) return false;
            var digits = new char[p.Nodes.Length];
            for (int k = 0; k < digits.Length; k++) digits[k] = (char)('0' + p.NodeLevel(k) + (k == i ? 1 : 0));
            TurretItem.SetTag(part, TurretItem.NodesTag, new string(digits));
            MyArm.Ratchet();
            TurretNode node = p.Def.Nodes[i];
            if (p.NodeLevel(i) + 1 >= node.Max) Toast.Show(Loc.T("nightrun.arm.upgraded", Loc.T(node.Text)), false);
            ProbeLog.Line("[炮塔升级] " + p.Def.Id + " 四格 " + new string(digits));
            ProbeLog.Flush();
            return true;
        }


        internal static void Tip(TipSink b, GameItem item)
        {
            TurretPart p = TurretItem.Read(item);
            if (p == null || RunSession.Active || RunSession.Fighting) return;
            string hint = null;
            if (p.Def.IsWeapon)
            {
                for (int i = 0; i < p.Def.Nodes.Length; i++) if (p.NodeLevel(i) < p.Def.Nodes[i].Max) hint = Loc.T("nightrun.turret.up_graph");
            }
            else if (p.Level < p.Def.MaxLevel)
            {
                string gain = Gain(p.Def);
                if (gain != null) GameBridge.TipLine(b, gain, true);
                hint = Loc.T("nightrun.turret.up_small");
            }
            if (hint != null) b.AddLine(hint, color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
        }


        private static string Gain(TurretPartDef d)
        {
            switch (d.Kind)
            {
                case TurretPartKind.Capacitor: return Loc.T("nightrun.turret.up_capacitor", TurretParts.CapacitorPerLevel);
                case TurretPartKind.Charger: return Loc.T("nightrun.turret.up_charger", TurretParts.ChargerSavePct);
                case TurretPartKind.Saver:
                case TurretPartKind.Booster: return null;
                default: return Loc.T("nightrun.turret.up_dur", d.DurPerLevel);
            }
        }




        private static void Open(GameItem part, GameItem dragged, bool toggle)
        {
            if (CustomUIManager.Instance == null || !IsWeaponPart(part)) return;
            if (Graph.IsOpen && _part == part)
            {
                if (toggle) { Close(); return; }
                _dragged = dragged;
                Refresh();
                return;
            }
            Close();
            _part = part;
            _dragged = dragged;
            BuildNodes(TurretItem.PartOf(part));
            Graph.Show(Name(TurretItem.PartOf(part)), HaveText(), Nodes, n => OnClick((Node)n), null);
            Refresh();
            MyArm.Sound("open_machine");
        }

        public static void Close()
        {
            if (CustomUIManager.Instance == null || _part == null) return;
            if (!Graph.Shown) _part = null;
            OnClosed();
            Graph.Close();
        }

        private static void OnClosed()
        {
            Graph.Forget();
            if (_part != null) MyArm.Sound("close_machine");
            _part = null;
            _dragged = null;
            Nodes.Clear();
        }

        private static void BuildNodes(TurretPartDef d)
        {
            Nodes.Clear();
            for (int i = 0; i < d.Nodes.Length; i++) Nodes.Add(new Node { Index = i, Key = "n" + i, Col = Cols[i], Row = Rows[i], Material = Materials[i] });
            Nodes[1].From.Add(Nodes[0]);
            Nodes[2].From.Add(Nodes[0]);
            Nodes[3].From.Add(Nodes[1]);
            Nodes[3].From.Add(Nodes[2]);
        }

        private static void OnClick(Node n)
        {
            ProbeLog.Try("炮塔零件升级", () =>
            {
                if (!Mine(_part)) { Close(); return; }
                if (UpgradeNode(_part, n.Index, _dragged)) Refresh();
            });
            ProbeLog.Flush();
        }

        private static void Refresh()
        {
            if (!Graph.IsOpen) return;
            if (!Mine(_part)) { Close(); return; }
            TurretPart p = TurretItem.Read(_part);

            var have = new Dictionary<string, int> { { MyArm.Common, MyArm.Owned(MyArm.Common) }, { MyArm.Rare, MyArm.Owned(MyArm.Rare) }, { MyArm.Hyper, MyArm.Owned(MyArm.Hyper) } };
            Graph.Paint(HaveText(), n => CardOf(p, (Node)n, have[n.Material]));
        }

        private static UpgradeGraph.Card CardOf(TurretPart p, Node n, int owned)
        {
            int i = n.Index, got = p.NodeLevel(i), total = p.Def.Nodes[i].Max;
            bool open = p.NodeOpen(i);
            return new UpgradeGraph.Card
            {
                Text = Loc.T("nightrun.arm.menu_step", Loc.T(p.Def.Nodes[i].Text), got, total),
                Tip = Tooltip(p, n),
                Got = got,
                Total = total,
                Open = open,
                Clickable = got >= total || open && owned > 0,
            };
        }

        private static string Tooltip(TurretPart p, Node n)
        {
            TurretNode node = p.Def.Nodes[n.Index];
            int got = p.NodeLevel(n.Index);
            var lines = new List<string> { Loc.T(node.Text), UpgradeGraph.Green(Loc.T(node.Text + "_desc", node.Step)) };
            if (got >= node.Max) return string.Join("\n", lines.ToArray());
            lines.Add(Loc.T("nightrun.arm.tip_need", MyArm.MaterialName(n.Material), node.Max, node.Max - got));
            if (!p.NodeOpen(n.Index))
            {
                string first = Loc.T(p.Def.Nodes[((Node)n.From[0]).Index].Text);
                if (n.From.Count > 1) first = Loc.T("nightrun.turret.either", first, Loc.T(p.Def.Nodes[((Node)n.From[1]).Index].Text));
                lines.Add(Loc.T("nightrun.arm.tip_after", first));
            }
            return string.Join("\n", lines.ToArray());
        }

        private static string HaveText() { return Loc.T("nightrun.arm.graph_have", MyArm.Owned(MyArm.Common), MyArm.Owned(MyArm.Rare), MyArm.Owned(MyArm.Hyper)); }

#if !NR_RELEASE



        internal static string DevState()
        {
            if (!Graph.IsOpen) return "没开";
            TurretPart p = TurretItem.Read(_part);
            var parts = new List<string>();
            foreach (Node n in Nodes)
                parts.Add(n.Key + " " + p.NodeLevel(n.Index) + "/" + p.Def.Nodes[n.Index].Max + (p.NodeOpen(n.Index) ? "" : "锁") + (UpgradeGraph.DevClickable(n) ? "+" : ""));
            return string.Join("、", parts.ToArray());
        }

        internal static bool DevPress(string id) { return Graph.DevPress(id); }
#endif




        internal static void HookOpen(GameItem part)
        {
            Action<GameItem, GameInventory, SlotMarker> on = part.onActivateSlotItemFunc;
            if (on != null && Array.Exists(on.GetInvocationList(), d => d.Method.DeclaringType == typeof(TurretUpgrade))) return;
            part.mayActivateSlotItemFunc = (Func<GameItem, GameInventory, SlotMarker, bool>)Delegate.Combine(part.mayActivateSlotItemFunc, new Func<GameItem, GameInventory, SlotMarker, bool>(MayOpen));
            part.canActivateSlotItemFunc = (Func<GameItem, GameInventory, SlotMarker, bool>)Delegate.Combine(part.canActivateSlotItemFunc, new Func<GameItem, GameInventory, SlotMarker, bool>(MayOpen));
            part.onActivateSlotItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(part.onActivateSlotItemFunc, new Action<GameItem, GameInventory, SlotMarker>(OnOpen));
            part.soundActivate = null;
        }

        private static bool MayOpen(GameItem item, GameInventory inv, SlotMarker slot) { return IsWeaponPart(item) && Mine(item); }

        private static void OnOpen(GameItem item, GameInventory inv, SlotMarker slot)
        {
            ProbeLog.Try("炮塔零件：双击", () =>
            {
                if (!IsWeaponPart(item) || !Mine(item)) return;
                if (RunSession.Active) Toast.Bad(Loc.T("nightrun.turret.upgrade_shop"));
                else Open(item, null, true);
            });
            ProbeLog.Flush();
        }




        internal sealed class SmallRule : DragRule
        {
            public override string Tag { get { return "升炮塔小件"; } }
            public override bool IsDragged(GameItem d) { return d.identifier == MyArm.Common; }
            public override bool IsTarget(GameItem t) { TurretPartDef d = TurretItem.PartOf(t); return d != null && d.MaxLevel > 0; }
            public override bool Can(GameItem d, GameItem t) { return !RunSession.Active && TurretItem.Read(t).Level < TurretItem.PartOf(t).MaxLevel; }
            public override bool Do(GameItem d, GameItem t) { return UpgradeSmall(t, d); }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "已经升满"; }
            public override string Refusal(GameItem d, GameItem t)
            {
                return RunSession.Active ? Loc.T("nightrun.turret.upgrade_shop") : Loc.T("nightrun.turret.level_full", DragRules.Name(t));
            }
        }


        internal sealed class WeaponRule : DragRule
        {
            public override string Tag { get { return "升炮塔武器"; } }
            public override bool IsDragged(GameItem d) { return d.identifier == MyArm.Common || d.identifier == MyArm.Rare || d.identifier == MyArm.Hyper; }
            public override bool IsTarget(GameItem t) { return IsWeaponPart(t); }
            public override bool Can(GameItem d, GameItem t)
            {
                if (RunSession.Active) return false;
                TurretPart p = TurretItem.Read(t);
                for (int i = 0; i < Materials.Length; i++)
                    if (Materials[i] == d.identifier && Upgradable(p, i)) return true;
                return false;
            }
            public override bool Do(GameItem d, GameItem t) { Open(t, d, false); return true; }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "这种元件现在没有能升的"; }
            public override string Refusal(GameItem d, GameItem t)
            {
                return RunSession.Active ? Loc.T("nightrun.turret.upgrade_shop") : Loc.T("nightrun.turret.no_node", DragRules.Name(t), DragRules.Name(d));
            }
        }
    }
}
