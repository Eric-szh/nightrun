using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class AttackWays
    {
        public struct Way
        {
            public string NameKey;
            public int Ap;
            public Way(string nameKey, int ap) { NameKey = nameKey; Ap = ap; }
        }


        public static int ShotAp(RulesConfig c, WeaponSpec w, FireMode mode)
        {
            if (w == null || !w.IsGun || w.Grenade || mode == FireMode.Grenade || w.Zap != ZapKind.None) return c.CostAttack;
            if (mode == FireMode.Pour) return c.PourCost;
            GunClassDef d = c.Class(w.Kind);
            return FireModeDef.Of(mode).CostsAsSingle || w.ShotsPerAction == 1 ? d.SingleCost : d.ShotCost;
        }


        public static int MeleeAp(RulesConfig c, WeaponSpec w)
        {
            return w != null && w.Zap == ZapKind.Tazer ? System.Math.Max(0, c.TazerAttackCost) : c.CostAttack;
        }


        public static List<Way> Gun(RulesConfig c, WeaponSpec w)
        {
            var list = new List<Way>();
            if (w == null || !w.IsGun) return list;
            var modes = new List<FireMode>();
            if (w.Barrels > 0) { modes.Add(FireMode.OneBarrel); modes.Add(FireMode.AllBarrels); }
            else
            {
                foreach (FireMode m in GunClassDef.Of(w.Kind).Modes)
                    if (m != FireMode.Burst && w.Has(m)) modes.Add(m);
                modes.Add(FireMode.Burst);
                if (w.Has(FireMode.Pour)) modes.Add(FireMode.Pour);
            }
            if (w.CanUnder) modes.Add(FireMode.Grenade);
            foreach (FireMode m in modes)
            {
                string name = FireModeDef.Of(m).NameKey;

                if (m == FireMode.Burst && (w.ShotsPerAction <= 1 || w.Grenade))
                    name = w.Shotgun || w.Grenade ? "nightrun.tip.ap_shot" : FireModeDef.Of(FireMode.Single).NameKey;
                list.Add(new Way(name, ShotAp(c, w, m)));
            }
            return list;
        }





        public static List<Way> Melee(RulesConfig c, WeaponSpec w)
        {
            var list = new List<Way>();
            if (w == null || w.Zap == ZapKind.Tazer) return list;
            if (w.Zap == ZapKind.StunGun) { list.Add(new Way("nightrun.tip.ap_shot", c.CostAttack)); return list; }
            list.Add(new Way("nightrun.skill.light", c.MeleeLightAp));
            list.Add(new Way("nightrun.tip.ap_heavy", MeleeAp(c, w)));
            if (w.Has(MeleeFx.Heavy)) list.Add(new Way("nightrun.skill.knock", MeleeAp(c, w)));
            return list;
        }
    }
}
