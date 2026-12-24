#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddSlotSaleSteps()
        {
            SkCheck("ss-sale", "装着电池、改装、护甲板的东西，收武器护甲的客人收，只收食物的不收，价钱算上配件", () =>
            {
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                StoreClient arms = new StoreClient();
                arms.clientBuyingTagList.Add("WEAPON");
                arms.clientBuyingTagList.Add("ARMOR");
                arms.clientBuyingTagList.Add("AMMUNITION");
                StoreClient food = new StoreClient();
                food.clientBuyingTagList.Add("FOOD");

                string carrier = null, plate = null;
                foreach (ArmorItemDef d in ArmorDefs.Own) { if (d.Carrier) carrier = d.Id; if (d.Plate && plate == null) plate = d.Id; }

                StoreClient odin = StoreClientListWanted.CreateWanted4Normal();

                string w, all = "";
                bool ok = true;
                foreach (string[] pair in new[] { new[] { "tazer", "energy_credit" }, new[] { "stun_gun", "energy_credit" }, new[] { "stun_baton", "energy_credit" },
                    new[] { "combat_knife", "metal_ingot" }, new[] { carrier, plate } })
                {
                    GameItem it = GameBridge.DevStoreGive(pair[0], out w);
                    if (it == null) { ok = false; all += " | " + pair[0] + " 放不进店里：" + w; continue; }
                    bool empty = arms.IsClientBuyingThisItem(it), odinEmpty = odin.IsClientBuyingThisItem(it);
                    long before = it.GetNegociatedValue();
                    if (GameBridge.DevGiveInto(it, pair[1], out w) == null) { ok = false; all += " | " + w; continue; }
                    bool full = arms.IsClientBuyingThisItem(it), other = food.IsClientBuyingThisItem(it);
                    long after = it.GetNegociatedValue();
                    bool odinFull = odin.IsClientBuyingThisItem(it);
                    ok &= odinFull == odinEmpty;
                    all += " | " + pair[0] + " 奥丁：空的收 " + odinEmpty + "、装着收 " + odinFull;
                    ok &= empty && full && !other && after > before;
                    all += " | " + pair[0] + "：空的收 " + empty + "、装着收 " + full + "、只收食物的收 " + other + "（预期 False）、价 " + before + " → " + after;
                }
                return (ok ? "对" : "不对") + "：" + all;
            });
        }
    }
}
#endif
