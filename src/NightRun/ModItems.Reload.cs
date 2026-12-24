using System;
using NightRun.Rules;

namespace NightRun
{










    internal static partial class ModItems
    {

        public const string Ammo45P = AmmoDefs.Id45P, Ammo45Nl = AmmoDefs.Id45Nl;
        public const string Projectile45 = AmmoDefs.Head45, Projectile45Ap = AmmoDefs.Head45P, Projectile45Nl = AmmoDefs.Head45Nl;
        public const string Projectile762 = AmmoDefs.Head762, Projectile762Ap = AmmoDefs.Head762P, Projectile762Nl = AmmoDefs.Head762Nl;

        public const string Chip45 = AmmoDefs.ChipHead45, Chip45Ap = AmmoDefs.ChipHead45P, Chip45Nl = AmmoDefs.ChipHead45Nl, Chip45Casing = AmmoDefs.ChipBox45;
        public const string Chip762 = AmmoDefs.ChipHead762, Chip762Ap = AmmoDefs.ChipHead762P, Chip762Nl = AmmoDefs.ChipHead762Nl, Chip762Casing = AmmoDefs.ChipBox762;


        public static readonly string[] Chips45 = AmmoDefs.ChipIds(45), Chips762 = AmmoDefs.ChipIds(762);


        public static readonly string[] Projectiles45 = AmmoDefs.ProjectileIds(45), Projectiles762 = AmmoDefs.ProjectileIds(762);

        private static void RegisterReload(ModItemDirectory dir)
        {

            OwnRounds(dir, Ammo45P);
            OwnRounds(dir, Ammo45Nl);
            foreach (CasingDef x in AmmoDefs.Casings) { CasingDef d = x; if (d.Make != null) Add(dir, d.Id, () => UsedCasing(d)); }
            foreach (CasingBoxDef x in AmmoDefs.CasingBoxes) { CasingBoxDef d = x; if (d.Make != null) Add(dir, d.Id, () => CasingBox(d)); }
            foreach (ProjectileDef x in AmmoDefs.Projectiles) { ProjectileDef d = x; Add(dir, d.Id, () => Projectile(d)); }
            foreach (ChipDef x in AmmoDefs.Chips) { ChipDef d = x; Add(dir, d.Id, () => Chip(d)); }
            ProbeLog.Try("回收机收长夜的旧弹壳", InitRecycler);
        }


        private static GameItem Chip(ChipDef d)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(d.Id);
            item.SetSpriteAndShape("Items/items_tool", "printer_chip8");
            item.name = Loc.T(d.Text + "_name", d.Units);
            item.unitValue = d.Value;
            ProbeLog.Try("打印芯片 " + d.Id, () => InitChip(item, d));
            return item;
        }


        private static void InitChip(GameItem item, ChipDef d)
        {
            item.shortDescription = GameText.Item("item_printer_chip_desc");
            AmmoPressHelper.InitPrinterChip(item, d.Part, d.Units, d.Piercing ? 18 : 24, d.Material, d.Materials, d.Piercing, d.Metal || d.Piercing, d.Piercing, d.Second, d.Seconds);
            AudioHelper.InitSmallModule(item);
        }





        private static void InitRecycler()
        {
            foreach (CasingDef d in AmmoDefs.Casings)
                if (d.Make != null && !RecyclerHelper.UsedCasingIds.Contains(d.Id)) RecyclerHelper.UsedCasingIds.Add(d.Id);
        }

        private static GameItem Part(string id, AmmoMake make)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, make.Sprite);
            item.name = Loc.T(make.Text + "_name");
            item.shortDescription = Loc.T(make.Text + "_desc");
            return item;
        }

        private static GameItem UsedCasing(CasingDef d)
        {
            GameItem item = Part(d.Id, d.Make);
            ProbeLog.Try("复装零件 " + d.Id, () => InitUsedCasing(item, d));
            return item;
        }

        private static GameItem CasingBox(CasingBoxDef d)
        {
            GameItem item = Part(d.Id, d.Make);
            ProbeLog.Try("复装零件 " + d.Id, () => InitCasingBox(item, d));
            return item;
        }

        private static GameItem Projectile(ProjectileDef d)
        {
            GameItem item = Part(d.Id, d.Make);
            ProbeLog.Try("复装零件 " + d.Id, () => InitProjectile(item, d));
            if (d.Make.Contraband > 0) ContrabandHelper.InitContrabandItem(item, d.Make.Contraband);
            return item;
        }


        private static void InitUsedCasing(GameItem item, CasingDef d)
        {
            AmmoPressHelper.InitUsedCasing(item, d.Value, d.Caliber, d.CleanId, d.Work, Abilities.UsedCasingUses);
        }

        private static void InitCasingBox(GameItem item, CasingBoxDef d)
        {
            AmmoPressHelper.InitComponent(item, "casing", d.Value, d.Caliber, 20);
        }

        private static void InitProjectile(GameItem item, ProjectileDef d)
        {
            AmmoPressHelper.InitProjectile(item, d.Value, d.Caliber, d.Ammo, d.Work, d.Powder);
        }
    }
}
