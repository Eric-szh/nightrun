using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal abstract class UpgradeTree
    {

        internal sealed class Step
        {
            public string Id, Label;
            public string Material;
            public int Count, Have;
            public Action<GameItem, int> Keep;
            public Action<GameItem> Apply;
        }


        protected struct Look
        {
            public string Name, Tip;
            public int Got, Total;
            public bool Open;
            public bool Passed;
            public bool On, Again;
            public bool CanPut { get { return Open && Got < Total; } }
        }

        protected readonly UpgradeGraph Graph;

        protected GameItem Item;
        private GameItem _dragged;
        private List<UpgradeGraph.Node> _nodes = new List<UpgradeGraph.Node>();
        private UnityEngine.Vector2? _pageSize;
        private string _pageTitle;
        private Action<CustomUIBuilder> _page;

        protected UpgradeTree(string windowId, string prefix, int cols, int rows) { Graph = new UpgradeGraph(windowId, prefix, cols, rows, OnClosed); }




        public abstract bool Is(GameItem item);

        protected abstract bool Mine(GameItem item);
        protected abstract string Title(GameItem item);
        protected abstract List<UpgradeGraph.Node> Layout(GameItem item);

        protected abstract Func<UpgradeGraph.Node, Look> LookAt(GameItem item);

        protected abstract Step Next(GameItem item, UpgradeGraph.Node n);

        protected abstract string ShopOnly { get; }

        protected abstract string NoUse(GameItem item, GameItem material);

        protected virtual bool NightView { get { return false; } }

        protected virtual void Again(UpgradeGraph.Node n) { }

        protected virtual void Done(UpgradeGraph.Node n) { }

        protected virtual void Extra(CustomUIBuilder b) { }



        public bool IsOpen { get { return Graph.IsOpen; } }


        public void Open(GameItem item, GameItem dragged, bool toggle)
        {
            if (CustomUIManager.Instance == null || !Is(item)) return;
            if (IsOpen && Item == item)
            {
                if (toggle) { Close(); return; }
                _dragged = dragged;
                Refresh();
                return;
            }
            Close();
            Item = item;
            _dragged = dragged;
            Build();
            MachineSound.Play("open_machine");
            ProbeLog.Line("[升级图] " + item.identifier + " 开了：" + Summary());
        }


        private void Build()
        {
            if (_page != null)
            {
                _nodes.Clear();
                Graph.ShowPage(_pageTitle ?? Title(Item), _page, _pageSize ?? Graph.Size);
                return;
            }
            _nodes = Layout(Item);
            Graph.Show(Title(Item), HaveText(Own()), _nodes, OnClick, Extra);
            Refresh();
        }


        protected void Turn(Action<CustomUIBuilder> page, UnityEngine.Vector2? size = null, string title = null)
        {
            _pageSize = size;
            _pageTitle = title;
            _page = page;
            Build();
        }


        protected void Switch(GameItem item)
        {
            Item = item;
            _dragged = null;
            Turn(null);
        }

        public void Close()
        {
            if (CustomUIManager.Instance == null || Item == null) return;

            if (!Graph.Shown) Item = null;
            OnClosed();
            Graph.Close();
        }

        private void OnClosed()
        {
            Graph.Forget();
            if (Item != null) MachineSound.Play("close_machine");
            Item = null;
            _dragged = null;
            _page = null;
            _nodes.Clear();
        }



        private void OnClick(UpgradeGraph.Node n)
        {
            ProbeLog.Try("升级图：点卡", () =>
            {
                if (!Mine(Item)) { Close(); return; }
                if (RunSession.Active) return;
                Look l = LookAt(Item)(n);
                if (l.CanPut && Put(Item, Next(Item, n), _dragged)) Done(n);
                else if (l.Again) Again(n);
                Refresh();
            });
            ProbeLog.Flush();
        }


        internal static bool Put(GameItem item, Step s, GameItem dragged)
        {
            if (RunSession.Active) return false;
            int need = Math.Max(0, s.Count - s.Have);
            int n = Electronics.Take(s.Material, dragged, need), have = s.Have + n;
            if (n == 0 && need > 0) return false;
            bool full = have >= s.Count;
            if (s.Keep != null) s.Keep(item, full ? 0 : have);
            if (n > 0) MachineSound.Ratchet();
            if (full)
            {
                s.Apply(item);
                if (s.Label != null) Toast.Show(Loc.T("nightrun.arm.upgraded", s.Label), false);
            }
            ProbeLog.Line("[升级图] " + item.identifier + " " + s.Id + "：放入 " + s.Material + " ×" + n + "，进度 " + have + "/" + s.Count + (full ? "，升了" : ""));
            ProbeLog.Flush();
            return true;
        }

        public void Refresh()
        {
            if (!IsOpen) return;
            if (!Mine(Item)) { Close(); return; }
            if (_page != null) { Build(); return; }
            Dictionary<string, int> own = Own();
            Func<UpgradeGraph.Node, Look> look = LookAt(Item);
            Graph.Paint(HaveText(own), n =>
            {
                Look l = look(n);
                return new UpgradeGraph.Card
                {
                    Text = Loc.T("nightrun.arm.menu_step", l.Name, l.Got, l.Total),
                    Tip = l.Tip,
                    Got = l.Got,
                    Total = l.Total,
                    Open = l.Open,
                    Clickable = l.Got >= l.Total || !RunSession.Active && (l.Again || l.Open && own[n.Material] > 0),
                    Passed = l.Passed,
                    On = l.On,
                    Again = l.Again && !RunSession.Active,
                };
            });
        }


        private static Dictionary<string, int> Own()
        {
            var own = new Dictionary<string, int>();
            foreach (string m in new[] { Electronics.Common, Electronics.Rare, Electronics.Hyper }) own[m] = Electronics.Owned(m);
            return own;
        }

        private static string HaveText(Dictionary<string, int> own) { return Loc.T("nightrun.arm.graph_have", own[Electronics.Common], own[Electronics.Rare], own[Electronics.Hyper]); }


        private string Summary(Func<UpgradeGraph.Node, string> more = null)
        {
            Func<UpgradeGraph.Node, Look> look = LookAt(Item);
            return string.Join("、", _nodes.ConvertAll(n => { Look l = look(n); return n.Key + " " + l.Got + "/" + l.Total + (l.Open ? "" : "锁") + (more != null ? more(n) : ""); }).ToArray());
        }

#if !NR_RELEASE



        internal string DevState() { return !IsOpen ? "没开" : _page != null ? "别的页" : Summary(n => UpgradeGraph.DevClickable(n) ? "+" : ""); }
        internal UnityEngine.Vector2 DevAt { get { return Graph.DevAt; } }
        internal void DevMove(UnityEngine.Vector2 at) { Graph.DevMove(at); }
        internal bool DevPress(string id) { return Graph.DevPress(id); }
        internal string DevTip(string key) { return LookAt(Item)(Graph.DevFind(key)).Tip; }
        internal bool DevShowTip(string key) { UpgradeGraph.Node n = Graph.DevFind(key); return n != null && UpgradeGraph.DevShowTip(n, LookAt(Item)(n).Tip); }
#endif




        internal static void HookOpen(GameItem item)
        {
            if (Hooked(item)) return;
            item.mayActivateSlotItemFunc = (Func<GameItem, GameInventory, SlotMarker, bool>)Delegate.Combine(item.mayActivateSlotItemFunc, new Func<GameItem, GameInventory, SlotMarker, bool>(MayOpen));
            item.canActivateSlotItemFunc = (Func<GameItem, GameInventory, SlotMarker, bool>)Delegate.Combine(item.canActivateSlotItemFunc, new Func<GameItem, GameInventory, SlotMarker, bool>(MayOpen));
            item.onActivateSlotItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(item.onActivateSlotItemFunc, new Action<GameItem, GameInventory, SlotMarker>(OnOpen));
            item.soundActivate = null;
        }

        private static bool Hooked(GameItem item)
        {
            Action<GameItem, GameInventory, SlotMarker> on = item.onActivateSlotItemFunc;
            return on != null && Array.Exists(on.GetInvocationList(), d => d.Method.DeclaringType == typeof(UpgradeTree));
        }

        internal static void UnhookOpen(GameItem item)
        {
            if (!Hooked(item)) return;
            item.mayActivateSlotItemFunc = (Func<GameItem, GameInventory, SlotMarker, bool>)Delegate.Remove(item.mayActivateSlotItemFunc, new Func<GameItem, GameInventory, SlotMarker, bool>(MayOpen));
            item.canActivateSlotItemFunc = (Func<GameItem, GameInventory, SlotMarker, bool>)Delegate.Remove(item.canActivateSlotItemFunc, new Func<GameItem, GameInventory, SlotMarker, bool>(MayOpen));
            item.onActivateSlotItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Remove(item.onActivateSlotItemFunc, new Action<GameItem, GameInventory, SlotMarker>(OnOpen));
            item.soundActivate = "light_click";
        }

        private static bool MayOpen(GameItem item, GameInventory inv, SlotMarker slot)
        {
            UpgradeTree t = UpgradeTrees.Of(item);
            return t != null && t.Mine(item);
        }

        private static void OnOpen(GameItem item, GameInventory inv, SlotMarker slot)
        {
            ProbeLog.Try("升级图：双击", () =>
            {
                UpgradeTree t = UpgradeTrees.Of(item);
                if (t == null || !t.Mine(item)) return;
                if (RunSession.Active && !t.NightView) Toast.Bad(t.ShopOnly);
                else t.Open(item, null, true);
            });
            ProbeLog.Flush();
        }




        internal sealed class Rule : DragRule
        {
            public override string Tag { get { return "开升级图"; } }
            public override bool IsDragged(GameItem d) { return Electronics.Is(d); }
            public override bool IsTarget(GameItem t) { return UpgradeTrees.Of(t) != null; }
            public override bool Can(GameItem d, GameItem t)
            {
                if (RunSession.Active) return false;
                UpgradeTree tree = UpgradeTrees.Of(t);
                Func<UpgradeGraph.Node, Look> look = tree.LookAt(t);
                return tree.Layout(t).Exists(n => n.Material == d.identifier && look(n).CanPut);
            }
            public override bool Do(GameItem d, GameItem t) { UpgradeTrees.Of(t).Open(t, d, false); return true; }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "这种元件现在没有能升的"; }
            public override string Refusal(GameItem d, GameItem t)
            {
                UpgradeTree tree = UpgradeTrees.Of(t);
                return RunSession.Active ? tree.ShopOnly : tree.NoUse(t, d);
            }
        }
    }


    internal static class UpgradeTrees
    {
        private static readonly UpgradeTree[] All = { MyArmGraph.It, TurretPartGraph.It, RegisteredTree.It };


        public static UpgradeTree Of(GameItem item) { return Array.Find(All, t => t.Is(item)); }


        public static void Close() { foreach (UpgradeTree t in All) t.Close(); }
    }
}
