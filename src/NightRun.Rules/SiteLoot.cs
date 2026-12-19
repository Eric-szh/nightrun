using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public enum LootTier { Common = 0, Good = 1, Hot = 2, Jackpot = 3 }








    public sealed class SiteLootTable
    {
        public readonly string Id;
        private readonly List<KeyValuePair<string, int>>[] _tiers = new List<KeyValuePair<string, int>>[4];
        private readonly int[] _totals = new int[4];
        private readonly List<KeyValuePair<string, int>> _junk = new List<KeyValuePair<string, int>>();
        private readonly int _junkTotal;


        public SiteLootTable(string id, object[] common, object[] good, object[] hot, object[] jackpot, object[] junk = null)
        {
            Id = id;
            object[][] src = { common, good, hot, jackpot };
            for (int k = 0; k < 4; k++)
            {
                _tiers[k] = new List<KeyValuePair<string, int>>();
                for (int i = 0; i + 1 < src[k].Length; i += 2)
                {
                    int w = Convert.ToInt32(src[k][i + 1]);
                    _tiers[k].Add(new KeyValuePair<string, int>((string)src[k][i], w));
                    _totals[k] += w;
                }
            }
            if (junk != null)
                for (int i = 0; i + 1 < junk.Length; i += 2)
                {
                    int w = Convert.ToInt32(junk[i + 1]);
                    _junk.Add(new KeyValuePair<string, int>((string)junk[i], w));
                    _junkTotal += w;
                }
        }

        public IList<KeyValuePair<string, int>> Tier(LootTier t) { return _tiers[(int)t]; }
        public int TierTotal(LootTier t) { return _totals[(int)t]; }

        public IList<KeyValuePair<string, int>> Junk { get { return _junk; } }
        public int JunkTotal { get { return _junkTotal; } }


        public bool IsJunk(string itemId)
        {
            foreach (KeyValuePair<string, int> e in _junk) if (e.Key == itemId) return true;
            return false;
        }


        public string PickJunk(Rng rng)
        {
            if (_junkTotal <= 0) return null;
            int x = rng.Next(_junkTotal);
            foreach (KeyValuePair<string, int> e in _junk)
            {
                x -= e.Value;
                if (x < 0) return e.Key;
            }
            return _junk[_junk.Count - 1].Key;
        }


        public int TierOf(string itemId)
        {
            for (int k = 0; k < 4; k++)
                foreach (KeyValuePair<string, int> e in _tiers[k]) if (e.Key == itemId) return k;
            foreach (KeyValuePair<string, string[]> g in SiteLoot.Groups)
                if (Array.IndexOf(g.Value, itemId) >= 0) return TierOf(g.Key);
            return -1;
        }


        public string Pick(LootTier t, Rng rng)
        {
            int k = (int)t;
            if (_totals[k] <= 0) return null;
            int x = rng.Next(_totals[k]);
            foreach (KeyValuePair<string, int> e in _tiers[k])
            {
                x -= e.Value;
                if (x < 0) return e.Key;
            }
            return _tiers[k][_tiers[k].Count - 1].Key;
        }





        public List<KeyValuePair<string, float>> Flat(RulesConfig c)
        {
            var list = new List<KeyValuePair<string, float>>();
            int[] ch = SiteLoot.TierChances(0, 100, true, c, Id);
            for (int k = 0; k < 4; k++)
                foreach (KeyValuePair<string, int> e in _tiers[k])
                    list.Add(new KeyValuePair<string, float>(e.Key, Math.Max(1f, (float)ch[k] * e.Value / Math.Max(1, _totals[k]))));
            foreach (KeyValuePair<string, int> e in _junk)
                list.Add(new KeyValuePair<string, float>(e.Key, Math.Max(1f, (float)ch[4] * e.Value / Math.Max(1, _junkTotal))));
            return list;
        }
    }


    public sealed class LootTrip
    {

        public bool Guarantee;

        public int LuckPct = 100;
        public bool SawHot;
        public int Jackpots;

        public int Searched;

        public bool GuaranteeUsed;

        public int PlayerLuck;

        public int ValuePct = 100;

        public int CountPct = 100;




        public readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
    }







    public sealed class LootLuck
    {
        public int DryTrips;
        public int LuckPct = 100;

        public LootTrip BeginTrip(RulesConfig c)
        {
            return new LootTrip { Guarantee = c.LootPityTrips > 0 && DryTrips >= c.LootPityTrips, LuckPct = LuckPct };
        }

        public void EndTrip(LootTrip t, RulesConfig c)
        {
            if (t == null || t.Searched <= 0) return;
            if (t.SawHot)
            {
                DryTrips = 0;
                LuckPct = c.LootLuckReset;
            }
            else
            {
                DryTrips++;
                LuckPct = Math.Min(c.LootLuckMax, LuckPct + c.LootLuckStep);
            }
        }

        public string Encode() { return DryTrips + "," + LuckPct; }

        public static LootLuck Parse(string s)
        {
            var l = new LootLuck();
            if (string.IsNullOrEmpty(s)) return l;
            string[] p = s.Split(',');
            int v;
            if (p.Length > 0 && int.TryParse(p[0].Trim(), out v) && v >= 0) l.DryTrips = v;
            if (p.Length > 1 && int.TryParse(p[1].Trim(), out v) && v > 0 && v <= 1000) l.LuckPct = v;
            return l;
        }
    }





    public static class RestSupplies
    {
        public static readonly string[] Bandages = { "bandage_item", "hemostatic_bandage_item", "topical_bandage_item" };

        public static List<string> Roll(Rng rng, RulesConfig c)
        {
            var list = new List<string>();
            for (int i = 0; i < c.RestBandage; i++) list.Add(Bandages[rng.Next(Bandages.Length)]);
            return list;
        }
    }


    public static class SiteLoot
    {




        public const string TabletBox = "full_water_purification_tablet_box";






        public const string WaterBottle = "nightrun.water_bottle";





        public const string CassetteFull = "nightrun.cassette", CassetteWorn = "nightrun.cassette_l", CassetteBroken = "nightrun.cassette_d";





        public const string Grenade25Loot = "nightrun.loot_grenade_25";





        public const string UsedCasingLoot = "nightrun.loot_used_casing";


        static SiteLoot() { UpperStorage.Register(); }


        public static readonly Dictionary<string, SiteLootTable> ThemedTables = new Dictionary<string, SiteLootTable>();

        public static readonly Dictionary<string, string[]> Groups = new Dictionary<string, string[]>
        {
            { CassetteFull, BuildCassettes("") }, { CassetteWorn, BuildCassettes("l") }, { CassetteBroken, BuildCassettes("d") },
            { Grenade25Loot, Weighted(Abilities.GrenadeAmmo, 6, Abilities.GrenadeAmmoP, 2, Abilities.GrenadeAmmoNl, 2, Abilities.GrenadeAmmoS, 1) },
        };


        private static string[] Weighted(params object[] pairs)
        {
            var list = new List<string>();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
                for (int k = 0; k < (int)pairs[i + 1]; k++) list.Add((string)pairs[i]);
            return list.ToArray();
        }

        private static string[] BuildCassettes(string suffix)
        {
            var list = new string[14];
            for (int i = 1; i <= 14; i++) list[i - 1] = "cassette" + i + suffix;
            return list;
        }


        public static string Resolve(string id, Rng rng)
        {
            string[] g;
            if (id == null || !Groups.TryGetValue(id, out g)) return id;
            return g[rng.Next(g.Length)];
        }





        public static readonly HashSet<string> RepeatExempt = new HashSet<string>
        {
            WaterBottle, "water_ration_small",
            "cup_noodle", "galaxy_blend", "processed_meat", "nutrifruit", "energy_drink", "zerochew",
            "bandage_item", "hemostatic_bandage_item", "topical_bandage_item",
        };



        public static readonly Dictionary<string, SiteLootTable> Tables = new Dictionary<string, SiteLootTable>
        {

            { Sites.RatId, new SiteLootTable(Sites.RatId,
                new object[] { "nuts_metal", 8, "wire", 8, "printer_plastic", 6, "common_ore", 6, "toilet_paper", 12, "paper_towel", 14, "shampoo", 10, "toothpaste", 6, "water_filter", 8, "cup_noodle", 6, "bandage_item", 4, WaterBottle, 6 },
                new object[] { "gun_part", 12, "common_electronic", 16, "kotton_fabric", 8, "turbo_booster", 8, "metal_ingot", 10, "rare_ore", 8, "pack_condom", 6, "box_tampon", 6, MeleeMods.BlackPaintId, 4,
                    "system_module_performance", 4, "system_module_efficiancy", 4, "system_module_quality", 4, "system_module_corrupt", 6 },


                new object[] { "system_module_streamlining", 3, "farm_module_nutrifruit", 3, "module_extractor", 2, "printer_module_metal", 3, "loot_crate_engineering", 2,
                    "current_converter", 3, "furnace_module_blast", 3, "module_bay_expansion_kit", 3, "advanced_flux_agent", 3, "system_module_overclock", 2 },

                new object[] { "rare_electronic", 1, "turbo_booster_adv", 1 },


                new object[] { "scrap_metal", 3, "junk", 2 }) },

            { Sites.ScavId, new SiteLootTable(Sites.ScavId,

                new object[] { "cup_noodle", 8, "galaxy_blend", 10, "processed_meat", 10, "energy_drink", 6, "nutrifruit", 4, "hemostatic_bandage_item", 10, "topical_bandage_item", 8, "bandage_item", 2, "water_filter", 8, "smelling_salt", 4, "scratcher", 4,
                    WaterBottle, 10, "water_ration_small", 4, UsedCasingLoot, 6 },

                new object[] { "screwdriver", 6, "wire_cutter", 8, "crowbar", 8, "flashlight", 6, "welder", 6, "rubbing_alcohol", 8, "kotton_fiber", 6, "kotton_fabric", 8, "salve", 8, "packet_red_cigarette", 6, "nudka", 5, "nutrifruit_seed", 6, TabletBox, 8, Abilities.ArmorLiningId, 6,
                    "common_medical", 6, "blood_bag", 6, "tilapia_skin_graft", 4, "hatchet", 4, "kitchen_knife", 4, "box_cutter", 2, MeleeMods.QuickSheathId, 4 },

                new object[] { "aquascan", 4, "surgery_tool", 4, "portable_water_purifier", 3, "metal_scanner", 3, "uv_filter", 4, "blue_blood_bag", 3, "black_injector", 1 },
                new object[] { "water_filter_adv", 3, "rare_electronic", 2 }) },





            { Sites.DenId, new SiteLootTable(Sites.DenId,
                new object[] { "cup_noodle", 6, "galaxy_blend", 3, "processed_meat", 6, "red_beer", 3, "shampoo", 6, "paper_towel", 6, "hemostatic_bandage_item", 8, "small_pistol_ammo", 10, "heavy_pistol_ammo", 8, "scratcher", 4, "ser_keycard", 1,
                    WaterBottle, 8, UsedCasingLoot, 6,

                    "toothpaste", 5 },

                new object[] { SellerStock.Ammo45, 24, SellerStock.Ammo12, 24, OwnGuns.Ammo762, 12, "med_keycard", 4, "eng_keycard", 4, "sec_keycard", 2, "common_chemical", 20, "box_tampon", 34, "nudka", 20, "packet_red_cigarette", 20, "pink_injector", 20, "salve", 16, "kitchen_cleaver", 12, "combat_knife", 12, "system_module_performance", 12, "system_module_efficiancy", 12, "system_module_quality", 12, "neuroactive_perfume", 24, Abilities.ArmorLiningId, 20,




                    "flashbang_grenade", 1, "smoke_grenade", 1, "heavy_pistol_ammo_p", 1,

                    Grenade25Loot, 1,

                    "system_module_overclock", 6, "system_module_fineness", 6, "pink_alt_injector", 16, "common_medical", 12,

                    ArmorDefs.PlateLight, 6, ArmorDefs.PlateStandard, 6, ArmorDefs.PlateSpecial, 1, ArmorDefs.PlateHeavy, 1, ArmorDefs.PlateOld, 1 },










                new object[] { "stun_baton", 18, "pheromone_perfume", 18, "bottled_water_premium", 16, "loot_crate_evidence", 4, "loot_crate_medical", 4, "loot_crate_security", 4, "loot_crate_service", 4, "loot_crate_engineering", 4,
                    "crypto_module_ser", 4, "crypto_module_med", 2, "crypto_module_eng", 2, "crypto_module_sec", 2, "current_converter", 8, "blue_blood_bag", 10,
                    "crypto_module_cmd", 1 },
                new object[] { "skincare_cream", 2, "system_capped_neural_core", 1 }) },


            { Sites.CartelId, new SiteLootTable(Sites.CartelId,
                new object[] { "dream_dust", 14, "fanta_pill", 12, "caffeine_pill", 12, "hemostatic_bandage_item", 8, "topical_bandage_item", 4, "blood_bag", 10, "smelling_salt", 6, WaterBottle, 6 },

                new object[] { "pink_injector", 50, "pink_alt_injector", 50, "common_medical", 40, "rubbing_alcohol", 30, "salve", 40, "tilapia_skin_graft", 30, "restricted_chemical", 40, "packet_red_cigarette", 30, "pure_white_injector", 20,
                    Grenade25Loot, 1,

                    OwnGuns.Ammo762, 30,


                    ArmorDefs.PlateLight, 2, ArmorDefs.PlateStandard, 2, ArmorDefs.PlateSpecial, 1, ArmorDefs.PlateHeavy, 1, ArmorDefs.PlateOld, 1 },




                new object[] { "large_purple_injector", 12, "blue_blood_bag", 12, "chem_module", 8, "evaporator_module_solvent_recovery", 8, "1ml_dropper", 8,
                    "farm_module_dream_cap", 4, "farm_module_nightmare_cap", 4, "farm_module_smuggler", 4,

                    "serum_red", 8, "pheromone_perfume", 8, "surgery_tool", 8, "scratcher_stack", 8, "crypto_module_ser", 8,

                    Abilities.HandId, 4,
                    OwnGuns.Rifle, 2, OwnGuns.Sniper, 2, OwnGuns.Mg, 2,
                    OwnMags.Std, 2, OwnMags.High, 2, OwnMags.Ext, 2, OwnMags.Drum, 2, OwnMags.Belt, 1,

                    ArmorDefs.Vest, 8 },


                new object[] { "black_injector", 2, "chem_scanner", 1, "canister_mbs", 1, "current_converter", 2 }) },
        };






        public static readonly Dictionary<string, int> Prices = new Dictionary<string, int>
        {
            { "scrap_metal", 10 }, { "junk", 3 }, { MeleeMods.BlackPaintId, 30 }, { MeleeMods.QuickSheathId, 40 },
            { "nuts_metal", 14 }, { "wire", 16 }, { "printer_plastic", 12 }, { "toilet_paper", 25 }, { "paper_towel", 35 }, { "shampoo", 30 },
            { "water_filter", 25 }, { "cup_noodle", 20 }, { "processed_meat", 25 }, { "hemostatic_bandage_item", 16 }, { "topical_bandage_item", 16 }, { "bandage_item", 8 },
            { "gun_part", 25 }, { "common_electronic", 33 }, { "kotton_fabric", 65 }, { "kotton_fiber", 46 }, { "screwdriver", 25 }, { "wire_cutter", 40 },
            { "flashlight", 40 }, { "turbo_booster", 35 }, { "welder", 80 }, { "crowbar", 75 }, { TabletBox, 60 },
            { "system_module_performance", 70 }, { "system_module_efficiancy", 70 }, { "system_module_quality", 70 }, { "system_module_streamlining", 125 },
            { "farm_module_nutrifruit", 150 }, { "module_extractor", 100 }, { "turbo_booster_adv", 300 }, { "printer_module_metal", 300 },
            { "loot_crate_engineering", 200 }, { "loot_crate_evidence", 200 }, { "loot_crate_medical", 200 }, { "loot_crate_security", 200 }, { "loot_crate_service", 175 },
            { "rare_electronic", 350 },
            { "galaxy_blend", 25 }, { "energy_drink", 18 }, { "nutrifruit", 12 }, { "smelling_salt", 15 }, { "scratcher", 20 },
            { "rubbing_alcohol", 35 }, { "salve", 80 }, { "packet_red_cigarette", 80 }, { "nudka", 85 }, { "nutrifruit_seed", 40 }, { Abilities.ArmorLiningId, 60 },
            { ArmorDefs.PlateLight, 120 }, { ArmorDefs.PlateStandard, 144 }, { ArmorDefs.PlateSpecial, 384 }, { ArmorDefs.PlateHeavy, 228 }, { ArmorDefs.PlateOld, 180 }, { ArmorDefs.Vest, 150 }, { ArmorDefs.FirstAidVest, 140 },
            { "aquascan", 200 }, { "surgery_tool", 200 }, { "portable_water_purifier", 325 }, { "water_filter_adv", 350 },
            { "red_beer", 18 }, { "small_pistol_ammo", 20 }, { "heavy_pistol_ammo", 30 }, { "ser_keycard", 40 },
            { SellerStock.Ammo45, 40 }, { SellerStock.Ammo12, 40 }, { OwnGuns.Ammo762, 50 }, { OwnGuns.Rifle, 320 }, { OwnGuns.Sniper, 360 }, { OwnGuns.Mg, 320 }, { OwnMags.Std, 60 }, { OwnMags.High, 80 }, { OwnMags.Ext, 100 }, { OwnMags.Drum, 120 }, { OwnMags.Belt, 150 }, { "med_keycard", 75 }, { "eng_keycard", 75 }, { "sec_keycard", 100 },
            { "pink_injector", 50 }, { "kitchen_cleaver", 65 }, { "combat_knife", 75 }, { "neuroactive_perfume", 150 },
            { "flashbang_grenade", 85 }, { "smoke_grenade", 60 }, { "heavy_pistol_ammo_p", 36 },
            { Abilities.Grenade25Id, 70 },
            { Abilities.CasingId, 5 },

            { Abilities.GrenadeAmmo, 80 }, { Abilities.GrenadeAmmoP, 100 }, { Abilities.GrenadeAmmoNl, 60 }, { Abilities.GrenadeAmmoS, 120 }, { Grenade25Loot, 80 },

            { Abilities.UsedCasing22, 16 }, { Abilities.UsedCasing10, 22 }, { UsedCasingLoot, 12 },
            { "system_capped_neural_core", 250 }, { "stun_baton", 165 }, { "pheromone_perfume", 200 }, { "bottled_water_premium", 325 },
            { "skincare_cream", 500 }, { UpperStorage.AmmoCarton, 240 }, { UpperStorage.SynapsAuto, 700 }, { UpperWine.Aged, 190 }, { UpperWine.Cellar, 400 },

            { "small_pistol_ammo_p", 26 }, { "tilapia_skin_graft", 24 }, { "common_medical", 40 }, { "blood_bag", 33 }, { "caffeine_pill", 10 }, { "zerochew", 8 },

            { "toothpaste", 15 }, { "common_ore", 15 }, { "metal_ingot", 50 }, { "rare_ore", 30 }, { "pack_condom", 35 }, { "box_tampon", 100 }, { "pure_white_injector", 30 },

            { WaterBottle, 30 }, { "water_ration_small", 15 },
            { "current_converter", 300 }, { "furnace_module_blast", 150 }, { "module_bay_expansion_kit", 150 }, { "advanced_flux_agent", 300 }, { "system_module_overclock", 100 },
            { "system_module_corrupt", 45 }, { "hatchet", 55 }, { "kitchen_knife", 45 }, { "box_cutter", 28 },
            { "metal_scanner", 250 }, { "uv_filter", 150 }, { "blue_blood_bag", 250 }, { "black_injector", 350 }, { "common_chemical", 50 },
            { "crypto_module_ser", 200 }, { "crypto_module_med", 250 }, { "crypto_module_eng", 250 }, { "crypto_module_sec", 300 }, { "crypto_module_cmd", 350 },
            { "system_module_fineness", 100 }, { "pink_alt_injector", 50 },

            { "dream_dust", 18 }, { "fanta_pill", 12 }, { "dream_cap", 23 }, { "coffee_bean", 28 }, { "restricted_chemical", 100 }, { "nightmare_cap", 26 },
            { "nightmare_dust", 36 }, { "zyanide_pill", 33 }, { "farm_module_dream_cap", 150 }, { "farm_module_nightmare_cap", 150 }, { "large_purple_injector", 160 },
            { "chem_module", 250 }, { "evaporator_module_solvent_recovery", 275 }, { "1ml_dropper", 120 }, { "farm_module_smuggler", 100 }, { "chem_scanner", 400 },

            { "serum_red", 100 }, { "scratcher_stack", 100 },
            { "canister_mbs", 400 }, { Abilities.HandId, 211 },

            { CassetteFull, 150 }, { CassetteWorn, 70 }, { CassetteBroken, 35 }, { "laser_toy", 18 }, { "black_lamp", 120 }, { "scav_token", 100 }, { "fridge", 100 },
            { "security_alarm", 150 }, { "furnace", 200 }, { "desequencer", 350 }, { "mirage_projector", 400 },
            { Challenge.BrokenAlarm, 95 }, { Challenge.BrokenFurnace, 135 }, { Challenge.BrokenMoistureFarm, 195 },

            { "rds_makeshift", 25 }, { "silencer_makeshift", 15 }, { "mag_22_high", 25 }, { "internal_springs_improved", 20 },
            { "rds", 60 }, { "match_barrel", 75 }, { "pistol_switch", 40 }, { "mag_22_ext", 35 }, { "laser", 50 },
            { "silencer", 55 }, { "compensator", 50 }, { "trigger_group", 50 }, { "mag_10mm_high", 40 }, { "mag_10mm_ext", 50 },
            { "silencer2", 90 }, { "laser2", 100 }, { "ammo_display", 70 }, { "grip_gel", 70 }, { "internal_springs", 40 },
        };




        public const string ClassMaterial = "nightrun.term.goods_material", ClassHousehold = "nightrun.term.goods_household",
            ClassMedical = "nightrun.term.goods_medical", ClassAmmo = "nightrun.term.goods_ammo", ClassAccessCard = "nightrun.term.goods_access_card",
            ClassChemical = "nightrun.term.goods_chemical", ClassNarcotic = "nightrun.term.goods_narcotic";












        public static readonly Dictionary<string, Dictionary<string, HashSet<string>>> Classes = new Dictionary<string, Dictionary<string, HashSet<string>>>
        {
            { Sites.RatId, new Dictionary<string, HashSet<string>>
                {
                    { ClassMaterial, new HashSet<string> { "nuts_metal", "wire", "printer_plastic", "gun_part", "common_electronic", "kotton_fabric", "advanced_flux_agent", "rare_electronic",
                        "common_ore", "metal_ingot", "rare_ore" } },
                    { ClassHousehold, new HashSet<string> { "toilet_paper", "paper_towel", "shampoo", "water_filter", "toothpaste", "pack_condom", "box_tampon" } },
                } },
            { Sites.ScavId, new Dictionary<string, HashSet<string>>
                {
                    { ClassMedical, new HashSet<string> { "hemostatic_bandage_item", "topical_bandage_item", "smelling_salt", "rubbing_alcohol", "salve", "common_medical", "surgery_tool", "blue_blood_bag", "black_injector", "blood_bag", "tilapia_skin_graft" } },
                    { ClassHousehold, new HashSet<string> { "water_filter", "kitchen_knife", "box_cutter", "aquascan", "portable_water_purifier", "water_filter_adv" } },
                } },
            { Sites.DenId, new Dictionary<string, HashSet<string>>
                {
                    { ClassAmmo, new HashSet<string> { "small_pistol_ammo", "heavy_pistol_ammo", SellerStock.Ammo45, SellerStock.Ammo12, OwnGuns.Ammo762, "heavy_pistol_ammo_p", Grenade25Loot,
                        Abilities.GrenadeAmmo, Abilities.GrenadeAmmoP, Abilities.GrenadeAmmoNl, Abilities.GrenadeAmmoS } },
                    { ClassMedical, new HashSet<string> { "hemostatic_bandage_item", "pink_injector", "pink_alt_injector", "salve", "common_medical", "blue_blood_bag" } },
                    { ClassAccessCard, new HashSet<string> { "ser_keycard", "med_keycard", "eng_keycard", "sec_keycard", "crypto_module_ser", "crypto_module_med", "crypto_module_eng", "crypto_module_sec", "crypto_module_cmd" } },
                } },


            { Sites.CartelId, new Dictionary<string, HashSet<string>>
                {
                    { ClassMedical, new HashSet<string> { "hemostatic_bandage_item", "topical_bandage_item", "blood_bag", "smelling_salt", "caffeine_pill", "common_medical", "rubbing_alcohol", "salve",
                        "tilapia_skin_graft", "large_purple_injector", "blue_blood_bag", "black_injector" } },
                    { ClassNarcotic, new HashSet<string> { "dream_dust", "fanta_pill", "pink_injector", "pink_alt_injector", "pure_white_injector" } },
                } },
        };


        public static HashSet<string> ClassItems(string siteId, string cls)
        {
            Dictionary<string, HashSet<string>> d;
            HashSet<string> s;
            return siteId != null && cls != null && Classes.TryGetValue(siteId, out d) && d.TryGetValue(cls, out s) ? s : null;
        }


        public static string ClassName(string cls)
        {
            switch (cls)
            {
                case ClassMaterial: return Loc.T("nightrun.term.goods_material");
                case ClassHousehold: return Loc.T("nightrun.term.goods_household");
                case ClassMedical: return Loc.T("nightrun.term.goods_medical");
                case ClassAmmo: return Loc.T("nightrun.term.goods_ammo");
                case ClassAccessCard: return Loc.T("nightrun.term.goods_access_card");
                case ClassChemical: return Loc.T("nightrun.term.goods_chemical");
                case ClassNarcotic: return Loc.T("nightrun.term.goods_narcotic");
                default: return null;
            }
        }

        private static readonly Dictionary<SiteLootTable, Dictionary<string, SiteLootTable>> _classTables = new Dictionary<SiteLootTable, Dictionary<string, SiteLootTable>>();





        public static SiteLootTable ForClass(SiteLootTable t, string cls)
        {
            HashSet<string> items = t == null ? null : ClassItems(t.Id, cls);
            if (items == null) return t;
            lock (_classTables)
            {
                Dictionary<string, SiteLootTable> byCls;
                if (!_classTables.TryGetValue(t, out byCls)) _classTables[t] = byCls = new Dictionary<string, SiteLootTable>();
                SiteLootTable f;
                if (byCls.TryGetValue(cls, out f)) return f;
                var tiers = new object[4][];
                for (int k = 0; k < 4; k++)
                {
                    var keep = new List<object>();

                    for (int kk = k; keep.Count == 0 && kk >= 0; kk--)
                        foreach (KeyValuePair<string, int> e in t.Tier((LootTier)kk))
                            if (items.Contains(e.Key)) { keep.Add(e.Key); keep.Add(e.Value); }
                    for (int kk = k + 1; keep.Count == 0 && kk < 4; kk++)
                        foreach (KeyValuePair<string, int> e in t.Tier((LootTier)kk))
                            if (items.Contains(e.Key)) { keep.Add(e.Key); keep.Add(e.Value); }
                    if (keep.Count == 0)
                        foreach (KeyValuePair<string, int> e in t.Tier((LootTier)k)) { keep.Add(e.Key); keep.Add(e.Value); }
                    tiers[k] = keep.ToArray();
                }
                var junk = new List<object>();
                foreach (KeyValuePair<string, int> e in t.Junk) { junk.Add(e.Key); junk.Add(e.Value); }
                f = new SiteLootTable(t.Id, tiers[0], tiers[1], tiers[2], tiers[3], junk.ToArray());
                byCls[cls] = f;
                return f;
            }
        }





        public static List<string> RollExitGoods(SiteLootTable t, string cls, int count, Rng rng, RulesConfig c)
        {
            var got = new List<string>();
            SiteLootTable f = ForClass(t, cls);
            if (f == null || count <= 0) return got;

            for (int tries = 0; got.Count < count && tries < count * 20; tries++)
            {
                List<string> one = Roll(f, 1, 0, new LootTrip(), false, rng, c);
                if (one.Count == 1 && !f.IsJunk(one[0])) got.Add(one[0]);
            }
            return got;
        }


        public static int Price(string id)
        {
            int v;
            return id != null && Prices.TryGetValue(id, out v) ? v : -1;
        }


        public static bool HasBoxPurity(string id) { return id == "dream_dust" || id == "caffeine_pill"; }


        public const string ImmunivaxId = "large_purple_injector";





        public static readonly int[] ImmunivaxConditionPrices = { 160, 40, 80, 8 };





        public static double Worth(string id, RulesConfig c)
        {
            int p = Price(id);
            if (id != ImmunivaxId || p < 0 || c == null || c.ImmunivaxConditionWeights == null) return p;
            double tot = 0, sum = 0;
            for (int k = 0; k < c.ImmunivaxConditionWeights.Length && k < ImmunivaxConditionPrices.Length; k++)
            {
                int w = Math.Max(0, c.ImmunivaxConditionWeights[k]);
                tot += w; sum += w * ImmunivaxConditionPrices[k];
            }
            return tot > 0 ? sum / tot : p;
        }


        public static double Worth(BoxItem b, RulesConfig c)
        {
            if (b == null) return 0;
            if (b.Id == ImmunivaxId && b.Condition >= 1 && b.Condition <= ImmunivaxConditionPrices.Length) return ImmunivaxConditionPrices[b.Condition - 1];
            return Worth(b.Id, c);
        }





        public const string ScrapId = "scrap_metal", JunkId = "junk";









        public static string Cheaper(SiteLootTable t, LootTier tier, string id, int alert, Rng rng, RulesConfig c, Dictionary<string, int> box = null)
        {
            if (alert <= 0 || t == null || id == null) return id;
            int price = Price(id);
            if (price <= 0) return id;
            int cap = CapOf(price, alert, c);


            Func<string, bool> full = k => !OwnGuns.Allowed(k, c) || (c.LootBoxSameMax > 0 && box != null && box.TryGetValue(k, out int h) && h >= c.LootBoxSameMax);
            LootTier at;
            int best = Find(t, tier, id, cap, out at, full);
            if (best < 0)
            {


                at = LootTier.Common;
                best = CheapestCommon(t, id, full);
                if (best < 0 || best >= price) return id;
            }
            int total = 0;
            foreach (KeyValuePair<string, int> e in t.Tier(at)) if (e.Key != id && !NoSwap(e.Key) && Price(e.Key) == best && !full(e.Key)) total += e.Value;
            int x = rng.Next(total);
            foreach (KeyValuePair<string, int> e in t.Tier(at))
            {
                if (e.Key == id || NoSwap(e.Key) || Price(e.Key) != best || full(e.Key)) continue;
                x -= e.Value;
                if (x < 0) return e.Key;
            }
            return id;
        }


        private static bool NoSwap(string id) { return id == UsedCasingLoot; }

        internal static int CapOf(int price, int alert, RulesConfig c) { return price * Math.Max(0, 100 - c.AlertLootCutPercent * alert) / 100; }


        private static int CheapestCommon(SiteLootTable t, string id, Func<string, bool> skip = null)
        {
            int best = -1;
            foreach (KeyValuePair<string, int> e in t.Tier(LootTier.Common))
            {
                int p = Price(e.Key);
                if (e.Key != id && !NoSwap(e.Key) && p >= 0 && (skip == null || !skip(e.Key)) && (best < 0 || p < best)) best = p;
            }
            return best;
        }


        private static int Find(SiteLootTable t, LootTier tier, string id, int cap, out LootTier at, Func<string, bool> skip = null)
        {
            for (int k = (int)tier; k >= 0; k--)
            {
                int best = -1;
                foreach (KeyValuePair<string, int> e in t.Tier((LootTier)k))
                {
                    int p = Price(e.Key);
                    if (e.Key != id && !NoSwap(e.Key) && p >= 0 && p <= cap && p > best && (skip == null || !skip(e.Key))) best = p;
                }
                if (best >= 0) { at = (LootTier)k; return best; }
            }
            at = tier;
            return -1;
        }





        public static double MeanValue(SiteLootTable t, int alert, RulesConfig c, int tierPct = 100)
        {
            if (t == null) return 0;
            int[] ch = TierChances(alert, 100, true, c, t.Id, 0, 100, tierPct);
            double v = 0;
            for (int k = 0; k < 4; k++)
            {
                LootTier tier = (LootTier)k;
                while (tier > LootTier.Common && t.TierTotal(tier) <= 0) tier--;
                double tot = t.TierTotal(tier);
                if (tot <= 0) continue;
                double mean = 0;
                foreach (KeyValuePair<string, int> e in t.Tier(tier)) mean += e.Value * CheaperMean(t, tier, e.Key, alert, c);
                v += ch[k] / 10000.0 * (mean / tot);
            }

            if (t.JunkTotal > 0)
            {
                double jm = 0;
                foreach (KeyValuePair<string, int> e in t.Junk) jm += e.Value * Math.Max(0, Price(e.Key));
                v += ch[4] / 10000.0 * (jm / t.JunkTotal);
            }
            return v;
        }





        private static double CheaperMean(SiteLootTable t, LootTier tier, string id, int alert, RulesConfig c)
        {
            int price = Math.Max(0, Price(id));
            double own = Math.Max(0, Worth(id, c));
            if (alert <= 0) return own;
            int cap = CapOf(price, alert, c);
            LootTier at;
            int best = Find(t, tier, id, cap, out at);
            if (best < 0)
            {
                at = LootTier.Common;
                best = CheapestCommon(t, id);
                if (best < 0 || best >= price) return own;
            }
            double w = 0, v = 0;
            foreach (KeyValuePair<string, int> e in t.Tier(at)) if (e.Key != id && !NoSwap(e.Key) && Price(e.Key) == best) { w += e.Value; v += e.Value * Worth(e.Key, c); }

            return (w > 0 ? v / w : best) + Price(JunkId);
        }


        public static int AlertValueCutPct(string siteId, int alert, RulesConfig c)
        {
            if (alert <= 0) return 0;
            SiteLootTable t = For(siteId);

            int pct = c.LootNormalTierPct(siteId);
            double v0 = MeanValue(t, 0, c, pct);
            if (t == null || v0 <= 0) return Math.Min(100, alert * c.AlertLootCutPercent);
            return (int)Math.Round(100 * (1 - MeanValue(t, alert, c, pct) / v0));
        }


        public static SiteLootTable For(string siteId)
        {
            SiteLootTable t;
            if (siteId != null && Tables.TryGetValue(siteId, out t)) return t;
            return siteId != null && ThemedTables.TryGetValue(siteId, out t) ? t : null;
        }









        public static int[] TierChances(int alert, int luckPct, bool jackpotAllowed, RulesConfig c, string siteId = null, int playerLuck = 0, int valuePct = 100, int tierPct = 100)
        {
            int[] r = TierChancesValue(alert, luckPct, jackpotAllowed, c, siteId, playerLuck, valuePct);
            if (tierPct == 100) return r;
            double t = Math.Max(0, Math.Min(100, tierPct)) / 100.0;
            int good = (int)Math.Round(r[1] * t), hot = (int)Math.Round(r[2] * t), jack = (int)Math.Round(r[3] * t);
            return new[] { 10000 - r[4] - good - hot - jack, good, hot, jack, r[4] };
        }

        private static int[] TierChancesValue(int alert, int luckPct, bool jackpotAllowed, RulesConfig c, string siteId, int playerLuck, int valuePct)
        {
            int[] r = TierChancesBase(alert, luckPct, jackpotAllowed, c, siteId, playerLuck);
            if (valuePct == 100) return r;
            double m = Math.Max(0, valuePct) / 100.0;
            int good = (int)Math.Round(r[1] * m), hot = (int)Math.Round(r[2] * m), jack = (int)Math.Round(r[3] * m), junk = r[4];
            int room = Math.Max(0, 10000 - junk);
            int up = good + hot + jack;
            if (up > room)
            {

                int g = (int)((long)good * room / up), h = (int)((long)hot * room / up), j = (int)((long)jack * room / up);
                g += room - g - h - j;
                good = g; hot = h; jack = j;
            }
            return new[] { room - good - hot - jack, good, hot, jack, junk };
        }

        private static int[] TierChancesBase(int alert, int luckPct, bool jackpotAllowed, RulesConfig c, string siteId, int playerLuck)
        {
            int[] basis = c.TierBasis(siteId);
            double alertMul = 1;
            for (int i = 0; i < alert; i++) alertMul = alertMul * c.LootAlertRarePct / 100.0;
            double fortune = Luck.LootMulPct(playerLuck, c) / 100.0;
            int good = basis[1];
            int hot = (int)Math.Round(basis[2] * (luckPct / 100.0) * alertMul * fortune);
            int jack = jackpotAllowed ? (int)Math.Round(basis[3] * alertMul * fortune) : 0;
            SiteLootTable t = For(siteId);
            int junk = t != null && t.JunkTotal > 0 ? c.LootJunk(siteId) : 0;
            int common = 10000 - junk - good - hot - jack;
            if (common < 0) common = 0;
            return new[] { common, good, hot, jack, junk };
        }





        public static SiteLootTable ForRun(string goods, int points, RulesConfig c)
        {
            SiteLootTable t = For(goods);
            if (t == null || points <= 0) return t;
            return Challenge.TableFor(goods, points >= c.ChallengeOddityFromPoints, c) ?? t;
        }







        private static string PickFor(SiteLootTable t, LootTier tier, Rng rng, LootTrip trip, Dictionary<string, int> box, RulesConfig c)
        {
            IList<KeyValuePair<string, int>> list = t.Tier(tier);
            if (list.Count == 0) return null;
            var w = new int[list.Count];
            bool touched = false;
            int total = 0;
            for (int i = 0; i < list.Count; i++)
            {
                string key = list[i].Key;
                int v = list[i].Value * RepeatScale, n, had;
                if (!RepeatExempt.Contains(key) && trip.Seen.TryGetValue(key, out n))
                    for (int k = 0; k < n && v > 0; k++) v = v * Math.Max(0, c.LootRepeatPct) / 100;
                if (c.LootBoxSameMax > 0 && box != null && box.TryGetValue(key, out had) && had >= c.LootBoxSameMax) v = 0;
                if (!OwnGuns.Allowed(key, c)) v = 0;
                if (v != list[i].Value * RepeatScale) touched = true;
                w[i] = v;
                total += v;
            }
            if (!touched || total <= 0) return t.Pick(tier, rng);
            int x = rng.Next(total);
            for (int i = 0; i < list.Count; i++)
            {
                x -= w[i];
                if (x < 0) return list[i].Key;
            }
            return list[list.Count - 1].Key;
        }





        public static List<KeyValuePair<string, string>> LuckSwap(List<BoxItem> box, SiteLootTable t, Rng rng, LootTrip trip, RulesConfig c)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.HiveLuckSwap.Before(box, ref t);
#endif
            var done = new List<KeyValuePair<string, string>>();
            if (box == null || t == null) return done;
            if (trip == null) trip = new LootTrip();
            var inBox = new Dictionary<string, int>();
            foreach (BoxItem b in box) { int n; inBox.TryGetValue(b.Id, out n); inBox[b.Id] = n + 1; }
            foreach (BoxItem b in box)
            {
                if (b.Tier != (int)LootTier.Common || b.Foreign || b.Filler || b.Kept != null || b.ChallengeKind == 1) continue;
                if (t.IsJunk(b.Id) || t.TierOf(b.Id) != (int)LootTier.Common) continue;
                if (!rng.Percent(c.LuxurySwapPct)) continue;
                string id = PickFor(t, LootTier.Good, rng, trip, inBox, c);
                if (id == null) continue;
                { int n; inBox.TryGetValue(id, out n); inBox[id] = n + 1; }
                { int n; trip.Seen.TryGetValue(id, out n); trip.Seen[id] = n + 1; }
                string put = Resolve(id, rng);
                done.Add(new KeyValuePair<string, string>(b.Id, put));
                b.Id = put; b.Tier = (int)LootTier.Good; b.Units = 0; b.Condition = 0; b.Purity = 0;
            }
            return done;
        }


        internal const int RepeatScale = 1024;










        public static List<string> Roll(SiteLootTable t, int count, int alert, LootTrip trip, bool coreTarget, Rng rng, RulesConfig c, List<bool> filler = null, IEnumerable<string> inBox = null,
            int hotItems = -1, int tierPct = 100)
        {
            var got = new List<string>();
            if (t == null) return got;
            if (trip == null) trip = new LootTrip();
            if (hotItems < 0) hotItems = coreTarget ? c.CoreHotItems(t.Id) : 0;
            trip.Searched++;
            var box = new Dictionary<string, int>();
            if (inBox != null) foreach (string s in inBox) if (s != null) { int h; box.TryGetValue(s, out h); box[s] = h + 1; }
            int fillers = 0;
            for (int i = 0; i < count; i++)
            {
                LootTier tier;
                bool pity = false;
                if (coreTarget && trip.Guarantee && !trip.SawHot && t.TierTotal(LootTier.Hot) > 0)
                {
                    tier = LootTier.Hot;
                    trip.GuaranteeUsed = true;
                    pity = true;
                }
                else
                {
                    int[] ch = TierChances(alert, trip.LuckPct, trip.Jackpots < c.LootJackpotPerTrip, c, t.Id, trip.PlayerLuck, trip.ValuePct, tierPct);
                    int x = rng.Next(10000);


                    bool floorHot = i < hotItems && t.TierTotal(LootTier.Hot) > 0;
                    if (x < ch[4] && !floorHot)
                    {
                        string j = t.PickJunk(rng);
                        if (j == null) continue;
                        got.Add(j);
                        if (filler != null) filler.Add(false);
                        continue;
                    }
                    x -= ch[4];
                    int k = 0;
                    while (k < 3 && x >= ch[k]) { x -= ch[k]; k++; }
                    tier = (LootTier)k;

                    while (tier > LootTier.Common && t.TierTotal(tier) <= 0) tier--;

                    while (tier < LootTier.Jackpot && t.TierTotal(tier) <= 0) tier++;

                    if (i < hotItems && tier < LootTier.Hot && t.TierTotal(LootTier.Hot) > 0) tier = LootTier.Hot;
                }
                string id = PickFor(t, tier, rng, trip, box, c);
                if (id == null) continue;
                if (tier >= LootTier.Hot) trip.SawHot = true;
                if (tier == LootTier.Jackpot) trip.Jackpots++;
                { int n; trip.Seen.TryGetValue(id, out n); trip.Seen[id] = n + 1; }


                string put = pity ? id : Cheaper(t, tier, id, alert, rng, c, box);
                { int n; box.TryGetValue(put, out n); box[put] = n + 1; }


                if (put != id) fillers++;
                got.Add(Resolve(put, rng));
                if (filler != null) filler.Add(false);
            }
            for (int i = 0; i < fillers; i++)
            {
                got.Add(JunkId);
                if (filler != null) filler.Add(true);
            }
            return got;
        }
    }
}
