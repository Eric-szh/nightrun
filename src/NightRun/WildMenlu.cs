using NightRun.Rules;

namespace NightRun
{




    internal static class WildMenlu
    {
        internal const string UpgradeId = "nightrun.menlu_buy";

        private const string StepsKey = "nightrun.menlu_n", DayKey = "nightrun.menlu_day";

        private static int Today() { return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0; }

        private static int Steps()
        {
            return Calm.Steps(ModHelper.GetModDataInt(NightRunMod.Id, StepsKey, 0), ModHelper.GetModDataInt(NightRunMod.Id, DayKey, 0), Today(), RunSession.Config);
        }


        public static void Register()
        {
            ModHelper.AddNetworkUpgrade(
                NightRunMod.Id,
                UpgradeId,
                RunSession.Config.MenluBaseCost,
                "nightrun",
                () => Loc.T("nightrun.menlu.name"),
                () => Loc.T("nightrun.menlu.wild_desc"),
                () => ProbeLog.Try("门路：买下", Bought),
                subtitleLabel: () => Loc.T("nightrun.insure.subtitle"),
                iconKey: NightRunMod.Id + ":" + MenluItem.Sprite + "_icon");
            Sync();
        }

        public static void Sync()
        {
            NetworkUpgrade nu = ModHelper.GetNetworkUpgrade(UpgradeId);
            if (nu == null) return;
            nu.cost = Menlu.Price(Steps(), RunSession.Config);
            nu.cooldownDuration = 0;
            nu.cooldownCurrent = 0;
            nu.isRepeatable = true;
            nu.state = 1;
        }

#if !NR_RELEASE

        internal static System.Collections.Generic.List<GameItem> DevBuy()
        {
            _devBought.Clear();
            Bought();
            return new System.Collections.Generic.List<GameItem>(_devBought);
        }

        private static readonly System.Collections.Generic.List<GameItem> _devBought = new System.Collections.Generic.List<GameItem>();
#endif


        private static void Bought()
        {
            int steps = Steps() + 1;
            ModHelper.SetModDataInt(NightRunMod.Id, StepsKey, steps);
            ModHelper.SetModDataInt(NightRunMod.Id, DayKey, Today());
            GameItem item = DirectoryMaster.Item(MenluItem.Id, true);
            string where = item != null ? StoreShelf.Restore(item) : "没造出来";
            ProbeLog.Line((item != null ? "" : "!! ") + "[门路] 王尔德处买下一件，放到：" + where + "；涨价步数 " + steps);
#if !NR_RELEASE
            if (item != null) _devBought.Add(item);
#endif
            if (item != null) Toast.Info(Loc.T("nightrun.menlu.bought"));
            Sync();
            ProbeLog.Flush();
        }
    }
}
