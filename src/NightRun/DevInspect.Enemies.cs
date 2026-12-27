#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static void AddBladeSteps()
        {
            ExpEnter("den-clear-1", "刀小偷的图");
            _steps.Add(new Step
            {
                Slug = "blade-left", Name = "贼窝清场 1 刚进门：上面拿铅管的小偷、下面拿切肉刀的小偷，都面朝左",
                Look = "下面那个小偷（拿切肉刀）手里是一把方头宽刃的剁肉刀（亮灰刃、深色柄），不是铅管；上面那个手里仍是铅管；两人同一身打扮（头套、紫围巾）；"
                     + "面朝左时整张图翻过来，刀在身子右边；头顶血格不压脑袋",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (Art.Get("nr_thief_blade") == null) return Fail("没载入 nr_thief_blade");
                    BattleView.DevReset();
                    return true;
                },
                Check = () => BladeCheck(Dir.Left)
            });
            _steps.Add(new Step
            {
                Slug = "blade-right", Name = "同一间房，两个小偷都转成面朝右",
                Look = "图不翻：刀在拿刀小偷身子左边伸出去，铅管斜在腿前；别的和上一张一样",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly && u.Def.IsThief) u.Facing = Dir.Right;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => BladeCheck(Dir.Right)
            });

            foreach (Dir d in new[] { Dir.Up, Dir.Down })
            {
                Dir want = d;
                _steps.Add(new Step
                {
                    Slug = want == Dir.Up ? "blade-up" : "blade-front", Name = "同一间房，两个小偷都转成面朝" + (want == Dir.Up ? "上（背影）" : "下（正面）"),
                    Look = want == Dir.Up ? "两人都是背影：看得到后脑和后背，看不到脸；铅管、切肉刀仍在手上；身高、脚底和侧身图一样，脚下黄箭头朝上"
                                          : "两人都是正面：脸朝镜头；铅管、切肉刀仍在手上；身高、脚底和侧身图一样，脚下黄箭头朝下",
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null) return false;
                        foreach (Unit u in b.Units)
                            if (!u.IsAlly && u.Def.IsThief) u.Facing = want;
                        BattleView.DevReset();
                        BattleView.DevRedraw();
                        return true;
                    },
                    Check = () => FacingSpriteCheck(want)
                });
            }

            _steps.Add(new Step
            {
                Slug = "blade-down", Name = "同一间房，两个小偷都倒地（昏迷）：看躺倒图",
                Look = "两个人躺在原地，不是拾荒客那张红棕衣服的躺倒图：上面那个是紫围巾头套、身边一根铅管；下面那个紫围巾头套、手边一把剁肉刀；"
                     + "大小和站着的身高差不多，亮度和站着的接近，不比站着的暗一截",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly && u.Def.IsThief) { u.Down = true; u.Body = BodyState.Unconscious; }
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    bool pipe = Art.Get("nr_thief_body") != null, blade = Art.Get("nr_thief_body_blade") != null, gun = Art.Get("nr_thief_body_gun") != null;
                    int down = 0;
                    foreach (Unit u in RunSession.Current.Units) if (!u.IsAlly && u.Down && u.Def.IsThief) down++;
                    return (pipe && blade && gun && down == 2 ? "对" : "不对") + "：倒地的小偷 " + down + " 个；nr_thief_body " + (pipe ? "载入了" : "没载入")
                         + "，_blade " + (blade ? "载入了" : "没载入") + "，_gun " + (gun ? "载入了" : "没载入");
                }
            });
        }


        private static string FacingSpriteCheck(Dir want)
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：没有战斗";
            string suffix = want == Dir.Up ? "_up" : "_down";
            int n = 0, bad = 0;
            string seen = "";
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || !u.Def.IsThief) continue;
                n++;
                string k = BattleView.DrawnKey(u.Id);
                seen += (seen == "" ? "" : "、") + u.Kind + "=" + (k ?? "没画");
                if (u.Facing != want || k == null || !k.EndsWith(suffix)) bad++;
            }
            return (n == 2 && bad == 0 ? "对" : "不对") + "：站着的小偷 " + n + " 个，没换成" + suffix + "图的 " + bad + " 个；" + seen;
        }


        private static string BladeCheck(Dir want)
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：没有战斗";
            int knife = 0, pipe = 0, wrong = 0;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                if (u.Def == EnemyDefs.KnifeThief) knife++;
                else if (u.Def == EnemyDefs.Thief) pipe++;
                else continue;
                if (u.Facing != want) wrong++;
            }
            bool ok = knife == 1 && pipe == 1 && wrong == 0 && Art.Get("nr_thief_blade") != null && Art.Get("nr_thief") != null;
            return (ok ? "对" : "不对") + "：拿刀的 " + knife + " 个、拿铅管的 " + pipe + " 个，朝向不是" + (want == Dir.Left ? "左" : "右") + "的 " + wrong + " 个；"
                 + "nr_thief_blade " + (Art.Get("nr_thief_blade") != null ? "载入了" : "没载入") + "，nr_thief " + (Art.Get("nr_thief") != null ? "载入了" : "没载入");
        }
    }
}

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static Unit _a152, _b152;

        private static void AddAlly152Steps()
        {
            ExpEnter(BigRoomSlug, "看板 152 两个小偷互扫");
            _steps.Add(Ally152Step("a-away", "两个小偷亮着横扫，你走开后结束回合", true));
            ExpEnter(BigRoomSlug, "看板 152 你不动");
            _steps.Add(Ally152Step("a-stay", "两个小偷亮着横扫，你不动结束回合", false));
        }

        private static Step Ally152Step(string slug, string name, bool leave)
        {
            int hitMin = 0, hitMax = 0, from = 0;
            return new Step
            {
                Slug = slug, Name = name,
                Look = "右栏记录里两个小偷互相打中的两句写'误伤'" + (leave ? "" : "，打你的两句照旧写'击中你'"),
                LogTail = 12,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _a152 = _b152 = null;
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly || !u.Sweeps) continue;
                        if (_a152 == null) _a152 = u;
                        else if (_b152 == null) _b152 = u;
                    }
                    if (_b152 == null) return Fail("房里不到两个会横扫的小偷");
                    BattleView.DevReset();
                    b.Player.Pos = new Pos(4, 2);
                    Ally152Sweep(_a152, new Pos(4, 3), Dir.Up);
                    Ally152Sweep(_b152, new Pos(5, 2), Dir.Left);
                    if (leave) b.Player.Pos = new Pos(1, 1);
                    hitMin = b.Cfg.HitMin; hitMax = b.Cfg.HitMax;
                    BattleView.DevRedraw();

                    b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
                    from = BattleView.DevLogCount;
                    BattleView.DevDo(BattleAction.EndTurn());
                    b.Cfg.HitMin = hitMin; b.Cfg.HitMax = hitMax;
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    if (Cur() == null) return "不对：房间没了";
                    string a = BattleView.DevName(_a152.Id), c = BattleView.DevName(_b152.Id);
                    string ab = Loc.T("nightrun.log.ally_hit", a, c), ba = Loc.T("nightrun.log.ally_hit", c, a);
                    bool first = BattleView.DevLogSince(from, ab), second = BattleView.DevLogSince(from, ba);

                    bool old = BattleView.DevLogSince(from, Loc.T("nightrun.log.enemy_hit", a, c)) || BattleView.DevLogSince(from, Loc.T("nightrun.log.enemy_hit", c, a));
                    bool you = leave || BattleView.DevLogSince(from, Loc.T("nightrun.log.enemy_hit", a, Loc.T("nightrun.log.you_obj")));
                    string got = "记录'" + ab + "'" + (first ? "有" : "没有") + "、'" + ba + "'" + (second ? "有" : "没有")
                                 + "、旧句式" + (old ? "还在" : "没有") + (leave ? "" : "、打你的那句" + (you ? "照旧" : "没有"));
                    return (first && second && !old && you ? "对：" : "不对：") + got;
                }
            };
        }

        private static void Ally152Sweep(Unit u, Pos at, Dir dir)
        {
            u.Pos = at;
            u.Facing = dir;
            u.Mood = Mood.Hostile;
            u.Intent = new Intent { Kind = IntentKind.Sweep, Dir = dir, Dest = at, TargetId = 0 };
        }
    }
}



namespace NightRun
{









    internal static partial class DevInspect
    {
        private static Unit _shBoss, _shMate;
        private static int _shFrom, _shMateHp, _shBossHp;

        private static readonly LayoutEntry ShieldRoom = new LayoutEntry
        {
            Site = LayoutCatalog.ScavSite, Name = "挡枪 · 头儿挨着一个手下、你隔 5 格", Slug = "shield-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#.P....B.....#",
                "#......b.....#",
                "#............#",
                "##############")
        };

        private static string ShLine(Battle b, string slug)
        {
            string s = slug + "：" + Nm(_shBoss) + " 在 " + _shBoss.Pos + " 生命 " + _shBoss.Hp + "/" + _shBoss.MaxHp + " 挡枪 " + _shBoss.Shields
                + " 意图 " + _shBoss.Intent.Kind + "；" + Nm(_shMate) + " 在 " + _shMate.Pos + " 生命 " + _shMate.Hp + "/" + _shMate.MaxHp + " 倒下 " + _shMate.Down
                + "；你在 " + b.Player.Pos + "；描了挡枪框 " + BattleView.DevShieldFramed;
            ProbeLog.Line("[巡检] " + s);
            return s;
        }

        private static void AddShieldSteps()
        {
            PeekEnter(ShieldRoom, "营地难关房头儿挡枪：选定、开枪、说明框、缴获");
            _steps.Add(new Step
            {
                Slug = "shield-badge", Name = "右手拿 .22，选定头儿 (7,2)；手下在 (7,3) 挨着他",
                Look = "头儿头顶命中牌子，灰字最上面一行'由打劫的拾荒者N挡下'（N 是下面那个手下的编号），伤害按那个手下算；手下脚下一圈淡紫框，和别的框分得开",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _shBoss = At(b, 7, 2);
                    _shMate = At(b, 7, 3);
                    if (_shBoss == null || !_shBoss.Shields) return Fail("(7,2) 上没有挡枪的头儿，布局变了");
                    if (_shMate == null || _shMate.Def != EnemyDefs.ScavRaider) return Fail("(7,3) 上没有手下，布局变了");
                    _shBoss.Mood = Mood.Hostile; _shMate.Mood = Mood.Hostile;
                    _shBoss.Brain.Plan(b, _shBoss, new HashSet<int>());
                    if (!Gun22(b, false)) return false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(GunHand(b));
                    BattleView.DevClick(_shBoss.Pos.X, _shBoss.Pos.Y, false);
                    _note = ShLine(b, "shield-badge") + "；牌子 '" + BattleView.DevBadgeText + "'";
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _shBoss == null) return "不对：房间没了";
                    ShotPreview v = b.PreviewShot(GunHand(b), _shBoss);
                    string badge = BattleView.DevBadgeText ?? "";
                    string row = Loc.T("nightrun.battle.row_shielded", Loc.T("nightrun.log.unit_label", Loc.T("nightrun.battle.unit_scav_raider"), _shMate.Id));
                    bool ok = v.ShieldId == _shMate.Id && badge.Contains(row) && BattleView.DevShieldFramed == _shMate.Id;
                    return (ok ? "对：" : "不对：") + "预告挡枪的是 " + v.ShieldId + "（要 " + _shMate.Id + "），伤害 " + v.Damage + "；牌子里有'" + row + "' " + badge.Contains(row)
                        + "；" + ShLine(b, "shield-badge 核对") + "；牌子 '" + badge + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "shield-fire", Name = "确认开枪（命中钉 100，连拍）：打中的子弹由手下挨",
                Look = "子弹从你飞到下面那个手下身上（不是头儿），手下头上飘扣血、血条短一截；头儿血条不动；记录有'打劫的拾荒者N被拽到身前，挡下了子弹。'",
                Frames = 30, IntervalMs = 60, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _shBoss == null) return Fail("没站好");
                    _shFrom = b.Events.Count;
                    _shMateHp = _shMate.Hp; _shBossHp = _shBoss.Hp;
                    return true;
                },
                Act = () => PaShootSure(Cur(), _shBoss),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    var ev = b.Events.Skip(_shFrom).ToList();
                    var sh = ev.Where(e => e.Type == EventType.Shielded).ToList();
                    int hitMate = ev.Count(e => e.Type == EventType.ShotHit && e.TargetId == _shMate.Id);
                    int hitBoss = ev.Count(e => e.Type == EventType.ShotHit && e.TargetId == _shBoss.Id);
                    string logPart = Loc.T("nightrun.log.shielded", "");
                    bool allShielded = sh.Count > 0 && sh.All(e => e.UnitId == _shBoss.Id && e.TargetId == _shMate.Id);

                    bool bossOk = _shMate.Down || (hitBoss == 0 && _shBoss.Hp == _shBossHp);
                    bool ok = allShielded && hitMate == sh.Count && _shMate.Hp < _shMateHp && bossOk && BattleView.DevLogHas(logPart);
                    return (ok ? "对：" : "不对：") + "挡枪事件 " + sh.Count + " 件，打中手下 " + hitMate + " 发、打中头儿 " + hitBoss + " 发；手下生命 " + _shMateHp + " → " + _shMate.Hp
                        + "，头儿生命 " + _shBossHp + " → " + _shBoss.Hp + "；记录有'" + logPart + "' " + BattleView.DevLogHas(logPart) + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
                }
            });
            _steps.Add(new Step { Slug = "shield-restore", Name = "命中改回（不截图）", Shot = false, Pause = 2.5f, Stage = () => { PaRestoreHit(RunSession.Current); return true; } });
            _steps.Add(new Step
            {
                Slug = "shield-tip", Name = "取消选定，鼠标指着头儿（他的意图重新排一次）",
                Look = "头儿两只手各拿一把枪（不是空手、不是手斧）；说明框：'挡枪：身边有同伙时，远处射来的子弹由同伙承受。'、'持有：左手“铁铸10”手枪、右手“铁铸10”手枪'、"
                     + "弹匣两把各写、意图'齐射'和'向你齐射：命中 N%，伤害 M ×4 发'；字不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _shBoss == null || _shBoss.Down) return Fail("头儿不在了");
                    BattleView.DevReset();
                    _shBoss.Brain.Plan(b, _shBoss, new HashSet<int>());
                    BattleView.DevHover(_shBoss.Pos.X, _shBoss.Pos.Y);
                    _note = ShLine(b, "shield-tip") + "；说明框 '" + BattleView.DevHoverInfo.Replace("\n", " / ") + "'";
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _shBoss == null) return "不对：房间没了";
                    string hover = BattleView.DevHoverInfo;
                    string gun = Loc.T("nightrun.battle.weapon_ironcraft");
                    string shields = Loc.T("nightrun.battle.tip_shields");
                    bool hold = hover.IndexOf(gun) >= 0 && hover.IndexOf(gun) != hover.LastIndexOf(gun);
                    ShotPreview v = b.PreviewEnemyShot(_shBoss);
                    bool volley = !(_shBoss.Intent.Kind == IntentKind.Fire) || hover.Contains(Loc.T("nightrun.battle.et_volley"));
                    bool ok = hover.Contains(shields) && hold && v.Guns == 2 && volley;
                    return (ok ? "对：" : "不对：") + "说明框有挡枪那一行 " + hover.Contains(shields) + "、持有两把 " + hold + "；开枪预告 " + v.Guns + " 把 " + v.Shots + " 发（要 2 把）"
                        + "，意图 " + _shBoss.Intent.Kind + "；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            AddTakenSteps();
            _steps.Add(new Step
            {
                Slug = "shield-loot", Name = "放倒全部，头儿两把枪设成必掉，打开缴获窗口",
                Look = "缴获窗口里两把铁铸10（揭晓前是盖着的）；枪图上叠着红点瞄准镜",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _shBoss == null) return Fail("房间没了");
                    BattleView.DevReset();
                    DevCmds.DownAll(false);
                    if (!_shBoss.Down) return Fail("头儿没倒");
                    _shBoss.LeavesGun = true; _shBoss.LeavesGun2 = true;
                    if (CaptureWindow.IsOpen) RunSession.DevCloseCapture();
                    if (!RunSession.DevOpenCapture(b)) return Fail("缴获窗口没开出来");
                    return true;
                },
                Check = () =>
                {
                    var rc = new RulesConfig();
                    int[] want = GunMods.Stats(rc.CampBossGun, rc.CampBossGunMods);
                    var guns = CaptureWindow.DevItems().Where(it => it != null && it.identifier == rc.CampBossGun).ToList();
                    var lines = new List<string>();
                    int good = 0;
                    foreach (GameItem g in guns)
                    {
                        var mods = rc.CampBossGunMods.Where(m => GameBridge.HasChild(g, m)).ToList();
                        int fp = GameBridge.Tag(g, "GUN_CURRENT_FIREPOWER_TAG"), acc = GameBridge.Tag(g, "GUN_CURRENT_ACCURACY_TAG");
                        bool gOk = mods.Count == rc.CampBossGunMods.Length && fp == want[GunMods.Fp] && acc == want[GunMods.Acc];
                        if (gOk) good++;
                        string line = rc.CampBossGun + " " + g.uniqueId + "：装着 " + string.Join("、", mods.ToArray()) + "（要 " + string.Join("、", rc.CampBossGunMods) + "）；当前火力 " + fp + " 精准度 " + acc + "（要 " + want[GunMods.Fp] + "/" + want[GunMods.Acc] + "）";
                        ProbeLog.Line("[巡检] shield-loot " + line);
                        lines.Add(line);
                    }
                    bool ok = guns.Count == 2 && good == 2;
                    return (ok ? "对：" : "不对：") + "缴获里头儿的枪 " + guns.Count + " 把（要 2），对的 " + good + " 把；" + string.Join("；", lines.ToArray());
                }
            });
            _steps.Add(new Step { Slug = "shield-close", Name = "关上缴获窗口（不截图）", Shot = false, Stage = () => { RunSession.DevCloseCapture(); return true; } });
        }


        private static void AddTakenSteps()
        {
            Func<Battle, int, bool> set = (b, hp) =>
            {
                if (b == null || _shBoss == null || _shBoss.Down || _shMate == null) return Fail("头儿或手下不在了");
                _shMate.Pos = new Pos(1, 3); _shMate.StunTurns = 9;
                _shMate.MaxHp = 999; _shMate.Hp = hp;
                DevTaker.On(_shMate.Id);
                ForceCard(b, _shBoss, CardKind.SeekFire);
                BattleView.DevReset();
                return true;
            };
            _steps.Add(new Step
            {
                Slug = "shield-taken", Name = "手下晕着、挨着你 (1,3)，指着头儿：他的枪全由手下挨",
                Look = "头儿头顶开火图标后面写'有人挡枪'，不写名字、不写伤害数，字不压到旁边的图标、不出框；说明框'向你射击'下面一行'由打劫的拾荒者N挡枪'，再下面是命中和打他的伤害，没有你的护甲那几行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!set(b, 999)) return false;
                    BattleView.DevHover(_shBoss.Pos.X, _shBoss.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _shBoss == null) return "不对：房间没了";
                    ShotTaken t = b.TakenShots(_shBoss, b.PreviewEnemyShot(_shBoss));
                    string want = Loc.T("nightrun.battle.taken", BattleView.DevName(_shMate.Id)), head = BattleView.DevHeadIcon(_shBoss), hover = BattleView.DevHoverInfo;
                    bool ok = t.All && t.Id == _shMate.Id && head.Contains(Loc.T("nightrun.battle.head_taken")) && !head.Contains("×") && hover.Contains(want);
                    return (ok ? "对：" : "不对：") + "他挨 " + t.Shots + " 发、你挨 " + t.Rest + " 发；要写'" + want + "'；头顶 '" + head + "'；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "shield-taken-some", Name = "手下只剩 1 点生命：头一发他挨，后几发打你",
                Look = "头儿头顶分两行：'前 1 发挡枪'，下面'伤害×剩下几发'；说明框写'前 1 发由打劫的拾荒者N挡枪'，命中伤害那行的发数是剩下打你的几发",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!set(b, 1)) return false;
                    BattleView.DevHover(_shBoss.Pos.X, _shBoss.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _shBoss == null) return "不对：房间没了";
                    ShotTaken t = b.TakenShots(_shBoss, b.PreviewEnemyShot(_shBoss));
                    string who = BattleView.DevName(_shMate.Id), head = BattleView.DevHeadIcon(_shBoss), hover = BattleView.DevHoverInfo;
                    int n, dmg = b.EnemyShotShown(_shBoss, b.CurrentCard(_shBoss), out n);
                    bool ok = t.Shots == 1 && t.Rest == n - 1 && t.Rest > 1 && head.Contains(Loc.T("nightrun.battle.head_taken_first", 1)) && head.Contains(dmg + "×" + t.Rest)
                        && hover.Contains(Loc.T("nightrun.battle.taken_first", who, 1));
                    return (ok ? "对：" : "不对：") + "他挨 " + t.Shots + " 发、你挨 " + t.Rest + " 发（一共 " + n + "）；头顶 '" + head + "'；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            string near = "";
            _steps.Add(new Step
            {
                Slug = "shield-taken-walk", Name = "指着 (2,4)（还挨着手下）和 (4,4)（不挨着）看落点框",
                Look = "截图是 (4,4)：'将受到攻击'那行写头儿的命中率，没有'由……挡枪'；(2,4) 那一格写'由打劫的拾荒者N挡枪'（看核对的字）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!set(b, 999)) return false;
                    BattleView.DevHover(2, 4);
                    near = BattleView.DevMovePreviewText ?? "";
                    BattleView.DevHover(4, 4);
                    return true;
                },
                Check = () =>
                {
                    string who = BattleView.DevName(_shMate.Id), want = Loc.T("nightrun.battle.name_taken", "", who), far = BattleView.DevMovePreviewText ?? "";
                    bool ok = near.Contains(want) && far.Length > 0 && !far.Contains(want);
                    return (ok ? "对：" : "不对：") + "要写'" + want + "'；(2,4) '" + near + "'；(4,4) '" + far + "'";
                }
            });
            HeldItem gun = null, gun2 = null;
            Pos bossAt = new Pos();
            _steps.Add(new Step
            {
                Slug = "shield-taken-pellets", Name = "头儿换霰弹枪站 (6,2)、手下在 (3,3) 只剩 1 点生命：一枪里两个人都挨得着",
                Look = "头儿头顶两行：'部分挡枪'，下面打你的伤害；说明框先写'部分弹丸由打劫的拾荒者N挡下'，再下面是你还会挨的命中和伤害，不是他那份的",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!set(b, 1)) return false;
                    gun = _shBoss.Gun; gun2 = _shBoss.Gun2; bossAt = _shBoss.Pos;
                    _shBoss.Gun = new HeldItem { Weapon = Weapons.Gun("shotgun", 12, 85, 75, 30, 100, 45, b.Cfg), Loaded = 6 };
                    _shBoss.Gun2 = null; _shBoss.Pos = new Pos(6, 2); _shMate.Pos = new Pos(3, 3);
                    ForceCard(b, _shBoss, CardKind.ShotgunBlast);
                    BattleView.DevReset();
                    BattleView.DevHover(_shBoss.Pos.X, _shBoss.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _shBoss == null) return "不对：房间没了";
                    ShotTaken t = b.TakenShots(_shBoss, b.PreviewEnemyShot(_shBoss));
                    string want = Loc.T("nightrun.battle.taken_part", BattleView.DevName(_shMate.Id)), head = BattleView.DevHeadIcon(_shBoss), hover = Plain(BattleView.DevHoverInfo);
                    bool ok = t.Shared && t.Id == _shMate.Id && t.Shots == 1 && t.Rest == 1 && head.Contains(Loc.T("nightrun.battle.head_taken_part")) && head.Contains("、" + t.RestRaw + "'")
                        && hover.Contains(want) && hover.Contains(t.RestPct + "%") && hover.Split((char)10).Any(l => l.Contains(Loc.T("nightrun.battle.et_damage")) && l.Contains(t.RestDamage.ToString()));
                    _shBoss.Gun = gun; _shBoss.Gun2 = gun2; _shBoss.Pos = bossAt;
                    return (ok ? "对：" : "不对：") + "他 " + t.Shots + " 枪、你 " + t.Rest + " 枪 " + t.RestPct + "% 平均 " + t.RestDamage + "、头顶要写 " + t.RestRaw + "；头顶 '" + head + "'；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            int from = 0, hp0 = 0;
            _steps.Add(new Step
            {
                Slug = "shield-taken-fire", Name = "结束回合（这一回合必中）：头儿的子弹由手下挨",
                Look = "手下掉血、你的血条不动；记录每一发先写'打劫的拾荒者N射击，由打劫的拾荒者N替你挡枪。'（后面'详情'能点）再写受到几点伤害，没有'误伤'，手下身上的字摆在背着你的一边、不压你的头顶",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!set(b, 999)) return false;
                    int lo = b.Cfg.HitMin, hi = b.Cfg.HitMax;
                    _shFrom = b.Events.Count; hp0 = b.Player.Hp;
                    from = BattleView.DevLogCount;
                    b.Cfg.HitMin = b.Cfg.HitMax = 100;
                    BattleView.DevDo(BattleAction.EndTurn());
                    b.Cfg.HitMin = lo; b.Cfg.HitMax = hi;
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _shMate == null) return "不对：房间没了";
                    var ev = b.Events.Skip(_shFrom).ToList();
                    int took = ev.Count(e => e.Type == EventType.Shielded && e.UnitId == b.Player.Id && e.TargetId == _shMate.Id);
                    int you = ev.Count(e => e.Type == EventType.EnemyShotHit && e.TargetId == b.Player.Id);
                    string boss = BattleView.DevName(_shBoss.Id), mate = BattleView.DevName(_shMate.Id);
                    string want = Loc.T("nightrun.log.shot_taken", boss, Loc.T("nightrun.log.taken", mate));
                    bool wrong = BattleView.DevLogSince(from, Loc.T("nightrun.log.ally_shot_hit", boss, mate));
                    bool ok = !wrong && took > 0 && you == 0 && _shMate.Hp < 999 && b.Player.Hp == hp0 && BattleView.DevLogSince(from, want);
                    return (ok ? "对：" : "不对：") + "替你挨 " + took + " 发、打中你 " + you + " 发；手下生命 " + _shMate.Hp + "/999，你 " + hp0 + " → " + b.Player.Hp + "；记录有'" + want + "' " + BattleView.DevLogSince(from, want) + "，还写着误伤 " + wrong;
                }
            });
            string before = "";
            _steps.Add(new Step
            {
                Slug = "shield-taken-drop", Name = "你开枪打倒替挨的手下（走真动作，不另外重画）：头儿头顶换回打你的数",
                Look = "手下倒在 (1,3)；头儿头顶没有'前 1 发挡枪'，他还要开枪的话写伤害×发数，一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!set(b, 1)) return false;
                    before = BattleView.DevHeadIcon(_shBoss);
                    bool shot = PaShootSure(b, _shMate);
                    BattleView.DevSettle();
                    PaRestoreHit(b);
                    return shot;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _shBoss == null) return "不对：房间没了";
                    string want = Loc.T("nightrun.battle.head_taken_first", 1), head = BattleView.DevHeadIcon(_shBoss);
                    ShotTaken t = b.TakenShots(_shBoss, b.PreviewEnemyShot(_shBoss));
                    int n, dmg = b.EnemyShotShown(_shBoss, b.CurrentCard(_shBoss), out n);
                    bool ok = _shMate.Down && !t.Id.HasValue && before.Contains(want) && !head.Contains(want) && head.Contains(dmg + "×" + n);
                    return (ok ? "对：" : "不对：") + "手下倒下 " + _shMate.Down + "；开枪前头顶 '" + before + "'；开枪后头顶 '" + head + "'（要写 " + dmg + "×" + n + "）";
                }
            });
        }
    }
}



namespace NightRun
{









    internal static partial class DevInspect
    {
        private static Unit _dvMeat, _dvRat;
        private static int _dvMaxHp, _dvBite, _dvAttacks;

        private static readonly LayoutEntry DevourRoom = new LayoutEntry
        {
            Site = LayoutCatalog.RatSite, Name = "肉鼠吞食 · 肉鼠贴着你、旁边一只老鼠", Slug = "devour-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#.r...RP.....#",
                "#............#",
                "##############")
        };

        private static string DvLine(Battle b, string slug)
        {
            string s = slug + "：" + Nm(_dvMeat) + " 在 " + _dvMeat.Pos + "，意图 " + _dvMeat.Intent.Kind + "，Dest " + _dvMeat.Intent.Dest + "，吃 " + _dvMeat.Intent.TargetId
                + "，吞了 " + _dvMeat.Grown + " 层，生命 " + _dvMeat.Hp + "/" + _dvMeat.MaxHp + "，咬 " + _dvMeat.AttackDamage
                + "；" + Nm(_dvRat) + " 在 " + _dvRat.Pos + " 倒下 " + _dvRat.Down + " 被吃 " + _dvRat.Eaten
                + "；画了吞食线 " + BattleView.DevDevourDrawn.Contains(_dvMeat.Id) + "，你脚下红框 " + BattleView.DevYouFramed + "，头顶图标 '" + BattleView.DevHeadIcon(_dvMeat) + "'";
            ProbeLog.Line("[巡检] " + s);
            return s;
        }

        private static void AddDevourSteps()
        {
            PeekEnter(DevourRoom, "肉鼠咬一口，下一回合吞食旁边的老鼠");
            _steps.Add(new Step
            {
                Slug = "devour-hover", Name = "肉鼠 (6,2) 贴着你 (7,2)，老鼠 (2,2) 按住不动；结束一回合让肉鼠咬一口（真规则）；下一回合它亮吞食。指着肉鼠",
                Look = "肉鼠头顶黄色张嘴图标；从肉鼠到落脚格一条暗红虚线、落脚格暗红框；落脚格到老鼠一支暗红实线箭头，老鼠脚下一圈暗红框（比'会挨打的你'暗）；你脚下没有红框；"
                     + "说明框写'吞食'和'移动至虚线框处，吞食箭头所指的老鼠，本回合不发起近战攻击'（后半句绿色）",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!DfExpertBattle(b)) return false;
                    _dvMeat = At(b, 6, 2);
                    _dvRat = At(b, 2, 2);
                    if (_dvMeat == null || _dvMeat.Def != EnemyDefs.MeatRat) return Fail("(6,2) 上没有肉鼠，布局变了");
                    if (_dvRat == null || _dvRat.Def != EnemyDefs.Rat) return Fail("(2,2) 上没有老鼠，布局变了");
                    BattleView.DevReset();

                    _dvRat.MoveCells = -10; _dvRat.AttackHit = 0; _dvRat.ChargeCells = 0;
                    _dvMeat.Mood = Mood.Hostile; _dvRat.Mood = Mood.Hostile;
                    ForceCard(b, _dvMeat, CardKind.MeatRam);
                    _dvMaxHp = _dvMeat.MaxHp; _dvBite = _dvMeat.AttackDamage;
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    BattleView.DevReset();
                    if (b.IsOver || _dvMeat.Down) return Fail("结束回合后房间结束或肉鼠倒了");
                    if (_dvMeat.Intent.Kind != IntentKind.Devour) return Fail("肉鼠没亮吞食（" + _dvMeat.Intent.Kind + "）");
                    BattleView.DevHover(_dvMeat.Pos.X, _dvMeat.Pos.Y);
                    _note = DvLine(b, "devour-hover") + "；说明框 '" + BattleView.DevHoverInfo.Replace("\n", " / ") + "'";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _dvMeat == null) return "不对：房间没了";
                    string hover = BattleView.DevHoverInfo, icon = BattleView.DevHeadIcon(_dvMeat);
                    string tip = Loc.T("nightrun.battle.intent_devour_title") + "\n" + Loc.T(_dvMeat.Intent.Dest == _dvMeat.Pos ? "nightrun.battle.tip_devour_stay" : "nightrun.battle.tip_devour");
                    bool ok = _dvMeat.Intent.Kind == IntentKind.Devour && _dvMeat.Intent.TargetId == _dvRat.Id && icon.StartsWith("nr_icon_devour ")
                        && BattleView.DevDevourDrawn.Contains(_dvMeat.Id) && !BattleView.DevYouFramed && b.IntentCells(_dvMeat).Count == 0 && Plain(hover).Contains(Plain(tip))
                        && b.MoveCost() == b.Cfg.CostOther;
                    return (ok ? "对：" : "不对：") + DvLine(b, "devour-hover 核对") + "；移动一次 " + b.MoveCost() + " 点；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "devour-help", Name = "鼠标移开，打开右栏的'?'，切到'预告'页",
                Look = "'预告'页最后两条是'窜开：……'和'吞食：肉鼠扑咬你后改为吞食老鼠以增强'（一行）；字不出框、不压最底下'再次点击问号以关闭。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _dvMeat == null) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevHelpNote().Contains("显示=True")) BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(2);
                    _note = BattleView.DevHelpNote();
                    ProbeLog.Line("[巡检] devour-help：" + _note);
                    return true;
                },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote(), body = BattleView.DevHelpBody;
                    string line = Loc.T("nightrun.battle.help_intents_devour");
                    int at = line.IndexOf('：');
                    if (at < 0) at = line.IndexOf(": ");
                    string tail = at > 0 ? line.Substring(at) : line;
                    bool ok = n.Contains("页签 预告") && n.Contains("装得下=True") && n.Contains("显示=True") && body.Contains(tail);
                    return (ok ? "对：" : "不对：") + n + "；正文里有吞食那一行 " + body.Contains(tail);
                }
            });
            _steps.Add(new Step
            {
                Slug = "devour-grown", Name = "关上'?'，结束回合：肉鼠走过去吃掉老鼠、长大一层。再指着肉鼠",
                Look = "老鼠倒在原地；肉鼠站在亮过的落脚格，图比上一张大一圈（约 1.1 倍）、不压到邻格看不清；说明框名字下面'已吞食 1 只'，生命上限 +60；"
                     + "记录最后有'肉鼠吞食了一只老鼠。'，这一回合没有肉鼠咬你的行",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _dvMeat == null || b.IsOver) return false;
                    if (BattleView.DevHelpNote().Contains("显示=True")) BattleView.DevToggleHelp();
                    _dvAttacks = b.Stats.EnemyAttacks;
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    BattleView.DevReset();
                    if (b.IsOver || _dvMeat.Down) return Fail("结束回合后房间结束或肉鼠倒了");
                    BattleView.DevHover(_dvMeat.Pos.X, _dvMeat.Pos.Y);
                    _note = DvLine(b, "devour-grown") + "；说明框 '" + BattleView.DevHoverInfo.Replace("\n", " / ") + "'";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _dvMeat == null) return "不对：房间没了";
                    string hover = BattleView.DevHoverInfo;
                    string grown = Loc.T("nightrun.battle.tip_devoured", 1);
                    string logLine = Loc.T("nightrun.log.devoured", "");
                    bool ok = _dvRat.Down && _dvRat.Eaten && _dvMeat.Grown == 1 && _dvMeat.MaxHp == _dvMaxHp + b.Cfg.MeatRatGrowHp && _dvMeat.AttackDamage == _dvBite + b.Cfg.MeatRatGrowBite
                        && b.Stats.EnemyAttacks == _dvAttacks && hover.Contains(grown) && BattleView.DevLogHas(logLine);
                    return (ok ? "对：" : "不对：") + DvLine(b, "devour-grown 核对") + "；敌人出手 " + _dvAttacks + " → " + b.Stats.EnemyAttacks
                        + "；记录有'" + logLine + "' " + BattleView.DevLogHas(logLine) + "；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
        }
    }
}



namespace NightRun
{












    internal static partial class DevInspect
    {
        private static Unit _rdRat;

        private static readonly LayoutEntry RatDashRoom = new LayoutEntry
        {
            Site = LayoutCatalog.RatSite, Name = "咬一口就窜 · 老鼠贴着你", Slug = "ratdash-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#.Pr......h..#",
                "#............#",
                "##############")
        };


        private static string RdLine(Battle b, string slug)
        {
            string s = slug + "：" + Nm(_rdRat) + " 在 " + _rdRat.Pos + "，意图 " + _rdRat.Intent.Kind + "，Dest " + _rdRat.Intent.Dest
                + "，红格 " + b.IntentCells(_rdRat).Count + " 个，画了它的虚线 " + BattleView.DevDashersDrawn.Contains(_rdRat.Id)
                + "，你脚下红框 " + BattleView.DevYouFramed + "，头顶图标 '" + BattleView.DevHeadIcon(_rdRat) + "'";
            ProbeLog.Line("[巡检] " + s);
            return s;
        }

        private static void AddRatDashSteps()
        {
            PeekEnter(RatDashRoom, "老鼠咬一口，下一回合窜开");
            _steps.Add(new Step
            {
                Slug = "ratdash-icon", Name = "老鼠 (3,2) 贴着你 (2,2) 亮追击，结束一回合让它咬一口（真规则）；下一回合它亮窜开。鼠标不指着任何格子",
                Look = "老鼠头顶是黄色的掉头箭头（和追击的黄色一样）；地上没有它的虚线和框，没有红格；记录有老鼠咬你那一行",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _rdRat = At(b, 3, 2);
                    if (_rdRat == null || !_rdRat.Pest) return Fail("(3,2) 上没有老鼠，布局变了");
                    if (!_rdRat.DashesAfterBite) return Fail("RulesConfig.RatDashAfterBite 关着");
                    BattleView.DevReset();
                    _rdRat.Mood = Mood.Hostile;
                    _rdRat.Brain.Plan(b, _rdRat, new HashSet<int>());
                    ProbeLog.Line("[巡检] ratdash：结束回合前 " + Nm(_rdRat) + " 意图 " + _rdRat.Intent.Kind + " → " + _rdRat.Intent.Dest + "，敌人出手 " + b.Stats.EnemyAttacks + " 次");
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    BattleView.DevReset();
                    if (b.IsOver || _rdRat.Down) return Fail("结束回合后房间结束或老鼠倒了");
                    _note = RdLine(b, "ratdash-icon");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null) return "不对：房间没了";
                    string icon = BattleView.DevHeadIcon(_rdRat);
                    bool ok = _rdRat.Intent.Kind == IntentKind.Dash && _rdRat.Intent.TargetId == -1 && icon.StartsWith("nr_icon_dash ") && icon.Contains("（黄")
                        && b.IntentCells(_rdRat).Count == 0 && !BattleView.DevDashersDrawn.Contains(_rdRat.Id) && !BattleView.DevYouFramed;
                    return (ok ? "对：" : "不对：") + RdLine(b, "ratdash-icon 核对");
                }
            });
            _steps.Add(new Step
            {
                Slug = "ratdash-hover", Name = "同一画面，指着老鼠",
                Look = "从老鼠到它要窜去的那一格一条暗红虚线，那一格描暗红框（没有 1、2）；没有红格、没有指向你的实线箭头、你脚下没有红框；说明框写'窜开'和'移动至虚线框处，本回合不发起近战攻击'（后半句绿色），没有'近战攻击你：命中'一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null || b.IsOver) return false;
                    if (_rdRat.Intent.Kind != IntentKind.Dash) return Fail("老鼠没亮窜开（" + _rdRat.Intent.Kind + "）");
                    if (_rdRat.Intent.Dest == _rdRat.Pos) return Fail("老鼠的窜开落脚格就是它自己那一格（被堵死），地上不画，换布局");
                    BattleView.DevHover(_rdRat.Pos.X, _rdRat.Pos.Y);
                    _note = RdLine(b, "ratdash-hover") + "；说明框 '" + BattleView.DevHoverInfo.Replace("\n", " / ") + "'；移动一次 " + b.MoveCost() + " 点";
                    ProbeLog.Line("[巡检] ratdash-hover 说明框：" + BattleView.DevHoverInfo.Replace("\n", " / "));
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null) return "不对：房间没了";
                    string hover = BattleView.DevHoverInfo;
                    bool adjacent = b.Grid.Adjacent(_rdRat.Pos, b.Player.Pos);
                    bool ok = BattleView.DevDashersDrawn.Contains(_rdRat.Id) && !BattleView.DevYouFramed && b.IntentCells(_rdRat).Count == 0
                        && hover.Contains(Loc.T("nightrun.battle.intent_dash_title")) && hover.Contains(Loc.T("nightrun.battle.tip_dash")) && !TipStrikes(hover)
                        && b.MoveCost() == b.Cfg.CostOther;
                    return (ok ? "对：" : "不对：") + RdLine(b, "ratdash-hover 核对") + "；它挨着你 " + adjacent + "，移动一次 " + b.MoveCost() + " 点（平常 " + b.Cfg.CostOther + "）"
                        + "；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ratdash-help", Name = "鼠标移开，打开右栏的'?'，切到'预告'页",
                Look = "'预告'页签亮着；最后一条'窜开：老鼠扑咬你之后（未命中也算），下一回合窜开……再下一回合照常行动'，名词浅蓝；字不出框、不压最底下'再次点击问号以关闭。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevHelpNote().Contains("显示=True")) BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(2);
                    _note = BattleView.DevHelpNote();
                    ProbeLog.Line("[巡检] ratdash-help：" + RdLine(b, "ratdash-help") + "；" + _note);
                    return true;
                },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote(), body = BattleView.DevHelpBody;
                    string line = Loc.T("nightrun.battle.help_intents_dash");
                    int at = line.IndexOf('：');
                    if (at < 0) at = line.IndexOf(": ");
                    string tail = at > 0 ? line.Substring(at) : line;
                    bool ok = n.Contains("页签 预告") && n.Contains("装得下=True") && n.Contains("显示=True") && body.Contains(tail);
                    return (ok ? "对：" : "不对：") + n + "；正文里有窜开那一行 " + body.Contains(tail);
                }
            });
            _steps.Add(new Step
            {
                Slug = "ratdash-bleed", Name = "关上'?'；你身上流血、剩 2 回合（开发直接改），指着右栏'流血'那一块",
                Look = "右栏'流血'小块下面出说明框，第一行'流血：每回合生命 -…'，第二行'剩余 2 回合。'；框不出右栏",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null || b.IsOver) return false;
                    if (BattleView.DevHelpNote().Contains("显示=True")) BattleView.DevToggleHelp();
                    b.Player.States.Put(new BleedState(true, 2));
                    BattleView.DevReset();
                    string[] names = BattleView.DevChipNames.Split('　');
                    int i = System.Array.FindIndex(names, x => x.StartsWith(Loc.T("nightrun.status.bleed")));
                    if (i < 0) return Fail("右栏没有'流血'那一块（'" + BattleView.DevChipNames + "'）");
                    string tip = BattleView.DevChipHover(i) ?? "";
                    _note = "流血剩 " + BleedState.LeftOf(b.Player.States) + " 回合；小块 '" + BattleView.DevChipNames + "'；说明框 '" + tip.Replace("\n", " / ") + "'";
                    ProbeLog.Line("[巡检] ratdash-bleed：" + _note);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string[] names = BattleView.DevChipNames.Split('　');
                    int i = System.Array.FindIndex(names, x => x.StartsWith(Loc.T("nightrun.status.bleed")));
                    string tip = i >= 0 ? BattleView.DevChipHover(i) ?? "" : "";
                    string want = Loc.TN("nightrun.status.turns_left", 2, 2);
                    string[] rows = tip.Split('\n');
                    bool ok = BleedState.Now(b.Player.States) && BleedState.LeftOf(b.Player.States) == 2 && rows.Length >= 2 && rows[1] == want;
                    return (ok ? "对：" : "不对：") + "说明框 '" + tip.Replace("\n", " / ") + "'，第二行应是 '" + want + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ratdash-gnaw", Name = "收起说明框、止血，结束回合：老鼠窜到落脚格，到了原地抖两下（不截图）",
                Look = "老鼠站到亮的那一格（路被挡就停在最近处）；敌人出手次数没变；记了一件 Gnawed；记录里没有写它的新一行；再下一回合它不再亮窜开",
                Shot = false, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null || b.IsOver) return false;
                    if (_rdRat.Intent.Kind != IntentKind.Dash) return Fail("老鼠没亮窜开（" + _rdRat.Intent.Kind + "）");
                    BattleView.DevChipLeave();
                    b.Player.States.Drop<BleedState>();
                    _rdDest = _rdRat.Intent.Dest;
                    _rdAttacks = b.Stats.EnemyAttacks;
                    _rdNoted = BattleView.DevGnawNoted;
                    _rdPlayed = BattleView.DevGnawPlayed;
                    _rdLogBefore = BattleView.DevLogTail(16);
                    ProbeLog.Line("[巡检] ratdash-gnaw：结束回合前 " + RdLine(b, "ratdash-gnaw") + "，敌人出手 " + _rdAttacks + " 次");
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.EndTurn());
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null) return "不对：房间没了";
                    int noted = BattleView.DevGnawNoted - _rdNoted, played = BattleView.DevGnawPlayed - _rdPlayed;
                    List<string> tail = BattleView.DevLogTail(6);
                    string rat = Nm(_rdRat);

                    List<string> added = NewLines(_rdLogBefore, BattleView.DevLogTail(16));
                    bool quiet = !added.Exists(l => l != null && l.Contains(rat));
                    bool ok = !_rdRat.Down && _rdRat.Pos == _rdDest && b.Stats.EnemyAttacks == _rdAttacks && noted == 1 && BattleView.DevGnawLastId == _rdRat.Id
                        && quiet && _rdRat.Intent.Kind != IntentKind.Dash;
                    string s = (ok ? "对：" : "不对：") + rat + " 现在 " + _rdRat.Pos + "（亮的落脚格 " + _rdDest + "），敌人出手 " + _rdAttacks + " → " + b.Stats.EnemyAttacks
                        + "，Gnawed 记了 " + noted + " 件、真播了抖动 " + played + " 件（快进跳过时为 0），这一回合意图 " + _rdRat.Intent.Kind
                        + "；记录最后几行 '" + string.Join(" / ", tail.ToArray()) + "'";
                    ProbeLog.Line("[巡检] " + s);
                    return s;
                }
            });
            _steps.Add(new Step
            {
                Slug = "ratdash-bleedout", Name = "给老鼠挂上流血、血改到 1（开发直接改），结束回合（不截图）",
                Look = "轮到老鼠的一开头流血扣死它：记录里有它流血掉血那一行，它还在原地，敌人出手次数没变",
                Shot = false, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rdRat == null || b.IsOver) return false;
                    _rdBattle = b;
                    _rdRat.States.Put(new BleedState(true, 0));
                    _rdRat.Hp = 1;
                    _rdDest = _rdRat.Pos;
                    _rdAttacks = b.Stats.EnemyAttacks;
                    _rdLogBefore = BattleView.DevLogTail(16);
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = _rdBattle;
                    if (b == null || _rdRat == null) return "不对：房间没了";
                    string said = Loc.T("nightrun.log.bleed_tick", "", "|").Split('|')[0];
                    bool logged = NewLines(_rdLogBefore, BattleView.DevLogTail(16)).Exists(l => l != null && l.Contains(said));
                    bool ok = _rdRat.Down && _rdRat.Pos == _rdDest && b.Stats.EnemyAttacks == _rdAttacks && logged;
                    string s = (ok ? "对：" : "不对：") + Nm(_rdRat) + " 倒下 " + _rdRat.Down + "，在 " + _rdRat.Pos + "（回合前 " + _rdDest + "），敌人出手 " + _rdAttacks + " → " + b.Stats.EnemyAttacks
                        + "，记录里有流血那一行 " + logged;
                    ProbeLog.Line("[巡检] " + s);
                    return s;
                }
            });
        }

        private static Pos _rdDest;
        private static Battle _rdBattle;
        private static int _rdAttacks, _rdNoted, _rdPlayed;
        private static List<string> _rdLogBefore = new List<string>();





        private static List<string> NewLines(List<string> before, List<string> after)
        {
            for (int d = 0; d <= before.Count; d++)
            {
                int keep = before.Count - d;
                if (keep > after.Count) continue;
                bool same = true;
                for (int i = 0; i < keep && same; i++) same = before[d + i] == after[i];
                if (same) return after.GetRange(keep, after.Count - keep);
            }
            return new List<string>(after);
        }
    }
}



namespace NightRun
{









    internal static partial class DevInspect
    {
        private static int _rkRoomsDone0, _rkShortcutWas = -1, _rkRouted, _rkBigMeat, _rkSmallMeat;
        private static string _rkShortcutKey;

        private static void RkRound(Battle b, bool killRats)
        {
            if (killRats) foreach (Unit u in b.Units.ToList()) if (!u.IsAlly && !u.Down && u.Def != EnemyDefs.MeatRat) b.DevKill(u);
            b.DevSetPlayerHp(b.Player.MaxHp);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
        }

        private static int RkEmerged(Battle b) { return b.Events.Count(e => e.Type == EventType.Emerged); }

        private static void AddRatKingSteps()
        {
            _room = "ratking";

            _steps.Add(new Step
            {
                Slug = "ratking-holes", Name = "鼠患出发进养鼠间；每回合放倒场上的普通老鼠、结束回合，直到洞里钻出 13 只以上、又亮着一个洞",
                Look = "养鼠间里两只肉鼠还在，一个鼠洞亮红（下回合从那里钻出来）；场上连肉鼠不超过 4 只；回合那一行写着洞里还有几只",
                Pause = 1f,
                Stage = () =>
                {
                    string err = GaGo(Sites.RatId);
                    if (err != null) return Fail(err);
                    if (!DfExpertRoute(Sites.RatId)) return false;
                    if (!GaEnterBoss()) return false;
                    _roomOk = true;
                    Battle b = Cur();
                    if (b == null) return false;
                    for (int i = 0; i < 120 && !b.IsOver; i++)
                    {
                        bool lit = b.Holes.Any(h => h.Pending);
                        if (RkEmerged(b) >= 13 && lit) break;
                        RkRound(b, true);
                    }
                    if (b.IsOver) return Fail("还没钻够就结束了：" + b.Outcome);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    int em = RkEmerged(b);
                    int alive = b.Units.Count(u => !u.IsAlly && !u.Down);
                    int kings = b.Units.Count(u => u.Def == EnemyDefs.MeatRat && !u.Down);
                    int dead = b.Units.Count(u => !u.IsAlly && u.Pest && u.Def != EnemyDefs.MeatRat && u.Body == BodyState.Dead && !u.Eaten);
                    bool ok = em >= 13 && b.Holes.Any(h => h.Pending) && kings == 2 && b.KingsAlive && alive <= RunSession.Config.RatMaxOnBoard && b.DeadRats() == dead;
                    return (ok ? "对" : "不对") + "：钻出 " + em + " 只，亮着的洞 " + b.Holes.Count(h => h.Pending) + "，肉鼠 " + kings + "，场上 " + alive + " 只，洞里还剩 " + b.Reinforcements
                         + "；打死普通老鼠 " + dead + "，都算掷肉 " + b.DeadRats();
                }
            });

            _steps.Add(new Step
            {
                Slug = "ratking-tip", Name = "鼠标指着一只肉鼠",
                Look = "说明框里有一行'鼠王：肉鼠全部倒下时，本区域的老鼠逃散。'，框没出画面、字没被切",
                Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit k = b == null ? null : b.Units.FirstOrDefault(u => u.Def == EnemyDefs.MeatRat && !u.Down);
                    if (k == null) return Fail("场上没有肉鼠");
                    BattleView.DevHover(k.Pos.X, k.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string tip = BattleView.DevHoverInfo;
                    return (tip.Contains(Loc.T("nightrun.battle.tip_ratking")) ? "对" : "不对") + "：说明框 '" + tip.Replace("\n", " / ") + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "ratking-routed", Name = "留几只普通老鼠在场上，放倒两只肉鼠",
                Look = "场上的老鼠全没了（没有尸体留在原地，倒下的肉鼠除外），鼠洞不再亮红；战斗记录末尾依次'肉鼠全部倒下，鼠患储藏区的老鼠四散逃走。''威胁已清除。''难关已攻克。'",
                Pause = 1.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return Fail("不在房间里");
                    for (int i = 0; i < 20 && b.Units.Count(u => !u.IsAlly && !u.Down && u.Def != EnemyDefs.MeatRat) < 2 && !b.IsOver; i++) RkRound(b, false);
                    _rkRouted = b.Units.Count(u => !u.IsAlly && !u.Down && u.Def != EnemyDefs.MeatRat);
                    foreach (Unit k in b.Units.Where(u => u.Def == EnemyDefs.MeatRat).ToList()) b.DevKill(k);
                    BattleView.DevPump();
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    string line = Loc.T("nightrun.log.rats_routed");
                    bool log = BattleView.DevLogHas(line) && BattleView.DevLogHas(Loc.T("nightrun.log.boss_cleared"));
                    int alive = b.Units.Count(u => !u.IsAlly && !u.Down);
                    var ev = b.Events.FirstOrDefault(e => e.Type == EventType.RatsRouted);
                    bool ok = _rkRouted > 0 && b.RatsRouted && b.BossCleared && alive == 0 && !b.Holes.Any(h => h.Pending) && b.Reinforcements == 0 && log && ev.Amount == _rkRouted;
                    return (ok ? "对" : "不对") + "：放倒肉鼠前场上普通老鼠 " + _rkRouted + " 只，事件记跑掉 " + ev.Amount + "；老鼠四散 " + b.RatsRouted + "，打通 " + b.BossCleared + "，还站着 " + alive
                         + "，亮着的洞 " + b.Holes.Count(h => h.Pending) + "；记录有'" + line + "'和'难关已攻克' " + log;
                }
            });

            _steps.Add(new Step
            {
                Slug = "ratking-map", Name = "离开养鼠间，回路线图（缴获窗口关掉）",
                Look = "路线图上鼠患别的房间卡片都写'已完成'（休整房照旧），检修通道的路能走；底下能撤离，提示开头是'肉鼠全部倒下，鼠患储藏区的老鼠四散逃走。'、没被切掉",
                Pause = 1.5f,
                Stage = () =>
                {
                    _rkRoomsDone0 = RunSession.DevRoomsDone;
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();

                    var order = CaptureWindow.IsOpen ? new System.Collections.Generic.List<string>(CaptureWindow.DevPlanOrder) : new System.Collections.Generic.List<string>();
                    _rkBigMeat = order.Count(x => x == RunSession.Config.MeatRatMeatId);
                    _rkSmallMeat = order.Count(x => x == RunSession.Config.RatMeatId);
                    RunSession.DevCloseCapture();
                    return RunSession.Current == null || Fail("离开不了养鼠间");
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    if (r == null) return "不对：没有路线";
                    var rooms = r.Nodes.Where(n => n.Layout != null && n.Kind != RoomKind.Rest).ToList();
                    int routed = r.Nodes.Count(n => n.Routed);
                    bool ok = r.NoAmbush && rooms.All(n => n.Done) && routed > 0 && !r.Nodes.Any(n => n.Boss && n.Routed) && r.Finished && RunSession.DevRoomsDone == _rkRoomsDone0 + 1
                              && _rkBigMeat == 2 && _rkSmallMeat >= 1 && r.RatMeatDry < RunSession.Config.RatMeatPity;
                    return (ok ? "对" : "不对") + "：缴获里生肉（标准）" + _rkBigMeat + " 块（要 2）、生肉（小）" + _rkSmallMeat + " 块（打了十几只，保底至少 1），保底计数现在 " + r.RatMeatDry + "；老鼠逃散 " + r.NoAmbush + "，房间 " + rooms.Count + " 间都做完 " + rooms.All(n => n.Done) + "（算做完的 " + routed + " 间），核心房做完 " + r.Finished
                         + "，已完成 " + _rkRoomsDone0 + " → " + RunSession.DevRoomsDone + "（只加养鼠间这一间）";
                }
            });

            _steps.Add(new Step
            {
                Slug = "ratking-reenter", Name = "进一间被算做完的房间（核心房）",
                Look = "房里没有老鼠、没有鼠洞；箱子还在；标题那一行任务写着已完成",
                Pause = 1f,
                Stage = () =>
                {
                    Route r = RunSession.DevRoute;
                    RouteNode n = r == null ? null : r.Nodes.FirstOrDefault(x => x.Core && x.Routed) ?? r.Nodes.FirstOrDefault(x => x.Routed);
                    if (n == null) return Fail("路线上没有被算做完的房间");
                    if (!RunSession.DevEnterKeepDone(n.Id)) return Fail("进不了 #" + n.Id);
                    _roomOk = true;
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    int rats = b.Units.Count(u => !u.IsAlly && u.Pest);
                    bool warn = b.Events.Any(e => e.Type == EventType.HoleWarn || e.Type == EventType.Emerged);
                    bool ok = rats == 0 && b.Holes.Count == 0 && !warn && b.WasDone && b.ObjectiveDone && b.Containers.Count > 0;
                    return (ok ? "对" : "不对") + "：老鼠 " + rats + "，鼠洞 " + b.Holes.Count + "，亮过洞 " + warn + "，开局算做完 " + b.WasDone + "，任务完成 " + b.ObjectiveDone + "，箱子 " + b.Containers.Count + " 个";
                }
            });

            MCheck("ratking-shortcut", "离开这间、结束这一趟：这张图检修通道的键写上（测完改回开跑前的值）", () =>
            {
                Route r = RunSession.DevRoute;
                if (r == null) return "不对：没有路线";
                _rkShortcutKey = r.ShortcutKey;
                if (string.IsNullOrEmpty(_rkShortcutKey)) return "不对：路线没有检修通道的键";
                _rkShortcutWas = ModHelper.GetModDataInt(NightRunMod.Id, _rkShortcutKey, 0);
                ModHelper.SetModDataInt(NightRunMod.Id, _rkShortcutKey, 0);
                bool wasOpen = r.ShortcutOpen;
                r.ShortcutOpen = false;
                if (RunSession.Current != null) { BattleView.DevDo(BattleAction.Leave()); BattleView.DevSettle(); RunSession.DevCloseCapture(); }
                RunSession.DevFinish();
                int now = ModHelper.GetModDataInt(NightRunMod.Id, _rkShortcutKey, 0);
                ModHelper.SetModDataInt(NightRunMod.Id, _rkShortcutKey, _rkShortcutWas);
                string expertKeys = DfRestoreExpertKeys();
                return (now == 1 ? "对" : "不对") + "：键 " + _rkShortcutKey + " 结束这一趟后 = " + now + "（开跑前 " + _rkShortcutWas + "、出发时开着 " + wasOpen + "，已改回）；专家攻克的键 " + expertKeys;
            });
        }
    }
}



namespace NightRun
{














    internal static partial class DevInspect
    {
        private static int _dbPrizeWas = -1, _dbClearWas = -1, _dbFrom;
        private static Unit _dbHover;
        private static Pos _dbDest;
        private static string _dbNote = "";
        private static int _dbCrates;

        private static int DbKey(string key) { return ModHelper.GetModDataInt(NightRunMod.Id, key, 0); }
        private static List<Unit> DbCarriers(Battle b) { return b.Units.Where(u => !u.IsAlly && u.Def.Carrier).ToList(); }
        private static List<Unit> DbThugs(Battle b) { return b.Units.Where(u => !u.IsAlly && u.Waylays).ToList(); }
        private static List<BattleEvent> DbSince(Battle b) { return b.Events.Skip(_dbFrom).ToList(); }

        private static void DbEndTurn(Battle b)
        {
            Ready(b);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
        }


        private static Pos DbWaylayDest(Battle b)
        {
            Pos want = new Pos(b.Entry.X + 3, b.Entry.Y);
            int cells = b.MoveCellsOf(b.Player);
            if (b.WaylayPreviewTo(want, cells).Count >= 2) return want;
            Pos best = want; int most = -1;
            foreach (Pos c in b.ReachableCells(cells))
            {
                int n = b.WaylayPreviewTo(c, cells).Count;
                if (n > most) { most = n; best = c; }
            }
            return best;
        }


        private static bool DbKnifeSpot(Battle b, out Pos spot, out Unit who)
        {
            spot = default(Pos); who = null;
            Pos keep = b.Player.Pos;
            foreach (Unit c in DbCarriers(b).Where(u => !u.Down))
            {
                List<Pos> path = b.CarrierPath(c);
                if (path == null || path.Count < 3) continue;
                for (int k = 0; k < 2; k++)
                {
                    Pos prev = k == 0 ? c.Pos : path[k - 1], cell = path[k];
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            Pos q = new Pos(cell.X + dx, cell.Y + dy);
                            if (!b.Grid.InBounds(q) || q == cell || path.Contains(q) || !Free(b, q) || b.Grid.Adjacent(q, prev) || q == prev) continue;
                            if (b.HasBackDoor && q == b.BackDoor) continue;

                            b.Player.Pos = q;
                            List<Pos> again = b.CarrierPath(c);
                            b.Player.Pos = keep;
                            if (again == null || again.Count < 2 || again[k] != cell) continue;
                            spot = q; who = c;
                            return true;
                        }
                }
            }
            return false;
        }

        private static void AddDenBossSteps()
        {
            _room = "denboss";


            _steps.Add(new Step
            {
                Slug = "denboss-route", Name = "贼窝出发（头奖存档键记下后清零）：路线图上的难关房卡片",
                Look = "旁支的死胡同里有一张卡片，标题'难关'，危险四个骷髅（比'核心'多一个）；卡片不压线、不出图",
                Pause = 1f,
                Stage = () =>
                {
                    _dbPrizeWas = DbKey(RunSession.PrizeDenKey);
                    _dbClearWas = DbKey(RunSession.BossClearedKey(Sites.DenId));
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeDenKey, 0);
                    RunSession.DevPrizeRoll = -1;
                    string err = GaGo(Sites.DenId);
                    if (err != null) return Fail(err);

                    return DfExpertRoute(Sites.DenId);
                },
                Check = () =>
                {
                    RouteNode n = GaBossNode();
                    if (n == null) return "不对：路线上没有难关房";
                    RouteNode core = RunSession.DevRoute.Nodes.FirstOrDefault(x => x.Core);
                    string title = RunSession.DevKindName(n);
                    bool ok = title == Sites.BossLabel && n.Side && core != null && n.Danger == core.Danger + Sites.BossExtraDanger && n.Danger == 4;
                    return (ok ? "对" : "不对") + "：#" + n.Id + " 卡片标题'" + title + "'，旁支 " + n.Side + "，危险 " + n.Danger + "（核心 " + (core != null ? core.Danger.ToString() : "没有")
                        + " + " + Sites.BossExtraDanger + "，要 4 个骷髅）；开跑前 prize_den = " + _dbPrizeWas + "、boss_cleared_den = " + _dbClearWas;
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-enter", Name = "进贼窝难关房「转移赃物」，指着离后门最近的搬运工",
                Look = "4 个搬运工头上一个黄色'箱子加箭头'图标；指着的那个脚下到后门一条黄虚线、后门那一格黄框，他脚下小牌子'2 回合后离开'；后门画成一扇关着的门、下沿写'后门'；"
                     + "3 个打手（1 铅管、2 切肉刀）朝着入口；说明框'搬运工N'、一行灰字说明、持有某种物资箱、'搬走'、'2 回合后从后门离开'",
                Pause = 1f,
                Stage = () =>
                {
                    if (!GaEnterBoss()) return false;
                    _roomOk = true;
                    Battle b = Cur();
                    if (b == null) return false;
                    _dbHover = DbCarriers(b).OrderBy(u => b.CarrierTurnsLeft(u)).FirstOrDefault();
                    if (_dbHover == null) return Fail("房里没有搬运工");
                    BattleView.DevReset();
                    BattleView.DevHover(_dbHover.Pos.X, _dbHover.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    List<Unit> cs = DbCarriers(b), ts = DbThugs(b);
                    int unaware = b.Units.Count(u => !u.IsAlly && !u.Down && u.Mood != Mood.Hostile);
                    var turns = cs.Select(u => b.CarrierTurnsLeft(u)).OrderBy(x => x).ToList();
                    bool turnsOk = turns.SequenceEqual(new[] { 2, 4, 5, 7 });
                    bool haul = cs.All(u => u.Intent.Kind == IntentKind.Haul && BattleView.DevHeadIcon(u).StartsWith("nr_icon_haul"));
                    string drawn;
                    BattleView.DevHaulDrawn.TryGetValue(_dbHover.Id, out drawn);
                    drawn = drawn ?? "（没画）";
                    string tag = Loc.TN("nightrun.battle.haul_tag", b.CarrierTurnsLeft(_dbHover), b.CarrierTurnsLeft(_dbHover));
                    string hover = BattleView.DevHoverInfo;
                    bool hoverOk = hover.Contains(Loc.T("nightrun.battle.unit_carrier")) && hover.Contains(Loc.T("nightrun.battle.desc_carrier")) && hover.Contains(Loc.T("nightrun.battle.intent_haul_title"));
                    bool ok = b.Boss && b.HasBackDoor && cs.Count == 4 && ts.Count == 3 && unaware == 0 && turnsOk && haul && drawn.Contains(tag) && hoverOk
                              && b.BossPrizeId == Abilities.WaylayKnifeId && b.BossPrizePct == 100;
                    return (ok ? "对" : "不对") + "：难关房 " + b.Boss + "，后门 " + (b.HasBackDoor ? b.BackDoor.ToString() : "没有") + "，搬运工 " + cs.Count + "、打手 " + ts.Count + "，不敌对的 " + unaware
                        + "；回合数 " + string.Join("、", turns.Select(x => x.ToString()).ToArray()) + "（要 2、4、5、7）；头顶 " + string.Join(" / ", cs.Select(u => "#" + u.Id + " " + BattleView.DevHeadIcon(u)).ToArray())
                        + "；指着 #" + _dbHover.Id + " 画了 " + drawn + "；头奖 " + b.BossPrizeId + " " + b.BossPrizePct + "%；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-preview", Name = "指着入口往里第三格（两个打手的拦路圈交在这里）：落点预览",
                Look = "落脚格那一格描红框、左上角红字'拦路'；说明框里一行红字'路上被拦路：挨 2 刀（打手N、打手M）'，没有'安全'那一行",
                Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _dbDest = DbWaylayDest(b);
                    BattleView.DevReset();
                    BattleView.DevHover(_dbDest.X, _dbDest.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    List<WaylayHit> hits = b.WaylayPreviewTo(_dbDest, b.MoveCellsOf(b.Player));
                    string mp = BattleView.DevMovePreviewText ?? "";
                    string want = hits.Count > 0 ? Loc.T("nightrun.battle.mp_taken", "").Trim() : "（没有）";

                    Unit stun = hits.Count > 0 ? b.Find(hits[0].UnitId) : null;
                    int stunned = -1;
                    if (stun != null) { int was = stun.StunTurns; stun.StunTurns = 1; stunned = b.WaylayPreviewTo(_dbDest, b.MoveCellsOf(b.Player)).Count; stun.StunTurns = was; }
                    int drawn = (BattleView.DevWaylayPreview ?? "").Split('|')[0].Split('#').Length - 1;
                    bool ok = hits.Count == 2 && drawn == 2 && mp.Contains(want) && !mp.Contains(Loc.T("nightrun.battle.mp_safe")) && stunned == 1;
                    return (ok ? "对" : "不对") + "：落点 " + _dbDest + "，规则层挨 " + hits.Count + " 刀（要 2）" + "，画的 '" + BattleView.DevWaylayPreview + "'；预览 '" + mp + "'；其中一个晕着时挨 " + stunned + " 刀（要 1）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-waylaid", Name = "真走过去：两个打手各拦路砍一刀",
                Look = "你停在落脚格；两个打手各朝你挥一下（和平时挥刀同一套动画）、你头上掉血数字；记录里'打手N拦路砍了你一刀。'两句，各跟一句打中或没打中",
                Pause = 1f, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    b.Player.MaxHp = b.Player.Hp = 500;
                    _dbFrom = b.Events.Count;
                    BattleView.DevDo(BattleAction.Move(_dbDest));
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    var ev = DbSince(b);
                    var w = ev.Where(e => e.Type == EventType.Waylaid).ToList();
                    int hitOrMiss = ev.Count(e => e.Type == EventType.EnemyHit || e.Type == EventType.EnemyMiss);
                    int moved = ev.Count(e => e.Type == EventType.Moved && e.UnitId == b.Player.Id);
                    int logged = w.Count(e => BattleView.DevLogHas(Loc.T("nightrun.log.waylaid", NameOf(b, e.UnitId))));
                    bool ok = w.Count == 2 && hitOrMiss >= 2 && b.Player.Pos == _dbDest && logged == 2;
                    _dbNote = "拦路 " + w.Count + " 次（" + string.Join("、", w.Select(e => "#" + e.UnitId + " 在 " + e.From).ToArray()) + "），后面打中或没打中 " + hitOrMiss + " 件，你的 Moved 拆成 " + moved + " 段，你在 " + b.Player.Pos
                        + "，生命 " + b.Player.Hp + "/" + b.Player.MaxHp + "，记录里两句都有 " + (logged == 2);
                    return (ok ? "对" : "不对") + "：" + _dbNote;
                }
            });
            MCheck("denboss-again", "同一回合走出拦路圈再走回来：不再挨刀（每人每回合最多一次）", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return "不对：不在房间里";
                Pos back = _dbDest;
                Pos outCell = new Pos(b.Entry.X + 1, b.Entry.Y);
                _dbFrom = b.Events.Count;
                BattleView.DevDo(BattleAction.Move(outCell));
                BattleView.DevSettle();
                b.Player.AP = b.Cfg.ActionPoints;
                BattleView.DevDo(BattleAction.Move(back));
                BattleView.DevSettle();
                int w = DbSince(b).Count(e => e.Type == EventType.Waylaid);
                return (w == 0 && b.Player.Pos == back ? "对" : "不对") + "：走到 " + outCell + " 再回 " + back + "，现在在 " + b.Player.Pos + "，又挨了 " + w + " 刀（要 0）";
            });


            _steps.Add(new Step
            {
                Slug = "denboss-exit", Name = "结束回合（每回合补满生命），直到有搬运工从后门出去",
                Look = "后门旁边少了一个搬运工（没有尸体留下）；记录里'搬运工N带着物资箱从后门离开了。'；别的搬运工又往后门挪了",
                Pause = 1f, LogTail = 10,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    _dbFrom = b.Events.Count;
                    foreach (Unit c in b.Units) if (Enemies.IsCarrier(c.Kind)) c.SawYou = true;
                    for (int i = 0; i < 6 && !b.IsOver; i++)
                    {
                        DbEndTurn(b);
                        if (b.Events.Skip(_dbFrom).Any(e => e.Type == EventType.CarrierLeft)) break;
                    }
                    if (b.IsOver) return Fail("房间结束了：" + b.Outcome);
                    BattleView.DevReset();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    var left = DbSince(b).Where(e => e.Type == EventType.CarrierLeft).ToList();
                    Unit u = left.Count > 0 ? b.Find(left[0].UnitId) : null;
                    bool gone = u != null && u.Down && u.Escaped && u.Body == BodyState.Fled && b.BodyAt(u.Pos) != u;
                    bool notCrate = u != null && !b.DroppedCrates.Any(c => c.UnitId == u.Id);
                    bool log = u != null && BattleView.DevLogHas(Loc.T("nightrun.log.carrier_left", NameOf(b, u.Id)));
                    int rounds = DbSince(b).Count(e => e.Type == EventType.RoundStart);

                    bool witness = u != null && !b.Masked && b.IsWitness(u);
                    bool toast = Toast.DevSaw(Loc.T("nightrun.rep.toast_witness_fled"));
                    bool ok = left.Count >= 1 && gone && notCrate && log && witness && !toast;
                    return (ok ? "对" : "不对") + "：过了 " + rounds + " 个回合，走出后门 " + left.Count + " 个（#" + string.Join("、#", left.Select(e => e.UnitId.ToString()).ToArray()) + "，从 "
                        + (left.Count > 0 ? left[0].From.ToString() : "?") + "）；离场 " + gone + "，不在地上的封箱里 " + notCrate + "，记录有那一句 " + log + "，打通 " + b.BossCleared + "；走掉的算目击者 " + witness + "、弹了提示 " + toast + "（要 False）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-knife-tip", Name = "左手拿上拦路刀，弹它的提示框",
                Look = "左手格里是拦路刀（5×2 的长刀，刀背锯齿、握把缠布），提示框标题'拦路刀'，'[夜行] 利器：伤害 38'，下面有一行'拦路：敌人在自己的回合走到你身边时，自动挥砍一次（每回合一次）'；提示框不出屏、不压别的窗口",
                Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    string why;
                    bool held = RunSession.DevHoldMelee(Abilities.WaylayKnifeId, 0, out why);
                    if (!held)
                    {

                        ProbeLog.Line("[denboss] " + RunSession.DevLoadoutClearGround());
                        held = RunSession.DevHoldMelee(Abilities.WaylayKnifeId, 0, out why);
                    }
                    if (!held) return Fail("左手拿不上拦路刀：" + why);
                    GameItem it = GearWindow.ItemIn(0);
                    if (it == null || it.identifier != Abilities.WaylayKnifeId) return Fail("左手格不是拦路刀");
                    GameItemElement el = it as GameItemElement;
                    if (el == null || OverlayHandler.current == null) return Fail("弹不了提示框");
                    ItemTooltipHandler h = ItemTooltipHandler.current;
                    if (h != null) h.Disable();
                    RichText rt = el.GetTooltip();
                    if (rt == null) return Fail("GetTooltip 返回空");
                    UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
                    UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
                    OverlayHandler.current.ShowTooltip(at, tr, rt, 60);
                    _prTipItem = it; _prTipKeep = true; _prTipHidden = 0;
                    if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
                    F21Keep(_token, at, tr, el);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    GameItem it = GearWindow.ItemIn(0);
                    string tip = it != null ? GameBridge.DevTooltipText(it) : "";
                    string line = Loc.T("nightrun.tip.waylay_knife");
                    HeldItem hand = b != null ? b.Player.Hands[0] : null;
                    WeaponSpec w = hand != null ? hand.Weapon : null;
                    bool ok = it != null && it.name == Loc.T("nightrun.item.waylay_name") && tip.Contains(line) && w != null && w.Id == Abilities.WaylayKnifeId && w.Damage == RunSession.Config.DamageWaylayKnife
                              && w.Class == WeaponClass.Blade && b.WaylayKnifeHand() == 0 && it.unitValue == 150;

                    int cells = it != null ? ModShapes.Cells(it.shape) : 0, mended = 0;
                    if (it != null)
                    {
                        it.shape = new GridShapeBuilder().SetData(new byte[] { 1, 1 }, 2).Build();
                        it.ValidateShapeState();
                        ModShapes.Fix(it);
                        mended = ModShapes.Cells(it.shape);
                    }
                    GameItem gun = DirectoryMaster.Item(ModItems.DivvyPistol, true);
                    int gunCells = gun != null ? ModShapes.Cells(gun.shape) : 0;
                    if (gun != null) gun.Destroy();

                    int scarfCells = 0;
                    var short_ = new System.Text.StringBuilder();
                    foreach (string id in ModItems.Registered)
                    {
                        GameItem x = DirectoryMaster.Item(id, true);
                        if (x != null && !x.useSpriteFromMod) { x.Destroy(); continue; }
                        int have = x != null ? ModShapes.Cells(x.shape) : 0, want = x != null ? ModShapes.Want(x) : 0;
                        if (want == 0 || have != want) short_.Append(' ').Append(id).Append(' ').Append(have).Append('/').Append(want);
                        if (id == ModItems.Headscarf) scarfCells = have;
                        if (x != null) x.Destroy();
                    }
                    ok = ok && cells == 10 && mended == 10 && gunCells == 10 && scarfCells == 4 && ModItems.Registered.Count >= 9 && short_.Length == 0;
                    return (ok ? "对" : "不对") + "：名字 '" + (it != null ? it.name : "没有") + "'，价值 " + (it != null ? it.unitValue.ToString() : "?") + "，规则 " + (w == null ? "空" : w.Id + " " + w.Class + " 伤害 " + w.Damage + " 风格 " + w.Style)
                        + "；占格 " + cells + "（要 10），改成 2 格再补 " + mended + "（要 10），分赃手枪 " + gunCells + "（要 10），头巾 " + scarfCells + "（要 4），注册的 " + ModItems.Registered.Count + " 件里和图不一致的：" + (short_.Length == 0 ? "无" : short_.ToString())
                        + "，拦路刀那只手 " + (b != null ? b.WaylayKnifeHand().ToString() : "?") + "；提示框有'" + line + "' " + tip.Contains(line) + "；提示框全文：" + tip.Replace("\n", "｜");
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-charge", Name = "回到入口，左手拦路刀，冲锋选一个打手、指着一格路上要穿过别的打手拦路圈的落脚格",
                Look = "冲的那个打手头顶牌子'冲锋 N%'，下面一行红字'路上被拦路：挨 N 刀（打手M）'，只写别的打手、不写冲的那个；路上挨刀的格子描红框、左上角'拦路'；你到落脚格一条青线、粗青框",
                Pause = 1f,
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Pos home = b.Entry;
                    if (!Free(b, home)) { Pos alt; if (!NearFree(b, b.Entry, out alt)) return Fail("入口附近没有空格"); home = alt; }
                    Teleport(b, home);
                    b.Player.AP = b.Cfg.ActionPoints; b.Player.ChargeUsed = false; b.Player.Stamina = b.Cfg.StaminaMax;
                    int cells = b.ChargeCellsOf(b.Player);
                    Unit best = null; Pos bestCell = default(Pos); int most = 0;

                    foreach (Unit t in DbThugs(b).Where(u => !u.Down && System.Math.Max(System.Math.Abs(u.Pos.X - home.X), System.Math.Abs(u.Pos.Y - home.Y)) >= 2))
                        for (int dx = -1; dx <= 1; dx++)
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                Pos c = new Pos(t.Pos.X + dx, t.Pos.Y + dy);
                                if (c == t.Pos || !b.Grid.InBounds(c) || !Free(b, c)) continue;
                                int steps;
                                if (b.PathTo(c, cells, out steps) == null) continue;
                                int n = b.WaylayPreviewTo(c, cells, t.Id).Count;
                                if (n > most) { most = n; best = t; bestCell = c; }
                            }
                    if (best == null) return Fail("找不到冲锋路上会穿过别的打手拦路圈的落脚格（打手站位：" + string.Join(" ", DbThugs(b).Where(u => !u.Down).Select(u => "#" + u.Id + u.Pos).ToArray()) + "）");
                    _dbHover = best; _dbDest = bestCell;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    if (!BattleView.DevPickSkill("charge")) return Fail("底栏没有冲锋按钮");
                    BattleView.DevClick(best.Pos.X, best.Pos.Y, false);
                    BattleView.DevHover(bestCell.X, bestCell.Y);
                    _dbNote = "你 " + home + "，冲 #" + best.Id + " " + best.Pos + "，落脚 " + bestCell;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    int cells = b.ChargeCellsOf(b.Player);
                    List<WaylayHit> hits = b.WaylayPreviewTo(_dbDest, cells, _dbHover.Id);
                    List<WaylayHit> noSkip = b.WaylayPreviewTo(_dbDest, cells);
                    string badge = BattleView.DevBadgeText ?? "";
                    string drawn = BattleView.DevChargeWaylay;
                    bool skipOk = hits.All(h => h.UnitId != _dbHover.Id);
                    bool ok = BattleView.DevChargeMode && hits.Count >= 1 && skipOk && drawn != "" && badge.Contains(Loc.T("nightrun.battle.unit_thug"));
                    return (ok ? "对" : "不对") + "：" + _dbNote + "；冲锋挨 " + hits.Count + " 刀（" + string.Join("、", hits.Select(h => "#" + h.UnitId + "@" + h.Cell).ToArray()) + "，不含冲的那个 " + skipOk
                        + "；走路去同一格挨 " + noSkip.Count + " 刀）；画的 '" + drawn + "'；牌子 '" + badge.Replace("\n", " / ") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-knife", Name = "打手放倒；站到一个搬运工这回合要走过的格子旁边，结束回合",
                Look = "搬运工走到你身边时你朝他挥一下（和平时挥刀同一套动画），他头上掉血数字；记录里'你拦路砍了搬运工N一刀。'，后面跟打中或没打中",
                Pause = 1f, LogTail = 8,
                Stage = () =>
                {
                    GnTipOff();
                    BattleView.DevReset();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    foreach (Unit t in DbThugs(b).Where(u => !u.Down)) b.DevKill(t);
                    BattleView.DevSettle();
                    Pos spot; Unit who;
                    if (!DbKnifeSpot(b, out spot, out who)) return Fail("找不到搬运工要走过的格子旁边能站的一格");
                    Teleport(b, spot);
                    _dbHover = who;
                    _dbNote = "你站到 " + spot + "，等 #" + who.Id + "（在 " + who.Pos + "，路 " + string.Join(" ", b.CarrierPath(who).Take(3).Select(p => p.ToString()).ToArray()) + "）";
                    _dbFrom = b.Events.Count;
                    DbEndTurn(b);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    var ev = DbSince(b);
                    var k = ev.Where(e => e.Type == EventType.Waylay).ToList();
                    int idx = ev.FindIndex(e => e.Type == EventType.Waylay);
                    bool follow = idx >= 0 && ev.Skip(idx + 1).Take(3).Any(e => e.Type == EventType.MeleeHit || e.Type == EventType.MeleeMiss);
                    bool log = k.Count > 0 && BattleView.DevLogHas(Loc.T("nightrun.log.waylay", NameOf(b, k[0].TargetId)));
                    bool ok = k.Count == 1 && follow && log;
                    return (ok ? "对" : "不对") + "：" + _dbNote + "；拦路刀砍了 " + k.Count + " 刀（要 1，一个敌人回合只砍一次）" + (k.Count > 0 ? "，砍的 #" + k[0].TargetId + "，在 " + k[0].To : "")
                        + "，后面跟打中或没打中 " + follow + "，记录有那一句 " + log;
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-crates", Name = "放倒两个还站着的搬运工（留一个，房间不结束），指着其中一个倒下的那一格",
                Look = "倒下的搬运工那几格地上各一只箱子（带子、挂锁的红箱子，和房里贼窝的箱子样子不同、一样大），躺着的人压在箱子上面、没被箱子盖住；"
                     + "说明框先一句倒地，下面'某某物资箱'（粗体）、'掉在地上，离开此处后放入缴获。'",
                Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    var alive = DbCarriers(b).Where(u => !u.Down).ToList();
                    if (alive.Count < 2) return Fail("还站着的搬运工只有 " + alive.Count + " 个，放倒了房间就结束");
                    foreach (Unit c in alive.Take(System.Math.Min(2, alive.Count - 1))) b.DevKill(c);
                    BattleView.DevPump();
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    List<DroppedCrate> on = b.DroppedCrates;
                    if (on.Count == 0) return Fail("地上没有封箱");
                    BattleView.DevReset();
                    BattleView.DevHover(on[0].Cell.X, on[0].Cell.Y);
                    _dbDest = on[0].Cell;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    List<DroppedCrate> on = b.DroppedCrates;
                    bool drawn = on.All(c => BattleView.DevCratesDrawn.Contains(c.Cell)) && BattleView.DevCratesDrawn.Count == on.Count;
                    string hover = BattleView.DevHoverInfo ?? "";
                    DroppedCrate first = on.FirstOrDefault(c => c.Cell == _dbDest);
                    string tip = Loc.T("nightrun.battle.tip_dropped_crate", BattleView.CrateName(first.Id) ?? Loc.T("nightrun.battle.crate_any"));
                    bool ok = on.Count >= 1 && drawn && hover.Contains(tip);
                    return (ok ? "对" : "不对") + "：地上封箱 " + on.Count + " 只（" + string.Join("、", on.Select(c => c.Id + "@" + c.Cell).ToArray()) + "），画了 "
                        + string.Join(" ", BattleView.DevCratesDrawn.Select(p => p.ToString()).ToArray()) + "；指着 " + _dbDest + " 的说明 '" + hover.Replace("\n", " / ") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "denboss-capture", Name = "放倒剩下的人（头奖第一次必掉），离开回路线图：缴获窗口",
                Look = "路线图上开着'缴获'窗口：左上第一格是拦路刀（5×2 的长刀），后面是几只原版物资箱（封着的箱子图），每只都在窗口格子里；图不出格、不被别的东西压住",
                Pause = 1.5f,
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null) return false;
                    DevCmds.DownAll(false);
                    BattleView.DevSettle();
                    _dbCrates = b.DroppedCrates.Count;
                    _dbNote = "打通 " + b.BossCleared + "，掷过 " + b.BossPrizeJudged + "，掉了 " + b.BossPrizeWon + "，地上的封箱 " + _dbCrates + " 只（"
                        + string.Join("、", b.DroppedCrates.Select(c => c.Id).ToArray()) + "），记录有'" + Loc.T("nightrun.log.boss_prize", Loc.T("nightrun.item.waylay_name")) + "' "
                        + BattleView.DevLogHas(Loc.T("nightrun.log.boss_prize", Loc.T("nightrun.item.waylay_name")));
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    _roomOk = false;
                    return true;
                },
                Check = () =>
                {
                    List<string> order = CaptureWindow.IsOpen ? new List<string>(CaptureWindow.DevPlanOrder) : new List<string>();
                    bool first = order.Count > 0 && order[0] == Abilities.WaylayKnifeId;
                    int key = DbKey(RunSession.PrizeDenKey), clear = DbKey(RunSession.BossClearedKey(Sites.DenId));
                    bool crates = RunSession.DevCratesSpawned.Count == _dbCrates && _dbCrates >= 1;

                    int noRoom = CaptureWindow.IsOpen ? CaptureWindow.DevNoRoom : -1;
                    bool fit = _dbCrates >= 2 && noRoom == 0;
                    bool ok = first && key == 1 && clear == 1 && crates && fit && _dbNote.Contains("掉了 True");
                    return (ok ? "对" : "不对") + "：" + _dbNote + "；缴获窗口开着 " + CaptureWindow.IsOpen + "，格子 " + CaptureWindow.DevGridSize
                        + "，放不下的 " + noRoom + " 件（要 0，封箱要 2 只以上）" + "，出场顺序 " + (order.Count == 0 ? "（空）" : string.Join("、", order.ToArray()))
                        + "；生成的封箱 " + RunSession.DevCratesSpawned.Count + " 只（" + string.Join("、", RunSession.DevCratesSpawned.ToArray()) + "），缴获共 " + RunSession.DevCaptureCount + " 件"
                        + "；prize_den = " + key + "，boss_cleared_den = " + clear;
                }
            });

            MCheck("denboss-cleanup", "收尾：关缴获窗口，两个存档键改回开跑前的值", () =>
            {
                GnTipOff();
                RunSession.DevCloseCapture();
                RunSession.DevAbandonRoom();
                if (_dbPrizeWas >= 0) ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeDenKey, _dbPrizeWas);
                if (_dbClearWas >= 0) ModHelper.SetModDataInt(NightRunMod.Id, RunSession.BossClearedKey(Sites.DenId), _dbClearWas);
                return "对：prize_den 改回 " + DbKey(RunSession.PrizeDenKey) + "，boss_cleared_den 改回 " + DbKey(RunSession.BossClearedKey(Sites.DenId)) + "；专家攻克的键 " + DfRestoreExpertKeys()
                     + "；封箱能用钥匙卡在店里打开、X 射线扫描仪能看：要回店操作，留给大 QA";
            });
        }


        private static bool NearFree(Battle b, Pos at, out Pos found)
        {
            found = at;
            for (int r = 1; r <= 4; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        Pos p = new Pos(at.X + dx, at.Y + dy);
                        if (System.Math.Max(System.Math.Abs(dx), System.Math.Abs(dy)) != r || !b.Grid.InBounds(p) || !Free(b, p)) continue;
                        found = p;
                        return true;
                    }
            return false;
        }


        private static string NameOf(Battle b, int id)
        {
            Unit u = b.Find(id);
            if (u == null) return Loc.T("nightrun.log.unit_unknown");
            string kind = u.Def.Carrier ? Loc.T("nightrun.battle.unit_carrier") : u.Waylays ? Loc.T("nightrun.battle.unit_thug") : u.Def.IsThief ? Loc.T("nightrun.battle.unit_thief") : Loc.T("nightrun.battle.unit_enemy");
            return Loc.T("nightrun.log.unit_label", kind, u.Id);
        }
    }
}



namespace NightRun
{










    internal static partial class DevInspect
    {
        private static Unit _cdU, _cdV, _cdW;
        private static Pos _cdBlind, _cdBlindFrom;
        private static readonly List<Pos> _cdBlindWall = new List<Pos>();

        private static readonly LayoutEntry CardsRatRoom = new LayoutEntry
        {
            Site = LayoutCatalog.RatSite, Name = "意图卡 · 养鼠间：一只老鼠", Slug = "cards-rat-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "############",
                "#..........#",
                "#....r..P..#",
                "#..........#",
                "#..........#",
                "############")
        };

        private static readonly LayoutEntry CardsDenRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "意图卡 · 贼窝：两个小偷", Slug = "cards-den-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#....t....P..#",
                "#............#",
                "#.......t....#",
                "#............#",
                "##############")
        };

        private static readonly LayoutEntry CardsCampRoom = new LayoutEntry
        {
            Site = LayoutCatalog.ScavSite, Name = "意图卡 · 营地：拾荒客、拿枪的、肉鼠", Slug = "cards-camp-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "################",
                "#..............#",
                "#..............#",
                "#...s..........#",
                "#.......P....g.#",
                "#..............#",
                "#.....R........#",
                "#..............#",
                "################")
        };


        private static string CdLine(Battle b, Unit u, string slug)
        {
            string drawn;
            BattleView.DevCardDrawn.TryGetValue(u.Id, out drawn);
            string s = slug + "：" + Nm(u) + " 在 " + u.Pos + " 意图 " + u.Intent.Kind + " 卡 " + u.Intent.Card + "；淡红 " + BattleView.DevTintReach + " 暗红 " + BattleView.DevTintRing
                + " 深红 " + BattleView.DevTintWindUp + " 红格 " + BattleView.DevTintThreat + "；画 '" + drawn + "'；你脚下红框 " + BattleView.DevYouFramed
                + "；头顶 '" + BattleView.DevHeadIcon(u) + "'";
            ProbeLog.Line("[巡检] " + s);
            return s;
        }


        private static string CdHoverCheck(Battle b, Unit u, string slug, string icon)
        {
            if (b == null || u == null) return "不对：房间没了";
            List<Pos> reach = b.CardReach(u), threat = b.CardThreat(u);
            bool reaches;
            Pos land = b.CardLanding(u, b.Player.Pos, out reaches);
            string drawn, hover = BattleView.DevHoverInfo;
            BattleView.DevCardDrawn.TryGetValue(u.Id, out drawn);
            drawn = drawn ?? "";
            string line2 = Loc.T(b.CardHitsYou(u) ? "nightrun.card.tip_hits" : "nightrun.card.tip_safe");
            bool ok = reach.Count > 0 && BattleView.DevTintReach == reach.Count && BattleView.DevTintRing == threat.Count - reach.Count
                && drawn.Contains("锥 ") && drawn.Contains("红框 " + land + (reaches ? " 亮" : " 暗")) && BattleView.DevYouFramed == reaches
                && BattleView.DevCardText(u).Contains(line2) && !hover.Contains(line2) && TipStrikes(hover) && BattleView.DevHeadIcon(u).StartsWith(icon)
                && BattleView.DevHeadIcon(u).Contains(BattleView.DevActMove(b.CardMove(u)));
            return (ok ? "对：" : "不对：") + CdLine(b, u, slug + " 核对") + "；规则层 锥里走得到 " + reach.Count + " 格、外扩后 " + threat.Count + " 格、落脚 " + land + " 打得到 " + reaches
                + "；说明框 '" + hover.Replace("\n", " / ") + "'";
        }


        private static readonly Dictionary<string, string> CdEnWords = new Dictionary<string, string>
        {
            { "撕咬", "Tear" },
            { "割伤", "Slash" },
            { "服药强攻", "Dosed Assault" },
            { "挥击", "Swing" },
            { "定点连射", "Pinning Fire" },
            { "连续射击", "Double Tap" },
            { "游走射击", "Shoot and Move" },
            { "扑压", "Crush" },
            { "定点轰击", "Pinning Blast" },
            { "连续轰击", "Double Blast" },
            { "扑击", "Pounce" },
            { "全力一击", "All-Out Strike" },
            { "迟疑", "Hesitate" },
            { "定点射击", "Pinpoint Shot" },
            { "[近战]", "[Melee]" },
            { "[智能]", "[Smart]" },
            { "[蓄力]", "[Charge-up]" },
            { "[射击]", "[Ranged]" },
            { "[锁定范围]", "[Locked Area]" },
            { "走 2", "move 2" },
            { "走 3", "move 3" },
            { "走 3 · 打 10", "move 3 · dmg 10" },
            { "下回合", "next turn" },
            { "下回合 · 走 3 · 打 20", "next turn · move 3 · dmg 20" },
            { "下回合 · 走 5 · 打 ", "next turn · move 5 · dmg " },
            { "下回合 · 2 发", "next turn · 2 shots" },
            { "2 发 · 每发打 ", "2 shots · dmg " },
            { "命中 +15", "hit +15" },
            { "命中必定流血", "Always causes bleeding on hit" },
            { "不受锥形范围限制", "Not limited to the cone" },
            { "3 回合内每次受到的伤害 -10，疼痛不增加", "For 3 turns, each hit it takes -10 damage, no pain" },
            { "分 2 次射击", "Fires 2 separate times" },
            { "射击后移动 1 格，再射击一次", "After firing, moves 1 cell and fires again" },
            { "42 度、4 格内霰弹射击", "Fires a shotgun blast into a 42° arc up to 4 tiles" },
            { "连续射击 2 次", "Fires 2 times in a row" },
            { "仅攻击锁定的一格", "Only attacks the locked cell" },
            { "本回合不移动、不攻击", "Does not move or attack this turn" },
            { "按你当前的位置，本回合将攻击你", "From your current position, it will attack you this turn" },
            { "按你当前的位置，本回合无法攻击到你", "From your current position, it cannot reach you this turn" },
            { "按你当前的位置，下回合将攻击你", "From your current position, it will attack you next turn" },
        };

        private static bool CdEnglish { get { return Loc.OneFormsAvailable != null && Loc.OneFormsAvailable(); } }


        private static string CdWord(string zh) { string en; return CdEnglish && CdEnWords.TryGetValue(zh, out en) ? en : zh; }






        private static Step CdTipStep(string slug, string name, string look, Func<Unit> who, params string[] want)
        {
            return new Step
            {
                Slug = slug, Name = name, Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit u = who();
                    if (b == null || u == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevIconEnter(u)) return Fail(Nm(u) + "头顶没有图标");
                    _note = slug + "：小卡 '" + (BattleView.DevStatusTip ?? "").Replace("\n", " / ") + "'；左边图标 '" + BattleView.DevCardTipIcons + "'";
                    ProbeLog.Line("[巡检] " + _note);
                    return true;
                },
                Check = () =>
                {
                    Unit u = who();
                    string tip = BattleView.DevStatusTip ?? "";
                    var miss = new List<string>();
                    foreach (string s in want) if (!tip.Contains(CdWord(s))) miss.Add(CdWord(s));
                    bool teach = tip.Contains("打空") || tip.Contains("躲") || tip.Contains("点击") || tip.Contains("Click") || tip.Contains("dodge");
                    string head = BattleView.DevHeadIcon(u), icons = BattleView.DevCardTipIcons ?? "";
                    bool iconOk = icons != "" && head.StartsWith(icons + " ");
                    bool ok = miss.Count == 0 && !teach && iconOk && tip.Length > 0 && tip[0] != '\u0001';
                    return (ok ? "对：" : "不对：") + "小卡 '" + tip.Replace("\n", " / ") + "'" + (miss.Count > 0 ? "；缺 '" + string.Join("'、'", miss.ToArray()) + "'" : "")
                        + (teach ? "；写了教学" : "") + "；左边图标 '" + icons + "'，头顶 '" + head + "'";
                }
            };
        }

        private static void AddCardsSteps()
        {
            MCheck("cards-names", "控制台 card 指令认得出连续射击、游走射击（看板 560）", () =>
            {
                string all;
                foreach (CardKind k in new[] { CardKind.DoubleTap, CardKind.RunGun })
                    if (DevCmds.ParseCard(BattleView.CardName(k), out all) != k || DevCmds.ParseCard(k.ToString(), out all) != k) return "不对：认不出 " + k + "（" + BattleView.CardName(k) + "）";
                return "对：两张都认得出";
            });

            PeekEnter(CardsRatRoom, "意图卡：指着亮撕咬的老鼠");
            _steps.Add(new Step
            {
                Slug = "cards-rat-hover", Name = "老鼠 (5,2) 亮撕咬（走 3，必流血），你在 (8,2)；指着老鼠",
                Look = "老鼠头顶靴子 3、剑加伤害、血滴；两条黄线从老鼠出发朝你张开（左右各 45 度）；锥里走得到的格子淡红、外面一圈暗红；(7,2) 亮红框、你脚下红框；"
                     + "没有虚线、没有'1''2'；说明框红字'近战攻击你'，下面命中、伤害各列几项",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _cdU = At(b, 5, 2);
                    if (_cdU == null || _cdU.Def != EnemyDefs.Rat) return Fail("(5,2) 上没有老鼠，布局变了");
                    ForceCard(b, _cdU, CardKind.RatTear);
                    BattleView.DevReset();
                    BattleView.DevHover(_cdU.Pos.X, _cdU.Pos.Y);
                    _note = CdLine(b, _cdU, "cards-rat-hover");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (_cdU == null || _cdU.Intent.Card != CardKind.RatTear || _cdU.Intent.Kind != IntentKind.Pursue) return "不对：老鼠没亮撕咬（" + (_cdU == null ? "没有" : _cdU.Intent.Kind + " " + _cdU.Intent.Card) + "）";
                    return CdHoverCheck(b, _cdU, "cards-rat-hover", "nr_icon_pursue+nr_icon_bleed");
                }
            });
            _steps.Add(CdTipStep("cards-tip-rat", "同一只老鼠，鼠标指着它头顶的意图图标",
                "老鼠头顶上方一张横的小卡：左边方框里放大的黄色虚线箭头、右下角血滴；右边粗字'撕咬'、青字'[近战] [智能]'、'走 3 · 打 10'、'命中必定流血'；底下红字'按你当前的位置，本回合将攻击你'；"
                + "老鼠自己的大说明框不出", () => _cdU,
                "撕咬", "[近战]", "[智能]", "走 3 · 打 10", "命中必定流血", "按你当前的位置，本回合将攻击你"));


            PeekEnter(CardsDenRoom, "意图卡：指着小偷、扒窃、卡特尔、拖住");
            _steps.Add(new Step
            {
                Slug = "cards-den-hover", Name = "小偷 (5,2) 亮割伤（走 3），你在 (10,2)，走不到你身边；指着他",
                Look = "小偷头顶靴子 3、剑加伤害、血滴；锥两条黄边朝你；淡红、暗红一片；(8,2) 暗红框（打不到）、你脚下没有红框；"
                     + "说明框'近战攻击你'那一段整段灰",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _cdU = At(b, 5, 2);
                    _cdV = At(b, 8, 4);
                    if (_cdU == null || _cdV == null) return Fail("(5,2) 或 (8,4) 上没有小偷，布局变了");
                    ForceCard(b, _cdU, CardKind.Slash);
                    ForceCard(b, _cdV, CardKind.Pursue);
                    BattleView.DevReset();
                    BattleView.DevHover(_cdU.Pos.X, _cdU.Pos.Y);
                    _note = CdLine(b, _cdU, "cards-den-hover");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (_cdU == null || _cdU.Intent.Card != CardKind.Slash) return "不对：小偷没亮割伤";
                    bool r;
                    b.CardLanding(_cdU, b.Player.Pos, out r);
                    if (r) return "不对：摆法里他应该走不到你身边";
                    return CdHoverCheck(b, _cdU, "cards-den-hover", "nr_icon_pursue+nr_icon_bleed");
                }
            });
            _steps.Add(CdTipStep("cards-tip-den", "同一个小偷，鼠标指着他头顶的意图图标",
                "横的小卡：放大的虚线箭头 + 血滴；'割伤'、'[近战] [智能]'、'走 3 · 打 10'、'命中必定流血'；底下灰字'按你当前的位置，本回合无法攻击到你'", () => _cdU,
                "割伤", "[近战]", "[智能]", "走 3 · 打 10", "命中必定流血", "按你当前的位置，本回合无法攻击到你"));
            _steps.Add(new Step
            {
                Slug = "cards-snatch", Name = "小偷 (8,4) 亮扒窃（走 3），你包里有一卷绷带和一份食物；指着他",
                Look = "小偷头顶靴子 3、伸着的手；锥和淡红；(9,3) 亮红框；小卡写'将偷走：…'（你包里原版价最高的那件）；说明框没有'近战攻击你'那一段",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdV == null || !Ready(b)) return false;
                    if (b.Player.Items[(int)ItemKind.BasicBandage] <= 0) b.Player.Items[(int)ItemKind.BasicBandage] = 1;
                    if (b.Player.Items[(int)ItemKind.Food] <= 0) b.Player.Items[(int)ItemKind.Food] = 1;
                    b.StealFilter = null;
                    ForceCard(b, _cdV, CardKind.Snatch);
                    BattleView.DevReset();
                    BattleView.DevHover(_cdV.Pos.X, _cdV.Pos.Y);
                    _note = CdLine(b, _cdV, "cards-snatch") + "；偷 " + b.StealTarget();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdV == null) return "不对：房间没了";
                    int k = b.StealTarget();
                    string hover = BattleView.DevHoverInfo;
                    string steal = k >= 0 ? Loc.T("nightrun.card.tip_steal", ItemKinds.Name((ItemKind)k)) : "（没有）";
                    bool r;
                    Pos land = b.CardLanding(_cdV, b.Player.Pos, out r);
                    string drawn;
                    BattleView.DevCardDrawn.TryGetValue(_cdV.Id, out drawn);
                    bool ok = _cdV.Intent.Kind == IntentKind.Snatch && _cdV.Intent.Card == CardKind.Snatch && k >= 0 && r && BattleView.DevCardText(_cdV).Contains(steal)
                        && BattleView.DevCardText(_cdV).Contains(Loc.T("nightrun.card.tip_steal_reach")) && !TipStrikes(hover)
                        && BattleView.DevHeadIcon(_cdV).StartsWith("nr_icon_snatch") && (drawn ?? "").Contains("红框 " + land + " 亮");
                    return (ok ? "对：" : "不对：") + CdLine(b, _cdV, "cards-snatch 核对") + "；偷 '" + steal + "'；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cards-cartel-hover", Name = "把 (5,2) 的小偷换成卡特尔拿刀棍的（Enemies.CartelMelee，同一个编号），亮逼近（走 4 · 打 10）；指着他",
                Look = "他画成通用敌人（卡特尔的图看板 010 才做）；头顶靴子 4、剑加伤害；锥、淡红暗红；(9,2) 亮红框、你脚下红框；说明框红字'近战攻击你'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdU == null || !Ready(b)) return false;
                    int i = b.Units.IndexOf(_cdU);
                    if (i < 0) return Fail("找不到 (5,2) 的小偷");
                    _cdW = Enemies.CartelMelee(_cdU.Id, _cdU.Pos, b.Cfg);
                    b.Units[i] = _cdW;
                    ForceCard(b, _cdW, CardKind.CartelPress);
                    BattleView.DevReset();
                    BattleView.DevHover(_cdW.Pos.X, _cdW.Pos.Y);
                    _note = CdLine(b, _cdW, "cards-cartel-hover");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (_cdW == null || _cdW.Intent.Card != CardKind.CartelPress) return "不对：卡特尔没亮逼近（" + (_cdW == null ? "没有" : _cdW.Intent.Kind + " " + _cdW.Intent.Card) + "）";
                    return CdHoverCheck(b, _cdW, "cards-cartel-hover", "nr_icon_pursue");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cards-windup", Name = "卡特尔亮服药强攻（大招，这回合蓄力）；指着他",
                Look = "头顶红色药片、最前面红字'下回合'；他走 3 走得到的整片再外扩一格涂深红、压斜线（含你那一格）；不画锥、不画红框；"
                     + "说明框'麻木：每次受到的伤害 -10，疼痛不增加'、红字'近战攻击你'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdW == null || !Ready(b)) return false;
                    b.Player.Pos = new Pos(8, 2);
                    ForceCard(b, _cdW, CardKind.CartelDrug);
                    BattleView.DevReset();
                    BattleView.DevHover(_cdW.Pos.X, _cdW.Pos.Y);
                    _note = CdLine(b, _cdW, "cards-windup");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdW == null) return "不对：房间没了";
                    List<Pos> area = b.WindUpCells(_cdW);
                    string hover = BattleView.DevHoverInfo;
                    bool ok = _cdW.Intent.Kind == IntentKind.WindUp && _cdW.Intent.Card == CardKind.CartelDrug && area.Count > 0 && BattleView.DevTintWindUp == area.Count
                        && area.Contains(b.Player.Pos) && TipStrikes(hover) && BattleView.DevCardText(_cdW).Contains(Loc.T("nightrun.card.tip_next_hits"))
                        && hover.Contains(Loc.T("nightrun.card.tip_numb", b.Cfg.CardNumbCut)) && b.IsNumb(_cdW)
                        && BattleView.DevHeadIcon(_cdW).StartsWith("nr_icon_pill") && BattleView.DevHeadIcon(_cdW).Contains("写'" + Loc.T("nightrun.card.head_next"));
                    return (ok ? "对：" : "不对：") + CdLine(b, _cdW, "cards-windup 核对") + "；规则层深红 " + area.Count + " 格；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(CdTipStep("cards-tip-windup", "同一个卡特尔（服药强攻蓄力），鼠标指着他头顶的药片",
                "横的小卡：放大的红色药片；'服药强攻'、'[近战] [蓄力]'、'下回合 · 走 3 · 打 20'、'不受锥形范围限制'、'3 回合内每次受到的伤害 -10，疼痛不增加'；底下红字'按你当前的位置，下回合将攻击你'", () => _cdW,
                "服药强攻", "[近战]", "[蓄力]", "下回合 · 走 3 · 打 20", "不受锥形范围限制", "3 回合内每次受到的伤害 -10，疼痛不增加", "按你当前的位置，下回合将攻击你"));
            _steps.Add(new Step
            {
                Slug = "cards-hobbled", Name = "你被拖住（老鼠咬踝咬中的状态，开发直接设这一回合）；鼠标移开",
                Look = "右栏状态小块里有'拖住'（脚印图标），说明'拖住：本回合每次移动少走 1 格。'/'剩余 1 回合。'；移动范围里圈比平常小一圈",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.HobbledRound = b.Round;
                    BattleView.DevReset();
                    _note = "拖住 " + b.Hobbled + "，这一回合走一次 " + b.MoveCellsOf(b.Player) + " 格";
                    ProbeLog.Line("[巡检] cards-hobbled：" + _note);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int with = b.MoveCellsOf(b.Player);
                    b.Player.HobbledRound = 0;
                    int without = b.MoveCellsOf(b.Player);
                    b.Player.HobbledRound = b.Round;
                    bool block = StatusList.Player(b).Exists(e => e.Key == "hobbled" && e.Tip.Contains(Loc.T("nightrun.card.status_hobbled_tip", b.Cfg.CardHobbleCells)));
                    bool ok = b.Hobbled && block && with == without - b.Cfg.CardHobbleCells;
                    return (ok ? "对：" : "不对：") + "拖住 " + b.Hobbled + "，状态小块有'拖住' " + block + "，走一次 " + with + " 格（不拖住 " + without + " 格）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cards-hobbled-restore", Name = "解开拖住（不截图）", Shot = false,
                Stage = () => { Battle b = Cur(); if (b != null) b.Player.HobbledRound = 0; BattleView.DevReset(); return true; }
            });


            PeekEnter(CardsCampRoom, "意图卡：指着拾荒客、按预告全显");
            _steps.Add(new Step
            {
                Slug = "cards-camp-hover", Name = "拾荒客 (4,3) 亮挥击（走 3 · 打 10），你在 (8,4)；拿枪的 (13,4) 亮定点连射、肉鼠 (6,6) 亮扑压蓄力；指着拾荒客",
                Look = "照示意图 09 乙：拾荒客头顶靴子 3、剑加伤害；锥两条黄边；淡红、暗红；(7,3) 或 (7,4) 亮红框、你脚下红框；说明框'挥击：走 3 · 打 10'、红字'按你当前的位置，本回合将攻击你'；"
                     + "别人的不画（没按'预告'）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _cdU = At(b, 4, 3);
                    _cdV = At(b, 13, 4);
                    _cdW = At(b, 6, 6);
                    if (_cdU == null || _cdV == null || _cdW == null) return Fail("(4,3)、(13,4)、(6,6) 上少了人，布局变了");
                    ForceCard(b, _cdU, CardKind.ScavSwing);
                    if (_cdV.Gun != null) _cdV.Gun.Weapon.RangeMax = 20;
                    ForceCard(b, _cdV, CardKind.Volley);
                    ForceCard(b, _cdW, CardKind.MeatCrush);
                    BattleView.DevReset();
                    BattleView.DevHover(_cdU.Pos.X, _cdU.Pos.Y);
                    _note = CdLine(b, _cdU, "cards-camp-hover");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (_cdU == null || _cdU.Intent.Card != CardKind.ScavSwing) return "不对：拾荒客没亮挥击";
                    return CdHoverCheck(b, _cdU, "cards-camp-hover", "nr_icon_pursue");
                }
            });
            _steps.Add(CdTipStep("cards-tip-camp", "同一个拾荒客，鼠标指着他头顶的意图图标",
                "横的小卡：放大的虚线箭头（没有第二个图标）；'挥击'、'[近战] [智能]'、'走 3 · 打 10'，没有效果那一行；底下红字'按你当前的位置，本回合将攻击你'", () => _cdU,
                "挥击", "[近战]", "[智能]", "走 3 · 打 10", "按你当前的位置，本回合将攻击你"));
            _steps.Add(CdTipStep("cards-tip-volley", "拿枪的 (13,4)（定点连射），鼠标指着他头顶的准心",
                "横的小卡：放大的准心；'定点连射'、'[射击] [锁定范围]'、'2 发 · 每发打 N · 命中 +15'；不写'离开红格就打空'；底下一句红字或灰字", () => _cdV,
                "定点连射", "[射击]", "[锁定范围]", "2 发 · 每发打 ", "命中 +15"));

            _steps.Add(new Step { Slug = "cards-force-doubletap", Name = "给拿枪的 (13,4) 塞一张连续射击（不截图）", Shot = false, Stage = () => { ForceCard(Cur(), _cdV, CardKind.DoubleTap); return true; } });
            _steps.Add(CdTipStep("cards-tip-doubletap", "拿手枪的 (13,4)（连续射击），鼠标指着他头顶的图标",
                "横的小卡：'连续射击'、'[射击] [智能]'、'走 3 · 2 发 · 每发打 N'、效果'分 2 次射击'", () => _cdV,
                "连续射击", "[射击]", "2 发 · 每发打 ", "分 2 次射击"));
            _steps.Add(new Step { Slug = "cards-force-rungun", Name = "给他塞一张游走射击（不截图）", Shot = false, Stage = () => { ForceCard(Cur(), _cdV, CardKind.RunGun); return true; } });
            _steps.Add(CdTipStep("cards-tip-rungun", "同一个人（游走射击），鼠标指着他头顶的图标",
                "横的小卡：'游走射击'、'走 2 · 2 发 · 每发打 N'、效果'射击后移动 1 格，再射击一次'", () => _cdV,
                "游走射击", "走 2", "射击后移动 1 格，再射击一次"));
            _steps.Add(new Step { Slug = "cards-force-volley", Name = "塞回定点连射（不截图）", Shot = false, Stage = () => { ForceCard(Cur(), _cdV, CardKind.Volley); return true; } });
            _steps.Add(CdTipStep("cards-tip-crush", "肉鼠 (6,6)（扑压蓄力），鼠标指着它头顶的张嘴",
                "横的小卡：放大的红色张嘴；'扑压'、'[近战] [蓄力]'、'下回合 · 走 5 · 打 N'、'不受锥形范围限制'、'命中必定流血'；底下一句红字或灰字（下回合）", () => _cdW,
                "扑压", "[近战]", "[蓄力]", "下回合 · 走 5 · 打 ", "不受锥形范围限制", "命中必定流血", "下回合"));
            _steps.Add(new Step
            {
                Slug = "cards-showall", Name = "同一间房按'预告'全显，鼠标指着地板 (9,4)（你右边一格）",
                Look = "照示意图 09 丙：拾荒客锥两条黄边、淡红一片（不分暗红、不画红框）；拿枪的定点连射以 (8,4) 为中心 3×3 红格、瞄准线；肉鼠头顶红色张嘴、最前面红字'下回合'、周围一大片深红压斜线；"
                     + "落点预览框里红字'将受到攻击：小偷N（定点连射 N%）'，灰字'拾荒客N：打不到这里'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdU == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevShowAllIntents(true);
                    BattleView.DevHover(9, 4);
                    _note = CdLine(b, _cdU, "cards-showall") + "；落点预览 '" + BattleView.DevMovePreviewText + "'";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdU == null) return "不对：房间没了";
                    string mp = BattleView.DevMovePreviewText ?? "";
                    List<Pos> zone = b.ZoneCells(_cdV), wind = b.WindUpCells(_cdW), threat = b.CardThreat(_cdU);
                    string drawn;
                    BattleView.DevCardDrawn.TryGetValue(_cdU.Id, out drawn);
                    var pale = new HashSet<Pos>(threat);
                    bool tints = _cdV.Intent.Kind == IntentKind.Zone && _cdW.Intent.Kind == IntentKind.WindUp && zone.Count == 9
                        && BattleView.DevTintThreat == zone.Count && BattleView.DevTintWindUp == wind.Count && BattleView.DevTintReach == pale.Count && BattleView.DevTintRing == 0
                        && (drawn ?? "").Contains("锥 ") && !(drawn ?? "").Contains("红框");
                    bool text = mp.Contains(BattleView.CardName(CardKind.Volley)) && mp.Contains(Loc.T("nightrun.card.mp_miss", ""))
                        && BattleView.DevHeadIcon(_cdW).StartsWith("nr_icon_devour") && BattleView.DevHeadIcon(_cdW).Contains("写'" + Loc.T("nightrun.card.head_next"));
                    return (tints && text ? "对：" : "不对：") + CdLine(b, _cdU, "cards-showall 核对") + "；规则层 锁一片 " + zone.Count + " 格、深红 " + wind.Count + " 格、拾荒客外扩后 " + threat.Count
                        + " 格；落点预览 '" + mp + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cards-showall-restore", Name = "关'预告'（不截图）", Shot = false,
                Stage = () => { BattleView.DevShowAllIntents(false); BattleView.DevReset(); return true; }
            });

            _steps.Add(new Step
            {
                Slug = "cards-volley-blind", Name = "你挪到拿枪的人原地打不到的一格，给他塞一张定点连射再定意图（不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdV == null || !Ready(b)) return false;
                    _cdBlindFrom = b.Player.Pos;
                    _cdBlind = new Pos(-1, -1);

                    _cdBlindWall.Clear();
                    for (int y = _cdBlindFrom.Y - 1; y <= _cdBlindFrom.Y + 1; y++)
                    {
                        Pos w = new Pos(_cdBlindFrom.X + 1, y);
                        if (b.Grid.Walkable(w) && !b.IsOccupied(w)) { b.Grid.Set(w, Terrain.FullCover); _cdBlindWall.Add(w); }
                    }
                    if (b.Grid.Walkable(_cdBlindFrom) && !b.CanShoot(_cdV, _cdV.Pos, _cdBlindFrom)) _cdBlind = _cdBlindFrom;
                    for (int i = 0; i < b.Grid.Count && _cdBlind.X < 0; i++)
                    {
                        Pos q = b.Grid.At(i);
                        if (b.Grid.Walkable(q) && !b.IsOccupied(q) && !b.CanShoot(_cdV, _cdV.Pos, q)) _cdBlind = q;
                    }
                    if (_cdBlind.X < 0) { _note = "这间房里没有他打不到的空格"; return true; }
                    b.Player.Pos = _cdBlind;
                    ForceCard(b, _cdV, CardKind.Volley);
                    _note = "你挪到 " + _cdBlind + "，他在 " + _cdV.Pos + " 亮 " + _cdV.Intent.Card + " " + _cdV.Intent.Kind;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdV == null) return "不对：房间没了";
                    if (_cdBlind.X < 0)
                    {
                        foreach (Pos w in _cdBlindWall) b.Grid.Set(w, Terrain.Floor);
                        _cdBlindWall.Clear();
                        return "不对：立了临时墙还找不到他打不到的空格，布局变了";
                    }
                    int zone = b.ZoneCells(_cdV).Count;
                    bool ok = _cdV.Intent.Card != CardKind.Volley && zone == 0 && !b.Usable(_cdV, CardKind.Volley);
                    string r = (ok ? "对：" : "不对：") + "你在 " + _cdBlind + "（他打不到），他亮 " + _cdV.Intent.Card + " " + _cdV.Intent.Kind + "，锁一片 " + zone + " 格";
                    foreach (Pos w in _cdBlindWall) b.Grid.Set(w, Terrain.Floor);
                    _cdBlindWall.Clear();
                    b.Player.Pos = _cdBlindFrom;
                    ForceCard(b, _cdV, CardKind.Volley);
                    return r;
                }
            });
            _steps.Add(new Step
            {
                Slug = "cards-help", Name = "打开右栏的'?'，切到'预告'页",
                Look = "'预告'页：意图、到时定（锥左右各 45 度、持枪者各 60 度）、颜色、锁定、蓄力、冲锋、横扫各一条；字不出框、不压最底下'再次点击问号以关闭。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevHelpNote().Contains("显示=True")) BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(2);
                    _note = BattleView.DevHelpNote();
                    ProbeLog.Line("[巡检] cards-help：" + _note);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string n = BattleView.DevHelpNote(), body = BattleView.DevHelpBody;
                    string smart = CdEnglish ? "Smart" : "智能";
                    bool cones = b != null && (CdEnglish
                        ? body.Contains(b.Cfg.CardConeMelee + " degrees") && body.Contains(b.Cfg.CardConeGun + " for guns")
                        : body.Contains(b.Cfg.CardConeMelee + " 度") && body.Contains(b.Cfg.CardConeGun + " 度"));
                    bool ok = n.Contains("页签 预告") && n.Contains("装得下=True") && n.Contains("显示=True") && cones
                        && body.Contains(smart) && body.Contains(CdEnglish ? "Locked Area and Charge-up" : "锁定范围与蓄力") && !body.Contains("到时定");

                    return (ok ? "对：" : "不对：") + n + (body.Contains("到时定") ? "；还写着'到时定'" : "") + (body.Contains(smart) ? "" : "；没有'" + smart + "'");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cards-help-close", Name = "关掉问号页（不截图）", Shot = false,
                Stage = () => { if (BattleView.DevHelpNote().Contains("显示=True")) BattleView.DevToggleHelp(); BattleView.DevReset(); return true; }
            });
            AddShotgunCardSteps();
            AddNormalCardSteps();
        }



        private static Unit _ncPounce, _ncHay, _ncHes, _ncPin;

        private static readonly LayoutEntry CardsNormalRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "意图卡 · 贼窝普通房：扑击、全力一击、迟疑、定点射击", Slug = "cards-normal-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#....t...P...#",
                "#.........tt.#",
                "#..g.........#",
                "#............#",
                "##############")
        };


        private static string NcCheck(string slug, Unit u, CardKind card, IntentKind kind, string icon, params string[] cardHas)
        {
            Battle b = Cur();
            if (b == null || u == null) return "不对：房间没了";
            string hover = BattleView.DevHoverInfo ?? "", text = BattleView.DevCardText(u);
            bool ok = b.NormalEasyRoom && u.Intent.Card == card && u.Intent.Kind == kind
                && BattleView.DevHeadIcon(u).StartsWith(icon) && text.Contains(BattleView.CardName(card));
            foreach (string s in cardHas) if (!text.Contains(s) || hover.Contains(s)) ok = false;
            return (ok ? "对：" : "不对：") + CdLine(b, u, slug + " 核对") + "；普通房 " + b.NormalEasyRoom + "（难度 " + b.Difficulty + "、难关房 " + b.Boss + "）；说明框 '" + hover.Replace("\n", " / ") + "'";
        }

        private static void AddNormalCardSteps()
        {
            PeekEnter(CardsNormalRoom, "普通难度普通房：扑击、全力一击、迟疑、定点射击");
            _steps.Add(new Step
            {
                Slug = "cards-normal-pounce", Name = "拿刀棍的小偷 (5,2) 亮扑击（走 3，只锁你站的 (9,2)）；指着他",
                Look = "头顶靴子 3、横扫的弧加伤害；地上只有 (9,2) 你脚下一格红格（实线红边），没有锥、没有淡红暗红；说明框'扑击：走 3 · 打 N'、红字'按你当前的位置，本回合将攻击你'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _ncPounce = At(b, 5, 2); _ncHay = At(b, 10, 3); _ncPin = At(b, 3, 4); _ncHes = At(b, 11, 3);
                    if (_ncPounce == null || _ncHay == null || _ncPin == null || _ncHes == null) return Fail("(5,2)、(10,3)、(3,4)、(11,3) 上少了人，布局变了");
                    ForceCard(b, _ncPounce, CardKind.Pounce);
                    ForceCard(b, _ncHay, CardKind.Haymaker);
                    ForceCard(b, _ncHes, CardKind.Hesitate);
                    int lowHit = b.Cfg.EnemyLowHitPct;
                    b.Cfg.EnemyLowHitPct = 0;
                    ForceCard(b, _ncPin, CardKind.PinShot);
                    b.Cfg.EnemyLowHitPct = lowHit;
                    BattleView.DevReset();
                    BattleView.DevHover(_ncPounce.Pos.X, _ncPounce.Pos.Y);
                    _note = CdLine(b, _ncPounce, "cards-normal-pounce");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string r = NcCheck("cards-normal-pounce", _ncPounce, CardKind.Pounce, IntentKind.Zone, "nr_icon_sweep", Loc.T("nightrun.card.tip_hits"));
                    List<Pos> zone = b.ZoneCells(_ncPounce);
                    bool one = zone.Count == 1 && zone[0] == b.Player.Pos && BattleView.DevTintThreat == 1;
                    return (one && r.StartsWith("对") ? "对：" : "不对：") + r + "；规则层锁 " + zone.Count + " 格、画的红格 " + BattleView.DevTintThreat;
                }
            });
            _steps.Add(CdTipStep("cards-tip-pounce", "同一个小偷（扑击），鼠标指着他头顶的弧",
                "横的小卡：放大的横扫弧；'扑击'、'走 3 · 打 N'、'仅攻击锁定的一格'；底下红字'按你当前的位置，本回合将攻击你'", () => _ncPounce,
                "扑击", "走 3", "仅攻击锁定的一格", "按你当前的位置，本回合将攻击你"));
            _steps.Add(new Step
            {
                Slug = "cards-normal-haymaker", Name = "拿刀棍的小偷 (10,3) 亮全力一击（蓄力，你在他斜对面 (9,2)）；指着他",
                Look = "头顶红色捅刀图标、最前面红字'下回合'；他身边一圈 8 格涂深红斜线（含你那一格）；说明框'全力一击：下回合 · 打 N'、红字'按你当前的位置，下回合将攻击你'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _ncHay == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevHover(_ncHay.Pos.X, _ncHay.Pos.Y);
                    _note = CdLine(b, _ncHay, "cards-normal-haymaker");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string r = NcCheck("cards-normal-haymaker", _ncHay, CardKind.Haymaker, IntentKind.WindUp, "nr_icon_stab", Loc.T("nightrun.card.tip_next_hits"));
                    List<Pos> area = b.WindUpCells(_ncHay);
                    bool ring = area.Count == 8 && area.Contains(b.Player.Pos) && !area.Contains(_ncHay.Pos) && BattleView.DevTintWindUp == 8
                        && BattleView.DevHeadIcon(_ncHay).Contains("写'" + Loc.T("nightrun.card.head_next"));
                    return (ring && r.StartsWith("对") ? "对：" : "不对：") + r + "；规则层深红 " + area.Count + " 格";
                }
            });
            _steps.Add(CdTipStep("cards-tip-haymaker", "同一个小偷（全力一击蓄力），鼠标指着他头顶的红色图标",
                "横的小卡：放大的红色捅刀图标；'全力一击'、'[近战] [蓄力]'、'下回合 · 打 N'；底下红字'按你当前的位置，下回合将攻击你'", () => _ncHay,
                "全力一击", "下回合", "按你当前的位置，下回合将攻击你"));
            _steps.Add(new Step
            {
                Slug = "cards-normal-hesitate", Name = "拿刀棍的小偷 (11,3) 亮迟疑（不动不打）；指着他",
                Look = "头顶讲和的图标（两只手）；地上没有锥、没有红格；说明框'迟疑'、灰字'本回合不移动、不攻击'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _ncHes == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevHover(_ncHes.Pos.X, _ncHes.Pos.Y);
                    _note = CdLine(b, _ncHes, "cards-normal-hesitate");
                    return true;
                },
                Check = () =>
                {
                    string r = NcCheck("cards-normal-hesitate", _ncHes, CardKind.Hesitate, IntentKind.Wait, "nr_icon_trade", Loc.T("nightrun.card.tip_still"));
                    bool none = BattleView.DevTintThreat == 0 && BattleView.DevTintWindUp == 0 && BattleView.DevTintReach == 0;
                    return (none && r.StartsWith("对") ? "对：" : "不对：") + r + "；画出的红格 " + BattleView.DevTintThreat + "、深红 " + BattleView.DevTintWindUp + "、淡红 " + BattleView.DevTintReach;
                }
            });
            _steps.Add(CdTipStep("cards-tip-hesitate", "同一个小偷（迟疑），鼠标指着他头顶的图标",
                "横的小卡：放大的讲和图标；'迟疑'、'本回合不移动、不攻击'", () => _ncHes,
                "迟疑", "本回合不移动、不攻击"));
            _steps.Add(new Step
            {
                Slug = "cards-normal-pinshot", Name = "拿枪的小偷 (3,4) 亮定点射击（锁你站的 (9,2)，不动）；指着他",
                Look = "头顶准心；从他到 (9,2) 一条虚线；地上只有 (9,2) 一格红格；说明框'定点射击'、红字'按你当前的位置，本回合将攻击你'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _ncPin == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevHover(_ncPin.Pos.X, _ncPin.Pos.Y);
                    _note = CdLine(b, _ncPin, "cards-normal-pinshot");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string r = NcCheck("cards-normal-pinshot", _ncPin, CardKind.PinShot, IntentKind.Zone, "nr_icon_fire");
                    List<Pos> zone = b.ZoneCells(_ncPin);
                    bool one = zone.Count == 1 && zone[0] == b.Player.Pos && BattleView.DevTintThreat == 1 && _ncPin.Cards != null && _ncPin.Cards.PinAt == b.Player.Pos;
                    return (one && r.StartsWith("对") ? "对：" : "不对：") + r + "；规则层锁 " + zone.Count + " 格、画的红格 " + BattleView.DevTintThreat;
                }
            });
            _steps.Add(CdTipStep("cards-tip-pinshot", "同一个小偷（定点射击），鼠标指着他头顶的准心",
                "横的小卡：放大的准心；'定点射击'、'[射击]'、'仅攻击锁定的一格'；底下一句红字或灰字", () => _ncPin,
                "定点射击", "仅攻击锁定的一格"));
        }



        private static Unit _sgU, _sgAlly;
        private static int _sgEvents, _sgLoaded;

        private static readonly LayoutEntry CardsShotgunRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "意图卡 · 拿霰弹枪的卡特尔士兵", Slug = "cards-shotgun-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#.......tP..g#",
                "#............#",
                "#............#",
                "##############")
        };





        private static bool SgSetup(Battle b)
        {
            Unit g = At(b, 12, 2);
            _sgAlly = At(b, 8, 2);
            if (g == null || _sgAlly == null) return false;
            int i = b.Units.IndexOf(g);
            _sgU = Enemies.CartelGunman(g.Id, g.Pos, b.Cfg, new Rng(1));
            _sgU.Gun = new HeldItem { Weapon = Weapons.Gun("shotgun", 12, 85, 75, 30, 100, 45, b.Cfg), Loaded = 6 };
            _sgU.SpareMags = 1;
            b.Units[i] = _sgU;
            _sgAlly.Mood = Mood.Hostile;
            _sgAlly.StunTurns = 99;
            _sgAlly.Hp = _sgAlly.MaxHp;
            _sgAlly.Cards = null;
            _sgAlly.Intent = new Intent();
            b.Player.Hp = b.Player.MaxHp;
            return true;
        }


        private static string SgShots(Battle b, int wantBlasts)
        {
            int blasts = 0, you = 0, ally = 0, bad = 0;
            for (int i = _sgEvents; i < b.Events.Count; i++)
            {
                BattleEvent e = b.Events[i];
                if (e.Type == EventType.ShotgunBlast && e.UnitId == _sgU.Id) { blasts++; if (e.From != _sgU.Pos && e.Amount < 1) bad++; }
                if ((e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) && e.UnitId == _sgU.Id)
                {
                    if (e.TargetId == b.Player.Id) you++;
                    else if (e.TargetId == _sgAlly.Id) ally++;
                }
                if (e.Type == EventType.StrayHit && e.UnitId == _sgU.Id) bad++;
            }
            int used = _sgLoaded - _sgU.Gun.Loaded;
            bool ok = blasts == wantBlasts && used == wantBlasts && you == wantBlasts && ally == wantBlasts && bad == 0;
            return (ok ? "对：" : "不对：") + "ShotgunBlast " + blasts + " 件（要 " + wantBlasts + "）、弹匣少 " + used + " 发、你掷 " + you + " 次、身后的同伙掷 " + ally + " 次、流弹或缺人 " + bad
                + "；记录末尾 '" + string.Join(" / ", BattleView.DevLogTail(6).ToArray()) + "'";
        }

        private static void AddShotgunCardSteps()
        {
            PeekEnter(CardsShotgunRoom, "意图卡：拿霰弹枪的卡特尔士兵");
            _steps.Add(new Step
            {
                Slug = "cards-shotgun-blast", Name = "卡特尔士兵 (12,2) 拿霰弹枪，亮定点轰击（锁一片），你在 (9,2)，身后 (8,2) 一个定住的小偷；指着他",
                Look = "他头顶准心；从他朝你张开左右各 21 度、4 格长的扇形红格（含你和身后小偷那一格）；瞄准线到你；说明框'定点轰击'、红字'按你当前的位置，本回合将攻击你'、'向你射击'一行伤害按 3 格那一档",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!SgSetup(b)) return Fail("(12,2) 或 (8,2) 上没有人，布局变了");
                    ForceCard(b, _sgU, CardKind.ShotgunBlast);
                    b.Player.Kit = ArmorKit.Of(new[] { ArmorDefs.New(ArmorDefs.PlateStandard, b.Cfg) });
                    BattleView.DevReset();
                    BattleView.DevHover(_sgU.Pos.X, _sgU.Pos.Y);
                    _note = CdLine(b, _sgU, "cards-shotgun-blast");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _sgU == null) return "不对：房间没了";
                    List<Pos> zone = b.ZoneCells(_sgU), fan = b.ShotgunFan(_sgU, _sgU.Pos, _sgU.Intent.PlanAt);
                    bool same = zone.Count == fan.Count && zone.TrueForAll(fan.Contains);
                    string hover = BattleView.DevHoverInfo ?? "";
                    WeaponSpec sg = _sgU.Gun.Weapon;
                    int blk, tear;
                    b.EnemyShotArmor(_sgU, b.PreviewEnemyShot(_sgU), out blk, out tear);
                    bool pellet = tear > 0 && Plain(hover).Contains(Loc.T("nightrun.battle.et_armor_tear") + " -" + tear) && Plain(hover).Contains(Loc.T("nightrun.battle.et_armor_all") + " " + blk);
                    bool ok = pellet && _sgU.Cards.Deck == DeckKind.CartelShotgun && _sgU.Intent.Kind == IntentKind.Zone && _sgU.Intent.Card == CardKind.ShotgunBlast && same
                        && zone.Contains(b.Player.Pos) && zone.Contains(_sgAlly.Pos) && BattleView.DevTintThreat == zone.Count
                        && BattleView.DevCardText(_sgU).Contains(BattleView.CardName(CardKind.ShotgunBlast)) && BattleView.DevCardText(_sgU).Contains(Loc.T("nightrun.card.tip_hits"))
                        && BattleView.DevHeadIcon(_sgU).StartsWith("nr_icon_fire");
                    return (ok ? "对：" : "不对：") + CdLine(b, _sgU, "cards-shotgun-blast 核对") + "；副 " + _sgU.Cards.Deck + "；规则层锁 " + zone.Count + " 格、扇形 " + fan.Count + " 格；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(CdTipStep("cards-tip-shotgun-blast", "同一个士兵（定点轰击），鼠标指着他头顶的准心",
                "横的小卡：放大的准心；'定点轰击'、'[射击] [锁定范围]'、'打 N'（3 格那一档、扣护甲）、'朝你所在方向 42 度、4 格内霰弹射击，铅弹落在谁身上算谁的'；底下红字'按你当前的位置，本回合将攻击你'", () => _sgU,
                "定点轰击", "[射击]", "[锁定范围]", "42 度、4 格内霰弹射击", "按你当前的位置，本回合将攻击你"));
            _steps.Add(new Step
            {
                Slug = "cards-shotgun-blast-fire", Name = "结束回合（这一回合命中定成 100），他朝锁定的瞄点开一枪霰弹；连拍",
                Look = "他那儿枪口火光、枪声，一把弹丸朝左张开飞出去，你和身后的小偷各分到弹丸、各飘伤害；不再有一颗普通子弹飞过去；记录'卡特尔士兵…射击击中你。'和打小偷那一句",
                Frames = 14, IntervalMs = 60, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _sgU == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _sgEvents = b.Events.Count;
                    _sgLoaded = _sgU.Gun.Loaded;
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    int lo = b.Cfg.HitMin, hi = b.Cfg.HitMax;
                    b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
                    BattleView.DevDo(BattleAction.EndTurn());
                    b.Cfg.HitMin = lo; b.Cfg.HitMax = hi;
                    return b.Events.Count > _sgEvents;
                },
                Check = () => { Battle b = Cur(); return b == null || _sgU == null ? "不对：房间没了" : SgShots(b, 1); }
            });

            PeekEnter(CardsShotgunRoom, "意图卡：拿霰弹枪的卡特尔士兵连续轰击");
            _steps.Add(new Step
            {
                Slug = "cards-shotgun-double", Name = "同样摆法，士兵亮连续轰击（大招，这回合蓄力）；指着他",
                Look = "他头顶红色准心、最前面红字'下回合'；朝你的扇形格子涂深红、压斜线（含你和身后小偷）；说明框'连续轰击：下回合 · 2 发'、红字'按你当前的位置，下回合将攻击你'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!SgSetup(b)) return Fail("(12,2) 或 (8,2) 上没有人，布局变了");
                    ForceCard(b, _sgU, CardKind.ShotgunDouble);
                    BattleView.DevReset();
                    BattleView.DevHover(_sgU.Pos.X, _sgU.Pos.Y);
                    _note = CdLine(b, _sgU, "cards-shotgun-double");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _sgU == null) return "不对：房间没了";
                    List<Pos> area = b.WindUpCells(_sgU), fan = b.ShotgunFan(_sgU, _sgU.Pos, b.Player.Pos);
                    bool same = area.Count == fan.Count && area.TrueForAll(fan.Contains);
                    bool ok = _sgU.Intent.Kind == IntentKind.WindUp && _sgU.Intent.Card == CardKind.ShotgunDouble && same && area.Contains(b.Player.Pos) && area.Contains(_sgAlly.Pos)
                        && BattleView.DevTintWindUp == area.Count && BattleView.DevHeadIcon(_sgU).StartsWith("nr_icon_fire")
                        && BattleView.DevHeadIcon(_sgU).Contains("写'" + Loc.T("nightrun.card.head_next"));
                    return (ok ? "对：" : "不对：") + CdLine(b, _sgU, "cards-shotgun-double 核对") + "；规则层深红 " + area.Count + " 格、扇形 " + fan.Count + " 格";
                }
            });
            _steps.Add(CdTipStep("cards-tip-shotgun-double", "同一个士兵（连续轰击蓄力），鼠标指着他头顶的红准心",
                "横的小卡：放大的红准心；'连续轰击'、'[射击] [蓄力]'、'下回合 · 2 发 · 每发打 N'、扇形那一句、'连续射击 2 次'；底下红字'按你当前的位置，下回合将攻击你'", () => _sgU,
                "连续轰击", "[射击]", "[蓄力]", "下回合 · 2 发", "连续射击 2 次", "按你当前的位置，下回合将攻击你"));
            _steps.Add(new Step
            {
                Slug = "cards-shotgun-double-wind", Name = "结束回合：他蓄力这一回合不动不打（不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _sgU == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    b.Player.Hp = b.Player.MaxHp;
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "cards-shotgun-double-fire", Name = "再结束回合（命中定成 100）：他朝蓄力时的瞄点连开 2 枪霰弹；连拍",
                Look = "他那儿先后两次枪口火光、两把弹丸朝左张开；你和身后小偷每把各分到弹丸；记录里两轮'射击击中你'",
                Frames = 20, IntervalMs = 60, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _sgU == null || !Ready(b)) return false;
                    if (_sgU.Intent.Kind != IntentKind.Unleash) return Fail("第二回合他没亮放大招（" + _sgU.Intent.Kind + "）");
                    b.Player.MaxHp = b.Player.Hp = 500;
                    BattleView.DevReset();
                    _sgEvents = b.Events.Count;
                    _sgLoaded = _sgU.Gun.Loaded;
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    int lo = b.Cfg.HitMin, hi = b.Cfg.HitMax;
                    b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
                    BattleView.DevDo(BattleAction.EndTurn());
                    b.Cfg.HitMin = lo; b.Cfg.HitMax = hi;
                    return b.Events.Count > _sgEvents;
                },
                Check = () => { Battle b = Cur(); return b == null || _sgU == null ? "不对：房间没了" : SgShots(b, 2); }
            });
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private const float LagBad = 100f;
        private static readonly string[] LagRooms = { "rat-boss-1", "scav-boss-1", "den-boss-1", "cartel-boss-1", "cartel-boss-2" };
        private static int _lagLight0;

        private static void AddLagSteps()
        {
            BattleView.DevAuditStatic = false;
            foreach (string slug in LagRooms)
            {
                ExpEnter(slug, "难关房射击卡不卡");
                string room = slug;
                _steps.Add(new Step
                {
                    Slug = "lag-endturn", Name = room + "：结束回合，量敌人回合播放这段的帧时间", Shot = true,
                    Frames = 80, IntervalMs = 50,
                    Look = "只看自动核对：最长一帧、各段耗时",
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || b.IsOver) return Fail("房间已结束");
                        BattleView.DevReset();
                        return true;
                    },
                    Act = () =>
                    {
                        LagStart();
                        BattleView.DevDo(BattleAction.EndTurn());
                        ProbeLog.Flush();
                        return true;
                    },
                    Check = () => LagVerdict(false)
                });
                _steps.Add(new Step
                {
                    Slug = "lag-shoot", Name = room + "：冲锋枪离一个人 3 格开一枪，量播放这段的帧时间", Shot = true,
                    Frames = 60, IntervalMs = 50,
                    Look = "只看自动核对：最长一帧、各段耗时",
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || !Ready(b)) return false;
                        BattleView.DevReset();
                        if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                        Unit t; Pos s;
                        if (!LagStand(b, out t, out s)) return Fail("找不到离人或老鼠 1–6 格、打得到的空格（" + b.Units.Count + " 个单位）");
                        Teleport(b, s);
                        HeldItem held = b.Player.Hands[1];
                        held.Loaded = held.Weapon.Magazine;
                        held.Jammed = false;
                        b.Player.AP = b.Cfg.ActionPoints;
                        _spT = t;
                        BattleView.DevReset();
                        _note += "；" + b.Units.Count + " 人，地图 " + b.Grid.Count + " 格，日志缓冲 " + (ProbeLog.DevChars / 1024) + " K 字";
                        return true;
                    },
                    Act = () =>
                    {
                        LagStart();
                        bool ok = ShootSure(_spT);
                        ProbeLog.Flush();
                        return ok;
                    },
                    Check = () => LagVerdict(true)
                });
            }
            _steps.Add(new Step
            {
                Slug = "lag-flush", Name = "日志缓冲垫到 800 万字（发布版玩得久的样子），查封顶删回上限以内、落一次盘的耗时", Shot = true,
                Look = "只看自动核对",
                Stage = () => true,
                Check = () =>
                {
                    var sw = Stopwatch.StartNew();
                    ProbeLog.Flush();
                    double before = sw.Elapsed.TotalMilliseconds;
                    int was = ProbeLog.DevChars;
                    sw = Stopwatch.StartNew();
                    ProbeLog.DevPad(8000000);
                    double trim = sw.Elapsed.TotalMilliseconds;
                    int now = ProbeLog.DevChars;
                    sw = Stopwatch.StartNew();
                    ProbeLog.Flush();
                    double after = sw.Elapsed.TotalMilliseconds;
                    bool ok = now <= ProbeLog.DevCap && after < LagBad;
                    return (ok ? "对" : "不对") + "：垫之前 " + (was / 1024) + " K 字落盘 " + before.ToString("0") + " 毫秒；垫到 800 万字再封顶（花 " + trim.ToString("0") + " 毫秒）剩 " + (now / 1024)
                         + " K 字（上限 " + (ProbeLog.DevCap / 1024) + " K），落盘 " + after.ToString("0") + " 毫秒（开发版写两份，发布版一份）";
                }
            });
        }


        private static bool LagStand(Battle b, out Unit target, out Pos stand)
        {
            target = null; stand = default(Pos);
            foreach (int dist in new[] { 3, 2, 4, 5, 6, 1 })
                foreach (Unit t in b.Units)
                {
                    if (t.IsAlly || t.Down) continue;
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        Pos s = b.Grid.At(i);
                        if (s != b.Player.Pos && !Free(b, s)) continue;
                        if (b.Grid.RangeCells(s, t.Pos) != dist || !b.CanShoot(b.Player, s, t.Pos)) continue;
                        target = t; stand = s;
                        return true;
                    }
                }
            return false;
        }


        private static void LagStart()
        {
            Hitch.DevClear();
            _lagLight0 = BattleView.DevLightRebuilds;
        }

        private static string LagVerdict(bool shoot)
        {
            int light = BattleView.DevLightRebuilds - _lagLight0;
            bool ok = Hitch.DevMaxFrame <= LagBad && (!shoot || light > 0);
            return (ok ? "对" : "不对") + "：" + Hitch.DevText() + "；画面物件 " + BattleView.DevObjCount + " 个；播放中只重画会动的那段 " + light + " 次";
        }
    }
}

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static int _round369;

        private static void AddAutoEnd369Steps()
        {
            ExpEnter(BigRoomSlug, "看板 369 自动结束回合");
            _steps.Add(AutoEnd369Step("ae-foe", "还有人站着、行动点用完", false, false));
            _steps.Add(AutoEnd369Step("ae-sprint", "人都倒了、冲刺还剩一次免费移动", true, true));
            _steps.Add(AutoEnd369Step("ae-clear", "人都倒了、行动点用完", true, false));
        }

        private static Step AutoEnd369Step(string slug, string name, bool clear, bool sprint)
        {
            bool expectEnd = clear && !sprint;
            return new Step
            {
                Slug = slug, Name = name, Shot = false, Pause = 1.5f,
                Look = expectEnd ? "回合数加一、行动点回满" : "回合数不变、行动点还是 0",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (clear)
                    {
                        b.Reinforcements = 0;
                        foreach (Hole h in b.Holes) h.Pending = false;
                        foreach (Unit u in b.Units) if (!u.IsAlly) { u.Down = true; u.Body = BodyState.Fled; }
                    }
                    else
                    {
                        bool any = false;
                        foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && u.Body == BodyState.Up) any = true;
                        if (!any) return Fail("房里没有站着的人");
                    }
                    _round369 = b.Round;
                    b.Player.AP = 0;
                    b.Player.SprintMoves = sprint ? 1 : 0;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ended = b.Round != _round369;
                    string got = "回合 " + _round369 + " → " + b.Round + "，行动点 " + b.Player.AP;
                    if (sprint) b.Player.SprintMoves = 0;
                    return (ended == expectEnd && (!expectEnd || b.Player.AP > 0) ? "对：" : "不对：") + got;
                }
            };
        }
    }
}
#endif
