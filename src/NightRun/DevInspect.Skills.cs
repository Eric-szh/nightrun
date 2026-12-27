#if !NR_RELEASE

using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;

namespace NightRun
{















    internal static partial class DevInspect
    {
        private static Unit _skGunman;
        private static int _skWatchPenalty = -1;
        private static Pos _skTrapCell = new Pos(-1, -1);
        private static Unit _skRat;
        private static string _skRedDotNote = "";
        private static GameItem _skLight, _skBlade;
        private static string _skRetTip;
        private static Unit _skDazzled;


        private static GameItem SkSpawn(string id, out string via)
        {
            via = "地面";
            GameItem it = GameBridge.DevSpawnFound(id);
            if (it != null) return it;
            it = ModHelper.SpawnItem(id);
            via = "不经地面";
            return it;
        }


        private static void SkCheck(string slug, string name, Func<string> check, float pause = 0f)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = false, Pause = pause,
                Stage = () =>
                {
                    string r = null;
                    ProbeLog.Try("巡检：核对 " + name, () => r = check());
                    if (r == null) return false;
                    _index.AppendLine("（不截图）" + slug + "  " + name);
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 核对：" + slug + " " + r);
                    return true;
                }
            });
        }


        private static bool SkTip(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            if (el == null) return Fail("这件东西不是 GameItemElement");
            if (OverlayHandler.current == null) return Fail("OverlayHandler.current 为空");
            ItemTooltipHandler h = ItemTooltipHandler.current;
            if (h != null) h.Disable();
            UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
            UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
            OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60);
            _prTipItem = it;
            _prTipKeep = true;
            _prTipHidden = 0;
            F21Keep(_token, at, tr, el);
            return true;
        }


        private static string SkTipCheck(GameItem it, params string[] want)
        {
            if (it == null) return "不对：没有物品";
            string t = GameBridge.DevTooltipText(it);
            PixelWindow w = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;
            bool shown = w != null && w.IsVisible();
            var el = it as GameItemElement;
            if (!shown && _prTipItem == it && el != null && OverlayHandler.current != null)
            {
                ItemTooltipHandler h = ItemTooltipHandler.current;
                UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
                ProbeLog.Try("技能：核对前再弹提示框", () => OverlayHandler.current.ShowTooltip(ScreenCenter(el.rectTransform), tr, el.GetTooltip(), 60));
                w = OverlayHandler.current.GetTooltipWindow();
                shown = w != null && w.IsVisible();
                ProbeLog.Line("[技能] 核对时提示框已被收起，再弹一次后 IsVisible=" + shown);
            }
            string problem = TipProblem(t);
            var missing = want.Where(s => !t.Contains(s)).ToList();
            bool ok = shown && problem == null && missing.Count == 0;
            return (ok ? "对" : "不对") + "：提示框" + (shown ? "开着" : "没开") + (problem != null ? "；" + problem : "")
                 + (missing.Count > 0 ? "；缺 '" + string.Join("' '", missing.ToArray()) + "'" : "") + "；夜行段：" + Flat(t);
        }

        private static GameItem _snGun;


        private static void AddSnipeSteps()
        {
            ExpEnter("range-half", "变倍瞄准镜的监视讲解");
            _steps.Add(new Step
            {
                Slug = "snipe-scope-tip", Name = "1-8x变倍瞄准镜的原版提示框", Pause = 1f,
                Look = "'[夜行]'那一段：'监视 2 行动点'，下面两句各两行（8 倍、1 倍），再下面两行灰字；每行不折、字不出框",
                Stage = () =>
                {
                    GameItem scope = GameBridge.DevSpawnFound(GunParts.VariableScopeId);
                    return scope != null ? SkTip(scope) : Fail("变倍瞄准镜生成失败");
                },
                Check = () =>
                {
                    ItemTooltipHandler h = ItemTooltipHandler.current;
                    string t = _prTipItem != null ? GameBridge.DevTooltipText(_prTipItem) : "";
                    string problem = TipProblem(t);
                    bool ok = h != null && t.Contains(Loc.T("nightrun.skill.tip_watch_8x")) && t.Contains(Loc.T("nightrun.skill.tip_watch_1x")) && problem == null;
                    return (ok ? "对" : "不对") + "：" + (problem ?? "") + Flat(t);
                }
            });
            _steps.Add(new Step { Slug = "snipe-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });
            _steps.Add(new Step
            {
                Slug = "snipe-panel", Name = "右手拿装着变倍瞄准镜的冲锋枪，打开改枪窗口", Pause = 0.8f,
                Look = "右边属性面板里变倍瞄准镜那两句：8 倍、1 倍各一段，不出面板、不压别的字",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    string why;
                    _snGun = GameBridge.DevSpawnLoose("smg");
                    if (_snGun == null) return Fail("冲锋枪生成失败");
                    if (!GameBridge.DevFitMod(_snGun, GunParts.VariableScopeId, out why)) return Fail("瞄准镜装不上：" + why);
                    if (!GearWindow.DevPut(1, _snGun, out why)) return Fail("放不进右手：" + why);
                    if (_snGun.contentWindow == null) return Fail("没有改枪窗口");
                    _snGun.contentWindow.Show();
                    _snGun.contentWindow.ToFront();
                    return true;
                },
                Check = () => (GunPanel.DevOpen ? "对" : "不对") + "：属性面板 " + GunPanel.DevPanelRect
            });
            _steps.Add(new Step
            {
                Slug = "snipe-button", Name = "鼠标停在底栏'监视'按钮上",
                Look = "底栏左边的讲解：两种用法各一句、命中和取消那一句，不出底栏、不压按钮",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (_snGun != null && _snGun.contentWindow != null) _snGun.contentWindow.Hide();
                    DuGunsReady(b);
                    DuHostile(b);
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    int row = BattleView.DevSkillMenuRows.Split('｜').ToList().FindIndex(r => r.StartsWith(Loc.T("nightrun.skill.watch")));
                    if (row < 0) return Fail("底栏没有监视按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevHoverSkillRow(row);
                    return true;
                },
                Check = () =>
                {
                    string hint = BattleView.DevSkillHint ?? "";
                    return (hint.Contains("8") && hint.Contains("1") ? "对" : "不对") + "：讲解 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "snipe-pick", Name = "点了'监视'、还没点人",
                Look = "底栏上面的提示行：8 倍、1 倍各怎么点，一行或两行、不出底栏",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return BattleView.DevPickSkill("watch") || Fail("底栏没有监视按钮");
                },
                Check = () =>
                {
                    string hint = BattleView.DevSkillHint ?? "";
                    Battle b = RunSession.Current;
                    bool ok = b != null && hint == Loc.T("nightrun.skill.snipe_pick", b.CostOf(ActionType.Snipe).Stamina, b.CostOf(ActionType.Watch).Stamina);
                    return (ok ? "对" : "不对") + "：提示行 '" + hint + "'";
                }
            });
        }

        private static void AddSkillSteps()
        {



            SkCheck("skills-put", "手电筒、战斗砍刀各放进一个辅助格（GearWindow.DevPut 4、5）", () =>
            {
                RunSession.DevAbandonRoom();
                string via1 = "带着的", via2, why;
                List<GameItem> all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
                _skLight = all != null ? all.FirstOrDefault(x => x != null && x.identifier == Abilities.FlashlightId) : null;
                if (_skLight == null) _skLight = SkSpawn(Abilities.FlashlightId, out via1);
                if (_skLight == null) { _why = "手电筒生成失败"; return null; }
                if (!GearWindow.DevPut(GearWindow.FirstUtilitySlot, _skLight, out why)) { _why = "手电筒放不进辅助格 1：" + why; return null; }
                _skBlade = SkSpawn("combat_machete", out via2);
                if (_skBlade == null) { _why = "战斗砍刀生成失败"; return null; }
                if (!GearWindow.DevPut(GearWindow.FirstUtilitySlot + 1, _skBlade, out why)) { _why = "战斗砍刀放不进辅助格 2：" + why; return null; }
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.UtilityLight && st.UtilityBlade != null && st.UtilityBlade.Id == "combat_machete" && st.UtilityBlade.Counter
                          && GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == _skLight && GearWindow.ItemIn(GearWindow.FirstUtilitySlot + 1) == _skBlade;
                return (ok ? "对" : "不对") + "：手电筒从" + via1 + "、战斗砍刀从" + via2 + "放进辅助格；房间之间的状态 手电 " + (st != null && st.UtilityLight)
                     + "、刀 " + (st != null && st.UtilityBlade != null ? st.UtilityBlade.Id + "（伤害 " + st.UtilityBlade.Damage + "）" : "无") + "（预期 True、combat_machete）";
            });

            SkCheck("skills-reject", "辅助格不收闪光弹、工具箱，收战斗匕首；护甲格不收手电筒", () =>
            {
                List<GameItem> all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
                GameItem g = all != null ? all.FirstOrDefault(x => x != null && x.identifier == "flashbang_grenade") : null;
                GameItem tb = GameBridge.DevSpawnLoose(Abilities.ToolboxId), kn = GameBridge.DevSpawnLoose("combat_knife");
                bool flash = g != null && GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot + 1, g);
                bool box = tb != null && GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot + 1, tb);
                bool knife = kn != null && GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot + 1, kn);
                bool armor = _skLight != null && GearWindow.DevMayAdd(GearWindow.FirstArmorSlot, _skLight);
                if (tb != null) GraphUtils.DestroyIfUnplaced(tb, "nightrun.dev");
                if (kn != null) GraphUtils.DestroyIfUnplaced(kn, "nightrun.dev");
                bool ok = !flash && !box && knife && !armor && tb != null && kn != null;
                return (ok ? "对" : "不对") + "：辅助格收闪光弹 " + (g == null ? "（没带闪光弹，没试）" : flash.ToString()) + "（预期 False）、收工具箱 " + box + "（预期 False）、收战斗匕首 " + knife
                     + "（预期 True）；护甲格收手电筒 " + armor + "（预期 False）";
            });

            SkCheck("skills-tips", "红点瞄准镜、简易红点、战斗匕首、战斗砍刀、手电筒的提示框'[夜行]'一段；工具箱、捕鼠夹没有辅助格词条", () =>
            {
                var bad = new List<string>();
                var lines = new List<string>();
                foreach (string id in new[] { "rds", "rds_makeshift", "combat_knife", "combat_machete", Abilities.FlashlightId, Abilities.ToolboxId, Abilities.RatTrapId })
                {
                    GameItem it = GameBridge.DevSpawnLoose(id);
                    if (it == null) { bad.Add(id + " 生成失败"); continue; }
                    string t = GameBridge.DevTooltipText(it);
                    bool util = Abilities.IsUtility(id);
                    if (id == Abilities.ToolboxId || id == Abilities.RatTrapId)
                    {
                        if (t.Contains("辅助格")) bad.Add(id + " 还写着辅助格的词条");
                    }
                    else
                    {
                        string why = TipProblem(t);
                        if (why != null) bad.Add(id + why);
                        if (util && !t.Contains("置于辅助格")) bad.Add(id + " 没有'置于辅助格'那段");
                        lines.Add(id + "：" + Flat(t));
                    }
                    GraphUtils.DestroyIfUnplaced(it, "nightrun.dev");
                }
                foreach (string l in lines) _index.AppendLine("    " + l);
                return bad.Count == 0 ? "对：五种都有'[夜行]'一段、每行不超过 22 个字，手电和两种刀有'置于辅助格'那段；工具箱、捕鼠夹没有辅助格词条" : "不对：" + string.Join("；", bad.ToArray());
            });
            _steps.Add(new Step
            {
                Slug = "skills-gear", Name = "路线图上，装备窗口两列三行：左手、右手 / 护甲、护甲 / 辅助（手电筒）、辅助（战斗砍刀）",
                Look = "左侧装备窗口两列三行，最下一行两个格子标签都是'辅助'、放着手电筒和战斗砍刀；不压地面窗口、不压底栏、不出屏",
                Pause = 1.5f,
                Stage = () => true,
                Check = () =>
                {
                    int w, openW;
                    bool overlap, three;
                    string info = GearWindow.DevWindowInfo(out w, out openW, out overlap);
                    string util = GearWindow.DevUtilityInfo(out three);
                    Rules.Loadout st = RunSession.DevState;
                    bool state = st != null && st.UtilityLight && st.UtilityBlade != null && st.UtilityBlade.Id == "combat_machete";
                    bool ok = three && !overlap && state && util.Contains("标签 '辅助'，放着 flashlight") && util.Contains("标签 '辅助'，放着 combat_machete");
                    return (ok ? "对" : "不对") + "：" + util + "；状态 手电 " + (st != null && st.UtilityLight) + "、刀 " + (st != null && st.UtilityBlade != null ? st.UtilityBlade.Id : "无")
                         + "；装备窗口 " + info + (overlap ? "，压住了地面窗口" : "，没压住地面窗口");
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-light-tip", Name = "手电筒的原版提示框（辅助格里那一件）",
                Look = "提示框末尾'[夜行] 照明''强行穿过塌方时受伤几率减半'照旧，下面'照明时他人察觉距离 +2'、灰字'持于手中或置于辅助格即为照明'，'置于辅助格时可晃眼（1 行动点，体力 1）'，灰字'2 格内看着你的人下次行动命中 -30''晃眼期间你对其命中 +20''可反复使用；同一人不能连续两回合'；字不出框",
                Stage = () => _skLight != null ? SkTip(_skLight) : Fail("没有手电筒"),
                Check = () => SkTipCheck(_skLight, "[夜行] 照明", "置于辅助格时可晃眼", "可反复使用")
            });
            _steps.Add(new Step { Slug = "skills-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });


            ExpEnter("den-core-1", "监视、敌人投掷闪光弹");
            _steps.Add(new Step
            {
                Slug = "skills-reddot-tip", Name = "右手换成装着红点瞄准镜的枪，弹它的原版提示框",
                Look = "枪的提示框开着、有'[夜行]'那一段；枪械属性面板的明细里有'红点瞄准镜 = 可监视（2 行动点）'；左下装备窗口右手格是那把枪",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    string why;
                    _skRedDotNote = "";
                    if (!RunSession.DevHoldRedDotGun(out why))
                    {

                        string w2;
                        if (!RunSession.DevHoldGun(false, out w2)) return Fail("红点枪拿不到：" + why + "；普通 .22 也拿不到：" + w2);
                        int h = GunHand(b);
                        if (h < 0) return Fail("手上没有枪");
                        b.Player.Hands[h].Weapon.RedDot = true;
                        _skRedDotNote = "（绕过：" + why + "；直接设了右手那把的 RedDot，提示框里不会有红点那一行）";
                        _index.AppendLine("    注意：红点瞄准镜装不上任何一把原版枪，监视用的是直接设 RedDot 的普通巢火" + _skRedDotNote);
                    }
                    b.Player.AP = b.Cfg.ActionPoints;
                    GameItem it = GearWindow.ItemIn(1);
                    if (it == null) return Fail("右手格是空的：" + RunSession.DevHoldNote);
                    return SkTip(it);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    int h = b != null ? b.WatchHandFor() : -1;

                    GameItem gun = GearWindow.ItemIn(1);
                    GunPanel.Info info = _skRedDotNote == "" && gun != null ? GunPanel.Build(gun, null) : null;
                    bool line = info != null && h >= 0 && info.Details.Contains(Loc.T("nightrun.skill.tip_gun_reddot", Battle.WatchApFor(RunSession.Config, b.Player.Hands[h].Weapon)));
                    string tip = _skRedDotNote == "" ? SkTipCheck(gun, "[夜行]") + "；属性面板明细里有红点那一行 " + line : "（绕过，不核对提示框）" + _skRedDotNote;
                    bool ok = h >= 0 && (_skRedDotNote != "" || (tip.StartsWith("对") && line));
                    return (ok ? "对" : "不对") + "：监视用的手 " + h + "；" + RunSession.DevHoldNote + "；" + tip;
                }
            });
            _steps.Add(new Step { Slug = "skills-tip-off2", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });
            _steps.Add(new Step
            {
                Slug = "skills-watch-bar", Name = "拿枪的小偷带一颗闪光弹、翻脸；底栏右边锈橙框里有几个装备技能按钮，鼠标停在第一个（监视）上（整屏）",
                Look = "底栏一行：左边是监视的讲解（命中 -10、受到伤害等取消，最多两行、不出底栏）；中间八个青色常驻按钮（移动、攻击、瞄准、调息、撤销、预告、结束回合、离开）；"
                     + "右边一圈锈橙框里三四个只有图标的按钮（监视、还击、晃眼……），图标锈橙、框锈橙；没有'技能'闪电按钮、没有弹出的竖排菜单；地图比原来往下长了一截（原来地图下面单独一行提示）；"
                     + "两只手在右栏四根条下面，不在底栏",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!SkGunmanFacing(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    string tip = BattleView.DevHoverSkillRow(0);
                    _note = "按钮：" + BattleView.DevSkillMenuRows + "；" + BattleView.DevBarLayout;
                    return tip != null || Fail("锈橙框里没有按钮：" + BattleView.DevSkillMenuRows);
                },
                Check = () =>
                {
                    string rows = BattleView.DevSkillMenuRows, hint = BattleView.DevSkillHint ?? "";
                    Battle b = RunSession.Current;

                    bool ok = rows.StartsWith("监视（" + (b != null ? b.CostOf(ActionType.Watch).Ap : 2) + " 行动点，体力 " + (b != null ? b.Cfg.WatchStamina : 2) + "） 亮") && hint.StartsWith("监视（")
                              && !rows.Contains("调息") && rows.Split('｜').Length >= 3;
                    return (ok ? "对" : "不对") + "：锈橙框按钮 '" + rows + "'；讲解 '" + hint + "'；" + BattleView.DevBarLayout;
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-watch-on", Name = "点锈橙框里的'监视'按钮：上监视；他看见了，意图改成投掷；指着他",
                Look = "监视按钮画成按下的样子（亮锈橙底、深色图标）；你头顶一个黄色准星圈图标（监视）；右栏小块有青色'监视'；他头顶是手雷图标（投掷），你脚下一圈 3×3 红格；他的说明框里有'携带：闪光弹'和'投掷闪光弹：落点 3×3 内的人被震晕（你 1 回合无法行动）'；记录'进入监视。'",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _skGunman == null) return Fail("没有拿枪的小偷");
                    if (!BattleView.DevPickSkill("watch")) return Fail("底栏没有监视按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevSettle();
                    BattleView.DevHover(_skGunman.Pos.X, _skGunman.Pos.Y);
                    return b.Player.Watching || Fail("没上监视：" + BattleView.DevSkillHint);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _skGunman == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames, head = BattleView.DevHeadNames(b.Player), info = BattleView.DevHoverInfo;
                    bool throwIntent = _skGunman.Intent.Kind == IntentKind.Throw && _skGunman.Intent.Dest == b.Player.Pos;
                    int cells = b.IntentCells(_skGunman).Count;

                    string plain = System.Text.RegularExpressions.Regex.Replace(info ?? "", "<[^>]*>", "");
                    bool logged = BattleView.DevLogHas("进入监视。");
                    bool pressed = BattleView.DevSkillMenuRows.Split('｜').Any(r => r.StartsWith("监视") && r.EndsWith("亮 按下"));
                    bool ok = b.Player.Watching && throwIntent && chips.Contains("监视") && head.Contains("监视")
                              && plain.Contains("\n闪光弹") && plain.Contains("投掷闪光弹") && logged && cells >= 4 && pressed;
                    return (ok ? "对" : "不对") + "：监视 " + b.Player.Watching + "；按钮 '" + BattleView.DevSkillMenuRows + "'；" + Nm(_skGunman) + " 意图 " + _skGunman.Intent.Kind + "（落点 " + _skGunman.Intent.Dest + "，你在 " + b.Player.Pos + "，红格 " + cells + " 格）"
                         + "；小块 '" + chips + "'；你头顶 '" + head + "'；记录有'进入监视。' " + logged + "；说明框：" + Flat(plain);
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-watch-fire", Name = "结束回合：他行动前监视打响（这一枪临时必不中），他扔出闪光弹，你被震晕",
                Look = "先是你朝他开一枪（飘'监视'、子弹、'未命中'），再是他朝你探身、你那一格飘'闪光弹'，你头上飘'震晕'；记录依次有'监视：向小偷N射击。''小偷N投掷闪光弹。''你被闪光弹震晕，下回合无法行动。''被闪光弹震晕……'不会有（监视已用掉）",
                Frames = 50, IntervalMs = 70, LogTail = 10,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _skGunman == null || !b.Player.Watching) return Fail("没在监视");
                    _skWatchPenalty = b.Cfg.WatchHitPenalty;
                    b.Cfg.WatchHitPenalty = 200;
                    b.Player.Hp = b.Player.MaxHp;
                    BattleView.DevReset();
                    return true;
                },
                Act = () => BattleView.DevDo(BattleAction.EndTurn()),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool reacted = b.Events.Any(e => e.Type == EventType.Reacted && e.TargetId == _skGunman.Id);
                    bool thrown = b.Events.Any(e => e.Type == EventType.EnemyThrown && e.UnitId == _skGunman.Id && e.Amount == (int)ItemKind.Flashbang);
                    bool flashed = b.Events.Any(e => e.Type == EventType.Flashed && e.UnitId == b.Player.Id);
                    bool ok = reacted && thrown && flashed && BattleView.DevLogHas("监视：向") && BattleView.DevLogHas("投掷闪光弹。") && BattleView.DevLogHas("你被闪光弹震晕");
                    return (ok ? "对" : "不对") + "：监视打响 " + reacted + "，他扔出闪光弹 " + thrown + "，你被震晕 " + flashed + "；你眩晕回合 " + b.Player.StunTurns + "，行动点 " + b.Player.AP
                         + "；他身上 " + (_skGunman.Grenade >= 0 ? ItemKinds.Name((ItemKind)_skGunman.Grenade) : "空");
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-restore", Name = "改回监视的命中扣减（不截图；连拍之后多等几秒）", Shot = false, Pause = 2.5f,
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b != null && _skWatchPenalty >= 0) b.Cfg.WatchHitPenalty = _skWatchPenalty;
                    _skWatchPenalty = -1;
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-stunned", Name = "同一画面：你被敌人的闪光弹震晕之后",
                Look = "你头顶有黄色眩晕星（和已瞄准一排）；右栏小块有红色'眩晕'；记录里'你被闪光弹震晕，下回合无法行动。'；行动点条是空的或这一回合跳过",
                LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames, head = BattleView.DevHeadNames(b.Player);

                    bool ok = BattleView.DevLogHas("你被闪光弹震晕") && b.Player.StunnedRound == b.Round && b.Player.AP == 0 && chips.Contains("眩晕") && head.Contains("眩晕");
                    return (ok ? "对" : "不对") + "：眩晕回合 " + b.Player.StunTurns + "，行动点 " + b.Player.AP + "；小块 '" + chips + "'；你头顶 '" + head + "'";
                }
            });


            ExpEnter("den-clear-1", "辅助格的砍刀还击、手电晃眼");
            _steps.Add(new Step
            {
                Slug = "skills-retaliate", Name = "右手拿着装红点的枪、辅助格里放着战斗砍刀，贴着拿铅管的小偷，点锈橙框里的'还击'按钮",
                Look = "还击按钮画成按下的样子；你头顶一个黄色匕首图标（还击）；右栏小块有青色'还击'；记录'准备还击。'",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (b.Player.UtilityBlade == null) return Fail("这间房里辅助格没有刀（Loadout.UtilityBlade 没带进来）");
                    if (!ArBeside(b)) return false;
                    foreach (Unit u in b.Units) if (!u.IsAlly) u.Grenade = -1;
                    if (b.CounterHandFor() != Abilities.SlotHand) return Fail("手上有能还击的刀（预期只有辅助格里有）：还击用的手 " + b.CounterHandFor());
                    BattleView.DevRedraw();
                    int row = BattleView.DevSkillMenuRows.Split('｜').ToList().FindIndex(r => r.StartsWith("还击"));
                    _skRetTip = row >= 0 ? BattleView.DevHoverSkillRow(row) : null;
                    if (!BattleView.DevPickSkill("retaliate")) return Fail("底栏没有还击按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevSettle();
                    _note = "讲解：" + _skRetTip;
                    return b.Player.Retaliating || Fail("没上还击：" + BattleView.DevSkillHint);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames, head = BattleView.DevHeadNames(b.Player);
                    bool ok = b.Player.Retaliating && b.Player.CounterHand == Abilities.SlotHand && chips.Contains("还击") && head.Contains("还击") && BattleView.DevLogHas("准备还击。")
                              && (_skRetTip ?? "").Contains("用辅助格中的战斗砍刀");
                    return (ok ? "对" : "不对") + "：还击 " + b.Player.Retaliating + "（手 " + b.Player.CounterHand + "，预期 " + Abilities.SlotHand + "）；小块 '" + chips + "'；你头顶 '" + head + "'；讲解 '" + _skRetTip + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-countered", Name = "结束回合：他近战你，你用辅助格里的战斗砍刀回砍",
                Look = "记录里有'用辅助格中的战斗砍刀还击小偷N。'，后面跟着近战击中或未命中那一句；你头顶的还击图标没了",
                LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !b.Player.Retaliating) return Fail("没在还击");
                    b.Player.Hp = b.Player.MaxHp;

                    foreach (Unit u in b.Units.ToList())
                        if (!u.IsAlly && !u.Down && !u.Pest && u.Mood == Mood.Hostile && b.Grid.Adjacent(u.Pos, b.Player.Pos)) ForceCard(b, u, CardKind.Pursue);
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool slot = b.Events.Any(e => e.Type == EventType.Countered && e.Amount == Abilities.SlotHand);
                    bool ok = slot && BattleView.DevLogHas("用辅助格中的战斗砍刀还击");
                    return (ok ? "对" : "不对") + "：用格子里的刀还击 " + slot + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(6).ToArray());
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-dazzle-pick", Name = "点锈橙框里的'晃眼'按钮，选人：点一下两格以内一个翻了脸的小偷（选上、还没晃）",
                Look = "能晃的人站的格子涂淡青，选上的那一个蓝色；底栏左边的讲解'晃小偷N的眼：其下一次行动命中 -30，你对其命中 +20。再次点击或按 Enter 键确认。右键取消。'（两行以内、不出底栏）；晃眼按钮画成按下的样子",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!b.Player.UtilityLight) return Fail("这间房里辅助格没有手电（Loadout.UtilityLight 没带进来）");
                    if (!SkDazzleSetup(b)) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevPickSkill("dazzle")) return Fail("底栏没有晃眼按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_skDazzled.Pos.X, _skDazzled.Pos.Y, false);
                    _note = "能晃：" + BattleView.DevTrapCells;
                    return true;
                },
                Check = () =>
                {
                    string cells = BattleView.DevTrapCells, hint = BattleView.DevSkillHint ?? "";
                    bool pressed = BattleView.DevSkillMenuRows.Split('｜').Any(r => r.StartsWith("晃眼") && r.EndsWith("按下"));
                    bool ok = _skDazzled != null && cells.Contains("(" + _skDazzled.Pos.X + "," + _skDazzled.Pos.Y + ")*") && hint.StartsWith("晃") && hint.Contains("再次点击") && pressed;
                    return (ok ? "对" : "不对") + "：能晃的人站的格子 '" + cells + "'（* 是选上的，预期 " + (_skDazzled != null ? _skDazzled.Pos.ToString() : "?") + "）；提示行 '" + hint + "'；按钮 '" + BattleView.DevSkillMenuRows + "'；" + BattleView.DevBarLayout;
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-dazzle-done", Name = "再点他一下：晃了他的眼；再选定他、指着他",
                Look = "他头顶多一个黄色光芒图标（晃眼）；他的说明框里'被晃眼：下次行动命中 -30'，他打你那一行的灰字里有'晃眼 -30'；你选定他的命中牌子下面那一行有'晃眼 +20'；记录'用手电筒晃了小偷N的眼……'；他身上飘'晃眼'",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _skDazzled == null) return Fail("没有要晃的人");
                    BattleView.DevClick(_skDazzled.Pos.X, _skDazzled.Pos.Y, false);
                    BattleView.DevSettle();
                    if (!DazzledState.Now(_skDazzled)) return Fail("没晃成：" + BattleView.DevSkillHint);
                    b.Player.AP = b.Cfg.ActionPoints;
                    GunHand(b);
                    BattleView.DevRedraw();
                    BattleView.DevClick(_skDazzled.Pos.X, _skDazzled.Pos.Y, false);
                    BattleView.DevHover(_skDazzled.Pos.X, _skDazzled.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _skDazzled == null) return "不对：房间没了";
                    string head = BattleView.DevHeadNames(_skDazzled), badge = BattleView.DevBadgeText ?? "";
                    string info = System.Text.RegularExpressions.Regex.Replace(BattleView.DevHoverInfo ?? "", "<[^>]*>", "");
                    bool ok = DazzledState.Now(_skDazzled) && head.Contains("晃眼") && info.Contains("被晃眼：下次行动命中 -" + b.Cfg.DazzleHitPenalty)

                              && (!TipStrikes(info) || info.Contains("他被晃眼 -" + b.Cfg.DazzleHitPenalty)) && badge.Contains("晃眼 +" + b.Cfg.DazzleYourHitBonus) && BattleView.DevLogHas("用手电筒晃了");
                    return (ok ? "对" : "不对") + "：" + Nm(_skDazzled) + " 晃着 " + DazzledState.Now(_skDazzled) + "；头顶 '" + head + "'；命中牌子 '" + badge + "'；说明框：" + Flat(info);
                }
            });
            SkCheck("skills-dazzle-worn", "结束回合：他行动完，晃眼过去了（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null || _skDazzled == null) { _why = "没有晃着的人"; return null; }
                b.Player.Hp = b.Player.MaxHp;
                int from = b.Events.Count;
                BattleView.DevReset();
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                bool worn = b.Events.Skip(from).Any(e => e.Type == EventType.DazzleWorn && e.UnitId == _skDazzled.Id);
                bool ok = (worn && !DazzledState.Now(_skDazzled) && BattleView.DevLogHas("视线恢复了")) || _skDazzled.Down;
                return (ok ? "对" : "不对") + "：晃眼过去 " + worn + "，他还晃着 " + DazzledState.Now(_skDazzled) + (_skDazzled.Down ? "（他已倒下）" : "") + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(6).ToArray());
            });

            AddBarLayoutSteps();
            AddChargeSteps();


            if (Abilities.IsUtility(Abilities.RatTrapId)) AddTrapSteps();
        }





        private static void AddBarLayoutSteps()
        {
            int ap22 = AmmoKeys.Key(22, AmmoKind.Piercing), std22 = AmmoKeys.Key(22, AmmoKind.Standard);
            _steps.Add(new Step
            {
                Slug = "bar-hand-left", Name = "右手巢火（.22，身上有普通弹和穿甲弹），点右栏的'左手'换成用左手（整屏）",
                Look = "右栏四根条下面上下两块：上面'左手'那一块亮（青底深字），左边'左手'、右边两行字；下面'右手'那块是平常的深底青字，右边两行'“巢火”紧凑型手枪 / 弹匣 N/6　普通弹　备弹 N'，"
                     + "右侧上下两个小按钮（换弹、换子弹）贴着块的右边、不压字；状态小块在两只手下面，'记录'标题和记录再往下，记录从底往上排；底栏锈橙框里的按钮跟着左手变（只剩辅助格给的）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    int gh = GunHand(b);
                    if (gh != 1) return Fail("巢火不在右手（在 " + gh + "）");

                    HeldItem inHand = b.Player.Hands[gh];
                    if (inHand != null && inHand.Loaded >= inHand.Cap) inHand.Loaded = inHand.Cap - 1;
                    string made = EnsureAmmo(b.Player.Ammo, std22, 2) + EnsureAmmo(b.Player.Ammo, ap22, 2);
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevSelectHand(0);
                    BattleView.DevRedraw();
                    _note = (made != "" ? "内存里补了备弹：" + made + "；" : "") + "按钮：" + BattleView.DevSkillMenuRows;
                    return true;
                },
                Check = () =>
                {
                    string l = BattleView.DevHandText(0), r = BattleView.DevHandText(1), btn = BattleView.DevHandButtons(1);
                    bool ok = l.StartsWith("左手　") && r.StartsWith("右手　") && r.Contains("弹匣") && btn.StartsWith("换弹 亮") && btn.Contains("换子弹 亮") && BattleView.DevHandButtons(0) == "无";
                    return (ok ? "对" : "不对") + "：左手 '" + l + "'；右手 '" + r + "'；右手小按钮 '" + btn + "'；左手小按钮 '" + BattleView.DevHandButtons(0) + "'；" + BattleView.DevSideHandsLayout;
                }
            });
            _steps.Add(new Step
            {
                Slug = "bar-hand-right", Name = "点右栏的'右手'换回用右手（整屏）",
                Look = "右栏下面'右手'那一块亮（青底深字），换弹、换子弹两个小按钮照旧在它右边；上面'左手'那块是平常的样子；底栏锈橙框里的按钮按右手现在拿的东西排",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevSelectHand(1);
                    BattleView.DevRedraw();
                    _note = "按钮：" + BattleView.DevSkillMenuRows;
                    return true;
                },
                Check = () =>
                {
                    string r = BattleView.DevHandText(1);
                    bool ok = BattleView.DevSelectHand(1) == 1 && r.StartsWith("右手　");
                    return (ok ? "对" : "不对") + "：右手 '" + r + "'；锈橙框 '" + BattleView.DevSkillMenuRows + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "bar-ammo-menu", Name = "点右手旁边的换子弹小按钮：弹出换子弹菜单（整屏）",
                Look = "菜单在右栏里、两只手下面，右边和右栏对齐，整块看得见、不出屏幕：标题'换子弹 · N 行动点'，'普通弹 ×N''穿甲弹 ×N'（非致命弹有的话也列），最后'取消'；盖在状态小块、记录上面；换子弹小按钮画成按下",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevToggleAmmoMenu(1);
                    _note = "菜单：" + BattleView.DevAmmoMenuRows;
                    return BattleView.DevAmmoMenuRows != "" || Fail("换子弹菜单没开（提示'" + BattleView.DevHint + "'）");
                },
                Check = () =>
                {
                    string rows = BattleView.DevAmmoMenuRows, btn = BattleView.DevHandButtons(1), where = BattleView.DevAmmoMenuRect;
                    bool ok = rows.Contains("穿甲弹") && btn.Contains("开着") && where.StartsWith("在右栏里");
                    return (ok ? "对" : "不对") + "：菜单 '" + rows + "'；小按钮 '" + btn + "'；" + where;
                }
            });
            _steps.Add(new Step { Slug = "bar-ammo-close", Name = "收起换子弹菜单（不截图）", Shot = false, Stage = () => { BattleView.DevReset(); return true; } });
            _steps.Add(new Step
            {
                Slug = "bar-no-skills", Name = "一个装备技能都没有：只在这一趟内存里把左手放空、右手那把枪的红点去掉、辅助格的手电和刀拿掉、记一层护甲让冲刺不出来（装备窗口里的格子不动）（整屏）",
                Look = "底栏右边没有锈橙框、没有装备技能按钮，八个常驻按钮位置不变（右边空着一段）；左边讲解照旧；右栏左手写'空 / 空手近战　伤害 N'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Hands[0] = null;
                    int gh = GunHand(b);
                    if (gh >= 0) b.Player.Hands[gh].Weapon.RedDot = false;
                    b.Player.UtilityLight = false;
                    b.Player.UtilityBlade = null;
                    b.Player.UtilityCrowbar = false;

                    b.Player.ArmorWeight = ArmorWeight.Heavy;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(1);
                    BattleView.DevRedraw();
                    _note = "按钮：" + BattleView.DevSkillMenuRows + "；" + BattleView.DevBarLayout;
                    return true;
                },
                Check = () =>
                {
                    string rows = BattleView.DevSkillMenuRows;
                    bool ok = rows == "（无）" && BattleView.DevBarLayout.StartsWith("框 无") && BattleView.DevBreatheUsable;
                    return (ok ? "对" : "不对") + "：锈橙框 '" + rows + "'；调息按钮亮 " + BattleView.DevBreatheUsable + "；" + BattleView.DevBarLayout;
                }
            });
            _steps.Add(new Step
            {
                Slug = "bar-route-left", Name = "房间之间：丢下房间，回到路线图（整屏）",
                Look = "路线图左栏右手那两行（'“巢火”紧凑型手枪'、'弹匣 …　普通弹　备弹 N　伤害 N'）右边有换弹、换子弹两个小按钮（2026-11-21 去掉，2026-11-23 恢复），字让开这一条、一行放下",
                Stage = () =>
                {
                    if (RunSession.DevState == null) return Fail("还没出门");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "route";
                    if (!RunSession.DevStage("route", 0)) return Fail("摆不出路线图");
                    RunSession.DevShowRoute();
                    return true;
                },
                Check = () =>
                {
                    string line = RunSession.DevHandLine(1);
                    return (line.Contains("弹匣") || line.StartsWith("卡壳") ? "对" : "不对") + "：左栏右手 '" + line + "'（有没有按钮看截图）";
                }
            });
        }

        private static Unit _skChargeT;
        private static int _skChargeAp;
        private static Pos _skChargeFrom;
        private static string _skChargeTip;





        private static bool SkChargeSetup(Battle b, bool unaware = false)
        {
            b.Player.AP = b.Cfg.ActionPoints;
            b.Player.Stamina = b.Cfg.StaminaMax;
            b.Player.ChargeUsed = false;
            foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down && !x.Pest).ToList())
            {
                if (unaware) { u.Mood = Mood.Unaware; u.Attitude = Attitude.Hostile; }
                else u.Mood = Mood.Hostile;
                PlanSure(b, u);
                foreach (int d in new[] { 4, 5 })
                    foreach (Pos dir in new[] { new Pos(-1, 0), new Pos(1, 0), new Pos(0, -1), new Pos(0, 1) })
                    {
                        Pos p = new Pos(u.Pos.X + dir.X * d, u.Pos.Y + dir.Y * d);
                        if (!b.Grid.InBounds(p) || p.Y < 2) continue;
                        if (p != b.Player.Pos && !Free(b, p)) continue;
                        bool clear = true;
                        for (int s = 1; s < d; s++)
                        {
                            Pos m = new Pos(u.Pos.X + dir.X * s, u.Pos.Y + dir.Y * s);
                            if (!Free(b, m) || b.Grid.Get(m) != Terrain.Floor) clear = false;
                        }
                        if (!clear || b.Grid.Get(p) != Terrain.Floor) continue;
                        if (b.Player.Pos != p) Teleport(b, p);
                        BattleView.DevRedraw();
                        if (BattleView.DevChargeUsable) { _skChargeT = u; return true; }
                    }
            }
            return Fail("找不到小偷 4–5 格外的直线站位（中间空着、按钮亮）");
        }

        private static Pos _skCellPick;
        private static ChargePreview _skCellPv;
        private static string _skCellBadge, _skCellHint;
        private static int _skCellEv;





        private static bool SkFarLanding(Battle b, int hand, Unit t, out Pos cell)
        {
            cell = default(Pos);
            int best = -1, n = 0;
            foreach (BattleAction a in b.ChargeActions(hand, t))
            {
                Pos c = a.Cell;
                n++;
                int d = b.Grid.Distance(b.Player.Pos, c);
                if (d > best) { best = d; cell = c; }
            }
            return n >= 2;
        }






        private static void AddChargeCellSteps()
        {

            Func<int, string> stage = mode =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return "房间没准备好";
                b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                if (b.Player.Hands[1] != null && b.Player.Hands[1].Weapon != null) b.Player.Hands[1].Weapon.TwoHanded = false;
                BattleView.DevReset();
                BattleView.DevSelectHand(0);
                if (!SkChargeSetup(b, mode != 1)) return "找不到站位：" + _why + "；你 " + b.Player.Pos + " 行动点 " + b.Player.AP + "；房里："
                    + string.Join("，", b.Units.Where(x => !x.IsAlly).Select(x => Nm(x) + " " + x.Pos + (x.Down ? " 倒" : "") + (x.Pest ? " 鼠" : "") + " " + x.Mood).ToArray());
                BattleView.DevReset();
                BattleView.DevSelectHand(0);
                Unit t = _skChargeT;
                if (!SkFarLanding(b, 0, t, out _skCellPick)) return Nm(t) + " 身旁只有一格冲得到";
                if (mode != 1)
                {

                    t.Facing = DirUtil.Toward(b.Player.Pos, t.Pos, t.Facing);
                    t.HasNextFacing = false;
                    foreach (BattleAction ca in b.ChargeActions(0, t))
                        if (b.PreviewCharge(ca).Odds.Sneak) { _skCellPick = ca.Cell; break; }
                }
                if (mode == 0)
                {
                    if (!BattleView.DevPickSkill("charge")) return "底栏没有冲锋按钮";
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                }
                else if (mode == 1) BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                else
                {
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    if (!BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_attack"))) return "菜单里没有'攻击'：" + BattleView.DevMenuLabels();
                }
                _skCellHint = BattleView.DevSkillHint ?? BattleView.DevHintLine;
                _skCellPv = b.PreviewCharge(BattleAction.Charge(0, t.Id, _skCellPick));
                BattleView.DevHover(_skCellPick.X, _skCellPick.Y);
                _skCellBadge = BattleView.DevBadgeText ?? "";
                _skChargeAp = b.Player.AP;
                _skChargeFrom = b.Player.Pos;
                _skCellEv = b.Events.Count;
                BattleView.DevClick(_skCellPick.X, _skCellPick.Y, false);
                BattleView.DevSettle();
                return null;
            };
            Func<string, string> check = way =>
            {
                Battle b = Cur();
                if (b == null || _skChargeT == null) return "不对：房间没了";
                bool sneakEv = b.Events.Skip(_skCellEv).Any(e => e.Type == EventType.SneakAttack && e.TargetId == _skChargeT.Id);
                bool struck = b.Events.Skip(_skCellEv).Any(e => (e.Type == EventType.MeleeHit || e.Type == EventType.MeleeMiss) && e.TargetId == _skChargeT.Id);
                string spotted = _skCellPv.Spotted == null ? "" : string.Join("、", _skCellPv.Spotted.Select(id => Nm(b.Find(id))).ToArray());
                bool ok = b.Player.Pos == _skCellPick && b.Player.AP == _skChargeAp - b.Cfg.CostCharge && struck && _skCellPv.Ok
                          && sneakEv == _skCellPv.Odds.Sneak && _skCellBadge.Contains(Loc.T("nightrun.battle.badge_charge_cell", b.Cfg.CostCharge, b.CostOf(ActionType.Charge).Stamina));
                return (ok ? "对" : "不对") + "：" + way + "；挑的落脚格 " + _skCellPick + "，站到 " + b.Player.Pos + "（从 " + _skChargeFrom + "，他在 " + _skChargeT.Pos + "）；行动点 " + _skChargeAp + " → " + b.Player.AP
                     + "；打了他 " + struck + "；预览偷袭 " + _skCellPv.Odds.Sneak + "、真偷袭 " + sneakEv + "；预览会被发现 '" + spotted + "'；指着那一格时牌子 '" + _skCellBadge + "'；选中后提示行 '" + _skCellHint + "'"
                     + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
            };

            ExpEnter("den-clear-1", "冲锋选格：按钮");
            SkCheck("charge-cell-button", "看板 097：冲锋按钮选上小偷（还没发现你），指着他身旁离你最远的一格、点它：冲到的就是那一格（不截图）", () =>
            {
                string bad = stage(0);
                if (bad != null) { _why = bad; return null; }
                return check("冲锋按钮");
            });
            ExpEnter("den-clear-1", "冲锋选格：左键点他");
            SkCheck("charge-cell-click", "看板 097：左键点一个翻了脸、够不着的小偷选中他，再点他身旁离你最远的一格：冲到的就是那一格（不截图）", () =>
            {
                string bad = stage(1);
                if (bad != null) { _why = bad; return null; }
                return check("左键点他");
            });
            ExpEnter("den-clear-1", "冲锋选格：菜单");
            SkCheck("charge-cell-menu", "看板 097：点一个还没发现你的小偷，菜单里选'攻击'，再点他身旁离你最远的一格：冲到的就是那一格（不截图）", () =>
            {
                string bad = stage(2);
                if (bad != null) { _why = bad; return null; }
                return check("菜单'攻击'");
            });
            ExpEnter("den-clear-1", "冲锋选格：截图");
            _steps.Add(new Step
            {
                Slug = "charge-cell-look", Name = "看板 097：冲锋按钮选上一个还没发现你的小偷，鼠标指着他身旁离你最远的一格（整屏）",
                Look = "小偷周围冲得到的格子（含斜角）各一圈细青框；鼠标指着的那一格是粗青框，你到它一条青线；小偷头顶牌子'冲锋 N%'，第二行'伤害 N　点击冲锋至此格（2 行动点，体力 2）'，偷袭时多一行'偷袭：伤害 ×2'，会被看见时一行红字'将被发现：谁'；牌子不压住粗框那一格",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                    if (b.Player.Hands[1] != null && b.Player.Hands[1].Weapon != null) b.Player.Hands[1].Weapon.TwoHanded = false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    if (!SkChargeSetup(b, true)) return false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    if (!SkFarLanding(b, 0, _skChargeT, out _skCellPick)) return Fail(Nm(_skChargeT) + " 身旁只有一格冲得到");
                    if (!BattleView.DevPickSkill("charge")) return Fail("底栏没有冲锋按钮");
                    BattleView.DevClick(_skChargeT.Pos.X, _skChargeT.Pos.Y, false);
                    BattleView.DevHover(_skCellPick.X, _skCellPick.Y);
                    _note = "你 " + b.Player.Pos + "，小偷 " + Nm(_skChargeT) + " " + _skChargeT.Pos + "，指着 " + _skCellPick;
                    return true;
                },
                Check = () =>
                {
                    string badge = BattleView.DevBadgeText ?? "";
                    Battle b = Cur();
                    bool ok = b != null && BattleView.DevChargeMode && badge.Contains(Loc.T("nightrun.battle.badge_charge_cell", b.Cfg.CostCharge, b.CostOf(ActionType.Charge).Stamina)) && !BattleView.DevBadgeCoversKeep && BattleView.DevBadgeCoversMore == 0;
                    return (ok ? "对" : "不对") + "：选人中 " + BattleView.DevChargeMode + "；牌子 '" + badge + "'；牌子盖住指着的落脚格 " + BattleView.DevBadgeCoversKeep + "（预期否），盖住别的候选格 " + BattleView.DevBadgeCoversMore + " 格（预期 0）";
                }
            });

            Dir was = Dir.Left, mid = Dir.Left;
            int meleeHit = 0, critMax = 0;
            ExpEnter("den-clear-1", "冲锋偷袭：转身和飘字");
            _steps.Add(new Step
            {
                Slug = "charge-sneak-turn", Name = "看板 435：冲锋砍一个背对你、还没发现你的小偷（命中定成必中），连拍",
                Look = "跑过去的几帧里他一直是原来的朝向（脚下箭头不变）；扣血时飘'偷袭 -N'；之后他才转过来面朝你、弹'!'",
                Frames = 50, IntervalMs = 60, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                    if (b.Player.Hands[1] != null && b.Player.Hands[1].Weapon != null) b.Player.Hands[1].Weapon.TwoHanded = false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    if (!SkChargeSetup(b, true)) return false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    Unit t = _skChargeT;
                    t.Facing = DirUtil.Toward(b.Player.Pos, t.Pos, t.Facing);
                    t.HasNextFacing = false;

                    foreach (Unit o in b.Units) if (!o.IsAlly && o != t) o.Mood = Mood.Hostile;
                    bool found = false;
                    foreach (BattleAction ca in b.ChargeActions(0, t))
                    {

                        if (b.PreviewCharge(ca).Odds.Sneak && DirUtil.Toward(t.Pos, ca.Cell, t.Facing) != t.Facing) { _skCellPick = ca.Cell; found = true; break; }
                    }
                    if (!found) return Fail(Nm(t) + " " + t.Pos + " 朝 " + t.Facing + "，你 " + b.Player.Pos + "：身旁没有偷袭得到的落脚格");
                    meleeHit = b.Cfg.MeleeHit;
                    b.Cfg.MeleeHit = 1000;

                    critMax = b.Cfg.CritMaxPermille;
                    b.Cfg.CritMaxPermille = 0;
                    if (!BattleView.DevPickSkill("charge")) return Fail("底栏没有冲锋按钮");
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    BattleView.DevHover(_skCellPick.X, _skCellPick.Y);
                    _note = "你 " + b.Player.Pos + "，小偷 " + Nm(t) + " " + t.Pos + " 朝 " + t.Facing + "，冲到 " + _skCellPick;
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null || _skChargeT == null) return false;
                    was = _skChargeT.Facing;
                    BattleView.DevSneakFloat = null;
                    BattleView.DevClick(_skCellPick.X, _skCellPick.Y, false);
                    mid = BattleView.DevShownFacing(_skChargeT);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _skChargeT == null) return "不对：房间没了";
                    b.Cfg.MeleeHit = meleeHit;
                    b.Cfg.CritMaxPermille = critMax;
                    Dir end = BattleView.DevShownFacing(_skChargeT);
                    string f = BattleView.DevSneakFloat ?? "";
                    bool ok = mid == was && _skChargeT.Facing != was && end == _skChargeT.Facing && f.Length > 0;
                    return (ok ? "对" : "不对") + "：出手前朝 " + was + "，刚起跑画的朝 " + mid + "（预期不变），播完画的朝 " + end + "、规则里 " + _skChargeT.Facing + "（预期转过来）；偷袭飘字 '" + f + "'";
                }
            });
        }


        private static void AddChargeSteps()
        {
            ExpEnter("den-clear-1", "冲锋按钮");
            SkCheck("charge-unaware", "看板 096：左手铅管，小偷还没发现你（头上问号）、在 4–5 格外：冲锋按钮亮，点了能选他（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) { _why = "房间没准备好"; return null; }
                b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                if (b.Player.Hands[1] != null && b.Player.Hands[1].Weapon != null) b.Player.Hands[1].Weapon.TwoHanded = false;
                BattleView.DevReset();
                BattleView.DevSelectHand(0);
                if (!SkChargeSetup(b, true)) { _why = "冲锋按钮在小偷没发现你时不亮（找不到站位）；按钮原因 '" + BattleView.DevChargeWhy + "'"; return null; }
                BattleView.DevReset();
                BattleView.DevSelectHand(0);
                bool usable = BattleView.DevChargeUsable;
                bool picked = BattleView.DevPickSkill("charge");
                int n = BattleView.DevChargePickable;
                bool ok = usable && picked && n >= 1 && _skChargeT.Mood == Mood.Unaware;
                BattleView.DevReset();
                return (ok ? "对" : "不对") + "：" + Nm(_skChargeT) + " 状态 " + _skChargeT.Mood + "；冲锋按钮" + (usable ? "亮" : "暗") + "（预期亮）；进入选人 " + picked + "，能冲 " + n + " 人（预期 ≥1）";
            });
            _steps.Add(new Step
            {
                Slug = "charge-bar", Name = "左手铅管、右手枪，一个小偷在 4–5 格外的直线上，行动点 3：底栏的'冲锋'按钮亮着，鼠标停在它上面（整屏）",
                Look = "底栏常驻按钮九个，'冲锋'（图标近白色带深色描边的冲刺小人）紧挨'攻击'右边，青色亮着；整行没有出框、没有压住左边的讲解文字、没有压住右边锈橙框；讲解那块写'冲锋（2 行动点，体力 2，T 键）：移动至多 6 格并攻击一人（长柄可隔一格）。起跑时相距 4 格以上，伤害 +25%。每回合一次。'（放不下照旧缩小字号）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                    if (b.Player.Hands[1] == null || b.Player.Hands[1].Weapon == null || !b.Player.Hands[1].Weapon.IsGun) return Fail("右手没有枪");
                    b.Player.Hands[1].Weapon.TwoHanded = false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    if (!SkChargeSetup(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    _skChargeTip = BattleView.DevHoverCharge();
                    _skChargeFrom = b.Player.Pos;
                    _note = "你 " + b.Player.Pos + "，小偷 " + Nm(_skChargeT) + " " + _skChargeT.Pos + "；" + BattleView.DevBarLayout;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string tip = _skChargeTip ?? "";
                    bool ok = BattleView.DevChargeUsable && BattleView.DevChargeWhy == null && tip.StartsWith("冲锋（" + b.Cfg.CostCharge + " 行动点") && tip.Contains("移动至多 " + b.ChargeCellsOf(b.Player) + " 格");
                    return (ok ? "对" : "不对") + "：冲锋按钮" + (BattleView.DevChargeUsable ? "亮" : "暗") + "（预期亮）；讲解 '" + tip + "'；" + BattleView.DevBarLayout;
                }
            });
            _steps.Add(new Step
            {
                Slug = "charge-pick", Name = "点底栏的'冲锋'按钮进入选人，鼠标指着那个小偷（还没选定）",
                Look = "冲锋按钮画成按下的样子（亮青底、深色图标）；够得着的小偷站的格子涂淡青；你到落脚格（小偷旁边的一格）一条青线、落脚格一个青框；小偷头顶牌子'冲锋 N%'，第二行'点击选定（2 行动点，体力 2）'，下面一行灰字'近战 …'；底栏左边讲解'冲锋：点击一个敌人（2 行动点，体力 2，移动至多 6 格）。右键取消。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _skChargeT == null) return Fail("没有要冲的人");
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    if (!BattleView.DevPickSkill("charge")) return Fail("底栏没有冲锋按钮");
                    BattleView.DevHover(_skChargeT.Pos.X, _skChargeT.Pos.Y);
                    _note = "能冲的人数 " + BattleView.DevChargePickable + "；" + BattleView.DevBarLayout;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "", hint = BattleView.DevSkillHint ?? "";
                    bool ok = BattleView.DevChargeMode && BattleView.DevChargeUsable && BattleView.DevChargePickable >= 1 && badge.Contains("冲锋 ") && hint.StartsWith("冲锋：") && !BattleView.DevBadgeCoversKeep;
                    return (ok ? "对" : "不对") + "：选人中 " + BattleView.DevChargeMode + "，能冲 " + BattleView.DevChargePickable + " 人；牌子 '" + badge + "'；牌子盖住落脚格 " + BattleView.DevBadgeCoversKeep + "（预期否）；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "charge-done", Name = "点他一下选定、再点一下确认：冲过去打他",
                Look = "你站到了小偷旁边（原来 4–5 格外）；行动点 3 → 1、体力少 2；记录里有近战击中或未命中那一句；冲锋按钮不再按下",
                LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _skChargeT == null) return Fail("没有要冲的人");
                    _skChargeAp = b.Player.AP;
                    _skChargeFrom = b.Player.Pos;
                    BattleView.DevClick(_skChargeT.Pos.X, _skChargeT.Pos.Y, false);
                    _note = "选定后提示行：" + BattleView.DevSkillHint;
                    BattleView.DevClick(_skChargeT.Pos.X, _skChargeT.Pos.Y, false);
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _skChargeT == null) return "不对：房间没了";
                    bool adj = b.Grid.Adjacent(b.Player.Pos, _skChargeT.Pos);
                    bool moved = b.Player.Pos != _skChargeFrom;
                    bool ok = b.Player.AP == _skChargeAp - b.Cfg.CostCharge && (adj || _skChargeT.Down) && moved && !BattleView.DevChargeMode;
                    return (ok ? "对" : "不对") + "：行动点 " + _skChargeAp + " → " + b.Player.AP + "（预期 " + (_skChargeAp - b.Cfg.CostCharge) + "）；位置 " + _skChargeFrom + " → " + b.Player.Pos + "，小偷 " + _skChargeT.Pos + "，相邻 " + adj
                         + "；选人状态 " + BattleView.DevChargeMode + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(5).ToArray());
                }
            });
            AddChargeCellSteps();
            _steps.Add(new Step
            {
                Slug = "charge-twohand", Name = "只在这一趟内存里：右手那把枪改成要两只手握的、左手放空（像冲锋枪、霰弹枪那样），行动点补满：冲锋按钮暗，鼠标停在上面（整屏）",
                Look = "'冲锋'按钮压暗（和暗着的'瞄准'一样的样子）；底栏左边讲解写'双手持握枪械时无法冲锋。'；其余按钮不变",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (b.Player.Hands[1] == null || b.Player.Hands[1].Weapon == null || !b.Player.Hands[1].Weapon.IsGun) return Fail("右手没有枪");
                    b.Player.Hands[1].Weapon.TwoHanded = true;
                    b.Player.Hands[0] = null;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(1);
                    _skChargeTip = BattleView.DevHoverCharge();
                    return true;
                },
                Check = () =>
                {
                    string want = Loc.T("nightrun.battle.charge_twohand");
                    bool ok = !BattleView.DevChargeUsable && (_skChargeTip ?? "").Contains(want) && BattleView.DevChargeWhy == want;
                    return (ok ? "对" : "不对") + "：冲锋按钮" + (BattleView.DevChargeUsable ? "亮" : "暗") + "（预期暗）；讲解 '" + _skChargeTip + "'（预期 '" + want + "'）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "charge-crowd", Name = "只在这一趟内存里：装备技能摆到最多（轻击、监视、还击、格挡、晃眼、推撞、抵近、冲刺），冲锋按钮也在（整屏）",
                Look = "底栏常驻九个按钮加右边锈橙框里八个技能按钮（刀在手上多一个轻击，看板 712），整行没有出框（框的右沿不超过地图区域右沿）、没有压住左边的讲解文字；锈橙框里八个按钮宽 50、各有自己的框和间距，互相不压，'抵近'的枪完整",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (b.Player.Hands[1] == null || b.Player.Hands[1].Weapon == null || !b.Player.Hands[1].Weapon.IsGun) return Fail("右手没有枪");
                    b.Player.Hands[1].Weapon.TwoHanded = false;
                    b.Player.Hands[1].Weapon.RedDot = true;
                    b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("combat_knife", WeaponClass.Blade, b.Cfg));
                    b.SetPassives(Passive.Pipe);
                    b.Player.UtilityLight = true;
                    b.Player.UtilityCrowbar = true;
                    if (b.Player.UtilityBlade == null) return Fail("这间房里辅助格没有刀（还击要）");
                    b.Player.ArmorWeight = ArmorWeight.None;
                    b.Player.Armor = 0;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    BattleView.DevRedraw();
                    _note = "按钮：" + BattleView.DevSkillMenuRows + "；" + BattleView.DevBarLayout;
                    return true;
                },
                Check = () =>
                {
                    string rows = BattleView.DevSkillMenuRows, lay = BattleView.DevBarLayout;
                    int n = rows == "（无）" ? 0 : rows.Split('｜').Length;
                    var m = System.Text.RegularExpressions.Regex.Match(lay, @"底栏宽 (\d+).*框实际右沿 (\d+)");
                    bool fits = m.Success && int.Parse(m.Groups[2].Value) <= int.Parse(m.Groups[1].Value);
                    bool apart = lay.Contains("相邻按钮不相交 是");
                    var mp = System.Text.RegularExpressions.Regex.Match(lay, @"框 x (\d+)–\d+.*常驻 x \d+–(\d+)");
                    bool clear = mp.Success && int.Parse(mp.Groups[1].Value) > int.Parse(mp.Groups[2].Value);
                    bool ok = n == 8 && fits && apart && clear;
                    return (ok ? "对" : "不对") + "：锈橙框 " + n + " 个（预期 8）；框实际右沿不超过底栏宽 " + fits + "；相邻按钮不相交 " + apart + "；框不压常驻按钮 " + clear + "；" + rows + "；" + lay;
                }
            });
            SkCheck("tips-dark", "行动点、体力都是 0：底栏暗着的每个按钮都写名字、花费、说明，原因另起一行（看板 1300）", () => { Battle b = Cur(); return b == null ? null : TipsDark(b, 8); });
        }


        private static string TipsDark(Battle b, int least)
        {
            int ap = b.Player.AP, st = b.Player.Stamina, dark;
            b.Player.AP = 0; b.Player.Stamina = 0;
            BattleView.DevReset();
            BattleView.DevRedraw();
            string bad = BattleView.DevTipsBad(out dark);
            b.Player.AP = ap; b.Player.Stamina = st;
            BattleView.DevRedraw();
            return (bad == "" && dark >= least ? "对" : "不对") + "：暗着 " + dark + " 个（至少 " + least + "）" + (bad == "" ? "，都写全了" : "，没写全：" + bad);
        }


        private static void AddTrapSteps()
        {

            ExpEnter("rat-clear1-1", "捕鼠夹");
            _steps.Add(new Step
            {
                Slug = "skills-trap-pick", Name = "点锈橙框里的'放置捕鼠夹'按钮，选格：点一下你右边那一格（选上、还没放）",
                Look = "你周围能放的格子涂淡青，选上的那一格蓝色；底栏左边讲解'再次点击或按 Enter 键确认。右键取消。'；放置捕鼠夹按钮画成按下的样子",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Traps <= 0) return Fail("这间房里没有捕鼠夹（Loadout.RatTraps 没带进来）");
                    Pos d;
                    if (!SkTrapLine(b, out d)) return false;
                    _skTrapCell = b.Player.Pos + d;
                    BattleView.DevReset();
                    if (!BattleView.DevPickSkill("set")) return Fail("底栏没有放置捕鼠夹按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_skTrapCell.X, _skTrapCell.Y, false);
                    _note = "能选：" + BattleView.DevTrapCells;
                    return true;
                },
                Check = () =>
                {
                    string cells = BattleView.DevTrapCells, hint = BattleView.DevSkillHint ?? "";
                    bool ok = cells.Contains("(" + _skTrapCell.X + "," + _skTrapCell.Y + ")*") && hint.StartsWith("再次点击");
                    return (ok ? "对" : "不对") + "：能选的格子 '" + cells + "'（* 是选上的，预期 " + _skTrapCell + "）；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-trap-set", Name = "再点同一格：放下捕鼠夹",
                Look = "你右边那一格地上画着原版的捕鼠夹（木板加钢条，原尺寸）；记录'放置了捕鼠夹。'；行动点少 1；格子不再涂色",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevClick(_skTrapCell.X, _skTrapCell.Y, false);
                    BattleView.DevSettle();
                    return b.TrapAt(_skTrapCell) != null || Fail("没放下：" + BattleView.DevSkillHint);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool ok = b.TrapAt(_skTrapCell) != null && b.TrapsInHand == 0 && BattleView.DevLogHas("放置了捕鼠夹。") && BattleView.DevTrapCells == "";
                    return (ok ? "对" : "不对") + "：夹子在 " + _skTrapCell + " " + (b.TrapAt(_skTrapCell) != null) + "；还没放的 " + b.TrapsInHand + "；行动点 " + b.Player.AP;
                }
            });
            _steps.Add(new Step
            {
                Slug = "skills-trap-sprung", Name = "把一只老鼠挪到夹子正对面两格外，结束回合：它扑过来踩上夹子",
                Look = "那只老鼠躺在夹子那一格（倒下），夹子压暗；记录'老鼠N被捕鼠夹夹住。'",
                LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Pos d = _skTrapCell - b.Player.Pos;
                    Pos far = _skTrapCell + d + d;
                    _skRat = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && u.Pest);
                    if (_skRat == null) return Fail("房间里没有站着的老鼠");
                    if (b.UnitAt(far) != null && b.UnitAt(far) != _skRat) return Fail(far + " 上站着别人");
                    _skRat.Pos = far;

                    PlanSure(b, _skRat);
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    Trap t = b.TrapAt(_skTrapCell);
                    bool sprung = b.Events.Any(e => e.Type == EventType.TrapSprung && e.UnitId == _skRat.Id);
                    bool ok = sprung && t != null && t.Sprung && _skRat.Down && BattleView.DevLogHas("被捕鼠夹夹住。");
                    return (ok ? "对" : "不对") + "：夹住事件 " + sprung + "；夹子 " + (t == null ? "没了" : t.Sprung ? "夹过" : "没夹过") + "；" + Nm(_skRat) + " 倒下 " + _skRat.Down + "、在 " + _skRat.Pos;
                }
            });
        }





        private static bool SkGunmanFacing(Battle b)
        {
            _skGunman = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && u.Gun != null);
            if (_skGunman == null) return Fail("房间里没有拿枪的小偷");
            Unit g = _skGunman;
            Pos best = new Pos(-1, -1);
            int bestD = int.MaxValue;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    Pos p = new Pos(x, y);
                    if (!b.Grid.Walkable(p) || b.UnitAt(p) != null || b.BodyAt(p) != null || b.ClosedDoorAt(p)) continue;
                    if (Battle.InBlast(p, g.Pos) || !b.Grid.Within(g.Pos, p, b.Cfg.ThrowRange)) continue;
                    if (!b.CanSee(g.Pos, p) || !b.CanSee(p, g.Pos) || !b.Grid.LineOfSight(g.Pos, p, b.ClosedDoorAt)) continue;

                    bool crowd = b.Units.Any(u => !u.IsAlly && !u.Down && u != g && Battle.InBlast(p, u.Pos));
                    if (crowd) continue;
                    int dist = Math.Abs(p.X - g.Pos.X) + Math.Abs(p.Y - g.Pos.Y);
                    int score = Math.Abs(dist - 4);
                    if (score < bestD) { bestD = score; best = p; }
                }
            if (best.X < 0) return Fail("找不到 " + Nm(g) + " 看得见、扔得到的站位");
            if (b.Player.Pos != best) Teleport(b, best);
            foreach (Unit u in b.Units) if (!u.IsAlly) u.Grenade = -1;
            g.Grenade = (int)ItemKind.Flashbang;
            g.Mood = Mood.Hostile;
            if (g.Gun != null) { g.Gun.Jammed = false; g.Gun.Loaded = Math.Max(1, g.Gun.Loaded); }
            PlanSure(b, g);
            int h = GunHand(b);
            if (h < 0) return Fail("你手上没有枪");
            b.Player.AP = b.Cfg.ActionPoints;
            _note = Nm(g) + " 在 " + g.Pos + "，你在 " + b.Player.Pos;
            return true;
        }





        private static bool SkDazzleSetup(Battle b)
        {
            foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down && !x.Pest).ToList())
            {
                u.Mood = Mood.Hostile;
                u.States.Drop<DazzledState>();
                PlanSure(b, u);
                string why;
                if (b.CanApply(BattleAction.Dazzle(u.Id), out why)) { _skDazzled = u; return true; }
                for (int y = 0; y < b.Grid.H; y++)
                    for (int x = 0; x < b.Grid.W; x++)
                    {
                        Pos p = new Pos(x, y);
                        if (p == u.Pos || !b.Grid.Walkable(p) || b.UnitAt(p) != null || b.BodyAt(p) != null || b.ClosedDoorAt(p)) continue;
                        if (b.Grid.RangeCells(p, u.Pos) > b.Cfg.DazzleRange || !b.CanSee(p, u.Pos)) continue;
                        Pos was = b.Player.Pos;
                        Teleport(b, p);
                        if (b.CanApply(BattleAction.Dazzle(u.Id), out why)) { _skDazzled = u; return true; }
                        Teleport(b, was);
                    }
            }
            return Fail("找不到能晃眼的人和站位");
        }


        private static bool SkTrapLine(Battle b, out Pos d)
        {
            d = new Pos(0, 0);
            foreach (Pos step in b.Grid.Steps)
            {
                bool ok = true;
                for (int k = 1; k <= 3 && ok; k++)
                {
                    Pos c = b.Player.Pos + new Pos(step.X * k, step.Y * k);
                    string why;
                    if (!b.Grid.Walkable(c) || b.BodyAt(c) != null || b.ClosedDoorAt(c) || b.Holes.Any(h => h.Pos == c)) ok = false;
                    else if (b.UnitAt(c) != null && !(k == 3 && b.UnitAt(c).Pest)) ok = false;
                    else if (k == 1 && !b.CanApply(BattleAction.SetTrap(c), out why)) ok = false;
                }
                if (ok) { d = step; return true; }
            }
            return Fail("你旁边没有一条三格长的空地放夹子、摆老鼠");
        }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static Unit _paT1, _paT2;
        private static int _paStamina;
        private static string _paAimCosts = "";
        private static int _paFrom, _paHp2, _paAmmoBefore;
        private static int _paAp, _paFedWas, _paWater;
        private static GameItem _paPack;
        private static int _paHitMin = -1, _paHitMax = -1;
        private static WeaponSpec _paSure;
        private static int _paSureHit;
        private static int _paCritPer10 = -1;
        private static string _paTip, _paIntentBefore = "";


        private static GameItem PaPut(int slot, string id)
        {
            string via, why;
            GameItem it = SkSpawn(id, out via);
            if (it == null) { _why = id + " 生成失败"; return null; }
            return PaPutItem(slot, it, id) ? it : null;
        }


        private static bool PaPutItem(int slot, GameItem it, string label)
        {
            string why = "";
            for (int k = 0; k < 4; k++)
            {
                if (GearWindow.DevPut(GearWindow.FirstUtilitySlot + slot, it, out why)) return true;
                string gone;
                if (!why.Contains("拿不出来")) break;
                if (k < 2 && GameBridge.DevMakeRoom(out gone, true, it)) continue;

                GameItem old = GearWindow.ItemIn(GearWindow.FirstUtilitySlot + slot);
                if (old == null) break;
                ProbeLog.Line("[巡检] 辅助格 " + (slot + 1) + " 里的 " + old.identifier + " 放不回地面，销毁");
                old.Destroy();
            }
            _why = label + " 放不进辅助格 " + (slot + 1) + "：" + why;
            return false;
        }


        private static Unit PaSpotSeeing(Battle b)
        {
            Pos was = b.Player.Pos, best = new Pos(-1, -1);
            Unit who = null;
            int bestScore = int.MaxValue;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    Pos p = new Pos(x, y);
                    if (p != was && !Free(b, p)) continue;
                    if (b.Units.Any(u => !u.IsAlly && !u.Down && b.Grid.Adjacent(p, u.Pos))) continue;
                    foreach (Unit u in DuFoes(b))
                    {
                        int d = b.Grid.RangeCells(p, u.Pos);
                        if (d < 3 || d > 6 || !b.CanSee(p, u.Pos)) continue;
                        int score = Math.Abs(d - 5);
                        if (score < bestScore) { bestScore = score; best = p; who = u; }
                    }
                }
            if (who == null) { Fail("找不到看得见人的站位"); return null; }
            if (best != was) Teleport(b, best);
            return who;
        }


        private static void PaTipStep(string slug, string what, int slot, string look, params string[] want)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "辅助格 " + (slot + 1) + " 里" + what + "的原版提示框", Look = look,
                Stage = () =>
                {
                    GameItem it = GearWindow.ItemIn(GearWindow.FirstUtilitySlot + slot);
                    return it != null ? SkTip(it) : Fail("辅助格 " + (slot + 1) + " 是空的");
                },
                Check = () => SkTipCheck(GearWindow.ItemIn(GearWindow.FirstUtilitySlot + slot), want)
            });
            _steps.Add(new Step { Slug = slug + "-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });
        }





        private static void PaNoCrit(Battle b)
        {
            if (b == null) return;
            if (_paCritPer10 < 0) _paCritPer10 = b.Cfg.CritPermillePer10Style;
            b.Cfg.CritPermillePer10Style = 0;
        }

        private static void PaRestoreCrit(Battle b)
        {
            if (_paCritPer10 < 0 || b == null) return;
            b.Cfg.CritPermillePer10Style = _paCritPer10;
            _paCritPer10 = -1;
        }


        private static bool PaShootSure(Battle b, Unit t)
        {
            int h = GunHand(b);
            if (h < 0) return Fail("手上没有枪");
            if (_paHitMin < 0) { _paHitMin = b.Cfg.HitMin; _paHitMax = b.Cfg.HitMax; }
            b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
            PaNoCrit(b);
            b.Player.AP = b.Cfg.ActionPoints;
            return BattleView.DevDo(BattleAction.Shoot(h, t.Id)) || Fail("开不了枪");
        }

        private static void PaRestoreHit(Battle b)
        {
            PaRestoreCrit(b);
            if (_paSure != null) { _paSure.HitPct = _paSureHit; _paSure = null; }
            if (_paHitMin < 0 || b == null) return;
            b.Cfg.HitMin = _paHitMin; b.Cfg.HitMax = _paHitMax;
            _paHitMin = -1;
        }


        private static bool PaLine(Battle b)
        {
            var foes = DuFoes(b);
            if (foes.Count < 2) return Fail("房间里站着的人不到两个");
            Pos[] dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            Unit t1 = foes[0], t2 = foes[1];
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    Pos p = new Pos(x, y);
                    if (p != b.Player.Pos && !Free(b, p)) continue;
                    foreach (Pos d in dirs)
                        for (int k = 2; k <= 4; k++)
                        {
                            Pos c1 = new Pos(p.X + d.X * k, p.Y + d.Y * k), c2 = new Pos(c1.X + d.X, c1.Y + d.Y);
                            if (!b.Grid.InBounds(c2)) continue;
                            if (p.Y < 2 || c1.Y < 2 || c2.Y < 2) continue;
                            if ((c1 != t1.Pos && !Free(b, c1)) || (c2 != t2.Pos && !Free(b, c2))) continue;
                            bool clear = true;
                            for (int s = 1; s < k; s++)
                            {
                                Pos m = new Pos(p.X + d.X * s, p.Y + d.Y * s);
                                if (!Free(b, m) || b.Grid.Get(m) != Terrain.Floor) clear = false;
                            }
                            if (!clear || b.Grid.Get(c1) != Terrain.Floor || b.Grid.Get(c2) != Terrain.Floor) continue;
                            t1.Pos = c1; t2.Pos = c2;
                            if (b.Player.Pos != p) Teleport(b, p);
                            DuHostile(b);
                            int gun = GunHand(b);
                            if (gun < 0 || b.PreviewShot(gun, t1).PierceId != t2.Id) continue;
                            _paT1 = t1; _paT2 = t2;
                            BattleView.DevRedraw();
                            return true;
                        }
                }
            return Fail("找不到一前一后站成一条线的站位");
        }





        private static void AddHand647Steps()
        {
            Hand647Step("hand647-100", "EMG", "正确价正好 100 的手（铝合金、EMG、完好）", "nightrun.skill.tip_hand_none");
            Hand647Step("hand647-neural", "NEURAL", "正确价不是 100 的手（铝合金、神经接口、完好）", null);
        }

        private static void Hand647Step(string slug, string port, string what, string wantKey)
        {
            SkCheck(slug, what + "放进辅助格 1：对方 mod 处理过、是自己的算已知，撤掉归属算未知", () =>
            {
                RunSession.DevAbandonRoom();
                GameItem h = SkSpawn(Abilities.HandId, out _);
                if (h == null) { _why = "机械手生成失败"; return null; }
                h.ModifyTag("HAND_INTERFACE", t => t.Enable().SetString(port));
                h.ModifyTag("HAND_MATERIAL", t => t.Enable().SetString("ALUMINUM_ALLOY"));
                h.ModifyTag("HAND_CONDITION", t => t.Enable().SetString("NONE"));
                h.ModifyTag("HAND_ADDON_ARMORED", t => t.Enable().SetString("NONE"));
                h.ModifyTag("HAND_ADDON_BLADED", t => t.Enable().SetString("NONE"));
                var cfg = new Rules.RulesConfig();
                AppHandHelper.RefreshSpriteForMaterial(h);
                GeneralHelper.SetItemOwned(h, true);
                GeneralHelper.SetItemOwned(h, false);
                bool others = GameBridge.HandFxOf(h, cfg).Known;
                GeneralHelper.SetItemOwned(h, true);
                int right = AppraisalHelper.GetCorrectBaseValue(h);
                bool weapon = h.IsTag("WEAPON");
                bool own = GameBridge.HandFxOf(h, cfg).Known;
                if (!PaPutItem(0, h, "仿生机械手")) return null;
                bool ok = weapon && own && !others && (right == 100) == (port == "EMG");
                return (ok ? "对" : "不对") + "：正确价 " + right + "；对方打了 WEAPON 类型 " + weapon + "；自己的已知 " + own + "，别人的已知 " + others;
            });
            string want = wantKey != null ? Loc.T(wantKey) : Loc.T("nightrun.skill.tip_hand_pain", "-" + new Rules.RulesConfig().HandPainNeural);
            PaTipStep(slug + "-tip", what, 0, "[夜行] 辅助格那一段写出效果，没有'效果未知'；和对方 mod 接在后面的加成之间空一行；字不出框", want);
        }


        private static void PaHandStep(string slug, string material, string what, Func<HandFx, bool> right)
        {
            SkCheck(slug, what + "换进辅助格 1，按这种材质给效果", () =>
            {
                RunSession.DevAbandonRoom();
                GameItem old = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                if (old != null) old.Destroy();
                GameItem h = SkSpawn(Abilities.HandId, out _);
                if (h == null) { _why = "机械手生成失败"; return null; }
                h.ModifyTag("HAND_INTERFACE", t => t.Enable().SetString("NEURAL"));
                h.ModifyTag("HAND_MATERIAL", t => t.Enable().SetString(material));
                h.ModifyTag("HAND_CONDITION", t => t.Enable().SetString("NONE"));
                h.ModifyTag("HAND_ADDON_ARMORED", t => t.Enable().SetString("ARMORED"));
                h.ModifyTag("HAND_ADDON_BLADED", t => t.Enable().SetString("BLADED"));
                h.ModifyTag(GameBridge.HandKnownTag, t => t.Enable());
                if (!PaPutItem(0, h, "仿生机械手")) return null;
                HandFx fx = RunSession.DevState != null ? RunSession.DevState.UtilityHand : null;
                return (fx != null && right(fx) ? "对" : "不对") + "：" + (fx == null ? "没读到机械手" : "估对 " + fx.Known);
            });
        }


        private static void AddHandMaterialSteps()
        {
            RulesConfig c = RunSession.Config;
            PaHandStep("passive-hand-alu", "ALUMINUM_ALLOY", "铝合金手", f => f.PainPct == -c.HandPainNeural && f.Cut == c.HandCut && f.ThornDmg == c.HandThornDmg && f.BladeDmg == 0 && f.ShotDmg == 0);
            PaTipStep("passive-hand-alu-tip", "铝合金仿生机械手", 0, "三行：'受到的痛 -20%''每次受到的伤害 -8''受到近战攻击时反伤 5 点，30% 流血'；末尾灰字'来源：卡特尔散货点'；字不出框", Loc.T("nightrun.skill.tip_hand_thorn", 5, 30), Loc.T("nightrun.skill.tip_hand_source", Loc.T("nightrun.site.cartel_stash_name")));
            PaHandStep("passive-hand-gold", "GOLD_PLATED", "镀金手", f => f.FocusStep == c.HandFocusNeural && f.FocusCrit == c.HandFocusCritNeural && f.WatchFree && f.ShotDmg == c.HandShotDmg && f.Cut == 0 && f.BladeDmg == 0);
            PaTipStep("passive-hand-gold-tip", "镀金仿生机械手", 0, "接口两行（'连续射击同一目标……''目标倒下后……'）、装甲两行（'本回合未移动时：监视……''枪上须有可监视的瞄准镜……'）、刀刃两行（'射出刀刃：40 点伤害……''最佳距离 4 格，被击中者倒下后收回'）；字不出框", Loc.T("nightrun.skill.tip_hand_focus", 4, 6), Loc.T("nightrun.skill.tip_hand_watch"), Loc.T("nightrun.skill.tip_hand_shot_range", c.HandShotRange));

            ExpEnter("den-clear-1", "射出刀刃");
            _steps.Add(new Step
            {
                Slug = "passive-handshot-pick", Name = "镀金手在辅助格：点底栏锈橙框里的'射出刀刃'，再点一个看得见的人",
                Look = "锈橙框里射出刀刃按钮（飞出去的刀刃）按下的样子；那个人头顶牌子'射出刀刃 N%'、'伤害 40'、一行'基础 95%……'；提示行'对X射出刀刃……'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    DuHostile(b);
                    BattleView.DevReset();
                    Unit t = PaSpotSeeing(b);
                    if (t == null) return false;
                    _paT1 = t;
                    BattleView.DevRedraw();
                    if (!BattleView.DevPickSkill("handshot")) return Fail("底栏没有射出刀刃按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "", hint = BattleView.DevSkillHint ?? "";
                    HandShotOdds o = b.PreviewHandShot(_paT1);
                    bool ok = badge.Contains("射出刀刃 " + o.Chance + "%") && hint.Contains("射出刀刃");
                    return (ok ? "对" : "不对") + "：牌子 '" + badge + "'；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive-handshot-fire", Name = "再点一下确认射出",
                Look = "一道飞出去的线打到那个人身上（或擦过、飘'未命中'）；记录'射出刀刃，……'；行动点少 1；射出刀刃按钮压暗",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _paT1 == null) return false;
                    BattleView.DevClick(_paT1.Pos.X, _paT1.Pos.Y, false);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    string why;
                    b.CanApply(BattleAction.HandShot(_paT1.Id), out why);
                    bool ok = Rules.HandUse.BladeAway(b, b.Player) == (_paT1.Hp < _paT1.MaxHp && !_paT1.Down) && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.HandShotCost && BattleView.DevLogHas("射出刀刃")
                              && (why == "used" || why == "target" || why == null || why == "");
                    return (ok ? "对" : "不对") + "：行动点 " + b.Player.AP + "；再按规则说 '" + why + "'；按钮 '" + BattleView.DevSkillMenuRows + "'";
                }
            });
        }

        private static void AddPassiveSteps()
        {

            SkCheck("passive-put1", "一板零嚼、能量饮料放进两个辅助格；开饱食水分、饱食调到饥饿（100）", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevStartNeeds();
                Rules.Loadout st = RunSession.DevState;
                if (st == null || st.Needs == null) { _why = "没有房间之间的状态或饱食"; return null; }
                st.Needs.Fed = 100;
                if (PaPut(0, Abilities.ZeroChewId) == null || PaPut(1, Abilities.EnergyDrinkId) == null) return null;
                RulesConfig c = RunSession.Config;
                RunSession.DevShowRoute();
                bool ok = (st.Passives & Passive.Chew) != 0 && (st.Passives & Passive.Energy) != 0 && st.Needs.Chewing && st.Needs.HitPenalty(c) == c.HungryHitPenalty
                          && st.StaminaCap(c) == c.StaminaMax + c.EnergySlotStaminaMax && (st.Stamina < 0 || st.Stamina <= c.StaminaMax);
                return (ok ? "对" : "不对") + "：被动 " + st.Passives + "；零嚼放辅助格 " + st.Needs.Chewing + "、饥饿扣命中 " + st.Needs.HitPenalty(c) + "（预期 " + c.HungryHitPenalty + "，旧效果没了）；体力 " + st.Stamina + " / 上限 " + st.StaminaCap(c)
                     + "（预期不补、上限 " + (c.StaminaMax + c.EnergySlotStaminaMax) + "）；右栏体力 '" + RouteView.DevStamina + "'";
            });
            PaTipStep("passive-chew-tip", "一板零嚼", 0, "'[夜行] 饥饿不影响命中与行动点'那一段末尾两行：'置于辅助格时：饱食消耗 50%'，灰字'进房间和调息的体力回复 -1；此板不消耗'；字不出框",
                "置于辅助格时：饱食消耗 " + RunSession.Config.ZeroChewSlotFedPct + "%", "此板不消耗");
            PaTipStep("passive-energy-tip", "能量饮料", 1, "能量饮料那一段：'饮用：体力 +4'，末尾'置于辅助格时：体力上限 +4'，灰字'不回复体力；取出或饮用后上限恢复'；字不出框",
                "置于辅助格时：体力上限 +" + RunSession.Config.EnergySlotStaminaMax, "取出或饮用后上限恢复");


            SkCheck("passive-chew-pre", "零嚼、能量饮料还在辅助格：饱食调到 1000（不饿）、体力调到 4（记下，下一步进房间看）", () =>
            {
                Rules.Loadout st = RunSession.DevState;
                if (st == null || st.Needs == null) { _why = "没有房间之间的状态或饱食"; return null; }
                st.Needs.Fed = 1000;
                st.Stamina = 4;
                _paFrom = st.Needs.Fed; _paStamina = st.Stamina;
                RulesConfig c = RunSession.Config;
                return "对：饱食 " + st.Needs.Fed + "、体力 " + st.Stamina + "（零嚼放辅助格 " + st.Needs.Chewing + "；预期进房间扣 " + st.Needs.RoomFed(c) + "、回 " + (c.StaminaPerRoom - c.ZeroChewSlotStaminaLoss) + "）";
            });
            ExpEnter("den-clear-1", "零嚼放辅助格进一间房：饱食少扣、体力少回");
            _steps.Add(new Step
            {
                Slug = "passive-chew-room", Name = "刚进门：看右栏饱食、体力和状态小块",
                Look = "右栏饱食比出门前少 110（进房间 75 + 第一回合 5 + 进房间回体力 30，没放零嚼是 190）；体力条 6/14（4 + 回 2，没放回 3）；状态小块有青色'一板零嚼'，没有'饥饿'；字不出框",
                Stage = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevReset(); BattleView.DevRedraw(); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    RulesConfig c = RunSession.Config;
                    int wantFed = _paFrom - c.FedPerRoom * c.ZeroChewSlotFedPct / 100 - c.FedPerRound * c.ZeroChewSlotFedPct / 100
                                  - (c.RoomRegainCostsNeeds ? c.RoomRegainFed : 0);
                    int wantSt = Math.Min(b.StaminaCap, _paStamina + c.StaminaPerRoom - c.ZeroChewSlotStaminaLoss);
                    string chips = BattleView.DevChipNames, tags = BattleView.DevTags;
                    bool ok = b.Player.Needs != null && b.Player.Needs.Fed == wantFed && b.Player.Stamina == wantSt && chips.Contains(Loc.T("nightrun.term.item_zerochew")) && !chips.Contains("食欲抑制") && !chips.Contains("饥饿")
                              && tags.Contains(Loc.T("nightrun.skill.chew_slot_tip", c.ZeroChewSlotFedPct, c.ZeroChewSlotStaminaLoss));
                    return (ok ? "对" : "不对") + "：饱食 " + _paFrom + " → " + (b.Player.Needs != null ? b.Player.Needs.Fed : -1) + "（预期 " + wantFed + "）；体力 " + _paStamina + " → " + b.Player.Stamina + "（预期 " + wantSt + "）；小块 '" + chips + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "passive-chew-swallow", Name = "辅助格里放着一板零嚼，包里另有一板：双击吞下（照双击的同一条路）",
                Look = "右栏小块里同时有青色'一板零嚼'（辅助格）和'食欲抑制'（吞下的那一板，说明写还剩 3 个房间）；行动点少 1；记录'服用一板零嚼：含本房间 3 个房间内，饥饿不影响命中与行动点。'；字不出框",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (b.Player.Needs == null || !b.Player.Needs.Chewing) return Fail("辅助格里的零嚼没带进这间房（Needs.Chewing 为假）");
                    _paPack = WSpawn("zerochew");
                    if (_paPack == null) return Fail("包里那一板零嚼放不到地面上");
                    RunSession.DevRegister(_paPack);
                    _paAp = b.Player.AP;
                    string why;
                    if (!RunSession.DevUseThis(_paPack, out why)) return Fail(why);
                    BattleView.DevSettle();
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    Needs n = b.Player.Needs;
                    string log = Loc.TN("nightrun.log.zerochew_used", b.Cfg.ZeroChewRooms, b.Cfg.ZeroChewRooms), chips = BattleView.DevChipNames;
                    bool gone = EmporiumEntry.Instance != null && !EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(_paPack);
                    bool ok = n != null && n.Chewing && n.AppetiteRooms == b.Cfg.ZeroChewRooms && b.Player.AP == _paAp - b.Cfg.CostOther && BattleView.DevLogHas(log) && gone
                              && chips.Contains(Loc.T("nightrun.term.item_zerochew")) && chips.Contains(Loc.T("nightrun.term.state_appetite"));
                    return (ok ? "对" : "不对") + "：吞下后还管 " + (n != null ? n.AppetiteRooms : -1) + " 个房间（预期 " + b.Cfg.ZeroChewRooms + "），辅助格里的零嚼 " + (n != null && n.Chewing) + "；行动点 " + _paAp + " → " + b.Player.AP
                         + "；记录" + (BattleView.DevLogHas(log) ? "有" : "没有") + "；包里那一板" + (gone ? "没了" : "还在") + "；小块 '" + chips + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "passive-breathe-zero", Name = "饱食调到饥饿（100）、体力 5：辅助格里有零嚼，调息回 0 点；点调息按钮",
                Look = "调息按钮是暗的；底栏左边提示行写'调息回复 0 点体力，无法调息。'；右栏行动点还是 3、体力还是 5、饱食水分没少",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.Player.Needs == null) return false;
                    b.Player.Needs.Fed = 100;
                    b.Player.Needs.AppetiteRooms = 0;
                    b.Player.Stamina = 5;
                    b.Player.AP = b.Cfg.ActionPoints;
                    _paAp = b.Player.AP; _paFedWas = b.Player.Needs.Fed; _paWater = b.Player.Needs.Water;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    if (!BattleView.DevPickSkill("breathe")) return Fail("底栏没有调息按钮");
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string hint = BattleView.DevSkillHint ?? "", want = Loc.T("nightrun.skill.why_breathe_zero");
                    bool ok = !BattleView.DevBreatheUsable && hint.Contains(want) && b.BreatheGainNow() == 0 && b.Player.AP == _paAp && b.Player.Stamina == 5 && b.Player.Needs.Fed == _paFedWas && b.Player.Needs.Water == _paWater;
                    return (ok ? "对" : "不对") + "：调息按钮" + (BattleView.DevBreatheUsable ? "亮" : "暗") + "（预期暗）；提示行 '" + hint + "'；这次回 " + b.BreatheGainNow() + " 点；行动点 " + _paAp + " → " + b.Player.AP
                         + "，体力 5 → " + b.Player.Stamina + "，饱食 " + _paFedWas + " → " + b.Player.Needs.Fed;
                }
            });
            SkCheck("passive-chew-leave", "回路线图（不截图）", () => { RunSession.DevAbandonRoom(); return "对：回到路线图"; });


            SkCheck("passive-put2", "两脚架、目标捕获装置换进两个辅助格（零嚼、能量饮料回到地面）", () =>
            {
                if (PaPut(0, Abilities.BipodId) == null || PaPut(1, Abilities.LaserId) == null) return null;
                Rules.Loadout st = RunSession.DevState;
                if (st != null && st.Needs != null) st.Needs.Fed = 1500;
                RulesConfig c = RunSession.Config;
                bool ok = st != null && st.Passives == (Passive.Bipod | Passive.Laser) && (st.Needs == null || !st.Needs.Chewing) && (st.Stamina < 0 || st.Stamina <= c.StaminaMax);
                return (ok ? "对" : "不对") + "：被动 " + (st != null ? st.Passives.ToString() : "?") + "（预期 Bipod, Laser）；零嚼不再压饿 " + (st != null && st.Needs != null && !st.Needs.Chewing)
                     + "；体力 " + (st != null ? st.Stamina : -99) + "（上限落回 " + c.StaminaMax + "）";
            });
            PaTipStep("passive-bipod-tip", "两脚架", 0, "'[夜行] 置于装备窗口的辅助格'下面两行：'手中枪械最佳距离 +2 格''无法用枪射击相邻的人'；字不出框",
                "手中枪械最佳距离 +" + RunSession.Config.BipodRangeBonus, "无法用枪射击相邻的人");
            PaTipStep("passive-laser-tip", "目标捕获装置", 1, "'[夜行] 置于装备窗口的辅助格'下面：'瞄准最多可叠加至 3 层'，灰字'每层命中 ×1.2、伤害 ×4/3''逐层相乘'；字不出框",
                "瞄准最多可叠加至 " + RunSession.Config.AimStackMax + " 层", "每层命中 ×" + Battle.AimHitMulText(RunSession.Config, 1) + "、伤害 ×" + Battle.AimDamageMulText(RunSession.Config, 1), "逐层相乘");

            ExpEnter("den-clear-1", "叠瞄准、两脚架");
            _steps.Add(new Step
            {
                Slug = "passive-aim3", Name = "右手 .22（按人机工效 85 算：每回合头 2 次瞄准不花点），瞄准三次，选定一个 5 格外的人",
                Look = "右栏状态小块'已瞄准（右手） ×3'；那个人头顶命中牌子灰字一行里'瞄准 ×1.73 +N'，再一行'伤害：瞄准 3 层 ×2.37，命中溢出 +K%'；行动点少 1（前两次不花、第三次花 1 点）；右栏体力条扣了 3 格（每层 1 点）；记录'瞄准第 2 层''瞄准第 3 层'",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!Gun22(b, false)) return false;
                    int h = GunHand(b);
                    b.Player.FreeAimsUsed = 0;
                    b.Player.Hands[h].Weapon.FreeAims = Weapons.FreeAimsFor(b.Cfg, 85);
                    _paAimCosts = "";
                    DuHostile(b);
                    Unit t = PaSpotSeeing(b);
                    if (t == null) return false;
                    _paT1 = t;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(h);
                    b.Player.Stamina = Math.Max(b.Player.Stamina, 3 * b.Cfg.AimStamina);
                    _paStamina = b.Player.Stamina;
                    for (int i = 0; i < 3; i++)
                    {
                        int ap0 = b.Player.AP;
                        if (!BattleView.DevDo(BattleAction.Aim(h))) return Fail("第 " + (i + 1) + " 次瞄准没成");
                        _paAimCosts += (i > 0 ? "、" : "") + (ap0 - b.Player.AP);
                    }
                    BattleView.DevSettle();
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "";
                    int wantSt = _paStamina - 3 * b.Cfg.AimStamina;
                    bool costOk = _paAimCosts == "0、0、" + b.Cfg.CostOther && b.Player.FreeAimsUsed == 2;

                    ShotPreview pv = b.PreviewShot(GunHand(b), _paT1);
                    string dmgText = pv.Shots > 1 ? Loc.T("nightrun.battle.badge_damage_shots", pv.Damage, pv.Shots) : Loc.T("nightrun.battle.badge_damage", pv.Damage);
                    string rowText = Loc.T("nightrun.skill.row_aim_damage", 3, b.AimDamageTextOf(b.Player.Hands[GunHand(b)].Weapon, 3));

                    string overText = pv.AimOverflowBonus > 0 ? Loc.T("nightrun.skill.row_aim_overflow", pv.AimOverflowBonus).TrimStart('，', ',', ' ') : "";
                    bool ok = b.AimLayers == 3 && costOk && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.CostOther && b.Player.Stamina == wantSt && badge.Contains("瞄准 ×" + Battle.AimHitMulText(b.Cfg, 3)) && BattleView.DevLogHas("瞄准第 3 层")
                        && badge.Contains(dmgText) && badge.Contains(rowText) && badge.Contains(overText);
                    return (ok ? "对" : "不对") + "：瞄准 " + b.AimLayers + " 层（预期 3）；三次各花行动点 " + _paAimCosts + "（预期 0、0、" + b.Cfg.CostOther + "），已用免费次数 " + b.Player.FreeAimsUsed + "；行动点 " + b.Player.AP + "（预期 " + (b.Cfg.ActionPoints - b.Cfg.CostOther) + "）；体力 " + _paStamina + " → " + b.Player.Stamina + "（预期 " + wantSt + "）；牌子 '" + badge + "'；预览伤害 " + pv.Damage + "、溢出 " + pv.AimOverflow + "，牌子应有 '" + dmgText + "' 和 '" + rowText + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "passive-aim2", Name = "右手 .22（按人机工效 70 算：每回合头 1 次瞄准不花点），同一回合瞄两次，选定一个人",
                Look = "右栏状态小块'已瞄准（右手） ×2'；行动点少 1（第一次不花、第二次花 1 点）；右栏体力条扣 2 格；记录'瞄准第 2 层'",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!Gun22(b, false)) return false;
                    int h = GunHand(b);
                    b.Player.Aimed = false; b.Player.AimStacks = 0; b.Player.FreeAimsUsed = 0;
                    b.Player.Hands[h].Weapon.FreeAims = Weapons.FreeAimsFor(b.Cfg, 70);
                    DuHostile(b);
                    Unit t = PaSpotSeeing(b);
                    if (t == null) return false;
                    _paT1 = t;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(h);
                    b.Player.Stamina = Math.Max(b.Player.Stamina, 2 * b.Cfg.AimStamina);
                    _paStamina = b.Player.Stamina;
                    _paAimCosts = "";
                    for (int i = 0; i < 2; i++)
                    {
                        int ap0 = b.Player.AP;
                        if (!BattleView.DevDo(BattleAction.Aim(h))) return Fail("第 " + (i + 1) + " 次瞄准没成");
                        _paAimCosts += (i > 0 ? "、" : "") + (ap0 - b.Player.AP);
                    }
                    BattleView.DevSettle();
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool ok = b.AimLayers == 2 && _paAimCosts == "0、" + b.Cfg.CostOther && b.Player.FreeAimsUsed == 1 && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.CostOther
                        && b.Player.Stamina == _paStamina - 2 * b.Cfg.AimStamina && BattleView.DevLogHas("瞄准第 2 层");
                    return (ok ? "对" : "不对") + "：瞄准 " + b.AimLayers + " 层（预期 2）；两次各花行动点 " + _paAimCosts + "（预期 0、" + b.Cfg.CostOther + "），已用免费次数 " + b.Player.FreeAimsUsed + "（预期 1）；行动点 " + b.Player.AP + "（预期 " + (b.Cfg.ActionPoints - b.Cfg.CostOther) + "）；体力 " + _paStamina + " → " + b.Player.Stamina;
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive-bipod-close", Name = "两脚架在辅助格：一个人挪到你旁边，点他两下",
                Look = "他头顶的牌子第二行'两脚架：相邻无法射击'；底栏左边的提示行'两脚架：无法用枪射击相邻的人。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!DuBeside(b, false, (t, s) => true)) return false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(GunHand(b));
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null) return "不对：房间没了";
                    string why, hint = BattleView.DevSkillHint ?? "", badge = BattleView.DevBadgeText ?? "";
                    b.CanApply(BattleAction.Shoot(GunHand(b), _duT1.Id), out why);
                    bool ok = why == "bipod" && hint.Contains("两脚架") && !_duT1.Down;
                    return (ok ? "对" : "不对") + "：规则说 '" + why + "'（预期 bipod）；提示行 '" + hint + "'；牌子 '" + badge + "'";
                }
            });


            SkCheck("passive-hand", "仿生机械手（神经接口、装甲、刀刃、碳复合材料）放进辅助格 1：规则里记上近战命中 +10、近战伤害 +15%、刀刃 20、流血 30%，没有每下减伤；没估价，效果照算", () =>
            {
                RunSession.DevAbandonRoom();
                GameItem h = SkSpawn(Abilities.HandId, out _);
                if (h == null) { _why = "机械手生成失败"; return null; }
                h.ModifyTag("HAND_INTERFACE", t => t.Enable().SetString("NEURAL"));
                h.ModifyTag("HAND_MATERIAL", t => t.Enable().SetString("CARBON_COMPOSITE"));
                h.ModifyTag("HAND_CONDITION", t => t.Enable().SetString("NONE"));
                h.ModifyTag("HAND_ADDON_ARMORED", t => t.Enable().SetString("ARMORED"));
                h.ModifyTag("HAND_ADDON_BLADED", t => t.Enable().SetString("BLADED"));
                if (!PaPutItem(0, h, "仿生机械手")) return null;
                Rules.Loadout st = RunSession.DevState;
                HandFx fx = st != null ? st.UtilityHand : null;
                bool ok = st != null && (st.Passives & Passive.Hand) != 0 && fx != null && fx.Hit == 10 && fx.MeleePct == 15 && fx.Cut == 0 && fx.BladeDmg == 20 && fx.BladeBleed == 30 && !fx.Known;
                return (ok ? "对" : "不对") + "：被动 " + (st != null ? st.Passives.ToString() : "?") + "；机械手 " + (fx == null ? "空" : "命中 " + fx.Hit + "、近战伤害 " + fx.MeleePct + "%、减伤 " + fx.Cut + "、刀刃 " + fx.BladeDmg + "、流血 " + fx.BladeBleed + "%、估对 " + fx.Known);
            });
            PaTipStep("passive-hand-tip", "仿生机械手", 0, "'[夜行] 置于装备窗口的辅助格'下面一行：'效果未知（估价正确后显示）'；字不出框", "效果未知");
            SkCheck("passive-hand-appraise", "用放大镜看辅助格里的机械手：估价面板自己开；填错价三次不中，填对价就中、效果写出来", () =>
            {
                GameItem h = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                InspectionUIManager ui = InspectionUIManager.Instance;
                if (h == null || ui == null) { _why = "没有机械手或没有检查界面"; return null; }
                ui.OnInspectItem(h);
                ui.UpdateAppraisalPanel();
                bool open = ui.appraisalPanel != null && ui.appraisalPanel.activeSelf;
                int right = AppraisalHelper.GetCorrectBaseValue(h);
                ui.apprisalServiceInputField.text = (right * 3).ToString();
                ui.OnAppraisalServiceEstimated();
                ui.OnInspectItem(h);
                ui.UpdateAppraisalPanel();
                ui.apprisalServiceInputField.text = (right * 11 / 10).ToString();
                ui.OnAppraisalServiceEstimated();
                bool afterWrong = h.IsTag(GameBridge.HandKnownTag);
                ui.OnInspectItem(h);
                ui.UpdateAppraisalPanel();
                ui.apprisalServiceInputField.text = right.ToString();
                ui.OnAppraisalServiceEstimated();
                bool afterRight = h.IsTag(GameBridge.HandKnownTag);
                HandFx fx = GameBridge.HandFxOf(h, new Rules.RulesConfig());

                bool tagsOff = !h.IsTag("APPRAISAL_ITEM") && !h.IsTag("INSPECTABLE_TAG");
                bool fxOk = fx != null && fx.Hit == 10 && fx.MeleePct == 15 && fx.BladeDmg == 20;
                bool ok = open && right > 0 && !afterWrong && afterRight && fx != null && fx.Known && tagsOff && fxOk;
                return (ok ? "对" : "不对") + "：面板开了 " + open + "；正确价 " + right + "；填 " + right * 3 + " 后估对 " + afterWrong + "；填 " + right + " 后估对 " + afterRight + "，提示框读到已知 " + (fx != null && fx.Known) + "；两个标签关了 " + tagsOff + "；效果读到 " + (fx == null ? "空" : fx.Hit + "/" + fx.MeleePct + "/" + fx.BladeDmg);
            });
            PaTipStep("passive-hand-tip-known", "估对价的仿生机械手", 0, "'近战命中 +10%''近战伤害 +15%''每次近战另砍一下'三行；字不出框", Loc.T("nightrun.skill.tip_hand_melee", 15));
            SkCheck("passive-hand-mean","原版随机机械手（CreateHandRandom）造 4000 只，量正确价的平均（只在内存，用完销毁）", () =>
            {
                const int N = 4000;
                long sum = 0; int min = int.MaxValue, max = 0;
                var buckets = new System.Collections.Generic.SortedDictionary<int, int>();
                for (int i = 0; i < N; i++)
                {
                    GameItem x = PreBuiltItemHelper.CreateHandRandom();
                    int v = AppraisalHelper.GetCorrectBaseValue(x);
                    sum += v; if (v < min) min = v; if (v > max) max = v;
                    int b = v / 50 * 50; int c; buckets.TryGetValue(b, out c); buckets[b] = c + 1;
                    GraphUtils.DestroyIfUnplaced(x, "nightrun.dev");
                }
                string hist = string.Join("、", System.Linq.Enumerable.Select(buckets, kv => kv.Key + "起 " + (100.0 * kv.Value / N).ToString("0.0") + "%"));
                return "对：" + N + " 只，正确价平均 " + ((double)sum / N).ToString("0.0") + "，最低 " + min + "，最高 " + max + "；分档（每 50 一档）" + hist;
            });
            SkCheck("passive-hand-100", "正确价正好 100 的手（铝合金、EMG、完好，看板 647）：原版没估过的、别人的是未知；带 WEAPON 类型（领地与革命打的）且是自己的算已知", () =>
            {
                GameItem h = SkSpawn(Abilities.HandId, out _);
                if (h == null) { _why = "机械手生成失败"; return null; }
                h.ModifyTag("HAND_INTERFACE", t => t.Enable().SetString("EMG"));
                h.ModifyTag("HAND_MATERIAL", t => t.Enable().SetString("ALUMINUM_ALLOY"));
                h.ModifyTag("HAND_CONDITION", t => t.Enable().SetString("NONE"));
                h.ModifyTag("HAND_ADDON_ARMORED", t => t.Enable().SetString("NONE"));
                h.ModifyTag("HAND_ADDON_BLADED", t => t.Enable().SetString("NONE"));
                AppraisalHelper.SetDefaultAppraisalValue(h, 100);
                int right = AppraisalHelper.GetCorrectBaseValue(h);
                var cfg = new Rules.RulesConfig();
                GeneralHelper.SetItemOwned(h, true);
                bool hadWeapon = h.IsTag("WEAPON");
                bool vanilla = GameBridge.HandFxOf(h, cfg).Known;
                h.SetGameItemType("WEAPON");
                bool stamped = h.IsTag("WEAPON");
                bool own = GameBridge.HandFxOf(h, cfg).Known;
                GeneralHelper.SetItemOwned(h, false);

                bool others = GameBridge.HandFxOf(h, cfg).Known;
                h.Destroy();
                bool ok = right == 100 && !hadWeapon && !vanilla && stamped && own && !others;
                return (ok ? "对" : "不对") + "：正确价 " + right + "；原版手带 WEAPON " + hadWeapon + "；没打类型时已知 " + vanilla + "；打上类型 " + stamped + "，自己的已知 " + own + "，别人的已知 " + others;
            });
            AddHandMaterialSteps();
            SkCheck("passive-hand-drop","把机械手销毁（不截图，只在内存，免得它顶到地面上多一件）", () =>
            {
                GameItem old = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                if (old != null) old.Destroy();
                return "对：辅助格 1 清空";
            });


            SkCheck("passive-put3", "回路线图：铅管、.22 穿甲弹换进两个辅助格；穿甲弹那一叠不算备弹", () =>
            {
                RunSession.DevAbandonRoom();
                int key = AmmoKeys.Key(22, AmmoKind.Piercing);
                if (PaPut(0, Abilities.PipeId) == null) return null;

                List<GameItem> all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
                GameItem ap = all != null ? all.FirstOrDefault(x => x != null && x.identifier == "small_pistol_ammo_p") : null;
                string via = "带着的";
                if (ap == null) ap = SkSpawn("small_pistol_ammo_p", out via);
                if (ap == null) { _why = "穿甲弹生成失败"; return null; }
                Rules.Loadout st = RunSession.DevState;
                int stockBefore = RunSession.DevAmmoLeft(key), stateBefore = st != null && st.Ammo.ContainsKey(key) ? st.Ammo[key] : 0;
                int units = GameBridge.AmmoRounds(ap);
                bool counted = GameBridge.IsRegistered(RunSession.DevCarried, ap);
                if (!PaPutItem(1, ap, "穿甲弹")) return null;
                int stockAfter = RunSession.DevAmmoLeft(key), stateAfter = st != null && st.Ammo.ContainsKey(key) ? st.Ammo[key] : 0;
                bool ok = st != null && st.Passives == (Passive.Pipe | Passive.Pierce)
                          && (!counted || (stockAfter == stockBefore - units && stateAfter == stateBefore - units));
                return (ok ? "对" : "不对") + "：被动 " + st.Passives + "（预期 Pipe, Pierce）；这一叠 " + units + " 发（" + via + "，原来算进备弹 " + counted + "）；"
                     + ".22 穿甲弹 原版物品 " + stockBefore + " → " + stockAfter + "，备弹 " + stateBefore + " → " + stateAfter + "（算进过的要各少 " + units + "）";
            });
            PaTipStep("passive-pipe-tip", "铅管", 0, "钝器那一行下面：'格挡 1 行动点：至你的下回合前'，灰字'每受一击体力 -2、伤害 -2''持于手中或置于辅助格时可用'；字不出框",
                "格挡 " + RunSession.Config.GuardCost + " 行动点", "每受一击体力 -" + RunSession.Config.GuardStaminaPerHit);
            PaTipStep("passive-ap-tip", ".22 穿甲弹", 1, "穿甲弹那一段：'无视护甲'，下面'置于辅助格时：命中后穿透身后一人'，灰字'身后 3 格内，命中 -20；墙、掩体阻挡''辅助格中的不计入备弹'；字不出框",
                "置于辅助格时：命中后穿透身后一人", "不计入备弹");

            ExpEnter("den-clear-1", "格挡、穿透、压制、远程偷袭");
            _steps.Add(new Step
            {
                Slug = "passive-guard", Name = "铅管在辅助格、右手 .22：点底栏锈橙框里的'格挡'",
                Look = "锈橙框里格挡按钮（横管和向下的箭头）按下的样子；你头顶一个黄色小盾；右栏状态小块'格挡'；记录'进入格挡。'；行动点少 1，体力不变",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!Gun22(b, false)) return false;
                    DuHostile(b);
                    BattleView.DevReset();
                    if (!BattleView.DevPickSkill("guard")) return Fail("底栏没有格挡按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string rows = BattleView.DevSkillMenuRows, head = BattleView.DevHeadNames(b.Player);
                    bool ok = b.Player.Guarding && b.Player.GuardHand == Abilities.SlotHand && rows.Contains("格挡（" + b.Cfg.GuardCost + " 行动点） 亮 按下") && head.Contains("格挡")
                              && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.GuardCost && BattleView.DevLogHas("进入格挡");
                    return (ok ? "对" : "不对") + "：格挡 " + b.Player.Guarding + "（手 " + b.Player.GuardHand + "）；按钮 '" + rows + "'；头顶 '" + head + "'；行动点 " + b.Player.AP;
                }
            });
            SkCheck("passive-guard-hit", "格挡中，一个小偷挪到旁边、必中，结束回合挨一下", () =>
            {
                Battle b = Cur();
                if (b == null) return null;
                if (!DuBeside(b, false, (t, s) => true)) return null;

                foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down && x != _duT1)) { u.StunTurns = 1; u.Intent = new Intent { Kind = IntentKind.Stunned }; }
                _duT1.AttackHit = 1000;
                _duT1.AttackDamage = 30;
                ForceCard(b, _duT1, CardKind.Pursue);
                PlanSure(b, _duT1);
                b.Player.Stamina = b.Cfg.StaminaMax;
                b.Player.Guarding = true; b.Player.GuardHand = Abilities.SlotHand;
                int hp = b.Player.Hp, st = b.Player.Stamina;
                _paFrom = b.Events.Count;

                int hitMax = b.Cfg.HitMax;
                b.Cfg.HitMax = 100;
                try
                {
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                }
                finally { b.Cfg.HitMax = hitMax; }
                var g = b.Events.Skip(_paFrom).Where(e => e.Type == EventType.Guarded).ToList();
                bool ok = g.Count >= 1 && b.Player.Stamina == st - g.Count * b.Cfg.GuardStaminaPerHit && BattleView.DevLogHas("格挡：伤害 -");
                return (ok ? "对" : "不对") + "：挡了 " + g.Count + " 下（每下伤害 -" + (g.Count > 0 ? g[0].Amount : 0) + "）；体力 " + st + " → " + b.Player.Stamina + "；生命 " + hp + " → " + b.Player.Hp
                     + "；意图 " + _duT1.Intent.Kind + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
            }, 1.5f);
            _steps.Add(new Step
            {
                Slug = "passive-pierce-badge", Name = "两个人一前一后站成一条线，选定前面那个",
                Look = "前面那个人头顶的命中牌子，灰字里一行'穿透：小偷N X%'（身后那个人的名字；X 是打中前面那人时穿到他的比例，不超过命中 -20）；白色瞄准线",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!Gun22(b, false)) return false;
                    if (!PaLine(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(GunHand(b));
                    BattleView.DevClick(_paT1.Pos.X, _paT1.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null || _paT2 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "";
                    ShotPreview v = b.PreviewShot(GunHand(b), _paT1);
                    int roll = v.Chance - b.Cfg.PierceHitPenalty;
                    bool ok = v.PierceId == _paT2.Id && badge.Contains("穿透：") && badge.Contains(v.PiercePct + "%") && v.PiercePct >= 1 && v.PiercePct <= roll;
                    return (ok ? "对" : "不对") + "：预告会穿到 " + v.PierceId + "（预期 " + _paT2.Id + "），打中他时穿到的比例 " + v.PiercePct + "%（最高 " + roll + "%）；牌子 '" + badge + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "passive-pierce-match", Name = "手上的枪装比赛级枪管，再选定前面那个",
                Look = "命中牌子有一行'穿透：小偷N X%'，没有'可能波及'",
                Stage = () =>
                {
                    Battle b = Cur();
                    GameItem gun = GearWindow.ItemIn(1);
                    if (b == null || gun == null || _paT1 == null) return Fail("没站好或右手没枪");
                    string why;
                    if (!GameBridge.DevFitMod(gun, "match_barrel", out why)) return Fail("比赛级枪管装不上：" + why);
                    GunPanel.DevScanNow();
                    BattleView.DevReset();
                    BattleView.DevSelectHand(GunHand(b));
                    BattleView.DevClick(_paT1.Pos.X, _paT1.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null || _paT2 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "";
                    ShotPreview v = b.PreviewShot(GunHand(b), _paT1);
                    bool fitted = (b.WeaponInHand(GunHand(b)).Parts & GunPart.MatchBarrel) != 0;
                    bool ok = fitted && v.Shots == 1 && v.PierceId == _paT2.Id && badge.Contains("穿透：") && !badge.Contains("可能波及");
                    return (ok ? "对" : "不对") + "：手上认到比赛级枪管 " + fitted + "，" + v.Shots + " 发，穿到 " + v.PierceId + "，可能波及 " + v.Strays.Count + " 人；牌子 '" + badge + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive-pierce-match-off", Name = "卸下比赛级枪管（不截图）", Shot = false,
                Stage = () =>
                {
                    GameItem gun = GearWindow.ItemIn(1);
                    string why;
                    if (gun != null) GameBridge.DevStripMod(gun, "match_barrel", true, out why);
                    GunPanel.DevScanNow();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive-pierce-fire", Name = "确认开枪：子弹打中前面那个人、穿过去打身后那个（连拍；命中钉 100）",
                Look = "一道子弹到前面那个人，接着一道从他身上飞到身后那个人，后面那个飘'穿透'、扣血；记录'穿透：击中小偷N。'",
                Frames = 30, IntervalMs = 60, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _paT1 == null) return Fail("没站好");
                    _paFrom = b.Events.Count;
                    _paHp2 = _paT2.Hp;

                    int h = GunHand(b);
                    if (h >= 0 && _paSure == null) { _paSure = b.Player.Hands[h].Weapon; _paSureHit = _paSure.HitPct; _paSure.HitPct = 1000; }
                    return true;
                },
                Act = () => PaShootSure(Cur(), _paT1),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    var p = b.Events.Skip(_paFrom).Where(e => e.Type == EventType.Pierced).ToList();
                    bool ok = p.Count == 1 && p[0].TargetId == _paT2.Id && p[0].Amount == 1 && _paT2.Hp < _paHp2 && BattleView.DevLogHas("穿透：击中");
                    return (ok ? "对" : "不对") + "：穿透事件 " + p.Count + " 件；身后那人生命 " + _paHp2 + " → " + _paT2.Hp + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
                }
            });
            _steps.Add(new Step { Slug = "passive-restore", Name = "命中改回（不截图）", Shot = false, Pause = 2.5f, Stage = () => { PaRestoreHit(RunSession.Current); return true; } });

            _steps.Add(new Step
            {
                Slug = "passive-smg-tip", Name = "右手换冲锋枪，弹出它的原版提示框",
                Look = "'[夜行]'只有一行：'[夜行] N%　4 发　伤害 30'，没有压制、工效、精准度的小字（那些在枪械属性面板里）；字不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    string why = "";
                    bool got = false;
                    for (int k = 0; k < 4 && !got; k++)
                    {
                        b.Player.AP = b.Cfg.ActionPoints;
                        got = RunSession.DevHoldGunId("smg", "和平使者", out why);
                        string gone;
                        if (!got && (!(why.StartsWith("地面放不下") || why.Contains("拿不出来")) || !GameBridge.DevMakeRoom(out gone, true))) break;
                    }
                    if (!got) return Fail("拿不到冲锋枪：" + why);
                    DuGunsReady(b);
                    GameItem smg = RunSession.DevHandItem(1);
                    return smg != null && smg.identifier == "smg" ? SkTip(smg) : Fail("右手不是冲锋枪：" + (smg != null ? smg.identifier : "空"));
                },


                Check = () =>
                {
                    GameItem smg = RunSession.DevHandItem(1);
                    WeaponSpec held = smg != null ? GameBridge.GunSpec(smg, RunSession.Config) : null;
                    string r = SkTipCheck(smg, held != null ? GameBridge.GunTipValues(held, RunSession.Config) : "（右手没有枪）");
                    string t = smg != null ? GameBridge.DevTooltipText(smg) ?? "" : "";
                    return t.Contains("命中即压制")   && r.StartsWith("对") ? "不对：提示框仍写压制（应只在枪械属性面板）；" + r.Substring(2) : r;
                }
            });
            _steps.Add(new Step { Slug = "passive-smg-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });
            _steps.Add(new Step
            {
                Slug = "passive-smg-hand", Name = "鼠标停在右栏右手那一格（拿着冲锋枪）",
                Look = "讲解行写'压制：连发命中或擦过的敌人被压制，每层下回合移动、冲锋 -1 格。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    BattleView.DevHoverHand(1);
                    return true;
                },
                Check = () =>
                {
                    string want = Loc.TN("nightrun.skill.hand_smg_tip", RunSession.Config.SuppressCellsPerLayer, RunSession.Config.SuppressCellsPerLayer);
                    string tip = BattleView.DevSkillHint ?? "";
                    return (tip == want ? "对" : "不对") + "：讲解 '" + tip + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive-burst", Name = "冲锋枪打一个人（命中钉 100），连拍看播放：连着开火，每一发到了他身上当场出结果，转为敌对、'!'放在最后",
                Look = "四道子弹很快连着飞出去（枪口火光只在第一发）；第一发一到他身上就飘'护甲 -N'或'-N'、血格掉一截，不等后几发落地；后三发各自到了再各飘一次、血格再各掉一截"
                     + "（同一刻出的几行字一行比一行高，不叠成一团）；最后才是喝问、转为敌对、'!'这一类；记录顺序同",
                Frames = 40, IntervalMs = 60, LogTail = 10,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    Unit t = PaSpotSeeing(b);
                    if (t == null) return false;

                    foreach (Unit u in DuFoes(b)) if (u != t) { u.Mood = Mood.Unaware; if (u.Brain != null) PlanSure(b, u); }
                    t.Mood = Mood.Hostile;
                    if (t.Brain != null) { ForceCard(b, t, CardKind.Pursue); PlanSure(b, t); }
                    _paIntentBefore = t.Intent.Kind + " 落点离他 " + (Math.Abs(t.Intent.Dest.X - t.Pos.X) + Math.Abs(t.Intent.Dest.Y - t.Pos.Y)) + " 格";
                    t.Hp = t.MaxHp;
                    t.FeelsPain = false;
                    t.Armor = 2;
                    _paT1 = t;
                    _paFrom = b.Events.Count;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Act = () => PaShootSure(Cur(), _paT1),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    var ev = b.Events.Skip(_paFrom).ToList();
                    int shots = ev.Count(e => e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss);
                    return (shots >= 4 ? "对" : "不对") + "：这一下 " + shots + " 发；播放顺序看连拍；规则事件：" + string.Join(" ", ev.Select(e => e.Type.ToString()).Take(16).ToArray());
                }
            });
            _steps.Add(new Step { Slug = "passive-burst-restore", Name = "命中改回（不截图）", Shot = false, Pause = 2.5f, Stage = () => { PaRestoreHit(RunSession.Current); BattleView.DevSettle(); return true; } });
            _steps.Add(new Step
            {
                Slug = "passive-suppress", Name = "被打的人头顶出'压制'，鼠标停在那个图标上",
                Look = "被打的人头顶状态一排里一个黄色的向下折线（压制，一到三层画一到三道，超过三层画三道、右边写'×N'），在血格那一排旁边、和血格底边齐平，不盖血格、不盖脸，和别的头顶图标一样大；说明框'压制 N 层：下回合移动 -N 格（冲锋同样，最少移动 1 格）。'；记录'小偷N被压制（+N 层）。'",
                LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _paT1 == null) return false;
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    string head = BattleView.DevHeadNames(_paT1);
                    string[] icons = head.Split('、');
                    int i = Array.IndexOf(icons, Loc.T("nightrun.skill.status_suppressed"));

                    if (i < 0) i = Array.FindIndex(icons, n => n.StartsWith("+"));
                    if (i < 0) return Fail("头顶没有压制：'" + head + "'");
                    _paTip = BattleView.DevHeadStatusHover(_paT1, i);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    string head = BattleView.DevHeadNames(_paT1);
                    int layers = SuppressedState.LayersOn(_paT1), less = layers * b.Cfg.SuppressCellsPerLayer;
                    string want = "压制 " + layers + " 层：下回合移动 -" + less;
                    bool shown = head.Contains("压制")
                        ? (_paTip ?? "").StartsWith(want)
                        : head.Contains("+") && (_paTip ?? "").Split('\n').Any(line => line.StartsWith(want));
                    bool ok = layers > 0 && shown && b.MoveOf(_paT1) == Math.Max(b.Cfg.SuppressMinCells, _paT1.MoveCells - less)
                              && BattleView.DevLogHas("被压制");
                    return (ok ? "对" : "不对") + "：压制 " + layers + " 层；下一回合最多走 " + b.MoveOf(_paT1) + " 格（原来 " + _paT1.MoveCells + "）；头顶 '" + head + "'；说明 '" + _paTip + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive-suppress-intent", Name = "鼠标停在被压制的人身上：他这回合的意图、路线、落点",
                Look = "他的追击路线只画到离他 1 格（压制后最多走 1 格）的落点，不是原来的 3 格；意图图标照常",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _paT1 == null || _paT1.Down) return Fail("被压制的人不在了");
                    BattleView.DevReset();
                    BattleView.DevHover(_paT1.Pos.X, _paT1.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    int d = Math.Abs(_paT1.Intent.Dest.X - _paT1.Pos.X) + Math.Abs(_paT1.Intent.Dest.Y - _paT1.Pos.Y);
                    bool moving = _paT1.Intent.Kind == IntentKind.Pursue || _paT1.Intent.Kind == IntentKind.Reposition;
                    bool ok = moving && d <= b.MoveOf(_paT1);
                    return (ok ? "对" : "不对") + "：意图 " + _paT1.Intent.Kind + "，落点离他 " + d + " 格（最多 " + b.MoveOf(_paT1) + "）；挨打前 " + _paIntentBefore;
                }
            });

            _steps.Add(new Step
            {
                Slug = "passive-sneak-plain-badge", Name = "普通消音器 .22 瞄准一个没发现你的人（背后），选定他，不开枪",
                Look = "点他出的是'攻击 / 取消'小菜单；对错看核对行里的预览（普通消音器不算远程偷袭，对比夜枭那一步）",
                Stage = () => PaSneakStage(false, false),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    string badge = BattleView.DevBadgeText ?? "";
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    WeaponSpec pw = b.Player.Hands[GunHand(b)].Weapon;
                    ShotPreview pv = b.PreviewShot(GunHand(b), _paT1);
                    bool ok = !badge.Contains("偷袭") && !pw.NightOwl && pw.Suppressed > 0 && !pv.Sneak && !b.RangedSneak(pw, _paT1);
                    return (ok ? "对" : "不对") + "：预览里算远程偷袭 " + pv.Sneak + "（预期 False，普通消音器）；消音标签 " + pw.Suppressed + "；点他出的是小菜单，牌子 '" + badge + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive-sneak-strip", Name = "卸下消音巢火的普通消音器（不截图，下一步装夜枭消音器）", Shot = false, Pause = 1.5f,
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
                Slug = "passive-sneak", Name = "右手换夜枭消音 .22（原版 silencer2），站到一个没发现你的人背后开枪（命中钉 100）",
                Look = "记录'偷袭：第一发伤害翻倍。'；他掉的血是平常的两倍；没有枪口火光",
                LogTail = 8,
                Stage = () => PaSneakStage(true, true),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    WeaponSpec w = b.Player.Hands[GunHand(b)].Weapon;
                    int want = b.BaseDamage(w, 1) * b.Cfg.RangedSneakMultiplier + (w.ShotsPerAction > 1 ? (w.ShotsPerAction - 1) * b.BaseDamage(w, 1) : 0);
                    bool ev = b.Events.Skip(_paFrom).Any(e => e.Type == EventType.SneakAttack && e.Amount == 1);
                    bool ok = ev && w.NightOwl && _paHp2 - _paT1.Hp == want && BattleView.DevLogHas(Loc.T("nightrun.skill.log_sneak_ranged", b.RangedSneakMul).TrimEnd('。', '.'));
                    return (ok ? "对" : "不对") + "：夜枭 " + w.NightOwl + "；偷袭事件 " + ev + "；掉血 " + (_paHp2 - _paT1.Hp) + "（预期 " + want + "）；" + _paNote;
                }
            });

            _steps.Add(new Step
            {
                Slug = "passive-sneak-owl-badge", Name = "夜枭消音 .22 瞄准一个没发现你的人（背后），选定他，不开枪",
                Look = "点他出的是'攻击 / 取消'小菜单（没发现你的人没有命中牌子）；菜单不出框；对错看核对行里的预览",
                Stage = () => PaSneakStage(true, false),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    string badge = BattleView.DevBadgeText ?? "";
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    WeaponSpec pw = b.Player.Hands[GunHand(b)].Weapon;
                    ShotPreview pv = b.PreviewShot(GunHand(b), _paT1);
                    bool ok = pw.NightOwl && pw.Suppressed > 0 && pv.Sneak && pv.SneakDamage == pv.Damage * b.Cfg.RangedSneakMultiplier;
                    return (ok ? "对" : "不对") + "：预览里算远程偷袭 " + pv.Sneak + "、第一发伤害 " + pv.SneakDamage + "（预期 True、" + pv.Damage * b.Cfg.RangedSneakMultiplier + "，夜枭）；消音标签 " + pw.Suppressed + "；" + _paNote;
                }
            });
            AddPassive2Steps();
        }

        private static string _paNote = "";





        private static bool PaSneakStage(bool owl, bool shoot)
        {
            {
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    string gone;
                    GameBridge.DevMakeRoom(out gone, true);
                    if (!owl)
                    {
                        if (!Gun22(b, true)) return false;
                        _paNote = "";
                    }
                    else
                    {

                        string why;
                        if (!RunSession.DevHoldGun(true, out why))
                        {
                            if (!Gun22(b, false)) return false;
                            string s2 = RunSession.DevLoadoutFitMod(1, Abilities.NightOwlId);
                            _paNote = s2;
                            b = Cur();
                            if (b == null || !b.Player.Hands[1].Weapon.NightOwl) return Fail("夜枭消音器没装上：" + s2);
                        }
                        else b.Player.AP = b.Cfg.ActionPoints;
                        if (b.Player.Hands[1].Weapon == null || !b.Player.Hands[1].Weapon.NightOwl) return Fail("右手那把消音枪装的不是夜枭");
                    }
                    DuGunsReady(b);
                    foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down)) { u.Mood = Mood.Hostile; if (u.Brain != null) PlanSure(b, u); }
                    Unit t = null;
                    Pos stand = new Pos(-1, -1);
                    foreach (Unit u in DuFoes(b))
                    {
                        for (int y = 0; y < b.Grid.H && t == null; y++)
                            for (int x = 0; x < b.Grid.W && t == null; x++)
                            {
                                Pos p = new Pos(x, y);
                                int d = b.Grid.RangeCells(p, u.Pos);
                                if (d < 2 || d > 4 || (p != b.Player.Pos && !Free(b, p)) || !b.CanSee(p, u.Pos)) continue;
                                t = u; stand = p;
                            }
                        if (t != null) break;
                    }
                    if (t == null) return Fail("找不到站位");
                    if (b.Player.Pos != stand) Teleport(b, stand);
                    t.Mood = Mood.Unaware;
                    t.Facing = DirUtil.Toward(stand, t.Pos, t.Facing);
                    t.Hp = t.MaxHp;
                    t.Armor = 0;
                    t.FeelsPain = false;
                    _paT1 = t;
                    _paHp2 = t.Hp;
                    _paFrom = b.Events.Count;
                    bool sneak = b.RangedSneak(b.Player.Hands[GunHand(b)].Weapon, t);
                    if (owl && !sneak) return Fail("摆好了，规则里却不算偷袭");
                    if (!owl && sneak) return Fail("普通消音器，规则里却算偷袭");
                    BattleView.DevReset();
                    if (!shoot)
                    {
                        BattleView.DevSelectHand(GunHand(b));


                        BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                        BattleView.DevSettle();
                        return true;
                    }
                    bool shot = PaShootSure(b, t);
                    PaRestoreHit(b);
                    if (!shot) return false;
                    BattleView.DevSettle();
                    return true;
                }
            }
        }



        private static void AddPassive2Steps()
        {
            SkCheck("passive2-tips", "握把凝胶和能放两件的东西的'[夜行]'词条（叠不叠加那一行；每行不超过 22 个字）", () =>
            {
                RulesConfig c = RunSession.Config;
                var want = new Dictionary<string, string[]>
                {
                    { Abilities.GripGelId, new[] { "监视、齐射、抵近的体力 -" + c.GripGelStamina, Loc.T("nightrun.skill.tip_gel_stack") } },
                    { "mag_22", new[] { "置于辅助格时：换弹 -" + c.SpareMagReload, "所有枪命中 -" + c.SpareMagHitPenalty } },
                    { "mag_10mm_smg_box", new[] { "置于辅助格时：换弹 -" + c.SpareMagReload, "所有枪命中 -" + c.SpareMagHitPenalty } },
                    { Abilities.StockId, new[] { Loc.T("nightrun.skill.tip_stock", c.StockBurstPct) } },
                    { Abilities.GripId, new[] { "瞄准不因受伤失效" } },
                };

                string no = Loc.T("nightrun.tip.stack_no"), yes = Loc.T("nightrun.tip.stack_yes");
                foreach (string id in new[] { "mag_22", "mag_10mm_smg_box", Abilities.StockId, Abilities.GripId })
                    want[id] = want[id].Concat(new[] { no }).ToArray();
                foreach (string id in new[] { Abilities.FlashlightId, "combat_knife", "combat_machete", Abilities.CrowbarId, Abilities.PipeId,
                    Abilities.ZeroChewId, Abilities.EnergyDrinkId, Abilities.BipodId, "small_pistol_ammo_p", "heavy_pistol_ammo_p", Abilities.FabricId, Abilities.CartelPillboxId })
                    want[id] = new[] { no };
                want[Abilities.LaserId] = new[] { Loc.T("nightrun.tip.stack_no_device") };
                want[Abilities.ArmorLiningId] = new[] { Loc.T("nightrun.tip.armor_scale"), Loc.T("nightrun.tip.armor_fixed") };
                want[Abilities.RatGuardId] = new[] { Loc.T("nightrun.tip.armor_guard_nofix") };
                var bad = new List<string>();
                foreach (KeyValuePair<string, string[]> kv in want)
                {
                    GameItem it = GameBridge.DevSpawnLoose(kv.Key);
                    if (it == null) { bad.Add(kv.Key + " 生成失败"); continue; }
                    string t = GameBridge.DevTooltipText(it);
                    string prob = TipProblem(t);
                    if (prob != null) bad.Add(kv.Key + prob);
                    foreach (string w in kv.Value) if (!t.Contains(w)) bad.Add(kv.Key + " 缺 '" + w + "'");
                    _index.AppendLine("    " + kv.Key + "：" + Flat(t));
                    GraphUtils.DestroyIfUnplaced(it, "nightrun.dev");
                }
                return bad.Count == 0 ? "对：" + want.Count + " 件都有该有的行、每行不超过 22 个字" : "不对：" + string.Join("；", bad.ToArray());
            });
            SkCheck("passive2-put", "回路线图：.22 弹匣、前握把放进两个辅助格", () =>
            {
                RunSession.DevAbandonRoom();
                if (PaPut(0, "mag_22") == null || PaPut(1, Abilities.GripId) == null) return null;
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.Passives == (Passive.Mag22 | Passive.Grip);
                return (ok ? "对" : "不对") + "：被动 " + (st != null ? st.Passives.ToString() : "?") + "（预期 Mag22, Grip）";
            });
            PaTipStep("passive2-mag-tip", ".22 弹匣", 0, "'[夜行] 置于装备窗口的辅助格'下面：'置于辅助格时：换弹 -1 行动点'，灰字'所有枪命中 -5；装在枪上时照旧'；字不出框",
                "置于辅助格时：换弹 -" + RunSession.Config.SpareMagReload, "所有枪命中 -" + RunSession.Config.SpareMagHitPenalty);

            ExpEnter("den-clear-1", "冲刺、备用弹匣、前握把、飘字");
            _steps.Add(new Step
            {
                Slug = "passive2-sprint", Name = "没穿护甲：点底栏锈橙框里的'冲刺'",
                Look = "锈橙框里冲刺按钮按下的样子；右栏小块'冲刺 ×2'；记录'冲刺：本回合接下来 2 次移动不消耗行动点。'；行动点少 1、体力少 2",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!b.NoArmorWorn) return Fail("身上穿着护甲");
                    DuHostile(b);
                    BattleView.DevReset();
                    if (!BattleView.DevPickSkill("sprint")) return Fail("底栏没有冲刺按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string rows = BattleView.DevSkillMenuRows;
                    bool ok = b.Player.SprintMoves == b.Cfg.SprintFreeMoves && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.SprintCost && b.Player.Stamina == b.Cfg.StaminaMax - b.Cfg.SprintStamina
                              && rows.Contains("冲刺（" + b.Cfg.SprintCost + " 行动点，体力 " + b.Cfg.SprintStamina + "） 亮 按下") && BattleView.DevLogHas("冲刺：本回合");
                    return (ok ? "对" : "不对") + "：不花点的移动 " + b.Player.SprintMoves + "；行动点 " + b.Player.AP + "；体力 " + b.Player.Stamina + "；按钮 '" + rows + "'";
                }
            });
            SkCheck("passive2-sprint-move", "冲刺后走一步：行动点不少", () =>
            {
                Battle b = Cur();
                if (b == null) return null;
                int ap = b.Player.AP, left = b.Player.SprintMoves;
                Pos dest = new Pos(-1, -1);
                foreach (Pos c in b.ReachableCells(1)) { dest = c; break; }
                if (dest.X < 0) { _why = "走不出去"; return null; }
                BattleView.DevDo(BattleAction.Move(dest));
                BattleView.DevSettle();
                bool ok = b.Player.AP == ap && b.Player.SprintMoves == left - 1 && b.Player.Pos == dest;
                return (ok ? "对" : "不对") + "：行动点 " + ap + " → " + b.Player.AP + "；不花点的移动 " + left + " → " + b.Player.SprintMoves;
            }, 0.5f);
            _steps.Add(new Step
            {
                Slug = "passive2-mag", Name = "右手 .22、辅助格里有 .22 弹匣：弹匣打空，选定一个人",
                Look = "命中牌子灰字一行里'备用弹匣 -5'；右手那一块换弹小按钮讲解写的花费比平常少 1",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!Gun22(b, false)) return false;
                    int h = GunHand(b);
                    DuHostile(b);
                    Unit t = PaSpotSeeing(b);
                    if (t == null) return false;
                    _paT1 = t;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(h);
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    int h = GunHand(b);
                    WeaponSpec w = b.Player.Hands[h].Weapon;
                    string badge = BattleView.DevBadgeText ?? "";
                    bool ok = b.SpareMagOn(w) && b.ReloadCostOf(w) == Math.Max(0, w.ReloadCost - b.Cfg.SpareMagReload) && badge.Contains("备用弹匣 -" + b.Cfg.SpareMagHitPenalty);
                    return (ok ? "对" : "不对") + "：辅助格有弹匣 " + b.SpareMagOn(w) + "；换弹 " + w.ReloadCost + " → " + b.ReloadCostOf(w) + "；牌子 '" + badge + "'";
                }
            });
            SkCheck("passive2-reload", "弹匣打空后换弹：花的点数是少了 1 的那个数", () =>
            {
                Battle b = Cur();
                if (b == null) return null;
                int h = GunHand(b);
                HeldItem held = b.Player.Hands[h];
                held.Loaded = 0;
                int key = AmmoKeys.Key(held.Weapon.Caliber, held.Rounds), have;
                b.Player.Ammo.TryGetValue(key, out have);
                if (have <= 0) b.Player.Ammo[key] = 1;
                b.Player.AP = b.Cfg.ActionPoints;
                int want = b.ReloadCostOf(held.Weapon);
                BattleView.DevDo(BattleAction.Reload(h));
                BattleView.DevSettle();
                bool ok = held.Loaded > 0 && b.Player.AP == b.Cfg.ActionPoints - want && want == Math.Max(0, held.Weapon.ReloadCost - b.Cfg.SpareMagReload);
                return (ok ? "对" : "不对") + "：换弹花了 " + (b.Cfg.ActionPoints - b.Player.AP) + " 点（平常 " + held.Weapon.ReloadCost + "，预期 " + want + "）";
            }, 0.5f);
            SkCheck("passive2-grip", "前握把在辅助格：瞄准后挨一下，瞄准还在", () =>
            {
                Battle b = Cur();
                if (b == null) return null;
                if (!DuReady(b)) return null;
                int h = GunHand(b);
                b.Player.FreeAimsUsed = 0;
                b.Player.Hands[h].Weapon.FreeAims = Weapons.FreeAimsFor(b.Cfg, 70);
                if (!DuBeside(b, false, (t, s) => true)) return null;
                foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down && x != _duT1)) { u.StunTurns = 1; u.Intent = new Intent { Kind = IntentKind.Stunned }; }
                _duT1.AttackHit = 1000; _duT1.AttackDamage = 10;
                ForceCard(b, _duT1, CardKind.Pursue);
                PlanSure(b, _duT1);
                b.Player.Stamina = Math.Max(b.Player.Stamina, b.Cfg.AimStamina);
                BattleView.DevDo(BattleAction.Aim(h));
                BattleView.DevSettle();
                int hp = b.Player.Hp, oldMax = b.Cfg.HitMax;
                b.Cfg.HitMax = 100;
                try { BattleView.DevDo(BattleAction.EndTurn()); }
                finally { b.Cfg.HitMax = oldMax; }
                BattleView.DevSettle();
                bool ok = b.Player.Hp < hp && b.Player.Aimed;
                return (ok ? "对" : "不对") + "：生命 " + hp + " → " + b.Player.Hp + "；瞄准还在 " + b.Player.Aimed;
            }, 1.5f);
            _steps.Add(new Step
            {
                Slug = "passive2-float-top", Name = "你挪到地图最上面一排，瞄准（连拍看'已瞄准'飘字）",
                Look = "'已瞄准'飘字整个在地图里面（原来最上面一排会被地图上沿切掉）",
                Frames = 10, IntervalMs = 60,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    b.Player.Aimed = false; b.Player.AimStacks = 0;
                    b.Player.Stamina = Math.Max(b.Player.Stamina, b.Cfg.AimStamina);
                    Pos top = new Pos(-1, -1);
                    for (int y = 0; y < b.Grid.H && top.X < 0; y++)
                        for (int x = 0; x < b.Grid.W && top.X < 0; x++)
                        {
                            Pos p = new Pos(x, y);
                            if (p == b.Player.Pos || Free(b, p)) top = p;
                        }
                    if (top.X < 0) return Fail("找不到最上面一排的空格");
                    if (top != b.Player.Pos) Teleport(b, top);
                    BattleView.DevReset();
                    BattleView.DevSelectHand(h);
                    _paFrom = Floater.DevClamped;
                    return true;
                },
                Act = () => { Battle b = Cur(); return b != null && BattleView.DevDo(BattleAction.Aim(GunHand(b))); },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool ok = Floater.DevClamped > _paFrom;
                    return (ok ? "对" : "不对") + "：你站 " + b.Player.Pos + "；夹回地图里的飘字 " + (Floater.DevClamped - _paFrom) + " 个（预期至少 1）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "passive3-melee-aim", Name = "左手菜刀，一个人贴着你：瞄准，再选中他（还没确认）",
                Look = "右栏状态小块'已瞄准（左手）'，第一行写'下一次近战命中 ×1.2、伤害 ×4/3'；他头顶命中牌子大字'近战 N%'，灰字里'瞄准 ×120% +17'；行动点少 1、体力少 1；字不出框",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    string why = "";
                    bool held = false;
                    for (int k = 0; k < 4 && !held; k++)
                    {
                        held = RunSession.DevHoldMelee("kitchen_knife", 0, out why);
                        string gone;
                        if (!held && ((!why.StartsWith("地面放不下") && !why.Contains("拿不出来")) || !GameBridge.DevMakeRoom(out gone, true))) break;
                    }
                    if (!held) return Fail("右手拿不到菜刀：" + why);
                    b.Player.Aimed = false; b.Player.AimStacks = 0;
                    if (!DuBeside(b, false, (t, s) => true)) return false;
                    DuHostile(b);
                    DuReady(b);
                    BattleView.DevReset();
                    if (BattleView.DevSelectHand(0) != 0) return Fail("换不到左手");
                    _paFrom = b.Player.AP; _paStamina = b.Player.Stamina;
                    if (!BattleView.DevDo(BattleAction.Aim(0))) return Fail("瞄准没成");
                    BattleView.DevSettle();
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null) return "不对：房间没了";
                    RulesConfig c = b.Cfg;
                    string badge = BattleView.DevBadgeText ?? "", tags = BattleView.DevTags, chips = BattleView.DevChipNames;
                    bool ok = b.Player.Aimed && b.Player.AimedHand == 0 && b.Player.AP == _paFrom - c.CostOther && b.Player.Stamina == _paStamina - c.AimStamina
                              && badge.Replace("<nobr>", "").Replace("</nobr>", "").Contains("瞄准 ×" + Battle.AimHitMulText(c, 1) + " +" + (Battle.AimedHit(c, c.MeleeHit, 1) - c.MeleeHit)) && tags.Contains(Loc.T("nightrun.status.aimed_melee_left_tip", Battle.AimHitMulText(c, 1), Battle.AimDamageMulText(c, 1))) && chips.Contains("已瞄准");
                    return (ok ? "对" : "不对") + "：瞄着右手 " + b.Player.Aimed + "；行动点 " + _paFrom + " → " + b.Player.AP + "；体力 " + _paStamina + " → " + b.Player.Stamina + "；牌子 '" + badge + "'；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive3-melee-hit", Name = "确认：用这把刀砍他一下",
                Look = "记录'已瞄准：下一次近战命中 ×1.2，伤害 ×4/3。'之后是'近战击中小偷N。'和伤害；右栏'已瞄准'小块没了；行动点再少 2",
                LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null) return Fail("没选好人");
                    _duFrom = b.Events.Count;
                    int oh = b.Cfg.HitMin, ox = b.Cfg.HitMax;
                    b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
                    PaNoCrit(b);
                    try { BattleView.DevDo(BattleAction.Melee(0, _duT1.Id)); }
                    finally { b.Cfg.HitMin = oh; b.Cfg.HitMax = ox; PaRestoreCrit(b); }
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null) return "不对：房间没了";
                    RulesConfig c = b.Cfg;
                    WeaponSpec w = b.WeaponInHand(0);
                    var dmg = b.Events.Skip(_duFrom).Where(e => e.Type == EventType.Damaged && e.UnitId == _duT1.Id).ToList();
                    int want = w != null ? b.ArmorCut(b.AimedDamage(w.Damage, 1, 0), _duT1) : -1;
                    bool ok = !b.Player.Aimed && b.Player.AP == _paFrom - c.CostOther - c.CostAttack && dmg.Count == 1 && dmg[0].Amount == want && !BattleView.DevChipNames.Contains("已瞄准");
                    return (ok ? "对" : "不对") + "：瞄准用掉了 " + !b.Player.Aimed + "；行动点 " + _paFrom + " → " + b.Player.AP + "；他掉 " + (dmg.Count > 0 ? dmg[0].Amount.ToString() : "—") + "（预期 " + want + " = 刀 " + (w != null ? w.Damage : 0) + " 瞄准后 " + (w != null ? b.AimedDamage(w.Damage, 1, 0) : 0) + " 减护甲）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "passive3-sprint-hitrun", Name = "没穿护甲：冲刺 → 贴上那个人 → 砍一刀 → 撤出来",
                Look = "你停在离他 2 格以外（撤出来了）；记录依次'冲刺''近战……'；行动点 3 → 0、体力 −2（冲刺）；右栏体力条少 2 格",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    b.Player.Aimed = false; b.Player.AimStacks = 0;
                    if (!b.NoArmorWorn) return Fail("身上穿着护甲");
                    DuHostile(b);

                    BattleView.DevReset();
                    Unit t = DuFoes(b).FirstOrDefault();
                    if (t == null) return Fail("场上没人");

                    Pos near = new Pos(-1, -1), at = new Pos(-1, -1);
                    foreach (Pos p in b.ReachableCells(b.Cfg.MoveCellsNoArmor))
                    {
                        if (!Free(b, p) || b.Grid.RangeCells(b.Player.Pos, p) < 2) continue;
                        foreach (Pos q in b.Grid.Steps.Select(s => new Pos(p.X + s.X, p.Y + s.Y)))
                            if (b.Grid.InBounds(q) && Free(b, q) && q != b.Player.Pos && !b.Grid.Adjacent(b.Player.Pos, q) && b.Grid.Adjacent(p, q)) { near = p; at = q; break; }
                        if (near.X >= 0) break;
                    }
                    if (near.X < 0) return Fail("找不到能摆人的格子");
                    t.Pos = at;
                    t.Hp = t.MaxHp;
                    _duT1 = t;
                    _paFrom = b.Player.AP; _paStamina = b.Player.Stamina;
                    Pos start = b.Player.Pos;
                    _paT1 = t;
                    if (!BattleView.DevPickSkill("sprint")) return Fail("底栏没有冲刺按钮");
                    if (!BattleView.DevDo(BattleAction.Move(near))) return Fail("贴不上去");
                    if (!BattleView.DevDo(BattleAction.Melee(-1, t.Id))) return Fail("砍不了：" + b.Player.AP + " 点");
                    _paHp2 = b.MoveCost();
                    Pos back = start;
                    bool free = false;
                    foreach (Pos p in b.ReachableCells(b.Cfg.MoveCellsNoArmor)) if (!b.Grid.Adjacent(p, t.Pos) && b.Grid.RangeCells(p, t.Pos) >= 2 && Free(b, p)) { back = p; free = true; break; }
                    if (!free) return Fail("没有能撤出去的格子");
                    if (!BattleView.DevDo(BattleAction.Move(back))) return Fail("撤不出来（行动点 " + b.Player.AP + "，这一步要 " + _paHp2 + "）");
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _paT1 == null) return "不对：房间没了";
                    RulesConfig c = b.Cfg;
                    bool away = !b.Grid.Adjacent(b.Player.Pos, _paT1.Pos);
                    bool ok = away && b.Player.AP == 0 && _paHp2 == 0 && b.Player.Stamina == _paStamina - c.SprintStamina && b.Player.SprintMoves == 0 && b.Events.Any(e => e.Type == EventType.MeleeHit || e.Type == EventType.MeleeMiss);
                    return (ok ? "对" : "不对") + "：撤出来了 " + away + "；行动点 " + _paFrom + " → " + b.Player.AP + "（预期 0）；体力 " + _paStamina + " → " + b.Player.Stamina + "；砍完贴着他再走一步要 " + _paHp2 + " 点（预期 0）；你在 " + b.Player.Pos;
                }
            });


            _steps.Add(new Step
            {
                Slug = "passive-loadout-panel", Name = "战斗中打开开发配装面板",
                Look = "左边一个'开发配装'窗口：顶上两行写两只手、辅助格、护甲、行动点；'放到'下拉框和'格子里原来的直接收走'；七个分页（枪、近战、枪配件、弹药、辅助格、护甲、消耗品）；底下四个按钮；不压住战斗画面的右栏",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevSettle();
                    BattleView.DevReset();
                    DevLoadout.Open();
                    return DevLoadout.IsOpen || Fail("面板没开出来");
                },
                Check = () => (DevLoadout.IsOpen ? "对" : "不对") + "：面板开着 " + DevLoadout.IsOpen + "；状态 '" + RunSession.DevLoadoutStatus().Replace("\n", " / ") + "'"
            });
            _steps.Add(new Step
            {
                Slug = "passive-loadout-smg", Name = "用面板：右手换成冲锋枪（原来那件直接收走），再给它装上前握把",
                Look = "右栏右手写'和平使者'；左边装备窗口右手格是冲锋枪、上面挂着前握把；面板上一行'… 装上了 grip'；行动点没变",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!DevLoadout.IsOpen) DevLoadout.Open();
                    b.Player.AP = b.Cfg.ActionPoints;
                    _paFrom = b.Player.AP;
                    string put = DevLoadout.DevClick("smg", 1, 1, true);

                    if (put.Contains("放不下")) { _paTip = RunSession.DevLoadoutClearGround(); put = DevLoadout.DevClick("smg", 1, 1, true); }
                    if (!put.StartsWith("已放到")) return Fail("放不上：" + put);
                    DevLoadout.DevFit(1, Abilities.GripId);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    GameItem right = GearWindow.ItemIn(1);
                    List<string> mods = GameBridge.DevModsOn(right);
                    HeldItem h = b.Player.Hands[1];
                    bool ok = right != null && right.identifier == "smg" && mods.Contains(Abilities.GripId) && h != null && h.Weapon != null && h.Weapon.Smg && b.Player.AP == _paFrom;
                    return (ok ? "对" : "不对") + "：右手格 " + (right != null ? right.identifier : "空") + "，配件 " + string.Join("、", mods.ToArray()) + "；规则里右手冲锋枪 " + (h != null && h.Weapon != null && h.Weapon.Smg)
                         + "；行动点 " + _paFrom + " → " + b.Player.AP + "；面板 '" + DevLoadout.Last + "'" + (_paTip != null && _paTip.StartsWith("地面收走") ? "；先清空地面：" + _paTip : "");
                }
            });
            _steps.Add(new Step { Slug = "passive-loadout-close", Name = "关上配装面板（不截图）", Shot = false, Stage = () => { DevLoadout.Close(); return true; } });
        }
    }
}
#endif
