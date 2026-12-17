using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{











    internal static class MedStack
    {
        public const int Max = 3;

        private static readonly HashSet<string> Ids = new HashSet<string>
        {
            "bandage_item", "hemostatic_bandage_item", "topical_bandage_item", "smelling_salt",
            "salve", "rubbing_alcohol", "blood_bag", "blue_blood_bag", "tilapia_skin_graft", "pure_white_injector",
        };

        private sealed class Mark { }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, Mark> _wired =
            new System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, Mark>();
        private static readonly List<WeakReference> _vests = new List<WeakReference>();
        private static GameItem _lastDrag;


        public static void AttachGrid(GameItem vest, GameGridInventory grid)
        {
            _vests.Add(new WeakReference(vest));
            Func<GameItem, GameInventory, bool> may = grid.mayInventoryAddItemFunc;
            grid.mayInventoryAddItemFunc = (it, inv) =>
            {
                bool ok = may == null || may(it, inv);
                if (ok) { Wire(it); WireKids(inv); }
                return ok;
            };
            grid.maxSlotAmountItemFunc = (it, inv, slot) =>
            {
                if (it == null) return 1;
                if (Ids.Contains(it.identifier)) return Max;
                return it.maxSlotAmountItemFunc != null ? int.MaxValue : 1;
            };
        }


        public static void OnDrag(GameItem dragged)
        {
            if ((object)dragged == _lastDrag) return;
            _lastDrag = dragged;
            if (dragged == null || !Ids.Contains(dragged.identifier)) return;
            Wire(dragged);
            for (int i = _vests.Count - 1; i >= 0; i--)
            {
                GameItem vest = _vests[i].Target as GameItem;
                if (vest == null) { _vests.RemoveAt(i); continue; }
                foreach (GameItem c in GameBridge.Kids(vest, "储物格里的")) Wire(c);
            }
        }

        private static void WireKids(GameInventory inv)
        {
            if (inv == null || inv.childItems == null) return;
            foreach (GameItem c in inv.childItems) Wire(c);
        }

        private static void Wire(GameItem item)
        {
            if (item == null || !Ids.Contains(item.identifier)) return;
            Mark m;
            if (_wired.TryGetValue(item, out m)) return;
            _wired.Add(item, new Mark());

            if (item.mayStackItemFunc == null) item.mayStackItemFunc = MayStack;
            if (item.maxSlotAmountItemFunc == null) item.maxSlotAmountItemFunc = (it, inv, slot) => InMedGrid(inv) ? Max : 1;
        }

        private static bool InMedGrid(GameInventory inv)
        {
            return inv != null && GearWindow.HasMedGrid(inv.GetParentItem());
        }


        private static bool MayStack(GameItem target, GameItem other)
        {
            if (target == null || other == null || target == other || target.identifier != other.identifier) return false;
            if (!InMedGrid(target.parentInventory)) return false;
            if (!Fresh(target) || !Fresh(other)) return false;
            if (!GeneralHelper.IsItemOwned(target) || !GeneralHelper.IsItemOwned(other)) return false;
            if (target.unitValue != other.unitValue) return false;
            bool hot = StolenHelper.IsStolenItem(target);
            if (hot != StolenHelper.IsStolenItem(other)) return false;
            return !hot || StolenHelper.GetFoundChance(target) == StolenHelper.GetFoundChance(other);
        }


        private static bool Fresh(GameItem item)
        {
            ItemKind kind;
            if (!GameBridge.MedKindOf(item.identifier, out kind)) return true;
            int full = ItemKinds.Uses(kind, RunSession.Config);
            return full <= 1 || GameBridge.UsesLeft(item, kind, RunSession.Config) >= full;
        }


        public static void CopyTo(GameItem from, GameItem piece)
        {
            if (!Ids.Contains(from.identifier)) return;
            Wire(piece);
            piece.unitValue = from.unitValue;
            if (StolenHelper.IsStolenItem(from) && !StolenHelper.IsStolenItem(piece))
            {
                StolenHelper.InitStolenItem(piece, StolenHelper.GetFoundChance(from));
                StolenHelper.SetHeat(piece, StolenHelper.GetFoundChance(from));
            }
        }
    }
}
