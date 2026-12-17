using System.Collections.Generic;

namespace NightRun.Rules
{





    internal static class UpperStorageLoot
    {

        internal static SiteLootTable MedOut()
        {
            return new SiteLootTable("nightrun.upper." + "med_out",
                new object[] { "hemostatic_bandage_item", 10, "topical_bandage_item", 10, "common_medical", 10, "common_chemical", 8, "rubbing_alcohol", 8, "phagimycin_pill", 8, "caffeine_pill", 6, "smelling_salt", 6 },
                new object[] { "pink_injector", 12, "pink_alt_injector", 12, "salve", 12, "restricted_chemical", 10, "blood_bag", 8, "pure_white_injector", 8, "large_purple_injector", 4 },
                new object[] { "blue_blood_bag", 7, "surgery_tool", 7, "large_purple_injector", 7, "chem_scanner", 4, "crypto_module_med", 4, "black_injector", 6 },
                new object[] { UpperStorage.SynapsAuto, 5 });
        }
        internal static SiteLootTable MedCore()
        {
            return new SiteLootTable("nightrun.upper." + "med_core",
                new object[] { "hemostatic_bandage_item", 10, "topical_bandage_item", 10, "common_medical", 10, "common_chemical", 8, "rubbing_alcohol", 8, "phagimycin_pill", 8, "caffeine_pill", 6, "smelling_salt", 6 },
                new object[] { "pink_injector", 12, "pink_alt_injector", 12, "salve", 12, "restricted_chemical", 10, "blood_bag", 8, "pure_white_injector", 8, "large_purple_injector", 4 },
                new object[] { "blue_blood_bag", 7, "surgery_tool", 7, "large_purple_injector", 7, "chem_scanner", 4, "crypto_module_med", 4, "black_injector", 6 },
                new object[] { UpperStorage.SynapsAuto, 5 });
        }
        internal static SiteLootTable MedVault()
        {
            return new SiteLootTable("nightrun.upper.med_vault",
                new object[0], new object[0],
                new object[] { "blue_blood_bag", 7, "surgery_tool", 7, "large_purple_injector", 7, "chem_scanner", 4, "crypto_module_med", 4, "black_injector", 6 },
                new object[] { UpperStorage.SynapsAuto, 5 });
        }
        internal static Dictionary<string, string> MedKinds()
        {
            var m = new Dictionary<string, string>();
            m["hemostatic_bandage_item"] = UpperStorage.KMedCabinet;
            m["topical_bandage_item"] = UpperStorage.KMedCabinet;
            m["common_medical"] = UpperStorage.KMedCabinet;
            m["common_chemical"] = UpperStorage.KMedCabinet;
            m["rubbing_alcohol"] = UpperStorage.KMedCabinet;
            m["phagimycin_pill"] = UpperStorage.KMedCabinet;
            m["caffeine_pill"] = UpperStorage.KMedCabinet;
            m["smelling_salt"] = UpperStorage.KMedCabinet;
            m["blood_bag"] = UpperStorage.KMedFridge;
            m["pink_injector"] = UpperStorage.KMedFridge;
            m["pink_alt_injector"] = UpperStorage.KMedFridge;
            m["pure_white_injector"] = UpperStorage.KMedFridge;
            m["salve"] = UpperStorage.KMedFridge;
            m["large_purple_injector"] = UpperStorage.KMedFridge;
            m["restricted_chemical"] = UpperStorage.KMedFridge;
            return m;
        }


        internal static SiteLootTable SecOut()
        {
            return new SiteLootTable("nightrun.upper." + "sec_out",
                new object[] { "small_pistol_ammo", 10, "heavy_pistol_ammo", 10, "nightrun.ammo_762", 8, "nightrun.ammo_45", 8, "shotgun_ammo", 8, "heavy_pistol_ammo_nl", 4, "small_pistol_ammo_nl", 3, "shotgun_ammo_nl", 3 },
                new object[] { "flashbang_grenade", 8, "smoke_grenade", 8, "heavy_pistol_ammo_p", 8, "shotgun_ammo_p", 6, "nightrun.mag_762", 6, "combat_knife", 6, "tazer", 6, "stun_baton", 5, "mag_10mm_smg_high", 4, "mag_10mm_ext", 4, "nightrun.plate_light", 4 },
                new object[] { "glock_receiver", 4, UpperStorage.AmmoCarton, 8, "nightrun.gun_meridian_rifle", 3, "nightrun.gun_meridian_sniper", 3, "nightrun.gun_meridian_mg", 3, "stun_gun", 3, "nightrun.plate_standard", 5, "nightrun.plate_carrier", 4, "nightrun.plate_heavy", 3, "nightrun.plate_special", 1, "silencer2", 4, "laser2", 4, "scope_variable", 4, "sight_ar_reflex", 4 },
                new object[] { "crypto_module_cmd", 5, "nightrun.plate_special", 5 });
        }
        internal static SiteLootTable SecCore()
        {
            return new SiteLootTable("nightrun.upper." + "sec_core",
                new object[] { "small_pistol_ammo", 10, "heavy_pistol_ammo", 10, "nightrun.ammo_762", 8, "nightrun.ammo_45", 8, "shotgun_ammo", 8, "heavy_pistol_ammo_nl", 4, "small_pistol_ammo_nl", 3, "shotgun_ammo_nl", 3 },
                new object[] { "flashbang_grenade", 8, "smoke_grenade", 8, "heavy_pistol_ammo_p", 8, "shotgun_ammo_p", 6, "nightrun.mag_762", 6, "combat_knife", 6, "tazer", 6, "stun_baton", 5, "mag_10mm_smg_high", 4, "mag_10mm_ext", 4, "nightrun.plate_light", 4 },
                new object[] { "glock_receiver", 4, UpperStorage.AmmoCarton, 8, "nightrun.gun_meridian_rifle", 3, "nightrun.gun_meridian_sniper", 3, "nightrun.gun_meridian_mg", 3, "stun_gun", 3, "nightrun.plate_standard", 5, "nightrun.plate_carrier", 4, "nightrun.plate_heavy", 3, "nightrun.plate_special", 1, "silencer2", 4, "laser2", 4, "scope_variable", 4, "sight_ar_reflex", 4 },
                new object[] { "crypto_module_cmd", 5, "nightrun.plate_special", 5 });
        }
        internal static SiteLootTable SecVault()
        {
            return new SiteLootTable("nightrun.upper.sec_vault",
                new object[0], new object[0],
                new object[] { "glock_receiver", 4, UpperStorage.AmmoCarton, 8, "nightrun.gun_meridian_rifle", 3, "nightrun.gun_meridian_sniper", 3, "nightrun.gun_meridian_mg", 3, "stun_gun", 3, "nightrun.plate_standard", 5, "nightrun.plate_carrier", 4, "nightrun.plate_heavy", 3, "nightrun.plate_special", 1, "silencer2", 4, "laser2", 4, "scope_variable", 4, "sight_ar_reflex", 4 },
                new object[] { "crypto_module_cmd", 5, "nightrun.plate_special", 5 });
        }
        internal static Dictionary<string, string> SecKinds()
        {
            var m = new Dictionary<string, string>();
            m["small_pistol_ammo"] = UpperStorage.KSecAmmo;
            m["heavy_pistol_ammo"] = UpperStorage.KSecAmmo;
            m["nightrun.ammo_762"] = UpperStorage.KSecAmmo;
            m["nightrun.ammo_45"] = UpperStorage.KSecAmmo;
            m["shotgun_ammo"] = UpperStorage.KSecAmmo;
            m["heavy_pistol_ammo_nl"] = UpperStorage.KSecAmmo;
            m["small_pistol_ammo_nl"] = UpperStorage.KSecAmmo;
            m["shotgun_ammo_nl"] = UpperStorage.KSecAmmo;
            m["heavy_pistol_ammo_p"] = UpperStorage.KSecAmmo;
            m["shotgun_ammo_p"] = UpperStorage.KSecAmmo;
            m["flashbang_grenade"] = UpperStorage.KSecGear;
            m["smoke_grenade"] = UpperStorage.KSecGear;
            m["nightrun.mag_762"] = UpperStorage.KSecGear;
            m["mag_10mm_smg_high"] = UpperStorage.KSecGear;
            m["mag_10mm_ext"] = UpperStorage.KSecGear;
            m["combat_knife"] = UpperStorage.KSecGear;
            m["tazer"] = UpperStorage.KSecGear;
            m["stun_baton"] = UpperStorage.KSecGear;
            m["nightrun.plate_light"] = UpperStorage.KSecGear;
            return m;
        }


        internal static SiteLootTable EngOut()
        {
            return new SiteLootTable("nightrun.upper." + "eng_out",
                new object[] { "common_electronic", 12, "wire", 8, "nuts_metal", 8, "gun_part", 8, "printer_plastic", 8, "energy_credit_ext", 6, "screwdriver", 4, "wire_cutter", 4 },
                new object[] { "system_module_performance", 5, "system_module_efficiancy", 5, "system_module_quality", 5, "system_module_overclock", 4, "system_module_fineness", 4, "system_module_eco", 4, "system_module_streamlining", 4, "welder", 4, "metal_ingot", 4, "module_extractor", 3, "casing_box_10", 4, "casing_box_12", 3, "nightrun.casing_box_762", 3, "nightrun.projectile_762", 3 },
                new object[] { "current_converter", 6, "module_bay_expansion_kit", 6, "printer", 5, "ammo_press", 5, "energy_credit_breeder", 5, "advanced_flux_agent", 5, "turbo_booster_adv", 5, "rare_electronic", 2, "module_extractor_advanced", 4, "system_capped_neural_core", 1 },
                new object[] { "storage_bay", 4, "machine_bay", 4, "storage_bay_chem", 2, "storage_bay_gun", 2, "storage_bay_large", 1, "machine_bay_ext", 1 });
        }
        internal static SiteLootTable EngCore()
        {
            return new SiteLootTable("nightrun.upper." + "eng_core",
                new object[] { "common_electronic", 12, "wire", 8, "nuts_metal", 8, "gun_part", 8, "printer_plastic", 8, "energy_credit_ext", 6, "screwdriver", 4, "wire_cutter", 4 },
                new object[] { "system_module_performance", 5, "system_module_efficiancy", 5, "system_module_quality", 5, "system_module_overclock", 4, "system_module_fineness", 4, "system_module_eco", 4, "system_module_streamlining", 4, "welder", 4, "metal_ingot", 4, "module_extractor", 3, "casing_box_10", 4, "casing_box_12", 3, "nightrun.casing_box_762", 3, "nightrun.projectile_762", 3 },
                new object[] { "current_converter", 6, "module_bay_expansion_kit", 6, "printer", 5, "ammo_press", 5, "energy_credit_breeder", 5, "advanced_flux_agent", 5, "turbo_booster_adv", 5, "rare_electronic", 2, "module_extractor_advanced", 4, "system_capped_neural_core", 1 },
                new object[] { "storage_bay", 4, "machine_bay", 4, "storage_bay_chem", 2, "storage_bay_gun", 2, "storage_bay_large", 1, "machine_bay_ext", 1 });
        }
        internal static SiteLootTable EngVault()
        {
            return new SiteLootTable("nightrun.upper.eng_vault",
                new object[0], new object[0],
                new object[] { "current_converter", 6, "module_bay_expansion_kit", 6, "printer", 5, "ammo_press", 5, "energy_credit_breeder", 5, "advanced_flux_agent", 5, "turbo_booster_adv", 5, "rare_electronic", 2, "module_extractor_advanced", 4, "system_capped_neural_core", 1 },
                new object[] { "storage_bay", 4, "machine_bay", 4, "storage_bay_chem", 2, "storage_bay_gun", 2, "storage_bay_large", 1, "machine_bay_ext", 1 });
        }
        internal static Dictionary<string, string> EngKinds()
        {
            var m = new Dictionary<string, string>();
            m["common_electronic"] = UpperStorage.KEngParts;
            m["wire"] = UpperStorage.KEngParts;
            m["nuts_metal"] = UpperStorage.KEngParts;
            m["gun_part"] = UpperStorage.KEngParts;
            m["printer_plastic"] = UpperStorage.KEngParts;
            m["energy_credit_ext"] = UpperStorage.KEngParts;
            m["screwdriver"] = UpperStorage.KEngParts;
            m["wire_cutter"] = UpperStorage.KEngParts;
            m["system_module_performance"] = UpperStorage.KEngModules;
            m["system_module_efficiancy"] = UpperStorage.KEngModules;
            m["system_module_quality"] = UpperStorage.KEngModules;
            m["system_module_overclock"] = UpperStorage.KEngModules;
            m["system_module_fineness"] = UpperStorage.KEngModules;
            m["system_module_eco"] = UpperStorage.KEngModules;
            m["system_module_streamlining"] = UpperStorage.KEngModules;
            m["welder"] = UpperStorage.KEngModules;
            m["metal_ingot"] = UpperStorage.KEngModules;
            m["module_extractor"] = UpperStorage.KEngModules;
            m["casing_box_10"] = UpperStorage.KEngModules;
            m["casing_box_12"] = UpperStorage.KEngModules;
            m["nightrun.casing_box_762"] = UpperStorage.KEngModules;
            m["nightrun.projectile_762"] = UpperStorage.KEngModules;
            return m;
        }


        internal static SiteLootTable SerOut()
        {
            return new SiteLootTable("nightrun.upper." + "ser_out",
                new object[] { "toilet_paper", 8, "paper_towel", 8, "shampoo", 8, "water_filter", 8, "nightrun.water_bottle", 8, "beis_icecream", 6, "processed_cheese", 6, "coffee_bean", 5, "energy_drink", 4, "toothpaste", 4 },
                new object[] { "box_tampon", 8, "nudka", 8, "packet_red_cigarette", 8, "neuroactive_perfume", 6, "uv_filter", 6, "sturgeon_roe", 6, "scratcher_stack", 5, "aquascan", 3 },
                new object[] { "pheromone_perfume", 7, "caviar", 7, "bottled_water_premium", 7, "portable_water_purifier", 6, "water_filter_adv", 5, "skincare_cream", 3 },
                new object[] { "self_refilling_neuroactive_perfume", 5 });
        }
        internal static SiteLootTable SerCore()
        {
            return new SiteLootTable("nightrun.upper." + "ser_core",
                new object[] { "toilet_paper", 8, "paper_towel", 8, "shampoo", 8, "water_filter", 8, "nightrun.water_bottle", 8, "beis_icecream", 6, "processed_cheese", 6, "coffee_bean", 5, "energy_drink", 4, "toothpaste", 4 },
                new object[] { "box_tampon", 8, "nudka", 8, "packet_red_cigarette", 8, "neuroactive_perfume", 6, "uv_filter", 6, "sturgeon_roe", 6, "scratcher_stack", 5, "aquascan", 3, UpperWine.Aged, 8 },
                new object[] { "pheromone_perfume", 7, "caviar", 7, "bottled_water_premium", 7, "portable_water_purifier", 6, "water_filter_adv", 5, "skincare_cream", 3, UpperWine.Cellar, 8 },
                new object[] { "self_refilling_neuroactive_perfume", 5 });
        }
        internal static SiteLootTable SerVault()
        {
            return new SiteLootTable("nightrun.upper.ser_vault",
                new object[0], new object[0],
                new object[] { "pheromone_perfume", 7, "caviar", 7, "bottled_water_premium", 7, "portable_water_purifier", 6, "water_filter_adv", 5, "skincare_cream", 3, UpperWine.Cellar, 8 },
                new object[] { "self_refilling_neuroactive_perfume", 5 });
        }
        internal static Dictionary<string, string> SerKinds()
        {
            var m = new Dictionary<string, string>();
            m["toilet_paper"] = UpperStorage.KSerDaily;
            m["paper_towel"] = UpperStorage.KSerDaily;
            m["shampoo"] = UpperStorage.KSerDaily;
            m["water_filter"] = UpperStorage.KSerDaily;
            m["toothpaste"] = UpperStorage.KSerDaily;
            m["box_tampon"] = UpperStorage.KSerDaily;
            m["packet_red_cigarette"] = UpperStorage.KSerDaily;
            m["uv_filter"] = UpperStorage.KSerDaily;
            m["aquascan"] = UpperStorage.KSerDaily;
            m["nightrun.water_bottle"] = UpperStorage.KSerFood;
            m["beis_icecream"] = UpperStorage.KSerFood;
            m["processed_cheese"] = UpperStorage.KSerFood;
            m["coffee_bean"] = UpperStorage.KSerFood;
            m["energy_drink"] = UpperStorage.KSerFood;
            m["nudka"] = UpperStorage.KSerFood;
            m["neuroactive_perfume"] = UpperStorage.KSerFood;
            m["sturgeon_roe"] = UpperStorage.KSerFood;
            m["scratcher_stack"] = UpperStorage.KSerFood;
            m[UpperWine.Aged] = UpperStorage.KSerFood;
            return m;
        }

    }
}
