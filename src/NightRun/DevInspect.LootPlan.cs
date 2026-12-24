#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string LpScav = "nightrun.scav_camp";
        private static int _lpSeed;

        private static void AddLootPlanSteps()
        {
            KeepAfterLeave = true;
            _room = "lootplan";
            _rsNeedOut = false;
            _lpSeed = 4000;
            MCheck("lp-list", "记下店里原来有的", () =>
            {
                CurrentSuite = "returnbag";
                AmResetSwitches();
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                RunSession.DevLootTraceStart("lootplan");
                return "对：店里原来有 " + _ftShop.Count + " 件";
            });

            foreach (var s in new[]
            {
                new { Id = "rat", At = RsRat, Night = TonightKind.FreshTrash }, new { Id = "den", At = RsDen, Night = TonightKind.Sparse }, new { Id = "scav", At = LpScav, Night = TonightKind.Relief },
                new { Id = "cartel", At = RsCartel, Night = TonightKind.Packed }, new { Id = "upper", At = RsUpper, Night = TonightKind.None }
            })
            {
                LpTrip(s.Id, s.At, 0, false, TonightKind.None, 0, s.Id == "cartel" || s.Id == "scav");
                LpTrip(s.Id + "-master", s.At, -40, true, s.Night, 0, false);
            }
            LpTrip("upper-lucky", RsUpper, 60, false, TonightKind.None, 3, false);
            LpGate();
            LpScout();
            LpPickpocket();
            MCheck("lp-end", "开发开关改回来", () =>
            {
                RunSession.DevLootTraceEnd();
                GameBridge.DevCartonSeed(null);
                GameBridge.DevCasingSeed(null);
                RunSession.DevDenSeen = null;
                if (_lkOrig != int.MinValue) LkSetLuck(_lkOrig);
                AmResetSwitches();
                CurrentSuite = "lootplan";
                TargetBoard.DevTonight.Clear();
                TakePerks();
                return "对";
            });
        }



        private static void LpStart(string p, string site, int luck, bool master, TonightKind tonight, bool scout, string want, Func<Route, bool> pick)
        {
            int first = _lpSeed;
            _lpSeed += 50;
            if (_rsNeedOut) FtGoOut(p + "-out");
            _rsNeedOut = false;
            FtCheck(p + "-kit", "目标板上摆好带出门的", TillQuietBoard, () =>
            {
                FtSetup(new FtTrip { Id = p, Plot = "rs", At = site });
                RunSession.DevLootTraceTrip(p);
            });
            FtCheck(p + "-go", "出发：" + want, TillRoute, () =>
            {
                for (int seed = first; seed < first + 40; seed++)
                {
                    if (seed > first && !RunSession.DevStage("board", 0)) { _ftBad.Add("摆不出目标板"); return; }
                    LocationCard card = TargetBoard.ById(site);
                    if (card == null) { _ftBad.Add("目标板上没有 " + site); return; }
                    TargetBoard.DevTonight[site] = tonight;
                    FtNeed(LkSetLuck(luck), "运气改不了");
                    RunSession.DevDenSeen = true;
                    RunSession.DevSetChallenge(card, master ? new[] { Challenge.Master } : new string[0]);
                    UnityEngine.Random.InitState(seed);
                    GameBridge.DevCartonSeed(seed);
                    GameBridge.DevCasingSeed(seed);
                    if (scout)
                    {
                        RunSession.DevScoutFixed(card, (ulong)seed);
                        FtNeed(RunSession.ScoutPreview(card, TargetBoard.ReadAlert(card, RunSession.DevCfg)) != null, "目标板上看不到踩点");
                        RunSession.DevLootTraceStored(card);
                    }
                    RunSession.DevFateSeed((ulong)seed);
                    if (!RunSession.DevGo(site)) { _ftBad.Add("出发不了"); return; }
                    if (scout) RunSession.PickEntry(0);
                    _rsR = RunSession.DevRoute;
                    _rsFrom = _rsA = _rsB = _rsExit = -1;
                    if (_rsR == null || !_rsR.Net || !pick(_rsR)) continue;
                    FtNeed(!master || _rsR.Challenge.Contains(Challenge.Master), "大师没勾上");
                    ProbeLog.Line("[出发记录-摆] " + p + " 种子 " + seed + "，从 " + _rsFrom + "，#" + _rsA + "、#" + _rsB + "，出口 " + _rsExit);
                    RunSession.DevLootTraceRoute("出发");
                    RunSession.DevLootTraceRng("出发");
                    return;
                }
                _rsR = null;
                _ftBad.Add("40 张图都不是：" + want);
            });
            FtCheck(p + "-from", "站到第一间之前那间", TillRoute, () => { if (_rsR != null && _rsFrom >= 0) FtNeed(RunSession.DevSetHere(_rsFrom), "站不过去"); });
        }

        private static bool LpFull(int id) { List<List<BoxItem>> l = _rsR.Nodes[id].Boxes; return l != null && l.Exists(x => x.Count > 0); }


        private static bool LpTwoRooms(Route r) { return RsTwoRooms(r) && LpFull(_rsA); }


        private static int LpExit(Route r)
        {
            for (int j = 0; j < r.Exits.Count; j++) if (!r.Exits[j].FromEntry && !string.IsNullOrEmpty(r.Exits[j].Goods) && r.Exits[j].Room >= 0) return j;
            return -1;
        }




        private static void LpTrip(string p, string site, int luck, bool master, TonightKind night, int swap, bool exit)
        {
            LpStart(p, site, luck, master, night, false, exit ? "挨着的两间普通房，第一间有货，有挂货类的撤离点" : "挨着的两间普通房，第一间有货",
                r => LpTwoRooms(r) && (!exit || (_rsExit = LpExit(r)) >= 0));
            LpRooms(p, site == RsUpper, swap, RsClear);
            if (!exit) { RsStop(p); return; }
            FtCheck(p + "-toexit", "站到撤离点前那间", TillRoute, () => { if (_rsR != null) FtNeed(RunSession.DevSetHere(_rsR.Exits[_rsExit].Room), "站不过去"); });
            FtCheck(p + "-exit", "从挂货类的撤离点撤", TillSummary, () =>
            {
                if (_rsR == null) { _ftBad.Add("没有路线"); return; }
                RunSession.DevCloseCapture();
                RunSession.DevAmbushOff = true;
                FtNeed(RouteMap.DevWalkExit(_rsR, _rsExit), "走不到出口 " + _rsExit);
            });
            FtCheck(p + "-exitrest", "录：撤出后", 0f, () => { AmResetSwitches(); RunSession.DevLootTraceRng("撤出后"); });
            RsSettled(p);
        }

        private static void LpRooms(string p, bool carton, int swap, Action<Battle> clear)
        {
            RsWalk(p, "a", "第一间", () => _rsA);
            LpBox(p, carton, swap);
            RsLeave(p, "a1", "做完第一间，有缴获", false, clear);
            WaitStep(p + "-cap", "等缴获揭晓完", TillCapture);
            FtCheck(p + "-caprest", "录：开完缴获", 0f, () => { RunSession.DevLootTraceItems("缴获", RunSession.DevCaptureItems); RunSession.DevLootTraceRng("开完缴获"); });
            if (carton)
            {
                RsWalk(p, "b", "第二间", () => _rsB);
                RsLeave(p, "b1", "什么都不做就走", false, RsNothing);
                FtCheck(p + "-brest", "录：出第二间", 0f, () => { RunSession.DevLootTraceLuck("出第二间"); RunSession.DevLootTraceRng("出第二间"); });
                return;
            }
            RsHall(p, "h", "第二间", () => _rsB);
            LpHall(p);
            RsLeave(p, "hout", "从过道那头走出去", true, b => DevCmds.DownAll(false));
            FtCheck(p + "-hrest", "录：出过道", 0f, () => { RunSession.DevLootTraceLuck("出过道"); RunSession.DevLootTraceRng("出过道"); });
        }

        private static void LpHall(string p)
        {
            FtCheck(p + "-hbox", "录：过道的箱子", 0f, () => { RunSession.DevLootTraceRoom("过道", RunSession.DevCorridorNode); RunSession.DevLootTraceLuck("进过道后"); RunSession.DevLootTraceRng("进过道后"); });
        }


        private static void LpBox(string p, bool carton, int swap)
        {
            FtCheck(p + "-box", "搜一只有货的箱子", TillBox, () =>
            {
                Battle b = RunSession.Current;
                if (b == null) { _ftBad.Add("不在对局里"); return; }
                RsCalm(b);
                foreach (Container c in b.Containers) if (!c.Remains && RunSession.DevBoxLeft(c.Id).Count > 0) LpClear(b, c.Pos);
                foreach (Container c in b.Containers.OrderByDescending(x => x.Remains ? 0 : RunSession.DevBoxLeft(x.Id).Count).ThenBy(x => x.Id).ToList())
                {
                    Pos stand;
                    string why;
                    if (c.Remains || RunSession.DevBoxLeft(c.Id).Count == 0 || !Beside(b, c.Pos, out stand)) continue;
                    Ready(b);
                    Teleport(b, stand);
                    BattleView.DevReset();
                    if (!b.CanApply(BattleAction.Search(c.Id), out why)) continue;
                    if (carton) RunSession.DevBoxLeft(c.Id).Add(new BoxItem { Id = ModItems.AmmoCarton, Units = 1 });
                    int pct = RunSession.DevCfg.LuxurySwapPct;
                    if (swap > 0) { b.Player.Needs.LuckRooms = swap; RunSession.DevCfg.LuxurySwapPct = 100; }
                    bool opened = BattleView.DevDo(BattleAction.Search(c.Id)) && LootWindow.IsOpen;
                    RunSession.DevCfg.LuxurySwapPct = pct;
                    FtNeed(opened, "箱子搜不开");
                    return;
                }
                _ftBad.Add("这间房没有开得了、有货的箱子");
            });
            FtCheck(p + "-box-rest", "录：揭晓完", TillQuiet, () =>
            {
                if (!LootWindow.IsOpen || !LootWindow.DevRevealed) { _ftBad.Add("箱子没开着或没揭晓完"); return; }
                List<GameItem> inside = LootWindow.DevItems();
                RunSession.DevLootTraceItems("开箱", inside);
                GameItem box = inside.FirstOrDefault(x => x != null && x.identifier == ModItems.AmmoCarton);
                if (carton) FtNeed(box != null, "没有盒装子弹");
                if (box != null) RunSession.DevLootTraceItems("盒里", GameBridge.CartonInventory(box).childItems);
                LootWindow.Close();
                RunSession.DevLootTraceRoom("关上", _rsR.Nodes[_rsA]);
                RunSession.DevLootTraceLuck("开箱后");
                RunSession.DevLootTraceRng("开箱后");
            });
        }


        private static void LpClear(Battle b, Pos box)
        {
            Pos stand;
            if (Beside(b, box, out stand)) return;
            Unit near = b.Units.Where(u => !u.IsAlly && !u.Down && b.Grid.Adjacent(u.Pos, box)).OrderBy(u => u.Id).FirstOrDefault();
            if (near == null) return;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    var q = new Pos(x, y);
                    if (!Free(b, q) || Math.Max(Math.Abs(q.X - box.X), Math.Abs(q.Y - box.Y)) < 3 || q == b.Entry || q == b.Exit) continue;
                    near.Pos = q;
                    return;
                }
        }




        private static void LpGate()
        {
            string p = "gate";
            LpStart(p, RsUpper, 0, false, TonightKind.None, false, "有部门卡门、落的是队长那道", r => RsGatePick(r, true));
            RsGateReady(p, true);
            LpHall(p);
            RsLeave(p, "out", "退回去", false, b => DevCmds.DownAll(false));
            FtCheck(p + "-outrest", "录：出过道", 0f, () => RunSession.DevLootTraceRng("出过道"));
            RsStop(p);
        }


        private static void LpScout()
        {
            string p = "scout";
            LpStart(p, LpScav, 0, false, TonightKind.None, true, "踩过点，挨着的两间普通房，第一间有货", LpTwoRooms);
            LpRooms(p, false, 0, RsClear);
            RsStop(p);
        }


        private static void LpPickpocket()
        {
            string p = "pick";
            LpStart(p, RsDen, 0, false, TonightKind.Pickpockets, false, "有扒手要回来、第一间有货", r =>
            {
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.TonightReturners <= 0 || !RsFight(r, n.Id) || !LpFull(n.Id)) continue;
                    int b = RsNear(r, n.Id).Where(x => x != n.Id && RsFight(r, x)).DefaultIfEmpty(-1).First();
                    int from = RsNear(r, n.Id).Where(y => y != b && y != n.Id && r.Nodes[y].Kind != RoomKind.Rest).DefaultIfEmpty(-1).First();
                    if (b < 0 || from < 0) continue;
                    _rsA = n.Id; _rsB = b; _rsFrom = from;
                    return true;
                }
                return false;
            });
            LpRooms(p, false, 0, b =>
            {
                DevCmds.DownAll(true);
                FtNeed(b.ReturnersLeft > 0, "没有要回来的扒手");
                DevCmds.ReturnNext();
                b.Player.AP = 0;
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                Unit back = b.Units.FirstOrDefault(u => u.CarriesGoods && !u.Down);
                if (back == null) { _ftBad.Add("扒手没回来"); return; }
                foreach (Unit u in b.Units) if (!u.IsAlly && u.Down) u.Body = BodyState.Unconscious;
                RsKnock(back);
                Ready(b);
                FtNeed(b.GoodsDrops().Count > 0, "带货的没算倒下");
            });
            RsStop(p);
        }
    }
}
#endif
