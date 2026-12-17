using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public static class Merc
    {
        public const char MeleeChar = 'm', PistolChar = 'p', SmgChar = 'a', RifleChar = 'i', ShotgunChar = 'v', SniperChar = 'j', RifleStdChar = 'I', RifleHeavyChar = 'H';

        public const string Chars = "mpaivjIH", GunChars = "paivjIH";

        public static bool IsChar(char ch) { return Chars.IndexOf(ch) >= 0; }


        public static bool Is(string kind) { return EnemyDefs.Of(kind).Family == EnemyFamily.Merc; }


        private static void SetTier(Unit u, RulesConfig c, int tier)
        {
            u.Tier = tier;
            if (tier >= 1) { u.MaxHp = u.Hp = c.MercVeteranHp; }
            if (tier >= 2) { u.MaxHp = u.Hp = c.MercEliteHp; }
        }





        public static void MakeElite(Unit u, RulesConfig c, EliteAffix affix)
        {
            if (u == null || u.Tier >= 2) return;
            SetTier(u, c, 2);
            u.Affix = (int)affix;
            if (affix == EliteAffix.Cover) u.Shields = true;
        }





        public static EliteAffix PickAffix(ulong seed, bool gunner, int taken)
        {
            var pool = new List<EliteAffix>();
            for (int a = 1; a <= 8; a++)
            {
                if ((taken & (1 << a)) != 0) continue;
                if (!gunner && a == (int)EliteAffix.Pierce) continue;
                if (gunner && a == (int)EliteAffix.Retaliate) continue;
                pool.Add((EliteAffix)a);
            }
            if (pool.Count == 0) return EliteAffix.Swift;
            var rng = new Rng(Placements.Mix(seed, 0x454C495445UL));
            return pool[rng.Next(pool.Count)];
        }





        public static int RollTier(RulesConfig c, RunDifficulty diff, ulong seed)
        {
            if (!c.EnemyTiers) return 0;
            int pct = diff == RunDifficulty.Master ? c.VeteranPctMaster : diff == RunDifficulty.Expert ? c.VeteranPctExpert : c.VeteranPctNormal;
            var rng = new Rng(Placements.Mix(seed, 0x564554544945UL));
            return rng.Next(100) < pct ? 1 : 0;
        }


        public static bool GunKindOf(char ch, out GunKind kind)
        {
            switch (ch)
            {
                case PistolChar: kind = GunKind.Pistol; return true;
                case SmgChar: kind = GunKind.Smg; return true;
                case ShotgunChar: kind = GunKind.Shotgun; return true;
                case SniperChar: kind = GunKind.Sniper; return true;
                case RifleChar: case RifleStdChar: case RifleHeavyChar: kind = GunKind.Rifle; return true;
                default: kind = GunKind.Pistol; return false;
            }
        }





        public static GunPick PickGun(RulesConfig c, GunKind kind, ulong seed, bool upperHalf = false)
        {
            GunPool pool = GunPool.For(c);
            double lo = pool.Mid(c.MercGunTierFrom), hi = pool.Mid(c.MercGunTierTo);
            if (upperHalf) lo = (lo + hi) / 2;
            var rng = new Rng(Placements.Mix(seed, 0x4D455243474E5FUL));
            List<GunCandidate> inWin = Filter(pool, pool.InWindow(lo, hi, false, false, false), kind, c);
            if (inWin.Count == 0)
            {
                List<GunCandidate> all = Filter(pool, pool.InWindow(double.MinValue, double.MaxValue, false, false, false), kind, c);
                if (all.Count == 0) return null;
                double mid = (lo + hi) / 2;
                all.Sort((a, b) => Math.Abs(a.Score - mid).CompareTo(Math.Abs(b.Score - mid)));
                inWin = all.GetRange(0, Math.Min(5, all.Count));
            }
            GunCandidate x = inWin[rng.Next(inWin.Count)];
            WeaponSpec w = x.Foreign ? x.ForeignSpec.Clone() : GunMods.Spec(x.GunId, x.Mods, c);
            return new GunPick { GunId = x.GunId, Mods = x.Foreign ? new string[0] : (string[])x.Mods.Clone(), Weapon = w, Score = x.Score, Tier = x.Tier, Foreign = x.Foreign };
        }

        private static List<GunCandidate> Filter(GunPool pool, List<GunCandidate> list, GunKind kind, RulesConfig c)
        {
            var res = new List<GunCandidate>();
            foreach (GunCandidate x in list)
            {
                WeaponSpec w = x.Foreign ? x.ForeignSpec : GunMods.Spec(x.GunId, x.Mods, c);
                if (w != null && w.Kind == kind) res.Add(x);
            }
            return res;
        }





        public static Unit Soldier(int id, Pos pos, RulesConfig c, char ch, Rng rng, ulong gunSeed, int tier = 0)
        {
            GunKind kind;
            Unit u;
            if (!GunKindOf(ch, out kind)) { u = EnemyDefs.Spawn(EnemyDefs.MercMelee, id, pos, c); SetTier(u, c, tier); return u; }
            u = EnemyDefs.Spawn(EnemyDefs.MercGun, id, pos, c);
            SetTier(u, c, tier);
            GunPick pick = PickGun(c, kind, gunSeed != 0 ? gunSeed : rng.NextU64(), tier >= 1);
            WeaponSpec w = pick != null ? pick.Weapon : Cartel.Sentinel(c);
            u.GunMods = pick != null && pick.Mods.Length > 0 ? pick.Mods : null;
            int min = Math.Min(c.GunmanLoadedMin, w.Magazine);
            u.Gun = new HeldItem { Weapon = w, Loaded = min + rng.Next(w.Magazine - min + 1) };
            u.SpareMags = c.GunmanSpareMags;
            if (ch == RifleStdChar || ch == RifleHeavyChar)
            {
                ArmorPiece plate = ArmorDefs.New(ch == RifleHeavyChar ? ArmorDefs.PlateHeavy : ArmorDefs.PlateStandard, c);
                if (plate != null) { u.Kit = ArmorKit.Of(new[] { plate }); u.ArmorWeight = u.Kit.Weight(c); }
            }
            return u;
        }
    }
}
