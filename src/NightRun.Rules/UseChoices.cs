using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public enum Usage { Auto, Quench, Fill, All }


    public struct UseChoice
    {
        public Usage Use;
        public int Ml, Fed, Water;
    }


    public struct UsePlan
    {
        public Usage Direct;
        public List<UseChoice> Menu;
    }




    public static class UseChoices
    {



        public static UsePlan Food(Needs n, int kcal, FoodFx fx, RulesConfig c)
        {
            if (n == null || kcal <= 0 || n.Fed < c.FedMax) return Direct(Usage.Auto);
            if (fx.Juice > 0 && n.Water < c.WaterMax) return Direct(Usage.All);
            return Menu(Preview(n, Usage.All, 0, kcal, 0, fx, c));
        }





        public static UsePlan Water(Needs n, int ml, WaterGrade g, bool whole, FoodFx fx, RulesConfig c)
        {
            if (n == null || n.Water < c.WaterMax || !whole && ml <= 0) return Direct(Usage.Auto);
            int all = n.DrinkMl(ml, g, whole, c, fx.Chilled, true);
            return Menu(Preview(n, Usage.All, all, 0, 0, fx, c));
        }






        public static UsePlan Liquid(Needs n, Mixture m, bool chilled, RulesConfig c)
        {
            int total = m == null ? 0 : m.TotalMl;
            if (n == null || total <= 0 || Substances.HasDrug(m) || Substances.HasBooze(m, c)) return Direct(Usage.Auto);
            Dose whole = Substances.LiquidDose(m, total, c);
            bool hydrates = m.WaterUl > 0 && WaterGrades.GainPct(m.WaterGrade, c) > 0;
            if (whole.Kcal <= 0)
            {
                if (m.WaterUl <= 0 || n.Water < c.WaterMax) return Direct(Usage.Auto);
                return Menu(PreviewLiquid(n, m, Usage.All, chilled, c));
            }
            var list = new List<UseChoice>();
            bool choice = false;
            if (hydrates && n.Water < c.WaterMax) list.Add(PreviewLiquid(n, m, Usage.Quench, chilled, c));
            if (n.Fed < c.FedMax) list.Add(PreviewLiquid(n, m, Usage.Fill, chilled, c));
            foreach (UseChoice u in list) if (u.Ml < total) choice = true;
            if (list.Count > 0 && !choice) return Direct(Usage.All);
            list.Add(PreviewLiquid(n, m, Usage.All, chilled, c));
            return new UsePlan { Menu = list };
        }

        private static UsePlan Direct(Usage u) { return new UsePlan { Direct = u }; }
        private static UsePlan Menu(UseChoice only) { return new UsePlan { Menu = new List<UseChoice> { only } }; }

        private static UseChoice PreviewLiquid(Needs n, Mixture m, Usage use, bool chilled, RulesConfig c)
        {
            int ml = Substances.DrinkMl(n, m, c, chilled, use);
            Dose d = Substances.LiquidDose(m, ml, c);
            d.Fx.Chilled = chilled;
            return Preview(n, use, ml, d.Kcal, d.WaterMl > 0 ? n.WaterGain(d.WaterMl, d.Grade, chilled, c) : 0, d.Fx, c);
        }


        private static UseChoice Preview(Needs n, Usage use, int ml, int kcal, int water, FoodFx fx, RulesConfig c)
        {
            Needs after = n.Clone();
            after.Eat(kcal, c);

            after.Water = Math.Min(c.WaterMax, after.Water + water);
            int pain = 0;
            if (fx.Any) FoodTraits.Apply(fx, after, ref pain, c);
            return new UseChoice { Use = use, Ml = ml, Fed = after.Fed - n.Fed, Water = after.Water - n.Water };
        }
    }
}
