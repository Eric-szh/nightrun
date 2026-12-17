using System;

namespace NightRun.Rules
{








    public sealed partial class Battle
    {

        public int Firepower;


        public int BossHp(int normal, int expertAdd, int masterAdd)
        {
            return normal + (Difficulty == RunDifficulty.Master ? masterAdd : Difficulty == RunDifficulty.Expert ? expertAdd : 0);
        }





        private void SoftenNormalRoom()
        {
            if (Boss || Difficulty != RunDifficulty.Normal) return;
            int dmg = Cfg.NormalRoomEnemyDmgPct;
            if (dmg < 100) EnemyDamagePct = Math.Max(0, EnemyDamagePct * dmg / 100);
            int pct = Cfg.NormalRoomEnemyHpPct;
            if (pct >= 100) return;
            foreach (Unit u in Units)
            {
                if (u.IsAlly) continue;
                u.MaxHp = Math.Max(1, u.MaxHp * pct / 100);
                u.Hp = Math.Min(u.Hp, u.MaxHp);
            }
        }




        public int NormalFewerHere(string siteId)
        {
            if (Boss || Difficulty != RunDifficulty.Normal) return 0;
            if (Cfg.NormalRoomFewer >= 0) return Cfg.NormalRoomFewer;
            switch (siteId)
            {
                case Sites.RatId: return Cfg.NormalFewerRat;
                case Sites.ScavId: return Cfg.NormalFewerScav;
                case Sites.DenId: return Cfg.NormalFewerDen;
                case Sites.CartelId: return Cfg.NormalFewerCartel;
                default: return 0;
            }
        }


        public int CampBossShot
        {
            get
            {
                int add = Difficulty == RunDifficulty.Expert ? Cfg.CampBossShotDamageExpert : Difficulty == RunDifficulty.Master ? Cfg.CampBossShotDamageMaster : 0;
                return Cfg.CampBossShotDamage + add;
            }
        }


        private Unit WithMeatRatHp(Unit u)
        {
            u.Hp = u.MaxHp = BossHp(Cfg.MeatRatHp, Cfg.MeatRatHpExpert, Cfg.MeatRatHpMaster);
            return u;
        }






        private Unit ArmCampBoss(Unit u)
        {
            u.Hp = u.MaxHp = BossHp(Cfg.CampBossHp, Cfg.CampBossHpExpert, Cfg.CampBossHpMaster);
            if (Firepower <= 0) return u;
            GunPick pick = GunPool.For(Cfg).PickUp(1, Firepower, GunSeedFor(u.Id), true, GunPool.Score(Enemies.CampBossWeapon(Cfg), Cfg));
            if (pick == null) return u;
            u.Gun = HeldItem.Of(pick.Weapon);
            u.Gun2 = HeldItem.Of(pick.Weapon.Clone());
            u.GunMods = pick.Mods.Length > 0 ? pick.Mods : null;
            return u;
        }







        internal WeaponSpec LowGun(int unitId, WeaponSpec fixedGun, out string[] mods, int tier = 0)
        {
            mods = null;
            if (Firepower <= 0) return fixedGun;
            GunPick pick = GunPool.For(Cfg).PickUp(0, Firepower, GunSeedFor(unitId), false, GunPool.Score(fixedGun, Cfg), false, tier >= 1);
            if (pick == null) return fixedGun;
            if (pick.Mods.Length > 0) mods = pick.Mods;
            return pick.Weapon;
        }



        internal Unit DenGunThief(int id, Pos p, WeaponSpec fixedGun, string[] fixedMods = null, int tier = 0)
        {
            string[] mods;
            WeaponSpec w = LowGun(id, fixedGun, out mods, tier);
            Unit u = Enemies.GunThief(id, p, Cfg, w, _rng);
            u.Tier = tier;
            u.GunMods = ReferenceEquals(w, fixedGun) ? fixedMods : mods;
            return u;
        }





        private void LedgerTrimNormal()
        {
            if (!LedgerRoom || Difficulty != RunDifficulty.Normal) return;
            bool gunNext = true;
            int guard = Units.Count;
            while (LedgerSoldiers > Math.Max(0, Cfg.LedgerNormalSoldiers) && guard-- > 0)
            {
                int at = -1;
                for (int pass = 0; pass < 2 && at < 0; pass++)
                {
                    bool wantGun = pass == 0 ? gunNext : !gunNext;
                    for (int i = Units.Count - 1; i >= 0; i--)
                    {
                        Unit u = Units[i];
                        if (u.IsAlly || u.LedgerBoss || !IsCartel(u.Kind) || (u.Gun != null) != wantGun) continue;
                        at = i;
                        break;
                    }
                }
                if (at < 0) break;
                Units.RemoveAt(at);
                gunNext = !gunNext;
            }
        }
    }
}
