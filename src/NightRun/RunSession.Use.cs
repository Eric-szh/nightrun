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




        private static bool OnItemUsed(ItemKind kind, GameItem item)
        {
            bool ok;
            if (RoomSettling) { BattleView.RefuseSettling(kind, ItemKinds.Name(kind)); return false; }
            SettleNow(item);


            if (_battle != null && !_battle.IsOver && BattleView.CartelGiftTarget() != null)
            {
                double pur = Drugs.Purity(item);
                int purity = pur < 0 ? 0 : (int)Math.Floor(pur);
                GameBridge.GivingItem = item;
                bool gave = BattleView.GiveChem(kind, purity);
                if (!gave) { GameBridge.GivingItem = null; WhyNot("卡特尔士兵不收这一件（纯度不够，或不是化学制品）"); }
                ProbeLog.Line("[卡特尔] 双击 " + (item != null ? item.identifier : "?") + "（" + kind + "，纯度 " + (pur < 0 ? "无" : pur.ToString("0.##")) + "）给卡特尔：" + (gave ? "收下" : "没给成"));
                return gave;
            }


            if (kind == ItemKind.ZeroChew && _battle != null && !_battle.IsOver && BattleView.GiftPending())
            {
                GameBridge.GivingItem = item;
                bool gave = BattleView.UseItem(kind);
                if (!gave) { GameBridge.GivingItem = null; WhyNot("给予没成（对方不收，或没选对象）"); }
                ProbeLog.Line("[给予] 双击一板零嚼（uniqueId " + (item != null ? item.uniqueId : 0) + "）给人：" + (gave ? "收下" : "没给成"));
                return gave;
            }

            if (kind == ItemKind.Food || kind == ItemKind.Water)
                return EatOrDrink(kind, item);

            if (Substances.Is(kind)) return UseSubstance(kind, item);

            if (kind == ItemKind.Caffeine && _battle != null && !_battle.IsOver) return UseSubstance(kind, item);

            bool multi = ItemKinds.Uses(kind, Cfg) > 1;
            if (multi) SetUsesLeft(kind, GameBridge.UsesLeft(item, kind, Cfg));
            if (_battle != null && !_battle.IsOver)
            {

                if (ItemKinds.Thrown(kind))
                {

                    bool began = BattleView.BeginThrow(kind, () => GameBridge.ConsumeOne(_carried, kind, item), kind == ItemKind.Junk && item != null ? item.name : null);
                    ProbeLog.Line("[装备] 双击使用 " + kind + "：" + (began ? "选落点" : "没进入投掷"));
                    WhyNot(began ? "进了选落点，真扔出去才扣" : "没能进入投掷");
                    return false;
                }

                if (kind == ItemKind.RubbingAlcohol)
                {
                    bool began = BattleView.BeginPour(() => SpendUse(kind, item));
                    ProbeLog.Line("[装备] 双击使用 " + kind + "：" + (began ? "选人" : "没进入选人"));
                    WhyNot(began ? "进了选人，真倒上才扣" : "没能进入选人");
                    return false;
                }

                if (kind == ItemKind.Popper)
                {
                    bool began = BattleView.BeginPopper(() => GameBridge.ConsumeOne(_carried, kind, item));
                    ProbeLog.Line("[装备] 双击使用 " + kind + "：" + (began ? "选方向" : "没进入选方向"));
                    WhyNot(began ? "进了选方向，真轰出去才扣" : "没能进入选方向");
                    return false;
                }

                if (kind == ItemKind.CandyCane)
                {
                    bool began = BattleView.BeginCane(() => GameBridge.ConsumeInto(_carried, kind, item, CandyCane.BrokenId));
                    ProbeLog.Line("[装备] 双击使用 " + kind + "：" + (began ? "选人" : "没进入选人"));
                    WhyNot(began ? "进了选人，真勾上才扣" : "没能进入选人");
                    return false;
                }
                ok = BattleView.UseItem(kind);
            }

            else if (_route == null && (kind == ItemKind.BlueBlood || kind == ItemKind.Immunivax))
            {
                ok = UseNeedle(kind, item);
                _trip.BoardNeedsNote = _note;
                _note = "";
                ShowBoard();
            }
            else if (_route == null) { WhyNot("还在目标板上，出门前只有蓝血、免疫宁和吃喝能用"); return false; }
            else if (kind == ItemKind.Caffeine || kind == ItemKind.RubbingAlcohol || kind == ItemKind.Popper || kind == ItemKind.CandyCane || ItemKinds.Thrown(kind))
            {
                ok = false;
                _note = Loc.T("nightrun.run.room_only", ItemKinds.Name(kind));
                ShowRoute();
            }
            else
            {
                int hpBefore = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;
                if (kind == ItemKind.Immunivax) ok = UseNeedle(kind, item);
                else
                {
                    ok = _state.UseBetweenRooms(kind, Cfg);
                    int healed = (_state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp) - hpBefore;
                    _note = ok ? UsedNote(kind, healed) : NotNeededNote(kind);
                }
                ShowRouteSoon();
            }

            if (ok && kind == ItemKind.SurgeryKit) ConsumeBandage();
            else if (ok && multi) SpendUse(kind, item);
            else if (ok) GameBridge.ConsumeOne(_carried, kind, item);
            ProbeLog.Line("[装备] 双击使用 " + kind + "：" + (ok ? "用上了" : "没用上"));
            if (!ok) WhyNot(_battle != null && !_battle.IsOver ? "房间里规则拒绝（没有这一份、行动点不够，或用不上，详见战斗记录）" : "路线图上用不上：" + _note);
            return ok;
        }


        private static void SpendUse(ItemKind kind, GameItem item)
        {
            int left = UsesLeftNow(kind);
            GameBridge.SetUsesLeft(item, left);
            ProbeLog.Line("[装备] " + item.identifier + "（uniqueId " + item.uniqueId + "）还剩 " + left + " 次");
            if (left <= 0) GameBridge.ConsumeOne(_carried, kind, item);
        }


        private static void ConsumeBandage()
        {
            if (_carried == null) return;
            foreach (GameItem it in _carried.Book.Of(ItemKind.BasicBandage))
                if (it != null) { GameBridge.ConsumeOne(_carried, ItemKind.BasicBandage, it); return; }
        }


        private static void SetUsesLeft(ItemKind kind, int left)
        {
            bool fighting = _battle != null && !_battle.IsOver;
            int[] cur = fighting ? _battle.Hero.UsesLeft : _state != null ? _state.UsesLeft : null;
            int[] next = new int[ItemKinds.Count];
            if (cur != null) System.Array.Copy(cur, next, System.Math.Min(cur.Length, next.Length));
            int full = ItemKinds.Uses(kind, Cfg);
            next[(int)kind] = left < full ? left : 0;
            if (fighting)
            {
                RecMark("剩几次");
                _battle.Hero.UsesLeft = next;
                RecFlush();
            }
            else if (_state != null) _state.UsesLeft = next;
        }

        private static int UsesLeftNow(ItemKind kind)
        {
            int[] a = _battle != null && !_battle.IsOver ? _battle.Hero.UsesLeft : _state.UsesLeft;
            return a != null ? a[(int)kind] : 0;
        }


        private static bool UseNeedle(ItemKind kind, GameItem item)
        {
            int actual = kind == ItemKind.Immunivax ? GameBridge.ImmunivaxActual(item) : 0;
            bool ok = _state.UseBetweenRooms(kind, Cfg, false, actual);
            if (!ok) { _note = NotNeededNote(kind); return false; }
            if (kind == ItemKind.BlueBlood) { _note = UsedNote(kind, 0); return true; }
            string key = actual == 0 ? "health_immunivax_smooth" : actual == 2 ? "health_immunivax_mostly_smooth" : "health_immunivax_off";
            string line = "";
            ProbeLog.Try("取打针的提示句", () => line = GameText.Mechanic(key));
            _note = line;
            ProbeLog.Line("[免疫宁] 打了一支，实际 " + actual + "，还管 " + _state.Intake.ImmuneRooms + " 间（-1 整趟）：" + line);
            return true;
        }






        private static bool UseSubstance(ItemKind kind, GameItem item, Usage? chosen = null)
        {
            bool fighting = _battle != null && !_battle.IsOver;
            bool board = !fighting && _route == null;

            if (board && !(kind == ItemKind.Liquid && BoardDrinkable(item))) { WhyNot("还在目标板上，烟酒麻醉品出门前不能用"); return false; }
            if (board)
            {
                if (!NeedsOn(TargetBoard.Selected))
                {
                    _trip.BoardNeedsNote = Loc.T("nightrun.run.board_needs_skip");
                    WhyNot("目标板上选着的地点不启用饱食和水分（档 0 或没选地点）");
                    ShowBoard();
                    return false;
                }
                _state.Needs = Rules.Needs.BeforeDeparture(_state.Needs, Cfg);
            }
            Usage use = Usage.Auto;
            if (kind == ItemKind.Liquid)
            {
                if (chosen != null) use = chosen.Value;
                else
                {
                    Mixture mix = Drugs.Composition(item);
                    bool cold = Provisions.Temp(item) <= Cfg.ColdTemp;
                    UsePlan plan = UseChoices.Liquid(fighting ? _battle.Hero.Needs : _state.Needs, mix, cold, Cfg);
                    if (plan.Menu != null)
                    {

                        int ap = 0;
                        if (fighting) foreach (UseChoice c in plan.Menu)
                        {
                            int one = _battle.MyIngestCost(Drugs.LiquidDose(item, _battle.Hero.Needs, c.Use));
                            if (ap == 0) ap = one; else if (ap != one) { ap = -1; break; }
                        }
                        return OpenUseMenu(kind, item, plan.Menu, ap, u => UseSubstance(kind, item, u));
                    }
                    use = plan.Direct;
                }
            }
            Dose d = kind == ItemKind.Liquid ? Drugs.LiquidDose(item, fighting ? _battle.Hero.Needs : _state.Needs, use) : Drugs.ItemDose(kind, item);

            if (_dangerOk != item.uniqueId)
            {
                string ask = Drugs.DangerText(kind, item, d, Cfg);
                if (ask != null) { WhyNot("弹了危险确认框，等玩家点确认"); AskDanger(kind, item, ask, d, chosen); return false; }
            }
            _dangerOk = -1;
            string name = item.name;
            bool ok;
            var r = new IntakeResult();
            if (fighting) ok = BattleView.Ingest(d, name);
            else
            {
                string why;
                r = _state.Ingest(d, Cfg, _rng, out why);
                ok = r.Done;
                _note = ok ? Drugs.BetweenNote(kind, name, d, r, Cfg) : WhyText.Say(WhySay.RouteIngest, why) ?? Loc.T("nightrun.run.cannot_use");
            }
            ProbeLog.Line("[成瘾] 双击 " + item.identifier + "（" + name + "，uniqueId " + item.uniqueId + "）：" + (ok ? "用了" : "没用")
                + "；纯度 " + Drugs.Purity(item).ToString("0.##") + "，Σ致死 " + d.Lethal + "，Σ欣快 " + d.Euphoria + (kind == ItemKind.Liquid ? "，喝 " + d.Ml + " 毫升" : "")
                + "；痛 " + (fighting ? _battle.Hero.Pain : _state.Pain) + (fighting ? "（房间内）" : "（路线图）"));
            if (ok)
            {

                Drugs.Depend(d, item, Dependence.Mul(fighting ? _battle.Hero.Passives : PassivesNow(), Cfg));
                string cleared = Drugs.Synapse(d);
                if (cleared != null && fighting) BattleView.LogLine(cleared);
                else if (cleared != null) _note = Cat(_note, cleared);
                Drugs.AfterUse(_carried, kind, item, d);
            }
            if (!ok) WhyNot(fighting ? "房间里规则拒绝（行动点不够或不能用，详见战斗记录）" : "路线图上没用成：" + _note);
            if (!fighting)
            {
                if (r.Down)
                {
                    ProbeLog.Line("[成瘾] 房间之间用药过量，倒下");
                    TripEnd.Finish(EndCause.Down);
                    return ok;
                }
                if (board)
                {
                    _trip.BoardNeedsNote = _note;
                    _note = "";
                    ShowBoard();
                }
                else ShowRoute();
            }
            return ok;
        }

        private static bool BoardDrinkable(GameItem item)
        {
            Mixture m = Drugs.Composition(item);
            if (m == null || m.TotalMl <= 0 || Substances.HasDrug(m) || Substances.HasBooze(m, Cfg)) return false;
            Dose d = Substances.LiquidDose(m, m.TotalMl, Cfg);

            return d.Kcal > 0 && d.Lethal < Cfg.ToxicFrom && !d.Steroid && !d.ImmuneSerum && d.SynapseUl == 0;
        }


        private static int _dangerOk = -1;





        private static void AskDanger(ItemKind kind, GameItem item, string ask, Dose d, Usage? chosen)
        {
            ProbeLog.Line("[成瘾] 双击 " + item.identifier + "（" + item.name + "，uniqueId " + item.uniqueId + "）：Σ致死 " + d.Lethal + (kind == ItemKind.Liquid ? "，喝 " + d.Ml + " 毫升" : "")
                + "，扫过光谱仪 " + Drugs.Scanned(item) + "，先弹确认框：" + ask);
            GenericConfirmationUIManager.Instance.OpenPanel(ask, Loc.T("nightrun.run.confirm"), Loc.T("nightrun.run.cancel"),
                () => Drugs.Later(() =>
                {
                    bool here = Active && _carried != null && _carried.Book.Has(item, kind)
                                || Active && ItemPlaces.Is(PlaceRules.DangerStill, item);
                    ProbeLog.Line("[成瘾] 确认框点了确认：" + (here ? Drugs.Verb(kind) + item.name : "这一件已不在，或已不在夜行，不用"));
                    if (!here) return;
                    if (RoomSettling && BattleView.RefuseSettling(kind, ItemKinds.Name(kind))) return;
                    _dangerOk = item.uniqueId;
                    UseSubstance(kind, item, chosen);
                    ProbeLog.Flush();
                }),
                () => { ProbeLog.Line("[成瘾] 确认框点了取消：没有" + Drugs.Verb(kind) + item.name); ProbeLog.Flush(); });
        }






        private static string UsedNote(ItemKind kind, int healed)
        {
            switch (kind)
            {
                case ItemKind.HemoBandage: return Loc.T("nightrun.log.dressed_you", _state.Dressing != null ? _state.Dressing.Temp : 0);
                case ItemKind.BloodBag: return Loc.T("nightrun.run.used_blood", healed);
                case ItemKind.Salve: return Loc.T("nightrun.run.used_salve", healed);
                case ItemKind.SurgeryKit: return Loc.T("nightrun.run.used_surgery", healed);
                case ItemKind.Phagimycin: return Loc.T("nightrun.run.used_phagimycin");
                case ItemKind.Naloxone: return Loc.T("nightrun.run.used_naloxone");
                case ItemKind.BlueBlood: return Loc.T("nightrun.run.used_blue_blood");
                case ItemKind.ZeroChew: return Loc.TN("nightrun.run.used_zerochew", Cfg.ZeroChewRooms, Cfg.ZeroChewRooms);
                default: return healed > 0 ? Cat(Loc.T("nightrun.run.used_bandage"), Loc.T("nightrun.log.healed", healed)) : Loc.T("nightrun.run.used_bandage");
            }
        }


        private static string NotNeededNote(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.BloodBag: case ItemKind.Salve: return Loc.T("nightrun.run.hp_full", ItemKinds.Name(kind));
                case ItemKind.Naloxone: return Loc.T("nightrun.run.no_naloxone");
                case ItemKind.BlueBlood: case ItemKind.Immunivax: return Loc.T("nightrun.run.already_active");
                case ItemKind.SurgeryKit: return _state.Items[(int)ItemKind.BasicBandage] <= 0 ? Loc.T("nightrun.run.surgery_no_bandage") : Loc.T("nightrun.run.surgery_whole");
                case ItemKind.Phagimycin: return _state.Needs != null && _state.Needs.Poisoned ? Loc.T("nightrun.run.no_sick_poisoned") : Loc.T("nightrun.run.no_sick");
                case ItemKind.ZeroChew: return _state.Needs == null ? Loc.T("nightrun.run.zerochew_off")
                    : Loc.TN("nightrun.run.zerochew_full", _state.Needs.AppetiteRooms, _state.Needs.AppetiteRooms);
                default: return Loc.T("nightrun.run.no_bandage_need");
            }
        }






        public static NightRun.Rules.Loadout DevState { get { return Active ? _state : null; } }


        internal static Carried DevCarried { get { return Active ? _carried : null; } }
        public static RulesConfig DevCfg { get { return Cfg; } }


        internal static int DevLootCount { get { return _loot.Count; } }

        internal static void DevMarkBackpack(GameItem item) { MarkBackpackTaken(item); }
        internal static long DevStolenValue { get { return _loot.Stolen; } }
        internal static int DevHotCount { get { return _loot.Hot; } }

        public static List<string> DevLastLoot { get; private set; }

        public static int DevLoadMagazines() { if (_carried == null) return -1; int n = GameBridge.LoadMagazines(_carried); return n; }


        public static bool DevHas(ItemKind kind)
        {
            if (_carried == null) return false;
            foreach (GameItem it in _carried.Book.Of(kind)) if (it != null) return true;
            return false;
        }


        public static bool DevKitKept { get { return _end.KitKept; } }


        public static int DevAmmoLeft(int key)
        {
            int n = 0;
            if (_carried != null)
                foreach (GameItem it in _carried.Book.OfRounds(key)) if (it != null && it.unitCount > 0) n += GameBridge.AmmoRounds(it);
            return n;
        }





        public static GameItem DevFound(string id, out string why, int purity = 0)
        {
            why = "";
            if (!Active || _carried == null || _state == null) { why = "还没出门"; return null; }
            GameItem item = GameBridge.DevSpawnFound(id, purity);
            if (item == null) { why = id + " 生成不了或地面放不下"; return null; }
            Made(item);
            _loot.Take(item);
            BookIn(new List<GameItem> { item }, BookRules.DevKit);
            return item;
        }


        public static void DevRegisterCarried(List<GameItem> items)
        {
            if (!Active || items == null || items.Count == 0) return;
            BookIn(items, BookRules.DevKit);
        }


        public static List<HandOption> DevGuns() { return CarriedGuns(); }


        public static int DevStartCount(ItemKind kind) { return _carried != null ? _carried.Book.ItemsAtStart[(int)kind] : -1; }


        internal static int HealPctNow { get { return Active && _state != null ? _state.HealPct : 100; } }


        internal static string DevRouteNote { get { return _note ?? ""; } }

        public static GameItem DevFirstItem(ItemKind kind)
        {
            if (_carried == null) return null;
            foreach (GameItem it in _carried.Book.Of(kind)) if (it != null) return it;
            return null;
        }

        public static bool DevUseItem(ItemKind kind, out string why)
        {
            why = "";
            if (_carried == null || !_carried.Book.Knows(kind)) { why = "带着的东西里没有" + ItemKinds.Name(kind); return false; }
            foreach (GameItem it in _carried.Book.Of(kind))
            {
                if (it == null || it.onActivateSlotItemFunc == null) continue;
                ProbeLog.Line("[开发] 双击使用 " + ItemKinds.Name(kind) + "（走原版物品的使用回调）");
                it.onActivateSlotItemFunc(it, null, null);
                return true;
            }
            why = ItemKinds.Name(kind) + "都用掉了，或没接上双击使用";
            return false;
        }
    }
}
