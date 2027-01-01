using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    [Flags]
    public enum MeleeFx
    {
        None = 0,
        Bleed = 1,
        PainDouble = 2,
        Zap = 4,
        Nimble = 8,
        Heavy = 16,
        TwoHanded = 32,
        LongReach = 64,
        Shove = 128,
        Waylay = 256,
        Silence = 512,
        Ram = 1024,
        Link = 4096,
        Brittle = 2048,
    }


    public enum MeleeCondition { New, Excellent, Good, Fair, Poor, None }


    public sealed class MeleeFxDef
    {
        public MeleeFx Fx;
        public string Tag;
        public string NameKey;

        public string Name;
    }


    public static class MeleeFxTable
    {
        public static readonly MeleeFxDef[] All =
        {
            new MeleeFxDef { Fx = MeleeFx.Bleed, Tag = "nightrun.melee_bleed", NameKey = "nightrun.tip.melee_fx_bleed", Name = "流血" },
            new MeleeFxDef { Fx = MeleeFx.PainDouble, Tag = "nightrun.melee_pain", NameKey = "nightrun.tip.melee_fx_pain", Name = "疼痛加倍" },
            new MeleeFxDef { Fx = MeleeFx.Zap, Tag = null, NameKey = null, Name = "电击" },
            new MeleeFxDef { Fx = MeleeFx.Nimble, Tag = "nightrun.melee_nimble", NameKey = "nightrun.tip.melee_fx_nimble", Name = "轻巧" },
            new MeleeFxDef { Fx = MeleeFx.Heavy, Tag = "nightrun.melee_heavy", NameKey = "nightrun.tip.melee_fx_heavy", Name = "沉重" },
            new MeleeFxDef { Fx = MeleeFx.TwoHanded, Tag = "nightrun.melee_two_hand", NameKey = "nightrun.tip.melee_fx_two_hand", Name = "双手" },
            new MeleeFxDef { Fx = MeleeFx.LongReach, Tag = "nightrun.melee_long", NameKey = "nightrun.tip.melee_fx_long", Name = "长柄" },
            new MeleeFxDef { Fx = MeleeFx.Shove, Tag = null, NameKey = null, Name = "推撞" },
            new MeleeFxDef { Fx = MeleeFx.Waylay, Tag = null, NameKey = null, Name = "拦路" },
            new MeleeFxDef { Fx = MeleeFx.Silence, Tag = "nightrun.melee_silence", NameKey = "nightrun.fx.silence", Name = "喊不出声" },
            new MeleeFxDef { Fx = MeleeFx.Ram, Tag = null, NameKey = "nightrun.tip.melee_fx_ram", Name = "冲撞" },
            new MeleeFxDef { Fx = MeleeFx.Brittle, Tag = "nightrun.melee_brittle", NameKey = "nightrun.tip.melee_fx_brittle", Name = "易碎" },
            new MeleeFxDef { Fx = MeleeFx.Link, Tag = "nightrun.melee_link", NameKey = "nightrun.tip.melee_fx_link", Name = "连理" },
        };


        public static string Names(MeleeFx fx)
        {
            var l = new List<string>();
            foreach (MeleeFxDef d in All) if ((fx & d.Fx) != 0) l.Add(d.Name);
            return l.Count == 0 ? "无" : string.Join("、", l.ToArray());
        }
    }




    public static class Brittle
    {

        public static bool Breaks(WeaponSpec w, bool light) { return !light && w != null && w.Has(MeleeFx.Brittle); }


        internal static int HitPct(RulesConfig c, WeaponSpec w, bool light, int pct) { return Breaks(w, light) ? pct * c.MeleeBrittleHeavyPct / 100 : pct; }


        internal static int ActPct(RulesConfig c, WeaponSpec w, bool light, int pct, out bool breaks)
        {
            breaks = Breaks(w, light);
            return light ? w.LightPct : HitPct(c, w, false, pct);
        }


        internal static int BleedPct(WeaponSpec w, bool light) { return Breaks(w, light) ? 100 : w.BleedPct; }
    }


    public sealed class MeleeItemDef
    {
        public string Id;
        public WeaponClass Class;
        public MeleeFx Fx;
        public int Price;
        public Func<RulesConfig, int> Damage;
    }





    public sealed class MeleeInput
    {
        public string Id;
        public int Price = -1;
        public int Length, Width;
        public bool BladeTag;
        public bool SharpTag;
        public bool BluntTag;
        public string AuthorClass;
        public int AuthorDamage = -1;
        public MeleeFx AuthorFx;
        public MeleeCondition Condition = MeleeCondition.None;

        public MeleeMod Mods;
    }





    public static class MeleeDefs
    {
        public const string ClassTag = "nightrun.melee_class";
        public const string DamageTag = "nightrun.melee_damage";

        private static readonly MeleeItemDef[] VanillaDefs =
        {
            new MeleeItemDef { Id = "unarmed", Class = WeaponClass.Unarmed, Fx = MeleeFx.None, Price = 0, Damage = c => c.DamageUnarmed },
            new MeleeItemDef { Id = "glass_shard_shiv", Class = WeaponClass.Blade, Fx = MeleeFx.Bleed | MeleeFx.Nimble, Price = 8, Damage = c => c.DamageGlassShiv },
            new MeleeItemDef { Id = "box_cutter", Class = WeaponClass.Blade, Fx = MeleeFx.Bleed | MeleeFx.Nimble, Price = 28, Damage = c => c.DamageBoxCutter },
            new MeleeItemDef { Id = "kitchen_knife", Class = WeaponClass.Blade, Fx = MeleeFx.Bleed | MeleeFx.Nimble, Price = 45, Damage = c => c.DamageKitchenKnife },
            new MeleeItemDef { Id = "kitchen_cleaver", Class = WeaponClass.Blade, Fx = MeleeFx.Bleed, Price = 65, Damage = c => c.DamageCleaver },
            new MeleeItemDef { Id = "combat_knife", Class = WeaponClass.Blade, Fx = MeleeFx.Bleed | MeleeFx.Nimble, Price = 75, Damage = c => c.DamageCombatKnife },
            new MeleeItemDef { Id = "skinning_knife", Class = WeaponClass.Blade, Fx = MeleeFx.Bleed | MeleeFx.Nimble, Price = 100, Damage = c => c.DamageSkinningKnife },
            new MeleeItemDef { Id = "hatchet", Class = WeaponClass.HeavyBlade, Fx = MeleeFx.Heavy, Price = 55, Damage = c => c.DamageHatchet },
            new MeleeItemDef { Id = "combat_machete", Class = WeaponClass.HeavyBlade, Fx = MeleeFx.Heavy | MeleeFx.TwoHanded, Price = 185, Damage = c => c.DamageMachete },
            new MeleeItemDef { Id = "pipe_weapon", Class = WeaponClass.Blunt, Fx = MeleeFx.PainDouble, Price = 15, Damage = c => c.DamagePipe },
            new MeleeItemDef { Id = "crowbar", Class = WeaponClass.Blunt, Fx = MeleeFx.PainDouble | MeleeFx.Heavy | MeleeFx.Shove, Price = 75, Damage = c => c.DamageCrowbar },

            new MeleeItemDef { Id = StunBatonId, Class = WeaponClass.Shock, Fx = MeleeFx.Zap | MeleeFx.PainDouble, Price = 165, Damage = c => c.DamageStunBaton },
            new MeleeItemDef { Id = "tazer", Class = WeaponClass.Shock, Fx = MeleeFx.Zap, Price = 100, Damage = c => c.DamageTazer },
            new MeleeItemDef { Id = "stun_gun", Class = WeaponClass.Shock, Fx = MeleeFx.Zap, Price = 250, Damage = c => c.DamageStunGun },

            new MeleeItemDef { Id = Abilities.WaylayKnifeId, Class = WeaponClass.Blade, Fx = MeleeFx.Bleed | MeleeFx.Waylay, Price = 150, Damage = c => c.DamageWaylayKnife },

            new MeleeItemDef { Id = Abilities.RamId, Class = WeaponClass.Blunt, Fx = MeleeFx.Ram | MeleeFx.PainDouble, Price = 200, Damage = c => c.DamageRam },
        };

        private static readonly Dictionary<string, MeleeItemDef> ById = Index();

        private static Dictionary<string, MeleeItemDef> Index()
        {
            var d = new Dictionary<string, MeleeItemDef>();
            foreach (MeleeItemDef m in VanillaDefs) d[m.Id] = m;
            return d;
        }


        public static MeleeItemDef Of(string id) { MeleeItemDef d; return id != null && ById.TryGetValue(id, out d) ? d : null; }


        public static IEnumerable<MeleeItemDef> Vanilla
        {
            get { foreach (MeleeItemDef d in VanillaDefs) if (d.Class != WeaponClass.Unarmed) yield return d; }
        }





        public static WeaponClass ForeignClass(MeleeInput m, RulesConfig c, out MeleeFx fx)
        {
            bool blade;
            string ac = m.AuthorClass == null ? null : m.AuthorClass.Trim().ToLowerInvariant();
            if (ac == "blade") blade = true;
            else if (ac == "blunt") blade = false;
            else blade = m.BladeTag || m.SharpTag;
            fx = m.AuthorFx & ~(MeleeFx.Zap | MeleeFx.Shove | MeleeFx.Waylay);
            if (blade && m.Length >= c.MeleeHeavyBladeLength) fx |= MeleeFx.Heavy;
            if (m.Length >= c.MeleeTwoHandLength && m.Width >= c.MeleeTwoHandWidth) fx |= MeleeFx.TwoHanded;
            if (m.Length >= c.MeleeLongLength) fx |= MeleeFx.LongReach;
            if (blade && (fx & MeleeFx.Heavy) == 0) fx |= MeleeFx.Bleed;
            if (!blade) fx |= MeleeFx.PainDouble;
            if (!blade) return WeaponClass.Blunt;
            return (fx & MeleeFx.Heavy) != 0 ? WeaponClass.HeavyBlade : WeaponClass.Blade;
        }


        public static int ForeignDamage(WeaponClass cls, MeleeFx fx, int price, int authorDamage, RulesConfig c)
        {
            if (authorDamage > 0) return authorDamage;
            int lo, hi;
            bool twoHand = (fx & MeleeFx.TwoHanded) != 0;
            if (cls == WeaponClass.Blunt)
            {
                if (twoHand) { lo = c.MeleeForeignHeavyBluntLow; hi = c.MeleeForeignHeavyBluntHigh; }
                else { lo = c.MeleeForeignBluntLow; hi = c.MeleeForeignBluntHigh; }
            }
            else if (twoHand) { lo = c.MeleeForeignTwoHandBladeLow; hi = c.MeleeForeignTwoHandBladeHigh; }
            else if (cls == WeaponClass.HeavyBlade) { lo = c.MeleeForeignChopperLow; hi = c.MeleeForeignChopperHigh; }
            else { lo = c.MeleeForeignBladeLow; hi = c.MeleeForeignBladeHigh; }
            if (price <= c.MeleePriceLow) return lo;
            if (price >= c.MeleePriceHigh) return hi;
            int span = Math.Max(1, c.MeleePriceHigh - c.MeleePriceLow);
            return lo + ((hi - lo) * (price - c.MeleePriceLow) * 2 + span) / (2 * span);
        }




        public static WeaponSpec Build(MeleeInput m, RulesConfig c)
        {
            MeleeItemDef d = Of(m.Id);
            WeaponClass cls;
            MeleeFx fx;
            int dmg, price;
            if (d != null) { cls = d.Class; fx = d.Fx; dmg = d.Damage(c); price = d.Price; }
            else
            {
                cls = ForeignClass(m, c, out fx);
                price = m.Price;
                dmg = ForeignDamage(cls, fx, price, m.AuthorDamage, c);
            }

            SignatureKnifeDef knife = d == null ? SignatureGuns.Knife(m.Id) : null;
            if (knife != null) { fx |= knife.Fx; if (m.AuthorDamage <= 0 && knife.Damage > 0) dmg = knife.Damage; }
            WeaponSpec w = Make(m.Id, cls, fx, dmg, price, m.Condition, c);
            if (knife != null) w.Style = knife.Style;
            MeleeMods.ApplyAll(w, m.Mods, c);
            return w;
        }


        internal static WeaponSpec ByClass(string id, WeaponClass cls, int price, RulesConfig c)
        {
            MeleeFx fx = MeleeFx.None;
            if (cls == WeaponClass.Blade) fx = MeleeFx.Bleed;
            else if (cls == WeaponClass.HeavyBlade) fx = MeleeFx.Heavy;
            else if (cls == WeaponClass.Blunt) fx = MeleeFx.PainDouble;
            else if (cls == WeaponClass.Shock) fx = MeleeFx.Zap;
            int dmg;
            switch (cls)
            {
                case WeaponClass.Unarmed: dmg = c.DamageUnarmed; break;
                case WeaponClass.Blunt: dmg = c.DamageBlunt; break;
                case WeaponClass.Blade: dmg = c.DamageBlade; break;
                case WeaponClass.HeavyBlade: dmg = c.DamageHeavyBlade; break;
                case WeaponClass.Shock: dmg = c.DamageShock; break;
                default: throw new ArgumentException("不是近战武器: " + cls);
            }
            return Make(id, cls, fx, dmg, price, MeleeCondition.None, c);
        }

        private static WeaponSpec Make(string id, WeaponClass cls, MeleeFx fx, int dmg, int price, MeleeCondition cond, RulesConfig c)
        {
            if (cond == MeleeCondition.New) cond = MeleeCondition.Excellent;
            var w = new WeaponSpec { Id = id, Class = cls, Fx = fx, Condition = cond };
            int ci = CondIndex(cond);
            int pct = At(c.MeleeConditionDamagePct, ci);
            w.Damage = pct == 0 || dmg <= 0 ? dmg : Math.Max(0, (dmg * (100 + pct) * 2 + 100) / 200);
            w.ConditionPct = pct;
            w.Style = Weapons.MeleeStyleOf(id, cls, fx, price, c);
            w.Counter = Abilities.IsCounterWeapon(id);
            w.TwoHanded = (fx & MeleeFx.TwoHanded) != 0;
            bool unarmed = cls == WeaponClass.Unarmed;
            bool blade = cls == WeaponClass.Blade || cls == WeaponClass.HeavyBlade;
            bool nimble = (fx & MeleeFx.Nimble) != 0, heavy = (fx & MeleeFx.Heavy) != 0;
            w.MeleeHitMod = (nimble ? c.MeleeNimbleHit : 0) + (heavy ? c.MeleeHeavyHit : 0);
            w.Dodge = unarmed ? 0 : c.MeleeDodgeBase + (nimble ? c.MeleeNimbleDodge : 0) + (heavy ? c.MeleeHeavyDodge : 0)
                + (price >= c.MeleeDodgeCraftPrice ? c.MeleeDodgeCraft : 0) + At(c.MeleeConditionDodge, ci);
            w.Pierce = unarmed ? 0 : (blade ? c.MeleePierceBlade : c.MeleePierceBlunt) + (heavy ? c.MeleeHeavyPierce : 0);
            int tear = unarmed ? c.MeleeTearUnarmed : blade ? c.MeleeTearBlade : c.MeleeTearBlunt;
            w.Tear = heavy ? (tear * c.MeleeHeavyTearPct + 50) / 100 : tear;
            w.LightPct = nimble ? c.MeleeLightPctNimble : c.MeleeLightPct;
            w.LightStamina = c.MeleeLightStamina;
            w.BleedPct = (fx & MeleeFx.Bleed) != 0 ? c.BladeBleedChance : 0;
            w.PainPct = (fx & MeleeFx.PainDouble) != 0 ? 100 * Math.Max(1, c.BluntPainMultiplier) : 100;
            w.DrawCost = w.TwoHanded ? c.MeleeDrawTwoHand : c.MeleeDrawOneHand;
            w.Reach = (fx & MeleeFx.LongReach) != 0 ? 2 : 1;
            w.ModSlots = ModSlotsOf(id, cls, fx, price, cond, c);
            return w;
        }


        public const string StunBatonId = "stun_baton";


        public static int ModSlotsOf(string id, WeaponClass cls, MeleeFx fx, int price, MeleeCondition cond, RulesConfig c)
        {
            if (id == StunBatonId) return cond == MeleeCondition.New || cond == MeleeCondition.Excellent ? c.MeleeSlotsBatonTop : c.MeleeSlotsBaton;
            if (cls == WeaponClass.Shock || cls == WeaponClass.Unarmed || (fx & (MeleeFx.Zap | MeleeFx.Brittle)) != 0) return 0;
            int n = price > c.MeleeCheapPriceMax ? c.MeleeSlotsGood : c.MeleeSlotsCheap;
            if (cond == MeleeCondition.New || cond == MeleeCondition.Excellent) n = Math.Max(n, c.MeleeSlotsTop);
            if ((fx & MeleeFx.TwoHanded) != 0) n += c.MeleeSlotsTwoHand;
            return n;
        }


        private static int CondIndex(MeleeCondition cond)
        {
            switch (cond)
            {
                case MeleeCondition.New:
                case MeleeCondition.Excellent: return 0;
                case MeleeCondition.Fair: return 2;
                case MeleeCondition.Poor: return 3;
                case MeleeCondition.Good: return 1;
                default: return -1;
            }
        }

        private static int At(int[] a, int i) { return a != null && i >= 0 && i < a.Length ? a[i] : 0; }


        public static MeleeCondition ConditionOf(string conditionId)
        {
            switch (conditionId)
            {
                case "equipment_condition_new": return MeleeCondition.Excellent;
                case "equipment_condition_excellent": return MeleeCondition.Excellent;
                case "equipment_condition_good": return MeleeCondition.Good;
                case "equipment_condition_fair": return MeleeCondition.Fair;
                case "equipment_condition_poor": return MeleeCondition.Poor;
                default: return MeleeCondition.None;
            }
        }
    }
}
