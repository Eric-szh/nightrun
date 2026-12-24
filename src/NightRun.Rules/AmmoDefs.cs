using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class AmmoMake
    {
        public readonly string Sprite, Text;
        public readonly int Contraband;
        public AmmoMake(string sprite, string text, int contraband) { Sprite = sprite; Text = text; Contraband = contraband; }
    }


    public sealed class AmmoDef
    {

        public readonly string Id;
        public readonly int Caliber;
        public readonly AmmoKind Kind;

        public readonly int Value;

        public readonly bool Reserve;

        public readonly AmmoMake Make;

        public readonly bool Gated;

        public readonly bool GoodsAmmo;

        public readonly bool SecAmmoBox;

        public readonly string Old100;

        public readonly string LoadAs;


        public int Key { get { return AmmoKeys.Key(Caliber, Kind); } }

        public AmmoDef(string id, int caliber, AmmoKind kind, int value, bool reserve, AmmoMake make, bool gated, bool goodsAmmo, bool secAmmoBox, string old100, string loadAs)
        {
            Id = id; Caliber = caliber; Kind = kind; Value = value; Reserve = reserve; Make = make; Gated = gated; GoodsAmmo = goodsAmmo; SecAmmoBox = secAmmoBox;
            Old100 = old100; LoadAs = loadAs;
        }
    }


    public sealed class CasingDef
    {
        public readonly string Id;
        public readonly int Caliber, Value;

        public readonly string CleanId;

        public readonly int Work;
        public readonly AmmoMake Make;

        public readonly bool Since101;

        public CasingDef(string id, int caliber, int value, string cleanId, int work, AmmoMake make, bool since101)
        {
            Id = id; Caliber = caliber; Value = value; CleanId = cleanId; Work = work; Make = make; Since101 = since101;
        }
    }


    public sealed class CasingBoxDef
    {
        public readonly string Id;
        public readonly int Caliber, Value;
        public readonly AmmoMake Make;

        public readonly bool Since101;

        public CasingBoxDef(string id, int caliber, int value, AmmoMake make, bool since101) { Id = id; Caliber = caliber; Value = value; Make = make; Since101 = since101; }
    }


    public sealed class ProjectileDef
    {
        public readonly string Id;

        public readonly string Ammo;

        public readonly int Value, Work, Powder;
        public readonly AmmoMake Make;

        public int Caliber { get { return AmmoDefs.Of(Ammo).Caliber; } }

        public ProjectileDef(string id, string ammo, int value, int work, int powder, AmmoMake make) { Id = id; Ammo = ammo; Value = value; Work = work; Powder = powder; Make = make; }
    }


    public sealed class ChipDef
    {
        public readonly string Id;

        public readonly string Part;
        public readonly int Units, Value;

        public readonly string Material;
        public readonly int Materials;
        public readonly string Second;
        public readonly int Seconds;

        public readonly bool Metal, Piercing;

        public readonly string Text;


        public int Caliber
        {
            get
            {
                foreach (CasingBoxDef b in AmmoDefs.CasingBoxes) if (b.Id == Part) return b.Caliber;
                foreach (ProjectileDef p in AmmoDefs.Projectiles) if (p.Id == Part) return p.Caliber;
                return 0;
            }
        }

        public ChipDef(string id, string part, int units, int value, string material, int materials, string second, int seconds, bool metal, bool piercing, string text)
        {
            Id = id; Part = part; Units = units; Value = value; Material = material; Materials = materials; Second = second; Seconds = seconds; Metal = metal; Piercing = piercing; Text = text;
        }
    }







    public static class AmmoDefs
    {

        public const string Id22 = "small_pistol_ammo", Id22P = "small_pistol_ammo_p", Id22Nl = "small_pistol_ammo_nl";
        public const string Id10 = "heavy_pistol_ammo", Id10P = "heavy_pistol_ammo_p", Id10Nl = "heavy_pistol_ammo_nl";
        public const string Id12 = "shotgun_ammo", Id12P = "shotgun_ammo_p", Id12Nl = "shotgun_ammo_nl", Id12Old = "nightrun.ammo_12g";
        public const string Id45 = "nightrun.ammo_45", Id45P = "nightrun.ammo_45_p", Id45Nl = "nightrun.ammo_45_nl";
        public const string Id762 = "nightrun.ammo_762", Id762P = "nightrun.ammo_762_p", Id762Nl = "nightrun.ammo_762_nl";
        public const string Id25 = "grenade_ammo", Id25P = "grenade_ammo_p", Id25Nl = "grenade_ammo_nl", Id25S = "grenade_ammo_s", Id25Old = "nightrun.grenade_25";

        public const string Casing22 = "used_casing_22", Casing10 = "used_casing_10", Casing12 = "nightrun.used_casing_12", Casing45 = "nightrun.used_casing_45", Casing762 = "nightrun.used_casing_762";
        public const string Box10 = "casing_box_10", Box12 = "casing_box_12", Box45 = "nightrun.casing_box_45", Box762 = "nightrun.casing_box_762";
        public const string Head45 = "nightrun.projectile_45", Head45P = "nightrun.projectile_45_ap", Head45Nl = "nightrun.projectile_45_nl";
        public const string Head762 = "nightrun.projectile_762", Head762P = "nightrun.projectile_762_ap", Head762Nl = "nightrun.projectile_762_nl";
        public const string ChipHead45 = "nightrun.printer_chip_projectile_45", ChipHead45P = "nightrun.printer_chip_projectile_45_ap", ChipHead45Nl = "nightrun.printer_chip_projectile_45_nl", ChipBox45 = "nightrun.printer_chip_casing_45";
        public const string ChipHead762 = "nightrun.printer_chip_projectile_762", ChipHead762P = "nightrun.printer_chip_projectile_762_ap", ChipHead762Nl = "nightrun.printer_chip_projectile_762_nl", ChipBox762 = "nightrun.printer_chip_casing_762";





        public static readonly AmmoDef[] All =
        {
            new AmmoDef(id: Id22, caliber: 22, kind: AmmoKind.Standard, value: 20, reserve: true, make: null, gated: false, goodsAmmo: true, secAmmoBox: true, old100: null, loadAs: null),
            new AmmoDef(id: Id22P, caliber: 22, kind: AmmoKind.Piercing, value: 26, reserve: true, make: null, gated: false, goodsAmmo: true, secAmmoBox: true, old100: null, loadAs: null),
            new AmmoDef(id: Id22Nl, caliber: 22, kind: AmmoKind.NonLethal, value: 14, reserve: true, make: null, gated: false, goodsAmmo: false, secAmmoBox: true, old100: null, loadAs: null),
            new AmmoDef(id: Id10, caliber: 10, kind: AmmoKind.Standard, value: 30, reserve: true, make: null, gated: false, goodsAmmo: true, secAmmoBox: true, old100: null, loadAs: null),
            new AmmoDef(id: Id10P, caliber: 10, kind: AmmoKind.Piercing, value: 36, reserve: true, make: null, gated: false, goodsAmmo: true, secAmmoBox: true, old100: null, loadAs: null),
            new AmmoDef(id: Id10Nl, caliber: 10, kind: AmmoKind.NonLethal, value: 24, reserve: true, make: null, gated: false, goodsAmmo: false, secAmmoBox: true, old100: null, loadAs: null),

            new AmmoDef(id: Id12, caliber: 12, kind: AmmoKind.Standard, value: 40, reserve: true, make: null, gated: false, goodsAmmo: true, secAmmoBox: true, old100: Id12Old, loadAs: null),
            new AmmoDef(id: Id12P, caliber: 12, kind: AmmoKind.Piercing, value: 46, reserve: true, make: null, gated: false, goodsAmmo: false, secAmmoBox: true, old100: Id12Old, loadAs: null),
            new AmmoDef(id: Id12Nl, caliber: 12, kind: AmmoKind.NonLethal, value: 34, reserve: true, make: null, gated: false, goodsAmmo: false, secAmmoBox: true, old100: Id12Old, loadAs: null),
            new AmmoDef(id: Id45, caliber: 45, kind: AmmoKind.Standard, value: 40, reserve: true, make: new AmmoMake("nightrun_ammo_45", "nightrun.item.ammo45", 1),
                gated: false, goodsAmmo: true, secAmmoBox: true, old100: null, loadAs: null),
            new AmmoDef(id: Id45P, caliber: 45, kind: AmmoKind.Piercing, value: 48, reserve: true, make: new AmmoMake("nightrun_ammo_45_p", "nightrun.item.ammo45p", 2),
                gated: false, goodsAmmo: false, secAmmoBox: false, old100: null, loadAs: null),
            new AmmoDef(id: Id45Nl, caliber: 45, kind: AmmoKind.NonLethal, value: 32, reserve: true, make: new AmmoMake("nightrun_ammo_45_nl", "nightrun.item.ammo45nl", 0),
                gated: false, goodsAmmo: false, secAmmoBox: false, old100: null, loadAs: null),
            new AmmoDef(id: Id762, caliber: 762, kind: AmmoKind.Standard, value: 50, reserve: true, make: new AmmoMake("nightrun_ammo_762", "nightrun.item.ammo762", 1),
                gated: true, goodsAmmo: true, secAmmoBox: true, old100: null, loadAs: null),
            new AmmoDef(id: Id762P, caliber: 762, kind: AmmoKind.Piercing, value: 60, reserve: true, make: new AmmoMake("nightrun_ammo_762_p", "nightrun.item.ammo762p", 2),
                gated: true, goodsAmmo: false, secAmmoBox: false, old100: null, loadAs: null),
            new AmmoDef(id: Id762Nl, caliber: 762, kind: AmmoKind.NonLethal, value: 40, reserve: true, make: new AmmoMake("nightrun_ammo_762_nl", "nightrun.item.ammo762nl", 0),
                gated: true, goodsAmmo: false, secAmmoBox: false, old100: null, loadAs: null),

            new AmmoDef(id: Id12Old, caliber: 12, kind: AmmoKind.Standard, value: 45, reserve: true, make: new AmmoMake("nightrun_ammo_12g", "nightrun.item.ammo12", 1),
                gated: false, goodsAmmo: false, secAmmoBox: false, old100: null, loadAs: Id12),

            new AmmoDef(id: Id25, caliber: 25, kind: AmmoKind.Standard, value: 80, reserve: false, make: null, gated: false, goodsAmmo: true, secAmmoBox: false, old100: Id25Old, loadAs: null),
            new AmmoDef(id: Id25P, caliber: 25, kind: AmmoKind.Piercing, value: 100, reserve: false, make: null, gated: false, goodsAmmo: true, secAmmoBox: false, old100: Id25Old, loadAs: null),
            new AmmoDef(id: Id25Nl, caliber: 25, kind: AmmoKind.NonLethal, value: 60, reserve: false, make: null, gated: false, goodsAmmo: true, secAmmoBox: false, old100: Id25Old, loadAs: null),
            new AmmoDef(id: Id25S, caliber: 25, kind: AmmoKind.Airburst, value: 120, reserve: false, make: null, gated: false, goodsAmmo: true, secAmmoBox: false, old100: Id25Old, loadAs: null),

            new AmmoDef(id: Id25Old, caliber: 25, kind: AmmoKind.Standard, value: 70, reserve: false, make: new AmmoMake("nightrun_grenade_25", "nightrun.item.grenade25", 2),
                gated: false, goodsAmmo: false, secAmmoBox: false, old100: null, loadAs: Id25),
        };


        public static readonly CasingDef[] Casings =
        {
            new CasingDef(id: Casing22, caliber: 22, value: 16, cleanId: null, work: 0, make: null, since101: true),
            new CasingDef(id: Casing10, caliber: 10, value: 22, cleanId: null, work: 0, make: null, since101: true),
            new CasingDef(id: Casing12, caliber: 12, value: 24, cleanId: Box12, work: 10, make: new AmmoMake("nightrun_used_casing_12", "nightrun.item.used_casing12", 0), since101: false),
            new CasingDef(id: Casing45, caliber: 45, value: 20, cleanId: Box45, work: 8, make: new AmmoMake("nightrun_used_casing_45", "nightrun.item.used_casing45", 0), since101: false),
            new CasingDef(id: Casing762, caliber: 762, value: 26, cleanId: Box762, work: 10, make: new AmmoMake("nightrun_used_casing_762", "nightrun.item.used_casing762", 0), since101: false),
        };


        public static readonly CasingBoxDef[] CasingBoxes =
        {
            new CasingBoxDef(id: Box10, caliber: 10, value: 110, make: null, since101: true),
            new CasingBoxDef(id: Box12, caliber: 12, value: 120, make: null, since101: true),
            new CasingBoxDef(id: Box45, caliber: 45, value: 100, make: new AmmoMake("nightrun_casing_box_45", "nightrun.item.casing_box45", 0), since101: false),
            new CasingBoxDef(id: Box762, caliber: 762, value: 130, make: new AmmoMake("nightrun_casing_box_762", "nightrun.item.casing_box762", 0), since101: false),
        };





        public static readonly ProjectileDef[] Projectiles =
        {
            new ProjectileDef(id: Head45, ammo: Id45, value: 90, work: 40, powder: 3, make: new AmmoMake("nightrun_projectile_45", "nightrun.item.projectile45", 0)),
            new ProjectileDef(id: Head45P, ammo: Id45P, value: 150, work: 48, powder: 3, make: new AmmoMake("nightrun_projectile_45_ap", "nightrun.item.projectile45ap", 1)),
            new ProjectileDef(id: Head45Nl, ammo: Id45Nl, value: 25, work: 32, powder: 3, make: new AmmoMake("nightrun_projectile_45_nl", "nightrun.item.projectile45nl", 0)),
            new ProjectileDef(id: Head762, ammo: Id762, value: 100, work: 50, powder: 4, make: new AmmoMake("nightrun_projectile_762", "nightrun.item.projectile762", 0)),
            new ProjectileDef(id: Head762P, ammo: Id762P, value: 170, work: 60, powder: 4, make: new AmmoMake("nightrun_projectile_762_ap", "nightrun.item.projectile762ap", 1)),
            new ProjectileDef(id: Head762Nl, ammo: Id762Nl, value: 30, work: 40, powder: 4, make: new AmmoMake("nightrun_projectile_762_nl", "nightrun.item.projectile762nl", 0)),
        };





        public static readonly ChipDef[] Chips =
        {
            new ChipDef(id: ChipHead45, part: Head45, units: 18, value: 250, material: "scrap_metal", materials: 3, second: "", seconds: 0, metal: true, piercing: false, text: "nightrun.item.chip45"),
            new ChipDef(id: ChipHead45P, part: Head45P, units: 14, value: 300, material: "metal_ingot", materials: 1, second: "", seconds: 0, metal: true, piercing: true, text: "nightrun.item.chip45ap"),
            new ChipDef(id: ChipHead45Nl, part: Head45Nl, units: 40, value: 150, material: "printer_plastic", materials: 1, second: "", seconds: 0, metal: false, piercing: false, text: "nightrun.item.chip45nl"),
            new ChipDef(id: ChipBox45, part: Box45, units: 14, value: 200, material: "scrap_metal", materials: 4, second: "", seconds: 0, metal: false, piercing: false, text: "nightrun.item.chip45casing"),
            new ChipDef(id: ChipHead762, part: Head762, units: 16, value: 300, material: "scrap_metal", materials: 3, second: "", seconds: 0, metal: true, piercing: false, text: "nightrun.item.chip762"),
            new ChipDef(id: ChipHead762P, part: Head762P, units: 14, value: 350, material: "metal_ingot", materials: 1, second: "", seconds: 0, metal: true, piercing: true, text: "nightrun.item.chip762ap"),
            new ChipDef(id: ChipHead762Nl, part: Head762Nl, units: 28, value: 150, material: "printer_plastic", materials: 1, second: "", seconds: 0, metal: false, piercing: false, text: "nightrun.item.chip762nl"),
            new ChipDef(id: ChipBox762, part: Box762, units: 12, value: 250, material: "scrap_metal", materials: 4, second: "printer_plastic", seconds: 2, metal: false, piercing: false, text: "nightrun.item.chip762casing"),
        };


        public static AmmoDef Of(string id)
        {
            if (id == null) return null;
            foreach (AmmoDef d in All) if (d.Id == id) return d;
            return null;
        }


        public static AmmoDef Stock(int caliber, AmmoKind kind)
        {
            foreach (AmmoDef d in All) if (d.Reserve && d.LoadAs == null && d.Caliber == caliber && d.Kind == kind) return d;
            return null;
        }


        public static AmmoDef Grenade(AmmoKind kind)
        {
            foreach (AmmoDef d in All) if (d.Caliber == Calibers.UnderGrenadeCaliber && d.LoadAs == null && d.Kind == kind) return d;
            return Of(Id25);
        }


        public static string Resolve(string id, Func<string, bool> has)
        {
            AmmoDef d = Of(id);
            return d == null || d.Old100 == null || has(id) ? id : d.Old100;
        }


        public static IEnumerable<string> GoodsIds() { foreach (AmmoDef d in All) if (d.GoodsAmmo) yield return d.Id; }


        public static string[] ProjectileIds(int caliber)
        {
            var ids = new List<string>();
            foreach (ProjectileDef p in Projectiles) if (p.Caliber == caliber) ids.Add(p.Id);
            return ids.ToArray();
        }

        public static string[] ChipIds(int caliber)
        {
            var ids = new List<string>();
            foreach (ChipDef c in Chips) if (c.Caliber == caliber) ids.Add(c.Id);
            return ids.ToArray();
        }


        public static IEnumerable<KeyValuePair<string, int>> Prices()
        {
            foreach (AmmoDef d in All) yield return new KeyValuePair<string, int>(d.Id, d.Value);
            foreach (CasingDef d in Casings) yield return new KeyValuePair<string, int>(d.Id, d.Value);
            foreach (CasingBoxDef d in CasingBoxes) yield return new KeyValuePair<string, int>(d.Id, d.Value);
            foreach (ProjectileDef d in Projectiles) yield return new KeyValuePair<string, int>(d.Id, d.Value);
        }
    }
}
