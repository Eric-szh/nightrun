using System;

namespace NightRun.Rules
{






    internal static class ShotHeight
    {

        internal static double At(Battle b, Flight f, BulletEnd e)
        {
            if (e.Kind == ShotOutcome.Cover) return f.Aimed.High;
            double high = Upon(b, f, e.Reach);
            if (e.Stuck) return Within(high, 0, b.Cfg.BoxHeight, f.Aimed.Part);
            if (e.Victim == null) return high;
            Unit last = e.Pierced == null ? null : e.Pierced.FindLast(s => s.Odds > 0).U, on = last ?? e.Victim;
            Touch t = f.Ts.Find(x => x.U == on);
            return Within(high, t.Box ? t.Shade : 0, t.Top, f.Aimed.Part);
        }


        internal static double Upon(Battle b, Flight f, double t) { return Carry(b, f.Aimed.High, f.Aimed.At, t); }


        internal static double PartFor(Battle b, Heading lo, Heading hi, double t, double high)
        {
            double at = b.Cfg.MuzzleHeight + (high - b.Cfg.MuzzleHeight) * lo.At / t;
            return (at - lo.High) / (hi.High - lo.High);
        }


        internal static double On(Battle b, Unit shooter, WeaponSpec w, Unit on, Pos at, bool hit, int n)
        {
            double q = PartAt(b, shooter, at, n);
            double top = Top(b, shooter, w, on, at);
            return hit ? q * top : top + 0.5 * q;
        }


        internal static double Past(Battle b, Unit shooter, WeaponSpec w, Unit on, Pos from, Pos at, double flown, int n) { return Carry(b, PartAt(b, shooter, at, n) * Top(b, shooter, w, on, at), Battle.Dist(from, at), flown); }


        private static double Carry(Battle b, double high, double at, double end) { return b.Cfg.MuzzleHeight + (high - b.Cfg.MuzzleHeight) * end / at; }

        private static double Top(Battle b, Unit shooter, WeaponSpec w, Unit on, Pos at) { return b.SizeOf(on).Tall(b.BoxesCover(shooter, w, shooter.Pos, at).Count > 0); }


        private static double Within(double high, double lo, double hi, double part)
        {
            return high >= lo && high <= hi ? high : lo + part * (hi - lo);
        }


        private static double PartAt(Battle b, Unit shooter, Pos at, int n)
        {
            unchecked
            {
                ulong seed = (ulong)BitConverter.DoubleToInt64Bits(at.X * 64 + at.Y);
                foreach (int x in new[] { b.Round, shooter.Id, b.Events.Count, n }) seed = new Rng(seed ^ (ulong)x).NextU64();
                return (seed >> 11) * (1.0 / 9007199254740992.0);
            }
        }
    }
}
