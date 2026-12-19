using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{












    internal static partial class RunSession
    {

        private static readonly Dictionary<GameItem, GunDrop> _captureGuns = new Dictionary<GameItem, GunDrop>();


        internal static int DevCaptureCount, DevCaptureGrounded, DevCaptureLost, DevCaptureTooBig;






        private static bool OpenCapture(Battle b, RouteNode corridor = null)
        {
            if (!NRD.DirectorHost.Native) return OpenCaptureBase(b, corridor);
            Battle machineCaptureState = default;
            Battle captureScopeState = default;
            bool outcome = default;
            try
            {
                bool runBase = NRD.MachineCapture.Allow(b, out machineCaptureState);
                if (runBase) NRD.CaptureScope.Before(b, out captureScopeState);
                if (runBase) outcome = OpenCaptureBase(b, corridor);
                return outcome;
            }
            finally
            {
                NRD.MachineCapture.Restore(machineCaptureState);
                NRD.CaptureScope.Restore(captureScopeState);
            }
        }

        private static bool OpenCaptureBase(Battle b, RouteNode corridor)
        {

            int room = corridor != null ? corridor.Id : DisarmRoomNow;
            CloseCapture();
            var items = new List<GameItem>();
            _captureGuns.Clear();
            ProbeLog.Try("生成缴获", () =>
            {
                foreach (GunDrop d in b.GunDrops())
                {
                    GameItem gun;
                    List<GameItem> ammo = GameBridge.SpawnCaptureGun(d, Cfg, out gun);
                    if (gun != null) { _captureGuns[gun] = d; items.Add(gun); }
                    items.AddRange(ammo);
                }
            });
            ProbeLog.Try("生成缴获的闪光弹烟雾弹", () =>
            {
                foreach (ItemDrop d in b.ItemDrops())
                {

                    GameItem it = d.ItemId != null ? ModHelper.SpawnItem(d.ItemId) : GameBridge.SpawnCaptureItem(d.Item);
                    if (it == null) { if (d.ItemId != null) ProbeLog.Line("[缴获] " + d.ItemId + " 生成失败（SpawnItem 返回 null）"); continue; }
                    items.Add(it);
                    ProbeLog.Line("[缴获] " + (d.ItemId ?? ItemKinds.Name(d.Item)) + "（#" + d.UnitId + " 身上的）放进缴获窗口");
                }
            });

            ProbeLog.Try("生成敌人身上的护甲板", () =>
            {
                foreach (PlateDrop d in b.PlateDrops())
                {
                    GameItem it = GameBridge.SpawnById(d.PlateId);
                    if (it == null) { ProbeLog.Line("!! [缴获] 护甲板 " + d.PlateId + " 生成失败"); continue; }
                    GameBridge.SetArmorNow(it, d.Dur);
                    items.Add(it);
                    ProbeLog.Line("[缴获] " + d.PlateId + "（#" + d.UnitId + " 身上的，耐久 " + d.Dur + "）放进缴获窗口");
                }
            });


            ProbeLog.Try("生成被偷走又夺回的物品", () =>
            {
                foreach (KeyValuePair<int, int> d in b.StolenDrops())
                {
                    if (_disarmed.ContainsKey(DisarmKey(room, d.Key))) continue;
                    GameItem it = GameBridge.SpawnCaptureItem((ItemKind)d.Value);
                    if (it == null) continue;
                    items.Add(it);
                    ProbeLog.Line("[缴获] " + ItemKinds.Name((ItemKind)d.Value) + "（#" + d.Key + " 偷走的）放进缴获窗口");
                }
            });

            ProbeLog.Try("偷走、夺走的：拿回的放进缴获", () => SettleDisarmed(b, items, "他没倒下", room));

            ProbeLog.Try("生成扒手身上的货", () =>
            {
                List<int> carriers = b.GoodsDrops();
                if (carriers.Count == 0) return;

                string siteId = _route != null && SiteLoot.For(_route.SiteId) != null ? _route.SiteId : Sites.DenId;
                SiteLootTable table = SiteLoot.ForRun(siteId, Challenge.RewardBasis(_route, siteId, Cfg), Cfg);
                if (_lootTrip == null) _lootTrip = new LootTrip();
                foreach (int id in carriers)
                {
                    List<string> ids = SiteLoot.Roll(table, Cfg.TonightCarried, _alert, _lootTrip, false, _rng, Cfg);
                    foreach (string want in ids)
                    {
                        GameItem it = GameBridge.SpawnById(want);
                        if (it == null) { ProbeLog.Line("[今晚] 扒手身上的货 " + want + " 生成不了"); continue; }
                        items.Add(it);
                    }
                    ProbeLog.Line("[今晚] #" + id + " 带回来的货放进缴获窗口：" + string.Join("、", ids.ToArray()));
                }
            });

            ProbeLog.Try("生成拿枪的人身上的弹壳", () =>
            {
                foreach (int id in b.CasingCarriers())
                {
                    Unit u = b.Find(id);
                    int cal = u != null && u.Gun != null && u.Gun.Weapon != null ? u.Gun.Weapon.Caliber : 0;
                    GameItem it = GameBridge.GunmanCasing(cal, Cfg);
                    if (it == null) continue;
                    items.Add(it);
                    ProbeLog.Line("[缴获] #" + id + " 身上的旧弹壳 " + it.identifier + " " + GameBridge.Handfuls(it) + " 把放进缴获窗口");
                }
            });


            ProbeLog.Try("生成老鼠掉的肉", () =>
            {
                if (_route == null || _route.SiteId != Sites.RatId) return;
                int rats = b.DeadRats(), kings = b.DeadMeatRats();
                if (rats <= 0 && kings <= 0) return;
                int dryWas = _route.RatMeatDry;
                List<string> ids = RatMeat.Ids(rats, kings, _rng, Cfg, ref _route.RatMeatDry);
                ProbeLog.Line("[缴获] 掉肉保底：这间之前连着 " + dryWas + " 只没掉，现在 " + _route.RatMeatDry + " 只；肉鼠 " + kings + " 只");
                foreach (string want in ids)
                {
                    GameItem it = ModHelper.SpawnItem(want);
                    if (it == null) { ProbeLog.Line("[缴获] 老鼠掉的肉 " + want + " 生成不了"); continue; }
                    items.Add(it);
                }
                ProbeLog.Line("[缴获] 打死 " + rats + " 只老鼠、" + kings + " 只肉鼠，掉了 " + ids.Count + " 块肉：" + string.Join("、", ids.ToArray()));
            });

            ProbeLog.Try("生成搬运工扔下的封箱", () => AddDroppedCrates(b, items));

            if (_barterHeld.Count > 0)
            {
                foreach (GameItem it in _barterHeld) if (it != null) { items.Add(it); ProbeLog.Line("[今晚] 换来的 " + it.identifier + " 地面放不下，放进缴获窗口"); }
                _barterHeld.Clear();
            }

            ProbeLog.Try("这间房里留着的比地面大的缴获", () => AddBigHere(items));

            GameItem prize = null;
            ProbeLog.Try("难关房头奖放进缴获", () => prize = TakePrize(b, corridor));
            if (prize != null) items.Insert(0, prize);
            ProbeLog.Try("难关房头奖多掉的背心", () => { GameItem vest = TakeVest(b, prize != null); if (vest != null) items.Insert(prize != null ? 1 : 0, vest); });
            return ShowCapture("nightrun.run.capture_title", items, prize, false);
        }





        private static bool OpenRestSupplies()
        {
            CloseCapture();
            var items = new List<GameItem>();
            _captureGuns.Clear();
            ProbeLog.Try("生成休整房的补给", () =>
            {
                List<string> ids = RestSupplies.Roll(_rng, Cfg);
                foreach (string want in ids)
                {
                    GameItem it = GameBridge.SpawnById(want);
                    if (it == null) { ProbeLog.Line("!! [补给] " + want + " 生成不了"); continue; }
                    items.Add(it);
                }
                ProbeLog.Line("[补给] 休整房 #" + (_node != null ? _node.Id : -1) + "：" + string.Join("、", ids.ToArray()));
            });
            return ShowCapture("nightrun.run.rest_supply_title", items, null, true);
        }


        private static bool _captureRest;


        internal static readonly List<GameItem> DevCaptureItems = new List<GameItem>();

        private static bool ShowCapture(string titleKey, List<GameItem> items, GameItem prize, bool supplies)
        {
            if (NRD.DirectorHost.Native) NRD.RewardBridge.Before(titleKey, items, supplies, _route, _node, _devRoute);
            _captureRest = supplies;
            DevCaptureCount = items.Count;
            DevCaptureItems.Clear();
            DevCaptureItems.AddRange(items);
            if (items.Count == 0) return false;
            bool devFail = NightRunMod.Dev && DevFailCaptureOnce;
            DevFailCaptureOnce = false;
            DevCaptureFallback = false;
            try
            {
                if (devFail) throw new InvalidOperationException("开发：故意让缴获窗口建不出来");
                CaptureWindow.Open(Loc.T(titleKey), items,
                    item => ProbeLog.Try("缴获揭晓一件", () => OnCaptureReveal(item)),
                    item => ProbeLog.Try("缴获拿走一件", () => OnCaptureTaken(item)),
                    item => ProbeLog.Try("缴获放回一件", () => OnCaptureReturned(item)),
                    (left, revealed) => { ProbeLog.Try("缴获窗口关上", () => OnCaptureClosed(left, revealed)); if (!_captureQuiet) GateExitAfterCapture(); }, prize);
                return true;
            }
            catch (Exception e)
            {


                ProbeLog.Line("!! [缴获] 缴获窗口建不出来（" + e.GetType().Name + ": " + e.Message + "），东西照关窗口的规矩放到地面");
                var rest = new List<GameItem>();
                ProbeLog.Try("收回建了一半的缴获窗口", () => rest.AddRange(CaptureWindow.Abort()));
                if (rest.Count == 0)
                    foreach (GameItem it in items) if (it != null && it.parentInventory == null) rest.Add(it);
                DevCaptureFallback = true;
                ProbeLog.Try("缴获放到地面（窗口建不出来）", () => OnCaptureClosed(rest, new HashSet<GameItem>()));
                return false;
            }
        }




        internal const string PrizeScavKey = "nightrun.prize_scav";
        internal const string PrizeRatKey = "nightrun.prize_rat";
        internal const string PrizeDenKey = "nightrun.prize_den";
        internal const string PrizeCartelKey = "nightrun.prize_cartel";
        internal const string PrizeUpperKey = "nightrun.prize_upper";


        internal static int DevPrizeRoll = -1;



        private static readonly HashSet<RouteNode> _prizeGiven = new HashSet<RouteNode>();


        private const string PrizeDifficulty = "normal";


        internal static bool PrizeOf(string siteId, out string itemId, out string key)
        {
            itemId = key = null;
            if (siteId == Sites.ScavId) { itemId = Abilities.DivvyPistolId; key = PrizeScavKey; return true; }
            if (siteId == Sites.RatId) { itemId = Abilities.RatGuardId; key = PrizeRatKey; return true; }
            if (siteId == Sites.DenId) { itemId = Abilities.WaylayKnifeId; key = PrizeDenKey; return true; }
            if (siteId == Sites.CartelId) { itemId = Abilities.CartelPillboxId; key = PrizeCartelKey; return true; }
            if (siteId == Sites.UpperId) { itemId = null; key = PrizeUpperKey; return true; }
            return false;
        }





        private static void SetupPrize(Battle b, RouteNode n, ulong roomSeed)
        {
            if (b == null || n == null || !b.Boss || n.PrizeJudged || _route == null) return;
            string itemId, key;
            if (!PrizeOf(_route.SiteId, out itemId, out key)) return;
            bool given = ModHelper.GetModDataInt(NightRunMod.Id, key, 0) > 0;
            ulong x = roomSeed ^ 0x9E3779B97F4A7C15UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            x ^= x >> 31;

            Cfg.OwnPrizes = ModSettings.OwnPrizes;
            itemId = Abilities.PrizeFor(Cfg, _route.SiteId, PrizeDifficulty, x >> 32);
            if (itemId == null)
            {
                ProbeLog.Line("[头奖] 难关房 #" + n.Id + "：没有头奖可掉（" + _route.SiteId + "/" + PrizeDifficulty + "，自制头奖" + (Cfg.OwnPrizes ? "开着，这道闸的头奖物品还没做（879、880、881）" : "勾掉了，原版配件名单是空的") + "）");
                return;
            }
            b.BossPrizeId = itemId;
            b.BossPrizePct = given ? Cfg.BossPrizeRepeatPct : 100;
            b.BossPrizeRoll = (int)(x % 100UL);
            b.BossVestRoll = (int)((x >> 8) % 100UL);
            if (NightRunMod.Dev && DevPrizeRoll >= 0) { b.BossPrizeRoll = Math.Min(99, DevPrizeRoll); DevPrizeRoll = -1; }
            ProbeLog.Line("[头奖] 难关房 #" + n.Id + "：" + itemId + "，" + (given ? "给过第一件" : "第一次") + "，概率 " + b.BossPrizePct + "%，掷数 " + b.BossPrizeRoll);
        }





        private static GameItem TakePrize(Battle b, RouteNode corridor = null)
        {
            RouteNode node = corridor ?? _node;
            if (b == null || node == null || !b.BossPrizeJudged) return null;
            node.PrizeJudged = true;
            if (!b.BossPrizeWon || string.IsNullOrEmpty(b.BossPrizeId) || _prizeGiven.Contains(node)) return null;
            GameItem it = GameBridge.SpawnById(b.BossPrizeId);
            if (it == null) { ProbeLog.Line("!! [头奖] " + b.BossPrizeId + " 生成不了"); return null; }
            LiningArt.ApplyLogged(it, "难关房头奖");
            _prizeGiven.Add(node);
            string itemId, key = null;
            if (_route != null && PrizeOf(_route.SiteId, out itemId, out key)) ModHelper.SetModDataInt(NightRunMod.Id, key, 1);
            ProbeLog.Line("[头奖] 难关房 #" + node.Id + " 掉了 " + b.BossPrizeId + "（概率 " + b.BossPrizePct + "%，掷数 " + b.BossPrizeRoll + "），放进缴获窗口第一格，存档键 " + key + " 写 1");
            return it;
        }


        private static GameItem TakeVest(Battle b, bool prizeDropped)
        {
            if (b == null || !prizeDropped || b.BossVestRoll >= Cfg.BossVestPct) return null;
            GameItem v = GameBridge.SpawnById(ArmorDefs.Vest);
            if (v == null) { ProbeLog.Line("!! [头奖] 背心生成不了"); return null; }
            ProbeLog.Line("[头奖] 难关房 #" + (_node != null ? _node.Id : -1) + " 多掉一件护甲板背心（概率 " + Cfg.BossVestPct + "%，掷数 " + b.BossVestRoll + "）");
            return v;
        }


        internal static bool DevFailCaptureOnce;

        internal static bool DevCaptureFallback;






        private static string CloseCapture()
        {
            _gateExitAfter = -1;
            if (!CaptureWindow.IsOpen) return null;
            _captureQuiet = true;
            _captureLine = null;
            try { ProbeLog.Try("关缴获窗口", CaptureWindow.Close); }
            finally { _captureQuiet = false; }
            string line = _captureLine;
            _captureLine = null;
            return line;
        }

        private static bool _captureQuiet;
        private static string _captureLine;


        private static int _gateExitAfter = -1;
        private static Route _gateExitRoute;

        private static void GateExitAfterCapture()
        {
            int j = _gateExitAfter;
            Route route = _gateExitRoute;
            _gateExitAfter = -1;
            _gateExitRoute = null;
            if (j < 0 || route == null || route != _route) return;

            ModHelper.Delay(NightRunMod.Id, 0.05f, () =>
            {
                if (!Active || _route != route || _battle != null || AmbushBusy || CaptureWindow.IsOpen) return;
                if (RouteNet.HereRoom(_route) != _route.Exits[j].Room || !_route.Exits[j].Passed) return;
                ProbeLog.Line("[闸门] 缴获窗口关上，从出口 " + j + " 撤");
                ProbeLog.Try("闸门出口撤离", () => ExitAfterRoll(j));
                ProbeLog.Flush();
            });
        }


        internal static bool DevOpenCapture(Battle b) { return b != null && OpenCapture(b); }


        internal static void DevCloseCapture() { CloseCapture(); }

        private static void OnCaptureReveal(GameItem item)
        {
            GunDrop d;
            if (item != null && _captureGuns.TryGetValue(item, out d)) GameBridge.RegisterCapturedGun(_carried, item, d, Cfg);
        }

        private static void OnCaptureTaken(GameItem item)
        {
            if (item == null) return;
            AddCapturedLoot(item);
            RegisterFound(new List<GameItem> { item });
            RedrawRouteForCapture();
        }





        private static void RedrawRouteForCapture()
        {
            if (!_captureQuiet && Active && _route != null && _battle == null && RouteView.IsOpen) ShowRoute();
        }


        private static void OnCaptureReturned(GameItem item)
        {
            if (item == null) return;
            _loot.Remove(item);
            ProbeLog.Try("撤销缴获的登记", () => GameBridge.UnregisterFound(_carried, item,
                (kind, n) => { if (_state != null) _state.Items[(int)kind] = Math.Max(0, _state.Items[(int)kind] - n); },
                (key, n) => { if (_state != null) AddAmmo(_state.Ammo, key, -n); }));
            RedrawRouteForCapture();
        }





        private static void OnCaptureClosed(List<GameItem> left, HashSet<GameItem> revealed)
        {
            int grounded = 0, lost = 0;
            var tooBig = new List<string>();
            foreach (GameItem it in left)
            {
                GunDrop d;
                bool isGun = _captureGuns.TryGetValue(it, out d);


                if (GameBridge.TooBigForGround(it))
                {
                    tooBig.Add(it.name);
                    if (isGun) GameBridge.ForgetCapturedGun(_carried, it);
                    GameItem x = it;
                    if (!LeaveBig(it, isGun, d)) ProbeLog.Try("销毁拿不出缴获窗口的", () => x.Destroy());
                    continue;
                }
                bool whole;
                int full = Math.Max(1, it.unitCount);
                int placed = GameBridge.CaptureToGround(it, out whole);
                if (placed <= 0)
                {
                    lost++;
                    if (isGun) GameBridge.ForgetCapturedGun(_carried, it);
                    ProbeLog.Line("[缴获] 地面已满，" + it.identifier + " 放不下，照原版销毁");
                    continue;
                }
                if (placed < full) lost++;
                grounded++;
                if (isGun)
                {
                    if (whole) { GameBridge.RegisterCapturedGun(_carried, it, d, Cfg); AddCapturedLoot(it); }
                    ProbeLog.Line("[缴获] " + it.identifier + "（" + it.name + "）放到地面" + (revealed.Contains(it) ? "" : "（没等揭晓）"));
                    continue;
                }
                if (whole)
                {
                    AddCapturedLoot(it);
                    RegisterFound(new List<GameItem> { it });
                }
                else GameBridge.RegisterCaptureUnits(_carried, it, placed,
                    (kind, n) => _state.Items[(int)kind] += n,
                    (key, n) => AddAmmo(_state.Ammo, key, n));
                ProbeLog.Line("[缴获] " + it.identifier + " ×" + placed + " 放到地面" + (revealed.Contains(it) ? "" : "（没等揭晓）"));
            }
            _captureGuns.Clear();
            _captureOwn.Clear();
            DevCaptureGrounded = grounded;
            DevCaptureLost = lost;
            DevCaptureTooBig = tooBig.Count;
            if (grounded == 0 && lost == 0 && tooBig.Count == 0) return;

            string line = grounded == 0 && lost == 0 ? ""
                : lost == 0 ? Loc.T(_captureRest ? "nightrun.run.rest_supply_grounded" : "nightrun.run.capture_grounded")
                : grounded > 0 ? Loc.T(_captureRest ? "nightrun.run.rest_supply_ground_full_some" : "nightrun.run.capture_ground_full_some")
                : Loc.T(_captureRest ? "nightrun.run.rest_supply_ground_full" : "nightrun.run.capture_ground_full");

            if (tooBig.Count > 0) line = (line == "" ? "" : line.EndsWith(".") ? line + " " : line) + Loc.T("nightrun.run.capture_too_big", string.Join(Loc.T("nightrun.run.capture_too_big_sep"), tooBig.ToArray()));
            if (_captureQuiet) { _captureLine = line; return; }

            _note = line;
            RedrawRouteForCapture();
        }
    }
}
