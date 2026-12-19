using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Step calls FollowEvent before the actual animation. Leave combat, timings,
    // playback, player movement and the input/zoom handlers entirely native.
    internal static class HiveCameraFollow
    {
        internal static bool Allow(Battle battle, BattleEvent e)
        {
            if (!HiveCommand.InDistrict(battle)) return true;
            // Damage on the player is also animated, even if the player did not move.
            return e.Type == EventType.Moved && battle.Find(e.UnitId)?.IsAlly == true;
        }
    }

    internal static class HiveCameraFinish
    {
        [ThreadStatic] internal static Battle Hold;

        internal static void Before(Battle battle, List<BattleEvent> sourceQueue, out Battle state)
        {
            state = Hold;
            Hold = null;
            if (!HiveCommand.InDistrict(battle) || battle.Player == null || sourceQueue == null) return;
            // StopPlayback clears the queue before the native end-of-playback
            // EnsureVisible(player.Pos) call. Preserve that call for actual player
            // movement, including when animations are skipped or fast-forwarded.
            foreach (var e in sourceQueue)
                if (e.Type == EventType.Moved && e.UnitId == battle.Player.Id) return;
            Hold = battle;
        }

        internal static void Restore(Battle state) => Hold = state;
    }

    internal static class HiveCameraReturn
    {
        internal static bool Allow(Battle battle, Pos c) =>
            HiveCameraFinish.Hold == null || !ReferenceEquals(HiveCameraFinish.Hold, battle)
            || battle.Player == null || c != battle.Player.Pos;
    }
}
