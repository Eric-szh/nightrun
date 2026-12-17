using NightRun.Rules;

namespace NightRun
{




    internal static partial class ModItems
    {
        private static void RegisterGatePass(ModItemDirectory dir)
        {
            Add(dir, KeyCards.PassId, GatePassItem);
        }

        private static GameItem GatePassItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(KeyCards.PassId);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_gate_pass");
            item.SetValue(1);
            item.name = Loc.T("nightrun.item.gate_pass_name");
            item.shortDescription = Loc.T("nightrun.item.gate_pass_desc");
            item.flavorText = Loc.T("nightrun.item.gate_pass_flavor");
            return item;
        }
    }
}
