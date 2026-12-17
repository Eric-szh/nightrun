using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class Cheats
    {
        internal const string TestKitId = "nightrun_testkit";

        internal static bool God, OneShot;
#if !NR_RELEASE

        internal static bool DevForce;
#endif
#if !NR_RELEASE

        internal static void DevLookFor(string id) { _devId = id; _kit = -1; }
        private static string _devId;
        private static string KitId { get { return _devId ?? TestKitId; } }
#else
        private const string KitId = TestKitId;
#endif
        private static int _kit = -1;

        internal static bool TestKitLoaded
        {
            get
            {
                if (_kit < 0)
                {
                    List<LoadedMod> mods = ModLoader.Mods;
                    if (mods == null) return false;
                    _kit = 0;
                    foreach (LoadedMod m in mods)
                        if (m != null && m.Manifest != null && m.Manifest.ID == KitId && m.IsEnabled) _kit = 1;
                    ProbeLog.Line("[试玩开关] 测试小 mod " + (_kit == 1 ? "加载着" : "没加载"));
                }
                return _kit == 1;
            }
        }

        internal static bool Allowed
        {
            get
            {
#if !NR_RELEASE
                if (DevForce) return true;
#endif
                return TestKitLoaded;
            }
        }


        internal static void Apply(Battle b)
        {
            if (b == null) return;
            bool god = God && Allowed, one = OneShot && Allowed;
            bool turnedOn = god && !b.CheatGod;
            b.CheatGod = god;
            b.CheatOneShot = one;
            if (turnedOn) b.CheatSweep();
            if ((god || one) && DataRec.Current != null) ProbeLog.Try("试玩开关：这一趟不记数据", DataRec.DropCheatTrip);
        }
    }
}
