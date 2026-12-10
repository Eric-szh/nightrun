using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {





        private static void DropPouredRations()
        {
            List<GameItem> water;
            if (_carried == null || _state == null || !_carried.ItemStacks.TryGetValue(ItemKind.Water, out water)) return;
            for (int i = water.Count - 1; i >= 0; i--)
            {
                GameItem it = water[i];
                if (it == null || !Provisions.IsRation(it) || !DeadItems.IsDead(it)) continue;
                GameBridge.UnregisterFound(_carried, it, (k, n) =>
                {
                    _state.Items[(int)k] = System.Math.Max(0, _state.Items[(int)k] - n);
                    if (_battle != null) _battle.Player.Items[(int)k] = System.Math.Max(0, _battle.Player.Items[(int)k] - n);
                }, null, "倒进容器了");
                _shelfRegistered.Remove(it);
            }
        }
    }
}
