using System;
using NightRun.Rules;

namespace NightRun
{











    internal static class Guarantee
    {
        public const string Id = "nightrun.wilde_guarantee";
        public const string Sprite = "nightrun_wilde_guarantee";


        public static GameItem Make()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, Sprite);
            item.name = Loc.T("nightrun.guarantee.name");
            item.shortDescription = Loc.T("nightrun.guarantee.desc");
            item.unitValue = 0;
            item.SetGameItemType("DOCUMENT");
            AudioHelper.InitCartonCard(item);
            Attach(item);
            return item;
        }

        private static readonly ShopUse Hook = new ShopUse(Id, "担保函", Use);
        public static bool Has(GameItem item) { return Hook.Has(item); }
        public static bool Attach(GameItem item) { return Hook.Attach(item); }


        public static StoreReputation BlackMarket() { return StoreReputation.GetStoreReputation(StoreReputation.FACTION_BLACK_MARKET); }


        public static string LastResult = "";


        public static int UsedCount;

        public static void Use(GameItem item)
        {
            if (item == null) return;
            StoreReputation bm = BlackMarket();
            if (RunSession.Active)
            {
                LastResult = "夜行里";
                ProbeLog.Line("[担保函] 夜行途中双击，不理（黑市 " + (bm != null ? bm.GetReputation().ToString() : "读不到") + "）");
                return;
            }
            if (bm == null) { LastResult = "读不到声望"; ProbeLog.Line("[担保函] 读不到黑市声望，不理"); return; }
            int before = bm.GetReputation();
            double exact = bm.GetReputationExact();
            if (exact >= 0)
            {
                LastResult = "用不上";
                Toast.Info(Loc.T("nightrun.guarantee.no_use"));
                ProbeLog.Line("[担保函] 双击：黑市 " + before + "，不低于 0，用不上，不销毁");
                return;
            }

            if (before < 0) StoreReputation.ModReputationRaw(StoreReputation.FACTION_BLACK_MARKET, -before, true);
            double rest = bm.GetReputationExact();
            if (rest < 0) bm.ModReputationRaw(-rest);
            item.Destroy();
            UsedCount++;
            LastResult = "用上了";
            ProbeLog.Line("[担保函] 双击：黑市 " + before + "（精确 " + exact.ToString("0.##") + "）→ " + bm.GetReputation() + "，担保函用掉；黑名单 "
                + StoreReputation.IsPerkUnlocked("BM_DISTRUSTED") + "、无法参保 " + StoreReputation.IsPerkUnlocked("BM_UNINSURABLE"));
        }


        public static void Tip(TipSink b, GameItem item)
        {
            if (b == null || item == null || item.identifier != Id || RunSession.Active) return;
            b.AddLine(Loc.T("nightrun.guarantee.hint"), color: RenderHandler.ColorPalette.LightBlue, home: true);
        }
    }
}
