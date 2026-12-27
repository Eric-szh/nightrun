#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static Route _scRoute;
        private static int _scGate = -1, _scCap = -1, _scOther = -1;
        private static string _scSaid;


        private static Door ScPassDoor(Battle b) { return b.Doors.FirstOrDefault(d => d.CardDept == KeyCards.PassDept); }

        private static string ScLine(string s) { ProbeLog.Line("[security930] " + s); return s; }

        private static int ScRoomFor(Route r, int gate)
        {
            foreach (RouteNode n in r.Nodes)
                if (KeyCards.DeptOfTheme(n.Theme) > 0 && GateTrip.WouldDrop(r, n.Id) == gate) return n.Id;
            return -1;
        }


        private static string ScFind()
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                RunSession.DevDenSeen = true;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";
                Refill();
                Route r = RunSession.DevRoute;
                if (r == null || !GateTrip.On(r)) return "不对：不是上层区路网图";
                int cg = GateTrip.CaptainOf(r);
                _scCap = ScRoomFor(r, cg);
                _scOther = -1;
                for (int j = 0; j < r.Exits.Count && _scOther < 0; j++)
                    if (j != cg) _scOther = ScRoomFor(r, j);
                if (_scCap < 0 || _scOther < 0) continue;

                RouteExit first = r.Exits[GateTrip.WouldDrop(r, _scOther)];
                first.Closed = true;
                bool still = GateTrip.WouldDrop(r, _scCap) == cg;
                first.Closed = false;
                if (!still) continue;
                _scRoute = r;
                _scGate = cg;
                return null;
            }
            return "不对：出了 60 张图都凑不出先落别的闸再落队长那道";
        }

        private static string ScSwipe(int room)
        {
            if (!RunSession.DevEnterAny(room)) return "进不了 #" + room;
            Battle b = RunSession.Current;
            int dept = KeyCards.DeptOfTheme(_scRoute.Nodes[room].Theme);
            Door door = b.Doors.FirstOrDefault(d => d.CardDept == dept);
            if (door == null) return "#" + room + " 里没有部门 " + dept + " 的卡门";
            if (b.Player.Keys[dept] < 1)
            {
                string w0;
                if (RunSession.DevSpawnInPocket(KeyCards.Ids[dept], out w0) == null) return "部门卡生成不了：" + w0;
                b.Player.Keys[dept] = 1;
            }
            if (!GtPutNear(b, door.Pos)) return "门旁边没有空格";
            string why;
            if (!GtDo(b, BattleAction.Swipe(door.Id, dept), out why)) return "刷不了：" + why;
            _scSaid = RunSession.DevLastNotify;
            b.DevCompleteObjective();
            if (!GtLeave(b, false, out why)) return "离开不了：" + why;
            if (!_scRoute.Nodes[room].Done || _scRoute.Current != room) RunSession.DevSetHere(room);
            RunSession.DevCloseCapture();
            return null;
        }

        private static Container ScCabinet(Battle b)
        {
            int i = UpperSecurity.BoxIndex(_scRoute);
            return b.Containers.FirstOrDefault(c => c.Id == i);
        }

        private static void AddSecurity930Steps()
        {
            _room = "security930";
            MsgListen();

            _steps.Add(new Step
            {
                Slug = "sc-path", Name = "安保室是服务区外面 A 房时：竖墙的缺口没被安保柜堵上，每块地面都走得到", Pause = 2f,
                Look = "房里两道竖墙各有缺口；右边那道墙最上面一排的缺口是空地，安保柜在缺口右边隔一格的地方、不在缺口里；右半间的酒柜旁边走得过去",
                Stage = () =>
                {
                    _room = "security";
                    RoomLayout want = Sites.UpperSite.Group("ser_out").Layouts[0];
                    for (int attempt = 0; attempt < 80; attempt++)
                    {
                        RunSession.DevAbandonRoom();
                        RunSession.DevCloseCapture();
                        if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                        RunSession.DevDenSeen = true;
                        RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                        if (!RunSession.DevGo(Sites.UpperId)) return Fail("出发不了");
                        Route r = RunSession.DevRoute;
                        if (GateTrip.SecurityRoomOf(r) < 0 || r.Nodes[GateTrip.SecurityRoomOf(r)].Layout.Origin != want) continue;
                        _scRoute = r;
                        if (!RunSession.DevEnterAny(GateTrip.SecurityRoomOf(r))) return Fail("进不了安保室");
                        foreach (Unit u in RunSession.Current.Units)
                            if (!u.IsAlly) { u.Down = true; u.Body = BodyState.Unconscious; }
                        BattleView.DevRedraw();
                        return true;
                    }
                    return Fail("出了 80 张图安保室都不是服务区外面 A");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    int[] d = b.Grid.Flood(b.Player.Pos, q => false, 9999, null);
                    int floor = 0, cut = 0;
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        if (!b.Grid.Walkable(b.Grid.At(i))) continue;
                        floor++;
                        if (d[i] < 0) cut++;
                    }
                    Container c = ScCabinet(b);
                    bool ok = floor > 0 && cut == 0 && c != null;
                    return ScLine((ok ? "对" : "不对") + "：地面 " + floor + " 格，走不到 " + cut + " 格，安保柜在 " + (c == null ? "没有" : c.Pos.ToString()));
                }
            });
            MCheck("sc-path-end", "离开这间房", () =>
            {
                RunSession.DevPrizeRoll = 0;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                return ScLine("对：回到路线图");
            });
            _steps.Add(new Step
            {
                Slug = "sc-route", Name = "刚出发的路线图：队长那道出口有盾徽，安保室卡片有暗的门禁卡小标", Pause = 2f,
                Look = "路线图上有一张标题写'安保室'的房间卡，标题栏右端有一张压暗的小门禁卡图标；三个出口里恰好一个出口圈的右上角有一枚金色带红星的盾徽；没有'难关'两个字；图标不压字、不出界",
                Stage = () =>
                {
                    _room = "route";
                    _roomOk = false;
                    AmResetSwitches();
                    RouteMap.DevCaptainBadges = 0;
                    RouteMap.DevCaptainLocks = 0;
                    RouteMap.DevPassBadge = "";
                    string e = ScFind();
                    return e == null || Fail(e);
                },
                Check = () =>
                {
                    Route r = _scRoute;
                    string tip = RouteMap.DevHoverCaptainBadge() ?? "";
                    string want = Loc.T("nightrun.captain.route_tip", Loc.T("nightrun.gate." + _scGate));
                    bool ok = GateTrip.SecurityRoomOf(r) >= 0 && RouteMap.DevCaptainBadges > 0 && RouteMap.DevCaptainLocks == 0 && RouteMap.DevPassBadge == "暗" && tip.Contains(want) && UpperSecurity.CardState(r) == 0;
                    return ScLine((ok ? "对" : "不对") + "：队长守出口 " + _scGate + "，安保室 #" + GateTrip.SecurityRoomOf(r) + "，盾徽画过 " + RouteMap.DevCaptainBadges + " 次，难关 " + RouteMap.DevCaptainLocks + "，门禁卡小标「" + RouteMap.DevPassBadge + "」，指盾徽「" + tip.Replace("\n", " / ") + "」");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-empty", Name = "落闸前进安保室：柜子封着、点不开，弹一条提示", Pause = 1.6f,
                Look = "房里有一只铁板门、横一道杠、带锁的封死的柜子（看不到门禁卡）；画面上有一条提示'安保室的柜子被机械锁牢牢锁住，紧急时刻才会开启。'",
                Stage = () =>
                {
                    _room = "security";
                    if (!RunSession.DevEnterAny(GateTrip.SecurityRoomOf(_scRoute))) return Fail("进不了安保室");
                    Battle b = RunSession.Current;
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly) { u.Down = true; u.Body = BodyState.Unconscious; }
                    Container c = ScCabinet(b);
                    if (c == null) return Fail("房里没有安保柜");
                    if (!GtPutNear(b, c.Pos)) return Fail("安保柜旁边没有空格");
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Container c = ScCabinet(RunSession.Current);
                    int left = RunSession.DevBoxLeft(c.Id).Count;
                    string art = BattleView.CrateKey(c), said = RunSession.DevLastNotify;
                    bool ok = c.Emptied && left == 0 && art == "nr_upbox_security_sealed" && said == Loc.T("nightrun.security.toast_sealed");
                    return ScLine((ok ? "对" : "不对") + "：安保柜里 " + left + " 件，点不开 " + c.Emptied + "，图 " + art + "，提示条「" + said + "」");
                }
            });
            MCheck("sc-empty-leave", "离开安保室", () =>
            {
                Battle b = RunSession.Current;
                b.DevCompleteObjective();
                string why;
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                RunSession.DevCloseCapture();
                return ScLine("对：回到路线图");
            });
            _steps.Add(new Step
            {
                Slug = "sc-other", Name = "先落一道不是队长守的闸：那把锁不写难关，柜子还是空的", Pause = 2f,
                Look = "路线图上有一道出口落了闸（线上一把红锁），锁旁边没有'难关'两个字；安保室卡片的门禁卡小标还是暗的",
                Stage = () =>
                {
                    RouteMap.DevCaptainLocks = 0;
                    string e = ScSwipe(_scOther);
                    return e == null || Fail(e);
                },
                Check = () =>
                {
                    Route r = _scRoute;
                    int i = UpperSecurity.BoxIndex(r);
                    bool ok = !r.Exits[_scGate].Closed && r.Exits.Exists(x => x.Closed) && UpperSecurity.CardState(r) == 0 && RouteMap.DevCaptainLocks == 0 && RouteMap.DevPassBadge == "暗";
                    return ScLine((ok ? "对" : "不对") + "：落了「" + RunSession.DevClosedGates() + "」，队长守 " + _scGate + "，门禁卡状态 " + UpperSecurity.CardState(r) + "（箱子 " + i + "），难关画过 " + RouteMap.DevCaptainLocks + "，小标「" + RouteMap.DevPassBadge + "」");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-armed", Name = "队长那道闸落下：锁旁边写难关，安保室写门禁卡在这里", Pause = 2f,
                Look = "路线图上队长那道出口（有金色盾徽的那个）前面的红锁旁边有红框红字'难关'，框不压别的字和卡片、不出界；安保室卡片上写'门禁卡在这里'，标题栏右端的门禁卡小标是亮的",
                Stage = () =>
                {
                    RouteMap.DevCaptainLocks = 0;
                    string e = ScSwipe(_scCap);
                    return e == null || Fail(e);
                },
                Check = () =>
                {
                    Route r = _scRoute;
                    string want = Loc.T("nightrun.security.toast_need_pass", Loc.T("nightrun.gate." + _scGate));
                    bool ok = r.Exits[_scGate].Closed && UpperSecurity.CardState(r) == 1 && RouteMap.DevCaptainLocks > 0 && RouteMap.DevPassBadge == "亮" && _scSaid == want;
                    return ScLine((ok ? "对" : "不对") + "：落了「" + RunSession.DevClosedGates() + "」，队长守 " + _scGate + "，门禁卡状态 " + UpperSecurity.CardState(r) + "，难关画过 " + RouteMap.DevCaptainLocks + "，小标「" + RouteMap.DevPassBadge + "」，刷卡那一下的提示条「" + _scSaid + "」（该是「" + want + "」）");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-take", Name = "进安保室，搜安保柜：里面是一张门禁卡", Pause = 1.8f,
                Look = "战斗画面里开着安保柜的物品窗口，里面有一张门禁卡（白底红抬头的小卡）",
                Stage = () =>
                {
                    _room = "security";
                    if (!RunSession.DevEnterAny(GateTrip.SecurityRoomOf(_scRoute))) return Fail("进不了安保室");
                    Battle b = RunSession.Current;
                    Container c = ScCabinet(b);
                    if (c == null || c.Emptied) return Fail("安保柜没有或当成搜空了");
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly) { u.Down = true; u.Body = BodyState.Unconscious; }
                    RunSession.DevLoadoutClearGround();
                    if (!GtPutNear(b, c.Pos)) return Fail("安保柜旁边没有空格");
                    string why;
                    return GtDo(b, BattleAction.Search(c.Id), out why) || Fail("搜不了：" + why);
                },
                Check = () =>
                {
                    string want = Loc.T("nightrun.security.toast_need_pass", Loc.T("nightrun.gate." + _scGate));
                    bool ok = RunSession.Current != null && LootWindow.IsOpen && RunSession.DevLastNotify == want;
                    return ScLine((ok ? "对" : "不对") + "：安保柜的物品窗口开着 " + LootWindow.IsOpen + "（里面是不是门禁卡看截图和下一步），进门的提示条「" + RunSession.DevLastNotify + "」");
                }
            });
            MCheck("sc-took", "拿走门禁卡、离开安保室：路线上记成已取", () =>
            {
                Battle b = RunSession.Current;
                int took = LootWindow.DevTakeAll();
                LootWindow.Close();
                string why;
                b.DevCompleteObjective();
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                string note = "";
                if (GameBridge.CountKeyCards()[KeyCards.PassCard] < 1)
                {
                    note = "（拿到了地上，另放一张进口袋给后面用）";
                    string w0;
                    if (RunSession.DevSpawnInPocket(KeyCards.PassId, out w0) == null) return "不对：门禁卡放不进口袋：" + w0;
                }
                bool ok = took > 0 && UpperSecurity.CardState(_scRoute) == 2;
                return ScLine((ok ? "对" : "不对") + "：拿了 " + took + " 件，门禁卡状态 " + UpperSecurity.CardState(_scRoute) + "（该是 2），身上 " + GameBridge.CountKeyCards()[KeyCards.PassCard] + " 张" + note);
            }, 1.5f);
            _steps.Add(new Step
            {
                Slug = "sc-halt", Name = "走向队长那道出口，停在线上", Shot = false, Pause = 2.6f,
                Stage = () =>
                {
                    RunSession.DevCloseCapture();
                    RunSession.DevAmbushOff = false;
                    RunSession.DevAmbushHold = true;
                    RunSession.DevAmbushNext = null;
                    RunSession.DevSetHere(_scRoute.Exits[_scGate].Room);
                    return RouteMap.DevWalkExit(_scRoute, _scGate) || Fail("走不到队长那道出口");
                },
                Check = () =>
                {
                    bool ok = RunSession.DevAmbushGate == _scGate && RunSession.Current == null;
                    return ScLine((ok ? "对" : "不对") + "：截在闸门 " + RunSession.DevAmbushGate + "（该是 " + _scGate + "）");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-corridor", Name = "黑屏进队长那道闸的过道", Shot = false, Pause = 2.4f,
                Stage = () =>
                {
                    _room = "corridor";
                    return RunSession.DevAmbushGo() || Fail("没有停在线上的截住");
                },
                Check = () =>
                {
                    bool ok = RunSession.Current != null && RunSession.DevInCorridor;
                    return ScLine((ok ? "对" : "不对") + "：进了过道 " + ok);
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-door", Name = "队长那道闸里，身上只有部门卡和指挥卡时点尽头的门", Pause = 1.8f,
                Look = "闸门过道里，门外右边多接一截小间、里面贴墙一只箱子；顶栏和底下的提示都写'需要安保室的门禁卡'；门是关着的",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("没进对局");
                    Door door = ScPassDoor(b);
                    if (door == null) return Fail("没有只认门禁卡的门");
                    if (!GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    for (int k = 1; k < KeyCards.Count; k++) b.Player.Keys[k] = 1;
                    b.Player.Keys[KeyCards.PassCard] = 0;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevClick(door.Pos.X, door.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || !RunSession.DevInCorridor) return "不对：不在过道房里";
                    Door door = ScPassDoor(b);
                    string bad = "";
                    string why;
                    for (int k = 1; k < KeyCards.Slots; k++)
                        if (k != KeyCards.PassCard && b.CanApply(BattleAction.Swipe(door.Id, k), out why)) bad += " " + k;
                    int people = b.Units.Count(u => !u.IsAlly && !u.Down);
                    bool locked = b.Containers.Any(c => c.CardLocked);
                    string top = BattleView.DevTopLine;
                    bool ok = bad == "" && !door.Open && locked && b.CaptainCardRoom && top.Contains(Loc.T("nightrun.security.door_locked"));
                    return ScLine((ok ? "对" : "不对") + "：刷得开的别的卡「" + bad + "」，门" + (door.Open ? "开了" : "关着") + "，有上锁的头奖箱 " + locked + "，队长房 " + b.CaptainCardRoom + "，站着的人 " + people + "，顶栏「" + top + "」");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-door-pass", Name = "身上有门禁卡时的顶栏（看板 1398）", Pause = 1.8f,
                Look = "门还关着，顶栏写'刷卡打开尽头的门'",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    b.Player.Keys[KeyCards.PassCard] = 1;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Door door = ScPassDoor(b);
                    string top = BattleView.DevTopLine;
                    bool ok = !door.Open && top.Contains(Loc.T("nightrun.gate.obj_corridor"));
                    b.Player.Keys[KeyCards.PassCard] = 0;
                    return ScLine((ok ? "对" : "不对") + "：有门禁卡，门" + (door.Open ? "开了" : "关着") + "，顶栏「" + top + "」");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-captain", Name = "走到队长旁边，指着他头上那一排：名字、小标、回应卡（看板 965）", Pause = 1.8f,
                Look = "队长身子外面描一圈金色、别的雇佣兵没有；他头上有一只眼睛加'移动反制 / 攻击反制 / 物品反制'里的一个，状态一排有金色盾形小标；旁边弹出和意图小卡同一种的小卡，写着盯什么、他怎么回应，字不出框、不压字",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    Unit cap = b.Captain;
                    if (cap == null || cap.Down) return Fail("房里没有站着的队长");
                    if (!GtPutNear(b, cap.Pos)) return Fail("队长旁边没有空格");
                    if (!ScCaptainCard(b, cap, CardKind.SeekFire, b.CaptainMask != 0 ? b.CaptainMask : 1)) return Fail("队长没抽到指定的意图卡");
                    BattleView.DevCaptainOutlined = 0;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return BattleView.DevHeadTip(cap) || Fail("队长头上没有能指的意图一排");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Unit cap = b.Captain;
                    CaptainCard c = Battle.CaptainCardsOf(b.CaptainMask).First();
                    string name = Loc.T("nightrun.captain.name"), fx = Loc.T("nightrun.captain.fx" + (int)c, b.CaptainRushCellsNow);
                    string head = BattleView.DevCaptainHead(cap), card = BattleView.DevStatusTip ?? "", tip = BattleView.DevCaptainTip(cap);
                    bool badge = StatusList.Other(b, cap).Any(e => e.Key == "captain" && e.Name == name && e.Icon == "nr_icon_captain");
                    bool art = Art.Get("nr_icon_captain") != null;
                    Unit mate = b.Units.FirstOrDefault(u => !u.IsAlly && u != cap);
                    bool only = mate == null || !StatusList.Other(b, mate).Any(e => e.Key == "captain");
                    bool ok = tip.Contains("<b>" + name + "</b>") && badge && art && only && BattleView.DevCaptainOutlined > 0
                        && head.Contains("witness") && head.Contains(ScCounterIcon(c)) && card.Contains(fx) && tip.Contains(fx);
                    return ScLine((ok ? "对" : "不对") + "：小标 " + badge + "（图 " + art + "，只在他头上 " + only + "），金边 " + BattleView.DevCaptainOutlined + " 次，头上「" + head + "」，小卡「" + card.Replace("\n", " / ") + "」，说明框「" + tip.Replace("\n", " / ") + "」");
                }
            });
            foreach (int mask in new[] { 3, 7 })
            {
                int eyes = mask;
                _steps.Add(new Step
                {
                    Slug = eyes == 3 ? "sc-captain-two" : "sc-captain-three", Name = "队长头上意图卡接" + (eyes == 3 ? "两种" : "三种") + "反制，指着那一排（看板 1130）", Pause = 1.8f,
                    Look = "队长头上先是靴子和准心（意图卡），第二行是眼睛加反制图标，两行都看得清、不压血条和别人；旁边小卡上半是意图卡、下半是反制几行，字不出框",
                    Stage = () =>
                    {
                        Battle b = RunSession.Current;
                        Unit cap = b.Captain;
                        if (!ScCaptainCard(b, cap, CardKind.SeekFire, eyes)) return Fail("队长没抽到指定的意图卡");
                        BattleView.DevReset();
                        BattleView.DevRedraw();
                        return BattleView.DevHeadTip(cap) || Fail("队长头上没有能指的意图一排");
                    },
                    Check = () =>
                    {
                        Battle b = RunSession.Current;
                        Unit cap = b.Captain;
                        string head = BattleView.DevCaptainHead(cap), card = BattleView.DevStatusTip ?? "", tip = BattleView.DevCaptainTip(cap);
                        string name = BattleView.CardName(cap, CardKind.SeekFire);
                        bool ok = card.Contains(name) && card.IndexOf(name, System.StringComparison.Ordinal) < card.IndexOf(Loc.T("nightrun.captain.card0"), System.StringComparison.Ordinal);
                        foreach (CaptainCard c in Battle.CaptainCardsOf(eyes))
                            ok = ok && head.Contains(ScCounterIcon(c)) && card.Contains(Loc.T("nightrun.captain.fx" + (int)c, b.CaptainRushCellsNow));
                        return ScLine((ok ? "对" : "不对") + "：头上「" + head + "」，小卡「" + card.Replace("\n", " / ") + "」，说明框「" + tip.Replace("\n", " / ") + "」");
                    }
                });
            }
            MCheck("sc-captain-waiting", "队长头上两行时停下来等回复：“……”的底板只有一行高（看板 1299）", () =>
            {
                Unit cap = RunSession.Current.Captain;
                float waiting = BattleView.DevThinkingActsH(cap), one = BattleView.DevOneActsH;
                return ScLine((Math.Abs(waiting - one) < 0.01f ? "对" : "不对") + "：等回复时底板高 " + waiting + "，一行是 " + one);
            });
            _steps.Add(new Step
            {
                Slug = "sc-captain-reckon", Name = "队长亮清算：走一步，准心后面的数当场加 1（看板 1130）", Pause = 1.8f,
                Look = "队长头上只有准心加'×1'，没有眼睛；旁边小卡是'清算'，写着怎么记数、打不到就作废",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    Unit cap = b.Captain;
                    if (!ScCaptainCard(b, cap, CardKind.CaptainReckon, 7)) return Fail("队长没抽到清算（弹匣 " + (cap.Gun != null ? cap.Gun.Loaded : 0) + "）");
                    b.Player.AP = b.Cfg.ActionPoints;
                    string why;
                    bool moved = false;
                    foreach (Pos step in b.Grid.Steps)
                        if (GtDo(b, BattleAction.Move(b.Player.Pos + step), out why)) { moved = true; break; }
                    if (!moved) return Fail("四面都走不了");
                    BattleView.DevRedraw();
                    return BattleView.DevHeadTip(cap) || Fail("队长头上没有能指的意图一排");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Unit cap = b.Captain;
                    string head = BattleView.DevCaptainHead(cap), card = BattleView.DevStatusTip ?? "", tip = BattleView.DevCaptainTip(cap);
                    bool ok = b.CaptainCount == 1 && tip.Contains(Loc.T("nightrun.card.fx_reckon")) && tip.Contains(Loc.T("nightrun.card.fx_reckon_void"))
                        && card.Contains(Loc.T("nightrun.card.tip_hits")) == b.CaptainCanHit(cap, b.Player.Pos) && head.Contains("×1") && !head.Contains("witness")
                        && card.Contains(Loc.T("nightrun.card.fx_reckon")) && card.Contains(Loc.T("nightrun.card.fx_reckon_void"));
                    return ScLine((ok ? "对" : "不对") + "：记到 " + b.CaptainCount + "，头上「" + head + "」，小卡「" + card.Replace("\n", " / ") + "」");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-swipe", Name = "给门禁卡，刷尽头的门：门开", Pause = 1.6f,
                Look = "尽头那扇门开了，门外小间里看得到那只头奖箱",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    Door door = ScPassDoor(b);
                    b.Player.Keys[KeyCards.PassCard] = 1;
                    b.Player.AP = b.Cfg.ActionPoints;
                    bool beside = b.Grid.Steps.Any(st => door.Pos + st == b.Player.Pos);
                    if (!beside && !GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    string why;
                    return GtDo(b, BattleAction.Swipe(door.Id, KeyCards.PassCard), out why) || Fail("刷不开：" + why);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Door door = ScPassDoor(b);
                    return ScLine((door.Open ? "对" : "不对") + "：门" + (door.Open ? "开了" : "没开"));
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-prize-locked", Name = "没有队长卡时点头奖箱", Pause = 1.6f,
                Look = "人站在门外小间的箱子旁边，画面上的提示写'要用队长身上的队长卡刷开'，没有弹出物品窗口",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    Container c = b.Containers.First(x => x.CardLocked);
                    if (!GtPutNear(b, c.Pos)) return Fail("头奖箱旁边没有空格");
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevClick(c.Pos.X, c.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Container c = b.Containers.First(x => x.CardLocked);
                    string why;
                    bool can = b.CanApply(BattleAction.Search(c.Id), out why);
                    return ScLine((!can && !LootWindow.IsOpen ? "对" : "不对") + "：没卡搜头奖箱 " + can + "（" + why + "），物品窗口 " + LootWindow.IsOpen);
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-prize", Name = "打倒队长、拿队长卡、刷开头奖箱", Pause = 1.8f,
                Look = "开着头奖箱的物品窗口，里面有这道闸的头奖（或一件抢手货），窗口标题不是键名",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    Unit cap = b.Units.FirstOrDefault(u => b.IsGateCardCarrier(u));
                    if (cap == null) return Fail("没有带队长卡的人");
                    cap.Down = true;
                    cap.Body = BodyState.Unconscious;
                    if (!GtPutNear(b, cap.Pos)) return Fail("队长旁边没有空格");
                    int before = GameBridge.CountKeyCards().Sum();
                    string why;
                    if (!GtDo(b, BattleAction.TakeGateCard(), out why)) return Fail("拿不到队长卡：" + why);
                    if (!b.HasGateCard || GameBridge.CountKeyCards().Sum() != before) return Fail("队长卡没拿到，或者进了背包");
                    Door door = ScPassDoor(b);
                    Container c = b.Containers.First(x => x.CardLocked);
                    RunSession.DevLoadoutClearGround();
                    if (!GtPutNear(b, c.Pos)) return Fail("头奖箱旁边没有空格");

                    int was = ModHelper.GetModDataInt(NightRunMod.Id, RunSession.PrizeUpperKey, 0);
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeUpperKey, 1);
                    _msgs.Clear();
                    _msgPrizeBox = c.Id;
                    bool opened = GtDo(b, BattleAction.Search(c.Id), out why);
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeUpperKey, was);
                    return opened || Fail("刷不开头奖箱：" + why);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    bool ok = LootWindow.IsOpen && !b.HasGateCard;
                    return ScLine((ok ? "对" : "不对") + "：头奖箱的物品窗口 " + LootWindow.IsOpen + "，队长卡还在手里 " + b.HasGateCard + "（里面是什么看截图和日志的 [头奖箱]）");
                }
            });
            MCheck("msg-upper", "开出上层区头奖（给过第一件以后）：boss_prize 发一条，闸门、物品对", () => MsgUpper(1));
            _steps.Add(new Step
            {
                Slug = "msg-upper-reopen", Name = "头奖不拿，箱子关了再开", Shot = false, Pause = 1.8f,
                Stage = () =>
                {
                    LootWindow.Close();
                    Battle b = RunSession.Current;
                    b.Player.AP = b.Cfg.ActionPoints;
                    string why;
                    return GtDo(b, BattleAction.Search(_msgPrizeBox), out why) || Fail("开不了第二次：" + why);
                },
                Check = () => LootWindow.IsOpen ? MsgUpper(0) : "不对：第二次没开出物品窗口"
            });
            _steps.Add(new Step
            {
                Slug = "sc-clear", Name = "打倒队长以后从过道走回去：打通记上、上限从 3 起（看板 1050）", Shot = false, Pause = 2.4f,
                Stage = () =>
                {
                    LootWindow.DevTakeAll();
                    LootWindow.Close();
                    Battle b = RunSession.Current;
                    return ScRealLeave(b, false, "离开不了：");
                },
                Check = () =>
                {
                    int clear = ModHelper.GetModDataInt(NightRunMod.Id, ScKeys[0], 0), cap = ModHelper.GetModDataInt(NightRunMod.Id, ScKeys[1], 0);
                    ScRealOff();
                    RunSession.DevCloseCapture();
                    bool ok = clear == 1 && cap == 3;
                    return ScLine((ok ? "对" : "不对") + "：过道里打倒队长再走回去，打通键 " + clear + "（该是 1），上限 " + cap + "（该是 3）");
                }
            });


            _steps.Add(new Step
            {
                Slug = "sc-gate-halt", Name = "队长倒着，再走向队长那道出口，停在线上", Shot = false, Pause = 2.6f,
                Stage = () =>
                {
                    RunSession.DevCloseCapture();
                    RunSession.DevAmbushOff = false;
                    RunSession.DevAmbushHold = true;
                    RunSession.DevAmbushNext = null;
                    RunSession.DevSetHere(_scRoute.Exits[_scGate].Room);
                    return RouteMap.DevWalkExit(_scRoute, _scGate) || Fail("走不到队长那道出口");
                },
                Check = () =>
                {
                    bool ok = RunSession.DevAmbushGate == _scGate && RunSession.Current == null;
                    return ScLine((ok ? "对" : "不对") + "：截在闸门 " + RunSession.DevAmbushGate + "（该是 " + _scGate + "）");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-gate-in", Name = "黑屏再进队长那道闸的过道：队长还倒着", Shot = false, Pause = 2.4f,
                Stage = () =>
                {
                    _room = "corridor";
                    return RunSession.DevAmbushGo() || Fail("没有停在线上的截住");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    bool ok = b != null && RunSession.DevInCorridor && b.BossCleared;
                    return ScLine((ok ? "对" : "不对") + "：进了过道 " + (b != null && RunSession.DevInCorridor) + "，队长倒着（算打通） " + (b != null && b.BossCleared));
                }
            });
            _steps.Add(new Step
            {
                Slug = "sc-gate-out", Name = "放倒一个人（没拿枪的补一把），走出闸门：右栏是“过闸、关上缴获就撤”接一次打通那句", Shot = false, Pause = 2.4f,
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || !RunSession.DevInCorridor) return Fail("不在过道房里");

                    Unit man = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down);
                    if (man == null) return Fail("过道里没有还站着的人，造不出缴获");
                    if (man.Gun == null) man.Gun = new HeldItem { Weapon = Weapons.Gun("shotgun", 12, 85, 75, 30, 100, 45, b.Cfg), Loaded = 6 };
                    man.SpareMags = Math.Max(1, man.SpareMags);
                    man.Down = true;
                    man.Body = BodyState.Unconscious;
                    return ScRealLeave(b, true, "走不出闸门：");
                },
                Check = () =>
                {
                    int clear = ModHelper.GetModDataInt(NightRunMod.Id, ScKeys[0], 0), cap = ModHelper.GetModDataInt(NightRunMod.Id, ScKeys[1], 0);
                    ScRealOff();
                    string gateName = Loc.T("nightrun.gate." + _scGate);
                    string want = RunSession.Cat(Loc.T("nightrun.gate.run_passed_capture", gateName), Loc.T("nightrun.log.challenge_cap_up", 3));
                    string note = RunSession.DevNote;
                    bool ok = _scRoute.Exits[_scGate].Passed && RunSession.Active && CaptureWindow.IsOpen && clear == 1 && cap == 3 && note == want;
                    return ScLine((ok ? "对" : "不对") + "：闸过了 " + _scRoute.Exits[_scGate].Passed + "，这一趟还在 " + RunSession.Active + "，缴获窗口 " + CaptureWindow.IsOpen
                        + "，打通键 " + clear + "（该是 1），上限 " + cap + "（该是 3）；右栏「" + note + "」" + (note == want ? "" : "（该是「" + want + "」）"));
                }
            });
            int before = 0;
            _steps.Add(new Step
            {
                Slug = "sc-finish", Name = "身上带着门禁卡结束这一趟：门禁卡不在身上了", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    LootWindow.DevTakeAll();
                    LootWindow.Close();
                    string w0;
                    if (GameBridge.CountKeyCards()[KeyCards.PassCard] == 0 && RunSession.DevSpawnInPocket(KeyCards.PassId, out w0) == null) return Fail("门禁卡放不进口袋：" + w0);
                    before = GameBridge.CountKeyCards()[KeyCards.PassCard];
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    RunSession.DevAmbushOff = null;
                    RunSession.DevAmbushHold = false;
                    foreach (RouteExit x in _scRoute.Exits) x.Closed = false;
                    if (RunSession.Active) RunSession.DevFinish();
                    return before > 0 || Fail("结束前身上没有门禁卡");
                },
                Check = () =>
                {
                    AmResetSwitches();
                    RunSession.DevDenSeen = null;
                    int after = GameBridge.CountKeyCards()[KeyCards.PassCard];
                    bool ok = !RunSession.Active && after == 0;
                    return ScLine((ok ? "对" : "不对") + "：结束前身上 " + before + " 张，这一趟" + (RunSession.Active ? "还在进行" : "结束了") + "，结束后 " + after + " 张");
                }
            });
        }


        private static string[] ScKeys { get { return new[] { RunSession.UpperClearedKey, RunSession.ChallengeCapKey(Sites.UpperId), RunSession.PrizeUpperKey }; } }
        private static int[] _scWas;


        private static bool ScRealLeave(Battle b, bool far, string fail)
        {
            string[] keys = ScKeys;
            if (_scWas == null) _scWas = keys.Select(k => ModHelper.GetModDataInt(NightRunMod.Id, k, 0)).ToArray();
            for (int i = 0; i < keys.Length; i++) ModHelper.SetModDataInt(NightRunMod.Id, keys[i], i == 2 ? 1 : 0);
            RunSession.DevRealRoute(true);
            _scRoute.ChallengeCap = 0;
            string why = "";
            bool left = false;
            try { left = GtLeave(b, far, out why); }
            finally { if (!left) ScRealOff(); }
            return left || Fail(fail + why);
        }


        private static void ScRealOff()
        {
            if (_scWas == null) return;
            string[] keys = ScKeys;
            for (int i = 0; i < keys.Length; i++) ModHelper.SetModDataInt(NightRunMod.Id, keys[i], _scWas[i]);
            _scWas = null;
            RunSession.DevRealRoute(false);
        }



        private static string ScCounterIcon(CaptainCard c) { return c == CaptainCard.Steps ? "fire" : c == CaptainCard.Fire ? "charge" : "rally"; }

        private static bool ScCaptainCard(Battle b, Unit cap, CardKind k, int mask)
        {
            b.CaptainMask = mask;
            CardState s = b.CardsOf(cap);
            s.Pile = new System.Collections.Generic.List<int> { (int)k };
            s.DrawnRound = 0;
            cap.Intent = new Intent();
            cap.Brain.Plan(b, cap, new System.Collections.Generic.HashSet<int>());
            return cap.Intent.Card == k;
        }
    }
}
#endif
