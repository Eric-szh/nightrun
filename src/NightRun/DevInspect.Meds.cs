#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private static int _evMark;
        private static Unit _itA, _itB;
        private const int BloodBagStartHp = 30;
        private const int SalveStartHp = 10;


        private static int PiercingWant(NightRun.Rules.RulesConfig c) { return (c.Damage22 * c.ArmorOverPenPct + 99) / 100; }

        private static void AddItemSteps()
        {

            ExpEnter("range-half", "医疗品");
            _steps.Add(new Step
            {

                Slug = "blood-bag", Name = "半掩体后：生命调到 30，在房间里双击血袋",
                Look = "底下提示行'血袋需在房间之间使用。'；生命、行动点、血袋件数都不变",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    b.Player.Hp = BloodBagStartHp;
                    _evMark = b.Player.Items[(int)ItemKind.BloodBag];
                    return UseVia(ItemKind.BloodBag);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ok = b.Player.Hp == BloodBagStartHp && _evMark > 0 && b.Player.Items[(int)ItemKind.BloodBag] == _evMark && b.Player.AP == b.Cfg.ActionPoints
                        && BattleView.DevHint.Contains(Loc.T("nightrun.battle.between_rooms_only", ItemKinds.Name(ItemKind.BloodBag)));
                    return (ok ? "对" : "不对") + "：生命 " + b.Player.Hp + "，血袋 " + b.Player.Items[(int)ItemKind.BloodBag] + "（之前 " + _evMark + "），行动点 " + b.Player.AP + "，提示 '" + BattleView.DevHint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "bandage-heal", Name = "半掩体后：生命调到 50、没流血，双击基础绷带",
                Look = "生命从 50 变成 60；记录'恢复 10 点生命。'；行动点少 1",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Put("bandage_item", ItemKind.BasicBandage)) return false;
                    b.Player.Hp = 50; b.Player.States.Drop<BleedState>();
                    return UseVia(ItemKind.BasicBandage);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int want = 50 + b.Cfg.BasicBandageHeal;
                    bool ok = b.Player.Hp == want && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.CostOther;
                    return (ok ? "对" : "不对") + "：生命 " + b.Player.Hp + "（应为 " + want + "），行动点 " + b.Player.AP;
                }
            });
            _steps.Add(new Step
            {
                Slug = "bandage-full", Name = "半掩体后：满血没流血，双击基础绷带",
                Look = "提示行'当前无需使用……'；绷带不少",
                Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Put("bandage_item", ItemKind.BasicBandage)) return false;
                    b.Player.Hp = b.Player.MaxHp; b.Player.States.Drop<BleedState>();
                    b.Player.AP = b.Cfg.ActionPoints;
                    _evMark = b.Player.Items[(int)ItemKind.BasicBandage];
                    return UseVia(ItemKind.BasicBandage);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ok = b.Player.Items[(int)ItemKind.BasicBandage] == _evMark && b.Player.AP == b.Cfg.ActionPoints;
                    return (ok ? "对" : "不对") + "：绷带 " + b.Player.Items[(int)ItemKind.BasicBandage] + "（之前 " + _evMark + "），提示 '" + BattleView.DevHint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "caffeine", Name = "半掩体后：行动点补满，双击咖啡因药片",
                Look = "行动点从 3 变成 4（底栏行动点那里）；你头上飘'咖啡因药片'；记录'服用咖啡因药片：本回合 +1 行动点。动用后每次攻击命中累减 10。'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    return UseVia(ItemKind.Caffeine);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int want = b.Cfg.ActionPoints + b.Cfg.CaffeineAp - b.Cfg.CaffeineCost;
                    return b.Player.AP == want && b.Player.CaffeinePoints == b.Cfg.CaffeineAp
                        ? "对：行动点 " + b.Player.AP + "，其中咖啡因给的 " + b.Player.CaffeinePoints
                        : "不对：行动点 " + b.Player.AP + "（应为 " + want + "），咖啡因给的 " + b.Player.CaffeinePoints;
                }
            });
            _steps.Add(new Step
            {
                Slug = "caffeine-next", Name = "半掩体后：右手拿巢火，行动点只剩咖啡因给的那一点，指着 (9,4) 的木人",
                Look = "选中他；头上黑色命中牌子'命中 N%'下面灰字'枪 …，咖啡因 -10'；右栏状态小块'咖啡因'是橙色",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    b.Player.AP = b.Player.CaffeinePoints;
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    ShotPreview v = b.PreviewShot(h, _itA);
                    bool badge = Said(BattleView.DevBadgeText, Loc.T("nightrun.battle.hit_caffeine", b.Cfg.CaffeineHitPenalty));
                    return v.Rows.Cut("caffeine") == b.Cfg.CaffeineHitPenalty && badge
                        ? "对：这一回合射击预览里'咖啡因 -" + v.Rows.Cut("caffeine") + "'，命中 " + v.Chance + "%，命中牌子里有这一项"
                        : "不对：射击预览里咖啡因那一项是 " + v.Rows.Cut("caffeine") + "；命中牌子写'" + BattleView.DevBadgeText + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "alcohol-pick", Name = "半掩体后：(9,4) 的木人挪到你旁边（掉血 30、疼 30），双击医用酒精",
                Look = "木人那一格高亮；底下提示'请点击相邻的受伤敌人。右键取消。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");
                    Pos to = new Pos(-1, -1);
                    for (int dy = -1; dy <= 1 && to.X < 0; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            Pos q = new Pos(b.Player.Pos.X + dx, b.Player.Pos.Y + dy);
                            if ((dx == 0 && dy == 0) || !b.Grid.Walkable(q) || b.UnitAt(q) != null || !b.CanSee(b.Player.Pos, q)) continue;
                            to = q;
                            break;
                        }
                    if (to.X < 0) return Fail("你旁边没有空地");
                    _itA.Pos = to; _itA.FeelsPain = true; _itA.Hp = _itA.MaxHp - 30; _itA.Pain = 30;
                    BattleView.DevReset();
                    b.Player.AP = b.Cfg.ActionPoints;
                    _evMark = b.Player.Items[(int)ItemKind.RubbingAlcohol];
                    _medItem = RunSession.DevFirstItem(ItemKind.RubbingAlcohol);
                    return UseVia(ItemKind.RubbingAlcohol) || BattleView.DevPouring;
                },
                Check = () => BattleView.DevPouring ? "对：在选人" : "不对：没进入选人"
            });
            _steps.Add(new Step
            {
                Slug = "alcohol-pour", Name = "半掩体后：点两下那个木人，倒上酒精",
                Look = "木人头上飘'疼痛 +40'；记录'你将医用酒精倒在……的伤口上，疼痛 +40。'",
                Frames = 10, IntervalMs = 80, LogTail = 4,
                Stage = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevClick(_itA.Pos.X, _itA.Pos.Y, false); return BattleView.DevPouring || Fail("不在选人"); },
                Act = () => { BattleView.DevClick(_itA.Pos.X, _itA.Pos.Y, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int left = GameBridge.UsesLeft(_medItem, ItemKind.RubbingAlcohol, b.Cfg);
                    bool ok = _itA.Pain == 30 + b.Cfg.AlcoholPourPain && b.Player.Items[(int)ItemKind.RubbingAlcohol] == _evMark && left == b.Cfg.AlcoholUses - 1;
                    return (ok ? "对" : "不对") + "：他疼 " + _itA.Pain + "（应为 " + (30 + b.Cfg.AlcoholPourPain) + "），瓶子 " + b.Player.Items[(int)ItemKind.RubbingAlcohol] + "（之前 " + _evMark + "），这一瓶剩 " + left + " 次";
                }
            });
            _steps.Add(new Step
            {
                Slug = "alcohol-tip", Name = "半掩体后：指着倒过一次的医用酒精看提示框",
                Look = "提示框'[夜行] 倒在相邻受伤敌人的伤口上''使其疼痛 +40''房间内 1 行动点，视为攻击''剩余 2 次'",
                Stage = () => _medItem != null ? GnTipShow(_medItem) : Fail("酒精没了"),
                Check = () => TipHas(_medItem, Loc.TN("nightrun.tip.uses_left", 2, 2))
            });
            _steps.Add(new Step { Slug = "alcohol-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });


            ExpEnter("range-half", "闪光弹");
            _steps.Add(new Step
            {
                Slug = "flash-pick", Name = "半掩体后：双击闪光弹，鼠标指着 (9,5)",
                Look = "(8..10,4..6) 那一块涂浅橙，(9,4)、(9,6) 两个木人站的格子涂红；底下提示'投掷闪光弹：点击 6 格以内的一格（1 行动点）。右键取消。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _itA = At(b, 9, 4); _itB = At(b, 9, 6);
                    if (_itA == null || _itB == null) return Fail("(9,4) 或 (9,6) 上没有木人，布局变了");
                    if (!UseVia(ItemKind.Flashbang)) return false;
                    BattleView.DevHover(9, 5);
                    return true;
                },
                Check = () => BattleView.Throwing ? "对：在选落点" : "不对：没进入选落点"
            });
            _steps.Add(new Step
            {
                Slug = "flash-throw", Name = "半掩体后：点 (9,5) 扔出闪光弹",
                Look = "落点飘'闪光弹'（靶场木人全是敌对的，按规则不画声波圈）；两个木人头上飘'震晕'、意图图标换成晕；记录'投掷闪光弹。''小偷N被闪光弹震晕，2 回合无法行动。'各两条（FlashStunTurns 1 → 2，2026-11-20）",
                Frames = 30, IntervalMs = 50, LogTail = 8,
                Stage = () => { Battle b = Cur(); if (b == null) return false; _evMark = b.Events.Count; return BattleView.Throwing || Fail("不在选落点"); },
                Act = () => { BattleView.DevClick(9, 5, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool a = _itA.StunTurns > 0 && _itA.Intent.Kind == IntentKind.Stunned, c = _itB.StunTurns > 0 && _itB.Intent.Kind == IntentKind.Stunned;
                    return a && c && b.Player.Items[(int)ItemKind.Flashbang] >= 0
                        ? "对：" + Nm(_itA) + "、" + Nm(_itB) + "都被震晕（跳过 " + _itA.StunTurns + " 回合）"
                        : "不对：" + Nm(_itA) + (a ? "晕了" : "没晕") + "，" + Nm(_itB) + (c ? "晕了" : "没晕");
                }
            });
            _steps.Add(new Step
            {
                Slug = "flash-skip", Name = "半掩体后：结束回合，看被震晕的两个木人",
                Look = "那两个木人这回合不开枪（别的木人看得见你的照常开枪）；下一回合开始时他们头上仍是'晕'（晕 2 回合，2026-11-20 起）",
                Frames = 40, IntervalMs = 60, LogTail = 10,
                Stage = () => { Battle b = Cur(); if (b == null || b.IsOver) return Fail("房间已结束"); _evMark = b.Events.Count; BattleView.DevReset(); return true; },
                Act = () => BattleView.DevDo(BattleAction.EndTurn()),
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    var shot = new List<string>();
                    for (int i = _evMark; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.Type == EventType.RoundStart) break;
                        bool fire = e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss || e.Type == EventType.EnemyShotVoid;
                        if (fire && (e.UnitId == _itA.Id || e.UnitId == _itB.Id)) shot.Add(Nm(b.Find(e.UnitId)));
                    }
                    return shot.Count == 0 ? "对：被震晕的两个木人这回合都没开枪" : "不对：" + string.Join("、", shot) + " 开了枪";
                }
            });


            ExpEnter("range-half", "烟雾弹");
            _steps.Add(new Step
            {
                Slug = "smoke-throw", Name = "半掩体后：双击烟雾弹，点 (7,4)，烟挡在你和 (9,4) 的木人中间",
                Look = "(6..8,3..5) 九格变灰；落点飘'烟雾弹'；没有声波圈；记录'投掷烟雾弹：烟雾遮挡视线，持续 3 回合。'",
                Frames = 20, IntervalMs = 60, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");
                    return UseVia(ItemKind.Smoke) && (BattleView.Throwing || Fail("双击烟雾弹后没进入选落点"));
                },
                Act = () => { BattleView.DevClick(7, 4, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    return b.SmokeAt(new Pos(7, 4)) && !b.CanSee(b.Player.Pos, _itA.Pos)
                        ? "对：(7,4) 有烟，你和 " + Nm(_itA) + " 互相看不见" : "不对：烟 " + b.SmokeAt(new Pos(7, 4)) + "，看得见 " + b.CanSee(b.Player.Pos, _itA.Pos);
                }
            });
            _steps.Add(new Step
            {
                Slug = "smoke-hover", Name = "半掩体后：右手拿巢火，指着烟后面 (9,4) 的木人",
                Look = "说明框'视线受阻：被墙、关闭的门或烟雾遮挡。'；他的预告线（若亮着）停在烟里",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    BattleView.DevReset();
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    int h = b != null ? GunHand(b) : -1;
                    if (h < 0) return "不对：手上没有枪";
                    return !b.PreviewShot(h, _itA).Visible ? "对：预览写看不见" : "不对：预览说看得见";
                }
            });
            _steps.Add(new Step
            {
                Slug = "smoke-endturn", Name = "半掩体后：结束回合，(9,4) 的木人亮着开枪却隔着烟",
                Look = "(9,4) 的木人没有子弹飞出；记录'小偷N视线受阻，未能射击。'；看得见你的别的木人照常开枪",
                Frames = 40, IntervalMs = 60, LogTail = 10,
                Stage = () => { Battle b = Cur(); if (b == null || b.IsOver) return Fail("房间已结束"); _evMark = b.Events.Count; BattleView.DevReset(); return true; },
                Act = () => BattleView.DevDo(BattleAction.EndTurn()),
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool fired = false, voided = false;
                    for (int i = _evMark; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.Type == EventType.RoundStart) break;
                        if (e.UnitId != _itA.Id) continue;
                        if (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) fired = true;
                        if (e.Type == EventType.EnemyShotVoid) voided = true;
                    }
                    return !fired ? "对：" + Nm(_itA) + "没有开出枪" + (voided ? "（记了视线受阻，未能射击）" : "（这回合他没亮开枪）") : "不对：" + Nm(_itA) + "隔着烟开了枪";
                }
            });

            AddPopperSteps();
            AddHatSteps();
            AddEmptyGiftSteps();
            AddCandyCaneSteps();



            _steps.Add(new Step { Slug = "wait-burst", Name = "等脚本存完上一组连拍", Shot = false, Pause = 2.5f, Stage = () => true });
            _steps.Add(new Step
            {

                Slug = "between-salve", Name = "房间之间：丢下房间，生命调到 10、带一处轻伤一处重伤，双击南丁格尔软膏",
                Look = "路线图界面；顶上生命 50/100、右栏小块橙'轻伤'红'重伤'；右栏记录里'已使用南丁格尔软膏，恢复 40 点生命。'；软膏还在地上",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    if (!Put("salve", ItemKind.Salve)) return false;
                    s.Hp = SalveStartHp; s.LightInjury = true; s.HeavyInjury = true; s.States.Drop<BleedState>();
                    _evMark = s.Items[(int)ItemKind.Salve];
                    _medItem = RunSession.DevFirstItem(ItemKind.Salve);
                    return UseVia(ItemKind.Salve);
                },
                Check = () => SalveCheck(2, _evMark)
            });
            _steps.Add(new Step
            {
                Slug = "salve-tip", Name = "房间之间：指着用过一次的软膏看提示框",
                Look = "提示框'[夜行] 恢复 40 点生命''仅在路线图上使用''剩余 2 次'",
                Stage = () => _medItem != null ? GnTipShow(_medItem) : Fail("软膏没了"),
                Check = () => TipHas(_medItem, Loc.TN("nightrun.tip.uses_left", 2, 2))
            });
            _steps.Add(new Step
            {

                Slug = "salve-next-trip", Name = "清掉规则层的次数（照下一趟带出来），再双击同一盒",
                Shot = false,
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null || _medItem == null) return Fail("状态或软膏没了");
                    s.UsesLeft = null; s.Hp = SalveStartHp;
                    return UseVia(ItemKind.Salve);
                },
                Check = () => SalveCheck(1, _evMark)
            });
            _steps.Add(new Step
            {
                Slug = "salve-last", Name = "房间之间：第三次双击软膏，这一盒用完",
                Look = "软膏没了；右栏记录'恢复 40 点生命。'",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    s.Hp = SalveStartHp;
                    return UseVia(ItemKind.Salve);
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    bool ok = s != null && s.Items[(int)ItemKind.Salve] == _evMark - 1 && s.Hp == SalveStartHp + RunSession.DevCfg.SalveHeal;
                    return (ok ? "对" : "不对") + "：生命 " + (s != null ? s.Hp : -1) + "，软膏 " + (s != null ? s.Items[(int)ItemKind.Salve] : -1) + " 盒（用之前 " + _evMark + "）";
                }
            });
            BetweenHeal("between-blood", "blood_bag", ItemKind.BloodBag, c => c.BloodBagHeal, false);
            BetweenHeal("between-common", "common_medical", ItemKind.CommonMedical, c => c.CommonMedicalHeal, true);
            BetweenHeal("between-roe", "graft_tilapia_roe", ItemKind.MedicalRoe, c => c.MedicalRoeHeal, true);
            _steps.Add(new Step
            {

                Slug = "between-blood-capped", Name = "房间之间：生命调到上限差 10，双击血袋：只回 10 点，右栏写'恢复 10 点生命'",
                Shot = false,
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");

                    if (!Put("blood_bag", ItemKind.BloodBag)) return false;
                    s.Hp = RunSession.DevCfg.PlayerMaxHp - 10;
                    return UseVia(ItemKind.BloodBag);
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    string want = Loc.T("nightrun.run.used_blood", 10);
                    string note = RunSession.DevRouteNote;
                    bool ok = s != null && s.Hp == RunSession.DevCfg.PlayerMaxHp && note.Contains(want);
                    return (ok ? "对" : "不对") + "：生命 " + (s != null ? s.Hp : -1) + "（应为 " + RunSession.DevCfg.PlayerMaxHp + "）；右栏 '" + note + "'（要有 '" + want + "'）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "between-alcohol", Name = "房间之间：双击医用酒精",
                Look = "右栏记录里'医用酒精需在房间内使用。'；酒精没少",
                NoPic = true,
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    _evMark = s.Items[(int)ItemKind.RubbingAlcohol];
                    UseVia(ItemKind.RubbingAlcohol);
                    return true;
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    string want = Loc.T("nightrun.run.room_only", ItemKinds.Name(ItemKind.RubbingAlcohol));
                    bool ok = s != null && s.Items[(int)ItemKind.RubbingAlcohol] == _evMark && RunSession.DevRouteNote.Contains(want);
                    return (ok ? "对" : "不对") + "：酒精 " + (s != null ? s.Items[(int)ItemKind.RubbingAlcohol] : -1) + "（之前 " + _evMark + "）；右栏 '" + RunSession.DevRouteNote + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "between-surgery", Name = "房间之间：40 血、重伤，双击外科手术工具套装开刀",
                Look = "右栏记录里'已开刀：消耗 1 卷基础绷带，恢复 50 点生命。'；右栏小块橙'轻伤'和'刀口 +40'；生命 90",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    if (!Put("bandage_item", ItemKind.BasicBandage)) return false;
                    s.Hp = 40; s.HeavyInjury = true; s.Incision = null;
                    _evMark = s.Items[(int)ItemKind.SurgeryKit];
                    _medBandages = s.Items[(int)ItemKind.BasicBandage];
                    return UseVia(ItemKind.SurgeryKit);
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return "不对：没有状态";
                    bool ok = !s.HeavyInjury && s.LightInjury && s.Hp == 40 + RunSession.DevCfg.SurgeryHeal && s.Incision != null && s.Incision.Pain == RunSession.DevCfg.SurgeryCutPain
                        && s.Items[(int)ItemKind.BasicBandage] == _medBandages - 1 && s.Items[(int)ItemKind.SurgeryKit] == _evMark && RunSession.DevHas(ItemKind.SurgeryKit);
                    return (ok ? "对" : "不对") + "：生命 " + s.Hp + "，重伤 " + s.HeavyInjury + "，刀口 " + (s.Incision != null ? s.Incision.Pain : 0) + "，基础绷带 " + s.Items[(int)ItemKind.BasicBandage] + "（之前 " + _medBandages + "），手术工具还在 " + RunSession.DevHas(ItemKind.SurgeryKit);
                }
            });
            _steps.Add(new Step
            {
                Slug = "surgery-tip", Name = "房间之间：指着手术工具看提示框",
                Look = "提示框'[夜行] 消耗 1 卷基础绷带：''恢复 50 点生命，重伤降为轻伤''下一场战斗开始时疼痛 +40''仅在路线图上使用'等；不出框",
                Stage = () => { _medItem = RunSession.DevFirstItem(ItemKind.SurgeryKit); return _medItem != null ? GnTipShow(_medItem) : Fail("手术工具没了"); },
                Check = () => TipHas(_medItem, Loc.T("nightrun.tip.surgery_cut", RunSession.DevCfg.SurgeryCutPain))
            });
            _steps.Add(new Step { Slug = "surgery-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });

            AddItemSteps2();
        }





        private static GameItem _medItem;
        private static int _medBandages;


        private static bool Put(string id, ItemKind kind)
        {
            if (RunSession.DevFirstItem(kind) != null) return true;
            string put = RunSession.DevLoadoutPut(id, 1, RunSession.DevToGround, false);
            return put.StartsWith("已放到") || Fail(id + " 没放上：" + put);
        }

        private static string SalveCheck(int left, int boxes)
        {
            NightRun.Rules.Loadout s = RunSession.DevState;
            if (s == null || _medItem == null) return "不对：状态或软膏没了";
            int want = SalveStartHp + RunSession.DevCfg.SalveHeal;
            int have = GameBridge.UsesLeft(_medItem, ItemKind.Salve, RunSession.DevCfg);
            bool ok = s.Hp == want && have == left && s.Items[(int)ItemKind.Salve] == boxes && RunSession.DevRouteNote.Contains(Loc.T("nightrun.run.used_salve", RunSession.DevCfg.SalveHeal));
            return (ok ? "对" : "不对") + "：生命 " + s.Hp + "（应为 " + want + "），这一盒还剩 " + have + " 次（应为 " + left + "），软膏 " + s.Items[(int)ItemKind.Salve] + " 盒（应为 " + boxes + "）；右栏 '" + RunSession.DevRouteNote + "'";
        }

        private static string TipHas(GameItem it, string want)
        {
            if (it == null) return "不对：物品没了";
            string tip = GameBridge.DevTooltipText(it) ?? "";
            return (tip.Contains(want) ? "对" : "不对") + "：夜行提示段 '" + tip.Replace("\n", " / ") + "'（要有 '" + want + "'）";
        }


        private static void BetweenHeal(string slug, string id, ItemKind kind, System.Func<NightRun.Rules.RulesConfig, int> heal, bool stops)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "房间之间：生命 10、流血，双击" + ItemKinds.Name(kind), Shot = false,
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    if (!Put(id, kind)) return false;
                    s.Hp = 10; s.States.Put(new BleedState(true, 2));
                    _evMark = s.Items[(int)kind];
                    return UseVia(kind);
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return "不对：没有状态";
                    int want = System.Math.Min(RunSession.DevCfg.PlayerMaxHp, 10 + heal(RunSession.DevCfg));
                    bool ok = s.Hp == want && BleedState.Now(s.States) != stops && s.Items[(int)kind] == _evMark - 1;
                    string r = (ok ? "对" : "不对") + "：生命 " + s.Hp + "（应为 " + want + "），流血 " + BleedState.Now(s.States) + "，件数 " + s.Items[(int)kind] + "（之前 " + _evMark + "）";
                    s.States.Drop<BleedState>();
                    return r;
                }
            });
        }

        private static void AddItemSteps2()
        {

            _steps.Add(new Step
            {
                Slug = "xray-route", Name = "路线图：带着便携式X射线扫描仪，摆拾荒客营地第一张图",
                Look = "没做的房间卡片里一行青色字'箱内物品 N 件'（2026-11-21 起读出发时定好的清单）；休整房没有；右边那一栏记录顶上青色字'房间卡片上的青色字：便携式X射线扫描仪显示的箱内物品件数。'；左栏最底下的'治疗：……'没被装备窗口压住；牌子不压线上的'塌方'字、不和上一行的骷髅牌叠",
                Stage = () =>
                {

                    GameBridge.DevGive(GameBridge.XrayScannerId);
                    if (!RunSession.DevStage("route_map", 10)) return Fail("摆不出营地第一张图");
                    return true;
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    if (r == null) return "不对：没有路线";
                    int goods = 0, boxes = 0;
                    var names = new List<string>();

                    foreach (RouteNode n in r.Nodes)
                    {
                        if (RoomGoods.HasContainers(n.Layout)) boxes++;
                        if (n.Boxes == null) continue;
                        goods++;
                        int left = 0;
                        foreach (List<BoxItem> bx in n.Boxes) left += bx.Count;
                        names.Add("#" + n.Id + " " + left + " 件");
                    }
                    return RouteMap.ShowGoods && goods == boxes && goods > 0
                        ? "对：带着扫描仪，" + goods + " 间有箱子的房间都定好了箱子里的东西（" + string.Join("，", names.ToArray()) + "）"
                        : "不对：标不标 " + RouteMap.ShowGoods + "，定好的 " + goods + " 间，有箱子的 " + boxes + " 间";
                }
            });

            AddAmmoSteps();
        }


        private static void AddAmmoSteps()
        {

            int ap22 = AmmoKeys.Key(22, AmmoKind.Piercing), nl22 = AmmoKeys.Key(22, AmmoKind.NonLethal);
            ExpEnter("range-half", "弹种");
            _steps.Add(new Step
            {
                Slug = "ammo-piercing", Name = "半掩体后：右手巢火，(9,4) 的木人，点右手的换子弹小按钮、在菜单里点'穿甲弹'，再选中他",
                Look = "底栏右手'弹匣 6/6　穿甲弹　备弹 N'；记录'已更换弹匣：穿甲弹。'；他身上的黑色命中牌子'伤害 N　穿甲弹'，下面灰色小字'穿甲弹：穿甲 50%'和'卡壳率 x%'；说明框里没有'你的射击'；地面上的 .22 穿甲弹没了",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");


                    if (RunSession.DevAmmoLeft(ap22) <= 0)
                    {
                        string made;
                        if (FoundWithRoom("small_pistol_ammo_p", out made) == null) return false;
                    }


                    int gh = GunHand(b);
                    if (gh >= 0 && b.Player.Hands[gh].Rounds == AmmoKind.Piercing) b.Player.Hands[gh].Rounds = AmmoKind.Standard;
                    _evMark = RunSession.DevAmmoLeft(ap22);
                    if (gh < 0) return Fail("手上没有枪");
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevToggleAmmoMenu(gh);
                    if (!BattleView.DevPickAmmo(AmmoKind.Piercing)) return Fail("换子弹菜单没打开（提示'" + BattleView.DevHint + "'）");
                    BattleView.DevSettle();
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    ShotPreview v = b.PreviewShot(h, _itA);
                    int left = RunSession.DevAmmoLeft(ap22);
                    string pierceRow = Plain(Loc.T("nightrun.battle.row_piercing", b.Cfg.ArmorPierceAp));
                    bool badge = Said(BattleView.DevBadgeText, pierceRow.Substring(0, pierceRow.LastIndexOf(' ')));
                    bool ok = b.Player.Hands[h].Rounds == AmmoKind.Piercing && v.Damage == PiercingWant(b.Cfg) && ReloadLogged(AmmoKind.Piercing) && left == _evMark - b.Player.Hands[h].Loaded && badge;
                    return ok ? "对：弹匣里是穿甲弹，打没穿甲的木人一发掉 " + v.Damage + "；原版的穿甲弹 " + _evMark + " → " + left + " 发；命中牌子有穿甲弹那一行"
                        : "不对：命中牌子写'" + BattleView.DevBadgeText + "'，弹种 " + b.Player.Hands[h].Rounds + "，预览伤害 " + v.Damage + "（应为 " + PiercingWant(b.Cfg) + "），记录" + (ReloadLogged(AmmoKind.Piercing) ? "有" : "没有") + "'已更换弹匣：穿甲弹'，原版穿甲弹 " + _evMark + " → " + left;
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammo-nonlethal", Name = "半掩体后：木人护甲调回 0，弹匣满着点换子弹小按钮、在菜单里点'非致命弹'，再选中 (9,4) 的木人",
                Look = "底栏右手'弹匣 6/6　非致命弹　备弹 N'；记录'已更换弹匣：非致命弹。'；黑色命中牌子'伤害 1　非致命弹'，下面灰色小字'非致命弹：伤害 -1，击倒的目标昏迷，不流血'和'卡壳率 x%'；说明框里没有'你的射击'",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || _itA == null) return Fail("上一步没摆成");
                    BattleView.DevReset();
                    _itA.Armor = 0;
                    _evMark = RunSession.DevAmmoLeft(nl22);
                    int gh = GunHand(b);
                    if (gh < 0) return Fail("手上没有枪");
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevToggleAmmoMenu(gh);
                    if (!BattleView.DevPickAmmo(AmmoKind.NonLethal)) return Fail("换子弹菜单没打开（提示'" + BattleView.DevHint + "'）");
                    BattleView.DevSettle();
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    ShotPreview v = b.PreviewShot(h, _itA);
                    int want = (b.Cfg.Damage22 * (100 - b.Cfg.NonLethalDamagePct) + 99) / 100;
                    int left = RunSession.DevAmmoLeft(nl22);
                    bool badge = Said(BattleView.DevBadgeText, Loc.T("nightrun.battle.row_nonlethal", b.Cfg.NonLethalDamagePct).Split('，', ';')[0]);
                    bool ok = b.Player.Hands[h].Rounds == AmmoKind.NonLethal && v.Damage == want && left == _evMark - b.Player.Hands[h].Loaded && badge;
                    return ok ? "对：弹匣满着也换成了非致命弹，一发掉 " + v.Damage + "；原版的非致命弹 " + _evMark + " → " + left + " 发；命中牌子有'非致命弹：伤害 -" + b.Cfg.NonLethalDamagePct + "%'"
                        : "不对：命中牌子写'" + BattleView.DevBadgeText + "'，弹种 " + b.Player.Hands[h].Rounds + "，预览伤害 " + v.Damage + "（应为 " + want + "），原版非致命弹 " + _evMark + " → " + left;
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammo-again", Name = "半掩体后：.22 非致命弹已经用完，再打开换子弹菜单，点'非致命弹'那一行",
                Look = "底栏上方的换子弹菜单开着，'非致命弹 ×0'那一行是暗的；底下提示行'没有非致命弹。'；弹匣不变",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    int gh = GunHand(b);
                    if (gh < 0) return Fail("手上没有枪");

                    int nlLeft;
                    b.Player.Ammo.TryGetValue(nl22, out nlLeft);
                    b.Player.Ammo[nl22] = 0;
                    GnLine("非致命弹备弹 " + nlLeft + " 发 → 0（只改内存，摆成用完了）");
                    _evMark = b.Events.Count;
                    BattleView.DevToggleAmmoMenu(gh);
                    _ammoRows = BattleView.DevAmmoMenuRows;

                    if (!BattleView.DevPickAmmo(AmmoKind.NonLethal)) return Fail("换子弹菜单没打开（提示'" + BattleView.DevHint + "'）");
                    _note = "菜单：" + _ammoRows;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool dark = (_ammoRows ?? "").Contains(AmmoKeys.Name(AmmoKind.NonLethal) + " ×0 暗");
                    return b.Events.Count == _evMark && dark && Said(BattleView.DevHint, Loc.T("nightrun.battle.no_ammo_kind", AmmoKeys.Name(AmmoKind.NonLethal)).TrimEnd('。', '.')) && BattleView.DevAmmoMenuRows != ""
                        ? "对：没换弹，菜单'" + _ammoRows + "'，提示'" + BattleView.DevHint + "'，菜单还开着"
                        : "不对：事件多了 " + (b.Events.Count - _evMark) + " 件，菜单'" + _ammoRows + "'（现在'" + BattleView.DevAmmoMenuRows + "'），提示'" + BattleView.DevHint + "'";
                }
            });
            AddCraftedPillSteps();
        }


        private static bool Said(string shown, string part)
        {
            return Plain(shown).IndexOf(Plain(part).TrimStart('，', ',', ' '), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool ReloadLogged(AmmoKind kind) { return BattleView.DevLogHas(Loc.T("nightrun.log.reloaded_kind", AmmoKeys.Name(kind)).TrimEnd('。', '.')); }

        private static string _ammoRows;
        private static GameItem _pill331;
        private static int _pill331Items;







        private static void AddCraftedPillSteps()
        {
            _steps.Add(new Step
            {
                Slug = "caffeine-crafted-spawn", Name = "半掩体后：地上冒出一片现做的低纯度咖啡因药片（不走搜箱子的登记），等 1.2 秒补登", Shot = false, Pause = 1.2f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _pill331 = GameBridge.DevSpawnFound("caffeine_pill");
                    if (_pill331 == null) return Fail("咖啡因药片放不到地面上");

                    ChemFinisherRecipe.SetCompositionByPurity(_pill331, 60, 61, "caffeine_pill");
                    ChemicalProductHelper.GradeProduct(_pill331);
                    _pill331Items = b.Player.Items[(int)ItemKind.Caffeine];
                    ProbeLog.Line("[无人测试] 331 现做的咖啡因药片 uniqueId " + _pill331.uniqueId + "，纯度 " + ChemicalProductHelper.GetPurity(_pill331).ToString("0.##")
                        + "，档 " + ChemicalProductHelper.GetCurrentChemicalConditionId(_pill331) + "；放下时登记 " + GameBridge.IsRegistered(RunSession.DevCarriedNow, _pill331) + "，房间里带着 " + _pill331Items + " 片");
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "caffeine-crafted", Name = "半掩体后：行动点补满，照原版双击的入口（ActivateSlotItem）双击那片现做的咖啡因药片",
                Look = "行动点 3 → 4；记录'服用咖啡因药片：本回合 +1 行动点。动用后每次攻击命中累减 10。'；那片药没了",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || _pill331 == null) return false;
                    BattleView.DevReset();
                    bool reg = GameBridge.IsRegistered(RunSession.DevCarriedNow, _pill331), hooked = GameBridge.IsHookedLive(_pill331);
                    _note = "补登 " + reg + "、接上双击 " + hooked + "，房间里带着 " + _pill331Items + " → " + b.Player.Items[(int)ItemKind.Caffeine] + " 片";
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.CaffeineRound = -1;
                    _pill331Items = b.Player.Items[(int)ItemKind.Caffeine];
                    _pill331.ActivateSlotItem();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int want = b.Cfg.ActionPoints + b.Cfg.CaffeineAp - b.Cfg.CaffeineCost;
                    int left = b.Player.Items[(int)ItemKind.Caffeine];
                    bool gone = !GAlive(_pill331);
                    bool ok = b.Player.AP == want && left == _pill331Items - 1 && gone && BattleView.DevLogHas(Loc.T("nightrun.log.caffeine_clean", 1).Split('：', ':')[0]);
                    return (ok ? "对：" : "不对：") + "行动点 " + b.Player.AP + "（应为 " + want + "），带着 " + _pill331Items + " → " + left + " 片，那片药扣掉了 " + gone + "；双击前 " + _note;
                }
            });
        }


        private static bool UseVia(ItemKind kind)
        {
            string why;
            return RunSession.DevUseItem(kind, out why) || Fail(why);
        }
    }
}

namespace NightRun
{











    internal static partial class DevInspect
    {
        private static GameItem _sFanta, _sMini, _sCig;
        private static int _sAp, _sPerks;
        private static string _sTip = "";
        private static string _sCigName = "";
        private static string _sAsked = "";
        private static GameItem _sAcid;
        private static int _sAcidHp, _sAcidMl;
        private static bool _sAcidPoison;

        private static bool ConfirmOpen()
        {
            GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
            return g != null && g.panel != null && g.panel.activeSelf;
        }


        private static string ConfirmBody()
        {
            GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
            return ConfirmOpen() ? (g.bodyTMP != null ? g.bodyTMP.text : "?") : "";
        }

        private static void AddSubstanceSteps()
        {
            FStep("sub-clear", "清空外出的地面、开发开关：依赖值全 0、当作没有瘾；开一份饱食和水分", () =>
            {
                Provisions.DevForget();
                Drugs.DevForgetScans();
                Drugs.DevReset();
                Drugs.DevAddicted = new[] { false, false, false };
                Drugs.DevSetDep(Habit.Alcohol, 0); Drugs.DevSetDep(Habit.Nicotine, 0); Drugs.DevSetDep(Habit.Narcotic, 0);
                RunSession.DevStartNeeds();
                _sPerks = PlayerStore.Instance != null && PlayerStore.Instance.startingPerks != null ? PlayerStore.Instance.startingPerks.Count : -1;
                _index.AppendLine("    存档里的开局特质 " + _sPerks + " 条（之后不该变）");
                return WaterClear();
            });
            ExpEnter("den-clear-1", "止痛和成瘾");
            _steps.Add(new Step
            {
                Slug = "sub-nudka", Name = "房间里痛 8，双击一瓶努特加",
                Look = "右栏三行下面的小块里有橙色'醉意'、橙色'疼痛'；疼痛那行 40/100（下面不再有小字）；行动少 1 格；记录'饮用努特加：疼痛 -40。''醉意：本房间命中 -10。'；地面上没有努特加了",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.Pain = 80;
                    GameItem n = WSpawn("nudka");
                    if (n == null) return Fail("努特加放不到地面上");
                    RunSession.DevRegister(n);
                    _sAp = b.Player.AP;
                    string why;
                    if (!RunSession.DevUseThis(n, out why)) return Fail(why);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    _note = BattleView.DevTags;
                    _sCig = n;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    RulesConfig c = RunSession.Config;
                    bool gone = EmporiumEntry.Instance != null && !EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(_sCig);
                    int[] dep = Drugs.LoadDep();
                    bool ok = b != null && b.Player.Pain == 80 - c.NudkaLayers * c.AlcoholPainPerLayer && b.Player.Intake.RoomBooze == c.NudkaLayers && b.Player.AP == _sAp - c.SubstanceCost
                              && BattleView.DevTags.Contains("醉意：近战伤害 +" + c.NudkaLayers * c.AlcoholMeleePerLayer + "，命中 -" + c.NudkaLayers * c.AlcoholHitPerLayer) && BattleView.DevTags.Contains("疼痛（" + b.Player.Pain + "/" + c.PainMax + "）：命中 -" + c.PainHurtHitPenalty)
                              && (" " + BattleView.DevChipNames.Replace("　", " ") + " ").Contains(" 醉意 ") && (" " + BattleView.DevChipNames.Replace("　", " ") + " ").Contains(" 疼痛 ")
                              && BattleView.DevNeedsPanel.EndsWith("疼痛 " + b.Player.Pain + "/" + c.PainMax) && BattleView.DevLogHas("饮用努特加：疼痛 -" + c.NudkaLayers * c.AlcoholPainPerLayer) && gone && dep[0] == c.NudkaLevel;
                    return (ok ? "对" : "不对") + "：痛 " + (b != null ? b.Player.Pain.ToString() : "?") + "，酒 " + (b != null ? b.Player.Intake.RoomBooze + " 层" : "?") + "，行动点 " + _sAp + " → " + (b != null ? b.Player.AP.ToString() : "?")
                         + "，近战 " + (b != null ? b.MeleeHitChance() + "%" : "?") + "，努特加" + (gone ? "已销毁" : "还在") + "，酒精依赖 " + dep[0] + "；小块 '" + BattleView.DevChipNames + "'；状态说明 '" + BattleView.DevTags + "'；右栏 '" + BattleView.DevNeedsPanel + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "sub-fanta", Name = "房间里：成分光谱仪扫一片芬太片（Σ致死 750–999），看提示框，再双击吞下去",
                Look = "左上进度框里提示框文字有'纯度 N%（已检测）''毒性：有毒：服下即中毒''欣快感：极强：恍惚'；右边状态行多了'镇痛''恍惚''中毒'；记录'服用芬太片：疼痛清零。''本房间内疼痛不再增加。''进入恍惚状态（欣快感：极强）。''中毒：……'；原版光谱仪面板已关掉",
                LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    _sFanta = null;
                    var extra = new List<GameItem>();
                    for (int i = 0; i < 24 && _sFanta == null; i++)
                    {
                        GameItem p = WSpawn("fanta_pill");
                        if (p == null) break;
                        int lethal = Drugs.Composition(p).Lethal;
                        ProbeLog.Line("[成瘾] 生成芬太片 #" + i + "：纯度 " + Drugs.Purity(p).ToString("0.##") + "，Σ致死 " + lethal);
                        if (lethal >= RunSession.Config.ToxicFrom && lethal < RunSession.Config.LethalFrom) _sFanta = p; else extra.Add(p);
                    }
                    foreach (GameItem x in extra) { GameItem y = x; _wSpawned.Remove(y); ProbeLog.Try("销毁多的芬太片", () => y.Destroy()); }
                    if (_sFanta == null) return Fail("生成了 24 片都没有 Σ致死 750–999 的");
                    RunSession.DevRegister(_sFanta);
                    GameItem sc = WSpawn("chem_scanner");
                    if (sc == null) return Fail("成分光谱仪放不到地面上");
                    sc.Target(_sFanta);
                    Drugs.WatchTick();
                    ChemScannerUIManager cs = ChemScannerUIManager.Instance;
                    if (cs != null && cs.panel != null && cs.panel.activeSelf) cs.Close();
                    _sTip = FTip(_sFanta);
                    b.Player.Pain = 60;
                    string why;
                    if (!RunSession.DevUseThis(_sFanta, out why)) return Fail(why);

                    _sAsked = ConfirmBody();
                    if (_sAsked != "") { GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); Drugs.RunLater(); }
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    _note = (_sTip.Contains("毒性：有毒") ? "提示框写'毒性：有毒'" : "提示框没写毒性") + "；确认框 '" + _sAsked + "'；状态 " + BattleView.DevTags;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    bool ok = b != null && _sTip.Contains("（已检测）") && _sTip.Contains("毒性：有毒") && _sTip.Contains("欣快感：极强") && _sAsked.Contains("毒性：有毒") && _sAsked.EndsWith("确定要服用吗？")
                              && !ConfirmOpen()
                              && b.Player.Pain == 0 && b.Player.Intake.LockRoom && b.Player.Intake.Daze == b.Cfg.DazeHitExtreme && b.Player.Needs != null && b.Player.Needs.Poisoned
                              && BattleView.DevLogHas("服用芬太片：疼痛清零") && BattleView.DevTags.Contains("镇痛") && BattleView.DevTags.Contains("中毒") && Drugs.LoadDep()[2] == RunSession.Config.FantaLevel;
                    return (ok ? "对" : "不对") + "：痛 " + (b != null ? b.Player.Pain.ToString() : "?") + "，镇痛 " + (b != null && b.Player.Intake.LockRoom) + "，恍惚档 " + (b != null ? b.Player.Intake.Daze.ToString() : "?")
                         + "，中毒 " + (b != null && b.Player.Needs != null && b.Player.Needs.Poisoned) + "，麻醉品依赖 " + Drugs.LoadDep()[2] + "；确认框 '" + _sAsked + "'（点了确认，现在" + (ConfirmOpen() ? "还开着" : "已关") + "）；提示框：" + Flat(_sTip) + "；状态行 '" + BattleView.DevTags + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "sub-cig", Name = "丢下这间房回到路线图，痛 5，双击一包海明威香烟",
                Look = "右栏记录里'使用一包海明威香烟：疼痛 -10。'（摇到赝品时名字带'（赝品）'）；右栏疼痛条 40/100（丢下房间不结算，房间里的中毒不带出来）；地面上没有那包烟了；窗口没顶进装备窗口",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null) return Fail("房间之间没有状态");
                    st.Pain = 50;
                    _sCig = WSpawn("packet_red_cigarette");
                    if (_sCig == null) return Fail("香烟放不到地面上");
                    RunSession.DevRegister(_sCig);
                    _sTip = FTip(_sCig);
                    _sCigName = _sCig.name;
                    string why;
                    if (!RunSession.DevUseThis(_sCig, out why)) return Fail(why);
                    _note = "右栏：" + RunSession.DevNote;
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    RulesConfig c = RunSession.Config;
                    bool gone = EmporiumEntry.Instance != null && !EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(_sCig);
                    bool ok = st != null && st.Pain == 50 - c.CigarettePainRelief && gone && RunSession.DevNote.StartsWith("使用" + _sCigName + "：疼痛 -" + c.CigarettePainRelief) && st.Intake.NextSmoke == 1
                              && Drugs.LoadDep()[1] == c.CigaretteLevel && _sTip.Contains("依赖：尼古丁 0/10，本次 +3");
                    return (ok ? "对" : "不对") + "：痛 " + (st != null ? st.Pain.ToString() : "?") + "，香烟" + (gone ? "已销毁" : "还在") + "，尼古丁依赖 " + Drugs.LoadDep()[1] + "；右栏 '" + RunSession.DevNote + "'；提示框：" + Flat(_sTip);
                }
            });
            int waterBefore = 0;
            _steps.Add(new Step
            {
                Slug = "sub-mini", Name = "房间之间：成分光谱仪扫一小瓶酒精（混合液），看提示框，再双击喝下去",
                Look = "左上进度框：'[夜行] 饮用：小瓶酒精''本次饮用 250 毫升（共 250 毫升）''成分已检测''酒精 1 层：疼痛 -20，命中 -5，近战伤害 +5''依赖：酒精 4/10，本次 +2'；右栏'饮用小瓶酒精 250 毫升：疼痛 -20，下一个房间命中 -5，水分 +75。'；右栏红字有'醉意（下一个房间近战伤害 +5，命中 -5）'",
                Stage = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null || st.Needs == null) return Fail("房间之间没有饱食和水分");
                    _sMini = PreBuildChemHelper.CreateMiniAlcoholBottle();
                    if (_sMini == null || !GameBridge.DevToGround(_sMini)) return Fail("小瓶酒精放不到地面上");
                    _wSpawned.Add(_sMini);
                    RunSession.DevRegister(_sMini);
                    ProbeLog.Line("[成瘾] 放了一瓶小瓶酒精：" + WDump(_sMini) + "；酒精 " + WPart(_sMini, "alcohol") + "；分类 " + Provisions.Classify(_sMini, out string others) + "（" + others + "）");
                    GameItem sc = WSpawn("chem_scanner");
                    if (sc == null) return Fail("成分光谱仪放不到地面上");
                    sc.Target(_sMini);
                    Drugs.WatchTick();
                    ChemScannerUIManager cs = ChemScannerUIManager.Instance;
                    if (cs != null && cs.panel != null && cs.panel.activeSelf) cs.Close();
                    st.Pain = 60;
                    st.Needs.Water = RunSession.Config.WaterStart;
                    waterBefore = st.Needs.Water;
                    _sTip = FTip(_sMini);
                    string why;
                    if (!RunSession.DevUseThis(_sMini, out why)) return Fail(why);
                    _note = (_sTip.Contains("酒精 1 层") ? "提示框写'酒精 1 层'" : "提示框没写酒精") + "；右栏：" + RunSession.DevNote;
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    RulesConfig c = RunSession.Config;
                    bool kept = EmporiumEntry.Instance != null && EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(_sMini);
                    bool ok = st != null && st.Pain == 60 - c.AlcoholPainPerLayer && st.Intake.NextBooze == 1 && st.Needs.Water == waterBefore + 75 && kept && Provisions.Ml(_sMini) == 0
                              && _sTip.Contains("饮用：小瓶酒精") && _sTip.Contains("本次饮用 250 毫升") && _sTip.Contains("酒精 1 层") && _sTip.Contains("近战伤害 +5") && Drugs.LoadDep()[0] == c.NudkaLevel + 2
                              && RunSession.DevNote.StartsWith("饮用小瓶酒精 250 毫升：疼痛 -" + c.AlcoholPainPerLayer);
                    return (ok ? "对" : "不对") + "：痛 " + (st != null ? st.Pain.ToString() : "?") + "，下一间房酒 " + (st != null ? st.Intake.NextBooze + " 层" : "?") + "，水分 " + waterBefore + " → " + (st != null ? st.Needs.Water.ToString() : "?")
                         + "，瓶子" + (kept ? "留着" : "没了") + "（剩 " + Provisions.Ml(_sMini) + " 毫升），酒精依赖 " + Drugs.LoadDep()[0] + "；右栏 '" + RunSession.DevNote + "'；提示框：" + Flat(_sTip);
                }
            });
            _steps.Add(new Step
            {
                Slug = "sub-acid-ask", Name = "房间之间：双击一瓶没扫过的酸性溶液瓶（原版说明'具有腐蚀性'）：先弹两按钮确认框，还没喝",
                Look = "屏幕中间原版两按钮确认框：'酸性溶液瓶具有腐蚀性，饮用可能致命。确定要饮用吗？'，按钮'确认''取消'；字不出框；右栏记录里没有'饮用酸性溶液瓶'那一行，顶上生命没变",
                Stage = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null || st.Needs == null) return Fail("房间之间没有饱食和水分");
                    _sAcid = PreBuildChemHelper.CreateAcidBottle();
                    if (_sAcid == null || !GameBridge.DevToGround(_sAcid)) return Fail("酸性溶液瓶放不到地面上");
                    _wSpawned.Add(_sAcid);
                    RunSession.DevRegister(_sAcid);
                    ProbeLog.Line("[成瘾] 放了一瓶酸性溶液瓶：" + WDump(_sAcid) + "；酸 " + WPart(_sAcid, "acid") + "；Σ致死 " + Drugs.Composition(_sAcid).Lethal + "；说明 '" + _sAcid.flavorText + "'；扫过 " + Drugs.Scanned(_sAcid));
                    _sAcidHp = st.Hp;
                    _sAcidMl = Provisions.Ml(_sAcid);
                    _sAcidPoison = st.Needs.Poisoned;
                    string why;
                    if (!RunSession.DevUseThis(_sAcid, out why)) return Fail(why);
                    _sAsked = ConfirmBody();
                    _note = "确认框 '" + _sAsked + "'";
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    bool ok = ConfirmOpen() && _sAsked == "酸性溶液瓶具有腐蚀性，饮用可能致命。确定要饮用吗？" && st != null && st.Hp == _sAcidHp && Provisions.Ml(_sAcid) * 2 > _sAcidMl && _sAcidMl > 0
                              && RunSession.Active && !RunSession.DevNote.Contains("饮用酸性溶液瓶");
                    return (ok ? "对" : "不对") + "：确认框" + (ConfirmOpen() ? "开着" : "没开") + "，正文 '" + _sAsked + "'；生命 " + _sAcidHp + " → " + (st != null ? st.Hp.ToString() : "?")
                         + "（-1 是满血），瓶里 " + _sAcidMl + " → " + Provisions.Ml(_sAcid) + " 毫升；右栏 '" + RunSession.DevNote + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "sub-acid-cancel", Name = "在确认框上点'取消'（原版按钮的取消回调）：仍然没喝",
                Look = "确认框关了，回到路线图；右栏记录里没有'饮用酸性溶液瓶'那一行，顶上生命没变，小块里没有'中毒'；酸性溶液瓶还在地面上",
                Stage = () =>
                {
                    if (!ConfirmOpen()) return Fail("确认框没开着");
                    GenericConfirmationUIManager.Instance.CancelButtonPressed();
                    Drugs.RunLater();
                    _note = "点了取消；右栏 '" + RunSession.DevNote + "'";
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    bool kept = EmporiumEntry.Instance != null && EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(_sAcid);


                    int ml = Provisions.Ml(_sAcid);
                    bool ok = !ConfirmOpen() && st != null && st.Hp == _sAcidHp && ml * 2 > _sAcidMl && kept && RunSession.Active
                              && !RunSession.DevNote.Contains("饮用酸性溶液瓶") && st.Needs != null && st.Needs.Poisoned == _sAcidPoison;
                    return (ok ? "对" : "不对") + "：确认框" + (ConfirmOpen() ? "还开着" : "已关") + "；生命 " + _sAcidHp + " → " + (st != null ? st.Hp.ToString() : "?")
                         + "，中毒 " + _sAcidPoison + " → " + (st != null && st.Needs != null && st.Needs.Poisoned) + "，瓶里 " + _sAcidMl + " → " + ml + " 毫升（" + WDump(_sAcid) + "；酸 " + WPart(_sAcid, "acid") + "），瓶子" + (kept ? "在" : "不在")
                         + "，还在夜行 " + RunSession.Active + "；右栏 '" + RunSession.DevNote + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "sub-addict", Name = "酒精依赖设到 9（开发开关），双击一瓶红魔鬼啤酒：到 10，弹成瘾说明",
                Look = "屏幕中间原版单按钮确认框：'你已染上酒精成瘾！'、两段书面说明、按钮'确认'；字不出框；地面上多了一个空啤酒瓶",
                Stage = () =>
                {
                    Drugs.DevSetDep(Habit.Alcohol, 9);
                    Drugs.LastAddictionText = "";
                    GameItem beer = WSpawn("red_beer");
                    if (beer == null) return Fail("啤酒放不到地面上");
                    RunSession.DevRegister(beer);
                    string why;
                    if (!RunSession.DevUseThis(beer, out why)) return Fail(why);
                    _note = "依赖（酒精/尼古丁/麻醉品）" + string.Join("/", Array.ConvertAll(Drugs.LoadDep(), x => x.ToString()));
                    return true;
                },
                Check = () =>
                {
                    GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
                    bool shown = g != null && g.panel != null && g.panel.activeSelf;
                    int perks = PlayerStore.Instance != null && PlayerStore.Instance.startingPerks != null ? PlayerStore.Instance.startingPerks.Count : -1;
                    bool bottle = false;
                    foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems()) if (it != null && it.identifier == "empty_beer_bottle") { bottle = true; _wSpawned.Add(it); }
                    bool ok = shown && Drugs.LastAddictionText.StartsWith("你已染上酒精成瘾！") && Drugs.LoadDep()[0] == RunSession.Config.DependenceMax && perks == _sPerks && bottle;
                    return (ok ? "对" : "不对") + "：确认框" + (shown ? "开着" : "没开") + "，酒精依赖 " + Drugs.LoadDep()[0] + "，开局特质 " + _sPerks + " → " + perks + "（不该变），空啤酒瓶" + (bottle ? "在地面" : "没有")
                         + "；说明 '" + Drugs.LastAddictionText.Replace("\n", " / ") + "'";
                }
            });
            FStep("sub-addicted", "关掉确认框；当作已有酒精成瘾（开发开关）再喝一瓶啤酒：日志该写'本应调原版 HealthData.ConsumeAlcohol(1)'；再过一晚：依赖 -1（不截图）", () =>
            {
                GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
                if (g != null && g.panel != null && g.panel.activeSelf) g.ClosePanel();
                Drugs.DevAddicted = new[] { true, false, false };
                GameItem beer = WSpawn("red_beer");
                if (beer == null) return Fail("啤酒放不到地面上");
                RunSession.DevRegister(beer);
                string why;
                if (!RunSession.DevUseThis(beer, out why)) return Fail(why);

                if (ConfirmOpen()) { GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); Drugs.RunLater(); }
                int before = Drugs.LoadDep()[0];
                Drugs.OnNight();
                int after = Drugs.LoadDep()[0];
                bool ok = before == RunSession.Config.DependenceMax && after == before - RunSession.Config.DependenceNightly;
                _index.AppendLine("    自动核对：" + (ok ? "对" : "不对") + "：已有瘾喝啤酒后酒精依赖 " + before + "（到顶不再弹），过一晚 → " + after + "；'本应调原版'那一行看 probe_log 的 [成瘾]");
                ProbeLog.Line("[无人测试] sub-addicted 自动核对：" + (ok ? "对" : "不对") + "，依赖 " + before + " → " + after);
                return true;
            });
            AddSubstance388Steps();
            AddMeds382Steps();
            AddSubstance384Steps();
            FStep("sub-cleanup","销毁这一组生成的东西，开发开关复原", () =>
            {
                int n = WDestroySpawned("成瘾");
                Drugs.DevReset();
                _index.AppendLine("    清理：销毁了 " + n + " 件");
                return true;
            });
        }
    }
}


namespace NightRun
{










    internal static partial class DevInspect
    {
        private static int _s4Move, _s4Round, _s4Hp, _s4Ap;
        private static string _s4Ask = "";
        private static GameItem _s4Bottle;


        private static bool S4Use(GameItem it, out string why)
        {
            if (!RunSession.DevUseThis(it, out why)) return false;
            _s4Ask = ConfirmBody();
            if (_s4Ask != "") { GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); Drugs.RunLater(); }
            BattleView.DevSettle();
            return true;
        }

        private static bool S4End(Battle b)
        {
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            return !b.IsOver || Fail("结束回合后房间结束了");
        }


        private static bool S4Fresh(Battle b)
        {
            if (!Ready(b)) return false;
            BattleView.DevReset();
            Drugs.DevReset();
            Drugs.DevAddicted = new[] { false, false, false };
            Drugs.DevSetDep(Habit.Alcohol, 0); Drugs.DevSetDep(Habit.Nicotine, 0); Drugs.DevSetDep(Habit.Narcotic, 0);
            b.Player.Intake = new Intake();
            if (b.Player.Needs != null) b.Player.Needs.Poisoned = false;
            b.Player.CaffeineRound = 0; b.Player.CaffeineGiven = 0; b.Player.CaffeinePoints = 0; b.Player.CaffeineSwings = 0; b.Player.Pain = 0;
            b.Player.Items[(int)ItemKind.SmellingSalts] = 0;
            _s4Ask = "";
            return true;
        }

        private static GameItem S4Spawn(string id, int purity)
        {
            GameItem it = WSpawn(id);
            if (it == null) { Fail(id + " 放不到地面上"); return null; }
            if (purity > 0)
            {
                ChemFinisherRecipe.SetCompositionByPurity(it, purity, purity + 1, id);
                ChemicalProductHelper.GradeProduct(it);
            }
            RunSession.DevRegister(it);
            return it;
        }

        private static string S4Chips() { BattleView.DevRedraw(); return BattleView.DevChipNames; }

        private static void AddSubstance384Steps()
        {
            ExpEnter(BigRoomSlug, "看板 384 层数");
            _steps.Add(new Step
            {
                Slug = "s384-dream1", Name = "大房间：街头梦尘一瓶（1 层），多走 1 格、恍惚 -10",
                Look = "右栏小块有'梦尘''恍惚'；记录'梦尘 1 层：每次移动、冲锋 +1 格。'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    _s4Move = b.MoveCellsOf(b.Player);
                    _s4Round = b.Round;
                    GameItem d = S4Spawn("dream_dust", 0);
                    if (d == null) return false;
                    string why;
                    if (!S4Use(d, out why)) return Fail(why);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    Intake st = b.Player.Intake;
                    string chips = S4Chips();
                    bool ok = b.MoveCellsOf(b.Player) == _s4Move + 1 && b.DazeHitPenalty(b.Player) == 10 && st.DreamLayers == 1 && chips.Contains("梦尘") && chips.Contains("恍惚");
                    return (ok ? "对" : "不对") + "：移动 " + _s4Move + " → " + b.MoveCellsOf(b.Player) + "，恍惚扣命中 " + b.DazeHitPenalty(b.Player) + "（应为 10），梦尘 " + st.DreamLayers + " 层（到第 " + st.DreamUntil + " 回合，吃在第 " + _s4Round + " 回合），确认框 '" + _s4Ask + "'；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-dream1-end", Name = "连点三次结束回合，到第 4 回合：移动恢复、恍惚 0",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    for (int i = 0; i < 3; i++) if (!S4End(b)) return false;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool ok = b.Round == _s4Round + 3 && b.MoveCellsOf(b.Player) == _s4Move && b.DazeHitPenalty(b.Player) == 0 && b.Player.Intake.DreamLayers == 0;
                    return (ok ? "对" : "不对") + "：第 " + _s4Round + " → " + b.Round + " 回合（应 +3），移动 " + b.MoveCellsOf(b.Player) + "（应为 " + _s4Move + "），恍惚 " + b.DazeHitPenalty(b.Player) + "，梦尘 " + b.Player.Intake.DreamLayers + " 层；小块 '" + S4Chips() + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-dream2", Name = "大房间：3 回合里两瓶 80% 梦尘（各 2 层），第二瓶超过安全层数",
                Look = "右栏小块有'轻度中毒'；记录'超过安全剂量：生命 -10，轻度中毒。'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    GameItem d1 = S4Spawn("dream_dust", 80), d2 = S4Spawn("dream_dust", 80);
                    if (d1 == null || d2 == null) return false;
                    ProbeLog.Line("[无人测试] 384 两瓶梦尘纯度 " + Drugs.Purity(d1).ToString("0.##") + "、" + Drugs.Purity(d2).ToString("0.##"));
                    string why;
                    if (!S4Use(d1, out why)) return Fail(why);
                    if (b.Player.Intake.DreamLayers != 2) return Fail("第一瓶 80% 梦尘后是 " + b.Player.Intake.DreamLayers + " 层，不是 2 层");
                    if (!S4End(b) || !Ready(b)) return false;
                    _s4Hp = b.Player.Hp;
                    if (!S4Use(d2, out why)) return Fail(why);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    Intake st = b.Player.Intake;
                    string chips = S4Chips();
                    bool ok = st.DreamLayers == 4 && b.Player.Hp == _s4Hp - 10 && st.MildPoison == 1 && chips.Contains("轻度中毒");
                    return (ok ? "对" : "不对") + "：梦尘 " + st.DreamLayers + " 层（应 4），生命 " + _s4Hp + " → " + b.Player.Hp + "（应 -10），轻度中毒 " + st.MildPoison + "，确认框 '" + _s4Ask + "'；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-caffeine2", Name = "大房间：咖啡因药片连着两回合各吃一片，第 2 片超量",
                Look = "第二片：生命 -10、右栏小块有'轻度中毒'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    GameItem p1 = S4Spawn("caffeine_pill", 50), p2 = S4Spawn("caffeine_pill", 50);
                    if (p1 == null || p2 == null) return false;
                    string why;
                    if (!S4Use(p1, out why)) return Fail(why);
                    if (b.Player.Intake.CaffeineLayers != 1) return Fail("第一片咖啡因后是 " + b.Player.Intake.CaffeineLayers + " 层，不是 1 层");
                    if (b.Player.Hp != b.Player.MaxHp || b.Player.Intake.MildPoison > 0) return Fail("第一片就超量了");
                    if (!S4End(b) || !Ready(b)) return false;
                    _s4Hp = b.Player.Hp;
                    if (!S4Use(p2, out why)) return Fail(why);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    Intake st = b.Player.Intake;
                    string chips = S4Chips();
                    bool ok = st.CaffeineLayers == 2 && b.Player.Hp == _s4Hp - 10 && st.MildPoison == 1 && chips.Contains("轻度中毒");
                    return (ok ? "对" : "不对") + "：咖啡因 " + st.CaffeineLayers + " 层（应 2），生命 " + _s4Hp + " → " + b.Player.Hp + "（应 -10），轻度中毒 " + st.MildPoison + "，确认框 '" + _s4Ask + "'；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-oxymo", Name = "大房间：奥克西莫一针，挨打减 10（读数；房间里摆不出必中的敌人）",
                Look = "右栏小块有'麻木'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    GameItem o = S4Spawn("pink_injector", 0);
                    if (o == null) return false;
                    string why;
                    if (!S4Use(o, out why)) return Fail(why);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    Intake st = b.Player.Intake;
                    string chips = S4Chips();
                    bool ok = st.NumbCut(b.Cfg) == 10 && st.Numb && chips.Contains("麻木");
                    return (ok ? "对" : "不对") + "：挨一下少 " + st.NumbCut(b.Cfg) + "（应 10），麻木 " + st.Numb + "（还剩 " + st.LockRounds + " 回合，" + st.OxymoLayers + " 层）；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-liquid", Name = "大房间：一瓶溶了咖啡因（2500 微升）的水，双击整瓶喝光",
                Look = "瓶子空了、行动点 +1",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    GameItem bt = HBottle(100000, "caffeine", 2500);
                    if (bt == null) return false;
                    _s4Bottle = bt;
                    _s4Ap = b.Player.AP;
                    string why;
                    if (!S4Use(bt, out why)) return Fail(why);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    int ml = GAlive(_s4Bottle) ? Provisions.Ml(_s4Bottle) : 0;
                    int want = _s4Ap - b.Cfg.SubstanceCost + b.Cfg.CaffeineAp;
                    bool ok = ml == 0 && b.Player.AP == want && b.Player.Intake.CaffeineLayers == 1;
                    return (ok ? "对" : "不对") + "：瓶里 " + ml + " 毫升（应 0），行动点 " + _s4Ap + " → " + b.Player.AP + "（应 " + want + "：花 " + b.Cfg.SubstanceCost + "、咖啡因 +" + b.Cfg.CaffeineAp + "），咖啡因 " + b.Player.Intake.CaffeineLayers + " 层，确认框 '" + _s4Ask + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-fanta", Name = "大房间：吃一片芬太片，血打到 0 不倒（硬撑）",
                Look = "右栏小块有'硬撑'；没有倒下",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    GameItem f = S4Spawn("fanta_pill", 70);
                    if (f == null) return false;
                    _s4Round = b.Round;
                    string why;
                    if (!S4Use(f, out why)) return Fail(why);
                    if (!b.DevSetPlayerHp(5)) return Fail("生命改不成 5");
                    if (!b.DevSetPlayerHp(0)) return Fail("生命改不成 0");
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool ok = !b.Player.Down && !b.IsOver && b.Player.Hp == 0 && b.Player.Intake.Holding(b.Round);
                    return (ok ? "对" : "不对") + "：倒下 " + b.Player.Down + "，生命 " + b.Player.Hp + "，硬撑到第 " + b.Player.Intake.FantaHoldUntil + " 回合（现在第 " + b.Round + " 回合），结果 " + b.Outcome + "；小块 '" + S4Chips() + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-fanta-end2", Name = "点两次结束回合（第 1、2 回合）：还撑着、没倒",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    return S4End(b) && S4End(b);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool ok = !b.Player.Down && !b.IsOver && b.Player.Intake.Holding(b.Round) && b.Round == _s4Round + 2;
                    return (ok ? "对" : "不对") + "：倒下 " + b.Player.Down + "，生命 " + b.Player.Hp + "，第 " + b.Round + " 回合（吃在第 " + _s4Round + " 回合），硬撑到第 " + b.Player.Intake.FantaHoldUntil + " 回合，结果 " + b.Outcome;
                }
            });
            _steps.Add(new Step
            {
                Slug = "s384-fanta-end3", Name = "第 3 回合点结束回合：硬撑到期，血还是 0，倒下（没有嗅盐）",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    _s384End = b;
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = _s384End;
                    if (b == null) return "不对：没摆上这一步";
                    bool ok = b.Outcome == Outcome.PlayerDown && b.Player.Down;
                    return (ok ? "对" : "不对") + "：结果 " + b.Outcome + "，倒下 " + b.Player.Down + "，生命 " + b.Player.Hp + "，嗅盐用过 " + SaltsState.Spent(b.Player.States);
                }
            });
        }


        private static Battle _s384End;
    }
}


namespace NightRun
{






    internal static partial class DevInspect
    {
        private static int _s8Dmg, _s8Chance, _s8Hp;
        private static Unit _s8T;

        private static Unit S8Foe(Battle b)
        {
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) return u;
            return null;
        }

        private static void AddSubstance388Steps()
        {
            ExpEnter("range-half", "看板 388 酒和香烟");
            _steps.Add(new Step
            {
                Slug = "s388-nudka", Name = "房间里喝一瓶努特加：近战伤害 +10、命中 -10",
                Look = "右栏小块有'醉意'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    _s8T = S8Foe(b);
                    if (_s8T == null) return Fail("房间里没有人");
                    MeleeOdds before = b.PreviewMelee(_s8T, 0);
                    _s8Dmg = before.Damage; _s8Chance = before.Chance;
                    GameItem n = S4Spawn("nudka", 0);
                    if (n == null) return false;
                    string why;
                    if (!S4Use(n, out why)) return Fail(why);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    MeleeOdds o = b.PreviewMelee(_s8T, 0);
                    string chips = S4Chips();
                    bool ok = o.Damage == _s8Dmg + 10 && o.Chance == _s8Chance - 10 && chips.Contains("醉意");
                    return (ok ? "对" : "不对") + "：近战伤害 " + _s8Dmg + " → " + o.Damage + "（应 +10），命中 " + _s8Chance + " → " + o.Chance + "（应 -10）；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "s388-over", Name = "努特加之后再喝一瓶红魔鬼啤酒：第 3 层超量",
                Look = "生命 -10，右栏小块有'轻度中毒'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _s8Hp = b.Player.Hp;
                    GameItem beer = S4Spawn("red_beer", 0);
                    if (beer == null) return false;
                    string why;
                    if (!S4Use(beer, out why)) return Fail(why);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = S4Chips();
                    bool ok = b.Player.Intake.RoomBooze == 3 && b.Player.Hp == _s8Hp - 10 && b.Player.Intake.MildPoison == 1 && chips.Contains("轻度中毒") && _s4Ask.Contains("超过安全剂量");
                    return (ok ? "对" : "不对") + "：酒 " + b.Player.Intake.RoomBooze + " 层，生命 " + _s8Hp + " → " + b.Player.Hp + "，轻度中毒 " + b.Player.Intake.MildPoison + "，确认框 '" + _s4Ask + "'；小块 '" + chips + "'";
                }
            });
            FStep("s388-route", "回路线图：抽一包烟，两瓶努特加加一瓶啤酒（超量两次）", () =>
            {
                RunSession.DevAbandonRoom();
                Rules.Loadout st = RunSession.DevState;
                if (st == null) return Fail("房间之间没有状态");
                st.Intake = new Intake();
                st.Hp = 100;
                if (st.Needs != null) { st.Needs.Poisoned = false; st.Needs.Fed = RunSession.Config.FedStart; st.Needs.Water = RunSession.Config.WaterMax; }
                foreach (string id in new[] { "packet_red_cigarette", "nudka", "nudka", "red_beer" })
                {
                    GameItem it = S4Spawn(id, 0);
                    if (it == null) return false;
                    string why;
                    if (!S4Use(it, out why)) return Fail(why);
                    if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ClosePanel();
                }
                if (st.Intake.NextSmoke != 1 || st.Intake.NextBooze != 5 || st.Intake.MildPoison != 2)
                    return Fail("路线图上应是烟 1、酒 5、轻度中毒 2，实际 " + st.Intake.NextSmoke + "、" + st.Intake.NextBooze + "、" + st.Intake.MildPoison);
                _s8Hp = st.Hp;
                return true;
            });
            ExpEnter("range-half", "看板 388 抽烟之后进房间");
            _steps.Add(new Step
            {
                Slug = "s388-smoke", Name = "抽过烟、超量两次后进房间：生命 -10，射击预览写'香烟 +10'",
                Look = "命中牌子下面有'香烟 +10'；小块有'稳手''轻度中毒 ×2'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    int hp = b.Player.Hp;
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Pain = 0;
                    if (GunHand(b) < 0) return Fail("手上没有枪");
                    _s8T = At(b, 9, 4);
                    if (_s8T == null) return Fail("(9,4) 上没有木人，布局变了");
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    BattleView.DevRedraw();
                    _note = "进房间后生命 " + hp;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    ShotPreview v = b.PreviewShot(h, _s8T);
                    string badge = BattleView.DevBadgeText ?? "", chips = S4Chips();
                    bool ok = b.Player.Hp == _s8Hp - 10 && v.Rows.Of("smoke") == 10 && Plain(badge).Contains("香烟 +10") && chips.Contains("稳手") && chips.Contains("轻度中毒 ×2");
                    return (ok ? "对" : "不对") + "：生命 " + _s8Hp + " → " + b.Player.Hp + "（应 -10），香烟加 " + v.Rows.Of("smoke") + "；牌子 '" + badge + "'；小块 '" + chips + "'";
                }
            });
        }
    }
}


namespace NightRun
{







    internal static partial class DevInspect
    {
        private static int _m2Move, _m2Hp;


        private static Rules.Loadout M2Route(int hp)
        {
            RunSession.DevAbandonRoom();
            Rules.Loadout st = RunSession.DevState;
            if (st == null) { Fail("房间之间没有状态"); return null; }
            st.Intake = new Intake();
            st.Hp = hp;
            if (st.Needs == null) st.Needs = Rules.Needs.Start(RunSession.Config);
            st.Needs.Poisoned = false; st.Needs.Sick = false;
            st.Needs.Fed = RunSession.Config.FedMax; st.Needs.Water = RunSession.Config.WaterMax;
            return st;
        }

        private static bool M2Use(GameItem it)
        {
            if (it == null) return false;
            string why;
            if (!S4Use(it, out why)) return Fail(why);
            return true;
        }

        private static void M2Room(string slug, string name, string look, System.Func<int, Battle, string> check)
        {
            ExpEnter("range-half", name);
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, LogTail = 3,
                Stage = () => Cur() != null,
                Check = () => { Battle b = RunSession.Current; return b == null ? "不对：房间没了" : check(b.Player.Hp, b); }
            });
        }

        private static void AddMeds382Steps()
        {
            ExpEnter(BigRoomSlug, "看板 382 纳洛通");
            _steps.Add(new Step
            {
                Slug = "s382-naloxone", Name = "大房间：两瓶 80% 梦尘（4 层，超量）后打纳洛通",
                Look = "右栏小块没有'梦尘''轻度中毒'",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !S4Fresh(b)) return false;
                    b.Player.Hp = b.Player.MaxHp;
                    _m2Move = b.MoveCellsOf(b.Player);
                    if (!M2Use(S4Spawn("dream_dust", 80))) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    if (!M2Use(S4Spawn("dream_dust", 80))) return false;
                    if (b.Player.Intake.DreamLayers != 4 || b.Player.Intake.MildPoison != 1 || !S4Chips().Contains("轻度中毒"))
                        return Fail("打纳洛通前应是梦尘 4 层、轻度中毒 1，实际 " + b.Player.Intake.DreamLayers + "、" + b.Player.Intake.MildPoison);
                    b.Player.AP = b.Cfg.ActionPoints;
                    return M2Use(S4Spawn("pure_white_injector", 0));
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = S4Chips();
                    bool ok = b.Player.Intake.MildPoison == 0 && b.Player.Intake.DreamLayers == 0 && b.MoveCellsOf(b.Player) == _m2Move
                        && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.NaloxoneCost && !chips.Contains("轻度中毒") && !chips.Contains("梦尘");
                    return (ok ? "对" : "不对") + "：轻度中毒 " + b.Player.Intake.MildPoison + "，梦尘 " + b.Player.Intake.DreamLayers + " 层，移动 " + _m2Move + " → " + b.MoveCellsOf(b.Player)
                        + "（应回到原样），行动点 " + b.Player.AP + "；小块 '" + chips + "'";
                }
            });
            FStep("s382-blue", "回路线图：打一袋蓝血", () =>
            {
                Rules.Loadout st = M2Route(50);
                if (st == null) return false;
                if (!M2Use(S4Spawn("blue_blood_bag", 0))) return false;
                return st.Intake.BlueBlood || Fail("蓝血没打上：" + RunSession.DevNote);
            });
            M2Room("s382-blue-room", "打过蓝血进下一间房：生命 50 → 65", "小块有'恢复：每个房间 +15'", (hp, b) =>
            {
                string chips = S4Chips();
                bool ok = hp == 50 + b.Cfg.BlueBloodHealPerRoom && chips.Contains("恢复：每个房间 +15");
                return (ok ? "对" : "不对") + "：生命 50 → " + hp + "；小块 '" + chips + "'";
            });
            FStep("s382-immune", "回路线图：打一支真免疫宁，喝一瓶沟渠水", () =>
            {
                Rules.Loadout st = M2Route(80);
                if (st == null) return false;
                if (!M2Use(S4Spawn("large_purple_injector", 0))) return false;
                if (st.Intake.ImmuneRooms != -1) return Fail("真免疫宁没生效：" + RunSession.DevNote);
                ProbeLog.Line("[无人测试] 382 真免疫宁提示 '" + RunSession.DevNote + "'");
                GameItem g = FBottle(x => WaterHelper.AddWater(x, 5, -1, true, 3500, 8000), -1);
                if (g == null) return false;
                st.Needs.Water = 500;
                if (!M2Use(g)) return false;
                if (!st.Needs.Poisoned || st.Needs.Sick) return Fail("喝沟渠水后应中毒、不闹肚子，实际中毒 " + st.Needs.Poisoned + "、肠胃不适 " + st.Needs.Sick);
                st.Needs.Fed = RunSession.Config.FedMax; st.Needs.Water = RunSession.Config.WaterMax;
                _m2Hp = st.Hp;
                return true;
            });
            M2Room("s382-immune-room", "真免疫宁、中着毒进下一间房：不掉血", "小块有'免疫''中毒'", (hp, b) =>
            {
                string chips = S4Chips();
                bool ok = hp == _m2Hp && chips.Contains("免疫");
                return (ok ? "对" : "不对") + "：喝完沟渠水生命 " + _m2Hp + " → 进房 " + hp + "；小块 '" + chips + "'";
            });
            FStep("s382-fake", "回路线图：轻度中毒 1 次，打一支假冒免疫宁", () =>
            {
                Rules.Loadout st = M2Route(80);
                if (st == null) return false;
                st.Intake.MildPoison = 1;
                GameItem it = S4Spawn("large_purple_injector", 0);
                if (it == null) return false;
                it.AddItemFeature(ItemFeatureList.InjectorFeature(ItemFeatureList.InjectorConditionType.Genuine, ItemFeatureList.InjectorConditionType.Counterfeit));
                if (!M2Use(it)) return false;
                bool ok = st.Intake.ImmuneRooms == 0 && RunSession.DevNote.Contains("怪怪的");
                _index.AppendLine("    自动核对：" + (ok ? "对" : "不对") + "：假冒免疫宁提示 '" + RunSession.DevNote + "'，还管 " + st.Intake.ImmuneRooms + " 间");
                ProbeLog.Line("[无人测试] s382-fake 自动核对：" + (ok ? "对" : "不对") + "：'" + RunSession.DevNote + "'");
                return ok || Fail("假冒免疫宁：提示 '" + RunSession.DevNote + "'，还管 " + st.Intake.ImmuneRooms);
            });
            M2Room("s382-fake-room", "假冒免疫宁进下一间房：轻度中毒照扣", "生命 80 → 75", (hp, b) =>
                (hp == 80 - b.Cfg.MildPoisonHpPerRoom ? "对" : "不对") + "：生命 80 → " + hp);
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static string _dzTip;

        private static void AddDazeSteps()
        {

            FStep("daze-dev", "开发开关：依赖值全 0、当作没有瘾", () =>
            {
                Drugs.DevReset();
                Drugs.DevAddicted = new[] { false, false, false };
                Drugs.DevSetDep(Habit.Alcohol, 0); Drugs.DevSetDep(Habit.Nicotine, 0); Drugs.DevSetDep(Habit.Narcotic, 0);
                return true;
            });
            ExpEnter("range-half", "恍惚");
            _steps.Add(new Step
            {
                Slug = "daze-shot", Name = "半掩体后：双击一小瓶梦尘吞下；右手换巢火，选中 (9,4) 的木人",
                Look = "右栏小块里有橙色'恍惚'；(9,4) 木人头上黑色命中牌子'命中 N%'，下面灰字'枪 …，恍惚 -10'；记录'服用一小瓶“梦尘”：……''恍惚：本房间命中 -10。'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    b.Player.Pain = 0;
                    GameItem d = WSpawn("dream_dust");
                    if (d == null) return Fail("梦尘放不到地面上");
                    RunSession.DevRegister(d);
                    string why;
                    if (!RunSession.DevUseThis(d, out why)) return Fail(why);

                    if (ConfirmOpen()) { GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); Drugs.RunLater(); }
                    BattleView.DevSettle();
                    if (b.Player.Intake == null || b.Player.Intake.Daze <= 0) return Fail("吞下梦尘后没有恍惚（档位 " + (b.Player.Intake != null ? b.Player.Intake.Daze : -1) + "）");
                    if (!Gun22(b, false)) return false;
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    int want = b.Player.Intake != null ? b.Player.Intake.Daze : 0;
                    ShotPreview v = b.PreviewShot(h, _itA);
                    string badge = BattleView.DevBadgeText ?? "", tags = BattleView.DevTags;
                    string log = "恍惚：本房间命中 -" + want + "。";
                    bool ok = want == b.Cfg.DazeHitMild && v.Rows.Cut("daze") == want && badge.Replace("<nobr>", "").Replace("</nobr>", "").Contains("恍惚 -" + want) && tags.Contains("恍惚：命中 -" + want)
                              && BattleView.DevChipNames.Contains("恍惚") && BattleView.DevLogHas(log)
                              && b.DazeHitPenalty(b.Player) == want;
                    return (ok ? "对" : "不对") + "：恍惚应扣 " + want + "；射击预览单列 " + v.Rows.Cut("daze") + "，命中 " + v.Chance + "%；近战 " + b.MeleeHitChance()
                         + "%；命中牌子 '" + badge + "'；小块 '" + BattleView.DevChipNames + "'；状态说明 '" + tags + "'；记录" + (BattleView.DevLogHas(log) ? "有" : "没有") + "'" + log + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "daze-chip-tip", Name = "同一画面，当作鼠标指着'恍惚'那一块（走真鼠标同一个函数 ChipHover.Show）",
                Look = "'恍惚（轻微）'那块下面出深蓝紫底、青框的说明框，两行：'恍惚：命中 -10。''离开本房间后消失。'；框不出右栏、字不出框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    string[] names = BattleView.DevChipNames.Split('　');
                    int i = Array.FindIndex(names, n => n.StartsWith("恍惚"));
                    if (i < 0) return Fail("右栏没有'恍惚'那一块（'" + BattleView.DevChipNames + "'）");
                    _dzTip = BattleView.DevChipHover(i);
                    _note = "说明框：" + _dzTip;
                    return _dzTip != null || Fail("指不到第 " + (i + 1) + " 块");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    int pts = b != null && b.Player.Intake != null ? b.Player.Intake.Daze : 0;
                    string want = "恍惚：命中 -" + pts + "。\n离开本房间后消失。";
                    UnityEngine.Vector2 at = TipBox.DevLastAt;
                    bool inside = at.x >= 0f && at.x + TipBox.W <= 320f + 0.5f;
                    bool ok = _dzTip == want && TipBox.DevLast == want && inside;
                    return (ok ? "对" : "不对") + "：说明框 '" + TipBox.DevLast + "'，左上角 (" + at.x + ", " + at.y + ")（右栏内左右 0–320）；预期 '" + want + "'";
                }
            });
            FStep("daze-back", "收起说明框（不截图）", () => { BattleView.DevChipLeave(); return true; });
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static int _sgWound = -1;

        private static void AddSurgerySteps()
        {
            ExpEnter("range-half", "手术工具：救人");
            _steps.Add(new Step
            {
                Slug = "surgery-rescue", Name = "半掩体后：(9,4) 的木人挪到你旁边、倒地流血，用基础绷带包扎（带着手术工具）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (b.Player.Items[(int)ItemKind.SurgeryKit] <= 0) return Fail("规则里没带手术工具");
                    if (b.Player.Items[(int)ItemKind.BasicBandage] <= 0) return Fail("规则里没带基础绷带");
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");
                    Pos to = new Pos(-1, -1);
                    for (int dy = -1; dy <= 1 && to.X < 0; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            Pos q = new Pos(b.Player.Pos.X + dx, b.Player.Pos.Y + dy);
                            if ((dx == 0 && dy == 0) || !b.Grid.Walkable(q) || b.UnitAt(q) != null || !b.Grid.Adjacent(b.Player.Pos, q)) continue;
                            to = q;
                            break;
                        }
                    if (to.X < 0) return Fail("你旁边没有空地");
                    _itA.Pos = to;
                    _itA.Hp = 0; _itA.Down = true; _itA.Body = BodyState.Bleeding; _itA.BleedOutLeft = 3; _itA.HurtByPlayer = true;
                    _evMark = b.Player.Items[(int)ItemKind.SurgeryKit];
                    bool did = BattleView.DevDo(BattleAction.Rescue(_itA.Id, ItemKind.BasicBandage));

                    bool ok = did && _itA.Body == BodyState.Unconscious && _itA.Rescued && _itA.RescuedGood && b.Player.Items[(int)ItemKind.SurgeryKit] == _evMark;
                    string r = (ok ? "对" : "不对") + "：" + Nm(_itA) + " 挪到 (" + to.X + "," + to.Y + ")，包扎" + (did ? "成了" : "没成") + "，状态 " + _itA.Body + "，救了 " + _itA.Rescued
                        + "，算好好救的 " + _itA.RescuedGood + "（预期 True）；手术工具 " + b.Player.Items[(int)ItemKind.SurgeryKit] + " 件（之前 " + _evMark + "）";
                    _index.AppendLine("—— 手术工具：带着它用基础绷带救人（不截图）——");
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 手术工具救人核对：" + r);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "surgery-finish", Name = "丢下房间，这一趟记一处轻伤一处重伤，从路线图撤出（带着手术工具）",
                Pause = 2.5f,
                Look = "结算窗口；右边'伤势'一块：'本次 受到一次轻伤和一次重伤'、'伤势 +2，当前 N'，下面灰字'携带外科手术工具套装返回，伤势已稳定，重伤按轻伤计。'和'伤势稳定后，绷带无法再使用。'，再下面橙字'伤势超过 5 将无法外出。'（或红字）；字不出框、不叠",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    if (s.Items[(int)ItemKind.SurgeryKit] <= 0 || !RunSession.DevHas(ItemKind.SurgeryKit)) return Fail("手术工具不在了（规则里 " + s.Items[(int)ItemKind.SurgeryKit] + " 件）");
                    s.LightInjury = true; s.HeavyInjury = true;
                    HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                    if (h == null) return Fail("读不到原版伤势");
                    _sgWound = h.woundState;
                    RunSession.DevFinish();
                    return !RunSession.Active || Fail("撤不出来（这间房没丢掉？）");
                },
                Check = () =>
                {
                    HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                    if (h == null) return "不对：读不到原版伤势";
                    int want = _sgWound + RunSession.DevCfg.WoundLight;
                    bool ok = RunSession.DevKitKept && h.woundState == want && h.isWoundStable;
                    return (ok ? "对" : "不对") + "：手术工具算带回 " + RunSession.DevKitKept + "；原版伤势值 " + _sgWound + " → " + h.woundState + "（预期 " + want
                        + "，只加一处轻伤）；伤口已稳定 " + h.isWoundStable + "（预期 True）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "surgery-tip", Name = "物品提示框：外科手术工具套装的'[夜行]'一段（文字，不截图）", Shot = false,
                Stage = () =>
                {
                    GameItem item = GameBridge.DevSpawnLoose("surgery_tool");
                    if (item == null) return Fail("生成不了 surgery_tool");
                    string text = "";
                    ProbeLog.Try("拼提示框 surgery_tool", () => text = GameBridge.DevTooltipText(item));
                    string name = item.name;
                    ProbeLog.Try("销毁生成的 surgery_tool", () => GraphUtils.DestroyIfUnplaced(item, "nightrun.dev"));
                    string why = TipProblem(text);
                    if (why == null && (text.IndexOf("救治倒地流血者") < 0 || text.IndexOf("伤势已稳定") < 0)) why = " 没有新加的两条";
                    WriteTip("surgery_tool", name, text, why);
                    string r = why == null ? "对：有'[夜行]'一段和新加的两条，每行不超过 22 个字" : "不对：" + why;
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 手术工具提示框核对：" + r);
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
        private static void AddBandage159Steps()
        {
            _room = "bandage159";
            KeepAfterLeave = false;
            MCheck("b-setup", "摆装备：地面一卷基础绷带，重读带着的", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                GnSpawn("bandage_item", "b159");
                GnReread("bandage159");
                int n = GCount("bandage_item");

                GameItem vest = GameBridge.SpawnById(Abilities.FirstAidVestId);
                string tog = "", why = "背心没生成";
                if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                if (vest == null || !GearWindow.DevPut(GearWindow.FirstArmorSlot, vest, out why)) return "不对：背心穿不上：" + why;
                return (n == 1 ? "对" : "不对") + "：原版基础绷带 " + n + " 卷";
            }, 2.5f);
            MCheck("b-room", "拾荒客营地进潜行房", () =>
            {
                for (int k = 0; k < 5; k++)
                {
                    string r = PFindTrade();
                    if (!r.StartsWith("对")) return r;
                    RouteNode node = RunSession.DevRoute.Nodes.FirstOrDefault(n => n.Kind == RoomKind.Sneak && n.Layout != null);
                    if (node == null) continue;
                    if (!RunSession.DevEnterAny(node.Id)) return "不对：进不了 #" + node.Id;
                    BattleView.DevSettle();
                    return RunSession.Current != null ? "对：进了 #" + node.Id : "不对：进了却没有战斗";
                }
                return "不对：抽到的图里都没有潜行房";
            });
            MCheck("b-stack", "手里那一叠被并进一卷（unitCount 2，规则里记 1）：连着包扎两次都成", () =>
            {
                Battle b = RunSession.Current;
                Unit t = B159Down(b);
                if (t == null) return "不对：房里没人可放倒";
                GameItem it = GLastOf(ItemKind.BasicBandage);
                if (it == null) return "不对：找不到可双击的绷带";
                bool may = it.MayStack(it);
                it.SetUnitCount(2);
                string head = "原版 MayStack " + may + "，并叠后这件 " + it.unitCount + " 份、地面背包口袋共 " + GCount("bandage_item") + " 卷、规则里 " + b.Player.Items[(int)ItemKind.BasicBandage];
                if (!GStandBy(b, t)) return "不对：找不到站到他旁边的格子";
                string one = B159Rescue(b, t, it);
                bool first = t.Body == BodyState.Unconscious;
                t.Body = BodyState.Bleeding; t.States.Put(new BleedState(true, 0)); t.BleedOutLeft = 3; t.Rescued = false; b.Player.AP = 3;
                BattleView.DevRedraw();
                string two = B159Rescue(b, t, it);
                bool second = t.Body == BodyState.Unconscious;
                return GLine((first && second ? "对" : "不对") + "：" + head + "；第一次 " + one + "；第二次 " + two + "；之后原版绷带 " + GCount("bandage_item") + " 卷");
            });
            MCheck("b-medstack","急救背心格里三条叠成一格（看板 905）：双击那一叠连着包扎三次都成，每次扣一条", () =>
            {
                Battle b = RunSession.Current;
                Unit t = B159Down(b);
                if (t == null) return "不对：房里没人可放倒";
                foreach (GameItem old in new List<GameItem>(DevSpots.CarriedOwned()))
                    if (old != null && old.identifier == "bandage_item") { RunSession.DevCarried.Book.Leave(old, BookRules.DevGone); old.Destroy(); }
                b.Player.Items[(int)ItemKind.BasicBandage] = 0;
                GameItem vest = GearWindow.ItemIn(GearWindow.FirstArmorSlot);
                if (vest == null || !GearWindow.HasMedGrid(vest) || vest.contentWindow == null) return "不对：护甲格里不是急救背心";
                GameGridInventory grid = null;
                foreach (GameGridInventory g in GraphUtils.FindAllChildrenType<GameGridInventory>(vest.contentWindow)) { grid = g; break; }
                GameItem stack = GameBridge.SpawnById("bandage_item");
                GraphUtils.TryAcceptAll(grid, stack, -1);
                for (int i = 0; i < 2; i++) U8DropOn(stack, GameBridge.SpawnById("bandage_item"));
                if (stack.unitCount != 3 || stack.parentInventory != grid) return "不对：没叠成三条（" + stack.unitCount + "）";
                RunSession.DevLooseNow();
                var said = new List<string>();
                bool ok = b.Player.Items[(int)ItemKind.BasicBandage] == 3;
                said.Add("登记后规则里 " + b.Player.Items[(int)ItemKind.BasicBandage]);
                if (!GStandBy(b, t)) return "不对：找不到站到他旁边的格子";
                for (int n = 1; n <= 3; n++)
                {
                    t.Body = BodyState.Bleeding; t.States.Put(new BleedState(true, 0)); t.BleedOutLeft = 3; t.Rescued = false; b.Player.AP = 3;
                    BattleView.DevRedraw();
                    string r = B159Rescue(b, t, stack);
                    int left = stack.parentInventory == grid ? stack.unitCount : 0;
                    ok &= t.Body == BodyState.Unconscious && b.Player.Items[(int)ItemKind.BasicBandage] == 3 - n && left == 3 - n;
                    said.Add("第 " + n + " 次 " + r + "、格里剩 " + left);
                }
                return GLine((ok ? "对" : "不对") + "：" + string.Join("；", said.ToArray()));
            });
            MCheck("b-ontop", "走到流血的人那一格上：点那格出'包扎'、包得上", () =>
            {
                Battle b = RunSession.Current;
                Unit t = B159Down(b);
                if (t == null) return "不对：房里没人";
                GnSpawn("bandage_item", "b159b");
                return B159OnTop(b, t);
            });
            MCheck("b-cleanup", "收尾：清掉强制的情况", () => { TargetBoard.DevTonight.Clear(); return "对：已清掉"; });
        }


        private static Unit B159Down(Battle b)
        {
            Unit t = b == null ? null : b.Units.FirstOrDefault(u => !u.IsAlly && !u.Pest && u.Body != BodyState.Fled);
            if (t == null) return null;
            t.Down = true; t.Body = BodyState.Bleeding; t.States.Put(new BleedState(true, 0)); t.BleedOutLeft = 3; t.Rescued = false;
            return t;
        }

        private static string B159Rescue(Battle b, Unit t, GameItem it)
        {
            BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
            bool menu = BattleView.DevMenuOpen;
            bool picked = menu && BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_bandage"));
            int rule0 = b.Player.Items[(int)ItemKind.BasicBandage], count0 = GCount("bandage_item"), ap0 = b.Player.AP;
            if (picked) it.onActivateSlotItemFunc(it, null, null);
            BattleView.DevSettle();
            return "菜单 " + menu + "、按包扎 " + picked + "、行动点 " + ap0 + " → " + b.Player.AP + "、规则里 " + rule0 + " → " + b.Player.Items[(int)ItemKind.BasicBandage]
                   + "、原版 " + count0 + " → " + GCount("bandage_item") + "、他 " + t.Body + "、提示行「" + BattleView.DevHint + "」";
        }

        private static string B159OnTop(Battle b, Unit t)
        {

            RunSession.DevSyncShelfCarried("无人测试 159");
            GameItem it = GLastOf(ItemKind.BasicBandage);
            if (it == null) return "不对：找不到可双击的绷带";
            b.Player.Pos = t.Pos;
            b.Player.AP = 3;
            BattleView.DevRedraw();
            string r = B159Rescue(b, t, it);
            return GLine((t.Body == BodyState.Unconscious ? "对" : "不对") + "：站在他那一格上；" + r);
        }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static GameItem _hbHemo, _hbBasic;
        private static int _hbWound0 = -1, _hbWound1 = -1;

        private static string HbState(GameItem it)
        {
            if (it == null) return "没有";
            bool may = it.MayActivateSlotItem(), can = may && it.CanActivateSlotItem();
            return it.name + "（在库存里 " + (it.parentInventory != null) + "，属于玩家 " + GeneralHelper.IsItemOwned(it) + "，may " + may + "，can " + can
                + "，有双击回调 " + (it.onActivateSlotItemFunc != null) + "，份数 " + it.unitCount + "）";
        }

        private static string HbWound()
        {
            HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
            return h == null ? "读不到原版伤势" : "伤势 " + h.woundState + (h.isWoundStable ? "（已稳定）" : "（未稳定）") + (h.isWoundedFresh ? "（今晚新伤）" : "");
        }

        private static void AddHomeBandageSteps()
        {
            KeepAfterLeave = true;
            MCheck("hb-setup", "清空身上地面，背包里放一卷止血绷带、一卷基础绷带，重读带着的", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                _hbHemo = ModHelper.SpawnItem("hemostatic_bandage_item");
                _hbBasic = ModHelper.SpawnItem("bandage_item");
                if (_hbHemo == null || _hbBasic == null) return "不对：绷带生成不了";

                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null || e.afterhourPocketSlotInvLeft == null || e.afterhourPocketSlotInvRight == null) return "不对：找不到口袋格";
                e.afterhourPocketSlotInvLeft.TryAcceptAll(_hbHemo);
                e.afterhourPocketSlotInvRight.TryAcceptAll(_hbBasic);
                if (e.afterhourPocketSlotInvLeft.childItem != _hbHemo || e.afterhourPocketSlotInvRight.childItem != _hbBasic) return "不对：口袋放不进";
                GnReread("homeband");
                bool kit = RunSession.DevHas(ItemKind.SurgeryKit);
                bool ok = !kit && _hbHemo.onActivateSlotItemFunc != null && GeneralHelper.IsItemOwned(_hbHemo);
                return (ok ? "对" : "不对") + "：带着手术工具 " + kit + "（预期 False）；止血绷带 " + HbState(_hbHemo) + "；基础绷带 " + HbState(_hbBasic) + "；" + HbWound();
            });
            MCheck("hb-finish", "这一趟记一处轻伤一处重伤，撤出结算", () =>
            {
                NightRun.Rules.Loadout s = RunSession.DevState;
                if (s == null) return "不对：还没出门";
                HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                if (h == null) return "不对：读不到原版伤势";
                _hbWound0 = h.woundState;
                s.LightInjury = true; s.HeavyInjury = true;
                RunSession.DevFinish();
                if (RunSession.Active) return "不对：撤不出来";
                int want = _hbWound0 + RunSession.DevCfg.WoundLight + RunSession.DevCfg.WoundHeavy;
                string note = Loc.T("nightrun.run.sum_wound_bandage");
                bool hasNote = SummaryView.DevTexts.Contains(note);
                bool ok = h.woundState == want && !h.isWoundStable && !RunSession.DevKitKept && hasNote;
                return (ok ? "对" : "不对") + "：伤势 " + _hbWound0 + " → " + HbWound() + "（预期 " + want + "、未稳定）；手术工具算带回 " + RunSession.DevKitKept
                    + "；结算窗口有'" + note + "' " + hasNote;
            });
            _steps.Add(new Step
            {
                Slug = "hb-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (MapUIManager.Instance != null && MapUIManager.Instance.Current != null) RunSession.DevHomeDirect();
                    return true;
                }
            });
            MCheck("hb-use", "店里照原版双击的路用止血绷带：伤势 −1、伤口稳定、绷带用掉", () =>
            {
                bool away = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                if (away || RunSession.Active) return "不对：还没回到店里";
                HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                if (h == null) return "不对：读不到原版伤势";
                string before = HbState(_hbHemo) + "；" + HbWound();
                _hbWound1 = h.woundState;
                bool may = _hbHemo != null && _hbHemo.MayActivateSlotItem(), can = may && _hbHemo.CanActivateSlotItem();
                if (may && can) _hbHemo.ActivateSlotItem();
                bool gone = _hbHemo == null || _hbHemo.parentInventory == null;
                bool ok = may && can && h.woundState == _hbWound1 - 1 && h.isWoundStable && gone;
                return (ok ? "对" : "不对") + "：用之前 " + before + "；may " + may + " can " + can + "；用之后 " + HbWound() + "（预期 " + (_hbWound1 - 1) + "、已稳定），绷带用掉了 " + gone;
            });
            MCheck("hb-again", "伤口稳定后基础绷带照原版不让用", () =>
            {
                HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                bool may = _hbBasic != null && _hbBasic.MayActivateSlotItem(), can = may && _hbBasic.CanActivateSlotItem();
                bool ok = h != null && h.isWoundStable && !(may && can);
                return (ok ? "对" : "不对") + "：" + HbWound() + "；基础绷带 " + HbState(_hbBasic);
            });
            AddHomeImmuneSteps();
        }
    }
}


namespace NightRun
{









    internal static partial class DevInspect
    {
        private static GameItem _hiNeedle, _hiCarried;
        private static int _hiDays0;
        private static bool _hiHad;

        private static void HiSentinel(bool on)
        {
            var perks = PlayerStore.Instance.startingPerks;
            for (int i = perks.Count - 1; i >= 0; i--) if (perks[i] != null && perks[i].id == "sentinel") perks.RemoveAt(i);
            if (on) perks.Add(StartingPerkList.Sentinel());
        }


        private static GameItem HiNeedleInPocket()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            GameItem it = GameBridge.SpawnById(SiteLoot.ImmunivaxId, 1);
            if (e == null || it == null || e.afterhourPocketSlotInvLeft == null) return null;
            e.afterhourPocketSlotInvLeft.TryAcceptAll(it);
            return e.afterhourPocketSlotInvLeft.childItem == it ? it : null;
        }


        private static string HiUse(GameItem it, bool sick)
        {
            if (RunSession.Active) return "不对：还在夜行里";
            if (it == null || it.parentInventory == null) return "不对：针没了";
            HealthData h = PlayerStore.Instance.healthData;
            HiSentinel(sick);
            h.daysSinceSentinelInjection = 8;
            string note = RunSession.DevNote;
            bool hooked = GameBridge.IsHookedLive(it);
            bool may = it.MayActivateSlotItem(), can = may && it.CanActivateSlotItem();
            if (may && can) it.ActivateSlotItem();
            bool gone = it.parentInventory == null;
            bool quiet = RunSession.DevNote == note;
            bool ok = !hooked && quiet && (sick
                ? may && can && gone && h.daysSinceSentinelInjection == 0
                : !(may && can) && !gone && h.daysSinceSentinelInjection == 8);
            return (ok ? "对" : "不对") + "：综合征 " + sick + "，may " + may + " can " + can + "，针用掉了 " + gone + "，距上次注射天数 8 → " + h.daysSinceSentinelInjection
                + "，夜行接手 " + hooked + "，夜行提示没变 " + quiet;
        }

        private static void AddHomeImmuneSteps()
        {
            MCheck("hi-none", "店里没有哨兵综合征，双击一支真免疫宁：原版不让用", () =>
            {
                HealthData h = PlayerStore.Instance.healthData;
                _hiDays0 = h.daysSinceSentinelInjection;
                _hiHad = PlayerStore.Instance.startingPerks.ToArray().Any(p => p != null && p.id == "sentinel");
                if (_hbBasic != null && _hbBasic.parentInventory != null) _hbBasic.Destroy();
                if (EmporiumEntry.Instance.afterhourPocketSlotInvRight.childItem == _hbBasic) return "不对：口袋没腾出来";
                _hiNeedle = HiNeedleInPocket();
                return _hiNeedle == null ? "不对：免疫宁放不进口袋" : HiUse(_hiNeedle, false);
            });
            MCheck("hi-sick", "店里有哨兵综合征，同一支：原版打下去", () => HiUse(_hiNeedle, true));
            DrWait("hi-put", "口袋里放一支新的真免疫宁", () =>
            {
                _hiCarried = HiNeedleInPocket();
                return _hiCarried != null || Fail("免疫宁放不进口袋");
            }, 1f);
            DrGoOut("hi-out");
            MCheck("hi-carried", "出门后这一支接上了夜行的双击（不打）", () =>
            {
                bool ok = RunSession.Active && GameBridge.IsHookedLive(_hiCarried);
                return (ok ? "对" : "不对") + "：在夜行地点 " + RunSession.Active + "，这支接上了 " + GameBridge.IsHookedLive(_hiCarried);
            });
            DrWait("hi-finish", "这一趟直接撤出结算", () =>
            {
                RunSession.DevFinish();
                return !RunSession.Active || Fail("撤不出来");
            }, 2f);
            DrHome("hi-home");
            MCheck("hi-back", "带出门又带回来的那支，有综合征时双击：原版打下去", () =>
            {
                string r = HiUse(_hiCarried, true);
                HiSentinel(_hiHad);
                PlayerStore.Instance.healthData.daysSinceSentinelInjection = _hiDays0;
                return r;
            });
        }
    }
}


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static int _whDay = -1, _whWound = -1;
        private static bool _whStable;
        private static readonly List<string> _whNights = new List<string>();

        private static HealthData WhHealth() { return PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null; }

        private static string WhNow()
        {
            HealthData h = WhHealth();
            return h == null ? "读不到伤势" : "伤势 " + h.woundState + (h.isWoundStable ? "（已稳定）" : "（未稳定）") + (h.isWoundedFresh ? "（今晚新伤）" : "");
        }





        private static void AddWoundHealSteps(bool reload)
        {
            KeepAfterLeave = true;
            _whNights.Clear();
            if (reload)
            {

                SsAct("wh-skip", "目标板点'今晚不外出'回店", () => RunSession.DevSkipTonight() || Fail("目标板没开着"), 1.5f);
                SsAct("wh-skip-confirm", "原版确认框开着就点'离开'", () =>
                {
                    if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                    return true;
                }, 4f);
                SsCheck("wh-loaded", "读档后：上一组睡了一晚的伤势读回来了（大于 0、已稳定）", (j, s) =>
                {
                    HealthData h = WhHealth();
                    s.Add("第 " + SsDay() + " 天；" + WhNow());
                    j.Want(h != null && h.woundState > 0 && h.isWoundStable, "伤势大于 0、已稳定", WhNow());
                });
                AddWoundNights(1, 2, false);
                SsAct("wh-end", "收尾", () => { KeepAfterLeave = false; ProbeLog.Line("[伤势测试] 读档后两晚：" + string.Join(" ‖ ", _whNights.ToArray())); return true; }, 0.5f);
                return;
            }
            SsAct("wh-den", "目标板选贼窝出发", () => RunSession.DevGo(Sites.DenId) || Fail("贼窝出发不了"), 2f);
            SsAct("wh-room", "进第一间能打的房，放倒全部，丢下这间房；记成这一趟受了重伤、身上没有手术工具", () =>
            {
                bool inRoom = false;
                for (int id = 0; id < 12 && !inRoom; id++) inRoom = RunSession.DevEnterAny(id);
                if (!inRoom) return Fail("一间房都进不去");
                DevCmds.DownAll(false);
                RunSession.DevAbandonRoom();
                NightRun.Rules.Loadout s = RunSession.DevState;
                if (s == null) return Fail("没有这一趟的状态");
                s.HeavyInjury = true;
                s.LightInjury = true;

                ProbeLog.Line("[伤势测试] " + RunSession.DevLoadoutClearGround());
                ProbeLog.Line("[伤势测试] 出发前 " + WhNow());
                return true;
            }, 2f);
            SsAct("wh-finish", "撤离（开发结束这一趟）", () => { RunSession.DevFinish(); return true; }, 3f);
            SsAct("wh-back", "点'返回店铺'", () => { if (SummaryView.DevBack == null) return Fail("没有返回店铺"); SummaryView.DevBack(); return true; }, 1.5f);
            SsAct("wh-confirm", "原版确认框开着就点'离开'", () =>
            {
                if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                return true;
            }, 6f);
            SsCheck("wh-home", "回到店里，原版伤势记上了", (j, s) =>
            {
                HealthData h = WhHealth();
                s.Add("还在外面 " + RunSession.Active + "；" + WhNow());
                j.Want(!RunSession.Active, "回到店里", "还在夜行");
                j.Want(h != null && h.woundState > HealthData.SERIOUS_WOUND_THRESHOLD, "伤势大于 " + HealthData.SERIOUS_WOUND_THRESHOLD + "（重伤，出不了门）", WhNow());
            });
            AddWoundNights(1, 1, true);
            SsAct("wh-end", "收尾", () => { KeepAfterLeave = false; ProbeLog.Line("[伤势测试] 第一晚：" + string.Join(" ‖ ", _whNights.ToArray())); return true; }, 0.5f);
        }


        private static void AddWoundNights(int from, int count, bool stabilizeFirst)
        {
            for (int n = from; n < from + count; n++)
            {
                int night = n;
                bool stab = stabilizeFirst && n == from;
                SsAct("wh-sleep" + night, "第 " + night + " 晚：睡觉（原版床铺界面点'结束这一天'）" + (stab ? "，睡前先把伤口稳住（等于回店双击了绷带）" : ""), () =>
                {
                    HealthData h = WhHealth();
                    if (h == null) return Fail("读不到伤势");
                    if (stab) h.isWoundStable = true;
                    _whDay = SsDay();
                    _whWound = h.woundState;
                    _whStable = h.isWoundStable;
                    _ssLog.Clear();
                    SsHook(true);
                    ProbeLog.Line("[伤势测试] 第 " + night + " 晚睡前：第 " + _whDay + " 天，" + WhNow());
                    if (EndOfDayUIManager.Instance == null) return Fail("没有睡觉界面");
                    EndOfDayUIManager.Instance.OpenUI();
                    EndOfDayUIManager.Instance.OnEndDayButtonClick();
                    return true;
                }, 10f);
                SsCheck("wh-woke" + night, "第 " + night + " 晚睡醒：天数加 1，伤势照原版规矩变", (j, s) =>
                {
                    SsHook(false);
                    HealthData h = WhHealth();
                    int day = SsDay(), w = h != null ? h.woundState : -1;
                    string line = "第 " + _whDay + " → " + day + " 天；伤势 " + _whWound + (_whStable ? "（已稳定）" : "（未稳定）") + " → " + WhNow()
                        + "；睡觉那一段报错 " + _ssLog.Count + " 条" + (_ssLog.Count > 0 ? "：" + string.Join(" ｜ ", _ssLog.ToArray()) : "");
                    _whNights.Add(line);
                    s.Add(line);
                    j.Want(day == _whDay + 1, "天数加 1", _whDay + " → " + day);
                    if (_whStable) j.Want(w == Math.Max(0, _whWound - 4), "睡前已稳定：伤势 −4（不低于 0）", _whWound + " → " + w);
                    else j.Want(w == _whWound || w == _whWound + 1, "睡前未稳定：伤势不变或 +1", _whWound + " → " + w);
                    j.Want(_ssLog.Count == 0, "睡觉那一段没有报错", _ssLog.Count > 0 ? _ssLog[0] : "");
                });
            }
        }
    }
}
#endif
