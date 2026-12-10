using System;

namespace NightRun.Rules
{





    public static class LootCountMult
    {
        public static int Apply(int count, int pct, Rng rng)
        {
            if (pct == 100 || count <= 0) return count;
            int hundredths = count * Math.Max(0, pct);
            int n = hundredths / 100, frac = hundredths % 100;
            if (frac > 0 && rng.Percent(frac)) n++;
            return Math.Max(1, n);
        }
    }
}
