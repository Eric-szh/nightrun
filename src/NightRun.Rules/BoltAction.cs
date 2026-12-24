using System;

namespace NightRun.Rules
{




    public static class BoltAction
    {

        public static void Fit(RulesConfig c, GunClassDef d, WeaponSpec w, int firepower)
        {
            if (d.SemiAutoFirepower <= 0) return;
            int cost = CostOf(c, d);
            if (w.Magazine == 1)
            {
                w.ReloadCost = cost;
                w.ReloadFreeFrom = 0;
                w.ReloadSlowBelow = 0;
                return;
            }
            w.BoltCost = GunGrowth.Scale(c, Math.Max(0, firepower), d.FireTier) < d.SemiAutoFirepower ? cost : 0;
        }


        public static int CostOf(RulesConfig c, GunClassDef d) { return d.BoltCost * c.CostOther; }
        public static int ClassCost(RulesConfig c, GunKind k) { return CostOf(c, c.Class(k)); }

        public static void AfterShot(WeaponSpec w) { if (w.BoltCost > 0) w.BoltOpen = true; }


        public static void Chamber(HeldItem held) { if (held.Weapon != null) held.Weapon.BoltOpen = false; }
    }
}
