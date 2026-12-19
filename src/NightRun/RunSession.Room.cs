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
        private static void EnterNode(RouteNode n)
        {

            RouteEdge gate = _route.RubbleGate(n);
            if (gate != null)
            {
                _rubbleNode = n;
                _rubbleEdge = gate;
                _note = "";
                ProbeLog.Line("[路线] 去 #" + n.Id + " 要先过塌方，等玩家选");
                ShowRoute();
                return;
            }




            if (_route.Net && AmbushBeforeMove(n.Id)) return;
            string tollNote = "";
            bool walkOnly = _route.Net && n.Done;
            if (_route.Net) ProbeLog.Try("路费", () =>
            {
                List<int> opts = RouteNet.Options(_route, Cfg);
                NetMove mv = RouteNet.Move(_route, n.Id, Cfg);

                if (mv.Path == null) ProbeLog.Line("[路线] 进 #" + n.Id + "：从 " + NetName(RouteNet.Here(_route)) + " 找不到路（开发直接进的），不扣路费");
                else tollNote = NetToll(mv, n.Id, opts);
            });


            Step("换地面");
            string groundNote = "";
            ProbeLog.Try("地面换成这一间的", () => groundNote = SwapGround(n));

            Step("关缴获");
            string captureNote = Cat(groundNote, CloseCapture());
            Step("进路线");
            _route.Enter(n);
            _node = n;
            DataRecRoomIn(n);
            ProbeLog.Section("进房间 #" + n.Id + " " + KindName(n));

            string needsNote = "";
            string travelNote = "";
            if (walkOnly) ProbeLog.Line("[饱食] 回到做完了的 #" + n.Id + "：只扣路费，不扣进房那笔（饱食 " + (_state.Needs != null ? _state.Needs.Fed + "，水分 " + _state.Needs.Water : "不启用") + "）");
            else if (_state.Needs != null)
            {
                int fedBefore = _state.Needs.Fed, waterBefore = _state.Needs.Water;
                int lost = _state.NeedsEnterRoom(Cfg);
                int travelFed = Math.Max(0, fedBefore - _state.Needs.Fed), travelWater = Math.Max(0, waterBefore - _state.Needs.Water);
                if (travelFed > 0 || travelWater > 0) travelNote = Loc.T("nightrun.run.enter_travel", travelFed, travelWater);
                travelNote = Cat(tollNote, travelNote);
                ProbeLog.Line("[饱食] 进房间：饱食 " + _state.Needs.Fed + "，水分 " + _state.Needs.Water + (lost > 0 ? "，掉 " + lost + " 点生命" : "") + "（" + (NeedsStateLine() ?? "正常") + "）");
                if (lost > 0) needsNote = _state.Needs.Dehydrated && _state.Needs.Poisoned && !_state.Intake.Immune ? Loc.T("nightrun.run.enter_dehyd_poison", lost)
                    : _state.Needs.Dehydrated ? Loc.T("nightrun.run.enter_dehyd", lost) : Loc.T("nightrun.run.enter_poison", lost);
            }
            else if (_state.Intake != null && (_state.Intake.Poisoned || _state.Intake.MildPoison > 0))
            {
                travelNote = tollNote;

                int lost = _state.NeedsEnterRoom(Cfg);
                ProbeLog.Line("[成瘾] 进房间：中毒，掉 " + lost + " 点生命");
                if (lost > 0) needsNote = Loc.T("nightrun.run.enter_poison", lost);
            }

            if (!walkOnly && !n.Done)
            {
                int healed = _state.BlueBloodEnterRoom(Cfg);
                if (healed > 0)
                {
                    needsNote = Cat(needsNote, Loc.T("nightrun.run.blue_blood_heal", healed));
                    ProbeLog.Line("[蓝血] 进房间：恢复 " + healed + "，生命 " + _state.Hp);
                }
            }

            string healNote = "";
            if (!walkOnly && !n.Done)
            {
                bool protein = _state.Needs != null && _state.Needs.NextHeal > 0;
                int healed = _state.FoodEnterRoom(Cfg);
                if (healed > 0)
                {
                    healNote = Loc.T(protein ? "nightrun.food.enter_protein" : "nightrun.food.enter_steroid", healed);
                    ProbeLog.Line("[词条] 进房间：恢复 " + healed + "，生命 " + _state.Hp);
                }
            }

            string regainNote = "";
            bool again = n.Done;
            if (again) ProbeLog.Line("[路线] 回到做完了的 #" + n.Id + "：体力不回" + (n.Kind == RoomKind.Rest ? "、不再回血" : ""));
            else
            {
                int was = _state.Stamina < 0 ? Cfg.StaminaMax : _state.Stamina;
                int fedSpent, mlSpent;

                Rules.Needs nb = _state.Needs;
                string weakWhy = nb == null ? "，不启用饱食水分" : nb.Starving || nb.Dehydrated ? "，极度饥饿或脱水不回" : nb.Hungry(Cfg) || nb.Thirsty(Cfg) ? (Cfg.RoomRegainCostsNeeds ? "，饥饿或口渴只回 " + Cfg.BreatheGainWeak + " 点" : "，饥饿或口渴回一半") : "";
                int got = _state.StaminaEnterRoom(Cfg, out fedSpent, out mlSpent);
                if (got > 0)
                    regainNote = fedSpent > 0 || mlSpent > 0 ? Loc.T("nightrun.skill.log_room_regain", got, fedSpent, mlSpent) : Loc.T("nightrun.skill.log_room_regain_plain", got);
                ProbeLog.Line("[体力] 进房间：" + was + " → " + _state.Stamina + "/" + Cfg.StaminaMax + "（回 " + got + " 点"
                    + weakWhy + (Cfg.StaminaPerRoom > got && got > 0 && weakWhy == "" ? "，到上限" : "")
                    + (fedSpent > 0 || mlSpent > 0 ? "；扣饱食 " + fedSpent + "、水分 " + mlSpent : "") + "）");
            }
            regainNote = Cat(regainNote, healNote);
            if (walkOnly) travelNote = Cat(tollNote, travelNote);
            if (n.Kind == RoomKind.Rest && again)
            {
                PassNoBattleRoom();
                _note = Cat(Cat(captureNote, needsNote), travelNote);
                ShowRoute();
                ProbeLog.Flush();
                return;
            }
            if (n.Kind == RoomKind.Rest)
            {
                int before = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;
                _state.Rest(Cfg);
                if (_state.Needs != null) ProbeLog.Line("[补给] 休整房补满：饱食 " + _state.Needs.Fed + "，水分 " + _state.Needs.Water);

                PassNoBattleRoom();
                n.Done = true;
                _roomsDone++;
                _note = Cat(Cat(Cat(Cat(captureNote, needsNote), travelNote), regainNote), _state.Hp - before > 0 ? Loc.T("nightrun.run.rested", _state.Hp - before) : Loc.T("nightrun.run.rested_full"));
                if (_state.Needs != null) _note = Cat(_note, Loc.T("nightrun.run.rest_filled"));
                ProbeLog.Line("[路线] 休整：血 " + before + " → " + _state.Hp);
                ShowRoute();

                ProbeLog.Try("休整房的补给", () => OpenRestSupplies());
                ProbeLog.Flush();
                return;
            }

            Step("开对局");
            OpenRoomBattle(n, again, captureNote, travelNote, regainNote, null, null, null);
        }





        private static RoomSetup RoomSetupFor(Route route, RouteNode n, NightRun.Rules.Loadout lo, bool again)
        {
            var setup = new RoomSetup
            {
                Map = n.Layout.Map, Reinforcements = n.Layout.Reinforcements + n.Extra, Loadout = lo,
                Patrols = n.Layout.Patrols, Private = n.Layout.Private, Objective = RoomLayout.ObjectiveOf(n.Kind),
                Memory = n.Memory,
                WasDone = again,
                RatsGone = n.Routed,
                Placement = n.Placement,
                NoBoxes = BoxLoot.NoBoxesNow(n),
                CardDept = n.Layout.GateDoor ? (n.Layout.GateCaptain != null ? KeyCards.PassDept : KeyCards.AnyDept) : KeyCards.DeptOfTheme(n.Theme),
                MercZone = MercZones.OfTheme(n.Theme),
                GateCarrier = n.Layout.GateCarrier,
                GateCaptain = n.Layout.GateCaptain,
                BudgetGuns = n.BudgetGuns,
                Dummies = n.Layout.Dummies,
                Corridor = n.Layout.Corridor
            };

            ProbeLog.Try("交给房间的警报", () => Alarms.Setup(route, n, setup, Cfg));
            ProbeLog.Try("交给房间的今晚情况", () => Tonight.Setup(route, n, setup));
            return setup;
        }


        private static void Step(string s) { if (ProbeLog.FlushEach) ProbeLog.Line("[步] " + s); }





        private static void OpenRoomBattle(RouteNode n, bool again, string captureNote, string travelNote, string regainNote, string title, Action<RoomSetup> tweak, Func<ulong> seedOf)
        {

            ProbeLog.Try("找开锁的工具", () => { _state.Crowbar = HasCarried("crowbar"); _state.Wire = HasWire(); _state.WireCutter = HasCutter(); });

            ProbeLog.Try("数韧棉织物", () => { _state.FabricPcts = GameBridge.FabricPcts(); _state.Fabrics = _state.FabricPcts.Length; });
            ProbeLog.Try("数钥匙卡", () => _state.Keys = GameBridge.CountKeyCards());
            ProbeLog.Try("看带没带玩具激光笔", () => _state.LaserPen = GameBridge.HasLaserPen());
            ProbeLog.Try("数弹壳", () => _state.Items[(int)ItemKind.Casing] = GameBridge.CountCasings());
            ProbeLog.Try("数 25 毫米榴弹", () => _state.Grenades25By = GameBridge.CountGrenades25By());
            ProbeLog.Try("读辅助格", () => ReadUtility("进房间前"));

            ProbeLog.Try("重读电击武器的电池", () => GameBridge.RereadZapCells(_carried, _state));
            ProbeLog.Try("进房间前重读枪", () => GameBridge.RefreshGuns(_carried, Cfg, null, "进房间"));
            RoomSetup setup = RoomSetupFor(_route, n, _state, again);
            if (tweak != null) ProbeLog.Try("改房间设置", () => tweak(setup));
            ProbeLog.Try("交给房间的追兵", () => ChaseSetup(setup));
            ProbeLog.Try("前辈遗骸", () => SetupRemains(n, setup));
            if (NightRunMod.Dev && DevSiteAlerted) { DevSiteAlerted = false; setup.SiteAlerted = true; }

            ulong roomSeed = seedOf != null ? seedOf() : !again && n.Memory == null && _scoutSeed != null ? Scouting.RoomSeed(_scoutSeed.Value, n.Id) : _rng.NextU64();
            if (NightRunMod.Dev && _devRoomSeed.HasValue) { roomSeed = _devRoomSeed.Value; _devRoomSeed = null; }
            ProbeLog.Try("认别人 mod 的枪", () => GameBridge.EnsureForeignGuns(Cfg));
            Step("建对局");
            _battle = new Battle(setup, Cfg, roomSeed);
            ChaseHooks(_battle, n.Id <= CorridorIdBase && _amb != null ? _amb.A : n.Id);
            Step("建好对局");
            RepRoomStarted(_battle);
            ProbeLog.Try("安保柜", SyncSecurityCabinet);
            ProbeLog.Try("安保室提示条", SecurityEntered);
            ProbeLog.Try("刷卡房提示条", () => SwipeRoomEntered(n));
            ProbeLog.Try("难关房头奖", () => SetupPrize(_battle, n, roomSeed));
            if (n.Routed) ProbeLog.Line("[鼠王] #" + n.Id + " 鼠王倒下时算做完的房间：没有老鼠、没有鼠洞");
            DataRecRecStart(setup, roomSeed);
            if (NightRunMod.Dev && DevAfterBattleBuilt != null) { Action<Battle> f = DevAfterBattleBuilt; DevAfterBattleBuilt = null; ProbeLog.Try("开发：建好战斗之后", () => f(_battle)); }
            ProbeLog.Line("[夜行] 敌人 " + (_battle.Units.Count - 1) + " 个，箱子 " + _battle.Containers.Count + " 个，任务 " + setup.Objective);

            ProbeLog.Try("记进房一行", () =>
            {
                string slug = "?";
                foreach (LayoutEntry e in LayoutCatalog.All()) if (e.Layout == (n.Layout.Origin ?? n.Layout)) { slug = e.Slug; break; }
                ProbeLog.Line("[房间] #" + n.Id + " " + KindName(n) + " 种子 " + roomSeed + " 布局 " + slug + " 难度 " + _route.Difficulty
                    + " 挑战 " + (_route.Challenge.Count == 0 ? "无" : string.Join(",", _route.Challenge.ToArray())) + " 戒备 " + _alert + (again ? " 再进" : ""));
                foreach (Unit u in _battle.Units) if (!u.IsAlly) ProbeLog.Line("[开局] " + _battle.EnemyLogLine(u));

                Unit me = _battle.Player;
                ProbeLog.Line("[进房] 撬棍 " + _state.Crowbar + " 线缆 " + _state.Wire + " 剪线钳 " + _state.WireCutter + " 织物 " + _state.Fabrics + " 激光笔 " + _state.LaserPen
                    + " 弹壳 " + _state.Items[(int)ItemKind.Casing] + " 25毫米榴弹 " + string.Join("/", _state.Grenades25By)
                    + " 护甲 " + (_state.Worn != null ? _state.Worn.Length : 0) + " 件 耐久 " + SumDur(_state.Worn) + " 重量档 " + (me != null ? me.ArmorWeight.ToString() : "?"));
            });
            if (setup.Alarm != null)
                ProbeLog.Line("[警报] 这间房的报警器在 " + setup.Alarm.Cell + "，" + (setup.Alarm.State == AlarmState.Cut ? "已剪断" : setup.Alarm.State == AlarmState.Rung ? "已触发" : "装着")
                    + "；" + (_state.WireCutter ? "带着剪线钳" : "没带剪线钳"));
            if (setup.AlarmExtra > 0)
                ProbeLog.Line("[警报] 开局多摆 " + setup.AlarmExtra + " 人，摆下了 " + _battle.AlarmExtraPlaced + " 人" + (_battle.AlarmExtraPlaced < setup.AlarmExtra ? "（空地不够，少摆了）" : ""));
            if (setup.SiteAlerted) ProbeLog.Line("[警报] 这一趟警报响过：这里的人一开局就知道你来了");
            if (_route.Tonight != TonightKind.None)
            {
                int guns = 0, unaware = 0;
                foreach (Unit u in _battle.Units)
                {
                    if (u.IsAlly) continue;
                    if (u.Gun != null) guns++;
                    if (!u.Pest && u.Mood == Mood.Unaware) unaware++;
                }
                ProbeLog.Line("[今晚] 这间房：" + Tonight.KeyOf(_route.Tonight) + "，多摆 " + setup.TonightExtra + "，拿掉 " + _battle.TonightRemoved + "，加枪 " + _battle.TonightGunsAdded
                    + "，收枪 " + _battle.TonightGunsRemoved + "，停电 " + _battle.Dark + "，提防 " + setup.Wary + "，交易 " + _battle.Barter + "，之后回来 " + _battle.ReturnersLeft
                    + "；敌人 " + (_battle.Units.Count - 1) + "，鼠洞里 " + _battle.Reinforcements + "，拿枪的人 " + guns + "，没发现你的人 " + unaware);
            }
            CloseWindow(RouteId);
            BattleView.Ambient = _location != null ? _location.Ambient : Color.white;

            if (_battle.Dark) BattleView.Ambient = new Color(BattleView.Ambient.r * 0.75f, BattleView.Ambient.g * 0.75f, BattleView.Ambient.b * 0.75f, BattleView.Ambient.a);
            BattleView.OnBartered = OnBartered;
            BattleView.OnItemGiven = kind => GameBridge.ConsumeGiven(_carried, kind);
            _battle.StealFilter = k => GameBridge.HasOnBody(_carried, (ItemKind)k);
            BattleView.OnItemStolen = TakeStolen;
            BattleView.OnCardSwiped = OnKeyCardSwiped;
            BattleView.OnArmorFixed = GameBridge.ConsumeFabric;
            BattleView.OnBattleEvent = SyncArmorTags;
            BattleView.OnUnderLoaded = GameBridge.ConsumeGrenade25;
            Step("开战斗画面");
            BattleView.Open(_battle, _carried, (_location != null ? _location.Name : Loc.T("nightrun.run.place_default")) + " · " + (title ?? KindName(n)), OnSearched, OnRoomEnded);
            Step("战斗画面开好");
            if (!string.IsNullOrEmpty(captureNote) && BattleView.IsOpen) BattleView.LogLine(captureNote);
            if (travelNote.Length > 0 && BattleView.IsOpen) BattleView.LogLine(travelNote);
            if (regainNote.Length > 0 && BattleView.IsOpen) BattleView.LogLine(regainNote);
            ProbeLog.Flush();
        }


        private static bool _luckEnded;


        private static void PassNoBattleRoom()
        {
            if (_state.Needs != null)
            {
                bool lucky = _state.Needs.LuckRooms > 0;
                _state.Needs.LeaveRoom();
                if (lucky && _state.Needs.LuckRooms == 0) _luckEnded = true;
            }
            _state.PassRoomIntake(Cfg);
        }










        private static string OnBartered(int unitId)
        {
            string want = Tonight.BarterGoods[_rng.Next(Tonight.BarterGoods.Length)];
            BattleView.BarterHeld = false;
            int lost;
            List<GameItem> got = DevBarterGroundFull ? new List<GameItem>() : GameBridge.SpawnLootIds(new List<string> { want }, "nightrun.barter", out lost);
            if (got.Count > 0)
            {
                ProbeLog.Line("[今晚] #" + unitId + " 收了吃喝，换给你 " + want + "（已放到地面）");
                _loot.AddRange(got);
                ProbeLog.Try("登记换来的物品", () => RegisterFound(got));
                DevLastBarter = want;
                return got[0].name;
            }
            GameItem held = GameBridge.SpawnById(want);
            if (held == null)
            {
                ProbeLog.Line("!! [今晚] #" + unitId + " 收了吃喝，换给你的 " + want + " 地面放不下，另生成也生成不了");
                return null;
            }
            _barterHeld.Add(held);
            BattleView.BarterHeld = true;
            DevLastBarter = want;
            ProbeLog.Line("[今晚] #" + unitId + " 收了吃喝，换给你 " + want + "（地面已满" + (DevBarterGroundFull ? "，开发强制" : "") + "，留着，离开这间房后放进缴获窗口）");
            return held.name;
        }


        private static readonly List<GameItem> _barterHeld = new List<GameItem>();


        private static void DropBarterHeld()
        {
            foreach (GameItem it in _barterHeld) if (it != null) ProbeLog.Try("销毁留着的换来的物品", it.Destroy);
            _barterHeld.Clear();
        }


        internal static string DevLastBarter;

        internal static bool DevBarterGroundFull;

        internal static int DevBarterHeldCount { get { return _barterHeld.Count; } }

        private static void OnSearched(int containerId)
        {


            if (_node != null && _node.Boxes != null) { ProbeLog.Try("打开箱子", () => OpenBox(containerId)); return; }
            OnSearchedOld(containerId);
        }

        private static void OnSearchedOld(int containerId)
        {
            bool marked = _battle != null && _battle.Containers[containerId].Marked;
            bool core = _node != null && _node.Core;
            int count = Cfg.LootPerBox(_location != null ? _location.Id : null, marked, core);
            count = Economy.LootCount(count, _alert, _rng, Cfg);
            ProbeLog.Try("生成战利品", () =>
            {

                bool theft = _battle != null && _battle.Private && _location != null && _location.Owner != null;

                string table = _node != null && _node.Goods != null ? _node.Goods : null;
                SiteLootTable site = SiteLoot.For(table);
                int lost;
                List<GameItem> got;
                if (site != null)
                {
                    if (_lootTrip == null) _lootTrip = new LootTrip();
                    bool wasGuarantee = _lootTrip.Guarantee && !_lootTrip.SawHot;
                    List<string> ids = SiteLoot.Roll(site, count, _alert, _lootTrip, marked && core, _rng, Cfg);
                    DevLastLoot = ids;
                    ProbeLog.Line("[掉落] " + table + " 抽 " + count + " 件（戒备 " + _alert + "，抢手货倍数 " + _lootTrip.LuckPct + "%"
                        + (wasGuarantee && marked && core ? "，保底这一箱给一件抢手货" : "") + "）：" + string.Join("、", ids.ToArray())
                        + " → 档 " + string.Join(",", ids.ConvertAll(i => site.TierOf(i).ToString()).ToArray()));
                    got = GameBridge.SpawnLootIds(ids, table, out lost);
                }
                else got = GameBridge.SpawnLoot(_rng, count, out lost, table != null ? new[] { table } : null);
                BattleView.SearchLost = lost;
                _loot.AddRange(got);

                ProbeLog.Try("登记搜到的物品", () => RegisterFound(got));
                if (!theft) return;


                foreach (GameItem item in got)
                    if (item != null) _stolenValue += (long)item.GetBaseValue();
                ProbeLog.Line("[盗窃] 这一趟拿走的货累计价值 " + _stolenValue);

                ProbeLog.Try("打热度", () => _hotCount += GameBridge.MarkStolen(got, Cfg.TheftHeatBonus));
            });
        }







        private static void RegisterFound(List<GameItem> got)
        {
            if (_carried == null || _state == null) return;

            Battle b = _battle;
            GameBridge.RegisterFound(_carried, got,
                (kind, n) =>
                {
                    _state.Items[(int)kind] += n;
                    if (b != null) b.Player.Items[(int)kind] += n;
                },
                (key, n) =>
                {
                    AddAmmo(_state.Ammo, key, n);
                    if (b != null) AddAmmo(b.Player.Ammo, key, n);
                });
        }

        private static void AddAmmo(Dictionary<int, int> ammo, int key, int n)
        {
            if (ammo == null) return;
            int have;
            ammo.TryGetValue(key, out have);
            ammo[key] = have + n;
        }

        private static void OnRoomEnded()
        {
            Battle b = _battle;
            if (b == null) return;
            ProbeLog.Try("收起箱子窗口", LootWindow.Close);
            BattleStats s = b.Stats;
            ProbeLog.Section("这间房结束：" + b.Outcome + "，任务做完=" + b.ObjectiveDone);
            ProbeLog.Line("[夜行] 回合 " + s.Rounds + "，打倒 " + s.Kills + "，被打中 " + s.EnemyHits + " 次，掉血 " + s.DamageTaken
                + "，流血掉 " + s.BledHp + "，绷带 " + s.BandagesUsed + "，弹药 " + s.AmmoUsed + " 份，搜了 " + s.ContainersSearched + " 个箱子");

            _state = b.Carry(b.Player);
            if (b.Player.Needs != null && b.Player.Needs.LuckRooms > 0 && _state.Needs != null && _state.Needs.LuckRooms == 0) _luckEnded = true;
            ProbeLog.Try("头巾：目击者磨耐久", () => HeadscarfWitnessWear(b));
            _carried.StoreHands(_state);
            DataRecRoomOut(b);

            ProbeLog.Try("写回电池电量", () => { GameBridge.SyncCells(_carried); GameBridge.RefreshCells(_carried, _state, "出房间后"); });
            ProbeLog.Try("写回护甲耐久", WriteArmor);
            ProbeLog.Try("读辅助格", () => ReadUtility("出房间后"));

            bool corridor = IsCorridorBattle(b);
            ProbeLog.Try("追兵打完写回", () => ChaseSettle(b, corridor));

            if (_node != null) ProbeLog.Try("记住房间", () =>
            {
                _node.Memory = b.Remember(_node.Memory);
                ProbeLog.Line("[路线] 记住 #" + _node.Id + "：不在的人 " + _node.Memory.GoneUnits.Count + " 个，搜过的箱子 "
                    + _node.Memory.SearchedContainers.Count + " 个，鼠洞还剩 " + _node.Memory.Reinforcements + " 只");
            });

            bool rungNow = b.AlarmRungHere;
            if (_node != null && !corridor) ProbeLog.Try("记警报", () =>
            {
                Alarms.AfterRoom(_route, _node, b);
                if (_node.Alarm != null) ProbeLog.Line("[警报] #" + _node.Id + " 报警器：" + _node.Alarm.State + (rungNow ? "，来了 " + b.AlarmArrivals + " 个增援，这一趟之后的房间人变多" : ""));
            });

            if (_node != null && !corridor) ProbeLog.Try("记截击要看的几项", () =>
            {
                RouteNet.NoteRoom(_node, b);
                ProbeLog.Line("[截击] #" + _node.Id + "：交火过 " + _node.Fought + "（挨打 " + b.Stats.EnemyAttacks + " 次、对发现了你的人出手 " + b.HitAware + "），没消音的枪响 " + _node.LoudShots
                    + " 次（这一场 " + b.LoudShots + "），拉响警报 " + _node.AlarmHere + "，离开时警觉 " + _node.LeaveAlert + " 格");
            });

            if (_node != null && !corridor && b.ReturnersArrived > 0) ProbeLog.Try("记回来的扒手", () =>
            {
                Tonight.AfterRoom(_node, b);
                ProbeLog.Line("[今晚] #" + _node.Id + "：回来了 " + b.ReturnersArrived + " 人，还有 " + _node.TonightReturners + " 人没回来");
            });

            if (b.CartelGiftsGiven > 0) ProbeLog.Try("记卡特尔收了几次", () =>
            {
                Cartel.AfterRoom(_route, b);
                ProbeLog.Line("[卡特尔] 这间房收了 " + b.CartelGiftsGiven + " 次，这一趟共 " + _route.CartelGifts + " 次");
            });

            List<Incident> done = b.Incidents();
            RepRoomEnded(b, done);
            _incidents.AddRange(done);
            if (s.TheftSeen > 0 && !b.Masked) _seen = true;
            if (b.CoverBlown) _spotted = true;
            foreach (Incident inc in done) ProbeLog.Line("[声望] 记一笔：" + inc.Identity + " " + inc.FactionId + " " + inc.Kind);
            NightMusic.RoomEnded(b);
            _battle = null;
            BattleView.Close();


            string bossNote = null;
            if (corridor)
            {
                string keep = _note;
                _note = null;
                ProbeLog.Try("记难关房打通过（过道房）", () => NoteBossCleared(b));
                bossNote = _note;
                _note = keep;
            }
            if (b.ShedBag) { ShedOut(b, corridor); return; }
            if (corridor) { CorridorEnded(b, bossNote); return; }
            if (b.Outcome == Outcome.PlayerDown)
            {
                ProbeLog.Try("夺械：你倒下了，被摸走的那件没了", () => SettleDisarmed(b, null, "你倒下了"));
                FinishRun(true);
                return;
            }
            if (b.ObjectiveDone && !_node.Done)
            {
                _node.Done = true;
                _roomsDone++;
            }

            bool routedNow = b.RatsRouted && !_route.RatsRouted;
            if (routedNow)
                ProbeLog.Try("鼠王倒下，别的房间算做完", () => ProbeLog.Line("[鼠王] 肉鼠都倒下了，老鼠逃散：别的房间算做完 " + _route.RoutRats() + " 间，核心房做完 " + _route.Finished));
            _note = b.WasDone
                ? (_route.Finished ? Loc.T("nightrun.run.next_exit") : Loc.T("nightrun.run.next_choose"))
                : _node.Done
                ? Cat(Loc.T("nightrun.run.room_done", KindName(_node)), _route.Finished ? Loc.T("nightrun.run.next_exit") : Loc.T("nightrun.run.next_choose"))
                : Loc.T("nightrun.run.room_left", KindName(_node));

            if (routedNow) _note = Cat(Loc.T("nightrun.log.rats_routed"), _note);

            ProbeLog.Try("记难关房打通过", () => NoteBossCleared(b));
            ShowRoute();



            if (NightRunMod.Dev) ProbeLog.Try("开发：回归房留下枪", () => DevRegress.BeforeCapture(b));
            ProbeLog.Try("缴获窗口", () => OpenCapture(b));
            ProbeLog.Flush();
        }
    }
}
