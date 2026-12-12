using System;
using NightRun.Rules;

namespace NightRun
{











    internal static partial class ModItems
    {
        public const string Ammo45P = "nightrun.ammo_45_p", Ammo45Nl = "nightrun.ammo_45_nl";
        public const string Projectile45 = "nightrun.projectile_45", Projectile45Ap = "nightrun.projectile_45_ap", Projectile45Nl = "nightrun.projectile_45_nl";
        public const string Projectile762 = "nightrun.projectile_762", Projectile762Ap = "nightrun.projectile_762_ap", Projectile762Nl = "nightrun.projectile_762_nl";


        public static readonly string[] Projectiles45 = { Projectile45, Projectile45Ap, Projectile45Nl };
        public static readonly string[] Projectiles762 = { Projectile762, Projectile762Ap, Projectile762Nl };

        private static void RegisterReload(ModItemDirectory dir)
        {

            Add(dir, Ammo45P, () => Ammo(Ammo45P, "nightrun_ammo_45_p", Loc.T("nightrun.item.ammo45p_name"), Loc.T("nightrun.item.ammo45p_desc"), 48, 45, 2, "ARMOR_PIERCING_AMMO"));
            Add(dir, Ammo45Nl, () => Ammo(Ammo45Nl, "nightrun_ammo_45_nl", Loc.T("nightrun.item.ammo45nl_name"), Loc.T("nightrun.item.ammo45nl_desc"), 32, 45, 0, "NON_LETHAL_AMMO"));

            Add(dir, Abilities.UsedCasing12, () => UsedCasing(Abilities.UsedCasing12, "nightrun_used_casing_12", "used_casing12", 24, 12, "casing_box_12", 10));
            Add(dir, Abilities.UsedCasing45, () => UsedCasing(Abilities.UsedCasing45, "nightrun_used_casing_45", "used_casing45", 20, 45, Abilities.CasingBox45, 8));
            Add(dir, Abilities.UsedCasing762, () => UsedCasing(Abilities.UsedCasing762, "nightrun_used_casing_762", "used_casing762", 26, 762, Abilities.CasingBox762, 10));

            Add(dir, Abilities.CasingBox45, () => CasingBox(Abilities.CasingBox45, "nightrun_casing_box_45", "casing_box45", 100, 45));
            Add(dir, Abilities.CasingBox762, () => CasingBox(Abilities.CasingBox762, "nightrun_casing_box_762", "casing_box762", 130, 762));

            Add(dir, Projectile45, () => Projectile(Projectile45, "nightrun_projectile_45", "projectile45", 90, 45, ModItems.Ammo45, 40, 3, 0));
            Add(dir, Projectile45Ap, () => Projectile(Projectile45Ap, "nightrun_projectile_45_ap", "projectile45ap", 150, 45, Ammo45P, 48, 3, 1));
            Add(dir, Projectile45Nl, () => Projectile(Projectile45Nl, "nightrun_projectile_45_nl", "projectile45nl", 25, 45, Ammo45Nl, 32, 3, 0));
            Add(dir, Projectile762, () => Projectile(Projectile762, "nightrun_projectile_762", "projectile762", 100, 762, OwnGuns.Ammo762, 50, 4, 0));
            Add(dir, Projectile762Ap, () => Projectile(Projectile762Ap, "nightrun_projectile_762_ap", "projectile762ap", 170, 762, OwnGuns.Ammo762P, 60, 4, 1));
            Add(dir, Projectile762Nl, () => Projectile(Projectile762Nl, "nightrun_projectile_762_nl", "projectile762nl", 30, 762, OwnGuns.Ammo762Nl, 40, 4, 0));
        }

        private static GameItem Part(string id, string sprite, string loc)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, sprite);
            item.name = Loc.T("nightrun.item." + loc + "_name");
            item.shortDescription = Loc.T("nightrun.item." + loc + "_desc");
            return item;
        }

        private static GameItem UsedCasing(string id, string sprite, string loc, int value, int caliber, string cleanId, int work)
        {
            GameItem item = Part(id, sprite, loc);
            ProbeLog.Try("复装零件 " + id, () => InitUsedCasing(item, value, caliber, cleanId, work));
            return item;
        }

        private static GameItem CasingBox(string id, string sprite, string loc, int value, int caliber)
        {
            GameItem item = Part(id, sprite, loc);
            ProbeLog.Try("复装零件 " + id, () => InitCasingBox(item, value, caliber));
            return item;
        }

        private static GameItem Projectile(string id, string sprite, string loc, int value, int caliber, string ammoId, int work, int powder, int contraband)
        {
            GameItem item = Part(id, sprite, loc);
            ProbeLog.Try("复装零件 " + id, () => InitProjectile(item, value, caliber, ammoId, work, powder));
            if (contraband > 0) ContrabandHelper.InitContrabandItem(item, contraband);
            return item;
        }


        private static void InitUsedCasing(GameItem item, int value, int caliber, string cleanId, int work)
        {
            AmmoPressHelper.InitUsedCasing(item, value, caliber, cleanId, work, GameBridge.UsedCasingUses);
        }

        private static void InitCasingBox(GameItem item, int value, int caliber)
        {
            AmmoPressHelper.InitComponent(item, "casing", value, caliber, 20);
        }

        private static void InitProjectile(GameItem item, int value, int caliber, string ammoId, int work, int powder)
        {
            AmmoPressHelper.InitProjectile(item, value, caliber, ammoId, work, powder);
        }
    }
}
