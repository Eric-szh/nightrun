using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public enum LootTier { Common = 0, Good = 1, Hot = 2, Jackpot = 3 }








    public sealed class SiteLootTable
    {
        public readonly string Id;

        private readonly List<KeyValuePair<string, int>>[] _tiers = new List<KeyValuePair<string, int>>[4];
        private readonly List<KeyValuePair<string, int>> _junk = new List<KeyValuePair<string, int>>();
        private readonly int[] _totals = new int[4];
        private readonly int _junkTotal;
        private readonly View _all;
        private View _view;

        private sealed class View
        {
            public HashSet<string> Gone;
            public List<KeyValuePair<string, int>>[] Tiers;
            public List<KeyValuePair<string, int>> Junk;
            public int[] Totals;
            public int JunkTotal;
        }

        private View V
        {
            get
            {
                HashSet<string> gone = LootGone.Now;
                if (gone.Count == 0) return _all;
                View v = _view;
                if (v != null && v.Gone == gone) return v;
                Predicate<KeyValuePair<string, int>> here = e => !gone.Contains(e.Key);
                v = new View { Gone = gone, Tiers = Array.ConvertAll(_tiers, l => l.FindAll(here)), Junk = _junk.FindAll(here), Totals = new int[4] };
                for (int k = 0; k < 4; k++) foreach (KeyValuePair<string, int> e in v.Tiers[k]) v.Totals[k] += e.Value;
                foreach (KeyValuePair<string, int> e in v.Junk) v.JunkTotal += e.Value;
                _view = v;
                return v;
            }
        }


        internal bool Wiped(LootTier t) { return _all.Totals[(int)t] > 0 && V.Totals[(int)t] <= 0; }


        public bool Lists(string itemId) { foreach (string id in AllIds()) if (id == itemId) return true; return false; }


        internal IEnumerable<string> AllIds()
        {
            foreach (List<KeyValuePair<string, int>> t in _tiers) foreach (KeyValuePair<string, int> e in t) yield return e.Key;
            foreach (KeyValuePair<string, int> e in _junk) yield return e.Key;
        }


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
            _all = new View { Tiers = _tiers, Junk = _junk, Totals = _totals, JunkTotal = _junkTotal };
        }

        public IList<KeyValuePair<string, int>> Tier(LootTier t) { return V.Tiers[(int)t]; }
        public int TierTotal(LootTier t) { return V.Totals[(int)t]; }

        public IList<KeyValuePair<string, int>> Junk { get { return V.Junk; } }
        public int JunkTotal { get { return V.JunkTotal; } }


        public bool IsJunk(string itemId)
        {
            foreach (KeyValuePair<string, int> e in V.Junk) if (e.Key == itemId) return true;
            return false;
        }


        public string PickJunk(Rng rng)
        {
            View v = V;
            if (v.JunkTotal <= 0) return null;
            int x = rng.Next(v.JunkTotal);
            foreach (KeyValuePair<string, int> e in v.Junk)
            {
                x -= e.Value;
                if (x < 0) return e.Key;
            }
            return v.Junk[v.Junk.Count - 1].Key;
        }


        public int TierOf(string itemId)
        {
            View v = V;
            for (int k = 0; k < 4; k++)
                foreach (KeyValuePair<string, int> e in v.Tiers[k]) if (e.Key == itemId) return k;
            foreach (KeyValuePair<string, string[]> g in SiteLoot.Groups)
                if (Array.IndexOf(g.Value, itemId) >= 0) return TierOf(g.Key);
            return -1;
        }


        public string Pick(LootTier t, Rng rng)
        {
            int k = (int)t;
            View v = V;
            if (v.Totals[k] <= 0) return null;
            int x = rng.Next(v.Totals[k]);
            foreach (KeyValuePair<string, int> e in v.Tiers[k])
            {
                x -= e.Value;
                if (x < 0) return e.Key;
            }
            return v.Tiers[k][v.Tiers[k].Count - 1].Key;
        }





        public List<KeyValuePair<string, float>> Flat(RulesConfig c)
        {
            var list = new List<KeyValuePair<string, float>>();
            int[] ch = SiteLoot.TierChances(0, 100, true, c, Id);
            View v = V;
            for (int k = 0; k < 4; k++)
                foreach (KeyValuePair<string, int> e in v.Tiers[k])
                    list.Add(new KeyValuePair<string, float>(e.Key, Math.Max(1f, (float)ch[k] * e.Value / Math.Max(1, v.Totals[k]))));
            foreach (KeyValuePair<string, int> e in v.Junk)
                list.Add(new KeyValuePair<string, float>(e.Key, Math.Max(1f, (float)ch[4] * e.Value / Math.Max(1, v.JunkTotal))));
            return list;
        }
    }


    public sealed class LootTrip
    {

        public bool Guarantee;

        public int LuckPct = 100;

        public bool SawHot;

        public bool PlannedHot;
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





    public static partial class RestSupplies
    {
        public static readonly string[] Bandages = { "bandage_item", "hemostatic_bandage_item", "topical_bandage_item" };
    }


    public static partial class SiteLoot
    {

        public static readonly string[] CartonAmmoPool =
        {
            "small_pistol_ammo", "small_pistol_ammo", "heavy_pistol_ammo", "heavy_pistol_ammo", "nightrun.ammo_762", "nightrun.ammo_762",
            "nightrun.ammo_45", "nightrun.ammo_45", "shotgun_ammo", "shotgun_ammo", "heavy_pistol_ammo_p", "nightrun.ammo_762_p", "shotgun_ammo_p"
        };





        public const string TabletBox = "full_water_purification_tablet_box";






        public const string WaterBottle = "nightrun.water_bottle";





        public const string CassetteFull = "nightrun.cassette", CassetteWorn = "nightrun.cassette_l", CassetteBroken = "nightrun.cassette_d";





        public const string Grenade25Loot = "nightrun.loot_grenade_25";





        public const string UsedCasingLoot = "nightrun.loot_used_casing";


        public static Dictionary<string, SiteLootTable> ThemedTables
        {
            get
            {
                var all = new Dictionary<string, SiteLootTable>();
                foreach (KeyValuePair<string, ThemeLoot> g in Sites.Themes.Goods) all[g.Key] = g.Value.Table;
                return all;
            }
        }

        public static readonly Dictionary<string, string[]> Groups = new Dictionary<string, string[]>
        {
            { CassetteFull, BuildCassettes("") }, { CassetteWorn, BuildCassettes("l") }, { CassetteBroken, BuildCassettes("d") },
            { Grenade25Loot, Weighted(Abilities.GrenadeAmmo, 6, Abilities.GrenadeAmmoP, 2, Abilities.GrenadeAmmoNl, 2, Abilities.GrenadeAmmoS, 1) },
        };


        private static readonly Dictionary<string, string> GroupOf = Members();

        private static Dictionary<string, string> Members()
        {
            var of = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string[]> g in Groups) foreach (string id in g.Value) of[id] = g.Key;
            return of;
        }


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
            g = LootGone.Keep(g);
            if (g.Length == 0) return id;
            return g[rng.Next(g.Length)];
        }





        public static readonly HashSet<string> RepeatExempt = new HashSet<string>
        {
            WaterBottle, "water_ration_small",
            "cup_noodle", "galaxy_blend", "processed_meat", "nutrifruit", "energy_drink", "zerochew",
            "bandage_item", "hemostatic_bandage_item", "topical_bandage_item",
        };


        public static Dictionary<string, SiteLootTable> Tables
        {
            get
            {

                var all = new Dictionary<string, SiteLootTable>();
                foreach (SiteDef s in Sites.All) if (s.Loot.Table != null) all[s.Id] = s.Loot.Table;
                return all;
            }
        }


        public static List<SiteLootTable> Every()
        {
            var all = new List<SiteLootTable>(Tables.Values);
            foreach (SiteDef s in Sites.All) foreach (SiteZone z in s.Zones) if (z.Table != null) all.Add(z.Table);
            all.AddRange(ThemedTables.Values);
            return all;
        }






        public static readonly Dictionary<string, int> Prices = WithAmmo(new Dictionary<string, int>
        {
            { "scrap_metal", 10 }, { "junk", 3 }, { MeleeMods.BlackPaintId, MeleeMods.BlackPaintPrice }, { MeleeMods.QuickSheathId, MeleeMods.QuickSheathPrice },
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
            { "red_beer", 18 }, { "ser_keycard", 40 },
            { OwnGuns.Rifle, 320 }, { OwnGuns.Sniper, 360 }, { OwnGuns.Mg, 320 }, { OwnMags.Std, 60 }, { OwnMags.High, 80 }, { OwnMags.Ext, 100 }, { OwnMags.Drum, 120 }, { OwnMags.Belt, 150 }, { "med_keycard", 75 }, { "eng_keycard", 75 }, { "sec_keycard", 100 },
            { "pink_injector", 50 }, { "kitchen_cleaver", 65 }, { "combat_knife", 75 }, { "neuroactive_perfume", 150 },
            { "flashbang_grenade", 85 }, { "smoke_grenade", 60 },
            { Abilities.CasingId, 5 },
            { Grenade25Loot, 80 },

            { UsedCasingLoot, 12 },
            { "rat", 0 },
            { "system_capped_neural_core", 250 }, { "stun_baton", 165 }, { "pheromone_perfume", 200 }, { "bottled_water_premium", 325 },
            { "skincare_cream", 500 }, { UpperStorage.AmmoCarton, 240 }, { UpperStorage.SynapsAuto, 700 }, { UpperWine.Aged, 190 }, { UpperWine.Cellar, 400 },

            { "tilapia_skin_graft", 24 }, { "common_medical", 40 }, { "blood_bag", 33 }, { "caffeine_pill", 10 }, { "zerochew", 8 },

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
            { Abilities.HandId, 211 },

            { CassetteFull, 150 }, { CassetteWorn, 70 }, { CassetteBroken, 35 }, { "laser_toy", 18 }, { "black_lamp", 120 }, { "scav_token", 100 }, { "fridge", 100 },
            { "security_alarm", 150 }, { "furnace", 200 }, { "desequencer", 350 }, { "mirage_projector", 400 },
            { Challenge.BrokenAlarm, 95 }, { Challenge.BrokenFurnace, 135 }, { Challenge.BrokenMoistureFarm, 195 },

            { "rds_makeshift", 25 }, { "silencer_makeshift", 15 }, { "mag_22_high", 25 }, { "internal_springs_improved", 20 },
            { "rds", 60 }, { "match_barrel", 75 }, { "pistol_switch", 40 }, { "mag_22_ext", 35 }, { "laser", 50 },
            { "silencer", 55 }, { "compensator", 50 }, { "trigger_group", 50 }, { "mag_10mm_high", 40 }, { "mag_10mm_ext", 50 },
            { "silencer2", 90 }, { "laser2", 100 }, { "ammo_display", 70 }, { "grip_gel", 70 }, { "internal_springs", 40 },

            { "beis_icecream", 40 }, { "glock_receiver", 200 }, { "machine_bay", 300 }, { "machine_bay_ext", 1200 },
            { "mag_10mm_smg_high", 70 }, { "module_extractor_advanced", 350 }, { "phagimycin_pill", 25 }, { "printer", 350 }, { "processed_cheese", 20 },
            { "self_refilling_neuroactive_perfume", 1000 }, { "storage_bay", 300 }, { "storage_bay_chem", 400 }, { "storage_bay_gun", 400 },
            { "storage_bay_large", 850 }, { "stun_gun", 250 }, { "system_module_eco", 100 }, { "tazer", 100 },
            { "caviar", 100 }, { "sturgeon_roe", 60 }, { "energy_credit_breeder", 150 }, { "energy_credit_ext", 60 }, { "ammo_press", 400 },
            { "scope_variable", 150 }, { "sight_ar_reflex", 120 },
        });


        private static Dictionary<string, int> WithAmmo(Dictionary<string, int> prices)
        {
            foreach (KeyValuePair<string, int> e in AmmoDefs.Prices()) prices.Add(e.Key, e.Value);
            foreach (KeyValuePair<string, int> e in TurretLoot.Prices()) prices.Add(e.Key, e.Value);
            return prices;
        }




        public const string ClassMaterial = "nightrun.term.goods_material", ClassHousehold = "nightrun.term.goods_household",
            ClassMedical = "nightrun.term.goods_medical", ClassAmmo = "nightrun.term.goods_ammo", ClassAccessCard = "nightrun.term.goods_access_card",
            ClassChemical = "nightrun.term.goods_chemical", ClassNarcotic = "nightrun.term.goods_narcotic";












        public static Dictionary<string, Dictionary<string, HashSet<string>>> Classes
        {
            get
            {
                var all = new Dictionary<string, Dictionary<string, HashSet<string>>>();
                foreach (SiteDef s in Sites.All) if (s.Loot.Classes.Count > 0) all[s.Id] = s.Loot.Classes;
                return all;
            }
        }


        public static HashSet<string> ClassItems(string siteId, string cls)
        {
            SiteDef site = Sites.ById(siteId) ?? RoomThemes.HomeOf(siteId);
            HashSet<string> s;
            return site != null && cls != null && site.Loot.Classes.TryGetValue(cls, out s) ? s : null;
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
            }

            if (cls != null) foreach (SiteDef s in Sites.All) if (s.Loot.Classes.ContainsKey(cls)) return Loc.T(cls);
            return null;
        }

        private static readonly Dictionary<SiteLootTable, Dictionary<string, SiteLootTable>> _classTables = new Dictionary<SiteLootTable, Dictionary<string, SiteLootTable>>();


        internal static void ForgetClassTables() { lock (_classTables) _classTables.Clear(); }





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


        public static int Price(string id)
        {
            int v;
            string group;
            if (id == null) return -1;
            if (Prices.TryGetValue(id, out v)) return v;
            v = Sites.OtherPrice(id);
            return v < 0 && GroupOf.TryGetValue(id, out group) ? Price(group) : v;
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


        internal static bool NoSwap(string id) { return id == UsedCasingLoot || id == ScrapId; }

        internal static int CapOf(int price, int alert, RulesConfig c) { return price * Math.Max(0, 100 - c.AlertLootCutPercent * alert) / 100; }


        internal static int CheapestCommon(SiteLootTable t, string id, Func<string, bool> skip = null)
        {
            int best = -1;
            foreach (KeyValuePair<string, int> e in t.Tier(LootTier.Common))
            {
                int p = Price(e.Key);
                if (e.Key != id && !NoSwap(e.Key) && p > 0 && (skip == null || !skip(e.Key)) && (best < 0 || p < best)) best = p;
            }
            return best;
        }


        internal static int Find(SiteLootTable t, LootTier tier, string id, int cap, out LootTier at, Func<string, bool> skip = null)
        {
            for (int k = (int)tier; k >= 0; k--)
            {
                int best = -1;
                foreach (KeyValuePair<string, int> e in t.Tier((LootTier)k))
                {
                    int p = Price(e.Key);
                    if (e.Key != id && !NoSwap(e.Key) && p > 0 && p <= cap && p > best && (skip == null || !skip(e.Key))) best = p;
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
            SiteDef site = Sites.ById(siteId);
            if (site != null) return site.Loot.Themed == true ? site.Themes[0].Table : site.Loot.Table;
            ThemeLoot g = RoomThemes.Goods(siteId);
            return g != null ? g.Table : null;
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
            int rest = JackpotFirst(ref jack, room);
            if (good + hot > rest) Fit(rest, ref good, ref hot);
            return new[] { room - good - hot - jack, good, hot, jack, junk };
        }


        private static int JackpotFirst(ref int jack, int room)
        {
            jack = Math.Min(jack, room);
            return room - jack;
        }


        private static void Fit(int room, ref int good, ref int hot)
        {
            hot = (int)((long)hot * room / (good + hot));
            good = room - hot;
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

            int room = 10000 - junk;
            int rest = JackpotFirst(ref jack, room);
            hot = Math.Min(hot, rest);
            good = Math.Min(good, rest - hot);
            return new[] { room - good - hot - jack, good, hot, jack, junk };
        }
    }
}
