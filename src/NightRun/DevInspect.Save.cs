#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System;
using NightRun.Rules;
using UnityEngine.UI;
using UnityEngine;
using EventType = NightRun.Rules.EventType;


namespace NightRun
{










    internal static partial class DevInspect
    {
        private static readonly List<string> _ssLog = new List<string>();
        private static DateTime _ssSaveBefore = DateTime.MinValue;
        private static int _ssDayBefore = -1, _ssPreviewDayBefore = -1;
        private static bool _ssHooked;
        private static string _ssCrateWhere;
        private static bool _ssCrateKept;

        private static void SsAct(string slug, string name, Func<bool> stage, float pause = 1.0f)
        {
            BdStep("ss-" + slug, name, null, stage, null, false, pause);
        }

        private static void SsCheck(string slug, string name, Action<BdJudge, List<string>> check, bool shot = false, string look = null)
        {
            BdStep("ss-" + slug, name, look, () => true, () =>
            {
                var j = new BdJudge();
                var seen = new List<string>();
                check(j, seen);
                string text = string.Join("；", seen.ToArray());
                return (j.Ok ? "对" : "不对") + "：" + text + (j.Ok ? "" : "；不对的：" + string.Join("；", j.Why.ToArray()));
            }, shot, 0.8f);
        }

        private static void SsOnLog(string msg, string stack, LogType type)
        {
            if (msg == null) return;
            bool bad = type == LogType.Exception || type == LogType.Error || msg.Contains("threw") || msg.Contains("[SaveGame]");
            if (!bad || _ssLog.Count >= 20) return;
            string first = (stack ?? "").Replace("\r", "").Split('\n')[0];
            _ssLog.Add(type + " " + msg.Replace("\n", " ") + (first != "" ? " @ " + first : ""));
        }

        private static void SsHook(bool on)
        {
            if (on == _ssHooked) return;
            if (on) Application.logMessageReceived += SsOnLog; else Application.logMessageReceived -= SsOnLog;
            _ssHooked = on;
        }

        private static void SsPreview(out DateTime when, out int day)
        {
            when = DateTime.MinValue;
            day = -1;
            try
            {
                SavePreviewData p = SaveUIManager.GetPreview(PlayerStore.Instance.saveSlotId);
                if (p != null) { when = p.lastSaveDateTime; day = p.dayCount; }
            }
            catch (Exception) { }
        }

        private static int SsDay() { return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : -1; }

        private static GameItem _ssDeadMain, _ssDeadGround;
        private static string _ssDeadLeave = "";





        private static GameItem SsMakeDead(string id, Func<GameItem, bool> into)
        {
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) return null;
            if (!into(it) || it.parentInventory == null) { it.Destroy(); return null; }
            GameItemElement el = it as GameItemElement;
            if (el == null || el.inner == null) return null;
            UnityEngine.Object.Destroy(el.inner.gameObject);
            return it;
        }

        private static DelegateAfterhourLocation _ssStubbed;
        private static Action _ssLeave;


        private static void SsRestoreLeave()
        {
            if (_ssStubbed != null) _ssStubbed.onLeave = _ssLeave;
            _ssStubbed = null;
            RunSession.DevStrandExpected = false;
        }


        private static void AddSleepSaveSteps(bool split, bool dead = false, bool noleave = false)
        {
            KeepAfterLeave = true;
            _ssLog.Clear();
            string tag = split ? "（拆开外出窗口、拿不到画布）" : dead ? "（店里、地面各有一件坏掉的东西）" : noleave ? "（回店时长夜的收尾没被调到）" : "";
            if (split)
                SsAct("split", "照《更大的地面》拆开外出窗口，当作拿不到画布", () =>
                {
                    Ui.DevNoHost = true;
                    Ui.DevForgetHost();
                    return TrSplitPlace(true, true);
                }, 1.5f);
            SsAct("den", "目标板选贼窝出发" + tag, () => RunSession.DevGo(Sites.DenId) || Fail("贼窝出发不了"), 2f);
            SsAct("room", "进第一间能打的房，放倒全部，丢下这间房", () =>
            {
                bool inRoom = false;
                for (int id = 0; id < 12 && !inRoom; id++) inRoom = RunSession.DevEnterAny(id);
                if (!inRoom) return Fail("一间房都进不去");
                DevCmds.DownAll(false);
                RunSession.DevAbandonRoom();
                return true;
            }, 2f);
            SsAct("finish", "撤离（开发结束这一趟：走得到撤离点就走过去撤，否则直接结算，同一个 FinishRun）", () => { RunSession.DevFinish(); return true; }, 3f);
            SsCheck("summary", "结算窗口开着" + tag, (j, s) =>
            {
                string where = Ui.DevHostCanvas();
                s.Add("结算开着 " + SummaryView.IsOpen + "；返回店铺按钮 " + (SummaryView.DevBack != null) + "；我们的画面挂在 " + where);
                j.Want(SummaryView.IsOpen && SummaryView.DevBack != null, "结算窗口开着、有返回店铺", "没开");

                j.Want(where != "覆盖层", "画面挂在原版窗口画布上，不在覆盖层", where);
            }, true, "结算窗口（split 时也挂在原版窗口画布上，不在覆盖层）");

            if (dead)
                SsAct("deadmain", "店里主库存放一件东西，弄成界面没了、还占着格子（玩家日志里存档卡住的样子）", () =>
                {
                    DeadItems.DevExpected = true;
                    _ssDeadGround = null;
                    _ssDeadLeave = "";
                    EmporiumEntry s = EmporiumEntry.Instance;
                    if (s == null || s.invElement == null) return Fail("没有主库存");
                    _ssDeadMain = SsMakeDead("nuts_metal", it => { GraphUtils.TryAcceptAll(s.invElement, it, -1); return it.parentInventory == (GameInventory)s.invElement; });
                    ProbeLog.Line("[睡觉存档] 主库存里弄坏一件：" + (_ssDeadMain != null ? "螺丝，inner 已销毁" : "没放成"));
                    return _ssDeadMain != null || Fail("主库存放不进螺丝");
                }, 1f);
            if (dead)
                SsAct("deadground", "口袋里（满了就背包）放一件东西，也弄成界面没了、还占着格子（玩家日志里'先搬背包和口袋'出错的样子）", () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    _ssDeadGround = SsMakeDead("nuts_metal", it =>
                    {
                        foreach (GameSlotInventory p in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                            if (p != null && p.childItem == null && it.parentInventory == null) GraphUtils.TryAcceptAll(p, it, -1);
                        if (it.parentInventory == null) GameBridge.DevIntoPack(it);
                        return it.parentInventory != null;
                    });
                    ProbeLog.Line("[睡觉存档] 外出窗口里弄坏一件：" + (_ssDeadGround != null ? "螺丝，inner 已销毁" : "没放成"));
                    return _ssDeadGround != null || Fail("口袋、背包都放不进螺丝");
                }, 1f);
            if (noleave)
                SsAct("noleave", "摘掉夜行地点的 onLeave：原版照常回店，长夜的回店收尾不跑（看板 854 玩家截图的样子：人在店里，结算窗口还开着）", () =>
                {
                    _ssStubbed = ModHelper.GetAfterhourLocation(NightRunMod.LocationId) as DelegateAfterhourLocation;
                    if (_ssStubbed == null) return Fail("拿不到夜行地点");
                    _ssLeave = _ssStubbed.onLeave;
                    _ssStubbed.onLeave = null;
                    RunSession.DevStrandExpected = true;
                    return true;
                }, 0.5f);
            SsAct("back", "点'返回店铺'", () => { if (SummaryView.DevBack == null) return Fail("没有返回店铺"); SummaryView.DevBack(); return true; }, 1.5f);
            SsAct("confirm", "原版确认框开着就点'离开'", () =>
            {
                bool had = ConfirmOpen();
                if (had) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                ProbeLog.Line("[睡觉存档] 确认框 " + (had ? "开着，点了离开" : "没弹"));
                return true;
            }, 6f);
            SsCheck("home", "回到店里，夜行的窗口都收了" + tag, (j, s) =>
            {
                SsRestoreLeave();
                bool cur = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                s.Add("还在外面 " + RunSession.Active + "；地点 " + cur + "；结算开着 " + SummaryView.IsOpen + "；装备窗口 " + (GearWindow.DevWindow != null)
                    + "；销毁窗口 " + (TrashWindow.Window != null) + "；目标板 " + TargetBoard.IsOpen);
                if (dead)
                {
                    _ssDeadLeave = DeadItems.Last;
                    bool afterOpen = false;
                    try { afterOpen = EmporiumEntry.Instance.afterhourWindow != null && EmporiumEntry.Instance.afterhourWindow.IsVisible(); } catch (Exception) { }
                    s.Add("回店前扫坏物品：" + _ssDeadLeave + "；两件还在格子里：主库存 " + (_ssDeadMain != null && _ssDeadMain.parentInventory != null)
                        + "、地面 " + (_ssDeadGround != null && _ssDeadGround.parentInventory != null) + "；外出窗口还显示着 " + afterOpen);
                    j.Want(_ssDeadLeave.StartsWith("!! [坏物品] 回店前") && _ssDeadLeave.Contains("拿掉 2 件"), "回店前拿掉了两件坏掉的东西", _ssDeadLeave);
                    j.Want(_ssDeadMain != null && _ssDeadMain.parentInventory == null && _ssDeadGround != null && _ssDeadGround.parentInventory == null, "两件都不在格子里了", "还在");
                    j.Want(!afterOpen, "外出窗口照原版收了", "还显示着");
                }
                if (noleave)
                {
                    bool bagShown = false;
                    try { bagShown = EmporiumEntry.Instance.afterhourWindow != null && EmporiumEntry.Instance.afterhourWindow.IsVisible(); } catch (Exception) { }
                    s.Add("外出窗口还显示着 " + bagShown);
                    j.Want(!bagShown, "补做收尾没把外出窗口打开在店里", "还显示着");
                }
                j.Want(!RunSession.Active && !cur, "回到店里", "Active " + RunSession.Active + "，地点 " + cur);
                j.Want(!SummaryView.IsOpen, "结算窗口关了", "还开着");
                j.Want(GearWindow.DevWindow == null && TrashWindow.Window == null, "装备、销毁窗口关了", "还在");
            }, true, "店里，没有结算窗口");
            SsAct("sleep", "睡觉：原版床铺的界面，点'结束这一天'", () =>
            {
                if (split) { Ui.DevNoHost = false; Ui.DevForgetHost(); TrSplitOff(); }


                GameItem ssNut = ModHelper.SpawnItem("nuts_metal");
                _ssCrateWhere = ssNut == null ? null : OverflowCrate.TryPut(ssNut, x => x.parentInventory == null);
                PlayerStore.Instance.SaveGame();
                _ssCrateKept = OverflowSave.DevKept;
                ProbeLog.Line("[睡觉存档] 睡前临时储藏区：" + (_ssCrateWhere != null ? "开了，里面一件螺丝" : "没放成") + "，窗口开着 " + OverflowCrate.IsOpen + "，存一次后存档里" + (_ssCrateKept ? "有" : "没有"));
                SsPreview(out _ssSaveBefore, out _ssPreviewDayBefore);
                _ssDayBefore = SsDay();
                _ssLog.Clear();
                SleepWatch.Last = "";
                SsHook(true);
                ProbeLog.Line("[睡觉存档] 睡前：第 " + _ssDayBefore + " 天；存档预览 " + _ssSaveBefore.ToString("HH:mm:ss") + " 第 " + _ssPreviewDayBefore + " 天");
                if (EndOfDayUIManager.Instance == null) return Fail("没有睡觉界面");
                EndOfDayUIManager.Instance.OpenUI();
                EndOfDayUIManager.Instance.OnEndDayButtonClick();
                return true;
            }, 10f);
            SsCheck("slept", "睡醒：存档写上了、天数加 1、睡觉那一段没有报错" + tag, (j, s) =>
            {
                SsHook(false);
                DateTime after;
                int pday;
                SsPreview(out after, out pday);
                int day = SsDay();
                s.Add("第 " + _ssDayBefore + " → " + day + " 天；存档预览 " + _ssSaveBefore.ToString("HH:mm:ss") + " → " + after.ToString("HH:mm:ss")
                    + "，第 " + _ssPreviewDayBefore + " → " + pday + " 天；日志报错 " + _ssLog.Count + " 条" + (_ssLog.Count > 0 ? "：" + string.Join(" ｜ ", _ssLog.ToArray()) : ""));
                if (dead) { s.Add("睡前扫坏物品：" + DeadItems.Last); DeadItems.DevExpected = false; }
                j.Want(day == _ssDayBefore + 1, "天数加 1", _ssDayBefore + " → " + day);
                j.Want(after > _ssSaveBefore && pday == day, "存档写上了（预览时间往前走、天数对上）", after.ToString("HH:mm:ss") + " 第 " + pday + " 天");
                j.Want(_ssLog.Count == 0, "睡觉那一段没有报错", _ssLog.Count > 0 ? _ssLog[0] : "");
                s.Add("睡后核对：" + SleepWatch.Last);
                j.Want(SleepWatch.Last.StartsWith("[睡觉] 存档写上了"), "睡后核对记了'存档写上了'", SleepWatch.Last);
                j.Want(_ssCrateWhere != null && !OverflowCrate.IsOpen, "睡前放的临时储藏区睡醒后清掉了（看板 058）",
                    _ssCrateWhere == null ? "睡前没放成" : "窗口还开着，里面 " + OverflowCrate.Items().Count + " 件");
                j.Want(_ssCrateKept && !OverflowSave.DevKept, "睡前存的那份记着临时储藏区，睡觉存的这份没有（看板 1157）", "睡前" + (_ssCrateKept ? "有" : "没有") + "、睡后" + (OverflowSave.DevKept ? "还有" : "没有"));
                if (split) KeepAfterLeave = false;
            }, true, "早晨界面");
            if (!split) SsAct("end", "收尾", () => { KeepAfterLeave = false; return true; }, 0.5f);
        }
    }
}


namespace NightRun
{











    internal static partial class DevInspect
    {
        private static GameItem _rsLoot;
        private static StoreClient _rsInspector;
        private static int _rsPump;

        private static string RsState()
        {
            PlayerStore ps = PlayerStore.Instance;
            StoreStation st = StoreStation.Instance;
            int n = -1;
            try { n = new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false)).Count; } catch (Exception) { }
            return "第 " + (st != null ? st.dayCounter : -1) + " 天，信用点 " + (ps != null ? ps.playerCash : -1) + "，店里物品 " + n + " 件，存档位 " + (ps != null ? ps.saveSlotId : -1);
        }

        private static bool RsLootGone()
        {
            try { return _rsLoot == null || !new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false)).Contains(_rsLoot); }
            catch (Exception) { return true; }
        }

        private static void RsPumpStep(int serial, float until, int presses)
        {
            if (serial != _rsPump) return;
            DialogUIManager ui = DialogUIManager.Instance;
            bool gone = RsLootGone();
            string line = ui != null && ui.currentDialog != null ? (ui.currentDialog.plainText ?? "") : "(没有对话)";
            if (gone || UnityEngine.Time.unscaledTime > until)
            {
                ProbeLog.Line("[巡检·查获] 推了 " + presses + " 下停手：赃物被收走 " + gone + "；对话框里是「" + line.Replace("\n", " ") + "」");
                ProbeLog.Flush();
                return;
            }


            if (ui != null && ui.currentDialog != null)
            {
                if (ui.IsChoice()) { ProbeLog.Line("[巡检·查获] 选项：选第 0 个（同意搜查）"); ui.SelectChoice(0); }
                else ui.OnAdvancePressed();
                presses++;
            }
            ModHelper.Delay(NightRunMod.Id, 0.4f, () => RsPumpStep(serial, until, presses));
        }

        private static void AddRaidSaveSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "raidsave-home", Name = "回店（原版回店流程，不弹地面确认）", Shot = false, Pause = 6f,
                Stage = () => { RunSession.DevHomeDirect(); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "raidsave-loot", Name = "回店后记下天数、信用点、物品件数；展示柜放一件热度 100 的赃物", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null) return Fail("不在店里（EmporiumEntry 为空）");
                    ProbeLog.Line("[巡检·查获] 回店后：" + RsState());
                    _rsLoot = ModHelper.SpawnItem("hand");
                    if (_rsLoot == null) return Fail("生成不了 hand");
                    StolenHelper.InitStolenItem(_rsLoot, 100);
                    if (GraphUtils.TryAcceptAll(e.showcaseElement, _rsLoot, -1) > 0) return Fail("展示柜放不下");
                    ProbeLog.Line("[巡检·查获] 展示柜放了 " + _rsLoot.identifier + "，赃物 " + StolenHelper.IsStolenItem(_rsLoot) + "，被查出几率 " + StolenHelper.GetFoundChance(_rsLoot) + "%");
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "raidsave-call", Name = "招原版检查员（展示柜触发那种），排到队首、叫进门", Shot = false, Pause = 7f,
                Stage = () =>
                {
                    PlayerStore ps = PlayerStore.Instance;
                    if (ps == null || ps.storeClientManager == null) return Fail("没有 PlayerStore / 顾客队伍");
                    _rsInspector = StoreClientList.CreateInspectionClient(0, true);
                    ps.storeClientManager.AddNextClient(_rsInspector);
                    bool can = ps.CanNextClient();
                    ProbeLog.Line("[巡检·查获] 检查员排到队首，CanNextClient " + can + "，已有当前顾客 " + (ps.currentClientInstance != null));
                    if (!can) return Fail("CanNextClient 为假");
                    ps.TryCallNextClient();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "raidsave-talk", Name = "照按空格那条路推对话，推到赃物被收走就停手", Shot = false, Pause = 14f,
                Stage = () =>
                {
                    PlayerStore ps = PlayerStore.Instance;
                    StoreClient cur = ps != null && ps.currentClientInstance != null ? ps.currentClientInstance.GetClientBlueprint() : null;
                    ProbeLog.Line("[巡检·查获] 进门后：当前顾客 " + (cur != null ? cur.identifier : "null") + "（是这位检查员 " + (cur == _rsInspector) + "）");
                    if (cur != _rsInspector) return Fail("检查员没成为当前顾客");
                    int serial = ++_rsPump;
                    RsPumpStep(serial, UnityEngine.Time.unscaledTime + 12f, 0);
                    return true;
                }
            });
            MCheck("raidsave-seized", "停在查获上：赃物被收走，对话框还开着（接着下一组回主菜单再读档）", () =>
            {
                DialogUIManager ui = DialogUIManager.Instance;
                bool talking = ui != null && ui.currentDialog != null;
                bool gone = RsLootGone();
                string line = talking ? (ui.currentDialog.plainText ?? "") : "";
                ProbeLog.Line("[巡检·查获] 回主菜单之前：" + RsState());
                ProbeLog.Flush();
                return (gone ? "对" : "不对") + "：赃物被收走 " + gone + "，对话框开着 " + talking + "「" + line.Replace("\n", " ") + "」；" + RsState();
            });
        }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static string _lConfirm = "";

        internal static bool KeepAfterLeave;






        private static void LeaveShutter()
        {
            PlayerStore ps = PlayerStore.Instance;
            ps.visitLeftTonight = 1;
            if (ps.healthData != null) ps.healthData.wentToAfterhoursLastNight = false;
            RunSession.NoteShutterClosed();
            NoteDeparture();
        }





        private static void LeaveShutterAgain()
        {
            PlayerStore ps = PlayerStore.Instance;
            ps.visitLeftTonight = 2;
            if (ps.healthData != null) ps.healthData.wentToAfterhoursLastNight = false;
            RunSession.NoteShutterClosed();
            ps.visitLeftTonight = 1;
            if (ps.healthData != null) ps.healthData.wentToAfterhoursLastNight = true;
            ps.lastAfterhourOutingDay = StoreStation.Instance.dayCounter;
            NoteDeparture();
        }


        private static int _lLeft, _lOuting;
        private static bool _lWent;

        private static void NoteDeparture()
        {
            PlayerStore ps = PlayerStore.Instance;
            _lLeft = ps.visitLeftTonight;
            _lOuting = ps.lastAfterhourOutingDay;
            _lWent = ps.healthData != null && ps.healthData.wentToAfterhoursLastNight;
        }

        private static void AddLeaveSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "leave-board", Name = "到了夜行地点，目标板开着（原版'夜行'小窗照发布版藏掉）",
                Look = "右上角没有原版'夜行'小窗（没有'重新打开战斗窗口''开发工具（开发）''返回'）；目标板照常，右栏'今晚不外出'按钮在",
                Stage = () => RunSession.Active || Fail("没到夜行地点"),
                Check = () =>
                {
                    bool cur = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                    bool rel = NightRunMod.ShouldHidePanel(false, false), dev = NightRunMod.ShouldHidePanel(true, false), auto = NightRunMod.ShouldHidePanel(true, true);
                    bool ok = cur && !NightRunMod.PanelShown && NightRunMod.PanelStubbed && rel && !dev && auto;
                    return (ok ? "对" : "不对") + "：在地点 " + cur + "；小窗看得见 " + NightRunMod.PanelShown + "；接的是空物件 " + NightRunMod.PanelStubbed
                         + "；藏不藏：发布版 " + rel + "（预期 True）、开发版 " + dev + "（预期 False）、无人测试 " + auto + "（预期 True）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "leave-skip", Name = "当作点了目标板'今晚不外出'（和真按钮同一个函数）",
                Look = "地面上有东西时原版确认框'丢在地上的物品将……'，按钮'离开''取消'；地面空着时已经在黑屏回店",
                Stage = () => RunSession.DevSkipTonight() || Fail("目标板没开着"),
                Check = () =>
                {
                    _lConfirm = ConfirmBody();
                    bool cur = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                    bool ok = _lConfirm != "" || !cur || MapUIManager.Instance.IsInTransit;
                    return (ok ? "对" : "不对") + "：确认框 '" + _lConfirm.Replace("\n", " ") + "'；还在地点 " + cur + "；在路上 " + (MapUIManager.Instance != null && MapUIManager.Instance.IsInTransit);
                }
            });

            _steps.Add(new Step
            {
                Slug = "leave-cancel", Name = "确认框上点'取消'（CancelButtonPressed，和真点同一条路）", Pause = 2f,
                Look = "还在目标板上：地点卡、右栏、'背包''出发''今晚不外出'都在；没有确认框",
                Stage = () =>
                {
                    if (!ConfirmOpen()) return Fail("确认框没开着（地面上要有东西）");
                    GenericConfirmationUIManager.Instance.CancelButtonPressed();
                    return true;
                },
                Check = () =>
                {
                    bool cur = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                    bool transit = MapUIManager.Instance != null && MapUIManager.Instance.IsInTransit;
                    bool ok = cur && !transit && !ConfirmOpen() && RunSession.Active && TargetBoard.DevShown;
                    return (ok ? "对" : "不对") + "：取消后还在地点 " + cur + "；在路上 " + transit + "（预期 False）；确认框开着 " + ConfirmOpen()
                        + "（预期 False）；这一趟还在进行 " + RunSession.Active + "；目标板看得见 " + TargetBoard.DevShown + "（预期 True）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "leave-skip-again", Name = "取消之后再点一次'今晚不外出'", Shot = false, Pause = 2f,
                Stage = () => RunSession.DevSkipTonight() || Fail("目标板没开着"),
                Check = () => (ConfirmOpen() ? "对" : "不对") + "：确认框开着 " + ConfirmOpen() + "（预期 True）"
            });
            _steps.Add(new Step
            {
                Slug = "leave-confirm", Name = "确认框开着就点'离开'（ConfirmButtonPressed，和真点同一条路；不截图）", Shot = false, Pause = 3f,
                Stage = () =>
                {
                    bool open = ConfirmOpen();
                    _index.AppendLine("—— 确认框" + (open ? "开着，点'离开'" : "没开，不用点") + " ——");
                    if (open) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "leave-shop", Name = "回到店里",
                Look = "店里的画面（柜台、店铺背景），没有我们的目标板、路线图、右栏，没有原版确认框",
                Stage = () => true,
                Check = () =>
                {
                    bool cur = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;

                    PlayerStore ps = PlayerStore.Instance;
                    int left = ps.visitLeftTonight, outing = ps.lastAfterhourOutingDay;
                    bool went = ps.healthData != null && ps.healthData.wentToAfterhoursLastNight;
                    bool refund = left == _lLeft && went == _lWent && outing == _lOuting;
                    bool ok = !cur && !RunSession.Active && !ConfirmOpen() && refund;
                    return (ok ? "对" : "不对") + "：还在地点 " + cur + "；这一趟还在进行 " + RunSession.Active + "；确认框开着 " + ConfirmOpen()
                        + "；今晚可外出 " + left + " 次（预期 " + _lLeft + "）；昨晚外出 " + went + "（预期 " + _lWent + "）；上次外出第 " + outing + " 天（预期 " + _lOuting
                        + "，今天第 " + StoreStation.Instance.dayCounter + " 天）";
                }
            });
        }
    }
}


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static GameItem _dkSatchel, _dkGun, _dkOwnBandage, _dkOwnMag, _dkLootBandage, _dkOwnGun, _dkSilencer;

        private static bool _dkHadSatchel, _dkHadKids, _dkFlagsSaved;

        private static void AddDownKeepSteps()
        {
            _room = "downkeep";
            KeepAfterLeave = true;
            _dkSatchel = _dkGun = _dkOwnBandage = _dkOwnMag = _dkLootBandage = _dkOwnGun = _dkSilencer = null;
            MCheck("dk-setup", "摆装备：自己的绷带、10 毫米弹匣；开通并投保；出发进一间房", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                PlayerStore ps = PlayerStore.Instance;
                _dkHadSatchel = ps.dumpingGroundSatchelFound;
                _dkHadKids = ps.dumpingGroundKidsBackpackFound;
                _dkFlagsSaved = true;
                ps.dumpingGroundSatchelFound = false;
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e.afterhourPocketSlotInvBackpack.childItem == null)
                {
                    GameItem bp = ModHelper.SpawnItem("backpack_large");
                    if (bp != null) e.afterhourPocketSlotInvBackpack.TryAcceptAll(bp);
                    e.Validate(true);
                }
                if (e.afterhourPocketSlotInvBackpack.childItem == null) return "不对：背包槽里没有背包";
                _dkOwnBandage = GnSpawn("bandage_item", "dk-bandage");
                _dkOwnMag = GnSpawn("mag_10mm", "dk-mag");
                _dkOwnGun = GnSpawn("handmade_pistol", "dk-gun");
                if (_dkOwnBandage == null || _dkOwnMag == null || _dkOwnGun == null) return "不对：自己的绷带、弹匣或手枪生成不出来";
                GnReread("downkeep");
                if (!(BdDo(0, "现金", "set cash 5000") && BdDo(0, "开通保险", "set insurance on"))) return "不对：" + _why;
                string why;
                if (!RunSession.DevInsured(true, out why)) return "不对：投保不成：" + why;
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Refill();
                Route r = RunSession.DevRoute;
                foreach (RouteNode n in r.Nodes.Where(n => n.Layout != null && n.Kind != RoomKind.Rest))
                    if (RunSession.DevEnterAny(n.Id))
                    {
                        BattleView.DevSettle();
                        return "对：投保 " + why + "；进了 #" + n.Id + " " + n.Kind;
                    }
                return "不对：一间房都进不去";
            });
            MCheck("dk-loot", "捡来的挎包、缴获的铁铸10 放进背包；自己的绷带放进挎包，自己的弹匣换到缴获的枪上", () =>
            {
                string why;
                _dkSatchel = GameBridge.DevSpawnFound("satchel");
                _dkGun = GameBridge.DevSpawnFound("heavy_handmade_pistol");
                _dkLootBandage = GameBridge.DevSpawnFound("bandage_item");
                if (_dkSatchel == null || _dkGun == null || _dkLootBandage == null) return "不对：战利品生成不出来";
                RunSession.DevRegister(_dkSatchel);
                RunSession.DevMarkBackpack(_dkSatchel);
                if (!PlayerStore.Instance.dumpingGroundSatchelFound) return "不对：挎包拿出来没标上\"捡过了\"";
                RunSession.DevRegister(_dkGun);
                RunSession.DevRegister(_dkLootBandage);

                EmporiumEntry e = EmporiumEntry.Instance;
                string satchelAt;
                e.afterhourPocketSlotInvLeft.TryAcceptAll(_dkSatchel);
                if (e.afterhourPocketSlotInvLeft.childItem == _dkSatchel) satchelAt = "左口袋";
                else
                {
                    GameItem own = e.afterhourPocketSlotInvBackpack.childItem;
                    if (own != null) GameBridge.DevToGround(own);
                    e.afterhourPocketSlotInvBackpack.TryAcceptAll(_dkSatchel);
                    e.Validate(true);
                    if (e.afterhourPocketSlotInvBackpack.childItem != _dkSatchel) return "不对：挎包口袋、背包槽都放不进";
                    satchelAt = "背包槽（自己的背包放到地上）";
                }
                if (!GameBridge.DevIntoPack(_dkGun)) return "不对：缴获的枪放不进背包（" + satchelAt + "）";

                if (!GameBridge.DevFitMod(_dkOwnGun, "silencer", out why)) return "不对：自己的手枪装不上消音器：" + why;
                _dkSilencer = GameBridge.SelfAndKids(_dkOwnGun, "dk").FirstOrDefault(x => x.identifier == "silencer");
                if (_dkSilencer == null) return "不对：装上了却找不到消音器";
                RunSession.DevCameWith(_dkSilencer);
                GraphUtils.TryAcceptAll(_dkSatchel, _dkOwnGun, -1);
                GraphUtils.TryAcceptAll(_dkSatchel, _dkOwnBandage, -1);
                GraphUtils.TryAcceptAll(_dkSatchel, _dkLootBandage, -1);
                foreach (string m in new[] { "mag_10mm", "mag_10mm_high", "mag_10mm_ext" })
                    if (GameBridge.HasChild(_dkGun, m)) GameBridge.DevStripMod(_dkGun, m, true, out why);
                GraphUtils.TryAcceptAll(_dkGun, _dkOwnMag, -1);
                bool b = ParentOfDk(_dkOwnBandage) == _dkSatchel, lb = ParentOfDk(_dkLootBandage) == _dkSatchel, m2 = ParentOfDk(_dkOwnMag) == _dkGun, g2 = ParentOfDk(_dkOwnGun) == _dkSatchel;
                return (b && lb && m2 && g2 ? "对" : "不对") + "：自己的绷带在挎包里 " + b + "，搜到的绷带在挎包里 " + lb + "，自己的弹匣装在缴获的枪上 " + m2 + "，装着消音器的自己的手枪在挎包里 " + g2
                    + "；挎包在 " + satchelAt + (DevSpots.OnBody(_dkSatchel) ? "（身上）" : "（不在身上）") + "，枪在 " + (DevSpots.OnBody(_dkGun) ? "身上" : "别处") + "；这一趟搜到 " + RunSession.DevLootCount + " 件";
            });
            MCheck("dk-down", "倒下（有保险）", () => { RunSession.DevDown(); return "对：结束回合让自己倒下"; }, 8f);
            MCheck("dk-check", "倒下后：战利品没了，自己的绷带、弹匣还在", () =>
            {
                bool satchelGone = Gone(_dkSatchel), gunGone = Gone(_dkGun), lootBandageGone = Gone(_dkLootBandage);
                bool ownBandage = !Gone(_dkOwnBandage), ownMag = !Gone(_dkOwnMag), ownGun = !Gone(_dkOwnGun), silencerGone = Gone(_dkSilencer);
                string s = "结算开着 " + SummaryView.IsOpen + "；挎包没了 " + satchelGone + "，缴获的枪没了 " + gunGone + "，搜到的绷带没了 " + lootBandageGone
                    + "；自己的绷带还在 " + ownBandage + "（" + WhereDk(_dkOwnBandage) + "），自己的弹匣还在 " + ownMag + "（" + WhereDk(_dkOwnMag) + "）"
                    + "；自己的手枪还在 " + ownGun + "（" + WhereDk(_dkOwnGun) + "），跟着货来的消音器没了 " + silencerGone;
                return ((SummaryView.IsOpen && satchelGone && gunGone && lootBandageGone && ownBandage && ownMag && ownGun && silencerGone) ? "对" : "不对") + "：" + s;
            });
            MCheck("dk-back", "返回店铺", () => { SummaryView.DevBack(); return "对：点了返回店铺"; }, 5f);
            MCheck("dk-home", "回店后自己的绷带、弹匣在店里", () =>
            {
                var owned = EmporiumEntry.Instance.GetAllOwnedItems(false, false);
                bool b = !Gone(_dkOwnBandage) && owned.Contains(_dkOwnBandage), m = !Gone(_dkOwnMag) && owned.Contains(_dkOwnMag);
                return (b && m && !RunSession.Active ? "对" : "不对") + "：还在外面 " + RunSession.Active + "；绷带在店里 " + b + "（" + WhereDk(_dkOwnBandage) + "），弹匣在店里 " + m + "（" + WhereDk(_dkOwnMag) + "）";
            });

            MCheck("dk-satchel-mark", "倒下丢了的挎包：回店后\"捡过了\"撤掉，原版又有资格出挎包", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                bool owns = false;
                ProbeLog.Try("问原版有没有挎包", () => owns = ps.IsPlayerOwnThisItem("satchel"));
                string next = GameBridge.EligibleBackpackFind() ?? "不出";
                bool ok = !ps.dumpingGroundSatchelFound && (owns || next == "satchel");
                return (ok ? "对" : "不对") + "：挎包没了 " + Gone(_dkSatchel) + "，\"捡过挎包\"的标记 " + ps.dumpingGroundSatchelFound
                    + "；店里有挎包 " + owns + "，原版现在该出 " + next;
            });

            MCheck("dk-satchel-keep", "回店那一步：口袋里的挎包留着\"捡过了\"，地面上的儿童背包撤掉", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                EmporiumEntry e = EmporiumEntry.Instance;
                ps.dumpingGroundSatchelFound = false;
                ps.dumpingGroundKidsBackpackFound = false;
                GameItem kept = ModHelper.SpawnItem("satchel"), left = ModHelper.SpawnItem("kids_backpack");
                if (kept == null || left == null) { DkDrop(kept); DkDrop(left); return "不对：挎包或儿童背包生成不出来"; }
                e.afterhourPocketSlotInvLeft.TryAcceptAll(kept);
                if (e.afterhourPocketSlotInvLeft.childItem != kept) e.afterhourPocketSlotInvBackpack.TryAcceptAll(kept);
                GameBridge.DevToGround(left, kept);
                bool keptOn = DevSpots.OnBody(kept), leftOnGround = left.parentInventory != null && (object)left.parentInventory == (object)e.afterhourInventory;
                if (!keptOn || !leftOnGround) { DkDrop(kept); DkDrop(left); return "不对：摆不好：挎包在身上 " + keptOn + "，儿童背包在地面 " + leftOnGround; }
                RunSession.DevMarkBackpack(kept);
                RunSession.DevMarkBackpack(left);
                bool marked = ps.dumpingGroundSatchelFound && ps.dumpingGroundKidsBackpackFound;
                RunSession.SettleBackpackMarks();
                bool s = ps.dumpingGroundSatchelFound, k = ps.dumpingGroundKidsBackpackFound;
                DkDrop(kept);
                DkDrop(left);
                return (marked && s && !k ? "对" : "不对") + "：拿出来两只都标上 " + marked + "；回店那一步后，口袋里的挎包标记 " + s + "（该留着），地面上的儿童背包标记 " + k + "（该撤掉）";
            });
            MCheck("dk-cleanup", "收尾：清掉强制的情况，放回原来的背包标记", () =>
            {
                TargetBoard.DevTonight.Clear();
                if (_dkFlagsSaved)
                {
                    PlayerStore.Instance.dumpingGroundSatchelFound = _dkHadSatchel;
                    PlayerStore.Instance.dumpingGroundKidsBackpackFound = _dkHadKids;
                    _dkFlagsSaved = false;
                }
                return "对：已清掉；背包标记放回 挎包 " + _dkHadSatchel + "、儿童背包 " + _dkHadKids;
            });
        }

        private static void DkDrop(GameItem it)
        {
            if (it != null && it.parentInventory != null) ProbeLog.Try("销毁 " + it.identifier, () => it.Destroy());
        }


        private static bool Gone(GameItem it) { return it == null || it.parentInventory == null; }

        private static GameItem ParentOfDk(GameItem it)
        {
            try { return it != null && it.parentInventory != null ? it.parentInventory.GetParentItem() : null; }
            catch (System.Exception) { return null; }
        }

        private static string WhereDk(GameItem it)
        {
            if (it == null) return "已销毁";
            if (it.parentInventory == null) return "不在任何库存里";
            GameItem p = ParentOfDk(it);
            return HomeReturn.PlaceName(it.parentInventory) + (p != null ? "（" + p.identifier + " 里）" : "");
        }
    }
}


namespace NightRun
{












    internal static partial class DevInspect
    {
        private static string _drAskedBefore, _drOffBefore, _drSid;

        private static string _drPlayerBefore, _drStoreBefore;
        private const string DrPlayerMark = "测角色Qz7", DrStoreMark = "测店铺Qz7";
        private static ulong _drOpened;
        private static readonly List<int> _drTrips = new List<int>();

        private static readonly string[] DrHeaderKeys = { "format", "kind", "nightrun_version", "game_version", "difficulty", "save_id", "settings_changed", "other_mods" };
        private static readonly string[] DrDepartKeys = { "day", "difficulty", "location", "alert", "loot_value_pct", "loot_count_pct", "tonight", "challenge", "insured", "insurance_fee", "state", "wounds", "addiction", "skills", "perks", "items", "backpack" };
        private static readonly string[] DrStateKeys = { "hp", "pain", "bleeding", "stamina", "needs", "left", "right", "items", "ammo" };
        private static readonly string[] DrEndKeys = { "trip", "result", "departure", "route", "rooms", "settlement", "brought_back" };
        private static readonly string[] DrSettleKeys = { "rooms_done", "loot_found", "loot_lost", "reputation", "captives", "spent", "wound_points", "state_end" };
        private static readonly string[] DrEconKeys = { "today", "start_type", "perks", "network_bought", "days" };

        private static object DrRead(string path)
        {
            string s = ModHelper.ReadModDataFileText(NightRunMod.Id, path);
            if (string.IsNullOrEmpty(s)) return null;
            try { return MiniJson.Parse(s); } catch (System.FormatException) { return "坏的 JSON"; }
        }


        private static string DrMissing(object o, string[] keys)
        {
            var d = o as Dictionary<string, object>;
            if (d == null) return "（不是对象）";
            var miss = new List<string>();
            foreach (string k in keys) if (!d.ContainsKey(k)) miss.Add(k);
            return string.Join(",", miss.ToArray());
        }

        private static string DrCheckHeader(object doc, string kind)
        {
            string m = DrMissing(doc, DrHeaderKeys);
            if (m != "") return "头缺 " + m;
            if (MiniJson.GetInt(doc, "format", 0) != DataRec.Format) return "format 不是 " + DataRec.Format;
            if (MiniJson.GetStr(doc, "kind", "") != kind) return "kind 不是 " + kind;
            if (MiniJson.GetStr(doc, "save_id", "") != _drSid) return "save_id 不是这个存档的";
            if (string.IsNullOrEmpty(MiniJson.GetStr(doc, "nightrun_version", ""))) return "没有长夜版本";
            return "";
        }

        private static string DrCheckDeparture(object dep)
        {
            string m = DrMissing(dep, DrDepartKeys);
            if (m != "") return "出发快照缺 " + m;
            string ms = DrMissing(MiniJson.Obj(dep, "state"), DrStateKeys);
            if (ms != "") return "出发状态缺 " + ms;
            List<object> items = MiniJson.Arr(dep, "items");
            if (items == null || items.Count == 0) return "出发快照没有物品";
            foreach (object it in items)
            {
                var d = it as Dictionary<string, object>;
                if (d == null || !d.ContainsKey("id") || !d.ContainsKey("where")) return "物品缺 id 或 where";
                if (d.ContainsKey("name")) return "物品记了显示名";
            }
            return "";
        }

        private static int DrCurrentTrip() { return DataRec.Current != null ? DataRec.Current.No : -1; }


        private static bool DrEnterFirst()
        {
            Route r = RunSession.DevRoute;
            if (r == null) return Fail("没有路线");
            PassRests(r);
            foreach (RouteNode n in r.Nodes)
            {
                if (n.Layout == null || n.Kind == RoomKind.Rest || !NetEnterable(r, n)) continue;
                if (RunSession.DevEnterNode(n.Id)) { BattleView.DevSettle(); return Ready(RunSession.Current); }
            }
            return Fail("路线上没有能直接进的房");
        }

        private static bool DrPress(string id)
        {
            PaperUI p = DataAsk.DevPaper;
            if (p == null || !p.IsAlive) return Fail("纸没开");
            CustomUIElement e = p.Get(id);
            if (e == null || e.button == null) return Fail("纸上没有按钮 " + id);
            e.button.onClick.Invoke();
            return true;
        }

        private static void DrWait(string slug, string name, System.Func<bool> stage, float pause)
        {
            _steps.Add(new Step { Slug = slug, Name = name, Shot = false, Pause = pause, Stage = stage });
        }

        private static void DrGoOut(string slug)
        {
            DrWait(slug, "强行出门（DevPanel.ForceTravel），等到了目标板", () =>
            {
                if (RunSession.Active) return Fail("还在夜行地点");
                DevPanel.ForceTravel();
                return true;
            }, 7f);
        }

        private static void DrHome(string slug)
        {
            DrWait(slug, "回店（ModHelper.ReturnFromAfterhour(false)），等数据记录和纸", () =>
            {
                RunSession.DevHomeDirect();
                return true;
            }, 7f);
        }


        private static string DrScanLine(string text, string key)
        {
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.StartsWith("  " + key + ": ", System.StringComparison.Ordinal)) return line.Substring(key.Length + 4).Trim();
            }
            return null;
        }


        private static bool DrScanClean(string t)
        {
            string[] bad = { "UNDECLARED", "DEPRECATED", "VERIFICATION", "HARD FLAGS", "from December 10", "findings (" };
            foreach (string b in bad) if (t.IndexOf(b, System.StringComparison.Ordinal) >= 0) return false;
            return t.IndexOf("manifest covers everything detected", System.StringComparison.Ordinal) >= 0;
        }


        private static bool DrScanOnly(string t, string cap)
        {
            string[] bad = { "UNDECLARED", "DEPRECATED", "HARD FLAGS", "from December 10" };
            foreach (string b in bad) if (t.IndexOf(b, System.StringComparison.Ordinal) >= 0) return false;
            foreach (string raw in t.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.StartsWith("    ", System.StringComparison.Ordinal) && line.IndexOf(" -> ", System.StringComparison.Ordinal) > 0 && !line.StartsWith("    " + cap + ": ", System.StringComparison.Ordinal)) return false;
            }
            return t.IndexOf("manifest covers everything detected", System.StringComparison.Ordinal) >= 0;
        }

        private static void AddDataFileSteps()
        {
            KeepAfterLeave = true;
            _room = "datafile";
            _drTrips.Clear();

            MCheck("dr-setup", "记下 datarec_asked.txt、datarec_off.txt 原来的内容，清空；开发入口：工坊编号当成 4242、小 mod 不在跑、打开工坊页只记编号", () =>
            {
                _drAskedBefore = DataAsk.ReadAsked();
                _drOffBefore = ModHelper.ReadModDataFileText(NightRunMod.Id, DataAsk.OffFile) ?? "";
                _drPlayerBefore = PlayerStore.Instance.playerName;
                _drStoreBefore = PlayerStore.Instance.storeName;
                PlayerStore.Instance.playerName = DrPlayerMark;
                PlayerStore.Instance.storeName = DrStoreMark;
                DataAsk.WriteAsked("");
                ModHelper.WriteModDataFileText(NightRunMod.Id, DataAsk.OffFile, "");
                DataAsk.DevWorkshopId = 4242;
                DataAsk.DevUploadRunning = false;
                _drOpened = 0;
                DataAsk.DevOpenPage = id => _drOpened = id;
                _drSid = DataRec.SaveId();
                string why = DataAsk.WhyNot();
                bool ok = why == null && _drSid.Length == 32 && RunSession.Active;
                return (ok ? "对" : "不对") + "：存档编号 " + _drSid + "，现在该弹（不弹的原因「" + why + "」），在目标板上 " + RunSession.Active;
            });


            DrWait("dr-skip", "目标板'今晚不外出'（和真按钮同一个函数）", () => RunSession.DevSkipTonight() || Fail("目标板没开着"), 1.5f);
            DrWait("dr-skip-confirm", "原版确认框开着就点'离开'", () =>
            {
                if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                return true;
            }, 7f);
            MCheck("dr-skip-home", "今晚不外出回到店里：没出发、没有新的趟、纸没弹、没记弹过", () =>
            {
                bool ok = !RunSession.Active && !DataAsk.IsOpen && DataAsk.ReadAsked() == "" && DataRec.Current == null;
                return (ok ? "对" : "不对") + "：还在夜行 " + RunSession.Active + "，纸开着 " + DataAsk.IsOpen + "，弹过「" + DataAsk.ReadAsked() + "」，内存里的趟 " + (DataRec.Current != null);
            });


            DrGoOut("dr-out1");
            MCheck("dr-go1", "鼠患储藏区出发：start.json 字段齐；进一间房、离开；撤出结算：end.json 是 extracted、有这间房的前后状态", () =>
            {
                if (!RunSession.Active) return "不对：没到夜行地点";
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                int no = DrCurrentTrip();
                _drTrips.Add(no);
                object start = DrRead(DataRec.StartPath(_drSid, no));
                var bad = new List<string>();
                string h = DrCheckHeader(start, "start");
                if (h != "") bad.Add("start " + h);
                string dep = DrCheckDeparture(MiniJson.Obj(start, "departure"));
                if (dep != "") bad.Add("start " + dep);
                if (!DrEnterFirst()) return "不对：" + _why;
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                RunSession.DevCloseCapture();
                if (RunSession.Current != null) return "不对：离开房间后还在房间里";
                RunSession.DevFinish();
                object end = DrRead(DataRec.EndPath(_drSid, no));
                h = DrCheckHeader(end, "end");
                if (h != "") bad.Add("end " + h);
                string me = DrMissing(end, DrEndKeys);
                if (me != "") bad.Add("end 缺 " + me);
                if (MiniJson.GetStr(end, "result", "") != "extracted") bad.Add("result「" + MiniJson.GetStr(end, "result", "") + "」");
                string ms = DrMissing(MiniJson.Obj(end, "settlement"), DrSettleKeys);
                if (ms != "") bad.Add("结算缺 " + ms);
                List<object> rooms = MiniJson.Arr(end, "rooms");
                if (rooms == null || rooms.Count != 1) bad.Add("rooms " + (rooms != null ? rooms.Count : -1) + " 间（预期 1）");
                else if (DrMissing(rooms[0], new[] { "node", "kind", "before", "after", "outcome", "stats" }) != "") bad.Add("房间缺 " + DrMissing(rooms[0], new[] { "node", "kind", "before", "after", "outcome", "stats" }));
                List<object> items = MiniJson.Arr(MiniJson.Obj(start, "departure"), "items");
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（第 " + no + " 趟，出发带 " + (items != null ? items.Count : 0) + " 件，地点 "
                    + MiniJson.GetStr(MiniJson.Obj(start, "departure"), "location", "") + "，房间结果 " + (rooms != null && rooms.Count > 0 ? MiniJson.GetStr(rooms[0], "outcome", "") : "-") + "）";
            });
            DrHome("dr-home1");
            _steps.Add(new Step
            {
                Slug = "dr-ask", Name = "撤出回店后弹出的数据收集的纸",
                Look = "屏幕中间原版线圈本，右上角原版放大、关闭键；标题'夜行数据收集'，下面九段正文（三条'·'开头），底下两个带细框的字按钮'打开Steam创意工坊''关闭'；字不出纸、不压左边线圈",
                Stage = () => DataAsk.IsOpen || Fail("纸没开（不弹的原因「" + DataAsk.WhyNot() + "」）"),
                Check = () =>
                {
                    PaperUI p = DataAsk.DevPaper;
                    var bad = new List<string>();
                    string asked = DataAsk.ReadAsked();
                    if (!asked.StartsWith("shown")) bad.Add("没记下弹过（「" + asked + "」）");
                    CustomUIElement body = p != null ? p.Get("body") : null;
                    float need = -1, have = -1;
                    if (body == null || body.Rect == null) bad.Add("没有正文那一栏");
                    else
                    {
                        Canvas.ForceUpdateCanvases();
                        LayoutRebuilder.ForceRebuildLayoutImmediate(body.Rect);
                        need = LayoutUtility.GetPreferredHeight(body.Rect);
                        have = body.Rect.rect.height;
                        if (need > have + 0.5f) bad.Add("正文要 " + need + " 高，纸上只有 " + have);
                    }
                    if (DataAsk.Lines().Count != 9) bad.Add("正文 " + DataAsk.Lines().Count + " 段（预期 9）");
                    object end = DrRead(DataRec.EndPath(_drSid, _drTrips[0]));
                    if (MiniJson.Obj(end, "brought_back") == null) bad.Add("回店后 end.json 没补上带回的物品");
                    return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（正文要 " + need + "，有 " + have + "；弹过「" + asked + "」；带回 "
                        + MiniJson.GetInt(MiniJson.Obj(end, "brought_back"), "value", -1) + "）";
                }
            });
            MCheck("dr-ask-close", "按纸上的'关闭'：关上，记下选了关闭；再走一次回店那条路（DataAsk.AfterTrip）不弹的原因是 asked", () =>
            {
                if (!DrPress("btn_close")) return "不对：" + _why;
                string asked = DataAsk.ReadAsked();
                string why = DataAsk.WhyNot();
                bool ok = !DataAsk.IsOpen && asked.EndsWith("close") && why == "asked";
                return (ok ? "对" : "不对") + "：开着 " + DataAsk.IsOpen + "，记的「" + asked + "」，不弹的原因「" + why + "」";
            }, 0.5f);


            DrGoOut("dr-out2");
            MCheck("dr-go2", "再出发，进一间房倒下（RunSession.DevDown，和真倒下同一条路）：end.json 是 downed", () =>
            {
                if (!RunSession.Active) return "不对：没到夜行地点";
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                int no = DrCurrentTrip();
                _drTrips.Add(no);
                if (!DrEnterFirst()) return "不对：" + _why;
                RunSession.DevDown();
                BattleView.DevSettle();
                object end = DrRead(DataRec.EndPath(_drSid, no));
                string res = MiniJson.GetStr(end, "result", "");
                bool ok = res == "downed" && DrMissing(end, DrEndKeys) == "" && no == _drTrips[0] + 1;
                return (ok ? "对" : "不对") + "：第 " + no + " 趟（上一趟 " + _drTrips[0] + "），result「" + res + "」，缺 " + DrMissing(end, DrEndKeys) + "，这一趟还在进行 " + RunSession.Active;
            });
            DrHome("dr-home2");
            MCheck("dr-noask2", "倒下回店：弹过了，不再弹；end.json 补了带回的物品", () =>
            {
                object end = DrRead(DataRec.EndPath(_drSid, _drTrips[1]));
                bool ok = !DataAsk.IsOpen && MiniJson.Obj(end, "brought_back") != null && !RunSession.Active;
                return (ok ? "对" : "不对") + "：纸开着 " + DataAsk.IsOpen + "，带回 " + (MiniJson.Obj(end, "brought_back") != null ? "补了" : "没补") + "，还在夜行 " + RunSession.Active;
            });


            DrWait("dr-ws", "清掉'弹过'，走回店后那条路（DataAsk.AfterTrip），等它弹", () =>
            {
                DataAsk.WriteAsked("");
                DataAsk.AfterTrip("无人测试：工坊按钮");
                return true;
            }, 3f);
            MCheck("dr-ws-press", "按'打开Steam创意工坊'：调开工坊页（编号 4242）、纸关上、记下选了工坊", () =>
            {
                bool wasOpen = DataAsk.IsOpen;
                if (!DrPress("btn_workshop")) return "不对：" + _why;
                string asked = DataAsk.ReadAsked();
                bool ok = wasOpen && _drOpened == 4242 && !DataAsk.IsOpen && asked.EndsWith("workshop") && DataAsk.WhyNot() == "asked";
                return (ok ? "对" : "不对") + "：按之前开着 " + wasOpen + "，打开的编号 " + _drOpened + "，按之后开着 " + DataAsk.IsOpen + "，记的「" + asked + "」";
            }, 0.5f);
            DrWait("dr-ws-again", "工坊之后再走一次回店那条路", () => { DataAsk.AfterTrip("无人测试：工坊之后"); return true; }, 3f);
            MCheck("dr-ws-noask", "选过工坊：不再弹", () => (!DataAsk.IsOpen ? "对" : "不对") + "：开着 " + DataAsk.IsOpen + "，原因「" + DataAsk.WhyNot() + "」");


            DrWait("dr-up", "清掉'弹过'，当成小 mod 在跑（开发入口代替 IsModRunning），走回店那条路", () =>
            {
                DataAsk.WriteAsked("");
                DataAsk.DevUploadRunning = true;
                DataAsk.AfterTrip("无人测试：小 mod 在跑");
                return true;
            }, 3f);
            MCheck("dr-up-check", "小 mod 在跑：不弹，原因 upload_running，也没记弹过", () =>
            {
                string why = DataAsk.WhyNot();
                bool ok = !DataAsk.IsOpen && why == "upload_running" && DataAsk.ReadAsked() == "";
                DataAsk.DevUploadRunning = false;
                return (ok ? "对" : "不对") + "：开着 " + DataAsk.IsOpen + "，原因「" + why + "」，弹过「" + DataAsk.ReadAsked() + "」";
            });
            DrWait("dr-off", "写测试机开关 datarec_off.txt，走回店那条路", () =>
            {
                ModHelper.WriteModDataFileText(NightRunMod.Id, DataAsk.OffFile, "测试");
                DataAsk.AfterTrip("无人测试：测试机");
                return true;
            }, 3f);
            MCheck("dr-off-check", "测试机：不弹，原因 test_machine；清空开关、编号改回 0：原因 no_workshop_id", () =>
            {
                string why = DataAsk.WhyNot();
                bool open = DataAsk.IsOpen;
                ModHelper.WriteModDataFileText(NightRunMod.Id, DataAsk.OffFile, "");
                DataAsk.DevWorkshopId = 0;
                string why0 = DataAsk.WhyNot();
                DataAsk.DevWorkshopId = 4242;
                bool ok = !open && why == "test_machine" && why0 == "no_workshop_id" && DataAsk.WhyNot() == null;
                return (ok ? "对" : "不对") + "：开着 " + open + "，原因「" + why + "」；编号 0 时原因「" + why0 + "」；都放开后原因「" + DataAsk.WhyNot() + "」（预期空）";
            });


            DrGoOut("dr-out3");
            MCheck("dr-int", "出发（写 start.json），当作退出游戏（忘掉内存里这一趟），走读档后那条路（DataRec.OnLoaded）：补写 end.json，result interrupted、出发快照照抄", () =>
            {
                if (!RunSession.Active) return "不对：没到夜行地点";
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                int no = DrCurrentTrip();
                _drTrips.Add(no);
                bool endBefore = ModHelper.ModDataFileExists(NightRunMod.Id, DataRec.EndPath(_drSid, no));
                DataRec.DevForgetMemory();
                DataRec.OnLoaded();
                object end = DrRead(DataRec.EndPath(_drSid, no));
                string res = MiniJson.GetStr(end, "result", "");
                string dep = DrCheckDeparture(MiniJson.Obj(end, "departure"));
                bool ok = !endBefore && res == "interrupted" && dep == "" && DrCheckHeader(end, "end") == "";
                return (ok ? "对" : "不对") + "：第 " + no + " 趟，之前有 end " + endBefore + "，result「" + res + "」，出发快照 " + (dep == "" ? "齐" : dep) + "，头 " + DrCheckHeader(end, "end");
            });
            DrHome("dr-home3");


            MCheck("dr-econ", "写 econ.json（每天醒来、读档后那个函数）：字段齐、逐日有净资产和现金", () =>
            {
                DataRec.WriteEcon("无人测试");
                object econ = DrRead(DataRec.EconPath(_drSid));
                var bad = new List<string>();
                string h = DrCheckHeader(econ, "econ");
                if (h != "") bad.Add(h);
                string m = DrMissing(econ, DrEconKeys);
                if (m != "") bad.Add("缺 " + m);
                List<object> days = MiniJson.Arr(econ, "days");
                if (days == null || days.Count == 0) bad.Add("没有逐日");
                else if (DrMissing(days[days.Count - 1], new[] { "day", "net_worth", "cash", "went_out" }) != "") bad.Add("逐日缺 " + DrMissing(days[days.Count - 1], new[] { "day", "net_worth", "cash", "went_out" }));
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（" + (days != null ? days.Count : 0) + " 天，开局 " + MiniJson.GetStr(econ, "start_type", "") + "，最后一天 "
                    + (days != null && days.Count > 0 ? MiniJson.GetInt(days[days.Count - 1], "day", -1) + " 净资产 " + MiniJson.GetInt(days[days.Count - 1], "net_worth", -1) : "-") + "）";
            });
            MCheck("dr-privacy", "这几趟的 start、end 和 econ 里搜角色名、店名、Steam 64 位 id 样子的数、本机路径：都搜不到", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                string player = ps.playerName ?? "", store = ps.storeName ?? "";
                if (player != DrPlayerMark || store != DrStoreMark) return "不对：角色名、店名不是开头填的字样（「" + player + "」「" + store + "」），搜了也不算数";
                var texts = new List<string>();
                foreach (int no in _drTrips)
                {
                    texts.Add(ModHelper.ReadModDataFileText(NightRunMod.Id, DataRec.StartPath(_drSid, no)) ?? "");
                    texts.Add(ModHelper.ReadModDataFileText(NightRunMod.Id, DataRec.EndPath(_drSid, no)) ?? "");
                }
                texts.Add(ModHelper.ReadModDataFileText(NightRunMod.Id, DataRec.EconPath(_drSid)) ?? "");
                var hit = new List<string>();
                int chars = 0;
                foreach (string t in texts)
                {
                    chars += t.Length;
                    if (t.Length == 0) hit.Add("有一份是空的");
                    if (player.Trim().Length >= 2 && t.Contains(player.Trim())) hit.Add("角色名");
                    if (store.Trim().Length >= 2 && t.Contains(store.Trim())) hit.Add("店名");
                    if (Regex.IsMatch(t, "7656119\\d{10}")) hit.Add("Steam id 样子的数");
                    if (t.Contains(":\\\\") || t.Contains("Users")) hit.Add("路径");
                }
                return (hit.Count == 0 ? "对" : "不对：搜到 " + string.Join("、", hit.ToArray())) + "（" + texts.Count + " 份共 " + chars + " 字；角色名「" + player + "」，店名「" + store + "」）";
            });
            MCheck("dr-trim", "只留最近几趟：假存档文件夹里写 5 趟 start，DataRec.Trim 留 2 趟，剩 4、5；删干净", () =>
            {
                const string sid = "devtest_trim";
                for (int i = 1; i <= 5; i++) ModHelper.WriteModDataFileText(NightRunMod.Id, DataRec.StartPath(sid, i), "{}");
                ModHelper.WriteModDataFileText(NightRunMod.Id, DataRec.EndPath(sid, 1), "{}");
                int gone = DataRec.Trim(sid, 2);
                var left = new List<int>(DataRec.TripFiles(sid).Keys);
                bool ok = gone == 3 && left.Count == 2 && left[0] == 4 && left[1] == 5 && !ModHelper.ModDataFileExists(NightRunMod.Id, DataRec.EndPath(sid, 1));
                foreach (int n in left) ModHelper.DeleteModDataFile(NightRunMod.Id, DataRec.StartPath(sid, n));
                return (ok ? "对" : "不对") + "：删了 " + gone + " 趟，剩 " + string.Join(",", left.ConvertAll(x => x.ToString()).ToArray()) + "；清理后剩 " + DataRec.TripFiles(sid).Count;
            });

            MCheck("dr-scan-main", "原版模组扫描 nightrun（正在跑的开发版）：declared、detected 都是 none，覆盖齐全，没有硬性标记（开发版多的控制台代码可能带开发用的待定项，原文照记，发布版在下一步严格查）", () =>
            {
                string t = ModSecurityDebug.Scan("nightrun") ?? "";
                bool ok = DrScanLine(t, "detected") == "none" && DrScanLine(t, "declared") == "none" && t.IndexOf("UNDECLARED", System.StringComparison.Ordinal) < 0
                    && t.IndexOf("HARD FLAGS", System.StringComparison.Ordinal) < 0 && t.IndexOf("manifest covers everything detected", System.StringComparison.Ordinal) >= 0 && t.IndexOf("ERROR:", System.StringComparison.Ordinal) < 0;
                return (ok ? "对" : "不对") + "：扫描原文 " + t.Replace("\r", "").Replace("\n", " | ");
            });
            MCheck("dr-scan-release", "原版模组扫描长夜本体发布版的文件夹（玩家装的那份）：declared、detected 都是 none，没有 UNDECLARED、硬性标记、待定项", () =>
            {
                string dir = System.IO.Path.Combine(Application.persistentDataPath, "ModData/nightrun/upload_scan/NightRunRelease").Replace('\\', '/');
                string t = ModSecurityDebug.Scan(dir) ?? "";
                bool ok = DrScanLine(t, "declared") == "none" && DrScanLine(t, "detected") == "none" && DrScanClean(t) && t.IndexOf("ERROR:", System.StringComparison.Ordinal) < 0 && t.IndexOf("Cannot scan", System.StringComparison.Ordinal) < 0;
                return (ok ? "对" : "不对") + "：文件夹 " + dir + "；扫描原文 " + t.Replace("\r", "").Replace("\n", " | ");
            });
            MCheck("dr-scan-upload", "原版模组扫描上传小 mod 的文件夹（未启用、不在 Mods 里）：detected 只有 network，没有 UNDECLARED、硬性标记、待定项", () =>
            {
                string dir = System.IO.Path.Combine(Application.persistentDataPath, "ModData/nightrun/upload_scan/NightRunUpload").Replace('\\', '/');
                string t = ModSecurityDebug.Scan(dir) ?? "";
                bool ok = DrScanLine(t, "declared") == "network" && DrScanLine(t, "detected") == "network" && DrScanOnly(t, "network") && t.IndexOf("ERROR:", System.StringComparison.Ordinal) < 0 && t.IndexOf("Cannot scan", System.StringComparison.Ordinal) < 0;
                return (ok ? "对" : "不对") + "：文件夹 " + dir + "；扫描原文 " + t.Replace("\r", "").Replace("\n", " | ");
            });
            MCheck("dr-restore", "datarec_asked.txt、datarec_off.txt 写回原来的内容，开发入口清掉", () =>
            {
                DataAsk.Close();
                DataAsk.WriteAsked(_drAskedBefore ?? "");
                ModHelper.WriteModDataFileText(NightRunMod.Id, DataAsk.OffFile, _drOffBefore ?? "");
                DataAsk.DevWorkshopId = null;
                DataAsk.DevUploadRunning = null;
                DataAsk.DevOpenPage = null;
                PlayerStore.Instance.playerName = _drPlayerBefore;
                PlayerStore.Instance.storeName = _drStoreBefore;
                return "对：弹过写回「" + DataAsk.ReadAsked() + "」，测试开关写回「" + (_drOffBefore ?? "").Trim() + "」；这一组的趟 " + string.Join(",", _drTrips.ConvertAll(x => x.ToString()).ToArray()) + "，存档编号 " + _drSid;
            });
        }
    }
}


namespace NightRun
{










    internal static partial class DevInspect
    {
        private static readonly List<int> _drrTrips = new List<int>();
        private static string _drrSid;
        private static bool _drrSkipBefore;
        private static int _drrLootBefore = -1;
        private static int _drrRoomA = -1;
        private static GameItem _drrLight, _drrBaton, _drrCell;
        private static Container _drrBox;

        private static Battle DrrCur() { Battle b = RunSession.Current; if (b == null) _why = "不在房间里"; return b; }

        private static bool DrrDo(BattleAction a, out string why)
        {
            Battle b = RunSession.Current;
            why = "";
            if (b == null || b.IsOver) { why = "不在房间里"; return false; }
            if (!b.CanApply(a, out why)) { why = a.Type + " 做不了：" + why; return false; }
            bool ok = BattleView.DevDo(a);
            BattleView.DevSettle();
            if (!ok) why = a.Type + " 没做成";
            return ok;
        }


        private static bool DrrEnter(bool boxes, int avoid)
        {
            Route r = RunSession.DevRoute;
            if (r == null) return Fail("没有路线");
            RouteNode pick = null;
            PassRests(r);
            for (int pass = 0; pass < 3 && pick == null; pass++)
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.Layout == null || n.Kind == RoomKind.Rest || !NetEnterable(r, n)) continue;
                    if (pass == 0 && (n.Id == avoid || (boxes && BoxLoot.Marks(n.Layout).Count == 0))) continue;
                    if (pass == 1 && n.Id == avoid) continue;
                    pick = n;
                    break;
                }
            if (pick == null) return Fail("路线上没有能直接进的房");
            if (!RunSession.DevEnterNode(pick.Id)) return Fail("进不了 #" + pick.Id);
            _drrRoomA = pick.Id;
            BattleView.DevSettle();
            return Ready(RunSession.Current);
        }


        private static Unit DrrShootSpot(Battle b, int hand)
        {
            Pos was = b.Player.Pos;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                string w;
                if (b.CanApply(BattleAction.Shoot(hand, u.Id), out w)) return u;
                for (int dist = 2; dist <= 4; dist++)
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        Pos stand = b.Grid.At(i);
                        if (b.Grid.Distance(stand, u.Pos) != dist || !Free(b, stand)) continue;
                        b.Player.Pos = stand;
                        if (b.CanApply(BattleAction.Shoot(hand, u.Id), out w)) { BattleView.DevRedraw(); return u; }
                    }
            }
            b.Player.Pos = was;
            return null;
        }

        private static void DrrRoomAFull(string t)
        {
            MCheck(t + "-hands", "右手拿 .22 手枪、左手拿铅管（装备窗口格子 → 战斗里的 Equip）", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                string w1 = "", w2 = "";
                bool gun = RunSession.DevHoldGun(false, out w1);
                bool pipe = RunSession.DevHoldMelee("pipe_weapon", 0, out w2);
                HeldItem r = b.Player.Hands[1], l = b.Player.Hands[0];
                bool ok = gun && pipe && r != null && r.Weapon != null && r.Weapon.IsGun && l != null && l.Weapon != null && !l.Weapon.IsGun;
                return (ok ? "对" : "不对") + "：右手 " + (r != null && r.Weapon != null ? r.Weapon.Id : "空") + "（" + w1 + "），左手 " + (l != null && l.Weapon != null ? l.Weapon.Id : "空") + "（" + w2 + "）";
            });
            MCheck(t + "-move", "移动一格、撤销、再移动一格", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                Pos start = b.Player.Pos, dest = start;
                string w = "";
                bool found = false;
                foreach (Pos st in b.Grid.Steps)
                {
                    Pos p = start + st;
                    if (b.CanApply(BattleAction.Move(p), out w)) { dest = p; found = true; break; }
                }
                if (!found) return "不对：四周没有能走的一格（" + w + "）";
                bool m1 = DrrDo(BattleAction.Move(dest), out w);
                bool undo = m1 && b.CanUndoMove;
                if (undo) { BattleView.DevUndo(); BattleView.DevSettle(); }
                bool back = b.Player.Pos == start;
                bool m2 = DrrDo(BattleAction.Move(dest), out w);
                bool ok = m1 && undo && back && m2 && b.Player.Pos == dest;
                return (ok ? "对" : "不对") + "：" + start + " → " + dest + "，走 " + m1 + "，撤销 " + undo + "（回到原地 " + back + "），再走 " + m2 + "，现在 " + b.Player.Pos + (w != "" ? "（" + w + "）" : "");
            });
            if (t == "drr1a") DrrEnemyTurns(t + "-turn", 4);
            DrrReloadStep(t + "-reload0", "右手换弹（出发时弹匣是空的）");
            MCheck(t + "-shoot", "右手开一枪（站到打得到的地方）", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                Unit u = DrrShootSpot(b, 1);
                if (u == null) return "不对：两到四格内找不到打得到的人";
                int loaded = b.Player.Hands[1].Loaded;
                string w;
                bool ok = DrrDo(BattleAction.Shoot(1, u.Id), out w) && b.Player.Hands[1] != null && b.Player.Hands[1].Loaded < loaded;
                return (ok ? "对" : "不对") + "：打 " + Nm(u) + "，弹匣 " + loaded + " → " + (b.Player.Hands[1] != null ? b.Player.Hands[1].Loaded : -1) + (w != "" ? "（" + w + "）" : "");
            });
            DrrReloadStep(t + "-reload", "开过枪再换弹");
            DrrMeleeStep(t + "-melee");
            MCheck(t + "-box", "站到箱子旁边搜索；拿一件（拾取）、放回、全拿走、关上（箱子搬空）", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                _drrBox = null;
                Pos stand = default(Pos);
                foreach (Container c in b.Containers)
                    if (!c.Searched && !c.Emptied && Beside(b, c.Pos, out stand)) { _drrBox = c; break; }
                if (_drrBox == null) return "不对：没有旁边能站、没搜过的箱子（共 " + b.Containers.Count + " 个）";

                List<BoxItem> left = RunSession.DevBoxLeft(_drrBox.Id);
                left.Clear();
                foreach (string id in new[] { "bandage_item", "small_pistol_ammo", "li_eat_snackbar" }) left.Add(new BoxItem { Id = id, Units = 1 });
                Teleport(b, stand);
                string w;
                if (!DrrDo(BattleAction.Search(_drrBox.Id), out w)) return "不对：" + w;
                if (!LootWindow.IsOpen) return "不对：搜了没开箱子窗口";
                string where, gone;
                for (int k = 0; k < 3; k++) GameBridge.DevMakeRoom(out gone, true);
                GameItem took = LootWindow.DevDragFirstOut(out where);
                int afterTake = LootWindow.DevShown;
                GameItem back = took != null ? LootWindow.DevReturnLast() : null;
                int afterBack = LootWindow.DevShown;
                int all = LootWindow.DevTakeAll();
                LootWindow.Close();
                BattleView.DevSettle();
                bool ok = took != null && back == took && afterBack == afterTake + 1 && all == 3 && _drrBox.Emptied;
                return (ok ? "对" : "不对") + "：箱子 #" + _drrBox.Id + "，拾取 " + (took != null ? took.identifier + "（到" + where + "）" : "没拿到") + "，放回 " + (back != null) + "（格子里 " + afterTake + " → " + afterBack + "），全拿走 " + all + " 件，搬空 " + _drrBox.Emptied;
            });
            MCheck(t + "-util", "手电筒从辅助格 1 拿到地面（战斗中辅助格只出不进）", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                bool had = b.Player.UtilityLight;
                GameItem it = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                if (it == null) return "不对：辅助格 1 是空的（路线图上没放进去）";
                GameBridge.DevToGround(it);
                BattleView.DevRedraw();
                bool ok = had && !b.Player.UtilityLight && GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == null;
                return (ok ? "对" : "不对") + "：辅助格 1 原来 " + it.identifier + "，手电 " + had + " → " + b.Player.UtilityLight;
            });
            MCheck(t + "-cell", "右手换眩晕警棍（Equip），插一块能量电池（扣换弹的行动点，CellIn）", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                string why, gone0;


                for (int k = 0; k < 6; k++) if (!GameBridge.DevMakeRoom(out gone0, true)) break;
                bool held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                for (int k = 0; k < 20 && !held && (why.StartsWith("地面放不下") || why.Contains("拿不出来")); k++)
                {
                    string gone;
                    if (!GameBridge.DevMakeRoom(out gone, true)) break;
                    held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                }
                if (!held) return "不对：警棍拿不到右手：" + why;
                _drrBaton = GearWindow.ItemIn(1);
                GameItem had = GameBridge.CellIn(_drrBaton);
                if (had != null) { GameBridge.DevToGround(had); BattleView.DevRedraw(); }
                _drrCell = WSpawn("energy_credit");
                if (_drrCell == null) return "不对：电池放不到地面上";
                b.Player.AP = b.Cfg.ActionPoints;
                GraphUtils.TryAcceptAll(_drrBaton, _drrCell, -1);
                BattleView.DevRedraw();
                BattleView.DevSettle();
                HeldItem h = b.Player.Hands[1];
                int want = b.Cfg.ActionPoints - b.Cfg.ShockCellSwapCost;
                bool ok = GameBridge.CellIn(_drrBaton) == _drrCell && b.Player.AP == want && h != null && h.Loaded > 0;
                return (ok ? "对" : "不对") + "：槽里 " + (GameBridge.CellIn(_drrBaton) != null ? GameBridge.CellIn(_drrBaton).identifier : "空") + "，行动点 " + b.Player.AP + "（应为 " + want + "），弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?");
            }, 0.3f);
            DrrLeaveStep(t + "-leave", true);
        }

        private static int _drrEv0;





        private static void DrrEnemyTurns(string slug, int n)
        {
            for (int i = 1; i <= n; i++)
            {
                int no = i;
                _steps.Add(new Step
                {
                    Slug = slug + no, Name = "结束回合（第 " + no + "/" + n + " 次），等敌人回合播完", Shot = false, Pause = 4f,
                    Stage = () =>
                    {
                        Battle b = DrrCur();
                        if (b == null || !Ready(b)) return false;
                        if (no == 1) foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Hostile;
                        BattleView.DevReset();
                        _drrEv0 = b.Events.Count;
                        string w;
                        if (!b.CanApply(BattleAction.EndTurn(), out w)) return Fail("结束不了回合：" + w);
                        return BattleView.DevDo(BattleAction.EndTurn()) || Fail("结束回合没做成");
                    }
                });
                MCheck(slug + no + "-check", "第 " + no + " 次结束回合：播完了，敌人这一回合做了什么", () =>
                {
                    Battle b = RunSession.Current;
                    bool playing = BattleView.Playing;
                    if (b == null) return "不对：不在房间里了";
                    var kinds = new SortedDictionary<string, int>();
                    int pid = b.Player.Id, enemyActs = 0;
                    for (int e = System.Math.Min(_drrEv0, b.Events.Count); e < b.Events.Count; e++)
                    {
                        BattleEvent ev = b.Events[e];
                        string k = ev.Type.ToString() + (ev.UnitId == pid ? "(你)" : "");
                        int c;
                        kinds.TryGetValue(k, out c);
                        kinds[k] = c + 1;
                        if (ev.UnitId != pid && (ev.Type == EventType.Moved || ev.Type == EventType.MeleeHit || ev.Type == EventType.MeleeMiss
                            || ev.Type == EventType.ShotHit || ev.Type == EventType.ShotMiss || ev.Type == EventType.EnemyHit || ev.Type == EventType.EnemyMiss
                            || ev.Type == EventType.Emerged)) enemyActs++;
                    }
                    var sb = new StringBuilder();
                    foreach (KeyValuePair<string, int> kv in kinds) sb.Append(sb.Length > 0 ? "，" : "").Append(kv.Key).Append(' ').Append(kv.Value);
                    int alive = 0;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) alive++;
                    bool ok = !playing && !b.IsOver;
                    if (playing) BattleView.DevSettle();
                    return (ok ? "对" : "不对") + "：播完了 " + !playing + "，房间结束了 " + b.IsOver + "；回合 " + b.Round + "，还站着的敌人 " + alive + "，你的生命 " + b.Player.Hp + "/" + b.Player.MaxHp
                        + "；敌人动作 " + enemyActs + " 件；这一回合的事件：" + (sb.Length > 0 ? sb.ToString() : "无");
                });
            }
        }

        private static void DrrReloadStep(string slug, string name)
        {
            MCheck(slug, name, () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                HeldItem h = b.Player.Hands[1];
                int before = h != null ? h.Loaded : -1;
                string w;
                bool ok = DrrDo(BattleAction.Reload(1), out w) && b.Player.Hands[1].Loaded > before;
                return (ok ? "对" : "不对") + "：弹匣 " + before + " → " + (b.Player.Hands[1] != null ? b.Player.Hands[1].Loaded : -1) + (w != "" ? "（" + w + "）" : "");
            });
        }

        private static void DrrMeleeStep(string slug)
        {
            MCheck(slug, "挨着一个人，左手近战", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                string w = "";

                for (int t = 0; t < 2 && !b.Units.Any(u => !u.IsAlly && !u.Down); t++)
                    if (!DrrDo(BattleAction.EndTurn(), out w) || !Ready(b)) return "不对：房里没人可打，结束回合没做成（" + w + _why + "）";
                foreach (Unit u in b.Units)
                {
                    if (u.IsAlly || u.Down) continue;
                    Pos stand;
                    if (!b.Grid.Adjacent(b.Player.Pos, u.Pos))
                    {
                        if (!Beside(b, u.Pos, out stand)) continue;
                        Teleport(b, stand);
                    }
                    if (!b.CanApply(BattleAction.Melee(0, u.Id), out w)) continue;
                    int swings = b.Stats.MeleeSwings;
                    bool ok = DrrDo(BattleAction.Melee(0, u.Id), out w) && b.Stats.MeleeSwings > swings;
                    return (ok ? "对" : "不对") + "：打 " + Nm(u) + "，挥了 " + swings + " → " + b.Stats.MeleeSwings + (w != "" ? "（" + w + "）" : "");
                }
                return "不对：没有挨得着、打得了的人（" + w + "）";
            });
        }





        private static void DrrLeaveStep(string slug, bool clear = false)
        {
            MCheck(slug, (clear ? "放倒剩下的人（清场），" : "") + "回到入口，从入口离开（Leave），关掉缴获窗口", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                string cleared = "";
                if (clear) cleared = DevCmds.DownAll(false) + "；";
                if (b.Player.Pos != b.Entry) Teleport(b, b.Entry);
                string w;
                bool ok = DrrDo(BattleAction.Leave(), out w);
                RunSession.DevCloseCapture();
                ok = ok && RunSession.Current == null;
                return (ok ? "对" : "不对") + "：" + cleared + "离开 " + (w == "" ? "成了" : w) + "，还在房间里 " + (RunSession.Current != null);
            });
        }

        private static void DrrTrip(int k, bool down)
        {
            string t = "drr" + k;
            if (k > 1) DrGoOut(t + "-out");
            MCheck(t + "-go", "鼠患储藏区出发；路线图上手电筒放进辅助格 1；进一间有箱子的房", () =>
            {
                if (!RunSession.Active) return "不对：没到夜行地点";
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                int no = DrCurrentTrip();
                _drrTrips.Add(no);
                _drrLight = null;
                foreach (GameItem it in GameBridge.DevGroundItems()) if (it.identifier == Abilities.FlashlightId) { _drrLight = it; break; }
                if (_drrLight == null)
                {
                    _drrLight = ModHelper.SpawnItem(Abilities.FlashlightId);
                    if (_drrLight != null) GameBridge.DevToGround(_drrLight);
                }
                string why = "";
                bool put = _drrLight != null && GearWindow.DevPut(GearWindow.FirstUtilitySlot, _drrLight, out why);
                if (!DrrEnter(true, -1)) return "不对：" + _why;
                Battle b = RunSession.Current;
                bool ok = put && b.Player.UtilityLight && RunSession.Rec != null;
                return (ok ? "对" : "不对") + "：第 " + no + " 趟，进了 #" + _drrRoomA + "（箱子 " + b.Containers.Count + " 个），手电筒进辅助格 " + put + (why != "" ? "（" + why + "）" : "") + "，房里有手电 " + b.Player.UtilityLight + "，逐步记录器在记 " + (RunSession.Rec != null);
            });
            DrrRoomAFull(t + "a");
            MCheck(t + "-enter2", "进第二间房（不是刚才那间）", () =>
            {
                int first = _drrRoomA;
                if (!DrrEnter(false, first)) return "不对：" + _why;
                bool ok = RunSession.Rec != null && first != _drrRoomA;
                return (ok ? "对" : "不对") + "：第一间 #" + first + "，第二间 #" + _drrRoomA + (first == _drrRoomA ? "（只有这一间进得去，再进一次）" : "") + "，逐步记录器在记 " + ok;
            });
            MCheck(t + "b-move", "第二间：移动一格", () =>
            {
                Battle b = DrrCur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                string w = "";
                foreach (Pos st in b.Grid.Steps)
                {
                    Pos p = b.Player.Pos + st;
                    if (!b.CanApply(BattleAction.Move(p), out w)) continue;
                    bool ok = DrrDo(BattleAction.Move(p), out w) && b.Player.Pos == p;
                    return (ok ? "对" : "不对") + "：走到 " + p + (w != "" ? "（" + w + "）" : "");
                }
                return "不对：四周没有能走的一格（" + w + "）";
            });
            if (down) DrrEnemyTurns(t + "b-turn", 3);
            DrrMeleeStep(t + "b-melee");
            if (!down)
            {
                DrrLeaveStep(t + "b-leave");
                MCheck(t + "-finish", "路线图上撤出结算", () =>
                {
                    RunSession.DevFinish();
                    object end = DrRead(DataRec.EndPath(_drrSid, _drrTrips[k - 1]));
                    string res = MiniJson.GetStr(end, "result", "");
                    return (res == "extracted" ? "对" : "不对") + "：result「" + res + "」";
                });
            }
            else
                MCheck(t + "b-down", "第二间：倒下（RunSession.DevDown，和真倒下同一条路）", () =>
                {
                    Battle b = DrrCur();
                    if (b == null) return "不对：" + _why;
                    RunSession.DevDown();
                    BattleView.DevSettle();
                    object end = DrRead(DataRec.EndPath(_drrSid, _drrTrips[k - 1]));
                    string res = MiniJson.GetStr(end, "result", "");
                    return (res == "downed" ? "对" : "不对") + "：result「" + res + "」，这一趟还在进行 " + (DataRec.Current != null && !DataRec.Current.Ended);
                });
            DrHome(t + "-home");
            MCheck(t + "-check", "读 end.json：两间房都有逐步记录、没有 replay_error；数每样动作几步；游戏里用规则层重放每间房，逐步一致", () => DrrCheckEnd(k));
        }


        private static string DrrCheckEnd(int k)
        {
            int no = _drrTrips[k - 1];
            string path = DataRec.EndPath(_drrSid, no);
            string text = ModHelper.ReadModDataFileText(NightRunMod.Id, path);
            if (string.IsNullOrEmpty(text)) return "不对：没有 " + path;
            Dictionary<string, object> doc;
            try { doc = RecJson.Obj(RecJson.Parse(text)); }
            catch (System.Exception e) { return "不对：end.json 读不了：" + e.Message; }
            var rooms = RecJson.Get(doc, "rooms") as List<object>;
            if (rooms == null) return "不对：没有 rooms";
            var bad = new List<string>();
            var counts = new SortedDictionary<string, int>();
            int steps = 0, rests = 0, modded = 0;
            for (int i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i] as Dictionary<string, object>;

                if (RecJson.Text(RecJson.Get(room, "kind")) == RoomKind.Rest.ToString()) { rests++; continue; }
                string err = RecJson.Text(RecJson.Get(room, "replay_error"));
                var rp = RecJson.Get(room, "replay") as Dictionary<string, object>;
                if (err != null) bad.Add("第 " + (i + 1) + " 间 replay_error「" + err + "」");
                if (rp == null) { bad.Add("第 " + (i + 1) + " 间没有 replay"); continue; }
                foreach (object so in RecJson.Get(rp, "steps") as List<object> ?? new List<object>())
                {
                    var st = so as Dictionary<string, object>;
                    string ty = RecJson.Text(RecJson.Get(st, "t"));
                    string key;
                    if (ty == "a")
                    {
                        var a = RecJson.Get(st, "a") as Dictionary<string, object>;
                        key = ((ActionType)(int)RecJson.Long(RecJson.Get(a, "Type"))).ToString();
                        if (!(RecJson.Get(st, "ok") is bool && (bool)RecJson.Get(st, "ok"))) key += "(没成)";
                    }
                    else if (ty == "u") key = "撤销移动";
                    else key = "外部:" + (RecJson.Text(RecJson.Get(st, "why")) ?? "无标签");
                    int c;
                    counts.TryGetValue(key, out c);
                    counts[key] = c + 1;
                    steps++;
                }
                ReplayResult r = RoomReplay.Run(rp);
                if (r.Modded) modded++;
                else if (!r.Ok)
                    bad.Add("第 " + (i + 1) + " 间重放：" + (r.Error ?? r.Broken ?? ("第 " + r.FailStep + " 步 " + r.FailWhat + " 记的 " + r.Expected + " 重放 " + r.Actual)));
            }
            if (rooms.Count - rests < 2) bad.Add("只有 " + (rooms.Count - rests) + " 间战斗房（另有休整房 " + rests + " 间）");
            foreach (string need in new[] { "Move", "撤销移动", "Shoot", "Reload", "Melee", "Search", "Equip", "CellIn", "EndTurn", "外部:拾取", "外部:放回", "外部:箱子搬空", "外部:辅助格" })
                if (!counts.ContainsKey(need)) bad.Add("记录里没有 " + need);
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in counts) sb.Append(sb.Length > 0 ? "，" : "").Append(kv.Key).Append(' ').Append(kv.Value);
            return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（第 " + no + " 趟 " + RecJson.Text(RecJson.Get(doc, "result")) + "，" + rooms.Count + " 间房（休整房 " + rests + "）" + steps + " 步：" + sb + "；" + (modded > 0 ? modded + " 间有别的模组改数没重放" + (modded >= rooms.Count - rests ? "，一间都没比到" : "") + "；" : "") + "文件 ModData/nightrun/" + path + "）";
        }


        private static int DrrLootPct(Dictionary<string, object> start)
        {
            object dep = null;
            if (start == null || !start.TryGetValue("departure", out dep)) return -1;
            return MiniJson.GetInt(dep, "loot_value_pct", -1);
        }


        private static int DrrCountPct(Dictionary<string, object> start)
        {
            object dep = null;
            if (start == null || !start.TryGetValue("departure", out dep)) return -1;
            return MiniJson.GetInt(dep, "loot_count_pct", -1);
        }

        private static int _drrCountBefore = -1;

        private static void AddDataRecSteps()
        {
            KeepAfterLeave = true;
            _room = "datarec";
            _drrTrips.Clear();
            MCheck("drr-setup", "记下存档编号；打开'跳过揭晓'（箱子一开就露出来），记下原来的", () =>
            {
                _drrSid = DataRec.SaveId();
                _drrSkipBefore = ModSettings.SkipReveal;
                bool ok = ModSettings.DevSetSkip(true) && RunSession.Active;
                return (ok ? "对" : "不对") + "：存档编号 " + _drrSid + "，跳过揭晓原来 " + _drrSkipBefore + "，在目标板上 " + RunSession.Active;
            });
            MCheck("drr-lootmult", "模组设置里鼠患储藏区掉落倍率（看板 198）：填 999 夹成 300、填 5 夹成 25，再填 200 给第一趟用", () =>
            {
                _drrLootBefore = ModSettings.DevSetLootMult(Sites.RatId, 999);
                if (_drrLootBefore < 0) return "不对：模组设置没登记上鼠患储藏区掉落倍率";
                int hi = ModSettings.LootValuePct(Sites.RatId);
                ModSettings.DevSetLootMult(Sites.RatId, 5);
                int lo = ModSettings.LootValuePct(Sites.RatId);
                ModSettings.DevSetLootMult(Sites.RatId, 200);
                int now = ModSettings.LootValuePct(Sites.RatId);
                int scav = ModSettings.LootValuePct(Sites.ScavId);

                _drrCountBefore = ModSettings.DevSetCountMult(Sites.RatId, 999);
                int chi = ModSettings.LootCountPct(Sites.RatId);
                ModSettings.DevSetCountMult(Sites.RatId, 5);
                int clo = ModSettings.LootCountPct(Sites.RatId);
                ModSettings.DevSetCountMult(Sites.RatId, 50);
                bool ok = hi == 300 && lo == 25 && now == 200 && _drrCountBefore >= 0 && chi == 300 && clo == 25 && ModSettings.LootCountPct(Sites.RatId) == 50;
                return (ok ? "对" : "不对") + "：原来 " + _drrLootBefore + "%；填 999 → " + hi + "%，填 5 → " + lo + "%，填 200 → " + now + "%；营地那一项 " + scav + "%（" + ModSettings.DevNote() + "）";
            });
            DrrTrip(1, false);
            MCheck("drr-lootmult-rec", "第一趟 start.json 的出发快照记了掉落倍率 200、头里改过的设置有这一项；倍率改回 100 给第二趟", () =>
            {
                var st = DrRead(DataRec.StartPath(_drrSid, _drrTrips[0])) as Dictionary<string, object>;
                int pct = DrrLootPct(st);
                object ch = null;
                var changed = st != null && st.TryGetValue("settings_changed", out ch) ? ch as Dictionary<string, object> : null;
                bool inHeader = changed != null && changed.ContainsKey("loot_mult_rat_storage");
                ModSettings.DevSetLootMult(Sites.RatId, 100);
                int cnt = DrrCountPct(st);
                ModSettings.DevSetCountMult(Sites.RatId, 100);
                bool ok = pct == 200 && inHeader && cnt == 50 && changed.ContainsKey("loot_count_rat_storage");
                return (ok ? "对" : "不对") + "：第 " + _drrTrips[0] + " 趟 loot_value_pct = " + pct + "，loot_count_pct = " + cnt + "，settings_changed 里有 loot_mult_rat_storage " + inHeader + "；改回后 " + ModSettings.LootValuePct(Sites.RatId) + "%";
            });
            DrrTrip(2, true);
            MCheck("drr-restore", "'跳过揭晓'、鼠患掉落倍率改回原来的；第二趟 start.json 记的倍率是 100", () =>
            {
                int pct2 = DrrLootPct(DrRead(DataRec.StartPath(_drrSid, _drrTrips[1])) as Dictionary<string, object>);
                if (_drrLootBefore >= 0) ModSettings.DevSetLootMult(Sites.RatId, _drrLootBefore);
                int cnt2 = DrrCountPct(DrRead(DataRec.StartPath(_drrSid, _drrTrips[1])) as Dictionary<string, object>);
                if (_drrCountBefore >= 0) ModSettings.DevSetCountMult(Sites.RatId, _drrCountBefore);
                if (pct2 != 100 || cnt2 != 100) return "不对：第二趟 loot_value_pct = " + pct2 + "、loot_count_pct = " + cnt2 + "（应都为 100）";
                ModSettings.DevSetSkip(_drrSkipBefore);
                return "对：跳过揭晓 " + ModSettings.SkipReveal + "；这一组的趟 " + string.Join(",", _drrTrips.ConvertAll(x => x.ToString()).ToArray()) + "，存档编号 " + _drrSid;
            });
        }
    }
}
#endif
