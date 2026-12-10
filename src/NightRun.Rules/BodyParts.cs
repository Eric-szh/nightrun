using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum BodyPart { None = 0, Head = 1, Arm = 2, Leg = 3 }


    public sealed class Wounds
    {
        public int Head, Arm, Leg;
        public Wounds Clone() { return (Wounds)MemberwiseClone(); }
    }


    public sealed class BodyPartDef
    {
        public BodyPart Part;
        public string NameKey, TipKey;
        public Func<RulesConfig, int> HitCost, DamagePct;
        public Action<Wounds, int> Set;
    }

    public static class BodyParts
    {
        public static readonly BodyPartDef[] All =
        {
            new BodyPartDef { Part = BodyPart.None, NameKey = "nightrun.part.body", TipKey = "nightrun.part.body_tip", HitCost = c => 0, DamagePct = c => 100, Set = (w, n) => { } },
            new BodyPartDef { Part = BodyPart.Head, NameKey = "nightrun.part.head", TipKey = "nightrun.part.head_tip", HitCost = c => c.PartHeadHitCost, DamagePct = c => c.PartHeadDamagePct, Set = (w, n) => w.Head = Math.Max(w.Head, n) },
            new BodyPartDef { Part = BodyPart.Arm, NameKey = "nightrun.part.arm", TipKey = "nightrun.part.arm_tip", HitCost = c => c.PartArmHitCost, DamagePct = c => 100, Set = (w, n) => w.Arm = Math.Max(w.Arm, n) },
            new BodyPartDef { Part = BodyPart.Leg, NameKey = "nightrun.part.leg", TipKey = "nightrun.part.leg_tip", HitCost = c => c.PartLegHitCost, DamagePct = c => 100, Set = (w, n) => w.Leg = Math.Max(w.Leg, n) },
        };

        public static BodyPartDef Of(BodyPart p)
        {
            foreach (BodyPartDef d in All) if (d.Part == p) return d;
            return All[0];
        }


        public static int Tiers(RulesConfig c, int damage)
        {
            int n = 0, need = Math.Max(1, c.PartTierFirst);
            while (damage >= need) { damage -= need; need += Math.Max(0, c.PartTierStep); n++; }
            return n;
        }


        public static int TierNeed(RulesConfig c, int n) { return n * Math.Max(1, c.PartTierFirst) + n * (n - 1) / 2 * Math.Max(0, c.PartTierStep); }


        public static bool Offers(Battle b, Unit shooter, WeaponSpec w, Unit target)
        {
            return shooter != null && shooter.IsAlly && w != null && w.IsGun && !w.Shotgun && !w.FiresGrenade && target != null && !target.IsAlly && !target.Pest
                && b.UtilFx(shooter).AimPart;
        }





        public static BodyPartDef Aimed(Battle b, Unit shooter, WeaponSpec w, Unit target)
        {
            return Offers(b, shooter, w, target) ? Of(shooter.AimPart) : All[0];
        }


        internal static void Apply(Battle b, Unit shooter, Unit u, BodyPartDef part, int damage)
        {
            int n = Tiers(b.Cfg, damage);
            if (n <= 0 || u.Down || part.Part == BodyPart.None) return;
            if (u.Wounds == null) u.Wounds = new Wounds();
            part.Set(u.Wounds, n);
            b.Emit(EventType.Wounded, shooter.Id, u.Id, n, new Pos((int)part.Part, 0), u.Pos);
            b.Replan(u);
        }


        public static int HitLoss(RulesConfig c, Unit u) { return u != null && u.Wounds != null ? u.Wounds.Head * c.PartHeadAimLoss : 0; }


        public static int DamageKept(RulesConfig c, Unit u) { return u != null && u.Wounds != null ? Math.Max(0, 100 - u.Wounds.Arm * c.PartArmDamageLossPct) : 100; }


        public static int CellLoss(RulesConfig c, Unit u) { return u != null && u.Wounds != null ? u.Wounds.Leg * c.PartLegCellLoss : 0; }
    }
}
