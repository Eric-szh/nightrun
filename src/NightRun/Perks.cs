using System;
using NightRun.Rules;

namespace NightRun
{





    internal static class Perks
    {
        public const string NightBlind = "nightrun.perk_nightblind";
        public const string NoPain = "nightrun.perk_nopain";
        public const string GunShy = "nightrun.perk_gunshy";
        public const string RobinHood = "nightrun.perk_robinhood";
        public const string Grudge = "nightrun.perk_grudge";
        public const string OldGun = "nightrun.perk_oldgun";
        public const string Itchy = "nightrun.perk_itchy";
        public const string SoftHeart = "nightrun.perk_softheart";
        public const string Cut = "nightrun.perk_cut";
        public const string Arm = "nightrun.perk_arm";
        public const string Shed = "nightrun.perk_shed";

        public static readonly string[] All = { RobinHood, Grudge, NightBlind, NoPain, GunShy, OldGun, Itchy, SoftHeart, Arm, Cut, Shed };

        public static void Register()
        {
            RulesConfig c = RunSession.Config;
            Add(RobinHood, 1, StartingPerk.StartingPerkType.POSITIVE, "robinhood", () => Loc.T("nightrun.perk.robinhood_desc", c.RepRobinGainPct - 100, c.RepRobinCalmPct - 100));
            Add(Grudge, 0, StartingPerk.StartingPerkType.NEUTRAL, "grudge", () => Loc.T("nightrun.perk.grudge_desc"));
            Add(NightBlind, -1, StartingPerk.StartingPerkType.NEGATIVE, "nightblind", () => Loc.T("nightrun.perk.nightblind_desc", c.NightBlindRange, c.NightBlindPenalty));
            Add(NoPain, 0, StartingPerk.StartingPerkType.NEUTRAL, "nopain", () => Loc.T("nightrun.perk.nopain_desc"));
            Add(GunShy, -1, StartingPerk.StartingPerkType.NEGATIVE, "gunshy", () => Loc.T("nightrun.perk.gunshy_desc"));
            Add(OldGun, 1, StartingPerk.StartingPerkType.POSITIVE, "oldgun", () => Loc.T("nightrun.perk.oldgun_desc"));
            Add(Itchy, -1, StartingPerk.StartingPerkType.NEGATIVE, "itchy", () => Loc.T("nightrun.perk.itchy_desc", c.ItchyPenaltyPct), SoftHeart);
            Add(SoftHeart, -2, StartingPerk.StartingPerkType.NEGATIVE, "softheart", () => Loc.T("nightrun.perk.softheart_desc"), Itchy);
            Add(Arm, 2, StartingPerk.StartingPerkType.POSITIVE, "arm", () => Loc.T("nightrun.perk.arm_desc"));
            Add(Cut, -2, StartingPerk.StartingPerkType.NEGATIVE, "cut", () => Loc.T("nightrun.perk.cut_desc"));
            Add(Shed, 1, StartingPerk.StartingPerkType.POSITIVE, "shed", () => Loc.T("nightrun.perk.shed_desc"));
        }

        private static void Add(string id, int cost, StartingPerk.StartingPerkType type, string name, Func<string> description, params string[] excludes)
        {
            ModHelper.AddStartingPerk(NightRunMod.Id, id, cost, type, () => Loc.T("nightrun.perk." + name + "_name"), description,
                NightRunMod.Id + ":perk_" + name, excludes.Length > 0 ? excludes : null, 0, false);
        }




        public static void GiveStart(string scenario)
        {
            if (Has(Arm)) ProbeLog.Try("特质：义体左臂", MyArm.Give);
            if (!Has(OldGun)) { ProbeLog.Flush(); return; }
            ProbeLog.Try("特质：老伙计的左轮", () =>
            {
                GameItem gun = PreBuiltItemHelper.CreateRevolver(ItemFeatureList.EquipmentCondition.Fair);
                Keepsake.Mark(gun);
                GraphUtils.EmporiumTryAdd(gun);
                ProbeLog.Line("[特质] 老伙计：发了左轮，uniqueId " + gun.uniqueId);
            });
            ProbeLog.Try("特质：老伙计的子弹", () => GraphUtils.EmporiumTryAdd(DirectoryMaster.Item(ModItems.Ammo45, true)));
            ProbeLog.Flush();
        }



        private const string ItchyDayKey = "perk_itchy_day";
        private const string SoftHeartDayKey = "perk_softheart_day";

        private static int Today { get { return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : -1; } }


        public static void PunishItchyTomorrow() { Punish(ItchyDayKey, "手痒"); }
        public static void PunishSoftHeartTomorrow() { Punish(SoftHeartDayKey, "心软"); }

        private static void Punish(string key, string what)
        {
            if (Today < 0) return;
            ModHelper.SetModDataInt(NightRunMod.Id, key, Today + 1);
            ProbeLog.Line("[特质] " + what + "：第 " + (Today + 1) + " 天受罚");
        }

        public static bool ItchyNow { get { return Due(Itchy, ItchyDayKey); } }
        public static bool SoftHeartNow { get { return Due(SoftHeart, SoftHeartDayKey); } }

        private static bool Due(string perk, string key)
        {
            int today = Today;
            return today > 0 && Has(perk) && ModHelper.GetModDataInt(NightRunMod.Id, key, 0) == today;
        }


        public static bool Has(string id)
        {
            PlayerStore store = PlayerStore.Instance;
            if (store == null || store.startingPerks == null) return false;
            foreach (StartingPerk p in store.startingPerks)
                if (p != null && p.id == id) return true;
            return false;
        }


        public static void Fill(Route r, string siteId)
        {
            r.PerkNightBlind = Has(NightBlind);
            r.PerkNoPain = Has(NoPain);
            r.PerkGunShy = Has(GunShy);
            r.PerkShed = Has(Shed);
            r.GrudgeNode = Has(Grudge) ? Grudges.Pick(r, siteId) : -1;
        }
    }
}
