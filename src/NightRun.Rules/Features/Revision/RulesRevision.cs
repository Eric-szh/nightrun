using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightRun.Rules
{




    public static class RulesRevision
    {
        public static readonly string[] Kinds = { "gun", "attachment", "melee", "armor" };


        private static readonly int[] Few = { 0, 80, 260 };
        private static readonly int[] Rest = { 40, 120, 180 };
        private const int MidStat = 60;
        private static readonly string[] ClassMarks = { "smg", "rifle", "sniper", "mg" };


        public static string Of(string kind, RulesConfig c, string overrides)
        {
            var sb = new StringBuilder();
            switch (kind)
            {
                case "gun": Guns(sb, c, overrides); break;
                case "attachment": Attachments(sb); break;
                case "melee": Melee(sb, c); break;
                case "armor": Armor(sb, c); break;
                default: return null;
            }
            return Hash(sb);
        }

        private static void Guns(StringBuilder sb, RulesConfig c, string overrides)
        {
            Put(sb, c.OwnGuns);
            Put(sb, overrides);
            GunTable table = GunRegistry.For(c);
            var ids = new List<string>();
            foreach (VanillaGun g in GunMods.Guns) ids.Add(g.Id);
            foreach (SignatureGunDef d in SignatureGuns.Guns) if (!ids.Contains(d.Id)) ids.Add(d.Id);
            foreach (string id in table.Order) if (!ids.Contains(id)) ids.Add(id);
            ids.Sort(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                Put(sb, id);
                Put(sb, table.RowKey(id));
                VanillaGun v = table.BaseOf(id) ?? GunMods.Gun(id);
                int[] s = v != null ? v.Base : Flat();
                int cal = v != null ? v.Caliber : Calibers.Fallback;
                foreach (SignatureGunDef d in SignatureGuns.Guns)
                {
                    if (d.Id != id) continue;
                    var traits = new GunTraits { Fitted = d.Needs == null ? new List<string>() : new List<string> { d.Needs } };
                    Gun(sb, c, table, id, cal, d.Stats, traits);
                }
                Gun(sb, c, table, id, cal, s, null);
            }
            foreach (int cal in Calibers.AsTargets) Sweep(sb, c, table, cal, null, Few);
            Sweep(sb, c, table, Calibers.Fallback, null, Rest);
            foreach (string mark in ClassMarks) Sweep(sb, c, table, Calibers.Fallback, mark, Few);

            foreach (int b in new[] { 60, 100, 180, 300 })
                foreach (int pct in new[] { 0, 25, -20 })
                {
                    Put(sb, GunMods.NightStat(b * (100 + pct) / 100 + 5, b, 60, pct, 5, 0, 0, c));
                    Put(sb, GunMods.NightStat(b * (100 + pct) / 100 + 5, b, 60, pct, 5, 10, 2, c));
                }
        }


        private static void Sweep(StringBuilder sb, RulesConfig c, GunTable table, int cal, string mark, int[] points)
        {
            for (int k = 0; k < 6; k++)
                foreach (int p in points)
                {
                    int[] s = Flat();
                    s[k] = p;
                    Gun(sb, c, table, "nightrun.sample", cal, s, mark == null ? null : new GunTraits { ClassMark = mark });
                }
        }

        private static int[] Flat() { return new[] { MidStat, MidStat, MidStat, MidStat, MidStat, MidStat }; }

        private static void Gun(StringBuilder sb, RulesConfig c, GunTable table, string id, int cal, int[] s, GunTraits traits)
        {
            WeaponSpec w = Weapons.Gun(id, cal, s[GunMods.Fp], s[GunMods.Acc], s[GunMods.Rec], s[GunMods.Rel], s[GunMods.Ergo], c, 0, 0, 0, traits, table);
            Dictionary<string, object> d = GunSheet.Of(c, w, s);
            d.Remove("care");
            Put(sb, d);
        }

        private static void Attachments(StringBuilder sb)
        {
            foreach (GunPartDef d in GunParts.All)
            {
                GunPartFx f = d.Fx;
                Put(sb, d.Id);
                Put(sb, new object[] { f.Retarget, f.KeepAimAlive, f.KeepAimKill, f.WatchChains, f.StepOnKill, f.StillThroughCover, f.FreeReloadOnLastKill,
                    f.OnlyTarget, f.StopOnDown, f.Pour, f.TripleCalibrated, f.StepOnCalibratedHit, f.Snipe, f.StepOnAim, f.QuickDraw, f.SharedSight });
            }
            foreach (SignaturePartDef d in SignatureGuns.Parts)
            {
                Put(sb, d.Id);
                Put(sb, d.Pct);
                Put(sb, d.Flat);
                Put(sb, d.Range10);
            }
        }

        private static void Melee(StringBuilder sb, RulesConfig c)
        {
            foreach (MeleeItemDef d in MeleeDefs.Vanilla)
            {
                Blade(sb, c, d.Id, MeleeMod.None);
                foreach (MeleeModDef m in MeleeMods.All) Blade(sb, c, d.Id, m.Mod);
            }
        }

        private static void Blade(StringBuilder sb, RulesConfig c, string id, MeleeMod mods)
        {
            WeaponSpec w = Weapons.Melee(new MeleeInput { Id = id, Mods = mods }, c);
            Put(sb, id);
            Put(sb, new object[] { (int)mods, w.Damage, w.MeleeHitMod, w.Dodge, w.Pierce, w.Tear, w.BleedPct, w.Reach, w.DrawCost, w.DrawFirstHit,
                w.LightPct, w.LightStamina, (int)w.Fx, w.PainPct, w.SharpWearPct, w.FreeFirstLight, w.SpotPlus, w.SneakPlusPct, w.ModSlots, w.Style, w.ThroughCover });
        }

        private static void Armor(StringBuilder sb, RulesConfig c)
        {
            var ids = new List<string> { ArmorDefs.VanillaLining };
            foreach (ArmorItemDef d in ArmorDefs.Own) ids.Add(d.Id);
            foreach (string id in ids)
            {
                ArmorPiece p = ArmorDefs.New(id, c);
                Put(sb, id);
                Put(sb, new object[] { p.Max, p.Prot, p.Eff, p.TempHp, p.Acc, p.Dodge, p.Plate, p.Fixable });
            }

            for (int dodge = 0; dodge >= -30; dodge--)
                Put(sb, ArmorKit.Of(new[] { new ArmorPiece { Max = 1, Dur = 1, Dodge = dodge } }).Weight(c));
        }

        private static void Put(StringBuilder sb, object v)
        {
            var map = v as IDictionary<string, object>;
            if (map != null)
            {
                var keys = new List<string>(map.Keys);
                keys.Sort(StringComparer.Ordinal);
                foreach (string k in keys) { sb.Append(k).Append('='); Put(sb, map[k]); }
                return;
            }
            if (!(v is string) && v is IEnumerable)
            {
                sb.Append('[');
                foreach (object x in (IEnumerable)v) Put(sb, x);
                sb.Append(']');
                return;
            }
            sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append(';');
        }


        private static string Hash(StringBuilder sb)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < sb.Length; i++) { h ^= sb[i]; h = unchecked(h * 1099511628211UL); }
            return h.ToString("x16");
        }
    }
}
