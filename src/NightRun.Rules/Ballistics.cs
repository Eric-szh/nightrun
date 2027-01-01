using System;

namespace NightRun.Rules
{









    public static class Ballistics
    {

        public static bool Uses(WeaponSpec w) { return w != null && w.IsGun && !w.Shotgun && !w.Grenade && w.Zap == ZapKind.None; }


        public static double CloseDodge(RulesConfig c, WeaponSpec w, int rangeCells, int layers) { return Uses(w) ? DodgeAt(c, w, rangeCells, layers) : 0; }


        public static int[] DodgeTable(RulesConfig c, WeaponSpec w) { return w != null && w.RowOverride != null ? w.RowOverride.Dodge : c.Class(w != null ? w.Kind : GunKind.Pistol).Dodge; }





        public static double DodgeAt(RulesConfig c, WeaponSpec w, int rangeCells, int layers)
        {
            int accuracyCut, aimCut;
            return DodgeParts(c, w, rangeCells, layers, out accuracyCut, out aimCut);
        }





        public static int DodgeParts(RulesConfig c, WeaponSpec w, int rangeCells, int layers, out int accuracyCut, out int aimCut)
        {
            accuracyCut = 0; aimCut = 0;
            int[] table = DodgeTable(c, w);
            if (table == null || rangeCells < 1 || rangeCells > table.Length) return 0;
            int g = table[rangeCells - 1];
            if (w != null && !w.TwoHanded) g -= c.DodgeOneHandLess;
            if (g <= 0) return 0;
            int kept = w != null ? Math.Max(0, g * w.DodgeKeepPermille / 1000 - w.DodgeLess) : g;
            accuracyCut = g - kept;
            int left = layers > 0 ? Math.Max(0, kept - layers * c.Class(w != null ? w.Kind : GunKind.Pistol).AimDodgeLess) : kept;
            aimCut = kept - left;
            return left;
        }


        public static double HalfWidth(RulesConfig c) { return c.BulletBodyHalfMilli / 1000.0; }


        public static double AimMul(RulesConfig c, int layers) { return layers <= 0 ? 1.0 : Math.Pow(c.AimHitMulPct / 100.0, layers); }





        public static double Steadiness(RulesConfig c, int falloff)
        {
            return 1.0 + (double)Math.Max(0, falloff) / Math.Max(1, c.BallisticFlareDiv);
        }




        public static double SpreadHalfAngle(RulesConfig c, int hit, int layers, int range)
        {
            double refHit = Math.Max(1, c.BallisticRefHitPct);
            return Math.Atan(HalfWidth(c) / Math.Max(1, range)) / (refHit / 100.0) * refHit / Math.Max(1, hit) / AimMul(c, layers);
        }




        public static double BaseHitRaw(RulesConfig c, int hit, int layers, int range, int falloff, double d)
        {
            int r = Math.Max(1, range);
            d = Math.Max(0.5, d);
            double hw = HalfWidth(c);
            double top = hit * AimMul(c, layers);
            if (d <= r) return top * Math.Atan(hw / d) / Math.Atan(hw / r);
            return top * Math.Pow(r / d, Steadiness(c, falloff));
        }





        public static double BodyHit(RulesConfig c, int hit, int layers, int range, int falloff, double d, int m)
        {
            return Math.Min(100.0, BaseHitRaw(c, Math.Max(0, hit + m), layers, range, falloff, d));
        }





        public static int RawHit(RulesConfig c, WeaponSpec w, int layers, int range, double d, int rangeCells, int m, int cover)
        {
            int open = (int)Math.Round(BodyHit(c, w.HitPct, layers, range, w.FalloffPerCell, d, m) - cover);
            return HitOdds.Of(open, DodgeAt(c, w, rangeCells, layers), c.HitMin, c.YourHitMax).P;
        }





        public static int Overflow(RulesConfig c, int hit, int m, int layers, int range, int falloff, double d, double keep)
        {
            double p = BaseHitRaw(c, Math.Max(0, hit + m), layers, range, falloff, Math.Max(d, Math.Max(1, range)));
            return Math.Max(0, (int)Math.Floor(p * keep - 100 + 1e-9));
        }


        public static int CurveCells(RulesConfig c, WeaponSpec w)
        {
            if (w != null && w.StatsCaliber == 50) return 16;
            return c.Class(w != null && !w.Grenade ? w.Kind : GunKind.Pistol).CurveCells;
        }






        public static int[] HitCurve(RulesConfig c, WeaponSpec w, int layers, int range)
        {
            if (!Uses(w)) return new int[0];
            int n = CurveCells(c, w);
            var o = new int[n];
            for (int i = 0; i < n; i++)
                o[i] = Math.Max(c.HitMin, Math.Min(c.YourHitMax, RawHit(c, w, layers, range, i + 1, i + 1, 0, 0)));
            return o;
        }





        public static int PanelRange(RulesConfig c, WeaponSpec w, bool bipod)
        {
            if (w == null) return 0;
            return Math.Max(1, w.RangeMax) + (bipod ? c.BipodRangeBonus : 0);
        }


        public static int[] PanelCurve(RulesConfig c, WeaponSpec w, int layers, bool bipod)
        {
            return HitCurve(c, w, layers, PanelRange(c, w, bipod));
        }
    }
}
