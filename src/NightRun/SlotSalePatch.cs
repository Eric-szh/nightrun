using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{







    [HarmonyPatch(typeof(StoreClient), "IsClientRefusingItem")]
    internal static class SlotSalePatch
    {
        private static bool _warned;

        private static void Prefix(StoreClient __instance, GameItem gameItem, ref bool ignoreContents)
        {
            try
            {
                if (ignoreContents || gameItem == null || gameItem.contentWindow == null) return;
                var inside = GameBridge.Kids(gameItem, "卖装着配件的东西");
                if (inside.Count == 0) return;
                foreach (GameItem part in inside)
                    if (!IsSlotPart(gameItem, part) || __instance.IsClientRefusingItem(part, false)) return;
                ignoreContents = true;
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; ProbeLog.Line("!! 装着配件的东西判收不收出错 " + e.GetType().Name + ": " + e.Message); }
            }
        }


        private static bool IsSlotPart(GameItem item, GameItem part)
        {
            if (part == null) return false;
            if (TurretItem.Is(item)) return EnergyCells.IsCell(part.identifier) || TurretItem.PartOf(part) != null;
            if (ShockSlots.IsShockId(item.identifier) && EnergyCells.IsCell(part.identifier)) return true;
            if (ShockSlots.IsShockId(item.identifier) && !KnifeSlots.IsKnife(item)) return false;
            if (KnifeSlots.IsKnife(item)) return MeleeMods.ByItem(part.identifier) != null;
            ArmorItemDef d = ArmorDefs.OwnDef(item.identifier);
            return d != null && d.Carrier && ArmorHelper.IsPlate(part);
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 装着配件的东西收购补丁装不上（StoreClient.IsClientRefusingItem），装着电池、改装、护甲板的照原版没人收: " + ex.Message);
            return null;
        }
    }
}
