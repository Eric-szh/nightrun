using System.Collections.Generic;

namespace NightRun
{




    internal static class WindowPieces
    {

        internal static bool NothingLeft(GameGridInventory grid, int noRoom) { return grid != null && (grid.childItems == null || grid.childItems.Count == 0) && noRoom == 0; }


        internal static GameItem Merging;

        private struct Origin { public GameItem From; public int Units; }
        private static readonly Dictionary<GameItem, Origin> _origins = new Dictionary<GameItem, Origin>();


        internal static void Wait(GameItem from, GameItem piece, System.Func<bool> still, System.Action settle)
        {
            _origins[piece] = new Origin { From = from, Units = from.unitCount + piece.unitCount };
            Again(piece, still, settle);
        }

        private static void Again(GameItem piece, System.Func<bool> still, System.Action settle)
        {
            ModHelper.Delay(NightRunMod.Id, 0.15f, () =>
            {
                if (!still()) return;
                if (piece.unitCount > 0 && piece.parentInventory == null) { Again(piece, still, settle); return; }
                ProbeLog.Try("拆出来的一份", settle);
            });
        }


        internal static bool WentBack(GameItem piece)
        {
            Origin o;
            if (!_origins.TryGetValue(piece, out o)) return false;
            _origins.Remove(piece);
            return piece.unitCount <= 0 && o.From != null && o.From.unitCount >= o.Units;
        }

        internal static void Clear() { _origins.Clear(); }
    }
}
