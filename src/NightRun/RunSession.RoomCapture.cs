using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{













    internal static partial class RunSession
    {

        internal static int DevCaptureCount, DevCaptureGrounded, DevCaptureLost, DevCaptureTooBig;


        internal static readonly List<GameItem> DevCaptureItems = new List<GameItem>();


        internal static bool DevFailCaptureOnce;

        internal static bool DevCaptureFallback;


        internal static bool DevOpenCapture(Battle b) { return b != null && RoomCapture.Open(b, _rooms.Old); }


        internal static void DevCloseCapture() { RoomCapture.Close(); }
#if !NR_RELEASE

        internal static void DevCloseCaptureDropping() { RoomCapture.CloseDropping(); }
        internal static int DevRouteRedraws { get { return RoomCapture.DevRedraws; } }
        internal static bool DevShowCapture(List<GameItem> items) { return RoomCapture.DevShow(items); }
#endif


        private static string CloseCapture() { return RoomCapture.Close(); }

        private static int CloseCaptureDropping() { return RoomCapture.CloseDropping(); }

        private static HashSet<GameItem> _captureOwn { get { return RoomCapture.Own; } }




        internal static int DevPrizeRoll = -1;



        private static readonly HashSet<RouteNode> _prizeGiven = new HashSet<RouteNode>();


        private const string PrizeDifficulty = "normal";


        internal static bool PrizeOf(string siteId, out string itemId, out string key)
        {
            SiteDef site = Sites.ById(siteId);
            itemId = site != null && site.Boss.Prize.Length > 0 ? site.Boss.Prize : null;
            key = site != null ? site.Boss.PrizeKey : null;
            return key != null;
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





        private static GameItem TakePrize(Battle b, RoomVisit from)
        {
            RouteNode node = from != null ? from.Node : null;
            if (b == null || node == null || !b.BossPrizeJudged) return null;
            node.PrizeJudged = true;
            if (!b.BossPrizeWon || string.IsNullOrEmpty(b.BossPrizeId) || _prizeGiven.Contains(node)) return null;
            GameItem it = GameBridge.SpawnById(b.BossPrizeId);
            if (it == null) { ProbeLog.Line("!! [头奖] " + b.BossPrizeId + " 生成不了"); return null; }
            LiningArt.ApplyLogged(it, "难关房头奖");
            Made(it);
            _prizeGiven.Add(node);
            string itemId, key = null;
            if (_route != null && PrizeOf(_route.SiteId, out itemId, out key)) ModHelper.SetModDataInt(NightRunMod.Id, key, 1);
            ProbeLog.Line("[头奖] 难关房 #" + node.Id + " 掉了 " + b.BossPrizeId + "（概率 " + b.BossPrizePct + "%，掷数 " + b.BossPrizeRoll + "），放进缴获窗口第一格，存档键 " + key + " 写 1");
            return it;
        }


        private static GameItem TakeVest(Battle b, bool prizeDropped, RoomVisit from)
        {
            if (b == null || !prizeDropped || b.BossVestRoll >= Cfg.BossVestPct) return null;
            GameItem v = GameBridge.SpawnById(ArmorDefs.Vest);
            if (v == null) { ProbeLog.Line("!! [头奖] 背心生成不了"); return null; }
            Made(v);
            ProbeLog.Line("[头奖] 难关房 #" + (from != null ? from.Id : -1) + " 多掉一件护甲板背心（概率 " + Cfg.BossVestPct + "%，掷数 " + b.BossVestRoll + "）");
            return v;
        }





        internal static class RoomCapture
        {

            internal static readonly Dictionary<GameItem, GunDrop> Guns = new Dictionary<GameItem, GunDrop>();

            internal static readonly HashSet<GameItem> Own = new HashSet<GameItem>();

            internal static bool Rest;
            internal static bool Quiet;
            internal static string Line;

            internal static int GateAfter = -1;
            internal static Route GateRoute;

            internal static RoomVisit From;






            internal static bool Open(Battle b, RoomVisit from)
            {
                RoomBegin("开缴获", from != null ? from.Node : null, "");

                int room = from != null ? from.Id : -1;
                Close();
                From = from;
                RoomMark("开缴获", "关旧窗口");
                var items = new List<GameItem>();
                Guns.Clear();
                GameItem prize = null;
#if NR_RELEASE
                Action<CaptureStep> mark = null;
#else
                Action<CaptureStep> mark = s => RoomMark("开缴获", CaptureRules.Name(s), items.Count);
#endif
                StepRun.Go(CaptureRules.Order, s => { Make(s, b, from, room, items, ref prize); return true; },
                    (guard, act) => ProbeLog.Try(guard, act), mark);
                bool shown = Show("nightrun.run.capture_title", items, prize, false);
                RoomMark("开缴获", shown ? "开窗口" : "没开窗口", items.Count);
                return shown;
            }


            private static void Make(CaptureStep s, Battle b, RoomVisit from, int room, List<GameItem> items, ref GameItem prize)
            {
                switch (s)
                {
                    case CaptureStep.GunsAndAmmo:
                        foreach (GunDrop d in b.GunDrops())
                        {
                            GameItem gun;
                            List<GameItem> ammo = GameBridge.SpawnCaptureGun(d, Cfg, out gun);
                            if (gun != null) { Guns[gun] = d; items.Add(gun); Made(gun); }
                            items.AddRange(ammo);
                        }
                        return;
                    case CaptureStep.Throwables:
                        foreach (ItemDrop d in b.ItemDrops())
                        {

                            GameItem it = d.ItemId != null ? GameBridge.SpawnPlain(d.ItemId) : GameBridge.SpawnCaptureItem(d.Item);
                            if (it == null) { if (d.ItemId != null) ProbeLog.Line("[缴获] " + d.ItemId + " 生成失败（SpawnItem 返回 null）"); continue; }
                            items.Add(it);
                            Made(it);
                            ProbeLog.Line("[缴获] " + (d.ItemId ?? ItemKinds.Name(d.Item)) + "（#" + d.UnitId + " 身上的）放进缴获窗口");
                        }
                        return;
                    case CaptureStep.Plates:

                        foreach (PlateDrop d in b.PlateDrops())
                        {
                            GameItem it = GameBridge.SpawnById(d.PlateId);
                            if (it == null) { ProbeLog.Line("!! [缴获] 护甲板 " + d.PlateId + " 生成失败"); continue; }
                            GameBridge.SetArmorNow(it, d.Dur);
                            items.Add(it);
                            Made(it);
                            ProbeLog.Line("[缴获] " + d.PlateId + "（#" + d.UnitId + " 身上的，耐久 " + d.Dur + "）放进缴获窗口");
                        }
                        return;
                    case CaptureStep.Menlu:

                        foreach (int id in Menlu.Carriers(b.Units, _rng, Cfg))
                        {
                            GameItem it = GameBridge.SpawnById(MenluItem.Id);
                            if (it == null) { ProbeLog.Line("!! [门路] 生成不了"); continue; }
                            items.Add(it);
                            ProbeLog.Line("[缴获] #" + id + " 身上的门路放进缴获窗口");
                        }
                        return;
                    case CaptureStep.Stolen:


                        foreach (KeyValuePair<int, int> d in b.StolenDrops())
                        {
                            if (TakenItems.Book.Has(room, d.Key)) continue;
                            GameItem it = GameBridge.SpawnCaptureItem((ItemKind)d.Value);
                            if (it == null) continue;
                            items.Add(it);
                            ProbeLog.Line("[缴获] " + ItemKinds.Name((ItemKind)d.Value) + "（#" + d.Key + " 偷走的）放进缴获窗口");
                        }
                        return;
                    case CaptureStep.TakenBack:

                        foreach (TakenBack t in TakenItems.Settle(b, room, "他没倒下"))
                        {
                            items.Add(t.Item);
                            if (t.Own) Own.Add(t.Item);
                        }
                        return;
                    case CaptureStep.Goods:
                    {

                        List<int> carriers = b.GoodsDrops();
                        if (carriers.Count == 0) return;
                        foreach (int id in carriers)
                        {
                            List<string> ids = Loots.Loose(LootSource.Pickpocket, new LooseAsk(), _rng).ConvertAll(x => x.Id);
                            foreach (string want in ids)
                            {
                                GameItem it = GameBridge.SpawnById(want);
                                if (it == null) { ProbeLog.Line("[今晚] 扒手身上的货 " + want + " 生成不了"); continue; }
                                items.Add(it);
                                Made(it);
                            }
                            ProbeLog.Line("[今晚] #" + id + " 带回来的货放进缴获窗口：" + string.Join("、", ids.ToArray()));
                        }
                        return;
                    }
                    case CaptureStep.Casings:

                        foreach (int id in b.CasingCarriers())
                        {
                            Unit u = b.Find(id);
                            int cal = u != null && u.Gun != null && u.Gun.Weapon != null ? u.Gun.Weapon.Caliber : 0;
                            GameItem it = GameBridge.GunmanCasing(cal, Cfg);
                            if (it == null) continue;
                            items.Add(it);
                            ProbeLog.Line("[缴获] #" + id + " 身上的旧弹壳 " + it.identifier + " " + GameBridge.Handfuls(it) + " 把放进缴获窗口");
                        }
                        return;
                    case CaptureStep.RatMeat:
                    {


                        SiteDef meatSite = _route != null ? Sites.ById(_route.SiteId) : null;
                        if (meatSite == null || meatSite.Loot.RatMeat != true) return;
                        int rats = b.DeadRats(), kings = b.DeadMeatRats();
                        if (rats <= 0 && kings <= 0) return;
                        int dryWas = _route.RatMeatDry;
                        List<string> ids = RatMeat.Ids(rats, kings, _rng, Cfg, ref _route.RatMeatDry);
                        ProbeLog.Line("[缴获] 掉肉保底：这间之前连着 " + dryWas + " 只没掉，现在 " + _route.RatMeatDry + " 只；肉鼠 " + kings + " 只");
                        foreach (string want in ids)
                        {
                            GameItem it = GameBridge.SpawnPlain(want);
                            if (it == null) { ProbeLog.Line("[缴获] 老鼠掉的肉 " + want + " 生成不了"); continue; }
                            items.Add(it);
                        }
                        ProbeLog.Line("[缴获] 打死 " + rats + " 只老鼠、" + kings + " 只肉鼠，掉了 " + ids.Count + " 块肉：" + string.Join("、", ids.ToArray()));
                        return;
                    }
                    case CaptureStep.Crates:

                        AddDroppedCrates(b, items);
                        return;
                    case CaptureStep.Bartered:

                        TakeHeld(items);
                        return;
                    case CaptureStep.BigHere:

                        RoomGround.BigInto(items, Guns);
                        return;
                    case CaptureStep.Prize:

                        prize = TakePrize(b, from);
                        if (prize != null) items.Insert(0, prize);
                        if (prize != null) ModApi.BossPrize(from.Node, _route != null ? _route.SiteId : "", -1, b.BossPrizeId);
                        return;
                    case CaptureStep.Vest:
                    {
                        GameItem vest = TakeVest(b, prize != null, from);
                        if (vest != null) items.Insert(prize != null ? 1 : 0, vest);
                        return;
                    }
                    default:
                        throw new ArgumentOutOfRangeException("s", s, "缴获的这一步没有做法");
                }
            }





            internal static bool Supplies(RoomVisit rest)
            {
                Close();
                From = rest;
                var items = new List<GameItem>();
                Guns.Clear();
                ProbeLog.Try("生成休整房的补给", () =>
                {
                    List<string> ids = Loots.Loose(LootSource.Rest, null, _rng).ConvertAll(x => x.Id);
                    foreach (string want in ids)
                    {
                        GameItem it = GameBridge.SpawnById(want);
                        if (it == null) { ProbeLog.Line("!! [补给] " + want + " 生成不了"); continue; }
                        items.Add(it);
                    }
                    ProbeLog.Line("[补给] 休整房 #" + rest.Id + "：" + string.Join("、", ids.ToArray()));
                });
                return Show("nightrun.run.rest_supply_title", items, null, true);
            }


            private static void TakeHeld(List<GameItem> items)
            {
                foreach (GameItem it in _barterHeld) if (it != null) { items.Add(it); ProbeLog.Line("[今晚] 换来的 " + it.identifier + " 地面放不下，放进缴获窗口"); }
                _barterHeld.Clear();
            }


            internal static void Held(RoomVisit from)
            {
                if (_barterHeld.Count == 0) return;
                var items = new List<GameItem>();
                TakeHeld(items);
                if (CaptureWindow.IsOpen) { CaptureWindow.Add(items); return; }
                From = from;
                Guns.Clear();
                Show("nightrun.run.capture_title", items, null, false);
            }

            private static bool Show(string titleKey, List<GameItem> items, GameItem prize, bool supplies)
            {
                Rest = supplies;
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
                        (left, revealed) => { ProbeLog.Try("缴获窗口关上", () => OnCaptureClosed(left, revealed)); if (!Quiet) GateExitAfterCapture(); }, prize);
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






            internal static string Close()
            {
                GateAfter = -1;
                if (!CaptureWindow.IsOpen) return null;
                Quiet = true;
                Line = null;
                try { ProbeLog.Try("关缴获窗口", CaptureWindow.Close); }
                finally { Quiet = false; }
                string line = Line;
                Line = null;
                return line;
            }


            internal static int DroppedFound;





            internal static int CloseDropping()
            {
                GateAfter = -1;
                DroppedFound = 0;
                if (!CaptureWindow.IsOpen) return 0;
                int dropped = 0;
                Quiet = true;
                try { ProbeLog.Try("关缴获窗口（放弃）", () => CaptureWindow.CloseWith((left, revealed) => dropped = DropUntaken(left, revealed))); }
                finally { Quiet = false; Line = null; }
                return dropped;
            }

            private static int DropUntaken(List<GameItem> left, HashSet<GameItem> revealed)
            {
                var own = new List<GameItem>();
                var counted = new List<GameItem>();
                int dropped = 0;
                foreach (GameItem it in left)
                {
                    if (it == null) continue;
                    if (Own.Contains(it)) { own.Add(it); continue; }
                    if (Guns.ContainsKey(it)) GameBridge.ForgetCapturedGun(_carried, it);


                    bool first = !counted.Exists(c => _loot.SameGroup(c, it));
                    if (first && !_loot.Counted(it, true)) dropped++;
                    if (first && !_loot.Counted(it, false)) DroppedFound++;
                    counted.Add(it);
                    ProbeLog.Line("[缴获] 放弃并返回：没拿的 " + it.identifier + " ×" + Math.Max(1, it.unitCount) + " 算这一趟的货，一起丢掉");
                    GameItem y = it;
                    ProbeLog.Try("丢掉前取下后装的", () => LeaveAdded(y));
                    ProbeLog.Try("丢掉没拿的缴获", () => y.Destroy());
                }
                ProbeLog.Try("缴获窗口关上", () => OnCaptureClosed(own, revealed));
                return dropped;
            }





            private static void LeaveAdded(GameItem it) { TripEnd.LeaveAdded(it, "缴获"); }


            internal static void Forget() { From = null; }


            internal static void ThenLeave(int gate)
            {
                GateAfter = gate;
                GateRoute = _route;
            }

            private static void GateExitAfterCapture()
            {
                int j = GateAfter;
                Route route = GateRoute;
                GateAfter = -1;
                GateRoute = null;
                if (j < 0 || route == null || route != _route) return;

                ModHelper.Delay(NightRunMod.Id, 0.05f, () =>
                {
                    if (!Active || _route != route || _battle != null || AmbushBusy || CaptureWindow.IsOpen) return;
                    if (RouteNet.HereRoom(_route) != _route.Exits[j].Room || !_route.Exits[j].Passed) return;
                    ProbeLog.Line("[闸门] 缴获窗口关上，从出口 " + j + " 撤");
                    ProbeLog.Try("闸门出口撤离", () => ExitAfterRoll(j));
                    RoomMark("关缴获窗口", "接着撤");
                    ProbeLog.Flush();
                });
            }

            private static void OnCaptureReveal(GameItem item)
            {
                GunDrop d;
                if (item != null && Guns.TryGetValue(item, out d)) GameBridge.RegisterCapturedGun(_carried, item, d, Cfg);
            }

            private static void OnCaptureTaken(GameItem item)
            {
                if (item == null) return;
                AddCapturedLoot(item);
                BookIn(new List<GameItem> { item }, BookRules.CaptureTaken);
                RedrawRouteForCapture();
            }

#if !NR_RELEASE

            internal static int DevRedraws;
            internal static bool DevShow(List<GameItem> items) { return Show("nightrun.run.capture_title", items, null, false); }
#endif


            private static void AddCapturedLoot(GameItem item)
            {
                if (!Own.Contains(item) && !_loot.Has(item)) _loot.Take(item);
            }





            internal static void RedrawRouteForCapture()
            {
                RouteView.RedrawNextFrame("缴获后重画路线图", CanRedrawRoute, DrawRouteForCapture);
            }

            private static bool CanRedrawRoute() { return !Quiet && Active && _route != null && _battle == null && RouteView.IsOpen; }


            private static void DrawRouteForCapture()
            {
                if (!CanRedrawRoute()) return;
#if !NR_RELEASE
                DevRedraws++;
#endif
                ShowRoute();
            }


            private static void OnCaptureReturned(GameItem item)
            {
                if (item == null) return;
                _loot.Forget(item);
                ProbeLog.Try("撤销缴获的登记", () => BookOut(item, BookRules.CaptureBack));
                RedrawRouteForCapture();
            }





            private static void OnCaptureClosed(List<GameItem> left, HashSet<GameItem> revealed)
            {
                RoomBegin("关缴获窗口", OldNode, "没拿 " + left.Count + (Quiet ? "|代码关的" : "|点关闭"));
                int grounded = 0, lost = 0;
                var tooBig = new List<string>();
                foreach (GameItem it in left)
                {
                    GunDrop d;
                    bool isGun = Guns.TryGetValue(it, out d);


                    if (GameBridge.TooBigForGround(it))
                    {
                        tooBig.Add(it.name);
                        if (isGun) GameBridge.ForgetCapturedGun(_carried, it);
                        GameItem x = it;
                        if (!Own.Contains(x)) ProbeLog.Try("留下前取下后装的", () => LeaveAdded(x));
                        if (!RoomGround.KeepBig(it, isGun, d, From)) ProbeLog.Try("销毁拿不出缴获窗口的", () => x.Destroy());
                        continue;
                    }
                    bool whole;
                    int full = Math.Max(1, it.unitCount);
                    int placed = GameBridge.CaptureToGround(it, x => { if (!Own.Contains(x)) LeaveAdded(x); }, out whole);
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
                        BookIn(new List<GameItem> { it }, BookRules.CaptureLeft);
                    }
                    else _carried.Book.EnterUnits(it, placed, BookRules.CaptureMerged);
                    ProbeLog.Line("[缴获] " + it.identifier + " ×" + placed + " 放到地面" + (revealed.Contains(it) ? "" : "（没等揭晓）"));
                }
                RoomMark("关缴获窗口", "放到地面");
                Guns.Clear();
                Own.Clear();
                DevCaptureGrounded = grounded;
                DevCaptureLost = lost;
                DevCaptureTooBig = tooBig.Count;
                RoomMark("关缴获窗口", "清账");
                if (grounded == 0 && lost == 0 && tooBig.Count == 0) { RoomMark("关缴获窗口", "不写提示"); return; }

                string line = grounded == 0 && lost == 0 ? ""
                    : lost == 0 ? Loc.T(Rest ? "nightrun.run.rest_supply_grounded" : "nightrun.run.capture_grounded")
                    : grounded > 0 ? Loc.T(Rest ? "nightrun.run.rest_supply_ground_full_some" : "nightrun.run.capture_ground_full_some")
                    : Loc.T(Rest ? "nightrun.run.rest_supply_ground_full" : "nightrun.run.capture_ground_full");

                if (tooBig.Count > 0) line = (line == "" ? "" : line.EndsWith(".") ? line + " " : line) + Loc.T("nightrun.run.capture_too_big", string.Join(Loc.T("nightrun.run.capture_too_big_sep"), tooBig.ToArray()));
                if (Quiet) { Line = line; RoomMark("关缴获窗口", "交出提示"); return; }

                _note = line;
                RoomMark("关缴获窗口", "写提示");
                DrawRouteForCapture();
            }
        }
    }
}
