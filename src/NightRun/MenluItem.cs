using NightRun.Rules;

namespace NightRun
{






    internal static class MenluItem
    {
        public const string Id = "nightrun.menlu";
        public const string Sprite = "nightrun_menlu";


        private const string OutDayKey = "nightrun.out_day";


        private static int _devOutDay = -1;

        private static bool InMemory { get { return DevAutoTest.Active || DevInspect.Running; } }

        public static void NoteDeparted()
        {
            if (StoreStation.Instance == null) return;
            if (InMemory) { _devOutDay = StoreStation.Instance.dayCounter; return; }
            ModHelper.SetModDataInt(NightRunMod.Id, OutDayKey, StoreStation.Instance.dayCounter);
        }

        public static bool WentTonight
        {
            get
            {
                if (StoreStation.Instance == null) return false;
                int day = InMemory ? _devOutDay : ModHelper.GetModDataInt(NightRunMod.Id, OutDayKey, -1);
                return day == StoreStation.Instance.dayCounter;
            }
        }

#if !NR_RELEASE
        internal static void DevForgetOut() { _devOutDay = -1; }
#endif

        public static GameItem Make()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, Sprite);
            item.name = Loc.T("nightrun.menlu.name");
            item.shortDescription = Loc.T("nightrun.menlu.desc");
            item.unitValue = new RulesConfig().MenluValue;
            item.SetGameItemType("DOCUMENT");
            AudioHelper.InitCartonCard(item);
            Attach(item);
            return item;
        }

        private static readonly ShopUse Hook = new ShopUse(Id, "门路", it => { if (!RunSession.Active) MenluWindow.Open(it); });
        public static bool Has(GameItem item) { return Hook.Has(item); }
        public static bool Attach(GameItem item) { return Hook.Attach(item); }


        public static void Tip(TipSink b, GameItem item)
        {
            if (b == null || item == null || item.identifier != Id || RunSession.Active) return;
            b.AddLine(Loc.T("nightrun.menlu.hint"), color: RenderHandler.ColorPalette.LightBlue, home: true);
        }
    }
}
