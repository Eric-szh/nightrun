#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static Route _rsR;
        private static int _rsFrom, _rsA, _rsB, _rsExit;
        private static bool _rsNeedOut;



        private static void AddRoomSteps(string suite)
        {
            KeepAfterLeave = true;
            _room = "roomsteps";
            MCheck("rs-list", "记下店里原来有的", () =>
            {
                CurrentSuite = "returnbag";
                AmResetSwitches();
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                RunSession.DevRoomTraceStart(suite == "roomstepsbig" ? "stepsbig" : "steps");
                return "对：店里原来有 " + _ftShop.Count + " 件";
            });
            _rsNeedOut = false;
            if (suite == "roomstepsbig") RsBigTrips();
            else
            {
                RsRoomTrips();
                RsHallTrips();
                RsChaseTrips();
                RsGateTrips();
                RsSpecialTrips();
                RsMoreTrips();
            }
            MCheck("rs-end", "开发开关改回来", () =>
            {
                RunSession.DevRoomTraceEnd();
                RunSession.DevDenSeen = null;
                AmResetSwitches();
                CurrentSuite = suite;
                TargetBoard.DevTonight.Clear();
                TakePerks();
                return "对";
            });
        }




        private const string RsRat = "nightrun.rat_storage", RsDen = "nightrun.thieves_den", RsCartel = "nightrun.cartel_stash", RsUpper = "nightrun.upper_storage";


        private static void RsStart(string p, string site, string perk, string want, Func<Route, bool> pick, bool insured = false)
        {
            if (_rsNeedOut) FtGoOut(p + "-out");
            _rsNeedOut = false;
            FtCheck(p + "-kit", "目标板上摆好带出门的", TillQuietBoard, () =>
            {
                FtSetup(new FtTrip { Id = p, Plot = "rs", At = site, Perk = perk, Insured = insured });
                RunSession.DevRoomTraceTrip(p);
            });
            FtCheck(p + "-go", "出发：" + want, TillRoute, () =>
            {
                for (int seed = 3000; seed < 3020; seed++)
                {
                    if (seed > 3000 && !RunSession.DevStage("board", 0)) { _ftBad.Add("摆不出目标板"); return; }
                    UnityEngine.Random.InitState(seed);
                    RunSession.DevDenSeen = true;
                    RunSession.DevSetChallenge(TargetBoard.ById(site), new string[0]);
                    RunSession.DevFateSeed((ulong)seed);
                    if (!RunSession.DevGo(site)) { _ftBad.Add("出发不了"); return; }
                    _rsR = RunSession.DevRoute;
                    _rsFrom = _rsA = _rsB = _rsExit = -1;
                    if (_rsR == null || !_rsR.Net || !pick(_rsR)) continue;
                    ProbeLog.Line("[房间步骤-摆] " + p + " 种子 " + seed + "，从 " + _rsFrom + "，#" + _rsA + "、#" + _rsB + "，出口 " + _rsExit);
                    return;
                }
                _rsR = null;
                _ftBad.Add("20 张图都不是：" + want);
            });
            FtCheck(p + "-from", "站到第一间之前那间", TillRoute, () => { if (_rsR != null && _rsFrom >= 0) FtNeed(RunSession.DevSetHere(_rsFrom), "站不过去"); });
        }


        private static void RsStop(string p)
        {
            FtCheck(p + "-stop", "这一趟录完，收起来", TillQuiet, () =>
            {
                AmResetSwitches();
                RunSession.DevCloseCapture();
                RunSession.DevAbandonRoom();
                RunSession.DevReturnDisarmed();
                RunSession.DevGroundHome();
                FtClean();
            });
        }


        private static void RsSettled(string p)
        {
            FtCheck(p + "-sum", "走到结算窗口", 0f, () =>
            {
                FtNeed(!RunSession.Active && SummaryView.IsOpen, "没走到结算窗口");
                RunSession.DevRoomTraceRest("结算");
                AmResetSwitches();
            });
            FtBack(p);
            WaitStep(p + "-settle", "等回店去向账写完", TillLedger);
            FtCheck(p + "-end", "回店清掉这一趟的", TillQuiet, () => { FtNeed(!RunSession.Active && EmporiumEntry.Instance != null, "没回到店里"); FtClean(); });
            _rsNeedOut = true;
        }




        private static void RsWalk(string p, string slug, string name, Func<int> to, bool stop = false)
        {
            FtCheck(p + "-" + slug, "点" + name, TillArrived, () =>
            {
                if (_rsR == null) { _ftBad.Add("没有路线"); return; }
                RunSession.DevGroundLossPct = 0;
                RunSession.DevBigLossPct = 0;
                RunSession.DevAmbushHold = false;
                RunSession.DevAmbushNext = null;
                RunSession.DevAmbushOff = true;
                Refill();
                FtNeed(RunSession.DevWalkTo(to()), "点不了 #" + to());
            });
            RsIn(p, slug, stop ? (bool?)null : false);
        }


        private static void RsHall(string p, string slug, string name, Func<int> to, AmbushKind? kind = AmbushKind.Fight, Action set = null)
        {
            FtCheck(p + "-" + slug + "-halt", "点" + name + "，路上被截住", TillHalted, () =>
            {
                if (_rsR == null) { _ftBad.Add("没有路线"); return; }
                _rsR.Nodes[to()].Done = true;
                RunSession.DevAmbushOff = false;
                RunSession.DevAmbushHold = true;
                RunSession.DevAmbushNext = kind;
                if (set != null) set();
                Refill();
                FtNeed(RunSession.DevWalkTo(to()), "点不了 #" + to());
            });
            RsBlack(p, slug);
        }


        private static void RsGate(string p, string slug)
        {
            FtCheck(p + "-" + slug + "-halt", "点落了闸的出口", TillHalted, () =>
            {
                if (_rsR == null) { _ftBad.Add("没有路线"); return; }
                RunSession.DevAmbushOff = false;
                RunSession.DevAmbushHold = true;
                RunSession.DevAmbushNext = null;
                Refill();
                FtNeed(RouteMap.DevWalkExit(_rsR, _rsExit), "走不到出口 " + _rsExit);
            });
            RsBlack(p, slug);
        }

        private static void RsBlack(string p, string slug)
        {
            FtCheck(p + "-" + slug + "-black", "黑屏进过道", TillCorridor, () => { FtNeed(RunSession.DevAmbushGo(), "没有停在线上的截住"); AmResetSwitches(); });
            RsIn(p, slug, true);
        }

        private static void RsIn(string p, string slug, bool? hall)
        {
            FtCheck(p + "-" + slug + "-in", hall.HasValue ? "进去了" : "停在路线图上", TillQuiet, () =>
            {
                AmResetSwitches();
                RunSession.DevRoomTraceRest(slug);
                if (!hall.HasValue) { FtNeed(RunSession.Current == null, "开了对局"); return; }
                if (RunSession.Current == null) { _ftBad.Add("没开对局"); return; }
                FtNeed(RunSession.DevInCorridor == hall.Value, "过道房 " + RunSession.DevInCorridor);
                FtNeed(Ready(RunSession.Current), _why);
                RunSession.DevFateSeen(false);
            });
        }


        private static readonly Till TillLeft = new Till { What = "走出去回到路线图或开出结算窗口", Ok = () => OnRoute() || TillSummary.Ok() };

        private static void RsLeave(string p, string slug, string name, bool far, Action<Battle> act)
        {
            FtCheck(p + "-" + slug, name, TillLeft, () =>
            {
                Battle b = RunSession.Current;
                if (b == null) { _ftBad.Add("不在对局里"); return; }
                act(b);
                RsCalm(b);
                if (RunSession.DevInCorridor) FtNeed(AmLeave(far), _why); else FtLeaveRoom();
            });
            FtCheck(p + "-" + slug + "-rest", "录：停下来的样子", TillQuiet, () => RunSession.DevRoomTraceRest(slug));
        }

        private static void RsDown(string p, Action<Battle> act)
        {
            FtCheck(p + "-down", "倒下", TillSummary, () =>
            {
                Battle b = RunSession.Current;
                if (b == null) { _ftBad.Add("不在对局里"); return; }
                act(b);
                RunSession.DevDown();
            });
            RsSettled(p);
        }

        private static void RsShed(string p, Action<Battle> act)
        {
            FtCheck(p + "-shed", "点金蝉脱壳", TillConfirm, () =>
            {
                Battle b = RunSession.Current;
                if (b == null) { _ftBad.Add("不在对局里"); return; }
                act(b);
                RsCalm(b);
                Ready(b);
                BattleView.DevRedraw();
                FtNeed(BattleView.DevPressBar("nr_icon_shed"), "没有金蝉脱壳按钮");
            });
            FtConfirm(p);
            RsSettled(p);
        }



        private static readonly Action<Battle> RsNothing = b => { };


        private static void RsCalm(Battle b) { foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware; }

        private static Unit RsFoe(Battle b, int i)
        {
            List<Unit> l = b.Units.Where(u => !u.IsAlly && !u.Down).OrderBy(u => u.Id).ToList();
            FtNeed(l.Count > i, "这间房站着的人不到 " + (i + 1) + " 个");
            return l.Count > i ? l[i] : null;
        }


        private static void RsDropGun(Battle b)
        {
            Unit u = RsFoe(b, 0);
            if (u == null) return;
            u.Gun = HeldItem.Of(GunMods.Spec("handmade_pistol", new string[0], b.Cfg));
            u.Gun2 = null;
            u.GunMods = null;
            u.Gun.Loaded = 2;
            u.SpareMags = 1;
            DevCmds.DownAll(false);
            u.LeavesGun = true;
        }


        private static void RsClear(Battle b) { RsDropGun(b); FtDone(); }


        private static void RsKnock(Unit u) { u.Down = true; u.Body = BodyState.Unconscious; }

        private static void RsTeleport(Battle b, Pos at)
        {
            if (b.Player.Pos == at) return;
            Unit on = b.UnitAt(at);
            if (on != null) { FtNeed(false, "那一格站着 #" + on.Id); return; }
            Teleport(b, at);
        }


        private static void RsChase(Battle b)
        {
            List<ChaserSquad> l = Chasers.Spawn(_rsR, b.Cfg, 1);
            if (l.Count == 0) { _ftBad.Add("追兵来不了"); return; }
            l[0].Fight = true;
            b.ChaseJoin(l[0].ForBattle(_rsR));
            BattleView.DevPump();
            BattleView.DevSettle();
            FtNeed(b.ChaserSquads().Count > 0, "追兵没走进来");
        }


        private static void RsChaseOnWay()
        {
            GateTrip.SquadsOf(_rsR).Clear();
            List<ChaserSquad> l = Chasers.Spawn(_rsR, RunSession.Cfg, 1);
            if (l.Count == 0) { _ftBad.Add("追兵来不了"); return; }
            FtNeed(l[0].Fast, "第一队不是快的，走一步未必撞得上");
            l[0].At = _rsB;
            l[0].Delay = 0;
        }


        private static void RsChased(Battle b) { FtNeed(b.ChaserSquads().Count > 0, "追兵不在这场里"); }



        private static int RsOther(RouteEdge e, int at) { return e.A == at ? e.B : e.B == at ? e.A : int.MinValue; }

        private static IEnumerable<int> RsNear(Route r, int at)
        {
            foreach (RouteEdge e in r.Edges)
            {
                int o = RsOther(e, at);
                if (o >= 0 && e.Kind == EdgeKind.Normal) yield return o;
            }
        }

        private static bool RsFight(Route r, int id)
        {
            RouteNode n = r.Nodes[id];
            return n.Kind != RoomKind.Rest && !n.Boss && !n.Core && r.RubbleGate(n) == null && n.Layout != null;
        }


        private static bool RsPair(Route r, Func<RouteNode, bool> b)
        {
            List<int> first = RsNear(r, RouteNet.EntryRef(r.Entry)).ToList();
            foreach (int a in first.Concat(r.Nodes.Select(n => n.Id).Where(x => !first.Contains(x))).ToList())
            {
                if (!RsFight(r, a)) continue;
                foreach (int x in RsNear(r, a))
                {
                    if (x == a || !b(r.Nodes[x])) continue;
                    int from = first.Contains(a) ? -1 : RsNear(r, a).Where(y => y != x && r.Nodes[y].Kind != RoomKind.Rest).DefaultIfEmpty(-2).First();
                    if (from == -2) continue;
                    _rsFrom = from; _rsA = a; _rsB = x;
                    return true;
                }
            }
            return false;
        }

        private static bool RsTwoRooms(Route r) { return RsPair(r, n => RsFight(r, n.Id)); }



        private static void RsRoomTrips()
        {

            string p = "rest";
            RsStart(p, RsRat, null, "一间普通房，旁边是休整房", r => RsPair(r, n => n.Kind == RoomKind.Rest));
            RsWalk(p, "a", "第一间", () => _rsA);
            RsLeave(p, "a1", "做完第一间，窗口开着", false, RsClear);
            RsWalk(p, "r", "休整房（窗口开着）", () => _rsB, true);
            RsWalk(p, "a2", "做完了的第一间（补给窗口开着）", () => _rsA);
            RsLeave(p, "a3", "从做完了的第一间出来", false, RsNothing);
            RsWalk(p, "r2", "休整房再来", () => _rsB, true);
            RsStop(p);


            p = "next";
            RsStart(p, RsDen, null, "挨着的两间普通房", RsTwoRooms);
            RsWalk(p, "a", "第一间", () => _rsA);
            RsLeave(p, "a1", "夺走手枪的跑掉了，偷绷带的还站着，没做完就走", false, b =>
            {
                Unit one = RsFoe(b, 0), two = RsFoe(b, 1);
                if (one == null || two == null) return;
                FtDisarm(one, 0, "手-左-自己的手枪");
                FtSteal(two, ItemKind.BasicBandage);
                one.Down = true;
                one.Escaped = true;
                one.Body = BodyState.Fled;
            });
            RsWalk(p, "a2", "同一间再进（窗口开着）", () => _rsA);
            RsLeave(p, "a3", "把他也放倒，做完", false, RsClear);
            RsWalk(p, "b", "第二间（窗口开着）", () => _rsB);
            RsLeave(p, "b1", "什么都不做就走", false, RsNothing);
            RsWalk(p, "b2", "第二间再进", () => _rsB);
            RsDown(p, b => { Unit u = RsFoe(b, 0); if (u != null) FtDisarm(u, 1, "手-右-自己的匕首"); });

            p = "shed";
            RsStart(p, RsRat, Perks.Shed, "挨着的两间普通房", RsTwoRooms);
            RsWalk(p, "a", "第一间", () => _rsA);
            RsShed(p, b => FtDone());
        }



        private static void RsHallTrips()
        {
            string p = "hall";
            RsStart(p, RsRat, null, "挨着的两间普通房", RsTwoRooms);
            RsWalk(p, "a", "第一间", () => _rsA);
            RsLeave(p, "a1", "做完第一间，窗口开着", false, RsClear);
            RsHall(p, "h1", "第二间（窗口开着）", () => _rsB);
            RsLeave(p, "h1out", "过道里一个人夺走手枪，没管他，退回去", false, b => { Unit u = RsFoe(b, 0); if (u != null) FtDisarm(u, 0, "手-左-自己的手枪"); });
            RsWalk(p, "a2", "退回以后再进第一间", () => _rsA);
            RsLeave(p, "a3", "从第一间出来", false, RsNothing);
            RsHall(p, "h2", "第二间，又截进同一段", () => _rsB);
            RsLeave(p, "h2out", "放倒他，从那头走出去，窗口开着", true, RsDropGun);
            RsWalk(p, "b", "第二间（记成做完了的，窗口开着）", () => _rsB);
            RsLeave(p, "b1", "什么都不做就走", false, RsNothing);
            RsWalk(p, "b2", "第二间再进", () => _rsB);
            RsLeave(p, "b3", "放倒、有缴获再走", false, RsClear);
            RsStop(p);

            p = "halldown";
            RsStart(p, RsRat, null, "挨着的两间普通房", RsTwoRooms);
            RsWalk(p, "a", "第一间", () => _rsA);
            RsLeave(p, "a1", "做完第一间", false, RsClear);
            RsHall(p, "h1", "第二间", () => _rsB);
            RsDown(p, b => { Unit u = RsFoe(b, 0); if (u != null) FtDisarm(u, 0, "手-左-自己的手枪"); });


            p = "ask";
            RsStart(p, RsCartel, null, "挨着的两间普通房", RsTwoRooms);
            RsWalk(p, "a", "第一间", () => _rsA);
            RsLeave(p, "a1", "做完第一间", false, RsClear);
            RsHall(p, "h1", "第二间", () => _rsB, AmbushKind.Question);
            FtCheck(p + "-ask", "被喝问着点离开（过道房不算报信，第一下就走；还在就再点一下）", TillRoute, () =>
            {
                Battle b = RunSession.Current;
                Unit u = b != null ? RsFoe(b, 0) : null;
                if (u == null) { _ftBad.Add("没有人"); return; }
                RsCalm(b);
                RsTeleport(b, b.Entry);
                CaChallenge(b, u);
                Ready(b);
                BattleView.DevRedraw();
                FtNeed(BattleView.DevPressBar("nr_icon_leave"), "没有离开按钮");
                ProbeLog.Line("[房间步骤-摆] 第一下：拦住 " + BattleView.DevLeaveArmed + "，回报的人 " + b.Reporters().Count());
                BattleView.DevRedraw();
                if (RunSession.Current != null) BattleView.DevPressBar("nr_icon_leave");
                BattleView.DevSettle();
                FtNeed(RunSession.Current == null, "还在过道里");
            });
            FtCheck(p + "-askrest", "录：停下来的样子", TillQuiet, () => RunSession.DevRoomTraceRest("ask"));
            RsStop(p);
        }


        private static void RsChaseTrips()
        {
            foreach (string how in new[] { "far", "back", "down", "shedexit", "shed" })
            {
                string h = how, p = "chase" + how;
                bool shed = h.StartsWith("shed");
                RsStart(p, RsUpper, shed ? Perks.Shed : null, "挨着的两间普通房", RsTwoRooms);
                FtCheck(p + "-set", "站在第一间（记成做完）", TillRoute, () => FtNeed(_rsR != null && RunSession.DevSetHere(_rsA), "站不过去"));
                RsHall(p, "h", "第二间", () => _rsB, null, RsChaseOnWay);
                if (h == "down") { RsDown(p, RsChased); continue; }
                if (shed)
                {
                    RsShed(p, b => { RsChased(b); RsCalm(b); RsTeleport(b, h == "shedexit" ? b.Exit : b.Entry); });
                    continue;
                }
                RsLeave(p, "out", h == "far" ? "从那头走出去" : "退回去", h == "far", RsChased);
                RsStop(p);
            }
        }




        private static bool RsGatePick(Route r, bool captain)
        {
            if (!GateTrip.On(r)) return false;
            foreach (RouteNode n in r.Nodes)
            {
                if (KeyCards.DeptOfTheme(n.Theme) <= 0 || r.RubbleGate(n) != null) continue;
                int j = GateTrip.WouldDrop(r, n.Id);
                if (j < 0 || (j == GateTrip.CaptainOf(r)) != captain || r.Exits[j].Room < 0) continue;
                int from = RsNear(r, n.Id).Where(x => x != n.Id && r.Nodes[x].Kind != RoomKind.Rest).DefaultIfEmpty(-1).First();
                if (from < 0) continue;
                _rsA = n.Id; _rsB = r.Exits[j].Room; _rsExit = j;
                return true;
            }
            return false;
        }

        private static void RsGateReady(string p, bool captain)
        {
            FtCheck(p + "-set", "闸落着，站在出口前那间", TillRoute, () =>
            {
                if (_rsR == null) return;
                _rsR.Exits[_rsExit].Closed = true;
                FtNeed(RunSession.DevSetHere(_rsB), "站不过去");
            });
            RsGate(p, "g");
        }

        private static void RsGateTrips()
        {

            string p = "gate";
            RsStart(p, RsUpper, null, "有部门卡门、落的不是队长那道", r => RsGatePick(r, false));
            FtCheck(p + "-set", "站在主题房旁边", TillRoute, () =>
            {
                if (_rsR == null) return;
                FtNeed(RunSession.DevSetHere(RsNear(_rsR, _rsA).First(x => x != _rsA && _rsR.Nodes[x].Kind != RoomKind.Rest)), "站不过去");
            });
            RsWalk(p, "a", "主题房", () => _rsA);
            RsLeave(p, "a1", "刷卡落闸，做完离开", false, b =>
            {
                string why;
                int dept = KeyCards.DeptOfTheme(_rsR.Nodes[_rsA].Theme);
                Door door = b.Doors.FirstOrDefault(d => d.CardDept == dept);
                if (door == null) { _ftBad.Add("没有部门 " + dept + " 的卡门"); return; }
                FtNeed(RunSession.DevSpawnInPocket(KeyCards.Ids[dept], out why) != null, "部门卡：" + why);
                b.Player.Keys[dept] = 1;
                DevCmds.DownAll(false);
                FtNeed(GtPutNear(b, door.Pos), "门旁边没有空格");
                FtNeed(GtDo(b, BattleAction.Swipe(door.Id, dept), out why), "刷不了：" + why);
                FtDone();
            });
            FtCheck(p + "-set2", "追兵先撤走，站到出口前那间", TillRoute, () =>
            {
                if (_rsR == null) return;
                FtNeed(_rsR.Exits[_rsExit].Closed, "闸没落");
                GateTrip.SquadsOf(_rsR).Clear();
                FtNeed(RunSession.DevSetHere(_rsB), "站不过去");
            });
            RsGate(p, "g1");
            RsLeave(p, "g1out", "退回去", false, RsNothing);
            RsGate(p, "g2");
            RsLeave(p, "g2out", "放倒、从那头走出去，有缴获（带着追兵）", true, b => { RsDropGun(b); RsChase(b); });
            FtCheck(p + "-close", "点缴获窗口的关闭，接着撤", TillSummary, () => { FtNeed(CaptureWindow.IsOpen, "缴获窗口没开"); CaptureWindow.Close(); });
            RsSettled(p);

            p = "gatenow";
            RsStart(p, RsUpper, null, "有部门卡门、落的不是队长那道", r => RsGatePick(r, false));
            RsGateReady(p, false);
            RsLeave(p, "out", "谁也没放倒，从那头走出去：没有缴获，当场撤", true, RsNothing);
            WaitStep(p + "-wait", "等结算窗口", TillSummary);
            RsSettled(p);

            p = "gatedown";
            RsStart(p, RsUpper, null, "有部门卡门、落的不是队长那道", r => RsGatePick(r, false));
            RsGateReady(p, false);
            RsDown(p, RsNothing);

            p = "gateshed";
            RsStart(p, RsUpper, Perks.Shed, "有部门卡门、落的不是队长那道", r => RsGatePick(r, false));
            RsGateReady(p, false);
            RsShed(p, RsNothing);


            foreach (string how in new[] { "down", "shed" })
            {
                p = "cap" + how;
                RsStart(p, RsUpper, how == "shed" ? Perks.Shed : null, "有部门卡门、落的是队长那道", r => RsGatePick(r, true));
                RsGateReady(p, true);
                Action<Battle> act = b => { FtNeed(b.Captain != null, "没有队长"); DevCmds.DownAll(false); };
                if (how == "down") RsDown(p, act); else RsShed(p, act);
            }
        }







        private static void RsMoreTrips()
        {
            string p = "gateshedexit";
            RsStart(p, RsUpper, Perks.Shed, "有部门卡门、落的不是队长那道", r => RsGatePick(r, false));
            RsGateReady(p, false);
            RsShed(p, b => RsTeleport(b, b.Exit));

            p = "grabdown";
            RsStart(p, RsDen, null, "挨着的两间普通房", RsTwoRooms);
            RsWalk(p, "a", "第一间", () => _rsA);
            RsLeave(p, "a1", "夺走手枪的被放倒、没跑出去，做完就走", false, b =>
            {
                Unit u = RsFoe(b, 0);
                if (u != null) FtDisarm(u, 0, "手-左-自己的手枪");
                DevCmds.DownAll(false);
                FtDone();
            });

            FtCheck(p + "-h1-halt", "直接进第二间，掷截击截住", TillHalted, () =>
            {
                if (_rsR == null) { _ftBad.Add("没有路线"); return; }
                _rsR.Nodes[_rsB].Done = true;
                RunSession.DevAmbushOff = false;
                RunSession.DevAmbushHold = true;
                RunSession.DevAmbushNext = AmbushKind.Fight;
                Refill();
                FtNeed(!RunSession.DevEnterNode(_rsB), "没截住，直接开了对局");
            });
            RsBlack(p, "h1");
            RsLeave(p, "h1out", "退回去", false, RsNothing);
            RsStop(p);
        }



        private static void RsSpecialTrips()
        {
            string p = "boss";
            RsStart(p, RsRat, null, "有难关房，旁边有普通房", r =>
            {
                foreach (RouteNode n in r.Nodes)
                {
                    if (!n.Boss || r.RubbleGate(n) != null) continue;
                    foreach (int x in RsNear(r, n.Id)) if (RsFight(r, x)) { _rsA = x; _rsB = n.Id; return true; }
                }
                return false;
            });
            FtCheck(p + "-set", "站在难关房旁边", TillRoute, () => { if (_rsR != null) FtNeed(RunSession.DevSetHere(_rsA), "站不过去"); });
            RsWalk(p, "b", "难关房", () => _rsB);
            RsLeave(p, "b1", "打通难关房，拿头奖", false, b => { DevCmds.DownAll(false); FtDone(); });
            RsWalk(p, "a", "做完了的普通房（窗口开着）", () => _rsA);
            RsLeave(p, "a1", "出来", false, RsNothing);
            RsStop(p);

            p = "rubble";
            RsStart(p, RsRat, null, "普通房旁边有一间要先过塌方", r =>
            {
                foreach (RouteEdge e in r.Edges)
                {
                    if (e.Kind != EdgeKind.Rubble || e.A < 0 || e.B < 0) continue;
                    foreach (int a in new[] { e.A, e.B })
                    {
                        int o = RsOther(e, a);
                        if (r.Nodes[a].Kind == RoomKind.Rest || r.Nodes[o].Kind == RoomKind.Rest) continue;
                        r.Nodes[a].Done = true;
                        bool gate = r.RubbleGate(r.Nodes[o]) == e;
                        r.Nodes[a].Done = false;
                        if (gate) { _rsA = a; _rsB = o; return true; }
                    }
                }
                return false;
            });
            FtCheck(p + "-set", "站在塌方旁边那间", TillRoute, () => { if (_rsR != null) FtNeed(RunSession.DevSetHere(_rsA), "站不过去"); });
            RsWalk(p, "r", "要先过塌方的那间", () => _rsB, true);
            FtCheck(p + "-crawl", "选爬过去", TillRoute, () =>
            {
                RunSession.DevAmbushOff = true;
                RunSession.DevGroundLossPct = 0;
                FtNeed(RunSession.DevRubbleCrawl(), "没停在塌方前");
            });
            RsWalk(p, "in", "爬过去以后再点那间", () => _rsB);
            RsLeave(p, "out", "做完出来（核心房没有能掉枪的人：只放倒）", false, b => { DevCmds.DownAll(false); FtDone(); });
            RsStop(p);
        }



        private static void RsDropBig(Battle b)
        {
            Unit u = RsFoe(b, 0);
            WeaponSpec wall = BgSpec(BgWall);
            if (u == null || wall == null) { FtNeed(wall != null, "没有枪匠拓展的城墙"); return; }
            u.Gun = HeldItem.Of(wall);
            u.Gun.Loaded = 1;
            u.Gun2 = null;
            u.GunMods = null;
            u.SpareMags = 1;
            DevCmds.DownAll(false);
            u.LeavesGun = true;
        }

        private static void RsBigTrips()
        {
            string p = "big";
            RsStart(p, RsRat, null, "挨着的两间普通房", r => { GameBridge.EnsureForeignGuns(RunSession.Config, true); return RsTwoRooms(r); });
            RsWalk(p, "a", "第一间", () => _rsA);
            RsLeave(p, "a1", "掉一把比地面大的，做完", false, b => { RsDropBig(b); FtDone(); });
            RsHall(p, "h1", "第二间（大件没拿，窗口开着）", () => _rsB);
            RsLeave(p, "h1out", "过道里也掉一把，退回去", false, RsDropBig);
            RsHall(p, "h2", "第二间，又截进同一段（大件没拿）", () => _rsB);
            RsLeave(p, "h2out", "退回去", false, RsNothing);
            RsWalk(p, "a2", "第一间：留着一把大件", () => _rsA);
            RsLeave(p, "a3", "出来，大件回到缴获窗口", false, RsNothing);
            RsStop(p);
        }
    }
}
#endif
