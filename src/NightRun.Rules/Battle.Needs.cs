using System;

namespace NightRun.Rules
{








    public sealed partial class Battle
    {
        private Rng _drink;

        private static Rng DrinkRng(ulong seed) { return new Rng(seed ^ 0x2545F4914F6CDD1DUL); }





        public int NeedsHitPenalty(Unit u)
        {
            if (u == null || !u.IsAlly) return 0;
            return (u.Needs != null ? u.Needs.HitPenalty(Cfg) : 0) + (u.Intake != null ? u.Intake.BoozeHit(Cfg) : 0);
        }


        private void NeedsRoundStart(Unit p)
        {
            if (p.Needs == null) return;
            p.Needs.RoundPassed(Cfg);
            int loss = p.Needs.ApLoss(Cfg);
            if (loss > 0) p.AP = Math.Max(0, p.AP - loss);
        }





        private bool DoEat(Unit actor, BattleAction a, bool dry, out string why)
        {
            Unit p = actor;
            if (p.Needs == null) { why = "off"; return false; }
            if (!NeedAp(Cfg.CostOther, out why)) return false;
            if (p.Items[(int)ItemKind.Food] <= 0) { why = "noitem"; return false; }
            if (!p.Needs.CanEat(a.Amount, Cfg, out why)) return false;
            if (dry) return true;
            p.AP -= Cfg.CostOther;
            p.Items[(int)ItemKind.Food]--;
            int gained = p.Needs.Eat(a.Amount, Cfg);
            Emit(EventType.Ate, p.Id, a.Amount, gained, p.Pos, p.Pos);
            return true;
        }







        private bool DoDrink(Unit actor, BattleAction a, bool dry, out string why)
        {
            Unit p = actor;
            if (p.Needs == null) { why = "off"; return false; }
            if (!NeedAp(Cfg.CostOther, out why)) return false;
            if (p.Items[(int)ItemKind.Water] <= 0) { why = "noitem"; return false; }
            WaterGrade g = (WaterGrade)a.Grade;
            if (!p.Needs.CanDrink(a.Amount, g, a.Whole, Cfg, out why)) return false;
            if (dry) return true;
            DrinkResult r = p.Needs.Drink(a.Amount, g, a.Whole, Cfg, _drink, a.Harm, p.Intake != null && p.Intake.Immune);
            if (r.Ml <= 0) { why = "full"; return false; }
            p.AP -= Cfg.CostOther;
            if (a.Whole || r.Ml >= a.Amount) p.Items[(int)ItemKind.Water]--;
            int hpLost = 0;
            if (r.HpLost > 0)
            {
                int after = Math.Max(Math.Min(p.Hp, Cfg.NeedsHpFloor), p.Hp - r.HpLost);
                hpLost = p.Hp - after;
                p.Hp = after;
            }
            Emit(EventType.Drank, p.Id, r.Gained, r.Ml, new Pos((int)r.Grade, hpLost), p.Pos);
            if (r.GotSick) Emit(EventType.FellSick, p.Id, 0, r.SickChance >= 100 ? 1 : 0, p.Pos, p.Pos);
            if (r.GotPoisoned) Emit(EventType.Poisoned, p.Id, 0, 0, p.Pos, p.Pos);

            if (a.Boost > 0)
            {
                int before = p.Stamina;
                p.Stamina = Math.Max(before, Math.Min(StaminaCap, p.Stamina + a.Boost));
                if (p.Stamina > before) Emit(EventType.Energized, p.Id, 0, p.Stamina - before, p.Pos, p.Pos);
            }
            return true;
        }


        public int DrinkMlNow(int available, WaterGrade g, bool whole) { return ActingAlly.Needs == null ? 0 : ActingAlly.Needs.DrinkMl(available, g, whole, Cfg); }
    }
}
