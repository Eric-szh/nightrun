using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal abstract partial class UpgradeTree
    {

        internal sealed class Step
        {
            public string Id, Label;
            public UpgradeNeed[] Needs;
            public int[] Have;
            public Action<GameItem, int[]> Keep;
            public Action<GameItem> Apply;
            public int Got { get { return UpgradeCost.Sum(Have); } }

            public bool Wants(Func<string, bool> ok)
            {
                for (int i = 0; i < Needs.Length; i++) if (Have[i] < Needs[i].Count && ok(Needs[i].Item)) return true;
                return false;
            }
        }


        protected struct Look
        {
            public string Name, Tip;
            public string After;
            public int[] Got;
            public bool Open;
            public bool Passed;
            public bool On, Again;
        }

        private static bool CanPut(UpgradeGraph.Node n, Look l) { return l.Open && UpgradeCost.Sum(l.Got) < UpgradeCost.Sum(n.Needs); }

        protected readonly UpgradeGraph Graph;

        protected GameItem Item;
        private GameItem _dragged;
        private List<UpgradeGraph.Node> _nodes = new List<UpgradeGraph.Node>();
        private UnityEngine.Vector2? _pageSize;
        private string _pageTitle;
        private Action<CustomUIBuilder> _page;

        protected UpgradeTree(string windowId, string prefix, int cols, int rows) { Graph = new UpgradeGraph(windowId, prefix, cols, rows, OnClosed); }




        public abstract bool Is(GameItem item);

        protected virtual bool Mine(GameItem item) { return item.parentInventory != null && GeneralHelper.IsItemEffectivelyOwned(item); }
        protected abstract string Title(GameItem item);
        protected abstract List<UpgradeGraph.Node> Layout(GameItem item);

        public abstract IEnumerable<UpgradeNeed[]> Costs();

        protected abstract Func<UpgradeGraph.Node, Look> LookAt(GameItem item);

        protected abstract Step Next(GameItem item, UpgradeGraph.Node n);

        protected abstract string ShopOnly { get; }

        protected virtual string NoUse(GameItem item, GameItem material) { return Loc.T("nightrun.turret.no_node", DragRules.Name(item), DragRules.Name(material)); }

        protected static string Either(List<string> names)
        {
            string all = null;
            foreach (string name in names) all = all == null ? name : Loc.T("nightrun.turret.either", all, name);
            return all;
        }

        protected virtual bool NightView { get { return false; } }

        protected virtual void Again(UpgradeGraph.Node n) { }

        protected virtual void Done(UpgradeGraph.Node n) { }

        protected virtual void Extra(CustomUIBuilder b) { }



        public bool IsOpen { get { return Graph.IsOpen; } }


        public void Open(GameItem item, GameItem dragged, bool toggle)
        {
            if (CustomUIManager.Instance == null || !Is(item) || !Mine(item)) return;
            if (IsOpen && Item == item)
            {
                if (toggle) { Close(); return; }
                _dragged = dragged;
                if (_page != null) Turn(null); else Refresh();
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
            Graph.Show(Title(Item), _nodes, OnClick, Extra);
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
                if (CanPut(n, l) && AskPick(n, Next(Item, n))) return;
                if (CanPut(n, l) && Put(Item, Next(Item, n), _dragged)) Done(n);
                else if (l.Again) Again(n);
                Refresh();
            });
            ProbeLog.Flush();
        }





        internal static bool Put(GameItem item, Step s, GameItem dragged, Dictionary<string, List<GameItem>> chosen = null)
        {
            if (RunSession.Active) return false;
            var add = new int[s.Needs.Length];
            for (int i = 0; i < add.Length; i++)
            {
                List<GameItem> mine;
                int want = s.Needs[i].Count - s.Have[i];
                add[i] = chosen != null && chosen.TryGetValue(s.Needs[i].Item, out mine) ? UpgradeStock.Use(mine, s.Needs[i].Item, want) : UpgradeStock.Take(s.Needs[i].Item, dragged, want);
            }
            int taken = UpgradeCost.Sum(add);
            if (taken == 0) return false;
            bool full;
            int[] have = UpgradeCost.Put(s.Needs, s.Have, add, out full);
            var log = new string[add.Length];
            for (int i = 0; i < add.Length; i++) log[i] = s.Needs[i].Item + " +" + add[i] + " " + (s.Have[i] + add[i]) + "/" + s.Needs[i].Count;
            s.Keep(item, have);
            MachineSound.Ratchet();
            if (full)
            {
                s.Apply(item);
                if (s.Label != null) Toast.Show(Loc.T("nightrun.arm.upgraded", s.Label), false);
            }
            ProbeLog.Line("[升级图] " + item.identifier + " " + s.Id + "：放入 " + string.Join("，", log) + (full ? "，升了" : ""));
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
            Graph.Paint(n =>
            {
                Look l = look(n);
                int got = UpgradeCost.Sum(l.Got), total = UpgradeCost.Sum(n.Needs);
                bool one = n.Needs.Length == 1;
                var counts = new string[n.Needs.Length];
                for (int i = 0; i < counts.Length; i++) counts[i] = l.Got[i] + "/" + n.Needs[i].Count;
                return new UpgradeGraph.Card
                {
                    Text = one ? Loc.T("nightrun.arm.menu_step", l.Name, got, total) : l.Name,
                    Counts = one ? null : counts,
                    Tip = Tip(n, l, own),
                    Got = got,
                    Total = total,
                    Open = l.Open,
                    Clickable = got >= total || !RunSession.Active && (l.Again || CanPut(n, l) && Next(Item, n).Wants(m => own[m] > 0 || UpgradeStock.Usable(_dragged, m))),
                    Passed = l.Passed,
                    On = l.On,
                    Again = l.Again && !RunSession.Active,
                };
            });
        }


        private static string Tip(UpgradeGraph.Node n, Look l, Dictionary<string, int> own)
        {
            var lines = new List<string> { l.Tip };
            if (UpgradeCost.Sum(l.Got) < UpgradeCost.Sum(n.Needs))
            {
                for (int i = 0; i < n.Needs.Length; i++)
                {
                    UpgradeNeed need = n.Needs[i];
                    lines.Add(Loc.T("nightrun.arm.tip_need", UpgradeGraph.NameOf(need.Item), need.Count, need.Count - l.Got[i], own[need.Item]));
                }
                if (l.After != null) lines.Add(Loc.T("nightrun.arm.tip_after", l.After));
            }
            return string.Join("\n", lines.ToArray());
        }


        private Dictionary<string, int> Own()
        {
            var ids = new HashSet<string>();
            foreach (UpgradeGraph.Node n in _nodes) foreach (UpgradeNeed need in n.Needs) ids.Add(need.Item);
            return UpgradeStock.Count(ids);
        }


        private string Summary(Func<UpgradeGraph.Node, string> more = null)
        {
            Func<UpgradeGraph.Node, Look> look = LookAt(Item);
            return string.Join("、", _nodes.ConvertAll(n => { Look l = look(n); return n.Key + " " + UpgradeCost.Sum(l.Got) + "/" + UpgradeCost.Sum(n.Needs) + (l.Open ? "" : "锁") + (more != null ? more(n) : ""); }).ToArray());
        }

#if !NR_RELEASE



        internal string DevState() { return !IsOpen ? "没开" : _page != null ? "别的页" : Summary(n => UpgradeGraph.DevClickable(n) ? "+" : ""); }
        internal UnityEngine.Vector2 DevAt { get { return Graph.DevAt; } }
        internal void DevMove(UnityEngine.Vector2 at) { Graph.DevMove(at); }
        internal bool DevPress(string id) { return Graph.DevPress(id); }
        internal string DevTip(string key) { UpgradeGraph.Node n = Graph.DevFind(key); return Tip(n, LookAt(Item)(n), Own()); }
        internal bool DevShowTip(string key) { UpgradeGraph.Node n = Graph.DevFind(key); return n != null && UpgradeGraph.DevShowTip(n, DevTip(key)); }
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
            public override bool IsDragged(GameItem d) { return UpgradeStock.IsMaterial(d.identifier) || UpgradeStock.IsMaterial(GameBridge.MaterialId(d)); }
            public override bool IsTarget(GameItem t) { return UpgradeTrees.Of(t) != null; }
            public override bool Can(GameItem d, GameItem t)
            {
                if (RunSession.Active) return false;
                UpgradeTree tree = UpgradeTrees.Of(t);
                Func<UpgradeGraph.Node, Look> look = tree.LookAt(t);
                string id = GameBridge.MaterialId(d);
                return tree.Layout(t).Exists(n => CanPut(n, look(n)) && tree.Next(t, n).Wants(m => UpgradeStock.Fits(d, id, m)));
            }
            public override bool Do(GameItem d, GameItem t) { UpgradeTrees.Of(t).Open(t, d, false); return true; }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "这种料现在没有能升的"; }
            public override string Refusal(GameItem d, GameItem t)
            {
                UpgradeTree tree = UpgradeTrees.Of(t);
                return RunSession.Active ? tree.ShopOnly : tree.NoUse(t, d);
            }
        }
    }


    internal static class UpgradeStock
    {
        private static object _book;
        private static HashSet<string> _materials;


        internal static bool IsMaterial(string id)
        {
            if (!ReferenceEquals(_book, ModRegistry.Now))
            {
                _book = ModRegistry.Now;
                _materials = new HashSet<string> { Electronics.Common, Electronics.Rare, Electronics.Hyper };
                foreach (UpgradeNeed[] needs in UpgradeTrees.Costs()) foreach (UpgradeNeed n in needs) _materials.Add(n.Item);
            }
            return _materials.Contains(id);
        }





        private static Dictionary<string, List<GameItem>> Spare(IEnumerable<string> ids)
        {
            var r = new Dictionary<string, List<GameItem>>();
            foreach (string id in ids) r[id] = new List<GameItem>();
            var held = new HashSet<GameItem>(ItemPlaces.List(PlaceRules.MaterialHeld));
            PlaceQuery<GameItem> spare = ItemPlaces.Ask(PlaceRules.SpareMaterial);
            foreach (GameItem it in spare.Gather())
            {
                List<GameItem> l;
                if (!r.TryGetValue(r.ContainsKey(it.identifier) ? it.identifier : GameBridge.MaterialId(it), out l) || held.Contains(it) || !spare.Is(it)) continue;
                List<GameItem> inside = it.FindAllChildItems();
                if (inside != null && inside.Count > 0) continue;
                l.Add(it);
            }
            foreach (string id in new List<string>(r.Keys)) r[id] = r[id].OrderBy(x => Special(x)).ThenBy(x => x.unitValue).ToList();
            return r;
        }


        internal static bool Special(GameItem it) { return it.IsTag(ModuleEffectHelper.MODULE_EFFECT1_TAG) || it.IsTag(ModuleEffectHelper.MODULE_EFFECT2_TAG) || OreUse.IsHoned(it); }

        internal static List<GameItem> All(string need) { return Spare(new[] { need })[need]; }

        internal static GameItem First(string id) { List<GameItem> l = Spare(new[] { id })[id]; return l.Count > 0 ? l[0] : null; }

        internal static Dictionary<string, int> Count(IEnumerable<string> ids)
        {
            var r = new Dictionary<string, int>();
            foreach (KeyValuePair<string, List<GameItem>> kv in Spare(ids))
            {
                int n = 0;
                foreach (GameItem it in kv.Value) n += GameBridge.UnitsAs(it, kv.Key);
                r[kv.Key] = n;
            }
            return r;
        }

#if !NR_RELEASE
        internal static int Owned(string id) { return Count(new[] { id })[id]; }
#endif


        internal static bool Usable(GameItem dragged, string need)
        {
            if (dragged == null || dragged.parentInventory == null) return false;
            string id = GameBridge.MaterialId(dragged);
            return Fits(dragged, id, need) && GeneralHelper.IsItemEffectivelyOwned(dragged);
        }


        internal static int Take(string need, GameItem dragged, int want)
        {
            if (want <= 0) return 0;
            List<GameItem> list = All(need);
            if (Usable(dragged, need)) { list.Remove(dragged); list.Insert(0, dragged); }
            return Use(list, need, want);
        }


        internal static bool Fits(GameItem dragged, string id, string need) { return dragged.identifier == need || id == need || Electronics.StandsFor(id, need); }


        private static string As(GameItem it, string need) { return Electronics.StandsFor(GameBridge.MaterialId(it), need) ? it.identifier : need; }


        internal static int Units(GameItem it, string need) { return GameBridge.UnitsAs(it, As(it, need)); }


        internal static int Use(List<GameItem> list, string need, int want)
        {
            int left = want;
            foreach (GameItem it in list)
            {
                if (left <= 0) break;
                int used = Math.Min(Units(it, need), left);
                GameBridge.UseAs(it, As(it, need), used);
                left -= used;
            }
            return want - left;
        }
    }


    internal static class UpgradeTrees
    {
        private static readonly UpgradeTree[] All = { MyArmGraph.It, TurretPartGraph.It, RegisteredTree.It };


        public static UpgradeTree Of(GameItem item) { return Array.Find(All, t => t.Is(item)); }

        public static IEnumerable<UpgradeNeed[]> Costs() { foreach (UpgradeTree t in All) foreach (UpgradeNeed[] c in t.Costs()) yield return c; }


        public static void Close() { foreach (UpgradeTree t in All) t.Close(); }
    }
}
