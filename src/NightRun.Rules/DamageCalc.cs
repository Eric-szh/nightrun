using System;

namespace NightRun.Rules
{






    public struct DamageCalc
    {
        public long Num;
        public long Den;

        public static DamageCalc Of(int points) { return new DamageCalc { Num = Math.Max(0, points), Den = 1 }; }


        public static int GrenadeCentre(RulesConfig c, WeaponSpec w) { return Of(w.Damage).Pct(w.DamagePctOf(c)).Ceil(); }


        public DamageCalc Mul(long n, long d)
        {
            if (d <= 0) d = 1;
            if (n < 0) n = 0;
            long a = Num, b = Den <= 0 ? 1 : Den;
            if (a > Small || b > Small || n > Small || d > Small) Shrink(ref a, ref b, ref n, ref d);
            long num = a * n, den = b * d;
            long g = Gcd(num, den);
            if (g > 1) { num /= g; den /= g; }
            return Cap(num, den);
        }




        private const long Small = 1L << 30;

        public const int Most = 1000000;

        private static DamageCalc Cap(long num, long den) 
        {
            if (num / den < Most) return new DamageCalc { Num = num, Den = den };
            Guards.Hit("伤害封顶");
            return new DamageCalc { Num = Most, Den = 1 };
        }


        private static void Shrink(ref long a, ref long b, ref long n, ref long d)
        {
            long g = Gcd(a, d);
            a /= g; d /= g;
            g = Gcd(n, b);
            n /= g; b /= g;
            while (!Fits(a, n) || !Fits(b, d))
            {
                Guards.Hit("伤害分数折半");
                if (a >= n) a = (a + 1) / 2; else n = (n + 1) / 2;
                if (b >= d) b = Math.Max(1, b / 2); else d = Math.Max(1, d / 2);
            }
        }


        private const long Room = 1L << 40;

        private DamageCalc Halve() { Guards.Hit("伤害分数折半"); return new DamageCalc { Num = (Num + 1) / 2, Den = Math.Max(1, Den / 2) }; }

        private static bool Fits(long x, long y) { return x == 0 || y == 0 || x <= (1L << 61) / y; }


        public DamageCalc Pct(int pct) { return Mul(Math.Max(0, pct), 100); }




        public DamageCalc Sub(int points)
        {
            long den = Den <= 0 ? 1 : Den;
            if (den > Room) return Halve().Sub(points);
            long num = Num - (long)Math.Max(0, points) * den;
            if (num < 0) num = 0;
            return new DamageCalc { Num = num, Den = den };
        }


        public DamageCalc Plus(int points)
        {
            if (points == 0) return this;
            if (points < 0) return Sub(-points);
            long den = Den <= 0 ? 1 : Den;
            if (den > Room) return Halve().Plus(points);
            return Cap(Num + points * den, den);
        }


        public DamageCalc SubFrac(long n, long d)
        {
            if (n <= 0 || d <= 0) return this;
            long den0 = Den <= 0 ? 1 : Den;
            if (!Fits(Num, d) || !Fits(den0, d) || !Fits(n, den0)) return Halve().SubFrac(n, d);
            long num = Num * d - n * den0, den = den0 * d;
            if (num <= 0) return new DamageCalc { Num = 0, Den = 1 };
            long g = Gcd(num, den);
            if (g > 1) { num /= g; den /= g; }
            return new DamageCalc { Num = num, Den = den };
        }


        public int Ceil()
        {
            long den = Den <= 0 ? 1 : Den;
            if (Num <= 0) return 0;
            return (int)((Num + den - 1) / den);
        }

        private static long Gcd(long a, long b)
        {
            a = Math.Abs(a); b = Math.Abs(b);
            while (b != 0) { long t = a % b; a = b; b = t; }
            return a == 0 ? 1 : a;
        }
    }


    public static class Guards
    {
#if !NR_RELEASE

        public static int DevHits;
        public static string DevLast;
#endif
        internal static void Hit(string which)
        {
#if !NR_RELEASE
            DevHits++;
            DevLast = which;
#endif
        }

        internal static int Least(int v, int least, string which) { if (v < least) { Hit(which); return least; } return v; }
        internal static int Most(long v, string which) { if (v > DamageCalc.Most) { Hit(which); return DamageCalc.Most; } return (int)v; }
    }
}
