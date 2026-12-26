#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static GameItem _popItem, _popItem2, _popItem3;
        private static Unit _popMate, _popBack;
        private static ActionForecast _popWant;
        private static string _popShort;
        private static int _popFrom, _popPaper, _popPaperLeft;
        private static readonly Pos PopRight = new Pos(4, 4), PopLeft = new Pos(2, 4);

        private static readonly LayoutEntry PopperRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "礼花筒", Slug = "popper-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "....t.........",
                "..............",
                "...Pt...t.....",
                "..............",
                ".....t..#.....",
                "..............",
                "..............",
                "..............")
        };

        private static int PopPain(int id) { return _popWant.Hits.Where(h => h.OnId == id).Sum(h => h.Plain.Pain); }

        private static void AddPopperSteps()
        {

            SqUnregister();
            SqRegister();
            PeekEnter(PopperRoom, "礼花筒");
            _steps.Add(new Step
            {
                Slug = "popper-spawn", Name = "地上放三件礼花筒，等 1.2 秒补登", Shot = false, Pause = 1.2f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    BattleView.DevReset();
                    _popItem = GameBridge.DevSpawnFound(Popper.ItemId);
                    _popItem2 = GameBridge.DevSpawnFound(Popper.ItemId);
                    _popItem3 = GameBridge.DevSpawnFound(Popper.ItemId);
                    return _popItem != null && _popItem2 != null && _popItem3 != null || Fail("礼花筒放不到地面上");
                }
            });
            _steps.Add(new Step
            {
                Slug = "popper-tip", Name = "指着礼花筒看提示框",
                Look = "名字、说明、小字；'[夜行]'一段六行：击飞、最多几格、下回合无法行动、撞上疼痛、行动点、整个房间都能听见",
                Stage = () => _popItem != null ? GnTipShow(_popItem) : Fail("礼花筒没了"),
                Check = () => TipHas(_popItem, Loc.T("nightrun.tip.popper_head"))
            });
            _steps.Add(new Step { Slug = "popper-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });
            _steps.Add(new Step
            {
                Slug = "popper-short", Name = "没有行动点时双击礼花筒",
                Look = "没进选方向，左下写'行动点不足：发射礼花筒需要 1 行动点。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    int ap = b.Player.AP;
                    b.Player.AP = 0;
                    BattleView.DevReset();
                    bool used = UseVia(ItemKind.Popper);
                    _popShort = BattleView.DevPopping ? "进了选方向" : BattleView.DevHintLine;
                    b.Player.AP = ap;
                    return used;
                },
                Check = () => (_popShort == Loc.T("nightrun.why.ap.popper", Popper.Ap(Cur().Cfg)) ? "对" : "不对") + "：提示是 '" + _popShort + "'"
            });
            _steps.Add(new Step
            {
                Slug = "popper-pick", Name = "双击礼花筒，鼠标指着右边那一侧（指的那一格站着人）",
                Look = "右边三排和上下两格涂浅橙；上面那个一条橙箭头飞 4 格；中间、下面两个箭头和脚下是红的，头上写'撞上：疼痛 +40'；不出他的说明框，牌子不压人、不叠字",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    foreach (Unit u in b.Units) if (!u.IsAlly) u.Mood = Mood.Hostile;
                    BattleView.DevReset();
                    _popWant = b.Forecast(BattleAction.Popper(PopRight));
                    if (!UseVia(ItemKind.Popper)) return false;
                    BattleView.DevHover(PopRight.X, PopRight.Y);
                    return true;
                },
                Check = () =>
                {
                    if (!BattleView.DevPopping) return "不对：没进入选方向";
                    if (_popWant.Popper == null) return "不对：预告说轰不了：" + _popWant.Quote.Why;
                    int hurt = _popWant.Popper.Flies.Count(f => PopPain(f.UnitId) > 0);
                    string bad = MtWant("该有 3 个疼（两个撞上的、一个被撞的），预告 " + hurt + " 个", hurt == 3) + MtWant("牌子 " + BattleView.DevBadgeCount + " 块", BattleView.DevBadgeCount >= 2)
                        + MtWant("还出着说明框", BattleView.DevHoverInfo == "")
                        + MtWant("牌子压着 " + BattleView.DevPopperCovers + " 处落点、箭头", BattleView.DevPopperCovers == 0) + MtWant("牌子离人远了，拉了 " + BattleView.DevBadgeLeads + " 条线", BattleView.DevBadgeLeads == 0);
                    return (bad == "" ? "对：" : "不对：" + bad.Substring(1) + "；") + string.Join("、", _popWant.Popper.Flies.Select(f => f.UnitId + " 号 " + f.From + "→" + f.To + " 疼 " + PopPain(f.UnitId)).ToArray());
                }
            });
            _steps.Add(new Step
            {
                Slug = "popper-fire", Name = "点右边那一侧，轰出去",
                Look = "一声响，一小把彩纸从手前散到右边三排、0.4 秒内没掉；三个人一起飞过去（约 0.3 秒），头上的小图标跟着人走，撞上时画面轻震一下、飘'疼痛 +40'；飞了的意图换成晕；记录'发射礼花筒，击中 3 人。'，后面各写移位几格、撞上谁",
                Frames = 30, IntervalMs = 40, LogTail = 10,
                Stage = () => { Confetti.DevBits = 0; HeadFollow.DevFrames = 0; return BattleView.DevPopping || Fail("不在选方向"); },
                Act = () => { BattleView.DevClick(PopRight.X, PopRight.Y, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string bad = "";
                    foreach (PopperFly f in _popWant.Popper.Flies)
                    {
                        Unit u = b.Find(f.UnitId);
                        bad += MtWant(f.UnitId + " 号停在 " + u.Pos + "，预告 " + f.To, u.Pos == f.To) + MtWant(f.UnitId + " 号晕没晕不对", (u.StunTurns > 0) == f.Swept)
                            + MtWant(f.UnitId + " 号疼 " + u.Pain + "，预告 " + PopPain(f.UnitId), u.Pain == PopPain(f.UnitId));
                    }
                    bad += MtWant("礼花筒没扣掉", !GAlive(_popItem) || !GAlive(_popItem2)) + MtWant("还在选方向", !BattleView.DevPopping)
                        + MtWant("彩纸喷了 " + Confetti.DevBits + " 片（该 36 片）", Confetti.DevBits == 36) + MtWant("彩纸还留着", BattleView.DevPaperLeft == 0) + MtWant("头顶状态没跟着人走", HeadFollow.DevFrames > 0);
                    return bad == "" ? "对：落点、疼、晕和预告一样，礼花筒少了一件；彩纸 36 片、都没了；头顶状态跟着走了 " + HeadFollow.DevFrames + " 帧" : "不对：" + bad.Substring(1);
                }
            });
            _steps.Add(new Step
            {
                Slug = "popper-mate", Name = "能操控的友方站到你左边，敌人站他后面，双击第二件礼花筒，鼠标指着友方那一格",
                Look = "左边一侧涂浅橙；箭头、'撞上'只有敌人有，友方身上什么都没有；不出友方的说明框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    _popBack = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down);
                    if (_popBack == null) return Fail("没有站着的敌人了");
                    _popBack.Pos = new Pos(1, 4); _popBack.StunTurns = 0; _popBack.Pain = 0;
                    string why;
                    _popMate = AllyRules.Place(b, SquadMod + ":turret", PopLeft, out why, ap: 3);
                    if (_popMate == null) return Fail("友方没放下：" + why);
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevSquadStale();
                    BattleView.DevReset();
                    if (!UseVia(ItemKind.Popper)) return false;
                    BattleView.DevHover(PopLeft.X, PopLeft.Y);
                    return true;
                },
                Check = () => !BattleView.DevPopping ? "不对：没进入选方向，提示 '" + BattleView.DevHintLine + "'"
                    : BattleView.DevBadgeCount != 1 || BattleView.DevHoverInfo != "" || BattleView.DevPopperCovers > 0 || BattleView.DevBadgeLeads > 0 ? "不对：牌子 " + BattleView.DevBadgeCount + " 块（该 1 块），压着 " + BattleView.DevPopperCovers + " 处，拉了 " + BattleView.DevBadgeLeads + " 条线，说明框 '" + Plain(BattleView.DevHoverInfo) + "'"
                    : "对：在选方向，只有敌人一块牌子，没有说明框"
            });
            _steps.Add(new Step
            {
                Slug = "popper-mate-fire", Name = "点友方站的那一格",
                Look = "朝左边轰出去：敌人飞走，友方不动；框还在主角脚下，没换人",
                Frames = 20, IntervalMs = 40, LogTail = 6,
                Stage = () => { _popFrom = Cur().Events.Count; return BattleView.DevPopping || Fail("不在选方向"); },
                Act = () => { BattleView.DevClick(PopLeft.X, PopLeft.Y, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string bad = MtWant("没轰出去", b.Events.Skip(_popFrom).Any(e => e.Type == EventType.PopperFired)) + MtWant("换成友方了", b.Player == b.Hero)
                        + MtWant("友方被挪了", _popMate.Pos == PopLeft) + MtWant("敌人没晕", _popBack.StunTurns > 0) + MtWant("礼花筒没扣掉", !GAlive(_popItem) && !GAlive(_popItem2));
                    bad += MtWant("彩纸还留着", BattleView.DevPaperLeft == 0);
                    return bad == "" ? "对：朝那一侧轰了，没换人，友方没动" : "不对：" + bad.Substring(1);
                }
            });
            _steps.Add(new Step
            {
                Slug = "popper-skip", Name = "第三件：彩纸还在飞的时候跳过动画（不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    _popBack.Pos = new Pos(1, 4); _popBack.StunTurns = 0; _popBack.Pain = 0;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    if (!UseVia(ItemKind.Popper)) return false;
                    BattleView.DevClick(PopLeft.X, PopLeft.Y, false);
                    _popPaper = BattleView.DevPaperLeft;
                    BattleView.DevSettle();
                    _popPaperLeft = BattleView.DevPaperLeft;
                    return true;
                },
                Check = () => (_popPaper == 1 && _popPaperLeft == 0 ? "对" : "不对") + "：跳过之前彩纸 " + _popPaper + " 把，跳过之后 " + _popPaperLeft + " 把"
            });
            _steps.Add(new Step { Slug = "popper-out", Name = "撤掉友方的登记（不截图）", Shot = false, Stage = () => { SqUnregister(); return true; } });
        }
    }
}
#endif
