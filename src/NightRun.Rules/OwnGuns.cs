using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class GunScrap
    {
        public int Parts, Metal, LosslessMetal;
    }





    public sealed class OwnGunDef
    {
        public string Id;

        public string ClassMark;
        public int Caliber;

        public int[] Base;

        public int Repairability;
        public int Value;
        public int Contraband;

        public int Magazine;

        public string[] Mags;

        public string Sprite;

        public string LocKey;

        public bool EnemyPool;

        public string[] Mods;

        public GunScrap Scrap;
    }






    public sealed class OwnMagDef
    {
        public string Id;
        public int Rounds;

        public bool Mg;
        public int[] Pct, Flat;
        public int Value;
        public string Sprite { get { return Id.Replace('.', '_'); } }
        public string LocKey { get { return "nightrun.item." + Id.Substring(Id.IndexOf('.') + 1); } }
    }


    public static class OwnMags
    {
        public const string Std = "nightrun.mag_762", High = "nightrun.mag_762_high", Ext = "nightrun.mag_762_ext",
            Drum = "nightrun.mag_762_drum", Belt = "nightrun.mag_762_belt";

        public static readonly OwnMagDef[] All =
        {
            new OwnMagDef { Id = Std, Rounds = 20, Pct = new[] { 10, 0, 0, 0, 0, 0 }, Flat = new[] { 3, 0, 0, 0, 0, 0 }, Value = 60 },
            new OwnMagDef { Id = High, Rounds = 30, Pct = new[] { 20, 10, 0, 0, -10, 0 }, Flat = new[] { 6, 3, 0, 0, -3, 0 }, Value = 80 },
            new OwnMagDef { Id = Ext, Rounds = 40, Pct = new[] { 40, 20, 0, 0, -15, 0 }, Flat = new[] { 14, 6, 0, 0, -5, 0 }, Value = 100 },
            new OwnMagDef { Id = Drum, Rounds = 50, Mg = true, Pct = new[] { 12, 0, 0, 0, 0, 0 }, Flat = new[] { 4, 0, 0, 0, 0, 0 }, Value = 120 },
            new OwnMagDef { Id = Belt, Rounds = 100, Mg = true, Pct = new[] { 25, 10, -15, 0, -10, 0 }, Flat = new[] { 8, 3, -5, 0, -3, 0 }, Value = 150 },
        };

        public static OwnMagDef Find(string id)
        {
            if (id == null) return null;
            foreach (OwnMagDef d in All) if (d.Id == id) return d;
            return null;
        }
    }





    public static class OwnGuns
    {
        public const string Rifle = "nightrun.gun_meridian_rifle";
        public const string Sniper = "nightrun.gun_meridian_sniper";
        public const string Mg = "nightrun.gun_meridian_mg";


        public const string Ammo762 = "nightrun.ammo_762", Ammo762P = "nightrun.ammo_762_p", Ammo762Nl = "nightrun.ammo_762_nl";

        private static readonly string[] Rails = { "rds", "rds_makeshift", "scope_variable", "scope_compact", "sight_ar_reflex" };
        private static readonly string[] Barrels = { "silencer", "silencer2", "silencer_makeshift", "compensator", "barrel" };
        private static readonly string[] Specials = { "internal_springs", "internal_springs_improved", "trigger_group", "match_barrel", "ammo_display", "grip_gel" };
        private static readonly string[] Stocks = { "stock", "short_stock" };

        private static readonly string[] RifleMags = { OwnMags.Std, OwnMags.High, OwnMags.Ext };
        private static readonly string[] SniperMags = { OwnMags.Std };
        private static readonly string[] MgMags = { OwnMags.Drum, OwnMags.Belt };


        public static readonly GunScrap DivvyScrap = new GunScrap { Parts = 1, Metal = 2, LosslessMetal = 1 };
        private static readonly GunScrap MeridianScrap = new GunScrap { Parts = 2, Metal = 3, LosslessMetal = 1 };

        private static string[] Join(params string[][] parts)
        {
            var l = new List<string>();
            foreach (string[] p in parts) l.AddRange(p);
            return l.ToArray();
        }


        public static readonly OwnGunDef[] All =
        {
            new OwnGunDef { Id = Rifle, Scrap = MeridianScrap, ClassMark = "rifle", Caliber = 762, Base = new[] { 50, 60, 35, 75, 55, 85 }, Repairability = 30, Value = 320, Contraband = 3, Magazine = 15, Mags = RifleMags,
                Sprite = "nightrun_gun_meridian_rifle", LocKey = "nightrun.item.meridian_rifle", EnemyPool = true,
                Mods = Join(Rails, Barrels, new[] { "laser", "laser2", "laser_toy", "grip", "grip_express", "gl" }, Specials, Stocks) },
            new OwnGunDef { Id = Sniper, Scrap = MeridianScrap, ClassMark = "sniper", Caliber = 762, Base = new[] { 85, 85, 30, 75, 45, 80 }, Repairability = 30, Value = 360, Contraband = 3, Magazine = 5, Mags = SniperMags,
                Sprite = "nightrun_gun_meridian_sniper", LocKey = "nightrun.item.meridian_sniper", EnemyPool = true,
                Mods = Join(Rails, Barrels, new[] { "laser", "laser2", "laser_toy", "bipod", "grip", "grip_express" }, Specials, Stocks) },
            new OwnGunDef { Id = Mg, Scrap = MeridianScrap, ClassMark = "mg", Caliber = 762, Base = new[] { 100, 45, 30, 70, 40, 75 }, Repairability = 30, Value = 320, Contraband = 3, Magazine = 30, Mags = MgMags,
                Sprite = "nightrun_gun_meridian_mg", LocKey = "nightrun.item.meridian_mg", EnemyPool = false,
                Mods = Join(Rails, Barrels, new[] { "bipod", "grip", "grip_express", "laser", "laser2", "laser_toy" }, Specials, Stocks) },
        };

        public static OwnGunDef Find(string id)
        {
            if (id == null) return null;
            foreach (OwnGunDef d in All) if (d.Id == id) return d;
            return null;
        }


        public static bool Gated(string id)
        {
            return Find(id) != null || OwnMags.Find(id) != null || id == Ammo762 || id == Ammo762P || id == Ammo762Nl;
        }


        public static bool Allowed(string id, RulesConfig c)
        {
            return c == null || c.OwnGuns || !Gated(id);
        }


        public static VanillaGun AsPoolGun(OwnGunDef d)
        {
            var slots = new List<ModSlot> { ModSlot.Stock, ModSlot.Rail, ModSlot.Barrel, ModSlot.Under, ModSlot.Special };
            return new VanillaGun { Id = d.Id, Caliber = d.Caliber, Base = (int[])d.Base.Clone(), Slots = slots.ToArray(), ClassMark = d.ClassMark, Allowed = (string[])d.Mods.Clone() };
        }
    }
}
