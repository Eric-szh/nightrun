using System;

namespace NightRun.Rules
{




    public static class Recoil
    {

        public static bool Applies(WeaponSpec w) { return !KickCells.Has(w) && !w.Shotgun && !w.Grenade && !w.FiresGrenade; }


        public static int ReleaseFor(RulesConfig c, int releasePermille, int pull)
        {
            if (pull > 1) return releasePermille;
            return Math.Min(c.RecoilReleaseMaxPermille, releasePermille * c.RecoilSingleReleasePct / 100);
        }


        public static double At(RulesConfig c, double start, int add, int releasePermille, int shotIndex, int pull)
        {
            double keep = 1.0 - Math.Max(0, Math.Min(1000, ReleaseFor(c, releasePermille, pull))) / 1000.0;

            return start * Math.Pow(keep, shotIndex + 1) + Weapons.RecoilExact(add, ReleaseFor(c, releasePermille, pull), shotIndex);
        }


        public static double After(RulesConfig c, double start, int add, int releasePermille, int fired, int pull)
        {
            if (fired <= 0) return start;
            return At(c, start, add, releasePermille, fired - 1, pull) + Math.Max(0, add);
        }


        public static int Penalty(double water) { return (int)Math.Round(water, MidpointRounding.AwayFromZero); }


        public static int SingleCap(RulesConfig c, int add, int releasePermille) { return Weapons.RecoilCap(add, ReleaseFor(c, releasePermille, 1)); }


        public static double Left(HeldItem g, int round) { return g != null && g.RecoilRound == round ? g.RecoilMilli / 1000.0 : 0; }

        public static void Keep(HeldItem g, int round, double water)
        {
            g.RecoilMilli = (int)Math.Round(water * 1000);
            g.RecoilRound = round;
        }
    }
}
