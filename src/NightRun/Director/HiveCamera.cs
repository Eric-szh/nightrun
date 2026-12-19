using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Step calls FollowEvent before the actual animation. Leave combat, timings,
    // playback, player movement and the input/zoom handlers entirely native.
    [HarmonyPatch("NightRun.BattleView", "FollowEvent", MethodType.Normal)]
    internal static class HiveCameraFollow
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static bool Prefix(Battle ____b, BattleEvent __0)
        {
            if (!HiveCommand.InDistrict(____b)) return true;
            // Damage on the player is also animated, even if the player did not move.
            return __0.Type == EventType.Moved && ____b.Find(__0.UnitId)?.IsAlly == true;
        }
    }

    [HarmonyPatch("NightRun.BattleView", "FinishPlayback", MethodType.Normal)]
    internal static class HiveCameraFinish
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [ThreadStatic] internal static Battle Hold;

        private static void Prefix(Battle ____b, List<BattleEvent> ____queue, out Battle __state)
        {
            __state = Hold;
            Hold = null;
            if (!HiveCommand.InDistrict(____b) || ____b.Player == null || ____queue == null) return;
            // StopPlayback clears the queue before the native end-of-playback
            // EnsureVisible(player.Pos) call. Preserve that call for actual player
            // movement, including when animations are skipped or fast-forwarded.
            foreach (var e in ____queue)
                if (e.Type == EventType.Moved && e.UnitId == ____b.Player.Id) return;
            Hold = ____b;
        }

        private static void Finalizer(Battle __state) => Hold = __state;
    }

    [HarmonyPatch("NightRun.BattleView", "EnsureVisible", MethodType.Normal)]
    internal static class HiveCameraReturn
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        private static bool Prefix(Battle ____b, Pos __0) =>
            HiveCameraFinish.Hold == null || !ReferenceEquals(HiveCameraFinish.Hold, ____b)
            || ____b.Player == null || __0 != ____b.Player.Pos;
    }
}

