using System;

namespace NightRun.Rules
{

    public enum GunTier { Low, MidLow, Mid, MidHigh, High }


    public enum FirepowerTo { Shots, Pellets, Nothing }




    public static class GunGrowth
    {
        public static int Pct(RulesConfig c, GunTier tier) { return Math.Max(1, c.GunTierPct[(int)tier]); }


        public static int Scale(RulesConfig c, int value, GunTier tier)
        {
            long n = (long)value * Pct(c, tier);
            return (int)(n >= 0 ? n / 100 : -((-n + 99) / 100));
        }


        public static int Written(RulesConfig c, int threshold, GunTier tier)
        {
            int p = Pct(c, tier);
            return (int)(((long)threshold * 100 + p - 1) / p);
        }


        public static int StepAt(int level, int first, int grow)
        {
            return level * Math.Max(1, first) + level * (level - 1) / 2 * Math.Max(0, grow);
        }


        public static int Steps(int scaled, int first, int grow)
        {
            int n = 0;
            while (scaled >= StepAt(n + 1, first, grow)) n++;
            return n;
        }


        public static int FireSteps(RulesConfig c, GunClassDef d, int firepower)
        {
            return Steps(Scale(c, Math.Max(0, firepower), d.FireTier), c.GunShotStepFirst, c.GunShotStepGrow);
        }


        public static int FireAt(RulesConfig c, GunClassDef d, int level)
        {
            return Written(c, StepAt(level, c.GunShotStepFirst, c.GunShotStepGrow), d.FireTier);
        }

        public static int AccSteps(RulesConfig c, GunClassDef d, int accuracy)
        {
            return Steps(Scale(c, accuracy, d.AccTier), c.AccStepFirst, c.AccStepGrow);
        }


        public static int AccAt(RulesConfig c, GunClassDef d, int level)
        {
            return Written(c, StepAt(level, c.AccStepFirst, c.AccStepGrow), d.AccTier);
        }


        public static int Hit(RulesConfig c, GunClassDef d, int accuracy)
        {
            return c.GunBaseHit + c.AccStepHit * AccSteps(c, d, accuracy);
        }


        public static int OverflowHitExtra(RulesConfig c, GunClassDef d, int accuracy)
        {
            if (d.OverflowAccGrow < 0) return 0;
            int own = c.GunBaseHit + c.AccStepHit * Steps(Scale(c, accuracy, d.AccTier), c.AccStepFirst, d.OverflowAccGrow);
            return own - Hit(c, d, accuracy);
        }


        public static double ConeHalfDeg(RulesConfig c, WeaponSpec w)
        {
            return ConeAt(w.RowOverride ?? c.Class(w.Kind), w.ConeAccuracy);
        }

        private static int ConeAt(GunClassDef d, int accuracy)
        {
            int cut = d.ConeAccPerDeg > 0 ? Math.Max(0, accuracy - d.ConeFullAcc) / d.ConeAccPerDeg : 0;
            return Math.Max(d.ConeMinDeg, d.ConeMaxDeg - cut);
        }


        public static int ConeShownDeg(RulesConfig c, WeaponSpec w) { return (int)Math.Round(2 * ConeHalfDeg(c, w)); }


        public static int ConeNarrowsAt(RulesConfig c, WeaponSpec w, int accuracy)
        {
            GunClassDef d = w.RowOverride ?? c.Class(w.Kind);
            if (d.ConeAccPerDeg <= 0 || ConeAt(d, accuracy) <= d.ConeMinDeg) return 0;
            return d.ConeFullAcc + (d.ConeMaxDeg - ConeAt(d, accuracy) + 1) * d.ConeAccPerDeg;
        }


        public static int FreeReloads(RulesConfig c, GunClassDef d, int ergonomics)
        {
            if (d.FreeReloadStep <= 0) return 0;
            int scaled = Scale(c, ergonomics, d.ErgoTier), first = FreeReloadFirst(c, d);
            return scaled < first ? 0 : 1 + (scaled - first) / d.FreeReloadStep;
        }


        public static int FreeReloadFirst(RulesConfig c, GunClassDef d)
        {
            return FreeAimScaled(c, Math.Max(1, c.AimStackMax)) + d.FreeReloadStep;
        }


        public static int FreeAimScaled(RulesConfig c, int n) { return c.GunFreeAimErgonomics + (n - 1) * Math.Max(1, c.GunFreeAimStep); }
    }
}
