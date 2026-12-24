using System;

namespace NightRun.Rules
{
    public sealed partial class Battle
    {



        internal int RamBonus(WeaponSpec w, Unit who)
        {
            return w != null && w.Has(MeleeFx.Ram) ? StepsThisRound(who) * Cfg.RamDamagePerCell : 0;
        }
    }
}
