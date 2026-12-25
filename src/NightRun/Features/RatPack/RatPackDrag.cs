using NightRun.Rules;

namespace NightRun
{




    internal static class RatPackDrag
    {
        internal sealed class Rule : DragRule
        {
            public override string Tag { get { return "拼鼠群"; } }
            public override bool IsDragged(GameItem d) { return RatPackItem.IsLiveRat(d); }
            public override bool IsTarget(GameItem t) { return RatPackItem.Is(t) || (RatPackItem.IsLiveRat(t) && RatPackItem.PackOf(t) == null); }
            public override bool Can(GameItem d, GameItem t) { return d != t && !RunSession.Active && RatPackItem.PackOf(d) != t; }
            public override bool Do(GameItem d, GameItem t) { return RatPackItem.Is(t) ? AddOne(d, t) : Join(d, t); }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "已经在这个鼠群里"; }
            public override bool Expected(GameItem d, GameItem t) { return RatPackItem.PackOf(d) == t; }
            public override string Refusal(GameItem d, GameItem t) { return RunSession.Active ? Loc.T("nightrun.ratpack_item.shop") : null; }
        }

        private struct Spot
        {
            public GameInventory Inv;
            public GridShape Shape;
        }

        private static Spot SpotOf(GameItem it) { return new Spot { Inv = it.parentInventory, Shape = it.modifiedShape.Clone() }; }


        private static bool AddOne(GameItem rat, GameItem pack)
        {
            if (!PutInto(rat, pack))
            {
                Toast.Bad(Loc.T("nightrun.tip.drag_merge_full", DragRules.Name(pack)));
                ProbeLog.Line("[拼鼠群] 鼠群里放不下这一只，没动");
                return true;
            }
            ProbeLog.Line("[拼鼠群] 加了一只");
            return true;
        }

        private static bool Join(GameItem dragged, GameItem target)
        {
            Spot from = SpotOf(dragged), at = SpotOf(target);
            GameItem pack = GameBridge.SpawnById(RatPackItem.Id);
            if (pack == null) { ProbeLog.Line("!! [拼鼠群] 造不出鼠群"); return false; }
            bool done = false;
            try { done = PutInto(dragged, pack) && PutInto(target, pack) && Place(pack, at); }
            finally
            {
                if (!done)
                {
                    PutBack(dragged, from, pack);
                    PutBack(target, at, pack);
                    if (RatPackItem.PackOf(dragged) != pack && RatPackItem.PackOf(target) != pack) pack.Destroy();

                    else OverflowCrate.TryPut(pack, x => x.parentInventory == null);
                }
            }
            if (!done) Toast.Bad(Loc.T("nightrun.ratpack_item.no_room"));
            ProbeLog.Line(done ? "[拼鼠群] 两只拼成鼠群" : "[拼鼠群] 鼠群没处放，两只放回原处");
            return true;
        }

        private static bool PutInto(GameItem rat, GameItem pack)
        {
            GraphUtils.TryAcceptAll(pack, rat, -1);
            return RatPackItem.PackOf(rat) == pack;
        }


        private static bool Place(GameItem pack, Spot at)
        {
            if (at.Inv != null && at.Inv.MayHaveValidInventorySlot(pack) && HomeReturn.TryPlaceAt(pack, at.Inv, at.Shape, 1, "[鼠群]")) return true;
            EmporiumEntry store = EmporiumEntry.Instance;
            return store != null && OverflowCrate.PlaceOnGrid(pack, store.invElement) && pack.parentInventory != null;
        }

        private static void PutBack(GameItem rat, Spot spot, GameItem pack)
        {
            if (rat.parentInventory == spot.Inv) return;
            if (HomeReturn.TryPlaceAt(rat, spot.Inv, spot.Shape, 1, "[鼠群放回]")) return;
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store != null) OverflowCrate.PlaceOnGrid(rat, store.invElement);
            if (RatPackItem.PackOf(rat) == pack || rat.parentInventory == null)
                OverflowCrate.TryPut(rat, x => x.parentInventory == null || RatPackItem.PackOf(x) == pack);
        }
    }
}
