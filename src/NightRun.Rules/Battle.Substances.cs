using System;

namespace NightRun.Rules
{







    public sealed partial class Battle
    {

        private bool PainLocked(Unit t) { return t.IsAlly && ((CheatGod && IsYou(t)) || (PerkNoPain && IsYou(t)) || (t.Intake != null && t.Intake.PainLocked)); }


        public int BoozeMelee(WeaponSpec w) { return w != null && w.Damage > 0 && ActingAlly.Intake != null ? ActingAlly.Intake.RoomBooze * Cfg.AlcoholMeleePerLayer : 0; }


        public int SmokeHit { get { return ActingAlly.Intake != null ? ActingAlly.Intake.RoomSmoke * Cfg.CigaretteShotHit : 0; } }


        private void IntakeRoundPassed()
        {
            foreach (Unit p in Allies)
                if (p.Intake != null) p.Intake.RoundPassed(Cfg);
        }





        private void IntakeTurnEnded()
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
            if (p.Hp <= 0 && !p.Down) { p.Hp = 0; AfterHpLoss(p); }
        }





        private void HoldSurvives()
        {
            foreach (Unit p in Allies)
                if (p.Intake != null && p.Intake.Holding(Round) && p.Hp <= 0 && !p.Down) p.Hp = 1;
        }


        private bool HoldsOn(Unit t)
        {
            return t.IsAlly && !_noHold && t.Intake != null && t.Intake.Holding(Round);
        }


        private bool _noHold;


        internal int PlayerNumbCut(Unit t) { return t.IsAlly && t.Intake != null ? t.Intake.NumbCut(Cfg) : 0; }


        internal int DreamMoveBonus(Unit u) { return u.IsAlly && u.Intake != null ? u.Intake.MoveBonus(Cfg) : 0; }




        private bool _swinging;

        private int _swingCost;


        private bool UsesCaffeineAp(Unit p, int apLeft)
        {
            return p.CaffeineRound == Round && p.CaffeinePoints > 0 && (p.CaffeineSwings > 0 || apLeft < p.CaffeinePoints);
        }


        private void CaffeineSwing()
        {
            if (UsesCaffeineAp(ActingAlly, ActingAlly.AP)) ActingAlly.CaffeineSwings++;
            _swinging = true;
        }





        internal int CaffeineJitter(Unit u)
        {
            if (!u.IsAlly) return 0;
            if (_swinging) return u.CaffeineRound == Round ? u.CaffeineSwings * Cfg.CaffeineHitPenalty : 0;
            if (AllyActing) return 0;
            int cost = _swingCost > 0 ? _swingCost : Cfg.CostAttack;
            return UsesCaffeineAp(u, u.AP - cost) ? (u.CaffeineSwings + 1) * Cfg.CaffeineHitPenalty : 0;
        }





        private bool DoNaloxone(Unit actor, bool dry, out string why)
        {
            why = null;
            Unit p = actor;
            int shotCost = FirstAidCost(p, Cfg.NaloxoneCost);
            if (!NeedAp(shotCost, out why)) return false;
            if (p.Items[(int)ItemKind.Naloxone] <= 0) { why = "noitem"; return false; }
            if (p.Intake == null || !p.Intake.NaloxoneUseful) { why = "useless"; return false; }
            if (dry) return true;
            if (shotCost == 0 && Cfg.NaloxoneCost > 0) SpendFirstAid(p);
            p.AP -= shotCost;
            p.Items[(int)ItemKind.Naloxone]--;
            if (p.Intake == null) p.Intake = new Intake();
            p.Intake.Naloxone(Cfg);
            Emit(EventType.ItemUsed, p.Id, 0, (int)ItemKind.Naloxone, p.Pos, p.Pos);
            if (p.Hp <= 0 && !p.Down) { p.Hp = 0; AfterHpLoss(p); }
            return true;
        }






        private bool DoIngest(Unit actor, BattleAction a, bool dry, out string why)
        {
            Dose d = a.Dose;
            Unit p = actor;
            if (d == null) { why = "noitem"; return false; }
            if (Substances.BetweenRoomsOnly(d.Item)) { why = "between"; return false; }
            bool pill = d.Item == ItemKind.Caffeine;
            bool kick = !pill && PillboxFree(d.Item);
            int cost = pill ? Cfg.CaffeineCost : kick ? 0 : Cfg.SubstanceCost * (d.Fx.Unappetizing ? Cfg.UnappetizingApMul : 1);
            if (!NeedAp(cost, out why)) return false;
            if (p.Items[(int)d.Item] <= 0) { why = "noitem"; return false; }
            if (pill && p.CaffeineRound == Round) { why = "again"; return false; }
            if (d.Item == ItemKind.Liquid && d.Ml <= 0) { why = "full"; return false; }
            if (dry) return true;

            p.AP -= cost;
            if (d.Item != ItemKind.Liquid || d.Emptied) p.Items[(int)d.Item]--;
            if (p.Intake == null) p.Intake = new Intake();

            if (d.Caffeine > 0 && p.CaffeineRound == Round) d = d.WithoutCaffeine();
            int pain = p.Pain;
            IntakeResult r = Substances.Take(d, ref pain, p.Needs, p.Intake, true, Round, Cfg, _drink);
            p.Pain = pain;
            if (pill) Emit(EventType.ItemUsed, p.Id, d.CaffeineClean ? -d.Caffeine : d.Caffeine, (int)d.Item, p.Pos, p.Pos);
            else Emit(EventType.Dosed, p.Id, r.Relief, (int)d.Item, new Pos(d.Ml, r.Void ? 2 : r.Cleared ? 1 : 0), p.Pos);
            if (r.HitAdded > 0) Emit(EventType.Tipsy, p.Id, p.Intake.BoozeHit(Cfg), r.HitAdded, p.Pos, p.Pos);
            if (r.LockRoom) Emit(EventType.PainLocked, p.Id, 0, 0, p.Pos, p.Pos);
            else if (r.LockRounds > 0) Emit(EventType.PainLocked, p.Id, 0, r.LockRounds, p.Pos, p.Pos);
            if (r.Hold) Emit(EventType.Holding, p.Id, 0, p.Intake.FantaHoldUntil, p.Pos, p.Pos);
            if (d.DreamDust > 0) Emit(EventType.Hasted, p.Id, p.Intake.DreamLayers, p.Intake.MoveBonus(Cfg), p.Pos, p.Pos);
            if (d.Oxymo > 0) Emit(EventType.Numbed, p.Id, p.Intake.LockRounds, p.Intake.NumbCut(Cfg), p.Pos, p.Pos);
            if (r.Daze > 0) Emit(EventType.Dazed, p.Id, p.Intake.Daze, r.Daze, p.Pos, p.Pos);

            if (d.Caffeine > 0)
            {
                int ap = d.Caffeine * Cfg.CaffeineAp;
                p.AP += ap;
                p.CaffeineRound = Round;
                p.CaffeineGiven = ap;
                p.CaffeinePoints = d.CaffeineClean ? 0 : ap;
                p.CaffeineSwings = 0;
                if (!pill) Emit(EventType.Caffeinated, p.Id, d.Caffeine, ap, p.Pos, p.Pos);
            }
            else if (pill) p.CaffeineRound = Round;

            if (r.OverdoseHp > 0)
            {
                p.Hp -= r.OverdoseHp;
                Emit(EventType.OverSafe, p.Id, p.Intake.MildPoison, r.OverdoseHp, p.Pos, p.Pos);
                AfterHpLoss(p);
            }
            if (d.Steroid) p.MaxHp = Cfg.PlayerMaxHp + Cfg.SteroidMaxHp;
            if (r.Cured) Flavored(p, FoodWord.Charcoal, 0);
            if (d.ImmuneSerum) Flavored(p, FoodWord.Serum, Cfg.ImmuneSerumRooms);
            if (d.Steroid) Flavored(p, FoodWord.Steroid, Cfg.SteroidRooms);
            if (d.Kcal > 0 && p.Needs != null) Emit(EventType.Nourished, p.Id, d.Kcal, r.KcalGained, p.Pos, p.Pos);
            if (r.Water.Ml > 0)
            {
                int hpLost = 0;
                if (r.Water.HpLost > 0)
                {
                    int after = Math.Max(Math.Min(p.Hp, Cfg.NeedsHpFloor), p.Hp - r.Water.HpLost);
                    hpLost = p.Hp - after;
                    p.Hp = after;
                }
                Emit(EventType.Drank, p.Id, r.Water.Gained, r.Water.Ml, new Pos((int)r.Water.Grade, hpLost), p.Pos);
                if (r.Water.GotSick) Emit(EventType.FellSick, p.Id, 0, r.Water.SickChance >= 100 ? 1 : 0, p.Pos, p.Pos);
                if (r.Water.GotPoisoned) Emit(EventType.Poisoned, p.Id, 0, 0, p.Pos, p.Pos);
            }
            if (r.GotPoisoned) Emit(EventType.Poisoned, p.Id, 0, 0, p.Pos, p.Pos);
            FlavorEvents(p, r.Fx);
            if (r.Lethal && !p.Down && !IsOver)
            {
                Emit(EventType.Overdosed, p.Id, 0, d.Lethal, p.Pos, p.Pos);
                p.Hp = 0;
                _noHold = true;
                AfterHpLoss(p);
                _noHold = false;
            }
            if (kick && !p.Down && !IsOver) PillboxKick(p);
            return true;
        }
    }
}
