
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


            AddG6FitStep("rifle", G6Guns[0], new[] { "rds", "silencer", "grip", "stock", "grip_gel", "trigger_group", "match_barrel", OwnMags.Ext });

            AddG6FitStep("sniper", G6Guns[1], new[] { "rds", "silencer2", "bipod", "stock", "grip_gel", "trigger_group", "match_barrel", OwnMags.Std });
            AddG6FitStep("mg", G6Guns[2], new[] { "rds", "compensator", "bipod", "short_stock", "grip_gel", "trigger_group", "match_barrel", OwnMags.Belt });

            AddG6MagBagStep("a", new[] { OwnMags.Std, OwnMags.Std, OwnMags.Drum });
            AddG6MagBagStep("b", new[] { OwnMags.Ext, OwnMags.Std, OwnMags.Belt });

            AddG6FitStep("divvy", ModItems.DivvyPistol, new[] { "rds", "silencer", "laser" });
            AddG6FitStep("divvy-long", ModItems.DivvyPistol, new[] { "scope_variable", "silencer_makeshift", "laser_toy" });

            AddG6FitStep("rifle-gl", G6Guns[0], new[] { "gl" });
            AddG6FitStep("mg-express", G6Guns[2], new[] { "grip_express" });
            AddG6FitStep("mag-rifle-std", G6Guns[0], new[] { OwnMags.Std });
            AddG6FitStep("mag-rifle-high", G6Guns[0], new[] { OwnMags.High });
            AddG6FitStep("mag-sniper-std", G6Guns[1], new[] { OwnMags.Std });
            AddG6FitStep("mag-sniper-stock", G6Guns[1], new[] { "stock", OwnMags.Std });
            AddG6FitStep("mag-mg-drum", G6Guns[2], new[] { OwnMags.Drum });
            AddG6MagSteps();

            AddG6JunkSteps();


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


            AddG6HandStep("smg", "smg", new[] { "stock", "grip", "barrel", "rds" });
            AddG6HandStep("rifle", G6Guns[0], new[] { "rds", "silencer", "grip", "stock", OwnMags.Ext });
            AddG6HandStep("mg", G6Guns[2], new[] { "rds", "bipod", "barrel", "short_stock", OwnMags.Belt });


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


            SkCheck("g6-gunorder", "3 档改枪订单 300 单里客人带子午线的约三成；勾掉'我们的枪'后 0 单", () =>
            {
                bool? was = ModSettings.DevSetOwnGuns(true);
                if (was == null) return "不对：设置没登记上";
                int on = CountMeridianServiceOrders(300);
                ModSettings.DevSetOwnGuns(false);
                int off = CountMeridianServiceOrders(300);
                ModSettings.DevSetOwnGuns(was.Value);
                bool ok = on >= 50 && on <= 140 && off == 0;
                return (ok ? "对" : "不对") + "：开着 " + on + "/300 单带子午线；勾掉 " + off + "/300；设置已恢复成 " + ModSettings.OwnGuns;
            }, 0.3f);
        }


        private static int CountMeridianServiceOrders(int n)
        {
            var names = new List<string>();
            foreach (OwnGunDef g in OwnGuns.All) names.Add(GeneralHelper.GetDisplayNameFromID(g.Id));
            int hit = 0;
            for (int i = 0; i < n; i++)
            {
                GunOrderData o = GunOrderData.CreateServiceOrder(ModItems.GunOrderTier);
                string t = o == null ? null : o.dialogText;
                if (t == null) continue;
                foreach (string nm in names) if (!string.IsNullOrEmpty(nm) && t.Contains(nm)) { hit++; break; }
            }
            return hit;
        }



        private static int GsCount(string id)
        {
            int n = 0;
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                if (it != null && it.identifier == id) n += Math.Max(1, it.unitCount);
            return n;
        }


        private static bool GsOne(string id, string[] mods, int parts, int metal, bool lossless, List<string> notes)
        {
            EmporiumEntry e = EmporiumEntry.Instance;

            foreach (GameItem old in new List<GameItem>(e.backInvinvElement.childItems)) if (old != null) old.Destroy();
            GameItem gun = ModHelper.SpawnItem(id), tool = ModHelper.SpawnItem("screwdriver");
            if (gun == null || tool == null) { notes.Add(id + " 或螺丝刀没生成"); return false; }
            e.TryAddToPlayerInv(gun);
            e.TryAddToPlayerInv(tool);
            var owned = e.GetAllOwnedItems(false, false);
            if (!owned.Contains(gun) || !owned.Contains(tool)) { notes.Add(id + " 店里放不下"); return false; }
            var before = mods.ToDictionary(m => m, GsCount);
            bool fit = true;
            foreach (string m in mods)
            {
                string why;
                if (!GameBridge.DevFitMod(gun, m, out why)) { fit = false; notes.Add(id + " 装不上 " + m + "：" + why); }
            }
            int p0 = GsCount("gun_part"), s0 = GsCount("scrap_metal");
            bool job = ToolDirectory.IsScrewdriverJob(gun) && GeneralHelper.IsItemOwned(gun);
            if (lossless) GunHelper.DisassembleWeaponLossless(gun);
            else if (tool.onThisTargetItemFunc != null) tool.onThisTargetItemFunc(tool, gun);
            int p = GsCount("gun_part") - p0, s = GsCount("scrap_metal") - s0;
            bool gone = !e.GetAllOwnedItems(false, false).Contains(gun);
            bool back = mods.All(m => GsCount(m) == before[m] + 1);
            bool ok = fit && job && gone && back && p == parts && s == metal;
            string d = id + (lossless ? "（无损拆）" : "") + "：零件 +" + p + "（应 " + parts + "），废金属 +" + s + "（应 " + metal + "），枪没了 " + gone
                + (mods.Length > 0 ? "，" + string.Join("、", mods) + " 退回 " + back : "") + (job ? "" : "，螺丝刀不认这把");
            G6Line(d);
            notes.Add(d);
            if (e.GetAllOwnedItems(false, false).Contains(tool)) tool.Destroy();
            return ok;
        }

        private static void AddGunScrapSteps()
        {
            _room = "gunscrap";
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "gs-home", Name = "回店（不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (RunSession.Active) ModHelper.ReturnFromAfterhour(false);
                    return true;
                }
            });
            SkCheck("gs-divvy", "螺丝刀拆装着红点的分赃手枪：红点退回，零件 1、废金属 2", () =>
            {
                var notes = new List<string>();
                bool ok = GsOne(ModItems.DivvyPistol, new[] { "rds" }, 1, 2, false, notes);
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
            }, 0.5f);
            SkCheck("gs-meridian", "子午线三把各拆一次（步枪装着标准弹匣）：每把零件 2、废金属 3", () =>
            {
                var notes = new List<string>();
                bool ok = true;
                foreach (OwnGunDef g in OwnGuns.All)
                    ok &= GsOne(g.Id, g.Id == OwnGuns.Rifle ? new[] { OwnMags.Std } : new string[0], 2, 3, false, notes);
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
            }, 0.5f);
            SkCheck("gs-lossless", "无损拆分赃手枪：废金属比螺丝刀多 1 件", () =>
            {
                var notes = new List<string>();
                bool ok = GsOne(ModItems.DivvyPistol, new string[0], 1, 3, true, notes);
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
            }, 0.5f);
            SkCheck("gs-setting", "勾掉'自制枪械'照样能拆、照样给", () =>
            {
                var notes = new List<string>();
                bool? was = ModSettings.DevSetOwnGuns(false);
                if (was == null) return "不对：设置没登记上";
                bool ok = GsOne(OwnGuns.Rifle, new string[0], 2, 3, false, notes);
                ModSettings.DevSetOwnGuns(was.Value);
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
            }, 0.5f);
            SkCheck("gs-vanilla", "原版的巢火和表里原版那三把拆出照旧", () =>
            {
                var notes = new List<string>();
                bool ok = GsOne("handmade_pistol", new string[0], 1, 1, false, notes);
                var want = new List<string>();
                foreach (var kv in GunHelper.DisassemblyYields)
                {
                    if (kv.Key.StartsWith("nightrun.")) continue;
                    int parts = kv.Value.Where(y => y.Item1 == "gun_part").Sum(y => y.Item2);
                    int metal = kv.Value.Where(y => y.Item1 == "scrap_metal").Sum(y => y.Item2);
                    ok &= GsOne(kv.Key, new string[0], parts, metal, false, notes);
                    want.Add(parts + "+" + metal);
                }
                want.Sort();
                ok &= string.Join(",", want.ToArray()) == "1+2,1+3,1+4";
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray()) + "；原版表里的数 " + string.Join(",", want.ToArray());
            }, 0.5f);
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


        private static void AddG6MagBagStep(string slug, string[] mags)
        {
            _steps.Add(new Step
            {
                Slug = "g6-magbag-" + slug, Name = "背包里三把枪装着弹匣：" + string.Join("、", mags),
                Look = "三把枪装弹匣后的样子：弹匣贴在弹匣井下、不悬空不盖住扳机，往下伸出的那截占了格",
                Pause = 0.8f,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    var notes = new List<string>();
                    bool ok = true;
                    for (int i = 0; i < 3; i++)
                    {
                        GameItem gun = GnSpawn(G6Guns[i], "g6_bag" + i);
                        if (gun == null) return Fail(G6Guns[i] + " 生成失败");
                        string why;
                        ok &= GameBridge.DevFitMod(gun, mags[i], out why);
                        notes.Add(mags[i] + " 占格 " + G6Shape(gun));
                    }
                    GnReread("装着弹匣的三把枪", "g6_bag0", "g6_bag1", "g6_bag2");
                    _g6Note = (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
                    return true;
                },
                Check = () => _g6Note,
            });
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
                Check = () =>
                {

                    UnityEngine.Rect p = GunPanel.DevPanelRect;
                    bool inside = GunPanel.DevOpen && p.yMin >= -0.5f && p.yMax <= 1080.5f;
                    return (inside ? "" : "不对：属性面板出了屏幕或没开；") + _g6Note + "；面板 " + p;
                },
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


        private static void AddG6HandStep(string slug, string id, string[] mods)
        {
            _steps.Add(new Step
            {
                Slug = "g6-hand-" + slug + "-set", Name = "清空，地面放装了配件的 " + id, Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;

                    GameItem pad = GnSpawn("cert4", "g6_pad");
                    GameItem gun = GnSpawn(id, "g6_hand");
                    if (gun == null) return Fail(id + " 生成失败");
                    if (pad != null) pad.Destroy();
                    foreach (string m in mods)
                    {
                        string why;
                        bool ok = GameBridge.DevFitMod(gun, m, out why);
                        G6Line(id + " " + m + (ok ? " 装上" : " 装不上：" + why));
                    }
                    GnReread("装了配件的 " + id, "g6_hand");
                    return true;
                },
            });
            ExpEnter("range-half", "装了配件的枪拿在手里");
            _steps.Add(new Step
            {
                Slug = "g6-hand-" + slug, Name = "战斗里人物手里拿装了配件的 " + id,
                Look = "场上人物手里的枪带着配件（和背包里那把一样多出枪托、枪管、瞄具等），枪身大小和握的位置同裸枪，没压住血条",
                Pause = 0.8f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (GnHoldInBattle(b, "g6_hand") == null) return false;
                    BattleView.DevReset();
                    string look = BattleView.DevPlayerLook;
                    int layers = look.Split('+').Length - 1;
                    int on = GameBridge.DevModsOn(Gn("g6_hand")).Count;
                    _g6Note = (on > 0 && layers > 0 ? "对" : "不对") + "：枪上配件 " + on + " 件，手里的图叠了 " + layers + " 层；" + look;
                    G6Line(_g6Note);
                    _note = id + " 带配件";
                    return true;
                },
                Check = () => _g6Note,
            });
        }


        private static void AddG6MagSteps()
        {
            SkCheck("g6-mag", "五种 7.62 弹匣：哪把枪收、装上几发、说明写几发；原版弹匣不收", () =>
            {
                var notes = new List<string>();
                bool ok = true;
                var all = OwnMags.All.Select(m => m.Id).Concat(new[] { "mag_10mm", "mag_10mm_smg_box" }).ToArray();
                foreach (OwnGunDef g in OwnGuns.All)
                    foreach (string m in all)
                    {
                        if (!GnReset()) return "不对：清不了场";
                        GameItem gun = GnSpawn(g.Id, "g6_mag_gun"), mag = GnSpawn(m, "g6_mag");
                        if (gun == null || mag == null) return "不对：" + g.Id + "、" + m + " 没生成全";
                        OwnMagDef own = OwnMags.Find(m);
                        bool want = Array.IndexOf(g.Mags, m) >= 0, takes = gun.MayHaveValidInventorySlot(mag);
                        WeaponSpec bare = GameBridge.GunSpec(gun, RunSession.Config);
                        ok &= takes == want && bare != null && bare.Magazine == g.Magazine;
                        string d = g.Id + " + " + m + "：收 " + takes + "（应 " + want + "），不装 " + (bare != null ? bare.Magazine.ToString() : "?") + " 发";
                        if (want)
                        {
                            int said = Magazines.ReadText(mag.shortDescription), before = bare.ShotsPerAction, jam = bare.JamPermille;
                            string shape = G6Shape(gun), why;
                            if (!GameBridge.DevFitMod(gun, m, out why)) { ok = false; d += "，装不上：" + why; }
                            else
                            {
                                WeaponSpec w = GameBridge.GunSpec(gun, RunSession.Config);
                                ok &= w.Magazine == own.Rounds && said == own.Rounds;

                                bool taller = m == OwnMags.Ext;
                                ok &= G6Shape(gun).EndsWith(taller ? "×4" : "×3");
                                d += "；装上 " + w.Magazine + " 发（说明写 " + said + "），一次 " + before + " → " + w.ShotsPerAction + " 发，卡壳 " + jam + " → " + w.JamPermille
                                    + "‰，换弹门槛 " + w.ReloadSlowBelow + " / " + w.ReloadFreeFrom + "，占格 " + shape + " → " + G6Shape(gun) + "，名字「" + mag.name + "」";
                            }
                        }
                        G6Line(d);
                        if (want || takes) notes.Add(d);
                    }
                if (!GnReset()) return "不对：清不了场";
                GameItem pistol = GnSpawn("glock_receiver", "g6_mag_gun"), ours = GnSpawn(OwnMags.Std, "g6_mag");
                bool wrong = pistol != null && ours != null && pistol.MayHaveValidInventorySlot(ours);
                ok &= pistol != null && ours != null && !wrong;
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray()) + "；原版哨兵收 7.62 弹匣 " + wrong;
            }, 0.3f);

            SkCheck("g6-preload", "箱子里出的宵禁：开关开着带弹链箱，关着不带", () =>
            {
                if (!GnReset()) return "不对：清不了场";
                var got = new List<string>();
                foreach (bool belt in new[] { true, false })
                {
                    ModItems.DevBelt = belt;
                    int lost;
                    List<GameItem> items = GameBridge.SpawnLootIds(new List<string> { OwnGuns.Mg }, "nightrun.test", out lost);
                    MagInfo m = items.Count == 1 ? GameBridge.MagOf(items[0]) : null;
                    got.Add(items.Count == 1 ? (m != null ? m.Id : "没装") : "没生成");
                    foreach (GameItem it in items) it.Destroy();
                }
                ModItems.DevBelt = null;
                bool ok = got[0] == OwnMags.Belt && got[1] == "没装";
                return (ok ? "对：" : "不对：") + "开 " + got[0] + "，关 " + got[1];
            }, 0.3f);
        }





        private static void AddG6JunkSteps()
        {
            SkCheck("g6-junk", "三把子午线枪不收药片、不收别的枪（弹匣槽开着也一样），照样收消音器", () =>
            {
                var notes = new List<string>();
                bool ok = true;
                foreach (string id in G6Guns)
                {
                    if (!GnReset()) return "不对：清不了场";
                    GameItem gun = GnSpawn(id, "g6_junk");
                    GameItem pill = GnSpawn("caffeine_pill", "g6_pill");
                    GameItem other = GnSpawn("smg", "g6_other");
                    GameItem sil = GnSpawn("silencer", "g6_sil");
                    if (gun == null || pill == null || other == null || sil == null) return "不对：" + id + " 这一轮东西没生成全";
                    bool p = gun.MayHaveValidInventorySlot(pill), g = gun.MayHaveValidInventorySlot(other), s = gun.MayHaveValidInventorySlot(sil);
                    ok &= !p && !g && s;
                    string d = id + "：收药片 " + p + "，收冲锋枪 " + g + "，收消音器 " + s + "，格子 " + StoreShelf.DevInner(gun).Count + " 个";
                    G6Line(d);
                    notes.Add(d);
                }
                return (ok ? "对：" : "不对：") + string.Join("；", notes.ToArray());
            }, 0.3f);

            _steps.Add(new Step
            {
                Slug = "g6-stuck", Name = "裁决的弹匣格里硬塞一把巡夜人（修之前存档里的样子），打开改枪窗口",
                Look = "改枪窗口'弹匣'那一格里看得到塞进去的巡夜人，能看出是哪一格，没有压住别的格子的名牌到认不出",
                Pause = 0.8f,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    GameItem gun = GnSpawn(G6Guns[1], "g6_junk");
                    GameItem eaten = ModHelper.SpawnItem(G6Guns[0]);
                    if (gun == null || eaten == null) return Fail("枪生成失败");
                    List<GameInventory> slots = StoreShelf.DevInner(gun);
                    if (slots.Count != 8) return Fail("裁决的格子不是 8 个：" + slots.Count);
                    slots[2].UncheckedAccept(eaten);
                    _gn["g6_eaten"] = eaten;
                    _g6Note = (eaten.parentInventory == slots[2] ? "对" : "不对") + "：巡夜人在裁决第 3 格里 " + (eaten.parentInventory == slots[2]);
                    G6Line(_g6Note);
                    if (gun.contentWindow != null) { gun.contentWindow.Show(); gun.contentWindow.ToFront(); }
                    _note = "弹匣格里有一把巡夜人";
                    return true;
                },
                Check = () => _g6Note,
            });
            SkCheck("g6-unstuck", "塞进去的巡夜人拿得回地面，拿出来后塞不回去", () =>
            {
                GameItem gun = Gn("g6_junk"), eaten = Gn("g6_eaten");
                if (gun == null || eaten == null) return "不对：上一步没摆好";
                GameInventory slot = eaten.parentInventory;
                bool locked = slot != null && slot.mayInventoryRemoveItemFunc != null && !slot.mayInventoryRemoveItemFunc(eaten, slot);
                bool moved = GameBridge.DevToGround(eaten);
                bool back = gun.MayHaveValidInventorySlot(eaten);
                if (gun.contentWindow != null) gun.contentWindow.Hide();
                bool ok = !locked && moved && eaten.parentInventory != slot && !back;
                return (ok ? "对" : "不对") + "：格子不让拿 " + locked + "，拿到地面 " + moved + "，还能塞回去 " + back;
            }, 0.3f);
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
