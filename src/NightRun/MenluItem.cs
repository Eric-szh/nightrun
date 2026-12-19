using System;
using System.Linq;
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

        private sealed class Hook
        {
            public bool May(GameItem it, GameInventory inv, SlotMarker slot) { return true; }
            public bool Can(GameItem it, GameInventory inv, SlotMarker slot) { return !RunSession.Active; }
            public void On(GameItem it, GameInventory inv, SlotMarker slot)
            {
                ProbeLog.Try("门路：双击", () => { if (!RunSession.Active) MenluWindow.Open(it); });
                ProbeLog.Flush();
            }
        }

        private static readonly Hook Instance = new Hook();

        public static bool Has(GameItem item)
        {
            Action<GameItem, GameInventory, SlotMarker> f = item != null ? item.onActivateSlotItemFunc : null;
            return f != null && f.GetInvocationList().Any(d => d.Target == Instance);
        }


        public static bool Attach(GameItem item)
        {
            if (item == null || item.identifier != Id || Has(item)) return false;
            item.mayActivateSlotItemFunc = Instance.May;
            item.canActivateSlotItemFunc = Instance.Can;
            item.onActivateSlotItemFunc = Instance.On;
            return true;
        }


        public static void Tip(TipSink b, GameItem item)
        {
            if (b == null || item == null || item.identifier != Id || RunSession.Active) return;
            b.AddLine(Loc.T("nightrun.menlu.hint"), color: RenderHandler.ColorPalette.LightBlue, home: true);
        }
    }
}
