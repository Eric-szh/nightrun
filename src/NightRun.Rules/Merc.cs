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
            Func<RulesConfig, int> hp = FoeTiers.Of(tier).MercHp;
            if (hp != null) u.MaxHp = u.Hp = hp(c);
        }





        public static void MakeElite(Unit u, RulesConfig c, string affix)
        {
            if (u == null || u.Tier == FoeTiers.Elite.Id) return;
            SetTier(u, c, FoeTiers.Elite.Id);
            PutAffix(u, affix);
        }


        internal static void PutAffix(Unit u, string affix)
        {
            u.Affix = affix;
            EliteAffixDef d = EliteAffixes.Of(affix);
            if (d == null) return;
            if (d.Gives(EliteAffix.Cover)) u.Shields = true;
            d.Lend(u.States, StateOn.Unit);
        }





        public static string PickAffix(ulong seed, bool gunner, ICollection<string> taken = null, AffixTrip trip = null)
        {
            EliteAffixDef[] pool = EliteAffixes.Pool(gunner, taken, trip ?? AffixTrip.Bare);
            if (pool.Length == 0) return EliteAffixes.Own(EliteAffix.Swift);
            var rng = new Rng(Placements.Mix(seed, 0x454C495445UL));
            return pool[rng.Next(pool.Length)].Key;
        }





        public static int RollTier(RulesConfig c, RunDifficulty diff, ulong seed)
        {
            if (!c.EnemyTiers) return FoeTiers.Normal.Id;
            int pct = diff == RunDifficulty.Master ? c.VeteranPctMaster : diff == RunDifficulty.Expert ? c.VeteranPctExpert : c.VeteranPctNormal;
            var rng = new Rng(Placements.Mix(seed, 0x564554544945UL));
            return rng.Next(100) < pct ? FoeTiers.Veteran.Id : FoeTiers.Normal.Id;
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





        public static GunPick PickGun(RulesConfig c, GunKind kind, ulong seed, bool upperHalf = false, GunBook guns = null)
        {
            GunPool pool = (guns ?? GunBook.For(c)).Draw;
            double lo = pool.Mid(c.MercGunTierFrom), hi = pool.Mid(c.MercGunTierTo);
            if (upperHalf) lo = (lo + hi) / 2;
            var rng = new Rng(Placements.Mix(seed, 0x4D455243474E5FUL));
            List<GunCandidate> inWin = Filter(pool, pool.InWindow(lo, hi, false, GunUser.Merc), kind);
            if (inWin.Count == 0)
            {
                List<GunCandidate> all = Filter(pool, pool.InWindow(double.MinValue, double.MaxValue, false, GunUser.Merc), kind);
                if (all.Count == 0) return null;
                double mid = (lo + hi) / 2;
                all.Sort((a, b) => Math.Abs(a.Score - mid).CompareTo(Math.Abs(b.Score - mid)));
                inWin = all.GetRange(0, Math.Min(5, all.Count));
            }
            return pool.Take(inWin[rng.Next(inWin.Count)]);
        }

        private static List<GunCandidate> Filter(GunPool pool, List<GunCandidate> list, GunKind kind)
        {
            var res = new List<GunCandidate>();
            foreach (GunCandidate x in list) if (pool.KindOf(x) == kind) res.Add(x);
            return res;
        }





        public static Unit Soldier(int id, Pos pos, RulesConfig c, char ch, Rng rng, ulong gunSeed, int tier = 0, GunBook guns = null)
        {
            GunKind kind;
            Unit u;
            if (!GunKindOf(ch, out kind)) { u = EnemyDefs.Spawn(EnemyDefs.MercMelee, id, pos, c); SetTier(u, c, tier); return u; }
            u = EnemyDefs.Spawn(EnemyDefs.MercGun, id, pos, c);
            SetTier(u, c, tier);
            GunPick pick = PickGun(c, kind, gunSeed != 0 ? gunSeed : rng.NextU64(), FoeTiers.Of(tier).BetterGun, guns);
            if (pick == null) GunRegistry.Say("[雇佣兵] 枪池里没有这一类枪（" + kind + "），改拿哨兵3型手枪");
            WeaponSpec w = pick != null ? pick.Weapon : Cartel.Sentinel(c, guns);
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
