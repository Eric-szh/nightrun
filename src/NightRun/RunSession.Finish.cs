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








        private static List<HandOption> CarriedGuns(PlaceRule ask = null)
        {
            PlaceQuery<GameItem> here = ItemPlaces.Ask(ask ?? PlaceRules.GunOnBoard);
            var list = new List<HandOption>();
            if (_carried == null) return list;
            foreach (HandOption o in _carried.Options)
            {
                if (o == null || !o.IsGun) continue;
                if (here.Is(o.Item)) list.Add(o);
            }
            return list;
        }






        private static List<HandOption> OnBodyGuns(List<HandOption> guns)
        {
            PlaceQuery<GameItem> here = ItemPlaces.Ask(PlaceRules.GunShown);
            var list = new List<HandOption>();
            foreach (HandOption o in guns) if (o != null && here.Is(o.Item)) list.Add(o);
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
            StartCareWatch(where, () => parent != null, carriedOnly, refresh);
            return y;
        }


        private static string StartCareWatch(string where, Func<bool> still, bool carriedOnly, Action refresh)
        {
            int token = ++_careWatch;
            string drawn = CareState(CareFrom(where), carriedOnly, where);
            DevCareFire = () => WatchCare(token, where, still, carriedOnly, drawn + "!", refresh);
            ModHelper.Delay(NightRunMod.Id, CareWatchSeconds, () => WatchCare(token, where, still, carriedOnly, drawn, refresh));
            return drawn;
        }


        private static List<HandOption> CareFrom(string where) { return where == "结算窗口" ? _end.CareGuns : CarriedGuns(); }


        internal static Action DevCareFire;

        private static bool CareWindowOpen(string where)
        {
            return where == "结算窗口" ? SummaryView.IsOpen : where == "路线图" ? RouteView.IsOpen : where == "目标板" ? TargetBoard.IsOpen : true;
        }

        private const float CareWatchSeconds = 0.5f;
        private static int _careWatch;


        private static string CareState(List<HandOption> guns, bool carriedOnly, string where)
        {
            string state = "";
            ProbeLog.Try("看枪械保养变没变", () =>
            {
                var here = new List<string>();
                PlaceRule ask = where == "目标板" ? PlaceRules.CareRedrawBoard : PlaceRules.CareRedraw;
                foreach (HandOption o in guns) if (o != null && ItemPlaces.Is(ask, o.Item)) here.Add(o.Item.uniqueId.ToString());
                state = (here.Count == 0 ? "" : (carriedOnly ? GameBridge.CountCarriedGunParts() : GameBridge.CountGunParts()).ToString()) + "/" + string.Join(",", here.ToArray());
                if (where == "结算窗口") state += "/" + OnBody();
                if (where == "路线图") state += "/" + GainNow(OnBody()).Total + "/" + string.Join(",", WornArmor().ConvertAll(a => a.Key + a.Value).ToArray());
            });
            return state;
        }





        private static void WatchCare(int token, string where, Func<bool> still, bool carriedOnly, string drawn, Action refresh)
        {


            if (token != _careWatch || !still() || refresh == null || Fighting || !CareWindowOpen(where)) return;
            if (CareState(CareFrom(where), carriedOnly, where) != drawn) { ProbeLog.Try("枪械保养变了，重画", refresh); return; }
            ModHelper.Delay(NightRunMod.Id, CareWatchSeconds, () => WatchCare(token, where, still, carriedOnly, drawn, refresh));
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

            string key = StartCareWatch("路线图", () => true, true, ShowRoute);
            if (guns.Count == 0) { DevCareShown.Clear(); return null; }
            while (guns.Count < DevCarePad) guns.Add(guns[0]);
            foreach (HandOption o in guns) key += "|" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o) + "~" + CareLabel(o, guns) + "~" + o.Held.Weapon.Care;
            return new RouteCare
            {
                Count = guns.Count,
                Key = key,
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

            return i < 0 ? "" : CareLabel(_carried.Options[i], SummaryView.IsOpen ? OnBodyGuns(_end.CareGuns) : _route != null ? OnBodyGuns(CarriedGuns()) : CarriedGuns());
        }


        private static void CleanFrom(HandOption gun, Action refresh, string where, bool route = false)
        {
            string why;
            bool ok;

            bool summary = SummaryView.IsOpen;
            bool onBody = summary || route;
            bool there = gun != null && ItemPlaces.Is(onBody ? PlaceRules.CleanOnBody : PlaceRules.CleanAnywhere, gun.Item);
            GameItem usedUp = null;
            if (route && Fighting) { ok = false; why = "在房间里，不能清理"; }
            else if (!there) { ok = false; why = onBody ? "这把枪不在身上，不扣零件" : "这把枪已经不在带着的东西里，不扣零件"; }
            else ok = GameBridge.CleanGun(gun, route, out usedUp, out why);
            if (usedUp != null && _loot.NotMine(usedUp)) { ForgetStashedLoot(usedUp); _loot.Forget(usedUp); }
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
            CleanFrom(o, summary ? (Action)ShowSummary : route ? (Action)ShowRoute : ShowBoard, summary ? "结算窗口" : route ? "路线图" : "目标板", route);
            if (o.Held.Weapon.Care != 1000) { why = "保养度还是 " + Weapons.CarePercent(o.Held.Weapon.Care) + "%（原来 " + Weapons.CarePercent(before) + "%），见日志"; return false; }
            return true;
        }


        private static void GiveStealthMenlu()
        {
            int lost;
            List<GameItem> got = GameBridge.SpawnLootIds(new List<string> { MenluItem.Id }, "nightrun.menlu", out lost);
            Made(got);
            _loot.Take(got);
            _end.PerfectMenlu = got.Count > 0;
            ProbeLog.Line("[完美潜行] 给一件门路：" + (_end.PerfectMenlu ? "放到地面了" : "地面放不下"));
        }





        private static void GiveExitGoods()
        {
            int j = ExitUsed;
            if (j < 0 || _route == null || j >= _route.Exits.Count) return;
            RouteExit x = _route.Exits[j];
            if (x.FromEntry || string.IsNullOrEmpty(x.Goods)) return;
            List<BoxItem> goods = Loots.Loose(LootSource.Exit, new LooseAsk { Node = x.Room >= 0 && x.Room < _route.Nodes.Count ? _route.Nodes[x.Room] : null, Class = x.Goods }, _rng);
            if (goods.Count == 0) { ProbeLog.Line("[撤离点] 撤离点 " + j + " 的地点表里没有这一类，不给货"); return; }
            List<string> ids = goods.ConvertAll(b => b.Id);
            int lost;
            List<GameItem> got = GameBridge.SpawnLootItems(goods, "nightrun.exitgoods", out lost);
            Made(got);
            _loot.Take(got);
            ProbeLog.Try("登记撤离点给的货", () => BookIn(got, BookRules.ExitGoods));
            _end.ExitGoodsClass = x.Goods;
            _end.ExitGoodsGot = got.Count;
            _end.ExitGoodsLost = lost;
            ProbeLog.Line("[撤离点] 从撤离点 " + j + "（" + SiteLoot.ClassName(x.Goods) + "）撤出，给了 " + got.Count + " 件：" + string.Join("、", ids.ToArray()) + (lost > 0 ? "（地面放不下 " + lost + " 件）" : ""));
        }









        private static void ShowSummary()
        {
            EndResult end = _end;

            if (ShowOne("结算窗口", "画窗口", () => FullSummary(end)) || ShowOne("只有标题和按钮的结算窗口", "只有按钮的窗口", () => BareSummary(end))) { end.Shown = true; return; }
            end.Shown = true;

            ProbeLog.Try("关掉没画完的结算窗口", SummaryView.Close);

            ModHelper.Delay(NightRunMod.Id, 0.05f, () => { if (!SummaryView.IsOpen && _awaitLeave) ProbeLog.Try("结算窗口开不出来，直接回店", () => HomeSteps.Back(true)); });
        }

        private static bool ShowOne(string name, string devName, Func<SummarySpec> make)
        {
            bool open = false;
            ProbeLog.Try("开" + name, () =>
            {
                DevFail(devName);
                SummaryView.Show(make(), ShowSummary);
                open = SummaryView.IsOpen;
            });
            return open;
        }

        private static SummarySpec BareSummary(EndResult end)
        {
            return new SummarySpec { Title = end.Down ? Loc.T("nightrun.run.sum_down") : Loc.T("nightrun.run.sum_out"), Escaped = !end.Down, OnBack = HomeSteps.Back };
        }


        private static SumBlock SafeBlock(string name, string title, Func<SumBlock> make)
        {
            SumBlock b = null;
            bool ok = false;
            ProbeLog.Try("结算窗口：算" + name, () => { DevFail(name); b = make(); ok = true; });
            return ok ? b : new SumBlock(title);
        }

        private static SummarySpec FullSummary(EndResult end)
        {
            SummarySpec spec = BareSummary(end);
            spec.Left = SafeBlock("结果", Loc.T("nightrun.run.sum_result"), () => ResultBlock(end));
            spec.Right.Add(SafeBlock("伤势", Loc.T("nightrun.run.sum_wounds"), () => WoundBlock(end)));
            spec.Right.Add(SafeBlock("声望", Loc.T("nightrun.run.sum_rep"), () => RepBlock(end)));
            spec.Right.Add(SafeBlock("枪械保养", Loc.T("nightrun.run.care_title"), () => CareBlock(end)));
            spec.Right.RemoveAll(b => b == null);


            return spec;
        }


        private static SumBlock ResultBlock(EndResult end)
        {
            bool down = end.Down;
            TripScore score = _trip.Score;
            BodyWorth body = OnBody();
            TripGain gain = GainNow(body);
            var result = new SumBlock(Loc.T("nightrun.run.sum_result")) { Dense = true };
            result.Items.Add(SummaryDraw.Banner(_location != null ? Art.Get(_location.Picture) : null, Loc.T("nightrun.run.sum_gain"), Ui.Signed(gain.Total), Loc.T("nightrun.run.sum_credits"),
                Ui.GainColor(gain.Total), down));


            if (down ? !_trip.Insured || end.Loot > 0 : end.AbandonLost >= 0)
            {
                int lost = down ? end.Loot : end.AbandonLost;
                result.Row(Loc.T("nightrun.run.sum_found"), lost > 0 ? Loc.T("nightrun.run.sum_found_lost", lost) : Loc.T("nightrun.run.sum_none"), lost > 0 ? Ui.Bad : Ui.Dim);
            }
            if (!down || gain.Haul > 0) MoneyRow(result, "nightrun.run.sum_haul", gain.Haul);
            if (down && _trip.Insured) result.Row(Loc.T("nightrun.run.sum_carried"), Loc.T("nightrun.run.sum_intact"), Ui.Good);
            else if (down) result.Row(Loc.T("nightrun.run.sum_carried"), gain.Lost > 0 ? Loc.T("nightrun.run.sum_carried_lost_v", end.LostGear, Ui.Signed(-gain.Lost)) : Loc.T("nightrun.run.sum_carried_lost", end.LostGear), Ui.Bad);
            if (gain.Wear > 0) MoneyRow(result, "nightrun.run.sum_wear", -gain.Wear);
            if (gain.Used > 0) MoneyRow(result, "nightrun.run.sum_used", -gain.Used);
            if (gain.Fee > 0) MoneyRow(result, "nightrun.run.sum_fee", -gain.Fee);
            if (gain.Bounty > 0) MoneyRow(result, "nightrun.run.sum_bounty", gain.Bounty);
            if (gain.Cash != 0) MoneyRow(result, "nightrun.run.sum_cash", gain.Cash);
            if (down && !_trip.Insured) result.Row(Loc.T("nightrun.run.insurance"), Loc.T("nightrun.run.uninsured"), Ui.Bad);
            if (down && _trip.Insured) result.Note(Loc.T("nightrun.run.sum_wild_rescue"), Ui.Dim);

            if (end.ExitGoodsClass != null)
            {
                result.Row(Loc.T("nightrun.run.sum_exit_goods"), Loc.T("nightrun.run.sum_exit_goods_n", SiteLoot.ClassName(end.ExitGoodsClass), end.ExitGoodsGot), Ui.Good);
                if (end.ExitGoodsLost > 0) result.Note(Loc.T("nightrun.run.sum_exit_goods_lost", end.ExitGoodsLost), Ui.Warn);
            }
            if (end.Cut != null) result.Row(Loc.T("nightrun.perk.cut_name"), end.Cut, Ui.Bad);
            if (end.Left.Count > 0) result.Row(Loc.T("nightrun.run.sum_left"), Loc.T("nightrun.run.sum_left_n", string.Join(Loc.T("nightrun.elite.sep"), new List<string>(end.Left).ToArray())), Ui.Bad);
            if (end.Shed) result.Row(Loc.T("nightrun.perk.shed_name"), Loc.T("nightrun.perk.shed_row"), Ui.Bad);

            result.Items.Add(SummaryDraw.Stats(new TripTally
            {
                Stats = score.Stats, RoomsDone = _trip.RoomsDone, Items = body.Count, Hot = down || end.AbandonLost >= 0 ? 0 : _loot.Hot, Hp = down ? 0 : _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp, Down = down,
            }));
            if (body.Best != null) result.Row(Loc.T("nightrun.run.sum_best"), Loc.T("nightrun.run.sum_best_v", HomeReturn.NameOf(body.Best), body.BestWorth), Ui.White);
            WeaponTally top = null;
            foreach (WeaponTally t in score.Downed) if (top == null || t.N > top.N) top = t;
            if (top != null) result.Row(Loc.T("nightrun.run.sum_top_weapon"), Loc.T("nightrun.run.sum_top_weapon_v", top.Name, top.N), Ui.White);


            if (!down && _loot.Count > 0) result.Note(Loc.T(_trip.Machines.Count > 0 && MachinesWithMe(out _).Count > 0 ? "nightrun.run.sum_bring_note_machine" : "nightrun.run.sum_bring_note"), Ui.Dim);
            return result;
        }

        private static void MoneyRow(SumBlock b, string key, long v) { b.Row(Loc.T(key), Ui.Signed(v), v > 0 ? Ui.Good : v < 0 ? Ui.Bad : Ui.Dim); }


        private static SumBlock WoundBlock(EndResult end)
        {
            var wound = new SumBlock(Loc.T("nightrun.run.sum_wounds"));
            if (end.WoundPoints <= 0)
            {

                wound.Aside = Loc.T("nightrun.run.sum_no_wound");
            }
            else
            {
                string got = _state.LightInjury && _state.HeavyInjury ? Loc.T("nightrun.run.sum_got_both")
                    : _state.HeavyInjury ? Loc.T("nightrun.run.sum_got_major") : Loc.T("nightrun.run.sum_got_minor");
                bool over = end.WoundNow > Aftermath.WoundThreshold;
                wound.Row(Loc.T("nightrun.run.this_run"), got, Ui.Warn);
                wound.Row(Loc.T("nightrun.run.sum_wounds"), end.WoundNow >= 0 ? Loc.T("nightrun.run.sum_wound_now", end.WoundPoints, end.WoundNow) : "+" + end.WoundPoints, over ? Ui.Bad : Ui.Warn);

                if (end.KitKept) wound.Note(_state.HeavyInjury ? Loc.T("nightrun.run.sum_kit_major") : Loc.T("nightrun.run.sum_kit"), Ui.Dim);

                wound.Note(Loc.T("nightrun.run.sum_wound_bandage"), Ui.Dim);
                wound.Note(over ? Loc.T("nightrun.run.sum_wound_over", Aftermath.WoundThreshold) : Loc.T("nightrun.run.sum_wound_limit", Aftermath.WoundThreshold), over ? Ui.Bad : Ui.Warn);
            }
            return wound;
        }

        private static SumBlock RepBlock(EndResult end)
        {
            var rep = new SumBlock(Loc.T("nightrun.run.sum_rep")) { Dense = true };
            RepSummary(rep);

            if (_trip.Perfect)
            {
                rep.Note(Loc.T("nightrun.rep.sum_perfect"), Ui.Good);
                rep.Note(Loc.T("nightrun.rep.sum_perfect_heat"), Ui.Dim);
                if (end.PerfectMenlu) rep.Note(Loc.T("nightrun.menlu.sum_perfect"), Ui.Dim);
                if (!_devRoute)
                {
                    rep.Note(Loc.T("nightrun.rep.sum_perfect_alert"), Ui.Dim);
                    rep.Note(Loc.T(HasEntryChoice ? "nightrun.rep.sum_perfect_scout" : "nightrun.rep.sum_perfect_scout_gate"), Ui.Dim);
                }
            }


            DevBountyShown = "";
            if (end.BountyPaid > 0)
            {
                string heads = end.BountyEach > 0 && end.BountyHeads > 1 ? Loc.T("nightrun.run.sum_bounty_heads_each", end.BountyHeads, end.BountyEach) : Loc.T("nightrun.run.sum_bounty_heads", end.BountyHeads);
                rep.Note(heads, Ui.Dim);
                DevBountyShown = "治安部赏金: +" + end.BountyPaid + "信用点｜" + heads;
            }

            if (end.ThievesKilled > 0) rep.Note(Loc.T("nightrun.run.sum_thieves_killed", end.ThievesKilled), Ui.Dim);
            if (end.MercsDown > 0) rep.Note(Loc.T("nightrun.run.sum_mercs_down", end.MercsDown), Ui.Dim);
            return rep.Items.Count > 0 ? rep : null;
        }





        private static SumBlock CareBlock(EndResult end)
        {
            List<HandOption> guns = OnBodyGuns(end.CareGuns);
            while (guns.Count > 0 && guns.Count < DevCarePad) guns.Add(guns[0]);
            if (guns.Count == 0) { StartCareWatch("结算窗口", () => true, false, ShowSummary); return null; }
            return new SumBlock(Loc.T("nightrun.run.care_title")).Paged(guns.Count, (parent, x, y, w, from, take) =>
                CareSection(parent, x, y, w, guns, ShowSummary, "结算窗口", SummaryView.TipLayer, 0f, 0f, false, from, take));
        }
    }
}
