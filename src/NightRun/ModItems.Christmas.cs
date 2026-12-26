using System;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class ModItems
    {
        private static void RegisterChristmas(ModItemDirectory dir)
        {
            Add(dir, Popper.ItemId, PartyCannonItem);
            Add(dir, GiftFx.ItemId, EmptyGiftItem);
            Add(dir, SantaHatState.ItemId, SantaHatItem);
            Add(dir, CandyCane.ItemId, CandyCaneItem);
            Add(dir, CandyCane.BrokenId, BrokenCandyCaneItem);
        }


        private static GameItem SantaHatItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(SantaHatState.ItemId);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_santa_hat");
            item.SetValue(SantaHatState.Price);
            item.name = Loc.T("nightrun.item.santa_hat_name");
            item.shortDescription = Loc.T("nightrun.item.santa_hat_desc");
            item.flavorText = Loc.T("nightrun.item.santa_hat_flavor");
            return item;
        }





        private static GameItem EmptyGiftItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(GiftFx.ItemId);
            try
            {
                GameItem tmp = DirectoryMaster.Item("gift_small", false);
                if (tmp != null)
                {
                    item.SetSpriteAndShape(tmp.spriteAtlasPath, tmp.spritePath);
                    tmp.Destroy();
                }
                else ProbeLog.Line("!! 空礼物盒：原版 gift_small 造不出，图取不到");
            }
            catch (Exception e) { ProbeLog.Line("!! 空礼物盒取原版图出错：" + e.GetType().Name + ": " + e.Message); }
            item.SetValue(ItemKinds.Def(ItemKind.EmptyGift).Price);
            item.name = Loc.T("nightrun.item.empty_gift_name");
            item.shortDescription = Loc.T("nightrun.item.empty_gift_desc");
            item.flavorText = Loc.T("nightrun.item.empty_gift_flavor");
            return item;
        }





        private static GameItem PartyCannonItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Popper.ItemId);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_party_cannon");
            item.SetValue(ItemKinds.Def(ItemKind.Popper).Price);
            item.name = Loc.T("nightrun.item.party_cannon_name");
            item.shortDescription = Loc.T("nightrun.item.party_cannon_desc");
            item.flavorText = Loc.T("nightrun.item.party_cannon_flavor");
            return item;
        }





        private static GameItem CandyCaneItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(CandyCane.ItemId);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_candy_cane");
            item.SetValue(ItemKinds.Def(ItemKind.CandyCane).Price);
            item.name = Loc.T("nightrun.item.candy_cane_name");
            item.shortDescription = Loc.T("nightrun.item.candy_cane_desc");
            item.flavorText = Loc.T("nightrun.item.candy_cane_flavor");
            return item;
        }






        private static GameItem BrokenCandyCaneItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(CandyCane.BrokenId);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_broken_candy_cane");
            item.SetValue(CandyCane.BrokenPrice);
            item.SetGameItemType("TREAT");
            item.SetGameItemType("FOOD");
            AudioHelper.InitEdibleAudio(item);
            FoodItemHelper.InitFoodItem(item, CandyCane.BrokenKcal, false);
            item.SetGameItemType(GameBridge.MeleeType);
            item.ModifyTag(MeleeDefs.ClassTag, t => t.Enable().SetString("blade"));
            item.ModifyTag(MeleeDefs.DamageTag, t => t.Enable().SetInt(RunSession.Config.DamageBrokenCane));
            foreach (MeleeFxDef d in MeleeFxTable.All)
                if (d.Fx == MeleeFx.Nimble || d.Fx == MeleeFx.Brittle) item.ModifyTag(d.Tag, t => t.Enable());
            item.name = Loc.T("nightrun.item.broken_candy_cane_name");
            item.shortDescription = Loc.T("nightrun.item.broken_candy_cane_desc");
            item.flavorText = Loc.T("nightrun.item.broken_candy_cane_flavor");
            return item;
        }
    }
}
