using System;

namespace NightRun.Rules
{




    internal static class SmallRoom
    {

        internal static Battle Open(string[] map, Loadout lo, GunBook guns, ulong seed, bool still = true)
        {
            var b = new Battle(new RoomSetup { Map = map, Loadout = lo }, guns.Cfg, seed, guns);
            if (still) foreach (Unit u in b.Units) if (!u.IsAlly) StandStill(u);
            return b;
        }


        private static void StandStill(Unit u)
        {
            u.Mood = Mood.Hostile; u.FeelsPain = false; u.Brain = null; u.Gun = null; u.MeleeStyle = 0;
            u.Intent = new Intent { Kind = IntentKind.Wait, Dest = u.Pos };
        }


        internal static BattleAction? Ready(string why, int hand)
        {
            return why == "jammed" ? BattleAction.ClearJam(hand)
                : why == "empty" ? BattleAction.Reload(hand)
                : why == "bolt" ? BattleAction.Bolt(hand) : (BattleAction?)null;
        }
    }
}
