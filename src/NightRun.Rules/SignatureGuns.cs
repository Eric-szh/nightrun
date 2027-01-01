using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    [Flags]
    public enum GunSpecial
    {
        None = 0,

        LastRound = 1,

        Calibrate = 2,
    }


    public sealed class SignatureGunDef
    {
        public string Id;

        public string Needs;

        public string ForcedMark;

        public int[] Stats;

        public int Magazine;

        public int Damage10, Range10;
        public GunSpecial Special;
    }


    public sealed class SignaturePartDef
    {
        public string Id;
        public int[] Pct, Flat;
        public int Range10;
    }


    public sealed class SignatureKnifeDef
    {
        public string Id;

        public int Damage;
        public int Style;
        public MeleeFx Fx;
    }


    public sealed class FittedPart
    {
        public string Id;
        public int[] Pct = new int[6], Flat = new int[6];
    }

    public static class SignatureGuns
    {

        public const string FxTag = "nightrun.gun_fx";


        private static readonly string[] PoolOnly = { "lin_smg", "lin_sr" };


        public static readonly SignatureGunDef[] Guns =
        {
            new SignatureGunDef { Id = "lin_l9", Needs = "l9_smgkit", ForcedMark = "smg", Stats = new[] { 120, 80, 65, 95, 55, 65 }, Magazine = 20, Special = GunSpecial.LastRound },
            new SignatureGunDef { Id = "lin_l9", Stats = new[] { 50, 95, 45, 95, 50, 45 }, Magazine = 7, Special = GunSpecial.LastRound },
            new SignatureGunDef { Id = "testgun", Stats = new[] { 95, 100, 65, 100, 50, 70 }, Magazine = 20, Damage10 = 44, Range10 = 1, Special = GunSpecial.Calibrate },
        };

        public static readonly SignaturePartDef[] Parts =
        {
            new SignaturePartDef { Id = "mh7_barrel_combo", Pct = new[] { 10, 20, 30, -5, -15, 20 }, Flat = new[] { 6, 6, 9, -2, -4, 6 }, Range10 = 2 },
        };

        public static readonly SignatureKnifeDef[] Knives =
        {
            new SignatureKnifeDef { Id = "lin_knife", Damage = 40, Style = 100, Fx = MeleeFx.Silence },
            new SignatureKnifeDef { Id = "lin_preview_dual", Style = 115, Fx = MeleeFx.Link },
            new SignatureKnifeDef { Id = "lin_preview_dual_fire", Style = 135, Fx = MeleeFx.Link },
        };


        public static SignatureGunDef Of(string id, IList<string> fitted)
        {
            if (id == null) return null;
            foreach (SignatureGunDef d in Guns)
                if (d.Id == id && (d.Needs == null || Has(fitted, d.Needs))) return d;
            return null;
        }


        public static bool UpgradeOnly(string id) { return Of(id, null) != null || Array.IndexOf(PoolOnly, id) >= 0; }

        public static SignatureKnifeDef Knife(string id)
        {
            foreach (SignatureKnifeDef d in Knives) if (d.Id == id) return d;
            return null;
        }

        public static SignaturePartDef Part(string id)
        {
            foreach (SignaturePartDef d in Parts) if (d.Id == id) return d;
            return null;
        }


        public static int PartRange(IList<string> fitted)
        {
            int n = 0;
            foreach (SignaturePartDef d in Parts) if (Has(fitted, d.Id)) n += d.Range10;
            return n;
        }


        public static GunSpecial SpecialOf(string tag)
        {
            if (tag == null) return GunSpecial.None;
            switch (tag.Trim().ToLowerInvariant())
            {
                case "last_round": return GunSpecial.LastRound;
                case "calibrate": return GunSpecial.Calibrate;
                default: return GunSpecial.None;
            }
        }







        public static int[] Stats(SignatureGunDef row, int[] freshBase, int[] itemBase, int[] itemCurrent, IList<FittedPart> fitted, RulesConfig c)
        {
            var rawPct = new int[6];
            var rawFlat = new int[6];
            var pct = new int[6];
            var flat = new int[6];
            if (fitted != null)
                foreach (FittedPart p in fitted)
                {
                    for (int k = 0; k < 6; k++) { rawPct[k] += p.Pct[k]; rawFlat[k] += p.Flat[k]; }
                    if (p.Id == row.Needs) continue;
                    SignaturePartDef own = Part(p.Id);
                    for (int k = 0; k < 6; k++)
                    {
                        if (k == GunMods.Fp && p.Id == Abilities.UnderGlId) continue;
                        pct[k] += own != null ? own.Pct[k] : p.Pct[k];
                        flat[k] += own != null ? own.Flat[k] : p.Flat[k];
                    }
                }
            int cond = 0, best = -1;
            foreach (int x in new[] { 0, 15, -15, 30, -30 })
            {
                int hit = 0;
                for (int k = 0; k < 6; k++)
                    if (itemBase != null && itemCurrent != null && itemBase[k] * (100 + x + rawPct[k]) / 100 + rawFlat[k] == itemCurrent[k]) hit++;
                if (hit > best) { best = hit; cond = x; }
            }
            var s = new int[6];
            for (int k = 0; k < 6; k++)
            {
                int b = row.Stats[k];
                if (freshBase != null && itemBase != null && freshBase[k] > 0 && itemBase[k] > freshBase[k])
                    b = GunMods.PrintedBase((int)(((long)b * itemBase[k] + freshBase[k] / 2) / freshBase[k]), b, c);
                s[k] = (b * (100 + cond + pct[k]) + 50) / 100 + flat[k];
            }
            return s;
        }

        private static bool Has(IList<string> list, string id)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++) if (list[i] == id) return true;
            return false;
        }
    }
}
