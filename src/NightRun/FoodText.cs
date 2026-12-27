using System;
using NightRun.Rules;

namespace NightRun
{




    internal static class FoodText
    {

        public static void Tip(TipSink b, FoodFx x, RulesConfig c, bool drunk = false)
        {
            if (x.Sweet) GameBridge.TipLine(b, Loc.TN("nightrun.food.tip_sweet", c.SparingRooms, c.SparingRooms, c.SparingPct));
            if (x.Juice > 0) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_juice", x.Juice));
            if (x.Heal > 0) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_protein", x.Heal));
            if (x.Warm) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_warm", c.WarmPainRelief));
            if (x.Delicious) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_delicious", c.DeliciousPainRelief));
            if (x.Chilled) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_chilled", c.ChilledWaterPct - 100));
            if (x.Frozen) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_frozen", c.FrozenStamina));
            if (x.Luxury)
            {
                GameBridge.TipLine(b, Loc.TN("nightrun.food.tip_luxury", c.LuckRooms, c.LuckRooms, c.LuxuryLuck));
                GameBridge.TipNote(b, Loc.T("nightrun.food.tip_luxury_box", c.LuxurySwapPct));
            }
            if (x.Salty) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_salty", c.SaltyWater));
            if (x.Greasy) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_greasy", c.GreasyWater));

            if (x.Unappetizing && (drunk || RunSession.ProvisionRoomUse() == ProvisionUse.Eat)) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_unappetizing", c.UnappetizingApMul));
        }


        public static void MixTip(TipSink b, Dose d, RulesConfig c)
        {
            int habits = Math.Min(3, d.SynapseUl / Math.Max(1, c.SynapseUlPerHabit));
            if (habits > 0) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_synapse", habits));
            if (d.Charcoal) GameBridge.TipLine(b, Loc.T("nightrun.food.tip_charcoal"));
            if (d.ImmuneSerum) GameBridge.TipLine(b, Loc.TN("nightrun.food.tip_serum", c.ImmuneSerumRooms, c.ImmuneSerumRooms));
            if (d.Steroid)
            {
                GameBridge.TipLine(b, Loc.TN("nightrun.food.tip_steroid", c.SteroidRooms, c.SteroidRooms, c.SteroidMaxHp));
                GameBridge.TipNote(b, Loc.T("nightrun.food.tip_steroid_heal", c.SteroidHeal));
            }
        }


        public static string Line(FoodWord w, int n, RulesConfig c)
        {
            switch (w)
            {
                case FoodWord.Juice: return Loc.T("nightrun.food.log_juice", n);
                case FoodWord.Protein: return Loc.T("nightrun.food.log_protein", n);
                case FoodWord.Sweet: return Loc.TN("nightrun.food.log_sweet", n, n, c.SparingPct);
                case FoodWord.Luxury: return Loc.TN("nightrun.food.log_luxury", n, n, c.LuxuryLuck);
                case FoodWord.Pain: return Loc.T("nightrun.food.log_pain", n);
                case FoodWord.Dry: return Loc.T("nightrun.food.log_dry", n);
                case FoodWord.Serum: return Loc.TN("nightrun.food.log_serum", n, n);
                case FoodWord.Steroid: return Loc.TN("nightrun.food.log_steroid", n, n, c.SteroidMaxHp, c.SteroidHeal);
                case FoodWord.Charcoal: return Loc.T("nightrun.food.log_charcoal");
                default: return null;
            }
        }


        public static string After(string note, FxResult r, RulesConfig c)
        {
            if (r.PainRelief > 0) note = RunSession.Cat(note, Line(FoodWord.Pain, r.PainRelief, c));
            if (r.JuiceGained > 0) note = RunSession.Cat(note, Line(FoodWord.Juice, r.JuiceGained, c));
            if (r.WaterLost > 0) note = RunSession.Cat(note, Line(FoodWord.Dry, r.WaterLost, c));
            if (r.Spared) note = RunSession.Cat(note, Line(FoodWord.Sweet, c.SparingRooms, c));
            if (r.Lucky) note = RunSession.Cat(note, Line(FoodWord.Luxury, c.LuckRooms, c));
            if (r.Heal > 0) note = RunSession.Cat(note, Line(FoodWord.Protein, r.Heal, c));
            return note;
        }
    }
}
