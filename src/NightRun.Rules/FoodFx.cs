using System;

namespace NightRun.Rules
{




    public struct FoodFx
    {
        public bool Sweet;
        public int Juice;
        public int Heal;
        public bool Warm;
        public bool Salty;
        public bool Greasy;
        public bool Luxury;
        public bool Delicious;
        public bool Unappetizing;
        public bool Chilled;
        public bool Frozen;

        public bool Any { get { return Sweet || Juice > 0 || Heal > 0 || Warm || Salty || Greasy || Luxury || Delicious || Unappetizing || Chilled || Frozen; } }
    }


    public struct FoodInfo
    {
        public string Id;
        public bool Treat, Brevage, Processed;
        public int Kcal;
        public int BasePrice;
        public int Cells;
        public int Taste;
        public bool Chilled, Frozen;
    }


    public struct FxResult
    {
        public int JuiceGained;
        public int WaterLost;
        public int PainRelief;
        public bool Spared;
        public bool Lucky;
        public int Heal;
    }

    public static class FoodTraits
    {
        private static readonly string[] SweetIds = { "processed_juice", "processed_milk", "galaxy_blend", "nutrifruit", "wine_berry" };
        private static readonly string[] ProteinIds =
        {
            "processed_meat", "small_morsel", "morsel", "meat_scrap", "small_raw_meat", "raw_meat", "fat_meat",
            "small_fish_fillet", "fish_fillet", "large_fish_fillet", "small_eel_fillet", "eel_fillet",
            "processed_cheese", "li_eat_snackbar"
        };

        private static readonly string[] SaltyIds = { "cup_noodle", "morsel", "small_morsel" };


        public static int ProteinHeal(int kcal, RulesConfig c) { return Math.Max(c.ProteinHealMin, kcal / c.ProteinHealKcal * c.ProteinHealPer); }

        public static FoodFx Of(FoodInfo f, RulesConfig c)
        {
            var x = new FoodFx { Delicious = f.Taste > 0, Unappetizing = f.Taste < 0, Chilled = f.Chilled, Frozen = f.Frozen };
            string id = f.Id ?? "";
            x.Sweet = (f.Treat && f.Kcal > 0) || Has(SweetIds, id);
            if (id == "galaxy_blend") x.Juice = c.StarPasteMl;
            else if (id == "nutrifruit" || id == "wine_berry") x.Juice = c.FruitMl;
            else if (f.Brevage && f.Kcal > 0) x.Juice = f.Cells * c.DrinkMlPerCell;
            if (Has(ProteinIds, id)) x.Heal = ProteinHeal(f.Kcal, c);
            x.Warm = id == "cup_noodle";
            x.Salty = !x.Sweet && (f.Processed || Has(SaltyIds, id));
            x.Greasy = id == "fat_meat";
            x.Luxury = f.BasePrice >= c.LuxuryPrice && id != "liquid_luck";
            return x;
        }

        private static bool Has(string[] a, string id) { return Array.IndexOf(a, id) >= 0; }





        public static FxResult Apply(FoodFx x, Needs needs, ref int pain, RulesConfig c)
        {
            var r = new FxResult();
            int relief = (x.Warm ? c.WarmPainRelief : 0) + (x.Delicious ? c.DeliciousPainRelief : 0);
            int before = pain;
            pain = Math.Max(0, pain - relief);
            r.PainRelief = before - pain;
            if (needs == null) return r;
            if (x.Juice > 0)
            {
                int gain = x.Juice * (x.Chilled ? c.ChilledWaterPct : 100) / 100, w0 = needs.Water;
                needs.Water = Math.Min(c.WaterMax, needs.Water + gain);
                r.JuiceGained = needs.Water - w0;
            }
            int dry = (x.Salty ? c.SaltyWater : 0) + (x.Greasy ? c.GreasyWater : 0);
            if (dry > 0)
            {
                int w0 = needs.Water;
                needs.Water = Math.Max(0, needs.Water - dry);
                r.WaterLost = w0 - needs.Water;
            }
            if (x.Sweet) { needs.SparingRooms = c.SparingRooms; r.Spared = true; }
            if (x.Luxury) { needs.LuckRooms = c.LuckRooms; r.Lucky = true; }
            if (x.Heal > 0) { needs.NextHeal = Math.Max(needs.NextHeal, x.Heal); r.Heal = needs.NextHeal; }
            return r;
        }
    }


    public enum FoodWord { Juice, Protein, Sweet, Luxury, Pain, Dry, Serum, Steroid, Charcoal }
}
