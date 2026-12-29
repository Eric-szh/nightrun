#if NR_RELEASE
using System;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{



    internal static class DevAutoTest
    {
        public static bool Active { get { return false; } }
        public static string Suite { get { return ""; } }
        public static void Boot() { }
        public static void AfterLoad() { }
    }

    internal static class DevInspect
    {
        public static bool Running { get { return false; } }
        public static bool Pending { get { return false; } }
        internal static bool KeepAfterLeave { get { return false; } }
        public static string CurrentSuite { get { return ""; } }
        internal static string KitSuiteNow { get { return null; } }
        public static void Stop(string why) { }
    }

    internal static class DevLayoutExport
    {
        public static void Boot() { }
        internal static void NoteFloat(Component t, float rise) { }
        internal static void NoteTipLayer(Component layer) { }
        internal static void MarkWhole(RectTransform t, string kind, string name, string text) { }
        internal static void ClearMarks(string kind) { }
        internal static void Mark(RectTransform root, float x, float y, float w, float h, string kind, string name, string text) { }
        internal static string ItemWhere(GameItem item) { return ""; }
    }

    internal static class DevStage
    {
        internal static bool On { get { return false; } }
        internal static void HookVanillaInput() { }
    }

    internal static class DevPanel
    {
        public static void Schedule() { }
        public static void RefreshIfOpen() { }
        public static void RefreshIfStale() { }
    }

    internal static class DevProbe
    {
        public static void Begin() { }
        public static void End() { }
    }

    internal static class DevRegress
    {
        internal static bool VideoGun { get { return false; } }
        internal static bool VideoSneak { get { return false; } }
        internal static void BeforeCapture(Battle b) { }
    }

    internal static class DevScenario { public static void Snapshot(string when) { } }
    internal static class DevWindowOnly { public static void Boot() { } }
    internal static class DevLocalePatch { public static void BootFromCommandLine() { } }
    internal static class DevJump { public static void Open() { } }
    internal static class DevKitSuites { internal static bool Has(string suite) { return false; } }
    internal static class DevSpots { internal static bool InGun(GameItem item) { return false; } }

    internal static partial class GameBridge
    {
        private static void DevGroundPin(GameItem item) { }
        internal static bool DevToGround(GameItem item, params GameItem[] keep) { return false; }
    }

    internal static partial class RunSession
    {
        private static Action<Battle> DevAfterBattleBuilt { get { return null; } set { } }
        private static bool DevSiteAlerted { get { return false; } set { } }
    }
}
#endif
