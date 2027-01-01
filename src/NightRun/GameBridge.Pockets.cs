using System;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {

        internal static PocketThing PocketOf(Carried c, GameItem item, RulesConfig cfg, ItemPlaces.Look look)
        {
            if (item.uniqueId == 0) item.GetUniqueID();
            var t = new PocketThing
            {
                No = item.uniqueId, Id = item.identifier, Where = look.Find(item), Grid = look.Grid(item), Count = Math.Max(1, item.unitCount), Thing = item,
                Holds = SelfAndKids(item, "作者的函数查身上的东西").Count > 1,
                UnitsFor = word => Counter.UnitsFor(item, word),
            };
            ItemKind kind;
            int key, units, left, max;
            bool known = CountOf(item, out kind, out key, out units);
            if (known && key >= 0)
            {
                t.Full = PerItemOf(item);
                if (t.Count == 1) t.Uses = units;
                if (c.Book.Has(item)) t.AmmoKey = key;
                return t;
            }
            t.Kind = c.Book.KindOf(item);
            if (known && ItemKinds.Uses(kind, cfg) > 1)
            {
                t.Full = ItemKinds.Uses(kind, cfg);
                t.Uses = StackUses(item, kind, cfg);
            }
            else if (t.Count == 1 && RoundsLeft(item, out left, out max))
            {
                t.Full = max;
                t.Uses = left;
                t.Stays = !item.GetTagReadonly("USE_COUNT_DESTROY_ON_EMPTY_BOOL").GetBool();
            }
            return t;
        }


        internal static void WriteUses(GameItem item, PocketThing left, int used, RulesConfig cfg)
        {
            ItemKind kind;
            int key, units;
            bool known = CountOf(item, out kind, out key, out units);
            if (known && key >= 0) { TakeRoundsOff(item, used, key); return; }
            if (!known || ItemKinds.Uses(kind, cfg) <= 1) { UseCountHelper.Use(item, used); return; }
            if (left.Count < Math.Max(1, item.unitCount)) item.SetUnitCount(left.Count);
            SetUsesLeft(item, left.Uses - (left.Count - 1) * left.Full);
        }
    }
}
