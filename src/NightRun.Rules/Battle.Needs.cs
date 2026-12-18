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
            int cost = EatCost(a.Fx);
            if (!NeedAp(cost, out why)) return false;
            if (p.Items[(int)ItemKind.Food] <= 0) { why = "noitem"; return false; }
            if (!p.Needs.CanEat(a.Amount, Cfg, out why)) return false;
            if (dry) return true;
            p.AP -= cost;
            p.Items[(int)ItemKind.Food]--;
            int gained = p.Needs.Eat(a.Amount, Cfg);
            Emit(EventType.Ate, p.Id, a.Amount, gained, p.Pos, p.Pos);
            Flavor(p, a.Fx);
            return true;
        }







        private bool DoDrink(Unit actor, BattleAction a, bool dry, out string why)
        {
            Unit p = actor;
            if (p.Needs == null) { why = "off"; return false; }
            int cost = EatCost(a.Fx);
            if (!NeedAp(cost, out why)) return false;
            if (p.Items[(int)ItemKind.Water] <= 0) { why = "noitem"; return false; }
            WaterGrade g = (WaterGrade)a.Grade;
            if (!p.Needs.CanDrink(a.Amount, g, a.Whole, Cfg, out why)) return false;
            if (dry) return true;
            bool serum = p.Intake != null && p.Intake.SerumRooms > 0;
            DrinkResult r = p.Needs.Drink(a.Amount, g, a.Whole, Cfg, _drink, a.Harm, serum || (p.Intake != null && p.Intake.Immune), a.Fx.Chilled, serum);
            if (r.Ml <= 0) { why = "full"; return false; }
            p.AP -= cost;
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

            if (a.Boost > 0) Energize(p, a.Boost);
            Flavor(p, a.Fx);
            return true;
        }


        public int DrinkMlNow(int available, WaterGrade g, bool whole, bool chilled = false) { return ActingAlly.Needs == null ? 0 : ActingAlly.Needs.DrinkMl(available, g, whole, Cfg, chilled); }


        public int EatCost(FoodFx fx) { return Cfg.CostOther * (fx.Unappetizing ? Cfg.UnappetizingApMul : 1); }


        private void Flavor(Unit p, FoodFx fx)
        {
            if (!fx.Any) return;
            int pain = p.Pain;
            FxResult r = FoodTraits.Apply(fx, p.Needs, ref pain, Cfg);
            p.Pain = pain;
            FlavorEvents(p, r);
            if (fx.Frozen) Energize(p, Cfg.FrozenStamina);
        }

        private void FlavorEvents(Unit p, FxResult r)
        {
            if (r.PainRelief > 0) Flavored(p, FoodWord.Pain, r.PainRelief);
            if (r.JuiceGained > 0) Flavored(p, FoodWord.Juice, r.JuiceGained);
            if (r.WaterLost > 0) Flavored(p, FoodWord.Dry, r.WaterLost);
            if (r.Spared) Flavored(p, FoodWord.Sweet, Cfg.SparingRooms);
            if (r.Lucky) Flavored(p, FoodWord.Luxury, Cfg.LuckRooms);
            if (r.Heal > 0) Flavored(p, FoodWord.Protein, r.Heal);
        }

        private void Flavored(Unit p, FoodWord w, int amount) { Emit(EventType.Flavored, p.Id, (int)w, amount, p.Pos, p.Pos); }


        private void Energize(Unit p, int n)
        {
            int before = p.Stamina;
            p.Stamina = Math.Max(before, Math.Min(StaminaCap, p.Stamina + n));
            if (p.Stamina > before) Emit(EventType.Energized, p.Id, 0, p.Stamina - before, p.Pos, p.Pos);
        }
    }
}
