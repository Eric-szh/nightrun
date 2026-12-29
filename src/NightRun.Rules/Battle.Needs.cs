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


        internal void NeedsRoundStart(Unit p)
        {
            if (p.Needs == null) return;
            if (!RoomRulesState.Fed(this)) p.Needs.RoundPassed(Cfg);
            int loss = p.Needs.ApLoss(Cfg);
            if (loss > 0) ApLedger.LoseAp(this, p, loss, ApWhy.Starving);
        }


        public int DrinkMlNow(int available, WaterGrade g, bool whole, bool chilled = false, bool anyway = false) { return Hero.Needs == null ? 0 : Hero.Needs.DrinkMl(available, g, whole, Cfg, chilled, anyway); }


        public int EatCost(FoodFx fx) { return EatCost(Hero, fx); }
        internal int EatCost(Unit by, FoodFx fx) { return Priced(by, Stat.Ap, Ways.PayFood, EatCostWith(fx, Cfg)); }


        public static int EatCostWith(FoodFx fx, RulesConfig c) { return c.CostOther * (fx.Unappetizing ? c.UnappetizingApMul : 1); }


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
            ApLedger.Adjust(this, p, 0, Math.Max(before, Math.Min(StaminaCapOf(p), before + n)) - before, 0, ApWhy.Energize);
            if (p.Stamina > before) Emit(EventType.Energized, p.Id, 0, p.Stamina - before, p.Pos, p.Pos);
        }
    }
}
