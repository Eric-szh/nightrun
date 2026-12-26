#if !NR_RELEASE
using System;

namespace NightRun.Rules
{




    public static class DevTaker
    {
        private static int[] _ids = new int[0];
        private static BulletTaker[] _was;

        public static void On(params int[] ids)
        {
            Off();
            _ids = ids;
            _was = BulletTaker.All;
            BulletTaker.All = new BulletTaker[_was.Length + 1];
            _was.CopyTo(BulletTaker.All, 0);
            BulletTaker.All[_was.Length] = new Stunned();
        }

        public static void Off()
        {
            if (_was != null) BulletTaker.All = _was;
            _was = null;
        }

        private sealed class Stunned : BulletTaker
        {
            internal override bool Covers(Battle b, TakeAsk a) { return !a.By.IsAlly && a.At.Id == b.Hero.Id && !a.Passed; }
            internal override bool Takes(Battle b, TakeAsk a, Unit u)
            {
                return Array.IndexOf(_ids, u.Id) >= 0 && !u.Down && u.Body == BodyState.Up && u.StunTurns > 0 && Battle.Cheb(a.Cell, u.Pos) == 1;
            }
            internal override int Far(Battle b, TakeAsk a, Unit u) { return b.Grid.RangeCells(a.Cell, u.Pos); }
        }
    }
}
#endif
