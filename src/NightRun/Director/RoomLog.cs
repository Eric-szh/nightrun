using System;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // RunSession writes RoomMemory before it closes BattleView. Finish a
    // pending disassembly panel before that snapshot. The native session
    // alone decides whether the route advances, awards loot or sends us home.
    [HarmonyPatch("NightRun.RunSession","OnRoomEnded",MethodType.Normal)]
    internal static class RoomLog {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle ____battle,RouteNode ____node){
            if(HiveStrip.Playback!=0||____node==null||!HiveCommand.InDistrict(____battle)||Practice.Is(____battle))return;
            var p=HiveStrip.Live;
            if(p?.Room==____battle&&p.Strip.Open)HiveStrip.LeaveRoom();
        }
    }
}