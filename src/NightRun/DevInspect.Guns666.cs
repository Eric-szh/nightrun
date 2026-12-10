
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using NightRun.Rules;

#if !NR_RELEASE

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly string[] G6Guns = { "nightrun.gun_meridian_rifle", "nightrun.gun_meridian_sniper", "nightrun.gun_meridian_mg" };
        private static readonly string[] G6Ammo = { "nightrun.ammo_762", "nightrun.ammo_762_p", "nightrun.ammo_762_nl" };

        private static void G6Line(string s)
        {
            ProbeLog.Line("[子午线] " + s);
            if (_index != null) _index.AppendLine("    · " + s);
        }

        private static string G6Shape(GameItem it)
        {
            GridShape s = it.modifiedShape ?? it.shape;
            return s == null ? "?" : s.width + "×" + s.height;
        }


        private static string G6NightTip(string text)
        {
            var lines = new List<string>();
            bool inTip = false;
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = System.Text.RegularExpressions.Regex.Replace(raw.TrimEnd('\r'), "<[^>]*>", "").Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith(Loc.T("nightrun.tip.gun_head"))) inTip = true;
                if (inTip) lines.Add(line);
            }
            return string.Join(" / ", lines.ToArray());
        }

        private static string G6Plain(string text) { return System.Text.RegularExpressions.Regex.Replace(Flat(text), "<[^>]*>", ""); }

        private static string G6Describe(GameItem it)
        {
            WeaponSpec w = GameBridge.GunSpec(it, RunSession.Config);
            string tip = "";
            ProbeLog.Try("拼提示框 " + it.identifier, () => tip = GameBridge.DevTooltipText(it));
            string plain = G6Plain(tip);
            string r = it.identifier + "「" + it.name + "」占 " + G6Shape(it);
            if (w != null)
                r += "；一次 " + w.ShotsPerAction + " 发，弹匣 " + w.Magazine + "，命中 " + w.HitPct + "，口径 " + w.Caliber + "，类别 " + w.Kind;
            else if (it.identifier.Contains("gun_")) r += "；读不成枪";
            r += "；提示框写 7.62毫米 " + plain.Contains("7.62毫米") + "，写成裸 762 " + System.Text.RegularExpressions.Regex.IsMatch(plain, @"(?<![\d.])762(?!\d)")
                + "；'[夜行]'段：" + G6NightTip(tip);
            return r;
        }

        private static bool G6EnsurePack()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourPocketSlotInvBackpack == null) return Fail("没有背包槽");
            if (e.afterhourPocketSlotInvBackpack.childItem == null)
            {
                GameItem pack = ModHelper.SpawnItem("backpack_large");
                if (pack == null) return Fail("backpack_large 生成失败");
                e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
            }
            e.Validate(true);
            return true;
        }

        private static string _g6Note = "";

        private static void AddGuns666Steps()
        {
            _steps.Add(new Step
            {
                Slug = "g6-bare", Name = "背包里放三把子午线枪和三种 7.62 弹",
                Look = "背包窗口里三把枪（巡夜人 104×48 图、裁决 124×48、宵禁 128×48，图都不被格子切掉）和三种 7.62 子弹；名字和图对得上",
                Pause = 0.8f,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    if (!G6EnsurePack()) return false;
                    var notes = new List<string>();
                    bool ok = true;
                    string cal = "";
                    ProbeLog.Try("口径名", () => cal = GunHelper.GetCaliberName(762));
                    G6Line("GunHelper.GetCaliberName(762) = '" + cal + "'（预期 " + Loc.T("nightrun.item.caliber_762") + "）");
                    if (cal != Loc.T("nightrun.item.caliber_762")) { ok = false; notes.Add("口径名 '" + cal + "'"); }
                    foreach (string id in G6Guns.Concat(G6Ammo))
                    {
                        GameItem it = ModHelper.SpawnItem(id);
                        if (it == null) { G6Line(id + " 生成失败"); notes.Add(id + " 生成失败"); ok = false; continue; }
                        bool inPack = GameBridge.DevIntoPack(it);
                        if (!inPack) { notes.Add(id + " 背包放不下"); ok = false; }
                        string d = id.Contains("gun_") ? G6Describe(it) : (id + "「" + it.name + "」占 " + G6Shape(it) + "，" + (inPack ? "进了背包" : "没进背包"));
                        G6Line(d);
                        notes.Add(it.name + " " + G6Shape(it));
                    }

                    PixelWindow shown;
                    if (!BagDock.ShownBag(out shown))
                    {
                        string what;
                        bool t = BagDock.Toggle(out what);
                        G6Line("背包没开着，按背包键：" + t + "，" + what);
                    }
                    _g6Note = (ok ? "对：" : "不对：") + string.Join("，", notes.ToArray());
                    _note = "三把枪三种弹";
                    return true;
                },
                Check = () => _g6Note,
            });


            AddG6FitStep("rifle", G6Guns[0], new[] { "rds", "silencer", "grip", "stock", "grip_gel", "trigger_group", "match_barrel" });

            AddG6FitStep("sniper", G6Guns[1], new[] { "rds", "silencer2", "bipod", "stock", "grip_gel", "trigger_group", "match_barrel" });
            AddG6FitStep("mg", G6Guns[2], new[] { "rds", "compensator", "bipod", "short_stock", "grip_gel", "trigger_group", "match_barrel" });


            _steps.Add(new Step
            {
                Slug = "g6-reset", Name = "清空，地面放三把裸枪，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    for (int i = 0; i < 3; i++)
                        if (GnSpawn(G6Guns[i], "g6_" + i) == null) return false;
                    GnReread("子午线三把枪", "g6_0", "g6_1", "g6_2");
                    return true;
                },
            });
            ExpEnter("range-half", "子午线三把枪拿在手里");
            AddG6HoldStep(0, "巡夜人（步枪）");
            AddG6HoldStep(1, "裁决（狙击枪）");
            AddG6HoldStep(2, "宵禁（机枪）");


            SkCheck("g6-capture", "缴获子午线三把枪掉 7.62 备弹；勾掉'我们的枪'时别家 762 枪不掉我们的弹", () =>
            {
                var notes = new List<string>();
                bool ok = true;
                foreach (string gunId in G6Guns) ok &= G6Capture(gunId, OwnGuns.Ammo762, notes);
                bool? was = ModSettings.DevSetOwnGuns(false);
                if (was == null) return "不对：设置没登记上";
                string foreign = GameBridge.ForeignAmmoOf(762);
                ok &= G6Capture(G6Guns[0], OwnGuns.Ammo762, notes);
                ok &= G6Capture("test.gun_762", foreign, notes);
                ModSettings.DevSetOwnGuns(was.Value);
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
            }, 0.3f);
            SkCheck("g6-refund", "身上没扣过的三种 7.62 各退 5 发", () =>
            {
                var notes = new List<string>();
                bool ok = true;
                foreach (AmmoKind kind in new[] { AmmoKind.Standard, AmmoKind.Piercing, AmmoKind.NonLethal })
                {
                    int got = GameBridge.RefundRounds(RunSession.DevCarriedNow, AmmoKeys.Key(762, kind), 5, "测试");
                    ok &= got == 5;
                    notes.Add(kind + " 退了 " + got);
                }
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
            }, 0.3f);

            SkCheck("g6-setting","设置勾'我们的枪'关掉再打开：读到的值", () =>
            {
                bool? was = ModSettings.DevSetOwnGuns(false);
                if (was == null) return "不对：设置没登记上";
                bool off = ModSettings.OwnGuns, cfgOff = RunSession.Config.OwnGuns;
                ModSettings.DevSetOwnGuns(true);
                bool on = ModSettings.OwnGuns, cfgOn = RunSession.Config.OwnGuns;
                ModSettings.DevSetOwnGuns(was.Value);
                bool ok = !off && !cfgOff && on && cfgOn;
                bool back = ModSettings.OwnGuns == was.Value;
                return (ok && back ? "对" : "不对") + "：原来 " + was + "；关掉后读到 " + off + "（规则配置 " + cfgOff + "）；打开后读到 " + on + "（规则配置 " + cfgOn + "）；已恢复成 " + ModSettings.OwnGuns;
            }, 0.3f);
        }


        private static bool G6Capture(string gunId, string want, List<string> notes)
        {
            var d = new GunDrop { UnitId = 0, GunId = gunId, Caliber = 762, SpareMags = 2 };
            GameItem gun;
            List<GameItem> ammo = GameBridge.SpawnCaptureGun(d, RunSession.Config, out gun);
            string got = string.Join("、", ammo.Select(a => a.identifier).ToArray());
            bool ok = want == null ? ammo.Count == 0 : ammo.Count == 2 && ammo.All(a => a.identifier == want);
            foreach (GameItem a in ammo) GraphUtils.DestroyIfUnplaced(a, "nightrun.test");
            notes.Add(gunId + "（自制枪械 " + RunSession.Config.OwnGuns + "）掉 " + (got.Length > 0 ? got : "无"));
            return ok;
        }

        private static void AddG6FitStep(string slug, string id, string[] mods)
        {
            _steps.Add(new Step
            {
                Slug = "g6-fit-" + slug, Name = "满配：" + id + " 装 " + string.Join("、", mods) + "，打开改枪窗口",
                Look = "改枪窗口里枪图和配件图；配件贴在枪上的位置对不对（1.0.0 上位置表不认，配件不贴图是预期）",
                Pause = 0.8f,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    GameItem gun = GnSpawn(id, "g6_fit");
                    if (gun == null) return Fail(id + " 生成失败");
                    string before = G6Shape(gun);
                    var notes = new List<string>();
                    int fitted = 0;
                    bool scoped = false;
                    foreach (string m in mods)
                    {
                        string why;

                        if (m == "rds" && slug == "sniper" && scoped) { notes.Add("rds 不试（已装 scope_variable）"); continue; }
                        bool ok = GameBridge.DevFitMod(gun, m, out why);
                        if (ok) fitted++;
                        if (ok && m == "scope_variable") scoped = true;
                        string line = m + (ok ? " 装上" : " 装不上：" + why);
                        notes.Add(line);
                        G6Line(id + " " + line);
                    }
                    List<string> on = GameBridge.DevModsOn(gun);
                    string after = G6Shape(gun);
                    G6Line(id + " 装完占格 " + before + " → " + after + "，枪上现有配件：" + string.Join("、", on.ToArray()));
                    _g6Note = (fitted == on.Count ? "对" : "不对") + "：装上 " + fitted + " 件（" + string.Join("、", on.ToArray()) + "），占格 " + before + " → " + after + "；" + string.Join("；", notes.ToArray());
                    if (gun.contentWindow != null) { gun.contentWindow.Show(); gun.contentWindow.ToFront(); }
                    else G6Line(id + " 没有改枪窗口");
                    _note = gun.name + " 满配";
                    return true;
                },
                Check = () => _g6Note,
            });
            _steps.Add(new Step
            {
                Slug = "g6-fit-" + slug + "-close", Name = "关掉改枪窗口", Shot = false,
                Stage = () =>
                {
                    GameItem gun = Gn("g6_fit");
                    if (gun != null && gun.contentWindow != null) gun.contentWindow.Hide();
                    return true;
                },
            });
        }

        private static void AddG6HoldStep(int idx, string label)
        {
            _steps.Add(new Step
            {
                Slug = "g6-hold-" + idx, Name = "战斗里右手拿 " + label,
                Look = "底栏右手块是这把枪（名字、弹匣满、射击模式按钮），场上人物手里的枪是这把的图，没压住出界",
                Pause = 0.8f, LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "g6_" + idx);
                    if (h == null) return false;
                    WeaponSpec w = h.Weapon;
                    h.Loaded = w.Magazine;
                    BattleView.DevReset();
                    var modes = new List<string>();
                    foreach (FireMode m in Enum.GetValues(typeof(FireMode))) if (w.Has(m)) modes.Add(m.ToString());
                    string now = w.ModeNow.ToString();
                    var cycle = new List<string>();
                    for (int i = 0; i < 5; i++) { cycle.Add(BattleView.DevHandMode(1)); BattleView.DevSwitchMode(1); }
                    string cost = b.ReloadCostOf(w).ToString();
                    string d = label + "：类别 " + w.Kind + "，一次 " + w.ShotsPerAction + " 发，弹匣 " + w.Magazine + "（装 " + h.Loaded + "），换弹 " + cost + " 点，射击模式 " + string.Join("/", modes.ToArray())
                        + "（现在 " + now + "），连点模式按钮依次是 " + string.Join(" → ", cycle.ToArray());
                    G6Line(d);
                    _g6Note = "对：" + d;
                    BattleView.DevReset();
                    _note = label;
                    return true;
                },
                Check = () => _g6Note,
            });
        }
    }
}
#endif
