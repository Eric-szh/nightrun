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


        private static string KindName(RouteNode n)
        {
            if (!NRD.DirectorHost.Native) return KindNameBase(n);
            string outcome = KindNameBase(n);
            NRD.HiveNodeTitle.After(n, ref outcome);
            return outcome;
        }

        private static string KindNameBase(RouteNode n)
        {
            if (n.Boss) return Sites.BossLabel;

            RoomKind k = n.ShownKind;
            string s = k == RoomKind.Clear ? Loc.T("nightrun.run.kind_clear")
                     : k == RoomKind.Fetch ? (n.Layout != null && n.Layout.Private ? Loc.T("nightrun.run.kind_theft") : Loc.T("nightrun.run.kind_fetch"))
                     : k == RoomKind.Sneak ? Loc.T("nightrun.run.kind_sneak") : k == RoomKind.Trade ? Loc.T("nightrun.run.kind_trade") : Loc.T("nightrun.run.kind_rest");
            return n.Core ? Loc.T("nightrun.run.kind_core", s) : s;
        }

        private static string NodeLabel(RouteNode n)
        {
            return n.Kind == RoomKind.Rest ? KindName(n) : Loc.T("nightrun.run.node_label", KindName(n), n.Danger);
        }








        private static void ShowRoute()
        {
            if (_luckEnded) { _luckEnded = false; _note = Cat(_note, Loc.T("nightrun.food.log_luck_end")); }
            int hp = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;
            var spec = new RouteSpec
            {
                Place = _location != null ? _location.Name : Loc.T("nightrun.run.place_default"),
                Insured = _insured ? Loc.T("nightrun.run.insured") : Loc.T("nightrun.run.uninsured"),
                InsuredOn = _insured,
                Hp = hp, MaxHp = _state.MaxHp(Cfg),
                Picture = _location != null ? Art.Get(_location.Picture) : null,
                Cfg = Cfg, Needs = _state.Needs, Pain = _state.Pain,
                Stamina = _state.Stamina < 0 ? Cfg.StaminaMax : _state.Stamina,
                StaminaCap = _state.StaminaCap(Cfg),
                Statuses = StatusList.Between(_state, Cfg),
                Note = _note,
            };

            bool xray = false;
            ProbeLog.Try("找X射线扫描仪", () => xray = HasCarried(GameBridge.XrayScannerId));
            RouteMap.ShowGoods = xray;
#if !NR_RELEASE
            if (RouteMap.DevForceGoods) RouteMap.ShowGoods = true;
#endif
            spec.DrawMap = (root, w, h, safeTop) => RouteMap.Draw(root, w, h, safeTop, _route, Cfg, KindName, EnterFromMap);
            foreach (RouteNode n in _route.Nodes) if (n.Done && !n.Routed) spec.Done++;
            spec.Hands[0] = HandOf(0, _carried.Left);
            spec.Hands[1] = HandOf(1, _carried.Right);


            spec.Hint = null;
            ProbeLog.Try("路线图枪械保养", () => spec.Care = RouteCareBlock());




            if (_ammoHand >= 0 && (_rubbleNode != null || _state.Hand(_ammoHand) == null || _state.Hand(_ammoHand).Weapon == null || !_state.Hand(_ammoHand).Weapon.IsGun)) _ammoHand = -1;
            if (_ammoHand >= 0) spec.AmmoMenu = AmmoMenuSpec();
            if (_rubbleNode != null) RubbleLines(spec);
            else spec.Lines.Add(LeaveLine());



            if (RouteMap.ShowGoods && _route != null && _route.Nodes.Exists(x => !x.Done && (x.Boxes != null ? x.Boxes.Exists(bx => bx.Count > 0) : x.Goods != null && RoomGoods.Name(x.Goods) != null)))
                spec.LogLines.Add(RouteLine.Of(Loc.T("nightrun.run.xray_legend"), Ui.Cyan, 14f));


            string cartelLine = CartelAlarmLine();
            if (cartelLine != null) spec.LogLines.Add(RouteLine.Of(cartelLine, Ui.Bad, 14f));
            string junkLine = JunkLine();
            if (junkLine != null) spec.LogLines.Add(RouteLine.Of(junkLine, Ui.Bad, 14f));
            string gearLine = GearLine();
            if (gearLine != null) spec.LogLines.Add(RouteLine.Of(gearLine, Ui.Bad, 14f));
            string alarmLine = AlarmLine();
            if (alarmLine != null) spec.LogLines.Add(RouteLine.Of(alarmLine, Ui.Bad, 14f));
            RouteView.Show(spec, () => { if (Active && _route != null && _state != null && !Fighting) ShowRoute(); });
            if (NRD.DirectorHost.Native) NRD.SceneWarmup.After(_route);
        }





        private static string AlarmLine()
        {
            if (_route == null) return null;
            if (_route.AlarmRaised) return Loc.T("nightrun.run.alarm_raised");
            bool any = false;
            foreach (RouteNode n in _route.Nodes) if (!n.Done && n.Alarm != null && n.Alarm.State == AlarmState.Armed) any = true;
            if (!any) return null;

            bool cutter = false;
            ProbeLog.Try("找剪线钳", () => cutter = HasCutter());
            return cutter ? null : Loc.T("nightrun.run.alarm_armed");
        }


        public static string DevAlarmLine() { return AlarmLine(); }


        private static string CartelAlarmLine()
        {
            if (_route == null || _route.SiteId != Sites.CartelId || _route.AlarmRaised) return null;
            return Loc.T("nightrun.cartel.report_rule");
        }


        public static string DevCartelAlarmLine() { return CartelAlarmLine(); }





        private static string JunkLine()
        {
            if (_route == null || _route.SiteId != Sites.CartelId) return null;
            bool has = false;
            ProbeLog.Try("找小垃圾", () => { foreach (string id in Abilities.JunkIds) if (!has && HasCarried(id)) has = true; });
            return has ? null : Loc.T("nightrun.cartel.no_junk");
        }


        public static string DevJunkLine() { return JunkLine(); }





        private static string GearLine()
        {
            if (_route == null) return null;
            bool has = true;
            ProbeLog.Try("看带没带装备", () => has = GameBridge.CarriesGear());
            return has ? null : Loc.T("nightrun.run.no_gear");
        }


        public static string DevGearLine() { return GearLine(); }





        private static bool HasCarried(string identifier)
        {
            List<GameItem> items = GameBridge.CarriedOwned();
            if (items != null)
                foreach (GameItem item in items) if (item != null && item.identifier == identifier && !KnifeSlots.InKnife(item)) return true;
            foreach (GameItem item in GearWindow.Items()) if (item != null && item.identifier == identifier && !KnifeSlots.InKnife(item)) return true;
            return false;
        }


        public static string DevRouteChips { get { return RouteView.DevChipNames; } }


        public static string DevRouteStates { get { return _state == null ? "" : StatusList.Flat(StatusList.Between(_state, Cfg)); } }






        private static RouteHand HandOf(int h, int index)
        {

            string hand = h == 0 ? Loc.T("nightrun.run.left_hand") : Loc.T("nightrun.run.right_hand");

            if (index < 0 && _state != null && TwoHands.Blocked(new[] { _state.Left, _state.Right }, h))
            {
                string gunName = TwoHandGunNameBetween();
                return new RouteHand { Name = hand, Line1 = Loc.T("nightrun.run.two_handed"), Blocked = true,
                    BlockText = Loc.T("nightrun.battle.hand_two", gunName), Tip = Loc.T("nightrun.battle.two_hand_tip", gunName) };
            }
            if (index < 0) return new RouteHand { Name = hand, Line1 = Loc.T("nightrun.run.empty_hand"),
                BlockText = Loc.T("nightrun.battle.hand_empty", Weapons.Melee("unarmed", WeaponClass.Unarmed, Cfg).Damage) };
            HandOption o = _carried.Options[index];
            string detail = o.IsGun ? GunLine(o.Held) : o.Detail;
            var rh = new RouteHand { Name = hand, Line1 = o.Name, Line2 = detail };
            HeldItem held = _state != null ? _state.Hand(h) : null;
            rh.BlockText = HandBlockText(o.Name, held);
            if (o.IsGun && held != null && held.Weapon != null && held.Weapon.IsGun)
            {

                rh.OnRight = () => ServiceHandBetweenRooms(h, "右键点手块");

                string why;
                bool canReload = held.Jammed ? _state.ClearJam(h, true, out why) : _state.Reload(h, false, Reloading.Pick(held, _state.Ammo), true, out why);
                rh.Reload = new RouteBtn
                {
                    Label = Loc.T("nightrun.battle.btn_reload"), Icon = held.Jammed ? "nr_icon_reload_jam_s" : "nr_icon_reload_s", IconW = 26f,
                    Usable = canReload, Tip = ReloadBtnTip(h), OnClick = () => ServiceHandBetweenRooms(h, "换弹按钮"),
                };
                rh.Ammo = new RouteBtn
                {
                    Label = Loc.T("nightrun.battle.ammo_type"), Icon = "nr_icon_ammo_s", IconW = 34f,
                    Usable = HasOtherRoundsBetween(h), Tip = AmmoBtnTip(h), OnClick = () => ToggleAmmoPanel(h),
                };

                if (held.Weapon.HasModes)
                {
                    WeaponSpec mw = held.Weapon;
                    rh.Mode = new RouteBtn
                    {
                        Label = BattleView.ModeLabel(mw), Usable = true, Tip = BattleView.ModeTip(mw),
                        OnClick = () => { mw.Mode = Battle.NextMode(mw); ShowRoute(); },
                    };
                }
            }
            return rh;
        }


        private static string HandBlockText(string name, HeldItem held)
        {
            if (held == null || held.Weapon == null) return name;
            if (held.Weapon.Zap != ZapKind.None) return BattleView.CellHandText(name, held, _state != null ? _state.Cells : null);
            if (!held.Weapon.IsGun) return Loc.T("nightrun.battle.hand_melee", name, held.Weapon.Damage);
            if (held.Weapon.Cell) return BattleView.CellHandText(name, held, _state != null ? _state.Cells : null);
            int spare = AmmoKeys.Total(_state != null ? _state.Ammo : null, held.Weapon.Caliber);
            return held.Jammed ? Loc.T("nightrun.battle.hand_gun_jammed", name, held.Loaded, held.Weapon.Magazine, BattleView.AmmoShort(held.Rounds), spare)
                               : Loc.T("nightrun.battle.hand_gun", name, held.Loaded, held.Weapon.Magazine, BattleView.AmmoShort(held.Rounds), spare);
        }


        private static string TwoHandGunNameBetween()
        {
            int holder = _state == null ? -1 : TwoHands.Holder(new[] { _state.Left, _state.Right });
            int idx = holder < 0 || _carried == null ? -1 : holder == 0 ? _carried.Left : _carried.Right;
            return idx < 0 ? Loc.T("nightrun.battle.this_weapon") : _carried.Options[idx].Name;
        }





        private static void RubbleLines(RouteSpec spec)
        {
            string lightName = LightCarried();
            bool light = lightName != null;
            spec.PanelTitle = Loc.T("nightrun.run.rubble_title");
            spec.Lines.Add(RouteLine.Of(Loc.T("nightrun.run.rubble_desc", KindName(_rubbleNode)), Ui.Ink));

            RouteLine crawlRow = RouteLine.Pair(Loc.T("nightrun.run.rubble_crawl"), Loc.T("nightrun.run.rubble_crawl_odds", Rules.Rubble.MinorChance(light, Cfg), Rules.Rubble.MajorChance(light, Cfg)), Ui.Warn);
            crawlRow.OnClick = () => RubbleCrawl();
            spec.Lines.Add(crawlRow);
            spec.Lines.Add(RouteLine.Of(light ? Loc.T("nightrun.run.rubble_light", lightName) : Loc.T("nightrun.run.rubble_no_light"), Ui.Dim, 14f));
            var buttons = new List<RouteBtn> { new RouteBtn { Label = Loc.T("nightrun.run.rubble_crawl"), OnClick = () => ProbeLog.Try("塌方：穿过", RubbleCrawl) } };
            foreach (string tool in Rules.Rubble.Tools)
            {
                if (!HasLoose(tool)) continue;
                string t = tool;
                RouteLine toolRow = RouteLine.Pair(Loc.T("nightrun.run.rubble_use", Rules.Rubble.ToolName(t)), Loc.T("nightrun.run.rubble_clear_odds", Rules.Rubble.BreakChance(t, Cfg)), Ui.White);
                toolRow.OnClick = () => RubbleClear(t);
                spec.Lines.Add(toolRow);
                buttons.Add(new RouteBtn { Label = Rules.Rubble.ToolName(t), OnClick = () => ProbeLog.Try("塌方：清理", () => RubbleClear(t)) });
            }
            spec.Lines.Add(RouteLine.Of(Loc.T("nightrun.run.rubble_tools_hint"), Ui.Dim, 14f));
            buttons.Add(new RouteBtn { Label = Loc.T("nightrun.run.cancel"), OnClick = () => { _rubbleNode = null; _rubbleEdge = null; ShowRoute(); } });
            spec.Lines.Add(new RouteLine { Buttons = buttons });

        }

        private static void RubbleCrawl()
        {
            bool light = LightCarried() != null;
            int injury = Rules.Rubble.Crawl(_rng, light, Cfg);

            if (injury > 0 && Rules.Luck.TrySave(_state, _rng, Cfg))
            {
                ProbeLog.Line("[路线] 塌方：强行穿过" + (light ? "（带手电）" : "") + "，本该" + (injury == 2 ? "重伤" : "轻伤") + "，运气 " + _state.Luck + " 躲过了");
                DataRecRubble("crawl", "luck_saved");
                PassRubble(MechText("mech_scav_luck_saved"), false);
                return;
            }
            int before = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;
            Rules.Rubble.ApplyInjury(_state, injury, Cfg);
            int after = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;

            string what = injury == 2 ? Loc.T("nightrun.run.rubble_major", before - after)
                        : injury == 1 ? Loc.T("nightrun.run.rubble_minor", before - after) : Loc.T("nightrun.run.rubble_safe");
            ProbeLog.Line("[路线] 塌方：强行穿过" + (light ? "（带手电）" : "") + "，" + what);
            DataRecRubble("crawl", injury == 2 ? "major" : injury == 1 ? "minor" : "safe");
            PassRubble(what, injury > 0);
        }

        private static void RubbleClear(string tool)
        {
            GameItem item = FindLoose(tool);
            if (item == null) { _note = Loc.T("nightrun.run.tool_missing", Rules.Rubble.ToolName(tool)); ShowRoute(); return; }
            bool broke = _rng.Percent(Rules.Rubble.BreakChance(tool, Cfg));
            if (broke) item.Destroy();
            string reward = Rules.Rubble.Reward(tool);
            if (reward != null) GameBridge.DevGive(reward);
            ProbeLog.Line("[路线] 塌方：用" + tool + "清开，" + (broke ? "工具报废" : "工具完好") + "，得到 " + reward);

            string name = Rules.Rubble.ToolName(tool);
            DataRecRubble(tool, broke ? "tool_broke" : "tool_ok");
            PassRubble(broke ? Loc.T("nightrun.run.rubble_cleared_broke", name) : Loc.T("nightrun.run.rubble_cleared_ok", name), broke);
        }






        private static void PassRubble(string note, bool bad)
        {
            _rubbleEdge.Cleared = true;
            _rubbleNode = null;
            _rubbleEdge = null;
            _note = note;
            ShowRoute();
            Notify(note, bad);
        }


        public static string DevLastNotify { get; private set; }


        private static void Notify(string text, bool bad)
        {
            DevLastNotify = text;
            try
            {
                Toast.Show(text, bad);
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! [提示条] 弹出错：" + e.GetType().Name + ": " + e.Message);
            }
        }





        public static string DevRubbleGate(bool reset)
        {
            if (_route == null || Fighting) return null;
            foreach (RouteEdge e in _route.Edges)
            {
                if (e.Kind != EdgeKind.Rubble) continue;
                if (reset) e.Cleared = false;
                if (e.Cleared) continue;
                int from = e.A, to = e.B;
                if (to < 0 || (from >= 0 && _route.Nodes[to].Done)) { from = e.B; to = e.A; }
                if (to < 0 || _route.Nodes[to].Done) continue;
                if (from >= 0) _route.Nodes[from].Done = true;
                RouteNode n = _route.Nodes[to];
                if (_route.RubbleGate(n) == null) continue;
                EnterNode(n);
                return _rubbleNode == n ? "#" + (from < 0 ? "入口" : from.ToString()) + " → #" + n.Id + " " + KindName(n) : null;
            }
            return null;
        }


        public static bool DevRubbleCrawl() { if (_rubbleEdge == null) return false; RubbleCrawl(); return true; }


        public static bool DevRubbleClear(string tool) { if (_rubbleEdge == null) return false; RubbleClear(tool); return true; }


        public static bool DevRubbleOpen { get { return _rubbleNode != null && _rubbleEdge != null; } }


        private static bool HasLoose(string identifier) { return FindLoose(identifier) != null; }

        private static GameItem FindLoose(string identifier)
        {
            List<GameItem> items = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (items != null)
                foreach (GameItem item in items) if (item != null && item.identifier == identifier) return item;
            return null;
        }
    }
}
