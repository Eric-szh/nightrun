using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {







        internal static string ConsumeMenuLabel(GameItem item)
        {
            if (!Active || _carried == null || item == null) return null;
            if (_carried.Book.Has(item, ItemKind.Food)) return Loc.T("nightrun.battle.menu_eat");
            if (_carried.Book.Has(item, ItemKind.Water)) return Loc.T("nightrun.battle.menu_drink");
            return null;
        }
    }
}
