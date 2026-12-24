using System;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class ModItems
    {
        public const string AmmoCarton = UpperStorage.AmmoCarton;
        public const string SynapsAuto = UpperStorage.SynapsAuto;


        public const int CartonCount = 6;

        public const int SynapsRefillDays = 3;

        private static void RegisterUpper(ModItemDirectory dir)
        {
            Add(dir, AmmoCarton, AmmoCartonItem);
            Add(dir, SynapsAuto, SynapsAutoItem);
        }







        private static GameItem AmmoCartonItem()
        {
            var w = DirectoryUtils.CreateInventoryWindow(3, 4);
            GameItem item = ItemDirectory.CreateEmptyItem(AmmoCarton);
            item.SetContentWindow(w.Item1);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_ammo_carton");
            item.SetValue(1);
            item.name = Loc.T("nightrun.item.carton_name");
            item.shortDescription = Loc.T("nightrun.item.carton_desc_empty");
            item.flavorText = Loc.T("nightrun.item.carton_flavor");


            item.SetGameItemType("AMMUNITION");
            w.Item2.mayInventoryAddItemFunc = (it, inv) => it != null && it.IsGameItemType("AMMUNITION") && it.identifier != AmmoCarton;
            return item;
        }







        private static GameItem SynapsAutoItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(SynapsAuto);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_synaprest_auto");
            item.name = Loc.T("nightrun.item.synaprest_auto_name");
            item.shortDescription = Loc.T("nightrun.item.synaprest_auto_desc");
            item.flavorText = Loc.T("nightrun.item.synaprest_auto_flavor");
            item.unitValue = SiteLoot.Price(SynapsAuto);
            AudioHelper.InitInjectorAudio(item);
            item.SetGameItemType("MEDICAL");
            item.SetGameItemType("LUXURY_ITEM");
            item.EnableManufacturer("pastel");
            UseCountHelper.InitUseCountItem(item, 1, false, false);
            UseCountHelper.InitAutoRefill(item, SynapsRefillDays);
            item.canActivateSlotItemFunc = (it, inv, slot) => GeneralHelper.IsItemOwned(it) && HealthData.CanUseSynaprest() && UseCountHelper.CanUse(it);
            item.mayActivateSlotItemFunc = (it, inv, slot) => GeneralHelper.IsItemOwned(it) && HealthData.CanUseSynaprest();
            item.onActivateSlotItemFunc = (it, inv, slot) =>
            {
                PlayerStore.Instance.healthData.RemoveOneRandomAddiction();
                UseCountHelper.Use(it);
            };
            return item;
        }
    }
}
