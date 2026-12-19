using System;

namespace NightRun.Rules
{




    public struct HitOdds
    {
        public int A, G, P;





        public static HitOdds Of(int open, double dodge, int lo, int hi)
        {
            var o = new HitOdds();
            int g = (int)Math.Round(dodge);
            o.A = Math.Max(lo, Math.Min(hi, open - Math.Min(0, g)));
            if (g > 0 && o.A > 0) o.G = Math.Max(0, Math.Min(g, 100 * (o.A - lo) / o.A));
            o.P = Both(o.A, o.G);
            return o;
        }


        public static int Both(int a, int g) { return (a * (100 - g) + 50) / 100; }
    }

    public sealed partial class Battle
    {
        private HitOdds YourOdds(int open, double dodge, Unit target) { return HitOdds.Of(open, dodge, HitFloorVs(target), YourHitCap()); }

        private HitOdds FoeOdds(int open, double dodge, Unit shooter, Unit target)
        {
            if (_mercSureHit && shooter != null && !shooter.IsAlly) return new HitOdds { A = 100, P = 100 };
            return HitOdds.Of(open, dodge, HitFloorVs(target), Cfg.HitMax + ArmorCapCut(shooter));
        }

        private HitOdds OddsFor(Unit shooter, int open, double dodge, Unit target)
        {
            return shooter.IsAlly ? YourOdds(open, dodge, target) : FoeOdds(open, dodge, shooter, target);
        }


        private HitOdds ShotOddsAt(Unit shooter, Pos stand, WeaponSpec w, Pos at, int layers, int m)
        {
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, at, layers, m);
            return OddsFor(shooter, h.Open, h.Dodge, UnitAt(at));
        }





        internal bool RollBoth(Unit shooter, Unit t, HitOdds o, out int roll)
        {
            int dodgeRoll;
            return RollBothSeen(shooter, t, o, out roll, out dodgeRoll);
        }


        internal bool RollBothSeen(Unit shooter, Unit t, HitOdds o, out int roll, out int dodgeRoll)
        {
            dodgeRoll = -1;
            roll = GunRoll(shooter, o.A);
            if (roll >= o.A) return false;
            if (!RollDodge(o.G, out dodgeRoll)) return true;
            if (t != null) t.DodgesTaken++;
            return false;
        }

        private bool RollDodge(int g) { int roll; return RollDodge(g, out roll); }


        private void MarkDodged(int dodgeRoll)
        {
            if (dodgeRoll < 0 || !RecordEvents || Events.Count == 0) return;
            BattleEvent e = Events[Events.Count - 1];
            e.Outcome = (int)ShotOutcome.Dodge;
            Events[Events.Count - 1] = e;
        }

        private bool RollDodge(int g, out int roll)
        {
            roll = -1;
            if (g <= 0) return false;
            roll = _spread.Next(100);
            return roll < g;
        }
    }
}
