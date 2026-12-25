#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private enum FtWay { Extract, Exit, Abandon, AbandonAtOnce, Down, Shed, Direct, Dose, Skip, MenuRoute, MenuSummary, Gate, MenuRoom }

        private sealed class FtTrip
        {
            public string Id;
            public bool KitB;
            public FtWay Way;
            public bool Insured, Full, Capture, Cancel, Stealth;
            public bool Last;
            public bool Fight;
            public string Perk;
            public string Plot, At;
            public string[] Refuse;
            public string ThrowAt;
            public string DropAt, DropKey;
            public string[] Fail;
            public bool FailFromGo;
            public string FailKey;
            public bool NoWindow { get { return Fail != null && (Fail.Contains("只有按钮的窗口") || Fail.Count(f => f == "窗口画到一半") > 1); } }
            public string Site { get { return At ?? (Stealth ? Sites.ScavId : Capture ? Sites.DenId : Sites.RatId); } }
            public bool InRoom { get { return Way == FtWay.Down || Way == FtWay.Shed || Way == FtWay.MenuRoom; } }
            public bool Rooms { get { return Way != FtWay.AbandonAtOnce && Way != FtWay.Skip; } }
        }

        private static readonly SortedDictionary<string, GameItem> _ft = new SortedDictionary<string, GameItem>(StringComparer.Ordinal);
        private static readonly List<string> _ftBad = new List<string>();
        private static readonly HashSet<GameItem> _ftShop = new HashSet<GameItem>();
        private static readonly Dictionary<string, int> _ftBefore = new Dictionary<string, int>();
        private static FtTrip _ftTrip;
        private static int _ftRows, _ftBox = -1;
        private static RouteNode _ftA, _ftB, _ftC;
        private static GameSlotInventory _ftExtra, _ftExtra2, _ftExtra3;

        private const string FtRat = Sites.RatId, FtDen = Sites.DenId, FtScav = Sites.ScavId;
        private static bool _ftSatchel, _ftKids;



        private static readonly string[] FtGroups = { "fatea", "fateb", "fatex", "fatemenu", "fater", "endsteps", "endsteps-fail", "endsteps-keep" };





        private static List<FtTrip> FtPick(string ids)
        {
            var all = FtGroups.SelectMany(FtTrips).ToList();
            var t = new List<FtTrip>();
            foreach (string id in ids.Split('+'))
            {
                FtTrip x = all.FirstOrDefault(y => y.Id == id);
                if (x != null) t.Add(x);
                else MCheck("ft-pick", "只走几趟：" + id, () => "不对：没有 " + id + " 这一趟，有的是 " + string.Join(",", all.Select(y => y.Id).ToArray()));
            }
            return t;
        }

        private static void AddFateSteps(string suite)
        {
            KeepAfterLeave = true;
            _room = "fate";
            var t = suite.StartsWith("fate-") ? FtPick(suite.Substring(5)) : FtTrips(suite);
            AddFateRun(suite, t);
        }

        private static List<FtTrip> FtTrips(string suite)
        {
            var t = new List<FtTrip>();
            switch (suite)
            {
                case "fatea":
                    t.Add(new FtTrip { Id = "a-ext", Way = FtWay.Extract });
                    t.Add(new FtTrip { Id = "a-ext-ins", Way = FtWay.Extract, Insured = true, Fight = true });
                    t.Add(new FtTrip { Id = "a-exit", Way = FtWay.Exit });
                    t.Add(new FtTrip { Id = "a-abandon", Way = FtWay.Abandon });
                    t.Add(new FtTrip { Id = "a-abandon-ins", Way = FtWay.Abandon, Insured = true });
                    t.Add(new FtTrip { Id = "a-abandon0", Way = FtWay.AbandonAtOnce });
                    t.Add(new FtTrip { Id = "a-down", Way = FtWay.Down });
                    t.Add(new FtTrip { Id = "a-down-ins", Way = FtWay.Down, Insured = true, Fight = true });
                    t.Add(new FtTrip { Id = "a-shed", Way = FtWay.Shed, Perk = Perks.Shed });
                    t.Add(new FtTrip { Id = "a-direct", Way = FtWay.Direct });
                    break;
                case "fateb":
                    t.Add(new FtTrip { Id = "b-ext", KitB = true, Way = FtWay.Extract });
                    t.Add(new FtTrip { Id = "b-ext-ins", KitB = true, Way = FtWay.Extract, Insured = true });
                    t.Add(new FtTrip { Id = "b-abandon", KitB = true, Way = FtWay.Abandon });
                    t.Add(new FtTrip { Id = "b-abandon-ins", KitB = true, Way = FtWay.Abandon, Insured = true });
                    t.Add(new FtTrip { Id = "b-down", KitB = true, Way = FtWay.Down });
                    t.Add(new FtTrip { Id = "b-down-ins", KitB = true, Way = FtWay.Down, Insured = true });
                    t.Add(new FtTrip { Id = "b-cut", KitB = true, Way = FtWay.Extract, Perk = Perks.Cut });
                    break;
                case "fatex":
                    t.Add(new FtTrip { Id = "x-full-ext", Way = FtWay.Extract, Full = true });
                    t.Add(new FtTrip { Id = "x-full-down", KitB = true, Way = FtWay.Down, Insured = true, Full = true });
                    t.Add(new FtTrip { Id = "x-cap-ext", Way = FtWay.Extract, Capture = true });
                    t.Add(new FtTrip { Id = "x-cap-abandon", Way = FtWay.Abandon, Capture = true });
                    t.Add(new FtTrip { Id = "x-dose", Way = FtWay.Dose, Insured = true, Capture = true });
                    t.Add(new FtTrip { Id = "x-cancel", Way = FtWay.Extract, Cancel = true });
                    t.Add(new FtTrip { Id = "x-stealth", Way = FtWay.Extract, Stealth = true });
                    t.Add(new FtTrip { Id = "x-skip", Way = FtWay.Skip });
                    break;
                case "fatemenu":
                    t.Add(new FtTrip { Id = "m-route", Way = FtWay.MenuRoute });
                    t.Add(new FtTrip { Id = "m-summary", Way = FtWay.MenuSummary });
                    break;
                case "fater":
                    t.Add(new FtTrip { Id = "r-next", Plot = "next", At = Sites.DenId, Way = FtWay.Extract });
                    t.Add(new FtTrip { Id = "r-hall-ext", Plot = "hall", At = Sites.RatId, Way = FtWay.Extract });
                    t.Add(new FtTrip { Id = "r-hall-gate", Plot = "hall", At = Sites.RatId, Way = FtWay.Gate });
                    t.Add(new FtTrip { Id = "r-hall-down", Plot = "hall", At = Sites.RatId, Way = FtWay.Down, Insured = true });
                    t.Add(new FtTrip { Id = "r-hall-shed", Plot = "hall", At = Sites.RatId, Way = FtWay.Shed, Perk = Perks.Shed });
                    t.Add(new FtTrip { Id = "r-theft-ext", Plot = "theft", At = Sites.ScavId, Way = FtWay.Extract });
                    t.Add(new FtTrip { Id = "r-theft-cut", Plot = "theft", At = Sites.ScavId, Way = FtWay.Extract, Perk = Perks.Cut });
                    t.Add(new FtTrip { Id = "r-theft-abandon", Plot = "theft", At = Sites.ScavId, Way = FtWay.Abandon, Insured = true });
                    t.Add(new FtTrip { Id = "r-theft-down", Plot = "theft", At = Sites.ScavId, Way = FtWay.Down, Insured = true });
                    t.Add(new FtTrip { Id = "r-theft-shed", Plot = "theft", At = Sites.ScavId, Way = FtWay.Shed, Perk = Perks.Shed });
                    t.Add(new FtTrip { Id = "r-strand", Plot = "strand", At = Sites.RatId, Way = FtWay.Extract });
                    break;
                case "endsteps":
                    t.AddRange(EsTrips());
                    break;
                case "endsteps-fail":
                    t.AddRange(EsFailTrips());
                    break;
                case "endsteps-keep":
                    t.AddRange(EsKeepTrips());
                    break;
            }
            return t;
        }

        private static void AddFateRun(string suite, List<FtTrip> t)
        {
            string names = string.Join(",", t.Select(x => x.Id).ToArray());
            MCheck("ft-list", "这一组走哪几趟：" + names, () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                _ftBefore.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                if (PlayerStore.Instance != null) { _ftSatchel = PlayerStore.Instance.dumpingGroundSatchelFound; _ftKids = PlayerStore.Instance.dumpingGroundKidsBackpackFound; _ftStolenIntro = PlayerStore.Instance.isStolenItemIntroduced; }
                FtLine("名单|" + names);
                RunSession.DevEndTraceStart(suite);
                return "对：店里原来有 " + _ftShop.Count + " 件";
            });
            if (t.Count > 0) t[t.Count - 1].Last = true;
            for (int i = 0; i < t.Count; i++) AddFateTrip(t[i], i == 0);
            MCheck("ft-end", "开发开关改回来", () =>
            {
                CurrentSuite = suite;
                FtQuick(false);
                RunSession.DevEndTraceEnd();
                HomeReturn.DevRefuse.Clear();
                TargetBoard.DevTonight.Clear();
                TakePerks();
                if (PlayerStore.Instance != null) { PlayerStore.Instance.dumpingGroundSatchelFound = _ftSatchel; PlayerStore.Instance.dumpingGroundKidsBackpackFound = _ftKids; PlayerStore.Instance.isStolenItemIntroduced = _ftStolenIntro; }
                return "对";
            });
        }



        private static void AddFateTrip(FtTrip t, bool first)
        {
            string p = t.Id;
            if (!first) FtGoOut(p + "-out");
            FtCheck(p + "-kit", "目标板上摆好带出门的", TillQuietBoard, () => { _ftTrip = t; _ftRows = 0; RunSession.DevEndTraceTrip(t.Id); EsDump("到达后"); FtSetup(t); });
            FtCheck(p + "-before", "拍：出发前", 0f, () => { FtGuns(); _ftBefore.Clear(); foreach (var kv in FtTotals()) _ftBefore[kv.Key] = kv.Value; FtSnap("1出发前"); });
            if (t.Way == FtWay.Skip)
            {
                FtCheck(p + "-skip", "点今晚不外出", TillConfirm, () => { FtNeed(RunSession.DevSkipTonight(), "不在目标板上"); });

                FtCheck(p + "-skipok", "在原版确认框上点离开", TillHome, () =>
                {
                    FtNeed(ConfirmOpen(), "没弹遗弃确认框");
                    if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                });
                AddFateHome(t, false);
                return;
            }
            FtCheck(p + "-go", "出发去 " + t.Site, TillRoute, () => { FtGo(t); EsDump("出发后"); });
            if (t.Plot != null) AddFaterMiddle(t);
            else if (t.Rooms)
            {
                FtCheck(p + "-a", "进第一间，摆搜到的", TillRoom, () => FtRoomA(t));
                if (t.Fight) FtCheck(p + "-fight", "真用两卷绷带、真开两枪、电一下", TillRoom, FtFight);
                FtCheck(p + "-a2", "做完第一间，离开", TillRoute, () => { FtGuns(); FtDone(); FtLeaveRoom(); RunSession.DevCloseCapture(); if (t.KitB) FtWear(); });
                FtCheck(p + "-b", "进第二间，摆这间地上的、被夺走的", TillRoom, () => FtRoomB(t));
                FtCheck(p + "-box", "搜箱子", TillRoom, () => FtOpenBox(new[] { "toolbox", "nuts_metal", "blood_bag", "red_beer" }));
                FtWait(p + "-boxwait", TillBox);
                FtCheck(p + "-box2", "箱子里拿一件、放进自己的一件、关上", TillRoom, FtUseBox);
                FtCheck(p + "-last", "摆销毁格、留着的、比地面大的", TillRoom, () => FtLast(t));
                if (!t.InRoom) FtCheck(p + "-b2", "离开第二间回路线图" + (t.Capture ? "，缴获窗口开着" : ""), TillRoute, () => FtLeaveB(t));
                if (t.Capture) AddFateCapture(p);
            }
            FtCheck(p + "-now", "拍：离开前", 0f, () => { FtGuns(); RunSession.DevFateSeen(!t.Stealth); FtSnap("2离开前"); EsArm(t); });
            AddFateLeave(t);
        }


        private static void AddFateCapture(string p)
        {
            FtWait(p + "-capwait", TillCapture);
            FtCheck(p + "-cap", "缴获里拿一件，其余留在窗口里", TillRoute, () =>
            {
                FtNeed(CaptureWindow.IsOpen, "缴获窗口没开");

                foreach (GameItem x in CaptureWindow.DevItems()) if (x != null && x.identifier.StartsWith("used_casing")) GameBridge.SetReloadUses(x, 2);
                string where;
                GameItem got = CaptureWindow.DevDragFirstOut(out where);
                FtNeed(got != null, "缴获里没拿到东西：" + where);
                if (got != null) _ft["缴获-拿走的"] = got;
                int i = 0;
                foreach (GameItem x in CaptureWindow.DevItems()) if (x != null && !_ft.ContainsValue(x)) _ft["缴获-留着的" + (i++)] = x;
                FtNeed(i > 0, "缴获窗口里没有留着的");
                FtNeed(got == Ft("缴获-夺回来的自己的螺丝刀") || CaptureWindow.DevItems().Contains(Ft("缴获-夺回来的自己的螺丝刀")), "夺回来的螺丝刀没进缴获窗口");
            });
        }

        private static void AddFateLeave(FtTrip t)
        {
            string p = t.Id;
            string extract = Loc.T("nightrun.run.leave_extract"), abandon = Loc.T("nightrun.run.leave_abandon");
            switch (t.Way)
            {
                case FtWay.Extract:
                case FtWay.MenuSummary:
                    if (t.Cancel)
                    {
                        FtCheck(p + "-press0", "点撤离，确认框里点取消", TillNoConfirm, () =>
                        {
                            FtNeed(RunSession.DevPressLeaveButton(extract) && ConfirmOpen(), "撤离点不动或没弹确认框");
                            if (ConfirmOpen()) GenericConfirmationUIManager.Instance.CancelButtonPressed();
                        });
                        FtCheck(p + "-c", "接着再做一间", TillRoute, () =>
                        {
                            FtNeed(RunSession.Active && RunSession.Current == null, "取消以后没留在路线图上");
                            FtEnter(_ftC);
                            FtDone();
                            FtLeaveRoom();
                            RunSession.DevCloseCapture();
                            RunSession.DevFateSeen(true);
                        });
                    }
                    FtPress(p, extract, t.NoWindow ? TillHome : TillSummary);
                    break;
                case FtWay.Exit:
                    FtCheck(p + "-exit", "点撤离点", TillSummary, () =>
                    {

                        Route r = RunSession.DevRoute;
                        Func<int> near = () => { for (int j = 0; j < r.Exits.Count; j++) if (RouteNet.ExitMove(r, j, RunSession.Config).Path != null) return j; return -1; };
                        int at = near();
                        if (at < 0) { foreach (RouteNode n in r.Nodes) n.Done = true; at = near(); }
                        FtNeed(at >= 0 && RunSession.DevExit(at), "没有走得到的撤离点");
                    });
                    break;
                case FtWay.Abandon:
                case FtWay.AbandonAtOnce:
                    FtPress(p, abandon);
                    break;
                case FtWay.Down:
                    FtCheck(p + "-down", "在房间里倒下", t.NoWindow ? TillHome : TillSummary, () => { FtNeed(RunSession.Current != null, "不在房间里"); RunSession.DevDown(); });
                    break;
                case FtWay.Shed:
                    FtCheck(p + "-shed", "点金蝉脱壳", TillConfirm, () => { Ready(RunSession.Current); BattleView.DevRedraw(); FtNeed(BattleView.DevPressBar("nr_icon_shed"), "没有金蝉脱壳按钮"); });
                    FtConfirm(p);
                    break;
                case FtWay.Dose:
                    FtCheck(p + "-dose", "路线图上喝下酸性溶液瓶", TillSummary, FtDose);
                    break;
                case FtWay.Direct:
                    FtGoHome(p + "-home");
                    AddFateHome(t, false);
                    return;
                case FtWay.MenuRoute:
                case FtWay.MenuRoom:
                    AddFateMenu(t);
                    return;
                case FtWay.Gate:
                    FtCheck(p + "-close", "点缴获窗口的关闭：接着自动撤离", TillSummary, () => { FtNeed(CaptureWindow.IsOpen, "缴获窗口没开"); CaptureWindow.Close(); });
                    break;
            }
            if (t.NoWindow) { AddFateHome(t, false); return; }
            FtCheck(p + "-sum", "拍：结算时", 0f, () =>
            {
                FtNeed(!RunSession.Active && SummaryView.IsOpen, "没走到结算窗口");
                FtSnap("3结算时");
                EsDump("结算后");
                FtLine("算|" + t.Id + "|3结算时|结算|" + Clean(RunSession.DevFateNums()));
                _ftRows++;
                RunSession.DevFateCare();
            });
            if (t.Way == FtWay.MenuSummary) { AddFateMenu(t); return; }
            AddFateHome(t, true);
        }


        private static void FtPress(string p, string label) { FtPress(p, label, TillSummary); }
        private static void FtPress(string p, string label, Till until)
        {
            FtCheck(p + "-press", "点「" + label + "」", TillConfirm, () => FtNeed(RunSession.DevPressLeaveButton(label), "点不动，现在是 " + RunSession.DevLeaveButtons()));
            FtConfirm(p, until);
        }

        private static void FtConfirm(string p) { FtConfirm(p, TillSummary); }
        private static void FtConfirm(string p, Till until)
        {
            FtCheck(p + "-ok", "确认框里点确认", until, () =>
            {
                FtNeed(ConfirmOpen(), "没弹确认框");
                if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
            });
        }


        private static void AddFateHome(FtTrip t, bool summary)
        {
            if (t.Plot == "strand") FtStrand(t.Id);
            if (summary) FtBack(t.Id);
            if (t.Plot == "strand") FtCheck(t.Id + "-stub", "回店收尾装回去", 0.1f, SsRestoreLeave);
            Pk(t.Id + "-settle", "等回店收完", () => true, TillLedger);
            Action end = () =>
            {
                FtNeed(!RunSession.Active && EmporiumEntry.Instance != null, "没回到店里");
                FtSnap("4回店后");
                EsDump("回店后");
                EsFailed(t);
                EsKept(t);
                FtLedger(t.Id);
                FtAccount(t.Id);
                if (!EsKeepCrate(t)) FtClean();
            };
            if (EsKeepCrate(t)) FtCheck(t.Id + "-end", "拍：回店后（不清，留着临时储藏区里的去读档）", 0.5f, end);
            else FtCheck(t.Id + "-end", "拍：回店后", TillCleaned, end);
            if (EsKeepCrate(t)) AddFateMenu(new FtTrip { Id = t.Id + "-load", Way = t.Way });
        }


        private static void AddFateMenu(FtTrip t)
        {
            string p = t.Id;
            FtCheck(p + "-menu", "暂停菜单点主菜单", TillMenu, () =>
            {
                EscapeUIManager esc = UnityEngine.Object.FindObjectOfType<EscapeUIManager>();
                FtNeed(esc != null, "找不到暂停菜单");
                if (esc != null) esc.OnMainMenu();
            });
            FtCheck(p + "-load", "读刚才那个存档", TillLoaded, () =>
            {
                List<int> slots = SaveUIManager.GetOrderedSlotIds();
                FtNeed(MainMenuUIController.Instance != null && slots != null && slots.Count > 0, "不在主菜单或没有存档");
                if (_ftBad.Count > 0) return;
                NewGameData.Instance.saveSlot = slots[0];
                NewGameData.Instance.saveFile = null;
                _ftLoads = LoadCheck.DevLoads;
                MainMenuUIController.Instance.StartNewGameClick();
            });
            FtCheck(p + "-end", "拍：读档后（原来的东西都是上一场的，只看数目和账忘没忘）", TillHome, () =>
            {
                FtNeed(EmporiumEntry.Instance != null && !RunSession.Active, "没读进店里");
                _ft.Clear();
                FtSnap("4回店后", false);
                EsDump("丢下后");
                EsKeptAfterLoad(t);
                FtAccount(t.Id);
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
            });
        }



        private static void FtCheck(string slug, string name, float pause, Action act)
        {
            MCheck(slug, name, () =>
            {
                _ftBad.Clear();
                GameBridge.DevGroundNewStep();
                try { act(); } catch (Exception e) { _ftBad.Add("出错 " + e); }
                return _ftBad.Count == 0 ? "对" : "不对：" + string.Join("；", _ftBad.ToArray());
            }, pause);
        }

        private static void FtNeed(bool ok, string why) { if (!ok) _ftBad.Add(why); }

        private static EmporiumEntry FtE { get { return EmporiumEntry.Instance; } }


        private static GameItem FtOwn(string key, string id, GraphNodeStorage to)
        {
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) { _ftBad.Add(key + " 生成不了（" + id + "）"); return null; }
            _ft[key] = it;
            if (to != null) FtInto(key, to);
            return it;
        }


        private static void FtKeepsake(string key, string id, GraphNodeStorage to)
        {
            Keepsake.Mark(FtOwn(key, id, null));
            if (to != null) FtInto(key, to);
        }


        private static GameItem FtFound(string key, string id, GraphNodeStorage to)
        {
            string why;
            GameItem it = RunSession.DevFound(id, out why);
            if (it == null) { _ftBad.Add(key + "：" + why); return null; }
            _ft[key] = it;
            if (to != null) FtInto(key, to);
            return it;
        }

        private static GameItem Ft(string key) { GameItem it; return _ft.TryGetValue(key, out it) ? it : null; }

        private static void FtInto(string key, GraphNodeStorage to)
        {
            GameItem it = Ft(key);
            if (it == null || to == null) { _ftBad.Add(key + " 没有东西或没有地方可放"); return; }
            GameInventory was = it.parentInventory;
            GraphUtils.TryAcceptAll(to, it, -1);
            if (it.parentInventory == null || it.parentInventory == was) _ftBad.Add(key + "（" + it.identifier + "）放不进去");
        }

        private static void FtGround(string key)
        {
            GameItem it = Ft(key);
            if (it == null) { _ftBad.Add(key + " 没有这件"); return; }
            if (!GameBridge.DevToGround(it, _ft.Values.Where(x => x != null).ToArray())) _ftBad.Add(key + " 地面放不下");
        }

        private static void FtGear(string key, int slot)
        {
            string why = "没有这件";
            if (Ft(key) == null || !GearWindow.DevPut(slot, Ft(key), out why)) _ftBad.Add(key + " 放不进装备格 " + slot + "：" + why);
        }

        private static GraphNodeStorage FtVest(GameItem vest)
        {
            List<GameGridInventory> l = vest != null ? GraphUtils.FindAllChildrenType<GameGridInventory>(vest.contentWindow) : null;
            if (l == null || l.Count == 0) { _ftBad.Add("背心里没有格子"); return null; }
            return l[0];
        }


        private static void FtQuick(bool on) { ReturnLedger.DevQuick = on; LootWindow.DevFastReveal = on; }

        private static void FtSetup(FtTrip t)
        {
            _ft.Clear();
            FtQuick(true);
            ReturnLedger.DevFull = t.Last;
            _ftBox = -1;
            ReturnLedger.DevLastLines.Clear();
            ReturnLedger.DevLastLines.Add(FtUnwritten);
            if (PlayerStore.Instance != null) { PlayerStore.Instance.dumpingGroundSatchelFound = false; PlayerStore.Instance.dumpingGroundKidsBackpackFound = false; }
            FtNeed(RunSession.Active, "没到夜行地点");
            if (!GnReset()) { _ftBad.Add(_why); return; }
            _room = "fate";
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[t.Site] = TonightKind.None;
            TakePerks();
            if (t.Perk != null) GivePerks(t.Perk);
            EmporiumEntry e = FtE;

            foreach (GameSlotInventory s in new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
            {
                GameItem c = s.childItem;
                if (c == null) continue;
                if (_ftShop.Contains(c)) GraphUtils.TryAcceptAll(e.invElement, c, -1);
                if (s.childItem != null) s.childItem.Destroy();
            }
            UnityEngine.Random.InitState(1082);
            RunSession.DevFateSeed(1082);
            var row = e.afterhourPocketSlotInvLeft.parent as MachineryPanelRow;
            _ftExtra = new GameSlotInventory();
            _ftExtra2 = new GameSlotInventory();
            _ftExtra3 = new GameSlotInventory();
            foreach (GameSlotInventory x in new[] { _ftExtra, _ftExtra2, _ftExtra3 }) FtNeed(row != null && row.Attach(x) && DevSpots.ExtraPockets().Contains(x), "额外口袋挂不上");
            FtNeed(DevSpots.ExtraPockets().Count == 3, "额外口袋该是 3 个，认出 " + DevSpots.ExtraPockets().Count + " 个");
            BdDo(0, "现金", "set cash 50000");
            BdDo(0, "开通保险", "set insurance on");
            if (t.Plot != null) FtKitC(); else if (t.KitB) FtKitB(); else FtKitA();
            EsKit(t);
            string why;
            FtOwn("店里-对照", "magnifier", null);
            Ft("店里-对照").Destroy();
            _ft["店里-对照"] = GameBridge.DevStoreGive("magnifier", out why);
            FtNeed(Ft("店里-对照") != null, "店里放不下对照：" + why);
            if (t.Full) ProbeLog.Line("[去向快照-摆] 塞满：" + HlFillUp(e.invElement) + "、" + HlFillUp(e.backInvinvElement) + "、" + HlFillUp(e.frontInvinvElement) + "、" + HlFillUp(e.showcaseElement));
            RunSession.DevReloadCarried();
            if (t.Plot != null) FtGearC(); else FtGearUp(t.KitB);
            e.Validate(true);
            FtNeed(RunSession.DevInsured(t.Insured, out why), why);
        }

        private static void FtGearUp(bool b)
        {
            if (b) return;
            FtGear("手-左-自己的手枪", 0);
            FtGear("手-右-自己的电击枪", 1);
            FtGear("护甲格-自己的背心", GearWindow.FirstArmorSlot);
            FtGear("护甲格2-自己的防弹板", GearWindow.FirstArmorSlot + 1);
            FtInto("护甲格-背心里-自己的绷带", FtVest(Ft("护甲格-自己的背心")));
            FtGear("辅助格-自己的手电", GearWindow.FirstUtilitySlot);
            FtGear("辅助格-织物", GearWindow.FirstUtilitySlot + 1);
        }


        private static void FtKitA()
        {
            EmporiumEntry e = FtE;
            string why;
            GameItem bag = FtOwn("背包-自己的大背包", "backpack_large", e.afterhourPocketSlotInvBackpack);
            e.selectedBackpack = bag;
            FtKeepsake("地上-倒下不丢的手枪", "handmade_pistol", bag);

            FtEnergy(FtOwn("背包里-自己的备用电池", "energy_credit_ext", bag), 130);
            FtOwn("背包里-缠织物的匕首", "combat_knife", null);
            FtOwn("背包里-匕首上缠着的织物", LiningRepair.FabricId, null);
            FtNeed(Put(Ft("背包里-缠织物的匕首"), 0, Ft("背包里-匕首上缠着的织物")), "织物装不到匕首上");
            FtInto("背包里-缠织物的匕首", bag);
            FtOwn("背包里-自己的绷带", "bandage_item", bag);
            SetRounds(FtOwn("背包里-开了封的霰弹", "shotgun_ammo", bag), 3);
            SetRounds(FtOwn("背包里-开了封的子弹", "small_pistol_ammo", bag), 5);
            FtOwn("背包里-枪械零件", GameBridge.GunPartId, bag);
            FtOwn("背包里-弹壳", Abilities.UsedCasing45, bag);
            FtOwn("背包里-自己的门禁卡", KeyCards.PassId, bag);
            FtKeepsake("背包里-倒下不丢的左轮", "revolver", bag);
            GameItem box1 = FtOwn("口袋1-自己的工具箱", "toolbox", e.afterhourPocketSlotInvLeft);
            GameItem box2 = FtOwn("口袋2-锁上的物资箱", "sec_box", null);
            foreach (string[] k in new[] { new[] { "撬棍", Abilities.CrowbarId }, new[] { "匕首", "combat_knife" }, new[] { "弹壳", Abilities.UsedCasing45 }, new[] { "枪械零件", GameBridge.GunPartId },
                new[] { "门禁卡", KeyCards.PassId }, new[] { "绷带", "bandage_item" } }) FtOwn("口袋2-锁箱里-" + k[0], k[1], box2);
            FtInto("口袋2-锁上的物资箱", e.afterhourPocketSlotInvRight);
            if (box2 != null) LockHelper.LockUpContainer(box2);
            FtOwn("额外口袋-自己的手枪", "handmade_pistol", _ftExtra);
            GameItem box3 = FtOwn("额外口袋3-自己的军用背包", "backpack_medium_military", _ftExtra3);
            FtOwn("额外口袋3-背包里-撬棍", Abilities.CrowbarId, box3);
            FtOwn("额外口袋3-背包里-弹壳", Abilities.UsedCasing45, box3);
            FtOwn("额外口袋3-背包里-枪械零件", GameBridge.GunPartId, box3);
            FtOwn("额外口袋3-背包里-线缆", "wire", box3);

            FtOwn("地上-自己的药膏", "salve", bag);
            FtOwn("地上-手术工具", "surgery_tool", box3);
            FtOwn("销毁格-自己的", "screwdriver", box3);

            var pulled = new[]
            {
                new { Key = "口袋1-工具箱里-库存拿来的", Id = "screwdriver", To = box1 },
                new { Key = "地上-库存拿来的", Id = "combat_knife", To = bag },
                new { Key = "背包里-库存拿来的备用电池", Id = "energy_credit", To = bag },
                new { Key = "额外口袋3-背包里-库存拿来的", Id = "screwdriver", To = box3 },
                new { Key = "地上-预设拿来的", Id = "wire_cutter", To = (GameItem)null },
            };
            foreach (var k in pulled)
            {
                GameItem it = GameBridge.DevStoreGive(k.Id, out why);
                _ft[k.Key] = it;
                FtNeed(it != null, k.Key + "：" + why);
            }
            FtEnergy(Ft("背包里-库存拿来的备用电池"), 60);
            RunSession.OpenShelf();
            FtNeed(StoreShelf.IsOpen, "库存窗口没开");
            foreach (var k in pulled)
            {
                if (Ft(k.Key) == null || k.To == null) continue;
                FtInto(k.Key, k.To);
                FtNeed(HomeReturn.DevHasSpot(Ft(k.Key)), k.Key + " 没记上原处");
            }
            RunSession.DevCloseShelf();
            if (Ft("地上-预设拿来的") != null) { RunSession.DevAddPulled(Ft("地上-预设拿来的")); FtGround("地上-预设拿来的"); }

            FtOwn("别的房-自己的绷带", "bandage_item", null); FtGround("别的房-自己的绷带");
            FtKeepsake("别的房-倒下不丢的左轮", "revolver", null); FtGround("别的房-倒下不丢的左轮");
            FtOwn("别的房-门禁卡", KeyCards.PassId, null); FtGround("别的房-门禁卡");
            FtOwn("额外口袋2-路上放进去的手枪", "handmade_pistol", null); FtGround("额外口袋2-路上放进去的手枪");
            FtOwn("别的房-整盒子弹", "small_pistol_ammo", null); FtGround("别的房-整盒子弹");

            GameItem g = FtOwn("手-左-自己的手枪", "handmade_pistol", null);
            if (g != null && !GameBridge.DevFitMod(g, "silencer", out why)) _ftBad.Add("消音器：" + why);
            FtGround("手-左-自己的手枪");

            GameItem zap = FtOwn("手-右-自己的电击枪", "stun_gun", null), cell = FtOwn("手-右-电击枪里的电池", "energy_credit", null);
            GameSlotInventory cellSlot;
            if (zap != null && cell != null && ShockSlots.DevCellSlots.TryGetValue(zap, out cellSlot)) FtInto("手-右-电击枪里的电池", cellSlot); else _ftBad.Add("电击枪没有电池槽");
            FtGround("手-右-自己的电击枪");
            FtOwn("护甲格2-自己的防弹板", ArmorDefs.PlateStandard, null); FtGround("护甲格2-自己的防弹板");
            FtOwn("护甲格-自己的背心", Abilities.FirstAidVestId, null); FtGround("护甲格-自己的背心");
            FtOwn("护甲格-背心里-自己的绷带", "bandage_item", bag);
            FtOwn("辅助格-自己的手电", Abilities.FlashlightId, null); FtGround("辅助格-自己的手电");
            FtOwn("辅助格-织物", LiningRepair.FabricId, null); FtGround("辅助格-织物");
        }


        private static void FtKitB()
        {
            FtOwn("口袋1-自己的手枪", "handmade_pistol", FtE.afterhourPocketSlotInvLeft);
            FtOwn("护甲格-搜到的背心里-自己的绷带", "bandage_item", null); FtGround("护甲格-搜到的背心里-自己的绷带");
            SetRounds(FtOwn("背包里-自己的子弹", "small_pistol_ammo", null), 5); FtGround("背包里-自己的子弹");
            FtOwn("背包里-搜到的工具箱里-自己的螺丝刀", "screwdriver", null); FtGround("背包里-搜到的工具箱里-自己的螺丝刀");
            FtOwn("口袋2-搜到的挎包里-自己的工具箱", "toolbox", null); FtGround("口袋2-搜到的挎包里-自己的工具箱");
            FtOwn("额外口袋-搜到的箱子里-自己的螺丝", "nuts_metal", null); FtGround("额外口袋-搜到的箱子里-自己的螺丝");
            FtOwn("地上-搜到的箱子里-自己的螺丝", "nuts_metal", null); FtGround("地上-搜到的箱子里-自己的螺丝");
            FtOwn("箱子-自己放进去的", "screwdriver", null); FtGround("箱子-自己放进去的");
            FtOwn("别的房-自己的撬棍", Abilities.CrowbarId, null); FtGround("别的房-自己的撬棍");
        }

        private static void FtEnergy(GameItem cell, int n) { if (cell != null) PowerHelper.SetPowerSourceAt(cell, n); }

        private static void SetRounds(GameItem ammo, int n) { if (ammo != null) GameBridge.SetAmmoRounds(ammo, n); }


        private static void FtGuns()
        {
            if (_ftTrip.Fight || _ftTrip.Plot != null) return;
            foreach (string k in new[] { "手-左-自己的手枪", "额外口袋-自己的手枪", "额外口袋2-路上放进去的手枪", "口袋1-自己的手枪", "手-左-搜到的手枪", "地上-倒下不丢的手枪" })
                if (Ft(k) != null && !((GameItemElement)Ft(k)).IsDestroyed()) RunSession.DevFateGun(Ft(k), 3, 700);
        }

        private static void FtGo(FtTrip t)
        {
            UnityEngine.Random.InitState(2082);
            RunSession.DevSetChallenge(TargetBoard.ById(t.Site), new string[0]);
            RunSession.DevFateSeed(2082);
            if (t.FailFromGo) { RunSession.DevFailAt.Clear(); RunSession.DevFailAt.AddRange(t.Fail); }
            if (!RunSession.DevGo(t.Site)) { _ftBad.Add("出发不了"); return; }

            List<RouteNode> rooms = Tonight.Order(RunSession.DevRoute).OrderBy(n => n.Core ? 1 : 0).ToList();
            FtNeed(rooms.Count >= 3, "有人的房不到三间");
            if (rooms.Count < 3) return;
            _ftA = rooms[0]; _ftB = rooms[1]; _ftC = rooms[2];
        }

        private static void FtEnter(RouteNode n)
        {
            RunSession.DevGroundLossPct = 0;
            RunSession.DevBigLossPct = 0;
            if (!GrEnter(n)) { _ftBad.Add(_why); return; }
            FtNeed(Ready(RunSession.Current), _why);
            RunSession.DevFateSeen(false);
        }


        private static void FtDone()
        {
            if (RunSession.Current == null) return;
            RunSession.Current.DevCompleteObjective();
            BattleView.DevSettle();
        }


        private static void FtLeaveRoom()
        {
            Battle b = RunSession.Current;
            if (b == null) { _ftBad.Add("不在房间里"); return; }
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
            Teleport(b, b.Entry);
            Ready(b);
            string why;
            if (!b.CanApply(BattleAction.Leave(), out why)) { _ftBad.Add("离开不了：" + why); return; }
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            FtNeed(RunSession.Current == null, "还在房间里");
        }

        private static void FtRoomA(FtTrip t)
        {
            FtEnter(_ftA);
            if (RunSession.Current == null) return;
            EmporiumEntry e = FtE;
            if (!t.KitB)
            {
                GameItem bag = Ft("背包-自己的大背包");
                FtFound("护甲格-背心里-搜到的药膏", "salve", FtVest(Ft("护甲格-自己的背心")));
                FtInto("额外口袋2-路上放进去的手枪", _ftExtra2);
                FtFound("背包里-搜到的坚果", "nuts_metal", bag);
                FtFound("背包里-搜到的门禁卡", KeyCards.PassId, bag);
                GameItem stack = FtFound("背包里-搜到的那叠绷带", "bandage_item", null);
                if (stack != null)
                {
                    stack.SetUnitCount(2);
                    GameItem piece = stack.GetSplitItem(1);
                    _ft["背包里-从那叠拆出来的"] = piece;
                    FtInto("背包里-搜到的那叠绷带", bag);
                    if (piece != null && piece != stack) FtInto("背包里-从那叠拆出来的", bag); else _ftBad.Add("绷带拆不出来");
                }
                FtFound("别的房-搜到的啤酒", "red_beer", null);
            }
            else
            {
                GameItem bag = FtFound("背包-搜到的背包", "backpack_large", e.afterhourPocketSlotInvBackpack);
                e.selectedBackpack = bag;

                GameItem gun = FtOwn("手-左-搜到的手枪", "handmade_pistol", null);
                string why = "没有枪";
                if (gun != null && GameBridge.DevFitMod(gun, "silencer", out why))
                    _ft["手-搜到的枪上-自己的消音器"] = GameBridge.SelfAndKids(gun, "去向快照").FirstOrDefault(x => x.identifier == "silencer");
                else _ftBad.Add("消音器：" + why);
                FtGear("手-左-搜到的手枪", 0);
                RunSession.DevRegister(gun);
                FtFound("护甲格-搜到的背心", Abilities.FirstAidVestId, null);
                FtFound("护甲格2-搜到的防弹板", ArmorDefs.PlateStandard, null);
                FtFound("辅助格-搜到的手电", Abilities.FlashlightId, null);
                FtInto("背包里-自己的子弹", bag);
                FtFound("背包里-搜到的坚果", "nuts_metal", bag);
                FtFound("背包里-搜到的重手枪", "heavy_handmade_pistol", bag);
                FtFound("背包里-搜到的工具箱", "toolbox", bag);
                FtInto("背包里-搜到的工具箱里-自己的螺丝刀", Ft("背包里-搜到的工具箱"));

                FtFound("口袋2-搜到的挎包", "satchel", e.afterhourPocketSlotInvRight);
                FtInto("口袋2-搜到的挎包里-自己的工具箱", Ft("口袋2-搜到的挎包"));
                FtFound("口袋2-搜到的挎包里-自己的工具箱里-搜到的螺丝刀", "screwdriver", Ft("口袋2-搜到的挎包里-自己的工具箱"));
                GameItem crate = FtFound("额外口袋-搜到的箱子", "sec_box", _ftExtra);
                FtInto("额外口袋-搜到的箱子里-自己的螺丝", crate);

                FtInto("地上-搜到的箱子里-自己的螺丝", bag);
                FtInto("箱子-自己放进去的", bag);
                FtFound("别的房-搜到的啤酒", "red_beer", null);
            }
            e.Validate(true);
            BattleView.DevSettle();
        }


        private static void FtWear()
        {
            FtGear("护甲格-搜到的背心", GearWindow.FirstArmorSlot);
            FtGear("护甲格2-搜到的防弹板", GearWindow.FirstArmorSlot + 1);
            FtInto("护甲格-搜到的背心里-自己的绷带", FtVest(Ft("护甲格-搜到的背心")));
            FtGear("辅助格-搜到的手电", GearWindow.FirstUtilitySlot);
        }

        private static void FtRoomB(FtTrip t)
        {
            FtEnter(_ftB);
            if (RunSession.Current == null) return;
            if (!t.KitB)
            {
                foreach (string k in new[] { "地上-自己的药膏", "地上-手术工具", "地上-倒下不丢的手枪", "地上-库存拿来的" }) FtGround(k);
                FtOwn("地上-枪械零件", GameBridge.GunPartId, null); FtGround("地上-枪械零件");
                FtOwn("地上-弹壳", Abilities.UsedCasing45, null); FtGround("地上-弹壳");
                FtFound("地上-搜到的坚果", "nuts_metal", null);
                RunSession.DevMarkMachine(FtFound("地上-奇物机器", "fridge", null), "fridge");

                FtOwn("被夺-自己的匕首", "combat_knife", null);
                FtKeepsake("被夺-倒下不丢的菜刀", "kitchen_knife", null);
                FtGround("被夺-倒下不丢的菜刀");
                FtOwn("箱子-自己放进去的", "satchel", null);
                FtOwn("箱子-自己放进去的挎包里-绷带", "bandage_item", Ft("箱子-自己放进去的"));
                FtGround("箱子-自己放进去的");
                RunSession.DevRegisterCarried(GameBridge.SelfAndKids(Ft("箱子-自己放进去的"), "去向快照"));
                if (Ft("被夺-自己的匕首") != null) RunSession.DevFateTakeAway(Ft("被夺-自己的匕首"), 90001);
                if (Ft("被夺-倒下不丢的菜刀") != null) RunSession.DevFateTakeAway(Ft("被夺-倒下不丢的菜刀"), 90002);
                if (t.Capture)
                {

                    Unit foe = RunSession.Current.Units.FirstOrDefault(u => !u.IsAlly && !u.Down);
                    FtOwn("缴获-夺回来的自己的螺丝刀", "screwdriver", Ft("背包-自己的大背包"));
                    if (foe != null && Ft("缴获-夺回来的自己的螺丝刀") != null)
                    {
                        RunSession.DevFateTakeAway(Ft("缴获-夺回来的自己的螺丝刀"), foe.Id);
                        foe.Grabbed = new HeldItem { IsLight = true };
                    }
                    else _ftBad.Add("这间房没有人可以夺");
                }
            }
            else
            {
                GameItem crate = FtFound("地上-搜到的箱子", "sec_box", null);
                FtInto("地上-搜到的箱子里-自己的螺丝", crate);
                FtFound("被夺-搜到的匕首", "combat_knife", null);
                if (Ft("被夺-搜到的匕首") != null) RunSession.DevFateTakeAway(Ft("被夺-搜到的匕首"), 90001);
            }
            FtE.Validate(true);
            BattleView.DevSettle();
        }





        private static void FtFight()
        {
            Battle b = RunSession.Current;
            if (b == null) { _ftBad.Add("不在房间里"); return; }
            string why;
            Ready(b);
            b.Player.States.Put(new BleedState(true, 0));
            GameItem band = Ft("背包里-自己的绷带");
            FtNeed(RunSession.DevUseThis(band, out why) && FtDead(band), "双击绷带没用掉：" + why);
            BattleView.DevSettle();
            Ready(b);
            b.Player.States.Put(new BleedState(true, 0));
            int had = b.Player.Items[(int)ItemKind.BasicBandage];
            b.Apply(BattleAction.Use(ItemKind.BasicBandage));
            BattleView.DevSettle();
            FtNeed(b.Player.Items[(int)ItemKind.BasicBandage] == had - 1, "规则里没用掉绷带");
            b.Player.States.Drop<BleedState>();

            HeldItem gun = b.Player.Hands[0];
            if (gun == null || gun.Weapon == null || !gun.Weapon.IsGun) { _ftBad.Add("左手没有枪"); return; }
            FtStrike(b, "开第一枪", u => BattleAction.Shoot(0, u.Id), () => gun.Loaded);
            int box = GameBridge.AmmoRounds(Ft("别的房-整盒子弹"));
            Ready(b);
            BattleView.DevHandReload(0);
            BattleView.DevSettle();
            FtNeed(GameBridge.AmmoRounds(Ft("别的房-整盒子弹")) < box, "点换弹没当场扣子弹");
            FtStrike(b, "开第二枪", u => BattleAction.Shoot(0, u.Id), () => gun.Loaded);
            Ready(b);
            int was = gun.Loaded;
            b.Apply(BattleAction.Reload(0));
            BattleView.DevSettle();
            FtNeed(gun.Loaded > was, "规则里没换上弹");
            FtStrike(b, "电一下", u => BattleAction.Zap(1, u.Id), () => b.Player.Hands[1].Loaded);
            Ready(b);
            BattleView.DevHandReload(1);
            BattleView.DevSettle();
        }


        private static void FtStrike(Battle b, string name, Func<Unit, BattleAction> act, Func<int> left)
        {
            Ready(b);
            string last = "没有人";
            Pos home = b.Player.Pos;
            foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down).ToList())
                for (int d = 1; d <= 4; d++)
                    for (int dy = -d; dy <= d; dy++)
                        for (int dx = -d; dx <= d; dx++)
                        {
                            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != d) continue;
                            Pos p = new Pos(u.Pos.X + dx, u.Pos.Y + dy);
                            if (p != home && !Free(b, p)) continue;
                            b.Player.Pos = p;
                            string why;
                            if (!b.CanApply(act(u), out why)) { last = why; b.Player.Pos = home; continue; }
                            u.MaxHp = 999; u.Hp = 999;
                            int was = left();
                            BattleView.DevReset();
                            bool did = BattleView.DevDo(act(u));
                            BattleView.DevSettle();
                            FtNeed(did && left() < was, name + "：没打出去（剩 " + was + " → " + left() + "）");
                            return;
                        }
            _ftBad.Add(name + "：找不到打得到人的地方：" + last);
        }

        private static void FtOpenBox(string[] inside)
        {
            Battle b = RunSession.Current;
            if (b == null) { _ftBad.Add("不在房间里"); return; }
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
            foreach (Container c in b.Containers)
            {
                Pos stand;
                if (!Beside(b, c.Pos, out stand)) continue;
                c.Searched = false; c.Emptied = false;
                List<BoxItem> left = RunSession.DevBoxLeft(c.Id);
                left.Clear();
                foreach (string id in inside) left.Add(new BoxItem { Id = id, Units = 1 });
                Ready(b);
                Teleport(b, stand);
                BattleView.DevReset();
                FtNeed(BattleView.DevDo(BattleAction.Search(c.Id)) && LootWindow.IsOpen, "箱子搜不开");
                _ftBox = c.Id;
                return;
            }
            _ftBad.Add("这间房没有旁边能站人的箱子");
        }

        private static void FtUseBox()
        {
            if (!LootWindow.IsOpen) { _ftBad.Add("箱子窗口没开着"); return; }
            string where = "";
            GameItem got = null;
            for (int n = 0; n < 8; n++)
            {
                got = LootWindow.DevDragFirstOut(out where);
                if (got == null) break;
                bool crate = got.identifier == "toolbox";
                if (!crate && _ft.ContainsKey("箱子-拿出又放回的工具箱")) break;

                GameItem back = LootWindow.DevReturnLast();
                FtNeed(back == got, got.identifier + " 拿出来放不回箱子");
                if (back != got) break;
                if (crate) _ft["箱子-拿出又放回的工具箱"] = got;
            }
            FtNeed(got != null, "箱子里没拿到东西：" + where);
            FtNeed(_ft.ContainsKey("箱子-拿出又放回的工具箱"), "箱子里的工具箱没拿出来过");
            if (got != null) _ft["箱子-拿走的"] = got;
            FtInto("箱子-自己放进去的", LootWindow.DevGrid);
            int i = 0;
            foreach (GameItem x in LootWindow.DevGrid.childItems.ToList()) if (x != null && !_ft.ContainsValue(x)) _ft["箱子-没拿的" + (i++)] = x;
            FtNeed(i > 0, "箱子里没有剩下的");
            LootWindow.Close();
        }


        private static void FtLast(FtTrip t)
        {
            string why = "没有这件";
            if (t.KitB) FtFound("销毁格-搜到的", "screwdriver", null);
            string k = t.KitB ? "销毁格-搜到的" : "销毁格-自己的";
            if (Ft(k) == null || !TrashWindow.DevPut(Ft(k), out why)) _ftBad.Add(k + "：" + why);
            if (t.InRoom && FtOwn("换来的", "red_beer", null) != null) { RunSession.DevLootAdd(Ft("换来的")); RunSession.DevFateBarter(Ft("换来的")); }
            if (t.Capture && FtOwn("比地面大-留在第一间的", "fridge", null) != null) { RunSession.DevLootAdd(Ft("比地面大-留在第一间的")); RunSession.DevFateBig(_ftA.Id, Ft("比地面大-留在第一间的")); }
            BattleView.DevSettle();
        }

        private static void FtLeaveB(FtTrip t)
        {
            if (t.Capture) DevCmds.DownAll(false);
            FtLeaveRoom();
            if (!t.Capture) RunSession.DevCloseCapture();
            else FtNeed(CaptureWindow.IsOpen, "缴获窗口没开");
        }

        private static void FtDose()
        {
            GameItem dose = PreBuildChemHelper.CreateAcidBottle();
            if (dose == null || Drugs.Composition(dose).Lethal < RunSession.Config.LethalFrom) { _ftBad.Add("没生成出致死的酸性溶液瓶"); return; }
            if (!GameBridge.DevToGround(dose, _ft.Values.Where(x => x != null).ToArray())) { _ftBad.Add("酸性溶液瓶放不下"); return; }
            RunSession.DevRegister(dose);
            string why;
            FtNeed(RunSession.DevUseThis(dose, out why), why);
            if (ConfirmOpen()) { GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); Drugs.RunLater(); }
        }



        private static void FtLine(string s) { ProbeLog.Line("[去向快照] " + s); }

        private static string Clean(string s) { return (s ?? "").Replace('|', '/').Replace('\r', ' ').Replace('\n', ' '); }

        private static bool FtDead(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            try { return el != null && el.IsDestroyed(); } catch (Exception) { return true; }
        }


        private static void FtNameNew()
        {
            var known = new HashSet<GameItem>(_ft.Values.Where(x => x != null));
            List<GameItem> fresh = FtAll().Where(x => !_ftShop.Contains(x) && !known.Contains(x)).ToList();

            foreach (GameItem x in fresh) if (x.identifier.StartsWith("used_casing", StringComparison.Ordinal)) GameBridge.SetReloadUses(x, 2);
            Dictionary<GameItem, string> hidden = RunSession.DevFateHidden();
            foreach (GameItem it in fresh.OrderBy(x => x.identifier + "|" + FtWhere(x, hidden) + "|" + x.unitCount + "|" + FtTags(x), StringComparer.Ordinal).ToList())
            {
                int i = 0;
                while (_ft.ContainsKey("新-" + it.identifier + "#" + i)) i++;
                _ft["新-" + it.identifier + "#" + i] = it;
            }
        }

        private const string FtUnwritten = "（这一趟没写）";


        private static void FtLedger(string trip)
        {
            FtNeed(!ReturnLedger.DevLastLines.Contains(FtUnwritten), "去向账没写");

            FtLine("算|" + trip + "|4回店后|去向账共|" + ReturnLedger.DevLastLines.Count + " 件");
            _ftRows++;
            foreach (var g in ReturnLedger.DevLastLines.GroupBy(x => x).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                FtLine("算|" + trip + "|4回店后|去向账 " + Clean(g.Key) + "|" + g.Count() + " 件");
                _ftRows++;
            }
        }

        private static void FtSnap(string when, bool track = true)
        {
            if (track) FtNameNew();
            RunSession.FateBooks b = RunSession.DevFateBooksNow();
            foreach (KeyValuePair<string, GameItem> kv in _ft)
            {
                GameItem it = kv.Value;
                _ftRows++;
                string head = "件|" + _ftTrip.Id + "|" + when + "|" + kv.Key + "|";
                if (it == null) { FtLine(head + "-|没摆上|-|-|-|-|-|-|-"); continue; }
                string inside = string.Join("、", GameBridge.SelfAndKids(it, "去向快照").Where(x => x != null && x != it)
                    .Select(x => x.identifier + (x.unitCount > 1 ? "×" + x.unitCount : "")).OrderBy(x => x, StringComparer.Ordinal).ToArray());
                if (FtDead(it))
                {
                    FtLine(head + it.identifier + "|" + (it.unitCount <= 0 ? "并掉了" : "没了") + "|-|-|-|-|" + RunSession.DevFateBooks(it, b) + "|-|-");
                    continue;
                }
                int at = RunSession.DevCarriedNow != null ? RunSession.DevCarriedNow.OptionOf(it) : -1;
                bool gun = GameBridge.IsGunItem(it);
                FtLine(head + it.identifier + "|" + Clean(FtWhere(it, b.Hidden)) + "|" + it.unitCount + "|" + (it.identifier.Contains("ammo") ? GameBridge.AmmoRounds(it).ToString() : "-")
                    + "|" + (at >= 0 && RunSession.DevCarriedNow.Options[at].IsGun ? RunSession.DevCarriedNow.Options[at].Held.Loaded.ToString() : "-")
                    + "|" + (gun ? GameBridge.ReadCare(it) + (at >= 0 && RunSession.DevCarriedNow.Options[at].IsGun ? "/" + RunSession.DevCarriedNow.Options[at].Held.Weapon.Care : "") : "-")
                    + "|" + RunSession.DevFateBooks(it, b) + "|" + Clean(inside) + "|" + Clean(FtTags(it)));
            }
            FtLine("算|" + _ftTrip.Id + "|" + when + "|带着|" + Clean(RunSession.DevFateCounts()));
            FtLine("算|" + _ftTrip.Id + "|" + when + "|几本账|" + Clean(RunSession.DevFateLedgers()));
            _ftRows += 2;
        }


        private static string FtWhere(GameItem it, Dictionary<GameItem, string> hidden)
        {
            var up = new List<string>();
            GameItem cur = it;
            for (int i = 0; i < 32; i++)
            {
                GameInventory inv = cur.parentInventory;
                if (inv == null)
                {
                    string h;
                    up.Add(hidden.TryGetValue(cur, out h) ? h : "悬着");
                    break;
                }
                GameItem p = inv.GetParentItem();
                if (p == null) { up.Add(FtRoot(inv, cur)); break; }
                string named = _ft.Where(x => x.Value == p).Select(x => x.Key).FirstOrDefault();
                up.Add(p.identifier + (named != null ? "「" + named + "」" : ""));
                cur = p;
            }
            up.Reverse();
            return string.Join(" > ", up.ToArray());
        }

        private static string FtRoot(GameInventory inv, GameItem top)
        {
            EmporiumEntry e = FtE;
            for (int i = 0; i < GearWindow.FirstUtilitySlot + Abilities.UtilitySlots; i++) if (GearWindow.ItemIn(i) == top) return "装备格" + i;
            if (TrashWindow.Item == top) return "销毁格";
            if (inv == (GameInventory)LootWindow.DevGrid) return "箱子窗口";
            if (inv == (GameInventory)CaptureWindow.DevGrid) return "缴获窗口";
            if (inv == OverflowCrate.Inner()) return "临时储藏区";
            if (inv == (GameInventory)_ftExtra) return "额外口袋";
            if (inv == (GameInventory)_ftExtra2) return "额外口袋2";
            if (inv == (GameInventory)_ftExtra3) return "额外口袋3";
            if (e == null) return "没有店";
            if (inv == (GameInventory)e.afterhourInventory) return "地面";
            if (inv == (GameInventory)e.afterhourPocketSlotInvBackpack) return "背包槽";
            if (inv == (GameInventory)e.afterhourPocketSlotInvLeft) return "口袋1";
            if (inv == (GameInventory)e.afterhourPocketSlotInvRight) return "口袋2";
            if (inv == (GameInventory)e.invElement) return "店里主库存";
            if (inv == (GameInventory)e.backInvinvElement) return "店里后台柜台";
            if (inv == (GameInventory)e.frontInvinvElement) return "店里前台柜台";
            if (inv == (GameInventory)e.showcaseElement) return "店里展示柜";
            return "别的格子 " + inv.identifier;
        }


        private static string FtTags(GameItem it)
        {
            var l = new List<string>();
            foreach (KeyValuePair<string, TagState> kv in it.state.dict)
            {
                string key = kv.Key.ToLowerInvariant();
                if (kv.Value == null || key.Contains("uniqueid") || key.Contains("unique_id") || key.Contains("guid") || key.Contains("date")) continue;
                TagState v = kv.Value;
                var s = new StringBuilder(kv.Key).Append(v.valueEnabled ? "" : "(关)");
                if (!string.IsNullOrEmpty(v.valueString)) s.Append("=").Append(v.valueString);
                if (v.valueInt != 0) s.Append("=").Append(v.valueInt);
                if (v.valueLong != 0) s.Append("=").Append(v.valueLong);
                if (v.valueFloat != 0f) s.Append("=").Append(v.valueFloat.ToString("0.###"));
                if (v.valueDouble != 0d) s.Append("=").Append(v.valueDouble.ToString("0.###"));
                if (v.valueBool) s.Append("=真");
                l.Add(s.ToString());
            }
            l.Sort(StringComparer.Ordinal);
            return string.Join(";", l.ToArray());
        }




        private static HashSet<GameItem> FtAll()
        {
            var roots = new List<GameItem>();
            EmporiumEntry e = FtE;
            if (e != null)
            {
                roots.AddRange(e.GetAllItems());
                roots.AddRange(e.GetAllOwnedItems(false, true));
                roots.AddRange(e.GetAllAfterhourOwnedItems());
                foreach (GameInventory inv in new GameInventory[] { e.afterhourInventory, e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight,
                    e.invElement, e.backInvinvElement, e.frontInvinvElement, e.showcaseElement, LootWindow.DevGrid, CaptureWindow.DevGrid, OverflowCrate.Inner(), _ftExtra, _ftExtra2, _ftExtra3 })
                    if (inv != null && inv.childItems != null) roots.AddRange(inv.childItems);
            }
            roots.AddRange(GearWindow.Items());
            roots.Add(TrashWindow.Item);
            roots.AddRange(RunSession.DevFateHidden().Keys);
            var all = new HashSet<GameItem>();
            foreach (GameItem r in roots)
                if (r != null && !FtDead(r) && all.Add(r))
                    foreach (GameItem c in GameBridge.SelfAndKids(r, "去向快照总账")) if (c != null && !FtDead(c)) all.Add(c);
            return all;
        }

        private static Dictionary<string, int> FtTotals()
        {
            var d = new Dictionary<string, int>();
            foreach (GameItem it in FtAll())
            {
                int n;
                d.TryGetValue(it.identifier, out n);
                d[it.identifier] = n + Math.Max(1, it.unitCount);

                TagState left;
                if (!it.state.dict.TryGetValue("CURRENT_USE_COUNT_INT", out left) || left == null) continue;
                d.TryGetValue(it.identifier + "（剩余）", out n);
                d[it.identifier + "（剩余）"] = n + left.valueInt;
            }
            return d;
        }

        private static bool FtOutside(GameItem it) { return DevSpots.StillHere(it) || DevSpots.InExtraPocket(it); }

        private static void FtAccount(string trip)
        {
            Dictionary<string, int> now = FtTotals();
            foreach (string id in _ftBefore.Keys.Union(now.Keys).OrderBy(x => x, StringComparer.Ordinal))
            {
                int a, b;
                _ftBefore.TryGetValue(id, out a);
                now.TryGetValue(id, out b);
                if (a == b) continue;
                FtLine("账|" + trip + "|4回店后|" + id + "|" + (b - a).ToString("+0;-0"));
                _ftRows++;
            }
            FtLine("完|" + trip + "|" + _ftRows);
        }


        private static void FtClean()
        {
            int n = 0;
            foreach (GameItem it in FtAll().Where(x => !_ftShop.Contains(x)).ToList())
            {
                if (FtDead(it)) continue;
                GameItem x = it;
                ProbeLog.Try("去向快照：收尾删掉", () => { x.Destroy(); n++; });
            }
            foreach (GameSlotInventory x in new[] { _ftExtra, _ftExtra2, _ftExtra3 })
            {
                var row = x != null ? x.parent as MachineryPanelRow : null;
                if (row != null) ProbeLog.Try("去向快照：摘掉额外口袋", () => row.Detach(x));
            }
            _ftExtra = null;
            _ftExtra2 = null;
            _ftExtra3 = null;
            _ft.Clear();
            ProbeLog.Line("[去向快照-摆] 收尾删了 " + n + " 件");
        }
    }
}
#endif
