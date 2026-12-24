#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;

namespace NightRun
{













    internal static partial class DevInspect
    {
        private static bool _bdPinned;
        private static Unit _bdT2;


        private static string BdPutAux(string a, string b)
        {
            RunSession.DevAbandonRoom();
            RunSession.DevStartNeeds();
            string fa = a ?? Abilities.EnergyDrinkId, fb = b ?? Abilities.EnergyDrinkId;
            GameItem x = PaPut(0, fa);
            if (x == null) return null;
            GameItem y = PaPut(1, fb);
            if (y == null) return null;
            Rules.Loadout st = RunSession.DevState;
            return "辅助格放了 " + fa + "、" + fb + "；被动 " + (st != null ? st.Passives.ToString() : "?");
        }


        private static string BdPutPierce()
        {
            RunSession.DevAbandonRoom();
            RunSession.DevStartNeeds();
            if (PaPut(1, Abilities.EnergyDrinkId) == null) return null;
            List<GameItem> all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            GameItem ap = all != null ? all.FirstOrDefault(x => x != null && x.identifier == "small_pistol_ammo_p") : null;
            string via = "带着的";
            if (ap == null) ap = SkSpawn("small_pistol_ammo_p", out via);
            if (ap == null) { _why = "穿甲弹生成失败"; return null; }
            if (!PaPutItem(0, ap, "穿甲弹")) return null;
            Rules.Loadout st = RunSession.DevState;
            bool ok = st != null && (st.Passives & Passive.Pierce) != 0;
            return (ok ? "对" : "不对") + "：穿甲弹（" + via + "）放进辅助格 1；被动 " + (st != null ? st.Passives.ToString() : "?");
        }

        private static void BdPin(Battle b)
        {
            if (_bdPinned) return;
            _paHitMin = b.Cfg.HitMin; _paHitMax = b.Cfg.HitMax;
            b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
            _bdPinned = true;
        }

        private static void BdUnpin(Battle b)
        {
            if (!_bdPinned) return;
            if (b != null) { b.Cfg.HitMin = _paHitMin; b.Cfg.HitMax = _paHitMax; }
            _paHitMin = -1;
            PaRestoreCrit(b);
            _bdPinned = false;
        }





        private static Unit BdFarSpot(Battle b, int want)
        {
            var foes = DuFoes(b);
            if (foes.Count == 0) { Fail("房里没有敌人"); return null; }
            Unit t = foes[0];
            Pos bestP = new Pos(-1, -1), bestQ = bestP;
            int best = int.MaxValue;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    Pos p = new Pos(x, y);
                    if (x < 1 || (p != b.Player.Pos && !Free(b, p))) continue;
                    for (int d = want; d >= Math.Max(5, want - 1); d--)
                    {
                        Pos q = new Pos(x + d, y);
                        if (!b.Grid.InBounds(q) || (q != t.Pos && !Free(b, q))) continue;
                        if (b.Grid.RangeCells(p, q) != d || !b.CanSee(p, q)) continue;
                        int score = (want - d) * 100 + x;
                        if (score < best) { best = score; bestP = p; bestQ = q; }
                    }
                }
            if (bestP.X < 0) { Fail("找不到相距 " + want + " 格、看得见的站位"); return null; }
            t.Pos = bestQ;
            Teleport(b, bestP);
            Pos[] near = { new Pos(0, -2), new Pos(0, 2), new Pos(1, -1), new Pos(1, 1), new Pos(-1, -2), new Pos(-1, 2), new Pos(1, 0), new Pos(2, 0), new Pos(0, -1), new Pos(0, 1) };
            foreach (Unit u in foes.Where(f => f != t))
                foreach (Pos o in near)
                {
                    Pos c = new Pos(t.Pos.X + o.X, t.Pos.Y + o.Y);
                    if (!b.Grid.InBounds(c) || !Free(b, c) || b.Grid.RangeCells(bestP, c) < 4) continue;
                    u.Pos = c;
                    break;
                }
            foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down)) if (u.Brain != null) PlanSure(b, u);
            BattleView.DevRedraw();
            return t;
        }

        private static void BdGap(string slug)
        {
            _steps.Add(new Step { Slug = slug, Name = "连拍之后多等几秒（不截图）", Shot = false, Pause = 3f, Stage = () => { BdUnpin(RunSession.Current); return true; } });
        }

        private static void AddBuildsSteps()
        {

            SkCheck("builds-pierce-put", "辅助格：.22 穿甲弹", () => BdPutPierce());
            ExpEnter("den-clear-1", "穿透");
            _steps.Add(new Step
            {
                Slug = "builds-pierce-pick", Name = "两个人一前一后站成一条线，选定前面那个（不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!Gun22(b, false)) return false;
                    if (!PaLine(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(GunHand(b));
                    BattleView.DevClick(_paT1.Pos.X, _paT1.Pos.Y, false);
                    BattleView.DevSettle();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "builds-pierce", Name = "穿透：确认开枪，子弹打中前面那个、穿过去打身后那个（连拍）",
                Look = "第一帧：前面那人头顶牌子有'穿透'一行；后面：子弹到前一个人、接着飞到后一个人，两人都飘数字",
                Frames = 36, IntervalMs = 70, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _paT1 == null || _paT2 == null) return Fail("没站好");
                    BdPin(b);
                    _paFrom = b.Events.Count;
                    _paHp2 = _paT2.Hp;
                    return true;
                },
                Act = () => PaShootSure(Cur(), _paT1),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    var p = b.Events.Skip(_paFrom).Where(e => e.Type == EventType.Pierced).ToList();
                    bool ok = p.Count == 1 && p[0].TargetId == _paT2.Id && _paT2.Hp < _paHp2;
                    return (ok ? "对" : "不对") + "：穿透事件 " + p.Count + " 件；身后那人生命 " + _paHp2 + " → " + _paT2.Hp;
                }
            });
            BdGap("builds-gap2");


            SkCheck("builds-shove-put", "辅助格：撬棍", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevStartNeeds();
                if (PaPut(0, Abilities.CrowbarId) == null || PaPut(1, Abilities.EnergyDrinkId) == null) return null;
                Rules.Loadout st = RunSession.DevState;
                return (st != null && st.UtilityCrowbar ? "对" : "不对") + "：撬棍在辅助格 1 " + (st != null && st.UtilityCrowbar);
            });
            ExpEnter("den-clear-1", "推撞");
            _steps.Add(new Step
            {
                Slug = "builds-shove-pick", Name = "一个人贴着你、身后是另一个人（摆不成就是墙），推撞选上他（不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    bool person = false;
                    if (DuPryLine(b, false))
                    {
                        Unit t = _duT1;
                        Unit u2 = DuFoes(b).FirstOrDefault(u => u != t);
                        if (u2 != null)
                        {
                            u2.Pos = _duDest;
                            Pos dd; Unit bumped;
                            person = b.PryCrashes(t, out dd, out bumped) && bumped == u2;
                            ProbeLog.Line("[builds] 推撞身后站人：" + Nm(t) + " 在 " + t.Pos + "，身后 " + _duDest + " 站 " + Nm(u2) + "，规则算出撞上 " + person);
                            if (person) { u2.Pain = 0; u2.Mood = Mood.Hostile; }
                        }
                    }
                    if (!person)
                    {
                        _why = "";
                        if (!DuPryLine(b, true)) return false;
                        ProbeLog.Line("[builds] 身后站人没摆成，改撞墙");
                    }
                    _duT1.PriedRound = 0;
                    _duT1.Pain = 0;
                    DuReady(b);
                    BattleView.DevReset();
                    if (!BattleView.DevPickSkill("pry")) return Fail("底栏没有推撞按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevSettle();
                    _note = person ? "推撞：身后站人" : "推撞：身后是墙";
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "builds-shove", Name = "推撞：确认，他被推、撞上身后的人或墙（连拍）",
                Look = "第一帧：他身后一格红框、牌子写撞上；后面：他抖一下、飘撞上和疼痛，身后的人也疼",
                Frames = 36, IntervalMs = 70, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null) return Fail("没选好人");
                    _duFrom = b.Events.Count;
                    _duPain = _duT1.Pain;
                    return true;
                },
                Act = () => { BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    List<BattleEvent> ev = b.Events.Skip(_duFrom).ToList();
                    bool crash = ev.Any(e => e.Type == EventType.Pried && e.Amount == 1 && e.TargetId == _duT1.Id);
                    int hurts = ev.Count(e => e.Type == EventType.Crashed);
                    return (crash ? "对" : "不对") + "：撞上 " + crash + "；疼痛事件 " + hurts + " 件；痛 " + _duPain + " → " + _duT1.Pain + "；" + _note;
                }
            });
            BdGap("builds-gap3");


            SkCheck("builds-sneak-put", "辅助格：目标捕获装置（叠瞄准）、能量饮料", () => BdPutAux(Abilities.LaserId, null));
            ExpEnter("den-clear-1", "远程偷袭");
            _steps.Add(new Step
            {
                Slug = "builds-sneak-strip", Name = "卸下消音巢火的普通消音器（不截图，下一步装夜枭消音器）", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Gun22(b, true)) return false;
                    _paNote = RunSession.DevLoadoutStripMod(1, "silencer", true);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "builds-sneak", Name = "远程偷袭：夜枭消音 .22，一个没发现你、背对你的人，连拍开枪",
                Look = "第一帧：他背对你站着、没发现你；后面：没有火光，子弹打中他背后，飘出翻倍的数字",
                Frames = 36, IntervalMs = 70, LogTail = 6,
                Stage = () =>
                {
                    if (!PaSneakStage(true, false)) return false;
                    Battle b = Cur();
                    BattleView.DevReset();

                    foreach (Unit u in DuFoes(b))
                    {
                        u.Mood = Mood.Unaware; u.Hp = u.MaxHp;
                        u.Facing = DirUtil.Toward(b.Player.Pos, u.Pos, u.Facing);
                        if (u.Brain != null) PlanSure(b, u);
                    }
                    _bdT2 = null;
                    foreach (Pos s in b.Grid.Steps)
                    {
                        Pos c = _paT1.Pos + s;
                        if (!b.Grid.InBounds(c) || !Free(b, c) || b.Grid.Adjacent(b.Player.Pos, c) || b.Grid.RangeCells(b.Player.Pos, c) < 3 || !b.CanSee(b.Player.Pos, c)) continue;
                        _bdT2 = DuFoes(b).FirstOrDefault(u => u != _paT1);
                        if (_bdT2 == null) break;
                        _bdT2.Pos = c;
                        _bdT2.Facing = DirUtil.Toward(b.Player.Pos, c, _bdT2.Facing);
                        break;
                    }
                    int h = GunHand(b);
                    b.Player.FreeAimsUsed = 0;
                    b.Player.Hands[h].Weapon.FreeAims = Weapons.FreeAimsFor(b.Cfg, 85);
                    b.Player.Stamina = Math.Max(b.Player.Stamina, 3 * b.Cfg.AimStamina);
                    BattleView.DevSelectHand(h);
                    for (int i = 0; i < 2; i++)
                        if (!BattleView.DevDo(BattleAction.Aim(h))) return Fail("第 " + (i + 1) + " 次瞄准没成");
                    BattleView.DevSettle();
                    BdPin(b);
                    _paFrom = b.Events.Count;
                    _paHp2 = _paT1.Hp;
                    _note = "夜枭 .22 瞄准 " + b.AimLayers + " 层，目标离你 " + b.Grid.RangeCells(b.Player.Pos, _paT1.Pos) + " 格，旁边那人" + (_bdT2 != null ? Nm(_bdT2) + "离你 " + b.Grid.RangeCells(b.Player.Pos, _bdT2.Pos) + " 格" : "没摆上");
                    return true;
                },
                Act = () => PaShootSure(Cur(), _paT1),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    bool ev = b.Events.Skip(_paFrom).Any(e => e.Type == EventType.SneakAttack && e.Amount == 1);
                    bool side = _bdT2 != null && !_bdT2.Down && _bdT2.Mood == Mood.Unaware;
                    return (ev && _paT1.Down && side ? "对" : "不对") + "：偷袭事件 " + ev + "；他生命 " + _paHp2 + " → " + _paT1.Hp + "，倒下 " + _paT1.Down + "；旁边那人仍没发现 " + side + "；" + _note + "；" + _paNote;
                }
            });
            BdGap("builds-gap4");


            SkCheck("builds-dual-put", "辅助格：都放能量饮料", () => BdPutAux(null, null));
            ExpEnter("den-clear-1", "双枪");
            _steps.Add(new Step
            {
                Slug = "builds-dual-pick", Name = "两只手各一把 .22 装满配件，选好两个目标（不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    string gone;
                    GameBridge.DevMakeRoom(out gone, true);

                    ProbeLog.Line("[builds] " + RunSession.DevLoadoutClearGround());
                    for (int h = 1; h >= 0; h--)
                    {
                        string put = RunSession.DevLoadoutPut("handmade_pistol", 1, h, true);
                        ProbeLog.Line("[builds] " + (h == 0 ? "左" : "右") + "手：" + put);
                    }
                    b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    string[] mods = { "pistol_switch", "internal_springs", "trigger_group", "barrel", "match_barrel", "compensator", "grip_gel", "mag_22_ext" };
                    var fitted = new List<string>();
                    for (int h = 0; h < 2; h++)
                        foreach (string m in mods)
                        {
                            string r = RunSession.DevLoadoutFitMod(h, m);
                            if (r.Contains("装上了")) fitted.Add((h == 0 ? "左" : "右") + ":" + m);
                        }
                    b = Cur();
                    if (b == null) return false;
                    DuGunsReady(b);
                    string shots = "";
                    for (int h = 0; h < 2; h++) shots += (h == 0 ? "左手" : "右手") + (b.Player.Hands[h] != null && b.Player.Hands[h].Weapon != null ? b.Player.Hands[h].Weapon.ShotsPerAction + " 发" : "无") + " ";
                    ProbeLog.Line("[builds] 双枪装上：" + string.Join("、", fitted.ToArray()) + "；一次 " + shots);
                    _paNote = "装上 " + fitted.Count + " 件；" + shots;
                    if (!b.VolleyHands()) return Fail("装完配件后两只手不都是单手枪：" + RunSession.DevHandLine(0) + "；" + RunSession.DevHandLine(1));
                    if (!DuVolleySpot(b)) return false;

                    var crowd = DuFoes(b).Where(u => u != _duT1 && u != _duT2).ToList();
                    foreach (Unit u in crowd)
                    {
                        foreach (Unit anchor in new[] { _duT1, _duT2 })
                        {
                            bool placed = false;
                            foreach (Pos s in b.Grid.Steps)
                            {
                                Pos c = anchor.Pos + s;
                                if (!b.Grid.InBounds(c) || !Free(b, c) || b.Grid.Adjacent(b.Player.Pos, c) || !b.CanSee(b.Player.Pos, c)) continue;
                                u.Pos = c;
                                placed = true;
                                break;
                            }
                            if (placed) break;
                        }
                    }
                    DuHostile(b);
                    BattleView.DevReset();
                    if (BattleView.DevSelectHand(0) != 0) return Fail("换不到左手");
                    if (!BattleView.DevPickSkill("volley")) return Fail("底栏没有齐射按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevClick(_duT2.Pos.X, _duT2.Pos.Y, false);
                    BattleView.DevSettle();
                    _note = "双枪 " + shots;
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "builds-dual", Name = "双枪：齐射，两把枪一次打出很多发（连拍）",
                Look = "第一帧：两个目标各一块牌子、两条瞄准线；后面：两把枪的火光和子弹一连串打出去，目标飘出一串数字",
                Frames = 50, IntervalMs = 60, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null || _duT2 == null) return Fail("没选好人");
                    BdPin(b);
                    _duFrom = b.Events.Count;
                    return true;
                },
                Act = () => { BattleView.DevClick(_duT2.Pos.X, _duT2.Pos.Y, false); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    var shots = b.Events.Skip(_duFrom).Where(e => e.Type == EventType.DualShot).ToList();
                    return (shots.Count >= 2 ? "对" : "不对") + "：齐射事件 " + shots.Count + " 件；" + _paNote;
                }
            });

            SkCheck("builds-snipe-put", "辅助格：两脚架、目标捕获装置", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevStartNeeds();
                if (PaPut(0, Abilities.BipodId) == null || PaPut(1, Abilities.LaserId) == null) return null;
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.Passives == (Passive.Bipod | Passive.Laser);
                return (ok ? "对" : "不对") + "：被动 " + (st != null ? st.Passives.ToString() : "?");
            });
            ExpEnter("den-clear-1", "狙击");
            _steps.Add(new Step
            {
                Slug = "builds-snipe", Name = "狙击：右手左轮，一头是你、另一头是敌对的目标（有效射程上限），连拍：选定、瞄准一二三层、开枪",
                Look = "第一帧：没瞄准，敌人全是敌对有意图线；后面：牌子上瞄准层数和伤害一层层涨，一发子弹、他头顶飘出一个大数字",
                Frames = 100, IntervalMs = 70, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    string why = "";
                    bool got = false;
                    for (int k = 0; k < 16 && !got; k++)
                    {
                        b.Player.AP = b.Cfg.ActionPoints;
                        got = RunSession.DevHoldGunId("revolver", "兰斯维尔左轮", out why);
                        string gone;
                        if (!got && (!(why.StartsWith("地面放不下") || why.Contains("拿不出来")) || !GameBridge.DevMakeRoom(out gone, true))) break;
                    }
                    if (!got)
                    {
                        ProbeLog.Line("[builds] 左轮拿不到（" + why + "），改用 .22");
                        if (!Gun22(b, false)) return false;
                    }
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    b.Player.FreeAimsUsed = 0;
                    b.Player.Hands[h].Weapon.FreeAims = Weapons.FreeAimsFor(b.Cfg, 85);
                    DuHostile(b);
                    int rmax = b.RangeMaxFor(b.Player, b.Player.Hands[h].Weapon);
                    Unit t = BdFarSpot(b, rmax);
                    if (t == null) return false;
                    _paT1 = t;
                    if (t.Hp > 100) t.Hp = 100;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(h);
                    BattleView.DevShowAllIntents(true);
                    b.Player.Stamina = Math.Max(b.Player.Stamina, 3 * b.Cfg.AimStamina);
                    BdPin(b);
                    _paFrom = b.Events.Count;
                    _paHp2 = t.Hp;
                    _note = "右手 " + b.Player.Hands[h].Weapon.Id + "，离他 " + b.Grid.RangeCells(b.Player.Pos, t.Pos) + " 格（有效射程上限 " + rmax + "）";
                    return true;
                },

                Act = () =>
                {
                    Unit t = _paT1;
                    Battle b = Cur();
                    if (b == null || t == null) return Fail("没选好人");
                    int h = GunHand(b);
                    int token = _token;

                    Action pick = () =>
                    {
                        BattleView.DevReset();
                        BattleView.DevSelectHand(h);
                        BattleView.DevShowAllIntents(true);
                        BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    };
                    pick();
                    for (int i = 0; i < 3; i++)
                    {
                        int k = i;
                        ModHelper.Delay(NightRunMod.Id, 0.9f + 1.0f * k, () =>
                        {
                            if (token != _token || !_running || Cur() == null) return;
                            Cur().Player.AP = Cur().Cfg.ActionPoints;
                            if (!BattleView.DevDo(BattleAction.Aim(h))) ProbeLog.Line("[builds] 第 " + (k + 1) + " 次瞄准没成");
                            else ProbeLog.Line("[builds] 瞄准第 " + (k + 1) + " 层，层数 " + Cur().AimLayers);
                            ModHelper.Delay(NightRunMod.Id, 0.25f, () => { if (token == _token && _running && Cur() != null) pick(); });
                        });
                    }
                    ModHelper.Delay(NightRunMod.Id, 0.9f + 1.0f * 3 + 0.4f, () =>
                    {
                        if (token != _token || !_running || Cur() == null) return;
                        PaShootSure(Cur(), _paT1);
                    });
                    return true;
                },
                Pause = 4.6f,
                Check = () => (_paT1 != null && _paT1.Down ? "对" : "不对") + "：一枪打死 " + (_paT1 != null && _paT1.Down) + "，他生命 " + _paHp2 + " → " + (_paT1 != null ? _paT1.Hp.ToString() : "?") + "，" + _note
            });
            BdGap("builds-gap1");

            _steps.Add(new Step { Slug = "builds-end", Name = "命中改回（不截图）", Shot = false, Pause = 2.5f, Stage = () => { BdUnpin(RunSession.Current); return true; } });
        }
    }
}

namespace NightRun
{










    internal static partial class DevInspect
    {
        private static Unit _prGun, _prKnife, _prPipe;
        private static GameItem _prTipItem;

        private static void AddPromoSteps()
        {
            ExpEnter("den-core-1", "工坊介绍页素材");
            _steps.Add(new Step
            {
                Slug = "promo-tip", Name = "右手放消音巢火，在装备窗口右手格上弹原版物品提示框",
                Look = "原版提示框完整、在屏幕里；末尾'[夜行]'一段（2026-11-23 起只有三项：命中率、每次几发、伤害）各行都看得见，没被战斗窗口或别的东西挡住",
                Stage = () => PromoTip(),
                Check = () => PromoTipCheck()
            });
            _steps.Add(new Step
            {
                Slug = "promo-tip-off", Name = "收起提示框，恢复原版悬停", Shot = false,
                Stage = () => { PromoTipOff(); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "promo-shoot", Name = "贼窝核心·取货 1：你在半掩体后开一枪打中拿刀的小偷（三人已敌对、亮着意图）",
                Look = "三个小偷头上有意图图标，地上画着攻击预告；你开枪：火光、子弹、拿刀的掉血（'-N'），可能弹'呼救'",

                Frames = 22, IntervalMs = 70, LogTail = 6,
                Stage = () => PromoStage(),
                Act = () => ShootSure(_prKnife),
                Check = () => _prKnife != null && _prKnife.Hurt
                    ? "对：" + Nm(_prKnife) + "掉了血，剩 " + _prKnife.Hp + "/" + _prKnife.MaxHp
                    : "不对：" + Nm(_prKnife) + "没掉血"
            });

            _steps.Add(new Step
            {
                Slug = "promo-gap", Name = "等脚本存完上一段连拍", Shot = false, Pause = 3f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    BattleView.DevSettle();
                    BattleView.DevShowAllIntents(true);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "promo-enemy", Name = "结束回合：三个小偷依次行动（走、近战、开枪）",
                Look = "拿刀的、拿铅管的走到你旁边打你，拿铁铸10 的开枪（火光、子弹）；你掉血但没倒下；最后几张三人又亮出下一回合的意图",

                Frames = 65, IntervalMs = 70, LogTail = 12,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    b.Player.Hp = b.Player.MaxHp;
                    b.Player.States.Drop<BleedState>();
                    BattleView.DevShowAllIntents(true);
                    return true;
                },
                Act = () => BattleView.DevDo(BattleAction.EndTurn()),
                Check = () => PromoEnemyCheck()
            });
        }



        private static bool PromoTip()
        {
            Battle b = Cur();
            if (b == null) return false;
            BattleView.DevReset();
            if (!Gun22(b, true)) return false;
            GameItem it = GearWindow.ItemIn(1);
            if (it == null) return Fail("装备窗口右手格是空的：" + RunSession.DevHoldNote);
            GameItemElement el = it as GameItemElement;
            if (el == null) return Fail("右手格里的东西不是 GameItemElement");
            if (OverlayHandler.current == null) return Fail("OverlayHandler.current 为空");
            ItemTooltipHandler h = ItemTooltipHandler.current;
            if (h != null) h.Disable();
            RichText rt = el.GetTooltip();
            if (rt == null) return Fail("GetTooltip 返回空");
            UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
            UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
            OverlayHandler.current.ShowTooltip(at, tr, rt, 60);
            _prTipItem = it;
            PixelWindow w = OverlayHandler.current.GetTooltipWindow();
            ProbeLog.Line("[宣传] 提示框：" + it.identifier + "，弹在屏幕 (" + at.x.ToString("0") + "," + at.y.ToString("0") + ")，屏幕 " + UnityEngine.Screen.width + "×" + UnityEngine.Screen.height
                + "，原版悬停" + (h != null ? "已停" : "没找到 ItemTooltipHandler") + "；刚弹完 IsVisible=" + (w != null && w.IsVisible()));

            _prTipKeep = true;
            _prTipHidden = 0;
            int token = _token;
            KeepTip(token, at, tr, el, 0);
            _note = "";
            return true;
        }





        internal static string DevTip(GameItem it, out bool ok)
        {
            ok = true;
            if (it == null) { PromoTipOff(); return "提示框收起了"; }
            ok = false;
            GameItemElement el = it as GameItemElement;
            if (el == null || el.rectTransform == null) return "这件东西不在界面上，弹不出提示框（开着它所在的库存再试）";
            if (OverlayHandler.current == null) return "OverlayHandler.current 为空";
            ItemTooltipHandler h = ItemTooltipHandler.current;
            if (h != null) h.Disable();
            RichText rt = el.GetTooltip();
            if (rt == null) return "GetTooltip 返回空";
            UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
            UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
            OverlayHandler.current.ShowTooltip(at, tr, rt, 60);
            _prTipKeep = true;
            _prTipHidden = 0;
            KeepTip(_token, at, tr, el, 0);
            ok = true;
            return "基础价 " + (int)it.GetBaseValue() + (it.IsGameItemType("LUXURY_ITEM") ? "，有" : "，没有") + "奢侈品类型；提示框全文：\n" + rt.nakedText;
        }

        private static bool _prTipKeep;
        private static int _prTipHidden;
        private static int _prTipShownFrame = -100;

        private static void KeepTip(int token, UnityEngine.Vector2 at, UnityEngine.Vector2 tr, GameItemElement el, int frame)
        {
            if (!_prTipKeep || token != _token || OverlayHandler.current == null) return;

            if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
            if (ItemTooltipHandler.current != null) ItemTooltipHandler.current.Disable();
            PixelWindow w = OverlayHandler.current.GetTooltipWindow();
            if (w != null && !w.IsVisible())
            {
                _prTipHidden++;
                if (_prTipHidden <= 3) ProbeLog.Line("[宣传] 第 " + frame + " 帧提示框被收起了（第 " + _prTipHidden + " 次），再弹");
                ProbeLog.Try("宣传：再弹提示框", () => OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60));
            }
            if (w != null && w.IsVisible()) _prTipShownFrame = UnityEngine.Time.frameCount;
            ModHelper.Delay(NightRunMod.Id, 0.01f, () => KeepTip(token, at, tr, el, frame + 1));
        }

        private static string PromoTipCheck()
        {
            if (_prTipItem == null) return "不对：没有物品";
            string t = GameBridge.DevTooltipText(_prTipItem);
            PixelWindow w = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;

            bool now = w != null && w.IsVisible();
            bool kept = !now && _prTipKeep && UnityEngine.Time.frameCount - _prTipShownFrame <= 2;
            bool shown = now || kept;
            string rect = kept ? "（这一刻刚被别处收起，KeepTip 第 " + _prTipShownFrame + " 帧重弹开着）" : "";
            if (w != null && w.handler != null)
            {
                float l, r, top, bottom;
                ScreenRect(w.handler.rectTransform, out l, out r, out top, out bottom);
                rect += "；提示框在屏幕 x " + l.ToString("0") + "–" + r.ToString("0") + "、y " + top.ToString("0") + "–" + bottom.ToString("0") + "（往下为正，屏幕 "
                     + UnityEngine.Screen.width + "×" + UnityEngine.Screen.height + "）";
            }
            foreach (string line in t.Split('\n')) ProbeLog.Line("[宣传] 提示框夜行段：" + line);

            WeaponSpec pg = GameBridge.GunSpec(_prTipItem, RunSession.Config);
            bool ok = shown && t.Contains(Loc.T("nightrun.tip.gun_head")) && pg != null && t.Contains(GameBridge.GunTipValues(pg, RunSession.Config));
            return (ok ? "对" : "不对") + "：提示框" + (shown ? "开着" : "没开") + rect + "；夜行段：" + Flat(t);
        }

        private static void PromoTipOff()
        {
            _prTipKeep = false;
            ProbeLog.Line("[宣传] 收起提示框；这一张期间被别处收起 " + _prTipHidden + " 次");
            if (OverlayHandler.current != null) OverlayHandler.current.HideTooltip();
            if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = false;
            if (ItemTooltipHandler.current != null) ItemTooltipHandler.current.Enable();
        }


        private static UnityEngine.Vector2 ScreenCenter(UnityEngine.RectTransform r)
        {
            var c = new UnityEngine.Vector3[4];
            r.GetWorldCorners(c);
            UnityEngine.Camera cam = CamOf(r);
            UnityEngine.Vector2 a = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, c[0]);
            UnityEngine.Vector2 b = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            return (a + b) * 0.5f;
        }


        private static void ScreenRect(UnityEngine.RectTransform r, out float left, out float right, out float top, out float bottom)
        {
            var c = new UnityEngine.Vector3[4];
            r.GetWorldCorners(c);
            UnityEngine.Camera cam = CamOf(r);
            UnityEngine.Vector2 a = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, c[0]);
            UnityEngine.Vector2 b = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            left = a.x; right = b.x;
            top = UnityEngine.Screen.height - b.y; bottom = UnityEngine.Screen.height - a.y;
        }

        private static UnityEngine.Camera CamOf(UnityEngine.RectTransform r)
        {
            UnityEngine.Canvas sc = r.GetComponentInParent<UnityEngine.Canvas>();
            return sc != null && sc.rootCanvas.renderMode != UnityEngine.RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
        }







        private static bool PromoStage()
        {
            Battle b = Cur();
            if (b == null || !Ready(b)) return false;
            BattleView.DevReset();
            if (!Gun22(b, false)) return false;
            _prGun = _prKnife = _prPipe = null;
            foreach (Unit u in Others(b))
            {
                if (u.Gun != null && u.Gun.Weapon != null) { if (_prGun == null) _prGun = u; }
                else if (u.Def == EnemyDefs.KnifeThief) { if (_prKnife == null) _prKnife = u; }
                else if (_prPipe == null) _prPipe = u;
            }
            if (_prGun == null || _prKnife == null || _prPipe == null)
                return Fail("房里凑不齐拿枪、拿刀、拿铅管的三个人（拿枪 " + Nm(_prGun) + "、拿刀 " + Nm(_prKnife) + "、铅管 " + Nm(_prPipe) + "）");

            Pos me = new Pos(14, 5), gunAt = new Pos(8, 5), knifeAt = new Pos(10, 4), pipeAt = new Pos(10, 6);
            foreach (Pos p in new[] { me, gunAt, knifeAt, pipeAt })
                if (!b.Grid.Walkable(p) || b.BodyAt(p) != null) return Fail(p + " 不能站，布局变了");

            Unit[] who = { _prGun, _prKnife, _prPipe };
            Pos[] to = { gunAt, knifeAt, pipeAt };
            for (int i = 0; i < who.Length; i++)
            {
                Unit other = b.UnitAt(to[i]);
                if (other != null && other != who[i] && !other.IsAlly) return Fail(to[i] + " 上已经有 " + Nm(other));
            }
            b.Alarm = null;
            Teleport(b, me);
            for (int i = 0; i < who.Length; i++)
            {
                Unit u = who[i];
                u.Pos = to[i];
                u.Facing = DirUtil.Toward(u.Pos, me, u.Facing);
                u.Mood = Mood.Hostile;
                u.Hp = u.MaxHp;
                u.Pain = 0;
                u.States.Drop<BleedState>();
                u.StunTurns = 0;
            }
            HeldItem g = _prGun.Gun;
            g.Jammed = false;
            g.Loaded = System.Math.Max(1, g.Loaded);
            g.Weapon.JamPermille = 0;
            if (_prGun.SpareMags <= 0) _prGun.SpareMags = 1;
            b.Player.Hp = b.Player.MaxHp;
            b.Player.States.Drop<BleedState>();
            b.Player.AP = b.Cfg.ActionPoints;


            int hold = b.Cfg.EnemyLowHitHoldPct;
            b.Cfg.EnemyLowHitHoldPct = 0;
            try
            {
                var claimed = new HashSet<int>();
                foreach (Unit u in who)
                {
                    u.Intent = new Intent();
                    if (u.Brain != null) u.Brain.Plan(b, u, claimed);
                }
            }
            finally { b.Cfg.EnemyLowHitHoldPct = hold; }
            foreach (Unit u in who) ProbeLog.Line("[宣传] " + Nm(u) + " 在 " + u.Pos + "，意图 " + u.Intent.Kind + "，落脚 " + u.Intent.Dest);
            BattleView.DevRedraw();
            BattleView.DevShowAllIntents(true);
            _note = "";
            return true;
        }

        private static string PromoEnemyCheck()
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：没有战斗";
            var parts = new List<string>();
            foreach (Unit u in new[] { _prGun, _prKnife, _prPipe })
                if (u != null) parts.Add(Nm(u) + " 在 " + u.Pos + "，下回合意图 " + u.Intent.Kind);
            bool alive = !b.Player.Down && !b.IsOver;
            return (alive ? "对" : "不对") + "：你生命 " + b.Player.Hp + "/" + b.Player.MaxHp + (alive ? "，没倒下" : "，倒下了或房间结束") + "；" + string.Join("；", parts.ToArray());
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static void AddPromoWinSteps()
        {
            _steps.Add(new Step
            {
                Slug = "promo-win-guns", Name = "右手拿一把铁铸10（测试装备在这一组不发消音巢火，只剩一把巢火）", Shot = false, Pause = 1f,
                Stage = () =>
                {




                    _room = "win";
                    string why = "", made = "", what;
                    bool ok = false;
                    for (int i = 0; i < 16 && !ok; i++)
                    {
                        ok = RunSession.DevHoldGunId("heavy_handmade_pistol", "铁铸10", out why);
                        if (ok || !why.StartsWith("地面放不下")) break;
                        if (!GameBridge.DevMakeRoom(out what, true)) break;
                        made += (made == "" ? "" : "、") + what;
                    }
                    _note = (ok ? "右手：铁铸10" : "铁铸10 没拿上：" + why) + (made != "" ? "；为腾地方销毁了 " + made : "");
                    ProbeLog.Line("[promo-win] " + _note);
                    return ok || Fail(why);
                }
            });
            _steps.Add(new Step
            {
                Slug = "promo-board", Name = "目标板，选中贼窝（枪械保养里两把不同型号的枪，不带位置）",
                Look = "和 win-board 的 board-den 一样；右边'枪械保养'两行：'“巢火”紧凑型手枪'和'“铁铸10”手枪'，后面都不带'（地面）'",
                Stage = () =>
                {
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板（不在夜行地点？）");
                    if (!RunSession.DevBoardSelect(Sites.DenId)) return Fail("目标板选不了贼窝");
                    return true;
                },
                Check = PromoCareCheck
            });
            _steps.Add(new Step
            {
                Slug = "promo-summary", Name = "结算窗口（摆出来的），贼窝撤离：赏金 2 名、伤势 +2、第一把枪保养度 64%",
                Pause = 6f,
                Look = "和 win-summary 的 summary-den 一样；'枪械保养'两行是两把不同型号的枪，不带'（地面）'",
                Stage = () =>
                {
                    _sumCare.Clear();

                    foreach (HandOption o in RunSession.DevGuns()) if (o.Item != null && !DevSpots.OnBody(o.Item)) PackFromGround(o.Item);
                    int n = 0;
                    foreach (HandOption o in RunSession.DevCareGuns())
                    {
                        if (o == null || o.Held == null || o.Held.Weapon == null || _sumCare.ContainsKey(o.Held.Weapon)) continue;
                        _sumCare[o.Held.Weapon] = o.Held.Weapon.Care;
                        o.Held.Weapon.Care = n++ == 0 ? 640 : 1000;
                    }
                    return RunSession.DevStage("summary", 1) || Fail("摆不出结算窗口");
                },
                Check = PromoCareCheck
            });
            _steps.Add(new Step
            {
                Slug = "promo-summary-restore", Name = "把保养度改回去", Shot = false,
                Stage = () =>
                {
                    foreach (KeyValuePair<WeaponSpec, int> kv in _sumCare) kv.Key.Care = kv.Value;
                    _sumCare.Clear();
                    return true;
                }
            });
        }


        private static string PromoCareCheck()
        {
            var rows = new List<string>(RunSession.DevCareShown);
            bool ground = false;
            var names = new HashSet<string>();
            foreach (string r in rows)
            {
                if (r.Contains("地面")) ground = true;
                int i = r.IndexOf(':');
                names.Add(i > 0 ? r.Substring(0, i) : r);
            }
            bool ok = !ground && names.Count >= 2;
            return (ok ? "对" : "不对") + "：枪械保养 " + rows.Count + " 行（" + string.Join("；", rows.ToArray()) + "）";
        }
    }
}
#endif
