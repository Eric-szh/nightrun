using System;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // RunSession writes RoomMemory before it closes BattleView. Finish a
    // pending disassembly panel before that snapshot. The native session
    // alone decides whether the route advances, awards loot or sends us home.
    internal static class RoomLog {
        internal static void Before(Battle battle,RouteNode node){
            if(HiveStrip.Playback!=0||node==null||!HiveCommand.InDistrict(battle)||Practice.Is(battle))return;
            var p=HiveStrip.Live;
            if(p?.Room==battle&&p.Strip.Open)HiveStrip.LeaveRoom();
        }
    }
}