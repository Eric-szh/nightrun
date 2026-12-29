#if !NR_RELEASE
using System;
using UnityEngine;

namespace NightRun
{













    internal static partial class DevInspect
    {
        private sealed class Till
        {
            public string What;
            public Func<bool> Ok;
            public float Most = 20f;
        }

        private const float WaitPoll = 0.05f, WaitKeep = 0.03f;


        private static int _looseMark;

        private static void WaitMark() { _looseMark = RunSession.DevLooseRuns; }


        private static void TillLast(Till t)
        {
            Step s = _steps[_steps.Count - 1];
            s.Until = t;
            s.Pause = 0f;
        }


        private static void WaitStep(string slug, string name, Till till)
        {
            Pk(slug, name, () => true, till);
        }

        private static void FtCheck(string slug, string name, Till till, Action act)
        {
            FtCheck(slug, name, 0f, act);
            TillLast(till);
        }

        private static void Pk(string slug, string name, Func<bool> stage, Till till)
        {
            Pk(slug, name, stage, 0f);
            TillLast(till);
        }

        private static void WaitTill(int token, Step s, Action then)
        {
            if (s.Until == null) { then(); return; }
            DevAutoTest.Doing("等：" + s.Until.What);
            float most = Mathf.Min(s.Until.Most, DevAutoTest.StepLimit - 10f);
            WaitPollOnce(token, s, then, Time.realtimeSinceStartup, most, false);
        }

        private static void WaitPollOnce(int token, Step s, Action then, float from, float most, bool held)
        {
            if (token != _token || !_running) return;
            string err = "";
            bool ok = false;
            try { ok = s.Until.Ok(); } catch (Exception e) { err = "；看条件时出错 " + e.GetType().Name + "：" + e.Message; }
            if (ok && held) { then(); return; }
            float waited = Time.realtimeSinceStartup - from;
            if (!ok && waited >= most)
            {
                string msg = "等了 " + waited.ToString("0.0") + " 秒还没" + s.Until.What + "（" + s.Slug + "　" + s.Name + "）" + err + "；现在 " + WaitScene();
                if (_index != null) _index.AppendLine("    自动核对：不对：" + msg);
                ProbeLog.Line("[巡检] 核对：不对：" + msg);
                DevAutoTest.Stuck(msg);
                Abort(msg);
                return;
            }
            ModHelper.Delay(NightRunMod.Id, ok ? WaitKeep : WaitPoll, () => WaitPollOnce(token, s, then, from, most, ok));
        }


        private static string WaitScene()
        {
            try
            {
                MapUIManager m = MapUIManager.Instance;
                return "夜行中 " + RunSession.Active + "，在地点 " + (m != null && m.Current != null) + "，转场 " + (m != null && m.IsInTransit) + "，黑屏 " + !BlackOff()
                    + "，房间里 " + (RunSession.Current != null) + "，正在播 " + BattleView.DevPlaying + "，目标板 " + TargetBoard.IsOpen + "，路线图 " + RouteView.IsOpen + "，结算 " + SummaryView.IsOpen
                    + "，箱子 " + LootWindow.IsOpen + "，缴获 " + CaptureWindow.IsOpen + "，确认框 " + ConfirmOpen() + "，补登过 " + (RunSession.DevLooseRuns - _looseMark) + " 遍";
            }
            catch (Exception e) { return "读不出来（" + e.GetType().Name + "）"; }
        }




        private static bool BlackOff()
        {
            StoreUIManager ui = StoreUIManager.Instance;
            return ui == null || ui.blackscreen == null || !ui.blackscreen.gameObject.activeInHierarchy;
        }

        private static bool InTransit { get { return MapUIManager.Instance == null || MapUIManager.Instance.IsInTransit || !BlackOff(); } }


        private static bool Quiet() { return !BattleView.DevPlaying && !LootWindow.DevTaking && !CaptureWindow.DevTaking; }


        private static bool Looped() { return Quiet() && RunSession.DevLooseRuns > _looseMark; }

        private static bool AtHome() { return !RunSession.Active && !InTransit && RunSession.BackHome && EmporiumEntry.Instance != null && !SummaryView.IsOpen; }

        private static bool OnRoute() { return RunSession.Active && RunSession.Current == null && (RouteView.IsOpen || CaptureWindow.IsOpen) && Looped(); }

        private static readonly Till TillBoard = new Till { What = "到目标板", Ok = () => RunSession.Active && !InTransit && TargetBoard.IsOpen && Looped() };
        private static readonly Till TillArrived = new Till { What = "走到、圆点停下（进了房间或停在路线图上）", Ok = () => RunSession.Active && !RouteMap.Walking && BlackOff() && Looped() && (RunSession.Current != null || RouteView.IsOpen) };
        private static readonly Till TillQuietBoard = new Till { What = "在目标板上安定下来、补登跑过一遍", Ok = () => RunSession.Active && TargetBoard.IsOpen && Looped() };
        private static readonly Till TillCaptureOpen = new Till { What = "走出去、开出缴获窗口", Ok = () => RunSession.Current == null && CaptureWindow.IsOpen && BlackOff() && Looped() };
        private static readonly Till TillRoute = new Till { What = "回到路线图、补登跑过一遍", Ok = OnRoute };
        private static readonly Till TillRoom = new Till { What = "在房间里安定下来、补登跑过一遍", Ok = () => RunSession.Current != null && BlackOff() && Looped() };
        private static readonly Till TillLooped = new Till { What = "补登跑过一遍", Ok = Looped };
        private static readonly Till TillQuiet = new Till { What = "播完、拿出来的结算完", Ok = Quiet };
        private static readonly Till TillConfirm = new Till { What = "弹出原版确认框", Ok = ConfirmOpen };
        private static readonly Till TillNoConfirm = new Till { What = "收掉原版确认框", Ok = () => !ConfirmOpen() };
        private static readonly Till TillSummary = new Till { What = "开出结算窗口", Ok = () => !RunSession.Active && SummaryView.IsOpen && BlackOff() };
        private static readonly Till TillHome = new Till { What = "回到店里", Ok = AtHome };
        private static readonly Till TillHomeOrAsk = new Till { What = "动身回店或弹出确认框", Ok = () => ConfirmOpen() || (MapUIManager.Instance != null && MapUIManager.Instance.IsInTransit) || RunSession.BackHome };
        private static readonly Till TillBox = new Till { What = "把箱子里的揭晓完", Ok = () => !LootWindow.IsOpen || LootWindow.DevRevealed };
        private static readonly Till TillCapture = new Till { What = "把缴获揭晓完", Ok = () => !CaptureWindow.IsOpen || CaptureWindow.DevRevealed };
        private static readonly Till TillLedger = new Till { What = "写完回店去向账", Ok = () => AtHome() && !ReturnLedger.DevLastLines.Contains(FtUnwritten) };
        private static readonly Till TillHalted = new Till { What = "在路上被截住停下", Ok = () => { int a, b; return RunSession.DevAmbushSeg(out a, out b) && RouteMap.DevDotRed; } };
        private static readonly Till TillCorridor = new Till { What = "进过道", Ok = () => RunSession.DevInCorridor && BlackOff() && Looped() };
        private static readonly Till TillMenu = new Till { What = "回到主菜单", Most = 45f, Ok = () => MainMenuUIController.Instance != null && NewGameData.Instance != null && EmporiumEntry.Instance == null && !RunSession.Active };
        private static readonly Till TillLoaded = new Till { What = "读完档", Most = 45f, Ok = () => LoadCheck.DevLoads > _ftLoads && EmporiumEntry.Instance != null && BlackOff() };
        private static readonly Till TillCleaned = new Till { What = "把这一趟留下的删干净", Ok = () => { foreach (GameItem x in FtAll()) if (!_ftShop.Contains(x) && !FtDead(x)) return false; return true; } };

        private static int _ftLoads;



        private static void FtGoOut(string slug)
        {
            Pk(slug, "强行出门（DevPanel.ForceTravel），等到了目标板", () =>
            {
                if (RunSession.Active) return Fail("还在夜行地点");
                DevPanel.ForceTravel();
                return true;
            }, TillBoard);
        }

        private static void FtGoHome(string slug)
        {
            Pk(slug, "回店（ModHelper.ReturnFromAfterhour(false)）", () => { RunSession.DevHomeDirect(); return true; }, TillHome);
        }


        private static void FtBack(string slug)
        {
            Pk(slug + "-back", "返回店铺", () =>
            {
                if (SummaryView.DevBack == null) return Fail("没有返回店铺");
                if (!ReturnLedger.DevLastLines.Contains(FtUnwritten)) { ReturnLedger.DevLastLines.Clear(); ReturnLedger.DevLastLines.Add(FtUnwritten); }
                SummaryView.DevBack();
                return true;
            }, TillHomeOrAsk);
            Pk(slug + "-leave", "有确认框就点离开", () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, TillHome);
        }
    }
}
#endif
