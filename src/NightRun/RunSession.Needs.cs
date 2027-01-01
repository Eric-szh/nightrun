using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class RunSession
    {



        private const string NeedsIntroKey = "nightrun.needs_intro";


        private const string DenSeenKey = "nightrun.den_seen";


        public static bool? DevDenSeen;





        internal static bool DenSeen()
        {
            if (DevDenSeen.HasValue) return DevDenSeen.Value;
            bool seen = false;
            ProbeLog.Try("读去过贼窝没有", () => seen = ModHelper.GetModDataInt(NightRunMod.Id, DenSeenKey, 0) > 0 || ModHelper.GetModDataInt(NightRunMod.Id, NeedsIntroKey, 0) > 0);
            return seen;
        }


        internal static bool NeedsOn(LocationCard card) { return card != null && Rules.Needs.OnAt(card.Tier, DenSeen(), Cfg); }





        internal static int ProvisionRoomAp(FoodFx fx, RulesConfig cfg)
        {
            return Battle.ProvisionApWith(ProvisionRoomUse(), fx, cfg);
        }




        internal static int MedicalRoomAp(RulesConfig cfg)
        {
            return _battle != null && !_battle.IsOver ? _battle.MyFirstAidCost : cfg.CostOther;
        }


        internal static int NaloxoneRoomAp(RulesConfig cfg)
        {
            return _battle != null && !_battle.IsOver ? _battle.MyNaloxoneCost : cfg.NaloxoneCost;
        }


        internal static ProvisionUse ProvisionRoomUse()
        {
            if (_battle != null && !_battle.IsOver) return _battle.MyProvisionUse(BattleView.GiftPending());
            bool on = _route != null ? _state != null && _state.Needs != null : !TargetBoard.IsOpen || TargetBoard.Selected == null || NeedsOn(TargetBoard.Selected);
            return Battle.ProvisionUseWith(on, false);
        }





        private static void StartNeeds(LocationCard card)
        {
            bool on = NeedsOn(card);
            ProbeLog.Try("记出门时瓶子的温度", () => Provisions.NoteTemps(ItemPlaces.List(PlaceRules.Bottles)));
            bool ateBefore = _state.Needs != null;

            _state.Needs = Rules.Needs.Depart(_state.Needs, on, Cfg);


            if (on)
            {
                int preK = Math.Max(0, _state.Needs.Fed - Cfg.FedStart), preM = Math.Max(0, _state.Needs.Water - Cfg.WaterStart);
                int gotK, gotM;
                if (CompatDiet.Take(Math.Max(0, Cfg.FedMax - preK), Math.Max(0, Cfg.WaterMax - preM), out gotK, out gotM))
                {
                    _state.Needs.Fed = Math.Min(Cfg.FedMax, preK + gotK);
                    _state.Needs.Water = Math.Min(Cfg.WaterMax, preM + gotM);
                }
            }
            else CompatDiet.Forget();
            _state.SetPassives(_state.Passives, Cfg);

            if (card != null && card.Tier >= Cfg.NeedsFromTier && !DevInspect.Running && !DenSeen())
            {
                ProbeLog.Try("记下去过贼窝", () => ModHelper.SetModDataInt(NightRunMod.Id, DenSeenKey, 1));
                Toast.Info(Loc.T("nightrun.run.needs_from_now"));
            }
            _trip.BoardNeedsNote = "";
            _luckEnded = false;
            ProbeLog.Line("[饱食] " + (card != null ? card.Name + " 档 " + card.Tier : "?") + "：" + (on ? "启用，饱食 " + _state.Needs.Fed + "，水分 " + _state.Needs.Water + (ateBefore ? "（含出门前吃喝的）" : "") + (_state.Needs.Sick ? "，肠胃不适" : "") + (_state.Needs.Poisoned ? "，中毒" : "") : "不启用" + (ateBefore ? "（出门前吃喝的作废）" : "")));


        }







        private static bool EatOrDrink(ItemKind kind, GameItem item, Usage? chosen = null)
        {
            bool fighting = _battle != null && !_battle.IsOver;

            bool board = !fighting && _route == null;
            if (board)
            {
                LocationCard card = TargetBoard.Selected;
                if (!NeedsOn(card))
                {
                    _trip.BoardNeedsNote = Loc.T("nightrun.run.board_needs_skip");
                    ProbeLog.Line("[饱食] 目标板上双击 " + item.identifier + "：选着的地点 " + (card != null ? card.Name + " 档 " + card.Tier : "没有") + "，不吃喝");
                    WhyNot("目标板上选着的地点不启用饱食和水分（档 0 或没选地点）");
                    ShowBoard();
                    return false;
                }
                _state.Needs = Rules.Needs.BeforeDeparture(_state.Needs, Cfg);
            }
            Rules.Needs needs = fighting ? _battle.Hero.Needs : _state.Needs;


            if (fighting && _battle.MyProvisionUse(BattleView.GiftPending()) == ProvisionUse.Give)
            {

                GameBridge.GivingItem = item;
                bool gave = BattleView.UseItem(kind);
                if (!gave) { GameBridge.GivingItem = null; WhyNot("给人没成（对方不收，或这一档不启用饱食时没有对象）"); }
                ProbeLog.Line("[饱食] 双击 " + item.identifier + "（uniqueId " + item.uniqueId + "）走给予：" + (gave ? "给出去了" : "没给成"));
                return gave;
            }
            if (needs == null)
            {
                WhyNot("这个地点不启用饱食和水分，房里也没选人给予");
                _note = Loc.T("nightrun.run.food_in_room");
                ShowRoute();
                return false;
            }
            bool ok;
            string why;
            if (kind == ItemKind.Food)
            {
                int kcal = Provisions.Kcal(item);
                FoodFx fx = Provisions.Fx(item, Cfg);
                Usage use;
                if (chosen != null) use = chosen.Value;
                else
                {
                    UsePlan plan = UseChoices.Food(needs, kcal, fx, Cfg);
                    if (plan.Menu != null) return OpenUseMenu(kind, item, plan.Menu, fighting ? _battle.EatCost(fx) : 0, u => EatOrDrink(kind, item, u));
                    use = plan.Direct;
                }
                bool anyway = use == Usage.All;
                if (fighting)
                {
                    BattleAction ea = BattleAction.Eat(kcal, fx);
                    ea.Anyway = anyway;
                    ok = BattleView.Consume(ea);
                }
                else
                {
                    int stWas = _state.Stamina < 0 ? Cfg.StaminaMax : _state.Stamina;
                    int got = _state.Eat(kcal, Cfg, false, out why, fx, anyway);
                    ok = got >= 0;
                    string refused = ok ? null : WhyText.Say(WhySay.RouteEat, why);
                    if (!ok) WhyNot("规则拒绝吃：" + why + (refused != null ? "（已经吃饱）" : ""));
                    _note = ok ? (board ? Loc.T("nightrun.run.ate_board", item.name) : Loc.T("nightrun.run.ate", item.name, got))
                        : refused ?? Loc.T("nightrun.run.cannot_eat");
                    if (ok) _note = FoodText.After(_note, _state.LastFx, Cfg);
                    if (ok && !board && _state.Stamina > stWas) _note = Cat(_note, Loc.T("nightrun.run.stamina_boost", _state.Stamina - stWas));
                }
                if (!ok && fighting) WhyNot("房间里规则拒绝吃（行动点不够，或已经吃饱）");
                ProbeLog.Line("[饱食] 双击 " + item.identifier + "（uniqueId " + item.uniqueId + "，" + kcal + " 千卡）：" + (ok ? "吃了，饱食 " + (fighting ? _battle.Hero.Needs.Fed : _state.Needs.Fed) : "没吃，理由：" + UseWhy()) + (fighting ? "（房间内）" : board ? "（目标板，出门前）" : "（路线图）"));
                if (ok) Provisions.Ate(_carried, item);
            }
            else
            {
                string others;
                DrinkKind dk = Provisions.Classify(item, out others);
                bool whole = Provisions.Whole(dk);

                int ml = dk == DrinkKind.Canned ? Provisions.CannedMl(item) : dk == DrinkKind.Ration ? Provisions.RationMl(item) : whole ? 0 : Provisions.Ml(item);
                WaterGrade g = Provisions.Grade(item);
                int purity = Provisions.Purity(item);

                Harm harm = whole ? default(Harm) : Harm.Of(Drugs.Composition(item));
                int drunk;

                bool energy = item.identifier == EnergyDrinkId;
                FoodFx fx = Provisions.Fx(item, Cfg);
                Usage use;
                if (chosen != null) use = chosen.Value;
                else
                {
                    UsePlan plan = UseChoices.Water(needs, ml, g, whole, fx, Cfg);
                    if (plan.Menu != null) return OpenUseMenu(kind, item, plan.Menu, fighting ? _battle.EatCost(fx) : 0, u => EatOrDrink(kind, item, u));
                    use = plan.Direct;
                }
                bool anyway = use == Usage.All;
                if (fighting)
                {
                    drunk = _battle.DrinkMlNow(ml, g, whole, fx.Chilled, anyway);
                    BattleAction da = BattleAction.Drink(ml, g, whole, harm, fx);
                    da.Anyway = anyway;
                    if (energy) da.Boost = Cfg.StaminaEnergyDrink;
                    int stBefore = _battle.Hero.Stamina;

                    ok = BattleView.Consume(da, dk == DrinkKind.Canned ? item.name : null);
                    if (energy) ProbeLog.Line("[体力] 房间里喝能量饮料：" + stBefore + " → " + _battle.Hero.Stamina + "/" + Cfg.StaminaMax + (ok ? "" : "（没喝成）"));
                }
                else
                {
                    DrinkResult r = _state.Drink(ml, g, whole, Cfg, _rng, out why, harm, fx, anyway);
                    drunk = r.Ml;
                    ok = drunk > 0;
                    string refused = ok ? null : WhyText.Say(WhySay.RouteDrink, why);
                    if (!ok) WhyNot("规则拒绝喝：" + why + (refused != null ? "（" + refused + "）" : ""));


                    string what = dk == DrinkKind.Canned ? item.name : Provisions.GradeName(r.Grade);
                    _note = ok ? (board ? (r.HpLost > 0 ? Loc.T("nightrun.run.drank_board_hp", what, r.HpLost) : Loc.T("nightrun.run.drank_board", what)) : DrinkNote(r, what))
                        : refused ?? Loc.T("nightrun.run.cannot_drink");
                    if (ok) _note = FoodText.After(_note, _state.LastFx, Cfg);

                    if (ok && energy && !board)
                    {
                        int was = _state.Stamina < 0 ? Cfg.StaminaMax : _state.Stamina;
                        int got = _state.StaminaBoost(Cfg.StaminaEnergyDrink, Cfg);
                        if (got > 0) _note = Cat(_note, Loc.T("nightrun.run.stamina_boost", got));
                        ProbeLog.Line("[体力] 路线图上喝能量饮料：" + was + " → " + _state.Stamina + "/" + Cfg.StaminaMax);
                    }
                }
                if (!ok && fighting) WhyNot("房间里规则拒绝喝（行动点不够，或水分已满、瓶里没水）");
                Rules.Needs nn = fighting ? _battle.Hero.Needs : _state.Needs;
                ProbeLog.Line("[饮水] 双击 " + item.identifier + "（uniqueId " + item.uniqueId + "）：瓶里 " + (whole ? "整瓶（规则按整瓶算，不读毫升）" : ml + " 毫升") + "，实际纯度 " + purity + "（" + WaterGrades.Name(g) + "）" + "，微生物 " + harm.MicrobeBp + "‱、化学污染物+重金属 " + harm.ToxicBp + "‱"
                    + "：" + (ok ? "喝了 " + drunk + " 毫升，水分 " + nn.Water + (nn.Sick ? "，肠胃不适" : "") + (nn.Poisoned ? "，中毒" : "") : "没喝，理由：" + UseWhy()) + (fighting ? "（房间内）" : board ? "（目标板，出门前）" : "（路线图）"));
                if (ok) Provisions.Drank(_carried, item, drunk, whole);
            }
            if (board)
            {

                _trip.BoardNeedsNote = _note;
                _note = "";
                ShowBoard();
            }
            else if (!fighting) ShowRouteSoon();
            return ok;
        }


        private static string DrinkNote(DrinkResult r, string what = null)
        {
            string g = what ?? Provisions.GradeName(r.Grade);
            string s = r.Gained > 0
                ? (r.HpLost > 0 ? Loc.T("nightrun.run.drank_gain_hp", g, r.Ml, r.Gained, r.HpLost) : Loc.T("nightrun.run.drank_gain", g, r.Ml, r.Gained))
                : (r.HpLost > 0 ? Loc.T("nightrun.run.drank_nogain_hp", g, r.Ml, r.HpLost) : Loc.T("nightrun.run.drank_nogain", g, r.Ml));
            if (r.GotSick) s = Cat(s, Loc.T("nightrun.run.got_sick", Cfg.SickHitPenalty));
            if (r.GotPoisoned) s = Cat(s, Loc.T("nightrun.run.got_poisoned", Cfg.PoisonHpPerRoom));
            return s;
        }


        internal const string EnergyDrinkId = "energy_drink";


        private static string NeedsStateLine()
        {
            if (_state == null) return null;
            string needs = NeedsStateText(_state.Needs);

            List<string> more = Drugs.BetweenStates(_state, Cfg);
            if (more.Count == 0) return needs;
            string list = string.Join(Loc.T("nightrun.run.list_sep"), more.ToArray());
            return needs != null ? Loc.T("nightrun.run.state_join", needs, list) : list;
        }


        private static string NeedsStateText(Rules.Needs n)
        {
            if (n == null) return null;
            var parts = new List<string>();
            int hit = 0;
            foreach (KeyValuePair<string, int> st in n.States(Cfg)) { parts.Add(st.Key); hit += st.Value; }
            if (parts.Count == 0) return null;
            string list = string.Join(Loc.T("nightrun.run.list_sep"), parts.ToArray());
            return hit > 0 ? Loc.T("nightrun.run.states_hit", list, hit) : list;
        }


        public static string DevNeedsLine()
        {
            if (_state == null || _state.Needs == null) return "（不启用）";
            return "饱食 " + _state.Needs.Fed + "　水分 " + _state.Needs.Water + "　状态 " + (NeedsStateLine() ?? "正常");
        }





        public static void DevDepartNeeds()
        {
            if (_state == null) return;
            _state.Needs = Rules.Needs.Depart(_state.Needs, Cfg.NeedsFromTier, Cfg);
            _trip.BoardNeedsNote = "";
            ProbeLog.Line("[开发] 照出发定饱食和水分：饱食 " + _state.Needs.Fed + "，水分 " + _state.Needs.Water + (_state.Needs.Sick ? "，肠胃不适" : "") + (_state.Needs.Poisoned ? "，中毒" : ""));
        }


        public static void DevStartNeeds()
        {
            if (_state == null) return;
            _state.Needs = Rules.Needs.Start(Cfg);
            ProbeLog.Line("[开发] 开了一份饱食和水分：饱食 " + _state.Needs.Fed + "，水分 " + _state.Needs.Water);
        }


        public static void DevClearNeeds()
        {
            if (_state == null) return;
            _state.Needs = null;
            ProbeLog.Line("[开发] 关掉临时开的饱食和水分");
        }


        public static void DevRegister(GameItem item)
        {
            if (item == null || _carried == null || _state == null) return;
            _loot.Take(item);
            BookIn(new List<GameItem> { item }, BookRules.DevKit);
        }


        public static bool DevUseThis(GameItem it, out string why)
        {
            why = "";
            if (it == null) { why = "没有这一件"; return false; }
            if (it.onActivateSlotItemFunc == null) { why = it.identifier + " 没接上双击使用"; return false; }
            ProbeLog.Line("[开发] 双击使用 " + it.identifier + "（走原版物品的使用回调）");
            it.onActivateSlotItemFunc(it, null, null);
            return true;
        }
    }
}
