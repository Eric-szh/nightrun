using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class GunSheet
    {
        public static Dictionary<string, object> Of(RulesConfig cfg, WeaponSpec w, int[] s)
        {
            return new Dictionary<string, object>
            {
                { "kind", w.Kind.ToString() },
                { "caliber", w.Caliber },
                { "two_handed", w.TwoHanded },
                { "long", w.Long },
                { "bulk", w.Bulk },
                { "shots", w.ShotsPerAction },
                { "pellets", w.Pellets },
                { "damage", w.Shotgun ? Weapons.PelletDamageOf(cfg, w) : w.Grenade ? DamageCalc.GrenadeCentre(cfg, w) : w.Damage },
                { "hit", Battle.ShownHit(cfg, w) },
                { "magazine", w.Magazine },
                { "noise", w.Noise },
                { "range", w.RangeMax },
                { "falloff", w.FalloffPerCell },
                { "jam_permille", w.JamPermille },
                { "reload_cost", Battle.ReloadCostWith(w, false, cfg) },
                { "free_aims", w.FreeAims },
                { "suppressed", w.Suppressed },
                { "care", w.Care },
                { "caliber_unadapted", w.CaliberUnadapted },

                { "shot_ap", w.ShotApOf(cfg) },
                { "single_ap", w.SingleApOf(cfg) },
                { "modes", w.ModesList().ConvertAll(m => FireModes.IdOf(m)).ToArray() },
                { "suppresses", w.SuppressesOf(cfg) },
                { "overflow_pct", Weapons.OverflowPct(cfg, w) },
                { "overflow_unaimed", w.OverflowUnaimedOf(cfg) },
                { "bolt_ap", w.BoltCost },
                { "cells", w.Cell },
                { "cell_per_shot", w.CellPerShot },
                { "care_loss", Weapons.CareLossPerShot(w, cfg) },

                { "firepower", s[GunMods.Fp] },
                { "accuracy", s[GunMods.Acc] },
                { "recoil", s[GunMods.Rec] },
                { "reliability", s[GunMods.Rel] },
                { "ergonomics", s[GunMods.Ergo] },
                { "style", s[GunMods.Style] },
            };
        }
    }
}
