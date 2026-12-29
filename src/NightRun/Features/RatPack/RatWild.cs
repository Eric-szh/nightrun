using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{




    internal static class RatWild
    {
        private const int LootNone = 40, LootOne = 45;
        private const int TrapOne = 20;
        private const int WildFiller = 40;

        private static void Give(GameItem rat, int serious, Func<int, int> roll)
        {
            var have = new List<TraitDef>();
            for (int i = 0; i < serious; i++) RatTraits.Draw(have, false, roll);
            if (roll(100) < WildFiller) RatTraits.Draw(have, true, roll);
            RatTraits.Set(rat, have.Select(t => t.Id));
            RatTraits.Reweigh(rat);
            Younger(rat, have);
        }


        private static void Younger(GameItem rat, List<TraitDef> have)
        {
            int pct = have.Sum(t => Math.Min(0, t.LifePct));
            int age = rat.GetTagReadonly(HusbandryHelper.ANIMAL_AGE_TAG).GetInt();
            if (pct == 0 || age == 0) return;
            rat.ModifyTag(HusbandryHelper.ANIMAL_AGE_TAG, t => t.SetInt(Math.Max(1, (age * (100 + pct) + 50) / 100)));
        }


        internal static void Looted(GameItem rat, Func<int, int> roll)
        {
            int at = roll(100);
            Give(rat, at < LootNone ? 0 : at < LootNone + LootOne ? 1 : 2, roll);
        }

        private static bool _trapping;


        [HarmonyPatch(typeof(RatTrap), "CreateMouseTrap")]
        private static class Trap
        {
            private static void Postfix(GameItem __result)
            {
                if (__result == null || __result.onCycleEndSlotItemFunc == null) return;
                Action<GameItem, GameInventory, SlotMarker> night = __result.onCycleEndSlotItemFunc;
                __result.onCycleEndSlotItemFunc = (item, inv, marker) =>
                {
                    _trapping = true;
                    try { night(item, inv, marker); }
                    finally { _trapping = false; }
                };
            }

            private static Exception Cleanup(Exception ex) { return RatTraits.Patched("RatTrap.CreateMouseTrap", ex); }
        }


        [HarmonyPatch(typeof(PreBuiltItemHelper), "CreateRat")]
        private static class Made
        {
            private static void Postfix(GameItem __result)
            {
                if (__result == null) return;
                ProbeLog.Try("老鼠特性：新造的老鼠", () => Give(__result, _trapping && RatTraits.Roll(100) < TrapOne ? 1 : 0, RatTraits.Roll));
            }

            private static Exception Cleanup(Exception ex) { return RatTraits.Patched("PreBuiltItemHelper.CreateRat", ex); }
        }
    }
}
