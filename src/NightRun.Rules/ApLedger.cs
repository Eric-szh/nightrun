namespace NightRun.Rules
{

    public enum ApWhy
    {
        Breathe,
        Caffeine,
        Pillbox,
        Energize,
        Guard,
        RoundStart,
        Pain,
        Stun,
        Starving,
        Suppressed,
        Flashed,
        Kick,
        KickDebt,
        Calibrated,
        CompactSight,
        Buckler,
        StaminaCap,
        Mod,
    }





    internal static class ApLedger
    {
        internal static void Adjust(Battle b, Unit u, int ap, int stamina, int freeSteps, ApWhy why)
        {
            u.AP += ap;
            u.Stamina += stamina;
            u.FreeSteps += freeSteps;
#if !NR_RELEASE
            DevTape.Adjusted(b, u, ap, stamina, freeSteps, why);
#endif
        }


        internal static void LoseAp(Battle b, Unit u, int n, ApWhy why)
        {
            Adjust(b, u, System.Math.Max(0, u.AP - n) - u.AP, 0, 0, why);
        }
    }
}
