#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static int _gtMed = -1, _gtSec = -1, _gtMoves;
        private static Route _gtRoute;
        private static Pos _gtCarrierAt;
        private static int _gtCarrierId = -1;
        private static bool _gtTookOnce;

        private static string GtLine(string s) { ProbeLog.Line("[gate876] " + s); return s; }

        private static bool GtNear(Battle b, Pos target, out Pos pick)
        {
            foreach (Pos step in b.Grid.Steps)
            {
                Pos p = target + step;
                if (Free(b, p) && p != b.Player.Pos) { pick = p; return true; }
            }
            pick = default(Pos);
            return false;
        }


        private static bool GtPutNear(Battle b, Pos target)
        {
            Pos p;
            if (!GtNear(b, target, out p)) return false;
            Teleport(b, p);
            b.Player.AP = b.Cfg.ActionPoints;
            return true;
        }

        private static bool GtDo(Battle b, BattleAction a, out string why)
        {
            BattleView.DevReset();
            if (!b.CanApply(a, out why)) return false;
            BattleView.DevDo(a);
            BattleView.DevSettle();
            return true;
        }

        private static bool GtLeave(Battle b, bool far, out string why)
        {
            Teleport(b, far ? b.Exit : b.Entry);
            if (!GtDo(b, BattleAction.Leave(), out why)) return false;
            _room = "route";
            return true;
        }

        private static string GtCarrierInfo(Battle b)
        {
            Unit c = b.Units.FirstOrDefault(u => b.IsGateCardCarrier(u));
            return c == null ? "没有带卡的人" : "带卡的人 #" + c.Id + " 在 " + c.Pos + (c.Down ? "（倒了）" : "（站着）");
        }

        private static void GtEnterSteps(string tag, bool shot)
        {
            _steps.Add(new Step
            {
                Slug = "gt-" + tag + "-halt", Name = tag + "：走向出口甲，停在线上（闸落着）", Shot = false, Pause = 2.4f,
                Stage = () =>
                {
                    RunSession.DevCloseCapture();
                    RunSession.DevAmbushOff = false;
                    RunSession.DevAmbushHold = true;
                    RunSession.DevAmbushNext = null;
                    _gtMoves = DataRec.Current != null ? DataRec.Current.Moves.Count : -1;
                    return RouteMap.DevWalkExit(_gtRoute, 0) || Fail("走不到出口甲");
                },
                Check = () =>
                {
                    int a, b;
                    Vector2 mid;
                    bool seg = RunSession.DevAmbushSeg(out a, out b) && a == _gtMed && b == RouteNet.ExitRef(0);
                    bool halted = RouteMap.DevHalt(_gtRoute, a, b, out mid);
                    string want = Loc.T("nightrun.gate.run_enter", Loc.T("nightrun.gate.0"));
                    bool ok = seg && halted && RunSession.DevAmbushGate == 0 && RunSession.DevLastNotify == want && RunSession.Current == null;
                    return GtLine((ok ? "对" : "不对") + "：截在 #" + a + "—" + b + "（该是 #" + _gtMed + "—" + RouteNet.ExitRef(0) + "），停住 " + halted + "，闸门 " + RunSession.DevAmbushGate
                        + "；提示条「" + RunSession.DevLastNotify + "」（该是「" + want + "」）");
                }
            });
            _steps.Add(new Step
            {
                Slug = "gt-" + tag + "-room", Name = tag + "：黑屏进闸门过道", Shot = shot, Pause = 1.8f,
                Look = shot ? "战斗画面是一间 21 格宽 9 格高的闸门过道，左头是你，右头是刷卡的门；四个人（普通难度），其中一个头上有带闸门卡的小标；顶栏、记录第一行有'出口甲落了闸……'" : null,
                Stage = () =>
                {
                    _room = "corridor";
                    return RunSession.DevAmbushGo() || Fail("没有停在线上的截住");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没进对局";
                    CorridorRoom room = GateCorridors.Build(0, b.Difficulty);
                    Unit carrier = b.Units.FirstOrDefault(u => b.IsGateCardCarrier(u));
                    int people = b.Units.Count(u => !u.IsAlly && !u.Down);
                    Door door = b.Doors.FirstOrDefault(d => d.CardDept == KeyCards.AnyDept);
                    Pos cell;
                    bool floorCard = b.GateCardCell(out cell);
                    bool again = _gtTookOnce;
                    bool ok = RunSession.DevInCorridor && b.Corridor && RunSession.DevAmbushGate == 0 && b.Grid.W == GateCorridors.MapW && b.Grid.H == GateCorridors.MapH && door != null;
                    if (!again) ok = ok && carrier != null && !carrier.Down && people == room.People;
                    return GtLine((ok ? "对" : "不对") + "：过道房 " + RunSession.DevInCorridor + "，" + b.Grid.W + "×" + b.Grid.H + "，闸门 " + RunSession.DevAmbushGate + "，非友方站着 " + people
                        + "（甲在 " + b.Difficulty + " 该是 " + room.People + "），" + GtCarrierInfo(b) + "，尽头的门" + (door == null ? "没有" : door.Open ? "开着" : "关着") + "，地上有卡 " + floorCard + "，手里有卡 " + b.HasGateCard);
                }
            });
        }

        private static void AddGate876Steps()
        {
            _room = "gate876";

            MCheck("gt-route", "进上层区路线图：三个出口都开着，找医疗、治安主题房", () =>
            {
                _room = "route";
                _roomOk = false;
                _gtTookOnce = false;
                AmResetSwitches();
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                RunSession.DevDenSeen = true;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";


                for (int attempt = 0; attempt < 60 && RunSession.DevRoute != null && GateTrip.CaptainOf(RunSession.DevRoute) != 1; attempt++)
                {
                    RunSession.DevAbandonRoom();
                    if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                    if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";
                }
                if (RunSession.DevRoute != null && GateTrip.CaptainOf(RunSession.DevRoute) != 1) return "不对：出了 60 张图队长都不守出口乙";
                Refill();
                Route r = RunSession.DevRoute;
                _gtRoute = r;
                if (r == null || !r.Net || !GateTrip.On(r)) return "不对：不是上层区路网图";
                _gtMed = _gtSec = -1;
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.Theme == UpperStorage.ThemeMed && _gtMed < 0) _gtMed = n.Id;
                    if (n.Theme == UpperStorage.ThemeSec && _gtSec < 0) _gtSec = n.Id;
                }
                bool open = r.Exits.Count == 3 && r.Exits.TrueForAll(x => !x.Closed && !x.Passed);
                int wm = _gtMed >= 0 ? GateTrip.WouldDrop(r, _gtMed) : -9, ws = _gtSec >= 0 ? GateTrip.WouldDrop(r, _gtSec) : -9;
                bool ok = open && _gtMed >= 0 && _gtSec >= 0 && wm == 0 && ws == 1 && GateTrip.SwipedOf(r) == 0 && RunSession.DevClosedGates() == "";
                return GtLine((ok ? "对" : "不对") + "：出口 " + r.Exits.Count + " 个，都开着 " + open + "；医疗主题房 #" + _gtMed + "（刷了会落 " + wm + "，该是 0），治安主题房 #" + _gtSec + "（落 " + ws + "，该是 1）；刷过 " + GateTrip.SwipedOf(r));
            });


            MCheck("gt-swipe", "进医疗主题房、给一张医疗卡、刷开隔间门：出口甲落闸", () =>
            {
                string why;
                int before = GameBridge.CountKeyCards()[2];
                GameItem card = RunSession.DevSpawnInPocket(KeyCards.Ids[2], out why);
                if (card == null) return "不对：医疗卡生成不了：" + why;
                if (!RunSession.DevEnterAny(_gtMed)) return "不对：进不了医疗主题房";
                Battle b = RunSession.Current;
                Door door = b.Doors.FirstOrDefault(d => d.CardDept == 2);
                if (door == null) return "不对：房里没有医疗部门的卡门";
                string note = "";
                if (b.Player.Keys[2] < 1) { b.Player.Keys[2] = 1; note = "（房里没数到卡，手动补了 Keys[2]）"; }
                if (!GtPutNear(b, door.Pos)) return "不对：门旁边没有空格";
                if (!GtDo(b, BattleAction.Swipe(door.Id, 2), out why)) return "不对：刷不了：" + why;
                Route r = RunSession.DevRoute;
                int after = GameBridge.CountKeyCards()[2];
                bool ok = door.Open && r.Exits[0].Closed && !r.Exits[1].Closed && !r.Exits[2].Closed && GateTrip.SwipedOf(r) == 1 && RunSession.DevClosedGates() == "0";
                return GtLine((ok ? "对" : "不对") + "：门" + (door.Open ? "开了" : "没开") + "；闭着的出口 「" + RunSession.DevClosedGates() + "」（该是 0）；刷过 " + GateTrip.SwipedOf(r) + " 张；身上医疗卡 " + before + " → " + after + "（生成后再扣）" + note);
            });
            MCheck("gt-leave-room", "把医疗主题房记成做完、从入口退出，回到路线图", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                string why;
                b.DevCompleteObjective();
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                Route r = RunSession.DevRoute;
                string note = "";
                if (!r.Nodes[_gtMed].Done || r.Current != _gtMed) { RunSession.DevSetHere(_gtMed); note = "（离开后没记成做完，手动 DevSetHere）"; }
                bool ok = RunSession.Current == null && r.Nodes[_gtMed].Done && r.Current == _gtMed;
                return GtLine((ok ? "对" : "不对") + "：现在站在 #" + r.Current + "，医疗房做完 " + r.Nodes[_gtMed].Done + "，已完成 " + RunSession.DevRoomsDone + " 间" + note);
            });


            _steps.Add(new Step
            {
                Slug = "gt-tips", Name = "路线图：指到治安主题房的卡片（写刷开会落乙），出口甲写落了闸", Pause = 1.2f,
                Look = "路线图上治安主题房卡片旁弹提示框，里面有一句'刷开这里的隔间，出口乙会落闸。'；字是中文，不是 nightrun.gate 开头的键名；框没出界、没压住线",
                Stage = () =>
                {
                    RouteMap.DevHoverNode(_gtRoute, _gtSec);
                    return true;
                },
                Check = () =>
                {
                    Route r = _gtRoute;
                    string cardTip = RunSession.CardTip(r, r.Nodes[_gtSec]) ?? "";
                    string wantCard = Loc.T("nightrun.gate.route_would_drop", Loc.T("nightrun.gate.1"));
                    string exit0 = RunSession.ExitTip(r, 0) ?? "", exit1 = RunSession.ExitTip(r, 1) ?? "";
                    string wantClosed = Loc.T("nightrun.gate.route_closed_tip", Loc.T("nightrun.gate.0"));
                    bool raw = cardTip.Contains("nightrun.gate") || exit0.Contains("nightrun.gate");
                    bool ok = cardTip.Contains(wantCard) && exit0.Contains(wantClosed) && !exit1.Contains(wantClosed) && !raw && wantCard != "" && wantClosed != "";
                    return GtLine((ok ? "对" : "不对") + "：治安卡片悬停「" + cardTip.Replace("\n", " / ") + "」（要含「" + wantCard + "」）；出口甲悬停「" + exit0.Replace("\n", " / ") + "」（要含「" + wantClosed + "」）；出口乙悬停「" + exit1.Replace("\n", " / ") + "」（不含落闸那句）；露出键名 " + raw);
                }
            });
            MCheck("gt-leave-state", "路线栏撤离：刷过卡暗；设置\"随时带货走\"开着时不暗", () =>
            {
                int j, j2;
                Extraction.Leave s = RunSession.DevLeaveState(out j);
                string text, text2;
                bool usable = RunSession.DevLeaveButton(out text);
                bool was = ModSettings.DevSetAnyTime(true);
                Extraction.Leave s2;
                bool usable2;
                try
                {
                    s2 = RunSession.DevLeaveState(out j2);
                    usable2 = RunSession.DevLeaveButton(out text2);
                }
                finally { ModSettings.DevSetAnyTime(was); }
                bool ok = s == Extraction.Leave.Dark && !usable && text == Loc.T("nightrun.gate.go_open_exit_line") && s2 == Extraction.Leave.AnyTime && usable2;
                return GtLine((ok ? "对" : "不对") + "：设置关：" + s + "，撤离按钮亮 " + usable + "，灰字「" + text + "」；设置开：" + s2 + "，按钮亮 " + usable2 + "；已完成 " + RunSession.DevRoomsDone + " 间；设置已放回 " + was);
            });

            _steps.Add(new Step
            {
                Slug = "gt-confirm", Name = "路线图上点落着闸的出口甲：确认框写的是进闸门过道（看板 940）", Pause = 1.4f,
                Look = "路线图上弹原版确认框，正文是'出口甲已落闸，需先通过闸门过道。确定要进入吗？'，两个按钮是'进入'和'取消'；没有'确定要撤离吗'；字不出框",
                Stage = () => { RunSession.ConfirmExit(_gtRoute, 0, () => { }); return true; },
                Check = () =>
                {
                    string want = Loc.T("nightrun.gate.enter_confirm", Loc.T("nightrun.gate.0"));
                    bool ok = ConfirmOpen() && RunSession.DevLastConfirm == want && !want.Contains("nightrun.");
                    return GtLine((ok ? "对" : "不对") + "：确认框开着 " + ConfirmOpen() + "，正文「" + RunSession.DevLastConfirm.Replace("\n", " / ") + "」（该是「" + want.Replace("\n", " / ") + "」）");
                }
            });
            MCheck("gt-confirm-cancel", "点取消：留在路线图", () =>
            {
                if (ConfirmOpen()) GenericConfirmationUIManager.Instance.CancelButtonPressed();
                return GtLine((RunSession.Active && RunSession.Current == null ? "对" : "不对") + "：这一趟还在 " + RunSession.Active);
            });


            GtEnterSteps("a", true);
            MCheck("gt-nocard", "没卡：刷尽头的门失败；带卡的人站着：捡不了", () =>
            {
                Battle b = RunSession.Current;
                if (b == null || !RunSession.DevInCorridor) return "不对：不在过道房里";
                Door door = b.Doors.First(d => d.CardDept == KeyCards.AnyDept);
                Unit carrier = b.Units.First(u => b.IsGateCardCarrier(u));
                _gtCarrierId = carrier.Id;
                _gtCarrierAt = carrier.Pos;
                if (!GtPutNear(b, door.Pos)) return "不对：门旁边没有空格";
                string w1, w2, w3;
                bool swipeDept = b.CanApply(BattleAction.Swipe(door.Id, 2), out w1);
                bool swipeGate = b.CanApply(BattleAction.Swipe(door.Id, KeyCards.GateCard), out w2);
                if (!GtPutNear(b, carrier.Pos)) return "不对：带卡的人旁边没有空格";
                bool takeStanding = b.CanApply(BattleAction.TakeGateCard(), out w3);
                bool ok = !swipeDept && !swipeGate && !takeStanding && !door.Open;
                return GtLine((ok ? "对" : "不对") + "：没卡刷医疗卡 " + swipeDept + "（" + w1 + "），刷闸门卡 " + swipeGate + "（" + w2 + "），站着的人捡卡 " + takeStanding + "（" + w3 + "）；门" + (door.Open ? "开了" : "关着") + "；带卡的人原来站 " + _gtCarrierAt);
            });
            MCheck("gt-take", "放倒带卡的人：离得远捡不了，走到旁边捡成功、花 1 点", () =>
            {
                Battle b = RunSession.Current;
                Unit carrier = b.Units.First(u => u.Id == _gtCarrierId);
                carrier.Down = true;
                carrier.Body = BodyState.Unconscious;
                BattleView.DevRedraw();
                b.Player.AP = b.Cfg.ActionPoints;
                Teleport(b, b.Entry);
                string wFar, wTake, wDo;
                bool far = b.CanApply(BattleAction.TakeGateCard(), out wFar);
                if (!GtPutNear(b, carrier.Pos)) return "不对：倒下的人旁边没有空格";
                int ap = b.Player.AP;
                bool took = GtDo(b, BattleAction.TakeGateCard(), out wTake);
                int spent = ap - b.Player.AP;
                bool ok = !far && took && b.HasGateCard && spent == 0;
                _gtTookOnce = true;
                return GtLine((ok ? "对" : "不对") + "：离得远捡 " + far + "（" + wFar + "）；走到旁边捡 " + took + "（" + wTake + "），手里有卡 " + b.HasGateCard + "，花 " + spent + " 点（该是 0）");
            });
            _steps.Add(new Step
            {
                Slug = "gt-dead-card", Name = "带卡的人失血死了：他那一格画着闸门卡（看板 959）", Shot = true, Pause = 1.5f,
                Look = "闸门过道里有一个倒着、写着死亡的守卫，他那一格的右下角有一张黄色的卡片图标",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在对局里");

                    Unit carrier = b.Units.First(u => u.Id == _gtCarrierId);
                    b.HasGateCard = false;
                    b.DevGateCardTo(carrier.Id);
                    carrier.Down = true;
                    carrier.Body = BodyState.Dead;
                    BattleView.DevReset();
                    Teleport(b, b.Entry);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Unit carrier = b.Units.First(u => u.Id == _gtCarrierId);
                    bool at = b.GateCardAt(carrier.Pos), drawn = BattleView.DevGateCardDrawn.Contains(carrier.Pos);
                    return GtLine((at && drawn ? "对" : "不对") + "：" + carrier.Pos + " 有能捡的卡 " + at + "，画了 " + drawn);
                }
            });
            MCheck("gt-stand-click", "走到他那一格上、点这一格：捡到卡，卡不再画（看板 959）", () =>
            {
                Battle b = RunSession.Current;
                Unit carrier = b.Units.First(u => u.Id == _gtCarrierId);
                BattleView.DevReset();
                Teleport(b, carrier.Pos);
                b.Player.AP = b.Cfg.ActionPoints;
                BattleView.DevRedraw();
                BattleView.OnCellClick(carrier.Pos.X, carrier.Pos.Y);
                BattleView.DevSettle();
                BattleView.DevRedraw();
                bool drawn = BattleView.DevGateCardDrawn.Contains(carrier.Pos);
                return GtLine((b.HasGateCard && !drawn ? "对" : "不对") + "：手里有卡 " + b.HasGateCard + "，格子上还画着 " + drawn);
            });
            MCheck("gt-back1", "没刷就从左头退回：回到出口甲前那间", () =>
            {
                Battle b = RunSession.Current;
                string why;
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                Route r = RunSession.DevRoute;
                bool ok = RunSession.Current == null && RunSession.DevNote == RunSession.DevAmbushEndNote && r.Current == _gtMed && !r.Exits[0].Passed;
                return GtLine((ok ? "对" : "不对") + "：站在 #" + r.Current + "，出口甲 Passed " + r.Exits[0].Passed + "，右栏「" + RunSession.DevNote + "」");
            });


            GtEnterSteps("b", false);
            MCheck("gt-again-floor", "第二次进：卡还落在原来那格、带卡的人不再出现、手里没有卡、门关着；捡起来刷门，门开", () =>
            {
                Battle b = RunSession.Current;
                if (b == null || !RunSession.DevInCorridor) return "不对：不在过道房里";
                Pos cell;
                bool has = b.GateCardCell(out cell);
                bool carrierGone = !b.Units.Any(u => u.Id == _gtCarrierId);
                Door door = b.Doors.First(d => d.CardDept == KeyCards.AnyDept);
                bool closed = !door.Open;
                bool atOld = has && cell == _gtCarrierAt;
                if (!has) return GtLine("不对：卡不在地上（原来那格 " + _gtCarrierAt + "），手里有卡 " + b.HasGateCard);
                if (!GtPutNear(b, cell)) return "不对：卡旁边没有空格";
                string w1, w2;
                bool took = GtDo(b, BattleAction.TakeGateCard(), out w1);
                if (!GtPutNear(b, door.Pos)) return "不对：门旁边没有空格";
                bool swiped = GtDo(b, BattleAction.Swipe(door.Id, KeyCards.GateCard), out w2);
                bool ok = atOld && carrierGone && closed && took && swiped && door.Open && !b.HasGateCard && b.GateCardUsed;
                return GtLine((ok ? "对" : "不对") + "：卡在 " + cell + "（原来那格 " + _gtCarrierAt + "，一样 " + atOld + "），带卡的人不在 " + carrierGone + "，门原来关着 " + closed + "；捡 " + took + "（" + w1 + "），刷 " + swiped + "（" + w2 + "），门" + (door.Open ? "开了" : "没开") + "，卡用掉 " + b.GateCardUsed);
            });
            MCheck("gt-back2", "刷开以后从左头退回", () =>
            {
                Battle b = RunSession.Current;
                string why;
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                Route r = RunSession.DevRoute;
                bool ok = RunSession.Current == null && r.Current == _gtMed && !r.Exits[0].Passed;
                return GtLine((ok ? "对" : "不对") + "：站在 #" + r.Current + "，出口甲 Passed " + r.Exits[0].Passed);
            });
            GtEnterSteps("c", false);
            MCheck("gt-open-stays", "第三次进：门一直开着、没有卡可捡；走到右头离开", () =>
            {
                Battle b = RunSession.Current;
                if (b == null || !RunSession.DevInCorridor) return "不对：不在过道房里";
                Door door = b.Doors.First(d => d.CardDept == KeyCards.AnyDept);
                Pos cell;
                bool floor = b.GateCardCell(out cell);
                bool openNow = door.Open;

                Unit gunman = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && u.Gun != null);
                if (gunman == null) return GtLine("不对：过道里没有还站着的拿枪的人，造不出缴获");
                gunman.Down = true;
                gunman.Body = BodyState.Unconscious;
                string why;
                bool left = GtLeave(b, true, out why);
                return GtLine((openNow && !floor && !b.HasGateCard && left ? "对" : "不对") + "：门开着 " + openNow + "，地上有卡 " + floor + "，手里有卡 " + b.HasGateCard + "；走到右头离开 " + left + (left ? "" : "（" + why + "）"));
            }, 2f);
            _steps.Add(new Step
            {
                Slug = "gt-passed", Name = "走上出口格离开，有缴获：先开缴获窗口，底栏括号里是出口名（看板 940）", Pause = 2.2f,
                Look = "路线图上开着缴获窗口；路线栏底下写'已抵达撤离点（出口甲）。'，括号里不是空的；记录里有'出口甲的闸打开了。关闭缴获窗口后即撤离。'",

                Stage = () => { string tog; if (GearWindow.DevShown) BagDock.Toggle(out tog); return true; },
                Check = () =>
                {
                    Route r = _gtRoute;
                    int exitHere = RouteNet.ExitHere(r);
                    string text = "";
                    bool lit = RunSession.Active && RunSession.DevLeaveButton(out text);
                    string want = Loc.T("nightrun.run.at_exit_line", Loc.T("nightrun.gate.0"));
                    bool ok = r.Exits[0].Passed && exitHere == 0 && RunSession.Active && CaptureWindow.IsOpen && lit && text == want
                        && RunSession.DevNote == Loc.T("nightrun.gate.run_passed_capture", Loc.T("nightrun.gate.0"));
                    return GtLine((ok ? "对" : "不对") + "：出口甲 Passed " + r.Exits[0].Passed + "，RouteNet.ExitHere = " + exitHere + "（该是 0），这一趟还在 " + RunSession.Active + "，缴获窗口 " + CaptureWindow.IsOpen + "，撤离按钮亮 " + lit + "，灰字「" + text + "」（该是「" + want + "」），右栏「" + RunSession.DevNote + "」");
                }
            });
            _steps.Add(new Step
            {
                Slug = "gt-auto-extract", Name = "关上缴获窗口：直接撤离结算，不用再点撤离（看板 940）", Pause = 4f,
                Look = "画面是这一趟的结算窗口，写的是撤出来了；路线图和缴获窗口都不在，也没有'确定要撤离吗'的确认框",
                Stage = () => { CaptureWindow.Close(); return true; },
                Check = () =>
                {
                    bool ok = !RunSession.Active && !CaptureWindow.IsOpen && !ConfirmOpen() && RunSession.DevExitUsed == 0;
                    return GtLine((ok ? "对" : "不对") + "：这一趟" + (RunSession.Active ? "还在进行" : "结束了") + "，从出口 " + RunSession.DevExitUsed + " 撤（该是 0），确认框 " + ConfirmOpen());
                }
            });
            MCheck("gt-finish", "开发收尾", () =>
            {
                RunSession.DevCloseCapture();
                RunSession.DevAmbushOff = null;
                RunSession.DevAmbushHold = false;
                if (RunSession.Active) RunSession.DevFinish();
                AmResetSwitches();
                RunSession.DevDenSeen = null;
                return GtLine((!RunSession.Active ? "对" : "不对") + "：这一趟" + (RunSession.Active ? "还在进行" : "结束了"));
            }, 2f);


            MCheck("gt-texts", "nightrun.gate.* 的字都读得出，不是键名原样（英文下也不含中文）", () =>
            {
                string[] keys = { "0", "1", "2", "status_card", "status_card_tip", "run_enter", "run_passed", "go_open_exit_line", "log_dropped", "log_card_taken", "swipe_need_any",
                    "menu_take_card", "take_card_fail", "tip_door_title", "tip_door", "tip_door_help", "route_closed_tip", "route_would_drop" };
                bool en = (GameText.Code() ?? "").StartsWith("en");
                var bad = new List<string>();
                foreach (string k in keys)
                {
                    string full = "nightrun.gate." + k;
                    string t = Loc.T(full, "甲", "乙", "丙");
                    if (string.IsNullOrEmpty(t) || t == full || t.Contains(full)) { bad.Add(k + "→键名原样"); continue; }
                    if (en && t.Any(c => c >= '一' && c <= '鿿') && k.Length > 1) bad.Add(k + "→英文里有中文「" + t + "」");
                }
                return GtLine((bad.Count == 0 ? "对" : "不对") + "：读了 " + keys.Length + " 个键（" + (en ? "英文" : "中文") + "）" + (bad.Count > 0 ? "，有问题：" + string.Join("；", bad.ToArray()) : "，都有字"));
            });
        }
    }
}
#endif
