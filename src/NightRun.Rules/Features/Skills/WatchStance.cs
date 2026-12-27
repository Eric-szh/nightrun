using System;

namespace NightRun.Rules
{





    public static class WatchStance
    {
        private static bool Grant(Unit u, out int ease)
        {
            HandFx f = u != null ? u.UtilityHand : null;
            ease = f != null ? f.WatchEase : 0;
            return f != null && f.WatchFree;
        }


        private static bool Noted(Unit u) { return u != null && u.HandUse != null && u.HandUse.FreeWatch; }

        private static int Less(RulesConfig c, int ease) { return Math.Max(0, c.WatchHitPenalty - ease); }


        public static bool FreeNow(Unit u, int round)
        {
            int ease;
            return Grant(u, out ease) && u.WalkedRound != round;
        }


        public static void Note(Unit u, int round)
        {
            bool free = FreeNow(u, round);
            if (free && u.HandUse == null) u.HandUse = new HandUse();
            if (u.HandUse != null) u.HandUse.FreeWatch = free;
        }


        public static bool On(Unit u, int round)
        {
            int ease;
            return u.Watching && !(Noted(u) && (u.WalkedRound == round || !Grant(u, out ease)));
        }


        public static int Penalty(Unit u, RulesConfig c)
        {
            int ease;
            return Noted(u) && Grant(u, out ease) ? Less(c, ease) : c.WatchHitPenalty;
        }


        public static int PenaltyNow(Unit u, int round, RulesConfig c)
        {
            if (On(u, round)) return Penalty(u, c);
            int ease;
            return Less(c, FreeNow(u, round) && Grant(u, out ease) ? ease : 0);
        }
    }
}
