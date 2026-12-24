using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    [Flags]
    public enum MeleeMod
    {
        None = 0,
        GripGel = 1,
        Fabric = 2,
        RareOre = 4,
        Ingot = 8,
        Lighten = 16,
        Serrate = 32,
        Wrap = 64,
        Chisel = 128,
        Binding = 256,
        Polish = 512,
        LongHaft = 1024,
        QuickSheath = 2048,
        BlackPaint = 4096,
        WearGel = 8192,
        PowerShock = 16384,
        ArcShock = 32768,
    }


    public sealed class MeleeModDef
    {
        public MeleeMod Mod;
        public string ItemId;

        public string TipKey;

        public string Name;
        public int Slots = 1;
        public bool BladeOnly;
        public bool HeavyOrTwoHandOnly;

        public string OnlyId;

        public Func<RulesConfig, int> DamagePct;

        public Action<WeaponSpec, RulesConfig> Apply;

        public Func<RulesConfig, object[]> Args;
    }


    public enum ModRefuse { Ok, NotMod, NoSlots, Duplicate, BladeOnly, HeavyOnly, Full, BatonOnly }

    public static class MeleeMods
    {

        public static readonly MeleeModDef[] All =
        {
            new MeleeModDef { Mod = MeleeMod.GripGel, ItemId = "grip_gel", Name = "握把凝胶", TipKey = "nightrun.tip.melee_mod_grip",
                Apply = (w, c) => w.MeleeHitMod += c.MeleeModGripHit, Args = c => new object[] { c.MeleeModGripHit } },
            new MeleeModDef { Mod = MeleeMod.Fabric, ItemId = "kotton_fabric", Name = "韧棉织物", TipKey = "nightrun.tip.melee_mod_fabric",
                Apply = (w, c) => w.Dodge += c.MeleeModFabricDodge, Args = c => new object[] { c.MeleeModFabricDodge } },
            new MeleeModDef { Mod = MeleeMod.RareOre, ItemId = "rare_ore", Name = "稀有矿石", TipKey = "nightrun.tip.melee_mod_ore",
                Apply = (w, c) => w.Pierce += c.MeleeModOrePierce, Args = c => new object[] { c.MeleeModOrePierce } },
            new MeleeModDef { Mod = MeleeMod.Ingot, ItemId = "metal_ingot", Name = "金属锭", TipKey = "nightrun.tip.melee_mod_ingot",
                DamagePct = c => c.MeleeModIngotDamagePct, Apply = (w, c) => w.Dodge -= c.MeleeModIngotDodge,
                Args = c => new object[] { c.MeleeModIngotDamagePct, c.MeleeModIngotDodge } },
            new MeleeModDef { Mod = MeleeMod.Lighten, ItemId = "printer_plastic", Name = "减重", TipKey = "nightrun.tip.melee_mod_lighten",
                Apply = (w, c) => { w.LightPct += c.MeleeModLightenLight; w.Pierce -= c.MeleeModLightenPierce; w.Tear /= 2; },
                Args = c => new object[] { c.MeleeModLightenLight, c.MeleeModLightenPierce } },
            new MeleeModDef { Mod = MeleeMod.Serrate, ItemId = "nuts_metal", Name = "锯齿", TipKey = "nightrun.tip.melee_mod_serrate", BladeOnly = true,
                Apply = (w, c) => { w.BleedPct += c.MeleeModSerrateBleed; w.SharpWearPct = w.SharpWearPct * 2; },
                Args = c => new object[] { c.MeleeModSerrateBleed } },
            new MeleeModDef { Mod = MeleeMod.Wrap, ItemId = "wire", Name = "包头", TipKey = "nightrun.tip.melee_mod_wrap",
                DamagePct = c => -c.MeleeModWrapDamagePct, Apply = (w, c) => w.PainPct += 100,
                Args = c => new object[] { c.MeleeModWrapDamagePct } },
            new MeleeModDef { Mod = MeleeMod.Chisel, ItemId = "common_ore", Name = "凿尖", TipKey = "nightrun.tip.melee_mod_chisel",
                Apply = (w, c) =>
                {
                    w.Tear += c.MeleeModChiselTear;
                    w.BleedPct /= 2;
                    if (w.Class == WeaponClass.Blunt || w.Class == WeaponClass.Shock) w.PainPct = Math.Max(100, w.PainPct - 50);
                },
                Args = c => new object[] { c.MeleeModChiselTear } },
            new MeleeModDef { Mod = MeleeMod.Binding, ItemId = "kotton_fiber", Name = "绑手带", TipKey = "nightrun.tip.melee_mod_binding",
                Apply = (w, c) => { w.FreeFirstLight = true; w.DrawCost += 1; }, Args = c => new object[0] },
            new MeleeModDef { Mod = MeleeMod.Polish, ItemId = "toothpaste", Name = "抛光", TipKey = "nightrun.tip.melee_mod_polish",
                Apply = (w, c) => { w.Style += c.MeleeModPolishStyle; w.SpotPlus += 1; }, Args = c => new object[] { c.MeleeModPolishStyle } },
            new MeleeModDef { Mod = MeleeMod.LongHaft, ItemId = "pipe_weapon", Name = "加长柄", TipKey = "nightrun.tip.melee_mod_haft", Slots = 2, HeavyOrTwoHandOnly = true,
                Apply = (w, c) =>
                {
                    w.Reach = Math.Max(w.Reach, 2);
                    w.Dodge -= c.MeleeModHaftDodge;
                    w.MeleeHitMod -= c.MeleeModHaftHit;
                    w.LightPct -= c.MeleeModHaftLight;
                },
                Args = c => new object[] { c.MeleeModHaftDodge, c.MeleeModHaftHit, c.MeleeModHaftLight } },

            new MeleeModDef { Mod = MeleeMod.QuickSheath, ItemId = QuickSheathId, Name = "快拔鞘", TipKey = "nightrun.tip.melee_mod_sheath",
                Apply = (w, c) => { w.DrawCost = Math.Max(0, w.DrawCost - c.MeleeModQuickDraw); w.DrawFirstHit += c.MeleeModQuickHit; },
                Args = c => new object[] { c.MeleeModQuickDraw, c.MeleeModQuickHit } },
            new MeleeModDef { Mod = MeleeMod.BlackPaint, ItemId = BlackPaintId, Name = "黑漆", TipKey = "nightrun.tip.melee_mod_paint",
                Apply = (w, c) => { w.SneakPlusPct += c.MeleeModBlackSneakPct; w.Style -= c.MeleeModBlackStyle; },
                Args = c => new object[] { c.MeleeModBlackSneakPct, c.MeleeModBlackStyle } },
            new MeleeModDef { Mod = MeleeMod.WearGel, ItemId = WearGelId, Name = "耐磨胶", TipKey = "nightrun.tip.melee_mod_wear", BladeOnly = true,
                Apply = (w, c) => w.SharpWearPct = w.SharpWearPct * c.MeleeModWearGelPct / 100, Args = c => new object[] { c.MeleeModWearGelPct } },

            new MeleeModDef { Mod = MeleeMod.PowerShock, ItemId = "common_electronic", Name = "大功率电击", TipKey = "nightrun.tip.melee_mod_power", OnlyId = MeleeDefs.StunBatonId,
                Args = c => new object[] { c.PowerShockStunTurns, c.PowerShockCellPct } },
            new MeleeModDef { Mod = MeleeMod.ArcShock, ItemId = "tazer", Name = "电弧传导", TipKey = "nightrun.tip.melee_mod_arc", OnlyId = MeleeDefs.StunBatonId,
                Args = c => new object[] { c.ShockPain } },
        };

        public const string QuickSheathId = "nightrun.quick_sheath", BlackPaintId = "nightrun.black_paint", WearGelId = "nightrun.wear_gel";

        public const int QuickSheathPrice = 40, BlackPaintPrice = 30, WearGelPrice = 35;

        private static readonly Dictionary<string, MeleeModDef> ByItemId = Index();

        private static Dictionary<string, MeleeModDef> Index()
        {
            var d = new Dictionary<string, MeleeModDef>();
            foreach (MeleeModDef m in All) d[m.ItemId] = m;
            return d;
        }


        public static MeleeModDef ByItem(string itemId) { MeleeModDef d; return itemId != null && ByItemId.TryGetValue(itemId, out d) ? d : null; }


        public static bool HasPowerShock(WeaponSpec w) { return w != null && w.Zap == ZapKind.Baton && (w.Mods & MeleeMod.PowerShock) != 0; }


        public static MeleeModDef Of(MeleeMod m) { foreach (MeleeModDef d in All) if (d.Mod == m) return d; return null; }


        public static int SlotsUsed(MeleeMod mods)
        {
            int n = 0;
            foreach (MeleeModDef d in All) if ((mods & d.Mod) != 0) n += d.Slots;
            return n;
        }





        public static ModRefuse Fits(MeleeModDef d, WeaponSpec bare, MeleeMod installed)
        {
            if (d == null) return ModRefuse.NotMod;
            if (bare == null || bare.ModSlots <= 0) return ModRefuse.NoSlots;
            if ((installed & d.Mod) != 0) return ModRefuse.Duplicate;
            if (d.OnlyId != null && bare.Id != d.OnlyId) return ModRefuse.BatonOnly;
            if (d.BladeOnly && bare.Class != WeaponClass.Blade && bare.Class != WeaponClass.HeavyBlade) return ModRefuse.BladeOnly;
            if (d.HeavyOrTwoHandOnly && !bare.Has(MeleeFx.Heavy) && !bare.Has(MeleeFx.TwoHanded)) return ModRefuse.HeavyOnly;
            if (SlotsUsed(installed) + d.Slots > bare.ModSlots) return ModRefuse.Full;
            return ModRefuse.Ok;
        }


        internal static void ApplyAll(WeaponSpec w, MeleeMod mods, RulesConfig c)
        {
            w.Mods = mods;
            if (mods == MeleeMod.None) return;
            int pct = 0;
            foreach (MeleeModDef d in All)
            {
                if ((mods & d.Mod) == 0) continue;
                if (d.Apply != null) d.Apply(w, c);
                if (d.DamagePct != null) pct += d.DamagePct(c);
            }
            if (pct != 0 && w.Damage > 0) w.Damage = Math.Max(1, (w.Damage * (100 + pct) * 2 + 100) / 200);
            if (w.Pierce < 0) w.Pierce = 0;
            if (w.LightPct < 10) w.LightPct = 10;
        }


        public static string Names(MeleeMod mods)
        {
            var l = new List<string>();
            foreach (MeleeModDef d in All) if ((mods & d.Mod) != 0) l.Add(d.Name);
            return l.Count == 0 ? "无" : string.Join("、", l.ToArray());
        }
    }
}
