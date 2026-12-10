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
            List<GameItem> stack;
            if (_carried.ItemStacks.TryGetValue(ItemKind.Food, out stack) && stack.Contains(item)) return Loc.T("nightrun.battle.menu_eat");
            if (_carried.ItemStacks.TryGetValue(ItemKind.Water, out stack) && stack.Contains(item)) return Loc.T("nightrun.battle.menu_drink");
            return null;
        }
    }
}
