using NightRun.Rules;

namespace NightRun
{





    internal static partial class ModItems
    {
        public const string HydraulicRam = Abilities.RamId;

        private static GameItem HydraulicRamItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(HydraulicRam);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_hydraulic_ram");
            item.name = Loc.T("nightrun.item.hydraulic_ram_name");
            item.flavorText = Loc.T("nightrun.item.hydraulic_ram_flavor");
            item.unitValue = Weapons.MeleePrice(HydraulicRam);
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("MELEE_WEAPON");
            return item;
        }
    }
}
