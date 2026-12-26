#if !NR_RELEASE
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddShowsSteps()
        {

            int from = _steps.Count;
            AddGate876Steps();
            _steps.RemoveRange(from + 1, _steps.Count - from - 1);
            _steps.Add(new Step
            {
                Slug = "sh-exits", Name = "上层区路线图，还没刷过卡：三个出口", Pause = 1.2f,
                Look = "三个出口牌子分别写出口甲、出口乙、出口丙；牌子不压线、不压房间卡片、不出框",
                Stage = () => { _room = "route"; return true; },
                Check = () =>
                {
                    string marks = RouteMap.DevMarkTexts();
                    var missing = new List<string>();
                    for (int j = 0; j < 3; j++) { string n = Loc.T("nightrun.gate." + j); if (!marks.Contains("[" + n + "]")) missing.Add(n); }

                    Route r = _gtRoute;
                    var mute = new List<string>();
                    int plain = 0;
                    for (int j = 0; j < r.Exits.Count; j++)
                    {
                        if (j == GateTrip.CaptainOf(r) || r.Exits[j].Blocked || r.Exits[j].FromEntry) continue;
                        plain++;
                        string n = Loc.T("nightrun.gate." + j), tip = RunSession.ExitTip(r, j) ?? "";
                        if (!tip.Contains(n)) mute.Add(n + "「" + tip.Replace("\n", " / ") + "」");
                    }
                    bool named = plain > 0 && mute.Count == 0;
                    return (missing.Count == 0 && named ? "对" : "不对") + "：1168 牌子没写出口名「" + string.Join("、", missing.ToArray()) + "」；"
                        + (named ? "" : "1194 普通出口悬停没写出口名（普通出口 " + plain + " 个）" + string.Join("、", mute.ToArray()) + "；") + "图上的牌子 " + marks;
                }
            });

            _steps.Add(new Step
            {
                Slug = "sh-exit-tip", Name = "指着普通撤离点出口甲的悬停", Pause = 0.8f,
                Look = "第一行是出口名，下面是扣多少那一句；框不压线、不出界",
                Stage = () => { RouteMap.DevShowTip(RunSession.ExitTip(_gtRoute, 0)); return true; }
            });


            PeekEnter(HcRoom, "飘字和敌人头顶");
            AddShowsFloatStep("sh-float", "地图中间一个穿板、带状态的敌人，头上飘一行'护甲 -4'", 4, 3, new Pos(3, 3));
            AddShowsFloatStep("sh-float-under", "你站在一个穿板敌人的正上方一格，他头上飘一行'护甲 -4'", 4, 3, new Pos(4, 2));
            AddShowsFloatStep("sh-float-top", "地图最上一行一个穿板的敌人，头上飘一行'护甲 -4'", 8, 0, new Pos(3, 3));
            AddShowsFloatStep("sh-float-top-under", "地图最上一行一个图标多的敌人，你站在他正下方一格，头上飘一行'护甲 -4'", 8, 0, new Pos(8, 1));
            AddShowsBurstStep();
            AddShowsFloatShieldStep();
            AddShowsFloatMixStep();
            AddShowsHeroBurstStep();


            _steps.Add(new Step
            {
                Slug = "sh-foetrap", Name = "地上有一个拾荒客扔下的捕鼠夹，指着它", Pause = 0.8f,
                Look = "那一格地上画着捕鼠夹（和你自己放的同一张图），指着有说明框：踏入停步、疼痛加多少",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevFloatClear();
                    var at = new Pos(8, 4);
                    foreach (Unit u in b.Units) if (u.Pos == at) return Fail(at + " 上站着人");
                    b.FoeTraps.Add(new Trap { Pos = at });
                    BattleView.DevRedraw();
                    BattleView.DevHover(at.X, at.Y);
                    return true;
                },
                Check = () =>
                {
                    var at = new Pos(8, 4);
                    bool drawn = BattleView.DevTrapDrawnAt(at);
                    string tip = BattleView.DevTrapInfo(at) ?? "";
                    bool ok = drawn && tip.Contains(Battle.FoeTrapPain.ToString());
                    return (ok ? "对" : "不对") + "：1092 敌人的夹子" + (drawn ? "画了" : "没画") + "；指着的说明「" + tip.Replace("\n", " / ") + "」";
                }
            });


            MCheck("sh-parts", "每一件有效果的改装件：提示框里有它装在枪上那一句；追风枪管还写射程", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：房间没了";
                BattleView.DevHover(0, 6);
                RulesConfig cfg = RunSession.Config;
                var missing = new List<string>();
                var bad = new List<string>();
                foreach (GunPartDef d in GunParts.All)
                {
                    GameItem it = ShowsPart(d.Id);
                    if (it == null) { bad.Add(d.Id + " 生成不了"); continue; }
                    string t = GameBridge.DevTooltipText(it);


                    if (d.Id != GunParts.VariableScopeId && System.Array.Exists(GunPanel.PartLine(d, cfg).Split('\n'), line => !t.Contains(line)))
                        missing.Add(d.Id);
                    string problem = TipProblem(t);
                    if (problem != null) bad.Add(d.Id + problem);
                }
                bool ok = missing.Count == 0 && bad.Count == 0;
                return (ok ? "对" : "不对") + "：1167 提示框缺装在枪上那一句的「" + string.Join(" ", missing.ToArray()) + "」；别的毛病「" + string.Join("；", bad.ToArray()) + "」";
            });
            AddShowsTipStep("sh-tip-capture", "目标捕获装置的提示框", "laser2", () =>
            {
                string want = Loc.T("nightrun.part.capture");
                string t = GameBridge.DevTooltipText(_prTipItem);
                return (t.Contains(want) ? "对" : "不对") + "：1167 目标捕获装置提示框要有「" + want + "」；" + Flat(t);
            });
            _steps.Add(new Step { Slug = "sh-tip-gap", Name = "收起提示框（不截图）", Shot = false, Pause = 1f, Stage = () => { F21TipOff(); return true; } });
            AddShowsTipStep("sh-tip-barrel", "追风枪管的提示框", "mh7_barrel_combo", () =>
            {
                string t = GameBridge.DevTooltipText(_prTipItem);
                int n = SignatureGuns.Part("mh7_barrel_combo").Range10;
                bool ok = t.Contains("射程 +" + n) || t.Contains("Range +" + n);
                return (ok ? "对" : "不对") + "：1133 追风枪管提示框没写射程 +" + n + "；" + Flat(t);
            });
            _steps.Add(new Step { Slug = "sh-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });
            AddShowsTextSteps();
        }


        private static void AddShowsTextSteps()
        {
            AddShowsTipStep("sh-tip-match", "比赛级枪管的提示框", "match_barrel", null);
            _steps.Add(new Step { Slug = "sh-tip-gap2", Name = "收起提示框（不截图）", Shot = false, Pause = 1f, Stage = () => { F21TipOff(); return true; } });
            AddShowsTipStep("sh-tip-plate", "重型护甲板的提示框", "nightrun.plate_heavy", null);
            _steps.Add(new Step
            {
                Slug = "sh-shot-card", Name = "退着打的小卡", Pause = 0.8f,
                Look = "'命中 -10'在同一行，'少走 1 格'在同一行",
                Stage = () =>
                {
                    F21TipOff();
                    Battle b = Cur();
                    if (!HcReady(b) || HcFind(b, 1) != null) return Fail("房间没了");
                    foreach (DeckDef d in b.Cfg.Decks) foreach (CardDef c in d.Cards) if (c.Kind == CardKind.MercBackShot) { BattleView.DevCardShot(_hc[0], c); return true; }
                    return Fail("卡表里没有退着打");
                }
            });
            _steps.Add(new Step
            {
                Slug = "sh-shot-boxes", Name = "一行的预览框，和两枪的飘字", Pause = 0.8f,
                Look = "框贴着字；'护甲 -2'和'未命中'上下错开",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!HcReady(b) || HcFind(b, 1) != null) return Fail("房间没了");
                    BattleView.DevTipClear();
                    BattleView.DevOneLineSlack(Loc.T("nightrun.battle.mp_ap_left", 2));
                    float gap, need;
                    BattleView.DevFloatTwo(_hc[0].Id, Loc.T("nightrun.battle.float_armor_hit", 2), Loc.T("nightrun.battle.float_miss"), 0.24f, out gap, out need);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "sh-shot-panel", Name = "改枪面板：装着追风枪管", Pause = 1.2f,
                Look = "'效果'里有射程 +2 那一行",
                Stage = () =>
                {
                    BattleView.DevFloatClear();
                    BattleView.DevRedraw();
                    GameItem gun = GameBridge.DevSpawnFound("handmade_pistol");
                    string why;
                    if (gun == null || gun.contentWindow == null || !GameBridge.DevFitMod(gun, "laser", out why)) return Fail("手枪或激光备不好");
                    foreach (GameItem child in gun.FindAllChildItems()) if (child != null && child.identifier == "laser") child.identifier = "mh7_barrel_combo";
                    _showsGun = gun;
                    gun.contentWindow.Show();
                    gun.contentWindow.ToFront();
                    GunPanel.DevScanNow();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "sh-shot-off", Name = "关掉改枪窗口（不截图）", Shot = false,
                Stage = () => { if (_showsGun != null) { _showsGun.contentWindow.Hide(); _showsGun.Destroy(); _showsGun = null; } GunPanel.DevScanNow(); return true; }
            });
            MCheck("sh-panel-range", "改枪面板：装着追风枪管的枪，'效果'里写射程", () =>
            {
                GameItem gun = GameBridge.DevSpawnFound("handmade_pistol");
                if (gun == null) return "不对：1193 手枪生成不了";
                string why;
                if (!GameBridge.DevFitMod(gun, "laser", out why)) return "不对：1193 激光装不上 " + why;
                foreach (GameItem child in gun.FindAllChildItems()) if (child != null && child.identifier == "laser") child.identifier = "mh7_barrel_combo";
                GunPanel.Info info = GunPanel.Build(gun, null);
                string all = info == null ? "" : string.Join(" / ", info.Details.ToArray());
                gun.Destroy();
                string want = Loc.T("nightrun.part.range10", SignatureGuns.Part("mh7_barrel_combo").Range10);
                return (all.Contains(want) ? "对" : "不对") + "：1193 改枪面板没写追风枪管的「" + want + "」；" + Flat(all);
            });
            MCheck("sh-card-wrap", "意图小卡：'命中 -10'、'少走 1 格'不从中间折开", () =>
            {
                Battle b = Cur();
                if (!HcReady(b)) return "不对：房间没了";
                string bad = HcFind(b, 1); if (bad != null) return "不对：" + bad;
                Unit u = _hc[0];
                CardDef back = null;
                foreach (DeckDef d in b.Cfg.Decks) foreach (CardDef c in d.Cards) if (back == null && c.Kind == CardKind.MercBackShot) back = c;
                if (back == null) return "不对：1213 卡表里没有退着打";
                string nums = BattleView.CardNumbers(u, back);
                string word = Loc.T("nightrun.card.hit", "").Trim();
                var split = new List<string>();
                string line = BattleView.DevBadLine(nums, word.Length > 0, 90f, 260f, s => s.EndsWith(word));
                if (line != null) split.Add("数字行「" + line + "」");
                if (Loc.T("nightrun.card.head_next") == "下回合")
                {
                    line = BattleView.DevBadLine(Loc.T("nightrun.card.fx_hobble", 1), true, 150f, 260f, s => s.StartsWith("格"));
                    if (line != null) split.Add("效果句「" + line + "」");
                }
                return (split.Count == 0 ? "对" : "不对") + "：1213 意图卡数和单位分在两行 " + string.Join("、", split.ToArray()) + "；" + Flat(nums);
            });
            MCheck("sh-words", "结算红字末行、护甲板说明、英文放回提示和戒备值", () =>
            {
                bool zh = Loc.T("nightrun.card.head_next") == "下回合";
                var bad = new List<string>();
                if (zh)
                {
                    string last = BattleView.DevLastLine(Loc.T("nightrun.rep.sum_locked"), 436f);
                    if (last.Length <= 2) bad.Add("结算红字末行只有「" + last + "」");
                    foreach (string k in new[] { "light", "standard", "special", "heavy" })
                        if (Loc.T("nightrun.item.plate_" + k + "_desc").StartsWith("X ")) bad.Add("护甲板说明 " + k + " 以 X 加空格开头，原版提示框在 X 后面折行");
                }
                if (Loc.T("nightrun.home.origin", "A", "B").Contains("it was")) bad.Add("英文放回提示写单数 it was");
                string tall = BattleView.DevTallRow(Loc.T("nightrun.board.row_alert"), 344f,
                    Loc.TN("nightrun.board.alert_adds_decay", 2, 3, 30, 2), Loc.T("nightrun.board.alert_adds", 3, 30), Loc.TN("nightrun.board.alert_decay", 2, 3, 30, 2));
                if (tall != null) bad.Add("戒备值折行「" + tall + "」");
                return (bad.Count == 0 ? "对" : "不对") + "：1070 字 " + string.Join("；", bad.ToArray());
            });
            MCheck("sh-locked-words", "结算戒备锁那句是定下的原句；英文戒备行写清几天后降一档", () =>
            {
                var bad = new List<string>();
                if (Loc.T("nightrun.card.head_next") == "下回合")
                {
                    string shown = Loc.T("nightrun.rep.sum_locked").Replace("<nobr>", "").Replace("</nobr>", "");
                    if (shown != "没有人知道是你干的，但这里人人自危：戒备升至最高，数日内不会回落。") bad.Add("结算红字不是定下的原句：" + shown);
                }
                else
                {
                    foreach (int days in new[] { 1, 3 })
                        foreach (string s in new[] { Loc.TN("nightrun.board.alert_adds_decay", days, 2, 30, days), Loc.TN("nightrun.board.alert_decay", days, 2, 30, days) })
                            if (!s.Contains("-1 Lv in " + days)) bad.Add("英文戒备行没写降一档：" + s);
                    string plain = Loc.T("nightrun.board.alert_plain", 2, 30);
                    if (!plain.StartsWith("Lv ")) bad.Add("英文戒备行写法不一：" + plain);
                }
                return (bad.Count == 0 ? "对" : "不对") + "：1236 字 " + string.Join("；", bad.ToArray());
            });
            MCheck("sh-boxes", "'下回合'不比底板宽；只有一行的落点预览框贴着字", () =>
            {
                if (!HcReady(Cur())) return "不对：房间没了";
                var bad = new List<string>();
                float over = BattleView.DevNumShort(Loc.T("nightrun.card.head_next"), 17f);
                if (over > 0.5f) bad.Add("头顶「下回合」比算的宽出 " + over.ToString("0.#"));
                float slack = BattleView.DevOneLineSlack(Loc.T("nightrun.battle.mp_ap_left", 2));
                if (slack > 40f) bad.Add("一行的预览框比字宽出 " + slack.ToString("0"));
                return (bad.Count == 0 ? "对" : "不对") + "：1070 框 " + string.Join("；", bad.ToArray());
            });
            MCheck("sh-float-two", "两枪单发落在同一个人身上：两行飘字不叠", () =>
            {
                Battle b = Cur();
                if (!HcReady(b)) return "不对：房间没了";
                string bad = HcFind(b, 1); if (bad != null) return "不对：" + bad;
                var close = new List<string>();

                foreach (float risen in new[] { 0f, 0.24f, 0.40f })
                {
                    float gap, need;
                    BattleView.DevFloatTwo(_hc[0].Id, Loc.T("nightrun.battle.float_armor_hit", 2), Loc.T("nightrun.battle.float_miss"), risen, out gap, out need);
                    if (gap < need) close.Add("第一行升了 " + risen + " 格时上下差 " + gap.ToString("0") + "，要 " + need.ToString("0"));
                }
                return (close.Count == 0 ? "对" : "不对") + "：1070 两枪的飘字叠在一起 " + string.Join("；", close.ToArray());
            });

            _steps.Add(new Step
            {
                Slug = "sh-alert-board", Name = "目标板选第一个地点（戒备 2 档、今天刚去过）", Pause = 0.8f, NoOverlay = true,
                Look = "戒备一行：档数、敌人、战利品、几天后降一档，一行放得下、不出框",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    TargetBoard.DevTonight.Clear();
                    TargetBoard.DevTonight[Sites.All[0].Id] = TonightKind.None;
                    ChSetAlert(Sites.All[0].Id, 2);
                    return RunSession.DevBoardSelect(Sites.All[0].Id) || Fail("选不了第一个地点");
                },
                Check = () => { bool fits = TargetBoard.DevFits; ChSetAlert(Sites.All[0].Id, 0); return (fits ? "对" : "不对") + "：1236 目标板装得下 " + fits; }
            });
        }


        private static void AddShowsHeroBurstStep()
        {
            FloatWatch watch = null;
            _steps.Add(new Step
            {
                Slug = "sh-hero-burst", Name = "拿冲锋枪朝头顶有图标的敌人打一串", Pause = 1.6f,
                Look = "'未命中'、'-N'、'压制'几行都看得清，没有两行叠在一起",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!HcReady(b)) return Fail("房间没了");
                    string bad = HcFind(b, 7); if (bad != null) return Fail(bad);
                    Unit who = _hc[0];
                    who.MaxHp = 900;
                    HcFoe(b, who, new Pos(8, 3), CardKind.Slash, false, 900, true, 60, 4, true);
                    Teleport(b, new Pos(4, 3));
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    HeldItem held = b.Player.Hands[1];
                    held.Loaded = held.Weapon.Magazine;
                    held.Jammed = false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    BattleView.DevFloatClear();
                    watch = new GameObject("nightrun_float_watch").AddComponent<FloatWatch>();
                    return Shoot(b, who);
                },
                Check = () =>
                {
                    if (watch == null) return "不对：没量着飘字";
                    float most = watch.Most; string pair = watch.Pair; int pairs = watch.Pairs;
                    UnityEngine.Object.Destroy(watch.gameObject);
                    if (pairs == 0) return "不对：没有两行字同时在飘，没量着";
                    return most < 0.2f ? "对：同时在飘的两行最多叠 " + (most * 100f).ToString("0") + "%" : "不对：1296 连发几行飘字叠在一起 " + (most * 100f).ToString("0") + "%：" + pair;
                }
            });
        }


        private static void AddShowsFloatShieldStep()
        {
            FloatWatch watch = null;
            var at = new List<Vector2>();
            _steps.Add(new Step
            {
                Slug = "sh-float-shield", Name = "挡枪的敌人身边连冒五行'护甲 -N'，隔一格站着别人", Pause = 0.3f,
                Look = "五行都贴着中间那个人，看得清、不叠，没飘到两边的人头上",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!HcReady(b)) return Fail("房间没了");
                    string bad = HcFind(b, 7); if (bad != null) return Fail(bad);
                    BattleView.DevFloatClear();
                    for (int i = 0; i < 7; i++) { HcClear(_hc[i]); _hc[i].Pos = new Pos(13, i); }
                    Unit who = _hc[0];
                    HcFoe(b, who, new Pos(8, 3), CardKind.Slash, false, 45, true, 60, 4, true);
                    HcFoe(b, _hc[1], new Pos(10, 3), CardKind.Slash, false, 45, false, 0, 0, false);
                    Teleport(b, new Pos(6, 3));
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    watch = new GameObject("nightrun_float_watch").AddComponent<FloatWatch>();
                    at.Clear();
                    at.AddRange(BattleView.DevFloatShield(who.Id, 1, Loc.T("nightrun.battle.float_armor_hit", 1), Loc.T("nightrun.battle.float_armor_hit", 2),
                        Loc.T("nightrun.battle.float_armor_hit", 3), Loc.T("nightrun.battle.float_armor_hit", 4), Loc.T("nightrun.battle.float_armor_hit", 5)));
                    return true;
                },
                Check = () =>
                {
                    if (watch == null) return "不对：没量着飘字";
                    float most = watch.Most; string pair = watch.Pair;
                    UnityEngine.Object.Destroy(watch.gameObject);
                    Battle b = Cur();
                    Vector2 own = BattleView.DevCellMid(_hc[0].Pos);
                    float cell = BattleView.DevCell;
                    var off = new List<string>();
                    for (int i = 0; i < at.Count; i++)
                    {
                        float mine = Vector2.Distance(at[i], own), side = Mathf.Abs(at[i].x - own.x) / cell;
                        bool theirs = side > 0.9f;
                        foreach (Unit u in b.Units) if (u != _hc[0] && !u.Down && Vector2.Distance(at[i], BattleView.DevCellMid(u.Pos)) <= mine) theirs = true;
                        if (theirs) off.Add("第 " + (i + 1) + " 行横着离他 " + side.ToString("0.00") + " 格");
                    }
                    bool ok = at.Count == 5 && off.Count == 0 && most < 0.2f;
                    return (ok ? "对" : "不对") + "：1297 挡枪五行飘到别人那边的「" + string.Join("、", off.ToArray()) + "」；最多叠 " + (most * 100f).ToString("0") + "% " + pair;
                }
            });
        }


        private static void AddShowsFloatMixStep()
        {
            FloatWatch watch = null;
            _steps.Add(new Step
            {
                Slug = "sh-float-mix", Name = "最上一行的敌人头上同时冒'压制''呼救''示警''流血'", Pause = 0.3f,
                Look = "四个字都看得清，没有两个叠在一起，没出地图",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!HcReady(b)) return Fail("房间没了");
                    string bad = HcFind(b, 7); if (bad != null) return Fail(bad);
                    BattleView.DevFloatClear();
                    for (int i = 0; i < 7; i++) { HcClear(_hc[i]); _hc[i].Pos = new Pos(13, i); }
                    Unit who = _hc[0];
                    HcFoe(b, who, new Pos(8, 0), CardKind.Slash, true, 45, true, 60, 4, true);
                    Teleport(b, new Pos(8, 1));
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    Floater.DevOverlapReset();
                    watch = new GameObject("nightrun_float_watch").AddComponent<FloatWatch>();
                    BattleView.DevFloatMix(who.Id, Loc.T("nightrun.skill.float_suppressed"),
                        Loc.T("nightrun.battle.float_shout"), Loc.T("nightrun.battle.float_warn"), Loc.T("nightrun.battle.float_bleed"));
                    return true;
                },
                Check = () =>
                {
                    if (watch == null) return "不对：没量着飘字";
                    float most = watch.Most; string pair = watch.Pair; int pairs = watch.Pairs;
                    UnityEngine.Object.Destroy(watch.gameObject);
                    if (pairs == 0) return "不对：没有两个字同时在飘，没量着";
                    bool ok = most < 0.2f && Floater.DevOut <= 1f;
                    return (ok ? "对" : "不对") + "：1297 同一个人头上几个字最多叠 " + (most * 100f).ToString("0") + "% " + pair + "；出地图 " + Floater.DevOut.ToString("0.0");
                }
            });
        }


        private sealed class FloatWatch : MonoBehaviour
        {

            private const float Seen = 0.6f, GlyphH = 0.75f;
            private readonly Dictionary<int, float> _born = new Dictionary<int, float>();
            private float _now;
            internal float Most;
            internal string Pair = "";
            internal int Pairs;

            private void LateUpdate()
            {
                _now += Time.unscaledDeltaTime * BattleView.Speed;
                var texts = new List<TextMeshProUGUI>();
                var boxes = new List<Rect>();
                foreach (Floater f in FindObjectsOfType<Floater>())
                {
                    float born;
                    int id = f.GetInstanceID();
                    if (!_born.TryGetValue(id, out born)) _born[id] = born = _now;
                    if (_now - born > Seen) continue;
                    TextMeshProUGUI t = f.GetComponent<TextMeshProUGUI>();
                    RectTransform r = t.rectTransform;
                    Vector2 size = t.GetPreferredValues(t.text, r.rect.width, 0f);
                    float w = Mathf.Min(size.x, r.rect.width), h = size.y * GlyphH;
                    Vector2 mid = r.anchoredPosition + r.rect.center;
                    for (int i = 0; i < boxes.Count; i++)
                    {
                        if (texts[i].transform.parent != t.transform.parent) continue;
                        Pairs++;
                        float wide = (w + boxes[i].width) / 2f - Mathf.Abs(mid.x - boxes[i].center.x);
                        float tall = ((h + boxes[i].height) / 2f - Mathf.Abs(mid.y - boxes[i].center.y)) / Mathf.Min(h, boxes[i].height);
                        if (wide <= 2f || tall <= Most) continue;
                        Most = tall;
                        Pair = t.text + "／" + texts[i].text;
                    }
                    texts.Add(t);
                    boxes.Add(new Rect(mid.x - w / 2f, mid.y - h / 2f, w, h));
                }
            }
        }


        private static void AddShowsBurstStep()
        {
            var drawn = new List<Rect>();
            Unit who = null;
            _steps.Add(new Step
            {
                Slug = "sh-float-burst", Name = "你在最上一行敌人正下方一格，他身上连飘'护甲 -4''-12'两行", Pause = 0.8f,
                Look = "两行都看得清、不叠，没落到你身上",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!HcReady(b)) return Fail("房间没了");
                    string bad = HcFind(b, 7); if (bad != null) return Fail(bad);
                    BattleView.DevFloatClear();
                    for (int i = 0; i < 7; i++) { HcClear(_hc[i]); _hc[i].Pos = new Pos(13, i); }
                    who = _hc[0];
                    HcFoe(b, who, new Pos(8, 0), CardKind.Slash, true, 45, true, 60, 4, true);
                    Teleport(b, new Pos(8, 1));
                    BattleView.DevRedraw();
                    drawn.Clear();
                    drawn.AddRange(BattleView.DevFloatBurst(who.Id, Loc.T("nightrun.battle.float_armor_hit", 4), "-12"));
                    return true;
                },
                Check = () =>
                {
                    var hit = new List<string>();
                    for (int i = 0; i < drawn.Count; i++)
                    {
                        if (drawn[i].yMax > BattleView.DevCellBottom(who.Pos) + 1f) hit.Add("第 " + (i + 1) + " 行掉到下面那一格");
                        for (int k = i + 1; k < drawn.Count; k++) if (Mathf.Abs(drawn[i].center.y - drawn[k].center.y) < drawn[i].height * 0.6f && Mathf.Abs(drawn[i].center.x - drawn[k].center.x) < (drawn[i].width + drawn[k].width) / 2f) hit.Add("两行叠在一起");
                        foreach (KeyValuePair<string, Rect> kv in BattleView.DevHeadRows(RunSession.Current.Player))
                            if (drawn[i].Overlaps(kv.Value)) hit.Add("第 " + (i + 1) + " 行压着你的" + kv.Key);
                    }
                    return (drawn.Count == 2 && hit.Count == 0 ? "对" : "不对") + "：1155 飘字压着「" + string.Join("、", hit.ToArray()) + "」（连发）";
                }
            });
        }


        private static GameItem ShowsPart(string id)
        {
            GameItem it = GameBridge.DevSpawnFound(id);
            if (it != null) return it;
            it = GameBridge.DevSpawnFound("laser");
            if (it != null) it.identifier = id;
            return it;
        }

        private static void AddShowsTipStep(string slug, string name, string id, System.Func<string> check)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Pause = 1f,
                Look = "'[夜行]'那一段写全了它装在枪上的本事；每行不折、字不出框",
                Stage = () =>
                {
                    F21TipOff();
                    BattleView.DevTipClear();
                    GameItem it = ShowsPart(id);
                    return it != null ? SkTip(it) : Fail(id + " 生成失败");
                },
                Check = check
            });
        }

        private static GameItem _showsGun;

        private static void AddShowsFloatStep(string slug, string name, int x, int y, Pos you)
        {
            Rect drawn = default(Rect);
            Unit who = null;
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Pause = 0.8f,
                Look = "'护甲 -4'整行看得清，不压护甲条、血条、意图图标，也没飘出地图",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!HcReady(b)) return Fail("房间没了");
                    string bad = HcFind(b, 7); if (bad != null) return Fail(bad);
                    BattleView.DevFloatClear();
                    for (int i = 0; i < 7; i++) { HcClear(_hc[i]); _hc[i].Pos = new Pos(13, i); }
                    who = _hc[0];
                    HcFoe(b, who, new Pos(x, y), CardKind.Slash, true, 45, true, 60, 4, true);
                    Teleport(b, you);
                    BattleView.DevRedraw();
                    drawn = BattleView.DevFloatOn(who.Id, Loc.T("nightrun.battle.float_armor_hit", 4));
                    return true;
                },
                Check = () =>
                {
                    var hit = new List<string>();
                    foreach (KeyValuePair<string, Rect> kv in BattleView.DevHeadRows(who))
                        if (drawn.xMin < kv.Value.xMax - 1f && drawn.xMax > kv.Value.xMin + 1f && drawn.yMin < kv.Value.yMax - 1f && drawn.yMax > kv.Value.yMin + 1f)
                            hit.Add(kv.Key);
                    foreach (KeyValuePair<string, Rect> kv in BattleView.DevHeadRows(RunSession.Current.Player))
                        if (drawn.xMin < kv.Value.xMax - 1f && drawn.xMax > kv.Value.xMin + 1f && drawn.yMin < kv.Value.yMax - 1f && drawn.yMax > kv.Value.yMin + 1f)
                            hit.Add("你的" + kv.Key);

                    float stackTop = float.MaxValue;
                    foreach (KeyValuePair<string, Rect> kv in BattleView.DevHeadRows(who)) stackTop = Mathf.Min(stackTop, kv.Value.yMin);
                    if (drawn.yMax < stackTop - BattleView.DevCell * 0.5f) hit.Add("离挨打的人太远");
                    if (drawn.yMax > BattleView.DevCellBottom(who.Pos) + 1f) hit.Add("掉到下面那一格");
                    bool outTop = drawn.yMin < BattleView.DevMapTop;
                    return (hit.Count == 0 && !outTop ? "对" : "不对") + "：1155 飘字压着「" + string.Join("、", hit.ToArray()) + "」" + (outTop ? "，出了地图上沿" : "") + "；字框 " + drawn;
                }
            });
        }
    }
}
#endif
