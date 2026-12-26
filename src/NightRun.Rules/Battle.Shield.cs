using System.Collections.Generic;

namespace NightRun.Rules
{









    public sealed partial class Battle
    {




        public bool NextToAlly(Unit u, Pos at)
        {
            foreach (Unit a in Units)
                if (IsShieldAlly(u, a) && Cheb(at, a.Pos) == 1) return true;
            return false;
        }


        internal static int Cheb(Pos a, Pos b) { return System.Math.Max(System.Math.Abs(a.X - b.X), System.Math.Abs(a.Y - b.Y)); }

        private static bool IsShieldAlly(Unit boss, Unit a)
        {
            return a != null && a != boss && !a.IsAlly && !a.Pest && !a.Down && !a.Surrendered && !a.Panicked && a.Body == BodyState.Up;
        }






        internal Unit ShieldFor(Unit by, Unit target, System.Func<Unit, bool> down = null, bool passed = false)
        {
            return target == null ? null : ShieldFor(new TakeAsk(by, target, by.Pos, target.Pos, down, passed));
        }

        internal Unit ShieldFor(TakeAsk a)
        {
            if (a.At.Down || a.At.Body != BodyState.Up) return null;
            foreach (BulletTaker t in BulletTaker.All)
            {
                if (!t.Covers(this, a)) continue;
                Unit best = null;
                int bestD = int.MaxValue;
                foreach (Unit u in Units)
                {
                    if (!t.Takes(this, a, u) || a.Fell(u)) continue;
                    int d = t.Far(this, a, u);
                    if (best == null || d < bestD || (d == bestD && u.Id < best.Id)) { best = u; bestD = d; }
                }
                if (best != null) return best;
            }
            return null;
        }

        public Unit ShieldFor(Unit target) { return ShieldFor(Player, target); }





        private bool AddTakers(Unit by, Unit target, Pos stand, Pos at, List<Unit> who)
        {
            var straight = new TakeAsk(by, target, stand, at, null, false);
            var passed = new TakeAsk(by, target, stand, at, null, true);
            if (ShieldFor(straight) == null && ShieldFor(passed) == null) return false;
            bool apart = false;
            foreach (BulletTaker t in BulletTaker.All)
            {
                bool one = t.Covers(this, straight), two = t.Covers(this, passed);
                apart |= one != two;
                if (one || two) foreach (Unit u in Units) if (t.Takes(this, one ? straight : passed, u) && !who.Contains(u)) who.Add(u);
            }
            return apart;
        }


        internal sealed class MatesTake : BulletTaker
        {
            internal override bool Covers(Battle b, TakeAsk a) { return a.By.IsAlly && a.At.Shields && !a.Close; }
            internal override bool Takes(Battle b, TakeAsk a, Unit u) { return IsShieldAlly(a.At, u) && Cheb(a.Cell, u.Pos) == 1; }
            internal override int Far(Battle b, TakeAsk a, Unit u) { return b.Grid.RangeCells(a.Stand, u.Pos); }
        }
    }


    internal struct TakeAsk
    {
        internal readonly Unit By, At;
        internal readonly Pos Stand, Cell;
        internal readonly bool Passed;
        private readonly System.Func<Unit, bool> _down;
        internal TakeAsk(Unit by, Unit at, Pos stand, Pos cell, System.Func<Unit, bool> down, bool passed) { By = by; At = at; Stand = stand; Cell = cell; _down = down; Passed = passed; }

        internal bool Close { get { return Battle.Cheb(Stand, Cell) <= 1; } }
        internal bool Fell(Unit u) { return _down != null && _down(u); }
    }





    internal abstract class BulletTaker
    {
        internal static BulletTaker[] All = { new Battle.MatesTake(), new HookedState.Taker() };


        internal abstract bool Covers(Battle b, TakeAsk a);

        internal abstract bool Takes(Battle b, TakeAsk a, Unit u);

        internal abstract int Far(Battle b, TakeAsk a, Unit u);
    }
}
