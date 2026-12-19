namespace NightRun.Rules
{








    public static class ForeignGunClasses
    {
        public const string PistolMark = "pistol";


        public static string MarkOf(string id)
        {
            if (id == null) return null;
            string m;
            return Table.TryGetValue(id, out m) ? m : null;
        }


        public static bool OneHand(string id)
        {
            return id != null && OneHandIds.Contains(id);
        }






        public static int BuiltInMagazine(string id)
        {
            switch (id)
            {
                case "gsx_lancet": return 20;
                case "gsx_five_seven": return 20;
                case "gsx_bastion": return 15;
                default: return 0;
            }
        }


        private static readonly System.Collections.Generic.HashSet<string> OneHandIds = new System.Collections.Generic.HashSet<string>();
        private static readonly System.Collections.Generic.Dictionary<string, string> Table = Build();

        private static void AddOneHand(string ids)
        {
            foreach (string id in ids.Split(' ')) OneHandIds.Add(id);
        }

        private static System.Collections.Generic.Dictionary<string, string> Build()
        {
            var d = new System.Collections.Generic.Dictionary<string, string>();

            Add(d, "pistol", "gse_w003 gse_w004 gse_w011 gse_w016 gse_w023 gse_w031 gse_w033 gse_w037 gse_w041 gse_w046 gse_w050 gse_w058 gse_w068 gse_w076 gse_w077 gse_w083 gse_w088 gse_w094 gse_w095 gse_w102 gse_w107 gse_w115 gse_w120 gse_w125 gse_w129 gse_w130 gse_w135 gse_w137");
            Add(d, "smg", "gse_w034"); AddOneHand("gse_w034");
            Add(d, "smg", "gse_w005 gse_w015 gse_w025 gse_w026 gse_w027 gse_w055 gse_w059 gse_w065 gse_w066 gse_w067 gse_w074 gse_w082 gse_w098 gse_w114 gse_w121");
            Add(d, "rifle", "gse_w002 gse_w012 gse_w013 gse_w018 gse_w022 gse_w030 gse_w032 gse_w036 gse_w038 gse_w040 gse_w048 gse_w049 gse_w051 gse_w056 gse_w060 gse_w061 gse_w063 gse_w070 gse_w071 gse_w075 gse_w079 gse_w080 gse_w081 gse_w084 gse_w087 gse_w089 gse_w090 gse_w092 gse_w096 gse_w101 gse_w103 gse_w104 gse_w109 gse_w110 gse_w111 gse_w113 gse_w116 gse_w117 gse_w123 gse_w138 gse_w139 gse_w141");
            Add(d, "sniper", "gse_w001 gse_w007 gse_w017 gse_w028 gse_w042 gse_w097 gse_w099 gse_w105 gse_w108 gse_w124 gse_w126 gse_w127 gse_w131");
            Add(d, "mg", "gse_w047 gse_w052 gse_w053 gse_w054 gse_w064 gse_w091 gse_w133");

            Add(d, "pistol", "gse_w902 gse_w903");
            Add(d, "smg", "gse_w901");

            Add(d, "pistol", "lin_l9");
            Add(d, "rifle", "testgun");

            Add(d, "pistol", "marconi_deringer marconi_pistol");
            Add(d, "rifle", "marconi_mk1 marconi_mk2");

            Add(d, "pistol", "c81_pistol");
            Add(d, "rifle", "c81_rifle");
            Add(d, "sniper", "c81_sniper");

            Add(d, "pistol", "gsx_five_seven gsx_fries gsx_gilded_pistol gsx_hand_cannon gsx_ll_pistol gsx_malorian gsx_pipe_gun gsx_pocket_pistol gsx_snub_revolver");
            Add(d, "smg", "gsx_service_10"); AddOneHand("gsx_service_10");
            Add(d, "smg", "gsx_carbine gsx_compact_smg");
            Add(d, "rifle", "gsx_bastion");
            Add(d, "sniper", "gsx_lancet");

            Add(d, "rifle", "vge_boundary vge_cordon vge_escort vge_hush");
            Add(d, "sniper", "vge_breakbranch vge_lineguard");
            Add(d, "mg", "vge_watchtower");

            Add(d, "pistol", "mf_gun_deagle mf_gun_fn57 mf_gun_m1911 mf_gun_usp");
            Add(d, "smg", "mf_gun_g18"); AddOneHand("mf_gun_g18");
            Add(d, "smg", "mf_gun_mp5 mf_gun_mp7 mf_gun_mp9 mf_gun_p90 mf_gun_pp19 mf_gun_ump mf_gun_uzi");
            Add(d, "rifle", "mf_gun_ak12 mf_gun_ak15 mf_gun_akm mf_gun_fal mf_gun_hk416 mf_gun_m4a1 mf_gun_qbz191 mf_gun_qbz95");
            Add(d, "sniper", "mf_gun_mk14");

            Add(d, "pistol", "dsg_boss_goldtt dsg_extra_g17 dsg_extra_m1911 dsg_gun_09");
            Add(d, "smg", "dsg_extra_mp7 dsg_extra_p90 dsg_extra_pp19 dsg_extra_sr2 dsg_gun_03 dsg_gun_11 dsg_gun_12");
            Add(d, "rifle", "dsg_boss_ash12 dsg_boss_partisan_ak dsg_extra_ak12 dsg_extra_aug dsg_extra_g36 dsg_extra_scarh dsg_extra_scarl dsg_gun_02 dsg_gun_04 dsg_gun_06 dsg_gun_07 dsg_gun_08 dsg_gun_10 dsg_gun_14 dsg_gun_15 dsg_gun_17 dsg_gun_18 dsg_gun_22 dsg_gun_23");
            Add(d, "sniper", "dsg_boss_shturman_svd dsg_boss_zryachiy_svd dsg_extra_mosin dsg_extra_t5000 dsg_gun_13 dsg_gun_16 dsg_gun_19 dsg_gun_20 dsg_gun_21 dsg_gun_24");
            Add(d, "mg", "dsg_boss_kaban_pkp dsg_boss_pkm dsg_gun_25");

            Add(d, "pistol", "tg_deagle_l5 tg_glock17 tg_m9a3 tg_mp443 tg_pm tg_rhino200 tg_rhino50 tg_rsh12 tg_usp45");
            Add(d, "smg", "tg_mp7a1 tg_mp7a2 tg_mp9 tg_mp9n tg_ump45");
            Add(d, "rifle", "tg_adar215 tg_ak74");

            Add(d, "pistol", "bma_bulldog45 bma_pipe_pistol bma_ps57 bma_viper9");
            Add(d, "smg", "bma_mp9"); AddOneHand("bma_mp9");
            Add(d, "smg", "bma_umc45 bma_zip_smg");
            Add(d, "rifle", "bma_akr bma_m4c");
            Add(d, "sniper", "bma_dmr");

            Add(d, "pistol", "gw_gun_colt_1851 gw_gun_colt_saa gw_gun_deagle gw_gun_hand_cannon gw_gun_m1911 gw_gun_naval_pistol gw_gun_thunder gw_gun_type92 gw_gun_wheellock");
            Add(d, "smg", "gw_gun_g18"); AddOneHand("gw_gun_g18");
            Add(d, "smg", "gw_gun_9a91 gw_gun_evo3 gw_gun_tac9 gw_gun_ump45 gw_gun_uzi");
            Add(d, "rifle", "gw_gun_ak103 gw_gun_ak105 gw_gun_ak12 gw_gun_ak74 gw_gun_ar15 gw_gun_asval gw_gun_aug gw_gun_baker gw_gun_bfg9000 gw_gun_brown_bess gw_gun_charleville gw_gun_dreyse gw_gun_fal gw_gun_famas gw_gun_g3a3 gw_gun_hall_1819 gw_gun_hk416 gw_gun_m16a1 gw_gun_m16a4 gw_gun_m4a1 gw_gun_matchlock gw_gun_mdr gw_gun_mississippi_1841 gw_gun_ots14 gw_gun_tavor21 gw_gun_winchester1873");
            Add(d, "sniper", "gw_gun_hk417 gw_gun_m110 gw_gun_m200 gw_gun_m700 gw_gun_psg1 gw_gun_vss gw_gun_wa2000");
            Add(d, "mg", "gw_gun_rpk16");
            return d;
        }

        private static void Add(System.Collections.Generic.Dictionary<string, string> d, string mark, string ids)
        {
            foreach (string id in ids.Split(' ')) d[id] = mark;
        }
    }
}
