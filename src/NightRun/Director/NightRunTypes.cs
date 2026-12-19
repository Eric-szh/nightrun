using System;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Keep names literal so the game's scanner can check each reference.
    // Only types are cached. Fields and callbacks use the active room.
    internal static class NightRunTypes {
        internal static readonly Type View = typeof(Battle).Assembly.GetType("NightRun.BattleView"),
            Session = typeof(Battle).Assembly.GetType("NightRun.RunSession"),
            Ui = typeof(Battle).Assembly.GetType("NightRun.Ui"),
            Loot = typeof(Battle).Assembly.GetType("NightRun.LootWindow"),
            Probe = typeof(Battle).Assembly.GetType("NightRun.ProbeLog"),
            Dock = typeof(Battle).Assembly.GetType("NightRun.BagDock");
    }
}
