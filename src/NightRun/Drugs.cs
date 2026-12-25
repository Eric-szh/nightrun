using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class Drugs
    {

        public static readonly Dictionary<string, ItemKind> Ids = new Dictionary<string, ItemKind>
        {
            { "red_beer", ItemKind.RedBeer }, { "nudka", ItemKind.Nudka }, { "packet_red_cigarette", ItemKind.Cigarettes },
            { "dream_dust", ItemKind.DreamDust }, { "pink_injector", ItemKind.Oxymo }, { "fanta_pill", ItemKind.FantaPill },
            { "pink_alt_injector", ItemKind.Nomore },
        };

        private static RulesConfig Cfg { get { return RunSession.Config; } }




        public static Mixture Composition(GameItem item)
        {
            var m = new Mixture();
            if (item == null) return m;
            foreach (Liquid l in Liquid.Liquids)
            {
                if (l == null || string.IsNullOrEmpty(l.currentPart) || !item.IsTag(l.currentPart)) continue;
                TagState t = item.GetTagReadonly(l.currentPart);
                int ul = t != null ? t.GetInt() : 0;
                if (ul > 0) m.Add(l.identifier, ul, l.lethality, l.euphoria);
            }
            return m;
        }


        public static double Purity(GameItem item)
        {
            if (item == null || !ChemicalProductHelper.HasChemicalPurity(item)) return -1;
            return ChemicalProductHelper.GetPurity(item);
        }

        public static Dose ItemDose(ItemKind kind, GameItem item)
        {
            Dose d = Substances.ItemDose(kind, Purity(item), Composition(item), Cfg);

            if (item != null && kind != ItemKind.Liquid && item.IsGameItemType("BREVAGE"))
            {
                d.WaterMl = item.GetItemSize() * Cfg.DrinkMlPerCell;
                d.Grade = WaterGrade.Pure;
                d.Fx.Chilled = item.IsAlreadyContainFeatureWithId("chilled");
            }
            return d;
        }


        public static bool IsSubstance(string id) { return id != null && Ids.ContainsKey(id); }


        public static Dose LiquidDose(GameItem item, Needs needs, Usage use = Usage.Auto)
        {
            Mixture m = Composition(item);
            int temp = Provisions.Temp(item);
            bool cold = temp <= Cfg.ColdTemp, hot = temp >= Cfg.HotTemp;
            Dose d = Substances.LiquidDose(m, Substances.DrinkMl(needs, m, Cfg, cold, use), Cfg);
            d.Fx.Chilled = cold;
            d.Fx.Warm = hot;
            return d;
        }







        private static readonly HashSet<int> _scanned = new HashSet<int>();

        public static void NoteScanner()
        {
            ProbeLog.Try("看光谱仪", () =>
            {
                ChemScannerUIManager s = ChemScannerUIManager.Instance;
                if (s != null && s.currentScannedItem != null) Mark(s.currentScannedItem);
            });
        }


        internal static void DevMarkScanned(GameItem item) { Mark(item); }


        private static bool Mark(GameItem item)
        {
            Provisions.NoteSpectrometer(item);
            return _scanned.Add(item.uniqueId);
        }

        public static bool Scanned(GameItem item)
        {
            if (item == null) return false;
            NoteScanner();

            if (item.IsTag("LIQUID_CONTAINER_TAG") && item.IsTag("LAST_SCAN_RESULT_TAG")) Mark(item);
            return _scanned.Contains(item.uniqueId);
        }


        public static void HookScanners(List<GameItem> items)
        {
            if (items == null) return;
            int n = 0;
            foreach (GameItem it in items)
            {
                if (it == null || it.identifier != "chem_scanner") continue;
                Action<GameItem, GameItem> on = it.onItemTargetItemFunc;
                it.onItemTargetItemFunc = (a, b) =>
                {
                    ProbeLog.Try("光谱仪记下", () =>
                    {
                        GameItem target = a != null && a.identifier != "chem_scanner" ? a : b;
                        if (target != null) { Mark(target); ProbeLog.Line("[成瘾] 光谱仪扫了 " + target.identifier + "（uniqueId " + target.uniqueId + "）"); }
                    });
                    if (on != null) on(a, b);
                };
                n++;
            }
            if (n > 0) ProbeLog.Line("[成瘾] 带着 " + n + " 台成分光谱仪，接上了扫描记录");
        }


        internal static void ForgetScans() { _scanned.Clear(); }
        public static void DevForgetScans() { ForgetScans(); }





        public static void StartWatch()
        {
            if (_watch != null) return;
            _watch = new UnityEngine.GameObject("nightrun_scan_watch");
            UnityEngine.Object.DontDestroyOnLoad(_watch);
            _watch.AddComponent<ScanWatcher>();
        }

        private static UnityEngine.GameObject _watch;

        internal static void WatchTick()
        {
            ChemScannerUIManager s = ChemScannerUIManager.Instance;
            if (s == null || s.panel == null || !s.panel.activeSelf || s.currentScannedItem == null) return;
            if (Mark(s.currentScannedItem))
                ProbeLog.Line("[成瘾] 成分光谱仪扫了 " + s.currentScannedItem.identifier + "（uniqueId " + s.currentScannedItem.uniqueId + "）");
        }



        private static readonly string[] DepKeys = { "nightrun.dep_alcohol", "nightrun.dep_nicotine", "nightrun.dep_narcotic" };


        private static int[] _devDep;

        public static bool[] DevAddicted;

        private static bool Dev { get { return DevInspect.Running; } }

        public static int[] LoadDep()
        {
            if (Dev && _devDep != null) return (int[])_devDep.Clone();
            var d = new int[3];
            for (int h = 0; h < 3; h++)
            {
                int hh = h;
                ProbeLog.Try("读依赖值", () => d[hh] = ModHelper.GetModDataInt(NightRunMod.Id, DepKeys[hh], 0));
            }
            if (Dev) _devDep = (int[])d.Clone();
            return d;
        }

        private static void SaveDep(int[] d)
        {
            if (Dev) { _devDep = (int[])d.Clone(); return; }
            for (int h = 0; h < 3; h++)
            {
                int hh = h;
                ProbeLog.Try("记依赖值", () => ModHelper.SetModDataInt(NightRunMod.Id, DepKeys[hh], d[hh]));
            }
        }


        public static void DevSetDep(Habit h, int v) { int[] d = LoadDep(); d[(int)h] = v; _devDep = d; }
        public static void DevReset() { _devDep = null; DevAddicted = null; }




        public static void OnNight()
        {
            int[] d = LoadDep();
            string before = string.Join("/", Array.ConvertAll(d, x => x.ToString()));
            Dependence.Night(d, Cfg);
            SaveDep(d);
            ProbeLog.Line("[成瘾] 过了一晚，依赖值（酒精/尼古丁/麻醉品）" + before + " → " + string.Join("/", Array.ConvertAll(d, x => x.ToString())));
        }

        public static bool Addicted(Habit h)
        {
            if (DevAddicted != null) return DevAddicted[(int)h];
            bool a = false;
            ProbeLog.Try("看有没有瘾", () => a = h == Habit.Alcohol ? HealthData.IsAlcoholAddicted() : h == Habit.Nicotine ? HealthData.IsNicotineAddicted() : HealthData.IsNarcoticAddicted());
            return a;
        }







        public static string Synapse(Dose d)
        {
            int n = d.SynapseUl / Math.Max(1, Cfg.SynapseUlPerHabit);
            if (n <= 0) return null;
            int[] dep = LoadDep();
            List<Habit> cleared = Dependence.Clear(dep, n);
            if (cleared.Count == 0) return null;
            SaveDep(dep);
            string names = string.Join(Loc.T("nightrun.run.list_sep"), cleared.ConvertAll(h => Dependence.Name(h)).ToArray());
            ProbeLog.Line("[成瘾] 赛纳普斯 " + d.SynapseUl + " 微升：清零 " + names);
            return Loc.T("nightrun.food.log_synapse", names);
        }

        public static void Depend(Dose d, GameItem item, int mul = 1)
        {
            bool[] had = { Addicted(Habit.Alcohol), Addicted(Habit.Nicotine), Addicted(Habit.Narcotic) };
            int[] dep = LoadDep();
            List<Habit> reached;
            mul = Math.Max(1, mul);

            Dependence.Add(dep, d, Cfg, out reached, mul);
            SaveDep(dep);
            ProbeLog.Line("[成瘾] 用了 " + (item != null ? item.identifier : "?") + "：依赖值（酒精/尼古丁/麻醉品）" + dep[0] + "/" + dep[1] + "/" + dep[2]
                + "，这次 +" + d.Dep(Habit.Alcohol, Cfg) * mul + "/+" + d.Dep(Habit.Nicotine, Cfg) * mul + "/+" + d.Dep(Habit.Narcotic, Cfg) * mul + (mul > 1 ? "（药盒 ×" + mul + "）" : "")
                + "；原来有瘾 " + had[0] + "/" + had[1] + "/" + had[2] + (Dev ? "（无人测试，只在内存）" : ""));

            if (had[0] && d.Alcohol > 0) Vanilla("ConsumeAlcohol(" + d.Alcohol + ")", hd => hd.ConsumeAlcohol(d.Alcohol));
            if (had[1] && d.Nicotine > 0) Vanilla("ConsumeNicotine(" + d.Nicotine + ")", hd => hd.ConsumeNicotine(d.Nicotine));
            if (had[2] && !d.Void)
            {
                if (d.Item == ItemKind.Nomore) Vanilla("ConsumeNarcoticRelief(物品, 1)", hd => hd.ConsumeNarcoticRelief(item, 1));
                else if (d.Item != ItemKind.Liquid && d.Dep(Habit.Narcotic, Cfg) > 0) Vanilla("ConsumeNarcotic(物品)", hd => hd.ConsumeNarcotic(item));
                else if (d.Dep(Habit.Narcotic, Cfg) > 0) Vanilla("ConsumeNarcotic(" + d.Dep(Habit.Narcotic, Cfg) + ")", hd => hd.ConsumeNarcotic(d.Dep(Habit.Narcotic, Cfg)));
            }
            foreach (Habit h in reached)
            {
                if (had[(int)h]) { ProbeLog.Line("[成瘾] " + Dependence.Name(h) + "依赖到顶，已经有这种瘾，不再加"); continue; }
                AddAddiction(h);
            }
        }

        private static void Vanilla(string what, Action<HealthData> call)
        {
            if (Dev) { ProbeLog.Line("[成瘾] 无人测试：本应调原版 HealthData." + what + "（已有瘾），没调"); return; }
            ProbeLog.Try("原版摄入 " + what, () =>
            {
                HealthData hd = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                if (hd == null) { ProbeLog.Line("[成瘾] 没有 healthData，没调 " + what); return; }
                call(hd);
                ProbeLog.Line("[成瘾] 调了原版 HealthData." + what);
            });
        }






        private static void AddAddiction(Habit h)
        {
            string plan = "startingPerks.Add(StartingPerkList." + (h == Habit.Alcohol ? "AlcoholAddiction" : h == Habit.Nicotine ? "NicotineAddiction" : "NarcoticAddiction")
                + "())，daysSince" + (h == Habit.Alcohol ? "Alcohol" : h == Habit.Nicotine ? "Nicotine" : "Narcotic") + "Consumption = 0" + (h == Habit.Narcotic ? "，daysSinceNarcoticRelief = 999" : "");
            if (Dev) ProbeLog.Line("[成瘾] 无人测试：不加特质（本应 " + plan + "）");
            else ProbeLog.Try("加成瘾特质", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                if (ps == null || ps.healthData == null || ps.startingPerks == null) { ProbeLog.Line("[成瘾] 没有 PlayerStore，没加"); return; }
                if (h == Habit.Alcohol) { ps.startingPerks.Add(StartingPerkList.AlcoholAddiction()); ps.healthData.daysSinceAlcoholConsumption = 0; }
                else if (h == Habit.Nicotine) { ps.startingPerks.Add(StartingPerkList.NicotineAddiction()); ps.healthData.daysSinceNicotineConsumption = 0; }
                else { ps.startingPerks.Add(StartingPerkList.NarcoticAddiction()); ps.healthData.daysSinceNarcoticConsumption = 0; ps.healthData.daysSinceNarcoticRelief = HealthData.NO_NARCOTIC_RELIEF; }
                ProbeLog.Line("[成瘾] 加了特质：" + plan);
            });
            LastAddictionText = AddictionText(h);
            ProbeLog.Try("弹成瘾说明", () =>
            {
                GenericConfirmationUIManager.Instance.OpenPanelSingleButton(LastAddictionText, Loc.T("nightrun.drug.addicted_ok"), null);
                ProbeLog.Line("[成瘾] 弹了说明：" + LastAddictionText.Replace("\n", " / "));
            });
        }


        public static string LastAddictionText = "";




        public static string AddictionText(Habit h)
        {
            int pct = 8;
            ProbeLog.Try("读成瘾惩罚", () => pct = StartingPerkList.ADDICTION_PENALTY);
            int days = HealthData.ADDICTION_CURE_DAY;
            return h == Habit.Alcohol ? Loc.T("nightrun.drug.addicted_alcohol", pct, days)
                : h == Habit.Nicotine ? Loc.T("nightrun.drug.addicted_nicotine", pct, days)
                : Loc.T("nightrun.drug.addicted_narcotic", pct, days);
        }







        public static void AfterUse(Carried c, ItemKind kind, GameItem item, Dose d)
        {
            if (item == null) return;
            if (kind == ItemKind.Liquid)
            {
                Scanned(item);
                WaterHelper.RemoveMl(item, d.Ml);
                if (Provisions.Ml(item) <= 0) GameBridge.ForgetBottle(c, ItemKind.Liquid, item);
                ProbeLog.Line("[成瘾] " + item.identifier + " 喝掉 " + d.Ml + " 毫升，剩 " + Provisions.Ml(item) + " 毫升");
                return;
            }
            GameInventory inv = kind == ItemKind.RedBeer ? item.parentInventory : null;
            GameBridge.ConsumeOne(c, kind, item);
            if (kind != ItemKind.RedBeer) return;
            ProbeLog.Try("换空啤酒瓶", () =>
            {
                GameItem bottle = ModHelper.SpawnItem("empty_beer_bottle");
                if (bottle == null) { ProbeLog.Line("[成瘾] 空啤酒瓶生成失败"); return; }
                int left = inv != null ? GraphUtils.TryAcceptAll(inv, bottle, -1) : 1;
                string where = left <= 0 ? "原来的物品栏" : GameBridge.PlaceOnGround(bottle) ? "地面" : "（放不下，照原版销毁）";
                ProbeLog.Line("[成瘾] 红魔鬼啤酒换成空啤酒瓶，放在" + where);
            });
        }









        public static string DangerText(ItemKind kind, GameItem item, Dose d, RulesConfig cfg)
        {
            if (item == null || d == null) return null;
            if (kind == ItemKind.Liquid && d.Ml <= 0) return null;

            bool inRoom; int round;
            Intake st = NowIntake(out inRoom, out round);
            int over = Substances.WouldOver(d, st, inRoom, round, cfg);
            string baseText = ToxicDanger(kind, item, d, cfg);
            if (over <= 0) return baseText;
            string line = Loc.T("nightrun.drug.danger_over_mild", over * cfg.OverdoseHpPerLayer);
            if (baseText != null) return line + baseText;
            return line + ByVerb(kind, Loc.T("nightrun.drug.danger_ask_drink"), Loc.T("nightrun.drug.danger_ask_take"), Loc.T("nightrun.drug.danger_ask_inject"), Loc.T("nightrun.drug.danger_ask_use"));
        }


        private static string ToxicDanger(ItemKind kind, GameItem item, Dose d, RulesConfig cfg)
        {
            if (Scanned(item))
            {
                if (d.Lethal >= cfg.LethalFrom)
                {
                    string t = Mech("mech_scanner_toxicity_lethal", Loc.T("nightrun.drug.toxicity_lethal"));
                    return ByVerb(kind, Loc.T("nightrun.drug.danger_lethal_drink", t), Loc.T("nightrun.drug.danger_lethal_take", t),
                        Loc.T("nightrun.drug.danger_lethal_inject", t), Loc.T("nightrun.drug.danger_lethal_use", t));
                }
                if (d.Lethal >= cfg.ToxicFrom)
                {
                    string t = Mech("mech_scanner_toxicity_toxic", Loc.T("nightrun.drug.toxicity_toxic"));
                    return ByVerb(kind, Loc.T("nightrun.drug.danger_toxic_drink", t), Loc.T("nightrun.drug.danger_toxic_take", t),
                        Loc.T("nightrun.drug.danger_toxic_inject", t), Loc.T("nightrun.drug.danger_toxic_use", t));
                }
                return null;
            }
            string hazard = Hazard(item), n = item.name;
            if (hazard == "corrosive")
                return ByVerb(kind, Loc.T("nightrun.drug.danger_corrosive_drink", n), Loc.T("nightrun.drug.danger_corrosive_take", n),
                    Loc.T("nightrun.drug.danger_corrosive_inject", n), Loc.T("nightrun.drug.danger_corrosive_use", n));
            if (hazard == "poison")
                return ByVerb(kind, Loc.T("nightrun.drug.danger_poison_drink", n), Loc.T("nightrun.drug.danger_poison_take", n),
                    Loc.T("nightrun.drug.danger_poison_inject", n), Loc.T("nightrun.drug.danger_poison_use", n));
            return null;
        }


        private static string ByVerb(ItemKind kind, string drink, string take, string inject, string use)
        {
            switch (VerbKey(kind))
            {
                case "drink": return drink;
                case "take": return take;
                case "inject": return inject;
                default: return use;
            }
        }





        private static string Hazard(GameItem item)
        {
            foreach (string s in new[] { item.flavorText, item.shortDescription })
            {
                if (string.IsNullOrEmpty(s)) continue;
                if (s.Contains("腐蚀") || s.IndexOf("corrosive", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("caustic", StringComparison.OrdinalIgnoreCase) >= 0) return "corrosive";
                if (s.Contains("剧毒") || s.IndexOf("highly toxic", StringComparison.OrdinalIgnoreCase) >= 0) return "poison";
            }
            return null;
        }





        public static void Later(Action a) { if (a != null) _later.Add(a); }
        private static readonly List<Action> _later = new List<Action>();


        public static void RunLater()
        {
            if (_later.Count == 0) return;
            Action[] now = _later.ToArray();
            _later.Clear();
            foreach (Action a in now) ProbeLog.Try("确认后执行", a);
        }







        public static void Tip(TipSink b, ItemKind kind, GameItem item, RulesConfig cfg)
        {
            bool known = Scanned(item);
            double pur = Purity(item);
            Dose d = known ? ItemDose(kind, item) : Substances.ItemDose(kind, -1, null, cfg);

            Func<string> inRoom = () => Shown.Line("nightrun.drug.tip_room_cost", ShownItem.Ap, RoomCost(d, cfg));
            switch (kind)
            {
                case ItemKind.RedBeer:
                case ItemKind.Nudka:
                    b.AddLine(Loc.T("nightrun.drug.tip_alcohol", d.Booze, Substances.Relief(d, cfg)));
                    GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_alcohol_fx", d.Booze * cfg.AlcoholMeleePerLayer, Substances.HitPenalty(d, cfg)));
                    if (item.IsAlreadyContainFeatureWithId("chilled")) FoodText.Tip(b, new FoodFx { Chilled = true }, cfg);
                    GameBridge.TipLine(b, inRoom());
                    GameBridge.TipNote(b, Loc.T("nightrun.drug.tip_drink_on_route"));
                    break;
                case ItemKind.Cigarettes:
                    b.AddLine(Loc.T("nightrun.drug.tip_cig", d.Smoke, Substances.Relief(d, cfg)));
                    GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_cig_fx", d.Smoke * cfg.CigaretteShotHit));
                    GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_route_only"));
                    GameBridge.TipNote(b, Loc.T("nightrun.drug.tip_whole_pack"));
                    break;
                case ItemKind.Oxymo:
                    b.AddLine(Loc.T("nightrun.drug.tip_relief", Substances.Relief(d, cfg)));
                    GameBridge.TipLine(b, Loc.TN("nightrun.drug.lock_rounds", cfg.OxymoLockRounds, cfg.OxymoLockRounds));
                    GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_numb", cfg.OxymoNumbCut));
                    GameBridge.TipLine(b, inRoom());
                    break;
                case ItemKind.FantaPill:
                    b.AddLine(d.Void ? Loc.T("nightrun.drug.tip_void") : Loc.T("nightrun.drug.tip_fanta_layers", d.Fanta));
                    if (!d.Void) GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_lock_room"));
                    if (!d.Void) { bool now; int round; NowIntake(out now, out round); GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_hold", Substances.FantaHoldEnd(now, round, cfg))); }
                    GameBridge.TipLine(b, inRoom());
                    break;
                case ItemKind.DreamDust:
                    b.AddLine(d.Void ? Loc.T("nightrun.drug.tip_void") : Loc.T("nightrun.drug.tip_layers_relief", d.DreamDust, Substances.Relief(d, cfg)));
                    if (!d.Void) GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_dream_move", d.DreamDust * cfg.DreamDustMoveBonus, cfg.LayerRounds));
                    GameBridge.TipLine(b, inRoom());
                    break;
                default:
                    b.AddLine(d.Void ? Loc.T("nightrun.drug.tip_void") : Loc.T("nightrun.drug.tip_layers_relief", d.Nomore, Substances.Relief(d, cfg)));
                    GameBridge.TipLine(b, inRoom());
                    GameBridge.TipNote(b, Loc.T("nightrun.drug.tip_no_dep"));
                    break;
            }
            LayerLines(b, kind, d, cfg);
            if (pur >= 0)
            {
                if (known)
                {
                    GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_purity", pur.ToString("0.#")));
                    ToxicLines(b, d, cfg);
                }
                else
                {
                    GameBridge.TipNote(b, Loc.T("nightrun.drug.tip_unscanned"));
                }
            }
            DepLines(b, d, cfg);
        }


        public static int DazeOf(Dose d, RulesConfig cfg) { return d.DreamDust * cfg.DazeHitMild + d.Fanta * cfg.DazeHitExtreme + d.Oxymo * cfg.DazeHitWeak; }





        private static int RoomCost(Dose d, RulesConfig cfg)
        {
            Battle bt = RunSession.Current;
            if (bt != null && !bt.IsOver) return bt.MyIngestCost(d);
            return Battle.IngestCostWith(d, cfg);
        }


        private static Intake NowIntake(out bool inRoom, out int round)
        {
            Battle bt = RunSession.Current;
            if (bt != null && !bt.IsOver) { inRoom = true; round = bt.Round; return bt.Hero.Intake; }
            inRoom = false; round = 0;
            Rules.Loadout st = RunSession.DevState;
            return st != null ? st.Intake : null;
        }


        private static int Hanging(ItemKind kind, Intake st, bool inRoom, int round, RulesConfig cfg, out int safe)
        {
            safe = -1;
            if (st == null) st = new Intake();
            switch (kind)
            {
                case ItemKind.DreamDust: safe = cfg.DreamDustSafeLayers; return inRoom ? (st.DreamUntil >= round ? st.DreamLayers : 0) : st.NextDreamLayers;
                case ItemKind.FantaPill: safe = cfg.FantaSafeLayers; return inRoom ? (st.FantaUntil >= round ? st.FantaLayers : 0) : st.NextFantaLayers;
                case ItemKind.Oxymo: safe = cfg.OxymoSafeLayers; return inRoom ? (st.LockRounds > 0 ? st.OxymoLayers : 0) : st.NextOxymoLayers;
                case ItemKind.Caffeine: safe = cfg.CaffeineSafeLayers; return inRoom && st.CaffeineUntil >= round ? st.CaffeineLayers : 0;
                case ItemKind.RedBeer: case ItemKind.Nudka: safe = cfg.AlcoholSafeLayers; return inRoom ? st.RoomBooze : st.NextBooze;
                case ItemKind.Cigarettes: safe = cfg.CigaretteSafeLayers; return inRoom ? 0 : st.NextSmoke;
                default: return 0;
            }
        }


        public static void LayerLines(TipSink b, ItemKind kind, Dose d, RulesConfig cfg)
        {
            bool inRoom; int round;
            Intake st = NowIntake(out inRoom, out round);
            int safe, hang = Hanging(kind, st, inRoom, round, cfg, out safe);
            if (safe > 0 && hang > 0) GameBridge.TipNote(b, Loc.T(inRoom ? "nightrun.drug.tip_room_layers" : "nightrun.drug.tip_next_layers", hang, safe));
            int over = Substances.WouldOver(d, st, inRoom, round, cfg);
            if (over > 0) GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_over_safe", over * cfg.OverdoseHpPerLayer), true);
            if (!inRoom) CaffeineOutside(b, d, cfg);
        }


        private static void CaffeineOutside(TipSink b, Dose d, RulesConfig cfg)
        {
            if (d.Caffeine <= 0) return;
            GameBridge.TipNote(b, Loc.T("nightrun.drug.tip_caffeine_room_only"));
            int over = d.Caffeine - cfg.CaffeineSafeLayers;
            if (over > 0) GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_over_safe_room", over * cfg.OverdoseHpPerLayer), true);
        }


        public static void CaffeineTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            bool known = Scanned(item);
            Dose d = known ? ItemDose(ItemKind.Caffeine, item) : Substances.ItemDose(ItemKind.Caffeine, -1, null, cfg);
            b.AddLine(d.Void ? Loc.T("nightrun.drug.tip_void_any") : Loc.T("nightrun.drug.tip_caffeine_layers", d.Caffeine, d.Caffeine * cfg.CaffeineAp));
            if (!d.Void) GameBridge.TipLine(b, d.CaffeineClean ? Loc.T("nightrun.tip.caffeine_clean") : Loc.T("nightrun.tip.caffeine_hit", cfg.CaffeineHitPenalty));
            GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_caffeine_once", cfg.LayerRounds));
            LayerLines(b, ItemKind.Caffeine, d, cfg);
            double pur = Purity(item);
            if (pur >= 0) GameBridge.TipNote(b, known ? Loc.T("nightrun.drug.tip_purity", pur.ToString("0.#")) : Loc.T("nightrun.drug.tip_unscanned"));
        }


        public static void LiquidTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            Rules.Loadout st = RunSession.DevState;
            Needs needs = RunSession.Current != null && !RunSession.Current.IsOver ? RunSession.Current.Hero.Needs : st != null ? st.Needs : null;
            Mixture m = Composition(item);
            int temp = Provisions.Temp(item);
            bool cold = temp <= cfg.ColdTemp, hot = temp >= cfg.HotTemp;

            UsePlan plan = UseChoices.Liquid(needs, m, cold, cfg);
            bool pick = plan.Menu != null;
            int ml = Substances.DrinkMl(needs, m, cfg, cold, plan.Direct);
            b.AddLine(Loc.T("nightrun.drug.liquid_drink", item.name));
            string warn = Warning(item);
            if (warn != null) GameBridge.TipLine(b, warn, true);
            GameBridge.TipLine(b, pick ? Loc.T("nightrun.drug.liquid_total", m.TotalMl) : Loc.T("nightrun.drug.liquid_amount", ml, m.TotalMl));
            GameBridge.TipNote(b, pick ? Loc.T("nightrun.drug.liquid_pick") : Substances.HasDrug(m) || Substances.HasBooze(m, cfg) ? Loc.T("nightrun.drug.liquid_whole") : m.WaterUl > 0 ? Loc.T("nightrun.drug.liquid_until_full") : Loc.T("nightrun.drug.liquid_no_water"));

            int roomCost = RoomCost(new Dose { Item = ItemKind.Liquid }, cfg);
            if (Scanned(item))
            {
                Dose d = Substances.LiquidDose(m, ml > 0 ? ml : m.TotalMl, cfg);
                roomCost = RoomCost(d, cfg);
                d.Fx.Chilled = cold;
                d.Fx.Warm = hot;
                GameBridge.TipLine(b, Loc.T("nightrun.drug.liquid_scanned"));

                List<string> fx = LiquidEffects(d, cfg);
                int drugs = (d.Booze > 0 ? 1 : 0) + (d.Fanta > 0 ? 1 : 0) + (d.DreamDust > 0 ? 1 : 0) + (d.Nomore > 0 ? 1 : 0) + (d.Caffeine > 0 ? 1 : 0);
                for (int i = 0; i < fx.Count; i++) GameBridge.TipNote(b, fx[i], drugs == 0 || i < drugs);
                FoodText.Tip(b, d.Fx, cfg);
                FoodText.MixTip(b, d, cfg);

                List<string> harm = Provisions.HarmLines(Harm.Of(m), cfg, ml > 0 ? ml : m.TotalMl);
                if (harm.Count == 0) GameBridge.TipNote(b, Loc.T("nightrun.drug.liquid_harmless"));
                foreach (string line in harm) GameBridge.TipNote(b, line, true);
                bool inRoom; int round;
                int over = Substances.WouldOver(d, NowIntake(out inRoom, out round), inRoom, round, cfg);
                if (over > 0) GameBridge.TipLine(b, Loc.T("nightrun.drug.tip_over_safe", over * cfg.OverdoseHpPerLayer), true);
                if (!inRoom) CaffeineOutside(b, d, cfg);
                ToxicLines(b, d, cfg);
                DepLines(b, d, cfg);
            }
            else
            {
                GameBridge.TipLine(b, Loc.T("nightrun.drug.liquid_unscanned"), true);
                GameBridge.TipNote(b, Loc.T("nightrun.drug.liquid_may_sick"), true);
                FoodText.Tip(b, new FoodFx { Chilled = cold, Warm = hot }, cfg);
            }
            GameBridge.TipLine(b, Shown.Line("nightrun.drug.tip_room_cost", ShownItem.Ap, roomCost));
        }


        private static string Warning(GameItem item)
        {
            foreach (string s in new[] { item.flavorText, item.shortDescription })
            {
                if (string.IsNullOrEmpty(s)) continue;
                int i = s.IndexOf("警告", StringComparison.Ordinal);
                if (i < 0) i = s.IndexOf("WARNING", StringComparison.OrdinalIgnoreCase);
                if (i < 0) continue;
                int end = s.IndexOf('。', i);
                return end > i ? s.Substring(i, end - i + 1) : s.Substring(i);
            }
            return null;
        }


        public static List<string> LiquidEffects(Dose d, RulesConfig cfg)
        {
            var list = new List<string>();
            if (d.Booze > 0) list.Add(Loc.T("nightrun.drug.fx_alcohol", d.Booze, d.Booze * cfg.AlcoholPainPerLayer, Substances.HitPenalty(d, cfg), d.Booze * cfg.AlcoholMeleePerLayer));
            if (d.Fanta > 0) list.Add(Loc.T("nightrun.drug.fx_fanta_layers", d.Fanta));
            if (d.DreamDust > 0) list.Add(Loc.T("nightrun.drug.fx_dream_layers", d.DreamDust, d.DreamDust * cfg.DreamDustPainPerLayer, d.DreamDust * cfg.DreamDustMoveBonus));
            if (d.Nomore > 0) list.Add(Loc.T("nightrun.drug.fx_nomore_layers", d.Nomore, d.Nomore * cfg.NomorePainPerLayer));
            if (d.Caffeine > 0) list.Add(Loc.T("nightrun.drug.fx_caffeine_layers", d.Caffeine, d.Caffeine * cfg.CaffeineAp));
            if (d.Caffeine > 0) list.Add(Loc.T("nightrun.tip.caffeine_hit", cfg.CaffeineHitPenalty));
            if (d.Kcal > 0) list.Add(Loc.T("nightrun.drug.fx_kcal", d.Kcal));
            if (d.WaterMl > 0) list.Add(Loc.T("nightrun.drug.fx_water", d.WaterMl, Provisions.GradeName(d.Grade)));
            if (list.Count == 0) list.Add(Loc.T("nightrun.drug.fx_none"));
            return list;
        }


        private static void ToxicLines(TipSink b, Dose d, RulesConfig cfg)
        {
            int lethal = d.Lethal;
            if (lethal >= cfg.LethalFrom) GameBridge.TipLine(b, Loc.T("nightrun.drug.toxic_lethal_line", Mech("mech_scanner_toxicity_lethal", Loc.T("nightrun.drug.toxicity_lethal")), lethal / cfg.LethalFrom), true);
            else if (lethal >= cfg.ToxicFrom) GameBridge.TipLine(b, Loc.T("nightrun.drug.toxic_toxic_line", Mech("mech_scanner_toxicity_toxic", Loc.T("nightrun.drug.toxicity_toxic"))), true);
            int tier = Substances.DazeTier(d.Euphoria, cfg), daze = DazeOf(d, cfg);

            if (tier > 0 && daze > 0) GameBridge.TipNote(b, Loc.T("nightrun.drug.euphoria_line", EuphoriaName(tier), daze));
        }


        public static string EuphoriaName(int tier)
        {
            string key = tier == 1 ? "mech_scanner_euphoria_weak" : tier == 2 ? "mech_scanner_euphoria_mild" : tier == 3 ? "mech_scanner_euphoria_strong" : "mech_scanner_euphoria_extreme";
            return Mech(key, Loc.T("nightrun.drug.euphoria_fallback", Substances.DazeName(tier)));
        }

        private static string Mech(string key, string fallback)
        {
            string s = null;
            try { s = GameText.Mechanic(key); } catch (Exception) { }
            return string.IsNullOrEmpty(s) || s == key ? fallback : s;
        }


        private static void DepLines(TipSink b, Dose d, RulesConfig cfg)
        {
            int[] dep = LoadDep();
            for (int h = 0; h < 3; h++)
            {
                int add = d.Dep((Habit)h, cfg);
                if (add <= 0) continue;
                bool had = Addicted((Habit)h);
                GameBridge.TipLine(b, Loc.T("nightrun.drug.dep_line", Dependence.Name((Habit)h), dep[h], cfg.DependenceMax, add), true);
                string addiction = AddictionName((Habit)h);
                GameBridge.TipNote(b, had ? Loc.T("nightrun.drug.dep_had", addiction) : Loc.T("nightrun.drug.dep_warn", cfg.DependenceMax, addiction, cfg.DependenceNightly));
            }
        }


        private static string AddictionName(Habit h)
        {
            return h == Habit.Alcohol ? Loc.T("nightrun.drug.addiction_alcohol") : h == Habit.Nicotine ? Loc.T("nightrun.drug.addiction_nicotine") : Loc.T("nightrun.drug.addiction_narcotic");
        }




        public static string BetweenNote(ItemKind kind, string name, Dose d, IntakeResult r, RulesConfig cfg)
        {

            var parts = new List<string>();
            parts.Add(r.Void ? Loc.T("nightrun.drug.note_void") : r.Cleared ? Loc.T("nightrun.drug.note_cleared") : r.Relief > 0 ? Loc.T("nightrun.drug.note_relief", r.Relief) : Loc.T("nightrun.drug.note_no_relief"));
            if (r.HitAdded > 0) parts.Add(Loc.T("nightrun.drug.note_next_hit", r.HitAdded));
            if (d.Booze > 0) parts.Add(Loc.T("nightrun.drug.note_next_booze", d.Booze * cfg.AlcoholMeleePerLayer));
            if (d.Smoke > 0) parts.Add(Loc.T("nightrun.drug.note_next_smoke", d.Smoke * cfg.CigaretteShotHit));
            if (r.LockRoom) parts.Add(Loc.T("nightrun.drug.note_lock_next"));
            else if (r.LockRounds > 0) parts.Add(Loc.TN("nightrun.drug.lock_rounds", r.LockRounds, r.LockRounds));
            if (r.KcalGained > 0) parts.Add(Loc.T("nightrun.drug.note_fed", r.KcalGained));
            if (r.Water.Gained > 0) parts.Add(Loc.T("nightrun.drug.note_water", r.Water.Gained));
            if (r.Water.HpLost > 0) parts.Add(Loc.T("nightrun.drug.note_hp", r.Water.HpLost));
            string fx = string.Join(Loc.T("nightrun.drug.clause_sep"), parts.ToArray());
            var s = new System.Text.StringBuilder();
            if (kind == ItemKind.Liquid) s.Append(Loc.T("nightrun.drug.note_drink_ml", name, d.Ml, fx));
            else s.Append(ByVerb(kind, Loc.T("nightrun.drug.note_drink", name, fx), Loc.T("nightrun.drug.note_take", name, fx),
                Loc.T("nightrun.drug.note_inject", name, fx), Loc.T("nightrun.drug.note_use", name, fx)));

            if (r.Water.GotSick) s.Append(Loc.T("nightrun.drug.note_sick", cfg.SickHitPenalty));
            if (r.GotPoisoned || r.Water.GotPoisoned) s.Append(Loc.T("nightrun.drug.note_poisoned", cfg.PoisonHpPerRoom));
            if (r.Daze > 0) s.Append(Loc.T("nightrun.drug.note_daze", r.Daze));
            if (r.OverdoseHp > 0) s.Append(Loc.T("nightrun.drug.note_over_mild", r.OverdoseHp));
            if (r.Lethal) s.Append(r.Revived ? Loc.T("nightrun.drug.note_overdose_revived", cfg.SaltsHp) : Loc.T("nightrun.drug.note_overdose"));
            string note = s.ToString();
            if (r.Cured) note = RunSession.Cat(note, FoodText.Line(FoodWord.Charcoal, 0, cfg));
            if (d.ImmuneSerum) note = RunSession.Cat(note, FoodText.Line(FoodWord.Serum, cfg.ImmuneSerumRooms, cfg));
            if (d.Steroid) note = RunSession.Cat(note, FoodText.Line(FoodWord.Steroid, cfg.SteroidRooms, cfg));
            return FoodText.After(note, r.Fx, cfg);
        }


        public static string Verb(ItemKind kind)
        {
            switch (VerbKey(kind))
            {
                case "drink": return Loc.T("nightrun.drug.verb_drink");
                case "take": return Loc.T("nightrun.drug.verb_take");
                case "inject": return Loc.T("nightrun.drug.verb_inject");
                default: return Loc.T("nightrun.drug.verb_use");
            }
        }


        public static string VerbKey(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.RedBeer: case ItemKind.Nudka: case ItemKind.Liquid: return "drink";
                case ItemKind.DreamDust: case ItemKind.FantaPill: return "take";
                case ItemKind.Oxymo: case ItemKind.Nomore: return "inject";
                default: return "use";
            }
        }


        public static List<string> BetweenStates(Rules.Loadout st, RulesConfig cfg)
        {
            var list = new List<string>();
            if (st == null || st.Intake == null) return list;
            Intake i = st.Intake;
            if (i.NextBooze > 0) list.Add(Loc.T("nightrun.drug.state_alcohol_next", i.NextBooze * cfg.AlcoholMeleePerLayer, i.NextBooze * cfg.AlcoholHitPerLayer));
            if (i.NextSmoke > 0) list.Add(Loc.T("nightrun.drug.state_steady_next", i.NextSmoke * cfg.CigaretteShotHit));
            if (i.NextLockRoom) list.Add(Loc.T("nightrun.drug.state_numb_next"));
            else if (i.LockRounds > 0) list.Add(Loc.TN("nightrun.drug.state_numb_rounds", i.LockRounds, i.LockRounds));
            if (i.NextDaze > 0) list.Add(Loc.T("nightrun.drug.state_daze_next", i.NextDaze));
            if (i.NextDreamLayers > 0) list.Add(Loc.T("nightrun.drug.state_dream_next", i.NextDreamLayers * cfg.DreamDustMoveBonus));
            if (i.NextFantaHold > 0) list.Add(Loc.T("nightrun.drug.state_hold_next", i.NextFantaHold));
            if (i.Poisoned && st.Needs == null) list.Add(Loc.T("nightrun.term.state_poisoned"));
            if (i.MildPoison > 0) list.Add(i.MildPoison > 1 ? Loc.T("nightrun.status.mild_poison_n", i.MildPoison) : Loc.T("nightrun.drug.state_mild_poison"));
            return list;
        }
    }


    internal sealed class ScanWatcher : UnityEngine.MonoBehaviour
    {
        private bool _failed;

        private void Update()
        {
            if (_failed) return;
            long perf = PerfMeter.Now();
            try { Drugs.RunLater(); Drugs.WatchTick(); }
            catch (Exception e) { _failed = true; ProbeLog.Line("!! 光谱仪记录出错，停用：" + e.Message); }
            PerfMeter.Add("光谱仪记录", perf);
        }
    }
}
