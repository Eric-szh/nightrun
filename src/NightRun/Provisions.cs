using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal enum DrinkKind
    {

        None,

        Water,

        Premium,





        Canned,

        Mixed,




        Ration
    }






    internal static class Provisions
    {
        public const string PremiumId = "bottled_water_premium";








        private static readonly HashSet<string> WaterParts = new HashSet<string>(Mixture.WaterParts);


        public static bool IsFood(GameItem item)
        {
            return item != null && item.IsGameItemType("FOOD") && item.IsTag("CALORIE_VALUE_TAG");
        }





        public static int RationMl(GameItem item)
        {
            if (item == null) return 0;
            return item.identifier == "water_ration" ? 750 : item.identifier == "water_ration_small" ? 375 : 0;
        }

        public static bool IsRation(GameItem item) { return RationMl(item) > 0; }


        public static int Kcal(GameItem item)
        {
            if (item == null || !item.IsTag("CALORIE_VALUE_TAG")) return 0;
            TagState t = item.GetTagReadonly("CALORIE_VALUE_TAG");
            return t != null ? t.GetInt() : 0;
        }


        private static readonly Dictionary<int, int> _temps = new Dictionary<int, int>();
        private const int RoomTemp = 26;


        public static void NoteTemps(List<GameItem> items)
        {
            _temps.Clear();
            if (items == null) return;
            foreach (GameItem it in items)
                if (it != null && it.IsTag("CONTAINER_TEMP_TAG")) _temps[it.uniqueId] = LiveTemp(it);
        }

        private static int LiveTemp(GameItem item)
        {
            TagState t = item.GetTagReadonly("CONTAINER_TEMP_TAG");
            return t != null ? (int)Math.Round(t.GetDouble()) : RoomTemp;
        }


        public static int Temp(GameItem item)
        {
            if (item == null || !item.IsTag("CONTAINER_TEMP_TAG")) return RoomTemp;
            int v;
            return _temps.TryGetValue(item.uniqueId, out v) ? v : LiveTemp(item);
        }


        public static FoodInfo Info(GameItem item)
        {
            TagState taste = item.IsTag("PLANT_TASTE_PERCENT_INT") ? item.GetTagReadonly("PLANT_TASTE_PERCENT_INT") : null;
            return new FoodInfo
            {
                Id = item.identifier,
                Treat = item.IsGameItemType("TREAT"), Brevage = item.IsGameItemType("BREVAGE"), Processed = item.IsGameItemType("PROCESSED_FOOD"),
                Kcal = Kcal(item), BasePrice = (int)item.GetBaseValue(), Cells = item.GetItemSize(),
                Taste = taste != null ? taste.GetInt() : 0,
                Chilled = item.IsAlreadyContainFeatureWithId("chilled"), Frozen = item.IsAlreadyContainFeatureWithId("frozen")
            };
        }





        public static FoodFx Fx(GameItem item, RulesConfig cfg)
        {
            if (item == null) return default(FoodFx);
            bool chilled = item.IsAlreadyContainFeatureWithId("chilled");
            if (IsFood(item)) return FoodTraits.Of(Info(item), cfg);
            string others;
            DrinkKind k = Classify(item, out others);
            if (k == DrinkKind.Canned) return new FoodFx { Chilled = chilled };
            if (k != DrinkKind.Water && k != DrinkKind.Premium && k != DrinkKind.Ration) return default(FoodFx);
            int temp = Temp(item);
            return new FoodFx
            {
                Chilled = chilled || temp <= cfg.ColdTemp,
                Warm = temp >= cfg.HotTemp,
                Luxury = k == DrinkKind.Premium && (int)item.GetBaseValue() >= cfg.LuxuryPrice
            };
        }





        public static DrinkKind Classify(GameItem item, out string others)
        {
            others = "";
            if (item == null) return DrinkKind.None;
            if (item.identifier == PremiumId) return DrinkKind.Premium;
            if (IsRation(item)) return DrinkKind.Ration;
            if (CannedMl(item) > 0) return DrinkKind.Canned;

            if (BottledWine.Is(item)) { others = "整瓶果酿"; return DrinkKind.Mixed; }
            if (!item.IsTag("LIQUID_CONTAINER_TAG")) return DrinkKind.None;
            if (WaterHelper.GetTotalVolume(item) <= 0) return DrinkKind.None;
            var list = new List<string>();
            int water = 0;
            foreach (Liquid l in Liquid.Liquids)
            {
                if (l == null || string.IsNullOrEmpty(l.currentPart) || !item.IsTag(l.currentPart)) continue;
                TagState t = item.GetTagReadonly(l.currentPart);
                int ul = t != null ? t.GetInt() : 0;
                if (ul <= 0) continue;
                if (l.identifier == "water") water = ul;
                if (!WaterParts.Contains(l.identifier)) list.Add(l.identifier + " " + ul / 1000 + " 毫升");
            }
            if (list.Count > 0) { others = string.Join("、", list.ToArray()); return DrinkKind.Mixed; }
            return water > 0 ? DrinkKind.Water : DrinkKind.None;
        }


        public static bool IsDrinkable(GameItem item)
        {
            string others;
            DrinkKind k = Classify(item, out others);
            return k == DrinkKind.Water || Whole(k);
        }






        public static int CannedMl(GameItem item)
        {
            if (item == null || !item.IsGameItemType("BREVAGE")) return 0;
            if (item.IsTag("LIQUID_CONTAINER_TAG") || item.IsTag("CALORIE_VALUE_TAG") || Drugs.IsSubstance(item.identifier)) return 0;
            if (item.IsGameItemType("PRE_CONTAINER_TAG") || item.contentWindow != null) return 0;
            if (item.IsTag("add_thirst"))
            {
                TagState t = item.GetTagReadonly("add_thirst");
                return t != null ? Math.Max(0, t.GetInt()) : 0;
            }
            return item.GetItemSize() * RunSession.Config.DrinkMlPerCell;
        }


        public static bool Whole(DrinkKind k) { return k == DrinkKind.Premium || k == DrinkKind.Canned || k == DrinkKind.Ration; }


        public static int Ml(GameItem item) { return item == null ? 0 : WaterHelper.GetTotalVolume(item) / 1000; }


        public static int Purity(GameItem item) { return item == null ? 0 : WaterHelper.GetWaterPurity(item); }


        public static WaterGrade Grade(GameItem item)
        {
            if (item != null && (item.identifier == PremiumId || CannedMl(item) > 0)) return WaterGrade.Pure;
            if (IsRation(item)) return WaterGrade.Base;
            return GradeOf(Purity(item));
        }

        private static WaterGrade GradeOf(int purity)
        {
            int i = WaterFeatureHelper.GetPurityArrayIndex(purity);
            return (WaterGrade)Math.Max(0, Math.Min(5, i));
        }


        public static string GradeName(WaterGrade g)
        {
            string key;
            switch (g)
            {
                case WaterGrade.Pure: key = "mech_condition_pure_water"; break;
                case WaterGrade.HighQuality: key = "mech_condition_high_quality_water"; break;
                case WaterGrade.Base: key = "mech_condition_basewater"; break;
                case WaterGrade.Ghost: key = "mech_condition_ghostwater"; break;
                case WaterGrade.Rust: key = "mech_condition_rustwater"; break;
                default: key = "mech_condition_gutterflow"; break;
            }
            string s = null;
            try { s = GameText.Mechanic(key); } catch (Exception) { }
            return string.IsNullOrEmpty(s) || s == key ? WaterGrades.Name(g) : s;
        }


        public static int LabelPurity(GameItem item)
        {
            ItemFeature f = item != null ? WaterFeatureHelper.GetWaterFeature(item) : null;
            return f != null ? f.customIntValue1 : -1;
        }








        private static readonly Dictionary<int, int> _tested = new Dictionary<int, int>();


        private const int TestTolerance = 5;








        public const string HowSealed = "sealed", HowVisible = "visible", HowTested = "tested";

        public static bool Known(GameItem item, out string how)
        {
            how = "";
            if (item == null) return false;
            if (item.identifier == PremiumId || CannedMl(item) > 0 || IsRation(item)) { how = HowSealed; return true; }
            int now = Purity(item);
            if (WaterGrades.Visible(GradeOf(now))) { how = HowVisible; return true; }
            int t = TestedPurity(item, now);
            if (t >= 0) { how = HowTested; return true; }
            ItemFeature f = WaterFeatureHelper.GetWaterFeature(item);
            if (f != null && f.IsExposed()) { how = HowTested; return true; }
            return false;
        }





        private static int TestedPurity(GameItem item, int now)
        {
            int id = item.uniqueId;
            int v;
            if (_tested.TryGetValue(id, out v) && Math.Abs(v - now) <= TestTolerance) return v;

            int scan = ScanPurity(item);
            if (scan >= 0 && Math.Abs(scan - now) <= TestTolerance) { _tested[id] = scan; return scan; }
            EmporiumEntry e = EmporiumEntry.Instance;
            List<GameItem> all = null;
            try { all = e != null ? e.GetAllOwnedItems() : null; } catch (Exception) { }
            if (all != null)
                foreach (GameItem s in all)
                {
                    if (s == null || s.identifier != "water_test_strip" || !s.IsTag("IS_SPENT") || !s.IsTag("ASSOCIATED_ITEM_ID")) continue;
                    TagState a = s.GetTagReadonly("ASSOCIATED_ITEM_ID");
                    if (a == null || a.GetInt() != id) continue;
                    TagState q = s.GetTagReadonly("TEST_WATER_QUALITY");
                    int p = q != null ? q.GetInt() : -1;
                    if (p >= 0 && Math.Abs(p - now) <= TestTolerance) { _tested[id] = p; return p; }
                }
            return -1;
        }





        public static void NoteSpectrometer(GameItem item)
        {
            if (item != null && item.IsTag("LIQUID_CONTAINER_TAG")) _tested[item.uniqueId] = Purity(item);
        }

        private static int ScanPurity(GameItem item)
        {
            if (!item.IsTag("LAST_SCAN_RESULT_TAG")) return -1;
            TagState t = item.GetTagReadonly("LAST_SCAN_RESULT_TAG");
            string s = t != null ? t.GetString() : null;
            if (string.IsNullOrEmpty(s)) return -1;
            int pct = s.IndexOf('%');
            if (pct <= 0) return -1;
            int start = pct - 1;
            while (start >= 0 && (char.IsDigit(s[start]) || s[start] == '.')) start--;
            string num = s.Substring(start + 1, pct - start - 1);
            double d;
            if (!double.TryParse(num, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return -1;
            return (int)Math.Round(d * 100.0);
        }


        public static void RememberIfKnown(GameItem item)
        {
            string how;
            if (item == null || !Known(item, out how) || how != HowTested) return;
            _tested[item.uniqueId] = Purity(item);
        }


        internal static void ForgetTests() { _tested.Clear(); }

        public static void DevForget() { ForgetTests(); }




        public static void Ate(Carried c, GameItem item) { GameBridge.ConsumeOne(c, ItemKind.Food, item); }





        public static void Drank(Carried c, GameItem item, int ml, bool whole)
        {
            if (item == null) return;
            if (whole) { GameBridge.ConsumeOne(c, ItemKind.Water, item); return; }
            RememberIfKnown(item);
            WaterHelper.RemoveMl(item, ml);
            if (Ml(item) <= 0) GameBridge.ForgetWater(c, item);
            ProbeLog.Line("[饮水] " + item.identifier + " 喝掉 " + ml + " 毫升，剩 " + Ml(item) + " 毫升");
        }





        public static void FoodTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            b.AddLine(Loc.T("nightrun.tip.food_head", Kcal(item)));
            FoodFx fx = Fx(item, cfg);
            FoodText.Tip(b, fx, cfg);
            GameBridge.TipLine(b, Shown.Line("nightrun.tip.in_room", ShownItem.Ap, RunSession.ProvisionRoomAp(fx, cfg)));
            GameBridge.TipNote(b, Loc.T("nightrun.tip.give_note"));
        }


        private static string GradeLine(WaterGrade g, string how)
        {
            string name = GradeName(g);
            if (how == HowSealed) return Loc.T("nightrun.tip.water_grade_sealed", name);
            if (how == HowVisible) return Loc.T("nightrun.tip.water_grade_visible", name);
            return Loc.T("nightrun.tip.water_grade_tested", name);
        }






        public static void WaterTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            string others;
            DrinkKind k = Classify(item, out others);
            FoodFx fx = Fx(item, cfg);
            if (k == DrinkKind.Premium)
            {
                b.AddLine(Loc.T("nightrun.tip.water_premium_head", cfg.PremiumWaterMl));
                GameBridge.TipLine(b, Loc.T("nightrun.tip.water_premium_grade", GradeName(WaterGrade.Pure)), true);
                FoodText.Tip(b, fx, cfg);
                GameBridge.TipLine(b, Shown.Line("nightrun.tip.in_room", ShownItem.Ap, RunSession.ProvisionRoomAp(fx, cfg)));
                return;
            }
            if (k == DrinkKind.Ration)
            {
                b.AddLine(Loc.T("nightrun.tip.water_premium_head", RationMl(item)));
                GameBridge.TipLine(b, Loc.T("nightrun.tip.water_ration_grade", GradeName(WaterGrade.Base)), true);
                FoodText.Tip(b, fx, cfg);
                GameBridge.TipLine(b, Shown.Line("nightrun.tip.in_room", ShownItem.Ap, RunSession.ProvisionRoomAp(fx, cfg)));
                GameBridge.TipNote(b, Loc.T("nightrun.tip.give_note"));
                return;
            }
            if (k == DrinkKind.Canned)
            {
                b.AddLine(Loc.T("nightrun.tip.water_premium_head", CannedMl(item)));

                if (item.identifier == RunSession.EnergyDrinkId) GameBridge.TipLine(b, Loc.T("nightrun.skill.tip_energy", cfg.StaminaEnergyDrink));
                GameBridge.TipLine(b, Loc.T("nightrun.tip.drink_can"));
                FoodText.Tip(b, fx, cfg);
                GameBridge.TipLine(b, Shown.Line("nightrun.tip.in_room", ShownItem.Ap, RunSession.ProvisionRoomAp(fx, cfg)));

                if (item.identifier == RunSession.EnergyDrinkId)
                {
                    GameBridge.TipLine(b, Loc.T("nightrun.skill.tip_energy_slot", cfg.EnergySlotStaminaMax));
                    GameBridge.TipNote(b, Loc.T("nightrun.skill.tip_energy_slot_note"));
                    GameBridge.StackNote(b, false);
                }
                return;
            }
            if (k != DrinkKind.Water) return;
            int ml = Ml(item);
            b.AddLine(Loc.T("nightrun.tip.water_head", ml));
            GameBridge.TipNote(b, Loc.T("nightrun.tip.water_until"));
            string how;
            if (Known(item, out how))
            {
                WaterGrade g = Grade(item);
                GameBridge.TipLine(b, GradeLine(g, how), true);
                foreach (string line in Effects(g, HarmOf(item), cfg, ml)) GameBridge.TipLine(b, line);
            }
            else
            {
                int label = LabelPurity(item);
                GameBridge.TipLine(b, label >= 0 ? Loc.T("nightrun.tip.water_grade_label", GradeName(GradeOf(label))) : Loc.T("nightrun.tip.water_untested"), true);
                GameBridge.TipNote(b, Loc.T("nightrun.tip.water_if_ghost", GradeName(WaterGrade.Ghost), cfg.GhostSickChance));
                GameBridge.TipNote(b, Loc.T("nightrun.tip.sick_effect", cfg.SickHitPenalty));
            }
            FoodText.Tip(b, fx, cfg);
            GameBridge.TipLine(b, Shown.Line("nightrun.tip.in_room", ShownItem.Ap, RunSession.ProvisionRoomAp(fx, cfg)));
            GameBridge.TipNote(b, Loc.T("nightrun.tip.give_note"));
        }




        public static List<string> Effects(WaterGrade g, Harm h, RulesConfig cfg, int drunkMl)
        {
            var list = new List<string>();
            List<string> harm = HarmLines(h, cfg, drunkMl);
            int gain = WaterGrades.GainPct(g, cfg);
            if (gain >= 100) list.Add(Loc.T(harm.Count == 0 ? "nightrun.tip.water_clean" : "nightrun.tip.water_normal"));
            else list.Add(Loc.T(gain > 0 ? "nightrun.tip.water_half" : "nightrun.tip.water_none", gain));
            list.AddRange(harm);
            return list;
        }


        public static List<string> HarmLines(Harm h, RulesConfig cfg, int drunkMl)
        {
            var list = new List<string>();
            int hp = h.HpLoss(cfg, drunkMl);
            if (hp > 0) list.Add(Loc.T("nightrun.tip.water_hp", hp));
            int sick = h.SickChance(cfg);
            if (sick > 0)
            {
                list.Add(sick >= 100 ? Loc.T("nightrun.tip.water_sick_sure") : Loc.T("nightrun.tip.water_sick_chance", sick));
                list.Add(Loc.T("nightrun.tip.sick_effect", cfg.SickHitPenalty));
            }
            if (h.Poisons(cfg, drunkMl)) list.Add(Loc.T("nightrun.tip.water_poison", cfg.PoisonHpPerRoom));
            return list;
        }


        public static Harm HarmOf(GameItem item)
        {
            string others;
            return Whole(Classify(item, out others)) ? Harm.Typical(WaterGrade.Pure) : Harm.Of(Drugs.Composition(item));
        }
    }
}
