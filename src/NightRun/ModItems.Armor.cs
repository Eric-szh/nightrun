using System;
using NightRun.Rules;

namespace NightRun
{














    internal static partial class ModItems
    {
        private static void RegisterArmor(ModItemDirectory dir)
        {
            foreach (ArmorItemDef d in ArmorDefs.Own) { ArmorItemDef dd = d; Add(dir, dd.Id, () => ArmorItem(dd)); }
        }


        private static string ArmorKey(ArmorItemDef d, string part) { return "nightrun.item." + d.Sprite.Substring("nightrun_".Length) + "_" + part; }


        internal static string ArmorName(string id)
        {
            ArmorItemDef d = ArmorDefs.OwnDef(id);
            return d == null ? null : Loc.T(ArmorKey(d, "name"));
        }

        private static GameItem ArmorItem(ArmorItemDef d)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(d.Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, d.Sprite);
            item.name = Loc.T(ArmorKey(d, "name"));
            item.shortDescription = Loc.T(ArmorKey(d, "desc"));
            item.flavorText = Loc.T(ArmorKey(d, "flavor"));
            ArmorHelper.InitArmorItem(item, d.Dur, d.Eff, 0, d.Prot, 0, d.Acc, d.Dodge);
            if (d.Plate) ArmorHelper.InitArmorPlate(item);
            AudioHelper.InitArmour(item);
            int price = SiteLoot.Price(d.Id);
            item.unitValue = price > 0 ? price : 100;
            if (d.Carrier) ProbeLog.Try("护甲板背心：建插板槽", () => AddPlateSlot(item));
            if (ArmorDefs.IsLining(d.Id)) ProbeLog.Try("衬里：套修理回调", () => LiningRepair.Attach(item));
            if (d.MedW > 0) ProbeLog.Try("护甲：建医疗品储物格", () => AddMedGrid(item, d));
            return item;
        }






        private static void AddMedGrid(GameItem vest, ArmorItemDef d)
        {
            if (vest.contentWindow != null) return;
            PixelWindow built = null;
            try
            {
                var grid = new GameGridInventory(d.MedW, d.MedH);
                built = MachineHelper.CreateMachineryWindow(true, new[] { MachineHelper.Panel(Loc.T("nightrun.item.med_grid_label"), grid, "medical", true) });
                vest.SetContentWindow(built);
                grid.mayInventoryAddItemFunc = (it, inv) => it != null && it.IsGameItemType("MEDICAL") && GeneralHelper.IsItemOwned(it);
                MedStack.AttachGrid(vest, grid);
            }
            catch (Exception e)
            {
                try
                {
                    if (built != null && vest.contentWindow == built) vest.SetContentWindow(null);
                    if (built != null) built.Destroy();
                }
                catch (Exception) { }
                ProbeLog.Line("!! [护甲] 给 " + d.Id + " 建医疗品储物格出错，这一件没有格子：" + e.GetType().Name + ": " + e.Message);
            }
        }

        private static bool _plateSlotLogged;


        private static void AddPlateSlot(GameItem vest)
        {
            if (vest.contentWindow != null) return;
            PixelWindow built = null;
            try
            {
                var slot = new GameSlotInventory(3, 3, false, false);
                built = MachineHelper.CreateMachineryWindow(true, new[] { MachineHelper.Panel(Loc.T("nightrun.item.plate_carrier_slot"), slot, "plate", true) });
                vest.SetContentWindow(built);
                slot.mayInventoryAddItemFunc = (it, inv) => ArmorHelper.IsPlate(it) && GeneralHelper.IsItemOwned(it);
                slot.maxSlotAddItemFunc = (it, inv, at) => ArmorHelper.IsPlate(it) ? 1 : 0;
                vest.EnableTag(ArmorHelper.ARMOR_PLATE_CARRIER_TAG, false);
                if (!_plateSlotLogged) { _plateSlotLogged = true; ProbeLog.Line("[护甲] 造了第一件带插板槽的护甲板背心"); }
            }
            catch (Exception e)
            {
                try
                {
                    if (built != null && vest.contentWindow == built) vest.SetContentWindow(null);
                    if (built != null) built.Destroy();
                }
                catch (Exception) { }
                ProbeLog.Line("!! [护甲] 给护甲板背心建插板槽出错，这一件插不了板：" + e.GetType().Name + ": " + e.Message);
            }
        }
    }






    internal static class OwnArmorArt
    {
        public static string KeyFor(GameItem item)
        {

            string id = item == null ? null : ArmorDefs.IsLining(item.identifier) ? ArmorDefs.Lining : item.identifier;
            ArmorItemDef d = ArmorDefs.OwnDef(id);
            if (d == null) return null;
            int now = item.ReadTagInt(ArmorHelper.CURRENT_ARMOR_VALUE), max = item.ReadTagInt(ArmorHelper.CURRENT_MAX_ARMOR_VALUE);
            if (max <= 0) return d.Sprite;
            if (now * 100 <= max * ArmorHelper.VERY_DAMAGED_PERCENT) return d.Sprite + "_dd";
            if (now * 100 <= max * ArmorHelper.DAMAGED_PERCENT) return d.Sprite + "_d";
            return d.Sprite;
        }


        public static bool Refresh(GameItem item)
        {
            string key = KeyFor(item);
            if (key == null) return false;
            if (item.spritePath == key && item.useSpriteFromMod) return false;
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, key);
            ProbeLog.Try("占格", () => ModShapes.Fix(item));
            LiningArt.Redraw(item);
            return true;
        }
    }
}
