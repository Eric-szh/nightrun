using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static class AllyGear
    {
        private static ModBook Mods { get { return ModRegistry.Now; } }

        internal static AllyItemDef DefOf(GameItem item) { return item != null && Mods.HasAllyItems ? Mods.AllyItemOf(item.identifier) : null; }


        internal static bool InUtility(GameItem item)
        {
            AllyItemDef d = DefOf(item);
            return d != null && (d.From & PackFrom.Utility) != 0;
        }


        internal static bool PowersOne(GameItem cell)
        {
            if (!Mods.HasAllyItems) return false;
            foreach (GameItem up in Around(cell, false)) { AllyItemDef d = DefOf(up); if (d != null && d.Cell) return true; }
            return false;
        }


        internal static bool EatsCells() { return Mods.HasAllyItems && Held().Exists(x => DefOf(x).Cell); }


        internal static bool Carrying() { return Mods.HasAllyItems && Held().Exists(x => Where(x) != PackFrom.None); }


        internal static List<GameItem> Weapons() { return Mods.HasAllyItems ? Held().FindAll(x => DefOf(x).Weapon && Where(x) != PackFrom.None) : new List<GameItem>(); }


        internal static string Names(List<GameItem> items) { return string.Join(Rules.Loc.T("nightrun.elite.sep"), items.ConvertAll(x => x.name).ToArray()); }


        private static AllyPack PackOf(GameItem item) { return RunSession.Current != null && RunSession.PackBag != null ? AllyPacksState.Of(RunSession.PackBag, item.uniqueId) : null; }


        internal static bool IsAway(GameItem item) { AllyPack p = PackOf(item); return p != null && p.Away; }


        internal static Unit OnField(GameItem item)
        {
            Battle b = RunSession.Current;
            AllyPack p = PackOf(item);
            return p != null ? AllyItems.UnitOf(b, p) : null;
        }

        private static List<GameItem> Held() { return ItemPlaces.Ask(PlaceRules.AllyPacks).List(x => DefOf(x) != null); }

        private static PackFrom Where(GameItem item)
        {
            switch (ItemPlaces.Find(item))
            {
                case Spot.Utility: return PackFrom.Utility;
                case Spot.Backpack: return PackFrom.Backpack;
                case Spot.Pocket1: case Spot.Pocket2: case Spot.Extra: return PackFrom.Pocket;
                default: return PackFrom.None;
            }
        }




        internal static void Pull(string when)
        {
            StateBag bag = RunSession.PackBag;
            if (bag == null || !Mods.HasAllyItems) return;
            Push(when);
            List<GameItem> held = Held();
            if (held.Count == 0 && AllyPacksState.In(bag).Count == 0) return;
            bool spares = PutCellsBack(bag, held);
            var seen = new List<PackSeen>();
            foreach (GameItem it in held)
            {
                GameItem cell = DefOf(it).Cell ? GameBridge.CellIn(it) : null;
                seen.Add(new PackSeen { No = it.uniqueId, Item = it.identifier, Where = Where(it), Thing = it, Marks = RegisteredTree.MarksOn(it), Cell = cell != null ? GameBridge.ChargeOf(cell, RunSession.Config) : default(CellCharge) });
            }
            int had = AllyPacksState.In(bag).Count;
            RunSession.RecMark("带着的友方物品");
            if (spares) RunSession.RereadSpares();
            AllyItems.Sync(bag, Mods, seen);
            foreach (GameItem it in held) RunSession.NoteStuck(AllyPacksState.Of(bag, it.uniqueId), it);
            RunSession.RecFlush();
            foreach (GameItem it in held)
            {
                AllyPack p = AllyPacksState.Of(bag, it.uniqueId);
                if (p != null && !p.Away) Know(p, GameBridge.CellIn(it));
            }
            if (AllyPacksState.In(bag).Count != had) ProbeLog.Line("[友方物品] " + when + "：带着 " + AllyPacksState.In(bag).Count + " 件");
            Show(held);
        }


        internal static void Push(string when)
        {
            StateBag bag = RunSession.PackBag;
            if (bag == null || !Mods.HasAllyItems || AllyPacksState.In(bag).Count == 0) return;
            long now = Stamp(bag);
            if (now == _pushed && !NewCells()) return;
            List<GameItem> held = Held();
            MoveCells(held);
            RunSession.RecMark("友方物品写回");
            foreach (AllyPack p in AllyPacksState.In(bag))
            {
                GameItem it = held.Find(x => x.uniqueId == p.No);
                if (it == null) continue;
                Spend(p, it);
                if (p.Unsaved && p.At != PackAt.Field) ProbeLog.Line("[友方物品] " + when + "：" + it.identifier + "（uniqueId " + p.No + "）剩 " + p.Hp + " 点生命，现在 " + p.At);
                AllyItems.WriteBack(Mods, p, it);
            }
            RunSession.RecFlush();
            Show(held);
            _pushed = Stamp(bag);
        }


        private sealed class Known { internal GameItem Cell; internal int Energy; }
        private static readonly Dictionary<long, Known> _known = new Dictionary<long, Known>();

        private static void Know(AllyPack p, GameItem cell)
        {
            Known k;
            if (!_known.TryGetValue(p.No, out k)) _known[p.No] = k = new Known();
            k.Cell = cell;
            k.Energy = p.Cell.Energy;
        }


        private static void KnowNew(AllyPack p, GameItem cell)
        {
            Know(p, cell);
            if (cell != null) _known[p.No].Energy = GameBridge.ChargeOf(cell, RunSession.Config).Energy;
        }


        private static void Spend(AllyPack p, GameItem it)
        {
            Known k;
            if (!p.HasCell || !_known.TryGetValue(p.No, out k) || k.Cell == null || k.Energy == p.Cell.Energy || GameBridge.CellIn(it) != k.Cell) return;
            CellCharge now = GameBridge.ChargeOf(k.Cell, RunSession.Config);
            PowerHelper.SetPowerSourceAt(k.Cell, Math.Max(0, Math.Min(now.MaxEnergy, now.Energy - (k.Energy - p.Cell.Energy))));
            k.Energy = p.Cell.Energy;
        }






        private static bool PutCellsBack(StateBag bag, List<GameItem> held)
        {
            bool spares = false, shut = RunSession.Fighting && !RunSession.GearOpenInRoom;
            foreach (GameItem it in held)
            {
                AllyPack p = AllyPacksState.Of(bag, it.uniqueId);
                Known k;
                if (p == null || !DefOf(it).Cell || !_known.TryGetValue(p.No, out k)) continue;
                GameItem now = GameBridge.CellIn(it);
                if (now == k.Cell) continue;
                spares = true;
                if (!p.Away && !shut || now == null) continue;
                string how = GameBridge.UndoCellIn(new HandOption { Item = it, CellItem = k.Cell }, now);
                ProbeLog.Line("[友方物品] " + it.identifier + " 不能动的时候里面的电池被换成 " + now.identifier + "，换回去：" + how);
            }
            return spares;
        }

        private static long _pushed;


        private static long Stamp(StateBag bag)
        {
            long h = 17;
            foreach (AllyPack p in AllyPacksState.In(bag)) h = unchecked((((h * 31 + p.No) * 31 + (int)p.At) * 31 + p.Cell.Energy) * 31 + (p.Unsaved ? 1 : 0));
            return h;
        }

        private static Battle _cellsOf;
        private static int _cellsDone;


        private static bool NewCells()
        {
            Battle b = RunSession.Current;
            int n = 0;
            if (b != null) foreach (BattleEvent e in b.Events) if (e.Type == Rules.EventType.AllyCell) n++;
            return n > (b == _cellsOf ? _cellsDone : 0);
        }


        private static void MoveCells(List<GameItem> held)
        {
            Battle b = RunSession.Current;
            if (b == null) return;
            if (b != _cellsOf) { _cellsOf = b; _cellsDone = 0; }
            int n = 0;
            foreach (BattleEvent e in b.Events)
            {
                if (e.Type != Rules.EventType.AllyCell || ++n <= _cellsDone) continue;
                Unit who = b.Units.Find(u => u.Id == e.UnitId);
                AllyPack p = who != null ? AllyItems.PackOf(b, who) : null;
                GameItem it = p != null ? held.Find(x => x.uniqueId == p.No) : null;
                int left = e.From.X, pick = e.Amount;
                ProbeLog.Try("友方换电池", () => { RunSession.SwapPackCell(it, pick, left); if (it != null) KnowNew(p, GameBridge.CellIn(it)); });
            }
            _cellsDone = n;
        }




        private sealed class Hold
        {
            internal Func<GameItem, GameInventory, bool> Was;

            internal bool May(GameItem item, GameInventory inv)
            {
                if (Was != null && !Was(item, inv)) return false;
                AllyPack p = GameBridge.SwappingCell ? null : LockedBy(item);
                if (p == null) return true;

                if (Input.anyKey) GearWindow.LockHint(Loc.T(p.At == PackAt.Room ? "nightrun.gear.ally_left" : "nightrun.gear.ally_out", item.name));
                return false;
            }
        }


        private sealed class HoldIn
        {
            internal GameItem Of;
            internal Func<GameItem, GameInventory, bool> Was;

            internal bool May(GameItem item, GameInventory inv) { return (Was == null || Was(item, inv)) && (GameBridge.SwappingCell || LockedBy(Of) == null); }
        }


        private sealed class HoldStack
        {
            internal Func<GameItem, GameItem, bool> Was;

            internal bool May(GameItem placed, GameItem more) { return Was(placed, more) && LockedBy(placed) == null && LockedBy(more) == null; }
        }


        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> Hooked = new System.Runtime.CompilerServices.ConditionalWeakTable<object, object>();

        private static bool Fresh(object o)
        {
            object x;
            if (Hooked.TryGetValue(o, out x)) return false;
            Hooked.Add(o, o);
            return true;
        }


        private static AllyPack LockedBy(GameItem item)
        {
            StateBag bag = RunSession.PackBag;
            if (bag == null || item == null) return null;
            foreach (AllyPack p in AllyPacksState.In(bag))
                if (p.Away && p.Item != null && (item.uniqueId == p.No || Around(item, true).Exists(x => x.uniqueId == p.No))) return p;
            return null;
        }


        private static List<GameItem> Around(GameItem item, bool kids)
        {
            List<GameItem> l = kids ? new List<GameItem>(GameBridge.Kids(item, "友方物品里面的")) : new List<GameItem>();
            for (GameItem up = RunSession.ParentOf(item); up != null && l.Count < 200; up = RunSession.ParentOf(up)) l.Add(up);
            return l;
        }

        private static void Show(List<GameItem> held)
        {
            foreach (GameItem it in held)
            {
                GameItem x = it;
                _names[it.uniqueId] = it.name;
                ProbeLog.Try("友方物品锁上", () =>
                {
                    HoldOn(x);
                    foreach (GameItem y in Around(x, true)) HoldOn(y);
                    bool away = LockedBy(x) != null;
                    Dim(x, away);
                    Shut(x, away);
                    foreach (GameItem y in GameBridge.Kids(x, "友方物品里面的")) Shut(y, away);
                });
            }
        }

        private static void HoldOn(GameItem item)
        {
            if (item == null) return;
            if (Fresh(item))
            {
                item.mayInventoryRemoveItemFunc = new Hold { Was = item.mayInventoryRemoveItemFunc }.May;
                if (item.mayStackItemFunc != null) item.mayStackItemFunc = new HoldStack { Was = item.mayStackItemFunc }.May;
            }
            if (item.contentWindow == null) return;
            foreach (GameInventory inv in GraphUtils.FindAllChildrenType<GameInventory>(item.contentWindow))
                if (Fresh(inv)) inv.mayInventoryAddItemFunc = new HoldIn { Of = item, Was = inv.mayInventoryAddItemFunc }.May;
        }


        private static void Shut(GameItem item, bool on)
        {
            PixelWindow w = item != null ? item.contentWindow : null;
            if (w == null) return;
            if (on) { if (!w.isLocked) { w.Lock(); _shut.Add(w); } }
            else if (_shut.Remove(w)) w.Unlock();
        }
        private static readonly HashSet<PixelWindow> _shut = new HashSet<PixelWindow>();

        private static void Dim(GameItem item, bool on)
        {
            var el = item as GameItemElement;
            RectTransform r = el != null ? el.rectTransform : null;
            if (r == null) return;
            CanvasGroup g = r.GetComponent<CanvasGroup>();
            if (g == null && !on) return;
            if (g == null) g = r.gameObject.AddComponent<CanvasGroup>();
            float want = on ? 0.4f : 1f;
            if (g.alpha != want) g.alpha = want;
        }


        internal static void TripOver()
        {
            _known.Clear();
            _pushed = 0;
            if (Mods.HasAllyItems) Show(Held());
            foreach (PixelWindow w in _shut) if (w != null) w.Unlock();
            _shut.Clear();
        }




        internal static List<GameItem> Left()
        {
            StateBag bag = RunSession.LastBag;
            if (bag == null || !Mods.HasAllyItems) return new List<GameItem>();
            return Held().FindAll(x => { AllyPack p = AllyPacksState.Of(bag, x.uniqueId); return p != null && p.At == PackAt.Room && !DefOf(x).Kept; });
        }


        internal static string NameOf(AllyPack p)
        {
            string s;
            return _names.TryGetValue(p.No, out s) ? s : GameBridge.VanillaItemName(p.Item);
        }
        private static readonly Dictionary<long, string> _names = new Dictionary<long, string>();
    }

    internal static partial class RunSession
    {

        internal static StateBag PackBag { get { return Active ? LastBag : null; } }


        internal static StateBag LastBag { get { return _battle != null ? _battle.Hero.States : _state != null ? _state.States : null; } }


        internal static void SwapPackCell(GameItem item, int pick, int left)
        {
            GameItem fresh = _carried.Book.TakeCell(pick);
            if (item == null || fresh == null) { ProbeLog.Line("!! [友方物品] 规则里换了电池，原物没找到（" + (item == null ? "那一件" : "备用电池第 " + pick + " 块") + "）"); return; }
            GameItem old = GameBridge.CellIn(item);
            if (old != null && GameBridge.ChargeOf(old, Cfg).Energy > left) PowerHelper.SetPowerSourceAt(old, left);
            string how;
            bool ok = GameBridge.TradeCells(item, old, fresh, out how);
            if (old != null && GameBridge.ChargeOf(old, Cfg).Shots > 0 && GameBridge.CellIn(item) != old) _carried.Book.AddCell(old);
            ProbeLog.Line((ok ? "" : "!! ") + "[友方物品] " + item.identifier + " 换电池（" + how + "）：装上 " + fresh.identifier + (old != null ? "，换下 " + old.identifier + "（剩 " + left + "）" : "") + (ok ? "" : "，没装进去"));
        }


        internal static void NoteStuck(AllyPack p, GameItem item)
        {
            if (p == null) return;
            GameItem old = GameBridge.CellIn(item);
            int best = _battle != null ? AllyItems.FullestCell(_battle.Hero.Cells) : -1;
            p.CellStuck = best >= 0 && _carried != null && GameBridge.CellStuck(old, _carried.Book.CellAt(best)) ? old.name : null;
        }


        internal static void RereadSpares()
        {
            if (_carried == null) return;
            _carried.Book.Cells(CellRules.SlotChanged);
            _carried.Book.CopyToRoom(false);
        }


        internal static string LeftWarning()
        {
            AllyGear.Pull("撤离前");
            var lines = new List<string>();
            foreach (GameItem it in AllyGear.Left())
            {
                RouteNode at = _route != null ? _route.Nodes.Find(n => LeftIn(n, it.uniqueId)) : null;
                lines.Add(at != null ? Loc.T("nightrun.run.left_item", it.name, KindName(at)) : it.name);
            }
            return lines.Count == 0 ? "" : "\n\n" + Loc.T("nightrun.run.left_warning") + "\n" + string.Join("\n", lines.ToArray());
        }

        private static bool LeftIn(RouteNode n, long no) { return n.Memory != null && n.Memory.Allies != null && Array.Exists(n.Memory.Allies, a => a.Pack == no && !a.Hid); }


        internal static bool LeftAny(RouteNode n)
        {
            return _state != null && n != null && n.Memory != null && n.Memory.Allies != null && Array.Exists(n.Memory.Allies, a => Stays(a) != null);
        }

        private static AllyPack Stays(AllyStart a)
        {
            AllyPack p = a.Pack != 0 && !a.Hid ? AllyPacksState.Of(_state.States, a.Pack) : null;
            return p != null && p.At == PackAt.Room ? p : null;
        }


        internal static string LeftHere(RouteNode n)
        {
            if (!LeftAny(n)) return null;
            var names = new List<string>();
            foreach (AllyStart a in n.Memory.Allies) if (Stays(a) != null) names.Add(AllyGear.NameOf(Stays(a)));
            return Loc.T("nightrun.route.left_here", string.Join(Loc.T("nightrun.elite.sep"), names.ToArray()));
        }
    }
}
