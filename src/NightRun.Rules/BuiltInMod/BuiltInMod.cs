using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{




    public static class BuiltInMod
    {
        private const string Source = "nightrun";

        public static void Register(Func<string, object> lookup)
        {
            var gun = (Action<string, Dictionary<string, object>>)lookup("register_gun");
            var withConfig = (Action<string, Action<Func<string, object>, Action<string, Dictionary<string, object>>>>)lookup("register_with_config");
            OwnFireModes.Register(Source, (Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>)lookup("register_fire_mode"));
            OtherModsGuns.Register(gun);
            OwnTurret.Register(Source, lookup);
            OwnMarks.Register((Action<string, string, Dictionary<string, object>>)lookup("register_mark"), Source);
            OwnRatPack.Register(Source, "nightrun.ratpack", lookup);
            OwnRatTraits.Register(Source, lookup);
            VeteranTargets.Register(Source, lookup);
            OwnAffixes.Register(Source, lookup);
            OwnSlotItems.Register(Source, lookup);
            OwnTonight.Register(Source, lookup);
            OwnChallenges.Register(Source, lookup);
            var site = (Action<string, Dictionary<string, object>>)lookup("register_site");
            OwnRatSite.Register(site);
            OwnCampSite.Register(site);
            OwnDenSite.Register(site);
            OwnCartelSite.Register(site);
            OwnUpperSite.Register(site);
            OwnCamp.Register(Source, lookup);
            OwnPonders.Register(Source, lookup);
            OwnMotions.Register(Source, lookup);
            OwnBodies.Register(Source, lookup);
            OwnBeasts.Register(Source, lookup);
            OwnLooks.Register(Source, lookup);
            OwnSolids.Register(Source, lookup);
            withConfig(Source, OwnGunRows.Register);
        }


        internal static Dictionary<string, object> Row(params object[] pairs)
        {
            var d = new Dictionary<string, object> { { "source", Source }, { "show_source", false } };
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }
    }





    internal static class OwnGunRows
    {
        public static void Register(Func<string, object> config, Action<string, Dictionary<string, object>> gun)
        {


            object low = config("GunLowTierDamagePct");
            Vanilla(gun, low, "printed_gun", "liberator", 22, new[] { 15, 15, 55, 15, 40, 5 });
            Vanilla(gun, null, "handmade_pistol", "nestfire", 22, new[] { 20, 30, 65, 30, 50, 15 });
            Vanilla(gun, low, "heavy_handmade_pistol", "ironcraft", 10, new[] { 30, 40, 30, 34, 40, 30 });
            Vanilla(gun, null, "glock_receiver", "sentinel", 10, new[] { 30, 45, 35, 42, 50, 40 });
            Vanilla(gun, null, "smg", "peacemaker", 10, new[] { 65, 50, 25, 65, 60, 55 });
            Vanilla(gun, null, "shotgun", "rampart", 12, new[] { 85, 50, 30, 75, 45, 75 });
            Vanilla(gun, null, "revolver", "lancewell", 45, new[] { 36, 52, 38, 50, 55, 50 }, "Rail");
            Vanilla(gun, low, "double_barrel_shotgun", "double_barrel", 12, new[] { 28, 20, 0, 60, 0, 35 }, "Stock", "Rail", "Under", "Special");
            Vanilla(gun, low, "decker_smg", "decker", 10, new[] { 60, 45, 18, 40, 50, 40 }, "Rail", "Barrel", "Magazine", "Under", "Special");
            Vanilla(gun, null, "stinger_smg", "stinger", 22, new[] { 30, 35, 55, 36, 48, 32 }, "Rail", "Barrel", "Magazine", "Under", "Special");


            object on = config("OwnGuns");
            bool own = on is bool && (bool)on;
            string mg = own ? "all" : "none", longGun = own ? "cartel_mercs" : "none";
            gun("nightrun.gun_meridian_rifle", BuiltInMod.Row("gun_class", "rifle", "magazine", 15, "enemy_pool", longGun, "name_key", "nightrun.item.meridian_rifle_name",
                "pool_base", Meridian(new[] { 50, 60, 35, 75, 55, 85 }, "laser", "laser2", "laser_toy", "grip", "grip_express", "gl")));
            gun("nightrun.gun_meridian_sniper", BuiltInMod.Row("gun_class", "sniper", "magazine", 5, "enemy_pool", longGun, "name_key", "nightrun.item.meridian_sniper_name",
                "pool_base", Meridian(new[] { 85, 85, 30, 75, 45, 80 }, "laser", "laser2", "laser_toy", "bipod", "grip", "grip_express")));
            gun("nightrun.gun_meridian_mg", BuiltInMod.Row("gun_class", "mg", "magazine", 30, "enemy_pool", mg, "name_key", "nightrun.item.meridian_mg_name",
                "pool_base", Meridian(new[] { 100, 45, 30, 70, 40, 75 }, "bipod", "grip", "grip_express", "laser", "laser2", "laser_toy")));


            gun("nightrun.divvy_pistol", BuiltInMod.Row("enemy_pool", "none", "name_key", "nightrun.item.divvy_name"));

            foreach (string id in new[] { "nightrun.dev_rifle", "nightrun.dev_sniper", "nightrun.dev_mg" }) gun(id, BuiltInMod.Row("enemy_pool", "none"));
        }

        private static void Vanilla(Action<string, Dictionary<string, object>> gun, object damagePct, string id, string name, int caliber, int[] stats, params string[] slots)
        {
            var b = new Dictionary<string, object> { { "caliber", caliber }, { "stats", stats } };
            if (slots.Length > 0) b["slots"] = slots;
            Dictionary<string, object> row = BuiltInMod.Row("pool_base", b, "name_key", "nightrun.battle.weapon_" + name);
            if (damagePct is int && (int)damagePct != 100) { row["damage_pct"] = damagePct; row["damage_pct_shells"] = false; }
            gun(id, row);
        }


        private static Dictionary<string, object> Meridian(int[] stats, params string[] under)
        {
            var parts = new List<string> { "rds", "rds_makeshift", "scope_variable", "scope_compact", "sight_ar_reflex", "silencer", "silencer2", "silencer_makeshift", "compensator" };
            parts.AddRange(under);
            parts.AddRange(new[] { "internal_springs", "internal_springs_improved", "trigger_group", "match_barrel", "ammo_display", "grip_gel", "stock", "short_stock" });
            return new Dictionary<string, object> { { "caliber", 762 }, { "stats", stats }, { "slots", new[] { "Stock", "Rail", "Barrel", "Under", "Special" } }, { "parts", parts.ToArray() } };
        }
    }








    internal static class OtherModsGuns
    {
        private static readonly Dictionary<string, int> Magazines = new Dictionary<string, int>
        {



            { "gsx_lancet", 20 }, { "gsx_five_seven", 20 }, { "gsx_bastion", 15 },
        };

        public static void Register(Action<string, Dictionary<string, object>> reg)
        {

            Class(reg, "pistol", false, "gse_w003 gse_w004 gse_w011 gse_w016 gse_w023 gse_w031 gse_w033 gse_w037 gse_w041 gse_w046 gse_w050 gse_w058 gse_w068 gse_w076 gse_w077 gse_w083 gse_w088 gse_w094 gse_w095 gse_w102 gse_w107 gse_w115 gse_w120 gse_w125 gse_w129 gse_w130 gse_w135 gse_w137");
            Class(reg, "smg", true, "gse_w034");
            Class(reg, "smg", false, "gse_w005 gse_w015 gse_w025 gse_w026 gse_w027 gse_w055 gse_w059 gse_w065 gse_w066 gse_w067 gse_w074 gse_w082 gse_w098 gse_w114 gse_w121");
            Class(reg, "rifle", false, "gse_w002 gse_w012 gse_w013 gse_w018 gse_w022 gse_w030 gse_w032 gse_w036 gse_w038 gse_w040 gse_w048 gse_w049 gse_w051 gse_w056 gse_w060 gse_w061 gse_w063 gse_w070 gse_w071 gse_w075 gse_w079 gse_w080 gse_w081 gse_w084 gse_w087 gse_w089 gse_w090 gse_w092 gse_w096 gse_w101 gse_w103 gse_w104 gse_w109 gse_w110 gse_w111 gse_w113 gse_w116 gse_w117 gse_w123 gse_w138 gse_w139 gse_w141");
            Class(reg, "sniper", false, "gse_w001 gse_w007 gse_w017 gse_w028 gse_w042 gse_w097 gse_w099 gse_w105 gse_w108 gse_w124 gse_w126 gse_w127 gse_w131");
            Class(reg, "mg", false, "gse_w047 gse_w052 gse_w053 gse_w054 gse_w064 gse_w091 gse_w133");

            Class(reg, "pistol", false, "gse_w902 gse_w903");
            Class(reg, "smg", false, "gse_w901");

            Class(reg, "pistol", false, "lin_l9");
            Class(reg, "rifle", false, "testgun");

            Class(reg, "pistol", false, "marconi_deringer marconi_pistol");
            Class(reg, "rifle", false, "marconi_mk1 marconi_mk2");

            Class(reg, "pistol", false, "c81_pistol");
            Class(reg, "rifle", false, "c81_rifle");
            Class(reg, "sniper", false, "c81_sniper");

            Class(reg, "pistol", false, "gsx_five_seven gsx_fries gsx_gilded_pistol gsx_hand_cannon gsx_ll_pistol gsx_malorian gsx_pipe_gun gsx_pocket_pistol gsx_snub_revolver");
            Class(reg, "smg", true, "gsx_service_10");
            Class(reg, "smg", false, "gsx_carbine gsx_compact_smg");
            Class(reg, "rifle", false, "gsx_bastion");
            Class(reg, "sniper", false, "gsx_lancet");

            Class(reg, "rifle", false, "vge_boundary vge_cordon vge_escort vge_hush");
            Class(reg, "sniper", false, "vge_breakbranch vge_lineguard");
            Class(reg, "mg", false, "vge_watchtower");

            Class(reg, "pistol", false, "mf_gun_deagle mf_gun_fn57 mf_gun_m1911 mf_gun_usp");
            Class(reg, "smg", true, "mf_gun_g18");
            Class(reg, "smg", false, "mf_gun_mp5 mf_gun_mp7 mf_gun_mp9 mf_gun_p90 mf_gun_pp19 mf_gun_ump mf_gun_uzi");
            Class(reg, "rifle", false, "mf_gun_ak12 mf_gun_ak15 mf_gun_akm mf_gun_fal mf_gun_hk416 mf_gun_m4a1 mf_gun_qbz191 mf_gun_qbz95");
            Class(reg, "sniper", false, "mf_gun_mk14");

            Class(reg, "pistol", false, "dsg_boss_goldtt dsg_extra_g17 dsg_extra_m1911 dsg_gun_09");
            Class(reg, "smg", false, "dsg_extra_mp7 dsg_extra_p90 dsg_extra_pp19 dsg_extra_sr2 dsg_gun_03 dsg_gun_11 dsg_gun_12");
            Class(reg, "rifle", false, "dsg_boss_ash12 dsg_boss_partisan_ak dsg_extra_ak12 dsg_extra_aug dsg_extra_g36 dsg_extra_scarh dsg_extra_scarl dsg_gun_02 dsg_gun_04 dsg_gun_06 dsg_gun_07 dsg_gun_08 dsg_gun_10 dsg_gun_14 dsg_gun_15 dsg_gun_17 dsg_gun_18 dsg_gun_22 dsg_gun_23");
            Class(reg, "sniper", false, "dsg_boss_shturman_svd dsg_boss_zryachiy_svd dsg_extra_mosin dsg_extra_t5000 dsg_gun_13 dsg_gun_16 dsg_gun_19 dsg_gun_20 dsg_gun_21 dsg_gun_24");
            Class(reg, "mg", false, "dsg_boss_kaban_pkp dsg_boss_pkm dsg_gun_25");

            Class(reg, "pistol", false, "tg_deagle_l5 tg_glock17 tg_m9a3 tg_mp443 tg_pm tg_rhino200 tg_rhino50 tg_rsh12 tg_usp45");
            Class(reg, "smg", false, "tg_mp7a1 tg_mp7a2 tg_mp9 tg_mp9n tg_ump45");
            Class(reg, "rifle", false, "tg_adar215 tg_ak74");

            Class(reg, "pistol", false, "bma_bulldog45 bma_pipe_pistol bma_ps57 bma_viper9");
            Class(reg, "smg", true, "bma_mp9");
            Class(reg, "smg", false, "bma_umc45 bma_zip_smg");
            Class(reg, "rifle", false, "bma_akr bma_m4c");
            Class(reg, "sniper", false, "bma_dmr");

            Class(reg, "pistol", false, "gw_gun_colt_1851 gw_gun_colt_saa gw_gun_deagle gw_gun_hand_cannon gw_gun_m1911 gw_gun_naval_pistol gw_gun_thunder gw_gun_type92 gw_gun_wheellock");
            Class(reg, "smg", true, "gw_gun_g18");
            Class(reg, "smg", false, "gw_gun_9a91 gw_gun_evo3 gw_gun_tac9 gw_gun_ump45 gw_gun_uzi");
            Class(reg, "rifle", false, "gw_gun_ak103 gw_gun_ak105 gw_gun_ak12 gw_gun_ak74 gw_gun_ar15 gw_gun_asval gw_gun_aug gw_gun_baker gw_gun_bfg9000 gw_gun_brown_bess gw_gun_charleville gw_gun_dreyse gw_gun_fal gw_gun_famas gw_gun_g3a3 gw_gun_hall_1819 gw_gun_hk416 gw_gun_m16a1 gw_gun_m16a4 gw_gun_m4a1 gw_gun_matchlock gw_gun_mdr gw_gun_mississippi_1841 gw_gun_ots14 gw_gun_tavor21 gw_gun_winchester1873");
            Class(reg, "sniper", false, "gw_gun_hk417 gw_gun_m110 gw_gun_m200 gw_gun_m700 gw_gun_psg1 gw_gun_vss gw_gun_wa2000");
            Class(reg, "mg", false, "gw_gun_rpk16");
        }

        private static void Class(Action<string, Dictionary<string, object>> reg, string mark, bool oneHand, string ids)
        {
            foreach (string id in ids.Split(' '))
            {
                Dictionary<string, object> row = BuiltInMod.Row("layer", "fallback", "gun_class", mark);
                int n;
                if (oneHand) row["one_hand"] = true;
                if (Magazines.TryGetValue(id, out n)) row["magazine"] = n;
                reg(id, row);
            }
        }
    }
}
