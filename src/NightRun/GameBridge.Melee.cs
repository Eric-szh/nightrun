using System;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class GameBridge
    {
        public const string MeleeType = "MELEE_WEAPON";


        internal static bool IsMeleeItem(GameItem item)
        {
            if (item == null) return false;
            if (Melee.ContainsKey(item.identifier)) return true;
            return HasType(item, MeleeType) && !IsGunItem(item) && item.identifier != Abilities.FlashlightId;
        }


        internal static bool TryMeleeClass(GameItem item, out WeaponClass cls)
        {
            cls = WeaponClass.Unarmed;
            if (item == null) return false;
            if (Melee.TryGetValue(item.identifier, out cls)) return true;
            if (!IsMeleeItem(item)) return false;
            MeleeFx fx;
            cls = MeleeDefs.ForeignClass(MeleeInputOf(item), RunSession.Config, out fx);
            return true;
        }


        internal static WeaponSpec MeleeWeapon(GameItem item, RulesConfig cfg)
        {
            if (!IsMeleeItem(item)) return null;
            return Weapons.Melee(MeleeInputOf(item), cfg);
        }


        internal static MeleeInput MeleeInputOf(GameItem item)
        {
            var m = new MeleeInput { Id = item.identifier, Condition = MeleeConditionOf(item), Mods = KnifeSlots.ModsOf(item) };
            if (MeleeDefs.Of(item.identifier) != null) return m;
            try { m.Price = (int)Math.Min(int.MaxValue, Math.Max(0L, item.unitValue)); } catch (Exception) { m.Price = -1; }
            try
            {
                var s = item.shape;
                if (s != null) { m.Length = Math.Max(s.width, s.height); m.Width = Math.Min(s.width, s.height); }
            }
            catch (Exception) { }
            m.BladeTag = item.IsTag("BLADE_ITEM_TAG");
            m.SharpTag = item.IsTag("MELEE_SHARP_WEAPON_TAG");
            m.BluntTag = item.IsTag("MELEE_BLUNT_WEAPON_TAG");
            try { m.AuthorClass = StrTag(item, MeleeDefs.ClassTag); } catch (Exception) { }
            if (item.IsTag(MeleeDefs.DamageTag)) m.AuthorDamage = Tag(item, MeleeDefs.DamageTag);
            foreach (MeleeFxDef d in MeleeFxTable.All)
                if (d.Tag != null && item.IsTag(d.Tag)) m.AuthorFx |= d.Fx;
            return m;
        }


        internal static MeleeCondition MeleeConditionOf(GameItem item)
        {
            try
            {
                ItemFeature f = item.FindItemFeatureByCategory("CATEGORY_EQUIPMENT_CONDITION");
                if (f == null || f.realCondition == null) return MeleeCondition.None;
                return MeleeDefs.ConditionOf(f.realCondition.identifier);
            }
            catch (Exception) { return MeleeCondition.None; }
        }


        internal static void MeleeFxTip(TipSink b, WeaponSpec w)
        {
            RulesConfig c = RunSession.Config;
            foreach (MeleeFxDef d in MeleeFxTable.All)
            {
                if (d.NameKey == null || !w.Has(d.Fx)) continue;
                switch (d.Fx)
                {
                    case MeleeFx.Bleed: TipLine(b, Loc.T(d.NameKey, w.BleedPct)); break;
                    case MeleeFx.PainDouble: TipLine(b, Loc.T(d.NameKey, PainTimes(w.PainPct))); break;
                    case MeleeFx.Nimble: TipLine(b, Loc.T(d.NameKey, c.MeleeNimbleHit)); break;
                    case MeleeFx.Heavy: TipLine(b, Loc.T(d.NameKey, c.MeleeHeavyHit)); break;
                    case MeleeFx.Ram: TipLine(b, Loc.T(d.NameKey, c.RamDamagePerCell, c.ChargeRunupCells)); break;
                    case MeleeFx.Link: TipLine(b, Loc.T(d.NameKey, c.LinkRange, c.LinkPct)); break;
                    case MeleeFx.Brittle: TipLine(b, Loc.T(d.NameKey, PainTimes(c.MeleeBrittleHeavyPct))); break;
                    default: TipLine(b, Loc.T(d.NameKey)); break;
                }
            }

            foreach (MeleeModDef m in MeleeMods.All)
                if ((w.Mods & m.Mod) != 0) TipLine(b, Loc.T(m.TipKey, m.Args(c)) + (m.Slots == 2 ? Loc.T("nightrun.tip.melee_mod_takes", m.Slots) : ""));
        }





        private static void KnifeModTip(TipSink b, GameItem item)
        {
            MeleeModDef m = MeleeMods.ByItem(item.identifier);
            if (m == null) return;
            RulesConfig c = RunSession.Config;
            b.AddEmptyLine(4);
            b.AddLine(Loc.T("nightrun.tip.knifemod_head"));
            string line = Loc.T(m.TipKey, m.Args(c));
            int cut = line.IndexOf('：');
            if (cut >= 0) line = line.Substring(cut + 1);
            else if ((cut = line.IndexOf("): ", StringComparison.Ordinal)) >= 0) line = line.Substring(cut + 3);
            foreach (string part in line.Split(new[] { "，", ", " }, StringSplitOptions.RemoveEmptyEntries)) TipLine(b, part);
            if (m.BladeOnly) TipNote(b, Loc.T("nightrun.tip.knifemod_blade"));
            if (m.OnlyId != null) TipNote(b, Loc.T("nightrun.tip.knifemod_baton"));
            if (m.HeavyOrTwoHandOnly) TipNote(b, Loc.T("nightrun.tip.knifemod_heavy", m.Slots));
            TipNote(b, Loc.T("nightrun.tip.knifemod_one"));
        }


        private static string PainTimes(int pct)
        {
            return pct % 100 == 0 ? (pct / 100).ToString() : (pct / 100.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }


        internal static string MeleeConditionName(GameItem item)
        {
            try
            {
                ItemFeature f = item.FindItemFeatureByCategory("CATEGORY_EQUIPMENT_CONDITION");
                return f != null && f.realCondition != null ? f.realCondition.display ?? "" : "";
            }
            catch (Exception) { return ""; }
        }

        private static bool HasType(GameItem item, string type)
        {
            try { return item.itemTypes != null && item.itemTypes.Contains(type); }
            catch (Exception) { return false; }
        }
    }
}
