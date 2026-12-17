#if !NR_RELEASE

using NightRun.Rules;

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static void AddShotReportSteps()
        {
            _steps.Add(new Step
            {
                Slug = "sr-spawn", Name = "清空，地面放原版哨兵3型，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    if (GnSpawn("glock_receiver", "fm_gun") == null) return false;
                    GnReread("射击报告", "fm_gun");
                    return true;
                },
            });
            ExpEnter("range-half", "射击报告");
            _steps.Add(new Step
            {
                Slug = "sr-you", Name = "三连发打一次，点记录里最后一个详情", LogTail = 6, Pause = 0.5f,
                Look = "右栏左边一块'射击报告'：三发各一行，最后一发展开，有命中各项、绿橙灰的条和白针、'掷出 N'；字不出框、不互相压",
                Stage = () =>
                {
                    _note = FmRun(GunKind.Rifle, 4, FireMode.Triple, 1, 3, true);
                    if (_note == null) return false;
                    _note += "；" + BattleView.DevShotLinkClick();
                    return true;
                },
                Check = () =>
                {
                    string text = BattleView.DevShotReportText();
                    bool ok = text != null && text.Contains(Loc.T("nightrun.report.title")) && (text.Contains(Loc.T("nightrun.report.final")) || text.Contains(Loc.T("nightrun.report.gone")));
                    return (ok ? "对：" : "不对：") + _note + "；报告 '" + (text ?? "没开").Replace("\n", " / ") + "'";
                },
            });
            SkCheck("sr-close", "再点同一个详情：报告收起", () =>
            {
                string r = BattleView.DevShotLinkClick();
                return (BattleView.DevShotReportText() == null ? "对：" : "不对：") + r;
            }, 0.5f);
            _steps.Add(new Step
            {
                Slug = "sr-dodge", Name = "贴着一个木人打一次，这一枪必落在他身上、他闪四成；点记录里最后一个详情", LogTail = 6, Pause = 0.5f,
                Look = "'射击报告'展开的那一发：'命中'段、总命中率、绿橙灰的第一根条；下面'闪避'段、总闪避率 40%、蓝绿的第二根条，各有白针和'掷出 N'；最后一行'最终命中率 100% × 60% = 60%'；字不出框、不互相压",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "fm_gun");
                    if (h == null) return false;
                    BattleView.DevReset();
                    Unit t; Pos s;
                    if (!StandAt(b, 1, out t, out s)) return Fail("找不到贴着木人、打得到他的空格");
                    Teleport(b, s);
                    t.MaxHp = t.Hp = 9999;
                    h.Loaded = 30;
                    b.Player.AP = b.Cfg.ActionPoints;
                    if (!ShootForced(t, 0, 100, 40)) return false;
                    BattleView.DevSettle();
                    _note = BattleView.DevShotLinkClick();
                    return true;
                },
                Check = () =>
                {
                    string text = BattleView.DevShotReportText();
                    bool ok = text != null && text.Contains(Loc.T("nightrun.report.dodge_sum")) && text.Contains("100% × ");
                    return (ok ? "对：" : "不对：") + _note + "；报告 '" + (text ?? "没开").Replace("\n", " / ") + "'";
                },
            });
            SkCheck("sr-dodge-close", "再点同一个详情：报告收起", () =>
            {
                string r = BattleView.DevShotLinkClick();
                return (BattleView.DevShotReportText() == null ? "对：" : "不对：") + r;
            }, 0.5f);
            _steps.Add(new Step
            {
                Slug = "sr-plate", Name = "贴着一个木人，选定他、指着他：展开的命中牌子", Pause = 0.5f,
                Look = "展开的命中牌子：'命中'小标题、各项、'总命中率 N%'；细线；'闪避'小标题、'贴身闪避'红色加号、'总闪避率 N%'；细线；一行'命中 A% × 未闪避 B% = P%'，P 等于大字；字不叠、不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    Unit t; Pos s;
                    if (!StandAt(b, 1, out t, out s)) return Fail("找不到贴着木人、打得到他的空格");
                    Teleport(b, s);
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string text = BattleView.DevBadgeText ?? "";
                    bool ok = text.Contains("总命中率") && text.Contains("总闪避率") && text.Contains("× 未闪避");
                    return (ok ? "对：" : "不对：") + "牌子 '" + text + "'";
                },
            });
            _steps.Add(new Step
            {
                Slug = "sr-enemy", Name = "结束回合，敌人开枪，点记录里最后一个详情", LogTail = 8, Pause = 0.5f,
                Look = "'射击报告'标题下面是某个敌人朝你开的枪，命中各项、条、掷出的数都有；字不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    b.Player.MaxHp = b.Player.Hp = 9999;
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    _note = BattleView.DevShotLinkClick();
                    return true;
                },
                Check = () =>
                {
                    string text = BattleView.DevShotReportText();
                    bool ok = text != null && text.Contains("→ " + Loc.T("nightrun.log.you_obj"));
                    return (ok ? "对：" : "不对：") + _note + "；报告 '" + (text ?? "没开").Replace("\n", " / ") + "'";
                },
            });
            SkCheck("sr-enemy-close", "再点同一个详情：报告收起", () =>
            {
                string r = BattleView.DevShotLinkClick();
                return (BattleView.DevShotReportText() == null ? "对：" : "不对：") + r;
            }, 0.5f);
            SkCheck("sr-kept","配件留下瞄准：记录里写是哪个配件留的", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return null;
                HeldItem h = GnHoldInBattle(b, "fm_gun");
                if (h == null) return null;
                BattleView.DevReset();
                Unit t = GnAim(b, 1);
                if (t == null) return null;
                t.MaxHp = t.Hp = 9999;
                h.Weapon.Parts |= GunPart.Laser;
                h.Loaded = 30;
                b.Player.AP = b.Cfg.ActionPoints;
                string why;
                if (!b.CanApply(BattleAction.Aim(1), out why)) return "不对：瞄不了 " + why;
                BattleView.DevDo(BattleAction.Aim(1));
                BattleView.DevSettle();
                b.Player.AP = b.Cfg.ActionPoints;
                if (!b.CanApply(BattleAction.Shoot(1, t.Id), out why)) return "不对：开不了枪 " + why;
                int ev0 = b.Events.Count;
                BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                BattleView.DevSettle();
                bool kept = false;
                for (int i = ev0; i < b.Events.Count; i++) if (b.Events[i].Type == EventType.AimKept) kept = true;
                return (kept ? "对" : "不对") + "：" + (kept ? "有" : "没有") + " AimKept 这件事";
            }, 0.5f);
            _steps.Add(new Step
            {
                Slug = "sr-pellets", Name = "内存里把这把改成霰弹枪，离一个木人两格喷一枪，点记录里最后一个详情", LogTail = 8, Pause = 0.5f,
                Look = "'射击报告'展开一个人那一份：'铅弹 8 颗'小标题下一张俯视小图，从开枪的人画出 8 条线、各停在一个小方点上，人是带字的色块；图下面一行图例写各几颗；中了的有'伤害'段'N 颗铅弹'；线不出图框、字不压",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "fm_gun");
                    if (h == null) return false;
                    BattleView.DevReset();
                    Unit t; Pos s;
                    if (!StandAt(b, 2, out t, out s)) return Fail("找不到离木人两格、打得到他的空格");
                    Teleport(b, s);
                    t.MaxHp = t.Hp = 9999;
                    WeaponSpec w = h.Weapon;
                    w.Kind = GunKind.Shotgun;w.Pellets = 8; w.RangeMax = 4; w.ShotsPerAction = 1; w.Mode = FireMode.Burst; w.JamPermille = 0; w.Parts = 0;
                    h.Loaded = 30; h.Jammed = false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    string why;
                    if (!b.CanApply(BattleAction.Shoot(1, t.Id), out why)) return Fail("开不了枪 " + why);
                    BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                    BattleView.DevSettle();
                    _note = BattleView.DevShotLinkClick();
                    return true;
                },
                Check = () =>
                {
                    string text = BattleView.DevShotReportText();
                    bool ok = text != null && text.Contains(Loc.TN("nightrun.report.sec_pellets", 8, 8));
                    return (ok ? "对：" : "不对：") + _note + "；报告 '" + (text ?? "没开").Replace("\n", " / ") + "'";
                },
            });
        }
    }
}
#endif
