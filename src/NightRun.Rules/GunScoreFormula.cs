using System;

namespace NightRun.Rules
{






    public static partial class GunScoreFormula
    {

        private const double Min = 1, Max = 600;


        public static double Score(WeaponSpec w)
        {
            if (w == null || !w.IsGun) return 0;

            if (w.EatsCells) return 0;
            double ls = LogScore((int)w.Kind, Terms(Features(w)));
            if (double.IsNaN(ls)) return Min;
            return Math.Max(Min, Math.Min(Max, Math.Exp(ls)));
        }


        public static readonly string[] FeatureNames =
        {
            "kind", "dmg", "shots", "pellets", "hit", "ovhit", "dodgeless", "dodgekeep", "coneacc", "mag", "reload", "freereloads", "freeaims", "freereload",
            "jam", "rwater", "rrelease", "range", "falloff", "bolt", "cheap", "style", "parts", "reddot", "laser", "gel", "sup", "twohand", "rc", "rel",
            "single", "sweep", "triple", "band", "pbpen",
        };

        public static double[] Features(WeaponSpec w)
        {
            return new double[]
            {
                (int)w.Kind, w.Damage, w.ShotsPerAction, w.Pellets, w.HitPct, w.OverflowHitExtra, w.DodgeLess, w.DodgeKeepPermille, w.ConeAccuracy, w.Magazine,
                w.ReloadCost, w.FreeReloads, w.FreeAims, w.FreeReload ? 1 : 0, w.JamPermille, w.RecoilWater, w.RecoilReleasePermille, w.RangeMax, w.FalloffPerCell,
                w.BoltCost, w.CheapSkills ? 1 : 0, w.Style, (int)w.Parts, w.RedDot ? 1 : 0, w.LaserOnGun ? 1 : 0, w.GripGel ? 1 : 0, w.Suppressed, w.TwoHanded ? 1 : 0,
                w.RecoilControl, w.Reliability,
                w.Has(FireMode.Single) ? 1 : 0, w.Has(FireMode.Sweep) ? 1 : 0, w.Has(FireMode.Triple) ? 1 : 0, w.Has(FireMode.Band) ? 1 : 0, w.PointBlankPenalty,
            };
        }







        public static double[] Terms(double[] f)
        {
            double dmg = Math.Max(1.0, f[1]), shots = Math.Max(1.0, f[2]), pel = f[3], mag = Math.Max(1.0, f[9]);
            double hit = f[4] / 100.0;
            double cyc = Math.Log(mag / (mag / shots + Math.Max(0.0, f[10]) + 0.01));
            return new double[]
            {
                1.0, Math.Log(dmg), Math.Log(shots), Math.Log(1 + pel), hit, hit * hit,
                f[5] / 100.0, f[6] / 100.0, f[7] / 1000.0, f[8] / 100.0,
                Math.Log(mag), f[10], f[11], f[12], f[14] / 1000.0,
                f[15] / 100.0, f[16] / 1000.0, f[17] / 10.0, f[18] / 10.0, f[19],
                f[20], f[21] / 100.0, f[30], f[31], f[32], f[33],
                (((int)f[22]) & 2) != 0 ? 1.0 : 0.0, f[23], cyc,
            };
        }
    }
}
