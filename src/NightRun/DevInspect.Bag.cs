#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System;
using NightRun.Rules;
using UnityEngine.EventSystems;
using UnityEngine;


namespace NightRun
{




















    internal static partial class DevInspect
    {
        private static bool _bdSettingBefore;
        private static float _bdCellCollapsed;
        private static float _bdRightBefore;
        private static string _bdPackUid = "", _bdPackWhy = "", _bdBeforeLine = "";
        private static bool _bdPackOn, _bdPackOff;


        private static float ParseBagRight(string line)
        {
            Match m = Regex.Match(line ?? "", @"外出窗口右边 (-?\d+)");
            return m.Success ? Num(m.Groups[1].Value) : -9999f;
        }

        private static void BdStep(string slug, string name, string look, Func<bool> stage, Func<string> check, bool shot, float pause = 0.6f)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Shot = shot, Pause = pause, Check = shot ? check : null,
                Stage = () =>
                {
                    bool ok = false;
                    ProbeLog.Try("bagdock：" + name, () => ok = stage());
                    if (ok && !shot && check != null)
                    {
                        string r = null;
                        ProbeLog.Try("bagdock 核对：" + name, () => r = check());
                        if (r == null) r = "不对：核对时出错（看日志）";
                        _index.AppendLine("（不截图）" + slug + "  " + name);
                        _index.AppendLine("    自动核对：" + r);
                        ProbeLog.Line("[巡检] 核对：" + r);
                    }
                    return ok;
                }
            });
        }




        private static string Term(string line, out bool ok) { return DevConsole.RunInProcess(line, out ok); }

        private static string Term(string line) { bool ok; return DevConsole.RunInProcess(line, out ok); }


        private static bool BdDo(int step, string doing, string line)
        {
            bool ok;
            string body = Term(line, out ok);
            if (ok) return true;
            string first = FirstLine(body);
            if (step > 0) ProbeLog.Line("[终端] ✗ 第 " + step + " 步不过：" + doing + " （原因：期待指令 " + line + " 做成，看到 " + first + "）");
            else ProbeLog.Line("[终端] ✗ 准备没做成：" + doing + " （原因：期待指令 " + line + " 做成，看到 " + first + "）");
            return Fail(line + "：" + first);
        }

        private static string FirstLine(string body)
        {
            string s = (body ?? "").Replace("\r", "");
            int nl = s.IndexOf('\n');
            return (nl >= 0 ? s.Substring(0, nl) : s).Trim();
        }


        private static string Flag(string body, string key)
        {
            Match m = Regex.Match(body ?? "", @"(?:^|\s)" + Regex.Escape(key) + @"=(\S+)");
            return m.Success ? m.Groups[1].Value : "";
        }


        private static float Reserve(string state)
        {
            float v;
            return float.TryParse(Flag(state, "bag.reserve"), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : -1f;
        }

        private static float Num(string s)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : -1f;
        }


        private static string MeasureText(string body)
        {
            var parts = new List<string>();
            foreach (string l in (body ?? "").Replace("\r", "").Split('\n'))
                if (l.Trim() != "" && !l.StartsWith("判定 ")) parts.Add(l.Trim());
            return string.Join("；", parts.ToArray());
        }


        private sealed class BdJudge
        {
            public readonly List<string> Why = new List<string>();
            public void Want(bool cond, string expect, string saw) { if (!cond) Why.Add("期待" + expect + "，看到" + saw); }
            public bool Ok { get { return Why.Count == 0; } }
        }


        private static string BdVerdict(int step, BdJudge j, string doing, string seen, string detail)
        {
            if (j.Ok) ProbeLog.Line("[终端] ✓ 第 " + step + " 步过：" + doing + "，" + seen);
            else ProbeLog.Line("[终端] ✗ 第 " + step + " 步不过：" + doing + " （原因：" + string.Join("；", j.Why.ToArray()) + "）");
            return (j.Ok ? "对" : "不对") + "：" + detail + (j.Ok ? "" : "；不对的：" + string.Join("；", j.Why.ToArray()));
        }

        private static string RoomSlug()
        {
            foreach (LayoutEntry e in LayoutCatalog.All()) if (e.Site == LayoutCatalog.ScavSite) return e.Slug;
            return null;
        }



        private static void AddBagDockSteps()
        {
            BdStep("bd-setup", "设置开着，摆目标板", null, () =>
            {
                _bdSettingBefore = BagDock.Setting;
                return BdDo(0, "打开设置'夜行时收起背包'", "bag setting 1")
                    && BdDo(0, "摆出目标板", "goto board");
            }, null, false, 1.0f);

            AddBoardSteps();


            BdStep("bd-setup-route", "目标板上按开背包，再去路线图", null, () =>
                BdDo(0, "目标板上打开背包", "bag open") && BdDo(0, "离开目标板，摆出路线图", "goto route"), null, false, 1.0f);

            BdStep("bd-route-collapsed", "路线图，背包收起",
                "下面没有外出窗口和装备窗口；路线图左边窗口伸到画面底、底边和右栏齐，路线图竖着撑满；'放弃并返回'或'撤离'那一排最左边有'背包'按钮",
                () => true,
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Collapsed", "背包收着", sum);
                    j.Want(Flag(st, "bag.window") == "收起" && Flag(st, "gear") == "收起", "背包和装备栏都不显示", sum);
                    j.Want(Mathf.Abs(Reserve(st)) < 0.5f, "底下空 0", "底下空 " + Reserve(st));
                    j.Want(Flag(st, "button") == "1", "有'背包'按钮", sum);
                    j.Want(Flag(ms, "route") == "1", "路线图左边窗口高 " + DevConsoleBag.RouteWanted(), MeasureText(ms));
                    j.Want(Flag(ms, "left") == "1", "路线图左窗左边沿在设计 x 24", MeasureText(ms));
                    j.Want(Flag(ms, "aspect") == "1", "地铁图横竖缩放比相等", MeasureText(ms));
                    j.Want(Flag(st, "bag.close_button") == "0", "收着时没有'关闭'按钮", sum);

                    string hit = Term("hit name=背包 cover=1");
                    string top1 = Regex.Match(hit, @"hit\|1\|[^\n]*").Value;
                    j.Want(top1.Contains("window=我们的 nightrun_route") && !top1.Contains("click=-"), "'背包'按钮中心最上层是按钮自己", top1 == "" ? FirstLine(hit) : top1);
                    j.Want(hit.Contains("cover_count=0"), "'背包'按钮上面没有别的看得见的图压着", Regex.Match(hit, @"cover\|[^\n]*").Value + " " + Regex.Match(hit, @"cover_count=\d+").Value);
                    return BdVerdict(9, j, "目标板上按开背包后出发，路线图上背包收着", "下面空出来，路线图伸到画面底、横竖等比，左下'背包'按钮最上层是它自己、没被压暗", sum + "；" + MeasureText(ms) + "；背包按钮：" + top1);
                }, true);

            BdStep("bd-route-open", "路线图，按背包键临时打开",
                "外出窗口、装备窗口照原版位置出现在底部，盖在路线图上面；路线图没有重画变矮",
                () => BdDo(10, "在路线图按背包键", "key bag"),
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    bool gridOk;
                    string grid = FirstLine(Term("hit grid=bag", out gridOk));
                    Match cells = Regex.Match(grid, @"（(\d+) 格）");
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Open", "背包打开", sum);
                    j.Want(Flag(st, "bag.window") == "显示" && Flag(st, "gear") == "显示", "背包和装备栏都显示", sum);
                    j.Want(Flag(ms, "route") == "1", "路线图左边窗口高不变（" + DevConsoleBag.RouteWanted() + "）", MeasureText(ms));
                    j.Want(gridOk, "背包每一格点下去都落在背包上", grid);
                    j.Want(Flag(st, "bag.close_button") == "1", "背包右边有'关闭'按钮", sum);
                    j.Want(Flag(ms, "close") == "1", "'关闭'按钮在背包窗口右边、底边对齐，点得到", MeasureText(ms));
                    return BdVerdict(10, j, "在路线图按背包键能打开",
                        "背包盖在路线图下沿，路线图没变矮，背包每一格" + (cells.Success ? "（" + cells.Groups[1].Value + " 格）" : "") + "都点得到，右边有'关闭'按钮",
                        sum + "；" + MeasureText(ms) + "；背包逐格：" + grid);
                }, true);



            BdStep("bd-route-pack-clear", "路线图：清空地面，背包槽腾空", null, () =>
            {
                _bdPackUid = ""; _bdPackOn = false; _bdPackOff = false; _bdPackWhy = "";
                string clr = RunSession.DevLoadoutClearGround();
                ProbeLog.Line("[终端] 准备：清空地面 → " + clr);
                EmporiumEntry e = EmporiumEntry.Instance;
                GameSlotInventory slot = e != null ? e.afterhourPocketSlotInvBackpack : null;
                if (slot == null) { _bdPackWhy = "没有背包槽"; return Fail(_bdPackWhy); }
                if (slot.childItem != null)
                {
                    string old = slot.childItem.uniqueId.ToString();
                    if (!BdDo(0, "把背包槽里原来的背包挪到地面", "move " + old + " ground")) { _bdPackWhy = "背包槽原来的背包挪不走"; return false; }
                }
                if (slot.childItem != null) { _bdPackWhy = "背包槽没腾空"; return Fail(_bdPackWhy); }
                return true;
            }, null, false, 0.8f);

            BdStep("bd-route-pack-on", "路线图：背包槽装一件 backpack_small（和控制台 move packslot 同一个函数）", null, () =>
            {
                string line;
                DevConsoleBag.CloseOk(out line);
                _bdRightBefore = ParseBagRight(line);
                _bdBeforeLine = line;
                bool ok;
                string sp = Term("spawn backpack_small where=ground", out ok);
                Match m = Regex.Match(sp ?? "", @"item\|(\d+)\|backpack_small\|");
                if (!ok || !m.Success) { _bdPackWhy = "生成不了 backpack_small：" + FirstLine(sp) + "；" + Regex.Match(sp ?? "", @"put=[^\n]*").Value; ProbeLog.Line("[终端] ✗ 第 10 步不过：生成背包 （原因：" + _bdPackWhy + "）"); return Fail(_bdPackWhy); }
                _bdPackUid = m.Groups[1].Value;
                if (!BdDo(10, "把 backpack_small 装进背包槽", "move " + _bdPackUid + " packslot")) { _bdPackWhy = "move packslot 没成"; return false; }
                EmporiumEntry e = EmporiumEntry.Instance;
                GameSlotInventory slot = e != null ? e.afterhourPocketSlotInvBackpack : null;
                _bdPackOn = slot != null && slot.childItem != null && slot.childItem.uniqueId.ToString() == _bdPackUid && slot.childItem.identifier == "backpack_small";
                if (!_bdPackOn) { _bdPackWhy = "move 返回成功但背包槽里不是刚生成的 backpack_small"; ProbeLog.Line("[终端] ✗ 第 10 步不过：装背包 （原因：" + _bdPackWhy + "）"); return Fail(_bdPackWhy); }
                return true;
            }, null, false, 0.8f);
            BdStep("bd-route-pack-on-check", "核对装上背包后'关闭'按钮贴着外出窗口右边沿", null, () => true,
                () =>
                {
                    string st = Term("bag state");
                    string line;
                    bool closeOk = DevConsoleBag.CloseOk(out line);
                    float after = ParseBagRight(line);
                    var j = new BdJudge();
                    j.Want(_bdPackOn, "前一步把 backpack_small 装进了背包槽", "前一步没装上背包，这一步测不出东西（" + _bdPackWhy + "）");
                    j.Want(Flag(st, "bag.mode") == "Open", "背包还开着", FirstLine(st));
                    j.Want(Flag(st, "bag.close_button") == "1", "背包右边有'关闭'按钮", FirstLine(st));
                    j.Want(_bdPackOn && after - _bdRightBefore > 5f, "装上背包后外出窗口右边沿比装前往右挪了 5 像素以上（不然这一步测不出东西）", "装前 " + _bdRightBefore + "，装后 " + after);
                    j.Want(closeOk, "'关闭'按钮贴着变宽后的外出窗口右边沿、底边对齐，按钮中心点得到", line);
                    return BdVerdict(10, j, "背包槽装上背包", "'关闭'按钮跟着外出窗口右边沿走", "装前外出窗口右边 " + _bdRightBefore + "（" + _bdBeforeLine + "）；装后 " + line);
                }, false);
            BdStep("bd-route-pack-off", "路线图：把背包从背包槽卸到地面", null, () =>
            {
                if (!_bdPackOn) { _bdPackWhy = "前一步没装上背包，没有可卸的"; ProbeLog.Line("[终端] ✗ 第 10 步不过：卸背包 （原因：" + _bdPackWhy + "）"); return Fail(_bdPackWhy); }
                if (!BdDo(10, "把 backpack_small 从背包槽挪到地面", "move " + _bdPackUid + " ground")) return false;
                EmporiumEntry e = EmporiumEntry.Instance;
                GameSlotInventory slot = e != null ? e.afterhourPocketSlotInvBackpack : null;
                _bdPackOff = slot != null && slot.childItem == null;
                if (!_bdPackOff) { _bdPackWhy = "move 返回成功但背包槽还占着"; ProbeLog.Line("[终端] ✗ 第 10 步不过：卸背包 （原因：" + _bdPackWhy + "）"); return Fail(_bdPackWhy); }
                return true;
            }, null, false, 0.8f);
            BdStep("bd-route-pack-off-check", "核对卸下背包后'关闭'按钮仍贴着外出窗口右边沿", null, () => true,
                () =>
                {
                    string st = Term("bag state");
                    string line;
                    bool closeOk = DevConsoleBag.CloseOk(out line);
                    float after = ParseBagRight(line);
                    var j = new BdJudge();
                    j.Want(_bdPackOn && _bdPackOff, "背包先装上、再从背包槽卸下", "前一步没装上背包或没卸下，这一步测不出东西（" + _bdPackWhy + "）");
                    j.Want(Flag(st, "bag.close_button") == "1", "背包右边有'关闭'按钮", FirstLine(st));


                    j.Want(closeOk, "'关闭'按钮贴着外出窗口此刻的右边沿、底边对齐，按钮中心点得到", line);
                    return BdVerdict(10, j, "背包槽卸下背包", "'关闭'按钮跟着外出窗口右边沿走",
                        "装前外出窗口右边 " + _bdRightBefore + "，卸后 " + after + (Mathf.Abs(after - _bdRightBefore) < 2f ? "（回到装前）" : "（原版窗口没变窄）") + "；" + line);
                }, false);




            BdStep("bd-board-open-wide", "目标板，背包打开，背大背包（地面窗口变宽）",
                "目标板整块上挪、没缩，底下一排按钮（背包、出发、挑战、今晚不外出）整排露在背包窗口上面；'关闭'按钮在目标板右边的空地",
                () => BdDo(0, "摆出目标板", "goto board") && BdDo(0, "背包先收起", "bag collapse") && BdSwapPack("backpack_large") && BdDo(0, "在目标板按背包键", "key bag"),
                () =>
                {
                    string st = Term("bag state");
                    string ms = Term("measure");
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Open" && Flag(st, "bag.close_button") == "1", "背包打开、有'关闭'按钮", FirstLine(st));
                    j.Want(Flag(ms, "board_k") == "1", "目标板没缩", "board_k=" + Flag(ms, "board_k"));
                    j.Want(!CloseOnBoard(), "'关闭'按钮不压在目标板上（看板 526）", "按钮 " + BagCloseButton.DevRect + "，目标板 x " + TargetBoard.DevLeft + "–" + TargetBoard.DevRight + "、y " + TargetBoard.DevTop + "–" + TargetBoard.DevBottom + "，在地面窗口上面=" + BagCloseButton.DevAbove);
                    j.Want(BagCloseButton.DevAbove, "背包宽到'关闭'放不到右边、放在地面窗口上面（不是这个场面就测不到 526）", "DevAbove=" + BagCloseButton.DevAbove);
                    WantBoardClear(j);
                    return BdVerdict(2, j, "大背包、目标板上打开背包", "'关闭'按钮没压目标板", FirstLine(st) + "；按钮 " + BagCloseButton.DevRect + "，目标板 x " + TargetBoard.DevLeft + "–" + TargetBoard.DevRight + "、y " + TargetBoard.DevTop + "–" + TargetBoard.DevBottom);
                }, true, 1.2f);

            BdStep("bd-board-open-wide-back", "回路线图，背包打开", null,
                () => BdDo(0, "回路线图", "goto route") && BdDo(0, "打开背包", "bag open"), null, false, 1.0f);

            AddCloseSteps("bd-route", 11, "路线图");


            BdStep("bd-route-pan-force", "路线图：开发把地铁图比例下限临时调到 4（现有地点就放不下）", null,
                () => BdDo(13, "把地铁图比例下限临时调到 4", "routemap force 4"), null, false, 0.6f);
            BdStep("bd-route-pan", "路线图放不下时：能平移、点得中站", null, () => true,
                () =>
                {
                    string st = Term("routemap state");
                    var j = new BdJudge();
                    j.Want(st.Contains("pannable=1"), "放不下、能平移", FirstLine(st));
                    j.Want(Flag(st, "aspect") == "1", "横竖缩放比相等", Regex.Match(st, @"aspect=[^\n]*").Value);
                    bool h1ok;
                    string h1 = Term("routemap hit", out h1ok);
                    Match hm = Regex.Match(h1, @"站 (\d+) 圆心在屏幕 \((-?\d+), (-?\d+)\)");
                    int id = hm.Success ? int.Parse(hm.Groups[1].Value) : -1;
                    j.Want(h1ok, "平移前点站点得中", FirstLine(h1));
                    string panR = Term("routemap pan -120 -80");
                    bool h2ok;
                    string h2 = Term("routemap hit " + id, out h2ok);
                    Match hm2 = Regex.Match(h2, @"圆心在屏幕 \((-?\d+), (-?\d+)\)");
                    bool moved = hm.Success && hm2.Success && (hm.Groups[2].Value != hm2.Groups[1].Value || hm.Groups[3].Value != hm2.Groups[2].Value);
                    j.Want(moved, "拖动后站在屏幕上的位置变了", (hm.Success ? hm.Value : "量不到") + " → " + (hm2.Success ? hm2.Value : "量不到") + "；" + FirstLine(panR));
                    j.Want(h2ok, "平移后点站仍点得中", FirstLine(h2));
                    return BdVerdict(13, j, "路线图放不下时拖动", "能平移、站跟着挪、点站点得中", FirstLine(st) + "；" + FirstLine(h1) + "；" + FirstLine(panR) + "；" + FirstLine(h2));
                }, false);
            BdStep("bd-route-zoom-wheel", "路线图放不下时：滚轮放大两格（开发入口，和滚轮同一个 RouteMap.ZoomAt）", null,
                () =>
                {

                    Match was = Regex.Match(Term("routemap hit"), @"圆心在屏幕 \((-?\d+), (-?\d+)\)");
                    if (!BdDo(13, "滚轮放大两格", "routemap wheel 2")) return false;
                    Match now = Regex.Match(Term("routemap hit"), @"圆心在屏幕 \((-?\d+), (-?\d+)\)");
                    if (!was.Success || !now.Success) return true;
                    float k = 1920f / Screen.width;
                    string dx = ((Num(was.Groups[1].Value) - Num(now.Groups[1].Value)) * k).ToString("0", CultureInfo.InvariantCulture);
                    string dy = ((Num(was.Groups[2].Value) - Num(now.Groups[2].Value)) * k).ToString("0", CultureInfo.InvariantCulture);
                    return BdDo(13, "把那一站挪回原处", "routemap pan " + dx + " " + dy);
                }, null, false, 0.6f);
            BdStep("bd-route-zoom", "路线图滚轮缩放以后：横竖仍等比、点得中站", null, () => true,
                () =>
                {
                    string st = Term("routemap state");
                    bool hok;
                    string hit = Term("routemap hit", out hok);
                    var j = new BdJudge();
                    j.Want(!st.Contains("zoom=4 ") && !st.Contains("zoom=4\n") && Regex.IsMatch(st, @"zoom=[\d.]+"), "比例比 4 大了", Regex.Match(st, @"zoom=[\d.]+").Value);
                    j.Want(Flag(st, "aspect") == "1", "滚轮缩放后横竖比例仍相等", Regex.Match(st, @"aspect=[^\n]*").Value);
                    j.Want(hok, "缩放后点站仍点得中", FirstLine(hit));
                    return BdVerdict(13, j, "路线图放不下时滚轮缩放", "放大后横竖仍等比、点站点得中", FirstLine(st) + "；" + Regex.Match(st, @"aspect=[^\n]*").Value + "；" + FirstLine(hit));
                }, false);

            BdStep("bd-route-close", "比例下限恢复，背包收着，进一间营地的房", null, () =>
            {
                string slug = RoomSlug();
                if (slug == null) return Fail("没有营地的房");
                if (!BdDo(0, "地铁图比例下限恢复默认", "routemap force 0") || !BdDo(0, "背包收着", "bag collapse") || !BdDo(0, "进营地的房间", "goto room " + slug + " arm=1")) return false;
                _room = slug;
                return RunSession.Current != null || Fail("进了却没有战斗");
            }, null, false, 1.0f);

            BdStep("bd-battle-collapsed", "战斗，背包收起",
                "下面没有外出窗口和装备窗口；地图那块伸到画面底、底边和右栏齐，房间格子比常驻时大、不变形；底栏最左边有'背包'按钮（原版背包槽的淡图）",
                () => true,
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    _bdCellCollapsed = Num(Flag(ms, "cell"));
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Collapsed", "背包收着", sum);
                    j.Want(Flag(st, "bag.window") == "收起" && Flag(st, "gear") == "收起", "背包和装备栏都不显示", sum);
                    j.Want(Flag(st, "button") == "1", "底栏有'背包'按钮", sum);
                    j.Want(Flag(ms, "area") == "1", "地图伸到画面底（区域高对得上）", MeasureText(ms));
                    j.Want(Flag(ms, "bottom") == "1", "地图底边和右边那栏底边对齐", MeasureText(ms));
                    j.Want(Flag(ms, "left") == "1", "地图底板左边沿和路线图左窗左边沿一样（设计 x 24）", MeasureText(ms));
                    string barLine;
                    bool barOk = DevBarCheck.BarOk(out barLine);
                    j.Want(barOk && BattleView.DevBarLift == 0f, "底栏在原位（地图下面）、看得见", barLine);
                    return BdVerdict(14, j, "进房间后背包收着",
                        "地图伸到画面底、和右边那栏底边对齐，格子边长放大到 " + _bdCellCollapsed + "，底栏左边有'背包'按钮",
                        sum + "；" + MeasureText(ms) + "；" + barLine);
                }, true);

            BdStep("bd-battle-open", "战斗里按背包键临时打开",
                "外出窗口、装备窗口出现在底部盖住地图下沿；地图大小不变",

                () => BdDo(15, "战斗里按背包键", "key bag") && BattleView.DevHoverBar("bag") != "",
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    bool gridOk;
                    string grid = FirstLine(Term("hit grid=bag", out gridOk));
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Open", "背包打开", sum);
                    j.Want(Flag(st, "gear") == "显示", "装备栏也显示", sum);
                    j.Want(Flag(ms, "area") == "1", "地图大小不变", MeasureText(ms));
                    j.Want(gridOk, "背包每一格点下去都落在背包上、不漏到地图", grid);
                    j.Want(Flag(st, "bag.close_button") == "1", "背包右边有'关闭'按钮", sum);
                    j.Want(Flag(ms, "close") == "1", "'关闭'按钮在背包窗口右边、底边对齐，点得到", MeasureText(ms));

                    string barLine;
                    bool barOk = DevBarCheck.BarOk(out barLine);
                    string hintNow = BattleView.DevHintLine;
                    j.Want(barOk && BattleView.DevBarLift > 0f && hintNow != "", "底栏和提示行上移到背包那一排上面、看得见、按钮点得到，提示行有字", barLine + "；提示行“" + hintNow + "”");
                    barLine += "；提示行“" + hintNow + "”";
                    return BdVerdict(15, j, "战斗里按背包键能打开", "背包盖住地图下沿，地图大小没变，背包每一格都点得到、不会点到底下的地图，右边有'关闭'按钮；底栏连提示行上移到背包上面",
                        sum + "；" + MeasureText(ms) + "；背包逐格：" + grid + "；" + barLine);
                }, true);

            AddCloseSteps("bd-battle", 16, "战斗");

            BdStep("bd-battle-setting-off", "设置'夜行时收起背包'关掉：全部常驻",
                "和改之前一样：外出窗口、装备窗口在底部，地图底边在背包窗口顶边上面，底栏最左边没有'背包'按钮。拿这一张和改之前同一个房间的截图用 tools/img_diff.py 比",

                () => { BattleView.DevHoverEnd(); return BdDo(18, "关掉设置'夜行时收起背包'", "bag setting 0"); },
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    float cell = Num(Flag(ms, "cell"));
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Pinned", "背包常驻", sum);
                    j.Want(Flag(st, "fallback") == "0", "不是出问题退回的常驻", "fallback=" + Flag(st, "fallback"));
                    j.Want(Flag(st, "button") == "0", "底栏没有'背包'按钮", sum);
                    j.Want(Flag(ms, "clear") == "1", "地图和背包不叠", MeasureText(ms));
                    j.Want(Flag(ms, "area") == "1", "地图缩到背包上面（区域高对得上）", MeasureText(ms));
                    j.Want(_bdCellCollapsed > 0f && cell > 0f && cell <= _bdCellCollapsed, "格子不比收起时（" + _bdCellCollapsed + "）大", "格子 " + cell);
                    string barLine;
                    bool barOk = DevBarCheck.BarOk(out barLine);
                    j.Want(barOk && BattleView.DevBarLift == 0f, "底栏在原位（常驻时本来就在背包上面）、看得见", barLine);
                    return BdVerdict(18, j, "关掉设置'夜行时收起背包'",
                        "背包和装备栏回到底部常驻，地图缩到背包上面、不叠，格子变回 " + cell + "，'背包'按钮没了",
                        sum + "；" + MeasureText(ms) + "（收起时格子 " + _bdCellCollapsed + "，常驻不该比它大）；" + barLine);
                }, true, 1.0f);

            BdStep("bd-battle-setting-on", "设置开回来：收起、重排回去", null,
                () => BdDo(19, "把设置开回来", "bag setting 1"),
                null, false, 1.0f);

            BdStep("bd-battle-setting-on-check", "核对设置开回来以后", null, () => true,
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    float cell = Num(Flag(ms, "cell"));
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Collapsed", "背包收着", sum);
                    j.Want(Flag(st, "button") == "1", "底栏有'背包'按钮", sum);
                    j.Want(Flag(ms, "area") == "1", "地图伸到画面底", MeasureText(ms));
                    j.Want(Flag(ms, "bottom") == "1", "地图底边和右边那栏底边对齐", MeasureText(ms));
                    j.Want(Mathf.Abs(cell - _bdCellCollapsed) < 0.5f, "格子和第 14 步一样（" + _bdCellCollapsed + "）", "格子 " + cell);
                    return BdVerdict(19, j, "把设置开回来", "背包又收起，地图重新伸到画面底，格子回到 " + cell + "，'背包'按钮回来了",
                        sum + "；" + MeasureText(ms) + "（和第一次收起的格子 " + _bdCellCollapsed + " 一样）");
                }, false);

            AddBagDragSteps();

            BdStep("bd-battle-pin", "战斗中途 bag pin（走退回同一段 BagDock.Fallback）：这一晚常驻",
                "外出窗口、装备窗口在底部，地图重排到背包窗口上面、不叠；底栏没有'背包'按钮",
                () => BdDo(20, "战斗中途把背包钉成常驻", "bag pin"),
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    bool cellOk;
                    string hit = FirstLine(Term("hit cell=player", out cellOk));
                    bool keyOk;
                    string after = FirstLine(Term("key bag", out keyOk));
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Pinned", "背包常驻", sum);
                    j.Want(Flag(st, "fallback") == "1", "这一晚记成常驻", "fallback=" + Flag(st, "fallback"));
                    j.Want(Flag(st, "button") == "0", "底栏没有'背包'按钮", sum);
                    j.Want(Flag(ms, "clear") == "1", "地图和背包不叠", MeasureText(ms));
                    j.Want(Flag(ms, "area") == "1", "地图缩到背包上面（区域高对得上）", MeasureText(ms));
                    j.Want(cellOk, "角色脚下那一格点得到", hit);
                    j.Want(!keyOk, "再按背包键不响应", after);
                    return BdVerdict(20, j, "战斗中途把背包钉成常驻",
                        "地图重排到背包上面、不叠，角色脚下那一格点得到，再按背包键不响应",
                        sum + "；" + MeasureText(ms) + "；点击落点：" + hit + "；pin 后按背包：" + (keyOk ? "响应了" : "不响应（对）") + "，" + after);
                }, true, 1.0f);

            BdStep("bd-end", "收尾：设置恢复成开始前的值", null,
                () => BdDo(0, "设置恢复成开始前的值", "bag setting " + (_bdSettingBefore ? "1" : "0")),
                null, false, 0.3f);


            var tags = new Dictionary<string, string>
            {
                { "bd-setup", "准备" },
                { "bd-board-collapsed", "第 1/20 步" }, { "bd-board-open", "第 2/20 步" }, { "bd-board-closebtn-click", "第 3/20 步" }, { "bd-board-closebtn", "第 3/20 步" }, { "bd-board-esc", "第 4/20 步" },
                { "bd-board-shelf-open", "第 5/20 步" }, { "bd-board-shelf-keep", "第 5/20 步" }, { "bd-board-shelf-close", "第 6/20 步" }, { "bd-board-setting-off", "第 7/20 步" }, { "bd-board-setting-on", "第 8/20 步" }, { "bd-board-setting-on-check", "第 8/20 步" },
                { "bd-setup-route", "准备" },
                { "bd-route-collapsed", "第 9/20 步" }, { "bd-route-open", "第 10/20 步" }, { "bd-route-pack-clear", "第 10/20 步" }, { "bd-route-pack-on", "第 10/20 步" }, { "bd-route-pack-on-check", "第 10/20 步" }, { "bd-route-pack-off", "第 10/20 步" }, { "bd-route-pack-off-check", "第 10/20 步" },
                { "bd-route-closebtn-click", "第 11/20 步" }, { "bd-battle-closebtn-click", "第 16/20 步" }, { "bd-route-closebtn", "第 11/20 步" }, { "bd-route-esc", "第 12/20 步" }, { "bd-route-pan-force", "第 13/20 步" }, { "bd-route-pan", "第 13/20 步" }, { "bd-route-zoom-wheel", "第 13/20 步" }, { "bd-route-zoom", "第 13/20 步" }, { "bd-route-close", "准备" },
                { "bd-battle-collapsed", "第 14/20 步" }, { "bd-battle-open", "第 15/20 步" }, { "bd-battle-closebtn", "第 16/20 步" }, { "bd-battle-esc", "第 17/20 步" },
                { "bd-battle-setting-off", "第 18/20 步" }, { "bd-battle-setting-on", "第 19/20 步" }, { "bd-battle-setting-on-check", "第 19/20 步" },
                { "bd-battle-pin", "第 20/20 步" }, { "bd-end", "收尾" },
            };
            foreach (Step st in _steps) { string tg; if (tags.TryGetValue(st.Slug, out tg)) st.Tag = tg; }
        }


        private static string TopHit(string hit) { return Regex.Match(hit ?? "", @"hit\|1\|[^\n]*").Value; }


        private static bool BdSwapPack(string id)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            GameSlotInventory slot = e != null ? e.afterhourPocketSlotInvBackpack : null;
            if (slot == null) return Fail("没有背包槽");
            if (slot.childItem != null && !BdDo(0, "把背包槽里的背包挪到地面", "move " + slot.childItem.uniqueId + " ground")) return false;
            bool ok;
            string sp = Term("spawn " + id + " where=ground", out ok);
            Match m = Regex.Match(sp ?? "", @"item\|(\d+)\|" + id + @"\|");
            if (!ok || !m.Success) return Fail("生成不了 " + id + "：" + FirstLine(sp));
            if (!BdDo(0, "把 " + id + " 装进背包槽", "move " + m.Groups[1].Value + " packslot")) return false;
            return (slot.childItem != null && slot.childItem.identifier == id) || Fail(id + " 没装进背包槽");
        }


        private static void WantBoardClear(BdJudge j)
        {
            j.Want(TargetBoard.DevBottom <= BagCloseButton.DevBagTop + 0.5f, "目标板整块在背包窗口上面（看板 637）", "目标板底 " + TargetBoard.DevBottom + "，背包顶 " + BagCloseButton.DevBagTop);
            foreach (string name in new[] { Loc.T("nightrun.pack.next"), Loc.T("nightrun.board.skip") })
            {
                string hit = Term("hit name=" + name);
                string top = TopHit(hit);
                j.Want(top.Contains("window=我们的 nightrun_board") && !top.Contains("click=-"), "'" + name + "'按钮中心点得到", top == "" ? FirstLine(hit) : top);
            }
        }


        private static bool CloseOnBoard()
        {
            Rect b = BagCloseButton.DevRect;
            return b.xMin < TargetBoard.DevRight && b.xMax > TargetBoard.DevLeft && b.yMin < TargetBoard.DevBottom && b.yMax > TargetBoard.DevTop;
        }








        private static void AddBoardSteps()
        {
            BdStep("bd-board-collapsed", "目标板，背包收起",
                "下面没有外出窗口和装备窗口；目标板原大小、在屏幕正中；'地点'一栏下面、和'出发''今晚不外出'同一排有'背包'按钮",
                () => true,
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    string go = Term("hit name=" + Loc.T("nightrun.pack.next"));
                    string goTop = TopHit(go);
                    string bag = Term("hit name=背包 cover=1");
                    string bagTop = TopHit(bag);
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Collapsed", "背包收着", sum);
                    j.Want(Flag(st, "bag.window") == "收起" && Flag(st, "gear") == "收起", "背包和装备栏都不显示", sum);
                    j.Want(Mathf.Abs(Reserve(st)) < 0.5f, "底下空 0", "底下空 " + Reserve(st));
                    j.Want(Flag(st, "button") == "1", "有'背包'按钮", sum);
                    j.Want(Flag(st, "bag.close_button") == "0", "收着时没有'关闭'按钮", sum);
                    j.Want(Flag(ms, "board") == "1", "目标板内容在分区里、不压背包", FirstLine(ms));
                    j.Want(Flag(ms, "board_k") == "1", "目标板没缩（board_k=1）", "board_k=" + Flag(ms, "board_k"));
                    bool centered;
                    string where = TargetBoard.DevCenter(out centered);
                    j.Want(centered, "目标板上下左右都在屏幕正中", where);
                    j.Want(goTop.Contains("window=我们的 nightrun_board") && !goTop.Contains("click=-"), "'出发'按钮中心最上层是目标板的按钮", goTop == "" ? FirstLine(go) : goTop);
                    j.Want(bagTop.Contains("window=我们的 nightrun_board") && !bagTop.Contains("click=-"), "'背包'按钮中心最上层是它自己", bagTop == "" ? FirstLine(bag) : bagTop);
                    j.Want(bag.Contains("cover_count=0"), "'背包'按钮上面没有别的看得见的图压着", Regex.Match(bag, @"cover_count=\d+").Value);
                    return BdVerdict(1, j, "目标板上背包收着", "目标板原大小没缩，'出发'点得到，左下'背包'按钮在、最上层是它自己",
                        sum + "；" + FirstLine(ms) + "；出发：" + goTop + "；背包按钮：" + bagTop);
                }, true);

            BdStep("bd-board-open", "目标板，按背包键临时打开",
                "外出窗口、装备窗口照原版位置出现在底部，盖在目标板上面；目标板左右不动、挪到上面让开原版小包，没缩；背包右边有'关闭'",
                () => BdDo(2, "在目标板按背包键", "key bag"),
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    bool gridOk;
                    string grid = FirstLine(Term("hit grid=bag", out gridOk));
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Open", "背包打开", sum);
                    j.Want(Flag(st, "bag.window") == "显示" && Flag(st, "gear") == "显示", "背包和装备栏都显示", sum);
                    j.Want(Flag(ms, "board_k") == "1", "目标板没缩", "board_k=" + Flag(ms, "board_k"));
                    bool centered;
                    string where = TargetBoard.DevCenter(out centered);
                    j.Want(centered && Flag(ms, "board") == "1", "目标板左右在正中、挪到小包顶边以上", where + "；" + FirstLine(ms));
                    j.Want(gridOk, "背包每一格点下去都落在背包上", grid);
                    j.Want(Flag(st, "bag.close_button") == "1", "背包右边有'关闭'按钮", sum);
                    j.Want(Flag(ms, "close") == "1", "'关闭'按钮在背包窗口旁边、点得到", MeasureText(ms));
                    j.Want(!CloseOnBoard(), "'关闭'按钮不压在目标板上（不压'今晚不外出'，看板 526）", "按钮 " + BagCloseButton.DevRect + "，目标板 x " + TargetBoard.DevLeft + "–" + TargetBoard.DevRight + "、y " + TargetBoard.DevTop + "–" + TargetBoard.DevBottom);
                    return BdVerdict(2, j, "在目标板按背包键能打开", "背包盖在目标板下面一截，目标板没缩，背包每一格都点得到，右边有'关闭'按钮",
                        sum + "；" + FirstLine(ms) + "；背包逐格：" + grid);
                }, true);

            AddCloseSteps("bd-board", 3, "目标板");

            BdStep("bd-board-shelf-open", "目标板上开店里的库存窗口：背包自动打开",
                "目标板藏起来；库存窗口在背包窗口正上方，外出窗口、装备窗口打开；背包右边没有'关闭'",
                () => BdDo(5, "点'库存'", "shelf open"),
                () =>
                {
                    string sh = Term("shelf state");
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    bool gridOk;
                    string grid = FirstLine(Term("hit grid=bag", out gridOk));
                    var j = new BdJudge();
                    j.Want(Flag(sh, "shelf.open") == "1", "库存窗口开着", FirstLine(sh));
                    j.Want(Flag(st, "bag.mode") == "Open", "背包跟着打开", sum);
                    j.Want(Flag(st, "holds").Contains("store"), "打开的理由是库存窗口（holds 有 store）", "holds=" + Flag(st, "holds"));
                    j.Want(Flag(sh, "above") == "1", "库存窗口在背包窗口上面", FirstLine(sh));
                    j.Want(Flag(sh, "board_shown") == "0", "目标板让位", FirstLine(sh));
                    j.Want(gridOk, "背包每一格点下去都落在背包上", grid);
                    j.Want(Flag(st, "bag.close_button") == "0", "库存开着时背包右边没有'关闭'按钮（看板 420）", sum);
                    return BdVerdict(5, j, "开店里的库存窗口", "背包自动打开，库存窗口摆在背包上面，目标板让开，背包每一格都点得到",
                        FirstLine(sh) + "；背包逐格：" + grid);
                }, true, 1.0f);


            BdStep("bd-board-shelf-keep", "库存开着：按 Esc、按背包键，背包都不收", null, () => true,
                () =>
                {
                    string esc = Term("bag esc");
                    string escSt = Term("bag state");
                    bool keyOk;
                    string key = FirstLine(Term("key bag", out keyOk));
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string sh = Term("shelf state");
                    string escLine = Regex.Match(esc, @"按了 Esc[^\n]*").Value;
                    var j = new BdJudge();
                    j.Want(esc.Contains("没用掉"), "Esc 不归背包（照原版走）", escLine);
                    j.Want(Flag(escSt, "bag.mode") == "Open", "按 Esc 后背包还开着", FirstLine(escSt));
                    j.Want(!keyOk, "按背包键不收背包", key);
                    j.Want(Flag(st, "bag.mode") == "Open" && Flag(st, "bag.window") == "显示" && Flag(st, "gear") == "显示", "背包和装备栏还在", sum);
                    j.Want(Flag(st, "holds").Contains("store"), "打开的理由还在（holds 有 store）", "holds=" + Flag(st, "holds"));
                    j.Want(Flag(sh, "shelf.open") == "1", "库存窗口还开着", FirstLine(sh));
                    return BdVerdict(5, j, "库存开着时按 Esc、按背包键", "背包和装备栏都没收", escLine + "；" + key + "；" + sum);
                }, false, 0.6f);

            BdStep("bd-board-shelf-close", "关库存窗口：背包收回", null,
                () => BdDo(6, "点'关闭库存'", "shelf close"),
                () =>
                {
                    string sh = Term("shelf state");
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    var j = new BdJudge();
                    j.Want(Flag(sh, "shelf.open") == "0", "库存窗口关了", FirstLine(sh));
                    j.Want(Flag(st, "bag.mode") == "Collapsed", "背包收回", sum);
                    j.Want(Flag(st, "bag.window") == "收起" && Flag(st, "gear") == "收起", "背包和装备栏都收起", sum);
                    j.Want(Flag(st, "holds") == "-", "没有自动打开的理由了", "holds=" + Flag(st, "holds"));
                    j.Want(Flag(sh, "board_shown") == "1", "目标板回来", FirstLine(sh));
                    j.Want(Flag(st, "button") == "1", "'背包'按钮还在", sum);
                    return BdVerdict(6, j, "关掉库存窗口", "背包收回，目标板回来，'背包'按钮在", FirstLine(sh));
                }, false, 0.6f);

            BdStep("bd-board-setting-off", "目标板上关掉设置'夜行时收起背包'：常驻",
                "和改之前一样：外出窗口、装备窗口在底部，目标板在背包窗口上面、不叠（背包大时整块缩小），没有'背包'按钮",
                () => BdDo(7, "关掉设置'夜行时收起背包'", "bag setting 0"),
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Pinned", "背包常驻", sum);
                    j.Want(Flag(st, "bag.window") == "显示", "外出窗口显示", sum);
                    j.Want(Flag(st, "button") == "0", "没有'背包'按钮", sum);
                    j.Want(Flag(ms, "board") == "1", "目标板内容在分区里、底边不压背包窗口（原来的缩放）", FirstLine(ms));
                    j.Want(Flag(ms, "board_clear") == "1", "目标板外框在屏幕上不压背包窗口顶边", MeasureText(ms));
                    return BdVerdict(7, j, "目标板上关掉设置'夜行时收起背包'", "背包回到底部常驻，目标板在它上面、不叠（" + TargetBoard.DevScaleLine + "），'背包'按钮没了",
                        sum + "；" + FirstLine(ms) + "；" + MeasureText(ms));
                }, true, 1.0f);

            BdStep("bd-board-setting-on", "目标板上把设置开回来", null,
                () => BdDo(8, "把设置开回来", "bag setting 1"), null, false, 1.0f);

            BdStep("bd-board-setting-on-check", "核对目标板上设置开回来以后", null, () => true,
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    string ms = Term("measure");
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Collapsed", "背包收着", sum);
                    j.Want(Flag(st, "bag.window") == "收起", "外出窗口收起", sum);
                    j.Want(Flag(st, "button") == "1", "'背包'按钮回来", sum);
                    j.Want(Flag(ms, "board_k") == "1" && Flag(ms, "board") == "1", "目标板原大小、内容装得下", FirstLine(ms));
                    bool centered;
                    string where = TargetBoard.DevCenter(out centered);
                    j.Want(centered, "目标板回到屏幕正中", where);
                    return BdVerdict(8, j, "目标板上把设置开回来", "背包又收起，目标板原大小，'背包'按钮回来了", sum + "；" + FirstLine(ms));
                }, false);


            BdStep("bd-pop-intro", "过掉挑战的第一次提示", null,
                () => BdDo(0, "开挑战", "challenge open") && (!ChallengeWindow.IntroOpen || BdDo(0, "确认提示", "challenge ok")), null, false, 0.6f);
            AddPopSteps("bd-pop-challenge", "挑战窗口", "challenge open", "challenge cancel", () => ChallengeWindow.DevWin);
            AddPopSteps("bd-pop-look", "外观窗口", "look open", "look close", () => LookWindow.DevWin);
        }




        private static void AddPopSteps(string prefix, string name, string open, string close, Func<RectTransform> win)
        {
            BdStep(prefix + "-collapsed", "背包收着开" + name, null, () => BdDo(0, "开" + name, open),
                () => PopVerdict(name + "：背包收着打开", win(), false), false, 0.6f);
            BdStep(prefix + "-open", name + "开着，按背包键打开", name + "整个在背包上面，底下的按钮没被盖住",
                () => BdDo(0, "按背包键", "key bag"), () => PopVerdict(name + "：背包打开", win(), true), true);
            BdStep(prefix + "-back", name + "开着，按背包键收起", null, () => BdDo(0, "按背包键", "key bag"),
                () => PopVerdict(name + "：背包又收起", win(), false), false, 0.6f);
            BdStep(prefix + "-close", "关" + name, null, () => BdDo(0, "关" + name, close), null, false, 0.3f);
        }


        private static string PopVerdict(string what, RectTransform win, bool bagOpen)
        {
            if (win == null) return "不对：" + what + "：窗口没开";
            float k = win.localScale.x, x = win.anchoredPosition.x, y = -win.anchoredPosition.y, w = win.sizeDelta.x * k, h = win.sizeDelta.y * k;
            bool ok = Mathf.Abs(x + w / 2f - 960f) <= 2f && (bagOpen ? y >= 0f && y + h <= 717.5f : Mathf.Abs(y + h / 2f - 540f) <= 2f);
            return (ok ? "对" : "不对") + "：" + what + "，x " + Mathf.Round(x) + "–" + Mathf.Round(x + w) + "、y " + Mathf.Round(y) + "–" + Mathf.Round(y + h);
        }






        private static void AddCloseSteps(string prefix, int n, string where)
        {

            BdStep(prefix + "-closebtn-click", where + "：点背包右边的'关闭'按钮", null,
                () => BdDo(n, "点'关闭'按钮（开发：调按钮自己的 OnClick）", "bag close"), null, false, 0.6f);
            BdStep(prefix + "-closebtn", where + "：核对点了'关闭'以后", null,
                () => true,
                () =>
                {
                    string st = Term("bag state");
                    string sum = FirstLine(st);
                    var j = new BdJudge();
                    j.Want(Flag(st, "bag.mode") == "Collapsed", "背包收起", sum);
                    j.Want(Flag(st, "bag.window") == "收起" && Flag(st, "gear") == "收起", "背包和装备栏都收起", sum);
                    j.Want(Flag(st, "bag.close_button") == "0", "'关闭'按钮跟着没了", sum);
                    j.Want(Flag(st, "button") == "1", "'背包'按钮还在", sum);
                    return BdVerdict(n, j, where + "点'关闭'按钮", "背包收起，'关闭'按钮没了，'背包'按钮露出来", sum);
                }, false, 0.6f);

            BdStep(prefix + "-esc", where + "：再打开背包，按 Esc", null,
                () => BdDo(n + 1, "再打开背包", "bag open"),
                () =>
                {
                    string bst = Term("bag state");
                    string before = FirstLine(bst);
                    string esc = Term("bag esc");
                    string ast = Term("bag state");
                    string sum = FirstLine(ast);
                    var j = new BdJudge();
                    j.Want(Flag(bst, "bag.mode") == "Open", "按 Esc 前背包开着", before);
                    j.Want(esc.Contains("被用掉"), "Esc 被用来收背包（不开暂停菜单）", Regex.Match(esc, @"按了 Esc[^\n]*").Value);
                    j.Want(Flag(ast, "bag.mode") == "Collapsed", "按 Esc 后背包收起", sum);
                    return BdVerdict(n + 1, j, where + "背包开着时按 Esc", "背包收起，Esc 没去开暂停菜单", before + " → " + sum);
                }, false, 0.6f);
        }
    }
}


namespace NightRun
{




    internal static partial class DevInspect
    {
        private static Vector2 _bdDragged, _bdDragWant, _bdDragGot;
        private static string _bdDragTop = "";
        private static bool _bdDragHit;

        private static Camera BdBagCamera(RectTransform rt)
        {
            Canvas c = rt.GetComponentInParent<Canvas>();
            Canvas root = c != null ? c.rootCanvas : null;
            return root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
        }

        private static Vector2 BdBagScreen()
        {
            RectTransform rt = BagDock.Bag.rectTransform;
            return RectTransformUtility.WorldToScreenPoint(BdBagCamera(rt), rt.TransformPoint(Vector3.zero));
        }


        private static bool BdDrag(Vector2 delta)
        {
            PixelWindow bag = BagDock.Bag;
            TreeNodeRender back = BagDrag.Back;
            if (bag == null || back == null || EventSystem.current == null) return Fail("没有外出窗口或它的底板");
            RectTransform rt = bag.rectTransform;
            Vector2 from = RectTransformUtility.WorldToScreenPoint(BdBagCamera(rt), rt.TransformPoint(new Vector3(bag.widthPixels * 0.7f, -6f, 0f)));
            var data = new PointerEventData(EventSystem.current) { position = from, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            _bdDragTop = "没有";
            for (Transform t = top != null ? top.transform : null; t != null; t = t.parent) _bdDragTop = (t == top.transform ? "" : _bdDragTop + " < ") + t.name;
            _bdDragTop += "；点 " + from;
            GameObject handler = top != null ? ExecuteEvents.GetEventHandler<IDragHandler>(top) : null;
            _bdDragHit = handler == back.gameObject;
            Vector2 before = BdBagScreen();
            GameObject go = back.gameObject;
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.beginDragHandler);
            data.position = from + delta;
            ExecuteEvents.Execute(go, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.endDragHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
            _bdDragWant = delta;
            _bdDragGot = BdBagScreen() - before;
            _bdDragged = rt.anchoredPosition;
            return true;
        }

        private static int _bdJitter, _bdSamples;
        private static string _bdJitterWhat = "";

        private static string BdSpots()
        {
            PixelWindow bag = BagDock.Bag, gear = GearWindow.Window, trash = TrashWindow.Shown ? TrashWindow.Window : null;
            string s = "";
            foreach (PixelWindow w in new[] { bag, gear, trash })
                s += w != null && w.rectTransform != null ? w.rectTransform.anchoredPosition.ToString("0.#") + "×" + w.rectTransform.localScale.x.ToString("0.###") + " " : "- ";
            return s;
        }


        private static void BdSample(string last, int left)
        {
            string now = BdSpots();
            _bdSamples++;
            if (last != null && now != last) { _bdJitter++; _bdJitterWhat = last + " → " + now; }
            if (left > 0) ModHelper.Delay(NightRunMod.Id, 0.02f, () => ProbeLog.Try("看窗口抖不抖", () => BdSample(now, left - 1)));
        }

        private static void AddBagCorner(string slug, string name, float x, float y)
        {
            BdStep("bd-corner-" + slug, "拖到" + name, null,
                () => BdDrag(new Vector2(x * Screen.width, y * Screen.height)), null, false, 1.0f);
            BdStep("bd-corner-" + slug + "-watch", name + "：开始盯三个窗口", null,
                () => { _bdJitter = 0; _bdSamples = 0; _bdJitterWhat = ""; _bdDragged = BagDock.Bag.rectTransform.anchoredPosition; BdSample(null, 60); return true; }, null, false, 3.0f);
            BdStep("bd-corner-" + slug + "-check", name + "：核对不抖、没出屏", "三个窗口停在" + name, () => true,
                () =>
                {
                    string box;
                    bool outside = BagDock.DevOutOfCanvas(BagDock.Bag, out box);
                    var j = new BdJudge();
                    j.Want(_bdSamples > 20, "采到 20 次以上", _bdSamples.ToString());
                    j.Want(_bdJitter == 0, "停手后三个窗口一次都不动", _bdJitter + " 次，最后一次 " + _bdJitterWhat);
                    j.Want(!outside, "外出窗口整个在画布里", box);
                    j.Want((BagDock.Bag.rectTransform.anchoredPosition - _bdDragged).sqrMagnitude < 0.25f, "位置没变", BagDock.Bag.rectTransform.anchoredPosition.ToString());
                    return BdVerdict(24, j, "拖到" + name, "停得住、不抖、不出屏", "采 " + _bdSamples + " 次变了 " + _bdJitter + " 次；" + BdSpots() + "；" + box);
                }, true, 0.5f);
        }

        private static string BdStayed(int step, string doing)
        {
            string st = Term("bag state");
            PixelWindow bag = BagDock.Bag;
            Vector2 now = bag.rectTransform.anchoredPosition;
            var j = new BdJudge();
            j.Want(BagDrag.Moved, "记着玩家拖过", "没记着");
            j.Want((now - _bdDragged).sqrMagnitude < 0.25f, "外出窗口还在 " + _bdDragged, now.ToString());
            return BdVerdict(step, j, doing, "外出窗口还在拖到的地方", "外出窗口 " + now + "；" + FirstLine(st));
        }

        private static void AddBagDragSteps()
        {

            BdStep("bd-drag-open", "背包打开，准备拖", null, () => BdDo(0, "背包打开", "bag open"), null, false, 1.0f);
            BdStep("bd-drag", "抓着外出窗口标题栏往左上拖", "地面、口袋、背包那个窗口到了屏幕中间偏左，销毁窗口贴着它，装备窗口留在屏幕左侧",
                () => BdDrag(new Vector2(-Screen.width * 0.12f, Screen.height * 0.25f)),
                () =>
                {
                    var j = new BdJudge();
                    j.Want(_bdDragHit, "标题栏上最先接住拖动的是窗口底板", _bdDragTop);
                    j.Want((_bdDragGot - _bdDragWant).magnitude < 6f, "窗口跟着鼠标走了 " + _bdDragWant + " 屏幕像素", _bdDragGot.ToString());
                    j.Want(BagDrag.Moved, "记着玩家拖过", "没记着");
                    PixelWindow gear = GearWindow.Window;
                    Vector2 gp = gear != null ? gear.rectTransform.anchoredPosition : new Vector2(-999f, -999f);
                    j.Want(gear != null && (gp - new Vector2(GearWindow.SideX, GearWindow.SideY)).sqrMagnitude < 1f, "装备窗口还在屏幕左侧", gp.ToString());
                    return BdVerdict(21, j, "拖外出窗口", "跟着鼠标走，装备窗口留在左侧", "拖 " + _bdDragWant + " 实走 " + _bdDragGot + "，现在 " + _bdDragged + "，射线最上层 " + _bdDragTop);
                }, true, 1.5f);

            BdStep("bd-drag-route", "离开房间到路线图", null,
                () => BdDo(0, "回路线图", "goto route") && BdDo(0, "背包打开", "bag open"), null, false, 1.5f);
            BdStep("bd-drag-route-check", "路线图上核对位置", "外出窗口还在拖到的地方", () => true,
                () => BdStayed(22, "出房间到路线图"), true, 1.0f);

            BdStep("bd-drag-room", "收起背包、进房间、再打开", null, () =>
            {
                string slug = RoomSlug();
                if (slug == null) return Fail("没有营地的房");
                return BdDo(0, "背包收起", "bag collapse") && BdDo(0, "进房间", "goto room " + slug + " arm=1") && BdDo(0, "背包打开", "bag open");
            }, null, false, 1.5f);
            BdStep("bd-drag-room-check", "房间里核对位置", "外出窗口还在拖到的地方", () => true,
                () => BdStayed(23, "收起、进房、再打开"), true, 1.0f);


            AddBagCorner("lt", "左上角", -2f, 2f);
            AddBagCorner("rt", "右上角", 2f, 2f);
            AddBagCorner("rb", "右下角", 2f, -2f);
            AddBagCorner("lb", "左下角", -2f, -2f);

            BdStep("bd-drag-reset", "忘掉拖过的位置，回原版摆法", null, () => { BagDrag.Reset(); return true; }, null, false, 1.0f);
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static int _bsTok;
        private static int _bsSamples, _bsDeviations;
        private static float _bsLastDeviationAt;
        private static float _bsStart;
        private static Vector2 _bsMinePos;
        private static float _bsMineScale;
        private static float _bsS0;

        private static float BsItemScale(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            if (el == null || el.handler == null || el.handler.rectTransform == null) return -1f;
            return el.handler.rectTransform.localScale.x;
        }

        private static PixelWindow BsBag()
        {
            return EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
        }

        private static string BsV(Vector2 v) { return "(" + v.x.ToString("0.##") + ", " + v.y.ToString("0.##") + ")"; }

        private static void BsStep(string slug, string name, Func<bool> stage, float pause)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = false, Pause = pause,
                Stage = () =>
                {
                    _index.AppendLine("—— " + name + " ——");
                    bool ok = false;
                    ProbeLog.Try("bagscale：" + name, () => ok = stage());
                    return ok;
                }
            });
        }


        private static bool BsGearClear(out string note)
        {
            PixelWindow bag = BsBag(), gw = GearWindow.DevWindow;
            if (bag == null || gw == null) { note = "装备窗口或背包窗口没了"; return false; }
            float gs = gw.rectTransform.localScale.x;
            Vector2 gp = gw.rectTransform.anchoredPosition;
            bool over = BsOverlap(gw, bag);
            note = "装备窗口 " + BsV(gp) + " " + gw.widthPixels + "×" + gw.heightPixels + " 缩放 " + gs.ToString("0.###") + (over ? "，压住了背包窗口" : "，不压背包窗口");
            return !over && Mathf.Abs(gs - 1f) < 0.001f;
        }


        private static bool BsOverlap(PixelWindow a, PixelWindow b)
        {
            Vector2 p = a.rectTransform.anchoredPosition, q = b.rectTransform.anchoredPosition;
            float s = a.rectTransform.localScale.x, t = b.rectTransform.localScale.x;
            return p.x < q.x + b.widthPixels * t - 0.5f && p.x + a.widthPixels * s > q.x + 0.5f
                   && p.y - a.heightPixels * s < q.y - 0.5f && p.y > q.y - b.heightPixels * t + 0.5f;
        }

        private static void AddBagScaleSteps()
        {

            BsStep("bs-setup", "背大包、右手拿霰弹枪、路线图开着", () =>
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
                string why;
                if (!RunSession.DevHoldGunId("shotgun", "“壁垒”霰弹枪", out why)) return Fail("右手拿不上霰弹枪：" + why);
                return RunSession.DevStage("route", 0) || Fail("摆不出路线图");
            }, 2.0f);

            MCheck("bs-slid", "装备窗口竖在左侧（看板 1058）：背包那一排放得下，长夜不缩背包窗口", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return "不对：没有背包窗口";
                float s = bag.rectTransform.localScale.x;
                string gear;
                bool ok = BsGearClear(out gear) && Mathf.Abs(s - 1f) < 0.001f && !GearWindow.DevForeign;
                return (ok ? "对" : "不对") + "：背包窗口缩放 " + s.ToString("0.####") + "，当作别人在管 " + GearWindow.DevForeign + "；" + gear;
            });


            MCheck("bs-a-off", "A 对照：补丁关掉（DevOff），原版 TryAcceptAll 把一件东西挪来挪去，图标缩放应该变成 s、s²……", () =>
            {
                ItemScaleKeepPatch.DevOff = true;

                PixelWindow scaled = BsBag();
                if (scaled != null) scaled.rectTransform.localScale = new Vector3(0.8f, 0.8f, 1f);
                _bsS0 = 0.8f;
                try
                {
                    bool allOne; int moved;
                    string r = BsMoves(true, out allOne, out moved);
                    bool ok = !allOne && moved >= 5;
                    return (ok ? "对" : "不对") + "（对照：要有不是 1 的）：背包窗口缩放 " + _bsS0.ToString("0.####") + "；" + r;
                }
                finally { ItemScaleKeepPatch.DevOff = false; }
            });

            MCheck("bs-a-on", "A：补丁开着，同样挪来挪去（地面、背包、地面、背包、地面、口袋、店里），图标缩放应一直是 1", () =>
            {
                ItemScaleKeepPatch.DevOff = false;
                PixelWindow scaled = BsBag();
                if (scaled != null) scaled.rectTransform.localScale = new Vector3(0.8f, 0.8f, 1f);
                bool allOne; int moved;
                string r = BsMoves(false, out allOne, out moved);
                bool ok = allOne && moved >= 5;
                return (ok ? "对" : "不对") + "：背包窗口缩放 " + (BsBag() != null ? BsBag().rectTransform.localScale.x.ToString("0.####") : "?") + "；" + r;
            });


            BsStep("bs-b1-start", "B1：模拟别的 mod，每 0.1 秒把背包窗口缩放设成 0.8、位置设成固定值，持续 4 秒", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return Fail("没有背包窗口");
                Vector2 p = bag.rectTransform.anchoredPosition;
                BsStartLoop(0.8f, new Vector2(p.x + 25f, p.y), true, 40, "B1");
                return true;
            }, 5.2f);

            MCheck("bs-b1-check", "B1 核对：日志有'被别处改了'、之后不再写背包窗口、装备窗口不缩放、不压背包窗口", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return "不对：窗口没了";
                Vector2 bp = bag.rectTransform.anchoredPosition;
                string gear;
                bool ok = BsGearClear(out gear) && GearWindow.DevForeign && _bsDeviations == 0 && Mathf.Abs(bag.rectTransform.localScale.x - 0.8f) < 0.001f;
                return (ok ? "对" : "不对") + "：当作别人在管 " + GearWindow.DevForeign + "；40 次采样里我们改回去的有 " + _bsDeviations + " 次（预期 0）；背包窗口缩放 " + bag.rectTransform.localScale.x.ToString("0.###")
                    + " 位置 " + BsV(bp) + "；" + gear + "；LayoutTop " + GearWindow.LayoutTop(bag).ToString("0.#");
            });


            BsStep("bs-b3-close", "B3：关装备窗口（和回店同一条 Close(true)），背包窗口缩放不被我们设回 1；别人不管了（缩放设回 1、Validate(true)）后再开", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return Fail("没有背包窗口");
                float before = bag.rectTransform.localScale.x;
                bool foreignBefore = GearWindow.DevForeign;
                GearWindow.DevCloseLikeLeave();
                float after = bag.rectTransform.localScale.x;
                bool keep = Mathf.Abs(after - before) < 0.001f && before < 0.99f;
                string line = (keep && foreignBefore && !GearWindow.DevForeign ? "对" : "不对") + "：关之前当作别人在管 " + foreignBefore + "，背包窗口缩放 " + before.ToString("0.###") + " → 关之后 " + after.ToString("0.###")
                    + "（别人管时不设回 1）；关之后状态复位 " + !GearWindow.DevForeign;
                _index.AppendLine("    自动核对：" + line);
                ProbeLog.Line("[bagscale] B3 " + line);

                bag.rectTransform.localScale = Vector3.one;
                EmporiumEntry.Instance.Validate(true);
                GearWindow.DevReopen();
                return true;
            }, 2.0f);

            MCheck("bs-b3-reopen", "B3 核对：再开后没有被判成别人在管、背包窗口缩放是我们自己算的", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return "不对：没有背包窗口";
                bool ok = !GearWindow.DevForeign;
                return (ok ? "对" : "不对") + "：当作别人在管 " + GearWindow.DevForeign + "；背包窗口缩放 " + bag.rectTransform.localScale.x.ToString("0.###") + "，DevRowScale " + GearWindow.DevRowScale.ToString("0.###") + "（手上没拿枪时预期 1、不缩）";
            });


            BsStep("bs-b2-start", "B2：模拟别的 mod 只改位置（不缩放），每 0.1 秒设成固定位置，持续 4 秒", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return Fail("没有背包窗口");
                Vector2 p = bag.rectTransform.anchoredPosition;
                BsStartLoop(-1f, new Vector2(p.x + 40f, p.y), true, 40, "B2");
                return true;
            }, 5.2f);

            MCheck("bs-b2-check", "B2 核对：位置连着三次不是我们设的 → 切到别人在管；之后我们不再写位置", () =>
            {
                bool ok = GearWindow.DevForeign && _bsDeviations >= 1 && _bsDeviations <= 3 && _bsLastDeviationAt < 3.0f;
                PixelWindow bag = BsBag();
                return (ok ? "对" : "不对") + "：当作别人在管 " + GearWindow.DevForeign + "；40 次采样里我们改回去的有 " + _bsDeviations + " 次（切换前最多 3 次），最后一次在第 " + _bsLastDeviationAt.ToString("0.0") + " 秒（预期 3 秒内）；背包窗口缩放 "
                    + (bag != null ? bag.rectTransform.localScale.x.ToString("0.###") : "?") + " 位置 " + (bag != null ? BsV(bag.rectTransform.anchoredPosition) : "?");
            });



            BsStep("bs-b4-start", "B4：右手拿霰弹枪，模拟别的 mod 把背包窗口按在原版的位置（缩放 1），持续 4 秒", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return Fail("没有背包窗口");
                string why;
                if (!RunSession.DevHoldGunId("shotgun", "“壁垒”霰弹枪", out why)) return Fail("右手拿不上霰弹枪：" + why);
                bag.rectTransform.localScale = Vector3.one;
                EmporiumEntry.Instance.Validate(true);
                BsStartLoop(-1f, bag.rectTransform.anchoredPosition, true, 40, "B4");
                return true;
            }, 5.2f);

            MCheck("bs-b4-check", "B4 核对：当作别人在管；装备窗口不缩放、不压背包窗口", () =>
            {
                PixelWindow bag = BsBag();
                if (bag == null) return "不对：窗口没了";
                Vector2 bp = bag.rectTransform.anchoredPosition;
                string gear;
                bool ok = BsGearClear(out gear) && GearWindow.DevForeign;
                return (ok ? "对" : "不对") + "：当作别人在管 " + GearWindow.DevForeign + "；背包窗口左上角 " + BsV(bp) + " 缩放 " + bag.rectTransform.localScale.x.ToString("0.###") + "；" + gear;
            });


            BsStep("bs-end", "收尾：别的 mod 不管了，背包窗口缩放设回 1、Validate(true)，关再开装备窗口复位", () =>
            {
                PixelWindow bag = BsBag();
                if (bag != null) bag.rectTransform.localScale = Vector3.one;
                GearWindow.DevCloseLikeLeave();
                if (EmporiumEntry.Instance != null) EmporiumEntry.Instance.Validate(true);
                GearWindow.DevReopen();
                return true;
            }, 1.0f);
        }

#if !NR_RELEASE




        private static void AddGearOverSteps()
        {
            Vector2? saved = null;
            BsStep("gv-setup", "目标板：背大包、打开背包、右手拿霰弹枪", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!BdDo(0, "摆出目标板", "goto board") || !BdDo(0, "背包先收起", "bag collapse") || !BdSwapPack("backpack_large") || !BdDo(0, "在目标板按背包键", "key bag")) return false;
                string why;
                if (!RunSession.DevHoldGunId("shotgun", "“壁垒”霰弹枪", out why)) return Fail("右手拿不上霰弹枪：" + why);
                saved = GearDrag.DevPos;
                return true;
            }, 2.0f);

            BsStep("gv-drag", "装备窗口拖到地面窗口上", () =>
            {
                PixelWindow bag = BsBag(), gw = GearWindow.DevWindow;
                if (bag == null || gw == null) return Fail("窗口没开");
                Vector2 bp = bag.rectTransform.anchoredPosition;
                GearDrag.DevPlace(new Vector2(bp.x - 100f, bp.y - bag.heightPixels + gw.heightPixels));
                return true;
            }, 1.0f);

            BsStep("gv-drag-click", "点地面窗口（ToFront(true)）", () => GvClick(), 1.0f);
            GvShot("gv-shot-drag", "拖到地面窗口上、点过地面窗口以后");

            BsStep("gv-pin", "位置还原成没拖过；模拟别的 mod 把地面窗口按在原版的位置，持续 8 秒", () =>
            {
                GearDrag.DevPlace(null);
                PixelWindow bag = BsBag();
                if (bag == null) return Fail("没有背包窗口");
                bag.rectTransform.localScale = Vector3.one;
                EmporiumEntry.Instance.Validate(true);

                BsStartLoop(-1f, new Vector2(80f, bag.rectTransform.anchoredPosition.y), true, 80, "gearover");
                return true;
            }, 4.0f);

            BsStep("gv-pin-click", "点地面窗口（ToFront(true)）", () => GvClick(), 1.0f);
            GvShot("gv-shot-pin", "地面窗口被按在原处、点过地面窗口以后");

            BsStep("gv-end", "收尾：装备窗口位置还原", () => { _bsTok++; GearDrag.DevPlace(saved); return true; }, 0.5f);
        }

        private static bool GvClick()
        {
            PixelWindow bag = BsBag();
            if (bag == null) return Fail("没有背包窗口");
            bag.ToFront(true);
            return true;
        }

        private static void GvShot(string slug, string name)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = "装备窗口整块在地面窗口上面或两边不挨着，标题和两列格子都在",
                Stage = () => true,
                Check = () =>
                {
                    PixelWindow bag = BsBag(), gw = GearWindow.DevWindow;
                    if (bag == null || gw == null || !bag.IsVisible() || !gw.IsVisible()) return "不对：窗口没开着";
                    RectTransform b = bag.rectTransform, m = gw.rectTransform;
                    Vector2 bp = b.anchoredPosition, gp = m.anchoredPosition;
                    float overlap = Mathf.Min(gp.x + gw.widthPixels * m.localScale.x, bp.x + bag.widthPixels * b.localScale.x) - Mathf.Max(gp.x, bp.x);
                    bool above = m.parent == b.parent && m.GetSiblingIndex() > b.GetSiblingIndex();
                    bool hit = BsOverlap(gw, bag);
                    bool ok = slug == "gv-shot-drag" ? hit && above : !hit || above;
                    return (ok ? "对" : "不对") + "：" + (hit ? "叠着" : "不挨着") + "，装备窗口 " + BsV(gp) + " " + gw.widthPixels + "×" + gw.heightPixels + " 缩放 " + m.localScale.x.ToString("0.###") + " 层 " + m.GetSiblingIndex()
                        + "；地面窗口 " + BsV(bp) + " " + bag.widthPixels + "×" + bag.heightPixels + " 层 " + b.GetSiblingIndex()
                        + "；横向叠 " + overlap.ToString("0.#") + "；别人在管 " + GearWindow.DevForeign;
                }
            });
        }
#endif





        private static string BsMoves(bool offRun, out bool allOne, out int moved)
        {
            allOne = true; moved = 0;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return "没有外出的东西";
            GameItem it = WSpawn("energy_drink");
            if (it == null) { allOne = false; return "能量饮料放不到地面上"; }
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            var sb = new StringBuilder();
            sb.Append("（" + (offRun ? "补丁关" : "补丁开") + "）起点 " + GameBridge.WhereIs(it) + " 缩放 " + BsItemScale(it).ToString("0.####"));
            string[] names = { "背包", "地面", "背包", "地面", "口袋", "店里" };
            for (int i = 0; i < names.Length + 0; i++)
            {
                string before = GameBridge.WhereIs(it);
                string target = names[i];
                bool did = false;
                if (target == "背包" && pack != null) { GraphUtils.TryAcceptAll(pack, it, -1); did = true; }
                else if (target == "地面" && e.afterhourInventory != null) { did = GameBridge.DevToGround(it); }
                else if (target == "口袋")
                {
                    foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                        if (pocket != null && pocket.childItem == null) { pocket.TryAcceptAll(it); did = true; break; }
                }
                else if (target == "店里") { ModHelper.MoveItemToInventory(it); did = true; }
                string after = GameBridge.WhereIs(it);
                float sc = BsItemScale(it);
                bool changed = after != before;
                if (changed) moved++;
                if (Mathf.Abs(sc - 1f) > 0.001f) allOne = false;
                sb.Append("；第" + (i + 1) + "次→" + target + (did ? "" : "（没法试）") + (changed ? "" : "（没换地方）") + " [" + after + "] 缩放 " + sc.ToString("0.####"));
            }
            ProbeLog.Line("[bagscale] " + sb);
            return sb.ToString();
        }





        private static void BsStartLoop(float scale, Vector2 pos, bool setPos, int n, string tag)
        {
            _bsTok++;
            _bsSamples = 0; _bsDeviations = 0; _bsLastDeviationAt = 0f;
            _bsStart = Time.realtimeSinceStartup;
            _bsMinePos = pos; _bsMineScale = scale;
            ProbeLog.Line("[bagscale] " + tag + " 开始：模拟别的 mod，缩放 " + (scale > 0f ? scale.ToString("0.##") : "不动") + "，位置 " + BsV(pos) + "，" + n + " 次 × 0.1 秒");
            BsTick(_bsTok, 0, n, tag);
        }

        private static void BsTick(int tok, int i, int n, string tag)
        {
            if (tok != _bsTok) return;
            PixelWindow bag = BsBag();
            if (bag == null) return;
            RectTransform rt = bag.rectTransform;
            float t = Time.realtimeSinceStartup - _bsStart;
            if (i > 0)
            {
                _bsSamples++;
                bool dev = (rt.anchoredPosition - _bsMinePos).sqrMagnitude > 0.0001f || (_bsMineScale > 0f && Mathf.Abs(rt.localScale.x - _bsMineScale) > 0.0005f);
                if (dev)
                {
                    _bsDeviations++;
                    _bsLastDeviationAt = t;
                    ProbeLog.Line("[bagscale] " + tag + " " + t.ToString("0.0") + " 秒：背包窗口被改回我们算的值：缩放 " + rt.localScale.x.ToString("0.###") + " 位置 " + BsV(rt.anchoredPosition));
                }
            }
            if (i % 5 == 0)
            {
                PixelWindow gw = GearWindow.DevWindow;
                ProbeLog.Line("[bagscale] " + tag + " " + t.ToString("0.0") + " 秒：背包窗口缩放 " + rt.localScale.x.ToString("0.###") + " 位置 " + BsV(rt.anchoredPosition)
                    + "；装备窗口缩放 " + (gw != null ? gw.rectTransform.localScale.x.ToString("0.###") + " 位置 " + BsV(gw.rectTransform.anchoredPosition) : "没开") + "；别人在管 " + GearWindow.DevForeign);
            }
            if (i >= n) { ProbeLog.Line("[bagscale] " + tag + " 停止模拟：采样 " + _bsSamples + " 次，被我们改回的 " + _bsDeviations + " 次"); return; }
            if (_bsMineScale > 0f) rt.localScale = new Vector3(_bsMineScale, _bsMineScale, 1f);
            rt.anchoredPosition = _bsMinePos;
            ModHelper.Delay(NightRunMod.Id, 0.1f, () => BsTick(tok, i + 1, n, tag));
        }
    }
}



namespace NightRun
{










    internal static partial class DevInspect
    {

        private const string GrBand = "bandage_item";
        private static readonly List<GameItem> _grMine = new List<GameItem>();
        private static GameItem _grMachine;
        private static RouteNode _grA, _grB;
        private static List<GameItem> _grBefore = new List<GameItem>();
        private static Dictionary<GameItem, string> _grNames = new Dictionary<GameItem, string>();

        private static List<GameItem> GrGround()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return e != null && e.afterhourInventory != null && e.afterhourInventory.childItems != null ? new List<GameItem>(e.afterhourInventory.childItems) : new List<GameItem>();
        }


        private static List<GameItem> GrPieces()
        {
            var l = new List<GameItem>();
            foreach (GameItem t in GrGround())
            {
                if (t == null) continue;
                l.Add(t);
                foreach (GameItem c in t.FindAllChildItems())
                    if (c != null && c.parentInventory is GameGridInventory && c.parentInventory.GetParentItem() != null) l.Add(c);
            }
            return l;
        }

        private static bool GrEnter(RouteNode n)
        {
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            Refill();
            if (!RunSession.DevEnterAny(n.Id)) return Fail("进不了 #" + n.Id);
            BattleView.DevSettle();
            return true;
        }

        private static bool GrRegistered(GameItem it) { return GameBridge.IsRegistered(RunSession.DevCarriedNow, it); }

        private static void AddGroundSteps()
        {
            _room = "ground";

            MCheck("gr-setup", "回目标板，鼠患储藏区出发（今晚没有特殊情况），挑两间有人的房 A、B", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.RatId] = TonightKind.None;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                Route r = RunSession.DevRoute;
                List<RouteNode> rooms = Tonight.Order(r).Where(n => n.Layout != null && n.Kind != RoomKind.Rest).ToList();
                if (rooms.Count < 3) return "不对：有人的房不到三间（" + rooms.Count + "）";

                int kit = GrGround().Count;
                if (!GrEnter(rooms[0])) return "不对：" + _why;
                _grA = rooms[1];
                _grB = rooms[2];


                if (r.Net)
                {
                    bool found = false;
                    for (int i = 1; i < rooms.Count && !found; i++)
                        for (int j = 1; j < rooms.Count && !found; j++)
                        {
                            if (i == j) continue;
                            RouteNode a = rooms[i], b = rooms[j];
                            if (r.Edges.Any(e => e.Kind != EdgeKind.Rubble && ((e.A == a.Id && e.B == b.Id) || (e.A == b.Id && e.B == a.Id)))) { _grA = a; _grB = b; found = true; }
                        }
                }
                return "对：测试装备 " + kit + " 件留在 #" + rooms[0].Id + "；A = #" + _grA.Id + "，B = #" + _grB.Id;
            });

            MCheck("gr-put", "进 A（地上是空的）：放 10 件（撬棍 3、战斗匕首 3、手电 3、绷带 1，搜到的路），加 1 台冰箱当机器", () =>
            {
                if (!GrEnter(_grA)) return "不对：" + _why;
                if (GrGround().Count != 0) return "不对：A 间地上本来就有 " + GrGround().Count + " 件（应为空）";
                _grMine.Clear();
                string why;
                foreach (string id in new[] { "crowbar", "crowbar", "crowbar", "combat_knife", "combat_knife", "combat_knife", Abilities.FlashlightId, Abilities.FlashlightId, Abilities.FlashlightId, GrBand })
                {
                    GameItem it = RunSession.DevFound(id, out why);
                    if (it == null) return "不对：" + why;
                    if (!_grMine.Contains(it)) _grMine.Add(it);
                }
                _grMachine = RunSession.DevFound("fridge", out why);
                if (_grMachine == null) return "不对：冰箱 " + why;
                RunSession.DevMarkMachine(_grMachine, "fridge");
                bool onGround = _grMine.All(DevSpots.OnGround) && DevSpots.OnGround(_grMachine);
                GameItem band = _grMine.FirstOrDefault(x => x.identifier == GrBand);
                bool reg = band != null && GrRegistered(band);
                bool ok = onGround && reg && _grMine.Count == 10 && RunSession.DevGroundRoom == _grA.Id;
                return (ok ? "对" : "不对") + "：放下 " + _grMine.Count + " 件加冰箱，都在地上 " + onGround + "；绷带算带着的 " + reg
                    + "；地面归 #" + RunSession.DevGroundRoom + "；地上一共 " + GrGround().Count + " 件";
            });

            MCheck("gr-to-b", "去 B：地上是 B 的（第一次进，空的），A 的东西都不在地上、不算带着的", () =>
            {
                _grBefore = GrPieces();
                _grNames = _grBefore.ToDictionary(x => x, x => HomeReturn.NameOf(x));
                int had = GrGround().Count;
                if (!GrEnter(_grB)) return "不对：" + _why;
                List<GameItem> now = GrGround();
                GameItem band = _grMine.FirstOrDefault(x => x.identifier == GrBand);
                bool gone = _grMine.All(x => !DevSpots.OnGround(x) && RunSession.GroundStashed(x)) && RunSession.GroundStashed(_grMachine);
                bool unreg = band != null && !GrRegistered(band);
                bool ok = now.Count == 0 && gone && unreg && RunSession.DevGroundStashed(_grA.Id) == had && RunSession.DevGroundRoom == _grB.Id;
                return (ok ? "对" : "不对") + "：B 间地上 " + now.Count + " 件（应为 0）；A 存着 " + RunSession.DevGroundStashed(_grA.Id) + " 件（离开时地上 " + had + "）；"
                    + "A 的东西都存起来了 " + gone + "；绷带不算带着的 " + unreg + "；地面归 #" + RunSession.DevGroundRoom;
            });

            MCheck("gr-back-a", "回 A：机器在；少了的和记录那一句列的名字一样；没丢的绷带算回带着的", () =>
            {
                if (!GrEnter(_grA)) return "不对：" + _why;
                bool machine = DevSpots.OnGround(_grMachine);
                List<GameItem> lost = _grBefore.Where(x => !DevSpots.OnGround(x)).ToList();
                var lostNames = lost.Select(x => _grNames[x]).OrderBy(x => x).ToList();
                var logNames = RunSession.DevGroundLastLost.OrderBy(x => x).ToList();
                bool same = lostNames.SequenceEqual(logNames);
                string want = logNames.Count > 0 ? Loc.T("nightrun.log.ground_lost", string.Join(Loc.T("nightrun.run.list_sep"), RunSession.DevGroundLastLost.ToArray())) : null;
                List<string> tail = BattleView.DevLogTail(12);
                bool logged = want == null ? !tail.Any(l => l.Contains(Loc.T("nightrun.log.ground_lost", "").TrimEnd('。', '.'))) : tail.Any(l => l.Contains(want));
                bool bandOk = _grMine.Where(x => x.identifier == GrBand).All(x => !DevSpots.OnGround(x) || GrRegistered(x));
                bool ok = machine && same && logged && bandOk && RunSession.DevGroundStashed(_grA.Id) == 0;
                return (ok ? "对" : "不对") + "：机器在地上 " + machine + "；掷前 " + _grBefore.Count + " 件，少了 " + lost.Count + " 件（" + string.Join("、", lostNames.ToArray()) + "）；"
                    + "记录列的 " + logNames.Count + " 件（" + string.Join("、", logNames.ToArray()) + "）一样 " + same + "；战斗记录里有那一句 " + logged + "（'" + (want ?? "没丢，不写") + "'）；没丢的绷带算带着的 " + bandOk;
            });

            MCheck("gr-zero", "模组设置里地面物品丢失几率拖到 0（看板 106），再去 B 回 A：一件不少，记录不写", () =>
            {
                int was = ModSettings.DevSetGroundLoss(0);
                if (was < 0) return "不对：模组设置没登记上地面物品丢失几率";
                try
                {
                    if (!GrEnter(_grB)) return "不对：" + _why;
                    List<GameItem> before = _grMine.Where(x => RunSession.GroundStashed(x)).ToList();
                    if (!GrEnter(_grA)) return "不对：" + _why;
                    int back = before.Count(DevSpots.OnGround);
                    bool ok = before.Count > 0 && back == before.Count && RunSession.DevGroundLastLost.Count == 0 && DevSpots.OnGround(_grMachine);
                    return (ok ? "对" : "不对") + "：滑块原来 " + was + "%，改成 " + ModSettings.GroundLossPct(-1) + "%；存进 A 的 " + before.Count + " 件，回来在地上 " + back + " 件；记录列了 " + RunSession.DevGroundLastLost.Count + " 件（应为 0）";
                }
                finally { ModSettings.DevSetGroundLoss(was); }
            });

            MCheck("gr-bag", "B 地上放两个装着东西的背包，去 A 回 B，只让甲包本身丢、乙包里一件丢（看板 161）：甲包连里面一起没、记录列全、地上没多出东西；乙包还在、里面剩一件", () =>
            {

                if (!GrEnter(_grB)) return "不对：" + _why;
                if (GrGround().Count != 0) return "不对：B 间地上本来就有 " + GrGround().Count + " 件（应为空）";
                string why;
                var made = new List<GameItem>();
                Func<string, GameItem> found = id => { GameItem x = RunSession.DevFound(id, out why); if (x != null) made.Add(x); return x; };
                GameItem bagA = found("backpack_large"), a1 = found("crowbar"), a2 = found(Abilities.FlashlightId);
                foreach (GameItem x in new[] { a1, a2 }) if (x != null && bagA != null) { GameItem y = x; ProbeLog.Try("放进甲包", () => GraphUtils.TryAcceptAll(bagA, y, -1)); }
                GameItem bagB = found("backpack_medium"), b1 = found("combat_knife"), b2 = found(GrBand);
                foreach (GameItem x in new[] { b1, b2 }) if (x != null && bagB != null) { GameItem y = x; ProbeLog.Try("放进乙包", () => GraphUtils.TryAcceptAll(bagB, y, -1)); }
                if (made.Count != 6) return "不对：生成了 " + made.Count + " 件（应为 6），地上 " + GrGround().Count + " 件";
                Func<GameItem, GameItem, bool> inBag = (x, bag) => x.parentInventory != null && x.parentInventory.GetParentItem() == bag;
                if (!inBag(a1, bagA) || !inBag(a2, bagA) || !inBag(b1, bagB) || !inBag(b2, bagB)) return "不对：东西没放进背包";
                if (!DevSpots.OnGround(bagA) || !DevSpots.OnGround(bagB)) return "不对：背包不在地上";
                var nameA = new[] { bagA, a1, a2 }.Select(x => HomeReturn.NameOf(x)).ToList();
                string nameB1 = HomeReturn.NameOf(b1);
                if (!GrEnter(_grA)) return "不对：" + _why;
                int stashedTops = RunSession.DevGroundStashed(_grB.Id);
                RunSession.DevGroundLoseOnly = new HashSet<GameItem> { bagA, b1 };
                if (!GrEnter(_grB)) return "不对：" + _why;
                List<GameItem> now = GrGround();
                bool aGone = new[] { bagA, a1, a2 }.All(x => x == null || x.parentInventory == null);
                bool bStays = DevSpots.OnGround(bagB) && inBag(b2, bagB) && b1.parentInventory == null;
                bool noSpill = now.Count == stashedTops - 1;
                var want = nameA.Concat(new[] { nameB1 }).OrderBy(x => x).ToList();
                var got = RunSession.DevGroundLastLost.OrderBy(x => x).ToList();
                bool logOk = want.SequenceEqual(got);
                bool ok = aGone && bStays && noSpill && logOk && RunSession.GroundStashed(_grMachine);
                return (ok ? "对" : "不对") + "：甲包和里面两件都没了 " + aGone + "；乙包在地上、里面剩绷带、匕首没了 " + bStays
                    + "；地上 " + now.Count + " 件（存进去时 " + stashedTops + " 件，应少 1、没倒出东西）；记录列的（" + string.Join("、", got.ToArray()) + "）应为（" + string.Join("、", want.ToArray()) + "）" + logOk
                    + "；机器还存在 A 间 " + RunSession.GroundStashed(_grMachine);
            });

            MCheck("gr-done", "A 记成做完、人去 B：路线图上 A 能点（CanEnter，不算新房间 Choices），点进去任务一开局就算做完、站在哪都能走，地面换回 A 的", () =>
            {
                if (!GrEnter(_grB)) return "不对：" + _why;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                Route r = RunSession.DevRoute;
                _grA.Done = true;
                bool can = r.CanEnter(_grA), notNew = !r.Choices().Contains(_grA);
                int stashed = RunSession.DevGroundStashed(_grA.Id);
                bool entered = RunSession.DevEnterNode(_grA.Id);
                BattleView.DevSettle();
                Battle b = RunSession.Current;
                bool done = b != null && b.WasDone && b.ObjectiveDone;
                bool cleared = b != null && b.Cleared;
                bool ground = RunSession.DevGroundRoom == _grA.Id && DevSpots.OnGround(_grMachine);
                bool ok = can && notNew && entered && done && ground;
                return (ok ? "对" : "不对") + "：A 能进 " + can + "；不在新房间里 " + notNew + "；点进去了 " + entered + "；任务算做完 " + done + "（房里没人了 " + cleared + "）；"
                    + "地面归 #" + RunSession.DevGroundRoom + "（A 存着 " + stashed + " 件），机器在地上 " + DevSpots.OnGround(_grMachine);
            });

            MCheck("gr-all", "再去 B、几率改成 100% 回 A：除了机器全没了", () =>
            {
                if (!GrEnter(_grB)) return "不对：" + _why;
                RunSession.DevGroundLossPct = 100;
                if (!GrEnter(_grA)) return "不对：" + _why;
                List<GameItem> left = GrGround();
                bool ok = left.Count == 1 && left[0] == _grMachine && RunSession.DevGroundLastLost.Count > 0;
                return (ok ? "对" : "不对") + "：A 间地上剩 " + left.Count + " 件（" + string.Join("、", left.Select(x => x.identifier).ToArray()) + "，应只剩冰箱）；记录列了 " + RunSession.DevGroundLastLost.Count + " 件";
            });

            MCheck("gr-home", "机器留在 A、人去 B，撤离送回店：机器进了店里，各房间存着的清空", () =>
            {
                if (_grMachine == null) return "不对：前面没放上冰箱";
                if (!GrEnter(_grB)) return "不对：" + _why;
                RunSession.DevAbandonRoom();
                bool stashed = RunSession.GroundStashed(_grMachine);
                RunSession.DevGroundHome();
                GameInventory inv = _grMachine.parentInventory;
                bool home = inv != null && !DevSpots.OnGround(_grMachine) && !RunSession.GroundStashed(_grMachine);
                bool ok = stashed && home && RunSession.DevGroundStashed(_grA.Id) == 0;
                return (ok ? "对" : "不对") + "：去 B 后冰箱存在 A " + stashed + "；送回后在 " + (inv != null ? inv.identifier ?? inv.GetType().Name : "哪儿都不在") + "（应在店里）；A 还存着 " + RunSession.DevGroundStashed(_grA.Id) + " 件";
            });

            MCheck("gr-names", "掉落表里每样东西（连垃圾、废金属）：丢失记录用的名字和画面显示名一样（看板 162）", () =>
            {
                var ids = new SortedSet<string> { SiteLoot.JunkId, SiteLoot.ScrapId };
                foreach (SiteLootTable t in SiteLoot.Tables.Values)
                {
                    for (int k = 0; k < 4; k++) foreach (var e in Opened(t.Tier((LootTier)k))) ids.Add(e.Key);
                    foreach (var e in t.Junk) ids.Add(e.Key);
                }
                var bad = new List<string>();
                int n = 0;
                foreach (string id in ids)
                {
                    GameItem it = GameBridge.SpawnById(id);
                    if (it == null) { bad.Add(id + " 生成不了"); continue; }
                    n++;
                    string log = HomeReturn.NameOf(it), shown = DevLayoutExport.ItemName(it);
                    if (id == SiteLoot.JunkId || id == "toilet_paper" || id == "paper_towel" || log != shown)
                        ProbeLog.Line("[162] " + id + "：identifier " + it.identifier + "；name " + it.name + "；显示 " + shown + "；记录 " + log + "；图 " + it.spriteAtlasPath + "/" + it.spritePath);
                    if (log != shown) bad.Add(id + " 记录'" + log + "' 显示'" + shown + "'");
                    ProbeLog.Try("销毁 " + id, () => it.Destroy());
                }
                return (bad.Count == 0 ? "对" : "不对") + "：查了 " + n + " 样，名字对不上 " + bad.Count + "（" + string.Join("；", bad.ToArray()) + "）";
            });

            MCheck("gr-clean","收尾：回目标板，销毁这一组生成、还在的东西", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                RunSession.DevStage("board", 0);
                int n = 0;
                foreach (GameItem it in _grMine.Concat(new[] { _grMachine }))
                    if (it != null && it.parentInventory != null) { GameItem x = it; ProbeLog.Try("销毁 " + x.identifier, () => x.Destroy()); n++; }
                _grMine.Clear();
                _grMachine = null;
                return "对：销毁 " + n + " 件";
            });
        }
    }
}



namespace NightRun
{







    internal static partial class DevInspect
    {
        private static RouteNode _g158A, _g158B;

        private static void AddGround158Steps()
        {
            MCheck("gr158-setup", "回目标板，鼠患储藏区出发，进一间房把出发时的地面留在那儿，挑两间有人的房 A、B", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.RatId] = TonightKind.None;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                Route r = RunSession.DevRoute;
                List<RouteNode> rooms = Tonight.Order(r).Where(n => n.Layout != null && n.Kind != RoomKind.Rest).ToList();
                if (rooms.Count < 3) return "不对：有人的房不到三间（" + rooms.Count + "）";
                if (!GrEnter(rooms[0])) return "不对：" + _why;
                _g158A = rooms[1];
                _g158B = rooms[2];
                if (!GrEnter(_g158B)) return "不对：" + _why;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                return "对：人在 B = #" + _g158B.Id + "（地上 " + GrGround().Count + " 件），A = #" + _g158A.Id;
            });

            MCheck("gr158", "出发后扔在地上的不传送回店：库存来的撬棍，背包里的放回原处，A 地上的、B 地上存着的不放回；预设来的战斗匕首，拿起过再扔的不送回，一直在地上的照旧送回", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null || e.afterhourInventory == null) return "不对：没有店";
                if (_g158A == null) return "不对：前一步没摆好";
                string why;
                var made = new List<GameItem>();
                foreach (string id in new[] { "crowbar", "crowbar", "crowbar", "combat_knife", "combat_knife", "satchel", "combat_knife", "satchel", "combat_knife" })
                {
                    GameItem it = GameBridge.DevStoreGive(id, out why);
                    if (it == null) { foreach (GameItem m in made) m.Destroy(); return "不对：" + why; }
                    made.Add(it);
                }
                GameItem kept = made[0], here = made[1], there = made[2], picked = made[3], never = made[4];
                GameItem bagPlain = made[5], inPlain = made[6], bagPulled = made[7], inPulled = made[8];
                GameInventory keptFrom = kept.parentInventory;
                foreach (GameItem it in new[] { kept, here, there }) HomeReturn.Remember(it);
                RunSession.DevAddPulled(picked);
                RunSession.DevAddPulled(never);
                foreach (GameItem it in new[] { inPulled, inPlain, bagPulled }) RunSession.DevAddPulled(it);
                GraphUtils.TryAcceptAll(bagPlain, inPlain, -1);
                GraphUtils.TryAcceptAll(bagPulled, inPulled, -1);
                bool inBags = bagPlain.FindAllChildItems().Contains(inPlain) && bagPulled.FindAllChildItems().Contains(inPulled);

                GameItem bag = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
                foreach (GameItem it in new[] { kept, picked })
                {
                    if (bag != null) GraphUtils.TryAcceptAll(bag, it, -1);
                    if (!DevSpots.OnBody(it)) GraphUtils.TryAcceptAll(e.afterhourPocketSlotInvLeft, it, -1);
                    if (!DevSpots.OnBody(it)) GraphUtils.TryAcceptAll(e.afterhourPocketSlotInvRight, it, -1);
                }
                bool keptOnBody = DevSpots.OnBody(kept), pickedOnBody = DevSpots.OnBody(picked);
                RunSession.DevPrunePulled();
                bool prunedPicked = !RunSession.DevPulledHas(picked), keptNever = RunSession.DevPulledHas(never);

                GameBridge.DevToGround(there, here, picked, never);
                if (!GrEnter(_g158A)) return "不对：" + _why;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                foreach (GameItem it in new[] { here, picked, never, bagPlain, bagPulled }) GameBridge.DevToGround(it, here, picked, never, bagPlain, bagPulled);
                inBags = inBags && bagPlain.FindAllChildItems().Contains(inPlain) && bagPulled.FindAllChildItems().Contains(inPulled) && DevSpots.OnGround(inPlain) && DevSpots.OnGround(inPulled);
                bool setup = keptOnBody && pickedOnBody && DevSpots.OnGround(here) && DevSpots.OnGround(picked) && DevSpots.OnGround(never) && RunSession.GroundStashed(there);

                HomeReturn.ReturnCarried();
                RunSession.DevReturnStrays();
                bool keptHome = kept.parentInventory == keptFrom;
                bool hereStays = DevSpots.OnGround(here), thereStays = RunSession.GroundStashed(there), pickedStays = DevSpots.OnGround(picked);
                bool neverHome = never.parentInventory != null && !DevSpots.OnGround(never) && !DevSpots.OnBody(never);
                bool plainHome = DevSpots.OnGround(bagPlain) && !bagPlain.FindAllChildItems().Contains(inPlain) && inPlain.parentInventory != null && !DevSpots.OnGround(inPlain);
                bool pulledHome = !DevSpots.OnGround(bagPulled) && bagPulled.parentInventory != null && bagPulled.FindAllChildItems().Contains(inPulled);
                bool ok = inBags && plainHome && pulledHome && setup && prunedPicked && keptNever && keptHome && hereStays && thereStays && pickedStays && neverHome;
                string res = (ok ? "对" : "不对") + "：摆好了 " + setup + "（库存来的在身上 " + keptOnBody + "，预设拿起过的在身上过 " + pickedOnBody
                    + "，A 地上三件 " + (DevSpots.OnGround(here) || hereStays) + "，B 地上的存进了 B " + thereStays + "）；"
                    + "预设拿起过的不再记着 " + prunedPicked + "、一直在地上的还记着 " + keptNever + "；回店后：身上的回了原库存 " + keptHome
                    + "（在 " + (kept.parentInventory != null ? kept.parentInventory.identifier ?? kept.parentInventory.GetType().Name : "哪儿都不在") + "）；"
                    + "A 地上的库存来的留在地上 " + hereStays + "；B 存着的还存着 " + thereStays + "；预设拿起过又扔的留在地上 " + pickedStays + "；预设一直在地上的送回店里 " + neverHome
                    + "；装在地上包里的：摆好了 " + inBags + "，包不是预设拿来的只送里面那件 " + plainHome + "，包也是预设拿来的整只送 " + pulledHome;

                RunSession.DevGroundHome();
                foreach (GameItem it in made) if (it != null && it.parentInventory != null) { GameItem x = it; ProbeLog.Try("销毁 " + x.identifier, () => x.Destroy()); }
                HomeReturn.EndTrip();
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                RunSession.DevStage("board", 0);
                return res;
            });
        }
    }
}



namespace NightRun
{






    internal static partial class DevInspect
    {
        private static void AddGround222Steps()
        {
            MCheck("gr222", "库存来的手枪出门后装上消音器变大，回店不压住旁边的东西、不伸出库存", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null || e.invElement == null) return "不对：没有店";
                string why;
                var made = new List<GameItem>();
                GameItem gun = GameBridge.DevStoreGive("handmade_pistol", out why);
                if (gun == null) return "不对：" + why;
                made.Add(gun);
                GameItem sil = GameBridge.DevStoreGive("silencer", out why);
                if (sil == null) { Gr222Clean(made); return "不对：" + why; }
                made.Add(sil);
                GameInventory from = gun.parentInventory;
                GridShape before = gun.modifiedShape;
                HomeReturn.Remember(gun);

                GameItem bag = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
                if (bag != null) GraphUtils.TryAcceptAll(bag, gun, -1);
                if (!DevSpots.OnBody(gun)) GraphUtils.TryAcceptAll(e.afterhourPocketSlotInvLeft, gun, -1);
                if (!DevSpots.OnBody(gun)) GraphUtils.TryAcceptAll(e.afterhourPocketSlotInvRight, gun, -1);
                if (!DevSpots.OnBody(gun)) { Gr222Clean(made); return "不对：手枪放不到身上"; }

                GraphUtils.TryAcceptAll(gun, sil, -1);
                bool fitted = sil.parentInventory != null && sil.parentInventory.GetParentItem() == gun;
                GridShape now = new GridShapeBuilder(gun.modifiedShape).SetTransform(before);
                var grown = new List<int[]>();
                for (int gx = now.minX; gx <= now.maxX; gx++)
                    for (int gy = now.minY; gy <= now.maxY; gy++)
                        if (now.Get(gx, gy) != 0 && before.Get(gx, gy) == 0) grown.Add(new[] { gx, gy });
                if (!fitted || grown.Count == 0)
                {
                    Gr222Clean(made);
                    return "不对：消音器装上 " + fitted + "，枪变大多出的格子 " + grown.Count + "（记的 " + before.globalWidth + "×" + before.globalHeight + "，现在 " + gun.modifiedShape.globalWidth + "×" + gun.modifiedShape.globalHeight + "）";
                }

                GameItem block = ModHelper.SpawnItem("bandage_item");
                string blockAt = "没放（多出的格子都在库存外或被占）";
                if (block != null)
                {
                    made.Add(block);
                    foreach (int[] c in grown)
                    {
                        GridShape at = new GridShapeBuilder(block.modifiedShape).SetTransform(c[0], c[1], false, 0);
                        if (HomeReturn.TryPlaceAt(block, from, at, 1, "[gr222]")) { blockAt = "(" + c[0] + "," + c[1] + ")"; break; }
                    }
                }

                HomeReturn.ReturnCarried();
                bool home = gun.parentInventory == from;
                bool exact = home && gun.modifiedShape.minX == before.minX && gun.modifiedShape.minY == before.minY;
                var overlap = new List<string>();
                bool inside = true;
                if (home)
                {

                    inside = HomeReturn.InBounds(from, gun.modifiedShape);
                    foreach (GameItem o in from.childItems)
                        if (o != null && o != gun && o.modifiedShape != null && gun.modifiedShape.Intersects(o.modifiedShape, null) && !overlap.Contains(o.identifier)) overlap.Add(o.identifier);
                }
                bool ok = home && inside && overlap.Count == 0;
                string res = (ok ? "对" : "不对") + "：消音器装上后枪从 " + before.globalWidth + "×" + before.globalHeight + " 变成 " + gun.modifiedShape.globalWidth + "×" + gun.modifiedShape.globalHeight
                    + "，多出 " + grown.Count + " 格，绷带挡在 " + blockAt + "；回店后回了原库存 " + home + "（原来的格子 " + exact + "），都在库存格子里 " + inside
                    + "，压住的东西 " + (overlap.Count == 0 ? "（没有）" : string.Join("、", overlap.ToArray()));
                Gr222Clean(made);
                HomeReturn.EndTrip();
                return res;
            });
        }

        private static void Gr222Clean(List<GameItem> made)
        {
            for (int i = made.Count - 1; i >= 0; i--)
            {
                GameItem x = made[i];
                if (x != null && x.parentInventory != null) ProbeLog.Try("销毁 " + x.identifier, () => x.Destroy());
            }
        }
    }
}


namespace NightRun
{






    internal static partial class DevInspect
    {
        private static void AddNoGearSteps()
        {
            _room = "nogear";
            KeepAfterLeave = false;

            _steps.Add(new Step
            {
                Slug = "ng-board", Name = "目标板：一件装备都没带时'未携带'第一行是'装备'，带上手电或手里拿着武器就没有",
                Look = "目标板右栏'未携带'一节第一行是'装备'",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    RunSession.DevDropGear();
                    if (!TargetBoard.DevSelect(Sites.RatId)) return Fail("选不中鼠患的地点");
                    RunSession.DevShowBoard();
                    return true;
                },
                Check = () =>
                {
                    string gear = Loc.T("nightrun.board.missing_gear");
                    bool First(string s) { return (s ?? "").Split('｜')[0] == gear; }
                    bool Has(string s) { return Array.IndexOf((s ?? "").Split('｜'), gear) >= 0; }
                    string rat = RunSession.DevMissing;
                    TargetBoard.DevSelect(Sites.CartelId);
                    RunSession.DevShowBoard();
                    string cartel = RunSession.DevMissing;
                    string why;
                    GameItem light = RunSession.DevSpawnInPocket(Abilities.FlashlightId, out why);
                    RunSession.DevShowBoard();
                    string pocket = RunSession.DevMissing;
                    if (light != null) light.Destroy();
                    RunSession.DevShowBoard();
                    string back = RunSession.DevMissing;
                    string why2;
                    GameItem zap = RunSession.DevSpawnInSlot("tazer", 0, out why2);
                    RunSession.DevShowBoard();
                    string hand = RunSession.DevMissing;
                    RunSession.DevDropGear();
                    RunSession.DevShowBoard();
                    bool ok = First(rat) && First(cartel) && light != null && !Has(pocket) && First(back) && zap != null && !Has(hand);
                    return (ok ? "对" : "不对") + "：没带、鼠患'" + rat + "'；没带、卡特尔'" + cartel + "'；口袋放手电（" + (light != null ? "放上了" : why) + "）'" + pocket
                         + "'；拿掉'" + back + "'；左手电击枪（" + (zap != null ? "放上了" : why2) + "）'" + hand + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "ng-route", Name = "路线图右栏：一件装备都没带时多一行红字'未携带装备。'，带上手电就没有",
                Look = "右栏记录顶上一行红字'未携带装备。'",
                Stage = () =>
                {
                    _roomOk = false;
                    if (!GoWith(Sites.RatId, TonightKind.None)) return false;
                    RunSession.DevDropGear();
                    _room = "route";
                    RunSession.DevShowRoute();
                    return true;
                },
                Check = () =>
                {
                    string l0 = RunSession.DevGearLine();
                    string why;
                    GameItem light = RunSession.DevSpawnInPocket(Abilities.FlashlightId, out why);
                    string l1 = RunSession.DevGearLine();
                    if (light != null) light.Destroy();
                    bool ok = l0 == Loc.T("nightrun.run.no_gear") && light != null && l1 == null;
                    return (ok ? "对" : "不对") + "：没带'" + (l0 ?? "（没有）") + "'；口袋放手电（" + (light != null ? "放上了" : why) + "）后'" + (l1 ?? "（没有）") + "'";
                }
            });
        }
    }
}



namespace NightRun
{












    internal static partial class DevInspect
    {
        private static readonly List<GameItem> _lcMade = new List<GameItem>();
        private static GameItem _lcGun, _lcKnife, _lcBagCrowbar;
        private static GameItem[] _lcHadHands = new GameItem[2];
        private static string _lcStored = "";
        private static int[] _lcAlert = new int[2];

        private static GameItem LcSpawn(string id)
        {
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) return null;
            _lcMade.Add(it);
            GameBridge.DevToGround(it);
            return it;
        }


        private static string LcHands(GameItem left, GameItem right)
        {

            for (int h = 0; h < 2; h++)
            {
                GameItem it = GearWindow.ItemIn(h);
                if (it == null || it == left && h == 0 || it == right && h == 1) continue;
                GameBridge.DevToGround(it, left, right);
                if (GearWindow.ItemIn(h) == it && PPack() != null) GraphUtils.TryAcceptAll(PPack(), it, -1);
                EmporiumEntry e = EmporiumEntry.Instance;
                if (GearWindow.ItemIn(h) == it && e != null && e.afterhourPocketSlotInvLeft != null && e.afterhourPocketSlotInvLeft.childItem == null) e.afterhourPocketSlotInvLeft.TryAcceptAll(it);
                if (GearWindow.ItemIn(h) == it && e != null && e.afterhourPocketSlotInvRight != null && e.afterhourPocketSlotInvRight.childItem == null) e.afterhourPocketSlotInvRight.TryAcceptAll(it);
                if (GearWindow.ItemIn(h) == it)
                    return (h == 0 ? "左手" : "右手") + "的 " + it.identifier + " 拿不下来（地面、背包、口袋都没收；能取 " + it.MayRemove() + "，锁手 " + RunSession.LightLocked
                        + "，地面 " + (e != null && e.afterhourInventory != null && e.afterhourInventory.childItems != null ? e.afterhourInventory.childItems.Count + " 件" : "没有") + "）";
            }
            string why;
            if (left != null && !GearWindow.DevPut(0, left, out why)) return left.identifier + " 放不进左手：" + why;
            if (right != null && !GearWindow.DevPut(1, right, out why)) return right.identifier + " 放不进右手：" + why;
            return null;
        }

        private static string LcHandsText() { return "左手 " + LcId(GearWindow.ItemIn(0)) + "、右手 " + LcId(GearWindow.ItemIn(1)); }

        private static string LcId(GameItem it) { return it != null ? it.identifier : "空"; }

        private static bool LcSetLight(bool on)
        {
            RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), on ? new[] { Challenge.Light } : new string[0]);
            return Challenge.Has(TargetBoard.ReadChallenge(TargetBoard.ById(Sites.RatId)), Challenge.Light) == on;
        }


        private static bool LcBoard()
        {
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[Sites.RatId] = TonightKind.None;
            return true;
        }

        private static void AddLightCountSteps()
        {
            _room = "lightcount";
            string block = Loc.T("nightrun.run.challenge_light_block");

            MCheck("lc-setup", "记下鼠患储藏区存着的挑战勾选、戒备、原来手上的东西；生成手枪、战斗匕首、手电、两根撬棍", () =>
            {
                _lcMade.Clear();
                if (!LcBoard()) return "不对：" + _why;
                _lcStored = ChStored(Sites.RatId);
                _lcAlert = new[] { ModHelper.GetModDataInt(NightRunMod.Id, Sites.RatId + ".alert", 0), ModHelper.GetModDataInt(NightRunMod.Id, Sites.RatId + ".alert_day", 0) };
                _lcHadHands = new[] { GearWindow.ItemIn(0), GearWindow.ItemIn(1) };
                _lcGun = LcSpawn("handmade_pistol");
                _lcKnife = LcSpawn("combat_knife");
                _lcBagCrowbar = LcSpawn("crowbar");
                bool ok = _lcGun != null && _lcKnife != null && _lcBagCrowbar != null && LcSpawn(Abilities.FlashlightId) != null && LcSpawn("crowbar") != null;
                return (ok ? "对" : "不对") + "：生成了 " + string.Join("、", _lcMade.Select(x => x.identifier).ToArray()) + "；原来存着 '" + _lcStored + "'，" + LcHandsText();
            });

            MCheck("lc-two", "勾轻装，左手手枪、右手战斗匕首，点出发：出发不了，右栏写拦下的红字", () =>
            {
                if (!LcBoard()) return "不对：" + _why;
                if (!LcSetLight(true)) return "不对：轻装没勾上";
                string why = LcHands(_lcGun, _lcKnife);
                if (why != null) return "不对：" + why;
                bool went = RunSession.DevGo(Sites.RatId);
                string note = RunSession.DevChallengeNote;
                bool ok = !went && RunSession.DevRoute == null && note == block;
                return (ok ? "对" : "不对") + "：出发了 " + went + "（应为 False）；" + LcHandsText() + "；右栏 '" + note + "'";
            });

            MCheck("lc-flash", "勾轻装，只有右手拿手电（不是武器），点出发：出发不了", () =>
            {
                if (!LcBoard()) return "不对：" + _why;
                GameItem light = _lcMade.FirstOrDefault(x => x != null && x.identifier == Abilities.FlashlightId);
                string why = LcHands(null, light);
                if (why != null) return "不对：" + why;
                bool went = RunSession.DevGo(Sites.RatId);
                bool ok = !went && RunSession.DevRoute == null && RunSession.DevChallengeNote == block;
                return (ok ? "对" : "不对") + "：出发了 " + went + "（应为 False）；" + LcHandsText() + "；右栏 '" + RunSession.DevChallengeNote + "'";
            });

            MCheck("lc-nolight", "对照：不勾轻装，左手手枪、右手战斗匕首，点出发：出发了，手不锁（手枪拿得走）", () =>
            {
                if (!LcBoard()) return "不对：" + _why;
                if (!LcSetLight(false)) return "不对：轻装没清掉";
                string why = LcHands(_lcGun, _lcKnife);
                if (why != null) return "不对：" + why;
                bool went = RunSession.DevGo(Sites.RatId);
                bool locked = RunSession.LightLocked, may = _lcGun.MayRemove();
                bool ok = went && !locked && may;
                return (ok ? "对" : "不对") + "：出发了 " + went + "；锁手 " + locked + "（应为 False）；手枪拿得走 " + may;
            });

            MCheck("lc-go", "勾轻装，左手手枪、右手空着，背包里战斗匕首和撬棍、辅助格一根撬棍，点出发：出发了，两只手锁着", () =>
            {
                if (!LcBoard()) return "不对：" + _why;
                if (!LcSetLight(true)) return "不对：轻装没勾上";
                string why = LcHands(_lcGun, null);
                if (why != null) return "不对：" + why;
                GameItem pack = PPack();
                if (pack == null) return "不对：背包槽里没有背包";
                GraphUtils.TryAcceptAll(pack, _lcKnife, -1);
                GraphUtils.TryAcceptAll(pack, _lcBagCrowbar, -1);
                bool inPack = _lcKnife.parentInventory != null && _lcKnife.parentInventory.GetParentItem() == pack
                    && _lcBagCrowbar.parentInventory != null && _lcBagCrowbar.parentInventory.GetParentItem() == pack;
                if (!inPack) return "不对：匕首或撬棍放不进背包";
                GameItem utilBar = _lcMade.LastOrDefault(x => x != null && x.identifier == "crowbar" && x != _lcBagCrowbar);
                if (utilBar == null || !GearWindow.DevPut(GearWindow.FirstUtilitySlot, utilBar, out why)) return "不对：撬棍放不进辅助格：" + why;
                bool went = RunSession.DevGo(Sites.RatId);
                bool ok = went && RunSession.LightLocked && RunSession.DevChallengeNote == "" && GearWindow.ItemIn(0) == _lcGun && GearWindow.ItemIn(1) == null;
                return (ok ? "对" : "不对") + "：出发了 " + went + "；锁手 " + RunSession.LightLocked + "；" + LcHandsText() + "；右栏 '" + RunSession.DevChallengeNote + "'";
            });

            MCheck("lc-route", "路线图上：右手不收战斗匕首（红色提示条写原因），手枪拿不走，背包里的匕首拿得走，右手格空着的提示写已锁定", () =>
            {
                if (!RunSession.LightLocked) return "不对：没有锁手（上一步没出发成？）";
                Toast.DevClear();
                bool add = GearWindow.DevMayAdd(1, _lcKnife);
                string note = Toast.DevRecentText;
                bool gunOut = _lcGun.MayRemove(), knifeOut = _lcKnife.MayRemove();
                string tip = GearWindow.DevTooltip(1);
                string want = Loc.T("nightrun.gear.light_locked_in", _lcKnife.name, Loc.T("nightrun.gear.right"));
                bool ok = !add && Toast.DevSaw(want) && Toast.DevLastBad && !gunOut && knifeOut && tip == Loc.T("nightrun.gear.slot_tip_light", Loc.T("nightrun.gear.right"));
                return (ok ? "对" : "不对") + "：右手收匕首 " + add + "（应为 False）；提示条 '" + note + "'；手枪拿得走 " + gunOut + "（应为 False）；背包里的匕首拿得走 " + knifeOut + "；右手格提示 '" + tip + "'";
            });

            MCheck("lc-battle", "进一间有人的房：右手照样不收（红色提示条写原因），手枪拿不走，规则里左手还是手枪", () =>
            {
                Route r = RunSession.DevRoute;
                if (r == null) return "不对：没有路线";
                Battle b = null;
                foreach (RouteNode n in ChRooms(r))
                {
                    Refill();
                    if (!RunSession.DevEnterAny(n.Id)) continue;
                    BattleView.DevSettle();
                    b = RunSession.Current;
                    if (b != null) break;
                }
                if (b == null) return "不对：一间房都没进成";
                BattleView.DevReset();
                b.Player.AP = b.Cfg.ActionPoints;
                Toast.DevClear();
                bool add = GearWindow.DevMayAdd(1, _lcKnife);
                string hint = Toast.DevRecentText;
                bool gunOut = _lcGun.MayRemove();
                bool ok = RunSession.LightLocked && !add && Toast.DevSaw(Loc.T("nightrun.gear.light_locked_in", _lcKnife.name, Loc.T("nightrun.gear.right"))) && !gunOut
                    && b.Player.Hands[0] != null && b.Player.Hands[1] == null && b.Player.AP == b.Cfg.ActionPoints;
                return (ok ? "对" : "不对") + "：右手收匕首 " + add + "（应为 False）；提示条 '" + hint + "'；手枪拿得走 " + gunOut + "（应为 False）；规则里左手 "
                    + (b.Player.Hands[0] != null) + "、右手 " + (b.Player.Hands[1] != null) + "；行动点 " + b.Player.AP;
            });


            MCheck("lc-empty", "勾轻装，两手空着、背包里战斗匕首和手电，点出发：出发了，锁手，两只手格提示写平常那句", () =>
            {
                if (!LcBoard()) return "不对：" + _why;
                if (!LcSetLight(true)) return "不对：轻装没勾上";
                string why = LcHands(null, null);
                if (why != null) return "不对：" + why;
                GameItem pack = PPack();
                if (pack == null) return "不对：背包槽里没有背包";
                GameItem light = _lcMade.FirstOrDefault(x => x != null && x.identifier == Abilities.FlashlightId);
                GraphUtils.TryAcceptAll(pack, _lcKnife, -1);
                GraphUtils.TryAcceptAll(pack, light, -1);
                bool went = RunSession.DevGo(Sites.RatId);
                string tip = GearWindow.DevTooltip(1);
                bool ok = went && RunSession.LightLocked && GearWindow.ItemIn(0) == null && GearWindow.ItemIn(1) == null
                    && tip == Loc.T("nightrun.gear.slot_tip", Loc.T("nightrun.gear.right"));
                return (ok ? "对" : "不对") + "：出发了 " + went + "；锁手 " + RunSession.LightLocked + "；" + LcHandsText() + "；右手格提示 '" + tip + "'";
            });

            MCheck("lc-pick", "空手出发后：手电放不上右手（红色提示条写原因），战斗匕首放得上；放上后拿不走，左手不收手枪，左手格提示写已锁定", () =>
            {
                if (!RunSession.LightLocked) return "不对：没有锁手（上一步没出发成？）";
                GameItem light = _lcMade.FirstOrDefault(x => x != null && x.identifier == Abilities.FlashlightId);
                Toast.DevClear();
                bool lightAdd = GearWindow.DevMayAdd(1, light);
                string note = Toast.DevRecentText;
                string want = Loc.T("nightrun.gear.light_locked_in", light.name, Loc.T("nightrun.gear.right"));
                string why;
                bool put = GearWindow.DevPut(1, _lcKnife, out why);
                bool knifeOut = _lcKnife.MayRemove();
                bool gunAdd = GearWindow.DevMayAdd(0, _lcGun);
                string tip = GearWindow.DevTooltip(0);
                bool ok = !lightAdd && Toast.DevSaw(want) && put && GearWindow.ItemIn(1) == _lcKnife && !knifeOut && !gunAdd
                    && tip == Loc.T("nightrun.gear.slot_tip_light", Loc.T("nightrun.gear.left"));
                return (ok ? "对" : "不对") + "：手电上右手 " + lightAdd + "（应为 False）；提示条 '" + note + "'；匕首放上右手 " + put + (put ? "" : "（" + why + "）")
                    + "；" + LcHandsText() + "；匕首拿得走 " + knifeOut + "（应为 False）；左手收手枪 " + gunAdd + "（应为 False）；左手格提示 '" + tip + "'";
            });


            MCheck("lc-swap", "右手匕首被夺走，左手拿手枪顶上（拿上就锁）；匕首拿回来后手枪取得下，撬棍照样不收，匕首装得回、装回后锁住", () =>
            {
                if (!RunSession.LightLocked || GearWindow.ItemIn(1) != _lcKnife) return "不对：右手没拿着匕首（上一步没成？）";
                if (!RunSession.DevLightDisarm(1)) return "不对：匕首摸不走";
                string why;
                bool put = GearWindow.DevPut(0, _lcGun, out why);
                bool gunOutBefore = _lcGun.MayRemove();
                GameBridge.DevToGround(_lcKnife);
                bool gunOut = _lcGun.MayRemove();

                Toast.DevClear();
                GearWindow.DevMayAdd(0, _lcGun);
                bool quiet = !Toast.DevSaw(Loc.T("nightrun.gear.light_locked_in", _lcGun.name, Loc.T("nightrun.gear.left")));
                GameBridge.DevToGround(_lcGun);
                bool emptied = GearWindow.ItemIn(0) == null;
                bool barAdd = GearWindow.DevMayAdd(1, _lcBagCrowbar);
                string whyKnife;
                bool knifeBack = GearWindow.DevPut(1, _lcKnife, out whyKnife);
                bool knifeOut = _lcKnife.MayRemove();
                bool ok = put && !gunOutBefore && gunOut && quiet && emptied && !barAdd && knifeBack && !knifeOut;
                return (ok ? "对" : "不对") + "：手枪顶上 " + put + (put ? "" : "（" + why + "）") + "；匕首没拿回时手枪取得下 " + gunOutBefore + "（应为 False）；拿回后 " + gunOut
                    + "；拿起手枪时没弹锁手 " + quiet + "；手枪取下来了 " + emptied + "；右手收撬棍 " + barAdd + "（应为 False）；匕首装回 " + knifeBack + (knifeBack ? "" : "（" + whyKnife + "）") + "；匕首拿得走 " + knifeOut + "（应为 False）";
            });

            MCheck("lc-clean","收尾：回目标板后不锁；恢复挑战勾选、戒备、原来手上的东西，销毁这一组生成的", () =>
            {
                if (!LcBoard()) return "不对：" + _why;
                bool unlocked = !RunSession.LightLocked && _lcGun.MayRemove();
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), Challenge.Parse(_lcStored));
                ModHelper.SetModDataInt(NightRunMod.Id, Sites.RatId + ".alert", _lcAlert[0]);
                ModHelper.SetModDataInt(NightRunMod.Id, Sites.RatId + ".alert_day", _lcAlert[1]);
                string why = LcHands(_lcHadHands[0], _lcHadHands[1]);
                foreach (GameItem it in _lcMade) if (it != null) { GameItem x = it; ProbeLog.Try("销毁 " + x.identifier, () => x.Destroy()); }
                _lcMade.Clear();
                _lcGun = _lcKnife = _lcBagCrowbar = null;
                bool ok = unlocked && why == null && ChStored(Sites.RatId) == _lcStored;
                return (ok ? "对" : "不对") + "：回目标板后锁手解开 " + unlocked + "；手放回原样 " + (why ?? "成") + "；存着 '" + ChStored(Sites.RatId) + "'";
            });
        }
    }
}



namespace NightRun
{





    internal static partial class DevInspect
    {
        private static void AddStealSteps()
        {
            _room = "steal";
            KeepAfterLeave = false;
            MCheck("st-food", "带 2 份零食：被扒走 1 份 → 放倒他 → 缴获里有零食，关上后还是 2 份", () => StDown("li_eat_snackbar", 2, ItemKind.Food));
            MCheck("st-food1", "只带 1 份零食（整件被扒走）：放倒他拿得回", () => StDown("li_eat_snackbar", 1, ItemKind.Food));
            MCheck("st-drug", "带 1 瓶伏特加：被扒走 → 放倒他拿得回", () => StDown("nudka", 1, ItemKind.Nudka));
            MCheck("st-med", "带 1 卷基础绷带：被扒走 → 放倒他拿得回", () => StDown("bandage_item", 1, ItemKind.BasicBandage));
            MCheck("st-stack", "一叠 3 卷绷带被扒走 1 卷（拆叠）：放倒他还是 3 卷", () => StDown("bandage_item", 3, ItemKind.BasicBandage, true));
            MCheck("st-revisit","被扒走后他还站着就离开房间，再进去放倒他：拿得回", () => StRevisit("li_eat_snackbar", 2, ItemKind.Food));
            MCheck("st-escape", "他带着东西跑出门：少一件，缴获里没有", () => StEscape("li_eat_snackbar", 2, ItemKind.Food));
            MCheck("st-ground", "包里 1 份零食、地面 1 瓶伏特加：小偷挑的是包里的零食，不偷地上的（看板 593）", StGround);
            AddDisarmReturnSteps();
            MCheck("st-cleanup", "收尾", () => { RunSession.DevAbandonRoom(); _roomOk = false; return "对：已清掉"; });
        }



        private delegate bool DrHold(out string why);
        private static GameItem _drItem;
        private static int _drLoaded;

        private static void AddDisarmReturnSteps()
        {
            MCheck("dr-repeat", "同一根铅管连着夺走三回（每回拿回、装回手上），中间不销毁东西", DrRepeat);
            MCheck("dr-ko", "夺走铅管 → 打昏他 → 缴获里是那根铅管，关上后还在、装得回左手", () => DrDown(0, DrPipe, BodyState.Unconscious));
            MCheck("dr-bleed", "打成倒地流血：一样拿得回", () => DrDown(0, DrPipe, BodyState.Bleeding));
            MCheck("dr-dead", "死了：一样拿得回", () => DrDown(0, DrPipe, BodyState.Dead));
            MCheck("dr-surrender", "他疼得投降：一样拿得回", DrSurrender);
            MCheck("dr-scope", "装瞄具的枪打过两发被夺：拿回是同一把，弹匣是被夺时的发数", () => DrDown(1, DrRedDot, BodyState.Unconscious));
            MCheck("dr-long", "长枪打过两发被夺：同上", () => DrDown(1, DrShotgun, BodyState.Unconscious));
            MCheck("dr-revisit", "他拿着武器时你先离开，再进去放倒：拿得回", DrRevisit);
            AddDisarmCorridorSteps();
        }


        private static void AddDisarmCorridorSteps()
        {
            MCheck("drc-setup", "贼窝出发，A、B 记成做完，站在 B", () => AmSetUp(Sites.DenId) ? "对" : "不对：" + _why);
            _steps.Add(new Step
            {
                Slug = "drc-halt", Name = "点回 A，定死截住", Shot = false, Pause = 2.2f,
                Stage = () => AmWalk(_amA, AmbushKind.Fight),
                Check = () => { int a, b; return RunSession.DevAmbushSeg(out a, out b) ? "对：截住了" : "不对：没截住"; }
            });
            _steps.Add(new Step
            {
                Slug = "drc-room", Name = "进过道房", Shot = false, Pause = 1.8f,
                Stage = () => { _room = "corridor"; return RunSession.DevAmbushGo() || Fail("没有停在线上的截住"); },
                Check = () => (RunSession.DevInCorridor ? "对" : "不对") + "：过道房 " + RunSession.DevInCorridor
            });
            MCheck("drc-disarm", "过道房里小偷夺走铅管，打昏他，走到头离开：缴获里是那根铅管", DrCorridor);
            MCheck("drc-end", "收尾", () =>
            {
                RunSession.DevCloseCapture();
                RunSession.DevAmbushOff = true;
                RunSession.DevAmbushHold = false;
                RunSession.DevFinish();
                AmResetSwitches();
                RunSession.DevDenSeen = null;
                return !RunSession.Active ? "对" : "不对：这一趟还在";
            });
        }

        private static string DrCorridor()
        {
            Battle b = RunSession.Current;
            if (b == null || !RunSession.DevInCorridor) return StLine("不对：不在过道房里");
            Ready(b);
            b.Difficulty = RunDifficulty.Master;
            string why;
            DrClearHand(1);
            if (!DrPipe(out why)) return StLine("不对：拿不上：" + why);
            Ready(b);
            _drItem = GearWindow.ItemIn(0);
            _drLoaded = -1;
            _stThief = null;
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && u.Gun == null && Enemies.IsThief(u.Kind)) { _stThief = u; break; }
            if (_stThief == null) return StLine("不对：过道房里没有拿刀棍的小偷");
            Pos? near = null;
            for (int i = 0; i < b.Grid.Count && near == null; i++)
            {
                Pos p = b.Grid.At(i);
                if (b.Grid.Adjacent(p, _stThief.Pos) && Free(b, p)) near = p;
            }
            if (near == null) return StLine("不对：他旁边没有空格");
            Teleport(b, near.Value);
            ForceCard(b, _stThief, CardKind.ThiefDisarm);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            if (RunSession.DevDisarmedItem(_stThief.Id) != _drItem) return StLine("不对：没夺走（他身上 " + (_stThief.Grabbed != null) + "）");
            DrFell(_stThief, BodyState.Unconscious);
            Ready(b);
            if (!AmLeave(true)) return StLine("不对：" + _why);
            bool inCap = CaptureWindow.IsOpen && CaptureWindow.DevItems().Contains(_drItem);
            RunSession.DevCloseCapture();
            bool alive = GAlive(_drItem);
            return StLine((inCap && alive ? "对" : "不对") + "：过道房放倒后缴获里有原物 " + inCap + "，关上后还在 " + alive);
        }


        private static void DrClearHand(int hand)
        {
            GameItem other = GearWindow.ItemIn(hand);
            if (other != null) GameBridge.DevToGround(other);
        }

        private static bool DrPipe(out string why) { return RunSession.DevHoldMelee("pipe_weapon", 0, out why); }
        private static bool DrRedDot(out string why) { return RunSession.DevHoldRedDotGun(out why); }
        private static bool DrShotgun(out string why) { return RunSession.DevHoldGunId("shotgun", "壁垒", out why); }

        private static string DrRepeat()
        {
            if (!GnReset()) return StLine("不对：" + _why);
            var said = new List<string>();
            for (int i = 1; i <= 3; i++)
            {
                string why = DrTheft(0, DrPipe);
                if (why != null) return StLine("不对：第 " + i + " 回" + why);
                DrFell(_stThief, BodyState.Unconscious);
                string r = DrCheck(0, "第 " + i + " 回；");
                if (!r.StartsWith("对")) return r;
                said.Add(i + " 回对");
            }
            return StLine("对：" + string.Join("，", said.ToArray()));
        }


        private static string DrTheft(int hand, DrHold hold)
        {
            _stThief = null; _drItem = null;
            if (!RunSession.DevJump(DisarmRoom, false)) return "进不去 " + DisarmRoom.Slug;
            BattleView.DevSettle();
            _roomOk = true;
            Battle b = Cur();
            if (b == null || !Ready(b)) return _why;
            b.Difficulty = RunDifficulty.Master;
            string why;
            DrClearHand(1 - hand);
            if (!hold(out why)) return "拿不上：" + why;

            if (!RunSession.DevJump(DisarmRoom, false)) return "再进不去 " + DisarmRoom.Slug;
            BattleView.DevSettle();
            b = Cur();
            if (b == null || !Ready(b)) return _why;
            b.Difficulty = RunDifficulty.Master;
            _drItem = GearWindow.ItemIn(hand);
            if (_drItem == null) return "那只手是空的";
            HeldItem held = b.Player.Hands[hand];
            _drLoaded = -1;
            if (held != null && held.Weapon != null && held.Weapon.IsGun) { _drLoaded = System.Math.Max(0, held.Loaded - 2); held.Loaded = _drLoaded; }
            _stThief = At(b, 3, 2);
            if (_stThief == null) return "(3,2) 上没有小偷，布局变了";
            ForceCard(b, _stThief, CardKind.ThiefDisarm);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            if (RunSession.DevDisarmedItem(_stThief.Id) != _drItem) return "没夺走（他身上 " + (_stThief.Grabbed != null) + "）";
            return null;
        }

        private static void DrFell(Unit u, BodyState how)
        {
            u.Down = true; u.Body = how; u.BleedOutLeft = how == BodyState.Bleeding ? 3 : 0;
            Battle b = Cur();
            if (b != null) DevCmds.DownAll(false);
            BattleView.DevSettle();
        }

        private static string DrCheck(int hand, string head)
        {
            string why = StLeaveRoom();
            if (why != null) return StLine("不对：" + head + why);
            bool inCap = CaptureWindow.IsOpen && CaptureWindow.DevItems().Contains(_drItem);
            RunSession.DevCloseCapture();
            bool alive = GAlive(_drItem);
            string putWhy = "";
            bool back = alive && GearWindow.DevPut(hand, _drItem, out putWhy) && GearWindow.ItemIn(hand) == _drItem;
            int loaded = RunSession.DevOptionLoaded(_drItem);
            bool ammo = _drLoaded < 0 || loaded == _drLoaded;
            bool ok = inCap && alive && back && ammo;
            return StLine((ok ? "对" : "不对") + "：" + head + "缴获里有原物 " + inCap + "，关上后还在 " + alive + "，装得回手上 " + back + (back ? "" : "（" + putWhy + "）")
                + (_drLoaded < 0 ? "" : "；弹匣 " + loaded + "（被夺时 " + _drLoaded + "）"));
        }

        private static string DrDown(int hand, DrHold hold, BodyState how)
        {
            string why = DrTheft(hand, hold);
            if (why != null) return StLine("不对：" + why);
            DrFell(_stThief, how);
            return DrCheck(hand, "");
        }

        private static string DrSurrender()
        {
            string why = DrTheft(0, DrPipe);
            if (why != null) return StLine("不对：" + why);
            _stThief.HurtByPlayer = true; _stThief.FeelsPain = true;
            _stThief.Pain = RunSession.Current.Cfg.PainSevereFrom + 10;
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            if (!_stThief.Surrendered) return StLine("不对：他没投降（Down " + _stThief.Down + "，" + _stThief.Body + "）");
            DevCmds.DownAll(false);
            BattleView.DevSettle();
            return DrCheck(0, "投降；");
        }

        private static string DrRevisit()
        {
            string why = DrTheft(0, DrPipe);
            if (why != null) return StLine("不对：" + why);
            why = StLeaveRoom();
            if (why != null) return StLine("不对：" + why);
            if (CaptureWindow.IsOpen && CaptureWindow.DevItems().Contains(_drItem)) return StLine("不对：他还站着，缴获里就有");
            RunSession.DevCloseCapture();
            int id0 = RunSession.DevRoute.Nodes[0].Id;
            if (!RunSession.DevEnterNode(id0) && !RunSession.DevEnterAny(id0)) return StLine("不对：再进不去");
            BattleView.DevSettle();
            _roomOk = true;
            if (Cur() == null) return StLine("不对：再进后没有对局");
            DevCmds.DownAll(false);
            BattleView.DevSettle();
            return DrCheck(0, "离开再进；");
        }

        private static string StLine(string s) { ProbeLog.Line("[steal] " + s); return s; }

        private static Unit _stThief;
        private static int _stLoot;


        private static GameItem StSpawn(string id, string key, bool inPack)
        {
            if (!inPack) return GnSpawn(id, key);
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) { StLine(id + " 生成失败"); return null; }
            if (!GameBridge.DevIntoPack(it) && !GameBridge.DevIntoPocket(it)) { StLine(id + " 背包、口袋都放不下（测试档没背背包时放口袋）"); it.Destroy(); return null; }
            _gn[key] = it;
            return it;
        }


        private static string StGround()
        {
            if (!GnReset()) return StLine("不对：" + _why);
            StSpawn("li_eat_snackbar", "st0", true);
            StSpawn("nudka", "st1", false);
            GnReread("steal-ground");
            if (!RunSession.DevJump(DisarmRoom, false)) return StLine("不对：进不去 " + DisarmRoom.Slug);
            BattleView.DevSettle();
            _roomOk = true;
            Battle b = Cur();
            if (b == null || !Ready(b)) return StLine("不对：" + _why);
            if (b.Player.Items[(int)ItemKind.Nudka] <= 0) return StLine("不对：规则里没有伏特加，场景没摆对");
            int t = b.StealTarget();
            return StLine(t == (int)ItemKind.Food ? "对：地上有伏特加、包里有零食，扒窃目标是零食" : "不对：扒窃目标是 " + t + "，要零食（地上的伏特加不该偷）");
        }


        private static string StTheft(string id, int n, ItemKind kind, bool oneStack = false)
        {
            _stThief = null;
            if (!GnReset()) return _why;
            if (oneStack)
            {
                GameItem s = StSpawn(id, "st0", true);
                if (s == null) return id + " 生成不了";
                s.SetUnitCount(n);
            }
            else for (int i = 0; i < n; i++) StSpawn(id, "st" + i, true);
            GnReread("steal");
            int have = GCount(id);
            if (have != n) return "出门前 " + id + " 有 " + have + " 件，要 " + n;
            if (!RunSession.DevJump(DisarmRoom, false)) return "进不去 " + DisarmRoom.Slug;
            BattleView.DevSettle();
            _roomOk = true;
            Battle b = Cur();
            if (b == null || !Ready(b)) return _why;
            _stThief = At(b, 3, 2);
            if (_stThief == null) return "(3,2) 上没有小偷，布局变了";
            for (int k = 0; k < b.Player.Items.Length; k++) if (k != (int)kind) b.Player.Items[k] = 0;
            if (b.StealTarget() != (int)kind) return "扒窃目标是 " + b.StealTarget() + "，要 " + kind + "（规则里有 " + b.Player.Items[(int)kind] + "）";
            _stLoot = RunSession.DevLootCount;
            ForceCard(b, _stThief, CardKind.Snatch);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            if (_stThief.Stolen != (int)kind) return "没扒走（他身上 " + _stThief.Stolen + "）";
            if (GCount(id) != n - 1) return "扒走后原版 " + id + " 有 " + GCount(id) + " 件，要 " + (n - 1);
            return null;
        }

        private static int StInCapture(string id)
        {
            int c = 0;
            if (CaptureWindow.IsOpen)
                foreach (GameItem it in CaptureWindow.DevItems()) if (it != null && it.identifier == id) c += it.unitCount > 1 ? it.unitCount : 1;
            return c;
        }

        private static string StLeaveRoom()
        {
            Battle b = Cur();
            if (b == null) return null;
            Ready(b);
            b.Player.Pos = b.Entry;
            BattleView.DevRedraw();
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            _roomOk = false;
            return RunSession.Current == null ? null : "离不开房间";
        }

        private static string StRecover(string id, int n, string head)
        {
            DevCmds.DownAll(false);
            BattleView.DevSettle();
            string why = StLeaveRoom();
            if (why != null) return StLine("不对：" + head + why);
            int cap = StInCapture(id);
            GameItem back = null;
            if (CaptureWindow.IsOpen)
                foreach (GameItem it in CaptureWindow.DevItems()) if (it != null && it.identifier == id) { back = it; break; }
            RunSession.DevCloseCapture();

            bool isLoot = RunSession.DevIsLoot(back);
            int after = GCount(id);
            bool ok = cap == 1 && back != null && after == n && !isLoot;
            return StLine((ok ? "对" : "不对") + "：" + head + "放倒后缴获里 " + id + " " + cap + " 件，关上后一共 " + after + " 件（要 " + n + "）；拿回的那件" + (back == null ? "没找到" : isLoot ? "记成了货" : "不算货"));
        }

        private static string StDown(string id, int n, ItemKind kind, bool oneStack = false)
        {
            string why = StTheft(id, n, kind, oneStack);
            if (why != null) return StLine("不对：" + why);
            return StRecover(id, n, "扒走 1 件；");
        }

        private static string StRevisit(string id, int n, ItemKind kind)
        {
            string why = StTheft(id, n, kind);
            if (why != null) return StLine("不对：" + why);
            why = StLeaveRoom();
            if (why != null) return StLine("不对：" + why);
            if (StInCapture(id) != 0) return StLine("不对：他还站着，缴获里就有 " + id);
            RunSession.DevCloseCapture();
            int id0 = RunSession.DevRoute.Nodes[0].Id;
            if (!RunSession.DevEnterNode(id0) && !RunSession.DevEnterAny(id0)) return StLine("不对：再进不去");
            BattleView.DevSettle();
            _roomOk = true;
            Battle b = Cur();
            if (b == null) return StLine("不对：再进后没有对局");
            bool still = false;
            foreach (Unit u in b.Units) if (!u.IsAlly && u.Stolen == (int)kind) still = true;
            if (!still) return StLine("不对：再进后他身上没有那件");
            return StRecover(id, n, "离开再进，他还带着；");
        }

        private static string StEscape(string id, int n, ItemKind kind)
        {
            string why = StTheft(id, n, kind);
            if (why != null) return StLine("不对：" + why);
            Battle b = Cur();
            _stThief.SawYou = true;
            for (int turn = 0; turn < 8 && !_stThief.Escaped; turn++)
            {
                Ready(b);
                b.Player.Pos = new Pos(8, 1);
                BattleView.DevRedraw();
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
            }
            if (!_stThief.Escaped) return StLine("不对：他 8 回合没跑出门（在 " + _stThief.Pos + "）");

            if (b.Masked || !b.IsWitness(_stThief) || Toast.DevSaw(Loc.T("nightrun.rep.toast_witness_fled")))
                return StLine("不对：他该是目击者、贼窝里又不该弹逃走提示（弹过的：" + Toast.DevRecentText + "）");
            why = StLeaveRoom();
            if (why != null) return StLine("不对：" + why);
            int cap = StInCapture(id);
            RunSession.DevCloseCapture();
            bool ok = cap == 0 && GCount(id) == n - 1;
            return StLine((ok ? "对" : "不对") + "：他跑出门，缴获里 " + cap + " 件，一共 " + GCount(id) + " 件（要 " + (n - 1) + "）");
        }
    }
}
#endif
