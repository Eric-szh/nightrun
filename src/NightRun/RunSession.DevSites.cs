#pragma warning disable CS0618
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {
        internal static string PrizeScavKey { get { return Sites.Find(Sites.ScavId).Boss.PrizeKey; } }
        internal static string PrizeRatKey { get { return Sites.Find(Sites.RatId).Boss.PrizeKey; } }
        internal static string PrizeDenKey { get { return Sites.Find(Sites.DenId).Boss.PrizeKey; } }
        internal static string PrizeCartelKey { get { return Sites.Find(Sites.CartelId).Boss.PrizeKey; } }
        internal static string PrizeUpperKey { get { return Sites.Find(Sites.UpperId).Boss.PrizeKey; } }
        internal static string UpperClearedKey { get { return Sites.Find(Sites.UpperId).Boss.ClearedKey; } }
        internal static int DevCartelJunk { get { return GroundJunkAt(Sites.CartelId); } }


        private static LocationCard DevStageSite() { return TargetBoard.ById(Sites.ScavId) ?? TargetBoard.FirstOpen(); }


        private static LocationCard DevBountySite() { return TargetBoard.ById(Sites.DenId); }
    }
}
