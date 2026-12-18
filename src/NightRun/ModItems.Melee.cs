using System;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class ModItems
    {
        public const string QuickSheath = MeleeMods.QuickSheathId, BlackPaint = MeleeMods.BlackPaintId, WearGel = MeleeMods.WearGelId;
        public const int QuickSheathPrice = 40, BlackPaintPrice = 30, WearGelPrice = 35;

        private static void RegisterMelee(ModItemDirectory dir)
        {
            Add(dir, QuickSheath, () => MeleeModItem(QuickSheath, "nightrun_quick_sheath", "sheath", QuickSheathPrice, "TOOL"));
            Add(dir, BlackPaint, () => MeleeModItem(BlackPaint, "nightrun_black_paint", "paint", BlackPaintPrice, "HOUSEHOLD_GOOD"));
            Add(dir, WearGel, () => MeleeModItem(WearGel, "nightrun_wear_gel", "wear", WearGelPrice, "MATERIAL"));
        }

        private static GameItem MeleeModItem(string id, string sprite, string key, int price, string type)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, sprite);
            item.name = Loc.T("nightrun.item." + key + "_name");
            item.shortDescription = Loc.T("nightrun.item." + key + "_desc");
            item.unitValue = price;
            item.SetGameItemType(type);
            return item;
        }
    }
}
