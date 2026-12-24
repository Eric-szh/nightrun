#pragma warning disable CS0618
#if !NR_RELEASE
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static Door CdDoor(Battle b)
        {
            return b != null ? b.Doors.FirstOrDefault(d => d.CardDept == 2) : null;
        }

        private static void AddCardDoorSteps()
        {
            _room = "carddoor";
            MCheck("cd-go", "进上层区路线图，找到医疗主题房", () =>
            {
                _room = "route";
                _roomOk = false;
                AmResetSwitches();
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                RunSession.DevDenSeen = true;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";

                for (int attempt = 0; attempt < 60 && RunSession.DevRoute != null && GateTrip.CaptainOf(RunSession.DevRoute) == 0; attempt++)
                {
                    RunSession.DevAbandonRoom();
                    if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                    if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";
                }
                Refill();
                _gtRoute = RunSession.DevRoute;
                if (_gtRoute == null) return "不对：没有路线图";
                _gtMed = UaNode(UpperStorage.ThemeMed);
                return _gtMed >= 0 ? "对：医疗主题房 #" + _gtMed : "不对：找不到医疗主题房";
            });
            _steps.Add(new Step
            {
                Slug = "cd-menu", Name = "两种卡都有，点刷卡门弹菜单", Pause = 1.5f,
                Look = "刷卡门旁边的小菜单：标题'刷卡门'，三个按钮'医疗卡''指挥卡''取消'，每个按钮的字都是一行、在按钮框里面",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    _room = "med_menu";
                    if (!RunSession.DevEnterAny(_gtMed)) return Fail("进不了医疗主题房");
                    Battle b = RunSession.Current;
                    Door door = CdDoor(b);
                    if (door == null) return Fail("房里没有医疗部门的卡门");
                    b.Player.Keys[0] = 1;
                    b.Player.Keys[2] = 1;
                    if (!GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    BattleView.DevClick(door.Pos.X, door.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    string labels = BattleView.DevMenuLabels();
                    string want = string.Join("、", new[] { Loc.T("nightrun.keycard.short.2"), Loc.T("nightrun.keycard.short.0"), Loc.T("nightrun.common.cancel") });
                    bool ok = BattleView.DevMenuOpen && labels == want && !want.Contains("nightrun.");
                    return (ok ? "对" : "不对") + "：菜单 [" + labels + "]（该是 [" + want + "]）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cd-single", Name = "只有医疗卡，点刷卡门直接刷开", Pause = 1.2f,
                Look = "没有小菜单，刷卡门已经开着",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    _room = "med_single";
                    string why;
                    if (RunSession.DevSpawnInPocket(KeyCards.Ids[2], out why) == null) return Fail("医疗卡生成不了：" + why);
                    if (!RunSession.DevEnterAny(_gtMed)) return Fail("进不了医疗主题房");
                    Battle b = RunSession.Current;
                    Door door = CdDoor(b);
                    if (door == null) return Fail("房里没有医疗部门的卡门");
                    b.Player.Keys[0] = 0;
                    b.Player.Keys[2] = 1;
                    if (!GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    BattleView.DevClick(door.Pos.X, door.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Door door = CdDoor(RunSession.Current);
                    bool ok = door != null && door.Open && !BattleView.DevMenuOpen;
                    return (ok ? "对" : "不对") + "：门" + (door != null && door.Open ? "开了" : "没开") + "；菜单 [" + BattleView.DevMenuLabels() + "]";
                }
            });
            GameItem hacked = null;
            _steps.Add(new Step
            {
                Slug = "cd-hacked-menu", Name = "医疗卡和存着医疗权限的破解卡都有，点刷卡门弹菜单", Pause = 1.5f,
                Look = "刷卡门旁边的小菜单：标题'刷卡门'，三个按钮'医疗卡''破解卡（医疗）''取消'，每个按钮的字都是一行、在按钮框里面",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    _room = "med_hacked";
                    string why;
                    if (RunSession.DevSpawnInPocket(KeyCards.Ids[2], out why) == null) return Fail("医疗卡生成不了：" + why);
                    hacked = RunSession.DevSpawnInPocket("hacked_blank_keycard", out why);
                    if (hacked == null) return Fail("破解卡生成不了：" + why);
                    HackedKeycardHelper.AddCharges(hacked, "LOCK_ID_MED", 11);
                    if (!RunSession.DevEnterAny(_gtMed)) return Fail("进不了医疗主题房");
                    Battle b = RunSession.Current;
                    Door door = CdDoor(b);
                    if (door == null) return Fail("房里没有医疗部门的卡门");
                    door.Open = false;
                    door.Locked = true;
                    if (!GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    BattleView.DevClick(door.Pos.X, door.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    string labels = BattleView.DevMenuLabels();
                    string want = string.Join("、", new[] { Loc.T("nightrun.keycard.short.2"), Loc.T("nightrun.keycard.short.9"), Loc.T("nightrun.common.cancel") });
                    bool ok = BattleView.DevMenuOpen && labels == want && !want.Contains("nightrun.") && b != null && b.MyKeys(9) == 11;
                    return (ok ? "对" : "不对") + "：菜单 [" + labels + "]（该是 [" + want + "]），数到破解卡医疗 " + (b != null ? b.MyKeys(9) : -1) + " 次（该是 11）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cd-hacked-pick", Name = "挑破解卡：门开，破解卡剩 10 次，医疗卡没少", Pause = 1.2f,
                Look = "刷卡门开着，没有小菜单，记录里写刷了破解钥匙卡（医疗权限）",
                Stage = () => BattleView.DevMenuPick(Loc.T("nightrun.keycard.short.9")) || Fail("菜单里点不到破解卡那一项"),
                Check = () =>
                {
                    Door door = CdDoor(RunSession.Current);
                    int left = hacked != null ? HackedKeycardHelper.GetCharges(hacked, "LOCK_ID_MED") : -1;
                    int plain = GameBridge.CountKeyCards()[2];
                    bool ok = door != null && door.Open && left == 10 && plain >= 1;
                    return (ok ? "对" : "不对") + "：门" + (door != null && door.Open ? "开了" : "没开") + "，破解卡医疗剩 " + left + " 次（该是 10），身上医疗卡 " + plain + " 张（该 ≥ 1）";
                }
            });

            MCheck("cd-hacked-leave", "把医疗主题房记成做完、从入口退出，回到路线图", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                string why;
                b.DevCompleteObjective();
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                Route r = RunSession.DevRoute;
                _gtRoute = r;
                if (!r.Nodes[_gtMed].Done || r.Current != _gtMed) RunSession.DevSetHere(_gtMed);
                _gtTookOnce = false;
                bool ok = RunSession.Current == null && r.Exits[0].Closed && GateTrip.CaptainOf(r) != 0;
                return (ok ? "对" : "不对") + "：出口甲落闸 " + r.Exits[0].Closed + "，队长守的出口 " + GateTrip.CaptainOf(r) + "（不该是 0）";
            });
            GtEnterSteps("hacked", false);
            _steps.Add(new Step
            {
                Slug = "cd-gate-menu", Name = "医疗卡和破解卡都有，点闸门弹菜单", Pause = 1.5f,
                Look = "闸门旁边的小菜单：'医疗卡''破解卡（医疗）''取消'",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在对局里");
                    Door door = b.Doors.FirstOrDefault(d => d.CardDept == KeyCards.AnyDept);
                    if (door == null) return Fail("过道里没有闸门");
                    if (!GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    BattleView.DevClick(door.Pos.X, door.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    string labels = BattleView.DevMenuLabels();
                    string want = string.Join("、", new[] { Loc.T("nightrun.keycard.short.2"), Loc.T("nightrun.keycard.short.9"), Loc.T("nightrun.common.cancel") });
                    bool ok = BattleView.DevMenuOpen && labels == want;
                    return (ok ? "对" : "不对") + "：菜单 [" + labels + "]（该是 [" + want + "]）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cd-gate-pick", Name = "挑破解卡：闸门开，破解卡剩 9 次", Pause = 1.2f,
                Look = "闸门开着，没有小菜单",
                Stage = () => BattleView.DevMenuPick(Loc.T("nightrun.keycard.short.9")) || Fail("菜单里点不到破解卡那一项"),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Door door = b != null ? b.Doors.FirstOrDefault(d => d.CardDept == KeyCards.AnyDept) : null;
                    int left = hacked != null ? HackedKeycardHelper.GetCharges(hacked, "LOCK_ID_MED") : -1;
                    bool ok = door != null && door.Open && left == 9;
                    return (ok ? "对" : "不对") + "：闸门" + (door != null && door.Open ? "开了" : "没开") + "，破解卡医疗剩 " + left + " 次（该是 9）";
                }
            });
            MCheck("cd-den-back", "还原开关：去没去过贼窝照存档读", () => { RunSession.DevDenSeen = null; return RunSession.DevDenSeen == null ? "对" : "不对"; });
        }
    }
}
#endif
