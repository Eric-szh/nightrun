using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal abstract class DragRule
    {

        public abstract string Tag { get; }

        public abstract bool IsDragged(GameItem dragged);

        public abstract bool IsTarget(GameItem target);

        public abstract bool Can(GameItem dragged, GameItem target);

        public abstract bool Do(GameItem dragged, GameItem target);

        public abstract string Refusal(GameItem dragged, GameItem target);

        public abstract string Why(GameItem dragged, GameItem target);

        public virtual bool Kept(GameItem target) { return true; }

        public virtual bool Expected(GameItem dragged, GameItem target) { return false; }
    }












    internal static class DragRules
    {
        public static readonly DragRule[] All = { new LiningRepair.Rule(), new IngotRepair.Rule(), new RoundsMerge.Rule(), new OreUse.HoneRule(), new MyArm.SwapRule(), new UpgradeTree.Rule(), new GearCase.Rule(), new TurretRepair.BodyRule(), new TurretRepair.ArmorRule(), new TurretUpgrade.SmallRule(), new RatPackDrag.Rule(), new RatBlueBlood.Rule() };


        internal static void RepairedTip(TipSink b) { b.AddLine(Loc.T("nightrun.tip.armor_repaired"), color: RenderHandler.ColorPalette.Cyan, keep: true); }


        internal static int UseOne(GameItem stack)
        {
            string id = GameBridge.MaterialId(stack);
            int have = GameBridge.UnitsAs(stack, id);
            GameBridge.UseAs(stack, id, 1);
            return have;
        }

        private static DragRule Find(GameItem dragged, GameItem target)
        {
            if (dragged == null || target == null || dragged == target) return null;
            foreach (DragRule r in All)
                if (r.IsDragged(dragged) && r.IsTarget(target)) return r;
            return null;
        }

        private static bool IsAnyTarget(GameItem item) { return item != null && All.Any(r => r.IsTarget(item)); }


        private static bool IsAnyDragged(GameItem item)
        {
            if (item == null) return false;
            foreach (DragRule r in All)
                if (r.IsDragged(item)) return true;
            return false;
        }


        private static bool Settling(GameItem dragged) { return RunSession.RoomSettling && BattleView.RefuseSettling(null, dragged.identifier); }

        private static bool Owned(GameItem a, GameItem b) { return GeneralHelper.IsItemEffectivelyOwned(a) && GeneralHelper.IsItemEffectivelyOwned(b); }

#if !NR_RELEASE

        internal static GameItem DevSingleDrag;
#endif


        private static bool SingleDrag(GameItem dragged)
        {
#if !NR_RELEASE
            if (DevSingleDrag == dragged) return true;
#endif
            ItemMouseDragHandler h = ItemMouseDragHandler.current;
            return h != null && h.IsDraggingItem && h.GetCurrentItem() == dragged;
        }




        private sealed class Hook
        {
            private int _onFlushFrame = -1;


            public bool May(GameItem source, GameItem target)
            {
                DragLag.Enter();
                try { return MayIn(source, target); }
                finally { DragLag.Leave(); }
            }
            public bool Can(GameItem source, GameItem target)
            {
                DragLag.Enter();
                try { return CanIn(source, target); }
                finally { DragLag.Leave(); }
            }
            private bool MayIn(GameItem source, GameItem target)
            {
                DragRule r = Find(source, target);
                if (r == null)
                    return !Others(target.mayItemTargetThisFunc)
                        && (Says(source.mayItemTargetItemFunc, source, target) || Says(target.mayItemTargetItemFunc, source, target) || Says(source.mayThisTargetItemFunc, source, target));
                bool ok = r.Can(source, target);
                if (!ok) NoteRefused(r, source, target);
                return ok;
            }
            private bool CanIn(GameItem source, GameItem target)
            {
                DragRule r = Find(source, target);
                if (r == null)
                    return !Others(target.canItemTargetThisFunc)
                        && (Says(source.canItemTargetItemFunc, source, target) || Says(target.canItemTargetItemFunc, source, target) || Says(source.canThisTargetItemFunc, source, target));
                return r.Can(source, target);
            }




            private static bool Others(Func<GameItem, GameItem, bool> group)
            {
                if (group == null) return false;
                foreach (Delegate d in group.GetInvocationList())
                    if (d.Target != Instance) return true;
                return false;
            }
            private static bool Says(Func<GameItem, GameItem, bool> group, GameItem source, GameItem target)
            {
                if (group == null) return false;
                foreach (Delegate d in group.GetInvocationList())
                    if (((Func<GameItem, GameItem, bool>)d)(source, target)) return true;
                return false;
            }
            public void On(GameItem source, GameItem target)
            {

                DragRule r = Find(source, target);
                if (r == null || SingleDrag(source) || Settling(source)) return;
                ProbeLog.Try("拖放：" + r.Tag, () =>
                {
                    bool owned = Owned(source, target);
                    if (owned && r.Can(source, target) && Run(r, source, target)) return;
                    ProbeLog.Line("[" + r.Tag + "] 框选或点选落在" + target.identifier + "上没做：" + (owned ? r.Why(source, target) : "不是玩家的东西"));
                });

                if (Time.frameCount != _onFlushFrame) { _onFlushFrame = Time.frameCount; ProbeLog.Flush(); }
            }
        }

        private static readonly Hook Instance = new Hook();








        private sealed class Yield
        {
            private readonly Func<GameItem, GameItem, bool> _own;
            public Yield(Func<GameItem, GameItem, bool> own) { _own = own; }
            public bool Ask(GameItem source, GameItem target)
            {
                if (_own(source, target)) return true;
                DragLag.Enter();
                try
                {
                    DragRule r = Find(source, target);
                    return r != null && r.Can(source, target);
                }
                finally { DragLag.Leave(); }
            }
        }


        public static void OpenDragged(GameItem dragged)
        {
            if (!IsAnyDragged(dragged)) return;
            dragged.mayThisTargetItemFunc = Wrap(dragged.mayThisTargetItemFunc);
            dragged.canThisTargetItemFunc = Wrap(dragged.canThisTargetItemFunc);
            dragged.mayItemTargetItemFunc = Wrap(dragged.mayItemTargetItemFunc);
            dragged.canItemTargetItemFunc = Wrap(dragged.canItemTargetItemFunc);
        }

        private static Func<GameItem, GameItem, bool> Wrap(Func<GameItem, GameItem, bool> f)
        {
            if (f == null) return null;
            Delegate[] list = f.GetInvocationList();
            if (list.All(d => d.Target is Yield)) return f;
            return (Func<GameItem, GameItem, bool>)Delegate.Combine(list
                .Select(d => d.Target is Yield ? d : (Delegate)new Func<GameItem, GameItem, bool>(new Yield((Func<GameItem, GameItem, bool>)d).Ask))
                .ToArray());
        }


        public static bool Has(GameItem target)
        {
            Func<GameItem, GameItem, bool> f = target != null ? target.mayItemTargetThisFunc : null;
            return f != null && f.GetInvocationList().Any(d => d.Target == Instance);
        }


        public static bool Attach(GameItem target)
        {
            OpenDragged(target);
            if (!IsAnyTarget(target)) return false;
            if (target.contentWindow == null && UpgradeTrees.Of(target) != null) UpgradeTree.HookOpen(target);
            if (GearWindow.AttachVestGuard(target)) ProbeLog.Line("[护甲] 背心板槽套上了第二块板的拦截：" + target.uniqueId);
            StartEnsure();
            if (Has(target)) return false;
            target.mayItemTargetThisFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(target.mayItemTargetThisFunc, new Func<GameItem, GameItem, bool>(Instance.May));
            target.canItemTargetThisFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(target.canItemTargetThisFunc, new Func<GameItem, GameItem, bool>(Instance.Can));
            target.onItemTargetThisFunc = (Action<GameItem, GameItem>)Delegate.Combine(target.onItemTargetThisFunc, new Action<GameItem, GameItem>(Instance.On));
            return true;
        }



        private const float EnsureEvery = 1f;
        private static bool _ensuring;
        private static int _lateAttached;

        private static void StartEnsure()
        {
            if (_ensuring) return;
            _ensuring = true;
            ModHelper.Delay(NightRunMod.Id, EnsureEvery, EnsureTick);
        }

        private static void EnsureTick()
        {
            long hitchT0 = Hitch.Now(), perfT0 = PerfMeter.Now();
            ProbeLog.Try("拖放回调：定时补", () =>
            {
                int n = 0;
                var where = new List<string>();
                EmporiumEntry e = EmporiumEntry.Instance;
                List<GameItem> all = e != null ? e.GetAllItems() : null;
                if (all != null)
                    foreach (GameItem it in all)
                        if (Attach(it)) { n++; where.Add(it.identifier); }
                foreach (GameItem g in GearWindow.Items())
                    foreach (GameItem it in GameBridge.SelfAndKids(g, "拖放回调"))
                        if (Attach(it)) { n++; where.Add(it.identifier + "（装备窗口）"); }
                if (n > 0)
                {
                    _lateAttached += n;
                    ProbeLog.Line("[拖放] 定时补上回调 " + n + " 件：" + string.Join("、", where.ToArray()) + (RunSession.Active ? "（夜行途中）" : "（店里）") + "，本局共补 " + _lateAttached + " 件");
                }
            });
            Hitch.Add(Hitch.DragScan, hitchT0);
            PerfMeter.Add("定时补拖放", perfT0);
            ModHelper.Delay(NightRunMod.Id, EnsureEvery, EnsureTick);
        }



        private static readonly HashSet<string> _refusedOnce = new HashSet<string>();
        private static readonly Queue<string> _refusedOrder = new Queue<string>();
        private const int RefusedOnceMax = 4096;

        private static void NoteRefused(DragRule r, GameItem dragged, GameItem target)
        {
            if (r.Expected(dragged, target)) return;
            string why = r.Why(dragged, target);
            string key = dragged.uniqueId + "|" + target.uniqueId + "|" + why;
            if (!_refusedOnce.Add(key)) return;
            _refusedOrder.Enqueue(key);
            if (_refusedOrder.Count > RefusedOnceMax) _refusedOnce.Remove(_refusedOrder.Dequeue());

            ProbeLog.Line((r.Refusal(dragged, target) != null ? "[" : "!! [") + r.Tag + "] 原版问了能不能拖到" + target.identifier + "上：" + why);
        }



#if !NR_RELEASE

        internal static bool DevNoKeptCheck;
#endif

        private static bool Run(DragRule r, GameItem dragged, GameItem target)
        {
            if (!r.Do(dragged, target)) return false;
#if !NR_RELEASE
            if (DevNoKeptCheck) return true;
#endif
            ModHelper.Delay(NightRunMod.Id, 1f, () => ProbeLog.Try("拖放：做完核对", () =>
            {
                if (target == null || r.Kept(target)) return;
                ProbeLog.Line("!! [" + r.Tag + "] 一秒前做成的又没了（" + target.identifier + "，" + r.Why(null, target) + "），像是别的模组改回去的。" + DragSuspects.Short());
                ProbeLog.Flush();
            }));
            return true;
        }



        internal sealed class Drop
        {
            public DragRule Rule;
            public GameItem Dragged, Target;
            public GameInventory Parent, TargetParent;
            public int Units;
        }


        public static bool Watches(GameItem dragged) { return IsAnyDragged(dragged); }


        public static Drop Capture(GameItem dragged, GameItem target)
        {
            DragRule r = Find(dragged, target);
            if (r == null) return null;
            return new Drop { Rule = r, Dragged = dragged, Target = target, Parent = dragged.parentInventory, TargetParent = target.parentInventory, Units = dragged.unitCount };
        }


        public static string Finish(Drop d)
        {
            if (d == null || d.Target == null) return "不是要看的拖放";
            DragRule r = d.Rule;
            if (d.Dragged == null || d.Dragged.parentInventory != d.Parent || d.Dragged.unitCount < d.Units)
            {
                ProbeLog.Line("[" + r.Tag + "] 松手在" + d.Target.identifier + "上，拖的东西少了或挪了地方（别的处理拿走了），长夜不做。" + DragSuspects.Short());
                return "拖的东西被别的处理拿走，不做";
            }
            if (d.Target.parentInventory != d.TargetParent)
            {
                ProbeLog.Line("[" + r.Tag + "] 松手在" + d.Target.identifier + "上，目标少了或挪了地方（别的处理拿走了），长夜不做。" + DragSuspects.Short());
                return "目标被别的处理拿走，不做";
            }

            if (d.Dragged.forceDisableUse) return "拖的东西被禁用（forceDisableUse），不做";
            if (GameMaster.current != null && GameMaster.current.InCombat() && !d.Dragged.canUseOutsideCombat) return "原版战斗中，不做";
            if (Settling(d.Dragged)) return "动画在播，不做";

            bool owned = Owned(d.Dragged, d.Target);
            if (owned && r.Can(d.Dragged, d.Target))
            {
                if (Run(r, d.Dragged, d.Target)) return "做了";
                ProbeLog.Line("!! [" + r.Tag + "] 松手在" + d.Target.identifier + "上，该做的没做成：" + r.Why(d.Dragged, d.Target) + "。" + DragSuspects.Short());
                return "不对：该做的没做成";
            }
            string text = r.Refusal(d.Dragged, d.Target)
                ?? GameText.Mechanic("mech_drag_cant_use_on", Name(d.Dragged), Name(d.Target));
            Notify(text, r.Why(d.Dragged, d.Target) + (owned ? "" : "，原版不认是玩家的"));
            return "提示：" + text;
        }

        public static string Name(GameItem item)
        {
            try { return item.GetDisplayName(false); }
            catch (Exception) { return item.identifier; }
        }

        private static void Notify(string text, string why)
        {
            ProbeLog.Line("[拖放] 提示条：" + text + "（" + why + "）");
            Toast.Bad(text);
        }
    }


    internal static class DragSuspects
    {
        private static string _last;



        private static IEnumerable<KeyValuePair<string, Func<MethodBase>>> Methods()
        {
            yield return M("ItemMouseDragHandler.StartDrag", () => AccessTools.Method(typeof(ItemMouseDragHandler), "StartDrag"));
            yield return M("ItemMouseDragHandler.Drag", () => AccessTools.Method(typeof(ItemMouseDragHandler), "Drag"));
            yield return M("ItemMouseDragHandler.OnEventRelease", () => AccessTools.Method(typeof(ItemMouseDragHandler), "OnEventRelease"));
            yield return M("ItemMouseDragHandler.EndDrag", () => AccessTools.Method(typeof(ItemMouseDragHandler), "EndDrag"));
            yield return M("GameItem.MayTarget", () => AccessTools.Method(typeof(GameItem), "MayTarget"));
            yield return M("GameItem.CanTarget", () => AccessTools.Method(typeof(GameItem), "CanTarget"));
            yield return M("GameItem.Target", () => AccessTools.Method(typeof(GameItem), "Target"));
            yield return M("GeneralHelper.IsItemEffectivelyOwned", () => AccessTools.Method(typeof(GeneralHelper), "IsItemEffectivelyOwned"));
            yield return M("GameGridInventory.TryInventorySlot", () => AccessTools.Method(typeof(GameGridInventory), "TryInventorySlot", new[] { typeof(GameItem), typeof(int), typeof(Vector2), typeof(GridShape), typeof(TagSystem) }));
            yield return M("GameGridScrollableInventory.TryInventorySlot", () => AccessTools.Method(typeof(GameGridScrollableInventory), "TryInventorySlot", new[] { typeof(GameItem), typeof(int), typeof(Vector2), typeof(GridShape), typeof(TagSystem) }));
            yield return M("GameSlotInventory.TryInventorySlot", () => AccessTools.Method(typeof(GameSlotInventory), "TryInventorySlot", new[] { typeof(GameItem), typeof(int), typeof(Vector2), typeof(GridShape), typeof(TagSystem) }));
        }

        private static KeyValuePair<string, Func<MethodBase>> M(string name, Func<MethodBase> find) { return new KeyValuePair<string, Func<MethodBase>>(name, find); }


        public static List<string> Collect()
        {
            var lines = new List<string>();
            foreach (KeyValuePair<string, Func<MethodBase>> m in Methods())
            {
                string name = m.Key;
                try
                {
                    MethodBase target = m.Value();
                    if (target == null) { lines.Add(name + "：原版里没找到"); continue; }
                    var info = Harmony.GetPatchInfo(target);
                    if (info == null) continue;
                    var found = new List<string>();
                    Add(found, "前缀", info.Prefixes);
                    Add(found, "后缀", info.Postfixes);
                    Add(found, "改指令", info.Transpilers);
                    Add(found, "兜底", info.Finalizers);
                    if (found.Count > 0) lines.Add(name + "：" + string.Join("；", found.ToArray()));
                }
                catch (Exception e) { lines.Add(name + "：查不了（" + e.GetType().Name + "）"); }
            }
            return lines;
        }

        private static void Add(List<string> into, string kind, IEnumerable<Patch> patches)
        {
            foreach (Patch p in patches)
            {
                Type at = p.PatchMethod.DeclaringType;
                into.Add(kind + " " + at.FullName + "." + p.PatchMethod.Name + "（" + p.owner + "，优先级 " + p.priority + "）");
            }
        }


        public static string Short()
        {
            List<string> lines = Collect();
            return lines.Count == 0 ? "没有别的模组补拖放" : "补了拖放的：" + string.Join(" | ", lines.ToArray());
        }


        public static void Report(string when)
        {
            List<string> lines = Collect();
            bool installed = DragWatch.Running;
            string all = installed + "\n" + string.Join("\n", lines.ToArray());
            if (all == _last) return;
            _last = all;
            ProbeLog.Line(installed ? "[拖放] " + when + "：每帧看松手在跑" : "!! [拖放] " + when + "：每帧看松手没挂上，长夜的拖放松手没反应");
            if (lines.Count == 0) ProbeLog.Line("[拖放] " + when + "：没有别的模组补拖放");
            foreach (string l in lines) ProbeLog.Line("[拖放] " + when + "：别的模组补过 " + l);
        }
    }
}
