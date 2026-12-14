using System;
using NightRun.Rules;

namespace NightRun
{







    internal static class StartScenarios
    {
        internal const string RunnerId = "nightrun.start_runner";
        internal const string OfficerId = "nightrun.start_officer";


        private const int VanillaStartCash = 600;
        private const int RunnerCashCut = 200;
        private const int OfficerRentAdd = 40;
        private const int OfficerSecRep = 25;
        private const int OfficerBmRep = -25;

        public static void Register()
        {
            ModHelper.AddStartingScenario(NightRunMod.Id, RunnerId,
                () => Loc.T("nightrun.start.runner_name"),
                () => Loc.T("nightrun.start.runner_desc"),
                new Func<string>[]
                {
                    () => Loc.T("nightrun.start.runner_gun"),
                    () => Loc.T("nightrun.start.runner_melee"),
                    () => Loc.T("nightrun.start.runner_pack"),
                    () => Loc.T("nightrun.start.runner_supplies"),
                    () => Loc.T("nightrun.start.runner_cash", VanillaStartCash - RunnerCashCut),
                },
                () => ProbeLog.Try("开局：夜行者", GiveRunner), NightRunMod.Id + ":start_runner", null, StartingScenario.TagTone.Warning, true, false);

            ModHelper.AddStartingScenario(NightRunMod.Id, OfficerId,
                () => Loc.T("nightrun.start.officer_name"),
                () => Loc.T("nightrun.start.officer_desc"),
                new Func<string>[]
                {
                    () => Loc.T("nightrun.start.officer_gun"),
                    () => Loc.T("nightrun.start.officer_melee"),
                    () => Loc.T("nightrun.start.officer_vest"),
                    () => Loc.T("nightrun.start.officer_supplies"),
                    () => Loc.T("nightrun.start.officer_permit"),
                    () => Loc.T("nightrun.start.officer_rep", OfficerSecRep, -OfficerBmRep),
                    () => Loc.T("nightrun.start.officer_rent", OfficerRentAdd),
                },
                () => ProbeLog.Try("开局：退休治安员", GiveOfficer), NightRunMod.Id + ":start_officer", null, StartingScenario.TagTone.Warning, true, false);
        }

        public static void Unregister() { ModHelper.RemoveStartingScenarios(NightRunMod.Id); }

        private static void GiveRunner()
        {
            Give("handmade_pistol", 1, () => PreBuiltItemHelper.CreateHandmadeGun(ItemFeatureList.EquipmentCondition.Good));
            Give("small_pistol_ammo", 3);
            Give("mag_22", 2);
            Give("combat_knife", 1);
            Give("backpack_medium", 1);
            Give("flashlight", 1);
            Give("hemostatic_bandage_item", 3);
            Give("smelling_salt", 1);
            GiveWater(3);
            PlayerStore.Instance.playerCash -= RunnerCashCut;
            Done("夜行者");
        }

        private static void GiveOfficer()
        {
            Give("glock_receiver", 1, () => PreBuiltItemHelper.CreatePoliceHandgun(ItemFeatureList.EquipmentCondition.Fair));
            Give("heavy_pistol_ammo_nl", 3);
            Give("mag_10mm", 2);
            Give("stun_baton", 1, ChargedBaton);
            Give(ArmorDefs.Vest, 1, () => HalfArmor(ArmorDefs.Vest));
            Give(ArmorDefs.PlateLight, 1, () => HalfArmor(ArmorDefs.PlateLight));
            Give("flashlight", 1);
            Give("hemostatic_bandage_item", 2);
            GiveWater(3);
            ProbeLog.Try("开局：武器许可证", GivePermit);
            ProbeLog.Try("开局：声望", () =>
            {

                StoreReputation.ModReputationRaw(StoreReputation.FACTION_SECURITY, OfficerSecRep, false);
                StoreReputation.ModReputationRaw(StoreReputation.FACTION_BLACK_MARKET, OfficerBmRep, false);
            });
            PlayerStore ps = PlayerStore.Instance;
            ps.startingRent += OfficerRentAdd;
            ps.rentValue = ps.startingRent;
            Done("退休治安员");
        }

        private static void Done(string name)
        {
            PlayerStore ps = PlayerStore.Instance;
            ProbeLog.Line("[开局] " + name + "：现金 " + ps.playerCash + "，房租 " + ps.rentValue + "（起始 " + ps.startingRent + "）");
            ProbeLog.Flush();
        }

        private static void Give(string id, int count) { Give(id, count, () => DirectoryMaster.Item(id, true)); }

        private static void Give(string id, int count, Func<GameItem> make)
        {
            for (int i = 0; i < count; i++)
                ProbeLog.Try("开局物品 " + id, () =>
                {
                    GameItem item = make();
                    if (item == null) { ProbeLog.Line("!! [开局] 造不出 " + id); return; }
                    GraphUtils.EmporiumTryAdd(item);
                });
        }

        private static void GiveWater(int count)
        {
            Give("bottled_water", count, () =>
            {
                GameItem bottle = DirectoryMaster.Item("bottled_water", true);
                WaterHelper.FillWithBaseWater(bottle);
                return bottle;
            });
        }


        private static GameItem ChargedBaton()
        {
            GameItem baton = DirectoryMaster.Item("stun_baton", true);
            ProbeLog.Try("开局：警棍装电池", () =>
            {
                GameItem cell = DirectoryMaster.Item("energy_credit", true);
                GraphUtils.TryAcceptAll(baton, cell, -1);
                if (GameBridge.CellIn(baton) != cell) ProbeLog.Line("!! [开局] 能量电池没插进眩晕警棍");
            });
            return baton;
        }


        private static GameItem HalfArmor(string id)
        {
            GameItem item = DirectoryMaster.Item(id, true);
            int max = item.ReadTagInt(ArmorHelper.CURRENT_MAX_ARMOR_VALUE);
            if (max > 0) GameBridge.SetArmorNow(item, max / 2);
            else ProbeLog.Line("!! [开局] " + id + " 没有甲值标签，按满耐久给");
            return item;
        }


        private static void GivePermit()
        {
            GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.showcaseElement, DirectoryMaster.Item("permit_gun_1", true));
            PermitHelper.GrantedFromPermit(DirectoryMaster.Item("permit_gun_1", true));
            PlayerStore.Instance.networkUpgrade["GUN_PERMIT_I"].state = 2;
        }
    }
}
