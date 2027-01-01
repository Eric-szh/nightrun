using System;
using System.Runtime.CompilerServices;

namespace NightRun
{





    internal static partial class GameBridge
    {
        private static bool _noPacking;


        internal static string MaterialId(GameItem item)
        {
            if (!_noPacking)
            {
                try { return VanillaMaterialId(item); }
                catch (MissingMethodException) { _noPacking = true; }
                catch (TypeLoadException) { _noPacking = true; }
            }
            return item.identifier;
        }





        internal static int UnitsAs(GameItem item, string need)
        {
            if (item.identifier == need) return Math.Max(1, item.unitCount);
            return MaterialId(item) == need ? PackedUnits(item) : 0;
        }


        internal static void UseAs(GameItem item, string need, int n)
        {
            if (item.identifier != need) { UsePacked(item, n); return; }
            int have = Math.Max(1, item.unitCount);
            if (have > n) item.SetUnitCount(have - n);
            else item.Destroy();
        }


        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string VanillaMaterialId(GameItem item) { return MaterialCompactorHelper.MaterialIdOf(item); }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int PackedUnits(GameItem item) { return MaterialCompactorHelper.GetCount(item); }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void UsePacked(GameItem item, int n)
        {
            for (int k = Math.Min(n, PackedUnits(item)); k > 0; k--) MaterialCompactorHelper.ConsumeUnit(item);
        }
    }
}
