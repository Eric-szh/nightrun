using System;

namespace NightRun.Rules
{






    public struct DamageCalc
    {
        public long Num;
        public long Den;

        public static DamageCalc Of(int points) { return new DamageCalc { Num = Math.Max(0, points), Den = 1 }; }


        public DamageCalc Mul(long n, long d)
        {
            if (d <= 0) d = 1;
            if (n < 0) n = 0;
            long num = Num * n, den = (Den <= 0 ? 1 : Den) * d;
            long g = Gcd(num, den);
            if (g > 1) { num /= g; den /= g; }
            return new DamageCalc { Num = num, Den = den };
        }


        public DamageCalc Pct(int pct) { return Mul(Math.Max(0, pct), 100); }




        public DamageCalc Sub(int points)
        {
            long den = Den <= 0 ? 1 : Den;
            long num = Num - (long)Math.Max(0, points) * den;
            if (num < 0) num = 0;
            return new DamageCalc { Num = num, Den = den };
        }


        public DamageCalc SubFrac(long n, long d)
        {
            if (n <= 0 || d <= 0) return this;
            long den0 = Den <= 0 ? 1 : Den;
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
}
