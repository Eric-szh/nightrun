using System;

namespace NightRun.Rules
{









    public static partial class Luck
    {

        public static int LootMulPct(int luck, RulesConfig c) { return Math.Max(0, 100 + luck * c.LuckLootPct / 100); }


        public static int HitMod(int luck, RulesConfig c) { return luck * c.LuckHitPer100 / 100; }


        public static int BadEmptyPct(int luck, RulesConfig c) { return luck >= 0 ? 0 : Math.Min(100, -luck * c.LuckBadEmptyPct / 100); }


        public static bool CanSave(int luck, int savesUsed, RulesConfig c) { return luck > 0 && savesUsed < c.LuckSavePerTrip; }


        public static bool RollSave(int luck, int savesUsed, Rng rng, RulesConfig c)
        {
            if (!CanSave(luck, savesUsed, c)) return false;
            return rng.Percent(Math.Min(100, luck));
        }


        public static bool TrySave(Loadout s, Rng rng, RulesConfig c)
        {
            if (s == null || !RollSave(s.Luck, s.LuckSaves, rng, c)) return false;
            s.LuckSaves++;
            return true;
        }
    }
}
