namespace NightRun.Rules
{







    public static class UtilityDefs
    {




        public static readonly UtilityDef[] All =
        {

            new UtilityDef(Passive.Chew, id: Abilities.ZeroChewId, fx: new UtilityFx { HalfFed = true, UseFromSlot = true }),

            new UtilityDef(Passive.Energy, id: Abilities.EnergyDrinkId, fx: new UtilityFx { StaminaUp = true, UseFromSlot = true }),

            new UtilityDef(Passive.Pipe, id: Abilities.PipeId, fx: new UtilityFx { SlotGuard = true }),

            new UtilityDef(Passive.Bipod, id: Abilities.BipodId, fx: new UtilityFx { LongRange = true, NoPointBlank = true }),

            new UtilityDef(Passive.Laser, id: Abilities.LaserId, fx: new UtilityFx { AimStack = true }),

            new UtilityDef(Passive.Pierce, piercingAmmo: true, fx: new UtilityFx { Pierce = true, NotAmmoInSlot = true }),

            new UtilityDef(Passive.Stock, id: Abilities.StockId, fx: new UtilityFx { SteadyBurst = true }),

            new UtilityDef(Passive.Grip, id: Abilities.GripId, fx: new UtilityFx { AimHoldsHurt = true }),

            new UtilityDef(Passive.Quiet, id: Abilities.FabricId, fx: new UtilityFx { QuietSteps = true }),

            new UtilityDef(Passive.Pillbox, id: Abilities.CartelPillboxId, fx: new UtilityFx { PillboxFree = true, DependUp = true }),

            new UtilityDef(Passive.Hand, id: Abilities.HandId, fx: new UtilityFx { HandBody = true }),

            new UtilityDef(Passive.PartAim, id: "match_barrel", fx: new UtilityFx { AimPart = true }),

            new UtilityDef(Passive.Mag762, idPrefix: "nightrun.mag_762", fx: new UtilityFx { SpareMag = true }),

            new UtilityDef(Passive.Turret, id: TurretParts.TurretId, fx: new UtilityFx()),

            new UtilityDef(Passive.MagSmg, idPrefix: "mag_10mm_smg", fx: new UtilityFx { SpareMag = true }),
            new UtilityDef(Passive.Mag10, idPrefix: "mag_10mm", fx: new UtilityFx { SpareMag = true }),
            new UtilityDef(Passive.Mag22, idPrefix: "mag_22", fx: new UtilityFx { SpareMag = true }),
        };


        public static UtilityDef Find(string id, bool piercingAmmo)
        {
            if (id == null) return null;
            foreach (UtilityDef d in All) if (d.Matches(id, piercingAmmo)) return d;
            return null;
        }


        public static UtilityFx Fx(Passive p)
        {
            var fx = new UtilityFx();
            if (p == Passive.None) return fx;
            foreach (UtilityDef d in All) if ((p & d.Flag) != 0) fx = fx.Or(d.Fx);
            return fx;
        }
    }


    public sealed class UtilityDef
    {

        public readonly Passive Flag;

        public readonly string Id;

        public readonly string IdPrefix;

        public readonly bool PiercingAmmo;

        public readonly UtilityFx Fx;

        public UtilityDef(Passive flag, UtilityFx fx, string id = null, string idPrefix = null, bool piercingAmmo = false)
        {
            Flag = flag; Fx = fx; Id = id; IdPrefix = idPrefix; PiercingAmmo = piercingAmmo;
        }

        public bool Matches(string id, bool piercingAmmo)
        {
            if (Id != null) return id == Id;
            if (PiercingAmmo) return piercingAmmo;
            return IdPrefix != null && id.StartsWith(IdPrefix);
        }
    }





    public struct UtilityFx
    {

        public bool HalfFed;

        public bool StaminaUp;

        public bool SlotGuard;

        public bool LongRange;

        public bool NoPointBlank;

        public bool AimStack;

        public bool Pierce;

        public bool SpareMag;

        public bool SteadyBurst;

        public bool AimHoldsHurt;

        public bool QuietSteps;

        public bool PillboxFree;

        public bool DependUp;

        public bool NotAmmoInSlot;

        public bool UseFromSlot;

        public bool HandBody;

        public bool AimPart;

        public UtilityFx Or(UtilityFx o)
        {
            return new UtilityFx
            {
                HalfFed = HalfFed || o.HalfFed, StaminaUp = StaminaUp || o.StaminaUp, SlotGuard = SlotGuard || o.SlotGuard,
                LongRange = LongRange || o.LongRange, NoPointBlank = NoPointBlank || o.NoPointBlank, AimStack = AimStack || o.AimStack,
                Pierce = Pierce || o.Pierce, SpareMag = SpareMag || o.SpareMag, SteadyBurst = SteadyBurst || o.SteadyBurst,
                AimHoldsHurt = AimHoldsHurt || o.AimHoldsHurt, QuietSteps = QuietSteps || o.QuietSteps, PillboxFree = PillboxFree || o.PillboxFree,
                DependUp = DependUp || o.DependUp, NotAmmoInSlot = NotAmmoInSlot || o.NotAmmoInSlot, UseFromSlot = UseFromSlot || o.UseFromSlot,
                HandBody = HandBody || o.HandBody, AimPart = AimPart || o.AimPart,
            };
        }
    }
}
