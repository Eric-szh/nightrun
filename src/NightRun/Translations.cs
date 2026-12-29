using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class Translations
    {
        public static string Lookup(string key, object[] args)
        {
            if (!GameText.Check(key)) return key;

            int colon = key.IndexOf(':');
            if (colon > 0) return GameText.OfMod(key.Substring(0, colon), key.Substring(colon + 1), args);
            string code = null;
            try { code = GameText.Code(); } catch (Exception) { }
            if (!Foreign(code)) return Own(key, args);
            return Loc.FromTranslation(key, args, k => Find(code, k), VanillaOrOwn);
        }





        private static readonly Dictionary<string, string> VanillaNames = new Dictionary<string, string>
        {
            { "nightrun.term.item_basic_bandage", "item_bandage_name" },
            { "nightrun.term.item_hemo_bandage", "item_hemostatic_bandage_name" },
            { "nightrun.term.item_ointment_bandage", "item_topical_bandage_name" },
            { "nightrun.term.item_smelling_salts", "item_smelling_salt_name" },
            { "nightrun.term.item_blood_bag", "item_blood_bag_name" },
            { "nightrun.term.item_caffeine", "item_caffeine_pill_name" },
            { "nightrun.term.item_rubbing_alcohol", "item_rubbing_alcohol_name" },
            { "nightrun.term.item_salve", "item_salve_name" },
            { "nightrun.term.item_surgery_kit", "item_surgery_tool_name" },
            { "nightrun.term.item_flashbang", "item_flashbang_grenade_name" },
            { "nightrun.term.item_smoke", "item_smoke_grenade_name" },
            { "nightrun.term.item_phagimycin", "item_phagimycin_pill_name" },
            { "nightrun.term.item_red_beer", "item_red_beer_name" },
            { "nightrun.term.item_nudka", "item_nudka_name" },
            { "nightrun.term.item_energy_drink", "item_energy_drink_name" },
            { "nightrun.term.item_cigarettes", "item_packet_red_cigarette_name" },
            { "nightrun.term.item_dream_dust", "item_dream_dust_name" },
            { "nightrun.term.item_oxymo", "item_pink_injector_name" },
            { "nightrun.term.item_fanta_pill", "item_fanta_pill_name" },
            { "nightrun.term.item_nomore", "item_pink_alt_injector_name" },
            { "nightrun.term.item_zerochew", "item_zerochew_name" },
            { "nightrun.term.item_skin_graft", "item_tilapia_skin_graft_name" },
            { "nightrun.term.item_medical_roe", "item_graft_tilapia_roe_name" },
            { "nightrun.term.item_common_medical", "item_common_medical_name" },
            { "nightrun.term.item_restricted_medical", "item_restricted_medical_name" },
            { "nightrun.term.tool_crowbar", "item_crowbar_name" },
            { "nightrun.term.tool_wire_cutter", "item_wire_cutter_name" },
            { "nightrun.term.tool_welder", "item_welder_name" },
            { "nightrun.item.grenade25_name", "item_grenade_ammo_name" },
            { "nightrun.item.armor_lining_name", "item_armor_lining_name" },
            { "nightrun.run.light_flashlight", "item_flashlight_name" },
            { "nightrun.battle.tool_wire", "item_wire_name" },
            { "nightrun.battle.tool_crowbar", "item_crowbar_name" },
            { "nightrun.battle.weapon_nestfire", "item_handmade_pistol_name" },
            { "nightrun.battle.weapon_ironcraft", "item_heavy_handmade_pistol_name" },
            { "nightrun.battle.weapon_liberator", "item_printed_gun_name" },
            { "nightrun.battle.weapon_sentinel", "item_glock_receiver_name" },
            { "nightrun.battle.weapon_peacemaker", "item_smg_name" },
            { "nightrun.battle.weapon_rampart", "item_shotgun_name" },
            { "nightrun.battle.weapon_lancewell", "item_revolver_name" },
            { "nightrun.battle.weapon_double_barrel", "item_double_barrel_shotgun_name" },
            { "nightrun.battle.weapon_decker", "item_decker_smg_name" },
            { "nightrun.battle.weapon_stinger", "item_stinger_smg_name" },
            { "nightrun.battle.weapon_pipe", "item_pipe_weapon_name" },
            { "nightrun.battle.weapon_cleaver", "item_kitchen_cleaver_name" },
            { "nightrun.battle.crate_evidence", "item_evidence_box_name" },
            { "nightrun.battle.crate_medical", "item_med_box_name" },
            { "nightrun.battle.crate_engineering", "item_eng_box_name" },
            { "nightrun.battle.crate_security", "item_sec_box_name" },
            { "nightrun.battle.crate_service", "item_service_box_name" },
            { "nightrun.cartel.machine_heating_plate", "item_heating_plate_name" },
            { "nightrun.cartel.machine_evaporator", "item_evaporator_name" },
            { "nightrun.cartel.machine_chem_finisher", "item_chem_finisher_name" },
            { "nightrun.term.item_blue_blood", "item_blue_blood_bag_name" },
            { "nightrun.term.item_immunivax", "item_large_purple_injector_name" },
            { "nightrun.term.item_naloxone", "item_pure_white_injector_name" },
            { "nightrun.keycard.0", "item_cmd_keycard_name" },
            { "nightrun.keycard.1", "item_sec_keycard_name" },
            { "nightrun.keycard.2", "item_med_keycard_name" },
            { "nightrun.keycard.3", "item_eng_keycard_name" },
            { "nightrun.keycard.4", "item_ser_keycard_name" },
            { "nightrun.report.zap_base", "item_tazer_name" },
        };

        private static string VanillaOrOwn(string key, object[] args)
        {
            string vanilla;

            if (!VanillaNames.TryGetValue(key, out vanilla)) return Own(key, args);
            return GameText.OrDefault("Item", vanilla, null) ?? Own(key, args);
        }


        private static bool Foreign(string code)
        {
            return !string.IsNullOrEmpty(code) && code != "en" && !code.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        private static string Own(string key, object[] args)
        {
            return GameText.Own(key, args);
        }

        private static IEnumerable<KeyValuePair<string, Dictionary<string, string>>> Tables(string code)
        {
            List<LoadedMod> mods = ModLoader.Mods;
            if (mods == null) yield break;
            foreach (LoadedMod m in mods)
            {
                if (m == null || !m.IsEnabled || m.Manifest == null || m.Manifest.ID == NightRunMod.Id || m.Localization == null) continue;
                Dictionary<string, string> table;
                if (m.Localization.TryGetValue(code, out table) && table != null)
                    yield return new KeyValuePair<string, Dictionary<string, string>>(m.Manifest.ID, table);
            }
        }

        private static string Find(string code, string key)
        {
            foreach (var t in Tables(code))
            {
                string v;
                if (t.Value.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
            }
            return null;
        }


        public static void LogSources()
        {
            string code = GameText.Code();
            if (!Foreign(code)) return;
            int mods = 0;
            foreach (var t in Tables(code))
            {
                int n = 0;
                foreach (string k in t.Value.Keys) if (k.StartsWith("nightrun.", StringComparison.Ordinal)) n++;
                if (n == 0) continue;
                mods++;
                ProbeLog.Line("[翻译] 语言 " + code + "：mod " + t.Key + " 给了 " + n + " 句长夜的字");
            }
            if (mods == 0) ProbeLog.Line("[翻译] 语言 " + code + "：没有翻译 mod，显示英文");
        }
    }
}
