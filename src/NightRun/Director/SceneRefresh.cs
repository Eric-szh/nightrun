using System;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static class SceneRefresh
    {
        [ThreadStatic] internal static Battle Speech;
        internal static bool Allow(bool scene,Battle battle) =>
            scene || Speech==null || !ReferenceEquals(Speech,battle);
    }
    // BattleView.LogEnemies supplies the displayed battle once for the batch.
    internal static class EnemyLogBatch
    {
        internal struct Scope
        {
            internal Battle Battle;
        }

        [ThreadStatic] internal static Scope Active;

        internal static void Before(Battle battle, out Scope state)
        {
            state = Active;
            Active = default;
            if (!Director.HiveAvailable || !HiveCommand.InDistrict(battle)) return;
            try
            {
                if (!ReferenceEquals(battle, HiveLog.Current())) return;
                Active = new Scope { Battle = battle };
            }
            catch (Exception) { /* Leave the native log and individual line checks intact. */ }
        }

        internal static void Restore(Scope state)
        {
            Active = state;
        }
    }
}
