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
                    return (missing.Count == 0 ? "对" : "不对") + "：1168 牌子没写出口名「" + string.Join("、", missing.ToArray()) + "」；图上的牌子 " + marks;
                }
            });


            PeekEnter(HcRoom, "飘字和敌人头顶");
            AddShowsFloatStep("sh-float", "地图中间一个穿板、带状态的敌人，头上飘一行'护甲 -4'", 4, 3, new Pos(3, 3));
            AddShowsFloatStep("sh-float-under", "你站在一个穿板敌人的正上方一格，他头上飘一行'护甲 -4'", 4, 3, new Pos(4, 2));
            AddShowsFloatStep("sh-float-top", "地图最上一行一个穿板的敌人，头上飘一行'护甲 -4'", 8, 0, new Pos(3, 3));
            AddShowsFloatStep("sh-float-top-under", "地图最上一行一个图标多的敌人，你站在他正下方一格，头上飘一行'护甲 -4'", 8, 0, new Pos(8, 1));
            AddShowsBurstStep();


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

                    if (d.Id != GunParts.VariableScopeId && !t.Contains(GunPanel.PartLine(d, cfg)))
                        missing.Add(d.Id);
                    string problem = TipProblem(t);

                    string tiers = Loc.T("nightrun.part.tip_tiers", BodyParts.TierNeed(cfg, 1), BodyParts.TierNeed(cfg, 2), BodyParts.TierNeed(cfg, 3));
                    if (problem != null && !problem.Contains(tiers)) bad.Add(d.Id + problem);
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
                    GameItem it = ShowsPart(id);
                    return it != null ? SkTip(it) : Fail(id + " 生成失败");
                },
                Check = check
            });
        }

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
