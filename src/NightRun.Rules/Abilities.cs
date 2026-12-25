namespace NightRun.Rules
{









    public static class Abilities
    {

        public static readonly string[] WatchSights = { "rds", "rds_makeshift", GunParts.VariableScopeId };


        public static readonly string[] CounterWeapons = { "combat_knife", "combat_machete" };


        public const string ToolboxId = "toolbox";


        public const string RatTrapId = "mouse_trap";














        public static readonly string[] UtilityIds = { FlashlightId, "combat_knife", "combat_machete", CrowbarId,
            ZeroChewId, EnergyDrinkId, PipeId, BipodId, LaserId, "match_barrel", "small_pistol_ammo_p", "heavy_pistol_ammo_p",

            "mag_22", "mag_22_ext", "mag_22_high", "mag_10mm", "mag_10mm_ext", "mag_10mm_high", "mag_10mm_smg", "mag_10mm_smg_box", "mag_10mm_smg_high",
            OwnMags.Std, OwnMags.High, OwnMags.Ext, OwnMags.Drum, OwnMags.Belt,
            StockId, GripId,


            ArmorLiningId,

            FabricId,

            CartelPillboxId,

            HandId,

            TurretParts.TurretId };


        public static readonly string[] JunkIds = { "empty_beer_bottle", "glass_shard", "scrap_metal", "nuts_metal", "junk" };
        public static bool IsJunk(string id) { return Has(JunkIds, id); }





        public const string CasingId = "nightrun.casing";






        public const string UsedCasing22 = AmmoDefs.Casing22, UsedCasing10 = AmmoDefs.Casing10;
        public const string UsedCasing12 = AmmoDefs.Casing12, UsedCasing45 = AmmoDefs.Casing45, UsedCasing762 = AmmoDefs.Casing762;

        public const string CasingBox45 = AmmoDefs.Box45, CasingBox762 = AmmoDefs.Box762;

        public const int CasingsPerHandful = 10, UsedCasingUses = 10;


        public static int HandfulsPerThrow(RulesConfig c) { return System.Math.Max(1, (c.CasingPerThrow + CasingsPerHandful - 1) / CasingsPerHandful); }






        public static string UsedCasingFor(int caliber)
        {
            int s = Calibers.StatsOf(caliber);
            if (s == 22) return UsedCasing22;
            if (s == 12) return UsedCasing12;
            if (s == 45 || s == Calibers.MagnumCaliber) return UsedCasing45;
            if (s == 762 || Calibers.IsMid(s)) return UsedCasing762;
            return UsedCasing10;
        }


        public const string LaserToyId = "laser_toy";

        public const string UnderGlId = "gl";

        public const string Grenade25Id = AmmoDefs.Id25Old;




        public const string GrenadeAmmo = AmmoDefs.Id25, GrenadeAmmoP = AmmoDefs.Id25P, GrenadeAmmoNl = AmmoDefs.Id25Nl, GrenadeAmmoS = AmmoDefs.Id25S;


        public const string ArmorLiningId = ArmorDefs.Lining;

        public const string FabricId = "kotton_fabric";

        public const string RatGuardId = "nightrun.ratkeeper_guard";

        public const string DivvyPistolId = "nightrun.divvy_pistol";




        public const string WaylayKnifeId = "nightrun.waylay_knife";





        public const string CartelPillboxId = "nightrun.cartel_pillbox";


        public const string HandId = "hand";





        public static readonly string[] GatePrizeIds = new string[] { FirstAidVestId, RiotShieldId, RamId };





        public const string RiotShieldId = "nightrun.riot_shield";


        public const string RamId = "nightrun.hydraulic_ram";





        public const string FirstAidVestId = "nightrun.first_aid_vest";


        public static string GatePrizeFor(int gate) { return gate >= 0 && GatePrizeIds.Length > 0 ? GatePrizeIds[gate % GatePrizeIds.Length] : null; }


        public static string BossPrizeFor(string siteId)
        {
            SiteDef site = Sites.ById(siteId);
            return site != null && site.Boss.Prize.Length > 0 ? site.Boss.Prize : null;
        }





        private static readonly System.Collections.Generic.Dictionary<string, string[]> VanillaPrizes = new System.Collections.Generic.Dictionary<string, string[]>();


        private static readonly string[] CommonVanillaPrizes = new string[] { "silencer2", "compensator", "laser2", "match_barrel", "trigger_group", "rds", "ammo_display", "grip_gel" };


        public static string[] VanillaPrizeList(string siteId, string difficulty)
        {
            if (siteId == null) return new string[0];
            string[] l;
            if (VanillaPrizes.TryGetValue(siteId + "/" + (difficulty ?? "normal"), out l) && l != null) return l;
            return CommonVanillaPrizes;
        }




        public static string PrizeFor(RulesConfig c, string siteId, string difficulty, ulong pick)
        {
            if (c == null || c.OwnPrizes) return BossPrizeFor(siteId);
            string[] l = LootGone.Keep(VanillaPrizeList(siteId, difficulty));
            return l.Length == 0 ? null : l[(int)(pick % (ulong)l.Length)];
        }


        internal static System.Collections.Generic.IEnumerable<string> VanillaPrizeNames()
        {
            foreach (string id in CommonVanillaPrizes) yield return id;
            foreach (string[] l in VanillaPrizes.Values) foreach (string id in l) yield return id;
        }


        public static void DevSetVanillaPrizes(string siteId, string difficulty, string[] ids)
        {
            string k = siteId + "/" + (difficulty ?? "normal");
            if (ids == null) VanillaPrizes.Remove(k); else VanillaPrizes[k] = ids;
        }


        public static bool IsWaylayWeapon(WeaponSpec w) { return w != null && w.IsMelee && w.Id == WaylayKnifeId; }


        public const string StockId = "stock";
        public const string GripId = "grip";
        public const string GripGelId = "grip_gel";

        public const string NightOwlId = "silencer2";

        public const string ZeroChewId = "zerochew";
        public const string EnergyDrinkId = "energy_drink";

        public const string PipeId = "pipe_weapon";
        public const string BipodId = "bipod";

        public const string LaserId = "laser2";


        public static bool IsVanillaPiercing(string id) { return id == "small_pistol_ammo_p" || id == "heavy_pistol_ammo_p"; }


        public static Passive PassiveOf(string id) { return PassiveOf(id, IsVanillaPiercing(id)); }





        public static Passive PassiveOf(string id, bool piercingAmmo)
        {
            UtilityDef d = UtilityDefs.Find(id, piercingAmmo);
            return d != null ? d.Flag : Passive.None;
        }


        public const string CrowbarId = "crowbar";


        public const string FlashlightId = "flashlight";


        public const int SlotHand = 2;


        public const int UtilitySlots = 2;

        public static bool IsWatchSight(string id) { return Has(WatchSights, id); }
        public static bool IsCounterWeapon(string id) { return Has(CounterWeapons, id); }
        public static bool IsUtility(string id) { return Has(UtilityIds, id); }

        public static bool IsUtility(string id, bool piercingAmmo) { return piercingAmmo || Has(UtilityIds, id); }
        public static bool IsCrowbar(string id) { return id == CrowbarId; }
        public static bool IsPipe(string id) { return id == PipeId; }


        public static bool IsCqbBlade(WeaponSpec w) { return w != null && (w.Class == WeaponClass.Blade || w.Class == WeaponClass.HeavyBlade); }

        private static bool Has(string[] list, string id)
        {
            if (id == null) return false;
            foreach (string s in list) if (s == id) return true;
            return false;
        }
    }





    [System.Flags]
    public enum Passive { None = 0, Chew = 1, Energy = 2, Pipe = 4, Bipod = 8, Laser = 16, Pierce = 32,

        Mag22 = 64, Mag10 = 128, MagSmg = 256, Stock = 512, Grip = 1024,

        Quiet = 2048,

        Pillbox = 4096,

        Hand = 8192,

        PartAim = 16384,

        Mag762 = 32768,

        Turret = 65536 }




    public sealed class Trap
    {
        public Pos Pos;
        public bool Sprung;
        public Trap Clone() { return (Trap)MemberwiseClone(); }
    }


    public struct ItemDrop
    {
        public int UnitId;
        public ItemKind Item;

        public string ItemId;
        public CarryKind Carry;
    }


    public struct PlateDrop
    {
        public int UnitId;
        public string PlateId;
        public int Dur;
    }
}
