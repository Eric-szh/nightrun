using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class AttackWays
    {
        public struct Way
        {
            public string NameKey;
            public int Ap;

            public FireModeDef Mode;
            public Way(string nameKey, int ap, FireModeDef mode = null) { NameKey = nameKey; Ap = ap; Mode = mode; }
        }


        internal static int ShotAp(RulesConfig c, WeaponSpec w, FireModeDef d)
        {
            if (w == null || !w.IsGun || w.Grenade || w.Zap != ZapKind.None) return c.CostAttack;
            int own = d.ApOf(c);
            if (own >= 0) return own;
            return d.CostsAsSingle || w.ShotsPerAction == 1 ? w.SingleApOf(c) : w.ShotApOf(c);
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
                foreach (FireMode m in w.ModesOf())
                    if (m != FireMode.Burst && w.Has(m)) modes.Add(m);
                modes.Add(FireMode.Burst);
                if (w.Has(FireMode.Pour)) modes.Add(FireMode.Pour);
            }
            if (w.CanUnder) modes.Add(FireMode.Grenade);
            foreach (FireMode m in modes)
            {
                FireModeDef d = FireModeDef.Of(m);

                string one = w.ShotsPerAction > 1 && !w.Grenade ? null : w.Shotgun || w.Grenade ? d.ShellNameKey : d.OneNameKey;
                list.Add(new Way(one ?? d.NameKey, ShotAp(c, w, d), d));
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
