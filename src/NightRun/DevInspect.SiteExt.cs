#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string SxMod = "nightrun_testkit", SxSite = SxMod + ".depot";
        private const ulong SxSeed = 1088UL;
        private static int _sxGuarded;

        private static string SxLine(bool ok, string s) { s = (ok ? "对" : "不对") + "：" + s; ProbeLog.Line("[site-ext] " + s); return s; }


        private static bool SxShow(int n)
        {
            var show = ModHelper.Lookup<Action<int>>(SxMod, "sample_sites");
            if (show == null) return Fail("测试小 mod 没启用，或装的是旧的（先跑 tools\\install_testkit.ps1）");
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (ConfirmOpen()) GenericConfirmationUIManager.Instance.panel.SetActive(false);
            TargetBoard.Close();
            SiteApi.Enter();
            SiteApi.Enter();
            show(n);
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            if (Sites.All.Length != Sites.Own.Length + n) return Fail("要 " + n + " 个，名单里别人的有 " + (Sites.All.Length - Sites.Own.Length) + " 个（原因看日志“[地点登记]”）");
            return true;
        }

        private static bool SxBoard(string site)
        {
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            TargetBoard.DevTonight.Clear();
            foreach (SiteDef s in Sites.All) TargetBoard.DevTonight[s.Id] = TonightKind.None;
            if (site == null) return true;
            RunSession.DevSetChallenge(TargetBoard.ById(site), new string[0]);
            return RunSession.DevBoardSelect(site) || Fail("目标板选不了 " + site);
        }


        private static string SxCards() { return string.Join("|", TargetBoard.DevTexts.Where(s => s.StartsWith("卡片 ")).Select(s => s.Replace("（今晚不开放）", ""))); }

        private static string SxPage { get { return TargetBoard.DevTexts.FirstOrDefault(s => s.StartsWith("剖面图第 ")) ?? "没分页"; } }


        private static string SxBoardText(bool ok, string page, int stations)
        {
            int n = TargetBoard.DevTexts.Count(s => s.StartsWith("卡片 "));
            bool fits = TargetBoard.DevFits && !TargetBoard.DevLayout.Contains("!!") && TargetBoard.DevFloat.Contains("浮窗没压住选中的站");
            return SxLine(ok && n == stations && SxPage.StartsWith(page) && fits, SxPage + "，画了 " + n + " 个站（要 " + stations + "）；" + TargetBoard.DevFloat + "；" + TargetBoard.DevLayout);
        }

        private static void SxBoardStep(string slug, string name, string look, int count, string site, string page, int stations, Func<bool> more = null)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Pause = 1.5f,
                Stage = () => { _room = "site-ext"; return SxShow(count) && SxBoard(site); },
                Check = () => SxBoardText(more == null || more(), page, stations),
            });
        }

        private static void AddSiteExtSteps()
        {
            _room = "site-ext";
            string plain = null;
            _steps.Add(new Step
            {
                Slug = "sx-none", Name = "一个样板地点都没登：目标板和平时一样，没有翻页", Pause = 1.5f,
                Look = "剖面图五个站，左下角没有“下一页”",
                Stage = () => SxShow(0) && SxBoard(Sites.Own[0].Id),
                Check = () => { plain = SxCards(); return SxBoardText(true, "没分页", 5); },
            });
            SxBoardStep("sx-one-first", "登 1 个，停在第一页", "五个站的位置和上一张一样（今晚开哪几个会重抽），只多左下角“下一页（1/2）”和旁边一句别的页今晚开几个，不压站牌", 1, Sites.Own[0].Id, "剖面图第 1/2 页", 5,
                () => plain == SxCards());
            SxBoardStep("sx-one", "登 1 个，选中样板地点（第二页）", "浮窗写着地点名、背景一段、里面是谁、危险、战利品，都是测试小模组自己的字；有卡片图；标题条右边小字“来自：NightRun TestKit”", 1, SxSite, "剖面图第 2/2 页", 1,
                () => TargetBoard.DevTexts.Any(s => s.Contains("NightRun TestKit")) && TargetBoard.DevTexts.Any(s => s.Contains(GameText.OfMod(SxMod, "depot_story")))
                    && !TargetBoard.DevTexts.Any(s => s.Contains("depot_")) && Art.Get(TargetBoard.ById(SxSite).Picture) != null);
            SxBoardStep("sx-four", "登 4 个，看第二页", "下层四个站排开，站牌互相不压", 4, SxSite, "剖面图第 2/2 页", 4);
            SxBoardStep("sx-six", "登 6 个，看第二页", "下层四个站、上层一个站，站牌互相不压", 6, SxSite, "剖面图第 2/3 页", 5);
            SxBoardStep("sx-six-last", "登 6 个，看第三页", "只剩一个站", 6, SxSite + "_6", "剖面图第 3/3 页", 1);
            MCheck("sx-next", "“下一页”按钮翻得动，翻三次回到原来那一页", () =>
            {
                string was = SxPage;
                var seen = new List<string>();
                for (int i = 0; i < 3; i++) { if (TargetBoard.DevMapNext == null) return "不对：没有“下一页”"; TargetBoard.DevMapNext(); seen.Add(SxPage.Split('｜')[0]); }
                return SxLine(seen.Distinct().Count() == 3 && SxPage == was, string.Join(" → ", seen.ToArray()));
            });


            foreach (string id in new[] { SxSite, SxSite + "_2", SxSite + "_3" })
            {
                string site = id;
                _steps.Add(new Step
                {
                    Slug = "sx-look-" + site.Substring(SxMod.Length + 1), Name = site + "：进第 1 间清场房", Pause = 1.5f,
                    Look = "三张依次是普通、贼窝（只换掩体和箱子）、卡特尔（地板、墙也换），没有缺图的格子，人和箱子站得对",
                    Stage = () =>
                    {
                        if (!SxShow(3) || !SxBoard(site)) return false;
                        if (!RunSession.DevGo(site)) return Fail("出发不了");
                        return RunSession.DevEnterAny(1) || Fail("进不了 #1");
                    },
                    Check = () => SxLine(RunSession.Current != null, "进了 " + site + "，屋里 " + (RunSession.Current != null ? RunSession.Current.Units.Count : 0) + " 个人"),
                });
            }

            MCheck("sx-amb", "环境音：作者模组带的声音放得出；写错名字记日志、不换；上层区走同一条路", () =>
            {
                Func<string, Func<string, bool>, string> go = (site, good) =>
                {
                    if (!SxShow(3) || !SxBoard(site)) return "不对：" + _why;
                    MuStamp();
                    if (!RunSession.DevGo(site)) return "不对：出发不了 " + site;
                    List<string> lines = MuSince("[环境音]");
                    return SxLine(lines.Count == 1 && good(lines[0]), site + "：" + MuLast(lines));
                };
                NetworkUpgrade.MarkUnlockedSilently(Aftermath.UpperUpgradeId);
                string mine = SxMod + ":testkit_hum", upper = "nightrun.upper_storage";
                var all = new[]
                {
                    go(SxSite, l => l.EndsWith("→ " + mine)),
                    go(SxSite + "_2", l => l.Contains("!!") && l.Contains(SxSite + "_2") && l.Contains("no_such_sound")),
                    go(upper, l => l.EndsWith("→ nightrun:amb_upper")),
                };
                return string.Join("；", all);
            });

            _steps.Add(new Step
            {
                Slug = "sx-frames", Name = "当刚读完档：不开目标板，一帧一步收完，王尔德那里多一条平息风声", Pause = 6f,
                Stage = () =>
                {
                    if (!SxShow(0)) return false;
                    TargetBoard.Close();
                    ModHelper.Lookup<Action<int>>(SxMod, "sample_sites")(1);
                    SiteTicker.DevEnter();
                    return Sites.ById(SxSite) == null || Fail("还没到下一帧就收了");
                },
                Check = () =>
                {
                    NetworkUpgrade calm = ModHelper.GetNetworkUpgrade(WildCalm.UpgradeId(SxSite));
                    return SxLine(!SiteApi.Pending && Sites.ById(SxSite) != null && SiteTicker.DevSteps > 5 && calm != null && !calm.hidden,
                        "收了 " + SiteTicker.DevSteps + " 步，名单里 " + (Sites.ById(SxSite) != null) + "，平息风声 " + (calm == null ? "没有" : calm.hidden ? "藏着" : "在"));
                },
            });
            _steps.Add(new Step
            {
                Slug = "sx-again", Name = "在游戏里再读一次档，作者没机会再登：地点和它的函数都还在", Pause = 6f,
                Stage = () =>
                {
                    if (!SxShow(1)) return false;
                    TargetBoard.Close();
                    SiteApi.Enter();
                    ModApi.CloseSites();
                    SiteTicker.DevEnter(false);
                    return true;
                },
                Check = () => SxLine(!SiteApi.Pending && Sites.ById(SxSite) != null && SiteSteps.Of(SxSite).Length == 3 && SiteTicker.DevSteps > 0 && SxBoard(SxSite),
                    "又收了 " + SiteTicker.DevSteps + " 步，名单里 " + (Sites.ById(SxSite) != null) + "，函数 " + SiteSteps.Of(SxSite).Length + " 个"),
            });
            MCheck("sx-drop", "收的时候出错的兜底：卡片跟着名单走，再登一次还收得下", () =>
            {
                if (!SxShow(1)) return "不对：" + _why;
                TargetBoard.Close();
                ModApi.DropSites();
                bool gone = TargetBoard.ById(SxSite) == null && Sites.All.Length == Sites.Own.Length;
                if (!SxShow(1) || !SxBoard(SxSite)) return "不对：" + _why;
                return SxLine(gone, "放下以后目标板没有它 " + gone);
            });

            MCheck("sx-gone", "测试小 mod 这次没登：目标板只剩长夜五个，没有一处出错；再登回来还在", () =>
            {
                if (!SxShow(0) || !SxBoard(Sites.Own[0].Id)) return "不对：" + _why;
                Func<bool> calm = () => { NetworkUpgrade u = ModHelper.GetNetworkUpgrade(WildCalm.UpgradeId(SxSite)); return u != null && !u.hidden; };
                bool only = Sites.All.SequenceEqual(Sites.Own) && SxPage == "没分页" && !calm();
                if (!SxShow(1) || !SxBoard(SxSite)) return "不对：" + _why;
                bool back = Sites.ById(SxSite) != null && calm();
                if (!SxShow(0) || !SxBoard(Sites.Own[0].Id)) return "不对：" + _why;
                return SxLine(only && back, "拿掉以后只剩长夜的 " + only + "，再登回来在 " + back);
            });

            MCheck("sx-open", "目标板开着时又登了一个：现在这块板不变，下次开才有", () =>
            {
                if (!SxShow(1) || !SxBoard(SxSite)) return "不对：" + _why;
                ModHelper.Lookup<Action<int>>(SxMod, "sample_sites")(2);
                while (SiteApi.Pump()) { }
                int now = TargetBoard.Cards.Length;
                TargetBoard.Close();
                if (!SxBoard(SxSite)) return "不对：" + _why;
                return SxLine(now == Sites.Own.Length + 1 && Sites.All.Length == Sites.Own.Length + 2, "开着时板上 " + now + " 张卡，再开以后名单 " + Sites.All.Length + " 个");
            });


            MCheck("sx-scout", "踩过点：目标板预先看的人和真进去的一样；抽中的那间多两个人", () =>
            {
                RunSession.DevAbandonRoom();
                if (!SxShow(1) || !SxBoard(SxSite)) return "不对：" + _why;
                LocationCard card = TargetBoard.ById(SxSite);
                RunSession.DevSetScoutSeed(card);
                RunSession.DevFixScoutSeed(card, SxSeed);
                for (int i = 0; i < 3; i++) if (RunSession.ScoutPreview(card, TargetBoard.ReadAlert(card, RunSession.DevCfg)) == null) return "不对：踩点预先看不了";
                if (!RunSession.DevGo(SxSite)) return "不对：出发不了";
                Dictionary<int, List<string>> seen = RunSession.DevScoutPeople, now = RunSession.DevPeopleNow;
                Route r = RunSession.DevRoute;
                _sxGuarded = r.SiteTrip.Get("guarded") - 1;
                var bad = new List<string>();
                if (now.Count == 0) bad.Add("进门那一趟一间房都没有");
                foreach (KeyValuePair<int, List<string>> kv in now)
                    if (!seen.ContainsKey(kv.Key) || !seen[kv.Key].SequenceEqual(kv.Value)) bad.Add("#" + kv.Key + " 踩点和进门不一样");
                string extra = string.Join(",", r.Nodes.Where(n => n.TonightExtra > 0).Select(n => n.Id + "+" + n.TonightExtra).ToArray());
                if (extra != _sxGuarded + "+2") bad.Add("多人的房间是 " + extra + "，函数记的是 #" + _sxGuarded);
                return SxLine(bad.Count == 0, bad.Count == 0 ? now.Count + " 间都一样，#" + _sxGuarded + " 多两个人" : string.Join("；", bad.ToArray()));
            });
            _steps.Add(new Step
            {
                Slug = "sx-dark", Name = "进抽中的那一间：停电", Pause = 1.5f,
                Look = "屋里是停电的样子（暗），和原来“今晚停电”那间一个样",
                Stage = () => RunSession.DevEnterAny(_sxGuarded) || Fail("进不了 #" + _sxGuarded),
                Check = () => { Battle b = RunSession.Current; return SxLine(b != null && b.Dark, "#" + _sxGuarded + " 停电 " + (b != null && b.Dark)); },
            });
            _steps.Add(new Step
            {
                Slug = "sx-end", Name = "走出去：结算窗口声望那一块", Pause = 1.5f,
                Look = "声望里下层区那一派下面多一行测试小模组自己的字，右边写 +1；别的行没被挤乱",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    Route r = RunSession.DevRoute;
                    if (r == null || r.Exits.Count == 0 || !RunSession.DevSetHere(r.Exits[0].Room)) return Fail("站不到撤离点前那间");
                    return RunSession.DevExit(0) || Fail("撤不出去");
                },
                Check = () =>
                {
                    string want = GameText.OfMod(SxMod, "depot_thanks");
                    return SxLine(SummaryView.IsOpen && SummaryView.DevTexts.Contains(want), "结算窗口里" + (SummaryView.DevTexts.Contains(want) ? "有" : "没有") + "“" + want + "”");
                },
            });
            MCheck("sx-clean", "收尾：样板地点拿掉，不留给同一局后面的组", () => { SiteApi.Enter(); SiteApi.Enter(); return "对：回店以后收"; });
        }
    }
}
#endif
