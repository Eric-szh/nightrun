#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{












    internal static partial class DevInspect
    {
        private static Unit _spT, _spV;
        private static GameItem _spGunItem;
        private static int _spKills;
        private static bool _spDummies;
        private static int _spEvents, _spLoaded, _spAmmo, _spLeft, _spShots, _spAp;
        private static Pos _spAim;
        private static Pos _spIconCell;
        private static List<int> _spFan = new List<int>();

        private const string SmgId = "smg", ShotgunId = "shotgun", RevolverId = "revolver";

        private static void AddSpreadSteps()
        {

            ExpEnter("range-half", "冲锋枪连发");
            _steps.Add(new Step
            {
                Slug = "smg-burst", Name = "半掩体后：右手换成“和平使者”冲锋枪，站到离一个木人 2 格处，开一枪（连发）",
                Look = "火光、枪声只在第一发；子弹一发一发飞过去（不是同时），打中的那一发到了他身上当场扣血、飘数字（不等后面几发落地）、没打中的子弹画到它停下的地方（飞过他 3 格、墙上或打中后面的人），"
                     + "'未命中'飘在你打的那个木人身上；记录 6 条'射击击中/未击中'；底栏右手弹匣少 6",
                Frames = 50, IntervalMs = 50, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    HeldItem held = b.Player.Hands[1];
                    if (!held.Weapon.Smg) return Fail("右手那把不是冲锋枪（WeaponSpec.Smg 为假）");
                    Unit t; Pos s;
                    if (!StandAt(b, 2, out t, out s)) return Fail("找不到离木人 2 格、打得到他的空格");
                    Teleport(b, s);
                    held.Loaded = held.Weapon.Magazine;
                    held.Jammed = false;
                    _spT = t;
                    _spLoaded = held.Loaded;
                    _spShots = Math.Min(held.Weapon.ShotsPerAction, held.Loaded);
                    b.Player.AP = b.Cfg.ActionPoints;
                    _spEvents = b.Events.Count;
                    BattleView.DevReset();
                    _note += "；你 " + s + " 打" + Nm(t) + " " + t.Pos + "，一次 " + held.Weapon.ShotsPerAction + " 发";
                    return true;
                },
                Act = () => { Battle b = Cur(); return b != null && Shoot(b, _spT); },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem held = b.Player.Hands[1];
                    int shots = 0, strays = 0;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if ((e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.UnitId == b.Player.Id) shots++;
                        if (e.Type == EventType.StrayHit) strays++;
                    }
                    int used = _spLoaded - held.Loaded;
                    string got = "这一下 " + shots + " 条射击记录（流弹 " + strays + " 次），弹匣 " + _spLoaded + " → " + held.Loaded + "（少 " + used + "）；一次 " + held.Weapon.ShotsPerAction + " 发";
                    int want = Weapons.ShotsFor(b.Cfg, new WeaponSpec { Kind = GunKind.Smg }, 65);
                    bool ok = shots == want && used == want && _spShots == want;
                    return (ok ? "对：" : "不对：") + got + (ok ? "" : "（要 " + want + " 条、少 " + want + "）");
                }
            });


            _steps.Add(new Step
            {
                Slug = "smg-kill", Name = "半掩体后：别的木人都放倒，剩一个只有 10 点生命；冲锋枪必中打他（第一发打倒，后几发照样打出去）",
                Look = "第一发打中、他倒下；后几发照样从枪口飞出去，和前面的一样各有各的角度、不叠成一根线，尸体上不飘'未命中'；"
                     + "记录里这一下只有一条'射击击中'，后面没有朝他的'射击未击中'，'威胁已清除。'在这几发之后；底栏右手弹匣少 6",
                Frames = 40, IntervalMs = 50, LogTail = 10,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    HeldItem held = b.Player.Hands[1];
                    if (!held.Weapon.Smg) return Fail("右手那把不是冲锋枪");
                    Unit t; Pos s;
                    if (!StandAt(b, 2, out t, out s)) return Fail("找不到离木人 2 格、打得到他的空格");
                    Teleport(b, s);
                    foreach (Unit u in b.Units) if (!u.IsAlly && u != t && !u.Down) { u.Down = true; u.Body = BodyState.Unconscious; }
                    t.Hp = 10; t.Armor = 0;
                    _spDummies = b.Dummies;
                    b.Dummies = false;
                    held.Loaded = held.Weapon.Magazine;
                    held.Jammed = false;
                    _spT = t;
                    _spLoaded = held.Loaded;
                    _spShots = Math.Min(held.Weapon.ShotsPerAction, held.Loaded);
                    _spGunItem = null;
                    foreach (HandOption o in RunSession.DevGuns()) if (o.Held != null && o.Held.Weapon == held.Weapon) _spGunItem = o.Item;
                    _spKills = WeaponKills.Of(_spGunItem);
                    b.Player.AP = b.Cfg.ActionPoints;
                    _spEvents = b.Events.Count;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    _note += "；你 " + s + " 打" + Nm(t) + " " + t.Pos + "（生命 1），一次 " + held.Weapon.ShotsPerAction + " 发；这把枪之前记着打倒 " + _spKills + " 人";
                    return true;
                },
                Act = () => ShootSure(_spT),
                Check = () =>
                {
                    Battle b = Cur() ?? RunSession.Current;
                    if (b == null || _spT == null) return "不对：房间没了";
                    b.Dummies = _spDummies;
                    HeldItem held = b.Player.Hands[1];
                    int shots = 0, afterDown = 0, downAt = -1, lastShot = -1, clearAt = -1;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        bool mine = (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.UnitId == b.Player.Id;
                        if (mine) { shots++; lastShot = i; if (downAt >= 0 && e.Type == EventType.ShotMiss && e.TargetId == _spT.Id) afterDown++; }
                        if (e.Type == EventType.UnitDown && e.UnitId == _spT.Id && downAt < 0) downAt = i;
                        if (e.Type == EventType.Cleared && clearAt < 0) clearAt = i;
                    }
                    int used = held != null ? _spLoaded - held.Loaded : -1;

                    List<string> tail = BattleView.DevLogTail(16);
                    string hitP = Loc.T("nightrun.log.shot_hit", "").TrimEnd('。', '.', ' '), missP = Loc.T("nightrun.log.shot_miss", "").TrimEnd('。', '.', ' '), clr = Loc.T("nightrun.log.cleared");
                    int lastHitLine = -1, clrLine = -1, missAfter = 0;
                    for (int i = 0; i < tail.Count; i++) { if (tail[i].StartsWith(hitP)) lastHitLine = i; if (tail[i] == clr) clrLine = i; }
                    for (int i = lastHitLine + 1; lastHitLine >= 0 && i < tail.Count; i++) if (tail[i].StartsWith(missP)) missAfter++;
                    int want = Weapons.ShotsFor(b.Cfg, new WeaponSpec { Kind = GunKind.Smg }, 65);
                    bool ok = shots == want && used == want && _spT.Down && downAt >= 0 && afterDown == want - 1
                              && clearAt > lastShot && lastHitLine >= 0 && missAfter == 0 && clrLine > lastHitLine;
                    int killsNow = WeaponKills.Of(_spGunItem);
                    ok = ok && _spGunItem != null && killsNow == _spKills + 1;
                    return (ok ? "对" : "不对") + "：这把枪的击杀数 " + _spKills + " → " + killsNow + "（要加 1" + (_spGunItem == null ? "，对不回原版物品" : "") + "）；这一下 " + shots + " 条射击事件（要 " + want + "），弹匣少 " + used + "；他倒了 " + _spT.Down + "，倒下后朝他的 ShotMiss " + afterDown + " 条（要 " + (want - 1) + "）；"
                         + "清场事件在第 " + (clearAt - _spEvents) + " 个、最后一发在第 " + (lastShot - _spEvents) + " 个；记录最后一条'射击击中'后'射击未击中' " + missAfter + " 条，'威胁已清除。'" + (clrLine > lastHitLine ? "在它后面" : "不在它后面（行 " + clrLine + "）");
                }
            });



            ExpEnter("range-half", "冲锋枪连发打到半血");
            _steps.Add(new Step
            {
                Slug = "smg-flee", Name = "半掩体后：一个木人生命刚过一半、转为敌对；冲锋枪必中打他（第一发就打到半血以下，洗进逃跑）",
                Look = "四发连着打出去（火光、枪声只在第一发，子弹一颗接一颗飞），中间不停顿；他身上依次飘伤害数字；记录里四条'射击击中'连在一起，'萌生退意'在它们后面",
                Frames = 40, IntervalMs = 50, LogTail = 10,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    HeldItem held = b.Player.Hands[1];
                    if (!held.Weapon.Smg) return Fail("右手那把不是冲锋枪");
                    Unit t; Pos s;
                    if (!StandAt(b, 2, out t, out s)) return Fail("找不到离木人 2 格、打得到他的空格");
                    Teleport(b, s);

                    t.MaxHp = 1000; t.Hp = 501; t.Armor = 0;
                    t.Mood = Mood.Hostile;
                    b.CardsOf(t).FleeHalf = false;
                    held.Loaded = held.Weapon.Magazine;
                    held.Jammed = false;
                    _spT = t;
                    _spLoaded = held.Loaded;
                    b.Player.AP = b.Cfg.ActionPoints;
                    _spEvents = b.Events.Count;
                    BattleView.DevReset();
                    BattleView.DevBurstMax = 0;
                    _note += "；你 " + s + " 打" + Nm(t) + " " + t.Pos + "（生命 501/1000），一次 " + held.Weapon.ShotsPerAction + " 发";
                    return true;
                },
                Act = () => ShootSure(_spT),
                Check = () =>
                {
                    Battle b = Cur() ?? RunSession.Current;
                    if (b == null || _spT == null) return "不对：房间没了";
                    int shots = 0, fleeAt = -1, firstShot = -1, lastShot = -1;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if ((e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.UnitId == b.Player.Id) { shots++; if (firstShot < 0) firstShot = i; lastShot = i; }
                        if (e.Type == EventType.FleeShuffled && e.UnitId == _spT.Id && fleeAt < 0) fleeAt = i;
                    }
                    int want = Weapons.ShotsFor(b.Cfg, new WeaponSpec { Kind = GunKind.Smg }, 65);
                    if (fleeAt < 0) return "不对：这一下规则层没洗进逃跑（没有 FleeShuffled），场面没摆出来；射击 " + shots + " 条，他生命 " + _spT.Hp + "/" + _spT.MaxHp;
                    bool between = fleeAt > firstShot && fleeAt < lastShot;

                    List<string> tail = BattleView.DevLogTail(16);
                    string hitP = Loc.T("nightrun.log.shot_hit", "").TrimEnd('。', '.', ' ');
                    string flee = Loc.T("nightrun.card.log_flee_shuffled", "");
                    int lastHitLine = -1, fleeLine = -1;
                    for (int i = 0; i < tail.Count; i++) { if (tail[i].StartsWith(hitP)) lastHitLine = i; if (tail[i].EndsWith(flee)) fleeLine = i; }
                    bool ok = shots == want && between && BattleView.DevBurstMax == want && fleeLine > lastHitLine && lastHitLine >= 0;
                    return (ok ? "对" : "不对") + "：射击 " + shots + " 条（要 " + want + "），规则层'萌生退意'" + (between ? "夹在几发中间" : "不在几发中间（第 " + (fleeAt - _spEvents) + " 个）")
                         + "；画面一串连着打出去 " + BattleView.DevBurstMax + " 发（要 " + want + "）；记录里'萌生退意'在第 " + fleeLine + " 行、最后一条'射击击中'在第 " + lastHitLine + " 行";
                }
            });


            ExpEnter("range-half", "霰弹枪扇形");
            _steps.Add(new Step
            {
                Slug = "shotgun-preview", Name = "半掩体后：右手换成“壁垒”霰弹枪，站到离一个木人正 2 格处，另一个木人挪到扇形里；左键点他（进入摆方向、正对他）",
                Look = "地图上扇形 3 格涂浅橙、站着人的两格涂红；扇形里每个人头上各一块牌子（大字'伤害约 M（最少–最多）'、第二行'至少命中一颗 N%'），第一块下面有灰字、没有'枪 N，距离…'那行命中构成；"
                     + "牌子互相不压、不压人、不出画面；底栏攻击按钮按下去的样子；提示行写霰弹射击",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, ShotgunId, "“壁垒”霰弹枪")) return false;
                    if (!b.Player.Hands[1].Weapon.Shotgun) return Fail("右手那把不是霰弹枪（WeaponSpec.Shotgun 为假）");
                    if (!FanStage(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevClick(_spT.Pos.X, _spT.Pos.Y, false);
                    BattleView.DevHover(_spT.Pos.X, _spT.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string t = BattleView.DevBadgeText ?? "";
                    int cells = BattleView.DevFanShown, want = b == null || _spT == null ? -1 : b.PreviewShotAt(GunHand(b), _spT.Pos).Fan.Count;

                    bool ok = cells >= 3 && BattleView.DevFanAiming && BattleView.DevFanCell.HasValue && _spT != null && BattleView.DevFanCell.Value == _spT.Pos
                        && want >= 2 && BattleView.DevBadgeCount == want;
                    return (ok ? "对：" : "不对：") + "扇形涂了 " + cells + " 格；摆方向 " + BattleView.DevFanAiming + "；牌子 " + BattleView.DevBadgeCount + " 块，扇形里看得见 " + want + " 人；指人细线 " + BattleView.DevBadgeLeads + " 条；牌子写'" + t + "'"
                        + (ok ? "" : "（要至少 3 格、正对他、牌子数 = 人数）");
                }
            });
            _steps.Add(new Step
            {
                Slug = "shotgun-fire", Name = "半掩体后：接着用霰弹枪打他",
                Look = "一次火光、一声枪响；一把铅弹（8 颗）同时（几乎同时）飞出去，各沿各的线：落在人身上的停在他身上，没碰到人的飞到扇形尽头或撞墙停下，钉在半掩体上的停在掩体那格冒火星；一颗没中的人身上飘'未命中'；每个人的结果在落在他身上的第一颗到他那一刻出；"
                     + "记录里扇形里每个人各一条'射击击中/未击中'；播放时地图上没有扇形涂色",
                Frames = 40, IntervalMs = 50, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _spT == null || !Ready(b)) return Fail("上一步没摆成");
                    BattleView.DevReset();
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    ShotPreview v = b.PreviewShot(h, _spT);
                    _spFan.Clear();
                    if (v.Fan != null) foreach (FanHit f in v.Fan) _spFan.Add(f.UnitId);
                    if (_spFan.Count < 2) return Fail("扇形里只有 " + _spFan.Count + " 个人");
                    _spEvents = b.Events.Count;
                    BattleView.DevClick(_spT.Pos.X, _spT.Pos.Y, false);
                    BattleView.DevHover(_spT.Pos.X, _spT.Pos.Y);
                    return BattleView.DevFanAiming || Fail("左键点他没有进入摆方向");
                },
                Act = () => { Battle b = Cur(); if (b == null || _spT == null) return false; BattleView.DevClick(_spT.Pos.X, _spT.Pos.Y, false); return b.Events.Count > _spEvents; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    var got = new List<string>();
                    bool ok = true;
                    foreach (int id in _spFan)
                    {
                        int n = 0;
                        string how = "";
                        for (int i = _spEvents; i < b.Events.Count; i++)
                        {
                            BattleEvent e = b.Events[i];
                            if ((e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.UnitId == b.Player.Id && e.TargetId == id)
                            {
                                n++;
                                how = (e.Type == EventType.ShotHit ? "击中" : "未击中") + "（第 " + e.Amount + " 颗）";
                            }
                        }
                        Unit u = b.Find(id);
                        got.Add(Nm(u) + " " + n + " 条" + (n == 1 ? " " + how : ""));
                        if (n != 1) ok = false;
                    }
                    return (ok ? "对：" : "不对：") + "扇形 " + _spFan.Count + " 人：" + string.Join("；", got.ToArray()) + (ok ? "" : "（每人要正好 1 条）");
                }
            });


            _steps.Add(new Step
            {
                Slug = "shotgun-pass", Name = "半掩体后：离你 2 格的木人只剩 1 点生命、正后方紧挨着站另一个木人；点前面那个进入摆方向",
                Look = "两个木人头上各一块牌子；后面那个的牌子多一行'含穿过…的弹丸'，伤害和几率不是 0；这一行不压别的字、不出画面",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    b.Player.AP = b.Cfg.ActionPoints;
                    if (!PassStage(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevClick(_spV.Pos.X, _spV.Pos.Y, false);
                    BattleView.DevHover(_spV.Pos.X, _spV.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _spT == null || _spV == null) return "不对：房间没了";
                    ShotPreview v = b.PreviewShotAt(GunHand(b), _spV.Pos);
                    bool passed = false;
                    foreach (FanHit f in v.Fan) if (f.UnitId == _spT.Id && f.PassedThrough && f.PassFrom == _spV.Id) passed = true;
                    string t = BattleView.DevBadgeText ?? "";
                    bool ok = BattleView.DevFanAiming && passed && t.Contains("含穿过");
                    _spV.Hp = _spV.MaxHp;
                    return (ok ? "对：" : "不对：") + "摆方向 " + BattleView.DevFanAiming + "；预告里后面那个算了穿过来的弹丸 " + passed + "；牌子写'" + t + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "shotgun-aim-between", Name = "半掩体后：霰弹枪点攻击按钮进入摆方向，鼠标指到没人的一格、扇形盖住两个以上的人",
                Look = "底栏攻击按钮按下去；扇形涂色盖住两个人；每个人头上各一块命中牌子（共 N 块，N = 扇形里的人数）；牌子互相不压、不压人；瞄准线画到鼠标指的那格",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    b.Player.AP = b.Cfg.ActionPoints;
                    if (!FanBetween(b, h, out _spAim)) return Fail("找不到一格没人、扇形能同时盖住两个人的瞄点");
                    BattleView.DevFanButton();
                    BattleView.DevHover(_spAim.X, _spAim.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int want = b.PreviewShotAt(GunHand(b), _spAim).Fan.Count;
                    bool ok = BattleView.DevFanAiming && BattleView.DevFanCell.HasValue && BattleView.DevFanCell.Value == _spAim && want >= 2 && BattleView.DevBadgeCount == want;
                    return (ok ? "对：" : "不对：") + "摆方向 " + BattleView.DevFanAiming + "，瞄 " + _spAim + "（那一格没人）；牌子 " + BattleView.DevBadgeCount + " 块，扇形里看得见 " + want + " 人；指人细线 " + BattleView.DevBadgeLeads + " 条；牌子写'" + (BattleView.DevBadgeText ?? "") + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "shotgun-aim-icon", Name = "半掩体后：还在摆方向，鼠标指着扇形里一个人的头顶图标（和真指上去同一串：图标说明 + 当作指着那一格）",
                Look = "没有图标说明框（深蓝紫底、青框那种）；瞄点跳到那个人那一格，扇形和每人一块命中牌子照画，牌子完整、没被盖住",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !BattleView.DevFanAiming) return Fail("不在摆方向");
                    ShotPreview v = b.PreviewShotAt(GunHand(b), _spAim);
                    if (v.Fan == null || v.Fan.Count == 0) return Fail("扇形里没人");
                    Unit u = b.UnitAt(v.Fan[0].Pos);
                    if (u == null) return Fail("扇形第一格没人");
                    _spIconCell = u.Pos;


                    if (!BattleView.DevIconEnter(u)) return Fail(Nm(u) + "头顶没有带说明的图标");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int want = b.PreviewShotAt(GunHand(b), _spIconCell).Fan.Count;
                    bool ok = BattleView.DevFanAiming && string.IsNullOrEmpty(BattleView.DevStatusTip) && BattleView.DevFanCell.HasValue && BattleView.DevFanCell.Value == _spIconCell && BattleView.DevBadgeCount == want && want >= 1;
                    return (ok ? "对：" : "不对：") + "摆方向 " + BattleView.DevFanAiming + "；图标说明 '" + (BattleView.DevStatusTip ?? "") + "'（预期空）；瞄 " + (BattleView.DevFanCell.HasValue ? BattleView.DevFanCell.Value.ToString() : "无") + "（预期 " + _spIconCell + "）；牌子 " + BattleView.DevBadgeCount + " 块（预期 " + want + "）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "shotgun-fire-between", Name = "半掩体后：接着左键，朝那一格开一枪（连拍，出动图用）",
                Look = "一次火光、一声枪响；一把弹丸（8 颗）在扇形张角里同时飞出去，比手枪的线短、细，各沿各的真线（散得不均匀）；中了的人身上停着落在他身上的那几颗、没中的人身边飞过去；两个人各一个结果，各在弹丸到他那一刻出（扣血飘数字或'未命中'），不等弹丸全部飞完；转为敌对、'!'在两人结果之后；"
                     + "没人站在瞄的那一格上；没有偷袭；记录里扇形里每个人各一条'射击击中/未击中'",
                Frames = 60, IntervalMs = 40, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || BattleView.DevFanAiming == false) return Fail("上一步没摆成");
                    BattleView.DevHover(_spAim.X, _spAim.Y);
                    int h = GunHand(b);
                    ShotPreview v = b.PreviewShotAt(h, _spAim);
                    _spFan.Clear();
                    if (v.Fan != null) foreach (FanHit f in v.Fan) _spFan.Add(f.UnitId);
                    if (_spFan.Count < 2) return Fail("扇形里只有 " + _spFan.Count + " 个人");
                    _spEvents = b.Events.Count;
                    _spLoaded = b.Player.Hands[h].Loaded;
                    return true;
                },

                Act = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevClick(_spAim.X, _spAim.Y, false); BattleView.DevHover(-1, -1); return b.Events.Count > _spEvents; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    var got = new List<string>();
                    bool ok = true;
                    foreach (int id in _spFan)
                    {
                        int n = 0;
                        for (int i = _spEvents; i < b.Events.Count; i++)
                        {
                            BattleEvent e = b.Events[i];
                            if ((e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.UnitId == b.Player.Id && e.TargetId == id) n++;
                        }
                        got.Add(Nm(b.Find(id)) + " " + n + " 条");
                        if (n != 1) ok = false;
                    }
                    int blasts = 0, amount0 = 0, sneaks = 0;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.Type == EventType.ShotgunBlast) { blasts++; if (e.Amount != _spFan.Count) ok = false; }
                        if (e.Type == EventType.ShotHit && e.Amount == 0) amount0++;
                        if (e.Type == EventType.SneakAttack) sneaks++;
                    }
                    if (blasts != 1 || amount0 != 0 || sneaks != 0) ok = false;
                    return (ok ? "对：" : "不对：") + "两人中间开一枪：" + string.Join("；", got.ToArray()) + "；ShotgunBlast " + blasts + " 件，Amount 0 的那一发 " + amount0 + " 个，偷袭 " + sneaks + " 次";
                }
            });

            _steps.Add(new Step
            {
                Slug = "shotgun-reaim", Name = "半掩体后：开完枪换穿甲弹，马上再进入摆方向瞄同一格", Shot = false,
                Look = "牌子上的数是按现在的弹、现在各人的血算的",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    BattleView.DevReset();
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Hands[h].Loaded = Math.Max(2, b.Player.Hands[h].Loaded);
                    AmmoKind was = b.Player.Hands[h].Rounds;
                    b.Player.Hands[h].Rounds = AmmoKind.Piercing;
                    BattleView.DevFanButton();
                    BattleView.DevHover(_spAim.X, _spAim.Y);
                    ShotPreview v = b.PreviewShotAt(h, _spAim);
                    string t = BattleView.DevBadgeText ?? "";
                    b.Player.Hands[h].Rounds = was;
                    BattleView.DevReset();
                    if (v.Fan == null || v.Fan.Count == 0) return Fail("扇形里没人了");
                    FanHit f = v.Fan[v.Fan.Count - 1];
                    string big = Loc.T("nightrun.battle.badge_pellet_dmg", f.AvgDamage, f.MinDamage, f.MaxDamage);
                    return (t.Contains(big) && t.Contains(Loc.T("nightrun.battle.badge_pellet_any", f.AnyHitPct))) || Fail("牌子不是现在的数：写 '" + t + "'，现在算是 '" + big + "'");
                },
                Check = () => "对：再瞄同一格，牌子是现在的数"
            });
            _steps.Add(new Step
            {
                Slug = "shotgun-fire-empty", Name = "半掩体后：霰弹枪再进入摆方向，指到扇形里一个人都没有的一格，左键开一枪",
                Look = "枪口火光、枪声；弹丸飞到扇形尽头（或撞墙停住，墙后不画）；没有人被打、没有飘字；开枪前牌子写'扇形内无目标 / 仍消耗 1 发弹药'",
                Frames = 40, IntervalMs = 50, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Hands[h].Loaded = Math.Max(2, b.Player.Hands[h].Loaded);
                    if (!FanEmpty(b, h, out _spAim)) return Fail("找不到扇形里一个人都没有、看得见的一格");
                    _spEvents = b.Events.Count;
                    _spLoaded = b.Player.Hands[h].Loaded;
                    _spAp = b.Player.AP;
                    BattleView.DevFanButton();
                    BattleView.DevHover(_spAim.X, _spAim.Y);
                    string t = BattleView.DevBadgeText ?? "";
                    return t.Contains("扇形内无目标") || t.Contains("No target in the spread") || Fail("牌子没写'扇形内无目标'：" + t);
                },
                Act = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevClick(_spAim.X, _spAim.Y, false); return b.Events.Count > _spEvents; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b), shots = 0, dmg = 0, blasts = 0;
                    bool kicked = false;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                    {
                        EventType ty = b.Events[i].Type;
                        if (ty == EventType.ShotHit || ty == EventType.ShotMiss) shots++;
                        if (ty == EventType.Damaged) dmg++;
                        if (ty == EventType.ShotgunBlast) blasts++;
                        if (ty == EventType.KickedBack) kicked = true;
                    }
                    bool ok = shots == 0 && dmg == 0 && blasts == 1 && b.Player.Hands[h].Loaded == _spLoaded - 1 && b.Player.AP == (kicked ? 0 : _spAp - b.Cfg.CostAttack);
                    return (ok ? "对：" : "不对：") + "对着空处开：打出结果 " + shots + " 条、掉血 " + dmg + " 次、ShotgunBlast " + blasts + " 件；弹匣 " + _spLoaded + " → " + b.Player.Hands[h].Loaded + "；行动点 " + _spAp + " → " + b.Player.AP;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shotgun-cancel", Name = "半掩体后：霰弹枪进入摆方向，右键退出（不移动、不花行动点）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    b.Player.AP = b.Cfg.ActionPoints;
                    Pos at = b.Player.Pos;
                    int ap = b.Player.AP, loaded = b.Player.Hands[h].Loaded;
                    BattleView.DevFanButton();
                    bool entered = BattleView.DevFanAiming;
                    Pos far = default(Pos);
                    bool found = false;
                    for (int i = 0; i < b.Grid.Count && !found; i++) { Pos p = b.Grid.At(i); if (b.Grid.Walkable(p) && b.UnitAt(p) == null && p != at) { far = p; found = true; } }
                    BattleView.DevHover(far.X, far.Y);
                    BattleView.DevClick(far.X, far.Y, true);
                    bool ok = entered && !BattleView.DevFanAiming && b.Player.Pos == at && b.Player.AP == ap && b.Player.Hands[h].Loaded == loaded;
                    string r = (ok ? "对：" : "不对：") + "进入摆方向 " + entered + "；右键后仍在摆方向 " + BattleView.DevFanAiming + "；位置 " + b.Player.Pos + "（原 " + at + "）；行动点 " + b.Player.AP + "（原 " + ap + "）";
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 霰弹摆方向右键取消：" + r);
                    return true;
                }
            });


            ExpEnter("den-clear-1", "霰弹枪指墙后的人、平时指头顶图标");
            _steps.Add(new Step
            {
                Slug = "shotgun-icon-blocked", Name = "贼窝清场 1：霰弹枪摆方向，先指一格看得见的地方，再指墙后那个人的头顶图标（走真鼠标同一个函数）",
                Look = "那个人头上一块红字牌子'视线受阻 / 无法射击'；地图上没有扇形涂色、没有瞄准线，不留上一格的扇形和'扇形内无目标'；没有图标说明框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, ShotgunId, "“壁垒”霰弹枪")) return false;
                    Pos o;
                    _spT = null;
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly && !u.Down && !b.CanAimAt(u.Pos, out o)) { _spT = u; break; }
                    if (_spT == null) return Fail("找不到从入口瞄不到的人");

                    Pos near = default(Pos);
                    int best = int.MaxValue;
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        Pos c = b.Grid.At(i);
                        if (!b.CanAimAt(c, out o)) continue;

                        if (b.PreviewShotAt(GunHand(b), c).Fan.Exists(f => f.Pos == _spT.Pos)) continue;
                        int d = Math.Abs(c.X - _spT.Pos.X) + Math.Abs(c.Y - _spT.Pos.Y);
                        if (d < best) { best = d; near = c; }
                    }
                    if (best == int.MaxValue) return Fail("一格能瞄的都没有");
                    _spAim = near;
                    BattleView.DevFanButton();
                    if (!BattleView.DevFanAiming) return Fail("点攻击按钮没有进入摆方向");
                    BattleView.DevHover(near.X, near.Y);
                    if (!BattleView.DevIconEnter(_spT)) return Fail(Nm(_spT) + "头顶没有带说明的图标");
                    _note += "；" + Nm(_spT) + " 在 " + _spT.Pos + "，先指 " + near;
                    return true;
                },
                Check = () =>
                {
                    string t = BattleView.DevBadgeText ?? "", want = Loc.T("nightrun.battle.los_blocked") + "　" + Loc.T("nightrun.battle.badge_cannot_shoot");
                    Pos? hv = BattleView.DevHoverPos;
                    bool ok = BattleView.DevFanAiming && _spT != null && hv.HasValue && hv.Value == _spT.Pos && string.IsNullOrEmpty(BattleView.DevStatusTip)
                        && BattleView.DevBadgeCount == 1 && t == want && BattleView.DevFanShown == 0;
                    return (ok ? "对：" : "不对：") + "摆方向 " + BattleView.DevFanAiming + "；悬停格 " + (hv.HasValue ? hv.Value.ToString() : "无") + "（预期 " + (_spT != null ? _spT.Pos.ToString() : "?") + "）；"
                        + "图标说明 '" + (BattleView.DevStatusTip ?? "") + "'（预期空）；牌子 " + BattleView.DevBadgeCount + " 块写'" + t + "'（预期 1 块'" + want + "'）；扇形涂了 " + BattleView.DevFanShown + " 格（预期 0）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "icon-plain-one-tip", Name = "贼窝清场 1：接着右键退出摆方向，鼠标没挪开、还在他头顶图标上（刷新后图标重建，再进来一次）",
                Look = "只有图标那个小说明框（'尚未发现你：……'）；他本人的说明框（名字、生命、持有……）不出，两个框不叠",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _spT == null || !BattleView.DevFanAiming) return Fail("上一步没摆成");
                    BattleView.DevClick(_spT.Pos.X, _spT.Pos.Y, true);
                    if (BattleView.DevFanAiming) return Fail("右键没有退出摆方向");
                    if (!BattleView.DevIconEnter(_spT)) return Fail(Nm(_spT) + "头顶没有带说明的图标");
                    return true;
                },
                Check = () =>
                {
                    string info = BattleView.DevHoverInfo, tip = BattleView.DevStatusTip ?? "";
                    Pos? hv = BattleView.DevHoverPos;
                    bool ok = !BattleView.DevFanAiming && tip != "" && string.IsNullOrEmpty(info) && !hv.HasValue;
                    return (ok ? "对：" : "不对：") + "图标说明 '" + tip + "'（预期有）；人的说明框 '" + (info ?? "") + "'（预期空）；悬停格 " + (hv.HasValue ? hv.Value.ToString() : "无") + "（预期无）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "shotgun-fire-stale-aim", Name = "贼窝清场 1：霰弹枪摆方向，先指一格能瞄的，再指一格瞄不了的空地板（瞄点留着），在那格地板上左键",
                Look = "左键前：扇形、牌子、瞄准线还画在先指的那一格；左键后开了一枪，弹丸朝先指的那一格飞；左下角不出'视线受阻'",
                Frames = 30, IntervalMs = 50, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, ShotgunId, "“壁垒”霰弹枪")) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Hands[h].Loaded = Math.Max(1, b.Player.Hands[h].Loaded);
                    b.Player.Hands[h].Jammed = false;
                    Pos o, bad = default(Pos), aim = default(Pos);
                    bool foundBad = false;
                    for (int i = 0; i < b.Grid.Count && !foundBad; i++)
                    {
                        Pos c = b.Grid.At(i);
                        if (c == b.Player.Pos || !b.Grid.Walkable(c) || b.UnitAt(c) != null || b.CanAimAt(c, out o)) continue;
                        bad = c; foundBad = true;
                    }
                    if (!foundBad) return Fail("找不到瞄不了的空地板");
                    int best = int.MaxValue;
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        Pos c = b.Grid.At(i);
                        if (!b.CanAimAt(c, out o)) continue;
                        int d = Math.Abs(c.X - bad.X) + Math.Abs(c.Y - bad.Y);
                        if (d < best) { best = d; aim = c; }
                    }
                    if (best == int.MaxValue) return Fail("一格能瞄的都没有");
                    _spAim = aim; _spIconCell = bad;
                    BattleView.DevFanButton();
                    if (!BattleView.DevFanAiming) return Fail("点攻击按钮没有进入摆方向");
                    BattleView.DevHover(aim.X, aim.Y);
                    BattleView.DevHover(bad.X, bad.Y);
                    if (!BattleView.DevFanCell.HasValue || BattleView.DevFanCell.Value != aim) return Fail("指着瞄不了的地板时瞄点没留在 " + aim + "：" + BattleView.DevFanCell);
                    _spEvents = b.Events.Count;
                    _spLoaded = b.Player.Hands[h].Loaded;
                    _spAp = b.Player.AP;
                    _note += "；先指 " + aim + "，再指瞄不了的 " + bad + "（预览从 " + b.PreviewShotAt(h, aim).From + " 开）";
                    return true;
                },
                Act = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevClick(_spIconCell.X, _spIconCell.Y, false); BattleView.DevHover(-1, -1); return b.Events.Count > _spEvents; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b), blasts = 0;
                    Pos to = default(Pos);
                    for (int i = _spEvents; i < b.Events.Count; i++)
                        if (b.Events[i].Type == EventType.ShotgunBlast) { blasts++; to = b.Events[i].To; }
                    string hint = BattleView.DevHint ?? "";
                    bool noSight = hint == Loc.T("nightrun.battle.attack_no_sight");
                    bool ok = blasts == 1 && to == _spAim && !noSight && h >= 0 && b.Player.Hands[h].Loaded == _spLoaded - 1 && b.Player.AP == _spAp - b.Cfg.CostAttack;
                    return (ok ? "对：" : "不对：") + "在瞄不了的 " + _spIconCell + " 上左键：ShotgunBlast " + blasts + " 件，朝 " + (blasts > 0 ? to.ToString() : "无") + "（预期 " + _spAim + "）；提示 '" + hint + "'（不该是视线受阻）；"
                        + "行动点 " + _spAp + " → " + b.Player.AP;
                }
            });


            ExpEnter("range-half", "流弹");
            _steps.Add(new Step
            {
                Slug = "stray-preview", Name = "半掩体后：右手巢火；你、木人 B（2 格）、木人 A（4 格）站成一条直线，B 挡在正中间；选定 A、指着他",
                Look = "黑色命中牌子大字命中很低（接近 0）；构成那一行下面一行灰字'小偷B挡在线上 -N'（构成各项加起来减 N 等于大字）；最下面一行灰字'可能波及：小偷B N%'；牌子不压人",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    if (!StrayStage(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevClick(_spT.Pos.X, _spT.Pos.Y, false);
                    BattleView.DevHover(_spT.Pos.X, _spT.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string t = BattleView.DevBadgeText ?? "";
                    string want = Loc.T("nightrun.battle.row_strays", BattleView.DevName(_spV.Id) + " ");
                    Battle b = Cur();
                    int gh = b != null ? GunHand(b) : -1;
                    ShotPreview pv = gh >= 0 && _spT != null ? b.PreviewShot(gh, _spT) : default(ShotPreview);

                    string block = Loc.T("nightrun.battle.row_blocked", BattleView.DevName(_spV.Id), pv.BlockPct);
                    bool ok = t.Contains(want) && pv.BlockPct > 0 && pv.BlockerId == _spV.Id && t.Contains(block);
                    return (ok ? "对：" : "不对：") + "牌子写'" + t + "'；BlockPct " + pv.BlockPct + "、挡的人 " + pv.BlockerId + "（B 是 " + _spV.Id + "）、大字 " + pv.Chance
                        + (ok ? "" : "（要有'" + want + "N%'和'" + block + "'）");
                }
            });

            _steps.Add(new Step
            {
                Slug = "stray-fold", Name = "同一发，没按明细键：收起的命中牌子也写谁挡在线上",
                Look = "矮的黑色命中牌子：大字命中很低，分隔线上面一行'小偷B挡在线上 -N'，下面有'可能波及：小偷B N%'和'按住 左Shift：明细'；字不出框、牌子不压人",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _spT == null || _spV == null) return Fail("上一步没摆成");
                    BattleView.DevFold = true;
                    BattleView.DevReset();
                    BattleView.DevClick(_spT.Pos.X, _spT.Pos.Y, false);
                    BattleView.DevHover(_spT.Pos.X, _spT.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string t = BattleView.DevBadgeText ?? "";
                    BattleView.DevFold = false;
                    Battle b = Cur();
                    int gh = b != null ? GunHand(b) : -1;
                    ShotPreview pv = gh >= 0 && _spT != null ? b.PreviewShot(gh, _spT) : default(ShotPreview);
                    string block = _spV != null ? Loc.T("nightrun.battle.row_blocked", BattleView.DevName(_spV.Id), pv.BlockPct) : "";
                    string hint = Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail));
                    bool ok = pv.BlockPct > 0 && t.Contains(block) && t.Contains(hint);
                    return (ok ? "对：" : "不对：") + "收起的牌子写'" + t + "'" + (ok ? "" : "（要有'" + block + "'和'" + hint + "'）");
                }
            });
            _steps.Add(new Step
            {
                Slug = "stray-hit", Name = "半掩体后：这一枪必落进 A 的身形（掩体、闪避临时清零），打 A（B 挡在中间）",
                Look = "子弹从你飞到 B 身上就停（不画到 A），A 身上飘'未命中'；B 出命中声、扣血飘'-N'；"
                     + "记录'射击未击中小偷A。''流弹击中小偷B。''小偷B受到 N 点伤害。'",
                Frames = 40, IntervalMs = 50, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _spT == null || _spV == null || !Ready(b)) return Fail("上一步没摆成");
                    BattleView.DevReset();
                    _spV.Armor = 0;
                    _spV.Hp = _spV.MaxHp;
                    _spEvents = b.Events.Count;
                    _note = "你 " + b.Player.Pos + "，A=" + Nm(_spT) + " " + _spT.Pos + "，B=" + Nm(_spV) + " " + _spV.Pos + "（挡在中间）；这一枪必落进 A 的身形";
                    return true;
                },
                Act = () => ShootStray(),
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool stray = false, hurt = false;
                    int outcome = -1;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.Type == EventType.ShotMiss && e.TargetId == _spT.Id) outcome = e.Outcome;
                        if (e.Type != EventType.StrayHit || e.TargetId != _spV.Id) continue;
                        stray = true;
                        if (i + 1 < b.Events.Count && b.Events[i + 1].Type == EventType.Damaged && b.Events[i + 1].UnitId == _spV.Id && b.Events[i + 1].Amount > 0) hurt = true;
                    }
                    string line = Loc.T("nightrun.log.stray_hit_yours", BattleView.DevName(_spV.Id));
                    bool log = BattleView.DevLogHas(line);
                    string got = (stray ? "有" : "没有") + "打中" + Nm(_spV) + "的流弹" + (hurt ? "，紧跟着他掉血" : stray ? "，但后面没跟着他掉血" : "")
                        + (log ? "；记录有'" : "；记录没有'") + line + "'；没打中 A 的那一发结果种类 " + outcome + "（要 5 = 被前面的人挡下）";
                    return (stray && hurt && log && outcome == (int)ShotOutcome.Blocked ? "对：" : "不对：") + got;
                }
            });


            ExpEnter("range-half", "真实弹道：掩体火星、贴脸闪开");
            _steps.Add(new Step
            {
                Slug = "ballistic-cover", Name = "半掩体后：右手巢火，站到一个躲在箱子后的木人 3–5 格外；这一枪临时定死落在钉住那一档（Battle.DevForceFate），打他",
                Look = "子弹停在他身前那格箱子上（不画到他身上），停下的那一点冒一小团黄橙火星（像素块，往你这边溅开一下就没）；他身上飘'未命中'；记录'射击未击中'",
                Frames = 30, IntervalMs = 40, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    if (!CoverStand(b, h)) return false;
                    _spEvents = b.Events.Count;
                    BattleView.DevSparks = 0;
                    Floater.DevSeen.Clear();
                    BattleView.DevReset();
                    return true;
                },
                Act = () => ShootForced(_spT, 100, 0),
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _spT == null) return "不对：房间没了";
                    BattleEvent? miss = null;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                        if (b.Events[i].Type == EventType.ShotMiss && b.Events[i].TargetId == _spT.Id) { miss = b.Events[i]; break; }
                    if (!miss.HasValue) return "不对：这一枪没有打他的'未击中'";
                    BattleEvent e = miss.Value;
                    Pos end = new Pos((int)Math.Floor((e.EndX + 500) / 1000.0), (int)Math.Floor((e.EndY + 500) / 1000.0));
                    bool box = b.Grid.InBounds(end) && b.Grid.Get(end) == Terrain.HalfCover;
                    bool ok = e.Outcome == (int)ShotOutcome.Cover && box && BattleView.DevSparks >= 1;
                    return (ok ? "对：" : "不对：") + "结果种类 " + e.Outcome + "（要 2 = 钉在他的掩体上）；子弹停在 " + end + "（" + (box ? "是半掩体" : "不是半掩体") + "，" + e.EndX + "," + e.EndY + "）；冒火星 " + BattleView.DevSparks + " 次（要至少 1）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ballistic-dodge", Name = "半掩体后：右手巢火，贴着一个木人（1 格）；这一枪临时设成他必闪开（命中下限 0、贴身闪避 100），打他",
                Look = "子弹穿过他的身形接着往后飞（不停在他身上），他身上飘'" + Loc.T("nightrun.battle.float_dodge") + "'（和'未命中'同样的灰字、同样往上飘）；记录'射击未击中'",
                Frames = 30, IntervalMs = 40, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    Unit t; Pos s;
                    if (!StandAt(b, 1, out t, out s)) return Fail("找不到贴着木人、打得到他的空格");
                    Teleport(b, s);
                    _spT = t;
                    _spEvents = b.Events.Count;
                    Floater.DevSeen.Clear();
                    BattleView.DevReset();
                    _note += "；你 " + s + " 贴着" + Nm(t) + " " + t.Pos;
                    return true;
                },
                Act = () => ShootForced(_spT, 0, 100),
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _spT == null) return "不对：房间没了";
                    int outcome = -1;
                    for (int i = _spEvents; i < b.Events.Count; i++)
                        if (b.Events[i].Type == EventType.ShotMiss && b.Events[i].TargetId == _spT.Id) { outcome = b.Events[i].Outcome; break; }
                    string word = Loc.T("nightrun.battle.float_dodge");
                    bool floated = Floater.DevSeen.Contains(word), missWord = Floater.DevSeen.Contains(Loc.T("nightrun.battle.float_miss"));
                    bool ok = outcome == (int)ShotOutcome.Dodge && floated && !missWord;
                    return (ok ? "对：" : "不对：") + "结果种类 " + outcome + "（要 3 = 闪开）；飘过的字：" + string.Join("、", Floater.DevSeen.ToArray()) + "（要有'" + word + "'、不要'未命中'）";
                }
            });


            ExpEnter("range-half", "左轮、霰弹枪换弹");
            AddReloadSteps("reload-45", RevolverId, "兰斯维尔左轮", ModItems.Ammo45, 45, ".45 AFP弹药");
            AddReloadSteps("reload-12g", ShotgunId, "“壁垒”霰弹枪", SellerStock.Ammo12, 12, "12号口径弹药");


            _steps.Add(new Step
            {
                Slug = "spread-tooltips", Name = "物品提示框：.45 AFP弹药、12号口径弹药、霰弹枪、冲锋枪、左轮各生成一件，拼出'[夜行]'那一段", Shot = false,
                Stage = () => { SpreadTooltips(); return true; }
            });


            _steps.Add(new Step
            {
                Slug = "spread-restore", Name = "右手换回巢火（无消音器）", Shot = false,
                Stage = () =>
                {
                    string why;
                    bool ok = RunSession.DevHoldGun(false, out why);
                    ProbeLog.Line("[巡检] 散布一组收尾：" + (ok ? RunSession.DevHoldNote : "没换回去：" + why));
                    BattleView.DevReset();
                    return true;
                }
            });
        }





        private static bool HoldGun(Battle b, string id, string label)
        {
            string made = "", what;
            bool carried = false;
            foreach (HandOption o in RunSession.DevGuns()) if (o.Item != null && o.Item.identifier == id) carried = true;
            if (!carried)
                for (int i = 0; i < 2; i++)
                    if (GameBridge.DevMakeRoom(out what)) made += (made == "" ? "" : "、") + what;
            string why = "";
            bool ok = false;
            for (int i = 0; i < 16 && !ok; i++)
            {
                ok = RunSession.DevHoldGunId(id, label, out why);
                if (ok) break;
                if (!why.StartsWith("地面放不下")) return Fail(why);
                if (!GameBridge.DevMakeRoom(out what, true)) return Fail(why + "，也腾不出地方");
                made += (made == "" ? "" : "、") + what;
            }
            if (!ok) return Fail(why);
            HeldItem r = b.Player.Hands[1];
            if (r == null || r.Weapon == null || r.Weapon.Id != id) return Fail("右手没换成 " + id + "（" + RunSession.DevHoldNote + "）");
            b.Player.AP = b.Cfg.ActionPoints;
            _note = RunSession.DevHoldNote + (made != "" ? "；为放它销毁了搜来的 " + made : "");
            return true;
        }


        private static bool StandAt(Battle b, int dist, out Unit target, out Pos stand)
        {
            target = null;
            stand = default(Pos);
            int best = int.MaxValue;
            foreach (Unit t in Others(b))
                for (int i = 0; i < b.Grid.Count; i++)
                {
                    Pos s = b.Grid.At(i);
                    if (s != b.Player.Pos && !Free(b, s)) continue;
                    if (b.Grid.RangeCells(s, t.Pos) != dist || !b.CanShoot(b.Player, s, t.Pos)) continue;
                    int score = b.CoverAgainst(s, t.Pos) ? 1 : 0;
                    if (score < best) { best = score; target = t; stand = s; }
                    if (best == 0) return true;
                }
            return target != null;
        }


        private static bool PassStage(Battle b)
        {
            int h = GunHand(b);
            List<Unit> people = Others(b);
            if (people.Count < 2) return Fail("房里不到两个木人");
            Unit a = people[0], v = people[1];
            Pos orig = b.Player.Pos, ao = a.Pos, vo = v.Pos;

            if (b.Dummies && v.Gun != null) { v.Gun = null; _note += "；前面的 " + Nm(v) + " 放下枪（持枪木人打不倒）"; }
            Pos[] dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos s = b.Grid.At(i);
                if (s != orig && !Free(b, s)) continue;
                foreach (Pos d in dirs)
                {
                    bool clear = true;
                    for (int k = 1; k <= 3 && clear; k++)
                    {
                        Pos c = new Pos(s.X + d.X * k, s.Y + d.Y * k);
                        if (!b.Grid.InBounds(c) || (!Free(b, c) && c != ao && c != vo && c != orig)) clear = false;
                    }
                    if (!clear) continue;
                    a.Pos = new Pos(-1, -1); v.Pos = new Pos(-1, -1);
                    b.Player.Pos = s;
                    v.Pos = new Pos(s.X + d.X * 2, s.Y + d.Y * 2);
                    a.Pos = new Pos(s.X + d.X * 3, s.Y + d.Y * 3);
                    v.Hp = 1;
                    a.Hp = a.MaxHp;
                    bool passed = false;
                    ShotPreview pv = b.PreviewShotAt(h, v.Pos);
                    if (pv.Visible && pv.Fan != null)
                        foreach (FanHit f in pv.Fan) if (f.UnitId == a.Id && f.PassedThrough && f.PassFrom == v.Id) passed = true;
                    if (!passed)
                    {
                        v.Hp = v.MaxHp; a.Pos = ao; v.Pos = vo; b.Player.Pos = orig;
                        continue;
                    }
                    _spT = a; _spV = v;
                    b.Player.Pos = orig;
                    Teleport(b, s);
                    _note += "；你 " + s + "，前面 " + Nm(v) + " " + v.Pos + "，后面 " + Nm(a) + " " + a.Pos;
                    return true;
                }
            }
            a.Pos = ao; v.Pos = vo; b.Player.Pos = orig;
            return Fail("找不到能摆成打倒就穿的直线");
        }





        private static bool FanStage(Battle b)
        {
            int h = GunHand(b);
            if (h < 0) return Fail("手上没有枪");
            Pos orig = b.Player.Pos;
            Pos[] dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            List<Unit> people = Others(b);
            foreach (Unit t in people)
                foreach (Pos d in dirs)
                {
                    Pos s = new Pos(t.Pos.X - 2 * d.X, t.Pos.Y - 2 * d.Y);
                    if (!b.Grid.InBounds(s) || (s != orig && !Free(b, s))) continue;
                    b.Player.Pos = s;
                    ShotPreview v = b.PreviewShot(h, t);
                    b.Player.Pos = orig;
                    if (!v.Visible || v.FanCells == null || v.FanCells.Count < 3) continue;

                    Pos cell = default(Pos);
                    bool found = false;
                    for (int k = 1; k < v.FanCells.Count && !found; k++)
                        if (Free(b, v.FanCells[k]) && b.Grid.RangeCells(s, v.FanCells[k]) == 2) { cell = v.FanCells[k]; found = true; }
                    for (int k = 1; k < v.FanCells.Count && !found; k++)
                        if (Free(b, v.FanCells[k])) { cell = v.FanCells[k]; found = true; }
                    if (!found) continue;
                    Unit mover = null;
                    foreach (Unit u in people) if (u != t && (mover == null || b.Grid.Distance(u.Pos, t.Pos) > b.Grid.Distance(mover.Pos, t.Pos))) mover = u;
                    if (mover == null) return Fail("房里只有一个木人");
                    Pos moverFrom = mover.Pos;
                    mover.Pos = cell;
                    Teleport(b, s);
                    ShotPreview after = b.PreviewShot(h, t);
                    if (after.Fan == null || after.Fan.Count < 2)
                    {
                        mover.Pos = moverFrom;
                        Teleport(b, orig);
                        continue;
                    }
                    _spT = t;
                    _note += "；你 " + s + " 打" + Nm(t) + " " + t.Pos + "，" + Nm(mover) + " 从 " + moverFrom + " 挪到 " + cell + "；扇形 " + after.FanCells.Count + " 格、" + after.Fan.Count + " 人";
                    ProbeLog.Line("[巡检] 霰弹扇形：你 " + s + "，目标" + Nm(t) + " " + t.Pos + "，" + Nm(mover) + " 挪到 " + cell + "，扇形 " + after.FanCells.Count + " 格、" + after.Fan.Count + " 人");
                    return true;
                }
            return Fail("找不到离木人正 2 格、扇形里还能挪进一个人的站位");
        }






        private static bool FanBetween(Battle b, int h, out Pos aim)
        {
            aim = default(Pos);
            List<Unit> people = Others(b);
            if (people.Count < 2) return Fail("房里不到两个木人");
            foreach (Unit u in people) u.Hp = u.MaxHp;
            Unit a = people[0], c = people[1];
            Pos orig = b.Player.Pos, ao = a.Pos, co = c.Pos;
            Pos[] dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos s = b.Grid.At(i);
                if (s != orig && !Free(b, s)) continue;
                foreach (Pos d in dirs)
                for (int k = 2; k <= 4; k++)
                {
                    Pos x = new Pos(s.X + k * d.X, s.Y + k * d.Y);
                    Pos side = d.X != 0 ? new Pos(0, 1) : new Pos(1, 0);
                    Pos p1 = x + side, p2 = x - side;
                    var need = new List<Pos> { x, p1, p2 };
                    for (int j = 1; j < k; j++) need.Add(new Pos(s.X + j * d.X, s.Y + j * d.Y));
                    bool ok = true;
                    foreach (Pos p in need)
                        if (!b.Grid.InBounds(p) || (p != ao && p != co && p != orig && !Free(b, p))) ok = false;
                    if (!ok) continue;
                    a.Pos = new Pos(-1, -1); c.Pos = new Pos(-1, -1);
                    b.Player.Pos = s;
                    a.Pos = p1; c.Pos = p2;
                    ShotPreview v = b.PreviewShotAt(h, x);
                    bool both = false, hasA = false, hasC = false;
                    if (v.Visible && v.Shotgun && b.ShotTargetAt(x) == null && b.Grid.RangeCells(s, x) == k && v.Fan != null && v.FanCells.Contains(p1) && v.FanCells.Contains(p2))
                    {
                        foreach (FanHit f in v.Fan) { if (f.UnitId == a.Id) hasA = true; if (f.UnitId == c.Id) hasC = true; }
                        both = hasA && hasC;
                    }
                    if (!both) { a.Pos = ao; c.Pos = co; b.Player.Pos = orig; continue; }
                    b.Player.Pos = orig;
                    Teleport(b, s);
                    aim = x;
                    _note += "；你 " + s + " 瞄 " + x + "（没人），" + Nm(a) + " 挪到 " + p1 + "、" + Nm(c) + " 挪到 " + p2 + "；扇形 " + v.FanCells.Count + " 格、" + v.Fan.Count + " 人";
                    ProbeLog.Line("[巡检] 霰弹两人中间：你 " + s + "，瞄 " + x + "，" + Nm(a) + " 从 " + ao + " 挪到 " + p1 + "，" + Nm(c) + " 从 " + co + " 挪到 " + p2 + "，扇形 " + v.Fan.Count + " 人");
                    return true;
                }
            }
            a.Pos = ao; c.Pos = co; b.Player.Pos = orig;
            return false;
        }


        private static bool FanEmpty(Battle b, int h, out Pos aim)
        {
            aim = default(Pos);
            int best = -1;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos x = b.Grid.At(i);
                if (b.ShotTargetAt(x) != null) continue;
                ShotPreview v = b.PreviewShotAt(h, x);
                if (!v.Visible || !v.Shotgun || v.Fan.Count != 0 || v.FanCells.Count == 0) continue;
                int d = b.Grid.RangeCells(b.Player.Pos, x);
                if (d > best && d <= 5) { best = d; aim = x; }
            }
            return best >= 0;
        }






        private static bool StrayStage(Battle b)
        {
            int h = GunHand(b);
            if (h < 0) return Fail("手上没有枪");
            List<Unit> people = Others(b);
            if (people.Count < 2) return Fail("房里不到两个木人");
            Unit a = people[0], v = people[1];
            Pos orig = b.Player.Pos, ao = a.Pos, vo = v.Pos;
            Pos[] dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos s = b.Grid.At(i);
                if (s != orig && !Free(b, s)) continue;
                foreach (Pos d in dirs)
                {
                    bool clear = true;
                    for (int k = 1; k <= 4 && clear; k++)
                    {
                        Pos c = new Pos(s.X + d.X * k, s.Y + d.Y * k);
                        if (!b.Grid.InBounds(c) || (!Free(b, c) && c != ao && c != vo && c != orig)) clear = false;
                    }
                    if (!clear) continue;
                    Pos at = new Pos(s.X + d.X * 4, s.Y + d.Y * 4), bt = new Pos(s.X + d.X * 2, s.Y + d.Y * 2);
                    a.Pos = new Pos(-1, -1); v.Pos = new Pos(-1, -1);
                    b.Player.Pos = s;
                    a.Pos = at; v.Pos = bt;
                    bool ok = b.CanShoot(b.Player, s, at);
                    bool listed = false;
                    if (ok)
                    {
                        ShotPreview pv = b.PreviewShot(h, a);
                        if (pv.Visible && pv.Strays != null) foreach (StrayOdds o in pv.Strays) if (o.UnitId == v.Id) listed = true;
                        if (pv.BlockPct <= 0 || pv.BlockerId != v.Id) listed = false;
                    }
                    if (!ok || !listed)
                    {
                        a.Pos = ao; v.Pos = vo; b.Player.Pos = orig;
                        continue;
                    }
                    _spT = a; _spV = v;
                    Teleport(b, s);
                    _note += "；你 " + s + "，A=" + Nm(a) + " " + at + "，B=" + Nm(v) + " " + bt;
                    ProbeLog.Line("[巡检] 流弹：你 " + s + "，A=" + Nm(a) + " 从 " + ao + " 挪到 " + at + "，B=" + Nm(v) + " 从 " + vo + " 挪到 " + bt);
                    return true;
                }
            }
            a.Pos = ao; v.Pos = vo; b.Player.Pos = orig;
            return Fail("找不到能让你、B、A 站成一条直线（B 在正中间、别的格子空着）的地方");
        }





        private static bool ShootStray() { return ShootSure(_spT); }





        private static bool ShootForced(Unit t, int cover, int dodge, int cap = 0)
        {
            Battle b = Cur();
            if (b == null || t == null) return false;
            int h = GunHand(b);
            if (h < 0) return Fail("手上没有枪");
            if (cover > 0)
            {
                b.DevForceFate = ShotOutcome.Cover;
                try { return Shoot(b, t); }
                finally { b.DevForceFate = ShotOutcome.None; }
            }
            WeaponSpec w = b.Player.Hands[h].Weapon;
            RulesConfig c = b.Cfg;
            int oldHit = w.HitPct, oldMin = c.HitMin, oldMax = c.HitMax;
            GunClassDef[] oldClasses = c.GunClasses;
            c.GunClasses = c.Clone().GunClasses;

            int pad = dodge > 0 ? dodge + 2000 : 0;
            int[] g = { pad, pad, pad, pad };
            w.HitPct = 1000; c.HitMin = 0; c.HitMax = 100; foreach (GunClassDef gd in c.GunClasses) gd.Dodge = g;

            int oldCap = c.DodgeCap;
            if (dodge > 0) c.DodgeCap = cap > 0 ? cap : pad;
            try { return Shoot(b, t); }
            finally { w.HitPct = oldHit; c.HitMin = oldMin; c.HitMax = oldMax; c.GunClasses = oldClasses; c.DodgeCap = oldCap; }
        }


        private static bool CoverStand(Battle b, int h)
        {
            Pos orig = b.Player.Pos;
            foreach (Unit t in Others(b))
                for (int i = 0; i < b.Grid.Count; i++)
                {
                    Pos s = b.Grid.At(i);
                    if (s != orig && !Free(b, s)) continue;
                    int d = b.Grid.RangeCells(s, t.Pos);
                    if (d < 3 || d > 5 || !b.CanShoot(b.Player, s, t.Pos) || !b.CoverAgainst(s, t.Pos)) continue;
                    b.Player.Pos = s;
                    ShotPreview v = b.PreviewShot(h, t);
                    b.Player.Pos = orig;
                    if (!v.Visible || v.CoverPenalty <= 0 || v.CornerCover || v.Peek) continue;
                    Teleport(b, s);
                    _spT = t;
                    _note += "；你 " + s + " 打躲在箱子后的" + Nm(t) + " " + t.Pos + "（" + d + " 格）";
                    return true;
                }
            return Fail("找不到躲在箱子后、3 到 5 格外打得到的木人");
        }





        private static void AddReloadSteps(string slug, string gunId, string gunName, string ammoId, int caliber, string ammoName)
        {
            int key = AmmoKeys.Key(caliber, AmmoKind.Standard);
            _steps.Add(new Step
            {
                Slug = slug + "-load", Name = "半掩体后：右手换成" + gunName + "，弹匣改成 1 发；照搜箱子的路放一份" + ammoName + "；点右手的换弹小按钮", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    _spAmmo = 0;
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, gunId, gunName)) return false;
                    HeldItem held = b.Player.Hands[1];
                    if (held.Weapon.Caliber != caliber) return Fail(gunName + "的口径是 " + held.Weapon.Caliber + "，不是 " + caliber);
                    held.Loaded = 1;
                    NoJam(held);
                    string made;
                    GameItem ammo = FoundWithRoom(ammoId, out made);
                    if (ammo == null) return false;
                    int have;
                    b.Player.Ammo.TryGetValue(key, out have);
                    _spAmmo = have;
                    _spLeft = RunSession.DevAmmoLeft(key);
                    if (_spAmmo <= 0) return Fail("放了" + ammoName + "，规则里的备弹却是 0（没登记进来）");
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevRedraw();
                    BattleView.DevHandReload(1);
                    BattleView.DevSettle();
                    _note += "；" + ammoName + " 备弹 " + _spAmmo + "、原版 " + _spLeft + " 发" + (made != "" ? "；为放它销毁了搜来的 " + made : "");
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = slug, Name = "鼠标停在换子弹小按钮上",
                Look = "底栏右手第二行'弹匣 M/M　普通弹　备弹 N'（N 是放下的那件减去装进去的发数）；记录'已更换弹匣。'；换子弹小按钮压暗，提示行'没有其他弹种。'；"
                     + "左边地面上那件" + ammoName + "还在，提示框'剩余使用次数'少了装进去的发数",
                LogTail = 2,
                Stage = () =>
                {
                    if (_spAmmo <= 0) return Fail("上一步没换成弹");
                    BattleView.DevHoverHandButton(1, 1);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem held = b.Player.Hands[1];
                    int have;
                    b.Player.Ammo.TryGetValue(key, out have);
                    int left = RunSession.DevAmmoLeft(key), mag = held.Weapon.Magazine;
                    string text = BattleView.DevHandText(1), btn = BattleView.DevHandButtons(1), hint = BattleView.DevHintLine;

                    string row = Loc.T("nightrun.battle.hand_gun", "", mag, mag, BattleView.AmmoShort(AmmoKind.Standard), have).Split('\n')[1];
                    int used = Math.Min(mag - 1, _spAmmo);
                    bool ok = held.Loaded == mag && held.Rounds == AmmoKind.Standard && have == _spAmmo - used && left == _spLeft - used
                        && text.Contains(row) && btn.Contains("换子弹 暗") && hint == Loc.T("nightrun.battle.ammo_tip", BattleView.CostWord(b.ReloadCostOf(held.Weapon))) + "\n" + Loc.T("nightrun.battle.no_other_ammo");
                    return (ok ? "对：" : "不对：") + "弹匣 " + held.Loaded + "/" + mag + "（" + AmmoKeys.Name(held.Rounds) + "）；备弹（规则）" + _spAmmo + " → " + have
                        + "；原版 " + _spLeft + " → " + left + "；格子'" + text + "'；按钮'" + btn + "'；提示行'" + hint + "'";
                }
            });
        }


        private static readonly string[] SpreadTipIds = { ModItems.Ammo45, SellerStock.Ammo12, ShotgunId, SmgId, RevolverId };


        private static void SpreadTooltips()
        {
            int bad = 0, done = 0;
            var problems = new List<string>();
            _index.AppendLine("—— 散布一组：物品提示框的'[夜行]'一段（文字，不截图）——");
            foreach (string id in SpreadTipIds)
            {
                GameItem item = GameBridge.DevSpawnLoose(id);
                if (item == null) { bad++; problems.Add(id + " 生成不了"); _index.AppendLine("    " + id + "：生成不了"); continue; }
                string text = "";
                ProbeLog.Try("拼提示框 " + id, () => text = GameBridge.DevTooltipText(item));
                string name = item.name;
                ProbeLog.Try("销毁生成的 " + id, () => GraphUtils.DestroyIfUnplaced(item, "nightrun.dev"));
                done++;
                string why = TipProblem(text);

                if (why == null && id == ShotgunId)
                {
                    RulesConfig sc = RunSession.Config;

                    string after = Loc.T("nightrun.tip.gun_line_shotgun", "\u0001", sc.ShotgunRangeMax, sc.ShotgunPelletDamage + "×9");
                    bool line = text.Contains(after.Substring(after.IndexOf('\u0001') + 1));
                    bool detail = text.Contains(Loc.T("nightrun.tip.gun_shotgun_mag", sc.BareMagazineShotgun)) || text.Contains(Loc.T("nightrun.tip.gun_shotgun_spread"));
                    if (!line || detail) why = "：霰弹枪提示框该有一行写几格命中和伤害 15×9，不该有弹匣、扇形这些细项（那一行 " + line + "，细项 " + detail + "）";
                }
                if (why != null) { bad++; problems.Add(id + why); }
                WriteTip(id, name, text, why);
            }
            string head = Loc.T("nightrun.tip.gun_head");
            string r = bad == 0 ? "对：" + done + " 种都有'" + head + "'一段" + (head == "[夜行]" ? "，每行不超过 22 个字" : "（英文不量行长）") : "不对：" + string.Join("；", problems.ToArray());
            _index.AppendLine("    自动核对：" + r);
            ProbeLog.Line("[巡检] 散布一组提示框核对：" + r);
        }
    }
}

namespace NightRun
{










    internal static partial class DevInspect
    {
        private static GameItem _pPistol, _pSmg, _pKnife, _pLining, _pCtrlWeapon, _pCtrlLining;
        private static int _pAmmoBefore = -1;
        private static RouteNode _pTrade;





        private static void AddDepMagSteps()
        {
            _room = "depmag";
            KeepAfterLeave = false;
            MCheck("p-setup", "摆装备：铁铸10 换上大容量10毫米弹匣、和平使者、战斗匕首、衬垫、4 份 10mm、2 份零食；右手手枪、左手匕首、护甲格衬垫，冲锋枪放进背包", PSetup);
            MCheck("p-depart", "出发（StartRun 装弹匣）：手枪装一匣、扣装进去的 10mm 发数、背包里的冲锋枪 0 发", PDepart);
            MCheck("p-swap-reload", "路线图上冲锋枪换到右手（弹匣 0），点换弹：装满一匣、10mm 再少装进去的发数", PSwapReload);
            MCheck("p-cleanup", "收尾：清掉强制的情况", () => { TargetBoard.DevTonight.Clear(); return "对：已清掉"; });
        }







        private static void AddGiftSteps()
        {
            _room = "gift1126";
            KeepAfterLeave = false;
            MCheck("g-setup", "摆装备：3 份零食、3 卷基础绷带放在地面，重读带着的", GSetup);
            MCheck("g-find", "拾荒客营地：找一间交易房，路线里还要有潜行房", () =>
            {
                for (int k = 0; k < 5; k++)
                {
                    string r = PFindTrade();
                    if (!r.StartsWith("对")) return r;
                    if (RunSession.DevRoute.Nodes.Any(n => n.Kind == RoomKind.Sneak && n.Layout != null)) return r + "；有潜行房";
                }
                return "不对：抽到的交易图里都没有潜行房";
            });
            MCheck("g-trade", "交易房：点等你谈的人 → 给予 → 双击一份零食：零食当场少 1 份", () => GGive(RoomKind.Trade));
            MCheck("g-sneak", "潜行房：点喝问的人 → 给予 → 双击一份零食：零食当场少 1 份", () => GGive(RoomKind.Sneak));
            MCheck("g-rescue", "潜行房：点倒地流血的人 → 包扎 → 双击一卷基础绷带：绷带当场少 1 卷", GRescue);
            MCheck("g-stack", "潜行房：一格叠着两个倒下的人（排在前面的已昏迷、后面的在流血，看板 111）→ 点那格 → 包扎 → 双击绷带：救到的是流血的那个", GStack);
            MCheck("g-finish", "正常离开潜行房、结算：零食、绷带不再多扣", GFinish);
            MCheck("g-cleanup", "收尾：清掉强制的情况", () => { TargetBoard.DevTonight.Clear(); return "对：已清掉"; });
        }

        private static int _gSnack0, _gBand0;
        private static int _gSnackAfter, _gBandAfter;
        private static int _gBandUsed;

        private static string GLine(string s) { ProbeLog.Line("[gift1126] " + s); return s; }


        private static int GCount(string id)
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (owned == null) return -1;
            var seen = new HashSet<GameItem>(owned);
            foreach (GameItem it in GearWindow.Items()) seen.Add(it);
            int n = 0;
            foreach (GameItem it in seen) if (it != null && it.identifier == id) n += Mathf.Max(1, it.unitCount);
            return n;
        }

        private static bool GAlive(GameItem it)
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            return it != null && owned != null && owned.Contains(it);
        }

        private static string GSetup()
        {
            _gBandUsed = 0;
            if (!GnReset()) return "不对：" + _why;
            for (int i = 0; i < 3; i++) GnSpawn("li_eat_snackbar", "snack" + i);
            for (int i = 0; i < 3; i++) GnSpawn("bandage_item", "band" + i);
            GnReread("gift1126");
            _gSnack0 = GCount("li_eat_snackbar");
            _gBand0 = GCount("bandage_item");
            bool ok = _gSnack0 == 3 && _gBand0 == 3;
            return GLine((ok ? "对" : "不对") + "：出门前原版零食 " + _gSnack0 + " 份、基础绷带 " + _gBand0 + " 卷");
        }


        private static bool GStandBy(Battle b, Unit t)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var c = new Pos(t.Pos.X + dx, t.Pos.Y + dy);
                    if (c == t.Pos || !b.Grid.Walkable(c) || !b.Grid.Adjacent(c, t.Pos) || b.Units.Any(u => !u.Down && u.Pos == c)) continue;
                    b.Player.Pos = c;
                    b.Player.AP = 3;
                    BattleView.DevRedraw();
                    return true;
                }
            return false;
        }


        private static GameItem GLastOf(ItemKind kind)
        {
            Carried c = RunSession.DevCarriedNow;
            if (c == null) return null;
            IReadOnlyList<GameItem> stacks = c.Book.Of(kind);
            for (int i = stacks.Count - 1; i >= 0; i--) if (GAlive(stacks[i]) && stacks[i].onActivateSlotItemFunc != null) return stacks[i];
            return null;
        }

        private static string GGive(RoomKind kind)
        {
            Route r = RunSession.DevRoute;
            if (r == null) return "不对：不在路线上";
            if (RunSession.Current != null) GLeave(RunSession.Current);
            RouteNode node = kind == RoomKind.Trade ? _pTrade : r.Nodes.FirstOrDefault(n => n.Kind == RoomKind.Sneak && n.Layout != null);
            if (node == null) return "不对：没有" + kind + "房";
            if (!RunSession.DevEnterAny(node.Id)) return "不对：进不了 #" + node.Id;
            BattleView.DevSettle();
            Battle b = RunSession.Current;
            if (b == null) return "不对：进了却没有战斗";
            Unit t = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && !u.Pest);
            if (t == null) return "不对：房里没人";
            if (kind == RoomKind.Trade) { foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Waiting; }
            else t.Mood = Mood.Challenging;
            if (!GStandBy(b, t)) return "不对：找不到站到他旁边的格子";
            var sb = new StringBuilder();
            sb.Append("#" + node.Id + " " + kind + "，对象 " + t.Id + "（" + t.Mood + "）");
            int snack0 = GCount("li_eat_snackbar"), start0 = RunSession.DevStartCount(ItemKind.Food), rule0 = b.Player.Items[(int)ItemKind.Food];
            BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
            bool menu = BattleView.DevMenuOpen;
            bool picked = BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_give"));
            sb.Append("；点他出小菜单 " + menu + "，按'给予' " + picked + "，对着 " + BattleView.DevTargetId + "，GiftPending " + BattleView.GiftPending());
            GameItem it = GLastOf(ItemKind.Food);
            if (it == null) return "不对：" + sb + "；找不到可双击的零食";
            var uid = it.uniqueId;
            it.onActivateSlotItemFunc(it, null, null);
            BattleView.DevSettle();
            int snack1 = GCount("li_eat_snackbar"), start1 = RunSession.DevStartCount(ItemKind.Food), rule1 = b.Player.Items[(int)ItemKind.Food];
            bool clickedGone = !GAlive(it);
            bool gave = t.Mood == Mood.Pacified;
            sb.Append("；双击的那件 uniqueId " + uid + (clickedGone ? " 没了" : " 还在") + "；原版零食 " + snack0 + " → " + snack1 + "；规则里食物 " + rule0 + " → " + rule1
                + "；出发时的数量 " + start0 + " → " + start1 + "；他现在 " + t.Mood);
            bool ok = menu && picked && gave && snack1 == snack0 - 1 && rule1 == rule0 - 1 && start1 == start0 - 1 && clickedGone;
            _gSnackAfter = snack1;
            return GLine((ok ? "对" : "不对") + "：" + sb);
        }

        private static string GRescue()
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：不在潜行房里";
            Unit t = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Pest && u.Mood != Mood.Pacified && !u.Down)
                  ?? b.Units.FirstOrDefault(u => !u.IsAlly && !u.Pest && !u.Down);
            if (t == null) return "不对：房里没人可放倒";
            t.Down = true; t.Body = BodyState.Bleeding; t.States.Put(new BleedState(true, 0)); t.BleedOutLeft = 3;
            if (!GStandBy(b, t)) return "不对：找不到站到他旁边的格子";
            var sb = new StringBuilder();
            int band0 = GCount("bandage_item"), start0 = RunSession.DevStartCount(ItemKind.BasicBandage), rule0 = b.Player.Items[(int)ItemKind.BasicBandage];
            BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
            bool menu = BattleView.DevMenuOpen;
            bool picked = BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_bandage"));
            sb.Append("对象 " + t.Id + " 倒地流血；点他出小菜单 " + menu + "，按'包扎' " + picked + "，对着 " + BattleView.DevTargetId);
            GameItem it = GLastOf(ItemKind.BasicBandage);
            if (it == null) return "不对：" + sb + "；找不到可双击的绷带";
            var uid = it.uniqueId;
            it.onActivateSlotItemFunc(it, null, null);
            BattleView.DevSettle();
            int band1 = GCount("bandage_item"), start1 = RunSession.DevStartCount(ItemKind.BasicBandage), rule1 = b.Player.Items[(int)ItemKind.BasicBandage];
            bool clickedGone = !GAlive(it);
            sb.Append("；他现在 " + t.Body + "；双击的那件 uniqueId " + uid + (clickedGone ? " 没了" : " 还在") + "；原版绷带 " + band0 + " → " + band1 + "；规则里 " + rule0 + " → " + rule1
                + "；出发时的数量 " + start0 + " → " + start1);
            bool ok = menu && picked && t.Body == BodyState.Unconscious && band1 == band0 - 1 && rule1 == rule0 - 1 && start1 == start0 - 1 && clickedGone;
            _gBandAfter = band1;
            _gBandUsed++;
            return GLine((ok ? "对" : "不对") + "：" + sb);
        }





        private static string GStack()
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：不在潜行房里";
            var people = b.Units.Where(u => !u.IsAlly && !u.Pest && u.Body != BodyState.Fled && u.Body != BodyState.Dead).ToList();
            if (people.Count < 2) return "不对：房里不到两个人";
            Unit ko = people[0], bleed = people[1];
            Pos at = ko.Pos;
            ko.Down = true; ko.Body = BodyState.Unconscious; ko.States.Drop<BleedState>();
            bleed.Down = true; bleed.Body = BodyState.Bleeding; bleed.States.Put(new BleedState(true, 0)); bleed.BleedOutLeft = 3; bleed.Pos = at;
            if (!GStandBy(b, ko)) return "不对：找不到站到他们旁边的格子";
            var sb = new StringBuilder();
            Unit shown = b.BodyAt(at);
            sb.Append("格子 " + at.X + "," + at.Y + " 上昏迷的 " + ko.Id + "、流血的 " + bleed.Id + "；界面认的是 " + (shown == null ? "没人" : shown.Id.ToString()));
            int band0 = GCount("bandage_item");
            BattleView.DevClick(at.X, at.Y, false);
            bool menu = BattleView.DevMenuOpen;
            bool picked = menu && BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_bandage"));
            int target = BattleView.DevTargetId;
            sb.Append("；点那格出小菜单 " + menu + "，按'包扎' " + picked + "，对着 " + target);
            if (!picked) return GLine("不对：" + sb);
            GameItem it = GLastOf(ItemKind.BasicBandage);
            if (it == null) return GLine("不对：" + sb + "；找不到可双击的绷带");
            it.onActivateSlotItemFunc(it, null, null);
            BattleView.DevSettle();
            int band1 = GCount("bandage_item");
            sb.Append("；流血的现在 " + bleed.Body + "，昏迷的现在 " + ko.Body + "；原版绷带 " + band0 + " → " + band1);
            bool ok = shown == bleed && target == bleed.Id && bleed.Body == BodyState.Unconscious && bleed.Rescued && band1 == band0 - 1;
            _gBandAfter = band1;
            _gBandUsed++;
            return GLine((ok ? "对" : "不对") + "：" + sb);
        }

        private static void GLeave(Battle b)
        {
            BattleView.DevSettle();
            b.Player.AP = 3;
            string why = "";
            foreach (Pos at in b.HasExit ? new[] { b.Exit, b.Entry } : new[] { b.Entry })
            {
                b.Player.Pos = at;
                if (b.CanApply(BattleAction.Leave(), out why)) break;
                GLine("站在 " + PV(new Vector2(at.X, at.Y)) + " 离不开：" + why + "（出口 " + b.HasExit + "，结束 " + b.IsOver + "）");
            }
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            RunSession.DevCloseCapture();
        }

        private static string GFinish()
        {
            Battle b = RunSession.Current;
            if (b != null) GLeave(b);
            if (RunSession.Current != null) return "不对：离不开潜行房";
            int snackPre = GCount("li_eat_snackbar"), bandPre = GCount("bandage_item");
            RunSession.DevFinish();
            int snack = GCount("li_eat_snackbar"), band = GCount("bandage_item");
            bool ok = snack == _gSnack0 - 2 && band == _gBand0 - _gBandUsed && snackPre == snack && bandPre == band;
            return GLine((ok ? "对" : "不对") + "：出门前零食 " + _gSnack0 + " 份、绷带 " + _gBand0 + " 卷；给了 2 次零食、包扎 " + _gBandUsed + " 次；离开房间后（结算前）零食 " + snackPre + "、绷带 " + bandPre
                + "；结算后零食 " + snack + "、绷带 " + band + "（预期 " + (_gSnack0 - 2) + "、" + (_gBand0 - _gBandUsed) + "）；结算那几行看日志'[消耗]'");
        }

        private static void AddPlayer1126Steps()
        {
            _room = "player1126";
            KeepAfterLeave = false;

            MCheck("p-setup", "B、C 摆装备：铁铸10 换上大容量10毫米弹匣、和平使者、战斗匕首、衬垫、4 份 10mm、2 份零食；右手手枪、左手匕首、护甲格衬垫，冲锋枪放进背包", PSetup);
            MCheck("p-depart", "B、C 出发（StartRun 装弹匣）：手枪装一匣、扣装进去的 10mm 发数、背包里的冲锋枪 0 发", PDepart);

            _steps.Add(new Step
            {
                Slug = "p-d-before", Name = "D 路线图开着，装备窗口：右手手枪、左手匕首、护甲格衬垫（挪之前）",
                Look = "装备窗口、背包窗口、地面窗口里每件东西的图在不在格子正中",
                Stage = () => RunSession.DevStage("route", 0) || Fail("摆不出路线图"),
                Check = () => "看图"
            });
            MCheck("p-d-move", "D 路线图开着：右手手枪拖进背包、衬垫拖到地面；对照物（没进过装备格的菜刀、衬垫）同样放进背包、地面；量物品图节点", PMoveOut, 1.0f);
            _steps.Add(new Step
            {
                Slug = "p-d-after", Name = "D 挪出来以后：手枪在背包里、衬垫在地面上，旁边是没进过装备格的对照物",
                Look = "手枪、衬垫的图有没有比对照物往左偏、是不是变小了",
                Stage = () => true,
                Check = () => "看图"
            });



            MCheck("p-d2-setup", "D2 右手拿冲锋枪、衬垫放回护甲格，路线图开着：背包窗口缩小了没有", PD2Setup, 1.5f);
            MCheck("p-d2-off", "D2 补丁关掉（同 0.1.3）：冲锋枪拖进背包、衬垫拖到地面，量图标缩放", () => PD2Move(true), 0.5f);
            _steps.Add(new Step
            {
                Slug = "p-d2-off-shot", Name = "D2 补丁关掉（同 0.1.3）挪出来以后", Look = "冲锋枪、衬垫的图是不是变小、缩向格子左上角",
                Stage = () => true, Check = () => "看图"
            });
            MCheck("p-d2-reset", "D2 复原：补丁打开、两件图标缩放设回 1、冲锋枪回右手、衬垫回护甲格", PD2Reset, 1.5f);
            MCheck("p-d2-on", "D2 补丁开着（0.1.4）：同样拖出来，量图标缩放", () => PD2Move(false), 0.5f);
            _steps.Add(new Step
            {
                Slug = "p-d2-on-shot", Name = "D2 补丁开着（0.1.4）挪出来以后", Look = "冲锋枪、衬垫的图和格子对齐、大小正常",
                Stage = () => true, Check = () => "看图"
            });

            MCheck("p-a-find", "A 拾荒客营地：找一间交易房", PFindTrade);
            MCheck("p-a-exit", "A 交易房：房里的人等你过去谈，你没谈就站到右边出口离开；修好后：离不开，谈成后再从出口离开", PTradeExit);
            _steps.Add(new Step
            {
                Slug = "p-a-route", Name = "A 从交易房右边出口离开后的路线图",
                Look = "第二列的潜行、交易和核心房的卡片能不能点（修好前：只剩第一站能进，其余都去不了）",
                Stage = () => RunSession.DevRoute != null && RunSession.Current == null || Fail("不在路线图上"),
                Check = () => "看图"
            });
            MCheck("p-e-give", "E 再进交易房给一份食物：原版零食当场少一份，出发时的数量跟着减一", PGiveNow);
            MCheck("p-e-finish", "E 结算：一趟结束时扣消耗品，零食不能再被多扣（日志'[消耗] Food'）", () =>
            {
                int before = PSnacks();
                if (RunSession.Current != null) RunSession.Current.Player.Pos = RunSession.Current.Exit;
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                RunSession.DevCloseCapture();
                RunSession.DevFinish();
                return PLine("记录：结算前原版零食 " + before + " 份（两次给出：对照那次没当场扣，这一趟结束时照旧扣它；第二次已当场扣）；结算后看日志'[消耗] Food 用掉'那行应是 1");
            });
            MCheck("p-cleanup", "收尾：清掉强制的情况", () => { TargetBoard.DevTonight.Clear(); return "对：已清掉"; });
        }

        private static string PLine(string s) { ProbeLog.Line("[player1126] " + s); return s; }

        private static string PSetup()
        {
            if (!GnReset()) return "不对：" + _why;
            var sb = new StringBuilder();
            _pPistol = GnSpawn("heavy_handmade_pistol", "pistol");
            if (_pPistol == null) return "不对：铁铸10 生成不出来";
            int fp0 = PTag(_pPistol, "GUN_CURRENT_FIREPOWER_TAG");
            WeaponSpec w0 = GameBridge.GunSpec(_pPistol, RunSession.Config);
            sb.Append("铁铸10 出厂：配件 [" + PMods(_pPistol) + "]，火力当前值 " + fp0 + "（基础 " + PTag(_pPistol, "GUN_FIREPOWER_TAG") + "），夜行弹匣 " + (w0 != null ? w0.Magazine : -1));
            string why;
            foreach (string m in new[] { "mag_10mm", "mag_10mm_ext" })
                if (GameBridge.HasChild(_pPistol, m)) GameBridge.DevStripMod(_pPistol, m, true, out why);
            if (!GameBridge.DevFitMod(_pPistol, "mag_10mm_high", out why)) return "不对：" + sb + "；装不上大容量10毫米弹匣：" + why;
            int fp1 = PTag(_pPistol, "GUN_CURRENT_FIREPOWER_TAG");
            WeaponSpec w1 = GameBridge.GunSpec(_pPistol, RunSession.Config);
            sb.Append("；换上大容量10毫米弹匣后：配件 [" + PMods(_pPistol) + "]，火力当前值 " + fp1 + "，夜行弹匣 " + (w1 != null ? w1.Magazine : -1) + "（4 + 火力 ÷ 10）");

            _pSmg = GnSpawn("smg", "smg");
            _pKnife = GnSpawn("combat_knife", "knife");
            _pLining = GnSpawn(GearWindow.ArmorId, "lining");
            int want10 = 0;
            for (int i = 0; i < 4; i++) want10 += GameBridge.AmmoRounds(GnSpawn("heavy_pistol_ammo", "a10_" + i));
            GnSpawn("li_eat_snackbar", "food1");
            GnSpawn("li_eat_snackbar", "food2");
            if (_pSmg == null || _pKnife == null || _pLining == null) return "不对：" + sb + "；冲锋枪、匕首或衬垫生成不出来";

            GameItem pack = PPack();
            if (pack == null) return "不对：" + sb + "；没有背包";
            GraphUtils.TryAcceptAll(pack, _pSmg, -1);
            GnReread("player1126", "pistol", "smg", "knife");
            if (!RunSession.DevHoldGunId("heavy_handmade_pistol", "铁铸10", out why)) return "不对：" + sb + "；右手拿不上手枪：" + why;
            if (!RunSession.DevHoldMelee("combat_knife", 0, out why)) return "不对：" + sb + "；左手拿不上匕首：" + why;
            if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, _pLining, out why)) return "不对：" + sb + "；衬垫放不进护甲格：" + why;
            _pAmmoBefore = GnAmmoOf(RunSession.DevStateNow.Ammo, 10);
            sb.Append("；右手 " + Name(GearWindow.ItemIn(1)) + "、左手 " + Name(GearWindow.ItemIn(0)) + "、护甲格 " + Name(GearWindow.ItemIn(GearWindow.FirstArmorSlot))
                + "；冲锋枪在 " + GameBridge.WhereIs(_pSmg) + "；出发前 10mm 备弹 " + _pAmmoBefore + " 发（预期 " + want10 + "）");
            return PLine((_pAmmoBefore == want10 && want10 > 0 ? "对" : "不对") + "：" + sb);
        }

        private static string PDepart()
        {
            RunSession.DevAbandonRoom();
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
            if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
            Refill();
            Carried c = RunSession.DevCarriedNow;
            int after = GnAmmoOf(RunSession.DevStateNow.Ammo, 10);
            var sb = new StringBuilder();
            sb.Append("10mm 备弹 " + _pAmmoBefore + " → " + after + " 发（扣了 " + (_pAmmoBefore - after) + " 发）");
            int smgLoaded = -1, pistolLoaded = -1, pistolMag = -1;
            foreach (HandOption o in c.Options)
            {
                if (o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.IsGun) continue;
                string where = o.Item == GearWindow.ItemIn(1) ? "右手" : o.Item == GearWindow.ItemIn(0) ? "左手" : GameBridge.WhereIs(o.Item);
                sb.Append("；" + o.Name + "（" + where + "）弹匣 " + o.Held.Loaded + "/" + o.Held.Weapon.Magazine);
                if (o.Item == _pSmg) smgLoaded = o.Held.Loaded;
                if (o.Item == _pPistol) { pistolLoaded = o.Held.Loaded; pistolMag = o.Held.Weapon.Magazine; }
            }
            sb.Append("；手枪火力当前值 " + PTag(_pPistol, "GUN_CURRENT_FIREPOWER_TAG") + "，右手格文字 '" + RunSession.DevHandLine(1) + "'");

            int wantLoad = System.Math.Min(pistolMag, _pAmmoBefore);
            bool ok = _pAmmoBefore - after == pistolLoaded && smgLoaded == 0 && pistolLoaded == wantLoad && pistolMag > 0;
            _pAmmoAfterDepart = after;
            return PLine((ok ? "对" : "不对") + "：" + sb + "；预期扣 " + wantLoad + " 发、手枪 " + wantLoad + "/" + pistolMag + "、冲锋枪 0 发；实际扣 " + (_pAmmoBefore - after) + " 发、手枪 " + pistolLoaded + "/" + pistolMag + "、冲锋枪 " + smgLoaded + " 发");
        }





        private static string PSwapReload()
        {
            if (!RunSession.DevStage("route", 0)) return "不对：摆不出路线图";
            string why;
            if (!RunSession.DevHoldGunId("smg", "和平使者", out why)) return "不对：右手拿不上冲锋枪：" + why;
            Carried c = RunSession.DevCarriedNow;
            int opt = c.OptionOf(_pSmg);
            HeldItem h = opt >= 0 ? c.Options[opt].Held : null;
            if (h == null || c.Right != opt) return "不对：右手不是背包里那把冲锋枪";
            int before = GnAmmoOf(RunSession.DevStateNow.Ammo, 10), loaded0 = h.Loaded;
            string line0 = RunSession.DevHandLine(1);
            RunSession.DevHandReloadBtn(1);
            Rules.HeldItem now = RunSession.DevStateNow.Hand(1);
            int after = GnAmmoOf(RunSession.DevStateNow.Ammo, 10);
            int mag = h.Weapon.Magazine;
            bool ok = loaded0 == 0 && now != null && now.Loaded == System.Math.Min(mag, before) && before - after == now.Loaded;
            return PLine((ok ? "对" : "不对") + "：冲锋枪拿到右手时弹匣 " + loaded0 + "/" + mag + "（右手格文字 '" + line0 + "'）；点换弹后弹匣 " + (now != null ? now.Loaded.ToString() : "?") + "/" + mag
                + "，10mm 备弹 " + before + " → " + after + "（出发后是 " + _pAmmoAfterDepart + "）；右手格文字 '" + RunSession.DevHandLine(1) + "'");
        }

        private static int _pAmmoAfterDepart = -1;


        private static GameItem PPack()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourPocketSlotInvBackpack == null) return null;
            GameItem pack = e.afterhourPocketSlotInvBackpack.childItem;
            if (pack != null) return pack;
            GameItem bp = ModHelper.SpawnItem("backpack_large");
            if (bp != null) e.afterhourPocketSlotInvBackpack.TryAcceptAll(bp);
            e.Validate(true);
            return e.afterhourPocketSlotInvBackpack.childItem;
        }

        private static string Name(GameItem it) { return it == null ? "空" : it.name; }

        private static int PTag(GameItem it, string key)
        {
            TagState t = it != null ? it.GetTagReadonly(key) : null;
            return t != null ? t.GetInt() : -1;
        }

        private static string PMods(GameItem gun)
        {
            var ids = new List<string>();
            foreach (string m in new[] { "mag_10mm", "mag_10mm_high", "mag_10mm_ext", "silencer", "rds", "laser", "compensator" })
                if (GameBridge.HasChild(gun, m)) ids.Add(m);
            return string.Join("、", ids.ToArray());
        }



        private static string PMoveOut()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null) return "不对：没有外出的地面";
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack == null)
            {
                GameItem bp = ModHelper.SpawnItem("backpack_large");
                if (bp != null) e.afterhourPocketSlotInvBackpack.TryAcceptAll(bp);
                e.Validate(true);
                pack = e.afterhourPocketSlotInvBackpack.childItem;
            }
            if (pack == null) return "不对：没有背包";
            if (GearWindow.ItemIn(1) != _pPistol || GearWindow.ItemIn(GearWindow.FirstArmorSlot) != _pLining) return "不对：装备格里不是手枪和衬垫（右手 " + Name(GearWindow.ItemIn(1)) + "，护甲格 " + Name(GearWindow.ItemIn(GearWindow.FirstArmorSlot)) + "）";
            var sb = new StringBuilder();
            sb.Append("挪之前 手枪 " + PNode(_pPistol) + "；衬垫 " + PNode(_pLining));
            GraphUtils.TryAcceptAll(pack, _pPistol, -1);
            GameBridge.DevToGround(_pLining, _pPistol, _pSmg);

            _pCtrlWeapon = GameBridge.DevSpawnFound("kitchen_knife");
            _pCtrlLining = GameBridge.DevSpawnFound(GearWindow.ArmorId);
            if (_pCtrlWeapon != null) GraphUtils.TryAcceptAll(pack, _pCtrlWeapon, -1);
            sb.Append("；挪之后 手枪[" + GameBridge.WhereIs(_pPistol) + "] " + PNode(_pPistol) + "；对照菜刀[" + GameBridge.WhereIs(_pCtrlWeapon) + "] " + PNode(_pCtrlWeapon)
                + "；衬垫[" + GameBridge.WhereIs(_pLining) + "] " + PNode(_pLining) + "；对照衬垫[" + GameBridge.WhereIs(_pCtrlLining) + "] " + PNode(_pCtrlLining));
            string d1 = PDiff(_pPistol, _pCtrlWeapon), d2 = PDiff(_pLining, _pCtrlLining);
            bool same = d1 == "" && d2 == "";
            return PLine((same ? "对" : "不对") + "：" + (same ? "挪出来的和对照物节点的轴心、锚点、缩放一样" : "和对照物不一样：" + d1 + " " + d2) + "；" + sb);
        }

        private static string PD2Setup()
        {
            ItemScaleKeepPatch.DevOff = false;
            string why;
            if (!RunSession.DevStage("route", 0)) return "不对：摆不出路线图";
            if (!RunSession.DevHoldGunId("smg", "和平使者", out why)) return "不对：右手拿不上冲锋枪：" + why;
            if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, _pLining, out why)) return "不对：衬垫放不回护甲格：" + why;
            PixelWindow bag = BsBag();
            float s = bag != null ? bag.rectTransform.localScale.x : -1f;
            return PLine((s > 0f && s < 0.999f ? "对" : "不对（背包窗口没缩，D2 看不出缩放的毛病）") + "：背包窗口缩放 " + s.ToString("0.###") + "，装备窗口缩放 "
                + (GearWindow.DevWindow != null ? GearWindow.DevWindow.rectTransform.localScale.x.ToString("0.###") : "?") + "；右手 " + Name(GearWindow.ItemIn(1)) + "，护甲格 " + Name(GearWindow.ItemIn(GearWindow.FirstArmorSlot)));
        }

        private static string PD2Move(bool patchOff)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            GameItem pack = e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack == null) return "不对：没有背包";
            if (GearWindow.ItemIn(1) != _pSmg) return "不对：右手不是冲锋枪";
            ItemScaleKeepPatch.DevOff = patchOff;
            PixelWindow bag = BsBag();
            string s0 = bag != null ? bag.rectTransform.localScale.x.ToString("0.###") : "?";
            float a0 = BsItemScale(_pSmg), b0 = BsItemScale(_pLining);
            GraphUtils.TryAcceptAll(pack, _pSmg, -1);
            GameBridge.DevToGround(_pLining, _pPistol, _pSmg);
            float a1 = BsItemScale(_pSmg), b1 = BsItemScale(_pLining);
            bool ones = Mathf.Abs(a1 - 1f) < 0.001f && Mathf.Abs(b1 - 1f) < 0.001f;
            string r = "背包窗口缩放 " + s0 + "；冲锋枪 [" + GameBridge.WhereIs(_pSmg) + "] 图标缩放 " + a0.ToString("0.###") + " → " + a1.ToString("0.###")
                + "；衬垫 [" + GameBridge.WhereIs(_pLining) + "] " + b0.ToString("0.###") + " → " + b1.ToString("0.###");


            if (patchOff) return PLine("记录（补丁关，同 0.1.3）：" + r);
            return PLine((ones ? "对" : "不对") + "：" + r);
        }

        private static string PD2Reset()
        {
            ItemScaleKeepPatch.DevOff = false;
            foreach (GameItem it in new[] { _pSmg, _pLining })
            {
                GameItemElement el = it as GameItemElement;
                if (el != null && el.handler != null && el.handler.rectTransform != null) el.handler.rectTransform.localScale = Vector3.one;
            }
            string why;
            if (!RunSession.DevHoldGunId("smg", "和平使者", out why)) return "不对：右手拿不回冲锋枪：" + why;
            if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, _pLining, out why)) return "不对：衬垫放不回护甲格：" + why;
            PixelWindow bag = BsBag();
            return PLine("对：补丁开、缩放设回 1；背包窗口缩放 " + (bag != null ? bag.rectTransform.localScale.x.ToString("0.###") : "?") + "，冲锋枪图标 " + BsItemScale(_pSmg).ToString("0.###") + "，衬垫 " + BsItemScale(_pLining).ToString("0.###"));
        }


        private static string PNode(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            if (el == null || el.handler == null || el.handler.rectTransform == null) return "（没有图节点）";
            RectTransform rt = el.handler.rectTransform;
            var sb = new StringBuilder();
            sb.Append("节点 pivot " + PV(rt.pivot) + " anchor " + PV(rt.anchorMin) + "-" + PV(rt.anchorMax) + " pos " + PV(rt.anchoredPosition) + " size " + PV(rt.sizeDelta) + " scale " + rt.localScale.x.ToString("0.###")
                + " 父 " + (rt.parent != null ? rt.parent.name : "无"));
            int n = 0;
            foreach (UnityEngine.UI.Image img in rt.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (n++ >= 4) break;
                RectTransform ir = img.rectTransform;
                Vector3 off = ir.position - rt.position;
                sb.Append(" | 图 " + img.name + " pivot " + PV(ir.pivot) + " pos " + PV(ir.anchoredPosition) + " size " + PV(ir.sizeDelta) + " scale " + ir.localScale.x.ToString("0.###") + " 世界偏移 " + PV(new Vector2(off.x, off.y)));
            }
            return sb.ToString();
        }

        private static string PDiff(GameItem a, GameItem b)
        {
            GameItemElement ea = a as GameItemElement, eb = b as GameItemElement;
            if (ea == null || eb == null || ea.handler == null || eb.handler == null) return "（缺图节点）";
            RectTransform ra = ea.handler.rectTransform, rb = eb.handler.rectTransform;
            var bad = new List<string>();
            if ((ra.pivot - rb.pivot).sqrMagnitude > 1e-6f) bad.Add(a.identifier + " pivot " + PV(ra.pivot) + " ≠ " + PV(rb.pivot));
            if ((ra.anchorMin - rb.anchorMin).sqrMagnitude > 1e-6f || (ra.anchorMax - rb.anchorMax).sqrMagnitude > 1e-6f) bad.Add(a.identifier + " anchor 不同");
            if (Mathf.Abs(ra.localScale.x - rb.localScale.x) > 0.001f) bad.Add(a.identifier + " scale " + ra.localScale.x.ToString("0.###") + " ≠ " + rb.localScale.x.ToString("0.###"));
            var ia = ra.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            var ib = rb.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            if (ia.Length > 0 && ib.Length > 0)
            {
                Vector3 oa = ia[0].rectTransform.position - ra.position, ob = ib[0].rectTransform.position - rb.position;
                if ((oa - ob).sqrMagnitude > 0.01f) bad.Add(a.identifier + " 图相对节点偏 " + PV(new Vector2(oa.x - ob.x, oa.y - ob.y)));
                if ((ia[0].rectTransform.pivot - ib[0].rectTransform.pivot).sqrMagnitude > 1e-6f) bad.Add(a.identifier + " 图 pivot " + PV(ia[0].rectTransform.pivot) + " ≠ " + PV(ib[0].rectTransform.pivot));
            }
            return string.Join("；", bad.ToArray());
        }

        private static string PV(Vector2 v) { return "(" + v.x.ToString("0.##") + "," + v.y.ToString("0.##") + ")"; }



        private static string PFindTrade()
        {
            _pTrade = null;
            Route r = RunSession.DevRoute;
            if (r == null || r.SiteId != Sites.ScavId)
            {
                RunSession.DevAbandonRoom();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Refill();
                r = RunSession.DevRoute;
            }

            _pTrade = r.Nodes.FirstOrDefault(n => n.Kind == RoomKind.Trade && n.Layout != null);
            if (_pTrade == null) return "不对：图 " + r.MapId + " 上没有交易房";
            return PLine("对：图 " + r.MapId + "（" + r.MapName + "），交易房 #" + _pTrade.Id + "；能进的 " + PChoices(r));
        }


        private static int PSnacks()
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (owned == null) return -1;
            int n = 0;
            foreach (GameItem it in owned) if (it != null && it.identifier == "li_eat_snackbar") n += Mathf.Max(1, it.unitCount);
            return n;
        }


        private static string PGiveNow()
        {
            if (_pTrade == null) return "不对：没有交易房";
            if (!RunSession.DevEnterAny(_pTrade.Id)) return "不对：再进不了 #" + _pTrade.Id;
            BattleView.DevSettle();
            Battle b = RunSession.Current;
            if (b == null) return "不对：进了却没有战斗";
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Waiting;
            Unit t = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && u.Mood == Mood.Waiting);
            if (t == null) return "不对：房里没人";
            Pos stand = t.Pos; bool found = false;
            for (int dx = -1; dx <= 1 && !found; dx++)
                for (int dy = -1; dy <= 1 && !found; dy++)
                {
                    var c = new Pos(t.Pos.X + dx, t.Pos.Y + dy);
                    if (c == t.Pos || !b.Grid.Walkable(c) || !b.Grid.Adjacent(c, t.Pos) || b.Units.Any(u => !u.Down && u.Pos == c)) continue;
                    stand = c; found = true;
                }
            if (!found) return "不对：找不到站到他旁边的格子";
            b.Player.Pos = stand;
            b.Player.AP = 3;
            int food0 = b.Player.Items[(int)ItemKind.Food], start0 = RunSession.DevStartCount(ItemKind.Food), snack0 = PSnacks();
            bool gave = BattleView.DevDo(BattleAction.Give(t.Id, ItemKind.Food));
            BattleView.DevSettle();
            int snack1 = PSnacks(), start1 = RunSession.DevStartCount(ItemKind.Food);
            bool ok = gave && snack1 == snack0 - 1 && start1 == start0 - 1 && b.Player.Items[(int)ItemKind.Food] == food0 - 1;
            return PLine((ok ? "对" : "不对") + "：给了 " + gave + "；原版零食 " + snack0 + " → " + snack1 + " 份（当场少一份）；规则里食物 " + food0 + " → " + b.Player.Items[(int)ItemKind.Food]
                + "；出发时的数量 " + start0 + " → " + start1 + "（一趟结束时不再扣这一份）");
        }

        private static string PChoices(Route r)
        {
            return "[" + string.Join("、", r.Choices().Select(n => "#" + n.Id + " " + n.Kind).ToArray()) + "]";
        }

        private static string PTradeExit()
        {
            if (_pTrade == null) return "不对：上一步没找到交易房";
            Route r = RunSession.DevRoute;
            if (!RunSession.DevEnterAny(_pTrade.Id)) return "不对：进不了 #" + _pTrade.Id;
            BattleView.DevSettle();
            Battle b = RunSession.Current;
            if (b == null) return "不对：进了却没有战斗";
            var sb = new StringBuilder();
            if (!b.HasExit) return "不对：这张交易房没有出口";
            int waiting = 0;
            foreach (Unit u in b.Units)
                if (!u.IsAlly && !u.Down && !u.Pest) { u.Mood = Mood.Waiting; waiting++; }
            b.Player.Pos = b.Exit;
            BattleView.DevRedraw();
            string why;
            bool canLeave = b.CanApply(BattleAction.Leave(), out why);
            sb.Append("#" + _pTrade.Id + " 交易，" + waiting + " 人等你谈，任务完成 " + b.ObjectiveDone + "；站在出口 " + PV(new Vector2(b.Exit.X, b.Exit.Y)) + " 离开得了 " + canLeave + (canLeave ? "" : "（" + why + "）"));
            bool fixedOk = !canLeave;
            if (canLeave)
            {

                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                RunSession.DevCloseCapture();
                sb.Append("；离开后 Done " + r.Nodes[_pTrade.Id].Done + "，能进的 " + PChoices(r) + "，提示 '" + RunSession.DevNote + "'");
                return PLine("不对（复现了：没谈成从出口出去，这间房不算做完，后面都进不去）：" + sb);
            }

            Unit t = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && u.Mood == Mood.Waiting);
            Pos stand = b.Player.Pos;
            bool found = false;
            for (int dx = -1; dx <= 1 && !found; dx++)
                for (int dy = -1; dy <= 1 && !found; dy++)
                {
                    var c = new Pos(t.Pos.X + dx, t.Pos.Y + dy);
                    if (c == t.Pos || !b.Grid.Walkable(c) || !b.Grid.Adjacent(c, t.Pos) || b.Units.Any(u => !u.Down && u.Pos == c)) continue;
                    stand = c; found = true;
                }
            if (!found) return "不对：" + sb + "；找不到站到谈判的人旁边的格子";
            b.Player.Pos = stand;
            b.Player.AP = 3;

            int snack0 = PSnacks();
            System.Action<ItemKind> hook = BattleView.OnItemGiven;
            BattleView.OnItemGiven = null;
            bool gave;
            try { gave = BattleView.DevDo(BattleAction.Give(t.Id, ItemKind.Food)); BattleView.DevSettle(); }
            finally { BattleView.OnItemGiven = hook; }
            sb.Append("；站到 " + PV(new Vector2(stand.X, stand.Y)) + " 给了 " + t.Id + " 食物 " + gave + "（对照：摘掉当场扣的回调，原版零食 " + snack0 + " → " + PSnacks() + " 份）" + "，任务完成 " + b.ObjectiveDone);
            b.Player.Pos = b.Exit;
            bool can2 = b.CanApply(BattleAction.Leave(), out why);
            sb.Append("；再站到出口离开得了 " + can2 + (can2 ? "" : "（" + why + "）"));
            if (can2) { BattleView.DevDo(BattleAction.Leave()); BattleView.DevSettle(); RunSession.DevCloseCapture(); }
            bool done = r.Nodes[_pTrade.Id].Done && RunSession.Current == null;
            List<RouteNode> ch = r.Choices();
            bool next = ch.Count > 0;
            sb.Append("；离开后 Done " + r.Nodes[_pTrade.Id].Done + "，能进的 " + PChoices(r));
            bool ok = fixedOk && gave && can2 && done && next;
            return PLine((ok ? "对" : "不对") + "：" + sb);
        }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static GameItem _ciBaton, _ciA, _ciB;

        private static void AddCellInSteps()
        {
            ExpEnter("range-half", "插电池扣行动点");
            _steps.Add(new Step
            {
                Slug = "cellin-hold", Name = "右手拿一根没插电池的眩晕警棍，地面放两块能量电池，行动点补满", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    string why;


                    bool held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                    for (int k = 0; k < 20 && !held && why.StartsWith("地面放不下"); k++)
                    {
                        string gone;
                        if (!GameBridge.DevMakeRoom(out gone, true)) break;
                        held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                    }
                    if (!held) return Fail("警棍拿不到右手：" + why);
                    _ciBaton = GearWindow.ItemIn(1);
                    if (_ciBaton == null || _ciBaton.identifier != "stun_baton") return Fail("装备窗口右手格里不是警棍（" + (_ciBaton != null ? _ciBaton.identifier : "空") + "）");
                    GameItem had = GameBridge.CellIn(_ciBaton);
                    if (had != null) GameBridge.DevToGround(had);
                    _ciA = WSpawn("energy_credit");
                    _ciB = WSpawn("energy_credit");
                    if (_ciA == null || _ciB == null) return Fail("电池放不到地面上");
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    b.Player.AP = b.Cfg.ActionPoints;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    bool ok = _ciBaton != null && GameBridge.CellIn(_ciBaton) == null && h != null && h.Weapon != null && h.Weapon.EatsCells && h.Loaded == 0 && b.Player.AP == b.Cfg.ActionPoints;
                    return (ok ? "对" : "不对") + "：右手 " + (h != null && h.Weapon != null ? h.Weapon.Id + " 吃电池 " + h.Weapon.EatsCells + " 弹匣 " + h.Loaded : "空") + "；槽里 " + Cell(_ciBaton) + "；行动点 " + b.Player.AP;
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellin-insert", Name = "行动点满，把第一块电池插进警棍", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    GraphUtils.TryAcceptAll(_ciBaton, _ciA, -1);
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    int want = b.Cfg.ActionPoints - b.Cfg.ShockCellSwapCost;
                    bool ok = GameBridge.CellIn(_ciBaton) == _ciA && b.Player.AP == want && h != null && h.Loaded > 0 && BattleView.DevLogHas("已更换能量电池。");
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_ciBaton) + "；行动点 " + b.Player.AP + "（应为 " + want + "）；弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?")
                        + "；记录" + (BattleView.DevLogHas("已更换能量电池。") ? "有" : "没有") + "'已更换能量电池。'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellin-pull", Name = "把电池从警棍里拿出来放到地面（拔出不花行动点）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    _ciAp = b.Player.AP;
                    GameBridge.DevToGround(_ciA);
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    bool ok = GameBridge.CellIn(_ciBaton) == null && b.Player.AP == _ciAp && h != null && h.Loaded == 0;
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_ciBaton) + "；行动点 " + _ciAp + " → " + b.Player.AP + "；弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellin-short", Name = "只剩 1 点行动点，插第二块电池：不收，提示条写还差几点", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ShockCellSwapCost - 1;
                    GraphUtils.TryAcceptAll(_ciBaton, _ciB, -1);
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int ap = b.Cfg.ShockCellSwapCost - 1;
                    string hint = Toast.DevLast;
                    string want = "行动点不足：换弹需要 " + b.Cfg.ShockCellSwapCost + " 行动点，还差 1 点。";
                    bool ok = GameBridge.CellIn(_ciBaton) == null && b.Player.AP == ap && hint == want && Toast.DevLastBad && GnAlive(_ciB);
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_ciBaton) + "；行动点 " + b.Player.AP + "（应为 " + ap + "）；提示条 '" + hint + "'（应为 '" + want + "'）；第二块还在身上 " + GnAlive(_ciB);
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellin-fallback", Name = "还是 1 点，绕过落下前的检查硬塞进去（当作原版对调那一路）：重画时退回去", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ShockCellSwapCost - 1;
                    GameBridge.SwappingCell = true;
                    try { GraphUtils.TryAcceptAll(_ciBaton, _ciB, -1); }
                    finally { GameBridge.SwappingCell = false; }
                    _ciForced = GameBridge.CellIn(_ciBaton) == _ciB;
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    return _ciForced || Fail("绕过检查也没塞进去（槽里 " + Cell(_ciBaton) + "）");
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int ap = b.Cfg.ShockCellSwapCost - 1;
                    HeldItem h = b.Player.Hands[1];
                    bool ok = GameBridge.CellIn(_ciBaton) == null && b.Player.AP == ap && GnAlive(_ciB) && h != null && h.Loaded == 0;
                    return (ok ? "对" : "不对") + "：硬塞进去了 " + _ciForced + "，重画后槽里 " + Cell(_ciBaton) + "；行动点 " + b.Player.AP + "（应为 " + ap + "）；第二块还在身上 " + GnAlive(_ciB) + "；弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?");
                }
            });
            AddCellInEnemyTurnSteps();
        }






        private static void AddCellInEnemyTurnSteps()
        {
            _steps.Add(new Step
            {
                Slug = "cellin-enemy-prep", Name = "行动点补满，第一块电池插回警棍，血补满（准备结束回合）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Hp = b.Player.MaxHp;
                    b.Player.States.Drop<BleedState>();
                    if (GameBridge.CellIn(_ciBaton) == null) GraphUtils.TryAcceptAll(_ciBaton, _ciA, -1);
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    bool ok = GameBridge.CellIn(_ciBaton) != null && h != null && h.Loaded > 0;
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_ciBaton) + "；弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?") + "；底栏右手 '" + BattleView.DevHandText(1) + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellin-enemy", Name = "点结束回合：敌人回合播放期间，手上的警棍（插着电池）闪不闪",
                Look = "底栏右手格一直写警棍和电量，不变成'未装电池'、不空一下；装备窗口右手格里的警棍一直在、不闪；靶场里的木人照常行动",
                Frames = 50, IntervalMs = 100, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    BattleView.DevReset();
                    return true;
                },
                Act = () => EnemyTurnSampled(),
                Check = () => SampleVerdict()
            });
        }

        private static bool EnemyTurnSampled()
        {
            _ciSamples.Clear(); _ciPlayingSeen = 0; _ciSampleToken++;
            bool done = BattleView.DevDo(BattleAction.EndTurn());
            CellSample(_ciSampleToken, 0);
            return done;
        }

        private static string SampleVerdict()
        {
            var kinds = new List<string>();
            foreach (string s in _ciSamples) if (!kinds.Contains(s)) kinds.Add(s);
            bool played = _ciPlayingSeen >= 3;
            bool ok = played && kinds.Count == 1;
            return (ok ? "对" : "不对") + "：敌人回合播放中记了 " + _ciPlayingSeen + " 次（一共 " + _ciSamples.Count + " 次）、出现过 " + kinds.Count + " 种样子"
                + "（要只有 1 种）：" + string.Join(" ‖ ", kinds.ToArray()) + (played ? "" : "（播放太短或没播，看不出闪不闪）");
        }

        private static readonly List<string> _ciSamples = new List<string>();
        private static int _ciPlayingSeen, _ciSampleToken;


        private static void CellSample(int token, int n)
        {
            if (token != _ciSampleToken) return;
            bool playing = BattleView.DevPlaying;
            if (playing) _ciPlayingSeen++;
            GameItem inGear = GearWindow.ItemIn(1);
            GameItemElement el = inGear as GameItemElement;
            bool shown = el != null && el.handler != null && el.handler.gameObject.activeInHierarchy;
            _ciSamples.Add("底栏 '" + BattleView.DevHandText(1) + "'，装备格 " + (inGear == null ? "空" : inGear.identifier + "#" + inGear.uniqueId + (shown ? "" : "（看不见）")) + "，槽里 " + Cell(_ciBaton));
            if ((!playing && _ciPlayingSeen > 0) || n >= 200) return;
            ModHelper.Delay(NightRunMod.Id, 0.05f, () => CellSample(token, n + 1));
        }

        private static int _ciAp;
        private static bool _ciForced;

        private static string Cell(GameItem weapon)
        {
            GameItem c = weapon != null ? GameBridge.CellIn(weapon) : null;
            return c == null ? "空" : c.identifier + "（uniqueId " + c.uniqueId + "）";
        }
    }
}



namespace NightRun
{





    internal static partial class DevInspect
    {
        private static GameItem _csBaton, _csOld, _csNew;

        private static void AddCellSwapSteps()
        {
            ExpEnter("range-half", "背包满时换电池");
            _steps.Add(new Step
            {
                Slug = "cellswap-hold", Name = "右手拿眩晕警棍，插一块能量电池，行动点补满", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    string why;
                    bool held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                    for (int k = 0; k < 20 && !held && why.StartsWith("地面放不下"); k++)
                    {
                        string gone;
                        if (!GameBridge.DevMakeRoom(out gone, true)) break;
                        held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                    }
                    if (!held) return Fail("警棍拿不到右手：" + why);
                    _csBaton = GearWindow.ItemIn(1);
                    if (_csBaton == null || _csBaton.identifier != "stun_baton") return Fail("装备窗口右手格里不是警棍");
                    GameItem had = GameBridge.CellIn(_csBaton);
                    if (had != null) GameBridge.DevToGround(had);
                    BattleView.DevRedraw();
                    _csOld = WSpawn("energy_credit");
                    if (_csOld == null) return Fail("电池放不到地面上");
                    b.Player.AP = b.Cfg.ActionPoints;
                    GraphUtils.TryAcceptAll(_csBaton, _csOld, -1);
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    b.Player.AP = b.Cfg.ActionPoints;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    bool ok = GameBridge.CellIn(_csBaton) == _csOld && h != null && h.Loaded > 0;
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_csBaton) + "；弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellswap-keep", Name = "弹匣里打掉一发，再重读备用电池：打掉的不回来（看板 1083，手册 7.8 开枪扣电）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    if (h == null || h.Loaded < 2) return Fail("警棍里不够打两下");
                    _csAp = h.Loaded;
                    h.Loaded--;
                    RunSession.DevTrashCells();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    int now = h != null ? h.Loaded : -1;
                    bool ok = now == _csAp - 1;
                    if (h != null) h.Loaded = _csAp;
                    return (ok ? "对" : "不对") + "：弹匣 " + _csAp + " 打掉一发、重读以后是 " + now;
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellswap-fill", Name = "背包里放一块能量电池（2型），再把背包和两个口袋塞满", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;

                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null || e.afterhourPocketSlotInvBackpack == null) return Fail("没有背包槽");
                    if (e.afterhourPocketSlotInvBackpack.childItem == null)
                    {
                        GameItem pack = ModHelper.SpawnItem("backpack_small");
                        if (pack == null) return Fail("backpack_small 生成失败");
                        e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                        if (e.afterhourPocketSlotInvBackpack.childItem != pack) return Fail("小背包背不上");
                    }
                    _csNew = WSpawn("energy_credit_ext");
                    if (_csNew == null) return Fail("2 型电池放不到地面上");
                    if (!GameBridge.DevIntoPack(_csNew)) return Fail("2 型电池放不进背包（没背背包？）");
                    _csFilled = 0;
                    for (int k = 0; k < 200; k++)
                    {
                        GameItem j = WSpawn("glass_shard");
                        if (j == null) break;
                        if (!GameBridge.DevIntoPack(j)) { _csPocketed = GameBridge.DevIntoPocket(j); if (!_csPocketed) { j.Destroy(); break; } }
                        _csFilled++;
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        GameItem j = WSpawn("glass_shard");
                        if (j == null || !GameBridge.DevIntoPocket(j)) { if (j != null) j.Destroy(); break; }
                    }
                    RunSession.DevRefreshCells();
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    b.Player.AP = b.Cfg.ActionPoints;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    GameItem probe = GameBridge.DevSpawnLoose("glass_shard");
                    bool packFull = probe != null && !GameBridge.DevIntoPack(probe);
                    bool pocketsFull = probe != null && packFull && !GameBridge.DevIntoPocket(probe);
                    if (probe != null) probe.Destroy();
                    int cells = b.Player.Cells != null ? b.Player.Cells.Count : -1;
                    bool ok = packFull && pocketsFull && GameBridge.DevWhere(_csNew) == "背包" && cells >= 1;
                    return (ok ? "对" : "不对") + "：塞进 " + _csFilled + " 片碎玻璃；背包满 " + packFull + "，口袋满 " + pocketsFull + "；2 型电池在 " + GameBridge.DevWhere(_csNew) + "；这间房备用电池 " + cells + " 块";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellswap-do", Name = "点换电池，换上背包里的 2 型：换下来的能量电池去哪了、记录写没写", Shot = false, Pause = 0.5f, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ActionPoints;

                    string why;
                    bool can = b.CanApply(BattleAction.ReloadCell(1, 1), out why);
                    ProbeLog.Line("[开发] cellswap 换之前：行动点 " + b.Player.AP + "，备用电池 " + (b.Player.Cells != null ? b.Player.Cells.Count : -1) + "，规则说 " + (can ? "能换" : "不能换（" + why + "）"));
                    return BattleView.DevDo(BattleAction.ReloadCell(1, 1)) || Fail("换电池没换成（规则说 " + (can ? "能换" : why) + "）");
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string where = GameBridge.DevWhere(_csOld);
                    bool onBody = where == "背包" || where == "口袋";
                    bool ok = GameBridge.CellIn(_csBaton) == _csNew && onBody;
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_csBaton) + "（应为 2 型 uniqueId " + (_csNew != null ? _csNew.uniqueId.ToString() : "?") + "）；换下来的能量电池在 " + where
                        + "（要在背包或口袋里，带得回店）；记录最后几行：" + string.Join(" / ", BattleView.DevLogTail(3).ToArray());
                }
            });
            _steps.Add(new Step
            {
                Slug = "cellswap-ground", Name = "背包、口袋还满着，地面上放一块一次性电池（像搜到的东西放不进背包落在地上），换上它：换下来的 2 型电池去哪了、记录说没说", Shot = false, Pause = 0.5f, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    _csGround = WSpawn("energy_credit_dis");
                    if (_csGround == null) return Fail("一次性电池放不到地面上");
                    RunSession.DevRefreshCells();
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    b.Player.AP = b.Cfg.ActionPoints;
                    string why;
                    bool can = b.CanApply(BattleAction.ReloadCell(1, 3), out why);
                    return BattleView.DevDo(BattleAction.ReloadCell(1, 3)) || Fail("换电池没换成（规则说 " + (can ? "能换" : why) + "）");
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string where = GameBridge.DevWhere(_csNew);
                    string want = Loc.T("nightrun.log.cell_grounded", GameBridge.CellName(1));
                    List<string> last = BattleView.DevLogTail(2);

                    bool said = last.Count == 2 && last[1] == want && last[0] == Loc.T("nightrun.log.reloaded_cell");
                    bool ok = GameBridge.CellIn(_csBaton) == _csGround && where == "地面" && said;
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_csBaton) + "（应为一次性电池）；换下来的 2 型电池在 " + where + "（应在地面）；记录" + (said ? "有" : "没有") + "'" + want + "'；记录最后几行："
                        + string.Join(" / ", BattleView.DevLogTail(3).ToArray());
                }
            });
            AddCellSwapNoRoomStep();
            AddCellSwapRouteStep();
        }

        private static GameItem _csGround;
        private static int _csAp;





        private static void AddCellSwapNoRoomStep()
        {
            _steps.Add(new Step
            {
                Slug = "cellswap-noroom", Name = "背包、口袋、地面都塞满，当作两块电池形状不一样，换电池：放不下就不换", Shot = false, Pause = 0.5f, LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;


                    int inPack = 0, onGround = 0;
                    for (int k = 0; k < 400; k++)
                    {
                        GameItem f = GameBridge.DevSpawnFound("energy_credit_dis");
                        if (f == null) break;
                        if (GameBridge.DevIntoPack(f)) inPack++; else onGround++;
                    }
                    ProbeLog.Line("[开发] cellswap：背包又塞了 " + inPack + " 块、地面 " + onGround + " 块一次性电池，都满了");
                    RunSession.DevRefreshCells();
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    b.Player.AP = b.Cfg.ActionPoints;
                    _csAp = b.Player.AP;
                    GameBridge.DevCellShapeDiff = true;
                    bool did;
                    try { did = BattleView.DevDo(BattleAction.ReloadCell(1, 0)); }
                    finally { GameBridge.DevCellShapeDiff = false; }
                    ProbeLog.Line("[开发] cellswap：放不下时换电池 " + (did ? "换了" : "没换"));
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string want = Loc.T("nightrun.battle.cell_no_room", _csGround != null ? _csGround.name : "?");
                    string hint = BattleView.DevHint;
                    bool ok = GameBridge.CellIn(_csBaton) == _csGround && b.Player.AP == _csAp && hint == want && GameBridge.DevWhere(_csOld) == "背包";
                    return (ok ? "对" : "不对") + "：槽里 " + Cell(_csBaton) + "（应还是一次性电池）；行动点 " + _csAp + " → " + b.Player.AP + "（应不变）；提示行 '" + hint + "'（应为 '" + want + "'）；背包里那块能量电池在 " + GameBridge.DevWhere(_csOld);
                }
            });
        }

        private static void AddCellSwapRouteStep()
        {
            _steps.Add(new Step
            {
                Slug = "cellswap-route", Name = "回到路线图：右手眩晕警棍手块旁有击晕 / 伤害按钮（看板 1055）", Pause = 2f,

                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    _roomOk = false; _room = "route";
                    return RunSession.DevStage("route", 0) || Fail("摆不出路线图");
                },
                Check = () =>
                {
                    string mode = RouteView.DevHandMode(1), text = RouteView.DevHandBlockText(1);
                    bool ok = mode == Loc.T("nightrun.battle.mode_label_stun").Replace("\n", "") && text.Contains("/");
                    return (ok ? "对" : "不对") + "：右手手块 '" + text + "'；模式按钮 '" + mode + "'";
                }
            });
        }

        private static int _csFilled;
        private static bool _csPocketed;
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static GameItem _rfPistol;
        private static int _rfStore0 = -1, _rfAp0 = -1, _rfLoaded = -1, _rfNewAp = -1;
        private const int RfLeft = 3, RfApRounds = 7;

        private static string RfLine(string s) { ProbeLog.Line("[refund361] " + s); return s; }


        private static int RfStoreRounds(int key)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return -1;
            int n = 0, k;
            foreach (GameItem it in e.GetAllOwnedItems(false, false))
                if (it != null && GameBridge.AmmoKeyOf(it, out k) && k == key) n += GameBridge.AmmoRounds(it);
            return n;
        }


        private static int RfCarry { get { return 4 * GameBridge.PerOfCaliber(10); } }

        private static void AddRefund361Steps()
        {
            _room = "refund361";
            KeepAfterLeave = true;
            int std = AmmoKeys.Key(10, AmmoKind.Standard), ap = AmmoKeys.Key(10, AmmoKind.Piercing);
            MCheck("rf-setup", "摆装备：4 件 10mm 普通弹放进背包，右手铁铸10", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                _rfPistol = GnSpawn("heavy_handmade_pistol", "pistol");
                GameItem pack = PPack();
                if (_rfPistol == null || pack == null) return "不对：手枪或背包没有";
                for (int i = 0; i < 4; i++)
                {
                    GameItem a = GnSpawn("heavy_pistol_ammo", "rf_a" + i);
                    if (a != null) GraphUtils.TryAcceptAll(pack, a, -1);
                }
                GnReread("refund361", "pistol");
                string why;
                if (!RunSession.DevHoldGunId("heavy_handmade_pistol", "铁铸10", out why)) return "不对：右手拿不上手枪：" + why;
                _rfStore0 = RfStoreRounds(std);
                _rfAp0 = RfStoreRounds(ap);
                int carried = GnAmmoOf(RunSession.DevStateNow.Ammo, 10);
                return RfLine((carried == RfCarry ? "对" : "不对") + "：带着 10mm " + carried + " 发（预期 " + RfCarry + "）；店里原有 10mm 普通弹 " + _rfStore0 + " 发、穿甲弹 " + _rfAp0 + " 发");
            });
            MCheck("rf-depart", "出发（装一匣），弹匣改成剩 3 发", () =>
            {
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Refill();
                Carried c = RunSession.DevCarriedNow;
                int opt = c != null ? c.OptionOf(_rfPistol) : -1;
                HeldItem h = opt >= 0 ? c.Options[opt].Held : null;
                if (h == null || h.Loaded <= RfLeft) return "不对：手枪没装上一匣（" + (h != null ? h.Loaded.ToString() : "没有") + "）";
                _rfLoaded = h.Loaded;
                h.Loaded = RfLeft;
                HeldItem s = RunSession.DevStateNow.Hand(1);
                if (s != null) s.Loaded = RfLeft;
                return RfLine("对：出发装了 " + _rfLoaded + " 发，改成剩 " + RfLeft + " 发；身上 10mm 还剩 " + GnAmmoOf(RunSession.DevStateNow.Ammo, 10) + " 发");
            });

            MCheck("rf-newitem", "身上没有的那种（10mm 穿甲弹）退 7 发：生成新的一件放进背包", () =>
            {
                int got = GameBridge.RefundRounds(RunSession.DevCarriedNow, ap, RfApRounds, "测试");
                int inPack = 0, k;
                GameItem pack = PPack();
                if (pack != null) foreach (GameItem it in GameBridge.Kids(pack, "退还测试")) if (it != null && GameBridge.AmmoKeyOf(it, out k) && k == ap) inPack += GameBridge.AmmoRounds(it);
                _rfNewAp = RfStoreRounds(ap);
                bool ok = got == RfApRounds && inPack == RfApRounds && _rfNewAp == _rfAp0;
                return RfLine((ok ? "对" : "不对") + "：退了 " + got + " 发；背包里穿甲弹 " + inPack + " 发（预期 " + RfApRounds + "）；店里穿甲弹 " + _rfAp0 + " → " + _rfNewAp + " 发（预期不变）");
            });
            _steps.Add(new Step
            {
                Slug = "rf-back", Name = "回店（原版回店流程，不弹地面确认）", Shot = false, Pause = 5f,
                Stage = () => { RunSession.DevHomeDirect(); return true; }
            });
            MCheck("rf-shop", "回到店里：10mm 普通弹 = 原有 + 带出去的 4 件 − 装进去的 + 3", () =>
            {
                int now = RfStoreRounds(std), want = _rfStore0 + RfCarry - _rfLoaded + RfLeft;

                int apNow = RfStoreRounds(ap);
                bool ok = !RunSession.Active && now == want && apNow == _rfAp0 + RfApRounds;
                string line = (ok ? "对" : "不对") + "：还在夜行 " + RunSession.Active + "；店里 10mm 普通弹 " + _rfStore0 + " → " + now
                    + " 发（预期 " + want + " = 原有 + " + RfCarry + " − 装进去的 " + _rfLoaded + " + 弹匣剩的 " + RfLeft + "；不退的话是 " + (want - RfLeft) + "）"
                    + "；穿甲弹 " + _rfAp0 + " → " + apNow + " 发（预期 " + (_rfAp0 + RfApRounds) + "，跟背包回店）";
                ProbeLog.Flush();
                return RfLine(line);
            });

            MCheck("rf-nowhere", "店里、储藏区、临时储藏区都当放不下：退 3 发，返回 0", () =>
            {
                string[] all = { "原处", "店里", "储藏区", "临时储藏区" };
                ProbeLog.Line("[收尾开关] 故意|开|当放不下 " + string.Join("、", all) + "|抛错 -");
                int got = -1;
                HomeReturn.DevRefuse.UnionWith(all);
                try { got = GameBridge.RefundRounds(new Carried(), std, 3, "测试放不下"); }
                finally { HomeReturn.DevRefuse.Clear(); ProbeLog.Line("[收尾开关] 故意|关"); }
                return RfLine((got == 0 ? "对" : "不对") + "：返回退了 " + got + " 发（该是 0）");
            });
        }
    }
}



namespace NightRun
{





    internal static partial class DevInspect
    {
        private static int _jrLoaded, _jrApBefore;

        private static void AddJamRelSteps()
        {
            _steps.Add(new Step
            {
                Slug = "jamrel-gear", Name = "清空身上和地面，放一把解放者",
                Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    if (GnSpawn("printed_gun") == null) return Fail("解放者没生成");
                    GnReread("jamrel", "printed_gun");
                    return true;
                }
            });
            ExpEnter("range-outer", "卡壳退弹");
            _steps.Add(new Step
            {
                Slug = "jamrel-jam", Name = "右手解放者弹匣 6 发，开一枪卡壳",
                Look = "记录最后是'武器卡壳。退出 2 发。'；右手那一格写卡壳、弹匣 4",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "printed_gun");
                    if (h == null) return false;
                    _jrLoaded = Math.Min(6, h.Weapon.Magazine);
                    h.Loaded = _jrLoaded;
                    Unit t = GnAim(b, 1);
                    if (t == null) return false;
                    h.Weapon.JamPermille = 1000;
                    BattleView.DevReset();
                    bool done = BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                    BattleView.DevSettle();
                    h.Weapon.JamPermille = 0;
                    BattleView.DevRedraw();
                    return done || Fail("这一枪没开成");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    if (h == null) return "不对：房间或枪没了";
                    string line = Loc.TN("nightrun.log.jammed_eject", 2, 2);
                    bool log = BattleView.DevLogHas(line);
                    bool ok = _jrLoaded == 6 && h.Jammed && h.Loaded == 4 && log;
                    return (ok ? "对" : "不对") + "：可靠性 " + h.Weapon.Reliability + "，弹匣 " + _jrLoaded + " → " + h.Loaded + "，卡壳 " + h.Jammed
                        + "；记录" + (log ? "有" : "没有") + "'" + line + "'；手格 '" + BattleView.DevHandText(1) + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "jamrel-clear", Name = "点右手的换弹按钮排除卡壳",
                Look = "记录最后是'卡壳已排除。'；行动点少排除卡壳该花的数（人机工效过门槛的枪不花）；弹匣还是 4",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _jrApBefore = b.Player.AP;
                    BattleView.DevHandReload(1);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    if (h == null) return "不对：房间或枪没了";
                    bool log = BattleView.DevLogHas(Loc.T("nightrun.log.jam_cleared"));
                    int cost = b.ClearJamCost(h.Weapon);
                    bool ok = !h.Jammed && h.Loaded == 4 && b.Player.AP == _jrApBefore - cost && log;
                    return (ok ? "对" : "不对") + "：行动点 " + _jrApBefore + " → " + b.Player.AP + "（该花 " + cost + "），弹匣 " + h.Loaded + "，卡壳 " + h.Jammed + "；记录" + (log ? "有" : "没有") + "'卡壳已排除。'";
                }
            });
        }
    }
}



namespace NightRun
{









    internal static partial class DevInspect
    {
        private static int _ptH = -1;
        private static int _ptTarget = -1;
        private static int _ptChance;

        private static void AddPitySteps()
        {
            ExpEnter("range-outer", "欠账补正");
            SkCheck("pity-setup", "外墙角：右手的枪对准一个木人，看牌子上的命中率", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return null;
                _ptH = GunHand(b);
                if (_ptH < 0) { Fail("手上没有枪"); return null; }
                Unit t = CareTarget(b, _ptH);
                if (t == null) { Fail("找不到打得到的木人"); return null; }
                b.Cfg.DodgeCap = 0;
                PtCloseIn(b, t);
                _ptTarget = t.Id;
                _ptChance = b.PreviewShot(_ptH, t).Chance;
                return (_ptChance >= 55 ? "对" : "不对") + "：牌子上命中 " + _ptChance + "%（要 55% 以上，账 +90 时第一发才必中），StreakPct " + b.Cfg.StreakPct + "，你的账 " + b.YourStreaks.Hit;
            });
            SkCheck("pity-after-miss", "刚空过一发（账 +90）：20 个副本各开一枪，第一发全中", () =>
            {
                Battle b = Cur();
                if (b == null || _ptH < 0) { Fail("上一步没准备好"); return null; }
                int hits = 0, n = 0;
                for (ulong s = 1; s <= 20; s++)
                {
                    bool? first = PtFirstBullet(b, s, 90);
                    if (first == null) continue;
                    n++;
                    if (first.Value) hits++;
                }
                return (n == 20 && hits == 20 ? "对" : "不对") + "：20 枪第一发中 " + hits + " 枪（开成 " + n + " 枪；不补正时约 " + (_ptChance * 20 / 100) + " 枪）";
            });
            SkCheck("pity-after-hits", "刚连中过（账 −90）：20 个副本各开一枪，第一发中得少", () =>
            {
                Battle b = Cur();
                if (b == null || _ptH < 0) { Fail("上一步没准备好"); return null; }
                int hits = 0, n = 0;
                for (ulong s = 1; s <= 20; s++)
                {
                    bool? first = PtFirstBullet(b, s, -90);
                    if (first == null) continue;
                    n++;
                    if (first.Value) hits++;
                }
                int expect = System.Math.Max(0, _ptChance - 45) * 20 / 100;
                return (n == 20 && hits <= expect + 4 && hits < _ptChance * 20 / 100 ? "对" : "不对") + "：20 枪第一发中 " + hits + " 枪（补正后约 " + expect + " 枪，不补正约 " + (_ptChance * 20 / 100) + " 枪）";
            });
            SkCheck("pity-many", "从账 0 起连开 300 枪：平均和牌子上的数对得上，最长连空短", () =>
            {
                Battle b = Cur();
                if (b == null || _ptH < 0) { Fail("上一步没准备好"); return null; }
                int realDebt = b.YourStreaks.Hit;
                Battle c = b.Clone(321);
                c.RecordEvents = true;
                c.YourStreaks.Hit = 0;
                long chanceSum = 0;
                int bullets = 0, hits = 0, run = 0, longest = 0, maxDebt = 0, fired = 0;
                for (int k = 0; k < 300; k++)
                {
                    if (!PtPrime(c)) break;
                    int from = c.Events.Count;
                    if (!c.Apply(BattleAction.Shoot(_ptH, _ptTarget))) break;
                    fired++;
                    for (int i = from; i < c.Events.Count; i++)
                    {
                        BattleEvent e = c.Events[i];
                        if (e.UnitId != 0 || (e.Type != EventType.ShotHit && e.Type != EventType.ShotMiss)) continue;
                        bullets++;
                        chanceSum += e.Chance;
                        if (e.Type == EventType.ShotHit) { hits++; run = 0; } else { run++; if (run > longest) longest = run; }
                    }
                    if (System.Math.Abs(c.YourStreaks.Hit) > maxDebt) maxDebt = System.Math.Abs(c.YourStreaks.Hit);
                }
                if (bullets == 0) { Fail("一发都没开成"); return null; }
                double avgChance = chanceSum / (double)bullets, rate = hits * 100.0 / bullets;
                bool ok = fired >= 250 && System.Math.Abs(rate - avgChance) < 5 && maxDebt <= b.Cfg.StreakDebtCap && longest <= 4 && b.YourStreaks.Hit == realDebt;
                return (ok ? "对" : "不对") + "：开了 " + fired + " 枪 " + bullets + " 发，中 " + rate.ToString("0.0") + "%，牌子上平均 " + avgChance.ToString("0.0") + "%；最长连空 " + longest
                    + " 发（要 ≤ 4）；账最大 " + maxDebt + "（上限 " + b.Cfg.StreakDebtCap + "）；真对局里你的账 " + b.YourStreaks.Hit + "（开枪前 " + realDebt + "，副本不动它）";
            });
        }





        private static void PtCloseIn(Battle b, Unit t)
        {
            Pos was = b.Player.Pos;
            for (int d = 1; d <= 7; d++)
                for (int dy = -d; dy <= d; dy++)
                    for (int dx = -d; dx <= d; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != d) continue;
                        Pos p = new Pos(t.Pos.X + dx, t.Pos.Y + dy);
                        if (p != was && !Free(b, p)) continue;
                        b.Player.Pos = p;
                        string why;
                        int c = b.CanApply(BattleAction.Shoot(_ptH, t.Id), out why) ? b.PreviewShot(_ptH, t).Chance : 0;
                        if (c >= 60 && c <= 85) { BattleView.DevRedraw(); return; }
                        b.Player.Pos = was;
                    }
        }


        private static bool? PtFirstBullet(Battle b, ulong seed, int debt)
        {
            Battle c = b.Clone(seed);
            c.RecordEvents = true;
            c.YourStreaks.Hit = debt;
            if (!PtPrime(c)) return null;
            int from = c.Events.Count;
            if (!c.Apply(BattleAction.Shoot(_ptH, _ptTarget))) return null;
            for (int i = from; i < c.Events.Count; i++)
            {
                BattleEvent e = c.Events[i];
                if (e.UnitId == 0 && e.Amount == 0 && (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss)) return e.Type == EventType.ShotHit;
            }
            return null;
        }


        private static bool PtPrime(Battle c)
        {
            if (c.IsOver) return false;
            c.Player.AP = c.Cfg.ActionPoints;
            HeldItem held = c.Player.Hands[_ptH];
            if (held == null || held.Weapon == null) return false;
            NoJam(held);
            held.Loaded = held.Weapon.Magazine;
            Unit t = c.Find(_ptTarget);
            if (t == null) return false;
            t.Down = false;
            t.Hp = t.MaxHp;
            return true;
        }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static List<GameItem> _slNew = new List<GameItem>();

        private static void AddSellerSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "seller-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (!RunSession.Active) return true;
                    RunSession.DevHomeDirect();
                    return true;
                }
            });
            _room = "seller";

            MCheck("seller-hook", "空的 StoreClientManager 里放佣兵、下层枪贩、枪匠、军需官，调 SellerAmmo.OnGenerateCustomer", () =>
            {
                bool away = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                if (away || RunSession.Active) return "不对：还没回到店里";
                var mgr = new StoreClientManager();
                StoreClient merc = StoreClientListGun.CreateMercGunSeller(), ll = StoreClientListGun.CreateLLGunSeller(),
                            smith = StoreClientList.CreateGunsmith(), sec = StoreClientList.CreateSecSurplusMerchant();
                var before = new Dictionary<StoreClient, Action>();
                foreach (StoreClient c in new[] { merc, ll, smith, sec }) { mgr.clientStack.Add(c); before[c] = EndOf(c) != null ? EndOf(c).endAction : null; }
                SellerAmmo.OnGenerateCustomer(mgr);
                var got = new List<string>();
                bool ok = true;
                foreach (StoreClient c in new[] { merc, ll, smith, sec })
                {
                    Dialogue d = EndOf(c);
                    bool changed = d != null && d.endAction != before[c];
                    bool tracked = SellerAmmo.IsTracked(c);
                    bool want = c != ll;
                    ok &= !changed && tracked == want;
                    got.Add(c.identifier + (changed ? " 回调被换了" : " 回调没动") + (tracked ? "、盯上了" : "、没盯") + "（第 " + EndIndex(c) + " 句）");
                }
                return (ok ? "对：" : "不对：") + string.Join("，", got.ToArray()) + "（预期四个的回调都没动，存档 mod 才存得了；下层枪贩 ll_gun_seller 不盯，其余三个盯）";
            });


            _steps.Add(new Step
            {
                Slug = "seller-merc-all", Name = "独立掷全中（开发开关）：造一个佣兵枪贩，换回调，跑他对话的结束回调",
                Look = "前台柜台上：佣兵原版的货（枪、弹匣、配件、10mm 弹），加上 4 件 .45 AFP弹药（摆出左轮的话再多 2 件）；夜里回店前台柜台可能不画（M-105），看不到就只看核对",
                Stage = () =>
                {
                    SellerAmmo.DevAllRolls = true; SellerAmmo.DevNoRolls = false;
                    _note = SlRun(StoreClientListGun.CreateMercGunSeller(), false);
                    return true;
                },
                Check = () =>
                {
                    RulesConfig c = RunSession.Config;
                    int a45 = SlCount(SellerStock.Ammo45), rev = SlCount("revolver");
                    int want = c.SellerMercAmmo45Rolls + rev * c.SellerGuaranteedAmmo;
                    string r = (a45 == want && SellerAmmo.DevLastGuaranteed == rev * c.SellerGuaranteedAmmo ? "对" : "不对") + "：新摆 " + _slNew.Count + " 件，左轮 " + rev + " 把，.45 弹 " + a45 + " 件（预期 " + want
                             + " = 掷 " + c.SellerMercAmmo45Rolls + " 次全中 + 保底 " + rev * c.SellerGuaranteedAmmo + "）；柜台放不下 " + SellerAmmo.DevLastSkipped + " 件；" + SlList();

                    return r;
                }
            });
            MCheck("seller-smith-all", "独立掷全中：造一个下层枪匠，跑结束回调（他的回调在第 2 句）", () =>
            {
                RulesConfig c = RunSession.Config;
                SellerAmmo.DevAllRolls = true; SellerAmmo.DevNoRolls = false;
                string pre = SlRun(StoreClientList.CreateGunsmith(), true);
                int a45 = SlCount(SellerStock.Ammo45), rev = SlCount("revolver");
                int want = c.SellerGunsmithAmmo45Rolls + rev * c.SellerGuaranteedAmmo;
                string r = (a45 == want ? "对" : "不对") + "：" + pre + "；左轮 " + rev + " 把，.45 弹 " + a45 + " 件（预期 " + want + "）；" + SlList();
                SlClear();
                return r;
            });
            MCheck("seller-sec-all", "独立掷全中：造一个治安部军需官，跑结束回调（他的回调在第 3 句；12 号要三级许可）", () =>
            {
                RulesConfig c = RunSession.Config;
                SellerAmmo.DevAllRolls = true; SellerAmmo.DevNoRolls = false;
                bool permit = PermitHelper.IsGunPermitIII();
                SellerAmmo.DevOnly = id => !OwnGuns.Gated(id);
                string pre = SlRun(StoreClientList.CreateSecSurplusMerchant(), true);
                SellerAmmo.DevOnly = null;
                int a12 = SlCount(SellerStock.Ammo12), sg = SlCount("shotgun");
                int want = (permit ? c.SellerSecAmmo12Rolls : 0) + sg * c.SellerGuaranteedAmmo;
                string r = (a12 == want && (permit || sg == 0) ? "对" : "不对") + "：" + pre + "；本存档三级许可 " + permit + "，霰弹枪 " + sg + " 把，12 号弹 " + a12 + " 件（预期 " + want + "）；" + SlList();
                SlClear();
                return r;
            });


            MCheck("seller-merc-guarantee", "只看保底（独立掷全不中）：反复造佣兵枪贩跑回调，直到原版摆出左轮（25%，最多 16 次）", () => SlGuarantee(StoreClientListGun.CreateMercGunSeller, 16));
            MCheck("seller-smith-guarantee", "只看保底：反复造下层枪匠跑回调，直到原版摆出左轮（15%，最多 30 次）", () => SlGuarantee(StoreClientList.CreateGunsmith, 30));
            MCheck("seller-merc-mags", "当作有三级许可、独立掷全中：佣兵枪贩摆四种 7.62 弹匣、不摆弹链箱，宵禁带着弹链箱（看板 683）", () =>
            {
                SellerAmmo.DevAllRolls = true; SellerAmmo.DevNoRolls = false; SellerAmmo.DevPermit = true; ModItems.DevBelt = true;
                SellerAmmo.DevOnly = id => OwnMags.Find(id) != null || id == OwnGuns.Mg;
                string pre = SlRun(StoreClientListGun.CreateMercGunSeller(), true);
                SellerAmmo.DevPermit = null; ModItems.DevBelt = null; SellerAmmo.DevOnly = null;
                int four = SlCount(OwnMags.Std) + SlCount(OwnMags.High) + SlCount(OwnMags.Ext) + SlCount(OwnMags.Drum), belt = SlCount(OwnMags.Belt);
                int mgs = 0, belted = 0;
                foreach (GameItem it in _slNew) if (it.identifier == OwnGuns.Mg) { mgs++; MagInfo m = GameBridge.MagOf(it); if (m != null && m.Id == OwnMags.Belt) belted++; }
                bool ok = belt == 0 && belted == mgs && four > 0 && four + mgs + SellerAmmo.DevLastSkipped >= 5;
                string r = (ok ? "对" : "不对") + "：" + pre + "；四种弹匣 " + four + " 件，单摆的弹链箱 " + belt + " 件，宵禁 " + mgs + " 把（带弹链箱 " + belted + "），柜台放不下 " + SellerAmmo.DevLastSkipped + " 件；" + SlList();
                SlClear();
                return r;
            });
            MCheck("seller-sec-own", "当作有三级许可、独立掷全中：军需官摆得出子午线三把枪（各配 2 件 7.62）和 7.62 普通弹（看板 835；柜台装不下全部，一次只掷一样）", () =>
            {
                RulesConfig c = RunSession.Config;
                bool was = c.OwnGuns; c.OwnGuns = true;
                SellerAmmo.DevAllRolls = true; SellerAmmo.DevNoRolls = false; SellerAmmo.DevPermit = true;
                var said = new List<string>();
                bool ok = true;
                var wanted = new List<string>();
                foreach (OwnGunDef g in OwnGuns.All) wanted.Add(g.Id);
                wanted.Add(OwnGuns.Ammo762);
                foreach (string id in wanted)
                {
                    bool gun = id != OwnGuns.Ammo762;
                    int want = gun ? c.SellerGuaranteedAmmo : c.SellerSecAmmo762Rolls;
                    int got = 0, ammo = 0;

                    for (int i = 0; i < 8; i++)
                    {
                        SellerAmmo.DevOnly = x => x == id;
                        SlRun(StoreClientList.CreateSecSurplusMerchant(), true);
                        got = SlCount(id); ammo = SlCount(OwnGuns.Ammo762);
                        SlClear();
                        if (SellerAmmo.DevLastSkipped == 0) break;
                    }
                    ok &= gun ? got == 1 && ammo == want : got == want;
                    said.Add(id + " 摆了 " + got + (gun ? "，配 7.62 弹 " + ammo : "") + "（预期弹 " + want + "）");
                }
                SellerAmmo.DevPermit = null; SellerAmmo.DevOnly = null; c.OwnGuns = was;
                return (ok ? "对：" : "不对：") + string.Join("；", said.ToArray());
            });
            MCheck("seller-sec-own-off", "军需官：没有三级许可、或勾掉\"自制枪械\"时，子午线三把枪和 7.62 都不摆", () =>
            {
                RulesConfig c = RunSession.Config;
                bool was = c.OwnGuns;
                SellerAmmo.DevAllRolls = true; SellerAmmo.DevNoRolls = false;
                var bad = new List<string>();
                foreach (bool permit in new[] { false, true })
                {
                    c.OwnGuns = !permit; SellerAmmo.DevPermit = permit;
                    SlRun(StoreClientList.CreateSecSurplusMerchant(), true);
                    foreach (GameItem it in _slNew) if (it != null && OwnGuns.Gated(it.identifier)) bad.Add((permit ? "勾掉后 " : "没许可 ") + it.identifier);
                    SlClear();
                }
                c.OwnGuns = was; SellerAmmo.DevPermit = null;
                return bad.Count == 0 ? "对：两种情形都没摆" : "不对：" + string.Join("、", bad.ToArray());
            });
            MCheck("seller-reset", "开发开关复原、清掉测试摆的", () => { SlClear(); SellerAmmo.DevAllRolls = false; SellerAmmo.DevNoRolls = false; return "对：独立掷照原版 RNG.Roll"; });
        }


        private static string SlGuarantee(Func<StoreClient> make, int tries)
        {
            RulesConfig c = RunSession.Config;
            SellerAmmo.DevAllRolls = false; SellerAmmo.DevNoRolls = true;
            int without = 0, badWithout = 0;
            for (int i = 1; i <= tries; i++)
            {
                SlRun(make(), true);
                int a45 = SlCount(SellerStock.Ammo45), rev = SlCount("revolver");
                string list = SlList();
                SlClear();
                if (rev == 0) { without++; if (a45 != 0) badWithout++; continue; }
                int want = rev * c.SellerGuaranteedAmmo;
                bool ok = a45 == want && badWithout == 0;
                return (ok ? "对" : "不对") + "：第 " + i + " 次摆出左轮 " + rev + " 把，.45 弹 " + a45 + " 件（预期 " + want + "）；之前 " + without + " 次没摆左轮，其中多摆了 .45 的 " + badWithout + " 次（预期 0）；这一次：" + list;
            }
            return (badWithout == 0 ? "对（没碰上左轮）" : "不对") + "：" + tries + " 次都没摆出左轮，保底那一支没跑到；没摆左轮时多摆了 .45 的 " + badWithout + " 次（预期 0）";
        }


        private static string SlRun(StoreClient c, bool quiet)
        {
            SlClear();
            if (!SellerAmmo.Track(c)) return c.identifier + " 盯不上";
            Dialogue d = EndOf(c);
            HashSet<GameItem> before = SellerAmmo.CounterItems();
            d.ExecuteEndAction();
            SellerAmmo.Tick();
            foreach (GameItem it in SellerAmmo.CounterItems()) if (!before.Contains(it)) _slNew.Add(it);
            return c.identifier + "（回调在第 " + EndIndex(c) + " 句）新摆 " + _slNew.Count + " 件";
        }

        private static int SlCount(string id) { int n = 0; foreach (GameItem it in _slNew) if (it != null && it.identifier == id) n++; return n; }

        private static string SlList()
        {
            var counts = new Dictionary<string, int>();
            foreach (GameItem it in _slNew) { if (it == null) continue; int n; counts.TryGetValue(it.identifier, out n); counts[it.identifier] = n + 1; }
            var parts = new List<string>();
            foreach (KeyValuePair<string, int> kv in counts) parts.Add(kv.Key + "×" + kv.Value);
            return "新摆：" + string.Join("、", parts.ToArray());
        }

        private static void SlClear()
        {
            foreach (GameItem it in _slNew) { GameItem x = it; if (x != null) ProbeLog.Try("销毁测试摆的 " + x.identifier, () => x.Destroy()); }
            _slNew.Clear();
        }

        private static Dialogue EndOf(StoreClient c)
        {
            Dialogue d = c != null ? c.mainDialogue : null;
            for (int i = 0; d != null && i < 10; i++, d = d.nextDialogue) if (d.endAction != null) return d;
            return null;
        }

        private static int EndIndex(StoreClient c)
        {
            Dialogue d = c != null ? c.mainDialogue : null;
            for (int i = 1; d != null && i <= 10; i++, d = d.nextDialogue) if (d.endAction != null) return i;
            return -1;
        }
    }
}


namespace NightRun
{





    internal static partial class DevInspect
    {


        private static WeaponSpec _mfGun;

        private static void AddMisfireSteps()
        {
            ExpEnter("range-outer", "左轮供弹");

            _steps.Add(new Step
            {
                Slug = "misfire-plate", Name = "右手拿兰斯维尔左轮，选定一个木人为目标",
                Look = "黑色命中牌子最后一行灰色小字'卡壳率 10%（保养度 100%，清洁）：卡壳时只哑火 1 发'，不出框、不压别的字",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    string why;
                    if (!RunSession.DevHoldGunId("revolver", "兰斯维尔左轮", out why)) return Fail("右手拿不上左轮：" + why);
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    _mfGun = b.Player.Hands[h].Weapon;
                    _mfGun.JamPermille = 100;
                    Unit t = CareTarget(b, h);
                    if (t == null) return Fail("找不到打得到的木人");
                    BattleView.DevReset();
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _mfGun == null) return "不对：房间或枪没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    _mfGun.JamPermille = 100;
                    string line = BattleView.JamLine(b.Player.Hands[h], b.JamChance(_mfGun));
                    string name;
                    GameItem item = RunSession.DevItemOf(_mfGun, out name);
                    string tip = item != null ? GameBridge.DevTooltipText(item) : "";
                    bool badge = (BattleView.DevBadgeText ?? "").Contains("哑火 1 发"), onTip = tip.Contains(Loc.T("nightrun.tip.gun_revolver_feed"));
                    string got = "RevolverFeed " + _mfGun.RevolverFeed + "；命中牌子'" + line + "' " + badge + "；提示框有左轮供弹那行 " + onTip;
                    return _mfGun.RevolverFeed && line.Contains("哑火 1 发") && badge && onTip ? "对：" + got : "不对：" + got;
                }
            });

            AddMisfireShot("misfire-single", "单发掷中：只丢一发", 1);
            AddMisfireShot("misfire-burst", "两发连发掷中：哑一发、打一发", 2);
        }

        private static void AddMisfireShot(string slug, string name, int shots)
        {
            string got = "";
            _steps.Add(new Step
            {
                Slug = slug, Name = name,
                Look = "记录里有'哑火。'，右栏手部那行不是红字'卡壳'，弹匣少了 " + shots + " 发",
                LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _mfGun == null || !Ready(b)) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    HeldItem held = b.Player.Hands[h];
                    _mfGun.JamPermille = 1000;
                    _mfGun.ShotsPerAction = shots;
                    held.Loaded = _mfGun.Magazine;
                    Unit t = CareTarget(b, h);
                    if (t == null) return Fail("找不到打得到的木人");
                    int loaded = held.Loaded, fired = b.Stats.BulletsFired, jams = b.Stats.Jams;
                    if (!BattleView.DevDo(BattleAction.Shoot(h, t.Id))) return Fail("枪没开成");
                    BattleView.DevSettle();
                    bool ok = !held.Jammed && loaded - held.Loaded == shots && b.Stats.BulletsFired - fired == shots - 1 && b.Stats.Jams - jams == 1
                        && BattleView.DevLogHas(Loc.T("nightrun.log.misfire"));
                    got = (ok ? "对" : "不对") + "：卡住 " + held.Jammed + "，弹匣 " + loaded + " → " + held.Loaded + "，打出 " + (b.Stats.BulletsFired - fired)
                        + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
                    _mfGun.JamPermille = 0;
                    return true;
                },
                Check = () => got,
            });
        }

        private static int _care326Carried, _care326Store;
        private static bool _care326Setting;

        private static void AddCare326Steps()
        {
            ExpEnter("den-core-1", "拿枪的人的说明框");
            _steps.Add(new Step
            {
                Slug = "care-enemy", Name = "指着一个拿枪的小偷",
                Look = "说明框'弹匣 x/y　备弹 n'下面单独一行'卡壳率 x%（保养度 N%，清洁 / 积垢 / 严重积垢）'，保养度在 30% 到 90% 之间，字不出框",
                Pause = 1.0f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _fbGun = null;
                    foreach (Unit u in Others(b)) if (FbArmed(u)) { _fbGun = u; break; }
                    if (_fbGun == null) return Fail("这间房没有拿枪的人");
                    return GunStage(b, _fbGun, "open", false);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _fbGun == null || _fbGun.Gun == null) return "不对：房间或人没了";
                    WeaponSpec w = _fbGun.Gun.Weapon;
                    string info = BattleView.DevHoverInfo;
                    string tail = "（保养度 " + Weapons.CarePercent(w.Care) + "%，" + BattleView.CareTierName(w.Care, b.Cfg) + "）";
                    bool ok = w.Care >= b.Cfg.EnemyCareScavMin && w.Care <= b.Cfg.EnemyCareScavMax && info.Contains("卡壳率") && info.Contains(tail);
                    return ok ? "对：保养度 " + w.Care + "，说明框有'" + tail + "'" : "不对：保养度 " + w.Care + "，应有'" + tail + "'；说明框：" + info.Replace("\n", " / ");
                }
            });

            ExpEnter("range-outer", "枪械保养");


            _steps.Add(new Step
            {
                Slug = "care-setup", Name = "把手上那把枪的原版物品收进背包", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    string name;
                    GameItem item = RunSession.DevItemOf(b.Player.Hands[h].Weapon, out name);
                    if (item == null) return Fail("找不到这把枪的原版物品");
                    return DevSpots.OnBody(item) || GameBridge.DevIntoPack(item) || GameBridge.DevIntoPocket(item) ? true : Fail(name + "放不进背包和口袋");
                }
            });
            AddCareSteps();

            _steps.Add(new Step
            {
                Slug = "care-route-nopart", Name = "路线图：手上的枪保养度 64%，零件只在店里",
                Look = "左栏'状态'块下面一块'枪械保养'（顶上标题条）：那把枪一行'名字 … 保养度 64%'（黄字）、后面没有按钮，最下面暗字'没有枪械零件'；地点图和状态各行没被压住，这一块不出左边窗口",
                Pause = 1.2f,
                Stage = () =>
                {
                    if (_careGun == null || _careItem == null) return Fail("前面没摆出保养度不满的枪");
                    GameBridge.DevDropCarriedParts();
                    string why;
                    if (GameBridge.DevStoreGive(GameBridge.GunPartId, out why) == null) return Fail(why);
                    _careGun.Care = 640;
                    return RunSession.DevStage("route", 0);
                },
                Check = () =>
                {
                    RunSession.DevRedrawRoute();
                    int carried = GameBridge.CountCarriedGunParts(), all = GameBridge.CountGunParts();
                    string want = RunSession.DevCareLabel(_careItem) + ": 保养度 64%｜没有零件";
                    string got = "携带零件 " + carried + "、连店里 " + all + "；" + CareShownText() + "；" + RouteView.DevCare;
                    return carried == 0 && all > 0 && CareShownHas(want) && RouteView.DevCare != "" && !RouteView.DevOverflow ? "对：" + got : "不对：应有'" + want + "'；" + got;
                }
            });

            _steps.Add(new Step
            {
                Slug = "care-route-button", Name = "路线图：身上放一个枪械零件",
                Look = "那把枪一行后面多出'清理'按钮，最下面暗字'携带的枪械零件：1 个。'",
                Pause = 1.2f,
                Stage = () =>
                {
                    if (_careGun == null) return Fail("前面没摆出保养度不满的枪");
                    GameBridge.DevGive(GameBridge.GunPartId);
                    for (int i = 0; i < 6 && GameBridge.CountCarriedGunParts() < 1; i++)
                    {
                        string what;
                        if (!GameBridge.DevMakeRoom(out what, true)) break;
                        GameBridge.DevGive(GameBridge.GunPartId);
                    }
                    if (GameBridge.CountCarriedGunParts() < 1) return Fail("身上放不下枪械零件");
                    RunSession.DevRedrawRoute();
                    return true;
                },
                Check = () =>
                {
                    string want = RunSession.DevCareLabel(_careItem) + ": 保养度 64%｜清理";
                    return CareShownHas(want) ? "对：" + CareShownText() : "不对：应有'" + want + "'；" + CareShownText();
                }
            });

            _steps.Add(new Step
            {
                Slug = "care-route-clean", Name = "路线图：点那把枪后面的'清理'按钮",
                Look = "那一行变成'保养度 100%'、没有按钮，段末没有小字；右栏记录写'已清理……（枪械零件 -1）。'；店里的零件没少",
                Pause = 1.5f,
                Stage = () =>
                {
                    if (_careGun == null) return Fail("前面没摆出保养度不满的枪");
                    _care326Carried = GameBridge.CountCarriedGunParts();
                    _care326Store = GameBridge.CountGunParts() - _care326Carried;
                    return PressRouteButton("清理") ? true : Fail("路线图左栏找不到'清理'按钮");
                },
                Check = () =>
                {
                    int carried = GameBridge.CountCarriedGunParts(), store = GameBridge.CountGunParts() - carried;
                    string want = RunSession.DevCareLabel(_careItem) + ": 保养度 100%";
                    string note = RunSession.DevNote ?? "";
                    string got = "保养度 " + _careGun.Care + "；携带零件 " + _care326Carried + " → " + carried + "，店里 " + _care326Store + " → " + store + "；记录'" + note + "'；" + CareShownText();
                    return _careGun.Care == 1000 && carried == _care326Carried - 1 && store == _care326Store && CareShownHas(want) && note.Contains("枪械零件 -1") ? "对：" + got : "不对：" + got;
                }
            });


            _steps.Add(new Step
            {
                Slug = "care-route-scrap", Name = "路线图：身上没有零件时，用螺丝刀拆一把自制手枪",
                Look = "那把枪一行后面自己多出'清理'按钮，最下面暗字'携带的枪械零件：1 个。'",
                Pause = 2.0f,
                Stage = () =>
                {
                    if (_careGun == null) return Fail("前面没摆出保养度不满的枪");
                    GameBridge.DevDropCarriedParts();
                    _careGun.Care = 640;
                    GameItem gun = ModHelper.SpawnItem("handmade_pistol"), tool = ModHelper.SpawnItem("screwdriver");
                    if (gun == null || tool == null || tool.onThisTargetItemFunc == null) return Fail("自制手枪或螺丝刀没生成");
                    bool put = GameBridge.DevToGround(gun);
                    for (int i = 0; i < 6 && !put; i++)
                    {
                        string what;
                        if (!GameBridge.DevMakeRoom(out what, true)) break;
                        put = GameBridge.DevToGround(gun);
                    }
                    if (!put) return Fail("地面放不下自制手枪");
                    RunSession.DevRedrawRoute();
                    if (!CareShownHas(RunSession.DevCareLabel(_careItem) + ": 保养度 64%｜没有零件")) return Fail("拆之前应写'没有零件'；" + CareShownText());
                    tool.onThisTargetItemFunc(tool, gun);
                    tool.Destroy();
                    return true;
                },
                Check = () =>
                {
                    int carried = GameBridge.CountCarriedGunParts();
                    string want = RunSession.DevCareLabel(_careItem) + ": 保养度 64%｜清理";
                    string got = "携带零件 " + carried + "；" + CareShownText();
                    return carried > 0 && CareShownHas(want) ? "对：" + got : "不对：应有'" + want + "'；" + got;
                }
            });


            _steps.Add(new Step
            {
                Slug = "care-route-away", Name = "路线图开着：把列着的那把枪放到地上",
                Look = "'枪械保养'里那一行没了", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    if (_careItem == null) return Fail("前面没摆出保养度不满的枪");
                    _care1114Rows = RunSession.DevCareGuns().Count;
                    return RunSession.DevCareShown.Count == _care1114Rows && CareToGround(_careItem) ? true : Fail("清单没列全，或地面放不下那把枪：" + CareShownText());
                },
                Check = () => CareRowsAre(_care1114Rows - 1, "放到地上")
            });
            _steps.Add(new Step
            {
                Slug = "care-route-return", Name = "路线图开着：把那把枪捡回来",
                Look = "'枪械保养'里那一行自己回来", Shot = false, Pause = 1.5f,
                Stage = () => _careItem != null && CareToBody(_careItem) ? true : Fail("枪捡不回身上"),
                Check = () => CareRowsAre(_care1114Rows, "路线图上枪捡回来")
            });

            _steps.Add(new Step
            {
                Slug = "care-route-six", Name = "路线图：清单里摆 6 把枪，背包收起",
                Look = "'枪械保养'一块列 6 行（放不下时分页、右下有'下一页'按钮），不出左边窗口底边、不压地点图和状态行",
                Pause = 1.5f,
                Stage = () =>
                {
                    if (_careGun == null) return Fail("前面没摆出保养度不满的枪");
                    _careGun.Care = 640;
                    _care326Setting = BagDock.Setting;
                    RunSession.DevCarePad = 6;
                    if (!BdDo(0, "打开设置'夜行时收起背包'", "bag setting 1")) return false;
                    if (BagDock.Current == BagDock.Mode.Open) Term("key bag");
                    RunSession.DevRedrawRoute();
                    return true;
                },
                Check = () => CareSixCheck()
            });

            _steps.Add(new Step
            {
                Slug = "care-route-six-pinned", Name = "路线图：清单里摆 6 把枪，背包常驻（左边窗口矮）",
                Look = "左边窗口矮了：地点图裁矮或不画，'枪械保养'分页（右下'下一页（1/N）'），整块在背包窗口上面、不压状态行",
                Pause = 2.0f,
                Stage = () =>
                {
                    if (!BdDo(0, "关掉设置'夜行时收起背包'", "bag setting 0")) return false;
                    RunSession.DevRedrawRoute();
                    return true;
                },
                Check = () => CareSixCheck()
            });

            _steps.Add(new Step
            {
                Slug = "care-route-six-page", Name = "路线图：点'下一页'",
                Look = "列出后面几把，按钮上的页码变了，位置不出框",
                Pause = 1.5f,
                Stage = () =>
                {
                    if (!RouteView.DevCare.Contains("第 1/")) return Fail("上一步没分页：" + RouteView.DevCare);
                    if (RouteView.DevCare.Contains("第 1/1 页")) return Fail("一页放下了，没有'下一页'按钮：" + RouteView.DevCare);
                    return PressRouteButton("下一页") ? true : Fail("路线图左栏找不到'下一页'按钮");
                },
                Check = () =>
                {
                    string got = RouteView.DevCare + "；" + CareShownText();
                    bool ok = RouteView.DevCare.Contains("第 2/") && RunSession.DevCareShown.Count > 0 && !RouteView.DevOverflow;
                    RunSession.DevCarePad = 0;
                    Term("bag setting " + (_care326Setting ? "1" : "0"));
                    return ok ? "对：" + got : "不对：" + got;
                }
            });


            _steps.Add(new Step
            {
                Slug = "care-summary-race", Name = "结算窗口开着、带保养行的枪：关窗口的同一帧保养定时到点（零件数变了）",
                Look = "结算窗口关了，没有又冒出来的第二个", Shot = false,
                Stage = () =>
                {
                    if (_careGun == null) return Fail("前面没摆出保养度不满的枪");
                    _careGun.Care = 640;
                    if (!RunSession.DevStage("summary", 0)) return Fail("摆不出结算窗口");
                    if (!SummaryView.IsOpen || RunSession.DevCareFire == null || RunSession.DevCareShown.Count == 0)
                        return Fail("结算窗口没开或没有保养定时：" + CareShownText());
                    _care894Builds = SummaryView.DevBuilds;
                    SummaryView.Close();
                    RunSession.DevCareFire();
                    return true;
                },
                Check = () =>
                {
                    int again = SummaryView.DevBuilds - _care894Builds;
                    string got = "关窗口后结算窗口又画了 " + again + " 次；开着 " + SummaryView.IsOpen;
                    return again == 0 && !SummaryView.IsOpen ? "对：" + got : "不对：" + got;
                }
            });

            _steps.Add(new Step
            {
                Slug = "care-summary-drop", Name = "结算窗口开着：把列着的那把枪拖到地上",
                Look = "'枪械保养'里那把枪那一行没了", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    if (_careGun == null || _careItem == null) return Fail("前面没摆出保养度不满的枪");
                    _careGun.Care = 640;
                    if (!RunSession.DevStage("summary", 0)) return Fail("摆不出结算窗口");

                    List<HandOption> sg = RunSession.DevSummaryCareGuns();
                    HandOption listed = sg.FirstOrDefault(h => h.Item != null && h.Held != null && h.Held.Weapon == _careGun) ?? (sg.Count == 1 && RunSession.DevCareShown.Count == 1 ? sg[0] : null);
                    if (listed == null || listed.Item == null) return Fail("结算窗口没列那把保养度不满的枪：" + CareShownText() + "；清单 " + sg.Count + " 把：" + string.Join("、", sg.Select(h => h.Name + (h.Held != null && h.Held.Weapon != null ? " " + h.Held.Weapon.Care : "")).ToArray()));
                    _care1083Item = listed.Item;
                    _care1083Rows = RunSession.DevCareShown.Count;
                    bool put = GameBridge.DevToGround(_care1083Item);
                    for (int i = 0; i < 6 && !put; i++)
                    {
                        string what;
                        if (!GameBridge.DevMakeRoom(out what, true)) break;
                        put = GameBridge.DevToGround(_care1083Item);
                    }
                    if (!put) return Fail("地面放不下那把枪");
                    _care1083Parts = GameBridge.CountCarriedGunParts();
                    string late;
                    _care1083Clean = RunSession.DevCleanGun(_care1083Item, out late);
                    _care1083Why = late ?? "";
                    return true;
                },
                Check = () =>
                {

                    List<HandOption> now = RunSession.DevSummaryCareGuns();
                    bool gone = now.Count == _care1083Rows - 1 && !now.Any(h => h.Item == _care1083Item)
                        && (now.Count > 0 ? RunSession.DevCareShown.Count == now.Count : !SummaryView.DevTexts.Contains(Loc.T("nightrun.run.care_title")));
                    int parts = GameBridge.CountCarriedGunParts();
                    string got = "清单：" + CareShownText() + "；拖下去马上点清理：" + (_care1083Clean ? "做成了" : "没做成（" + _care1083Why + "）") + "；零件 " + _care1083Parts + "→" + parts;
                    return gone && !_care1083Clean && parts == _care1083Parts && SummaryView.IsOpen ? "对：" + got : "不对：" + got;
                }
            });
            _steps.Add(new Step
            {
                Slug = "care-summary-return", Name = "结算窗口开着：把那把枪捡回来",
                Look = "'枪械保养'里那一行自己回来", Shot = false, Pause = 1.5f,
                Stage = () => _care1083Item != null && CareToBody(_care1083Item) ? true : Fail("枪捡不回身上"),
                Check = () =>
                {
                    bool block = SummaryView.DevTexts.Contains(Loc.T("nightrun.run.care_title"));
                    string got = CareRowsAre(_care1083Rows, "结算窗口上枪捡回来");
                    return block || !got.StartsWith("对") ? got : "不对：结算窗口上枪捡回来，'枪械保养'那一块还没画";
                }
            });
        }

        private static int _care1114Rows;

        private static bool CareToGround(GameItem gun)
        {
            bool put = GameBridge.DevToGround(gun);
            for (int i = 0; i < 6 && !put; i++)
            {
                string what;
                if (!GameBridge.DevMakeRoom(out what, true)) break;
                put = GameBridge.DevToGround(gun);
            }
            return put;
        }

        private static bool CareToBody(GameItem gun) { return GameBridge.DevIntoPack(gun) || GameBridge.DevIntoPocket(gun); }

        private static string CareRowsAre(int want, string when)
        {
            int rows = RunSession.DevCareShown.Count;
            return (rows == want ? "对" : "不对") + "：" + when + "，'枪械保养'该列 " + want + " 把，列着 " + rows + " 把；" + CareShownText();
        }

        private static int _care894Builds;
        private static int _care1083Parts, _care1083Rows;
        private static GameItem _care1083Item;
        private static bool _care1083Clean;
        private static string _care1083Why = "";


        private static bool PressRouteButton(string label)
        {
            Transform win = RouteView.DevWindow;
            if (win == null) return false;
            foreach (UiButton b in RouteView.DevLeftSlab.GetComponentsInChildren<UiButton>())
                if (b.Label != null && b.Label.text != null && b.Label.text.StartsWith(label) && b.OnClick != null) { b.OnClick(); return true; }
            return false;
        }

        private static string CareSixCheck()
        {
            RunSession.DevRedrawRoute();
            string got = RouteView.DevCare + "；" + CareShownText();
            bool ok = RouteView.DevCare.Contains("6 把") && RunSession.DevCareShown.Count > 0 && !RouteView.DevOverflow;
            return ok ? "对：" + got : "不对：" + got + (RouteView.DevOverflow ? "（超出分区底）" : "");
        }

        private static string CareShownText()
        {
            return "那一段写的是：" + (RunSession.DevCareShown.Count > 0 ? string.Join(" / ", RunSession.DevCareShown.ToArray()) : "（没画）");
        }

        private static bool CareShownHas(string line)
        {
            foreach (string s in RunSession.DevCareShown) if (s == line) return true;
            return false;
        }
    }
}

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static int _pcTarget = -1;

        private static void AddPartClickSteps()
        {
            ExpEnter("range-half", "部位按钮");
            SkCheck("pc-setup", "右手拿枪、辅助格 1 放比赛级枪管，挑一个打得到的人", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return null;

                RunSession.DevLoadoutPut("match_barrel", 1, 2, false);
                RunSession.DevLoadoutPut("smg", 1, 1, false);
                HeldItem gun = b.Player.Hands[1];
                if (gun == null || gun.Weapon == null || !gun.Weapon.IsGun) { Fail("右手没拿上冲锋枪"); return null; }
                gun.Loaded = gun.Weapon.Magazine; gun.Jammed = false; gun.Weapon.JamPermille = 0;
                BattleView.DevRedraw();
                Unit t = GnAim(b, 1);
                if (t == null) return null;
                _pcTarget = t.Id;
                return (b.CanAimPart(1, t) ? "对" : "不对") + "：目标 " + Nm(t) + "，能挑部位 " + b.CanAimPart(1, t);
            }, 0.5f);

            _steps.Add(new Step
            {
                Slug = "pc-barrel-tip", Name = "比赛级枪管的原版提示框（辅助格里那一件）",
                Look = "提示框里'装于手中的枪上时'一段：子弹只会命中瞄准目标、灰字写掩体挡枪穿透照常；下面是辅助格那段；字不出框、整框不出屏幕",
                Stage = () => { GameItem it = GearWindow.ItemIn(GearWindow.FirstUtilitySlot); return it != null ? SkTip(it) : Fail("辅助格 1 是空的"); },
                Check = () =>
                {
                    GameItem it = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                    if (it == null) return "不对：辅助格 1 是空的";
                    string t = GameBridge.DevTooltipText(it) ?? "";
                    string[] want = { Loc.T("nightrun.skill.tip_gel_head"), Loc.T("nightrun.part.match_barrel"), Loc.T("nightrun.part.match_barrel_note"), Loc.T("nightrun.part.tip_slot") };
                    bool ok = want.All(s => t.Contains(s));
                    return (ok ? "对" : "不对") + "：夜行段：" + Flat(t);
                }
            });
            _steps.Add(new Step { Slug = "pc-barrel-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });
            foreach (Mood m in new[] { Mood.Unaware, Mood.Challenging })
            {
                Mood mood = m;
                string tag = mood == Mood.Unaware ? "unaware" : "challenge";
                _steps.Add(new Step
                {
                    Slug = "pc-" + tag + "-open", Name = "点一个" + (mood == Mood.Unaware ? "没发现你的人" : "喝问你的人") + "：小菜单和带部位按钮的命中牌子",
                    Look = "他旁边一个小菜单、一块命中牌子，两样不叠；牌子底部一排'身体 头部 手臂 腿部'",
                    Stage = () =>
                    {
                        Battle b; Unit t = PcTarget(out b);
                        if (t == null) return false;
                        BattleView.DevReset();
                        t.Mood = mood;
                        b.Player.AP = b.Cfg.ActionPoints;
                        b.Player.AimPart = BodyPart.None;
                        BattleView.OnCellClick(t.Pos.X, t.Pos.Y);
                        _note = PcSay(BattleView.DevMenuOpen && BattleView.DevPartButtons == "None", b);
                        return true;
                    },
                    Check = () => _note,
                });
                SkCheck("pc-" + tag + "-head", "点牌子上的'头'：换成打头，小菜单和牌子都还在", () => PcClick(BodyPart.Head), 0.5f);
                _steps.Add(new Step
                {
                    Slug = "pc-" + tag + "-leg", Name = "再点'腿'：换成打腿，小菜单和牌子都还在",
                    Look = "小菜单还开着，牌子上'腿'亮着、上面写打腿的代价和效果，两样不叠",
                    Stage = () => { _note = PcClick(BodyPart.Leg); return _note != null; },
                    Check = () => _note,
                });
                SkCheck("pc-" + tag + "-away", "点离他远的一格地板：小菜单照旧收掉", () =>
                {
                    Battle b; Unit t = PcTarget(out b);
                    if (t == null) return null;
                    BattleView.DevPointerCell(b.Player.Pos);
                    return PcSay(!BattleView.DevMenuOpen, b);
                }, 0.5f);
            }
            SkCheck("pc-hostile-open", "敌对的人：点他选定，出带部位按钮的牌子", () =>
            {
                Battle b; Unit t = PcTarget(out b);
                if (t == null) return null;
                BattleView.DevReset();
                t.Mood = Mood.Hostile;
                b.Player.AP = b.Cfg.ActionPoints;
                BattleView.OnCellClick(t.Pos.X, t.Pos.Y);
                return PcSay(BattleView.DevPendTargetId == t.Id && BattleView.DevPartButtons != null, b);
            }, 0.5f);
            SkCheck("pc-hostile-head", "点'头'：换成打头，选定不丢", () =>
            {
                Battle b; Unit t = PcTarget(out b);
                if (t == null) return null;
                BattleView.DevPointerPart(BodyPart.Head);
                return PcSay(b.MyAimPart == BodyPart.Head && BattleView.DevPendTargetId == t.Id && BattleView.DevPartButtons == "Head", b);
            }, 0.5f);
        }

        private static Unit PcTarget(out Battle b)
        {
            b = Cur();
            Unit t = b != null ? b.Find(_pcTarget) : null;
            if (t == null) Fail("上一步没准备好");
            return t;
        }

        private static string PcClick(BodyPart part)
        {
            Battle b; Unit t = PcTarget(out b);
            if (t == null) return null;
            string got = BattleView.DevPointerPart(part);
            return PcSay(b.MyAimPart == part && BattleView.DevMenuOpen && BattleView.DevPartButtons == part.ToString(), b) + "；点击落在 " + (got ?? "（没有这个按钮）");
        }

        private static string PcSay(bool ok, Battle b)
        {
            return (ok ? "对" : "不对") + "：部位 " + b.MyAimPart + "，菜单 [" + BattleView.DevMenuLabels() + "]，牌子按钮 " + (BattleView.DevPartButtons ?? "无") + "，选定 " + BattleView.DevPendTargetId;
        }
    }
}
#endif
