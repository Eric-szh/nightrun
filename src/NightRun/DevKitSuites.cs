#if !NR_RELEASE
using System;

namespace NightRun
{




    internal static class DevKitSuites
    {
        private static readonly string[] Names =
        {
            "balance", "builds", "care", "chains", "datafile", "datarec", "daze", "dual", "gunpanel", "items", "leave", "leave-again", "lining236",
            "luck", "music", "noap", "passive", "peek", "pity", "promo", "promo-win", "res", "shield", "spread", "substances", "surgery",
            "twohand", "wide", "win-route", "zerochew", "exp",
        };

        internal static bool Has(string suite) { return Array.IndexOf(Names, suite) >= 0; }
    }
}
#endif
