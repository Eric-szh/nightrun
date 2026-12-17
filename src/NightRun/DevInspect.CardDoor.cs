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
        }
    }
}
#endif
