#pragma warning disable CS0618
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







        public static void DevHurt()
        {
            if (!Active) return;
            if (_battle != null && !_battle.IsOver)
            {
                Unit p = _battle.Player;
                p.Hp = Math.Max(10, p.Hp - 30);
                p.States.Put(new BleedState(true, 0));
                p.Pain = Math.Min(Cfg.PainMax, p.Pain + 50);
                BattleView.Reopen();
            }
            else
            {
                int hp = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;
                _state.Hp = Math.Max(10, hp - 30);
                _state.States.Put(new BleedState(true, 0));
                _state.Pain = Math.Min(Cfg.PainMax, _state.Pain + 50);
                _note = "（开发）掉了 30 点生命，开始流血。";
                ShowRoute();
            }
            ProbeLog.Line("[开发] 掉 30 血、流血、痛加 50");
        }






        public static void DevDown()
        {
            if (!Active || _battle == null || _battle.IsOver) return;
            Unit p = _battle.Player;
            p.Hp = 10;
            p.States.Put(new BleedState(true, 0));
            p.States.Put(new SaltsState(true));
            ProbeLog.Line("[开发] 让自己倒下：血调到 1、流血、嗅盐算用过，然后结束回合");
            BattleView.DevDo(BattleAction.EndTurn());
        }







        public static bool DevJump(LayoutEntry e, bool arm) { return DevJump(e, arm, null, null, null); }


        public static RoomPlacement DevNextPlacement;






        public static bool DevKeepSite;


        private static ulong? _devRoomSeed;





        private static void DevLikeStation(Route r, RouteNode n, LayoutEntry e)
        {
            bool themed = e.Layout != null && e.Layout.BoxKinds != null;
            RouteMapDef map;
            StationDef st = DevStationOf(e, themed, out map);
            if (st == null) return;
            r.MapId = map.Id;
            r.MapName = map.Name;
            n.Zone = st.Zone;
            n.Name = st.Name;
            if (themed) n.Theme = st.Theme;
        }

        private static StationDef DevStationOf(LayoutEntry e, bool themed, out RouteMapDef map)
        {
            map = null;
            if (e.Layout == null) return null;
            SiteDef site = Sites.ById(e.Site);
            if (site == null || site.Maps == null) return null;
            foreach (RouteMapDef m in site.Maps)
            {
                if (m.Stations == null) continue;
                foreach (StationDef st in m.Stations)
                {
                    if (themed && st.Theme == null || st.Options == null) continue;
                    foreach (StationOption o in st.Options)
                        if (o.Group != null && Array.IndexOf(site.Group(o.Group).Layouts, e.Layout) >= 0) { map = m; return st; }
                }
            }
            return null;
        }

        public static bool DevJump(LayoutEntry e, bool arm, ulong? seed, Pos? alarm, List<List<BoxItem>> boxes)
        {
            if (!Active)
            {
                ProbeLog.Line("[开发] 直接进房间：还没到夜行地点");
                return false;
            }
            LocationCard card = TargetBoard.ById(e.Site);
            if (card == null)
            {
                ProbeLog.Line("[开发] 直接进房间：找不到地点 " + e.Site);
                return false;
            }
            DevAbandonRoom();
            TargetBoard.Close();
            CloseWindow(RouteId);
            CloseWindow(SummaryId);
            _location = card;
            _alert = 0;
            _note = "";
            var r = new Route();

            if (e.Site == Sites.CartelId || DevKeepSite) r.SiteId = e.Site;
            RouteNode n = r.Add(0, 1f, e.Kind, e.Danger, e.Layout);
            n.Core = e.Core;
            DevLikeStation(r, n, e);
            r.Link(null, n);
            r.DevNet();
            Perks.Fill(r, e.Site);
            _route = r;
            _devRoute = true;
            AssignGoods();
            if (boxes != null) n.Boxes = boxes;
            if (alarm.HasValue) n.Alarm = new RoomAlarm { Cell = alarm.Value, State = AlarmState.Armed };

            if (DevNextPlacement != null) { n.Placement = DevNextPlacement; DevNextPlacement = null; }
            else if (e.Layout != null && e.Layout.Chains != null && e.Layout.Chains.Length > 0) n.Placement = RoomPlacement.WithBatch(e.Layout, 0);
            if (arm) DevArm();

            _devRoomSeed = null;
            if (seed.HasValue) { _rng = new Rng(seed.Value); _devRoomSeed = new Rng(seed.Value).NextU64(); }
            ProbeLog.Section("（开发）直接进 " + e.Name + (arm ? "，手上拿枪和近战武器" : "") + (seed.HasValue ? "，种子 " + seed.Value : "") + (alarm.HasValue ? "，报警器在 " + alarm.Value : ""));
            RoomEntry.Go(n);
            return true;
        }





        public static bool DevAlarmJump(LayoutEntry room, LayoutEntry next, ulong seed, out string why)
        {
            why = "";
            if (!Active) { why = "还没到夜行地点"; return false; }
            LocationCard card = TargetBoard.ById(room.Site);
            if (card == null) { why = "找不到地点 " + room.Site; return false; }
            Pos cell;
            if (!Alarms.PickCell(room.Layout, Cfg, new Rng(seed), out cell)) { why = room.Name + " 挑不出装报警器的格子"; return false; }
            DevAbandonRoom();
            TargetBoard.Close();
            CloseWindow(RouteId);
            CloseWindow(SummaryId);
            _location = card;
            _alert = 0;
            _note = "";
            var r = new Route { SiteId = room.Site };
            RouteNode n0 = r.Add(0, 0f, room.Kind, room.Danger, room.Layout);
            n0.Core = room.Core;
            DevLikeStation(r, n0, room);
            n0.Alarm = new RoomAlarm { Cell = cell, State = AlarmState.Armed };
            r.Link(null, n0);
            if (next != null)
            {
                RouteNode n1 = r.Add(0, 2f, next.Kind, next.Danger, next.Layout);
                n1.Core = next.Core;
                DevLikeStation(r, n1, next);
                r.Link(null, n1);
            }
            r.DevNet();
            _route = r;
            _devRoute = true;
            AssignGoods();
            DevArm();
            ProbeLog.Section("（开发）直接进 " + room.Name + "，报警器在 " + cell + (next != null ? "；第二间 " + next.Name : ""));
            RoomEntry.Go(n0);
            if (_battle == null) { why = "进了房间却没有战斗"; return false; }
            return true;
        }





        public static bool DevAlarmRoute(out string note)
        {
            note = "";
            if (!Active || _state == null) { note = "还没出门"; return false; }
            LocationCard card = TargetBoard.ById(Sites.DenId);
            if (card == null) { note = "目标板上没有贼窝"; return false; }
            DevAbandonRoom();
            TargetBoard.Close();
            CloseWindow(SummaryId);
            SiteDef site = Sites.Den;
            for (ulong s = 1; s <= 200; s++)
            {
                Route r = Sites.Build(site, site.Maps[0], new Rng(s), 0);
                Alarms.Assign(r, Cfg, new Rng(s * 977 + 1));
                int with = 0, without = 0;
                foreach (RouteNode n in r.Nodes)
                {
                    if (!Alarms.Eligible(n)) continue;
                    if (n.Alarm != null) with++; else without++;
                }
                if (with < 2 || without < 1) continue;
                _location = card;
                _route = r;
                _devRoute = true;
                AssignGoods();
                _rubbleNode = null;
                _rubbleEdge = null;
                _note = "已抵达" + _location.Name + "。请选择一个房间。";
                note = "种子 " + s + "，装了警报的 " + with + " 间";
                foreach (RouteNode n in r.Nodes) if (n.Alarm != null) ProbeLog.Line("[开发] 警报路线图：#" + n.Id + " " + KindName(n) + " 报警器在 " + n.Alarm.Cell);
                ShowRoute();
                return true;
            }
            note = "200 个种子里找不到合适的";
            return false;
        }




        public static string DevRouteAllDone(out bool ok)
        {
            ok = false;
            if (!Active || _route == null) return "不在路线图上（先 goto site）";
            if (_battle != null) return "正在战斗，先出房间";
            int n = 0;
            foreach (RouteNode x in _route.Nodes) if (x.Layout != null && !x.Done) { x.Done = true; n++; }
            ProbeLog.Line("[开发] 路线图上 " + n + " 间房标成做完了（撤离点都能直接点）");
            ShowRoute();
            ok = true;
            return "标了 " + n + " 间做完；撤离点 " + _route.Exits.Count + " 个";
        }


        public static bool DevEnterNode(int id)
        {
            if (!Active || _route == null || _battle != null || id < 0 || id >= _route.Nodes.Count) return false;
            RouteNode n = _route.Nodes[id];
            if (_route.Net ? RouteNet.Path(_route, RouteNet.Here(_route), id) == null : !_route.CanEnter(n)) return false;
            RoomEntry.Go(n);
            return _battle != null;
        }





        public static bool DevGo(string siteId)
        {
            if (!Active || _route != null || _battle != null) return false;
            LocationCard card = TargetBoard.ById(siteId);
            if (card == null || !card.Open) return false;
            TargetBoard.DevSelect(siteId);
            StartRun(card, TargetBoard.ReadAlert(card, Cfg));
            return _route != null;
        }


        public static bool DevEnterAny(int id)
        {
            if (!Active || _route == null || _battle != null || id < 0 || id >= _route.Nodes.Count) return false;
            RouteNode n = _route.Nodes[id];
            if (n.Layout == null || n.Kind == RoomKind.Rest) return false;
            n.Done = false;
            RoomEntry.Go(n);
            return _battle != null;
        }


        public static bool DevEnterKeepDone(int id)
        {
            if (!Active || _route == null || _battle != null || id < 0 || id >= _route.Nodes.Count) return false;
            RouteNode n = _route.Nodes[id];
            if (n.Layout == null || n.Kind == RoomKind.Rest) return false;
            RoomEntry.Go(n);
            return _battle != null;
        }


        internal static int DevRoomsDone { get { return _trip.RoomsDone; } }


        public static bool DevHasCutter() { return HasCutter(); }


        public static bool DevCarriesCutter() { return HasCarried(Alarms.WireCutterId); }





        public static void DevFinish()
        {
            if (!Active || _battle != null) return;
            if (_route != null && _route.Net && _route.Current >= 0)
            {
                for (int j = 0; j < _route.Exits.Count; j++)
                    if (RouteNet.ExitMove(_route, j, Cfg).Path != null) { ProbeLog.Line("[开发] 结束这一趟：走到撤离点 " + j + " 撤"); ExitFromMap(j); return; }
                ProbeLog.Line("[开发] 结束这一趟：撤离点都走不到（前面那间没做完），开发直接结算");
            }
            TripEnd.Finish(EndCause.Left);
        }


        public static void DevAbandonRoom()
        {
#if !NR_RELEASE
            DevTaker.Off();
#endif
            if (_battle == null) return;
            ProbeLog.Line("[开发] 丢下这间房，不结算");
            if (_rooms.Now != null && _rooms.Now.Corridor) ResetAmbush("开发丢下过道房");
            RoomVisit v = _rooms.Now; _rooms.FightOver(v); _rooms.Left(v);
            BattleView.Close();
        }







        public static bool DevHoldGun(bool suppressed, out string why)
        {
            why = "";
            if (!Active || _carried == null || _state == null) { why = "还没出门"; return false; }
            int idx = -1;
            for (int i = 0; i < _carried.Options.Count; i++)
            {
                WeaponSpec w = _carried.Options[i].Held != null ? _carried.Options[i].Held.Weapon : null;
                if (w != null && w.IsGun && w.Caliber == 22 && (w.Suppressed > 0) == suppressed) { idx = i; break; }
            }
            if (idx < 0) { why = "带着的东西里没有" + (suppressed ? "装了消音器的" : "没装消音器的") + " .22 手枪"; return false; }
            return DevHoldOption(idx, "右手：" + (suppressed ? "消音巢火" : "巢火（无消音器）"), out why);
        }






        public static bool DevHoldGunId(string id, string label, out string why)
        {
            why = "";
            if (!Active || _carried == null || _state == null) { why = "还没出门"; return false; }
            int idx = -1;
            for (int i = 0; i < _carried.Options.Count; i++)
            {
                HandOption o = _carried.Options[i];
                if (o.Item != null && o.Item.identifier == id && o.IsGun) { idx = i; break; }
            }
            if (idx < 0)
            {
                GameItem gun = GameBridge.DevAddGun(_carried, _state, id, Cfg, out why);
                if (gun == null) return false;
                idx = _carried.Options.Count - 1;
            }
            return DevHoldOption(idx, "右手：" + label, out why);
        }





        public static bool DevHoldRedDotGun(out string why)
        {
            why = "";
            if (!Active || _carried == null || _state == null) { why = "还没出门"; return false; }
            int idx = -1;
            for (int i = 0; i < _carried.Options.Count; i++)
            {
                WeaponSpec w = _carried.Options[i].Held != null ? _carried.Options[i].Held.Weapon : null;
                if (w != null && w.IsGun && w.RedDot && !TwoHands.Of(_carried.Options[i].Held)) { idx = i; break; }
            }
            if (idx < 0)
            {
                GameItem gun = null;
                for (int k = 0; k < 4 && gun == null; k++)
                {
                    gun = GameBridge.DevAddRedDotGun(_carried, _state, Cfg, out why);
                    string gone;
                    if (gun == null && why.StartsWith("地面放不下") && !GameBridge.DevMakeRoom(out gone, true)) break;
                }
                if (gun == null) return false;
                idx = _carried.Options.Count - 1;
            }
            return DevHoldOption(idx, "右手：装着红点瞄准镜的" + _carried.Options[idx].Name, out why);
        }





        public static bool DevHoldMelee(string id, int hand, out string why, bool refillAp = true)
        {
            why = "";
            if (!Active || _carried == null || _state == null) { why = "还没出门"; return false; }
            int idx = -1;
            for (int i = 0; i < _carried.Options.Count; i++)
                if (_carried.Options[i].Item != null && _carried.Options[i].Item.identifier == id) { idx = i; break; }
            if (idx < 0)
            {

                GameItem item = null;
                for (int k = 0; k < 4 && item == null; k++)
                {
                    item = GameBridge.DevAddMelee(_carried, id, Cfg, out why);
                    string gone;
                    if (item == null && why.StartsWith("地面放不下") && !GameBridge.DevMakeRoom(out gone, true)) break;
                }
                if (item == null) return false;
                idx = _carried.Options.Count - 1;
            }

            if (refillAp && _battle != null && !_battle.IsOver) _battle.Player.AP = _battle.Cfg.ActionPoints;
            bool ok = GearWindow.DevPut(hand, _carried.Options[idx].Item, out why) && (hand == 0 ? _carried.Left : _carried.Right) == idx;

            for (int k = 0; k < 3 && !ok && why.Contains("拿不出来"); k++)
            {
                string gone;
                if (!GameBridge.DevMakeRoom(out gone, true)) break;
                if (refillAp && _battle != null && !_battle.IsOver) _battle.Player.AP = _battle.Cfg.ActionPoints;
                ok = GearWindow.DevPut(hand, _carried.Options[idx].Item, out why) && (hand == 0 ? _carried.Left : _carried.Right) == idx;
            }
            if (refillAp && _battle != null && !_battle.IsOver) _battle.Player.AP = _battle.Cfg.ActionPoints;
            if (!ok && why == "") why = "放进去了，但回调没把这只手换过来";
            DevHoldNote = (hand == 0 ? "左手：" : "右手：") + _carried.Options[idx].Name + (ok ? "（装备窗口）" : "（没放进去：" + why + "）");
            return ok;
        }


        private static bool DevHoldOption(int idx, string label, out string why)
        {
            why = "";
            GameItem item = _carried.Options[idx].Item;
            if (_carried.Right == idx && item != null && GearWindow.ItemIn(1) == item) { DevHoldNote = label + "（装备窗口右手格）"; return true; }
            bool fighting = _battle != null && !_battle.IsOver;
            if (fighting) _battle.Player.AP = _battle.Cfg.ActionPoints;
            string slotWhy = "";
            bool inSlot = false;
            string errBefore = ProbeLog.LastError;
            ProbeLog.Try("开发：放进装备窗口", () =>
            {

                int left = _carried.Left;

                if (TwoHands.Of(_carried.Options[idx].Held) && left >= 0 && left != idx)
                {
                    GameItem li = GearWindow.ItemIn(0);
                    if (li != null) GameBridge.DevToGround(li);
                    if (_carried.Left >= 0) OnGearChanged(-1, _carried.Right, 0);
                    ProbeLog.Line("[开发] 右手要拿双手武器，左手那件先放下");
                    left = -1;
                }
                if (left >= 0 && left != idx && GearWindow.ItemIn(0) == null && _carried.Options[left].Item != null)
                {
                    string lw;
                    if (!GearWindow.DevPut(0, _carried.Options[left].Item, out lw)) ProbeLog.Line("[开发] 左手那件放不进装备窗口：" + lw);
                    if (fighting) _battle.Player.AP = _battle.Cfg.ActionPoints;
                }
                inSlot = GearWindow.DevPut(1, item, out slotWhy) && _carried.Right == idx;
            });
            if (fighting) _battle.Player.AP = _battle.Cfg.ActionPoints;
            if (inSlot)
            {
                DevHoldNote = label + "（装备窗口右手格）";
                ProbeLog.Line("[开发] 右手换成 " + _carried.Options[idx].Name + "（放进了装备窗口的右手格）");
                return true;
            }
            if (slotWhy == "") slotWhy = ProbeLog.LastError != errBefore ? ProbeLog.LastError : "放进去了，但回调没把右手换过来";
            ProbeLog.Line("[开发] 放不进装备窗口的右手格：" + slotWhy + "；改成直接调回调（规则里换了，格子里看不出来）");
            if (_carried.Right != idx) OnGearChanged(_carried.Left == idx ? -1 : _carried.Left, idx, 0);
            DevHoldNote = label + "（装备窗口格子没放进去：" + slotWhy + "）";
            ProbeLog.Line("[开发] 右手换成 " + _carried.Options[idx].Name);
            return _carried.Right == idx;
        }


        public static string DevHoldNote = "";


        public static bool DevReenter()
        {
            if (!Active || _route == null || _battle != null) return false;
            List<RouteNode> choices = _route.Choices();
            if (choices.Count == 0) return false;
            RoomEntry.Go(choices[0]);
            return _battle != null;
        }


        private static void DevArm()
        {
            if (_carried == null || _state == null) return;
            int gun = -1, melee = -1;
            for (int i = 0; i < _carried.Options.Count; i++)
            {
                WeaponSpec w = _carried.Options[i].Held != null ? _carried.Options[i].Held.Weapon : null;
                if (w == null) continue;
                if (w.IsGun) { if (gun < 0) gun = i; }
                else if (melee < 0 || w.Damage > _carried.Options[melee].Held.Weapon.Damage) melee = i;
            }


            int sl = _carried.OptionOf(GearWindow.ItemIn(0)), sr = _carried.OptionOf(GearWindow.ItemIn(1));
            if (sl >= 0 || sr >= 0 || DevRegress.VideoGun || DevRegress.VideoSneak) { melee = sl; gun = sr; }
            _carried.Right = gun;
            _carried.Left = melee;
            _carried.ApplyHands(_state);
            ProbeLog.Line("[开发] 手上：左手 " + _carried.LeftName + "，右手 " + _carried.RightName);
        }
    }
}
