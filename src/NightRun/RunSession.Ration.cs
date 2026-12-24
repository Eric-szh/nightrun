using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {





        private static void DropPouredRations()
        {
            if (_carried == null || _state == null) return;
            IReadOnlyList<GameItem> water = _carried.Book.Of(ItemKind.Water);
            for (int i = water.Count - 1; i >= 0; i--)
            {
                GameItem it = water[i];
                if (it == null || !Provisions.IsRation(it) || !DeadItems.IsDead(it)) continue;
                BookOut(it, BookRules.PouredRation);
                _shelfRegistered.Remove(it);
            }
        }
    }
}
