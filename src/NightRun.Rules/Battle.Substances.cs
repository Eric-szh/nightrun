using System;

namespace NightRun.Rules
{







    public sealed partial class Battle
    {

        internal bool PainLocked(Unit t) { return t.IsAlly && ((CheatGod && IsYou(t)) || (PerkNoPain && IsYou(t)) || (t.Intake != null && t.Intake.PainLocked)); }


        internal int BoozeMelee(Unit by, WeaponSpec w) { return w != null && w.Damage > 0 && by.Intake != null ? by.Intake.RoomBooze * Cfg.AlcoholMeleePerLayer : 0; }
        public int BoozeMelee(WeaponSpec w) { return BoozeMelee(Player, w); }


        public int SmokeHit { get { return SmokeHitOf(Player); } }
        internal int SmokeHitOf(Unit by) { return by.Intake != null ? by.Intake.RoomSmoke * Cfg.CigaretteShotHit : 0; }


        internal void IntakeRoundPassed()
        {
            foreach (Unit p in Allies)
                if (p.Intake != null) p.Intake.RoundPassed(Cfg);
        }





        internal void IntakeTurnEnded()
        {
            foreach (Unit p in Allies) IntakeTurnEnded(p);
        }

        private void IntakeTurnEnded(Unit p)
        {
            p.CaffeineGiven = 0; p.CaffeinePoints = 0; p.CaffeineSwings = 0;
            Intake st = p.Intake;
            if (st == null) return;
            if (st.FantaHoldUntil > 0 && st.FantaHoldUntil <= Round) HoldEnds(p);
            if (!IsOver) st.TurnEnded(Round, Cfg);
        }


        private void HoldEnds(Unit p)
        {
            p.Intake.FantaHoldUntil = 0;
            if (p.Hp <= 0 && !p.Down) LoseHp(p, 0, HpLoss.HoldOver);
        }





        private void HoldSurvives()
        {
            foreach (Unit p in Allies)
                if (p.Intake != null && p.Intake.Holding(Round) && p.Hp <= 0 && !p.Down) p.Hp = 1;
        }


        internal bool HoldsOn(Unit t)
        {
            return t.IsAlly && !_noHold && t.Intake != null && t.Intake.Holding(Round);
        }


        private bool _noHold;


        internal int DreamMoveBonus(Unit u) { return u.IsAlly && u.Intake != null ? u.Intake.MoveBonus(Cfg) : 0; }




        private bool UsesCaffeineAp(Unit p, int apLeft)
        {
            return p.CaffeineRound == Round && p.CaffeinePoints > 0 && (p.CaffeineSwings > 0 || apLeft < p.CaffeinePoints);
        }


        internal int CaffeineNthAfter(Unit u, int ap) { return u.IsAlly && UsesCaffeineAp(u, u.AP - ap) ? u.CaffeineSwings + 1 : 0; }


        private int CaffeineSwing(Unit by)
        {
            if (UsesCaffeineAp(by, by.AP)) by.CaffeineSwings++;
            return by.IsAlly && by.CaffeineRound == Round ? by.CaffeineSwings : 0;
        }





        internal int CaffeineJitter(Unit u) { return CaffeineJitter(u, Cfg.CostAttack); }


        private int CaffeineJitter(Unit u, int cost)
        {
            return u.IsAlly && UsesCaffeineAp(u, u.AP - (cost > 0 ? cost : Cfg.CostAttack)) ? (u.CaffeineSwings + 1) * Cfg.CaffeineHitPenalty : 0;
        }


        internal Hitter NextHit(Unit u, int cost) { return new Hitter(u, CaffeineJitter(u, cost)); }

    }
}
