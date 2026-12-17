using System;

namespace NightRun.Rules
{
    public sealed partial class Battle
    {



        private int RamBonus(WeaponSpec w, Unit who)
        {
            return w != null && w.Has(MeleeFx.Ram) ? StepsThisRound(who) * Cfg.RamDamagePerCell : 0;
        }


        private void RamNoise(WeaponSpec w, bool calmBefore)
        {
            if (w != null && w.Has(MeleeFx.Ram)) MakeNoise(Cfg.RamNoise, ActingAlly.Pos, NoiseKind.Thud, calmBefore);
        }
    }
}
