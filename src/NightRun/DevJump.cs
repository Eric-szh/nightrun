using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static class DevJump
    {
        public const string WindowId = "nightrun_dev_jump";
        private static bool _arm = true;





        private static bool Latin
        {
            get { string c = LocHelper.GetCurrentLocaleCode(); return !string.IsNullOrEmpty(c) && !c.StartsWith("zh"); }
        }

        private static string X(string zh, string en) { return Latin ? en : zh; }


        public static void FromShop()
        {
            if (RunSession.Active) { Open(); return; }
            RunSession.DevAfterArrive = Open;
            DevPanel.ForceTravel();
        }

        public static void Open()
        {
            if (CustomUIManager.Instance == null) return;
            Close();
            ProbeLog.Line("[开发] 跳转面板：当前语言 " + LocHelper.GetCurrentLocaleCode() + (Latin ? "，按钮名改用拉丁字母（英文字体没有汉字）" : ""));
            List<LayoutEntry> all = LayoutCatalog.All();
            all.AddRange(LayoutCatalog.Corridors());
            all.AddRange(LayoutCatalog.Dev());

            var sites = new List<string>();
            foreach (LayoutEntry e in all) if (!sites.Contains(e.Site)) sites.Add(e.Site);
            int rows = 0;
            foreach (string site in sites)
            {
                int n = 0;
                foreach (LayoutEntry e in all) if (e.Site == site) n++;
                rows += (n + 2) / 3;
            }
            CustomUIBuilder b = CustomUIManager.Window(WindowId, X("开发工具", "Dev tools"), "overlay");
            b.SetSize(600f, 350f + sites.Count * 30f + rows * 44f + 4 * 44f + 12f + 30f + 44f + 44f + 2 * 44f);
            b.AddLabel(X("跳过目标板和路线图。不记戒备和装备记录。", "Skips board and route. No alert or gear records."), "nrj_note");
            b.AddToggle(X("手上拿枪和近战武器", "Hold gun and melee weapon"), _arm, v => _arm = v, "nrj_arm");
            foreach (string site in sites)
            {
                string siteName = null;
                foreach (LayoutEntry e in all) if (e.Site == site) { siteName = e.Name.Split('·')[0].Trim(); break; }
                b.AddLabel(siteName, "nrj_site_" + site);
                b.BeginGrid(3, 184f, 38f, 6f);
                foreach (LayoutEntry e in all)
                {
                    if (e.Site != site) continue;
                    LayoutEntry pick = e;
                    int dot = e.Name.IndexOf('·');
                    b.AddButton(Latin ? e.Slug : dot >= 0 ? e.Name.Substring(dot + 1).Trim() : e.Name, () =>
                    {
                        ProbeLog.Try("直接进房间", () => { Close(); RunSession.DevJump(pick, _arm); });
                        ProbeLog.Flush();
                    }, "nrj_" + e.Slug);
                }
                b.End();
            }

            b.AddLabel(X("墙角靶场：木人不动、不换弹、不卡壳，你不会倒下。每个木人该看到什么见贼窝清单第三轮。", "Corner range: dummies never move, reload or jam; you cannot go down."), "nrj_range_note");
            b.BeginGrid(4, 136f, 38f, 6f);
            foreach (TargetRange.Entry r in TargetRange.All)
            {
                TargetRange.Entry pick = r;
                b.AddButton(Latin ? r.Slug : r.Name, () =>
                {
                    ProbeLog.Try("墙角靶场", () =>
                    {
                        Close();
                        RunSession.DevJump(new LayoutEntry { Site = LayoutCatalog.DenSite, Name = "墙角靶场 · " + pick.Name, Slug = pick.Slug, Kind = RoomKind.Clear, Danger = 1, Layout = pick.Layout }, true);
                    });
                    ProbeLog.Flush();
                }, "nrj_" + r.Slug);
            }
            b.End();

            b.BeginRow(6f);
            b.AddButton(X("回归房", "Regression room"), () => { Close(); ProbeLog.Try("回归房", DevRegress.Start); ProbeLog.Flush(); }, "nrj_regress");
            b.End();
            b.AddSeparator("nrj_sep", 4);
            b.AddLabel(X("界面巡检：自动摆出要看的画面，配合 tools\\inspect_watch.ps1 截图。开始后不要点击。", "UI inspection: sets up screens automatically; use tools\\inspect_watch.ps1. Do not click once started."), "nrj_inspect_note");
            b.BeginRow(6f);
            b.AddButton(X("巡检：营地", "Inspect: scav"), () => StartInspect("scav"), "nrj_inspect_scav");
            b.AddButton(X("巡检：鼠患", "Inspect: rats"), () => StartInspect("rat"), "nrj_inspect_rat");
            b.AddButton(X("巡检：贼窝", "Inspect: den"), () => StartInspect("den"), "nrj_inspect_den");
            b.AddButton(X("巡检：全部", "Inspect: all"), () => StartInspect("all"), "nrj_inspect_all");
            b.End();

            b.AddSeparator("nrj_sep2", 4);
            b.BeginRow(6f);
            b.AddButton(X("测试：倒下", "Test: down"),() => { Close(); ProbeLog.Try("测试倒下", DevScenario.Down); }, "nrj_test_down");
            b.AddButton(X("测试：受伤撤出", "Test: hurt, leave"),() => { Close(); ProbeLog.Try("测试受伤", DevScenario.HurtAndLeave); }, "nrj_test_hurt");
            b.AddButton(X("测试：盗窃撤出", "Test: steal, leave"),() => { Close(); ProbeLog.Try("测试盗窃", DevScenario.StealAndLeave); }, "nrj_test_steal");
            b.End();

            b.AddSeparator("nrj_sep3", 4);
            b.BeginGrid(2, 270f, 38f, 6f);

            b.AddButton(X("配装面板", "Loadout panel"),() => { Close(); ProbeLog.Try("开发配装", DevLoadout.Open); }, "nrj_loadout");

            b.AddButton(X("贼窝今晚：扒手", "Den tonight: pickpockets"), () => { TargetBoard.DevTonight[Sites.DenId] = TonightKind.Pickpockets; ProbeLog.Line("[开发] 贼窝今晚强制成 " + Tonight.KeyOf(TonightKind.Pickpockets)); ProbeLog.Flush(); }, "nrj_tonight_pick");

            b.AddButton(X("鼠患今晚：新倒垃圾", "Rats tonight: fresh trash"), () => { TargetBoard.DevTonight[Sites.RatId] = TonightKind.FreshTrash; ProbeLog.Line("[开发] 鼠患储藏区今晚强制成 " + Tonight.KeyOf(TonightKind.FreshTrash)); ProbeLog.Flush(); }, "nrj_tonight_trash");
            b.AddButton(X("给一根撬棍", "Give crowbar"),() => { ProbeLog.Try("开发给撬棍", () => { GameBridge.DevGive("crowbar"); RunSession.ReopenWindow(); }); ProbeLog.Flush(); }, "nrj_crowbar");


            b.AddButton(X("给食物和线缆", "Give food and wire"),() => { ProbeLog.Try("开发给食物", () => { for (int i = 0; i < 3; i++) GiveFood("li_eat_snackbar"); GameBridge.DevGive("wire"); RunSession.ReopenWindow(); }); ProbeLog.Flush(); }, "nrj_food");

            b.AddButton(X("给消音手枪", "Give silenced pistol"),() => { ProbeLog.Try("开发给消音手枪", () => { GameBridge.DevGiveSuppressedPistol(); RunSession.ReopenWindow(); }); ProbeLog.Flush(); }, "nrj_silenced");
            b.AddButton(X("自动打完这间房", "Auto-clear this room"), () => { Close(); ProbeLog.Try("自动打", () => DevAuto.Start(true)); }, "nrj_auto");
            b.AddButton(X("自动走完全程", "Auto-run whole trip"), () => { Close(); ProbeLog.Try("自动走", () => DevAuto.Start(false)); }, "nrj_auto_all");
            b.AddButton(X("掉血并流血", "Hurt and bleed"),() => { ProbeLog.Try("开发掉血", RunSession.DevHurt); ProbeLog.Flush(); }, "nrj_hurt");
            b.AddButton(X("倒下", "Go down"), () => { Close(); ProbeLog.Try("开发倒下", RunSession.DevDown); ProbeLog.Flush(); }, "nrj_down");
            b.AddButton(X("停止巡检", "Stop inspect"),() => { Close(); ProbeLog.Try("停止巡检", () => DevInspect.Stop("stopped")); }, "nrj_inspect_stop");
            b.End();
#if !NR_RELEASE

            b.AddSeparator("nrj_sep4", 4);
            b.BeginGrid(3, 180f, 38f, 6f);
            b.AddButton(X("放倒全部敌人", "Down all enemies"), () => { ProbeLog.Try("放倒全部", () => DevCmds.DownAll(false)); }, "nrj_cmd_downall");
            b.AddButton(X("标记任务完成", "Mark objective done"), () => { ProbeLog.Try("任务完成", () => DevCmds.DownAll(true)); }, "nrj_cmd_objdone");
            b.AddButton(X("重放开场动效", "Replay intro"), () => { Close(); ProbeLog.Try("重放开场", () => { if (RunSession.Current != null) BattleView.DevIntro(false); }); }, "nrj_cmd_intro");
            b.AddButton(X("扒手下回合回来", "Returner next round"), () => { ProbeLog.Try("扒手回来", () => DevCmds.ReturnNext()); }, "nrj_cmd_return");
            b.AddButton(X("遣散当前顾客", "Dismiss customers"), () => { ProbeLog.Try("遣散顾客", () => DevCmds.DismissCustomers()); }, "nrj_cmd_dismiss");
            b.AddButton(X("子弹剩 2 发", "Ammo down to 2"), () => { ProbeLog.Try("子弹剩2发", () => DevCmds.AmmoLeft(2)); }, "nrj_cmd_ammo2");
            b.End();
#endif
            b.AddButton(X("关闭", "Close"), Close, "nrj_close");
            b.SetPosition(new Vector2(-560f, 0f));
            b.SetDraggable(true);
            CustomUIWindow w = b.Show();


            FitWindow(w, "打开时");
            ModHelper.Delay(NightRunMod.Id, 0.1f, () => FitWindow(w, "0.1 秒后"));
        }


        internal static void FitWindow(CustomUIWindow w, string when)
        {
            ProbeLog.Try("开发窗口收进画面条", () =>
            {
                if (w == null || !w.IsAlive || w.Rect == null) return;
                if (WindowArea.FitInGameArea(w.Rect, 4f))
                    ProbeLog.Line("[开发] " + w.id + " " + when + "收进画面条：缩放 " + w.Rect.localScale.x.ToString("0.###") + "，位置 " + w.Rect.anchoredPosition + "，画面条（屏幕像素）" + WindowArea.ScreenArea());
            });
        }

        private static void StartInspect(string suite)
        {
            Close();
            ProbeLog.Try("巡检", () => DevInspect.Start(suite));
        }

        public static void Close()
        {
            if (CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(WindowId))
                CustomUIManager.Instance.CloseWindow(WindowId);
        }


        private static void GiveFood(string id)
        {
            if (!RunSession.Active) { GameBridge.DevGive(id); return; }
            string why;
            if (RunSession.DevFound(id, out why) != null) return;
            if (why == "还没出门") GameBridge.DevGive(id);
            else ProbeLog.Line("[开发] 给食物：" + why);
        }
    }
}
