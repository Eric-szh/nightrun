using System;

namespace NightRun.Rules
{

    public sealed partial class Battle
    {

        public int EnemyHitBonus;





        private void ArmScavengers(int toGun)
        {
            for (int i = 0; i < Units.Count && toGun > 0; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Gun != null || u.Def != EnemyDefs.Scavenger) continue;
                string[] mods;
                WeaponSpec w = LowGun(u.Id, Enemies.Nestfire(Cfg, Guns), out mods);
                Units[i] = Enemies.GunScavenger(u, Cfg, w, _rng);
                Units[i].GunMods = mods;
                TonightGunsAdded++;
                toGun--;
            }
        }
    }
}
