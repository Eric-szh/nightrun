#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static long _bfStart, _bfGun, _bfFit;
        private static Battle _bfBattle;
        private static int _bfRedraws;

        private static long BfPrice(GameItem x) { return x == null ? 0 : x.GetCurrentValue(false, false, false, false, 0); }

        private static void BfDo(string slug, string name, Action act) { FtCheck("bf-" + slug, name, TillQuiet, act); }


        private static void BfStolen(string when, long want)
        {
            RunSession.DevLooseTick();
            FtNeed(Math.Abs(RunSession.DevStolenValue - want) <= 1, when + "，盗窃该是 " + want + "，现在 " + RunSession.DevStolenValue);
        }

        private static void AddBoxFitSteps()
        {
            KeepAfterLeave = true;
            _room = "boxfit";
            MCheck("bf-list", "记下店里原有的", () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                return "对";
            });
            BfDo("kit", "清空身上，背一只大背包", () =>
            {
                if (!BkEmpty("boxfit")) return;
                FtE.selectedBackpack = FtOwn("背包", "backpack_large", FtE.afterhourPocketSlotInvBackpack);
                RunSession.DevReloadCarried();
            });
            BfDo("go", "出发去拾荒客营地", () =>
            {
                FtGo(new FtTrip { Id = "boxfit", Stealth = true });
                if (RunSession.DevRoute == null) return;
                _bkPriv = Tonight.Order(RunSession.DevRoute).OrderBy(n => n.Core ? 1 : 0).FirstOrDefault(n => n.Layout != null && n.Layout.Private);
                FtNeed(_bkPriv != null, "没有私人的房");
            });
            BfDo("enter", "进私人的房", () => FtEnter(_bkPriv));
            BfDo("box", "搜箱子", () => BkOpenBox(new BoxItem { Id = "handmade_pistol", Units = 1 }));
            FtWait("bf-wait", TillBox);
            BfDo("shown", "箱里的枪装上消音器，当作本来就装着", () =>
            {
                BkNameIn(LootWindow.DevItems(), "handmade_pistol", "箱里的枪");
                string why;
                if (!GameBridge.DevFitMod(Ft("箱里的枪"), "silencer", out why)) { _ftBad.Add("消音器装不上：" + why); return; }
                _ft["消音器"] = GameBridge.SelfAndKids(Ft("箱里的枪"), "boxfit").FirstOrDefault(x => x.identifier == "silencer");
                RunSession.DevCameWith(Ft("消音器"), Ft("箱里的枪"));
                _bfFit = BfPrice(Ft("消音器"));
                _bfStart = RunSession.DevStolenValue;
                FtNeed(_bfFit > 1, "消音器不值钱，查不出来");
            });
            BfDo("take", "拿枪", () => BkPut("箱里的枪", BkBag));
            BfDo("strip", "拆下消音器放背包", () =>
            {
                _bfGun = RunSession.DevStolenValue - _bfStart - _bfFit;
                FtNeed(_bfGun > 0, "拿了枪，盗窃没涨够：" + _bfStart + " → " + RunSession.DevStolenValue + "，消音器值 " + _bfFit);
                FtInto("消音器", BkBag);
                BfStolen("枪和消音器都在身上", _bfStart + _bfGun + _bfFit);
            });
            BfDo("empty-back", "空枪放回箱子", () => { BkPut("箱里的枪", BkBox); BfStolen("留着消音器、只还空枪", _bfStart + _bfFit); });
            BfDo("fit-back", "消音器单独放回箱子", () => { FtInto("消音器", BkBox); BfStolen("枪和消音器都还了", _bfStart); });
            BfDo("fit-again", "再拿消音器", () => FtInto("消音器", BkBag));
            BfDo("fit-first", "看又算上了，再把消音器放回箱子、拿枪", () =>
            {
                BfStolen("只拿着消音器", _bfStart + _bfFit);
                FtInto("消音器", BkBox);
                BkPut("箱里的枪", BkBag);
            });
            BfDo("gun-only", "看只算枪，把消音器也拿来装回枪上", () =>
            {
                BfStolen("只拿着空枪", _bfStart + _bfGun);
                FtInto("消音器", Ft("箱里的枪"));
            });
            BfDo("whole-back", "装着消音器的枪整把放回", () =>
            {
                BfStolen("枪连消音器在身上", _bfStart + _bfGun + _bfFit);
                BkPut("箱里的枪", BkBox);
                BfStolen("整把放回", _bfStart);
            });
            BfDo("reopen", "关箱再开", () => { BkReopenBox(); BfStolen("什么都没拿、关箱再开", _bfStart); });
            BfDo("pull", "不拿枪，直接从箱子里的枪上拆走消音器", () => FtInto("消音器", BkBag));
            BfDo("pull-back", "看算上了，再装回箱子里的枪上", () =>
            {
                BfStolen("从箱子里的枪上拆走消音器", _bfStart + _bfFit);
                FtInto("消音器", Ft("箱里的枪"));
                BfStolen("装回箱子里的枪上", _bfStart);
            });
            BfDo("gone", "再拿枪", () => BkPut("箱里的枪", BkBag));
            BfDo("gone2", "拆下消音器销毁，还空枪", () =>
            {
                BfStolen("拿了整把枪", _bfStart + _bfGun + _bfFit);
                FtInto("消音器", BkBag);
                Ft("消音器").Destroy();
                BkPut("箱里的枪", BkBox);
                BfStolen("消音器用掉了、还空枪", _bfStart + _bfFit);
            });
            BfDo("close", "关箱子", () => { LootWindow.Close(); BfStolen("关上箱子", _bfStart + _bfFit); });
            BfDo("lag", "身边放几只装满的物资箱，量半秒一次的补登", BfLag);
            BfDo("open2", "再搜一只箱子，量战斗里拿枪（看板 1246）", () => BkOpenBox(new BoxItem { Id = "handmade_pistol", Units = 1 }));
            FtWait("bf-wait2", TillBox);
            BfDo("box-take", "从箱子拿枪：原版放进去、长夜结算分开计", BfBoxTake);
            BfDo("leave", "做完，离开", () => { _bfBattle = RunSession.Current; FtDone(); FtLeaveRoom(); RunSession.DevCloseCapture(); });
            BfDo("route", "路线图上量保养块和整张重画（看板 1246）", BfRoute);

            BfDo("map-same", "什么都没变时重画：地图还是上次那块，和从头画的一样", () => { RouteMap.DevNoVerify = true; BfMapKept("什么都没变", null, null); });
            BfDo("map-done", "一间房做完了：新地图", () => { RouteNode n = BfFirstNode(); BfMapKept("房间做完", () => n.Done = !n.Done, () => n.Done = !n.Done); });
            BfDo("map-tip", "开着说明框：新地图", () => BfMapKept("开着说明框", () => RouteMap.DevOpenTip(), null));
            BfDo("map-absent", "一间房这趟没有了：新地图", () => { RouteNode n = BfFirstNode(); BfMapKept("房间没了", () => n.Absent = true, () => n.Absent = false); });
            BfDo("map-alarm", "警报拉响：新地图", () => BfMapKept("警报拉响", () => RunSession.DevRoute.AlarmRaised = true, () => RunSession.DevRoute.AlarmRaised = false));
            BfDo("map-elite", "房间有了精锐：新地图", () => { RouteNode n = BfFirstNode(); BfMapKept("有精锐", () => n.EliteAffixes = new[] { "" }, () => n.EliteAffixes = null); });
            BfDo("map-goods", "带上扫描仪：新地图", () => BfMapKept("扫描仪", () => RouteMap.DevForceGoods = true, () => RouteMap.DevForceGoods = false));
            BfDo("map-scale", "放不下、能拖能缩放：新地图", () => BfMapKept("比例", () => RouteMap.DevForceScale = 2.4f, () => RouteMap.DevForceScale = 0f));
            BfDo("map-zoom", "滚轮缩放：新地图", () => BfMapZoom());
            BfDo("map-reopen", "关窗口再开：新地图", () => BfMapKept("关了再开", () => RouteView.Close(), null));
            BfDo("map-time", "隔帧量重画", () => { });
            for (int k = 0; k < 7; k++) BfDo("map-time" + k, "量重画第 " + k + " 次", () => _bfTimes.Add(BfOnce(RunSession.DevRedrawRoute)));
            BfDo("map-timesum", "重画耗时", () => ProbeLog.Line("[boxfit] 量 地图没变时整张重画（隔帧 7 次取中间）" + Ms(_bfTimes.OrderBy(x => x).ElementAt(3))));

            BfDo("op-hold", "左手拿一把手枪", () => { FtOwn("量手枪", "handmade_pistol", null); BfHand(0, "量手枪"); });
            BfDo("op-swap", "装备格对拖：左手 → 右手", () => { _bfShows = RouteView.DevShows; BfHand(1, "量手枪"); });
            BfDo("op-swap-look", "对拖只画一次", () => BfShowsOnce("装备格对拖"));
            BfDo("op-trash", "右手 → 销毁格", () => { _bfShows = RouteView.DevShows; string why; FtNeed(TrashWindow.DevPut(Ft("量手枪"), out why), "销毁格没收：" + why); });
            BfDo("op-trash-look", "丢销毁格只画一次", () => BfShowsOnce("丢销毁格"));
            BfDo("op-can", "辅助格放一罐能量饮料", () => { _bfNeeds = RunSession.DevSetNeeds(new Needs { Fed = 400, Water = 400 }); GameItem c = FtOwn("量饮料", RunSession.EnergyDrinkId, null); BfHand(4, "量饮料"); });
            BfDo("op-drink", "双击喝掉", () => { _bfShows = RouteView.DevShows; GameItem c = Ft("量饮料"); FtNeed(c != null && c.onActivateSlotItemFunc != null, "饮料没接上双击"); if (c != null && c.onActivateSlotItemFunc != null) c.onActivateSlotItemFunc(c, null, null); });
            BfDo("op-drink-look", "用掉最后一份只画一次", () => { BfShowsOnce("用掉最后一份"); RunSession.DevSetNeeds(_bfNeeds); });
            BfDo("op-wheel", "滚轮一口气滚十下", () => BfWheel());
            BfDo("op-wheel-look", "连滚十下只画一次", () => { BfShowsOnce("连滚十下"); RouteMap.DevForceScale = 0f; RunSession.DevRedrawRoute(); RouteMap.DevNoVerify = false; });
            BfDo("cap", "手上拿一把脏枪，开一个有子弹、零件、手枪的缴获窗口", BfCapOpen);
            FtWait("bf-cap-wait", TillCapture);
            BfDo("cap-one", "缴获拿一把枪：原版放进去、长夜结算分开计", BfCapOne);
            BfDo("cap-one-look", "看拿走后只重画一次、整张和重画一遍的一样", () => BfCapLook("拿走一把枪后"));
            BfDo("cap-return", "把枪放回缴获窗口", BfCapReturn);
            BfDo("cap-return-look", "看放回后只重画一次、整张一样", () => BfCapLook("放回一把枪后"));
            BfDo("cap-all", "缴获全部转移", BfCapAll);
            BfDo("cap-all-look", "看全部转移只重画一次、整张一样", () => BfCapLook("全部转移后"));
            BfDo("cap-back", "放回、马上又拿、又放回", BfCapBack);
            BfDo("cap-back-look", "看只重画一次、整张一样", () => BfCapLook("放回、拿走、放回后"));
            BfDo("cap-fight", "拿走的同一帧进房间开打", BfCapFight);
            BfDo("cap-fight-look", "看没把路线图画回来", BfCapFightLook);
            FtPress("bf", Loc.T("nightrun.run.leave_abandon"));
            FtBack("bf");
            Pk("bf-settle", "等回店收完", () => true, TillLedger);
            FtCheck("bf-end", "收拾", TillCleaned, () =>
            {
                FtNeed(!RunSession.Active && EmporiumEntry.Instance != null, "没回到店里");
                FtClean();
                CurrentSuite = "boxfit";
                TargetBoard.DevTonight.Clear();
                TakePerks();
            });
        }

        private const double BfLagMax = 4;


        private static void BfLag()
        {
            double last = 0;
            int things = 0, boxes = 0;
            for (int n = 1; n <= 4; n++)
            {
                GameItem box = ModHelper.SpawnItem("sec_box");
                if (box == null) break;
                int put = 0;

                foreach (string id in new[] { "nuts_metal", "fanta_pill" })
                    for (int i = 0; i < (id == "nuts_metal" ? 4 : 60); i++, put++)
                    {
                        GameItem x = ModHelper.SpawnItem(id);
                        if (GraphUtils.TryAcceptAll(box, x, -1) > 0 || x.parentInventory == null) { if (x.unitCount > 0) x.Destroy(); break; }
                    }

                GraphUtils.TryAcceptAll(BkBag, box, -1);
                if (box.parentInventory == null && !GameBridge.DevToGround(box, _ft.Values.Where(x => x != null).ToArray())) { box.Destroy(); break; }
                _ft["量耗时的箱子" + n] = box;
                boxes = n;
                things += put + 1;
                RunSession.DevLooseNow();
                double hook = BfMs(GameBridge.HookCasings), count = BfMs(() => GameBridge.CountCasings()), all = BfMs(RunSession.DevLooseNow);
                last = BfMs(RunSession.DevLooseTick);
                ProbeLog.Line("[boxfit] 箱子 " + n + " 只、连里面 " + things + " 件：半秒一次的全套 " + last.ToString("0.00") + " 毫秒，其中补登加数工具 " + all.ToString("0.00")
                    + "（弹壳接双击 " + hook.ToString("0.00") + "、数弹壳 " + count.ToString("0.00") + "）");
            }
            FtNeed(boxes >= 3, "装满的箱子只摆下 " + boxes + " 只，量不出来");
            FtNeed(last < BfLagMax, "带着装满的箱子，半秒一次的补登花了 " + last.ToString("0.0") + " 毫秒，该在 " + BfLagMax + " 毫秒以内");
        }

        private static string Ms(double v) { return v.ToString("0.00") + " 毫秒"; }

        private static double BfOnce(Action act) { Stopwatch w = Stopwatch.StartNew(); act(); return w.Elapsed.TotalMilliseconds; }


        private static bool BfPlace(GameItem x)
        {
            GameInventory was = x.parentInventory;
            GraphUtils.TryAcceptAll(BkBag, x, -1);
            if (x.parentInventory == null || x.parentInventory == was)
                GameBridge.DevToGround(x, _ft.Values.Where(v => v != null).ToArray());
            return x.parentInventory != null && x.parentInventory != was;
        }


        private static int BfThings() { return DevConsole.CarriedItems().Count; }

        private static int _bfShows;
        private static Needs _bfNeeds;
        private static readonly List<double> _bfTimes = new List<double>();

        private static RouteNode BfFirstNode() { return RunSession.DevRoute.Nodes.First(n => !n.Done && !n.Absent); }

        private static int BfMapId()
        {
            Transform w = RouteView.DevWindow, m = w != null ? w.Find("routemap") : null;
            return m != null ? m.gameObject.GetInstanceID() : 0;
        }


        private static void BfMapKept(string when, Action change, Action undo)
        {
            RunSession.DevRedrawRoute();
            int before = BfMapId();
            FtNeed(before != 0, when + "：没找到地图");
            if (change != null) change();
            RunSession.DevRedrawRoute();
            int after = BfMapId();
            FtNeed(change == null ? after == before : after != before, when + (change == null ? "，地图又从头画了一遍" : "，地图没重画，还是旧的那块"));
            BfSameAsFresh(when);
            if (undo != null) { undo(); RunSession.DevRedrawRoute(); BfSameAsFresh(when + "再改回来"); }
        }

        private static void BfSameAsFresh(string when)
        {
            List<string> now = BfDump();
            RouteView.DevForget();
            RunSession.DevRedrawRoute();
            List<string> fresh = BfDump();
            for (int i = 0; i < Math.Max(now.Count, fresh.Count); i++)
            {
                string a = i < now.Count ? now[i] : "（没有）", b = i < fresh.Count ? fresh[i] : "（没有）";
                if (a != b) { FtNeed(false, when + "：路线图第 " + i + " 行不一样：画着 " + a + "，从头画是 " + b); return; }
            }
        }

        private static void BfMapZoom()
        {
            RouteMap.DevForceScale = 2.4f;
            RunSession.DevRedrawRoute();
            int before = BfMapId();
            FtNeed(RouteMap.ZoomAt(new Vector2(448f, 300f), 1f), "比例没变");
            FtNeed(BfMapId() != before, "缩放后地图没重画");
            BfSameAsFresh("缩放后");
            RouteMap.DevForceScale = 0f;
            RunSession.DevRedrawRoute();
            BfSameAsFresh("缩放改回来");
        }

        private static void BfHand(int slot, string key)
        {
            string why;
            FtNeed(GearWindow.DevPut(slot, Ft(key), out why), key + " 放不进第 " + slot + " 格：" + why);
        }

        private static void BfShowsOnce(string what)
        {
            int n = RouteView.DevShows - _bfShows;
            ProbeLog.Line("[boxfit] " + what + "：路线图画了 " + n + " 次");
            FtNeed(n == 1, what + "，路线图画了 " + n + " 次，该是一次");
        }

        private static void BfWheel()
        {
            RouteMap.DevForceScale = 2.4f;
            RunSession.DevRedrawRoute();
            Transform w = RouteView.DevWindow, m = w != null ? w.Find("routemap") : null;
            RoutePanner p = m != null ? m.GetComponent<RoutePanner>() : null;
            FtNeed(p != null, "地图不能缩放");
            if (p == null) return;
            var e = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            Canvas c = m.GetComponentInParent<Canvas>();
            e.position = RectTransformUtility.WorldToScreenPoint(c.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.rootCanvas.worldCamera, m.position);
            e.scrollDelta = new Vector2(0f, 0.3f);
            _bfShows = RouteView.DevShows;
            for (int i = 0; i < 10; i++) p.OnScroll(e);
        }

        private static void BfBoxTake()
        {
            BkNameIn(LootWindow.DevItems(), "handmade_pistol", "量的枪");
            GameItem gun = Ft("量的枪");
            if (gun == null) return;
            var vanilla = new List<double>();
            var ours = new List<double>();
            for (int i = 0; i < 5; i++)
            {
                vanilla.Add(BfOnce(() => BfPlace(gun)));
                FtNeed(gun.parentInventory != null && gun.parentInventory != (GameInventory)LootWindow.DevGrid, "枪拿不出箱子");
                ours.Add(BfOnce(() => LootWindow.SettleNow(gun)));
                if (i < 4) { GraphUtils.TryAcceptAll(LootWindow.DevGrid, gun, -1); LootWindow.SettleNow(gun); }
            }
            ProbeLog.Line("[boxfit] 量 战斗里从箱子拿一把枪（带出门的 " + BfThings() + " 件）：原版放进去 " + Ms(vanilla.OrderBy(x => x).ElementAt(2))
                + "，长夜结算 " + Ms(ours.OrderBy(x => x).ElementAt(2)));
            LootWindow.Close();
        }


        private static void BfRoute()
        {
            FtNeed(RunSession.DevRoute != null, "不在路线图上");
            var on = new List<GameItem>();
            var off = new List<GameItem>();
            foreach (int boxes in new[] { 4, 2 })
            {
                if (boxes == 2)
                    for (int n = 3; n <= 4; n++) { GameItem b = Ft("量耗时的箱子" + n); if (b != null) b.Destroy(); }
                ProbeLog.Line("[boxfit] 量 带出门的 " + BfThings() + " 件：" + RunSession.DevCareMeasure());
                foreach (int g in new[] { 5, 10, 20 })
                {
                    if (boxes == 4)
                        while (on.Count + off.Count < g)
                        {
                            GameItem x = ModHelper.SpawnItem("handmade_pistol");
                            if (x == null) break;
                            RunSession.DevRegisterGun(x);
                            if (on.Count <= off.Count) GraphUtils.TryAcceptAll(BkBag, x, -1);
                            (x.parentInventory != null ? on : off).Add(x);
                            _ft["量的登记枪" + (on.Count + off.Count)] = x;
                        }
                    else if (g != 20) continue;
                    ProbeLog.Line("[boxfit] 量 带出门的 " + BfThings() + " 件，新登记 " + (on.Count + off.Count) + " 把（身上 " + on.Count + "）：" + RunSession.DevCareMeasure());
                }
            }
        }

        private static void BfCapOpen()
        {

            GameItem held = ModHelper.SpawnItem("handmade_pistol");
            RunSession.DevRegisterGun(held);
            _ft["量的手上枪"] = held;
            FtGear("量的手上枪", 0);
            string shown;
            RunSession.DevSetCare(300, out shown);

            var items = new List<GameItem>();
            foreach (string id in new[] { "handmade_pistol", "bandage_item", "bandage_item", "small_pistol_ammo", "small_pistol_ammo", "gun_part" })
            {
                GameItem x = ModHelper.SpawnItem(id);
                if (x != null) items.Add(x); else _ftBad.Add(id + " 生成不了");
            }
            _ft["缴获量的枪"] = items.Count > 0 ? items[0] : null;
            FtNeed(RunSession.DevShowCapture(items), "缴获窗口没开出来");
        }

        private static void BfCapOne()
        {
            GameItem gun = Ft("缴获量的枪");
            if (gun == null) return;
            RunSession.DevRegisterGun(gun);
            int before = _bfRedraws = RunSession.DevRouteRedraws;
            double vanilla = BfOnce(() => BfPlace(gun));
            FtNeed(gun.parentInventory != null && gun.parentInventory != (GameInventory)CaptureWindow.DevGrid, "枪拿不出缴获窗口");
            double ours = BfOnce(() => CaptureWindow.SettleNow(gun));
            ProbeLog.Line("[boxfit] 量 缴获拿一把枪（带出门的 " + BfThings() + " 件）：原版放进去 " + Ms(vanilla) + "，长夜结算 " + Ms(ours)
                + "，这一下里重画了 " + (RunSession.DevRouteRedraws - before) + " 次");
        }

        private static void BfCapAll()
        {
            _bfRedraws = RunSession.DevRouteRedraws;
            int had = CaptureWindow.DevItems().Count;
            double ms = BfOnce(CaptureWindow.TakeAllNow);
            ProbeLog.Line("[boxfit] 量 缴获全部转移 " + had + " 件（剩 " + CaptureWindow.DevItems().Count + "）：" + Ms(ms)
                + "，当场重画 " + (RunSession.DevRouteRedraws - _bfRedraws) + " 次");
        }

        private static void BfCapReturn()
        {
            if (Ft("缴获量的枪") == null || !CaptureWindow.IsOpen) { _ftBad.Add("缴获窗口或枪没有"); return; }
            _bfRedraws = RunSession.DevRouteRedraws;
            BkPut("缴获量的枪", CaptureWindow.DevGrid);
        }


        private static void BfCapLook(string when)
        {
            int n = RunSession.DevRouteRedraws - _bfRedraws;
            _bfRedraws = RunSession.DevRouteRedraws;
            FtNeed(n == 1, when + "，路线图重画了 " + n + " 次，该是一次");
            List<string> now = BfDump();
            RouteView.DevForget();
            RunSession.DevRedrawRoute();
            List<string> fresh = BfDump();
            ProbeLog.Line("[boxfit] " + when + "整张记了 " + now.Count + " 行，重画一遍 " + fresh.Count + " 行；" + string.Join("；", RunSession.DevCareShown.ToArray())
                + "；左手 " + RouteView.DevHandBlockText(0).Replace("\n", " / "));
            for (int i = 0; i < Math.Max(now.Count, fresh.Count); i++)
            {
                string a = i < now.Count ? now[i] : "（没有）", b = i < fresh.Count ? fresh[i] : "（没有）";
                if (a != b) { FtNeed(false, when + "路线图第 " + i + " 行不一样：画着 " + a + "，重画一遍是 " + b); return; }
            }
        }


        private static List<string> BfDump()
        {
            var lines = new List<string>();
            Transform left = RouteView.DevWindow;
            if (left == null) { _ftBad.Add("路线图没开着"); return lines; }
            BfWalk(left.parent, "", lines);
            return lines;
        }

        private static void BfWalk(Transform t, string path, List<string> into)
        {
            var r = (RectTransform)t;
            string line = path + "/" + t.name + (t.gameObject.activeSelf ? "" : " 藏着") + " 位置 " + r.anchoredPosition.ToString("F1") + " 大小 " + r.sizeDelta.ToString("F1") + " 缩放 " + r.localScale.ToString("F2");
            TMPro.TextMeshProUGUI text = t.GetComponent<TMPro.TextMeshProUGUI>();
            if (text != null) line += " 字 " + text.text + " 色 " + text.color + " 号 " + text.fontSize;
            UnityEngine.UI.Image img = t.GetComponent<UnityEngine.UI.Image>();
            if (img != null) line += " 底 " + img.color + " 图 " + (img.sprite != null ? img.sprite.name : "无") + (img.enabled ? "" : " 关着");
            UiButton b = t.GetComponent<UiButton>();
            if (b != null) line += " 按钮 " + (b.Usable ? "能点" : "灰") + (b.Primary ? " 选中" : "");
            into.Add(line);
            for (int i = 0, n = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);


                if (!c.name.StartsWith("TMP UI SubObject", StringComparison.Ordinal) && !c.name.StartsWith("dot_pulse", StringComparison.Ordinal) && !BfMoves(c.name)) BfWalk(c, path + "/" + n++, into);
            }
        }


        private static bool BfMoves(string name) { return name.StartsWith("entry_blink", StringComparison.Ordinal) || name == "nightrun_dot_red" || name == "map_tip"; }


        internal static List<string> DevDumpMap(Transform map)
        {
            var lines = new List<string>();
            BfWalk(map, "", lines);
            return lines;
        }


        internal static void DevSameMap(List<string> kept, Transform drawn)
        {
            List<string> fresh = DevDumpMap(drawn);
            for (int i = 0; i < Math.Max(kept.Count, fresh.Count); i++)
            {
                string a = i < kept.Count ? kept[i] : "（没有）", b = i < fresh.Count ? fresh[i] : "（没有）";
                if (a != b) { ProbeLog.Line("!! 路线图地图该重画却要沿用旧的：第 " + i + " 行旧的是 " + a + "，从头画是 " + b); return; }
            }
        }

        private static void BfCapBack()
        {
            GameItem gun = Ft("缴获量的枪");
            if (gun == null || !CaptureWindow.IsOpen) { _ftBad.Add("缴获窗口或枪没有"); return; }
            _bfRedraws = RunSession.DevRouteRedraws;
            BkPut("缴获量的枪", CaptureWindow.DevGrid);
            FtNeed(BfPlace(gun), "放回后拿不出来");
            CaptureWindow.SettleNow(gun);
            BkPut("缴获量的枪", CaptureWindow.DevGrid);
        }

        private static void BfCapFight()
        {
            GameItem gun = Ft("缴获量的枪");
            if (gun == null || !CaptureWindow.IsOpen) { _ftBad.Add("缴获窗口或枪没有"); return; }
            RouteNode room = Tonight.Order(RunSession.DevRoute).FirstOrDefault(x => !x.Done && x.Layout != null);
            if (room == null) { _ftBad.Add("没有还没进过的房"); return; }
            _bfRedraws = RunSession.DevRouteRedraws;
            FtNeed(BfPlace(gun), "枪拿不出缴获窗口");
            CaptureWindow.SettleNow(gun);
            FtEnter(room);
        }

        private static void BfCapFightLook()
        {
            FtNeed(RunSession.Current != null, "没开打");
            FtNeed(!RouteView.IsOpen && RunSession.DevRouteRedraws == _bfRedraws, "开打后路线图又画出来了");
            FtDone();
            FtLeaveRoom();
            RunSession.DevCloseCapture();
        }


        internal static double BfMs(Action act)
        {
            var l = new List<double>();
            for (int i = 0; i < 5; i++) { Stopwatch w = Stopwatch.StartNew(); act(); l.Add(w.Elapsed.TotalMilliseconds); }
            return l.OrderBy(x => x).ElementAt(2);
        }
    }


    internal static partial class RunSession
    {

        internal static Needs DevSetNeeds(Needs n) { Needs was = _state.Needs; _state.Needs = n; return was; }
        internal static void DevRegisterGun(GameItem x) { GameBridge.RegisterCapturedGun(_carried, x, default(GunDrop), Cfg); }

        internal static string DevCareMeasure()
        {
            int all = _carried.Options.Count(o => o != null && o.IsGun), shown = OnBodyGuns(CarriedGuns()).Count;
            double list = DevInspect.BfMs(() => OnBodyGuns(CarriedGuns()));
            double state = DevInspect.BfMs(() => CareState(CarriedGuns(), true, "路线图"));
            double redraw = DevInspect.BfMs(ShowRoute);
            return "登记的枪 " + all + " 把、列出 " + shown + " 把；列枪 " + list.ToString("0.00") + "，半秒查一次 " + state.ToString("0.00") + "，整张重画 " + redraw.ToString("0.00") + " 毫秒";
        }
    }
}
#endif
