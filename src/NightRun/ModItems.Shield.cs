using NightRun.Rules;

namespace NightRun
{





    internal static partial class ModItems
    {
        public const string RiotShield = Abilities.RiotShieldId;

        private static GameItem RiotShieldItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(RiotShield);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_riot_shield");
            item.name = Loc.T("nightrun.item.riot_shield_name");
            item.shortDescription = Loc.T("nightrun.item.riot_shield_desc");
            item.flavorText = Loc.T("nightrun.item.riot_shield_flavor");
            item.unitValue = 180;
            item.SetGameItemType("ARMOR");
            return item;
        }
    }
}
