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
        public const string RouteId = "nightrun_route";
        public const string SummaryId = "nightrun_summary";



        private static LootTrip _lootTrip;
        private static LootLuck _luck;

        internal static readonly RulesConfig Cfg = new RulesConfig { MaxRounds = 0 };
        private static readonly List<GameItem> _loot = new List<GameItem>();
        private static Route _route;
        private static RouteNode _node;
        private static Carried _carried;
        private static Rules.Loadout _state;
        private static Battle _battle;
        private static Rng _rng;
        private static string _note = "";

        private static RouteNode _rubbleNode;
        private static RouteEdge _rubbleEdge;
        private static int _roomsDone;

        private static readonly List<Incident> _incidents = new List<Incident>();
        private static Dictionary<string, int> _repApplied;
        private static readonly Dictionary<string, int> _repRefused = new Dictionary<string, int>();
        private static LocationCard _location;


        internal static string LocationId { get { return _location != null ? _location.Id : null; } }
        private static int _alert;
        private static long _stolenValue;
        private static bool _seen;
        private static bool _spotted;
        private static int _theftRep;
        private static int _hotCount;
        private static bool _insured;
        private static int _feePaid;


        private static bool _devRoute;

        private static bool _active;
        public static bool Active
        {
            get => _active;
            private set
            {
                _active = value;
                if (NRD.DirectorHost.Native) NRD.BattleSessionEnded.After(value);
            }
        }





        public static int LiveCare(GameItem item)
        {
            if (!Active || _carried == null || item == null) return -1;
            int i = _carried.OptionOf(item);
            return i >= 0 && _carried.Options[i].IsGun ? _carried.Options[i].Held.Weapon.Care : -1;
        }




        internal static void DevBurstDefault(bool on)
        {
            Cfg.GunStartMode = on ? 0 : ModSettings.GunStartMode();
            if (!on || _carried == null) return;
            foreach (HandOption o in _carried.Options) if (o.IsGun) o.Held.Weapon.Mode = FireMode.Burst;
        }

        public static void RefreshGun(GameItem item)
        {
            if (_carried == null || item == null) return;
            int i = _carried.OptionOf(item);
            if (i >= 0) GameBridge.RefreshGun(_carried.Options[i], Cfg, _battle, "改枪窗口");
        }

        internal static void WatchParts()
        {
            if (_carried != null) ProbeLog.Try("看配件换没换", () => GameBridge.RefreshRefitted(_carried, Cfg, _battle));
        }
        public static RulesConfig Config { get { return Cfg; } }
        public static Battle Current { get { return _battle; } }

        public static Route DevRoute { get { return _route; } }


        internal static void DevReloadCarried() { LoadCarried(); }

        internal static Carried DevCarriedNow { get { return _carried; } }
        internal static Rules.Loadout DevStateNow { get { return _state; } }
        internal static void DevCloseShelf() { CloseShelf("开发（和点关闭库存同一个函数）", true); }
        internal static bool DevPulledHas(GameItem item) { return item != null && _pulled.Contains(item); }

        internal static void DevAddPulled(GameItem item) { if (item != null && !_pulled.Contains(item)) _pulled.Add(item); }
        internal static void DevPrunePulled() { PrunePulled("开发"); }
        internal static void DevReturnStrays() { GameBridge.ReturnStrays(_pulled); }

        internal static string DevHandId(int h)
        {
            if (_state == null) return "";
            HeldItem it = h == 0 ? _state.Left : _state.Right;
            return it != null && it.Weapon != null ? it.Weapon.Id : "";
        }
        internal static bool DevCarriedHas(GameItem item) { return _carried != null && item != null && _carried.OptionOf(item) >= 0; }



        public static void Arrive()
        {
            ProbeLog.Section("到达夜行地点");

            ProbeLog.Try("到达：拿掉坏掉的物品", () => DeadItems.Purge("到达"));
            NightMusic.Begin();
            BagDock.Begin();
            ProbeLog.Try("收起上一趟留下的库存窗口", () => { if (StoreShelf.IsOpen) StoreShelf.Close("到达"); });
            ProbeLog.Try("收起外观窗口", () => LookWindow.Close(false));
            DevProbe.Begin();
            if (NightRunMod.Dev) DevScenario.Snapshot("出门时");
            CloseCapture();
            DropBarterHeld();
            _loot.Clear();
            _battle = null;
            _node = null;
            ResetAmbush("到达");
            _roomsDone = 0;
            _incidents.Clear();
            RepReset();
            _stolenValue = 0;
            _boxTheft.Clear();
            _seen = false;
            _spotted = false;
            _theftRep = 0;
            _hotCount = 0;
            _repApplied = null;
            _repRefused.Clear();
            _insured = false;
            _feePaid = 0;
            _challengeNote = "";
            ProbeLog.Try("收起挑战窗口", () => ChallengeWindow.Close(false));
            RouteView.ResetLog();
            _boardNeedsNote = "";
            _bountyHeads = 0;
            _bountyPaid = 0;
            _thievesKilled = 0;
            _devRoute = false;
            _lootTrip = null;
            _luck = null;
            _careGuns.Clear();
            ulong seed = (ulong)DateTime.Now.Ticks;
            _rng = new Rng(seed);

            _pulled.Clear();
            _machines.Clear();
            ResetGround();
            _presetNote = "";
            _carried = GameBridge.Read(Cfg);
            bool noWeapon = _carried.Options.Count == 0;


            string kitSuite = DevInspect.KitSuiteNow;
            bool longGuns = NightRunMod.Dev && (kitSuite == null || kitSuite == "bagscale" || kitSuite == "res" || kitSuite == "passive");
            if (longGuns) ProbeLog.Try("测试装备：冲锋枪、霰弹枪", () => GameBridge.DevGiveLongGuns());
            if (NightRunMod.Dev && noWeapon)
            {

                ProbeLog.Line("[夜行] 没带武器，生成测试装备");
                ProbeLog.Try("生成测试装备", () => GameBridge.SpawnTestKit(longGuns));
            }
            LoadCarried();

            _route = null;
            _location = null;
            _alert = 0;
            Learn.Close();
            Active = true;
            ModApi.Send("arrived", new Dictionary<string, object>());


            ProbeLog.Try("借字体", Ui.EnsureFont);
            ProbeLog.Line("[字体] 到达时" + (Ui.HasFont ? "已借到" : "没借到") + "原版标签的字体");
            ShowBoard();
            ProbeLog.Flush();

            if (NightRunMod.Dev && DevAfterArrive != null)
            {
                Action next = DevAfterArrive;
                DevAfterArrive = null;
                ModHelper.Delay(NightRunMod.Id, 1f, () => { ProbeLog.Try("开发：到达之后", next); ProbeLog.Flush(); });
            }
        }


        public static Action DevAfterArrive;





        public static bool DevStage(string what, int arg)
        {
            if (!Active || _state == null) return false;
            switch (what)
            {
                case "board":
                    CloseWindow(RouteId);
                    CloseWindow(SummaryId);
                    _route = null;
                    _location = null;
                    _rubbleNode = null;
                    _ammoHand = -1;
                    ShowBoard();
                    return true;
                case "route":
                case "rubble":
                    TargetBoard.Close();
                    CloseWindow(SummaryId);
                    if (_route == null || _location == null)
                    {
                        _location = TargetBoard.ById("nightrun.scav_camp") ?? TargetBoard.FirstOpen();
                        if (_location == null) return false;
                        _route = Sites.GenerateNet(Sites.ById(_location.Id), _rng, 0);
                        _devRoute = true;
                        AssignGoods();
                    }
                    _rubbleNode = what == "rubble" && _route.Nodes.Count > 0 ? _route.Nodes[_route.Nodes.Count - 1] : null;
                    _rubbleEdge = null;
                    _note = "已抵达" + _location.Name + "。请选择一个房间。";
                    ShowRoute();
                    return true;
                case "route_map":


                    {
                        int si = arg / 10, mi = arg % 10;
                        if (si < 0 || si >= Sites.All.Length || mi >= Sites.All[si].Maps.Length) return false;
                        SiteDef site = Sites.All[si];
                        LocationCard card = TargetBoard.ById(site.Id);
                        if (card == null) return false;
                        DevAbandonRoom();
                        TargetBoard.Close();
                        CloseWindow(SummaryId);
                        _location = card;
                        _route = Sites.BuildNet(site, site.Maps[mi], _rng, 0);
                        _devRoute = true;
                        AssignGoods();
                        _rubbleNode = null;
                        _rubbleEdge = null;
                        _note = "已抵达" + _location.Name + "。请选择一个房间。";
                        ProbeLog.Line("[开发] 摆路线图：" + site.Name + " 图 " + _route.MapId + "「" + _route.MapName + "」");
                        ShowRoute();
                        return true;
                    }
                case "summary":
                case "summary_down":
                    TargetBoard.Close();
                    CloseWindow(RouteId);
                    _rubbleNode = null;
                    if (_location == null) _location = TargetBoard.ById("nightrun.scav_camp") ?? TargetBoard.FirstOpen();
                    _roomsDone = 2;
                    _hotCount = 1;
                    _woundPoints = 2;
                    _woundNow = 3;
                    _kitKept = false;
                    _lostGear = 2;
                    _summaryAbandonLost = -1;
                    _state.LightInjury = true;
                    _repApplied = new Dictionary<string, int> { { Factions.Lower, -4 } };
                    _theftRep = -4;


                    int heads = arg == 1 ? 2 : arg >= 2 ? arg : 0;
                    _bountyHeads = heads;
                    _bountyPaid = 0;
                    _bountyEach = -1;
                    if (heads > 0)
                        ProbeLog.Try("摆赏金", () =>
                        {
                            List<int> amounts = Aftermath.BountyAmounts(heads, Cfg.ThiefBountyPerHead);
                            foreach (int a in amounts) _bountyPaid += a;
                            _bountyEach = Aftermath.SameAmount(amounts);
                        });
                    if (heads > 0) _repApplied = new Dictionary<string, int> { { Factions.Lower, 2 * heads }, { Factions.Security, heads } };
                    if (heads > 0) { _theftRep = 0; _hotCount = 0; _location = TargetBoard.ById(Sites.DenId) ?? _location; }
                    _seen = false;
                    _spotted = false;
                    _insured = false;

                    _careGuns.Clear();
                    _careGuns.AddRange(CarriedGuns());
                    ShowSummary(what == "summary_down", 3);
                    return true;
            }
            return false;
        }





        private static void LoadCarried()
        {
            _carried = GameBridge.Read(Cfg);
            GameBridge.DumpCarried("出发时");
            _state = _carried.Loadout;
            _armorItems = new GameItem[0]; _armorBefore = new int[0];
            GameBridge.HookConsumables(_carried, OnItemUsed, () => Active);
            StartLooseWatch();
            ProbeLog.Try("交通配额：登记", CompatTransitQuota.Ensure);

            ProbeLog.Try("接光谱仪", () => { Drugs.NoteScanner(); Drugs.HookScanners(EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null); });
            ProbeLog.Try("开装备窗口", () => GearWindow.Open(_carried, OnGearChanged));
            ProbeLog.Try("义体左臂装上", () => { MyArm.CloseMenu(); MyArm.PutOn(); });
            _caseEquipped = false; _caseWorn.Clear(); _caseNote = "";

            _utilPrev.Clear();
            ProbeLog.Try("读辅助格", () => ReadUtility("出发时"));




            GameBridge.HookGuns(_carried, item => Fighting ? BattleView.UseGun(item) : ServiceGunBetweenRooms(item), () => Active && (Fighting || _route != null));
        }

        public static bool AutoRouteStep()
        {
            if (!Active || _battle != null) return false;
            if (_route == null)
            {
                LocationCard first = TargetBoard.FirstOpen();
                if (first == null) return false;
                StartRun(first, TargetBoard.ReadAlert(first, Cfg));
                return true;
            }
            List<RouteNode> choices = _route.Choices();
            if (choices.Count > 0 && !_route.Finished && RouteNet.Path(_route, RouteNet.Here(_route), choices[0].Id) != null) EnterNode(choices[0]);
            else DevFinish();
            return true;
        }





        public static void LogLootAfterReturn()
        {
            if (_loot.Count == 0) return;
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllOwnedItems(false, true) : null;
            if (owned == null) return;
            ProbeLog.Line("[回店] 店里属于玩家的物品 " + owned.Count + " 件；在店外=" + ModHelper.IsOutsideStore());
            foreach (GameItem item in _loot)
            {
                if (item == null) { ProbeLog.Line("[回店]   一件货的对象已经没了"); continue; }
                ProbeLog.Line("[回店]   " + item.identifier + "（" + item.name + "）在店里的清单里=" + owned.Contains(item));
            }
            ProbeLog.Flush();
        }

        private static void Safe(Action action)
        {
            ProbeLog.Try("路线图按钮", action);
            ProbeLog.Flush();
        }

        private static void CloseWindow(string id)
        {
            if (id == RouteId) RouteView.Close();
            if (id == SummaryId) SummaryView.Close();
        }
    }
}
