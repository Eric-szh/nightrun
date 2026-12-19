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



        private static int _lostGear;
        private static int _woundPoints;
        private static int _woundNow;
        private static bool _kitKept;
        private static int _bountyHeads;
        private static int _mercsDown;
        private static int _thievesKilled;
        private static int _bountyPaid;
        private static int _bountyEach = -1;
        private static readonly List<HandOption> _careGuns = new List<HandOption>();
        private static bool _summaryDown;
        private static int _summaryLoot;







        private static List<HandOption> CarriedGuns()
        {
            var list = new List<HandOption>();
            if (_carried == null) return list;
            foreach (HandOption o in _carried.Options)
            {
                if (o == null || o.Item == null || !o.IsGun) continue;
                bool here = true;
                HandOption x = o;
                ProbeLog.Try("看枪还在不在", () => here = GameBridge.StillHere(x.Item));
                if (here) list.Add(o);
            }
            return list;
        }






        private static List<HandOption> OnBodyGuns(List<HandOption> guns)
        {
            var list = new List<HandOption>();
            foreach (HandOption o in guns)
            {
                if (o == null || o.Item == null) continue;
                bool on = false;
                HandOption x = o;
                ProbeLog.Try("看枪在不在身上", () => on = GameBridge.OnBody(x.Item));
                if (on) list.Add(o);
            }
            return list;
        }


        public static List<HandOption> DevCareGuns() { return OnBodyGuns(CarriedGuns()); }


        public static readonly List<string> DevCareShown = new List<string>();


        public static string DevBountyShown = "";









        internal static float CareSection(RectTransform parent, float x, float y, float w, List<HandOption> guns, Action refresh, string where,
            Func<RectTransform> tipLayer, float boundsW, float boundsH, bool carriedOnly = false, int from = 0, int take = int.MaxValue)
        {
            DevCareShown.Clear();
            int parts = 0;
            ProbeLog.Try("数枪械零件", () => parts = carriedOnly ? GameBridge.CountCarriedGunParts() : GameBridge.CountGunParts());
            bool anyDirty = false;
            int i = 0;
            const float btnW = 60f;
            for (int k = 0; k < guns.Count; k++)
            {
                HandOption gun = guns[k];
                int care = gun.Held.Weapon.Care;
                bool dirty = care < 1000;
                anyDirty |= dirty;
                if (k < from || k - from >= take) continue;
                string label = CareLabel(gun, guns);
                string value = Loc.T("nightrun.run.care_value", Weapons.CarePercent(care));
                Color tint = CareColor(care);

                string shown = label.Length > gun.Name.Length ? gun.Name + "<nobr>" + label.Substring(gun.Name.Length) + "</nobr>" : label;
                if (dirty && parts > 0)
                {
                    Image bg = Ui.RowBg(parent, x, y, w, i);
                    float ny = Ui.Row(parent, x, y, w - btnW - 8f, i, shown, value, tint);
                    float rh = ny - Ui.RowGap - y;
                    if (rh > Ui.RowH) bg.rectTransform.sizeDelta = new Vector2(w, rh);
                    SummaryView.TipButton(parent, x + w - btnW - 4f, y + (rh - (Ui.RowH - 8f)) / 2f, btnW, Ui.RowH - 8f, Loc.T("nightrun.run.clean"), 14f,
                        () => CleanFrom(gun, refresh, where, carriedOnly), Loc.T("nightrun.run.clean_tip"), tipLayer, boundsW, boundsH);
                    y = ny;
                }
                else y = Ui.Row(parent, x, y, w, i, shown, value, tint);
                i++;
                DevCareShown.Add(label + ": " + value + (dirty ? (parts > 0 ? "｜清理" : "｜没有零件") : ""));
            }
            if (anyDirty && parts <= 0) y = Ui.Note(parent, x + 4f, y, w - 8f, Loc.T("nightrun.run.no_gun_parts"), Ui.Dim);
            else if (anyDirty) y = Ui.Note(parent, x + 4f, y, w - 8f, Loc.T(carriedOnly ? "nightrun.run.gun_parts_carried" : "nightrun.run.gun_parts_count", parts), Ui.Dim);
            int token = ++_careWatch;
            string drawn = CareState(guns, carriedOnly);
            DevCareFire = () => WatchCare(token, where, parent, guns, carriedOnly, drawn + "!", refresh);
            ModHelper.Delay(NightRunMod.Id, CareWatchSeconds, () => WatchCare(token, where, parent, guns, carriedOnly, drawn, refresh));
            return y;
        }


        internal static Action DevCareFire;

        private static bool CareWindowOpen(string where)
        {
            return where == "结算窗口" ? SummaryView.IsOpen : where == "路线图" ? RouteView.IsOpen : where == "目标板" ? TargetBoard.IsOpen : true;
        }

        private const float CareWatchSeconds = 0.5f;
        private static int _careWatch;


        private static string CareState(List<HandOption> guns, bool carriedOnly)
        {
            string state = "";
            ProbeLog.Try("看枪械保养变没变", () =>
            {
                int here = 0;
                foreach (HandOption o in guns) if (o != null && o.Item != null && GameBridge.StillHere(o.Item)) here++;
                state = (carriedOnly ? GameBridge.CountCarriedGunParts() : GameBridge.CountGunParts()) + "/" + here;
            });
            return state;
        }





        private static void WatchCare(int token, string where, RectTransform parent, List<HandOption> guns, bool carriedOnly, string drawn, Action refresh)
        {


            if (token != _careWatch || parent == null || refresh == null || Fighting || !CareWindowOpen(where)) return;
            if (CareState(guns, carriedOnly) != drawn) { ProbeLog.Try("枪械保养变了，重画", refresh); return; }
            ModHelper.Delay(NightRunMod.Id, CareWatchSeconds, () => WatchCare(token, where, parent, guns, carriedOnly, drawn, refresh));
        }


        private static Color CareColor(int care)
        {
            CareTier t = Weapons.TierOf(care, Cfg);
            return t == CareTier.Clean ? Ui.White : t == CareTier.Fouled ? Ui.Warn : Ui.Bad;
        }


        internal static bool DevSetCare(int care, out string shown)
        {
            if (_route == null || Fighting) { shown = "要在路线图上"; return false; }
            List<HandOption> guns = OnBodyGuns(CarriedGuns());
            foreach (HandOption o in guns) o.Held.Weapon.Care = Math.Max(0, Math.Min(1000, care));
            ShowRoute();
            shown = "care=" + string.Join("; ", DevCareShown.ToArray());
            return guns.Count > 0;
        }


        internal static int DevCarePad;

        internal static void DevRedrawRoute() { ShowRoute(); }




        private static RouteCare RouteCareBlock()
        {
            List<HandOption> guns = OnBodyGuns(CarriedGuns());
            if (guns.Count == 0) { DevCareShown.Clear(); return null; }
            while (guns.Count < DevCarePad) guns.Add(guns[0]);
            return new RouteCare
            {
                Count = guns.Count,
                Draw = (p, x, y, w, from, take, tip, bw, bh) => CareSection(p, x, y, w, guns, ShowRoute, "路线图", tip, bw, bh, true, from, take),
            };
        }






        private static string CareLabel(HandOption gun, List<HandOption> guns)
        {
            int same = 0;
            foreach (HandOption o in guns) if (o != null && o.Name == gun.Name) same++;
            if (same < 2) return gun.Name;
            string at = null;
            ProbeLog.Try("找枪在哪", () => at = GameBridge.WhereIs(gun.Item));
            return at != null ? Loc.T("nightrun.run.care_label_at", gun.Name, at) : gun.Name;
        }


        public static string DevCareLabel(GameItem item)
        {
            int i = _carried != null ? _carried.OptionOf(item) : -1;

            return i < 0 ? "" : CareLabel(_carried.Options[i], SummaryView.IsOpen ? OnBodyGuns(_careGuns) : _route != null ? OnBodyGuns(CarriedGuns()) : CarriedGuns());
        }


        private static void CleanFrom(HandOption gun, Action refresh, string where, bool route = false)
        {
            string why;
            bool ok;

            bool summary = SummaryView.IsOpen;
            bool onBody = summary || route;
            bool there = gun != null && gun.Item != null && (onBody ? GameBridge.OnBody(gun.Item) : GameBridge.StillHere(gun.Item));
            GameItem usedUp = null;
            if (route && Fighting) { ok = false; why = "在房间里，不能清理"; }
            else if (!there) { ok = false; why = onBody ? "这把枪不在身上，不扣零件" : "这把枪已经不在带着的东西里，不扣零件"; }
            else ok = GameBridge.CleanGun(gun, route, out usedUp, out why);
            if (usedUp != null && _loot.Contains(usedUp)) { ForgetStashedLoot(usedUp); _loot.Remove(usedUp); }
            if (ok && route) _note = Loc.T("nightrun.run.cleaned_note", gun.Name);
            if (!ok) ProbeLog.Line("[保养] " + where + "清理 " + gun.Name + " 没做成：" + why);
            else ProbeLog.Line("[保养] 在" + where + "清理了 " + gun.Name);
            if (refresh != null) refresh();
        }


        public static GameItem DevItemOf(WeaponSpec w, out string name)
        {
            name = "";
            if (_carried == null || w == null) return null;
            foreach (HandOption o in _carried.Options)
                if (o != null && o.Held != null && o.Held.Weapon == w) { name = o.Name; return o.Item; }
            return null;
        }


        public static bool DevCleanGun(GameItem item, out string why)
        {
            why = "";
            int i = _carried != null ? _carried.OptionOf(item) : -1;
            if (i < 0) { why = "这一趟带着的东西里没有这把枪"; return false; }
            HandOption o = _carried.Options[i];
            int before = o.Held.Weapon.Care;
            bool summary = SummaryView.IsOpen;
            bool route = !summary && _route != null && !Fighting;
            CleanFrom(o, summary ? (Action)(() => ShowSummary(_summaryDown, _summaryLoot)) : route ? (Action)ShowRoute : ShowBoard, summary ? "结算窗口" : route ? "路线图" : "目标板", route);
            if (o.Held.Weapon.Care != 1000) { why = "保养度还是 " + Weapons.CarePercent(o.Held.Weapon.Care) + "%（原来 " + Weapons.CarePercent(before) + "%），见日志"; return false; }
            return true;
        }


        private static int _summaryAbandonLost = -1;


        private static string _exitGoodsClass;
        private static int _exitGoodsGot, _exitGoodsLost;


        private static bool _perfectMenlu;


        private static void GiveStealthMenlu()
        {
            int lost;
            List<GameItem> got = GameBridge.SpawnLootIds(new List<string> { MenluItem.Id }, "nightrun.menlu", out lost);
            _loot.AddRange(got);
            _perfectMenlu = got.Count > 0;
            ProbeLog.Line("[完美潜行] 给一件门路：" + (_perfectMenlu ? "放到地面了" : "地面放不下"));
        }





        private static void GiveExitGoods()
        {
            int j = ExitUsed;
            if (j < 0 || _route == null || j >= _route.Exits.Count) return;
            RouteExit x = _route.Exits[j];
            if (x.FromEntry || string.IsNullOrEmpty(x.Goods)) return;
            string table = x.Room >= 0 && x.Room < _route.Nodes.Count && _route.Nodes[x.Room].Goods != null ? _route.Nodes[x.Room].Goods : _route.SiteId;
            SiteLootTable site = SiteLoot.ForRun(table, Challenge.RewardBasis(_route, _route.SiteId, Cfg), Cfg);
            if (site == null) { ProbeLog.Line("[撤离点] 地点表 " + table + " 没有四档表，不给货"); return; }
            List<string> ids = SiteLoot.RollExitGoods(site, x.Goods, Cfg.ExitGoodsItems(_route.SiteId), _rng, Cfg);
            int lost;
            List<GameItem> got = GameBridge.SpawnLootIds(ids, "nightrun.exitgoods", out lost);
            _loot.AddRange(got);
            ProbeLog.Try("登记撤离点给的货", () => RegisterFound(got));
            _exitGoodsClass = x.Goods;
            _exitGoodsGot = got.Count;
            _exitGoodsLost = lost;
            ProbeLog.Line("[撤离点] 从撤离点 " + j + "（" + SiteLoot.ClassName(x.Goods) + "）撤出，给了 " + got.Count + " 件：" + string.Join("、", ids.ToArray()) + (lost > 0 ? "（地面放不下 " + lost + " 件）" : ""));
        }

        private static void FinishRun(bool down)
        {
            ProbeLog.Section(down ? "这趟结束：倒下" + (_insured ? "（有保险）" : "（没保险）") : _abandonedRun ? "这趟结束：放弃并返回" : "这趟结束：撤出来了");
            NightMusic.Finish(down);
            ProbeLog.Try("收走门禁卡", CollectGatePasses);


            _summaryAbandonLost = -1;
            if (_abandonedRun)
            {
                _summaryAbandonLost = _loot.Count;
                ProbeLog.Line("[路线] 进过房间后放弃并返回：这一趟搜到的 " + _loot.Count + " 件不带回");
                ProbeLog.Try("放弃：战利品里自己的东西挪出来", () => RescueOwnFromLoot());
                ProbeLog.Try("放弃：丢掉战利品", () =>
                {
                    foreach (GameItem item in _loot) if (item != null) { ForgetStashedLoot(item); item.Destroy(); }
                });
                _loot.Clear();
                _stolenValue = 0;
                _hotCount = 0;
            }

            _exitGoodsClass = null;
            _exitGoodsGot = 0;
            _exitGoodsLost = 0;
            if (!down && !_abandonedRun) ProbeLog.Try("撤离点给货", GiveExitGoods);

            ProbeLog.Try("夺械：没夺回来的销毁", () => SettleDisarmedAll(down ? "你倒下了" : _abandonedRun ? "放弃并返回" : "撤出来了", down));

            ProbeLog.Try("销毁格子放回", () => TrashWindow.PutBack(down ? "倒下" : "撤出来"));
            CloseCapture();

            ProbeLog.Try("销毁箱子里留着的物品", () => LootWindow.DropKept());
            DropBarterHeld();
            ProbeLog.Try("结算前辈遗骸", () => SettleRemains(down));
            Active = false;
            GearWindow.RefreshHandTips();
            CloseWindow(RouteId);


            if (_route != null && _route.Finished && !_route.ShortcutOpen && _location != null && !string.IsNullOrEmpty(_route.ShortcutKey))
                ProbeLog.Try("记检修通道", () =>
                {
                    ModHelper.SetModDataInt(NightRunMod.Id, _route.ShortcutKey, 1);
                    ProbeLog.Line("[路线] " + _location.Name + "「" + _route.MapName + "」的核心房打通了，检修通道以后开着（键 " + _route.ShortcutKey + "）");
                });
            ProbeLog.Try("扣消耗品", () => GameBridge.Consume(_carried, _state.Items, _state.Ammo));

            ProbeLog.Try("饮食需求：还剩下的", () => CompatDiet.GiveBack(_state.Needs, down ? "倒下" : "撤出来"));

            _summaryShed = _shedBag;
            _shedBag = false;
            if (_summaryShed) ProbeLog.Try("金蝉脱壳：丢下背包里的东西", LeaveBackpack);



            ProbeLog.Try("记手气", () =>
            {
                if (_luck == null || _lootTrip == null) return;
                _luck.EndTrip(_lootTrip, Cfg);
                ProbeLog.Line("[掉落] 这一趟搜了 " + _lootTrip.Searched + " 个箱子，见过抢手货 " + _lootTrip.SawHot + "，头彩 " + _lootTrip.Jackpots + " 件"
                    + (_lootTrip.GuaranteeUsed ? "，用了保底" : "") + " → 连续 " + _luck.DryTrips + " 趟没见过，倍数 " + _luck.LuckPct + "%");
                LuckFile.Save(_luck, _devRoute || DevInspect.Running || DevAutoTest.Active);
            });
            _lootTrip = null;
            _luck = null;





            _careGuns.Clear();
            ProbeLog.Try("记保养度", () =>
            {
                foreach (HandOption o in CarriedGuns())
                {
                    if (down && (!_insured || _loot.Contains(o.Item))) continue;
                    _careGuns.Add(o);
                }
                if (_devRoute || DevInspect.Running || DevAutoTest.Active)
                    ProbeLog.Line("[保养] 开发用的这一趟不写回保养度（" + (_devRoute ? "开发拼的路线" : "巡检或无人测试") + "）");
                else
                    ProbeLog.Line("[保养] 写回 " + GameBridge.WriteCareBack(_careGuns, Cfg) + " 把枪的保养度");
            });


            _summaryCut = null;
            if (!down && !_abandonedRun) ProbeLog.Try("有人抽成", TakeCut);
            ProbeLog.Try("手痒、心软", () => SettleDayPerks(down));

            int lootCount = _loot.Count;

            bool ownKit = false, foundKit = false;
            ProbeLog.Try("看手术工具", () => KitOnHand(out ownKit, out foundKit));
            _kitKept = Economy.KitKept(ownKit, foundKit, down, _insured);
            if (ownKit || foundKit)
                ProbeLog.Line("[伤势] 手术工具：自己带的 " + ownKit + "，这一趟搜到的 " + foundKit + "，" + (down ? "倒下" + (_insured ? "（有保险）" : "（没保险）") : "撤出来") + " → " + (_kitKept ? "带回店" : "没带回"));
            _lostGear = 0;
            if (down)
            {

                if (_insured) ProbeLog.Try("战利品里自己的东西挪出来", () => RescueOwnFromLoot());
                else ProbeLog.Try("倒下不丢的送回店", KeepKeepsakes);
                ProbeLog.Try("丢掉战利品", () =>
                {
                    foreach (GameItem item in _loot) if (item != null) { ForgetStashedLoot(item); item.Destroy(); }
                });
                _loot.Clear();

                if (!_insured) ProbeLog.Try("丢掉自己的装备", () => _lostGear = Aftermath.LoseCarried() + DropStashedGround("倒下没投保"));
            }



            _woundPoints = Economy.WoundPoints(_state.LightInjury, _state.HeavyInjury, _kitKept, Cfg);
            _woundNow = -1;
            ProbeLog.Try("记伤势", () => _woundNow = Aftermath.ApplyWounds(_woundPoints, _kitKept));



            _repApplied = null;
            _repRefused.Clear();
            ProbeLog.Try("结算声望", () => RepFinish(down));

            ProbeLog.Try("完美潜行", () => PerfectStealth(down));
            _perfectMenlu = false;
            if (_perfect && !_abandonedRun) ProbeLog.Try("完美潜行：给门路", GiveStealthMenlu);


            _bountyHeads = 0;
            _bountyPaid = 0;
            _bountyEach = -1;
            _thievesKilled = 0;
            _mercsDown = Economy.MercDown(_incidents);
            ProbeLog.Try("治安部赏金", () =>
            {
                _thievesKilled = Economy.ThiefKilled(_incidents);
                int heads;
                int total = Economy.ThiefBounty(_incidents, Cfg, out heads);
                if (heads <= 0 || total <= 0) return;
                _bountyHeads = heads;
                _bountyPaid = Aftermath.PayBounty(heads, total / heads, out _bountyEach);
            });

            ProbeLog.Try("清点", () => GameBridge.DumpCarried("这趟结束之后"));
            if (NightRunMod.Dev) ProbeLog.Try("刷新开发面板", DevPanel.RefreshIfStale);
            DataRecFinish(down, lootCount);
            _awaitLeave = true;
            ShowSummary(down, lootCount);
            ProbeLog.Flush();
        }









        private static void ShowSummary(bool down, int lootCount)
        {
            _summaryDown = down;
            _summaryLoot = lootCount;
            int hp = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;
            var spec = new SummarySpec { Title = down ? Loc.T("nightrun.run.sum_down") : Loc.T("nightrun.run.sum_out"), Escaped = !down };


            var result = new SumBlock(Loc.T("nightrun.run.sum_result"));
            result.Picture = _location != null ? Art.Get(_location.Picture) : null;
            if (down)
            {
                result.Row(Loc.T("nightrun.run.sum_rooms"), Loc.T("nightrun.run.sum_rooms_n", _roomsDone), Ui.White);
                result.Row(Loc.T("nightrun.run.sum_found"), lootCount > 0 ? Loc.T("nightrun.run.sum_found_lost", lootCount) : Loc.T("nightrun.run.sum_none"), lootCount > 0 ? Ui.Bad : Ui.Dim);
                result.Row(Loc.T("nightrun.run.insurance"), _insured ? Loc.T("nightrun.run.insured") : Loc.T("nightrun.run.uninsured"), _insured ? Ui.Good : Ui.Bad);
                result.Row(Loc.T("nightrun.run.sum_carried"), _insured ? Loc.T("nightrun.run.sum_intact") : Loc.T("nightrun.run.sum_carried_lost", _lostGear), _insured ? Ui.Good : Ui.Bad);
                if (_insured) result.Note(Loc.T("nightrun.run.sum_wild_rescue"), Ui.Dim);
            }
            else
            {
                result.Row(Loc.T("nightrun.run.sum_rooms"), Loc.T("nightrun.run.sum_rooms_n", _roomsDone), Ui.Good);
                result.Row(Loc.T("nightrun.run.sum_hp_left"), Loc.T("nightrun.run.sum_hp_n", hp), Ui.Good);
                if (_summaryAbandonLost >= 0)
                    result.Row(Loc.T("nightrun.run.sum_found"), _summaryAbandonLost > 0 ? Loc.T("nightrun.run.sum_found_lost", _summaryAbandonLost) : Loc.T("nightrun.run.sum_none"), _summaryAbandonLost > 0 ? Ui.Bad : Ui.Dim);
                if (_exitGoodsClass != null)
                {
                    result.Row(Loc.T("nightrun.run.sum_exit_goods"), Loc.T("nightrun.run.sum_exit_goods_n", SiteLoot.ClassName(_exitGoodsClass), _exitGoodsGot), Ui.Good);
                    if (_exitGoodsLost > 0) result.Note(Loc.T("nightrun.run.sum_exit_goods_lost", _exitGoodsLost), Ui.Warn);
                }

                if (_hotCount > 0) result.Row(Loc.T("nightrun.run.sum_stolen"), Loc.T("nightrun.run.sum_stolen_n", _hotCount), Ui.Warn);
                if (_summaryCut != null) result.Row(Loc.T("nightrun.perk.cut_name"), _summaryCut, Ui.Bad);
                if (_summaryShed) result.Row(Loc.T("nightrun.perk.shed_name"), Loc.T("nightrun.perk.shed_row"), Ui.Bad);
                if (lootCount > 0) result.Note(Loc.T("nightrun.run.sum_bring_note"), Ui.Dim);
            }
            spec.Left = result;


            var wound = new SumBlock(Loc.T("nightrun.run.sum_wounds"));
            if (_woundPoints <= 0)
            {

                wound.Row(Loc.T("nightrun.run.this_run"), Loc.T("nightrun.run.sum_no_wound"), Ui.Dim);
            }
            else
            {
                string got = _state.LightInjury && _state.HeavyInjury ? Loc.T("nightrun.run.sum_got_both")
                    : _state.HeavyInjury ? Loc.T("nightrun.run.sum_got_major") : Loc.T("nightrun.run.sum_got_minor");
                bool over = _woundNow > Aftermath.WoundThreshold;
                wound.Row(Loc.T("nightrun.run.this_run"), got, Ui.Warn);
                wound.Row(Loc.T("nightrun.run.sum_wounds"), _woundNow >= 0 ? Loc.T("nightrun.run.sum_wound_now", _woundPoints, _woundNow) : "+" + _woundPoints, over ? Ui.Bad : Ui.Warn);

                if (_kitKept) wound.Note(_state.HeavyInjury ? Loc.T("nightrun.run.sum_kit_major") : Loc.T("nightrun.run.sum_kit"), Ui.Dim);

                wound.Note(Loc.T("nightrun.run.sum_wound_bandage"), Ui.Dim);
                wound.Note(over ? Loc.T("nightrun.run.sum_wound_over", Aftermath.WoundThreshold) : Loc.T("nightrun.run.sum_wound_limit", Aftermath.WoundThreshold), over ? Ui.Bad : Ui.Warn);
            }
            spec.Right.Add(wound);

            SumBlock rep = RepSummary();

            if (_perfect)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                rep.Note(Loc.T("nightrun.rep.sum_perfect"), Ui.Good);
                rep.Note(Loc.T("nightrun.rep.sum_perfect_heat"), Ui.Dim);
                if (_perfectMenlu) rep.Note(Loc.T("nightrun.menlu.sum_perfect"), Ui.Dim);
                if (!_devRoute)
                {
                    rep.Note(Loc.T("nightrun.rep.sum_perfect_alert"), Ui.Dim);
                    rep.Note(Loc.T("nightrun.rep.sum_perfect_scout"), Ui.Dim);
                }
            }


            DevBountyShown = "";
            if (_bountyPaid > 0)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                rep.Row(Loc.T("nightrun.run.sum_bounty"), Loc.T("nightrun.run.sum_bounty_value", _bountyPaid), Ui.Good);
                string heads = _bountyEach > 0 && _bountyHeads > 1 ? Loc.T("nightrun.run.sum_bounty_heads_each", _bountyHeads, _bountyEach) : Loc.T("nightrun.run.sum_bounty_heads", _bountyHeads);
                rep.Note(heads, Ui.Dim);
                DevBountyShown = "治安部赏金: +" + _bountyPaid + "信用点｜" + heads;
            }

            if (_thievesKilled > 0)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                rep.Note(Loc.T("nightrun.run.sum_thieves_killed", _thievesKilled), Ui.Dim);
            }
            if (_mercsDown > 0)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                rep.Note(Loc.T("nightrun.run.sum_mercs_down", _mercsDown), Ui.Dim);
            }
            if (rep != null) spec.Right.Add(rep);



            List<HandOption> careNow = OnBodyGuns(_careGuns);
            while (careNow.Count > 0 && careNow.Count < DevCarePad) careNow.Add(careNow[0]);
            if (careNow.Count > 0)
            {
                List<HandOption> guns = careNow;
                spec.Right.Add(new SumBlock(Loc.T("nightrun.run.care_title")).Paged(guns.Count, (parent, x, y, w, from, take) =>
                    CareSection(parent, x, y, w, guns, () => ShowSummary(_summaryDown, _summaryLoot), "结算窗口", SummaryView.TipLayer, 0f, 0f, false, from, take)));
            }




            spec.OnBack = () =>
            {
                ProbeLog.Line("[夜行] 在结算窗口点了返回店铺");
                ProbeLog.Flush();
                if (BackHome) { SummaryStranded("点了返回店铺"); return; }
                if (down) CloseWindow(SummaryId);

                ProbeLog.Try("销毁格子放回", () => TrashWindow.PutBack("返回店铺"));
                ProbeLog.Try("送回没带走的预设物品", () => GameBridge.ReturnStrays(_pulled));
                ProbeLog.Try("送回奇物机器", () => ReturnMachines(down));
                ModHelper.ReturnFromAfterhour(!down);
            };
            SummaryView.Show(spec, () => ShowSummary(_summaryDown, _summaryLoot));
        }
    }
}
