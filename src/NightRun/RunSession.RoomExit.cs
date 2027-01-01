using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class RunSession
    {

        private sealed class ExitRun
        {
            public Battle B;
            public RoomVisit V;
            public ExitRule R;
            public AmbushState St;
            public string BossNote;
            public bool Capture;
            public List<string> Notes;

            public TripCtx Moment;

            public int Landed;

            public Action Stopped;
            public List<Incident> Done;

            public bool Completed;
        }

        private static class RoomExit
        {

            internal static void Run(RoomVisit v)
            {
                Battle b = _battle;
                if (b == null) return;
                RoomBegin("收尾", v.Node, "");
                RoomFacts(b);
                RoomSort sort = v.Sort;
#if !NR_RELEASE


                if (sort == RoomSort.Corridor && _move.Amb != null && _move.Amb.Gate >= 0) sort = RoomSort.GateCorridor;
#endif
                var x = new ExitRun { B = b, V = v, R = ExitRules.Of(new ExitFacts(sort, b.ShedBag, b.Outcome == Outcome.PlayerDown, b.LeftAtExit)) };
                Action<ExitStep> mark = null;
#if !NR_RELEASE
                mark = s => { string n = ExitRules.Name(s); if (n != null) RoomMark("收尾", n); };
#endif
                if (!StepRun.Go(x.R.Steps, s => Do(s, x), (guard, act) => ProbeLog.Try(guard, act), mark) && x.Stopped != null) x.Stopped();
            }


            private static bool Do(ExitStep s, ExitRun x)
            {
                Battle b = x.B;
                RoomVisit v = x.V;
                RouteNode node = v.Node;
                switch (s)
                {
                    case ExitStep.CloseLoot:
                        AskQueue.Drop("离开房间");
                        LootWindow.Close();
                        return true;
                    case ExitStep.Stats:
                    {
                        BattleStats st = b.Stats;
                        ProbeLog.Section("这间房结束：" + b.Outcome + "，任务做完=" + b.ObjectiveDone);
                        ProbeLog.Line("[夜行] 回合 " + st.Rounds + "，打倒 " + st.Kills + "，被打中 " + st.EnemyHits + " 次，掉血 " + st.DamageTaken
                            + "，流血掉 " + st.BledHp + "，绷带 " + st.BandagesUsed + "，弹药 " + st.AmmoUsed + " 份，搜了 " + st.ContainersSearched + " 个箱子");
                        return true;
                    }
                    case ExitStep.Carry:

                        _state = b.Carry();
                        return true;
                    case ExitStep.Luck:
                        if (b.Hero.Needs != null && b.Hero.Needs.LuckRooms > 0 && _state.Needs != null && _state.Needs.LuckRooms == 0) _luckEnded = true;
                        return true;
                    case ExitStep.Headscarf:
                        HeadscarfWitnessWear(node, b);
                        return true;
                    case ExitStep.Hands:
                        _carried.StoreHands(_state);
                        return true;
                    case ExitStep.DataOut:
                        DataRecRoomOut(b);
                        _trip.Score.Stats.Add(b.Stats);
                        return true;
                    case ExitStep.Cells:

                        GameBridge.SyncCells(_carried); _carried.Book.Cells(CellRules.RoomOut);
                        return true;
                    case ExitStep.Armor:
                        WriteArmor();
                        return true;
                    case ExitStep.Utility:
                        ReadUtility("出房间后");
                        return true;
                    case ExitStep.Remember:

                        node.Memory = b.Remember(node.Memory);
                        CoverFinds.Forget(node, b);
                        ProbeLog.Line("[路线] 记住 #" + node.Id + "：不在的人 " + node.Memory.GoneUnits.Count + " 个，搜过的箱子 "
                            + node.Memory.SearchedContainers.Count + " 个，鼠洞还剩 " + node.Memory.Reinforcements + " 只");
                        return true;
                    case ExitStep.Alarm:
                    {

                        bool rungNow = b.AlarmRungHere;
                        Alarms.AfterRoom(_route, node, b);
                        if (node.Alarm != null) ProbeLog.Line("[警报] #" + node.Id + " 报警器：" + node.Alarm.State + (rungNow ? "，来了 " + b.AlarmArrivals + " 个增援，这一趟之后的房间人变多" : ""));
                        return true;
                    }
                    case ExitStep.AmbushFacts:

                        RouteNet.NoteRoom(node, b);
                        ProbeLog.Line("[截击] #" + node.Id + "：交火过 " + node.Fought + "（挨打 " + b.Stats.EnemyAttacks + " 次、对发现了你的人出手 " + b.HitAware + "），没消音的枪响 " + node.LoudShots
                            + " 次（这一场 " + b.LoudShots + "），拉响警报 " + node.AlarmHere + "，离开时警觉 " + node.LeaveAlert + " 格");
                        return true;
                    case ExitStep.Returners:

                        if (b.ReturnersArrived > 0)
                        {
                            Tonight.AfterRoom(node, b);
                            ProbeLog.Line("[今晚] #" + node.Id + "：回来了 " + b.ReturnersArrived + " 人，还有 " + node.TonightReturners + " 人没回来");
                        }
                        return true;
                    case ExitStep.RoomEnd:
                        TripMoments.RoomEnd.Run(StayCtx(MomentCtx(node, b, "收尾"), x.R.ChaseStay));
                        return true;
                    case ExitStep.Rep:

                        x.Done = b.Incidents();
                        RepRoomEnded(node, b, x.Done);
                        _trip.Incidents.AddRange(x.Done);
                        return true;
                    case ExitStep.Seen:
                        if (ZoneOf(node).Spotted != true) return true;
                        if (b.Stats.TheftSeen > 0 && !b.FaceHidden) _route.Seen = true;
                        if (b.Stats.TheftSeen > 0) _trip.Score.BareSeen = true;
                        if (b.CoverBlown) _trip.Score.Spotted.Add(node);
                        if (b.CoverBlown) _route.Spotted = true;
                        return true;
                    case ExitStep.Music:
                        foreach (Incident inc in x.Done) ProbeLog.Line("[声望] 记一笔：" + inc.Identity + " " + inc.FactionId + " " + inc.Kind);
                        NightMusic.RoomEnded(b);
                        return true;
                    case ExitStep.FightOver:
                        _rooms.FightOver(v);
                        return true;
                    case ExitStep.CloseView:
                        BattleView.Close();
                        return true;

                    case ExitStep.ShedSay:
                        ProbeLog.Line("[特质] 金蝉脱壳：第 " + b.Round + " 回合丢下背包里的东西撤离");
                        return true;
                    case ExitStep.ShedSayCorridor:
                        ProbeLog.Line("[特质] 金蝉脱壳：第 " + b.Round + " 回合丢下背包里的东西撤离（过道房）");
                        return true;
                    case ExitStep.MarkDone:
                        x.Completed = b.ObjectiveDone && !node.Done && !node.NeverBlocks;
                        if (x.Completed) { node.Done = true; _trip.RoomsDone++; }
                        if (b.ObjectiveDone) SendHome.Earn(node);
                        return true;
                    case ExitStep.RoomDone:
                    {
                        TripCtx c = MomentCtx(node, b, "收尾");
                        c.Completed = x.Completed;
                        TripMoments.RoomDone.Run(c);
                        x.Notes = c.Notes;
                        x.Moment = c;
                        return true;
                    }
                    case ExitStep.NoteRoom:
                    {
                        string next = Loc.T(_route.Core != null && _route.Core.Done ? "nightrun.run.next_exit" : "nightrun.run.next_choose");
                        _note = b.WasDone || node.NeverBlocks ? next
                            : node.Done ? Cat(Loc.T("nightrun.run.room_done", KindName(node)), next)
                            : Loc.T("nightrun.run.room_left", KindName(node));
                        for (int i = x.Notes.Count - 1; i >= 0; i--) _note = Cat(Loc.T(x.Notes[i]), _note);
                        _note = Cat(_note, ((MapDeals)x.Moment.Host).Take());
                        return true;
                    }
                    case ExitStep.BossCleared:


                        if (x.R.NoteNow) NoteBossCleared(b);
                        else
                        {
                            string keep = _note;
                            _note = null;
                            ProbeLog.Try("记难关房打通过（过道房）", () => NoteBossCleared(b));
                            x.BossNote = _note;
                            _note = keep;
                        }
                        return true;
                    case ExitStep.Leave:
                        _rooms.Left(v);
                        return true;
                    case ExitStep.LeaveShed:
                        _move.Amb = null; _rooms.Left(v); RouteMap.ClearHalt();
                        return true;
                    case ExitStep.LeaveCorridor:
                        x.St = _move.Amb;
                        _move.Amb = null;
                        _rooms.Left(v);
                        RouteMap.ClearHalt();
                        if (x.St == null) { x.Stopped = ShowRoute; return false; }
                        return true;
                    case ExitStep.Route:
                        ShowRoute();
                        return true;
                    case ExitStep.DevRegress:

                        if (NightRunMod.Dev) DevRegress.BeforeCapture(b);
                        return true;
                    case ExitStep.Capture:



                        x.Capture = RoomCapture.Open(b, v);
                        if (x.Moment != null) AfterMoment(x.Moment, v);
                        return true;

                    case ExitStep.FinishDown:
                        TripEnd.Finish(EndCause.Down);
                        return true;

                    case ExitStep.FinishShed:
                        TripEnd.Finish(EndCause.ShedBag);
                        return true;
                    case ExitStep.AmbushNote:
                    {

                        AmbushState st = x.St;
                        string end = x.R.End;
                        st.Rec["end"] = end;
                        st.Rec["rounds"] = b.Stats.Rounds;
                        ProbeLog.Try("记截击要看的几项（过道房）", () =>
                        {
                            bool cleared = RouteNet.NoteCorridor(_route, st.A, st.B, b, end == "passed");
                            st.Rec["cleared"] = cleared;
                            ProbeLog.Line(cleared ? "[截击] 过道房应付完了：这一趟攒的动静清零"
                                : "[截击] 过道房记到 " + NetName(st.A) + "、" + NetName(st.B) + "：交火 " + (b.Stats.EnemyAttacks > 0 || b.HitAware) + "，没消音的枪响 " + b.LoudShots + "，离开时警觉 " + b.AlertLevel + " 格");
                        });
                        ProbeLog.Line("[截击] 过道房收场：" + end);
                        return true;
                    }
                    case ExitStep.GatePassed:


                        _route.Exits[x.St.Gate].Passed = true;
                        return true;
                    case ExitStep.LandA:
                        x.Landed = x.St.A;
                        RouteNet.Land(_route, x.Landed);
                        RouteNet.Walked(_route, new List<int> { x.St.B, x.St.A });
                        return true;
                    case ExitStep.LandB:
                        x.Landed = x.St.B;
                        RouteNet.Land(_route, x.Landed);
                        RouteNet.Walked(_route, new List<int> { x.St.A, x.St.B });
                        return true;
                    case ExitStep.NoteCorridor:
                    {
                        int land = x.Landed;
                        string place = land >= 0 ? KindName(_route.Nodes[land]) : Loc.T("nightrun.route.entry");
                        DevAmbushEndKey = x.R.End == "passed" ? "nightrun.run.ambush_passed" : "nightrun.run.ambush_back";
                        _note = Loc.T(DevAmbushEndKey, place);
                        DevAmbushEndNote = _note;
                        _note = Cat(_note, x.BossNote);
                        ProbeLog.Line("[路线] 现在站在 " + NetName(RouteNet.Here(_route)) + (_route.AtEntry ? "（入口上）" : ""));
                        return true;
                    }
                    case ExitStep.NoteGate:
                    {

                        string gateName = Loc.T("nightrun.gate." + x.St.Gate);
                        _note = Loc.T("nightrun.gate.run_passed", gateName);
                        DevAmbushEndKey = "nightrun.gate.run_passed";
                        DevAmbushEndNote = _note;
                        ProbeLog.Line("[闸门] 过了出口 " + x.St.Gate + " 的闸，站在 " + NetName(RouteNet.Here(_route)));
                        return true;
                    }
                    case ExitStep.ThenLeave:
                        if (!x.Capture) { int gj = x.St.Gate; ExitAfterRoll(gj); }
                        else
                        {
                            RoomCapture.ThenLeave(x.St.Gate);
                            _note = DevAmbushEndNote = Loc.T("nightrun.gate.run_passed_capture", Loc.T("nightrun.gate." + x.St.Gate));
                            DevAmbushEndKey = "nightrun.gate.run_passed_capture";
                            _note = Cat(_note, x.BossNote);
                            ShowRoute();
                        }
                        return true;
                    case ExitStep.Flush:
                        ProbeLog.Flush();
                        return true;
                    default:
                        throw new ArgumentOutOfRangeException("s", s, "收尾的这一步没有做法");
                }
            }
        }
    }
}
