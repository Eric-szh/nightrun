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


        private ulong GearSeedFor(Unit u)
        {
            OwnGearState own = u.State<OwnGearState>();
            return own != null ? own.Seed : GunSeedFor(u.Id);
        }


        private int ZoneOf(Unit u)
        {
            OwnGearState own = u.State<OwnGearState>();
            return own != null ? own.Zone : MercZone;
        }



        private GearLeft LeftOf(Unit u)
        {
            var left = new GearLeft { SpareMags = u.SpareMags, Grenade = u.Grenade, CarryUsed = u.Cards != null && u.Cards.CarryUsed, Under = u.UnderLoaded };
            HeldItem[] hands = { u.Gun, u.Gun2 };
            for (int i = 0; i < hands.Length; i++)
            {
                HeldItem g = hands[i];
                if (g == null || g.Weapon == null || !g.Weapon.IsGun) continue;
                left.Guns[i * 3] = g.Loaded;
                left.Guns[i * 3 + 1] = g.Jammed ? 1 : 0;
                left.Guns[i * 3 + 2] = g.Weapon.Care;
            }
            if (u.Kit != null) left.Plates = Array.ConvertAll(u.Kit.Pieces, p => p.Dur);
            return left;
        }


        private void PutBack(Unit u, GearLeft left)
        {
            u.SpareMags = left.SpareMags;
            u.Grenade = left.Grenade;
            u.UnderLoaded = left.Under;
            HeldItem[] hands = { u.Gun, u.Gun2 };
            for (int i = 0; i < hands.Length; i++)
            {
                HeldItem g = hands[i];
                if (g == null || g.Weapon == null || !g.Weapon.IsGun || left.Guns[i * 3] < 0) continue;
                g.Loaded = Math.Min(left.Guns[i * 3], g.Weapon.Magazine);
                g.Jammed = left.Guns[i * 3 + 1] == 1;
                WeaponSpec w = g.Weapon.Clone();
                w.Care = left.Guns[i * 3 + 2];
                g.Weapon = w;
            }

            if (left.CarryUsed) CardsOf(u).CarryUsed = true;
            if (u.Kit == null || u.Kit.Pieces.Length != left.Plates.Length) return;
            for (int i = 0; i < left.Plates.Length; i++)
            {
                ArmorPiece p = u.Kit.Pieces[i];
                p.Dur = Math.Min(left.Plates[i], p.Max);
                if (p.Temp > 0) p.FillTemp();
            }
        }


        private void ReadyGear(RoomMemory mem)
        {
            foreach (Unit u in Units)
            {
                SoilGuns(u);
                GearLeft left;
                if (mem != null && !u.IsAlly && !u.Pest && mem.Left.TryGetValue(u.Id, out left)) PutBack(u, left);
            }
        }


        private void KeepLeft(RoomMemory m, RoomMemory prev)
        {
            if (prev != null) foreach (var kv in prev.Left) if (!m.GoneUnits.Contains(kv.Key) && Find(kv.Key) == null) m.Left[kv.Key] = kv.Value;
            foreach (Unit u in Units)
                if (!u.IsAlly && !u.Pest && u.ChaseSquad < 0 && !u.Down && !u.Panicked && u.Body == BodyState.Up) m.Left[u.Id] = LeftOf(u);
        }

        private void SoilGun(Unit u, HeldItem g, int index)
        {
            if (g == null || g.Weapon == null || !g.Weapon.IsGun) return;
            bool cartel = IsCartel(u.Kind);
            int min = cartel ? Cfg.EnemyCareCartelMin : Cfg.EnemyCareScavMin;
            int max = cartel ? Cfg.EnemyCareCartelMax : Cfg.EnemyCareScavMax;
            var rng = new Rng(Placements.Mix(GearSeedFor(u), EnemyCareSalt + (ulong)index));
            WeaponSpec w = g.Weapon.Clone();
            w.Care = Math.Max(0, Math.Min(1000, min + rng.Next(Math.Max(0, max - min) + 1)));
            if (w.Repairability <= 0) w.Repairability = GunMods.Repairability(w.Id);
            g.Weapon = w;
        }
    }
}
