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






        internal Unit ShieldFor(Unit by, Unit target) { return ShieldFor(by, target, null); }


        internal Unit ShieldFor(Unit by, Unit target, System.Func<Unit, bool> down)
        {
            if (target == null || !target.Shields || target.Down || target.Body != BodyState.Up) return null;
            if (Cheb(by.Pos, target.Pos) <= 1) return null;
            Unit best = null;
            int bestD = int.MaxValue;
            foreach (Unit a in Units)
            {
                if (!IsShieldAlly(target, a) || Cheb(target.Pos, a.Pos) != 1 || down != null && down(a)) continue;
                int d = Grid.RangeCells(by.Pos, a.Pos);
                if (best == null || d < bestD || (d == bestD && a.Id < best.Id)) { best = a; bestD = d; }
            }
            return best;
        }
        public Unit ShieldFor(Unit target) { return ShieldFor(Player, target); }
    }
}
