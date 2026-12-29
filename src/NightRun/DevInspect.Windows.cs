#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System;
using NightRun.Rules;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static void AddBoardWinSteps()
        {
            _steps.Add(new Step
            {
                Slug = "board-rat", Name = "目标板，选中鼠患储藏区（最左边的站，浮窗靠左）",
                Look = "剖面图：上层区、中层区、下层区三层，左边写层名；上层区左边一个站'上层区储藏室'，灰主线从它竖着下来、串起下层区四个米白站圈，鼠患储藏区站心青色、站牌青框青字；"
                     + "浮窗在上层区、中层区那片：标题条'鼠患储藏区'、左边老鼠图一块、右边情报七行，一根青线从站连上去；浮窗没出图、没压住站牌",
                Stage = () =>
                {
                    _room = "win";
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板（不在夜行地点？）");
                    if (!RunSession.DevBoardSelect(Sites.RatId)) return Fail("目标板选不了鼠患储藏区");
                    return true;
                },
                Check = () => BoardMapCheck(Sites.ById(Sites.RatId).Name)
            });
            _steps.Add(new Step
            {
                Slug = "board-den", Name = "目标板，三个地点、选中贼窝",
                Look = "深紫灰标题栏（外圈青框）'夜行'、没有 X；左边'地点'一块是空间站剖面图（上层区、中层区、下层区），上层区储藏室的站在上层区、另四个站在下层区，"
                     + "贼窝（最右边的站）站心青色、站牌青框青字；浮窗靠右：贼窝图一块、人员 / 威胁 / 战利品 / 戒备 / 今晚 / 挑战六行隔行深浅；最下面一排青底'出发'、'挑战'；"
                     + "右边'保险'（本次 … 未投保、黄字、上次的装备）、'枪械保养'（带着枪时），没有'饱食和水分'；右下'今晚不外出'；窗口底边没压住下面的装备、地面窗口",
                Stage = () =>
                {
                    _room = "win";
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板（不在夜行地点？）");
                    if (!RunSession.DevBoardSelect(Sites.DenId)) return Fail("目标板选不了贼窝");
                    return true;
                },
                Check = () => { string m = BoardMapCheck(Sites.ById(Sites.DenId).Name); string b = BoardCheck(); return (m.StartsWith("对") && b.StartsWith("对") ? "对" : "不对") + "：" + m + "｜" + b; }
            });
            _steps.Add(new Step
            {
                Slug = "board-upper", Name = "目标板，选中上层区储藏室（站在上层区，浮窗在它右边）",
                Look = "上层区储藏室的站和站牌在最上面那一条（层名'上层区'下面），站心青色、站牌青框青字，一根青线从站牌右边横着连到浮窗；浮窗没压住这块站牌；下层区四块站牌都在、不互相压",
                Stage = () =>
                {
                    _room = "win";
                    TargetBoard.DevShowSite = Sites.UpperId;
                    TargetBoard.ForgetTonight();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板（不在夜行地点？）");
                    if (!RunSession.DevBoardSelect(Sites.UpperId)) return Fail("目标板选不了上层区储藏室");
                    return true;
                },
                Check = () => { string m = BoardMapCheck(Sites.ById(Sites.UpperId).Name); TargetBoard.DevShowSite = null; TargetBoard.ForgetTonight(); return m; }
            });

            foreach (string siteId in new[] { Sites.ScavId, Sites.CartelId })
            {
                string id = siteId;
                bool scav = id == Sites.ScavId;
                _steps.Add(new Step
                {
                    Slug = scav ? "board-scav" : "board-cartel", Name = "目标板，选中" + (scav ? "拾荒客营地" : "卡特尔散货点"),
                    Look = "浮窗地点名下面单独一段写这是什么地方，下面是地点图和情报几行；浮窗没出图、没压住选中的站牌，字没出框",
                    Stage = () =>
                    {
                        _room = "win";
                        if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板（不在夜行地点？）");
                        if (!RunSession.DevBoardSelect(id)) return Fail("目标板选不了 " + id);
                        return true;
                    },
                    Check = () => BoardMapCheck(Sites.ById(id).Name)
                });
            }
            _steps.Add(new Step
            {
                Slug = "board-den-again", Name = "目标板，回到选中贼窝（下一步要指'出发'）",
                Look = "和 board-den 一样",
                Stage = () => RunSession.DevStage("board", 0) && RunSession.DevBoardSelect(Sites.DenId),
                Check = () => BoardMapCheck(Sites.ById(Sites.DenId).Name)
            });

            foreach (bool pinned in new[] { false, true })
            {
                bool isPinned = pinned;
                _steps.Add(new Step
                {
                    Slug = isPinned ? "board-manyguns-pinned" : "board-manyguns", Pause = 2.5f,
                    Name = "看板 544：清单里 40 把枪，背包" + (isPinned ? "常驻" : "收起"),
                    Look = "整个'夜行'窗口在屏幕里、没压住背包窗口，字和平时差不多大，'出发'看得见；'枪械保养'只列一页，右下有'下一页（1/N）'",
                    Stage = () =>
                    {
                        RunSession.DevCarePad = 40;
                        if (!BagDock.Setting) BagDock.SetSetting(true);
                        bool cleared;
                        ProbeLog.Line("[win-board] " + RunSession.DevClearGroundAll(true, out cleared));
                        string why;
                        if (!RunSession.DevHoldGunId("shotgun", "“壁垒”霰弹枪", out why)) return Fail("右手拿不上霰弹枪：" + why);
                        if (!RunSession.DevStage("board", 0) || !RunSession.DevBoardSelect(Sites.DenId)) return Fail("摆不出目标板");
                        if ((BagDock.Current == BagDock.Mode.Collapsed) == isPinned) KeyBinds.Dispatch(KeyBinds.Bag, "无人测试");
                        return true;
                    },
                    Check = () => BoardManyCheck()
                });
            }
            _steps.Add(new Step
            {
                Slug = "board-manyguns-page", Name = "看板 544：点'下一页'", Pause = 2.0f,
                Look = "页码变成第 2 页，窗口还在屏幕里",
                Stage = () =>
                {
                    if (TargetBoard.DevNextPage == null) return Fail("没有'下一页'");
                    TargetBoard.DevNextPage();
                    return true;
                },
                Check = () =>
                {
                    string r = BoardManyCheck();
                    bool second = TargetBoard.DevPage.StartsWith("第 2/");
                    RunSession.DevCarePad = 0;
                    return (r.StartsWith("对") && second ? "对" : "不对") + "。" + TargetBoard.DevPage + "｜" + r;
                }
            });
        }


        private static string BoardManyCheck()
        {
            bool clear;
            string screen = TargetBoard.DevScreen(out clear);
            int shown = RunSession.DevCareShown.Count;
            bool ok = clear && TargetBoard.DevFits && TargetBoard.DevScale > 0.75f && shown > 0 && shown < 40;
            return (ok ? "对" : "不对") + "：列了 " + shown + " 行，" + TargetBoard.DevScaleLine + "，没压背包 " + clear + "；" + TargetBoard.DevLayout + "；" + screen;
        }


        private static string BoardMapCheck(string name)
        {
            int sites = 0;
            bool sel = false;
            foreach (string s in TargetBoard.DevTexts)
            {
                if (s.StartsWith("卡片 ")) sites++;
                if (s.StartsWith("卡片 " + name + "（选中）")) sel = true;
            }
            string f = TargetBoard.DevFloat;
            bool clearOfStation = f.Contains("浮窗没压住选中的站");
            bool fits = !TargetBoard.DevLayout.Contains("!!") && TargetBoard.DevFits;
            bool decks = f.Contains("上层区 1 站，站都在自己那一层");
            LocationCard sc = TargetBoard.Selected;
            bool story = sc != null && TargetBoard.DevTexts.Contains("情报 背景｜" + sc.Story) && !sc.Story.StartsWith("nightrun.");
            f += story ? "；背景那一段画了" : "；!! 没画背景那一段";
            bool ok = sites == 5 && sel && clearOfStation && decks && fits && story;
            return (ok ? "对" : "不对") + "：站 " + sites + " 个（预期 5，看板 276 起没轮到的也画），选中" + name + " " + sel + "；" + f + "；内容在分区里、没压背包 " + fits + "（" + TargetBoard.DevLayout + "）";
        }


        private static string BoardCheck()
        {
            List<string> t = TargetBoard.DevTexts;
            int cards = 0;
            bool den = false, needs = false, ins = false, hint = false;
            foreach (string s in t)
            {
                if (s.StartsWith("卡片 ")) cards++;
                if (s.StartsWith("卡片 " + Sites.ById(Sites.DenId).Name + "（选中）")) den = true;

                if (s.Contains("饱食和水分") && !s.StartsWith("回应 ") && !s.StartsWith("情报 威胁")) needs = true;
                if (s == "块 " + Loc.T("nightrun.run.insurance")) ins = true;
                if (s.Contains("双击")) hint = true;
            }
            bool clear;
            string screen = TargetBoard.DevScreen(out clear);
            string layout = TargetBoard.DevLayout;
            bool fits = !layout.Contains("!!") && TargetBoard.DevFits;
            bool ok = cards == 5 && den && !needs && ins && !hint && clear && fits;
            return (ok ? "对" : "不对") + "：卡片 " + cards + " 张（预期 5），选中贼窝 " + den + "，有'保险'一块 " + ins + "，有'饱食和水分' " + needs + "（预期 False），有'双击…'的字 " + hint + "（预期 False）；"
                 + layout + "；" + screen + "，没压住背包窗口 " + clear + "；画了：" + string.Join(" / ", t.ToArray());
        }


        private static string BoardNeedsBlockLeft()
        {
            foreach (string s in TargetBoard.DevTexts)
                if (!s.StartsWith("回应 ") && !s.StartsWith("情报 威胁") && (s.Contains("饱食和水分") || s.Contains("双击食物"))) return "目标板上还有'" + s + "'";
            return "";
        }


        private static bool BoardSays(string text)
        {
            foreach (string s in TargetBoard.DevTexts) if (s == "回应 " + text) return true;
            return false;
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly Dictionary<WeaponSpec, int> _sumCare = new Dictionary<WeaponSpec, int>();

        private static void AddSummaryWinSteps()
        {
            _steps.Add(new Step
            {
                Slug = "summary-den", Name = "结算窗口（摆出来的），贼窝撤离：赏金 2 名、伤势 +2、带着的枪保养度摆成不满",
                Look = "深紫灰标题栏（外圈青框）'撤离'；左边'结果'：贼窝地点图（原大小、不糊）、完成房间 2 间 / 剩余生命一行一条隔行深浅（没有'搜到的物品'那一行），手上没有货时下面不出'放入背包或口袋'那行灰字；"
                     + "右边'伤势'（本次 … 受到一次轻伤、伤势 … +2，当前 3、黄字一句）、'声望'（下层区、治安部、治安部赏金三行，一行灰字协助抓捕小偷 2 名）、'枪械保养'（每把枪一行，不满的黄字，有零件时行尾'清理'）；"
                     + "'返回店铺'在右下、底边和左边那块对齐；窗口底边贴着地面窗口、没有一道背景，右边和地面窗口右边对齐；字没有压出块外",
                Stage = () =>
                {
                    _room = "win";
                    _sumCare.Clear();
                    int n = 0;
                    foreach (HandOption o in RunSession.DevCareGuns())
                    {
                        if (o == null || o.Held == null || o.Held.Weapon == null || _sumCare.ContainsKey(o.Held.Weapon)) continue;
                        _sumCare[o.Held.Weapon] = o.Held.Weapon.Care;
                        o.Held.Weapon.Care = n++ == 0 ? 640 : 1000;
                    }
                    _note = "摆的：小偷 2 名、伤势 +2" + (n > 0 ? "、第一把枪保养度 64%" : "、没带枪");
                    return RunSession.DevStage("summary", 1) || Fail("摆不出结算窗口");
                },
                Check = () => SummaryCheck(true)
            });
            _steps.Add(new Step
            {
                Slug = "summary-down", Name = "结算窗口（摆出来的），倒下",
                Look = "标题栏'倒下'；'结果'里完成房间 2 间、搜到的物品'3 件，已全部丢失'（红）、保险'未投保'（红）、携带的物品'2 件，已丢失'（红）；右边伤势、声望照旧；底边贴着地面窗口",
                Stage = () => RunSession.DevStage("summary_down", 0) || Fail("摆不出结算窗口"),
                Check = () => SummaryCheck(false)
            });

            foreach (bool down in new[] { true, false })
            {
                bool isDown = down;
                _steps.Add(new Step
                {
                    Slug = isDown ? "summary-down-collapsed" : "summary-den-collapsed", Pause = 2.5f,
                    Name = "看板 308：背包收起时的" + (isDown ? "'倒下'" : "'撤离'") + "窗口",
                    Look = "地面窗口收着；结算窗口在屏幕正中，上下空得一样多，底排有'背包''返回店铺'",
                    Stage = () =>
                    {
                        if (!BagDock.Setting) BagDock.SetSetting(true);
                        if (!RunSession.DevStage(isDown ? "summary_down" : "summary", isDown ? 0 : 1)) return Fail("摆不出结算窗口");
                        if (BagDock.Current != BagDock.Mode.Collapsed) KeyBinds.Dispatch(KeyBinds.Bag, "无人测试");
                        return true;
                    },
                    Check = () =>
                    {
                        bool ok;
                        string geom = SummaryView.DevGeom(out ok);
                        bool collapsed = BagDock.Current == BagDock.Mode.Collapsed && geom.Contains("上下居中");
                        return (ok && collapsed ? "对" : "不对") + "。位置：" + geom;
                    }
                });
            }
            _steps.Add(new Step
            {
                Slug = "summary-reopen", Name = "看板 308：再按背包，窗口回到贴着地面窗口顶边", Pause = 2.5f, Shot = false,
                Stage = () => { KeyBinds.Dispatch(KeyBinds.Bag, "无人测试"); return true; },
                Check = () =>
                {
                    bool ok;
                    string geom = SummaryView.DevGeom(out ok);
                    return (ok && geom.Contains("底边贴着地面窗口顶边") ? "对" : "不对") + "。位置：" + geom;
                }
            });

            _steps.Add(new Step
            {
                Slug = "summary-widebag", Name = "看板 049：背大背包、右手霰弹枪（下面那一排顶到屏幕右边），结算窗口不能飘到右边", Pause = 2.5f,
                Look = "'撤离'窗口左右居中（或更靠左），不贴屏幕右边；底边仍贴着地面窗口顶边",
                Stage = () =>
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
                    bool cleared;
                    ProbeLog.Line("[win-summary] " + RunSession.DevClearGroundAll(true, out cleared));
                    string why;
                    if (!RunSession.DevHoldGunId("shotgun", "“壁垒”霰弹枪", out why)) return Fail("右手拿不上霰弹枪：" + why);
                    return RunSession.DevStage("summary", 1) || Fail("摆不出结算窗口");
                },
                Check = () =>
                {
                    bool ok;
                    string geom = SummaryView.DevGeom(out ok);
                    return (ok ? "对" : "不对") + "。位置：" + geom;
                }
            });
            _steps.Add(new Step
            {
                Slug = "summary-split", Name = "看板 049：模拟《更大的地面》拆开外出窗口，结算窗口左右居中", Pause = 2.5f,
                Look = "'撤离'窗口左右居中，不贴屏幕左边",
                Stage = () =>
                {
                    BagDock.DevSplit = BagDock.Bag;
                    return RunSession.DevStage("summary", 1) || Fail("摆不出结算窗口");
                },
                Check = () =>
                {
                    bool ok;
                    string geom = SummaryView.DevGeom(out ok);
                    bool mid = BagDock.Split && geom.StartsWith("窗口 x 410–1510");
                    BagDock.DevSplit = null;
                    return (mid ? "对" : "不对") + "。位置：" + geom;
                }
            });

            foreach (bool pinned in new[] { false, true })
            {
                bool isPinned = pinned;
                _steps.Add(new Step
                {
                    Slug = isPinned ? "summary-manyguns-pinned" : "summary-manyguns", Pause = 2.5f,
                    Name = "看板 532：清单里 30 把枪，背包" + (isPinned ? "常驻" : "收起"),
                    Look = "整个'撤离'窗口在屏幕里，'返回店铺'看得见；'枪械保养'只列一页，右下有'下一页（1/N）'，字和按钮不压不出框",
                    Stage = () =>
                    {
                        RunSession.DevCarePad = 30;
                        if (!BagDock.Setting) BagDock.SetSetting(true);
                        if (!RunSession.DevStage("summary", 1)) return Fail("摆不出结算窗口");
                        if ((BagDock.Current == BagDock.Mode.Collapsed) == isPinned) KeyBinds.Dispatch(KeyBinds.Bag, "无人测试");
                        return true;
                    },
                    Check = () =>
                    {
                        bool ok;
                        string geom = SummaryView.DevGeom(out ok);
                        bool paged = SummaryView.DevNextPage != null && RunSession.DevCareShown.Count > 0 && RunSession.DevCareShown.Count < 30;
                        return (ok && paged ? "对" : "不对") + "。" + SummaryView.DevPage + "。位置：" + geom;
                    }
                });
            }
            _steps.Add(new Step
            {
                Slug = "summary-manyguns-page", Name = "看板 532：点'下一页'", Pause = 2.0f,
                Look = "页码变成第 2 页，窗口还在屏幕里",
                Stage = () =>
                {
                    if (SummaryView.DevNextPage == null) return Fail("没有'下一页'");
                    SummaryView.DevNextPage();
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string geom = SummaryView.DevGeom(out ok);
                    bool second = SummaryView.DevPage.StartsWith("第 2/");
                    RunSession.DevCarePad = 0;
                    return (ok && second ? "对" : "不对") + "。" + SummaryView.DevPage + "。位置：" + geom;
                }
            });
            _steps.Add(new Step
            {
                Slug = "summary-restore", Name = "把第一步摆的保养度改回去", Shot = false,
                Stage = () =>
                {
                    foreach (KeyValuePair<WeaponSpec, int> kv in _sumCare) kv.Key.Care = kv.Value;
                    _sumCare.Clear();
                    return true;
                }
            });
        }


        private static string SummaryCheck(bool den)
        {
            bool geomOk;
            string geom = SummaryView.DevGeom(out geomOk);
            string t = SummaryView.DevTexts;
            var bad = new List<string>();
            if (!SummaryView.IsOpen) bad.Add("窗口没开");
            if (!geomOk) bad.Add("位置不对");
            foreach (string gone in new[] { "双击绷带", "卡壳率上升", "将要带回的物品" })
                if (t.Contains(gone)) bad.Add("还有'" + gone + "'");
            foreach (string s in RunSession.DevCareShown) if (s.Contains("卡壳率")) bad.Add("枪械保养里还有'卡壳率'");
            int putIn = 0;
            for (int i = t.IndexOf("放入背包或口袋"); i >= 0; i = t.IndexOf("放入背包或口袋", i + 1)) putIn++;

            int want = den && RunSession.DevLootCount > 0 ? 1 : 0;
            if (den && putIn != want) bad.Add("'放入背包或口袋'出现 " + putIn + " 处（应 " + want + " 处）");
            if (!den && putIn != 0) bad.Add("倒下时不该有'放入背包或口袋'（" + putIn + " 处）");
            if (!t.Contains("【伤势】") || !t.Contains("本次…受到一次轻伤") || !t.Contains("伤势…+2，当前 3")) bad.Add("伤势那一块不对");
            if (den)
            {
                if (t.Contains("搜到的物品")) bad.Add("撤离还有'搜到的物品'那一行");
                if (!RunSession.DevBountyShown.StartsWith("治安部赏金: +") || !t.Contains("治安部赏金…+")) bad.Add("没有赏金那一行");
                if (_sumCare.Count > 0 && (!t.Contains("【枪械保养】") || RunSession.DevCareShown.Count == 0)) bad.Add("带着枪却没有'枪械保养'那一块");
                bool dirty = false;
                foreach (string s in RunSession.DevCareShown) if (s.Contains("保养度 64%")) dirty = true;
                if (_sumCare.Count > 0 && !dirty) bad.Add("没有摆的那一行'保养度 64%'");
            }
            else if (!t.Contains("搜到的物品…3 件，已全部丢失") || !t.Contains("保险…未投保")) bad.Add("倒下的'结果'不对");
            return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "。字：" + t
                + (RunSession.DevCareShown.Count > 0 ? "｜枪械保养：" + string.Join(" / ", RunSession.DevCareShown.ToArray()) : "") + "。位置：" + geom;
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static void AddRouteWinSteps()
        {
            _steps.Add(new Step
            {
                Slug = "winroute-den", Name = "路线图：贼窝路网图 n1（开发摆的），右手拿巢火",
                Look = "深紫灰标题栏（外圈青框）写'贼窝'、深蓝紫底；左边'状态'块：地点图，下面一行一条隔行深浅——生命（条和 100/100）、左手 … 空、右手 … 巢火（下一行弹匣、备弹，右边两个小按钮）、投保 … 未投保、已完成 … 0 间；"
                     + "右边'路线'块：深紫底、背后几条暗色粗线，二维的路网图，粗线（核心上面青、下面橙、同一行灰），站是米白圆圈，每站挂一张带标题条的小卡片（图标、骷髅），能进的卡青框；"
                     + "三个入口点里抽到的实心米白写'入口'、另两个暗；两个撤离点灰圈写'撤离'、下面青字货类；底下一条分隔线、'放弃并返回'居中，右边灰字；卡片不压线、不互相压；放不下时能拖；窗口底边不压装备窗口",
                Stage = () =>
                {
                    _room = "route";
                    _roomOk = false;
                    if (!RunSession.DevStage("route_map", 20)) return Fail("摆不出贼窝路网图 n1");
                    string why;
                    if (!RunSession.DevHoldGun(false, out why)) ProbeLog.Line("[巡检] 右手拿不上巢火：" + why);
                    RunSession.DevStage("route", 0);
                    bool ok;
                    _note = RouteView.DevRouteWin(out ok);
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string s = RouteView.DevRouteWin(out ok);
                    string hand = RunSession.DevHandStatus(1);
                    ok = ok && hand.Contains("巢火");
                    return (ok ? "对" : "不对") + "：右手 '" + hand + "'；" + s;
                }
            });
            _steps.Add(new Step
            {
                Slug = "winroute-rubble-map", Name = "路线图：鼠患储藏区路网图 n1（开发摆的），有塌方和检修通道",
                Look = "黄色虚线的塌方段上一块牌子'塌方：强行穿过或清理'，核心通往撤离点前那间的暗色虚线上'检修通道：尚未打通'；牌子不压站圈和卡片；最上面一排站和它们的卡片都在提示条那一带（窗口顶下约 110）以下",
                Stage = () =>
                {
                    _room = "route";
                    _roomOk = false;
                    if (!RunSession.DevStage("route_map", 0)) return Fail("摆不出鼠患储藏区路网图 n1");
                    bool ok;
                    _note = RouteView.DevRouteWin(out ok);
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string s = RouteView.DevRouteWin(out ok);
                    return (ok ? "对" : "不对") + "：" + s;
                }
            });
            _steps.Add(new Step
            {
                Slug = "winroute-rubble-panel", Name = "同一张图：塌方这头的房记成做完（开发），点塌方那头的房，弹出塌方面板",
                Look = "右边那块标题条换成'塌方'；一句'废料堆积，堵住了通往……的近道。'；一行'强行穿过 … 轻伤几率 N%，重伤几率 M%'（黄）；灰字'携带手电筒时几率减半。'；带着撬棍等工具时各一行'使用撬棍 … 必定清开，报废几率 N%'；"
                     + "灰字'清理工具（撬棍、剪线钳、等离子切割机）需放在地面、背包或口袋中。'；一排按钮'强行穿过'……'取消'；窗口没有变高",
                Stage = () =>
                {
                    if (RunSession.DevState == null) return Fail("还没出门");
                    string g = RunSession.DevRubbleGate(false);
                    if (g == null || !RunSession.DevRubbleOpen) return Fail("路线上找不到能点的塌方");
                    bool ok;
                    _note = "塌方 " + g + "；" + RouteView.DevRouteWin(out ok);
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string s = RouteView.DevRouteWin(out ok);
                    ok = ok && RunSession.DevRubbleOpen;
                    return (ok ? "对" : "不对") + "：塌方面板" + (RunSession.DevRubbleOpen ? "开着" : "没开") + "；" + s;
                }
            });
            _steps.Add(new Step
            {
                Slug = "winroute-notify", Name = "塌方面板点'强行穿过'，原版提示条弹出来时截",
                Look = "屏幕上方居中一条原版提示条（'你在穿过废料堆时……'），压在路线图窗口的标题栏和'路线'标题条一带，不压任何一个站圈、卡片；路线块回到路线图，塌方那段写'塌方：已通过'（实线）",
                Stage = () =>
                {
                    if (!RunSession.DevRubbleCrawl()) return Fail("塌方面板没开着");
                    bool ok;
                    _note = "提示条：" + RunSession.DevLastNotify + "；" + RouteView.DevRouteWin(out ok);
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string s = RouteView.DevRouteWin(out ok);
                    string n = RunSession.DevLastNotify ?? "";
                    ok = ok && n.Contains("废料堆") && !RunSession.DevRubbleOpen;
                    return (ok ? "对" : "不对") + "：提示条 '" + n + "'；" + s;
                }
            });
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static Unit _txThief;
        private static int _txPain, _txFed = -1;
        private static bool _txNeedsMade;
        private static string _txChipTip;

        private static void AddTextsSteps()
        {


            FStep("texts-clear", "清空外出的地面（要放护甲衬里和 1×4 的瓶装水，M-084）", WaterClear);
            ExpEnter("den-clear-1", "提示文字收尾");
            _steps.Add(new Step
            {
                Slug = "win-texts-enemy", Name = "贼窝清场 1：一个不拿枪的小偷翻脸、疼痛改成 3（开发直接改），指着他",
                Look = "说明框只写信息：'小偷N　生命 x/y　疼痛 30/100'、意图、红字'近战攻击你：命中 N%，伤害 D'；没有'左键……''右键……'那类怎么操作的话",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _txThief = null;
                    foreach (Unit u in Others(b))
                        if (!FbArmed(u) && u.FeelsPain && (_txThief == null || u.Def == EnemyDefs.Thief)) _txThief = u;
                    if (_txThief == null) return Fail("房间里没有不拿枪、会疼的人");
                    _txPain = _txThief.Pain;
                    _txThief.Pain = 30;
                    _txThief.Mood = Mood.Hostile;
                    _txThief.Brain.Plan(b, _txThief, new HashSet<int>());
                    if (!_txThief.Intent.Attacks)
                        _txThief.Intent = new Intent { Kind = IntentKind.Pursue, Dest = _txThief.Pos, TargetId = b.Player.Id };
                    BattleView.DevRedraw();
                    BattleView.DevHover(_txThief.Pos.X, _txThief.Pos.Y);
                    _note = Nm(_txThief) + " 意图 " + _txThief.Intent.Kind;
                    return true;
                },
                Check = () =>
                {
                    string info = Plain(BattleView.DevHoverInfo);

                    string painWord = Loc.T("nightrun.battle.et_pain").Trim(), meleeHead = Loc.T("nightrun.battle.et_melee");
                    bool ok = _txThief != null && info.Contains(painWord + " 30/") && meleeHead.Length > 0 && info.Contains(meleeHead);
                    return (ok ? "对" : "不对") + "：说明框 '" + info.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "win-texts-chip", Name = "同一间房：饱食改成饥饿线以下（开发直接改），当作鼠标指着右栏'饥饿'那一块",
                Look = "'饥饿'那块下面深蓝紫底、青框的说明框，只有一行信息；框不出右栏",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    _txNeedsMade = b.Player.Needs == null;
                    if (_txNeedsMade) b.Player.Needs = Needs.Start(RunSession.Config);
                    _txFed = b.Player.Needs.Fed;
                    b.Player.Needs.Fed = RunSession.Config.HungryBelow - 50;
                    BattleView.DevRedraw();
                    string[] names = BattleView.DevChipNames.Split('　');
                    string hungry = Loc.T("nightrun.term.state_hungry");
                    int i = Array.IndexOf(names, hungry);
                    if (i < 0) return Fail("右栏没有'" + hungry + "'小块（" + BattleView.DevChipNames + "）");
                    _txChipTip = BattleView.DevChipHover(i);
                    _note = "说明框：" + _txChipTip;
                    return true;
                },
                Check = () =>
                {
                    string tip = TipBox.DevLast ?? "";
                    bool ok = _txChipTip != null && tip == _txChipTip && tip.StartsWith(Loc.T("nightrun.term.state_hungry")) && !tip.Contains("\n");
                    return (ok ? "对" : "不对") + "：说明框 '" + tip.Replace("\n", " / ") + "'（应只有一行）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "win-texts-restore", Name = "收起说明框，饱食、小偷的疼痛改回去（不截图）", Shot = false,
                Stage = () =>
                {
                    BattleView.DevChipLeave();
                    Battle b = Cur();
                    if (b == null) return false;
                    if (_txFed >= 0 && b.Player.Needs != null) b.Player.Needs.Fed = _txFed;
                    if (_txNeedsMade) b.Player.Needs = null;
                    if (_txThief != null) _txThief.Pain = _txPain;
                    BattleView.DevReset();
                    return true;
                }
            });

            GameItem armor = null, bandage = null, ghost = null, old = null;
            _steps.Add(new Step
            {
                Slug = "win-texts-armor", Name = "地面放一件护甲衬里，看提示框（文字在左上进度框里）",
                Look = "'[夜行]'那一段第一行是'每层护甲 +1，最多 N 层'，下面灰字'受到的伤害减去护甲值，战斗中无法更换'；没有'放入装备窗口的护甲格'",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    armor = WSpawn(GearWindow.ArmorId);
                    if (armor == null) return Fail("护甲放不到地面上");
                    _note = FTip(armor);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(armor);

                    RulesConfig rc = RunSession.Config;
                    ArmorPiece ap = GameBridge.PieceOf(armor, rc);
                    bool ok = ap != null && t.Contains(Loc.T("nightrun.tip.armor_head", ap.Prot, (ap.Eff / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture))) && !t.Contains("辅助格") && !t.Contains("放入装备窗口");
                    string art = LiningCheck(armor);
                    ok = ok && art.StartsWith("对");
                    return (ok ? "对" : "不对") + "：提示框：" + Flat(t) + "；图：" + art;
                }
            });
            _steps.Add(new Step
            {
                Slug = "win-texts-bandage", Name = "地面放一卷止血绷带，看提示框",
                Look = "'[夜行]'那一段：'止住流血，恢复 N 点生命'、房间内行动点、灰字'可救治相邻的倒地流血者'；没有'声望扣得更少'",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    bandage = WSpawn("hemostatic_bandage_item");
                    if (bandage == null) return Fail("绷带放不到地面上");
                    _note = FTip(bandage);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(bandage);
                    bool ok = t.Contains(Loc.T("nightrun.tip.rescue")) && !t.Contains("声望扣得更少");
                    return (ok ? "对" : "不对") + "：提示框：" + Flat(t);
                }
            });
            _steps.Add(new Step
            {
                Slug = "win-texts-oldlining", Name = "地面放一件原版衬垫（旧存档里留着的那种），图换成我们的、照样认得出护甲",
                Look = "两件衬垫图一样，后面都没有黑方块",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    old = WSpawn(Rules.ArmorDefs.VanillaLining);
                    if (old == null) return Fail("原版衬垫放不到地面上");
                    _note = FTip(old);
                    return true;
                },
                Check = () =>
                {
                    ArmorPiece op = GameBridge.PieceOf(old, RunSession.Config);
                    string s0 = old.spritePath;
                    GameBridge.SetArmorNow(old, 40); string s1 = old.spritePath;
                    GameBridge.SetArmorNow(old, 20); string s2 = old.spritePath;
                    GameBridge.SetArmorNow(old, 100); string s3 = old.spritePath;
                    bool ok = op != null && op.Fixable && old.useSpriteFromMod && s0 == LiningArt.SpriteKey && s1 == LiningArt.SpriteKey + "_d"
                              && s2 == LiningArt.SpriteKey + "_dd" && s3 == LiningArt.SpriteKey;
                    return (ok ? "对" : "不对") + "：" + old.identifier + "，图 " + s0 + " → " + s1 + " → " + s2 + " → " + s3 + "，" + (op == null ? "认不出护甲" : "耐久 " + op.Dur + "/" + op.Max);
                }
            });

            _steps.Add(new Step
            {
                Slug = "win-texts-ghost", Name = "地面放一瓶没验过的幽灵水（标签基础水），看提示框",
                Look = "'水质：基础水（标签），未经检测'、肠胃不适两条灰字、'房间内 N 行动点'、'亦可给予……'；没有'可用水质检测试纸检测'",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    ghost = FBottle(b => WaterHelper.FillWithGhostwater(b), 9850);
                    if (ghost == null) return false;
                    _note = FTip(ghost);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(ghost);
                    string un = Loc.T("nightrun.tip.water_untested");
                    int uc = un.LastIndexOfAny(new[] { '：', ':' });
                    if (uc >= 0) un = un.Substring(uc + 1).Trim();
                    bool ok = t.Contains(un) && !t.Contains("水质检测试纸");
                    return (ok ? "对" : "不对") + "：提示框：" + Flat(t);
                }
            });
        }




        private static string LiningCheck(GameItem armor)
        {
            if (armor == null) return "不对：没有衬里";
            bool ok = armor.identifier == Rules.ArmorDefs.Lining && armor.useSpriteFromMod && armor.spritePath == LiningArt.SpriteKey;
            return (ok ? "对" : "不对") + "：" + armor.identifier + "，图 " + armor.spritePath + (armor.useSpriteFromMod ? "（mod 的）" : "（原版图集）") + "，占 " + ModShapes.Cells(armor.shape) + " 格";
        }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static Unit _wThief;
        private static int _wPain, _wFed = -1;
        private static string _wChipTip;
        private static bool _wNeedsMade;

        private static void AddWideSteps()
        {
            ExpEnter("den-clear-1", "撑开的战斗窗口");
            _steps.Add(new Step
            {
                Slug = "wide-battle", Name = "贼窝清场 1：战斗窗口撑到右栏左边，什么都没选",
                Look = "地图那块的右边框到右栏左边框之间只剩一条窄缝（和右栏离屏幕顶差不多）；左边框位置不变（下面装备窗口的左边对齐）；底栏两只手的格子变宽、右边一排按钮贴着右边；房间在地图区域里居中；右栏不动",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    bool ok;
                    _note = BattleView.DevMapLayout(out ok) + "；" + BattleView.DevPanNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string s = BattleView.DevMapLayout(out ok);
                    return (ok ? "对" : "不对") + "：" + s + "；" + BattleView.DevPanNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "wide-thief-tip", Name = "同一间房：一个不拿枪的小偷翻脸、疼痛改成 3（开发直接改），意图是近战，指着他",
                Look = "说明框第一行'小偷N　生命 x/y　疼痛 30/100'；意图那一行（追击 / 冲锋 / 横扫）下面红字'近战攻击你：命中 N%，伤害 D'，下面一行灰字'近战 …，其疼痛 -…'；没有怎么操作的帮助字",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _wThief = null;
                    foreach (Unit u in Others(b))
                        if (!FbArmed(u) && u.FeelsPain && (_wThief == null || u.Def == EnemyDefs.Thief)) _wThief = u;
                    if (_wThief == null) return Fail("房间里没有不拿枪、会疼的人");
                    _wPain = _wThief.Pain;
                    _wThief.Pain = 30;
                    _wThief.Mood = Mood.Hostile;
                    _wThief.Brain.Plan(b, _wThief, new HashSet<int>());
                    if (!_wThief.Intent.Attacks)
                    {

                        ProbeLog.Line("[巡检] " + Nm(_wThief) + " 规划出的意图是 " + _wThief.Intent.Kind + "，改成追击");
                        _wThief.Intent = new Intent { Kind = IntentKind.Pursue, Dest = _wThief.Pos, TargetId = b.Player.Id };
                    }
                    BattleView.DevRedraw();
                    BattleView.DevHover(_wThief.Pos.X, _wThief.Pos.Y);
                    _note = Nm(_wThief) + "（" + _wThief.Kind + "）意图 " + _wThief.Intent.Kind;
                    return true;
                },
                Check = () =>
                {
                    string info = Plain(BattleView.DevHoverInfo);
                    bool ok = _wThief != null && info.Contains("疼痛 30/" + RunSession.Config.PainMax) && info.Contains("近战攻击你") && info.Contains("命中 ") && info.Contains("伤害 ");
                    return (ok ? "对" : "不对") + "：说明框 '" + info.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "wide-chip-tip", Name = "同一间房：你的饱食改成 350（饥饿，开发直接改），当作鼠标指着右栏'饥饿'那一块",
                Look = "'饥饿'那块下面出深蓝紫底、青框的说明框，只有一行信息（'饥饿：命中 -N' 一类），没有'进食以解除……'那样的第二行；框不出右栏",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();

                    _wNeedsMade = b.Player.Needs == null;
                    if (_wNeedsMade) b.Player.Needs = Needs.Start(RunSession.Config);
                    _wFed = b.Player.Needs.Fed;
                    b.Player.Needs.Fed = RunSession.Config.HungryBelow - 50;
                    BattleView.DevRedraw();
                    string[] names = BattleView.DevChipNames.Split('　');
                    int i = Array.IndexOf(names, "饥饿");
                    if (i < 0) return Fail("右栏没有'饥饿'小块（" + BattleView.DevChipNames + "）");
                    _wChipTip = BattleView.DevChipHover(i);
                    _note = "说明框：" + _wChipTip;
                    return true;
                },
                Check = () =>
                {
                    string tip = TipBox.DevLast ?? "";
                    bool ok = _wChipTip != null && tip == _wChipTip && tip.StartsWith("饥饿") && !tip.Contains("\n");
                    return (ok ? "对" : "不对") + "：说明框 '" + tip.Replace("\n", " / ") + "'（应只有一行）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "wide-restore", Name = "收起说明框，饱食、小偷的疼痛改回去（不截图）", Shot = false,
                Stage = () =>
                {
                    BattleView.DevChipLeave();
                    Battle b = Cur();
                    if (b == null) return false;
                    if (_wFed >= 0 && b.Player.Needs != null) b.Player.Needs.Fed = _wFed;
                    if (_wNeedsMade) b.Player.Needs = null;
                    if (_wThief != null) _wThief.Pain = _wPain;
                    BattleView.DevReset();
                    return true;
                }
            });

            ExpEnter("den-clear-4", "撑开后的大房间");
            _steps.Add(new Step
            {
                Slug = "wide-big", Name = "贼窝清场 4（大房间）：刚进门",
                Look = "地图那块同样撑到右栏左边；格子和撑开前差不多大（60 左右，高度限住），横向能看到的格子比原来多；提示行（若要平移）写拖动、缩放的说法；底栏、装备窗口、右栏不被压",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    bool ok;
                    _note = BattleView.DevPanNote() + "；" + BattleView.DevMapLayout(out ok);
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string s = BattleView.DevMapLayout(out ok);
                    return (ok ? "对" : "不对") + "：" + s + "；" + BattleView.DevPanNote();
                }
            });


            AddAmmoSteps();
            AddRouteReloadStep();


            _steps.Add(new Step
            {
                Slug = "wide-rubble-map", Name = "路线图换成鼠患储藏区图 a（开发摆的，不截图）", Shot = false,
                Stage = () => { _room = "route"; _roomOk = false; return RunSession.DevStage("route_map", 0) || Fail("摆不出鼠患储藏区图 a"); }
            });
            _steps.Add(new Step
            {
                Slug = "wide-rubble-crawl", Name = "路线图：点一间要先过塌方的房（塌方这头的房记成做完，开发），在塌方面板点'强行穿过'",
                Look = "屏幕上弹出原版的提示条，字是'你在穿过废料堆时受了轻伤！失去 N 点生命。'、'……重伤！……开始流血。'或'你穿过了废料堆，未受伤。'；右栏记录最后一行是同一句；路线那一栏回到路线图，那段线上写'塌方：已通过'；左边那块撑到右栏左边，左栏没有黄字用法说明",
                Stage = () =>
                {
                    if (RunSession.DevState == null) return Fail("还没出门");
                    string g = RunSession.DevRubbleGate(false);
                    if (g == null || !RunSession.DevRubbleOpen) return Fail("路线上找不到能点的塌方");
                    if (!RunSession.DevRubbleCrawl()) return Fail("塌方面板没开着");
                    _note = "塌方 " + g + "：" + RunSession.DevLastNotify;
                    return true;
                },
                Check = () =>
                {
                    string n = RunSession.DevLastNotify ?? "";
                    bool wide;
                    string w = RouteView.DevWide(out wide);
                    bool ok = n.Contains("废料堆") && RouteView.DevLog.EndsWith(n) && !RunSession.DevRubbleOpen && wide;
                    return (ok ? "对" : "不对") + "：提示条 '" + n + "'；记录 " + RouteView.DevLog + "；塌方面板" + (RunSession.DevRubbleOpen ? "还开着" : "已收起") + "；" + w;
                }
            });
            _steps.Add(new Step
            {
                Slug = "wide-rubble-wait", Name = "等上一条提示条消失（不截图）", Shot = false, Pause = 6f,
                Stage = () => true
            });
            _steps.Add(new Step
            {
                Slug = "wide-rubble-clear", Name = "同一段塌方改回没过（开发），照搜箱子的路放一根撬棍，在塌方面板点'撬棍'",
                Look = "屏幕上弹出原版的提示条'废料堆已清理干净，撬棍已报废。清出的材料放在地面上。'或'……撬棍完好。……'；右栏记录最后一行是同一句；地面上多一件清出的材料",
                Stage = () =>
                {
                    string made;
                    if (FoundWithRoom("crowbar", out made) == null) return false;
                    string g = RunSession.DevRubbleGate(true);
                    if (g == null || !RunSession.DevRubbleOpen) return Fail("塌方面板没开出来");
                    if (!RunSession.DevRubbleClear("crowbar")) return Fail("塌方面板没开着");
                    _note = "塌方 " + g + "：" + RunSession.DevLastNotify + (made != "" ? "（为放撬棍销毁了 " + made + "）" : "");
                    return true;
                },
                Check = () =>
                {
                    string n = RunSession.DevLastNotify ?? "";
                    bool ok = n.StartsWith("废料堆已清理干净，撬棍") && RouteView.DevLog.EndsWith(n) && !RunSession.DevRubbleOpen;
                    return (ok ? "对" : "不对") + "：提示条 '" + n + "'；记录 " + RouteView.DevLog;
                }
            });
        }
    }
}

namespace NightRun
{













    internal static partial class DevInspect
    {
        private const float ResTol = 1f;
        private static GameItem _resTipItem;

        private static void AddResSteps()
        {
            int first = _steps.Count;
            Fix21Board("res-board-small", "小包");
            _steps.Add(new Step
            {
                Slug = "res-board-tip", Name = "目标板（小包）上弹一板零嚼的原版提示框（看'[夜行]'那一段）",
                Look = "原版提示框整块在画面里，'[夜行]'那几行每行不出提示框",
                Stage = () =>
                {
                    _room = "win";
                    _resTipItem = WSpawn("zerochew");
                    if (_resTipItem == null) return Fail("一板零嚼放不到地面上");
                    RunSession.DevRegister(_resTipItem);
                    return ShowTipOver(_resTipItem, "board");
                },
                Check = () => "提示框：" + Flat(GameBridge.DevTooltipText(_resTipItem))
            });
            FStep("res-board-tip-off", "收起提示框（不截图）", () => { F21TipOff(); return true; });
            Fix21Route("res-route-small", "小包");
            Fix21Summary("res-summary-small", "小包");
            MCheck("res-bigbag", "背包槽放一个'背包（大）'，照原版到达时调 EmporiumEntry.Validate(true) 重摆背包窗口", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null || e.afterhourPocketSlotInvBackpack == null) return "不对：没有背包槽";
                PixelWindow bag = e.afterhourWindow;
                string before = bag.rectTransform.anchoredPosition + " " + bag.widthPixels + "×" + bag.heightPixels;
                if (e.afterhourPocketSlotInvBackpack.childItem == null)
                {
                    GameItem pack = ModHelper.SpawnItem("backpack_large");
                    if (pack == null) return "不对：backpack_large 生成失败";
                    e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                }
                e.Validate(true);
                string after = bag.rectTransform.anchoredPosition + " " + bag.widthPixels + "×" + bag.heightPixels;
                bool ok = e.afterhourPocketSlotInvBackpack.childItem != null;
                return (ok ? "对" : "不对") + "：背包窗口 " + before + " → " + after;
            }, 1.5f);
            Fix21Board("res-board-big", "大包");
            Fix21Route("res-route-big", "大包");
            _steps.Add(new Step
            {
                Slug = "res-gear-wide", Name = "路线图（大包）：右手换成“壁垒”霰弹枪（双手），装备窗口变宽",
                Look = "装备窗口变宽、霰弹枪整把露出来；原版背包窗口往右挪，两个窗口不叠，背包窗口右边没伸到右栏底下",
                Stage = () =>
                {
                    string why;
                    if (!RunSession.DevHoldGunId("shotgun", "“壁垒”霰弹枪", out why)) return Fail("右手拿不上霰弹枪：" + why);
                    RunSession.DevStage("route", 0);
                    return true;
                },
                Check = () =>
                {
                    int w, w0; bool overlap;
                    string g = GearWindow.DevWindowInfo(out w, out w0, out overlap);
                    return (overlap ? "不对" : "对") + "：装备窗口 " + g + "；背包窗口往右推了 " + GearWindow.DevBagSlid;
                }
            });

            _steps.Add(new Step
            {
                Slug = "res-gear-widest", Name = "路线图（大包）：右手霰弹枪，辅助格 1 再放一根铅管，装备窗口最宽",
                Look = "装备窗口、原版背包窗口都整块露出来，不叠；背包窗口右边没伸到右栏底下；放不下时两个窗口一起缩小、底边仍贴着画面底，上面不压路线图窗口",
                Stage = () =>
                {
                    if (GearWindow.ItemIn(1) == null) return Fail("右手格里没有霰弹枪（上一步没放进去）");
                    if (PaPut(0, Abilities.PipeId) == null) return Fail(_why);
                    RunSession.DevStage("route", 0);
                    return true;
                },
                Check = () =>
                {
                    int w, w0; bool overlap;
                    string g = GearWindow.DevWindowInfo(out w, out w0, out overlap);
                    return (overlap ? "不对" : "对") + "：装备窗口 " + g + "；背包窗口往右推了 " + GearWindow.DevBagSlid;
                }
            });
            FStep("res-gear-widest-off", "辅助格 1 的铅管拿掉（不截图）", () =>
            {
                GameItem p = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                if (p != null) p.Destroy();
                return true;
            });
            Fix21Summary("res-summary-big", "大包");


            FStep("res-needs", "开一份饱食和水分（进房间前）", () => { RunSession.DevStartNeeds(); return true; });
            ExpEnter("range-half", "出框核对");
            _steps.Add(new Step
            {
                Slug = "res-hover", Name = "饱食压到饥饿档，右手换巢火，只指着 (9,4) 的木人（不选定）",
                Look = "木人旁边的说明框整块在地图区域里，字不出框；右栏有'饥饿'小块",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Needs == null) return Fail("房间里没有饱食和水分");
                    BattleView.DevReset();
                    b.Player.Needs.Fed = b.Cfg.HungryBelow - 100;
                    if (!Gun22(b, false)) return false;
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");
                    BattleView.DevHover(9, 4);
                    BattleView.DevRedraw();
                    BattleView.DevHover(9, 4);
                    return true;
                },
                Check = () => "小块 '" + BattleView.DevChipNames + "'"
            });
            _steps.Add(new Step
            {
                Slug = "res-badge", Name = "选定 (9,4) 的木人、指着他（命中牌子）",
                Look = "黑色命中牌子（大字命中率、第二行再次点击确认、灰字命中构成）整块在地图里，字不出牌子",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => "命中牌子 '" + Flat(BattleView.DevBadgeText) + "'"
            });
            _steps.Add(new Step
            {
                Slug = "res-help", Name = "点右栏右上角的'?'",
                Look = "说明框盖着右栏下半部，'操作''视野'两节的字都在框里",
                Stage = () =>
                {
                    BattleView.DevReset();
                    BattleView.DevToggleHelp();
                    _note = BattleView.DevHelpNote();
                    return true;
                },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote();
                    return (n.Contains("显示=True") && n.Contains("装得下=True") ? "对：" : "不对：") + n;
                }
            });
            FStep("res-help-close", "关上说明（不截图）", () => { BattleView.DevToggleHelp(); return true; });
            _steps.Add(new Step
            {
                Slug = "res-chip-tip", Name = "当作鼠标指着右栏第一块状态小块（走真鼠标同一个函数 ChipHover.Show）",
                Look = "小块下面的说明框不出右栏，字不出框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    string t = BattleView.DevChipHover(0);
                    _note = "说明框：" + t;
                    return t != null || Fail("指不到第 1 块（'" + BattleView.DevChipNames + "'）");
                },
                Check = () =>
                {
                    Vector2 at = TipBox.DevLastAt;
                    bool inside = at.x >= 0f && at.x + TipBox.W <= 320f + 0.5f;
                    return (inside ? "对" : "不对") + "：说明框 '" + Flat(TipBox.DevLast) + "'，左上角 (" + at.x + ", " + at.y + ")（右栏内左右 0–320）";
                }
            });
            FStep("res-chip-back", "收起说明框（不截图）", () => { BattleView.DevChipLeave(); return true; });
            _steps.Add(new Step
            {
                Slug = "res-item-tip", Name = "地面再放一板零嚼，在地图正中弹它的原版提示框",
                Look = "原版提示框整块在画面里，'[夜行]'那几行每行不出提示框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    GameItem it = WSpawn("zerochew");
                    if (it == null) return Fail("一板零嚼放不到地面上");
                    RunSession.DevRegister(it);
                    _resTipItem = it;
                    return ShowTipOver(it, "map");
                },
                Check = () => "提示框：" + Flat(GameBridge.DevTooltipText(_resTipItem))
            });
            FStep("res-tip-off", "收起提示框（不截图）", () => { F21TipOff(); return true; });


            for (int i = first; i < _steps.Count; i++)
            {
                Step s = _steps[i];
                if (!s.Shot) continue;
                Func<string> old = s.Check;
                s.Check = () =>
                {
                    string a = null;
                    if (old != null) ProbeLog.Try("res：原来的核对", () => a = old());
                    bool ok = false;
                    string r = null;
                    ProbeLog.Try("res：出框核对", () => r = ResAudit(out ok));
                    if (r == null) r = "量的时候出错（看日志）";
                    return (a != null ? a + "\n    " : "") + "出框核对：" + (ok ? "对" : "不对") + "：" + r;
                };
            }
        }



        private static Camera ResCam(Transform t)
        {
            Canvas c = t != null ? t.GetComponentInParent<Canvas>() : null;
            if (c == null) return null;
            c = c.rootCanvas;
            return c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        }


        private static Rect ResScreen(Vector3[] w, Camera cam)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (Vector3 p in w)
            {
                Vector2 s = RectTransformUtility.WorldToScreenPoint(cam, p);
                float y = Screen.height - s.y;
                x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x);
                y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        private static Rect ResScreen(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return ResScreen(c, ResCam(rt));
        }


        private static Rect ResWindow(PixelWindow w)
        {
            RectTransform rt = w.rectTransform;
            return ResScreen(new[] { rt.TransformPoint(Vector3.zero), rt.TransformPoint(new Vector3(w.widthPixels, -w.heightPixels, 0f)) }, ResCam(rt));
        }


        private static float ResOut(Rect a, Rect box, out string side)
        {
            float l = box.xMin - a.xMin, r = a.xMax - box.xMax, t = box.yMin - a.yMin, b = a.yMax - box.yMax;
            float m = Mathf.Max(Mathf.Max(l, r), Mathf.Max(t, b));
            side = m == l ? "左" : m == r ? "右" : m == t ? "上" : "下";
            return m;
        }

        private static string RS(Rect r)
        {
            return "x " + Mathf.Round(r.xMin) + "–" + Mathf.Round(r.xMax) + "、y " + Mathf.Round(r.yMin) + "–" + Mathf.Round(r.yMax);
        }

        private static string ResName(Transform t, Transform holder)
        {
            var parts = new List<string>();
            for (Transform p = t; p != null && p != holder && parts.Count < 4; p = p.parent) parts.Insert(0, p.name);
            TMP_Text tx = t.GetComponent<TMP_Text>();
            string s = (holder != null ? holder.name + "：" : "") + string.Join("/", parts.ToArray());
            if (tx != null)
            {
                string w = Flat(tx.text);
                if (w.Length > 24) w = w.Substring(0, 24) + "…";
                s += "“" + w + "”";
            }
            return s;
        }

        private static bool ResVisible(Graphic g)
        {
            if (g == null || !g.enabled || !g.gameObject.activeInHierarchy) return false;
            if (g is TMP_Text) return !string.IsNullOrEmpty(((TMP_Text)g).text) && g.color.a > 0.02f;
            if (g.color.a <= 0.02f) return false;
            if (g is Image && ((Image)g).sprite == null && g.color.a < 0.05f) return false;
            Rect r = g.rectTransform.rect;
            return r.width > 0.01f && r.height > 0.01f;
        }





        private static string ResAudit(out bool ok)
        {
            ok = false;
            var bad = new List<string>();
            var soft = new List<KeyValuePair<float, string>>();
            RectTransform host = Ui.Host();
            if (host == null) return "量不到：没有 Host";
            Canvas hc = host.GetComponentInParent<Canvas>();
            if (hc == null) return "量不到：Host 不在画布上";
            Canvas rootC = hc.rootCanvas;
            var crt = (RectTransform)rootC.transform;
            Rect frame = ResScreen(crt);
            Rect screen = new Rect(0f, 0f, Screen.width, Screen.height);
            Camera cam = ResCam(host);
            string head = "屏幕 " + Screen.width + "×" + Screen.height + " " + Screen.fullScreenMode + "；16:9 画面（" + rootC.name + " " + crt.rect.width.ToString("0.#") + "×" + crt.rect.height.ToString("0.#")
                + "）在屏幕 " + RS(frame) + (cam != null ? "，相机视口 " + cam.pixelRect.ToString("0") : "") + "，Host 缩放 " + host.localScale.x.ToString("0.####");


            var vanilla = new List<KeyValuePair<string, Rect>>();
            EmporiumEntry e = EmporiumEntry.Instance;
            PixelWindow bag = e != null ? e.afterhourWindow : null;
            PixelWindow gear = GearWindow.DevWindow;
            if (bag != null && bag.rectTransform != null && bag.rectTransform.gameObject.activeInHierarchy)
            {
                Rect r = ResWindow(bag);
                vanilla.Add(new KeyValuePair<string, Rect>("原版背包窗口", r));
                head += "；背包窗口 画布 (" + bag.rectTransform.anchoredPosition.x.ToString("0.##") + "," + bag.rectTransform.anchoredPosition.y.ToString("0.##") + ") " + bag.widthPixels + "×" + bag.heightPixels + " → 屏幕 " + RS(r);
            }
            if (gear != null && gear.rectTransform != null && gear.rectTransform.gameObject.activeInHierarchy)
            {
                Rect r = ResWindow(gear);
                vanilla.Add(new KeyValuePair<string, Rect>("装备窗口", r));
                head += "；装备窗口 → 屏幕 " + RS(r);
            }
            foreach (KeyValuePair<string, Rect> kv in vanilla)
            {
                string sd;
                float o = ResOut(kv.Value, frame, out sd);
                if (o > ResTol) bad.Add(kv.Key + "伸出 16:9 画面 " + Mathf.Ceil(o) + " 像素（" + sd + "）");
                o = ResOut(kv.Value, screen, out sd);
                if (o > ResTol) bad.Add(kv.Key + "伸出屏幕 " + Mathf.Ceil(o) + " 像素（" + sd + "）");
            }
            if (vanilla.Count == 2)
            {
                Rect a = vanilla[0].Value, b = vanilla[1].Value;
                float ow = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), oh = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                if (ow > ResTol && oh > ResTol) bad.Add("装备窗口和背包窗口叠了 " + Mathf.Ceil(ow) + "×" + Mathf.Ceil(oh) + " 像素");
            }

            int nG = 0, nT = 0;
            foreach (Transform holder in host)
            {
                if (!holder.gameObject.activeInHierarchy) continue;


                Transform design = holder.Find("design");
                if (design != null)
                    foreach (Transform w in design)
                    {
                        if (!w.gameObject.activeInHierarchy) continue;
                        Graphic wg = w.GetComponent<Graphic>();
                        if (!ResVisible(wg)) continue;
                        Rect wr = ResScreen((RectTransform)w);
                        foreach (KeyValuePair<string, Rect> kv in vanilla)
                        {
                            float ow = Mathf.Min(wr.xMax, kv.Value.xMax) - Mathf.Max(wr.xMin, kv.Value.xMin), oh = Mathf.Min(wr.yMax, kv.Value.yMax) - Mathf.Max(wr.yMin, kv.Value.yMin);
                            if (ow > ResTol && oh > ResTol) bad.Add(ResName(w, holder) + " 压住" + kv.Key + " " + Mathf.Ceil(ow) + "×" + Mathf.Ceil(oh) + " 像素");
                        }
                    }




                var boxes = new List<KeyValuePair<Graphic, Rect>>();
                var boxAt = new List<int>();
                Graphic[] all = holder.GetComponentsInChildren<Graphic>(false);
                for (int bi = 0; bi < all.Length; bi++)
                {
                    Graphic g = all[bi];
                    if (g is TMP_Text || !ResVisible(g)) continue;
                    if (g.rectTransform.localRotation != Quaternion.identity) continue;
                    Rect br = ResScreen(g.rectTransform);
                    bool dead = false;
                    for (Transform p = g.transform.parent; p != null && p != host; p = p.parent)
                    {
                        RectMask2D m = p.GetComponent<RectMask2D>();
                        if (m == null || !m.enabled) continue;
                        Rect mr = ResScreen((RectTransform)p);
                        br = Rect.MinMaxRect(Mathf.Max(br.xMin, mr.xMin), Mathf.Max(br.yMin, mr.yMin), Mathf.Min(br.xMax, mr.xMax), Mathf.Min(br.yMax, mr.yMax));
                        if (br.width <= 0f || br.height <= 0f) { dead = true; break; }
                    }
                    if (!dead) { boxes.Add(new KeyValuePair<Graphic, Rect>(g, br)); boxAt.Add(bi); }
                }

                for (int gi = 0; gi < all.Length; gi++)
                {
                    Graphic g = all[gi];
                    if (!ResVisible(g)) continue;
                    bool isText = g is TMP_Text;
                    RectTransform rt = g.rectTransform;
                    Rect r;
                    TMP_Text t = isText ? (TMP_Text)g : null;
                    Bounds tb = default(Bounds);
                    if (isText)
                    {
                        t.ForceMeshUpdate();
                        if (t.textInfo == null || t.textInfo.characterCount == 0) continue;
                        tb = t.textBounds;
                        if (tb.size.x <= 0.01f && tb.size.y <= 0.01f) continue;
                        r = ResScreen(new[] { rt.TransformPoint(tb.min), rt.TransformPoint(tb.max) }, cam);
                        nT++;
                    }
                    else
                    {
                        r = ResScreen(rt);
                        nG++;
                    }



                    bool inPan = false, mustFit = false;
                    var masks = new List<Transform>();
                    for (Transform p = rt.parent; p != null && p != host; p = p.parent)
                    {
                        if (p.name == "boxes" || p.name == "tags") mustFit = true;
                        if (p.name == "pan") inPan = true;
                        RectMask2D m = p.GetComponent<RectMask2D>();
                        if (m != null && m.enabled) masks.Add(p);
                    }
                    bool strict = mustFit || (isText && !inPan);
                    Rect vis = r;
                    bool gone = false;
                    foreach (Transform mp in masks)
                    {
                        Rect mr = ResScreen((RectTransform)mp);
                        string sd;
                        float o = ResOut(vis, mr, out sd);
                        if (o > ResTol && strict) bad.Add(ResName(rt, holder) + " 被遮罩 " + mp.name + " 切掉 " + Mathf.Ceil(o) + " 像素（" + sd + "）");
                        vis = Rect.MinMaxRect(Mathf.Max(vis.xMin, mr.xMin), Mathf.Max(vis.yMin, mr.yMin), Mathf.Min(vis.xMax, mr.xMax), Mathf.Min(vis.yMax, mr.yMax));
                        if (vis.width <= 0f || vis.height <= 0f) { gone = true; break; }
                    }
                    if (gone) continue;
                    {
                        string sd;
                        float o = ResOut(vis, frame, out sd);
                        if (o > ResTol) bad.Add(ResName(rt, holder) + " 伸出 16:9 画面 " + Mathf.Ceil(o) + " 像素（" + sd + "）");
                        o = ResOut(vis, screen, out sd);
                        if (o > ResTol) bad.Add(ResName(rt, holder) + " 伸出屏幕 " + Mathf.Ceil(o) + " 像素（" + sd + "）");
                    }
                    if (!isText) continue;


                    Rect own = ResScreen(rt);
                    {
                        string sd;
                        float o = ResOut(r, own, out sd);
                        if (o > ResTol) soft.Add(new KeyValuePair<float, string>(o, ResName(rt, holder) + " " + Mathf.Ceil(o) + "（" + sd + "）"));
                    }
                    if (t.overflowMode != TextOverflowModes.Overflow)
                    {
                        Vector2 pref = t.GetPreferredValues(t.text, t.enableWordWrapping ? t.rectTransform.rect.width : 100000f, 0f);
                        Rect lr = t.rectTransform.rect;
                        if (pref.x > lr.width + 0.5f && !t.enableWordWrapping || pref.y > lr.height + 0.5f)
                            bad.Add(ResName(rt, holder) + " 被截断（" + t.overflowMode + "，要 " + Mathf.Ceil(pref.x) + "×" + Mathf.Ceil(pref.y) + "、框 " + Mathf.Round(lr.width) + "×" + Mathf.Round(lr.height) + "）");
                    }

                    Vector2 mid = own.center;
                    float needW = Mathf.Min(own.width, r.width) * 0.5f, needH = Mathf.Min(own.height, r.height) * 0.5f;
                    Rect best = default(Rect);
                    Graphic bestG = null;
                    int bestAt = -1;
                    for (int k = 0; k < boxes.Count; k++)
                    {
                        KeyValuePair<Graphic, Rect> kv = boxes[k];
                        if (boxAt[k] > gi || boxAt[k] <= bestAt) continue;
                        Rect br = kv.Value;
                        if (!br.Contains(mid)) continue;
                        if (br.width < needW || br.height < needH) continue;
                        if (kv.Key.transform.IsChildOf(rt)) continue;
                        bool boxInPan = false;
                        for (Transform p = kv.Key.transform.parent; p != null && p != host; p = p.parent) if (p.name == "pan") { boxInPan = true; break; }
                        if (boxInPan && (!inPan || (kv.Key.transform.parent != rt.parent && !rt.IsChildOf(kv.Key.transform)))) continue;
                        bestAt = boxAt[k]; best = br; bestG = kv.Key;
                    }
                    if (bestG != null)
                    {
                        string sd;
                        float o = ResOut(r, best, out sd);
                        if (o > ResTol) bad.Add(ResName(rt, holder) + " 出了底下那块 " + ResName(bestG.transform, holder) + " " + Mathf.Ceil(o) + " 像素（" + sd + "）");
                    }
                }
            }


            PixelWindow tip = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;
            if (tip != null && tip.IsVisible())
            {
                Rect tr = ResWindow(tip);
                head += "；原版物品提示框 " + tip.widthPixels + "×" + tip.heightPixels + " → 屏幕 " + RS(tr);
                string sd;
                float o = ResOut(tr, screen, out sd);
                if (o > ResTol) bad.Add("原版物品提示框伸出屏幕 " + Mathf.Ceil(o) + " 像素（" + sd + "）");
                o = ResOut(tr, frame, out sd);
                if (o > ResTol) head += "（伸出 16:9 画面 " + Mathf.Ceil(o) + " 像素（" + sd + "），原版的提示框画在铺满屏幕的那张画布上）";
                Camera tc = ResCam(tip.rectTransform);
                foreach (TMP_Text t in tip.rectTransform.GetComponentsInChildren<TMP_Text>(false))
                {
                    if (!ResVisible(t)) continue;
                    t.ForceMeshUpdate();
                    if (t.textInfo == null || t.textInfo.characterCount == 0) continue;
                    Bounds b = t.textBounds;
                    if (b.size.x <= 0.01f && b.size.y <= 0.01f) continue;
                    nT++;
                    Rect r = ResScreen(new[] { t.rectTransform.TransformPoint(b.min), t.rectTransform.TransformPoint(b.max) }, tc);
                    o = ResOut(r, tr, out sd);
                    if (o > ResTol) bad.Add(ResName(t.transform, null) + " 出了原版提示框 " + Mathf.Ceil(o) + " 像素（" + sd + "）");
                }
            }

            ok = bad.Count == 0;
            foreach (string s in bad) ProbeLog.Line("[出框] " + Screen.width + "×" + Screen.height + " " + s);
            soft.Sort((x, y) => y.Key.CompareTo(x.Key));
            string softText = "";
            if (soft.Count > 0)
            {
                var top = new List<string>();
                for (int i = 0; i < soft.Count && i < 3; i++) top.Add(soft[i].Value);
                softText = "；字超出自己的文字框（没出底下那块框，不算）" + soft.Count + " 段，最多的：" + string.Join("、", top.ToArray());
            }
            var shown = bad.Count > 15 ? bad.GetRange(0, 15) : bad;
            return head + "；查了 " + nG + " 块图、" + nT + " 段字" + softText
                + (bad.Count == 0 ? "；没有出框" : "；出框 " + bad.Count + " 处：" + string.Join("；", shown.ToArray()) + (bad.Count > 15 ? "……（全部在日志 [出框] 行）" : ""));
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static string _kbSaved;
        private static bool _kbSavedRead;

        private static void AddKeyBindSteps()
        {
            _steps.Add(new Step
            {
                Slug = "kb-registry", Name = "改键：存下 keybinds.txt，查原版选项注册表里有没有我们每一项", Shot = false,
                Stage = () =>
                {
                    _kbSavedRead = false;
                    ProbeLog.Try("改键：存下原文件", () =>
                    {
                        _kbSaved = ModHelper.ModDataFileExists(NightRunMod.Id, KeyBinds.FileName) ? ModHelper.ReadModDataFileText(NightRunMod.Id, KeyBinds.FileName) : null;
                        _kbSavedRead = true;
                    });
                    var bad = new List<string>();
                    int n = 0;
                    foreach (string id in KeyBinds.Ids)
                    {
                        GameOptionRegistry.Entry e = GameOptionRegistry.Find(KeyBinds.OptionPrefix + id);
                        if (e == null) { bad.Add(id + " 找不到"); continue; }
                        if ((int)e.kind != 3) bad.Add(id + " 不是改键项（kind " + (int)e.kind + "）");
                        if (e.getKey == null || e.setKey == null) bad.Add(id + " 没有 get / set");
                        else if (e.getKey() != KeyBinds.Get(id)) bad.Add(id + " get 返回 " + e.getKey() + "，KeyBinds 是 " + KeyBinds.Get(id));
                        n++;
                    }
                    GameOptionRegistry.Section sec = GameOptionRegistry.FindSection(KeyBinds.OptionPrefix + KeyBinds.SectionId);
                    if (sec == null) bad.Add("节 " + KeyBinds.OptionPrefix + KeyBinds.SectionId + " 找不到");
                    else
                    {
                        int at = GameOptionRegistry.Sections.IndexOf(sec);
                        GameOptionRegistry.Section kb = GameOptionRegistry.FindSection(ModHelper.OPTION_SECTION_KEYBIND);
                        int kbAt = kb != null ? GameOptionRegistry.Sections.IndexOf(kb) : -1;
                        _index.AppendLine("    节的顺序：" + string.Join(" / ", SectionIds()) + "（我们在第 " + (at + 1) + " 节，原版按键绑定第 " + (kbAt + 1) + " 节）");
                        if (kbAt < 0 || at < kbAt) bad.Add("我们的节排在原版按键绑定前面");
                    }
                    string r = (bad.Count == 0 ? "对：注册表里 " + n + " 项都在、都是改键项、get 和 KeyBinds 一致，节排在原版按键绑定后面" : "不对：" + string.Join("；", bad.ToArray()))
                        + (_kbSavedRead ? "" : "；（没存下原文件）");
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 改键注册核对：" + r);
                    return true;
                }
            });

            _steps.Add(new Step
            {
                Slug = "kb-set", Name = "改键：结束回合的 setKey(Space) → 文件、Get、讲解；改回退格；读坏文件退回默认", Shot = false,
                Stage = () =>
                {
                    var bad = new List<string>();
                    GameOptionRegistry.Entry e = GameOptionRegistry.Find(KeyBinds.OptionPrefix + KeyBinds.EndTurn);
                    if (e == null) return Fail("结束回合那一项找不到");
                    e.setKey(KeyCode.Space);
                    string file = ReadKbFile();
                    if (KeyBinds.Get(KeyBinds.EndTurn) != KeyCode.Space) bad.Add("Get 返回 " + KeyBinds.Get(KeyBinds.EndTurn));
                    if (!file.Contains(KeyBinds.EndTurn + "=" + (int)KeyCode.Space)) bad.Add("文件里没有 end_turn=32：" + file.Replace("\n", " | "));
                    string tip = Loc.T("nightrun.battle.end_tip", KeyBinds.Name(KeyBinds.EndTurn));
                    if (!tip.Contains(KeyBindHelper.KeyName(KeyCode.Space))) bad.Add("讲解里没有新键名：" + tip);
                    _index.AppendLine("    设成空格后的讲解：" + tip);
                    e.setKey(KeyCode.Backspace);
                    file = ReadKbFile();
                    if (KeyBinds.Get(KeyBinds.EndTurn) != KeyCode.Backspace) bad.Add("改回后 Get 返回 " + KeyBinds.Get(KeyBinds.EndTurn));
                    if (!file.Contains(KeyBinds.EndTurn + "=" + (int)KeyCode.Backspace)) bad.Add("改回后文件里没有 end_turn=8");

                    KeyBinds.Apply("cancel=abc\nnope=5\nmove=" + (int)KeyCode.N + "\nundo=" + (int)KeyCode.Escape + "\n", false);
                    if (KeyBinds.Get(KeyBinds.Cancel) != KeyCode.C) bad.Add("坏键码没退回默认：cancel " + KeyBinds.Get(KeyBinds.Cancel));
                    if (KeyBinds.Get(KeyBinds.Undo) != KeyCode.Z) bad.Add("Esc 没被拒：undo " + KeyBinds.Get(KeyBinds.Undo));
                    if (KeyBinds.Get(KeyBinds.Move) != KeyCode.N) bad.Add("好的一行没用上：move " + KeyBinds.Get(KeyBinds.Move));
                    KeyBinds.DevResetAll();
                    string r = bad.Count == 0 ? "对：setKey(Space) 后 Get 是 Space、文件有 end_turn=32、讲解写 Space；改回退格文件跟着改；坏行退回默认" : "不对：" + string.Join("；", bad.ToArray());
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 改键设键核对：" + r);
                    return true;
                }
            });

            _steps.Add(new Step
            {
                Slug = "kb-conflict", Name = "改键：开原版选项窗口，直接问补过的冲突检查（快进先临时改成 Y，再改回空格）", Shot = false,
                Stage = () =>
                {
                    GameOptionUIManager ui = GameOptionUIManager.Instance;
                    if (ui == null) return Fail("没有 GameOptionUIManager");
                    var bad = new List<string>();
                    var lines = new List<string>();
                    string end = KeyBinds.OptionPrefix + KeyBinds.EndTurn;

                    KeyBinds.Set(KeyBinds.FastForward, KeyCode.Y);
                    ui.OpenUI();
                    Expect(ui, KeyCode.Space, end, null, "结束回合→空格（只有原版继续对话用空格）", bad, lines);
                    Expect(ui, KeyCode.E, end, null, "结束回合→E（原版顺时针旋转）", bad, lines);
                    Expect(ui, KeyCode.Backspace, "key_advance_dialogue", null, "原版继续对话→退格（我们的结束回合）", bad, lines);
                    Expect(ui, KeyCode.E, "key_rotate_ccw", "key_rotate_cw", "原版逆时针旋转→E（原版顺时针旋转）", bad, lines);
                    Expect(ui, KeyCode.M, end, KeyBinds.OptionPrefix + KeyBinds.Move, "结束回合→M（我们的移动）", bad, lines);
                    ui.CloseUI();

                    KeyBinds.Set(KeyBinds.FastForward, KeyCode.Space);
                    ui.OpenUI();
                    Expect(ui, KeyCode.Space, end, KeyBinds.OptionPrefix + KeyBinds.FastForward, "结束回合→空格（快进也是空格）", bad, lines);
                    ui.CloseUI();
                    foreach (string l in lines) _index.AppendLine("    " + l);
                    string r = bad.Count == 0 ? "对：和原版的键撞了放行、和自己这一组撞了拒绝、原版和原版撞了照旧拒绝（" + lines.Count + " 条）" : "不对：" + string.Join("；", bad.ToArray());
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 改键冲突核对：" + r);
                    return true;
                }
            });

            _steps.Add(new Step
            {
                Slug = "kb-window", Name = "改键：打开原版选项窗口，翻到最底下我们那一节",
                Look = "原版'选项'窗口，原版'按键绑定'一节下面是我们的节，标题'深空当铺：长夜（夜行战斗按键）'，十二行：左边名字、右边按钮上是键名（Tab、Enter、C、M、T、A、G、X、Z、V、Backspace、Space），样子和原版按键绑定那几行一样；字不出框、不叠",
                Stage = () =>
                {
                    GameOptionUIManager ui = GameOptionUIManager.Instance;
                    if (ui == null) return Fail("没有 GameOptionUIManager");
                    ui.OpenUI();
                    if (!ui.IsOpen) return Fail("OpenUI 之后窗口没开");
                    ScrollToBottom();
                    ModHelper.Delay(NightRunMod.Id, 0.2f, ScrollToBottom);
                    _note = "选项窗口";
                    return true;
                },
                Check = () =>
                {
                    GameOptionUIManager ui = GameOptionUIManager.Instance;
                    bool open = ui != null && ui.IsOpen;
                    var miss = new List<string>();
                    foreach (string id in KeyBinds.Ids)
                        if (ui == null || ui.GetKey(KeyBinds.OptionPrefix + id) != KeyBinds.Get(id)) miss.Add(id);
                    return (open && miss.Count == 0 ? "对" : "不对") + "：窗口" + (open ? "开着" : "没开") + "，暂存的键和 KeyBinds 一致" + (miss.Count > 0 ? "，不一致的 " + string.Join("、", miss.ToArray()) : "");
                }
            });

            _steps.Add(new Step
            {
                Slug = "kb-restore", Name = "改键：关选项窗口，keybinds.txt 写回开测前的样子", Shot = false,
                Stage = () =>
                {
                    ProbeLog.Try("改键：关窗口", () => { if (GameOptionUIManager.Instance != null && GameOptionUIManager.Instance.IsOpen) GameOptionUIManager.Instance.CloseUI(); });
                    if (_kbSavedRead)
                    {
                        if (_kbSaved == null) ModHelper.DeleteModDataFile(NightRunMod.Id, KeyBinds.FileName);
                        else ModHelper.WriteModDataFileText(NightRunMod.Id, KeyBinds.FileName, _kbSaved);
                    }
                    KeyBinds.Load();
                    _index.AppendLine("    写回开测前的 keybinds.txt（" + (_kbSaved == null ? "原来没有，删掉" : "原样") + "）；现在 " + KeyBinds.Summary());
                    return true;
                }
            });
        }

        private static string ReadKbFile()
        {
            try { return ModHelper.ReadModDataFileText(NightRunMod.Id, KeyBinds.FileName) ?? ""; }
            catch (Exception) { return ""; }
        }

        private static IEnumerable<string> SectionIds()
        {
            foreach (GameOptionRegistry.Section s in GameOptionRegistry.Sections) yield return s.id;
        }





        private static void Expect(GameOptionUIManager ui, KeyCode key, string except, string want, string what, List<string> bad, List<string> lines)
        {
            string got = null;

            var m = HarmonyLib.AccessTools.Method(typeof(GameOptionUIManager), "FindPendingKeyOwner");
            got = (string)m.Invoke(ui, new object[] { key, except });
            bool ok = got == want;
            lines.Add((ok ? "对" : "不对") + "：" + what + " → " + (got ?? "放行") + (ok ? "" : "（该是 " + (want ?? "放行") + "）"));
            if (!ok) bad.Add(what + " 得到 " + (got ?? "放行"));
        }

        private static void ScrollToBottom()
        {
            ProbeLog.Try("改键：选项窗口翻到底", () =>
            {
                CustomUIWindow w = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(GameOptionUIManager.WINDOW_ID) : null;
                if (w == null || w.root == null) { ProbeLog.Line("[巡检] 选项窗口找不到"); return; }
                Canvas.ForceUpdateCanvases();
                foreach (UnityEngine.UI.ScrollRect sr in w.root.GetComponentsInChildren<UnityEngine.UI.ScrollRect>(true))
                    sr.verticalNormalizedPosition = 0f;
            });
        }
    }
}

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static void Fix21Board(string slug, string bag)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "目标板（" + bag + "）",
                Look = "目标板左右居中在下面那一排（左边装备窗口 + 地面窗口）上方，两边伸出去一样多；底边离地面窗口顶边一点点、不压它",
                Stage = () =>
                {
                    _room = "win";
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板（不在夜行地点？）");
                    bool ok;
                    _note = TargetBoard.DevCenter(out ok);
                    return true;
                },
                Check = () =>
                {
                    bool ok, clear;
                    string c = TargetBoard.DevCenter(out ok);
                    string screen = TargetBoard.DevScreen(out clear);
                    ok = ok && clear && TargetBoard.DevFits;
                    return (ok ? "对" : "不对") + "：" + c + "；" + TargetBoard.DevLayout + "；" + screen;
                }
            });
        }

        private static void Fix21Route(string slug, string bag)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "路线图（" + bag + "）：贼窝图 a，能装警报的房全装上（警报 / 已剪断 / 已触发轮着），右手消音巢火、左手巢火",
                Look = "每张卡片里'旁支'、三个骷髅、'警报''已剪断''已触发'都在卡片框里，卡片按内容变宽；左边状态块最下面'已完成'一行和分区底之间有空，不压到下面的装备窗口；大包时地点图上下裁掉一截（不缩小）",
                Stage = () =>
                {
                    _room = "route";
                    _roomOk = false;
                    if (!RunSession.DevStage("route_map", 20)) return Fail("摆不出贼窝图 a");
                    Route r = RunSession.DevRoute;
                    int k = 0;
                    var states = new[] { AlarmState.Armed, AlarmState.Cut, AlarmState.Rung };
                    foreach (RouteNode n in r.Nodes)
                    {
                        if (!Alarms.Eligible(n)) continue;

                        AlarmState s = n.Side ? AlarmState.Armed : states[k++ % 3];
                        n.Alarm = new RoomAlarm { Cell = new Pos(1, 1), State = s };
                    }
                    string why;
                    if (!RunSession.DevHoldGun(true, out why)) ProbeLog.Line("[巡检] 右手拿不上消音巢火：" + why);
                    GameItem plain = PlainPistol();
                    if (plain != null && GearWindow.ItemIn(0) == null && !GearWindow.DevPut(0, plain, out why)) ProbeLog.Line("[巡检] 左手放不进巢火：" + why);
                    RunSession.DevStage("route", 0);
                    bool ok;
                    _note = "状态块地点图高 " + RouteView.DevPicH + "；" + RouteMap.DevCardFit(out ok);
                    return true;
                },
                Check = () =>
                {
                    bool ok, fit;
                    string s = RouteView.DevRouteWin(out ok);
                    string cards = RouteMap.DevCardFit(out fit);
                    int alarms = RouteMap.DevAlarmDrawn.Count;
                    ok = ok && fit && alarms > 0;
                    return (ok ? "对" : "不对") + "：画了警报牌子 " + alarms + " 张；左手 '" + RunSession.DevHandStatus(0) + "'、右手 '" + RunSession.DevHandStatus(1) + "'；地点图高 " + RouteView.DevPicH + "；" + cards + "；" + s;
                }
            });
        }

        private static void Fix21Summary(string slug, string bag)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "结算窗口（" + bag + "，摆出来的贼窝撤离）",
                Look = "结算窗口底边贴着地面窗口顶边、右边和地面窗口右边对齐，没压住下面那一排",
                Stage = () =>
                {
                    _room = "win";
                    return RunSession.DevStage("summary", 1) || Fail("摆不出结算窗口");
                },
                Check = () =>
                {
                    bool ok;
                    string g = SummaryView.DevGeom(out ok);
                    return (ok ? "对" : "不对") + "：" + g;
                }
            });
        }


        private static GameItem PlainPistol()
        {
            List<GameItem> all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (all == null) return null;
            foreach (GameItem it in all)
            {
                if (it == null || it.identifier != "handmade_pistol") continue;
                TagState t = it.IsTag("GUN_SUPPRESSED_TAG") ? it.GetTagReadonly("GUN_SUPPRESSED_TAG") : null;
                if (t == null || t.GetInt() <= 0) return it;
            }
            return null;
        }


        private static bool ShowTipOver(GameItem it, string windowName)
        {
            GameItemElement el = it as GameItemElement;
            if (el == null) return Fail("这件东西不是 GameItemElement");
            if (OverlayHandler.current == null) return Fail("OverlayHandler.current 为空");
            RectTransform win = FindOurs(windowName);
            if (win == null) return Fail("找不到我们的窗口 " + windowName);
            ItemTooltipHandler h = ItemTooltipHandler.current;
            if (h != null) h.Disable();
            Vector2 at = ScreenCenter(win);
            Vector2 tr = h != null ? h.tooltipTranslation : new Vector2(32f, 0f);
            OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60);
            _prTipItem = it;
            _prTipKeep = true;
            _prTipHidden = 0;


            F21Keep(_token, at, tr, el);
            return true;
        }

        private static void F21Keep(int token, Vector2 at, Vector2 tr, GameItemElement el)
        {
            if (!_prTipKeep || token != _token || OverlayHandler.current == null) return;
            if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
            ItemTooltipHandler h = ItemTooltipHandler.current;
            if (h != null) h.Disable();
            PixelWindow w = OverlayHandler.current.GetTooltipWindow();
            if (w != null && !w.IsVisible())
            {
                _prTipHidden++;
                ProbeLog.Try("fix21：再弹提示框", () => OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60));
            }
            ModHelper.Delay(NightRunMod.Id, 0.01f, () => F21Keep(token, at, tr, el));
        }

        private static void F21TipOff()
        {
            if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = false;
            PromoTipOff();
        }


        private static RectTransform FindOurs(string name)
        {
            RectTransform host = Ui.Host();
            if (host == null) return null;
            foreach (RectTransform rt in host.GetComponentsInChildren<RectTransform>(false))
                if (rt.name == name) return rt;
            return null;
        }
    }
}
#endif
