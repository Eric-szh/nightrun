using System;

namespace NightRun.Rules
{

    public enum CareTier { Clean, Fouled, Heavy }


    public sealed partial class Battle
    {
        private const ulong EnemyCareSalt = 0x43415245UL;






        private void SoilGuns(Unit u)
        {
            if (Dummies || u == null || u.IsAlly) return;
            SoilGun(u, u.Gun, 0);
            SoilGun(u, u.Gun2, 1);
        }

        private void SoilGun(Unit u, HeldItem g, int index)
        {
            if (g == null || g.Weapon == null || !g.Weapon.IsGun) return;
            bool cartel = IsCartel(u.Kind);
            int min = cartel ? Cfg.EnemyCareCartelMin : Cfg.EnemyCareScavMin;
            int max = cartel ? Cfg.EnemyCareCartelMax : Cfg.EnemyCareScavMax;
            var rng = new Rng(Placements.Mix(GunSeedFor(u.Id), EnemyCareSalt + (ulong)index));
            WeaponSpec w = g.Weapon.Clone();
            w.Care = Math.Max(0, Math.Min(1000, min + rng.Next(Math.Max(0, max - min) + 1)));
            if (w.Repairability <= 0) w.Repairability = GunMods.Repairability(w.Id);
            g.Weapon = w;
        }


        internal void EnemyWear(WeaponSpec w, int shots)
        {
            if (Dummies || w == null || shots <= 0) return;
            w.Care = Math.Max(0, w.Care - shots * Weapons.CareLossPerShot(w, Cfg));
        }
    }
}
