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

        private static bool Hollow(string id, GameItem item)
        {
            if (GameBridge.CanMake(id) && !string.IsNullOrEmpty(item.name)) return false;
            ProbeLog.Line("[平衡] " + id + " 是空物品：名字 '" + item.name + "'，游戏里有没有这件 " + GameBridge.CanMake(id));
            ProbeLog.Try("销毁空物品 " + id, () => GraphUtils.DestroyIfUnplaced(item, "nightrun.dev"));
            return true;
        }


        private static IEnumerable<KeyValuePair<string, int>> Opened(IList<KeyValuePair<string, int>> tier)
        {
            foreach (KeyValuePair<string, int> e in tier)
            {
                string[] g;
                if (!SiteLoot.Groups.TryGetValue(e.Key, out g)) { yield return e; continue; }
                foreach (string id in new HashSet<string>(g)) yield return new KeyValuePair<string, int>(id, e.Value);
            }
        }

        private static void AddBalanceSteps()
        {
            _steps.Add(new Step
            {
                Slug = "bal-items", Name = "三张地点掉落表的物品逐件生成（不截图）", Shot = false,
                Stage = () =>
                {
                    int ok = 0, bad = 0;
                    var missing = new List<string>();
                    foreach (var kv in SiteLoot.Tables)
                        for (int k = 0; k < 5; k++)
                            foreach (var e in Opened(k < 4 ? kv.Value.Tier((LootTier)k) : kv.Value.Junk))
                            {
                                GameItem item = null;
                                ProbeLog.Try("生成 " + e.Key, () => item = GameBridge.SpawnById(e.Key));
                                if (item == null || Hollow(e.Key, item)) { bad++; missing.Add(kv.Key + ":" + e.Key); ProbeLog.Line("[平衡] " + kv.Key + " 档" + k + " " + e.Key + " 生成不了"); continue; }
                                ok++;
                                string line = "[平衡] " + kv.Key + " 档" + k + " " + e.Key + "（" + item.name + "）基础价 " + item.GetBaseValue() + " 单价 " + item.unitValue + " 份数 " + item.unitCount;
                                ProbeLog.Line(line);
                                if (e.Key.StartsWith("loot_crate_") || e.Key == "scratcher") _index.AppendLine("    " + line);
                                GameItem it = item;
                                ProbeLog.Try("销毁 " + e.Key, () => GraphUtils.DestroyIfUnplaced(it, "nightrun.dev"));
                            }

                    foreach (string id in LootGone.Names().FindAll(LootGone.Has))
                    {
                        var at = Sites.Own.Where(s => s.Loot.Table != null).Select(s => s.Loot.Table).Concat(SiteLoot.ThemedTables.Values).Where(t => t.Lists(id)).Select(t => t.Id).ToList();
                        at.AddRange(SiteLoot.Groups.Where(g => g.Value.Contains(id)).Select(g => g.Key));
                        if (at.Count > 0) { bad++; missing.Add(string.Join("、", at.ToArray()) + ":" + id + "（游戏里没有）"); }
                    }

                    foreach (string bp in new[] { ScavHelper.BACKPACK_FIND_SATCHEL, ScavHelper.BACKPACK_FIND_KIDS })
                    {
                        GameItem item = null;
                        ProbeLog.Try("生成 " + bp, () => item = GameBridge.DevSpawnLoose(bp));
                        if (item == null || Hollow(bp, item)) { bad++; missing.Add("背包:" + bp); continue; }
                        ok++;
                        ProbeLog.Line("[平衡] 背包 " + bp + "（" + item.name + "）基础价 " + item.GetBaseValue());
                        GameItem it2 = item;
                        ProbeLog.Try("销毁 " + bp, () => GraphUtils.DestroyIfUnplaced(it2, "nightrun.dev"));
                    }
                    ProbeLog.Line("[平衡] 原版问垃圾场现在该出哪只背包（GetEligibleBackpackFind）：" + (GameBridge.EligibleBackpackFind() ?? "不出"));


                    foreach (string site in new[] { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId })
                        foreach (string mod in BoxLoot.BossGunMods(site))
                        {
                            GameItem item = null;
                            ProbeLog.Try("生成 " + mod, () => item = GameBridge.DevSpawnLoose(mod));
                            if (item == null || Hollow(mod, item)) { bad++; missing.Add("配件:" + mod); ProbeLog.Line("[平衡] 难关房配件 " + mod + " 生成不了"); continue; }
                            long baseValue = item.GetBaseValue();
                            string name = item.name;
                            GameItem it3 = item;
                            ProbeLog.Try("销毁 " + mod, () => GraphUtils.DestroyIfUnplaced(it3, "nightrun.dev"));
                            string gunId = mod.StartsWith("mag_10mm") ? "glock_receiver" : "handmade_pistol";
                            GameItem gun = null;
                            ProbeLog.Try("生成 " + gunId, () => gun = GameBridge.DevSpawnLoose(gunId));
                            string why = "枪生成不了";
                            bool fit = false;
                            if (gun != null) { GameItem g = gun; ProbeLog.Try("装 " + mod, () => fit = GameBridge.DevFitMod(g, mod, out why)); }
                            if (gun != null) { GameItem g2 = gun; ProbeLog.Try("销毁 " + gunId, () => GraphUtils.DestroyIfUnplaced(g2, "nightrun.dev")); }
                            bool priceOk = baseValue == SiteLoot.Price(mod);
                            if (fit && priceOk) ok++; else { bad++; missing.Add("配件:" + mod + (priceOk ? "" : " 价 " + baseValue + "≠" + SiteLoot.Price(mod)) + (fit ? "" : " 装不上 " + gunId + "（" + why + "）")); }
                            string line = "[平衡] 难关房配件 " + site + " " + mod + "（" + name + "）基础价 " + baseValue + "，装到 " + gunId + (fit ? " 装上了" : " 装不上：" + why);
                            ProbeLog.Line(line);
                            _index.AppendLine("    " + line);
                        }
                    string r = (bad == 0 ? "对" : "不对") + "：生成了 " + ok + " 件，生成不了 " + bad + " 件" + (bad > 0 ? "（" + string.Join("、", missing.ToArray()) + "）" : "");
                    _index.AppendLine("—— 地点掉落表逐件生成（不截图）——");
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 掉落表逐件生成核对：" + r);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "bal-mags", Name = "出发装弹匣：手上的枪从弹药里装一匣、扣装进去的发数，没有就空着；不在手上的枪空着（不截图）", Shot = false,
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    var before = new Dictionary<int, int>(s.Ammo);
                    List<HandOption> guns = RunSession.DevGuns();
                    int used = RunSession.DevLoadMagazines();
                    Carried cc = RunSession.DevCarriedNow;
                    int full = 0, empty = 0, spent = 0, offFull = 0, off = 0, loaded = 0, rounds = 0;
                    foreach (HandOption o in guns)
                    {
                        if (o.Held == null || o.Held.Weapon == null || o.Held.Weapon.Cell) continue;
                        int at = cc != null ? cc.OptionOf(o.Item) : -1;
                        bool inHand = cc != null && at >= 0 && (at == cc.Left || at == cc.Right);
                        if (!inHand) { off++; if (o.Held.Loaded != 0) offFull++; continue; }
                        if (o.Held.Loaded > 0) { loaded++; rounds += o.Held.Loaded; }
                        if (o.Held.Loaded == o.Held.Weapon.Magazine) full++; else if (o.Held.Loaded == 0) empty++;
                    }
                    foreach (var kv in before) { int left; s.Ammo.TryGetValue(kv.Key, out left); spent += kv.Value - left; }

                    bool ok = used >= 0 && used == loaded && spent == rounds && offFull == 0;
                    string r = (ok ? "对" : "不对") + "：手上的枪装了 " + loaded + " 把（其中满的 " + full + " 把）、空着 " + empty + " 把；不在手上的 " + off + " 把，其中装了子弹的 " + offFull + " 把（预期 0）；"
                        + "装弹匣 " + used + " 把，装进去 " + rounds + " 发，规则里的备弹少了 " + spent + " 发";
                    _index.AppendLine("—— 出发装弹匣（不截图）——");
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 装弹匣核对：" + r);
                    return true;
                }
            });



            ExpEnter("den-clear-1", "疼到剧痛、疼到 100：哪一回合跑，记录写什么");
            _steps.Add(new Step
            {
                Slug = "bal-pain-severe", Name = "贼窝清场 1：一个小偷的痛比剧痛门槛少 1，你用 .22 打他一枪（必中）到剧痛，结束回合一次",
                Look = "开枪后他还站着；结束回合后战斗记录里有'小偷N丢下物品投降。'或'……逃走。'，他还在地图上（投降举手，逃走亮'逃跑'）；记录里没有'小偷N疼痛过度'",
                LogTail = 6,
                Stage = () => PainStage(false),
                Check = () =>
                {
                    Unit u = _painU;
                    if (u == null) return "不对：人没摆上";
                    bool gone = _painGoneLog1;
                    bool skip = _painSkipLog1;
                    RulesConfig c = RunSession.DevCfg;
                    bool ok = _painAfterShot >= c.PainSevereFrom && _painAfterShot < c.PainMax && !_painFledOnShot
                        && (_painBody1 == BodyState.Fled || u.Panicked) && gone && !skip;
                    return (ok ? "对" : "不对") + "：" + Nm(u) + " 开枪前痛 " + _painBefore + "、开枪后 " + _painAfterShot + "（预期 " + c.PainSevereFrom + "–" + (c.PainMax - 1) + "）"
                        + "，开枪后当场跑了 " + _painFledOnShot + "（预期 False）；结束回合一次后 " + _painBody1 + "、在跑 " + u.Panicked + "（预期投降或在跑）；记录有'" + Nm(u) + "丢下物品' " + gone + "、有'疼痛过度' " + skip + "（预期 False）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "bal-pain-max", Name = "贼窝清场 1：另一个小偷的痛比上限少 1，你用 .22 打他一枪（必中）到上限 100，结束回合两次",
                Look = "第一次结束回合后他还在地图上，记录写'小偷N疼痛过度，本回合无法行动。'，痛降到 70；第二次结束回合后记录写'小偷N丢下物品投降。'或'……逃走。'",
                LogTail = 8,
                Stage = () => PainStage(true),
                Check = () =>
                {
                    Unit u = _painU;
                    if (u == null) return "不对：人没摆上";
                    RulesConfig c = RunSession.DevCfg;
                    bool ok = _painAfterShot >= c.PainMax && !_painFledOnShot
                        && _painBody1 != BodyState.Fled && _painLeft1 == c.PainMax - c.PainOverflowRelief && _painSkipLog1
                        && !_painGoneLog1 && (_painBody2 == BodyState.Fled || u.Panicked) && _painGoneLog2;
                    return (ok ? "对" : "不对") + "：" + Nm(u) + " 开枪后痛 " + _painAfterShot + "（预期 " + c.PainMax + "），开枪后当场跑了 " + _painFledOnShot
                        + "；第一次结束回合后 " + _painBody1 + "（预期不是 Fled）、痛 " + _painLeft1 + "（预期 " + (c.PainMax - c.PainOverflowRelief) + "）、记录有'" + Nm(u) + "疼痛过度，本回合无法行动' " + _painSkipLog1
                        + "；第二次结束回合后 " + _painBody2 + "、在跑 " + u.Panicked + "（预期投降或在跑）、记录有'" + Nm(u) + "丢下物品' " + _painGoneLog2;
                }
            });

            ExpEnter("den-core-1", "核心房目标箱的保底");
            _steps.Add(new Step
            {
                Slug = "bal-guarantee", Name = "贼窝核心·取货 1：设上跨趟保底，挪到目标箱旁边搜",
                Look = "战斗记录最后一句是搜箱子；日志[掉落]一行写'保底这一箱给一件抢手货'；地面窗口多了几件贼窝的货，第一件是抢手货（神经核心、警棍、香水、泉水、物资箱之一）",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Container box = null;
                    foreach (Container c in b.Containers) if (c.Marked) { box = c; break; }
                    if (box == null) return Fail("没有要拿的箱子");
                    Pos spot = new Pos(-1, -1);
                    foreach (Pos d in b.Grid.Steps) { Pos q = box.Pos + d; if (b.Grid.InBounds(q) && Free(b, q)) { spot = q; break; } }
                    if (spot.X < 0) return Fail("目标箱旁边没有空地");

                    WaterClear();
                    RunSession.DevLoots.DevResetPity();
                    box.Searched = false; box.Emptied = false;

                    RunSession.DevRerollBox(box.Id);
                    Teleport(b, spot);
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevDo(BattleAction.Search(box.Id));
                    BattleView.DevSettle();
                    LootWindow.Close();
                    return true;
                },
                Check = () =>
                {
                    List<string> got = RunSession.DevLastLoot;
                    SiteLootTable den = SiteLoot.For(Sites.DenId);
                    if (got == null || got.Count == 0) return "不对：这次搜箱子没走地点表（DevLastLoot 空）";
                    int tier = den.TierOf(got[0]);
                    bool full = BattleView.DevLogHas("地面已满");
                    bool ok = tier == 2 && RunSession.DevLoots.Report.GuaranteeUsed && got.Count == RunSession.DevCfg.LootPerBox(Sites.DenId, true, true) && !full;
                    return (ok ? "对" : "不对") + "：地面" + (full ? "满了，有东西没放下" : "放得下") + "；抽到 " + string.Join("、", got.ToArray()) + "，第一件档 " + tier + "（预期 2 抢手货），用了保底 " + RunSession.DevLoots.Report.GuaranteeUsed
                        + "，件数 " + got.Count + "（预期 " + RunSession.DevCfg.LootPerBox(Sites.DenId, true, true) + "）";
                }
            });

            ExpEnter("den-clear-1", "剧痛：近的投降、远的逃跑");
            Unit near = null, far = null;
            _steps.Add(new Step
            {
                Slug = "bal-surrender", Name = "贼窝清场 1：一个小偷挪到你旁边、一个留在远处，都剧痛、敌对、被你打过；结束回合",
                Look = "战斗记录里有'小偷N丢下物品投降。'和'小偷M丢下物品逃走。'各一句；投降的人还站在原地、头上是举手图标，逃走的也还站着",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    List<Unit> people = Others(b);
                    if (people.Count < 2) return Fail("这间房不到两个人");
                    near = null; far = null;
                    foreach (Unit u in people)
                    {
                        int d = b.Grid.RangeCells(u.Pos, b.Player.Pos);
                        if (far == null || d > b.Grid.RangeCells(far.Pos, b.Player.Pos)) far = u;
                    }
                    foreach (Unit u in people) if (u != far) { near = u; break; }
                    Pos spot = new Pos(-1, -1);
                    foreach (Pos d in b.Grid.Steps) { Pos q = b.Player.Pos + d; if (b.Grid.InBounds(q) && Free(b, q)) { spot = q; break; } }
                    if (spot.X < 0) return Fail("你旁边没有空地");
                    if (b.Grid.RangeCells(far.Pos, b.Player.Pos) <= b.Cfg.SurrenderRange) return Fail("远的那个也在 " + b.Cfg.SurrenderRange + " 格以内");
                    near.Pos = spot;
                    foreach (Unit u in new[] { near, far })
                    {
                        u.Mood = Mood.Hostile; u.HurtByPlayer = true; u.Pain = b.Cfg.PainSevereFrom;
                        u.Brain.Plan(b, u, new HashSet<int>());
                    }
                    BattleView.DevRedraw();
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || near == null || far == null) return "不对：房间或人没了";
                    bool heads = false;
                    foreach (Incident i in b.Incidents()) if (i.Kind == IncidentKind.KnockedOut) heads = true;
                    bool ok = near.Surrendered && near.Body == BodyState.Fled && far.Panicked && !far.Down && !far.Surrendered && heads
                        && BattleView.DevLogHas("投降") && BattleView.DevLogHas("逃走")
                        && (BattleView.DrawnPose(far.Id) ?? "").EndsWith("|nightrun.bare");
                    return (ok ? "对" : "不对") + "：近的 " + Nm(near) + " " + near.Body + " 投降 " + near.Surrendered + "；远的 " + Nm(far) + " " + far.Body + " 投降 " + far.Surrendered
                        + "；在跑的画成 " + (BattleView.DrawnPose(far.Id) ?? "无") + "（预期空手）；记了一笔打昏 " + heads + "；记录有'投降' " + BattleView.DevLogHas("投降") + "、'逃走' " + BattleView.DevLogHas("逃走");
                }
            });


            _steps.Add(new Step
            {
                Slug = "bal-captive", Name = "点投降的人：出菜单",
                Look = "投降的人头上是举手图标，旁边弹出只有'攻击'的小菜单，说明框写'已投降：仍可攻击。离开时仍存活即为目击者。'，不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || near == null || !near.Captive) return Fail("没有投降的人");
                    BattleView.DevHover(near.Pos.X, near.Pos.Y);
                    BattleView.DevClick(near.Pos.X, near.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    bool ok = near.Captive && BattleView.DevMenuOpen;
                    return (ok ? "对" : "不对") + "：菜单 " + BattleView.DevMenuOpen + "（" + BattleView.DevMenuLabels() + "）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "bal-captive-hit", Name = "动手打投降的人，打到他倒下",
                Look = "投降的人倒在地上；记录里有打中他的句子",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || near == null) return false;
                    BattleView.DevHover(-1, -1);
                    BattleView.DevClick(b.Player.Pos.X, b.Player.Pos.Y, false);
                    int tries = 0;
                    for (; tries < 40 && near.Captive; tries++)
                    {
                        b.Player.AP = b.Cfg.ActionPoints; b.Player.Stamina = b.Cfg.StaminaMax;
                        BattleAction act = BattleAction.Melee(0, near.Id);
                        string why;
                        foreach (BattleAction a in new[] { BattleAction.Melee(0, near.Id), BattleAction.Melee(1, near.Id), BattleAction.Shoot(0, near.Id), BattleAction.Shoot(1, near.Id) })
                            if (b.CanApply(a, out why)) { act = a; break; }
                        if (!BattleView.DevDo(act)) return Fail("打不了投降的人");
                        BattleView.DevSettle();
                    }
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    bool ok = !near.Captive && near.Down && near.Body != BodyState.Fled;
                    return (ok ? "对" : "不对") + "：" + Nm(near) + " " + near.Body + "，目击者 " + b.IsWitness(near);
                }
            });

            _steps.Add(new Step
            {
                Slug = "bal-board", Name = "目标板：投保那一行的保费",

                Look = "目标板右边保险一块：开通了的存档写保费，等于清单里'预期'的数（带的东西 ÷ 12 + 10）；没开通的只写'未投保'；戒备一行写'战利品 -25%'",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    return RunSession.DevStage("board", 0) || Fail("摆不出目标板");
                },
                Check = () =>
                {
                    long v = Aftermath.CarriedValue();
                    int fee = Aftermath.Fee(RunSession.DevCfg);
                    bool ok = fee == Economy.InsuranceFee(v, false, false, RunSession.DevCfg) && RunSession.DevCfg.InsuranceValueDivisor == 12;
                    return (ok ? "对" : "不对（或有王尔德的特质）") + "：带的东西值 " + v + "，预期保费 " + v + " ÷ 12 + 10 = " + (v / 12 + 10) + "，Aftermath.Fee 算出 " + fee;
                }
            });
        }

        private static Unit _painU;
        private static int _painBefore, _painAfterShot, _painLeft1;
        private static bool _painFledOnShot, _painSkipLog1, _painGoneLog1, _painGoneLog2;
        private static BodyState _painBody1, _painBody2;





        private static bool PainStage(bool max)
        {
            _painU = null;
            _painSkipLog1 = _painGoneLog1 = _painGoneLog2 = _painFledOnShot = false;
            _painBody1 = _painBody2 = BodyState.Up;
            Battle b = Cur();
            if (b == null || !Ready(b) || !Gun22(b, false)) return false;
            Unit t = null;
            foreach (Unit u in Others(b)) if (u.FeelsPain) { t = u; break; }
            if (t == null) return Fail("这间房里没有会疼的人");
            Pos stand;
            if (!ShotSpot(b, t, out stand)) return Fail("找不到看得见" + Nm(t) + "、离他 2 到 4 格的空格");
            Teleport(b, stand);
            RulesConfig c = b.Cfg;
            t.Hp = t.MaxHp; t.Armor = 0;
            t.Mood = Mood.Hostile; t.HurtByPlayer = true;
            t.Pain = max ? c.PainMax - 1 : c.PainSevereFrom - 1;
            _painBefore = t.Pain;
            t.Brain.Plan(b, t, new HashSet<int>());
            BattleView.DevRedraw();
            _painU = t;
            if (!ShootSure(t)) return false;
            BattleView.DevSettle();
            _painAfterShot = t.Pain;
            _painFledOnShot = t.Body == BodyState.Fled || t.Panicked;
            ProbeLog.Line("[巡检] 疼痛（" + (max ? "100" : "剧痛") + "）：" + Nm(t) + " 痛 " + _painBefore + " → 开枪后 " + _painAfterShot + "，" + t.Body);
            if (b.IsOver) return Fail("开枪后房间结束了");
            Ready(b);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            _painBody1 = t.Body; _painLeft1 = t.Pain;
            _painSkipLog1 = BattleView.DevLogHas(Nm(t) + "疼痛过度，本回合无法行动");
            _painGoneLog1 = BattleView.DevLogHas(Nm(t) + "丢下物品");
            ProbeLog.Line("[巡检] 疼痛：第一次结束回合后 " + Nm(t) + " " + t.Body + "，痛 " + t.Pain + "，记录有跳过 " + _painSkipLog1 + "、有丢下物品 " + _painGoneLog1);
            if (!max) return true;
            if (b.IsOver) return Fail("第一次结束回合后房间结束了");
            Ready(b);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            _painBody2 = t.Body;
            _painGoneLog2 = BattleView.DevLogHas(Nm(t) + "丢下物品");
            ProbeLog.Line("[巡检] 疼痛：第二次结束回合后 " + Nm(t) + " " + t.Body + "，记录有丢下物品 " + _painGoneLog2);
            return true;
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static int _lkOrig = int.MinValue;
        private static Unit _lkThief;

        private static bool LkSetLuck(int v)
        {
            HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
            if (h == null) return Fail("读不到原版 healthData");
            if (_lkOrig == int.MinValue) _lkOrig = h.luck;
            h.luck = v;
            ProbeLog.Line("[巡检] 运气测试：基础运气 " + _lkOrig + " → " + v + "（内存里，GetLuck 现在 " + HealthData.GetLuck() + "）");
            return true;
        }


        private static bool LkStandAtRange(Battle b)
        {
            if (!Ready(b)) return false;
            if (!Gun22(b, false)) return false;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || u.Def != EnemyDefs.Thief) continue;
                for (int d = 3; d <= 5; d++)
                    for (int dy = -d; dy <= d; dy++)
                        for (int dx = -d; dx <= d; dx++)
                        {
                            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != d) continue;
                            Pos p = new Pos(u.Pos.X + dx, u.Pos.Y + dy);
                            if (!Free(b, p)) continue;
                            Pos was = b.Player.Pos;
                            b.Player.Pos = p;
                            ShotPreview v = b.PreviewShot(1, u);
                            if (!v.Visible) { b.Player.Pos = was; continue; }
                            foreach (Unit o in b.Units) if (!o.IsAlly && !o.Down) o.Mood = Mood.Hostile;
                            _lkThief = u;
                            PlanSure(b, u);
                            BattleView.DevReset();
                            BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                            BattleView.DevHover(u.Pos.X, u.Pos.Y);
                            _note = "你在 (" + p.X + "," + p.Y + ")，" + Nm(u) + " 在 (" + u.Pos.X + "," + u.Pos.Y + ")，距离 " + d;
                            return true;
                        }
            }
            return Fail("没有一个小偷能在 3 到 5 格外被你的枪看见");
        }

        private static Step LkHitStep(string slug, string name, string mine, string theirs)
        {
            return new Step
            {
                Slug = slug, Name = name,
                Look = "黑色命中牌子的灰色小字里有'" + mine + "'；同时鼠标指着的那个小偷的说明框里（说明框里有'近战攻击你'或'向你射击'那一行时）有灰字'" + theirs + "'",
                LogTail = 0,
                Stage = () => { Battle b = Cur(); return b != null && LkStandAtRange(b); },
                Check = () =>
                {
                    string badge = Plain(BattleView.DevBadgeText), info = Plain(BattleView.DevHoverInfo);

                    bool strikes = TipStrikes(info) && !info.Contains(Loc.T("nightrun.battle.et_blocked"));
                    bool a = badge.Contains(mine), c = strikes ? info.Contains(theirs) : !info.Contains(theirs);
                    Battle b = RunSession.Current;
                    string intent = _lkThief != null ? _lkThief.Intent.Kind.ToString() : "?";
                    return (a && c ? "对" : "不对") + "：命中牌子 '" + badge.Replace("\n", " / ") + "'（有'" + mine + "' " + a + "）；说明框 '" + info.Replace("\n", " / ")
                        + "'（" + (strikes ? "有打你那一行，要有'" : "没有打你那一行，不该有'") + theirs + "' " + c + "；他的意图 " + intent + "）；规则里你的运气 " + (b != null ? b.Player.Luck.ToString() : "?");
                }
            };
        }

        private static void AddLuckSteps()
        {

            _steps.Add(new Step { Slug = "luck-pos-set", Name = "基础运气改成 +100（内存里）", Shot = false, Stage = () => LkSetLuck(100) });
            ExpEnter("den-clear-1", "运气 +100");
            _steps.Add(LkHitStep("luck-pos-hit", "运气 +100：你离小偷 3 到 5 格、选定他、指着他", "运气 +20", "运气 -20"));
            string saved = null;
            int from = 0;
            _steps.Add(new Step
            {
                Slug = "luck-pos-dodge", Name = "运气 +100：站到小偷旁边结束回合，让他打，本该受伤的那一下被躲过",
                Look = "屏幕上方弹提示条'运气不错，你躲过了一次受伤！'；战斗记录里也有这句；生命还是满的、没有'受到 N 点伤害'",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!ArBeside(b)) return false;
                    from = b.Events.Count;
                    for (int t = 0; t < 8 && !b.IsOver
                        && !b.Events.Skip(from).Any(e => e.Type == EventType.LuckSaved)
                        && !b.Events.Skip(from).Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id); t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    List<BattleEvent> ev = b.Events.Skip(from).ToList();
                    int s = ev.FindIndex(e => e.Type == EventType.LuckSaved);
                    bool hurtBefore = ev.Take(s < 0 ? ev.Count : s).Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id);
                    saved = RunSession.MechText("mech_scav_luck_saved");

                    int li = BattleView.DevLogIndex(saved);
                    string merged = BattleView.DevLogAt(li);
                    string hitWord = Loc.T("nightrun.log.enemy_hit", "", "").Trim().TrimEnd('。', '.').Trim();
                    bool log = li >= 0 && merged != saved && merged.Contains(hitWord);
                    bool ok = s >= 0 && !hurtBefore && b.Player.Hp == b.Player.MaxHp && log && b.Player.LuckSaves == 1;
                    return (ok ? "对" : "不对") + "：躲过事件 " + (s >= 0 ? "有（躲掉 " + ev[s].Amount + " 点）" : "没有") + "；躲过之前挨了打 " + hurtBefore + "；生命 " + b.Player.Hp + "/" + b.Player.MaxHp
                        + "；这一趟躲过 " + b.Player.LuckSaves + " 次（预期 1）；战斗记录那一行 '" + merged + "'（预期和'" + hitWord + "'并在一行）" + log;
                }
            });
            _steps.Add(new Step
            {
                Slug = "luck-pos-hurt", Name = "同一趟再让他打：不再躲，照常掉血",
                Look = "记录里有'受到 N 点伤害'，生命少了；没有第二次'运气不错'提示",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!ArBeside(b)) return false;
                    from = b.Events.Count;
                    for (int t = 0; t < 8 && !b.IsOver && !b.Events.Skip(from).Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id); t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    List<BattleEvent> ev = b.Events.Skip(from).ToList();
                    bool hurt = ev.Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id);
                    bool again = ev.Any(e => e.Type == EventType.LuckSaved);
                    bool ok = hurt && !again && b.Player.Hp < b.Player.MaxHp && b.Player.LuckSaves == 1;
                    return (ok ? "对" : "不对") + "：挨了打 " + hurt + "，又躲过 " + again + "（预期否）；生命 " + b.Player.Hp + "/" + b.Player.MaxHp + "；躲过次数 " + b.Player.LuckSaves + "（预期 1）";
                }
            });



            _steps.Add(new Step
            {
                Slug = "luck-rubble-dodge", Name = "运气 +100：路线图上点塌方'强行穿过'，本该受伤的那一下被躲过",
                Look = "屏幕上方弹提示条'运气不错，你躲过了一次受伤！'；路线图右栏记录最后一行是同一句；塌方那段写'塌方：已通过'；生命、轻伤重伤状态没变",
                LogTail = 8,
                Stage = () =>
                {
                    _room = "route"; _roomOk = false;
                    if (!RunSession.DevStage("route_map", 0)) return Fail("摆不出鼠患储藏区图 a");
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null) return Fail("还没出门");
                    _lkRubbleTries = 0; _lkRubbleLuck = st.Luck; _lkRubbleSavesBefore = st.LuckSaves;
                    for (int t = 0; t < 40; t++)
                    {
                        string g = RunSession.DevRubbleGate(true);
                        if (g == null || !RunSession.DevRubbleOpen) return Fail("路线上找不到能点的塌方");
                        _lkRubbleHp = st.Hp; _lkRubbleFlags = RubbleFlags(st);
                        RunSession.DevRubbleCrawl();
                        _lkRubbleTries++;
                        if (st.LuckSaves > _lkRubbleSavesBefore) break;
                    }
                    _note = "塌方：" + RunSession.DevLastNotify;
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null) return "不对：没有这一趟的状态";
                    string saved = RunSession.MechText("mech_scav_luck_saved");
                    string n = RunSession.DevLastNotify ?? "";
                    bool ok = _lkRubbleLuck == 100 && n == saved && st.LuckSaves == 1 && st.Hp == _lkRubbleHp && RubbleFlags(st) == _lkRubbleFlags && RouteView.DevLog.EndsWith(saved);
                    return (ok ? "对" : "不对") + "：这一趟的运气 " + _lkRubbleLuck + "（预期 100）；点了 " + _lkRubbleTries + " 次才掷出受伤；提示条 '" + n + "'（预期 '" + saved + "'）；右栏记录最后一行"
                        + (RouteView.DevLog.EndsWith(saved) ? "是" : "不是") + "同一句；躲过 " + st.LuckSaves + " 次（预期 1）；生命 " + _lkRubbleHp + "→" + st.Hp + "，伤势 " + _lkRubbleFlags + "→" + RubbleFlags(st) + "（预期不变）";
                }
            });
            _steps.Add(new Step { Slug = "luck-rubble-wait", Name = "等上一条提示条消失（不截图）", Shot = false, Pause = 6f, Stage = () => true });
            _steps.Add(new Step
            {
                Slug = "luck-rubble-hurt", Name = "同一趟（已躲过一次）塌方再点'强行穿过'：照常受伤",
                Look = "屏幕上方的提示条是'你在穿过废料堆时受了轻伤！失去 N 点生命。'或'……重伤！……开始流血。'，不是'运气不错'；右栏记录最后一行是同一句",
                LogTail = 8,
                Stage = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null) return Fail("还没出门");
                    _lkRubbleTries = 0; _lkRubbleSavesBefore = st.LuckSaves;
                    for (int t = 0; t < 60; t++)
                    {
                        string g = RunSession.DevRubbleGate(true);
                        if (g == null || !RunSession.DevRubbleOpen) return Fail("路线上找不到能点的塌方");
                        _lkRubbleHp = st.Hp; _lkRubbleFlags = RubbleFlags(st);
                        RunSession.DevRubbleCrawl();
                        _lkRubbleTries++;
                        if ((RunSession.DevLastNotify ?? "").Contains("受了")) break;
                    }
                    _note = "塌方：" + RunSession.DevLastNotify;
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null) return "不对：没有这一趟的状态";
                    string n = RunSession.DevLastNotify ?? "";
                    string saved = RunSession.MechText("mech_scav_luck_saved");
                    bool hurt = n.Contains("受了") && n != saved;
                    bool changed = st.Hp != _lkRubbleHp || RubbleFlags(st) != _lkRubbleFlags;
                    bool ok = hurt && changed && st.LuckSaves == _lkRubbleSavesBefore && RouteView.DevLog.EndsWith(n);
                    return (ok ? "对" : "不对") + "：点了 " + _lkRubbleTries + " 次；提示条 '" + n + "'；生命 " + _lkRubbleHp + "→" + st.Hp + "，伤势 " + _lkRubbleFlags + "→" + RubbleFlags(st)
                        + "；躲过次数 " + _lkRubbleSavesBefore + "→" + st.LuckSaves + "（预期不变）；右栏记录最后一行" + (RouteView.DevLog.EndsWith(n) ? "是" : "不是") + "同一句";
                }
            });


            _steps.Add(new Step { Slug = "luck-neg-set", Name = "基础运气改成 -100（内存里）", Shot = false, Stage = () => LkSetLuck(-100) });
            LayoutEntry room = LayoutCatalog.All().Where(e => e.Site == LayoutCatalog.DenSite).OrderByDescending(e => BoxLoot.Marks(e.Layout).Count).First();
            ExpEnter(room.Slug, "运气 -100：" + BoxLoot.Marks(room.Layout).Count + " 个箱子");
            Container box = null;
            _steps.Add(new Step
            {
                Slug = "luck-neg-box", Name = "运气 -100：站到箱子旁边搜索（连拍看提示条）",
                Look = "弹提示条'真倒霉，你翻遍了这堆东西，却什么也没找到。'（红底的受伤颜色）；战斗记录有同一句；箱子窗口打开是空的",
                Frames = 6, IntervalMs = 500, LogTail = 4, NoOverlay = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
                    box = null;
                    int most = 0;
                    var counts = new List<string>();
                    foreach (Container c in b.Containers)
                    {
                        c.Searched = false; c.Emptied = false;
                        List<BoxItem> inside = RunSession.DevBoxLeft(c.Id);
                        inside.RemoveAll(x => x.Id == GearCase.Id);
                        int n = inside.Count;
                        counts.Add(c.Id + ":" + n);
                        Pos s;
                        if (n > most) most = n;
                        if (box == null && Beside(b, c.Pos, out s)) box = c;
                    }
                    ProbeLog.Line("[巡检] 运气 -100 的房间里每个箱子的件数：" + string.Join("、", counts.ToArray()));
                    if (box == null) return Fail("没有旁边能站的箱子");
                    if (most > 0) return Fail("运气 -100 还有箱子里有东西（" + string.Join("、", counts.ToArray()) + "）");
                    Pos stand;
                    Beside(b, box.Pos, out stand);
                    Teleport(b, stand);
                    BattleView.DevReset();
                    return true;
                },
                Act = () => BattleView.DevDo(BattleAction.Search(box.Id)),
                Check = () =>
                {
                    string empty = RunSession.MechText("mech_scav_bad_luck_empty");

                    int ie = BattleView.DevLogIndex(empty);
                    int isr = BattleView.DevLogIndex(Loc.T("nightrun.log.searched"));
                    bool log = ie >= 0 && isr >= 0 && isr < ie;
                    bool open = LootWindow.IsOpen && LootWindow.Box == box.Id;
                    bool none = LootWindow.IsOpen && LootWindow.DevShown + LootWindow.DevPending == 0;
                    bool ok = log && open && none;
                    return (ok ? "对" : "不对") + "：战斗记录'搜索箱子'在第 " + isr + " 行、'" + empty + "'在第 " + ie + " 行（预期前者在前）" + log + "；箱子窗口开着 " + open + "；里面 " + (LootWindow.IsOpen ? (LootWindow.DevShown + LootWindow.DevPending).ToString() : "?") + " 件（预期 0）";
                }
            });
            _steps.Add(new Step { Slug = "luck-neg-close", Name = "关上箱子窗口（不截图）", Shot = false, Stage = () => { LootWindow.Close(); return true; } });
            _steps.Add(LkHitStep("luck-neg-hit", "运气 -100：你离小偷 3 到 5 格、选定他、指着他", "运气 -20", "运气 +20"));


            _steps.Add(new Step
            {
                Slug = "luck-liq-drink", Name = "基础运气 0，调原版液体好运的使用回调（里面就是 LiquidLuckHelper.Drink）喝一瓶液体好运（内存里）", Shot = false,
                Stage = () =>
                {
                    if (!LkSetLuck(0)) return false;
                    HealthData h = PlayerStore.Instance.healthData;
                    _lkLiqOrig = h.liquidLuckDaysLeft;
                    GameItem bottle = ModHelper.SpawnItem(LiquidLuckHelper.IDENTIFIER) ?? LiquidLuckHelper.CreateLiquidLuck();
                    if (bottle == null) return Fail("CreateLiquidLuck 返回空");
                    ProbeLog.Line("[巡检] 运气测试：液体好运 id " + bottle.identifier + "，形状 " + (bottle.modifiedShape != null ? bottle.modifiedShape.ToString() : "无") + "，有使用回调 " + (bottle.onActivateSlotItemFunc != null));
                    if (!GameBridge.DevToGround(bottle)) { bottle.Destroy(); return Fail("液体好运放不到地面"); }
                    GameInventory inv = bottle.parentInventory;
                    if (inv == null) return Fail("液体好运放到地面失败（地面满了？）");

                    if (bottle.onActivateSlotItemFunc == null) return Fail("液体好运没有使用回调");
                    bottle.onActivateSlotItemFunc(bottle, inv, null);
                    int luck = HealthData.GetLuck();
                    ProbeLog.Line("[巡检] 运气测试：喝了液体好运（Drink），液体好运天数 " + _lkLiqOrig + " → " + h.liquidLuckDaysLeft + "，GetLuck 现在 " + luck);
                    if (luck != 75 || h.liquidLuckDaysLeft != _lkLiqOrig + 3) return Fail("喝完 GetLuck=" + luck + "（预期 75），天数 " + h.liquidLuckDaysLeft + "（预期 " + (_lkLiqOrig + 3) + "）");
                    return true;
                }
            });
            ExpEnter("den-clear-1", "液体好运：运气 75");
            _steps.Add(new Step
            {
                Slug = "luck-liq-state", Name = "液体好运：出发读到的运气是 75（规则里你的运气）",
                Look = "战斗界面正常；核对写的是规则里你的运气 75、液体好运还剩 3 天、基础运气 0",
                LogTail = 4,
                Stage = () => true,
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    HealthData h = PlayerStore.Instance.healthData;
                    bool ok = b != null && b.Player.Luck == 75 && h.liquidLuckDaysLeft > 0 && h.luck == 0;
                    return (ok ? "对" : "不对") + "：规则里你的运气 " + (b != null ? b.Player.Luck.ToString() : "?") + "（预期 75）；液体好运还剩 " + h.liquidLuckDaysLeft + " 天（预期 > 0）；基础运气 " + h.luck + "（预期 0）";
                }
            });
            _steps.Add(LkHitStep("luck-liq-hit", "液体好运（运气 75）：你离小偷 3 到 5 格、选定他、指着他", "运气 +15", "运气 -15"));
            _steps.Add(new Step
            {
                Slug = "luck-restore", Name = "基础运气、液体好运天数改回原值（不截图）", Shot = false,
                Stage = () =>
                {
                    HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                    if (h != null && _lkLiqOrig != int.MinValue)
                    {
                        h.liquidLuckDaysLeft = _lkLiqOrig;
                        ProbeLog.Line("[巡检] 运气测试：液体好运天数改回 " + _lkLiqOrig + "（GetLuck 现在 " + HealthData.GetLuck() + "）");
                        _lkLiqOrig = int.MinValue;
                    }
                    if (_lkOrig == int.MinValue) return true;
                    bool ok = LkSetLuck(_lkOrig);
                    _lkOrig = int.MinValue;
                    return ok;
                }
            });
        }

        private static int _lkLiqOrig = int.MinValue, _lkRubbleTries, _lkRubbleLuck, _lkRubbleSavesBefore, _lkRubbleHp;
        private static string _lkRubbleFlags = "";

        private static string RubbleFlags(Rules.Loadout s) { return (s.LightInjury ? "轻" : "") + (s.HeavyInjury ? "重" : "") + (BleedState.Now(s.States) ? "血" : "") + (s.LightInjury || s.HeavyInjury || BleedState.Now(s.States) ? "" : "无"); }
    }
}

namespace NightRun
{





    internal static partial class DevInspect
    {

        private static readonly string[] Icon437Extra =
        {
            "barrel", "bipod", "cmd_keycard", "combat_machete", "empty_beer_bottle", "energy_credit", "energy_credit_breeder", "energy_credit_dis",
            "energy_credit_ext", "gl", "glass_shard", "glass_shard_shiv", "glock_receiver", "grip", "handmade_pistol", "heavy_handmade_pistol", "heavy_pistol_ammo_nl",
            "hypertech_bay", "kids_backpack", "li_eat_snackbar", "lou_etched_round", "luxury_supply_crate", "mag_10mm", "mag_10mm_smg", "mag_10mm_smg_box",
            "mag_10mm_smg_high", "mag_22", "phagimycin_pill", "pipe_weapon", "printed_gun", "raw_meat", "revolver", "satchel",
            "self_refilling_neuroactive_perfume", "short_stock", "shotgun", "skinning_knife", "small_pistol_ammo_nl", "small_raw_meat", "smg", "smuggler_bay",
            "stock", "storage_bay", "stun_gun", "tazer", "toolbox", "tutorial_page", "unlicensed_phagimycin_pill", "water_ration", "water_test_strip", "xray_scanner",
        };


        private static readonly HashSet<string> Icon437Known = new HashSet<string> { GameBridge.XrayScannerId };


        private const int Icon437CrateRolls = 30;


        private static string Icon437Why(GameItem item)
        {
            if (item.getItemSpriteModifierForItemFunc != null)
            {
                List<ItemSpriteModifier> mods = null;
                ProbeLog.Try("叠加图 " + item.identifier, () => mods = item.getItemSpriteModifierForItemFunc(item));
                if (LiningArt.Has(item) && mods != null && mods.Count > 0) return null;
            }
            Sprite s = Looks.ItemIcon(item);
            string at = item.spriteAtlasPath + " / " + item.spritePath;
            if (s == null) return "图集里没有（画成问号）：" + at;
            if (s.name == "unknownSprite") return "占位问号：" + at;
            Pix p = HeldDownscale.SpritePixels(s);
            if (p == null) return "像素读不出来：" + at;
            int seen = 0;
            bool black = true;
            foreach (Color32 c in p.P)
            {
                if (c.a >= 40) seen++;
                if (c.a != 255 || c.r != 0 || c.g != 0 || c.b != 0) black = false;
            }
            if (seen == 0) return "整张是透明的：" + at;
            return black ? "整张是纯黑的：" + at : null;
        }

        private static void AddIcons437Steps()
        {
            _steps.Add(new Step
            {
                Slug = "bal-items-icons", Name = "看板 437：掉落、缴获、模组物品、战利品箱里的东西逐件生成，图标不能是空的（不截图）", Shot = false,
                Stage = () =>
                {
                    var ids = new List<string>(SiteLoot.Prices.Keys);
                    foreach (string[] g in SiteLoot.Groups.Values) ids.AddRange(g);
                    ids.AddRange(Icon437Extra);
                    ids.AddRange(ModItems.Registered);
                    var done = new HashSet<string>();
                    var blank = new SortedDictionary<string, string>(StringComparer.Ordinal);
                    var failed = new List<string>();
                    int looked = 0, inside = 0;
                    Action<GameItem, string> look = (it, from) =>
                    {
                        looked++;
                        ProbeLog.Try("衬里叠图", () => LiningArt.Apply(it));
                        string why = null;
                        ProbeLog.Try("看图标 " + it.identifier, () => why = Icon437Why(it));
                        string key = it.identifier + "（" + it.name + "）";
                        if (why != null && !Icon437Known.Contains(it.identifier) && !blank.ContainsKey(key)) blank[key] = why + "，来自 " + from;
                    };
                    foreach (string id in ids)
                    {
                        if (!done.Add(id) || SiteLoot.Groups.ContainsKey(id)) continue;
                        GameItem item = null;
                        ProbeLog.Try("生成 " + id, () => item = GameBridge.SpawnById(id));
                        if (item == null || Hollow(id, item)) { failed.Add(id); continue; }
                        look(item, "表里的 " + id);
                        GameItem a = item;
                        ProbeLog.Try("销毁 " + id, () => a.Destroy());
                    }
                    foreach (string crate in Enemies.Crates)
                        for (int n = 0; n < Icon437CrateRolls; n++)
                        {
                            GameItem box = null;
                            ProbeLog.Try("生成 " + crate, () => box = GameBridge.SpawnById(crate));
                            if (box == null) break;
                            GameItem b2 = box;
                            ProbeLog.Try("看箱子里 " + crate, () =>
                            {
                                foreach (GameItem c in b2.FindAllChildItems())
                                    if (c != null && c != b2) { inside++; look(c, crate + " 里"); }
                            });
                            ProbeLog.Try("销毁 " + crate, () => b2.Destroy());
                        }
                    _index.AppendLine("—— 看板 437 图标（不截图）：看了 " + looked + " 件（其中战利品箱里的 " + inside + " 件），生成不了 " + failed.Count + "：" + string.Join("、", failed.ToArray()));
                    foreach (KeyValuePair<string, string> e in blank)
                    {
                        _index.AppendLine("    没图标：" + e.Key + "　" + e.Value);
                        ProbeLog.Line("[437] 没图标：" + e.Key + "　" + e.Value);
                    }
                    _index.AppendLine("    自动核对：" + (blank.Count == 0 && failed.Count == 0 ? "对" : "不对") + "：没图标 " + blank.Count + " 样，生成不了 " + failed.Count + " 样");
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
        private static readonly string[] Loot375New = { "toothpaste", "common_ore", "metal_ingot", "rare_ore", "pack_condom", "box_tampon", "pure_white_injector",

            "serum_red", "pheromone_perfume", "surgery_tool", "scratcher_stack", "crypto_module_ser", "evaporator_module_solvent_recovery", "current_converter", "hand" };

        private static void AddLoot375Steps()
        {
            _steps.Add(new Step
            {
                Slug = "bal-items-new", Name = "看板 375 新进表的七样：名字、基础价、放得进背包（不截图）", Shot = false,
                Stage = () =>
                {
                    int bad = 0;
                    _index.AppendLine("—— 新进掉落表的七样（不截图）——");
                    foreach (string id in Loot375New)
                    {
                        GameItem item = null, pack = null;
                        ProbeLog.Try("生成 " + id, () => item = GameBridge.DevSpawnLoose(id));
                        ProbeLog.Try("生成大背包", () => pack = GameBridge.DevSpawnLoose("backpack_large"));
                        bool made = item != null && pack != null;
                        string name = made ? item.name : null;
                        long value = made ? item.GetBaseValue() : -1;
                        bool fits = false;
                        if (made) ProbeLog.Try("放进背包 " + id, () => fits = GraphUtils.TryAcceptAll(pack, item, -1) <= 0);
                        bool ok = made && !string.IsNullOrEmpty(name) && name != id && value == (id == Abilities.HandId ? 100 : SiteLoot.Price(id)) && fits;
                        if (!ok) bad++;
                        string line = (ok ? "对" : "不对") + "：" + id + "（" + name + "）基础价 " + value + "（表里 " + SiteLoot.Price(id) + "），放进背包 " + fits;
                        _index.AppendLine("    " + line);
                        ProbeLog.Line("[平衡] " + line);
                        if (item != null && !fits) { GameItem a = item; ProbeLog.Try("销毁 " + id, () => GraphUtils.DestroyIfUnplaced(a, "nightrun.dev")); }
                        if (pack != null) { GameItem p = pack; ProbeLog.Try("销毁背包", () => GraphUtils.DestroyIfUnplaced(p, "nightrun.dev")); }
                    }
                    _index.AppendLine("    自动核对：" + (bad == 0 ? "对" : "不对") + "：" + Loot375New.Length + " 样里不对 " + bad + " 样");
                    return true;
                }
            });

            AddIcons437Steps();

#if !NR_RELEASE
            LayoutEntry hood = CartelRoom("dev-cartel-hood");
            if (hood == null) { MCheck("bal-items-pure-missing", "开发房", () => "不对：目录里没有 dev-cartel-hood"); return; }
            _room = "cartel";
            KeepAfterLeave = false;
            PeekEnter(hood, "卡特尔药的纯度");
            GameItem dust = null, caffeine = null;
            _steps.Add(new Step
            {
                Slug = "bal-items-pure", Name = "(5,1) 的士兵喝问你，选'给予'；地面上是定了纯度的梦尘、咖啡因药片，弹梦尘的提示框",
                Look = "屏幕上弹着梦尘的原版提示框，最后一行写'可给予卡特尔士兵'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Unit u = At(b, 5, 1);
                    if (u == null) return Fail("(5,1) 上没有人");
                    WaterClear();
                    string why, why2;
                    dust = RunSession.DevFound("dream_dust", out why, 75);
                    caffeine = RunSession.DevFound("caffeine_pill", out why2, 71);
                    if (dust == null || caffeine == null) return Fail("药放不到地面：" + why + " " + why2);

                    string why3, why4;
                    GameItem common = RunSession.DevFound("common_ore", out why3), rare = RunSession.DevFound("rare_ore", out why4);
                    if (common == null || rare == null) return Fail("矿石放不到地面：" + why3 + " " + why4);
                    if (!LiningArt.Has(rare)) return Fail("稀有金属矿石放到地面后没叠上图");
                    BattleView.DevReset();
                    Teleport(b, new Pos(4, 1));
                    CaChallenge(b, u);
                    BattleView.DevRedraw();
                    BattleView.DevClick(5, 1, false);
                    if (!BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_give"))) return Fail("菜单里没有给予：" + BattleView.DevMenuLabels());

                    GameItemElement el = dust as GameItemElement;
                    if (el == null || OverlayHandler.current == null) return Fail("弹不出提示框");
                    ItemTooltipHandler h = ItemTooltipHandler.current;
                    if (h != null) h.Disable();
                    UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
                    UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
                    OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60);
                    _prTipItem = dust;
                    _prTipKeep = true;
                    _prTipHidden = 0;
                    if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
                    F21Keep(_token, at, tr, el);
                    return true;
                },
                Check = () =>
                {
                    if (dust == null || caffeine == null) return "不对：药没生成";
                    double p1 = Drugs.Purity(dust), p2 = Drugs.Purity(caffeine);
                    string ok1 = Loc.T("nightrun.cartel.item_ok");
                    bool tip1 = GameBridge.DevTooltipText(dust).Contains(ok1), tip2 = GameBridge.DevTooltipText(caffeine).Contains(ok1);
                    bool ok = p1 >= 75 && p1 < 76 && p2 >= 71 && p2 < 72 && tip1 && tip2;
                    return (ok ? "对" : "不对") + "：梦尘纯度 " + p1.ToString("0.00") + "（定 75），咖啡因药片 " + p2.ToString("0.00") + "（定 71）；提示框写可给予 " + tip1 + "、" + tip2;
                }
            });

            _steps.Add(new Step
            {
                Slug = "bal-items-fold", Name = "同一瓶梦尘的提示框，缩起来（没按住明细键）",
                Look = "提示框里'[夜行]'那一段只有开头一行、依赖那一行和灰字'按住 左Shift：明细'，没有'房间内需要……行动点'；下面'可给予卡特尔士兵'还在",
                Stage = () =>
                {
                    F21TipOff();
                    GameItemElement el = dust as GameItemElement;
                    if (el == null || OverlayHandler.current == null) return Fail("弹不出提示框");
                    GameBridge.DevTipFold = true;
                    ItemTooltipHandler h = ItemTooltipHandler.current;
                    if (h != null) h.Disable();
                    UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
                    UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
                    OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60);
                    _prTipItem = dust;
                    _prTipKeep = true;
                    _prTipHidden = 0;
                    if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
                    F21Keep(_token, at, tr, el);
                    return true;
                },
                Check = () =>
                {
                    if (dust == null) return "不对：药没生成";
                    string f = GameBridge.DevTooltipText(dust, true), full = GameBridge.DevTooltipText(dust);
                    string hint = Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail));
                    string cost = Loc.T("nightrun.drug.tip_room_cost", RunSession.Config.SubstanceCost);
                    bool ok = f.Contains(hint) && !f.Contains(cost) && f.Contains("依赖") && f.Contains(Loc.T("nightrun.cartel.item_ok")) && full.Contains(cost) && !full.Contains(hint);

                    GameBridge.DevTipShop = true;
                    string s;
                    try { s = GameBridge.DevTooltipText(dust, true); }
                    finally { GameBridge.DevTipShop = false; }
                    ok = ok && s.Contains(hint) && s.Contains("[夜行]") && !s.Contains("依赖") && !s.Contains(cost);
                    return (ok ? "对" : "不对") + "：缩起来 " + Flat(f) + "；店里缩起来 " + Flat(s) + "；展开 " + Flat(full);
                }
            });

            MCheck("bal-items-pin", "常开明细、夜行时常开明细：没按明细键时提示框缩不缩", () =>
            {
                bool[] was = ModSettings.DevSetPinDetail(false, false);
                if (was == null) return "不对：模组设置没登记上";
                bool off = GameBridge.TipFolded;
                ModSettings.DevSetPinDetail(true, false);
                bool always = GameBridge.TipFolded;
                ModSettings.DevSetPinDetail(false, true);
                bool night = GameBridge.TipFolded;
                ModSettings.DevSetPinDetail(was[0], was[1]);
                bool run = RunSession.Active;
                bool ok = off && !always && run && !night;
                return (ok ? "对" : "不对") + "：在夜行 " + run + "；都关缩 " + off + "，常开缩 " + always + "，只开夜行缩 " + night;
            });
            MCheck("bal-items-pure-give", "双击咖啡因药片给他，再让他重新喝问、双击梦尘给他：两样都收下", () =>
            {
                GameBridge.DevTipFold = false;
                F21TipOff();
                Battle b = Cur();
                if (b == null || !Ready(b) || caffeine == null || dust == null) return "不对：房间或药没了";
                Unit u = At(b, 5, 1);
                if (u == null) return "不对：人没了";
                var got = new List<bool>();
                foreach (GameItem it in new[] { caffeine, dust })
                {
                    int before = b.CartelGiftsGiven;
                    BattleView.DevReset();
                    CaChallenge(b, u);
                    BattleView.DevRedraw();
                    BattleView.DevClick(5, 1, false);
                    if (!BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_give"))) return "不对：菜单里没有给予：" + BattleView.DevMenuLabels();
                    string why;
                    if (!RunSession.DevUseThis(it, out why)) return "不对：" + why;
                    BattleView.DevSettle();
                    got.Add(b.CartelGiftsGiven == before + 1);
                }
                bool ok = got[0] && got[1];
                return (ok ? "对" : "不对") + "：咖啡因药片收下 " + got[0] + "，梦尘收下 " + got[1] + "；" + CaLogTail();
            });
#endif
        }
    }
}
#endif
