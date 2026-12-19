using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    [HarmonyPatch("NightRun.BattleView","Refresh",MethodType.Normal)]
    internal static class SceneRefresh
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [ThreadStatic] internal static Battle Speech;
        static bool Prefix(bool __0,Battle ____b) =>
            __0 || Speech==null || !ReferenceEquals(Speech,____b);
    }
    // BattleView.LogEnemies synchronously emits the changed rows. Harmony
    // supplies the displayed battle, so there is no member lookup per enemy.
    [HarmonyPatch("NightRun.BattleView", "LogEnemies", MethodType.Normal)]
    internal static class EnemyLogBatch
    {
        internal struct Scope
        {
            internal Battle Battle;
        }

        [ThreadStatic] internal static Scope Active;

        static bool Prepare()
        {
        if (DirectorHost.UseLegacy) return false;
            var view = typeof(Battle).Assembly.GetType(Practice.View);
            return view != null && AccessTools.Method(view, "LogEnemies", Type.EmptyTypes) != null &&
                AccessTools.Field(view, "_b") != null;
        }

        static void Prefix(Battle ____b, out Scope __state)
        {
            __state = Active;
            Active = default;
            if (!Director.HiveAvailable || !HiveCommand.InDistrict(____b)) return;
            try
            {
                if (!ReferenceEquals(____b, HiveLog.Current())) return;
                Active = new Scope { Battle = ____b };
            }
            catch (Exception) { /* Leave the native log and individual line checks intact. */ }
        }

        static void Finalizer(Scope __state)
        {
            Active = __state;
        }
    }
}
