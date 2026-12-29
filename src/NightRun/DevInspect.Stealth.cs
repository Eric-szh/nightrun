#if !NR_RELEASE

using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;


namespace NightRun
{












    internal static partial class DevInspect
    {
        private static readonly LayoutEntry StealthRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "警觉条 · 贼窝潜行（测试房）", Slug = "stealth-room", Kind = RoomKind.Sneak, Danger = 2,

            Layout = new RoomLayout(0,
                "....................t.",
                "......#...............",
                "P.....#..............E",
                "......#...............",
                "......................",
                "...........t..........")
        };

        private static Unit _stTop, _stLow, _stInv;


        private static bool StealthReady(Battle b)
        {
            if (b == null || !Ready(b)) return false;
            b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
            b.Player.Hands[1] = null;
            b.Player.ArmorWeight = ArmorWeight.Light;
            Learn.DevReset(true, false);
            BattleView.DevShowAllIntents(false);
            BattleView.DevReset();
            return true;
        }

        private static void StealthFaceRight(params Unit[] us)
        {
            foreach (Unit u in us)
                if (u != null && !u.Down && u.Mood == Mood.Unaware) { u.Facing = Dir.Right; u.HasNextFacing = false; }
        }


        private static bool StealthCells(int solid, int soft)
        {
            return BattleView.DevAlertDrawn == new string('S', solid) + new string('s', soft) + new string('.', 20 - solid - soft);
        }


        private static Step StealthFillStep(string slug, int solid, int soft, string look)
        {
            return new Step
            {
                Slug = slug, Name = "条摆到实 " + solid + " 浅 " + soft + "（开发）", Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    bool ok;
                    _note = DevCmds.SetAlert(solid, soft, out ok);
                    if (!ok) return Fail(_note);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => (StealthCells(solid, soft) ? "对：" : "不对：") + "屏幕上的格 " + BattleView.DevAlertDrawn + "；时钟'" + BattleView.DevAlertClock + "'"
            };
        }


        private static void AddZapBehindSteps()
        {
            PeekEnter(StealthRoom, "背后电晕");
            _steps.Add(new Step
            {
                Slug = "stealth-zap", Name = "右手电击枪（4 下电），站到右上小偷背后电晕他",
                Look = "右上小偷头上转小星星、图标是'晕'，他面前没有黄色视野格；记录写电击命中，没有'转为敌对'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!StealthReady(b)) return false;
                    _stTop = At(b, 20, 0);
                    _stLow = At(b, 11, 5);
                    if (_stTop == null || _stLow == null) return Fail("(20,0) 或 (11,5) 上没有小偷，布局变了");
                    StealthFaceRight(_stTop, _stLow);
                    HeldItem zap = HeldItem.Of(Weapons.Melee("tazer", WeaponClass.Shock, b.Cfg));
                    zap.Cap = 4; zap.Loaded = 4;
                    b.Player.Hands[1] = zap;
                    Teleport(b, new Pos(19, 0));
                    b.Player.AP = b.Cfg.ActionPoints;
                    int hit = b.Cfg.MeleeHit, max = b.Cfg.HitMax;
                    b.Cfg.MeleeHit = 300; b.Cfg.HitMax = 100;
                    bool did = BattleView.DevDo(BattleAction.Melee(1, _stTop.Id));
                    b.Cfg.MeleeHit = hit; b.Cfg.HitMax = max;
                    if (!did) return Fail("电不了：" + BattleView.DevFailWhy(BattleAction.Melee(1, _stTop.Id)));
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _stTop == null) return "不对：房间没了";
                    bool ok = _stTop.Mood == Mood.Unaware && _stTop.StunTurns == 1 && b.Dazed(_stTop) && !_stTop.SawYou && b.Stats.Spotted == 0 && b.VisionOf(_stTop).Count == 0;
                    return (ok ? "对：" : "不对：") + "他 " + _stTop.Mood + "，晕 " + _stTop.StunTurns + "，被发现 " + b.Stats.Spotted + " 次，视野 " + b.VisionOf(_stTop).Count + " 格";
                }
            });
            _steps.Add(new Step
            {
                Slug = "stealth-zap-wake", Name = "不打昏他，结束回合：他醒过来发现你",
                Look = "右上小偷转为敌对、朝着你；记录末尾写他转为敌对",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _stTop == null) return false;
                    if (!BattleView.DevDo(BattleAction.EndTurn())) return Fail("结束不了回合");
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _stTop == null) return "不对：房间没了";
                    bool ok = _stTop.Mood == Mood.Hostile && _stTop.SawYou && b.Stats.Spotted >= 1;
                    return (ok ? "对：" : "不对：") + "他 " + _stTop.Mood + "，晕 " + _stTop.StunTurns + "，被发现 " + b.Stats.Spotted + " 次";
                }
            });
        }

        private static void AddStealthSteps()
        {
            PeekEnter(StealthRoom, "警觉条");


            _steps.Add(new Step
            {
                Slug = "stealth-enter", Name = "进门：条在 0、时钟每回合 +1（藏起左上角进度框，看任务字）", NoOverlay = true,
                Look = "地图上方正中（任务字和生命条之间）一根分段横条，左边'警觉'，20 格全空（左 9 格暗青、中间 10 格暗黄、最后 1 格暗红，三段之间空开一点），右边灰字'每回合 +1'；"
                    + "条不压任务字、不压生命和行动两根条、不伸进地图；两个小偷头上是黄色眼睛或靴子",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!StealthReady(b)) return false;
                    _stTop = At(b, 20, 0);
                    _stLow = At(b, 11, 5);
                    if (_stTop == null || _stLow == null) return Fail("(20,0) 或 (11,5) 上没有小偷，布局变了");
                    StealthFaceRight(_stTop, _stLow);
                    BattleView.DevRedraw();
                    _note = "条 " + b.AlertLevel + "，画不画 " + b.AlertShown + "，时钟档 " + b.AlertTier;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    UnityEngine.Rect? r = BattleView.DevAlertRect, bar = BattleView.DevAlertBarRect;
                    if (!r.HasValue || !bar.HasValue) return "不对：条没画（画不画 " + b.AlertShown + "）";
                    float mid = BattleView.DevAreaW / 2f, barMid = bar.Value.center.x;

                    bool centered = UnityEngine.Mathf.Abs(barMid - mid) < 1.5f || UnityEngine.Mathf.Abs(r.Value.xMax - (BattleView.DevHudBarsLeft - 16f)) < 1f;
                    bool clearOfHp = r.Value.xMax <= BattleView.DevHudBarsLeft - 15.5f;
                    bool clearOfTask = BattleView.DevObjectiveTextW <= BattleView.DevObjectiveW + 0.5f && BattleView.DevObjectiveW <= r.Value.xMin;
                    bool aboveMap = r.Value.yMax <= BattleView.DevBoardY;
                    bool clock = BattleView.DevAlertClock == Loc.T("nightrun.battle.alert_clock", 1, RunSession.Current.AlertIdleDivisor) && !BattleView.DevAlertClockRed;
                    bool empty = BattleView.DevAlertSolid == 0 && BattleView.DevAlertSoft == 0 && BattleView.DevAlertHatched == 0;
                    empty = empty && StealthCells(0, 0);
                    return (b.AlertShown && centered && clearOfHp && clearOfTask && aboveMap && clock && empty ? "对：" : "不对：")
                        + "条中线 x " + barMid + "（地图正中 " + mid + "）；整组 x " + r.Value.xMin + "–" + r.Value.xMax + "、y " + r.Value.yMin + "–" + r.Value.yMax
                        + "（生命那组从 " + BattleView.DevHudBarsLeft + " 起，地图从 y " + BattleView.DevBoardY + " 起）；任务字框宽 " + BattleView.DevObjectiveW + "、字宽 " + BattleView.DevObjectiveTextW
                        + "；时钟'" + BattleView.DevAlertClock + "' 红底 " + BattleView.DevAlertClockRed + "；实 " + BattleView.DevAlertSolid + " 浅 " + BattleView.DevAlertSoft + " 斜线 " + BattleView.DevAlertHatched + "；屏幕上的格 " + BattleView.DevAlertDrawn;
                }
            });


            _steps.Add(new Step
            {
                Slug = "stealth-preview", Name = "条摆到 6（开发），你挪到 (18,0)，指着 (19,0)：右上小偷 (20,0) 背后一格",
                Look = "落点预览框：'移动后剩余 N 行动点'，下面黄字'警觉 +2~6：停在未察觉你的人身旁'，再下黄字'警觉 6 → 8~12：3/5 可能进入起疑'；"
                    + "上方条 6 格实青，第 7~12 格画成空心斜线（7~9 青框、10~12 黄框）；框不压小偷",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!StealthReady(b) || _stTop == null) return false;
                    StealthFaceRight(_stTop, _stLow);
                    Teleport(b, new Pos(18, 0));
                    bool ok;
                    _note = DevCmds.SetAlert(6, 0, out ok);
                    if (!ok) return Fail(_note);
                    BattleView.DevHover(19, 0);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Battle.AlertPreview v = b.PreviewMoveAlert(new Pos(19, 0));
                    string t = BattleView.DevMovePreviewText ?? "";
                    bool rule = v.Shown && v.From == 6 && v.Lo == 8 && v.Hi == 12 && v.SuspectNum == 3 && v.SuspectDen == 5 && v.FullNum == 0;
                    bool text = t.Contains(Loc.T("nightrun.battle.mp_alert_near", "+2~6")) && t.Contains(Loc.T("nightrun.battle.mp_alert_suspect", 6, "8~12", 3, 5));
                    bool bar = BattleView.DevAlertSolid == 6 && BattleView.DevAlertHatched == 6;
                    return (rule && text && bar ? "对：" : "不对：") + "预览 " + v.From + " → " + v.Lo + "~" + v.Hi + "，起疑 " + v.SuspectNum + "/" + v.SuspectDen + "，满 " + v.FullNum + "/" + v.FullDen
                        + "；条实 " + BattleView.DevAlertSolid + " 斜线 " + BattleView.DevAlertHatched + "；预览框'" + t + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "stealth-preview-full", Name = "同一格，条摆到 16（开发）",
                Look = "落点预览框第二行黄字'警觉 +2~6：停在未察觉你的人身旁'，第三行红字'警觉 16 → 18~22：3/5 可能被发现'；条 9 格实青 + 7 格实黄，第 17~19 格黄色空心斜线、第 20 格红色空心斜线",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    bool ok;
                    _note = DevCmds.SetAlert(16, 0, out ok);
                    if (!ok) return Fail(_note);
                    BattleView.DevHover(19, 0);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Battle.AlertPreview v = b.PreviewMoveAlert(new Pos(19, 0));
                    string t = BattleView.DevMovePreviewText ?? "";
                    bool rule = v.Shown && v.From == 16 && v.Lo == 18 && v.Hi == 22 && v.FullNum == 3 && v.FullDen == 5;
                    bool text = t.Contains(Loc.T("nightrun.battle.mp_alert_full", 16, "18~22", 3, 5));
                    bool bar = BattleView.DevAlertSolid == 16 && BattleView.DevAlertHatched == 4 && StealthCells(16, 0);
                    return (rule && text && bar ? "对：" : "不对：") + "预览 " + v.From + " → " + v.Lo + "~" + v.Hi + "，满 " + v.FullNum + "/" + v.FullDen
                        + "；条实 " + BattleView.DevAlertSolid + " 斜线 " + BattleView.DevAlertHatched + "；预览框'" + t + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "stealth-log-near", Name = "条摆到 2（开发），真走到 (19,0)：右上小偷背后一格",
                Look = "记录末尾一行'停在小偷N身旁：警觉 +X（Y/20）。'，X 在 2~6，Y = 2 + X；条跟着涨",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!StealthReady(b) || _stTop == null) return false;
                    StealthFaceRight(_stTop, _stLow);
                    Teleport(b, new Pos(18, 0));
                    bool ok;
                    string set = DevCmds.SetAlert(2, 0, out ok);
                    if (!ok) return Fail(set);
                    if (!BattleView.DevDo(BattleAction.Move(new Pos(19, 0)))) return Fail("走不了 (19,0)：" + BattleView.DevFailWhy(BattleAction.Move(new Pos(19, 0))));
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    _note = set + "；走完条 " + b.AlertLevel;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int amt = -1;
                    foreach (BattleEvent e in b.Events) if (e.Type == EventType.AlertRose) amt = e.Amount;
                    string want = Loc.T("nightrun.log.alert_rose_stop", Nm(_stTop), amt, b.AlertLevel, b.Cfg.AlertBarMax);
                    bool ok = amt >= b.Cfg.AlertNearLo && amt <= b.Cfg.AlertNearHi && b.AlertLevel == 2 + amt && BattleView.DevLogHas(want);
                    return (ok ? "对：" : "不对：") + "涨 " + amt + "，条 " + b.AlertLevel + "，要有'" + want + "'；记录末尾 [" + string.Join(" / ", BattleView.DevLogTail(3).ToArray()) + "]";
                }
            });


            _steps.Add(new Step
            {
                Slug = "stealth-card", Name = "情境卡'视野与察觉'（开发：先当作看过'基本操作'）",
                Look = "右栏情境卡'视野与察觉'：原来三句后面多一段'地图上方的警觉条为此房间内尚未发现你的人共用……涨至 10 格，最近的一人前来查看；涨满 20 格，最近的一人发现你。'；卡片整张在右栏里，不压记录标题",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    bool ok;
                    DevCmds.SetAlert(0, 0, out ok);
                    BattleView.DevReset();
                    Learn.DevReset(true, true);
                    Learn.Show("ops");
                    Learn.Close();
                    BattleView.DevRedraw();
                    _note = Learn.DevNote();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string body = Learn.Body("vision", b.Cfg);
                    bool ok = Learn.Showing == "vision" && body.Contains(Loc.T("nightrun.learn.vision_alert", b.Cfg.AlertSuspectAt, b.Cfg.AlertBarMax));
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "stealth-help", Name = "关掉情境卡，打开'?'说明，翻到'视野'页",
                Look = "'视野'页末尾多三条：'警觉条（地图上方）：……'、'警觉条的浅色部分：……'、'头顶的问号：……'，冒号前是浅蓝；整页字在框里，不压最底下'再次点击问号以关闭。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    BattleView.DevCloseCard();
                    Learn.DevReset(true, false);
                    BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(1);
                    _note = BattleView.DevHelpNote();
                    return true;
                },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote();
                    return (n.Contains("页签 视野") && n.Contains("装得下=True") && n.Contains("显示=True") ? "对：" : "不对：") + n;
                }
            });
            _steps.Add(new Step
            {
                Slug = "stealth-help-close", Name = "关上'?'说明（不截图）", Shot = false,
                Stage = () => { BattleView.DevToggleHelp(); BattleView.DevRedraw(); return true; }
            });


            _steps.Add(new Step
            {
                Slug = "stealth-investigate", Name = "你挪到墙左边 (2,2)，条摆到 9（开发），结束回合；再指着头上是问号的人",
                Look = "条 10 格（9 青 + 1 黄），时钟灰字'每回合 +1'；右下那个小偷（离你最近）头上是黄色问号；从他起一条橙色虚线绕过墙走到你这格，尖上一个箭头；"
                    + "路上每回合停的格子画橙色圆圈，里面写 1、2、3……；说明框'尚未发现你：查看中，沿虚线前往终点；未发现你则原路返回'；记录有'小偷N前来查看。'",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!StealthReady(b) || _stTop == null || _stLow == null) return false;
                    StealthFaceRight(_stTop, _stLow);
                    Teleport(b, new Pos(2, 2));
                    bool ok;
                    string set = DevCmds.SetAlert(9, 0, out ok);
                    if (!ok) return Fail(set);
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    _stInv = b.InvestigatorId >= 0 ? b.Find(b.InvestigatorId) : null;
                    if (_stInv != null) BattleView.DevHover(_stInv.Pos.X, _stInv.Pos.Y);
                    _note = set + "；结束回合后条 " + b.AlertLevel + "，查看的人 " + (_stInv != null ? Nm(_stInv) + " 在 " + _stInv.Pos + " " + _stInv.Mood : "没有");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    if (_stInv == null) return "不对：没有人被派去查看（条 " + b.AlertLevel + "）";
                    string hover = BattleView.DevHoverInfo ?? "";
                    var marks = new List<string>();
                    foreach (KeyValuePair<Pos, int> m in BattleView.DevInvestigateMarks) marks.Add(m.Value + "@" + m.Key);
                    bool rule = _stInv == _stLow && _stInv.Mood == Mood.Unaware && _stInv.Intent.Kind == IntentKind.Investigate && !b.InvestigateFixed;
                    bool drawn = BattleView.DevInvestigateLeg != null && BattleView.DevInvestigateMarks.Count >= 2 && BattleView.DevInvestigateMarks[0].Value == 1;

                    string clockLine = Loc.T("nightrun.run.join2", Loc.T("nightrun.log.alert_rose_clock", 1, 10, b.Cfg.AlertBarMax), Loc.T("nightrun.log.alert_to_suspect"));
                    bool text = hover.Contains(Loc.T("nightrun.battle.investigate_go")) && BattleView.DevLogHas(Nm(_stInv) + "前来查看") && BattleView.DevLogHas(clockLine);
                    bool bar = b.AlertLevel == 10 && BattleView.DevAlertSolid == 10;
                    return (rule && drawn && text && bar ? "对：" : "不对：") + Nm(_stInv) + " 在 " + _stInv.Pos + "，意图 " + _stInv.Intent.Kind + "，要去 " + b.InvestigateTarget + "（你在 " + b.Player.Pos + "）"
                        + "；路线 " + (BattleView.DevInvestigateLeg != null ? BattleView.DevInvestigateLeg.Count + " 格" : "没画") + "，圈 [" + string.Join(" ", marks.ToArray()) + "]"
                        + "；条 " + b.AlertLevel + "（画 " + BattleView.DevAlertSolid + "）；说明框'" + hover.Replace("\n", " / ") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "stealth-full", Name = "条摆到 19（开发），结束回合：涨满",
                Look = "记录有'小偷N发现了你。'，紧跟着'小偷N转为敌对。'和另一人'前来查看。'；发现你的那个人头上换成追击；条退回 10 格；"
                    + "条右边时钟换成红底'正在交战：每回合 +3'；另一个小偷头上是问号",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!StealthReady(b)) return false;
                    bool ok;
                    string set = DevCmds.SetAlert(19, 0, out ok);
                    if (!ok) return Fail(set);
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    _note = set + "；结束回合后条 " + b.AlertLevel + "，时钟档 " + b.AlertTier + "，查看的人 " + b.InvestigatorId;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int spotId = -1;
                    foreach (BattleEvent e in b.Events) if (e.Type == EventType.AlertSpotted) spotId = e.UnitId;
                    Unit who = spotId >= 0 ? b.Find(spotId) : null;

                    bool log = who != null && BattleView.DevLogHas(Loc.T("nightrun.log.alert_spotted", Nm(who), b.Cfg.AlertSuspectAt, b.Cfg.AlertBarMax))
                        && BattleView.DevLogHas(Loc.T("nightrun.log.alert_rose_clock", b.Cfg.AlertClockCalm, b.Cfg.AlertBarMax, b.Cfg.AlertBarMax));
                    bool rule = who != null && who.Mood == Mood.Hostile && b.AlertTier == 3 && b.AlertLevel >= b.Cfg.AlertSuspectAt;
                    bool clock = BattleView.DevAlertClock == Loc.T("nightrun.battle.alert_clock_combat", b.Cfg.AlertClockCombat) && BattleView.DevAlertClockRed;
                    return (log && rule && clock ? "对：" : "不对：") + "发现你的 " + (who != null ? Nm(who) + " " + who.Mood : "没有")
                        + "；条 " + b.AlertLevel + "，时钟档 " + b.AlertTier + "'" + BattleView.DevAlertClock + "' 红底 " + BattleView.DevAlertClockRed
                        + "，查看的人 " + b.InvestigatorId + "；记录末尾 [" + string.Join(" / ", BattleView.DevLogTail(6).ToArray()) + "]";
                }
            });


            PeekEnter(StealthRoom, "警觉条宽限");
            _steps.Add(new Step
            {
                Slug = "stealth-grace", Name = "打昏一个人（开发）：条右边黄底'有人倒下：3 回合后每回合 +2'",
                Look = "条右边黄底深色字'有人倒下：3 回合后每回合 +2'，整句看得全、不压任务字和生命条",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!StealthReady(b)) return false;
                    _stTop = At(b, 20, 0);
                    _stLow = At(b, 11, 5);
                    if (_stTop == null || _stLow == null) return Fail("(20,0) 或 (11,5) 上没有小偷，布局变了");
                    StealthFaceRight(_stTop, _stLow);
                    string why = b.DevKnockOut(_stTop);
                    if (why != null) return Fail(why);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool clock = BattleView.DevAlertClock == Loc.TN("nightrun.battle.alert_clock_grace", 3, 3, b.Cfg.AlertClockDowned) && BattleView.DevAlertClockGrace && !BattleView.DevAlertClockRed;
                    UnityEngine.Rect? r = BattleView.DevAlertRect;
                    bool fits = r.HasValue && r.Value.xMax <= BattleView.DevHudBarsLeft - 15.5f && BattleView.DevObjectiveW <= r.Value.xMin;
                    return (clock && fits ? "对：" : "不对：") + "时钟'" + BattleView.DevAlertClock + "' 黄底 " + BattleView.DevAlertClockGrace + "，宽限剩 " + b.AlertGraceLeft;
                }
            });
            _steps.Add(new Step
            {
                Slug = "stealth-grace-over", Name = "结束三回合：换红底'有人倒下：每回合 +2'，记录写一句",
                Look = "条右边红底'有人倒下：每回合 +2'；记录有'有人倒下：警觉每回合 +2。'；条涨了 3 格",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    for (int i = 0; i < 3; i++)
                    {
                        StealthFaceRight(_stLow);
                        BattleView.DevDo(BattleAction.EndTurn());
                        BattleView.DevSettle();
                    }
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool clock = BattleView.DevAlertClock == Loc.T("nightrun.battle.alert_clock_downed", b.Cfg.AlertClockDowned) && BattleView.DevAlertClockRed && !BattleView.DevAlertClockGrace;
                    bool log = BattleView.DevLogHas(Loc.T("nightrun.log.alert_grace_over", b.Cfg.AlertClockDowned));
                    return (clock && log && b.AlertLevel == 3 ? "对：" : "不对：") + "时钟'" + BattleView.DevAlertClock + "' 红底 " + BattleView.DevAlertClockRed + "；条 " + b.AlertLevel
                        + "；记录末尾 [" + string.Join(" / ", BattleView.DevLogTail(6).ToArray()) + "]";
                }
            });


            _steps.Add(StealthFillStep("stealth-fill-0", 0, 0, "条 20 格全暗；右边红底'有人倒下：每回合 +2'"));
            _steps.Add(StealthFillStep("stealth-fill-half", 7, 3, "前 7 格实青，第 8~9 格浅青，第 10 格浅黄，其余暗"));
            _steps.Add(StealthFillStep("stealth-fill-17", 17, 0, "前 9 格实青、第 10~17 格实黄，第 18~19 格暗黄、第 20 格暗红"));
            _steps.Add(StealthFillStep("stealth-fill-19", 19, 0, "前 19 格亮（9 青、10 黄），只剩第 20 格暗红（满 20 会立刻发现你，摆不出来）"));
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static Unit _egUnit, _egFar;

        private static readonly LayoutEntry EngageMeleeRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "横扫跟着人转 · 小偷贴着你", Slug = "engage-melee-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##########",
                "#........#",
                "#..tP....#",
                "#........#",
                "##########")
        };

        private static readonly LayoutEntry EngagePursueRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "追击远近 · 一近一远两个小偷", Slug = "engage-pursue-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "################",
                "#..............#",
                "#.P...t.......t#",
                "#..............#",
                "################")
        };


        internal static void ForceCard(Battle b, Unit u, CardKind k, Unit at = null)
        {
            Battle.NoTakeRounds = 0;
            bool butt;
            DeckKind d = b.DeckFor(u, out butt);
            u.Mood = Mood.Hostile;

            u.Cards = new CardState { Deck = d, Butt = butt, FleeAlone = true, FleeHalf = true };
            u.Cards.Pile.Add((int)k);
            FoeTargets.Choose(b, u);
            if (at != null) AimState.On(u, new AimState(at.Id, null, null));
            u.Brain.Plan(b, u, new HashSet<int>());
        }

        private static void AddEngageSteps()
        {
            PeekEnter(EngageMeleeRoom, "横扫跟着人转、离开贴身多花 1 点");
            _steps.Add(new Step
            {
                Slug = "engage-sweep", Name = "拿铅管的小偷 (3,2) 亮横扫朝右（你在 (4,2)）；你挪到他上面 (3,1)（开发直接改位置，还挨着），指着他",
                Look = "红格是他上面一排三格 (2,1)(3,1)(4,1)，含你那一格；他头顶一道弧；说明框'横扫：打 20'、红字'按你当前的位置，本回合将攻击你'和'近战攻击你'一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _egUnit = At(b, 3, 2);
                    if (_egUnit == null) return Fail("(3,2) 上没有小偷，布局变了");
                    ForceCard(b, _egUnit, CardKind.Sweep);
                    Dir lit = _egUnit.Intent.Dir;
                    b.Player.Pos = new Pos(3, 1);
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevHover(3, 2);
                    _note = Nm(_egUnit) + " 亮 " + _egUnit.Intent.Kind + " 朝 " + lit + "；你挪到 (3,1) 后扫的方向 " + b.SweepDir(_egUnit);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _egUnit == null) return "不对：房间没了";
                    List<Pos> cells = b.IntentCells(_egUnit);
                    string hover = BattleView.DevHoverInfo;
                    bool ok = _egUnit.Intent.Kind == IntentKind.Sweep && _egUnit.Intent.Dir == Dir.Right && b.SweepDir(_egUnit) == Dir.Up
                        && cells.Contains(b.Player.Pos) && BattleView.DevCardText(_egUnit).Contains(Loc.T("nightrun.card.tip_hits"));
                    return (ok ? "对：" : "不对：") + "亮的朝 " + _egUnit.Intent.Dir + "，扫的朝 " + b.SweepDir(_egUnit) + "，红格 " + string.Join(" ", cells.ConvertAll(c => c.ToString()).ToArray())
                        + "；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "engage-disengage", Name = "同一间房：你回到 (4,2)（挨着他）、3 点行动点，按'预告'，指着 (6,2)（走 2 格，穿重甲也够得着）",
                Look = "落点预览框：'移动后剩余 1 行动点'，下一行黄字'与敌人相邻：移动额外消耗 1 行动点'；移动范围里圈是黄色（走完不够攻击），外圈淡虚线；红格是他右边一排三格（含你）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _egUnit == null || !Ready(b)) return false;
                    b.Player.Pos = new Pos(4, 2);
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    BattleView.DevShowAllIntents(true);
                    BattleView.DevRedraw();
                    BattleView.DevHover(6, 2);
                    _note = "移动一次 " + b.MoveCost() + " 点，贴身的 " + b.EngagedFoes().Count + " 个";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string t = BattleView.DevMovePreviewText ?? "";
                    int extra = b.MoveCost() - b.Cfg.CostOther;
                    bool ok = extra == 1 && t.Contains(Loc.T("nightrun.battle.mp_ap_left", b.Cfg.ActionPoints - 2)) && t.Contains(Loc.T("nightrun.battle.mp_disengage", 1));
                    return (ok ? "对：" : "不对：") + "移动一次 " + b.MoveCost() + " 点；预览写'" + t + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "engage-status", Name = "同一间房：关'预告'，指着你头顶'被贴身'那个图标",
                Look = "你头顶一排里有两个人挨着的黄色图标；右栏小块有橙色'被贴身'；说明框三行内：'被贴身：移动额外消耗 1 行动点。''贴身的敌人：小偷N。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _egUnit == null || !Ready(b)) return false;
                    BattleView.DevShowAllIntents(false);
                    b.Player.SprintMoves = 0;
                    _egUnit.StunTurns = 0;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    int i = 0;
                    string tip;
                    while ((tip = BattleView.DevHeadStatusHover(b.Player, i)) != null && !tip.StartsWith(Loc.T("nightrun.status.engaged"))) i++;
                    _note = "头顶 '" + BattleView.DevHeadNames(b.Player) + "'；小块 '" + BattleView.DevChipNames + "'";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string head = BattleView.DevHeadNames(b.Player) ?? "", chips = BattleView.DevChipNames, tip = BattleView.DevStatusTip ?? "", name = Loc.T("nightrun.status.engaged");
                    bool ok = b.MoveCostExtra == 1 && head.Contains(name) && chips.Contains(name)
                        && tip.Contains(Loc.T("nightrun.status.engaged_tip", 1)) && tip.Contains(Loc.T("nightrun.status.engaged_by", BattleView.UnitLabels(b.EngagedFoes())));
                    return (ok ? "对：" : "不对：") + "移动一次 " + b.MoveCost() + " 点；头顶 '" + head + "'；小块 '" + chips + "'；说明 '" + tip.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "engage-status-fail", Name = "同一间房：点走不到的远处格子 (8,1)",
                Look = "底下提示'无法到达（每次移动最多 N 格；与敌人相邻，消耗 2 行动点）。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.OnStatusHover(null, 0f, 0f, true);
                    BattleView.DevClick(8, 1, true);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int cells = b.MoveCellsOf(b.Player);
                    bool ok = BattleView.DevHint.Contains(Loc.TN("nightrun.battle.move_fail_range_engaged", cells, cells, b.MoveCost()));
                    return (ok ? "对：" : "不对：") + "提示 '" + BattleView.DevHint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "engage-status-off", Name = "同一间房：冲刺的免费移动还剩 2 次；再清掉冲刺、让小偷被打晕（开发直接改数）",
                Look = "两次都不亮：你头顶没有两人图标、右栏没有'被贴身'（截的是打晕这一次，右栏也没有'冲刺'）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _egUnit == null || !Ready(b)) return false;
                    string name = Loc.T("nightrun.status.engaged");
                    b.Player.SprintMoves = 2;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    bool sprint = !(BattleView.DevHeadNames(b.Player) ?? "").Contains(name) && !BattleView.DevChipNames.Contains(name);
                    _note = "冲刺时" + (sprint ? "不亮" : "还亮着") + "（移动一次 " + b.MoveCost() + " 点）";
                    b.Player.SprintMoves = 0;
                    _egUnit.StunTurns = 1;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _egUnit == null) return "不对：房间没了";
                    string name = Loc.T("nightrun.status.engaged"), head = BattleView.DevHeadNames(b.Player) ?? "", chips = BattleView.DevChipNames;
                    bool ok = _note.StartsWith("冲刺时不亮") && b.MoveCost() == b.Cfg.CostOther && !head.Contains(name) && !chips.Contains(name);
                    _egUnit.StunTurns = 0;
                    return (ok ? "对：" : "不对：") + _note + "；打晕时移动一次 " + b.MoveCost() + " 点，头顶 '" + head + "'，小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "engage-melee-restore", Name = "关'预告'（不截图）", Shot = false,
                Stage = () => { BattleView.DevShowAllIntents(false); BattleView.DevReset(); BattleView.DevRedraw(); return true; }
            });

            PeekEnter(EngagePursueRoom, "追击按锥落脚、远处够不着");
            _steps.Add(new Step
            {
                Slug = "engage-pursue", Name = "两个小偷都翻脸亮追击卡（近的 (6,2)、远的 (14,2)），你在 (2,2)，按'预告'",
                Look = "没有虚线、没有'1''2'；两人各画锥的两条黄边（朝你），锥里走得到的格子涂淡红一片（按'预告'全显不画红框）；你脚下没有红框（没指着谁）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _egUnit = At(b, 6, 2);
                    _egFar = At(b, 14, 2);
                    if (_egUnit == null || _egFar == null) return Fail("(6,2) 或 (14,2) 上没有小偷，布局变了");
                    ForceCard(b, _egUnit, CardKind.Pursue);
                    ForceCard(b, _egFar, CardKind.Pursue);
                    BattleView.DevReset();
                    BattleView.DevShowAllIntents(true);
                    BattleView.DevRedraw();
                    _note = "近的落脚 " + _egUnit.Intent.Dest + "，远的落脚 " + _egFar.Intent.Dest;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _egUnit == null || _egFar == null) return "不对：房间没了";
                    bool r1, r2;
                    Pos s1 = b.CardLanding(_egUnit, b.Player.Pos, out r1), s2 = b.CardLanding(_egFar, b.Player.Pos, out r2);
                    bool ok = _egUnit.Intent.Kind == IntentKind.Pursue && _egFar.Intent.Kind == IntentKind.Pursue
                        && s1 == new Pos(3, 2) && r1 && s2 == new Pos(11, 2) && !r2 && !BattleView.DevYouFramed && BattleView.DevTintReach > 0;
                    return (ok ? "对：" : "不对：") + "近的落脚 " + s1 + " 打得到 " + r1 + "；远的落脚 " + s2 + " 打得到 " + r2 + "；淡红 " + BattleView.DevTintReach + " 格，你脚下红框 " + BattleView.DevYouFramed;
                }
            });
            _steps.Add(new Step
            {
                Slug = "engage-pursue-restore", Name = "关'预告'（不截图）", Shot = false,
                Stage = () => { BattleView.DevShowAllIntents(false); BattleView.DevReset(); BattleView.DevRedraw(); return true; }
            });
        }
    }
}

namespace NightRun
{






    internal static partial class DevInspect
    {
        private static Unit _pkGun;

        private static readonly LayoutEntry PeekPillar = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "探头 · 柱子后同一行", Slug = "peek-pillar-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "########",
                "#......#",
                "#P#..g.#",
                "#......#",
                "########")
        };

        private static void AddPeekSteps()
        {
            PeekEnter(PeekPillar, "柱子后同一行");
            _steps.Add(new Step
            {
                Slug = "peek-pillar", Name = "柱子：你在 (1,2) 拿 .22，墙柱 (2,2)，墙柱正后面 (5,2) 拿枪的小偷翻脸，选定他、指着他",
                Look = "你站的格子到上面 (1,1) 画一段线、框出 (1,1)，瞄准线从 (1,1) 画到他；黑色命中牌子灰字有'自方框处探头'，没有'目标有掩体'；"
                    + "距离按你站的格子算（4 格）；牌子、说明框不压人、不出地图",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    _pkGun = At(b, 5, 2);
                    if (_pkGun == null) return Fail("(5,2) 上没有拿枪的小偷，布局变了");

                    _pkGun.Mood = Mood.Hostile;
                    ForceCard(b, _pkGun, CardKind.SeekFire);
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevClick(5, 2, false);
                    BattleView.DevHover(5, 2);
                    ShotPreview v = b.PreviewShot(GunHand(b), _pkGun);
                    _note = "预览：看得见 " + v.Visible + "，探头 " + v.Peek + " 自 " + v.From + "，站 " + v.Stand + "，距离 " + v.Distance + "，命中 " + v.Chance + "%，掩体 -" + v.CoverPenalty;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _pkGun == null) return "不对：房间没了";
                    ShotPreview v = b.PreviewShot(GunHand(b), _pkGun);
                    string t = BattleView.DevBadgeText ?? "";
                    bool rule = v.Visible && v.Peek && v.From == new Pos(1, 1) && v.Stand == new Pos(1, 2) && v.CoverPenalty == 0 && v.Distance == 4
                        && !b.CanSee(b.Player.Pos, _pkGun.Pos);
                    bool text = t.Contains("自方框处探头") && !t.Contains("目标掩体");
                    return (rule && text ? "对：" : "不对：") + "站着看得见 " + b.CanSee(b.Player.Pos, _pkGun.Pos) + "，探头 " + v.Peek + " 自 " + v.From
                        + "，掩体 -" + v.CoverPenalty + "，距离 " + v.Distance + "；牌子写'" + t + "'";
                }
            });

            ExpEnter("den-core-1", "截图那局：箱子后挨打");
            _steps.Add(new Step
            {
                Slug = "peek-core", Name = "贼窝核心 1：你挪到 (13,6)（头顶箱子），拿铁铸10 的小偷挪到 (14,3)、翻脸，选定他、指着他",
                Look = "他头顶是开枪的准心，没有从站的格子到旁边一格的虚线框；红线从他站的格子直接画到你；"
                    + "说明框'向你射击：命中 N%'，下面灰字有'你的掩体 -25'，整段没有'探头'两个字；你选定他时的命中牌子照常；不压人、不出地图",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    _pkGun = null;
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly && !u.Down && u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Caliber == 10) { _pkGun = u; break; }
                    if (_pkGun == null) return Fail("贼窝核心 1 里没有拿铁铸10 的小偷，布局变了");
                    Pos you = new Pos(13, 6), his = new Pos(14, 3);
                    Unit block = b.UnitAt(you);
                    if (block != null && block != b.Player) return Fail(you + " 上站着人");
                    block = b.UnitAt(his);
                    if (block != null && block != _pkGun) return Fail(his + " 上站着人");
                    Teleport(b, you);
                    _pkGun.Pos = his;
                    _pkGun.Mood = Mood.Hostile;
                    _pkGun.Gun.Jammed = false;
                    if (_pkGun.Gun.Loaded <= 0) _pkGun.Gun.Loaded = _pkGun.Gun.Weapon.Magazine;
                    ForceCard(b, _pkGun, CardKind.SeekFire);
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevClick(his.X, his.Y, false);
                    BattleView.DevHover(his.X, his.Y);
                    ShotPreview v = b.PreviewEnemyShot(_pkGun);
                    _note = Nm(_pkGun) + " 意图 " + _pkGun.Intent.Kind + "；他打你：看得见 " + v.Visible + "，探头 " + v.Peek + " 自 " + v.From + "，命中 " + v.Chance + "%，你的掩体 -" + v.CoverPenalty;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _pkGun == null) return "不对：房间没了";
                    ShotPreview v = b.PreviewEnemyShot(_pkGun);
                    string info = Plain(BattleView.DevHoverInfo);
                    bool rule = _pkGun.Intent.Kind == IntentKind.Reposition && v.Visible && !v.Peek && v.From == new Pos(14, 3) && v.CoverPenalty > 0;
                    bool text = info.Contains("向你射击") && info.Contains("命中 " + v.Chance + "%") && info.Contains("你的掩体 -" + v.CoverPenalty) && !info.Contains("探头");
                    return (rule && text ? "对：" : "不对：") + "意图 " + _pkGun.Intent.Kind + "，探头 " + v.Peek + " 自 " + v.From + "，命中 " + v.Chance + "%，你的掩体 -" + v.CoverPenalty
                        + "；说明框" + (text ? "写对了" : "写的是'" + info.Replace("\n", " / ") + "'");
                }
            });
        }


        private static void PeekEnter(LayoutEntry e, string why)
        {
            _steps.Add(new Step
            {
                Slug = e.Slug, Name = "进房间：" + e.Name + "（" + why + "）", Shot = false,
                Stage = () =>
                {
                    _roomOk = false;
                    BattleView.DevReset();
                    if (!RunSession.DevJump(e, true)) return Fail("进不去 " + e.Slug);
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("进了 " + e.Slug + " 却没有战斗");
                    _room = e.Slug;
                    _usedPicks.Clear();
                    _entryOf = b;
                    _entry = b.Player.Pos;
                    _roomOk = true;
                    _index.AppendLine("—— " + e.Name + "（" + why + "）——");
                    return true;
                }
            });
        }
    }
}


namespace NightRun
{











    internal static partial class DevInspect
    {
        private static readonly LayoutEntry TraitsRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "四种人 · 贼窝潜行（测试房）", Slug = "traits-room", Kind = RoomKind.Sneak, Danger = 2,
            Layout = new RoomLayout(0,
                "..#...................",
                "..#..t........t.......",
                "..#...................",
                "P.#.....t........t...E",
                "..#...................",
                "..#...................",
                "......................")
        };

        private static Unit _trA, _trB, _trC, _trD;


        private static void TrPlan(Battle b, Unit u)
        {
            if (u != null && u.Brain != null) u.Brain.Plan(b, u, new HashSet<int>());
        }


        private static bool TraitsReady(Battle b)
        {
            if (b == null || !Ready(b)) return false;
            Learn.DevReset(true, false);
            BattleView.DevShowAllIntents(false);
            BattleView.DevReset();
            return true;
        }

        private static string TraitsSetup(Battle b)
        {
            _trA = At(b, 5, 1); _trB = At(b, 14, 1); _trC = At(b, 8, 3); _trD = At(b, 17, 3);
            if (_trA == null || _trB == null || _trC == null || _trD == null) return "(5,1)(14,1)(8,3)(17,3) 上少了人，布局变了";
            _trA.Facing = Dir.Right; _trA.Trait = Trait.Patrol; _trA.Patrol = new[] { new Pos(5, 1), new Pos(9, 1) }; _trA.PatrolIndex = 1; _trA.PatrolOneWay = false;
            _trB.Facing = Dir.Down; _trB.Trait = Trait.Look; _trB.Patrol = null;
            _trC.Facing = Dir.Right; _trC.Trait = Trait.Wander; _trC.Patrol = null;
            _trD.Facing = Dir.Left; _trD.Trait = Trait.Erratic; _trD.ErraticKind = ErraticKind.Vertical; _trD.ErraticCells = null; _trD.Patrol = null;
            foreach (Unit u in new[] { _trA, _trB, _trC, _trD }) TrPlan(b, u);
            BattleView.DevRedraw();
            return null;
        }


        private static string TraitIconBad(Battle b, Unit u, string want)
        {
            string name = BattleView.DevTraitIcon(u);
            if (name != want) return Nm(u) + " 图标'" + name + "'（要 " + want + "）";
            Rect? r = BattleView.DevTraitRect(u);
            Rect? row = null;
            foreach (KeyValuePair<string, Rect> kv in BattleView.DevHeadRows(u)) if (kv.Key == "意图") row = kv.Value;
            if (!r.HasValue || !row.HasValue) return Nm(u) + " 缺框";
            if (r.Value.xMin < row.Value.xMin || r.Value.yMin < row.Value.yMin || r.Value.yMax > row.Value.yMax || r.Value.xMin > row.Value.xMin + r.Value.width * 0.5f)
                return Nm(u) + " 特性图标 " + r.Value + " 不在意图一排 " + row.Value + " 的最左边";
            return HeadRowsBad(b);
        }




        private static string HeadRowsBad(Battle b)
        {
            var bad = new List<string>();
            var all = new List<KeyValuePair<Unit, KeyValuePair<string, Rect>>>();
            foreach (Unit u in b.Units)
            {
                if (u.Down) continue;
                Rect? body = BattleView.DevBodyRect(u);
                List<KeyValuePair<string, Rect>> rows = BattleView.DevHeadRows(u);
                if (rows.Count == 0 || !body.HasValue) { bad.Add(Nm(u) + " 头顶没画"); continue; }
                foreach (KeyValuePair<string, Rect> kv in rows)
                {
                    Rect r = kv.Value;
                    string at = Nm(u) + u.Pos + " " + kv.Key + " x " + r.xMin.ToString("0.0") + "–" + r.xMax.ToString("0.0") + " y " + r.yMin.ToString("0.0") + "–" + r.yMax.ToString("0.0");
                    if (r.xMin < body.Value.xMin - 0.01f || r.xMax > body.Value.xMax + 0.01f) bad.Add(at + " 出了自己那一格（x " + body.Value.xMin + "–" + body.Value.xMax + "）");
                    if (r.yMin < BattleView.DevMapTop) bad.Add(at + " 伸出地图上沿 " + BattleView.DevMapTop);
                    if (r.Overlaps(body.Value)) bad.Add(at + " 压了自己的身子（顶 " + body.Value.yMin + "）");
                    foreach (KeyValuePair<Unit, KeyValuePair<string, Rect>> o in all)
                        if (o.Value.Value.Overlaps(r)) bad.Add(at + " 压了 " + Nm(o.Key) + o.Key.Pos + " 的" + o.Value.Key);
                    all.Add(new KeyValuePair<Unit, KeyValuePair<string, Rect>>(u, kv));
                }
            }
            return bad.Count == 0 ? null : string.Join("；", bad.ToArray());
        }

        private static void AddTraitsSteps()
        {
            PeekEnter(TraitsRoom, "四种人");


            _steps.Add(new Step
            {
                Slug = "traits-icons", Name = "摆好四种人（开发）：A 巡逻、B 张望、C 游荡、D 行踪不定",
                Look = "四个小偷头顶意图那一排最左边各一个灰白小图标，后面是黄色意图图标：A (5,1) 往返箭头、B (14,1) 转圈箭头、C (8,3) 弯曲的路、D (17,3) 骰子；"
                    + "小图标和黄色图标同一块深色底、上下对齐，不压红色血条、不压脸；地上没有虚线、没有粉色格子（没指着谁、没开预告）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!TraitsReady(b)) return false;
                    string bad = TraitsSetup(b);
                    if (bad != null) return Fail(bad);
                    _note = "A " + _trA.Trait + "，B " + _trB.Trait + "，C " + _trC.Trait + " 要走 " + TrCells(b.WanderPath(_trC)) + "，D " + _trD.Trait + "/" + _trD.ErraticKind + " 范围 " + TrCells(b.ErraticRange(_trD));
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    var bad = new List<string>();
                    string x;
                    if ((x = TraitIconBad(b, _trA, "nr_icon_trait_patrol")) != null) bad.Add(x);
                    if ((x = TraitIconBad(b, _trB, "nr_icon_trait_look")) != null) bad.Add(x);
                    if ((x = TraitIconBad(b, _trC, "nr_icon_trait_wander")) != null) bad.Add(x);
                    if ((x = TraitIconBad(b, _trD, "nr_icon_trait_erratic")) != null) bad.Add(x);
                    if (BattleView.DevTraitIcon(b.Player) != "") bad.Add("你头上也画了特性图标");
                    if (BattleView.DevWander.Count != 0 || BattleView.DevErraticIds.Count != 0) bad.Add("没指着谁也画了游荡虚线 " + BattleView.DevWander.Count + " 条、粉色 " + BattleView.DevErraticIds.Count + " 人");
                    Rect? ra = BattleView.DevTraitRect(_trA);
                    return (bad.Count == 0 ? "对：" : "不对：" + string.Join("；", bad.ToArray()) + "；")
                        + "图标 A " + BattleView.DevTraitIcon(_trA) + " B " + BattleView.DevTraitIcon(_trB) + " C " + BattleView.DevTraitIcon(_trC) + " D " + BattleView.DevTraitIcon(_trD)
                        + "；A 的框 " + (ra.HasValue ? ra.Value.xMin + "," + ra.Value.yMin + " " + ra.Value.width + "×" + ra.Value.height : "没有")
                        + "；头顶意图 A " + BattleView.DevHeadIcon(_trA) + " C " + BattleView.DevHeadIcon(_trC) + " D " + BattleView.DevHeadIcon(_trD);
                }
            });


            _steps.Add(new Step
            {
                Slug = "traits-pacified", Name = "把 B 改成已放行（开发）：他头上不该有特性图标；查完改回没发现你（不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _trB == null) return Fail("房间没了");
                    _trB.Mood = Mood.Pacified;
                    BattleView.DevRedraw();
                    _note = "B 头上 '" + BattleView.DevTraitIcon(_trB) + "'，A 头上 '" + BattleView.DevTraitIcon(_trA) + "'";
                    _trB.Mood = Mood.Unaware;
                    TrPlan(b, _trB);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    bool ok = _note.StartsWith("B 头上 ''") && _note.Contains("A 头上 'nr_icon_trait_patrol'") && BattleView.DevTraitIcon(_trB) == "nr_icon_trait_look";
                    return (ok ? "对：" : "不对：") + _note + "；改回后 B 头上 '" + BattleView.DevTraitIcon(_trB) + "'";
                }
            });


            AddTraitHover("traits-patrol", "指着 A（巡逻）", () => _trA, "nightrun.battle.trait_patrol",
                "说明框里'尚未发现你：巡逻中……'下面一行'巡逻：沿固定路线往返。'；地上 A 的橙色箭头和橙色小点（下一步）");
            AddTraitHover("traits-look", "指着 B（张望）", () => _trB, "nightrun.battle.trait_look",
                "说明框里'尚未发现你：原地张望……'下面一行'张望：原地站立，每回合可能顺时针转向。'；B 朝下的黄底加深");


            _steps.Add(new Step
            {
                Slug = "traits-wander", Name = "指着 C（游荡）",
                Look = "从 C 起一条橙色虚线一格一格走到落脚格、尖上一个箭头；落脚格再往后一格一个灰色问号；落脚格附近有橙色小点（走到后看得到的）、没有橙色实线箭头；"
                    + "说明框'尚未发现你'下面一行'游荡：本回合将移动至虚线处，之后去向不明。'；说明框不压虚线和问号",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _trC == null) return Fail("房间没了");
                    BattleView.DevReset();
                    BattleView.DevHover(_trC.Pos.X, _trC.Pos.Y);
                    _note = "C 在 " + _trC.Pos + "，要走 " + TrCells(b.WanderPath(_trC));
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    List<Pos> path = b.WanderPath(_trC);
                    BattleView.DevWanderMark m = default(BattleView.DevWanderMark);
                    bool found = false;
                    foreach (BattleView.DevWanderMark w in BattleView.DevWander) if (w.Id == _trC.Id) { m = w; found = true; }
                    bool line = found && path != null && path.Count > 0 && m.Line.Count == path.Count + 1 && m.Line[0] == _trC.Pos;
                    if (line) for (int i = 0; i < path.Count; i++) if (m.Line[i + 1] != path[i]) line = false;
                    bool q = false;
                    if (line)
                    {
                        Pos dest = path[path.Count - 1], prev = m.Line[m.Line.Count - 2];
                        var beyond = new Pos(dest.X + dest.X - prev.X, dest.Y + dest.Y - prev.Y);
                        bool corner = !b.Grid.Walkable(beyond) || b.UnitAt(beyond) != null;
                        q = m.Corner == corner && m.Question == (corner ? dest : beyond);
                    }
                    string hover = BattleView.DevHoverInfo ?? "";
                    bool text = hover.Contains(Loc.T("nightrun.battle.trait_wander")) && hover.Contains(Loc.T("nightrun.battle.mood_unaware_plain"))
                        && !hover.Contains(Loc.T("nightrun.battle.still_look_none"));
                    bool onlyC = BattleView.DevWander.Count == 1 && BattleView.DevErraticIds.Count == 0;
                    return (line && q && text && onlyC ? "对：" : "不对：") + "要走 " + TrCells(path) + "；画了 " + BattleView.DevWander.Count + " 条"
                        + (found ? "，线 " + TrCells(m.Line) + "，问号在 " + m.Question + (m.Corner ? "（落脚格右上角）" : "（往后一格）") : "，没画 C 的")
                        + "；说明框'" + hover.Replace("\n", " / ") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "traits-erratic", Name = "指着 D（行踪不定，上下来回）",
                Look = "D 那一列上下一串深粉格子（他可能站到的），周围一大片浅粉格子（他可能看到的；他现在看得到的黄底照旧黄）；粉色和黄底、橙点、绿色出入口分得开；"
                    + "地上没有 D 的虚线和箭头；说明框'尚未发现你'下面一行'行踪不定：可能出现在深粉色范围内，可能看见浅粉色范围。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _trD == null) return Fail("房间没了");
                    BattleView.DevReset();
                    BattleView.DevHover(_trD.Pos.X, _trD.Pos.Y);
                    _note = "D 在 " + _trD.Pos + "，可能站到 " + TrCells(b.ErraticRange(_trD)) + "，可能看到 " + TrCount(b.ErraticVision(_trD)) + " 格";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    List<Pos> range = b.ErraticRange(_trD), see = b.ErraticVision(_trD);
                    if (range == null || see == null) return "不对：规则层没给 D 的范围";
                    var vision = new HashSet<Pos>();
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && u.Mood == Mood.Unaware) foreach (Pos c in b.VisionOf(u)) vision.Add(c);
                    var stand = new HashSet<Pos>(range);
                    int standWant = 0, standOk = 0, seeWant = 0, seeOk = 0;
                    var miss = new List<string>();
                    foreach (Pos c in range)
                    {
                        if (c == _trD.Pos) continue;
                        standWant++;
                        if (BattleView.DevTintIs(c, true)) standOk++; else miss.Add("深粉缺 " + c);
                    }
                    foreach (Pos c in see)
                    {
                        if (stand.Contains(c) || vision.Contains(c) || c == _trD.Pos) continue;
                        seeWant++;
                        if (BattleView.DevTintIs(c, false)) seeOk++; else miss.Add("浅粉缺 " + c);
                    }
                    int standAll = BattleView.DevErraticTinted(true), seeAll = BattleView.DevErraticTinted(false);
                    string hover = BattleView.DevHoverInfo ?? "";
                    bool text = hover.Contains(Loc.T("nightrun.battle.trait_erratic")) && hover.Contains(Loc.T("nightrun.battle.mood_unaware_plain"));
                    bool ok = range.Count >= 4 && standOk == standWant && seeOk == seeWant && standAll == standWant && seeAll == seeWant && seeWant > 0
                        && BattleView.DevErraticIds.Count == 1 && BattleView.DevWander.Count == 0 && text;
                    return (ok ? "对：" : "不对：") + "深粉 " + standOk + "/" + standWant + "（地图上共 " + standAll + "），浅粉 " + seeOk + "/" + seeWant + "（地图上共 " + seeAll + "）"
                        + "，范围 " + TrCells(range) + (miss.Count > 0 ? "；" + string.Join(" ", miss.GetRange(0, Mathf.Min(6, miss.Count)).ToArray()) : "")
                        + "；说明框'" + hover.Replace("\n", " / ") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "traits-all", Name = "不指着人，按'预告'（开发）",
                Look = "C 的橙色虚线和灰问号、D 的深粉浅粉格子同时画出来；A 的橙色箭头、各人的橙色小点照旧；四个特性图标照旧",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    BattleView.DevReset();
                    BattleView.DevShowAllIntents(true);
                    return true;
                },
                Check = () =>
                {
                    bool c = false, d = BattleView.DevErraticIds.Contains(_trD.Id);
                    foreach (BattleView.DevWanderMark w in BattleView.DevWander) if (w.Id == _trC.Id) c = true;
                    return (c && d && BattleView.DevErraticTinted(true) > 0 ? "对：" : "不对：") + "游荡虚线 " + BattleView.DevWander.Count + " 条（有 C " + c + "），粉色 " + BattleView.DevErraticIds.Count + " 人（有 D " + d + "），深粉 " + BattleView.DevErraticTinted(true) + " 格";
                }
            });


            _steps.Add(new Step
            {
                Slug = "traits-crowd", Name = "A 改张望、三人挪到 (13,5)(14,5)(15,5) 挨成一排（A、B 张望，C 游荡），都 180 血，B、C 流血（开发）",
                Look = "第 5 行三个小偷挨着：三根血条一样高、都不出自己那一格，左边写 180；特性图标都在意图一排最左；B、C 最下面一小排红色血滴（流血）；没有东西互相压着",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!TraitsReady(b) || _trA == null || _trB == null || _trC == null) return Fail("房间没了");
                    _trA.Pos = new Pos(13, 5); _trA.Facing = Dir.Down; _trA.Trait = Trait.Look; _trA.Patrol = null;
                    _trB.Pos = new Pos(14, 5);
                    _trC.Pos = new Pos(15, 5); _trC.Facing = Dir.Down;
                    foreach (Unit u in new[] { _trA, _trB, _trC }) { u.MaxHp = 180; u.Hp = 180; }
                    _trB.States.Put(new BleedState(true, 0)); _trC.States.Put(new BleedState(true, 0));
                    foreach (Unit u in new[] { _trA, _trB, _trC }) TrPlan(b, u);
                    BattleView.DevRedraw();
                    Rect? ba = BattleView.DevBarRect(_trA), bb = BattleView.DevBarRect(_trB), bc = BattleView.DevBarRect(_trC);
                    _note = "血条 y：A " + (ba.HasValue ? ba.Value.yMin.ToString() : "?") + " B " + (bb.HasValue ? bb.Value.yMin.ToString() : "?") + " C " + (bc.HasValue ? bc.Value.yMin.ToString() : "?")
                        + "；头顶一排 B '" + BattleView.DevHeadNames(_trB) + "' C '" + BattleView.DevHeadNames(_trC) + "'";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    var bad = new List<string>();
                    string x;
                    if ((x = TraitIconBad(b, _trA, "nr_icon_trait_look")) != null) bad.Add(x);
                    if ((x = TraitIconBad(b, _trB, "nr_icon_trait_look")) != null) bad.Add(x);
                    if ((x = TraitIconBad(b, _trC, "nr_icon_trait_wander")) != null) bad.Add(x);
                    Rect? ba = BattleView.DevBarRect(_trA), bb = BattleView.DevBarRect(_trB);
                    if (!(ba.HasValue && bb.HasValue && bb.Value.width < BattleView.DevCell && ba.Value.width == bb.Value.width)) bad.Add("血条不是一格宽");
                    if (BattleView.DevStatusRects().Count < 2) bad.Add("B、C 头顶没画流血");
                    return (bad.Count == 0 ? "对：" : "不对：" + string.Join("；", bad.ToArray()) + "；") + _note + "；格子 " + BattleView.DevCell
                        + "；状态图标 " + BattleView.DevStatusRects().Count + " 个";
                }
            });


            _steps.Add(new Step
            {
                Slug = "traits-card", Name = "情境卡'视野与察觉'（开发：先当作看过'基本操作'）",
                Look = "右栏情境卡'视野与察觉'：警觉条那段后面一段'尚未发现你的人分四种，头顶左侧的灰白图标标明其种类：巡逻的人……行踪不定的人……'；卡片整张在右栏里，不压记录标题",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    BattleView.DevShowAllIntents(false);
                    BattleView.DevReset();
                    Learn.DevReset(true, true);
                    Learn.Show("ops");
                    Learn.Close();
                    BattleView.DevRedraw();
                    _note = Learn.DevNote();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string body = Learn.Body("vision", b.Cfg);
                    bool ok = Learn.Showing == "vision" && body.Contains(Loc.T("nightrun.learn.vision_traits"));
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "traits-help", Name = "关掉情境卡，打开'?'说明，翻到'预告'页（'视野'页放不下）",
                Look = "'预告'页末尾（窜开那条后面）多五条：'头顶左侧的灰白图标：……'、'往返箭头：巡逻……'、'转圈箭头：张望……'、'弯曲的路：游荡……'、'骰子：行踪不定……'，冒号前是浅蓝；整页字在框里，不压最底下'再次点击问号以关闭。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    BattleView.DevCloseCard();
                    Learn.DevReset(true, false);
                    BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(2);
                    _note = BattleView.DevHelpNote();
                    return true;
                },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote();
                    return (n.Contains("页签 预告") && n.Contains("装得下=True") && n.Contains("显示=True") ? "对：" : "不对：") + n;
                }
            });
            _steps.Add(new Step
            {
                Slug = "traits-help-close", Name = "关上'?'说明（不截图）", Shot = false,
                Stage = () => { BattleView.DevToggleHelp(); BattleView.DevRedraw(); return true; }
            });
            AddHeadBarSteps();
        }





        private static void AddHeadBarSteps()
        {
            _steps.Add(new Step
            {
                Slug = "headbar-row", Name = "你挪到 (12,5) 挨着三人一排，45/100 血、行动点 2/3、流血（开发）",
                Look = "你头顶一块：左边写 45，血条是警告色（和顶栏生命条同色）、剩不到一半；下面贴一根同宽的行动条，3 格亮 2 格；流血红滴在它下面一小排；"
                    + "你和右边三人的东西互相不压，都在自己那一格",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _trA == null) return Fail("房间没了");
                    BattleView.DevReset();
                    b.Player.MaxHp = 100; b.Player.Hp = 45; b.Player.AP = 2; b.Player.States.Put(new BleedState(true, 0));
                    Teleport(b, new Pos(12, 5));
                    return true;
                },
                Check = () => HeadBarBad(Cur(), 45, 100, 2)
            });
            _steps.Add(new Step
            {
                Slug = "headbar-top", Name = "你挪到第 0 行 (10,0)，满血、行动点 3/3、不流血（开发）",
                Look = "你头顶的一块整块在地图里（不伸进地图上方警觉条那一行），绿色满血、行动 3 格全亮",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    BattleView.DevReset();
                    b.Player.Hp = 100; b.Player.AP = 3; b.Player.States.Drop<BleedState>();
                    Teleport(b, new Pos(10, 0));
                    return true;
                },
                Check = () => HeadBarBad(Cur(), 100, 100, 3)
            });
        }


        private static string HeadBarBad(Battle b, int hp, int max, int ap)
        {
            if (b == null) return "不对：房间没了";
            Rect? me = BattleView.DevMeBarRect();
            if (!me.HasValue) return "不对：你头顶没画";
            var bad = new List<string>();
            float want = BattleView.DevMeHpFullW * hp / max, got = BattleView.DevMeHpFillW;
            if (Mathf.Abs(want - got) > 0.6f) bad.Add("血条填充 " + got + "（要 " + want + "）");
            if (BattleView.DevMeApLit != ap) bad.Add("行动点亮 " + BattleView.DevMeApLit + "（要 " + ap + "）");
            string rows = HeadRowsBad(b);
            if (rows != null) bad.Add(rows);
            Rect m = me.Value;
            return (bad.Count == 0 ? "对：" : "不对：" + string.Join("；", bad.ToArray()) + "；") + "这一块 x " + m.xMin + "–" + m.xMax + " y " + m.yMin + "–" + m.yMax
                + "；格子 " + BattleView.DevCell;
        }


        private static void AddTraitHover(string slug, string name, System.Func<Unit> who, string key, string look)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit u = who();
                    if (b == null || b.IsOver || u == null) return Fail("房间没了");
                    BattleView.DevReset();
                    BattleView.DevHover(u.Pos.X, u.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Unit u = who();
                    string hover = BattleView.DevHoverInfo ?? "", line = Loc.T(key);
                    bool ok = hover.Contains(line) && BattleView.DevTraitLine(u) == line;
                    return (ok ? "对：" : "不对：") + "说明框'" + hover.Replace("\n", " / ") + "'；图标说明'" + BattleView.DevTraitLine(u) + "'";
                }
            });
        }

        private static string TrCells(List<Pos> cells)
        {
            if (cells == null) return "（空）";
            var s = new List<string>();
            foreach (Pos c in cells) s.Add(c.ToString());
            return "[" + string.Join(" ", s.ToArray()) + "]";
        }

        private static int TrCount(List<Pos> cells) { return cells == null ? -1 : cells.Count; }
    }
}


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly LayoutEntry WitnessRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "看板 110 · 视野里放倒同伴（测试房）", Slug = "witness-room", Kind = RoomKind.Sneak, Danger = 2,
            Layout = new RoomLayout(0,
                "......................",
                "...........t..........",
                "P.........t..........E",
                "......................",
                "......................",
                "......................")
        };

        private static Unit _wiVictim, _wiMate;


        private static string WitnessSetup(Battle b, Dir mateFacing)
        {
            if (b == null || !Ready(b)) return "房间没准备好";
            _wiVictim = At(b, 10, 2);
            _wiMate = At(b, 11, 1);
            if (_wiVictim == null || _wiMate == null) return "(10,2) 或 (11,1) 上没有小偷，布局变了";
            if (_wiVictim.Down || _wiMate.Down) return "上一步已经有人倒下，摆不回去";
            b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("kitchen_cleaver", WeaponClass.Blade, b.Cfg));
            b.Player.Hands[1] = null;
            b.Player.ArmorWeight = ArmorWeight.Light;
            b.Player.AP = b.Cfg.ActionPoints;
            foreach (Unit u in new[] { _wiVictim, _wiMate })
            {
                u.Patrol = null; u.HasNextFacing = false; u.Mood = Mood.Unaware;
            }
            _wiVictim.Facing = Dir.Up; _wiVictim.Hp = 1; _wiVictim.Armor = 0;
            _wiMate.Facing = mateFacing;
            Learn.DevReset(true, false);
            BattleView.DevReset();
            Teleport(b, new Pos(7, 2));
            return null;
        }


        private static string WitnessStrike(Battle b)
        {
            if (!BattleView.DevDo(BattleAction.Move(new Pos(9, 2)))) return "走不到 (9,2)";
            BattleView.DevSettle();
            if (b.Player.Pos != new Pos(9, 2)) return "没停在 (9,2)，在 " + b.Player.Pos;
            if (_wiVictim.Mood != Mood.Unaware || _wiMate.Mood != Mood.Unaware) return "走过去时就被发现了：同伴 " + _wiVictim.Mood + "，小偷2 " + _wiMate.Mood;
            BattleView.DevClick(10, 2, false);
            if (!BattleView.DevMenuOpen) return "点同伴没出菜单";

            int hitMin = b.Cfg.HitMin, hitMax = b.Cfg.HitMax;
            b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
            bool picked = BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_attack"));
            b.Cfg.HitMin = hitMin; b.Cfg.HitMax = hitMax;
            if (!picked) return "菜单里没有'攻击'：" + BattleView.DevMenuLabels();
            BattleView.DevSettle();
            return null;
        }

        private static void AddWitnessSteps()
        {
            PeekEnter(WitnessRoom, "看板 110");
            foreach (bool facing in new[] { true, false })
            {
                bool f = facing;
                string tag = f ? "face" : "back";
                string pose = f ? "小偷2 面朝下（同伴在他视野里）" : "小偷2 面朝上（背对同伴，对照）";
                if (!f) PeekEnter(WitnessRoom, "看板 110 对照");
                _steps.Add(new Step
                {
                    Slug = "witness-" + tag + "-before", Name = pose + "：你在 (7,2)，动手前", LogTail = 0,
                    Look = f ? "右边两个小偷：左下那个面朝上，右上那个面朝下，左下那人站在右上那人的黄色视野里；你左边离他三格，脚下那格不在黄底里"
                             : "右上那个小偷面朝上，黄色视野在他上面；左下那人不在任何人的黄色视野里",
                    Stage = () =>
                    {
                        Battle b = Cur();
                        string err = WitnessSetup(b, f ? Dir.Down : Dir.Up);
                        if (err != null) return Fail(err);
                        _note = "小偷2 看得见同伴 " + b.Sees(_wiMate, _wiVictim.Pos, false) + "，看得见 (9,2) " + b.Sees(_wiMate, new Pos(9, 2), false)
                            + "，同伴看得见 (9,2) " + b.Sees(_wiVictim, new Pos(9, 2), false);
                        return true;
                    },
                    Check = () =>
                    {
                        Battle b = Cur();
                        if (b == null) return "不对：房间没了";
                        bool ok = b.Sees(_wiMate, _wiVictim.Pos, false) == f && !b.Sees(_wiMate, new Pos(9, 2), false) && !b.Sees(_wiVictim, new Pos(9, 2), false);
                        return (ok ? "对：" : "不对：") + _note;
                    }
                });
                _steps.Add(new Step
                {
                    Slug = "witness-" + tag + "-strike", Name = pose + "：走到同伴左边 (9,2)，点同伴、选'攻击'，一刀放倒", LogTail = 8,
                    Look = f ? "左下那人倒地；右上那人当场变成敌对；右栏记录有'转头并目击了你的攻击'一行，没有'不确定攻击者'"
                             : "左下那人倒地；右上那人照旧没发现你（头上还是特性和意图图标），记录里没有'目击'",
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || b.IsOver) return Fail("房间已结束");
                        string err = WitnessStrike(b);
                        if (err != null) return Fail(err);
                        return true;
                    },
                    Check = () =>
                    {
                        Battle b = Cur();
                        if (b == null) return "不对：房间没了";
                        bool down = _wiVictim.Down;
                        bool wit = false;
                        foreach (BattleEvent e in b.Events)
                            if (e.Type == EventType.Witnessed && e.UnitId == _wiMate.Id && e.TargetId == _wiVictim.Id) wit = true;
                        bool hostile = _wiMate.Mood == Mood.Hostile;

                        bool line = BattleView.DevLogHas("转头并目击了你的攻击");
                        bool unsure = BattleView.DevLogHas("不确定攻击者"), miss = BattleView.DevLogHas("攻击落空");
                        bool ok = down && !miss && !unsure && (f ? wit && line && hostile : !wit && _wiMate.Mood == Mood.Unaware);
                        return (ok ? "对：" : "不对：") + "同伴倒下 " + down + "（" + _wiVictim.Body + "），小偷2 " + _wiMate.Mood + "，记了目击 " + wit
                            + "，记录有'转头并目击了你的攻击' " + line + "、有'不确定攻击者' " + unsure + "、有'攻击落空' " + miss;
                    }
                });
            }
        }
    }
}


namespace NightRun
{






    internal static partial class DevInspect
    {
        private static readonly LayoutEntry AlarmRunRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "看板 044 · 报警的人被你贴身（测试房）", Slug = "alarmrun-room", Kind = RoomKind.Clear, Danger = 2,
            Layout = new RoomLayout(0,
                "................",
                "......#.......#.",
                "P.....#t......#.",
                "......#.......#.",
                "......#t........")
        };

        private static readonly Pos AlarmRunCell = new Pos(13, 2);
        private static Unit _arR, _arQ;


        private static readonly LayoutEntry AlarmHideRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "看板 820 · 人站在报警器下面（测试房）", Slug = "alarmhide-room", Kind = RoomKind.Clear, Danger = 2,
            Layout = new RoomLayout(0,
                "..............",
                "......##......",
                "..t...........",
                "...........t..",
                "..P...........",
                "......###.....",
                "..............")
        };

        private static string BellBad(string want)
        {
            return BattleView.DevAlarmBell == want ? null : "小铃铛是 '" + BattleView.DevAlarmBell + "'，该是 '" + want + "'";
        }

        private static void AddAlarmHideSteps()
        {
            _steps.Add(new Step
            {
                Slug = "alarmhide-enter", Name = "进测试房（装报警器，看板 820）", Shot = false,
                Stage = () =>
                {
                    _roomOk = false;
                    BattleView.DevReset();
                    string fail;
                    if (!RunSession.DevAlarmJump(AlarmHideRoom, null, AlarmSeed, out fail)) return Fail(fail);
                    Battle b = RunSession.Current;
                    if (b == null || b.Alarm == null) return Fail("进了房间却没有战斗或报警器");
                    b.Alarm.Cell = new Pos(6, 2);
                    _room = AlarmHideRoom.Slug;
                    _usedPicks.Clear();
                    _entryOf = b;
                    _entry = b.Player.Pos;
                    _roomOk = true;
                    BattleView.DevRedraw();
                    _index.AppendLine("—— " + AlarmHideRoom.Name + " ——");
                    return true;
                }
            });
            HcStep("alarmhide-plain", "敌人站在报警器正下方（有血条、意图）", "报警器看得出在不在", b =>
            {
                string bad = HcFind(b, 2); if (bad != null) return bad;
                HcFoe(b, _hc[0], new Pos(6, 3), CardKind.ScavSwing, false, 50, false, 0, 0, false);
                HcClear(_hc[1]); _hc[1].Pos = new Pos(11, 3);
                return null;
            }, null, () => BellBad("Armed"));
            HcStep("alarmhide-full", "敌人站在报警器正下方，穿板、带状态（头顶最高）", "报警器看得出在不在", b =>
            {
                if (_hc.Count < 2) return "没摆过人";
                HcFoe(b, _hc[0], new Pos(6, 3), CardKind.ScavSwing, true, 30, true, 35, 2, true);
                return null;
            }, null, () => BellBad("Armed"));
            HcStep("alarmhide-me", "你站在报警器正下方", "报警器看得出在不在", b =>
            {
                if (_hc.Count < 2) return "没摆过人";
                _hc[0].Pos = new Pos(9, 3);
                Teleport(b, new Pos(6, 3));
                return null;
            }, null, () => BellBad("Armed"));
            HcStep("alarmhide-cut", "剪断了，你站在正下方", "铃铛是灰的", b =>
            {
                b.Alarm.State = AlarmState.Cut;
                return null;
            }, null, () => BellBad("Cut"));
            HcStep("alarmhide-gone", "下面没人", "没有小铃铛，矮柜整个露着", b =>
            {
                b.Alarm.State = AlarmState.Armed;
                Teleport(b, new Pos(3, 3));
                return null;
            }, null, () => BellBad(""));
        }

        private static void AddAlarmRunSteps()
        {
            _steps.Add(new Step
            {
                Slug = "alarmrun-enter", Name = "进测试房（装报警器，看板 044）", Shot = false,
                Stage = () =>
                {
                    _roomOk = false;
                    BattleView.DevReset();
                    string fail;
                    if (!RunSession.DevAlarmJump(AlarmRunRoom, null, AlarmSeed, out fail)) return Fail(fail);
                    Battle b = RunSession.Current;
                    if (b == null || b.Alarm == null) return Fail("进了房间却没有战斗或报警器");
                    b.Alarm.Cell = AlarmRunCell;
                    _room = AlarmRunRoom.Slug;
                    _usedPicks.Clear();
                    _entryOf = b;
                    _entry = b.Player.Pos;
                    _roomOk = true;
                    _arR = At(b, 7, 2);
                    _arQ = At(b, 7, 4);
                    if (_arR == null || _arQ == null) return Fail("(7,2) 或 (7,4) 上没有小偷，布局变了");

                    b.Units.RemoveAll(u => !u.IsAlly && u != _arR && u != _arQ);
                    BattleView.DevRedraw();
                    _index.AppendLine("—— " + AlarmRunRoom.Name + " ——");
                    return true;
                }
            });

            _steps.Add(new Step
            {
                Slug = "alarmrun-spot", Name = "房里的人都发现你（开发：直接改成敌对），过一回合", LogTail = 4,
                Look = "墙右边中间那个小偷头上是红色靴子加铃铛，指着他：一条红色虚线通到右边的报警器；下面那个小偷头上是追击；记录有'小偷N冲向报警器。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    AllSpotYou(b, false);
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    BattleView.DevHover(_arR.Pos.X, _arR.Pos.Y);
                    _note = "报警的人 " + Nm(b.AlarmRunner) + "；" + RunnerTable(b);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ok = b.AlarmRunnerId == _arR.Id && _arR.Intent.Kind == IntentKind.AlarmRun;
                    return (ok ? "对：" : "不对：") + "R 是 " + Nm(_arR) + "，意图 " + _arR.Intent.Kind + "；" + _note;
                }
            });

            _steps.Add(new Step
            {
                Slug = "alarmrun-block", Name = "你抢到他这回合落脚格的正上方等着，过一回合：他走到报警器旁边、贴着你", LogTail = 6,
                Look = "你站在报警器左上方；中间那个小偷走到报警器左边、紧挨着你的正下方；他头上不再是铃铛（不是'冲向报警器'也不是'触发警报'），是近战攻击；下面那个小偷要么头上是红色靴子加铃铛（他下一段你打不着），要么也来打你；报警器的灯还是暗红",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (_arR.Intent.Kind != IntentKind.AlarmRun) return Fail("R 没在跑：" + _arR.Intent.Kind);
                    Pos dest = _arR.Intent.Dest;
                    BattleView.DevReset();
                    Teleport(b, new Pos(dest.X, dest.Y - 1));
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    BattleView.DevHover(_arQ.Pos.X, _arQ.Pos.Y);
                    _note = "你 " + b.Player.Pos + "，R " + _arR.Pos + "（落脚格 " + dest + "），Q " + _arQ.Pos + "；报警的人 " + Nm(b.AlarmRunner) + "；" + RunnerTable(b);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool adj = b.Grid.Adjacent(_arR.Pos, b.Player.Pos) && !_arR.Down;
                    bool rFights = b.AlarmRunnerId != _arR.Id && _arR.Intent.Kind != IntentKind.AlarmRun && _arR.Intent.Kind != IntentKind.AlarmPull;

                    Unit nr = b.AlarmRunner;
                    bool other = nr == null || (nr != _arR && !b.Grid.Adjacent(nr.Pos, b.Player.Pos) && nr.Intent.Kind == IntentKind.AlarmRun);
                    bool armed = b.Alarm != null && b.Alarm.State == AlarmState.Armed;
                    string s = "R 贴着你 " + adj + "，R 的意图 " + _arR.Intent.Kind + "，Q 的意图 " + _arQ.Intent.Kind + "，报警的人 " + Nm(nr) + "，报警器 " + (b.Alarm != null ? b.Alarm.State.ToString() : "-") + "；" + _note;
                    return adj && rFights && other && armed ? "对：" + s : "不对：" + s;
                }
            });
        }
    }
}


namespace NightRun
{















    internal static partial class DevInspect
    {
        private static Unit _chA, _chB, _chC, _chD;
        private static string _chJunkName = "";
        private static int _chStamina, _chAp, _chSoft;
        private static GameItem _chPen;


        private static bool ChainsPocket(GameItem it)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || it == null) return false;
            GameSlotInventory slot = e.afterhourPocketSlotInvLeft.childItem == null ? e.afterhourPocketSlotInvLeft
                : e.afterhourPocketSlotInvRight.childItem == null ? e.afterhourPocketSlotInvRight : null;
            if (slot == null)
            {
                slot = e.afterhourPocketSlotInvLeft;
                GameItem old = slot.childItem;
                slot.Expel(old);
                if (!GameBridge.DevToGround(old, it)) return false;
            }
            GraphUtils.TryAcceptAll(slot, it, -1);
            return slot.childItem == it;
        }

        private static LayoutEntry ChainsRoom { get { return LayoutCatalog.BySlug("dev-chains-1"); } }


        private static string ChainsSetup(Battle b)
        {
            _chA = At(b, 4, 2); _chB = At(b, 9, 2); _chC = At(b, 9, 5); _chD = At(b, 11, 5);
            if (_chA == null || _chB == null || _chC == null || _chD == null) return "(4,2)(9,2)(9,5)(11,5) 上少了人，批变了";
            if (b.TraitOf(_chA) != Trait.Watch || b.TraitOf(_chC) != Trait.Check) return "甲 " + b.TraitOf(_chA) + "、丙 " + b.TraitOf(_chC) + "（要盯人、查岗）：批没摆上";
            Learn.DevReset(true, false);
            BattleView.DevShowAllIntents(false);
            BattleView.DevReset();
            Teleport(b, new Pos(1, 1));
            bool ok;
            DevCmds.SetAlert(0, 0, out ok);
            BattleView.DevRedraw();
            return null;
        }


        private static void ChainsEnter(string why)
        {
            _steps.Add(new Step
            {
                Slug = "chains-place", Name = "（开发）下一次进房固定第 1 套批", Shot = false,
                Stage = () =>
                {
                    if (ChainsRoom == null) return Fail("目录里没有 dev-chains-1");
                    RunSession.DevNextPlacement = RoomPlacement.WithBatch(ChainRooms.Test, 0, new[] { 1 });
                    return true;
                }
            });
            if (ChainsRoom != null) PeekEnter(ChainsRoom, why);
        }

        private static string ChainsDrawn() { return "画了 [" + string.Join(" | ", BattleView.DevChainDrawn.ToArray()) + "]"; }

        private static bool ChainsHas(string part)
        {
            foreach (string s in BattleView.DevChainDrawn) if (s.Contains(part)) return true;
            return false;
        }

        private static string ChainsLog(int n) { return "记录末尾 [" + string.Join(" / ", BattleView.DevLogTail(n).ToArray()) + "]"; }





        private static GameItem ChainsFound(string id, out string why)
        {
            GameItem it = RunSession.DevFound(id, out why);
            for (int i = 0; it == null && i < 8; i++)
            {
                string what;
                if (!GameBridge.DevMakeRoom(out what, true)) break;
                ProbeLog.Line("[巡检] 地面放不下 " + id + "，腾地方：销毁了 " + what);
                it = RunSession.DevFound(id, out why);
            }
            return it;
        }

        private static void EndTurnSettled(Battle b)
        {
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            BattleView.DevRedraw();
        }

        private static void AddChainsSteps()
        {
            ChainsEnter("视野链");


            _steps.Add(new Step
            {
                Slug = "chains-enter", Name = "进门（你挪到左上 (1,1)）：盯人线、查岗路线和岗位",
                Look = "甲 (4,2) 到乙 (9,2) 一条实线黄线，线上方小字'还看 2 回合'；丙 (9,5) 右下一圈橙色细虚线（首尾相接），从丙起一段带箭头的虚线走两格；"
                    + "丁 (11,5) 那一格描一圈橙框，上方小字'1 回合后查到'；甲头上意图图标左边一个灰白眼睛、丙一个方框箭头，带深色底框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    string bad = ChainsSetup(b);
                    if (bad != null) return Fail(bad);
                    _note = "甲 " + Nm(_chA) + " 盯 " + _chA.WatchId + "，节奏 " + _chA.WatchPhase + "；丙 " + Nm(_chC) + " 查 " + (_chC.CheckIds != null ? string.Join(",", System.Array.ConvertAll(_chC.CheckIds, i => i.ToString())) : "无");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Battle.WatchLine w = b.WatchOf(_chA);
                    List<int> rounds;
                    List<KeyValuePair<int, Pos>> posts = b.CheckPostsOf(_chC, out rounds);
                    bool rule = w.Shown && w.Looking && w.Rounds == 2 && w.Post == new Pos(9, 2) && w.PartnerId == _chB.Id
                        && posts.Count == 1 && posts[0].Key == _chD.Id && rounds[0] == 1 && b.CheckSteps(_chC).Count == 2;
                    string lookLabel = Loc.TN("nightrun.battle.chain_watch_look", 2, 2), postLabel = Loc.TN("nightrun.battle.chain_check_in", 1, 1);
                    bool drawn = ChainsHas("watch 4,2>(9,2) solid " + lookLabel) && ChainsHas("loop 9,5 12格") && ChainsHas("step 9,5>")
                        && ChainsHas("post 9,5>(11,5) " + postLabel);
                    bool icons = BattleView.DevTraitIcon(_chA) == "nr_icon_trait_watch" && BattleView.DevTraitIcon(_chC) == "nr_icon_trait_check";
                    return (rule && drawn && icons ? "对：" : "不对：") + "盯人 Shown " + w.Shown + " 看着 " + w.Looking + " 还 " + w.Rounds + " 岗位 " + w.Post
                        + "；查岗 " + posts.Count + " 个岗位" + (posts.Count > 0 ? "（" + posts[0].Key + "@" + posts[0].Value + " " + rounds[0] + " 回合）" : "")
                        + "；图标 甲 " + BattleView.DevTraitIcon(_chA) + " 丙 " + BattleView.DevTraitIcon(_chC) + "；" + ChainsDrawn();
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-hover-watch", Name = "指着甲：说明框", Shot = true,
                Look = "说明框'尚未发现你：……'下面一句'盯人：注视小偷N，还剩 2 回合。'",
                Stage = () => { Battle b = Cur(); if (b == null || _chA == null) return false; BattleView.DevHover(_chA.Pos.X, _chA.Pos.Y); return true; },
                Check = () =>
                {
                    string hover = BattleView.DevHoverInfo ?? "";
                    string want = Loc.TN("nightrun.battle.trait_watch_look", 2, Nm(_chB), 2);
                    return (hover.Contains(want) ? "对：" : "不对：") + "要有'" + want + "'；说明框'" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-hover-check", Name = "指着丙：说明框", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _chC == null) return false;
                    BattleView.DevHover(_chC.Pos.X, _chC.Pos.Y);
                    string hover = BattleView.DevHoverInfo ?? "";
                    string want = Loc.TN("nightrun.battle.trait_check", 1, 1, Nm(_chD));
                    string r = (hover.Contains(want) ? "对：" : "不对：") + "要有'" + want + "'；说明框'" + hover.Replace("\n", " / ") + "'";
                    _index.AppendLine("（不截图）chains-hover-check  指着丙：说明框");
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 核对：chains-hover-check " + r);
                    BattleView.DevHover(-1, -1);
                    return true;
                }
            });


            _steps.Add(new Step
            {
                Slug = "chains-look1", Name = "结束回合：甲还看着乙",
                Look = "甲到乙仍是实线黄线，小字变成'还看 1 回合'；丙沿虚线走了两格，岗位的字跟着变",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    EndTurnSettled(b);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Battle.WatchLine w = b.WatchOf(_chA);
                    bool ok = w.Shown && w.Looking && w.Rounds == 1 && ChainsHas("solid " + Loc.TN("nightrun.battle.chain_watch_look", 1, 1));
                    return (ok ? "对：" : "不对：") + "看着 " + w.Looking + " 还 " + w.Rounds + "；甲 " + _chA.Mood + "；" + ChainsDrawn();
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-away", Name = "再结束回合：甲转开",
                Look = "甲到乙变成虚线黄线，小字'1 回合后看回来'；甲朝下",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    EndTurnSettled(b);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Battle.WatchLine w = b.WatchOf(_chA);
                    bool ok = w.Shown && !w.Looking && w.Rounds == 1 && ChainsHas("dashed " + Loc.TN("nightrun.battle.chain_watch_away", 1, 1));
                    return (ok ? "对：" : "不对：") + "看着 " + w.Looking + " 还 " + w.Rounds + "；甲朝 " + _chA.Facing + " " + _chA.Mood + "；" + ChainsDrawn();
                }
            });


            _steps.Add(new Step
            {
                Slug = "chains-knockout", Name = "（开发）悄悄放倒乙 (9,2)",
                Look = "乙倒在地上；条没涨、记录没有新的一行；甲的虚线还在（他还不知道）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _chStamina = b.AlertLevel;
                    _evMark = b.Events.Count;
                    string why = b.DevKnockOut(_chB);
                    if (why != null) return Fail(why);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool rose = false;
                    for (int i = _evMark; i < b.Events.Count; i++) if (b.Events[i].Type == EventType.AlertRose || b.Events[i].Type == EventType.MissingFound) rose = true;
                    Battle.WatchLine w = b.WatchOf(_chA);
                    bool ok = _chB.Down && !rose && b.AlertLevel == _chStamina && w.PartnerGone && !b.MissingKnown(_chB.Id);
                    return (ok ? "对：" : "不对：") + "乙倒下 " + _chB.Down + "，条 " + _chStamina + " → " + b.AlertLevel + "，涨条事件 " + rose + "，搭档不在 " + w.PartnerGone + "；" + ChainsLog(3);
                }
            });


            _steps.Add(new Step
            {
                Slug = "chains-found", Name = "结束两回合：甲朝乙看，发现乙不见了；再指着甲",
                Look = "记录'小偷甲发现小偷乙不见了：警觉 +N（M/20）。'（N 在 3~5，后面不另有'警觉 +N'一行）；甲头上换成黄色问号，指着他：虚线走向乙的空岗位、圆圈编号；盯人黄线没了",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _evMark = b.Events.Count;
                    for (int i = 0; i < 2 && !b.IsOver; i++)
                    {
                        bool ok;
                        DevCmds.SetAlert(0, 0, out ok);
                        Ready(b);
                        EndTurnSettled(b);
                        if (b.MissingKnown(_chB.Id)) break;
                    }
                    if (_chA != null && !_chA.Down) BattleView.DevHover(_chA.Pos.X, _chA.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    BattleEvent found = default(BattleEvent);
                    bool has = false;
                    for (int i = _evMark; i < b.Events.Count; i++) if (b.Events[i].Type == EventType.MissingFound) { found = b.Events[i]; has = true; break; }
                    if (!has) return "不对：没有 MissingFound；甲 " + _chA.Mood + " 朝 " + _chA.Facing + " 节奏 " + _chA.WatchPhase + "；" + ChainsLog(6);
                    string want = Loc.T("nightrun.log.missing_found", Nm(_chA), Nm(_chB), found.Amount, found.From.X, b.Cfg.AlertBarMax);
                    bool rule = found.UnitId == _chA.Id && found.TargetId == _chB.Id && found.Amount >= b.Cfg.ChainMissLo && found.Amount <= b.Cfg.ChainMissHi;
                    bool inv = b.InvestigatorId == _chA.Id && _chA.Intent.Kind == IntentKind.Investigate;
                    bool drawn = BattleView.DevInvestigateLeg != null && !ChainsHas("watch 4,2");

                    bool merged = !BattleView.DevLogHas(Loc.T("nightrun.log.alert_rose_stop", Nm(_chA), found.Amount, found.From.X, b.Cfg.AlertBarMax));
                    return (rule && inv && drawn && merged && BattleView.DevLogHas(want) ? "对：" : "不对：") + "要有'" + want + "'；查看的人 " + b.InvestigatorId
                        + " 甲意图 " + _chA.Intent.Kind + "；查看路线 " + (BattleView.DevInvestigateLeg != null ? BattleView.DevInvestigateLeg.Count + " 格" : "没画") + "；" + ChainsDrawn() + "；" + ChainsLog(6);
                }
            });


            _steps.Add(new Step
            {
                Slug = "chains-check-found", Name = "（开发）放倒丁 (11,5)，结束回合直到丙走到丁旁边",
                Look = "记录'小偷丙发现小偷丁不见了：警觉 +N（M/20）。'；丁的岗位不再描框、写字",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (_chD.Down) return Fail("丁已经倒了");
                    string why = b.DevKnockOut(_chD);
                    if (why != null) return Fail(why);
                    _evMark = b.Events.Count;
                    for (int i = 0; i < 8 && !b.IsOver && !b.MissingKnown(_chD.Id); i++)
                    {
                        bool ok;
                        DevCmds.SetAlert(0, 0, out ok);
                        Ready(b);
                        EndTurnSettled(b);
                    }
                    BattleView.DevHover(-1, -1);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    BattleEvent found = default(BattleEvent);
                    bool has = false;
                    for (int i = _evMark; i < b.Events.Count; i++) if (b.Events[i].Type == EventType.MissingFound && b.Events[i].TargetId == _chD.Id) { found = b.Events[i]; has = true; break; }
                    if (!has) return "不对：丙没发现丁；丙 " + _chC.Mood + " 在 " + _chC.Pos + "；" + ChainsLog(6);
                    string want = Loc.T("nightrun.log.missing_found", Nm(_chC), Nm(_chD), found.Amount, found.From.X, b.Cfg.AlertBarMax);
                    bool ok = found.UnitId == _chC.Id && BattleView.DevLogHas(want) && !ChainsHas("(11,5)");
                    return (ok ? "对：" : "不对：") + "要有'" + want + "'；丙在 " + _chC.Pos + "；" + ChainsDrawn() + "；" + ChainsLog(6);
                }
            });


            ChainsEnter("潜行的几样");


            _steps.Add(new Step
            {
                Slug = "chains-junk-preview", Name = "包里塞一个空啤酒瓶（开发），双击它，指着 (6,1)",
                Look = "(6,1) 一格涂亮；甲头顶一个朝右上（朝落点）的转头小图标，甲的黄底视野画成朝落点的样子；说明框'小偷甲将转向落点'、'警觉 +1~2：落地发出声响'；条上 1~2 格空心斜线",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    string bad = ChainsSetup(b);
                    if (bad != null) return Fail(bad);
                    string why;
                    GameItem it = ChainsFound("empty_beer_bottle", out why);
                    if (it == null) return Fail(why);
                    _chJunkName = it.name;
                    if (b.Player.Items[(int)ItemKind.Junk] < 1) return Fail("塞了空啤酒瓶，规则里小垃圾还是 " + b.Player.Items[(int)ItemKind.Junk]);
                    if (!UseVia(ItemKind.Junk)) return false;
                    if (!BattleView.Throwing) return Fail("双击空啤酒瓶后没进入选落点");
                    BattleView.DevHover(6, 1);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Unit who = b.JunkLureTarget(new Pos(6, 1));
                    string t = BattleView.DevLurePreviewText ?? "";
                    bool ok = who == _chA && BattleView.DevLurePreviewId == _chA.Id && t.Contains(Loc.T("nightrun.battle.lure_junk_who", Nm(_chA)))
                        && t.Contains(Loc.T("nightrun.battle.mp_alert_junk", "+" + b.Cfg.JunkAlertLo + "~" + b.Cfg.JunkAlertHi));
                    return (ok ? "对：" : "不对：") + "会转头 " + (who != null ? Nm(who) : "无人") + "（预览 " + BattleView.DevLurePreviewId + "）；说明框'" + t + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-junk-throw", Name = "点 (6,1) 扔出空啤酒瓶",
                Look = "落点飘'小垃圾'；记录'扔出空啤酒瓶：小偷甲转向落点。警觉 +1（1/20）。'（或 +2）；甲这一回合还朝着乙：盯人线仍是实线、小字'还看 1 回合'；包里的空啤酒瓶没了",
                Frames = 20, IntervalMs = 60, LogTail = 4,
                Stage = () => { Battle b = Cur(); if (b == null) return false; _evMark = b.Events.Count; return BattleView.Throwing || Fail("不在选落点"); },
                Act = () => { BattleView.DevClick(6, 1, false); BattleView.DevSettle(); BattleView.DevRedraw(); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int lured = -1, amt = -1, now = -1;
                    bool thrown = false;
                    for (int i = _evMark; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.Type == EventType.Thrown && e.Amount == (int)ItemKind.Junk) thrown = true;
                        if (e.Type == EventType.Lured && e.TargetId == 0) lured = e.UnitId;
                        if (e.Type == EventType.AlertRose && e.TargetId == AlertSource.Junk) { amt = e.Amount; now = e.From.X; }
                    }
                    string want = Loc.T("nightrun.log.junk_lured_alert", _chJunkName, Nm(_chA), amt, now, b.Cfg.AlertBarMax);
                    Battle.WatchLine w = b.WatchOf(_chA);
                    bool ok = thrown && lured == _chA.Id && (amt == b.Cfg.JunkAlertLo || amt == b.Cfg.JunkAlertHi) && BattleView.DevLogHas(want)
                        && w.Lured && w.Looking && w.Rounds == 1 && ChainsHas("solid " + Loc.TN("nightrun.battle.chain_watch_look", 1, 1)) && b.Player.Items[(int)ItemKind.Junk] == 0;
                    return (ok ? "对：" : "不对：") + "扔出 " + thrown + "，转头 " + lured + "（甲 " + _chA.Id + "），涨 " + amt + "；要有'" + want + "'；盯人线拉走 " + w.Lured + " 看着 " + w.Looking
                        + "；规则里小垃圾 " + b.Player.Items[(int)ItemKind.Junk] + "，出发时数 " + RunSession.DevStartCount(ItemKind.Junk) + "；" + ChainsLog(4);
                }
            });


            _steps.Add(new Step
            {
                Slug = "chains-laser-preview", Name = "手上的枪当作两手长枪、没装激光笔，口袋里塞一支玩具激光笔（开发），点'激光点'，指着 (9,3)",
                Look = "底栏锈橙框里推撞之后一个'激光点'按钮（锈橙、只有图标）亮着、按下；(9,3) 一格涂亮；乙头顶朝 (9,3) 的转头小图标；说明框'小偷乙将转向该处'、'警觉 +1'；条上 1 格空心斜线",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Stamina = System.Math.Max(b.Player.Stamina, b.Cfg.StaminaMax);
                    int h = -1;
                    for (int i = 0; i < b.Player.Hands.Length; i++)
                        if (b.Player.Hands[i] != null && b.Player.Hands[i].Weapon != null && b.Player.Hands[i].Weapon.IsGun) { h = i; break; }
                    if (h < 0) return Fail("手上没有枪");
                    for (int i = 0; i < b.Player.Hands.Length; i++)
                        if (b.Player.Hands[i] != null && b.Player.Hands[i].Weapon != null) b.Player.Hands[i].Weapon.LaserPointer = false;
                    b.Player.Hands[h].Weapon.TwoHanded = true;
                    RunSession.DevLooseNow();
                    BattleView.DevRedraw();
                    if (b.LaserReady || BattleView.DevPickSkill("laser")) return Fail("身上没有激光笔，却有激光点：" + BattleView.DevSkillMenuRows);
                    string why;
                    _chPen = ChainsFound("laser_toy", out why);
                    if (_chPen == null) return Fail(why);
                    RunSession.DevLooseNow();
                    if (b.LaserReady) return Fail("激光笔在地面上就能照了");
                    if (!ChainsPocket(_chPen)) return Fail("激光笔放不进口袋");
                    RunSession.DevLooseNow();
                    BattleView.DevRedraw();
                    if (!b.LaserReady || b.LaserHandFor() >= 0) return Fail("激光笔进了口袋，LaserReady " + b.LaserReady + "，手 " + b.LaserHandFor());
                    _chStamina = b.Player.Stamina; _chAp = b.Player.AP;
                    if (!BattleView.DevPickSkill("laser")) return Fail("底栏没有激光点按钮：" + BattleView.DevSkillMenuRows);
                    if (!BattleView.LaserPicking) return Fail("点了激光点没进入选格：" + BattleView.DevSkillMenuRows);
                    BattleView.DevHover(9, 3);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Unit who = b.LaserLureTarget(new Pos(9, 3));
                    string t = BattleView.DevLurePreviewText ?? "";
                    string rows = BattleView.DevSkillMenuRows;
                    bool ok = who == _chB && BattleView.DevLurePreviewId == _chB.Id && t.Contains(Loc.T("nightrun.battle.lure_laser_who", Nm(_chB)))
                        && t.Contains(Loc.T("nightrun.battle.mp_alert_laser", "+" + b.Cfg.LaserAlert)) && rows.Contains(Loc.T("nightrun.skill.row_laser", b.Cfg.LaserCost, b.Cfg.LaserStamina));
                    return (ok ? "对：" : "不对：") + "会转头 " + (who != null ? Nm(who) : "无人") + "（预览 " + BattleView.DevLurePreviewId + "）；说明框'" + t + "'；按钮 " + rows;
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-laser", Name = "点 (9,3) 激光点",
                Look = "记录'激光点：小偷乙转向那里。'；行动点 -1、体力 -2；乙下一回合朝 (9,3) 看",
                Frames = 20, IntervalMs = 60, LogTail = 3,
                Stage = () => { Battle b = Cur(); if (b == null) return false; _evMark = b.Events.Count; _chSoft = b.AlertSoft; return BattleView.LaserPicking || Fail("不在选激光点"); },
                Act = () => { BattleView.DevClick(9, 3, false); BattleView.DevSettle(); BattleView.DevRedraw(); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int lured = -1;
                    for (int i = _evMark; i < b.Events.Count; i++) if (b.Events[i].Type == EventType.Lured && b.Events[i].TargetId == 1) lured = b.Events[i].UnitId;
                    string want = Loc.T("nightrun.log.laser_lured_alert", Nm(_chB), b.Cfg.LaserAlert, b.AlertLevel, b.Cfg.AlertBarMax);
                    bool ok = lured == _chB.Id && BattleView.DevLogHas(want) && b.AlertSoft == _chSoft + b.Cfg.LaserAlert && b.Player.Stamina == _chStamina - b.Cfg.LaserStamina && b.Player.AP == _chAp - b.Cfg.LaserCost
                        && _chB.LureRound == b.Round && _chB.LureAt == new Pos(9, 3);
                    return (ok ? "对：" : "不对：") + "转头 " + lured + "（乙 " + _chB.Id + "）；要有'" + want + "'；体力 " + _chStamina + " → " + b.Player.Stamina + "，行动点 " + _chAp + " → " + b.Player.AP + "；" + ChainsLog(3);
                }
            });

            _steps.Add(new Step
            {
                Slug = "chains-laser-tip", Name = "口袋里那支玩具激光笔的原版提示框",
                Look = "'[夜行] 携带时可使用激光点'、'激光点 1 行动点，体力 2'、'引 8 格内看着该处的一人转向'、灰字'警觉 +1'；字不出框",
                Stage = () => _chPen != null ? SkTip(_chPen) : Fail("口袋里没有激光笔"),
                Check = () => SkTipCheck(_chPen, new[] { Loc.T("nightrun.skill.tip_laser_toy_head"), Loc.T("nightrun.skill.tip_laser_toy_alert", RunSession.Config.LaserAlert) })
            });
            _steps.Add(new Step { Slug = "chains-laser-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });


            _steps.Add(new Step
            {
                Slug = "chains-laser-ongun", Name = "收走口袋里的玩具激光笔，换成装在口袋里一把枪上的",
                Look = "底栏'激光点'按钮没了；记录不多字",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (_chPen == null) return Fail("口袋里没有激光笔");
                    EmporiumEntry.Instance.afterhourPocketSlotInvLeft.Expel(_chPen);
                    EmporiumEntry.Instance.afterhourPocketSlotInvRight.Expel(_chPen);
                    _chPen.Destroy();
                    string why = "", tried = "";
                    GameItem gun = null;
                    foreach (string id in new[] { "glock_receiver", "smg" })
                    {
                        GameItem g = ChainsFound(id, out why);
                        if (g != null && GameBridge.DevFitMod(g, "laser_toy", out why)) { gun = g; break; }
                        tried += id + "：" + why + "；";
                    }
                    if (gun == null) return Fail("装不出带激光笔的枪：" + tried);
                    if (!ChainsPocket(gun)) return Fail("装了激光笔的 " + gun.identifier + " 放不进口袋");
                    RunSession.DevLooseNow();
                    BattleView.DevRedraw();
                    _note = gun.identifier + " 装着激光笔放进口袋";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ok = !b.LaserReady && !BattleView.DevSkillMenuRows.Contains(Loc.T("nightrun.skill.laser"));
                    return (ok ? "对：" : "不对：") + "能用 " + b.LaserReady + "；按钮 " + BattleView.DevSkillMenuRows;
                }
            });


            _steps.Add(new Step
            {
                Slug = "chains-smoke-preview", Name = "你挪到 (5,5)，包里塞一颗烟雾弹（开发），双击它，指着 (9,4)",
                Look = "(8..10,3..5) 九格涂亮；说明框'警觉 +2~4：烟雾被未察觉你的人看到'，可能还有一行进起疑的；条上空心斜线",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    bool ok;
                    DevCmds.SetAlert(0, 0, out ok);
                    Teleport(b, new Pos(5, 5));
                    string why;
                    if (ChainsFound("smoke_grenade", out why) == null) return Fail(why);
                    if (!UseVia(ItemKind.Smoke)) return false;
                    if (!BattleView.Throwing) return Fail("双击烟雾弹后没进入选落点");
                    BattleView.DevHover(9, 4);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Battle.AlertPreview v = b.PreviewSmokeAlert(new Pos(9, 4));
                    string t = BattleView.DevLurePreviewText ?? "";
                    bool ok = v.Shown && t.Contains(Loc.T("nightrun.battle.mp_alert_smoke", "+" + b.Cfg.SmokeSeenLo + "~" + b.Cfg.SmokeSeenHi));
                    return (ok ? "对：" : "不对：") + "看得到烟的 " + b.SmokeSeers(new Pos(9, 4)).Count + " 人，预览 Shown " + v.Shown + "；说明框'" + t + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-smoke", Name = "点 (9,4) 扔出烟雾弹",
                Look = "九格变灰；记录'投掷烟雾弹：烟雾遮挡视线，持续 3 回合。'，接着'小偷N看到了烟雾：警觉 +X（Y/20）。'（X 在 2~4）",
                Frames = 20, IntervalMs = 60, LogTail = 4,
                Stage = () => { Battle b = Cur(); if (b == null) return false; _evMark = b.Events.Count; return BattleView.Throwing || Fail("不在选落点"); },
                Act = () => { BattleView.DevClick(9, 4, false); BattleView.DevSettle(); BattleView.DevRedraw(); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int seer = -1, amt = -1, now = -1;
                    for (int i = _evMark; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.Type == EventType.SmokeSeen) seer = e.UnitId;
                        if (e.Type == EventType.AlertRose && e.TargetId == AlertSource.Smoke) { amt = e.Amount; now = e.From.X; }
                    }
                    Unit su = seer > 0 ? b.Find(seer) : null;
                    string want = su != null ? Loc.T("nightrun.log.smoke_seen", Nm(su), amt, now, b.Cfg.AlertBarMax) : "（没人看到烟）";
                    bool ok = su != null && amt >= b.Cfg.SmokeSeenLo && amt <= b.Cfg.SmokeSeenHi && BattleView.DevLogHas(want);
                    return (ok ? "对：" : "不对：") + "看到的 " + seer + "，涨 " + amt + "；要有'" + want + "'；" + ChainsLog(4);
                }
            });

            AddCasingSteps();
        }
    }
}


namespace NightRun
{







    internal static partial class DevInspect
    {
        private static int _csBefore, _csLoaded, _csHand, _csLoose;
        private static string _csId;
        private static Pos _csFrom;
        private static GameItem _csItem;

        private static void AddCasingSteps()
        {
            ChainsEnter("弹壳");

            _steps.Add(new Step
            {
                Slug = "chains-casing-preview", Name = "10 毫米打出 25 枚弹壳（开发，成 2 把旧 10 毫米弹壳），双击它，指着 (6,1)",
                Look = "(6,1) 一格涂亮；从甲起一段虚线走向落点、每回合结束的格上有圆圈编号；甲头顶朝落点的转头小图标；说明框'小偷甲将前去查看'、'警觉 +1~3：落地发出声响'；条上空心斜线",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    string bad = ChainsSetup(b);
                    if (bad != null) return Fail(bad);
                    int outside = GameBridge.GainCasings(new Dictionary<int, int> { { 10, 25 } });
                    if (outside > 0) return Fail("背包、口袋放不下弹壳，" + outside + " 把落在外面");
                    RunSession.DevLooseNow();
                    _csBefore = GameBridge.CountCasings();
                    _csItem = GameBridge.DevFirstCasing();
                    if (_csItem == null) return Fail("身上找不到弹壳");
                    if (!_csItem.MayActivateSlotItem() || !_csItem.CanActivateSlotItem()) return Fail("弹壳没接上双击");
                    b.Player.AP = System.Math.Max(b.Player.AP, b.Cfg.ThrowCost);
                    _csItem.onActivateSlotItemFunc(_csItem, null, null);
                    if (!BattleView.Throwing) return Fail("双击弹壳后没进入选落点");
                    BattleView.DevHover(6, 1);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Unit who = b.CasingLureTarget(new Pos(6, 1));
                    string t = BattleView.DevLurePreviewText ?? "";
                    bool ok = who != null && BattleView.DevLurePreviewId == who.Id && t.Contains(Loc.T("nightrun.battle.lure_casing_who", Nm(who)))
                        && t.Contains(Loc.T("nightrun.battle.mp_alert_casing", "+1~3")) && BattleView.DevCasingLegs.Count == 1 && BattleView.DevCasingMarks.Count > 0
                        && b.Player.Items[(int)ItemKind.Casing] == _csBefore;
                    return (ok ? "对：" : "不对：") + "会去 " + (who != null ? Nm(who) : "无人") + "（预览 " + BattleView.DevLurePreviewId + "）；路线 " + BattleView.DevCasingLegs.Count
                        + " 段、编号 " + BattleView.DevCasingMarks.Count + " 个；身上 " + _csBefore + " 枚，规则里 " + b.Player.Items[(int)ItemKind.Casing] + "；说明框'" + t + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-casing-throw", Name = "点 (6,1) 扔出弹壳",
                Look = "落点飘'弹壳'；记录'小偷N前去查看声响。警觉 +X（Y/20）。'；他头顶黄色问号",
                Frames = 20, IntervalMs = 60, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    _evMark = b.Events.Count;
                    return BattleView.Throwing || Fail("不在选落点");
                },
                Act = () => { BattleView.DevClick(6, 1, false); BattleView.DevSettle(); BattleView.DevRedraw(); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int lured = -1, amt = -1, now = -1;
                    for (int i = _evMark; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.Type == EventType.Lured && e.TargetId == 2) lured = e.UnitId;
                        if (e.Type == EventType.AlertRose && e.TargetId == AlertSource.Casing) { amt = e.Amount; now = e.From.X; }
                    }
                    Unit u = lured > 0 ? b.Find(lured) : null;
                    string want = u != null ? Loc.T("nightrun.log.casing_lured_alert", Nm(u), amt, now, b.Cfg.AlertBarMax) : "（没人去）";
                    int have = GameBridge.CountCasings();
                    bool ok = u != null && amt >= 1 && amt <= 3 && BattleView.DevLogHas(want) && b.CasingWalkOf(lured) != null
                        && have == _csBefore - b.Cfg.CasingPerThrow && b.Player.Items[(int)ItemKind.Casing] == have;
                    if (u != null) { _chB = u; _csFrom = u.Pos; }
                    return (ok ? "对：" : "不对：") + "去的人 " + lured + "，涨 " + amt + "；要有'" + want + "'；身上 " + _csBefore + " → " + have
                        + " 枚，规则里 " + b.Player.Items[(int)ItemKind.Casing] + "；" + ChainsLog(4);
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-casing-walk", Name = "结束回合，指着走过去的人",
                Look = "他离开了原位朝落点走了一两格，头顶黄色问号；指着他：剩下的路线虚线和圆圈编号，说明框写去查看",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || _chB == null) return false;
                    bool ok;
                    DevCmds.SetAlert(0, 0, out ok);
                    EndTurnSettled(b);
                    BattleView.DevHover(_chB.Pos.X, _chB.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _chB == null) return "不对：房间没了";
                    bool ok = _chB.Pos != _csFrom && _chB.Mood == Mood.Unaware && b.CasingWalkOf(_chB.Id) != null && BattleView.DevCasingLegs.Count >= 1;
                    return (ok ? "对：" : "不对：") + Nm(_chB) + " " + _csFrom + " → " + _chB.Pos + " " + _chB.Mood + "；路线 " + BattleView.DevCasingLegs.Count
                        + " 段；说明框'" + (BattleView.DevHoverInfo ?? "").Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-casing-shoot", Name = "朝一个人开枪",
                Look = "记录里是开枪那几行；身上的弹壳多了打出去的发数",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevHover(-1, -1);
                    _csHand = -1;
                    for (int i = 0; i < b.Player.Hands.Length; i++)
                        if (b.Player.Hands[i] != null && b.Player.Hands[i].Weapon != null && b.Player.Hands[i].Weapon.IsGun && !b.Player.Hands[i].Weapon.EatsCells && b.Player.Hands[i].Loaded > 0) { _csHand = i; break; }
                    if (_csHand < 0) return Fail("手上没有装着弹的枪");
                    _csLoaded = b.Player.Hands[_csHand].Loaded;
                    _csBefore = GameBridge.CountCasings();
                    _csId = Abilities.UsedCasingFor(b.Player.Hands[_csHand].Weapon.Caliber);
                    _csLoose = GameBridge.DevLooseCasings(_csId);
                    b.Player.AP = System.Math.Max(b.Player.AP, 2);
                    b.Player.Stamina = System.Math.Max(b.Player.Stamina, b.Cfg.StaminaMax);
                    var tried = new List<string>();
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly) continue;
                        BattleAction a = BattleAction.Shoot(_csHand, u.Id);
                        string why;
                        if (!b.CanApply(a, out why)) { tried.Add(Nm(u) + ":" + why); continue; }
                        if (!BattleView.DevDo(a)) return Fail("开枪没成");
                        BattleView.DevSettle();
                        BattleView.DevRedraw();
                        return true;
                    }
                    return Fail("一个人都打不了：" + string.Join("、", tried.ToArray()));
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int fired = _csLoaded - b.Player.Hands[_csHand].Loaded, have = GameBridge.CountCasings();
                    int gained = (_csLoose + fired) / Abilities.CasingsPerHandful * Abilities.CasingsPerHandful, loose = GameBridge.DevLooseCasings(_csId);
                    bool ok = fired > 0 && have == _csBefore + gained && loose == (_csLoose + fired) % Abilities.CasingsPerHandful && b.Player.Items[(int)ItemKind.Casing] == have;
                    return (ok ? "对：" : "不对：") + "打出 " + fired + " 发（之前零头 " + _csLoose + " 枚），弹壳 " + _csBefore + " → " + have + " 枚（预期多 " + gained + "），" + _csId + " 零头 " + loose + "，规则里 " + b.Player.Items[(int)ItemKind.Casing] + "；" + ChainsLog(4);
                }
            });
            _steps.Add(new Step
            {
                Slug = "chains-casing-tip", Name = "指着身上的弹壳看提示框",
                Look = "弹壳的图、名字'弹壳'、剩余使用次数、'[夜行] 投掷：引一人前去查看'那几行",
                Stage = () => { _csItem = GameBridge.DevFirstCasing(); return _csItem != null ? SkTip(_csItem) : Fail("身上没有弹壳了"); },
                Check = () =>
                {

                    PixelWindow w = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;
                    if (w == null || !w.IsVisible()) SkTip(_csItem);
                    return SkTipCheck(_csItem, new[] { Loc.T("nightrun.tip.casing_head"), Loc.TN("nightrun.tip.casing_uses", Abilities.HandfulsPerThrow(RunSession.Config), Abilities.HandfulsPerThrow(RunSession.Config)) });
                }
            });
            _steps.Add(new Step { Slug = "chains-casing-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });
        }
    }
}
#endif
