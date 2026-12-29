using System.Collections.Generic;

namespace NightRun.Rules
{
    public static partial class Enemies
    {





        public static WeaponSpec Nestfire(RulesConfig c, GunBook guns = null) { return (guns ?? GunBook.For(c)).Fixed(t => Weapons.Gun("handmade_pistol", 22, 20, 30, 65, 30, 50, c, 0, 0, 0, new GunTraits { Style = 15 }, t)); }




        public static WeaponSpec CampBossWeapon(RulesConfig c, GunBook guns = null) { return (guns ?? GunBook.For(c)).Fixed(t => GunMods.Spec(c.CampBossGun, c.CampBossGunMods, c, t)); }






        public static Unit CampBoss(int id, Pos pos, RulesConfig c, GunBook guns = null)
        {
            Unit u = ScavRaider(id, pos, c, "hatchet", c.RaiderBossArmor);
            u.Hp = u.MaxHp = c.CampBossHp;
            u.AttackDamage = c.GunmanButtDamage;
            u.AttackClass = WeaponClass.Blunt;
            u.AttackBleedChance = 0;
            u.MeleeStyle = 0;
            u.MeleeId = null;
            u.Gun = HeldItem.Of(CampBossWeapon(c, guns));
            u.Gun2 = HeldItem.Of(CampBossWeapon(c, guns));
            u.SpareMags = c.GunmanSpareMags;
            u.GunMods = c.CampBossGunMods;
            u.Shields = true;
            u.Brain = GunBrain.Instance;
            return u;
        }





        public static WeaponSpec Ironcraft(RulesConfig c, GunBook guns = null) { return (guns ?? GunBook.For(c)).Fixed(t => Weapons.Gun("heavy_handmade_pistol", 10, 30, 40, 30, 34, 40, c, 0, 0, 0, new GunTraits { Style = 30 }, t)); }






        public static Unit GunThief(int id, Pos pos, RulesConfig c, WeaponSpec gun, Rng rng)
        {
            Unit u = EnemyDefs.Spawn(gun.Caliber == 10 ? EnemyDefs.GunThief10 : EnemyDefs.GunThief22, id, pos, c);
            int min = System.Math.Min(c.GunmanLoadedMin, gun.Magazine);
            u.Gun = new HeldItem { Weapon = gun, Loaded = min + rng.Next(gun.Magazine - min + 1) };
            u.SpareMags = c.GunmanSpareMags;
            return u;
        }





        public static Unit CartelMelee(int id, Pos pos, RulesConfig c)
        {
            return EnemyDefs.Spawn(EnemyDefs.CartelMelee, id, pos, c);
        }


        public static Unit CartelGunman(int id, Pos pos, RulesConfig c, Rng rng, GunBook guns = null)
        {
            Unit u = EnemyDefs.Spawn(EnemyDefs.CartelGun, id, pos, c);
            WeaponSpec gun = Ironcraft(c, guns);
            int min = System.Math.Min(c.GunmanLoadedMin, gun.Magazine);
            u.Gun = new HeldItem { Weapon = gun, Loaded = min + rng.Next(gun.Magazine - min + 1) };
            u.SpareMags = c.GunmanSpareMags;
            return u;
        }






        public static Unit GunScavenger(Unit scav, RulesConfig c, WeaponSpec gun, Rng rng)
        {
            Unit u = Scavenger(scav.Id, scav.Pos, c, scav.Mood == Mood.Waiting);
            u.Facing = scav.Facing;
            u.AttackDamage = c.GunmanButtDamage;
            u.AttackClass = WeaponClass.Blunt;
            u.MeleeStyle = 0;
            int min = System.Math.Min(c.GunmanLoadedMin, gun.Magazine);
            u.Gun = new HeldItem { Weapon = gun, Loaded = min + rng.Next(gun.Magazine - min + 1) };
            u.SpareMags = c.GunmanSpareMags;
            u.Brain = GunBrain.Instance;
            return u;
        }
    }














    public sealed class GunBrain : IEnemyBrain
    {
        public static readonly GunBrain Instance = new GunBrain();

        private static bool HasAmmo(Unit u) { return u.Gun != null && (u.Gun.Loaded > 0 || u.SpareMags > 0 || (u.Gun2 != null && u.Gun2.Loaded > 0)); }





        private static bool NeedsReload(Unit u)
        {
            bool empty = u.Gun.Loaded <= 0 || (u.Gun2 != null && u.Gun2.Loaded <= 0);
            bool allEmpty = u.Gun.Loaded <= 0 && (u.Gun2 == null || u.Gun2.Loaded <= 0);
            return allEmpty || (empty && u.SpareMags > 0);
        }

        public void Plan(Battle b, Unit u, HashSet<int> claimed)
        {
            if (u.Panicked) { b.PlanPanic(u, claimed); return; }
            if (u.Mood != Mood.Hostile) { ResidentBrain.Instance.Plan(b, u, claimed); return; }
            Unit p = b.TargetFor(u);

            if (!HasAmmo(u)) { b.PlanCard(u, claimed); return; }
            if (u.Gun.Jammed || (u.Gun2 != null && u.Gun2.Jammed)) { u.Intent = new Intent { Kind = IntentKind.ClearJam, Dest = u.Pos, TargetId = p.Id }; return; }
            if (NeedsReload(u)) { u.Intent = new Intent { Kind = IntentKind.Reload, Dest = u.Pos, TargetId = p.Id }; return; }

            b.PlanCard(u, claimed);
        }

        public void Act(Battle b, Unit u)
        {
            if (u.Mood != Mood.Hostile) { ResidentBrain.Instance.Act(b, u); return; }
            if (b.PainBreaks(u) && !b.IsNumb(u)) { b.Flee(u); return; }
            Unit p = b.TargetFor(u);
            if (u.Intent.Card != CardKind.None) { b.ActCard(u); return; }
            switch (u.Intent.Kind)
            {
                case IntentKind.Fire:
                    b.EnemyShoot(u);
                    break;
                case IntentKind.Reposition:
                    b.EnemyMoveToward(u, u.Intent.Dest, b.MoveOf(u));
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    b.EnemyShoot(u);
                    break;
                case IntentKind.Reload:
                    b.EnemyReload(u);
                    break;
                case IntentKind.ClearJam:
                    b.EnemyClearJam(u);
                    break;
                case IntentKind.Throw:
                    b.EnemyThrow(u);
                    break;
                default:
                    MeleeBrain.Instance.Act(b, u);
                    break;
            }
        }
    }
}
