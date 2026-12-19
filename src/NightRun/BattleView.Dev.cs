using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {






        internal static bool IgnoreMouse;






        internal static bool RealInputBlocked
        {
            get
            {
                if (NRD.DirectorHost.Native)
                {
                    bool outcome = default;
                    if (!NRD.StripInput.Allow(ref outcome)) return outcome;
                }
                return IgnoreMouse || DevAutoTest.Active;
            }
        }

        private static float _lastBlockedNote = -10f;
        private static bool _devPointer;





        private static string DevPointer(RectTransform target)
        {
            if (target == null || EventSystem.current == null) return null;
            Canvas c = target.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 pos = RectTransformUtility.WorldToScreenPoint(cam, target.TransformPoint(target.rect.center));
            var ped = new PointerEventData(EventSystem.current) { position = pos, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, hits);
            if (hits.Count == 0) return null;
            GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            if (handler == null) return null;
            string name = handler.name;
            ped.pointerCurrentRaycast = ped.pointerPressRaycast = hits[0];
            _devPointer = true;
            try { ExecuteEvents.Execute(handler, ped, ExecuteEvents.pointerClickHandler); }
            finally { _devPointer = false; }
            return name;
        }


        internal static string DevPointerPart(BodyPart part)
        {
            if (_boxLayer == null) return null;
            string label = Loc.T(BodyParts.Of(part).NameKey);
            foreach (UiButton b in _boxLayer.GetComponentsInChildren<UiButton>(false))
                if (b.Label != null && b.Label.text == label) return DevPointer((RectTransform)b.transform);
            return null;
        }


        internal static string DevPointerCell(Pos p)
        {
            if (_clickLayer == null) return null;
            foreach (BattleCell c in _clickLayer.GetComponentsInChildren<BattleCell>(false))
                if (c.X == p.X && c.Y == p.Y) return DevPointer((RectTransform)c.transform);
            return null;
        }


        internal static bool BlockClick(string where)
        {
            if (NightRunRatDirector.ChallengeBridge.Active?.CapturesClick == true) return true;
            if (!RealInputBlocked || _devPointer) return false;
            if (Time.unscaledTime - _lastBlockedNote > 2f)
            {
                _lastBlockedNote = Time.unscaledTime;
                ProbeLog.Line("[巡检] 真鼠标点了" + where + "，不理");
            }
            return true;
        }

        internal static bool Playing { get { return _playing; } }


        internal static void DevReset()
        {
            if (_b == null) return;
            if (_playing) FinishPlayback();
            CloseMenu();
            ClearPending();
            _hint = "";
            _hoverX = _hoverY = -1;
            _targetId = -1;
            _btnTip = null;
            _showAllIntents = false;
            if (_tipLayer != null) Clear(_tipLayer);
            Refresh(true);
        }


        internal static void DevHover(int x, int y)
        {
            if (_b == null) return;
            _hoverX = x;
            _hoverY = y;
            Refresh(false);
        }


        internal static void DevClick(int x, int y, bool right)
        {
            if (_b == null) return;
            if (_playing) FinishPlayback();
            OnCellClick(x, y, right);
        }

        internal static bool DevAllIntents { get { return _showAllIntents; } }

        internal static void DevShowAllIntents(bool on)
        {
            if (_b == null) return;
            _showAllIntents = on;
            Refresh(false);
        }


        internal static List<string> DevLogTail(int n)
        {
            var r = new List<string>();
            for (int i = Math.Max(0, _log.Count - Math.Min(n, DevLogWindow)); i < _log.Count; i++) r.Add(_log[i]);
            return r;
        }



        internal static int DevLogIndex(string part)
        {
            for (int i = _log.Count - 1; i >= Math.Max(0, _log.Count - DevLogWindow); i--)
                if (_log[i] != null && _log[i].Contains(part)) return i;
            return -1;
        }


        internal static string DevLogAt(int i) { return i >= 0 && i < _log.Count ? _log[i] : null; }

        internal static bool DevLogHas(string part)
        {
            for (int i = Math.Max(0, _log.Count - DevLogWindow); i < _log.Count; i++)
                if (_log[i] != null && _log[i].Contains(part)) return true;
            return false;
        }


        internal static string DevLogFit
        {
            get
            {
                if (_logText == null) return "没有记录框";
                int shown = string.IsNullOrEmpty(_logText.text) ? 0 : _logText.text.Split('\n').Length;
                return "记录框画 " + shown + " 条（留着 " + _log.Count + " 条），正文框高 " + Mathf.Round(_logText.rectTransform.sizeDelta.y)
                     + "，字排出来高 " + Mathf.Round(_logText.GetPreferredValues(_logText.text, _logText.rectTransform.sizeDelta.x, 0f).y);
            }
        }


        internal static void DevSettle() { if (_playing) FinishPlayback(); }


        internal static bool DevPlaying { get { return _playing; } }


        internal static void DevRedraw() { if (_b != null) Refresh(true); }


        internal static void DevDropCards() { DropAllCards(); }





        internal static void DevReportEnd() { if (_b == null) return; Refresh(true); ReportEnd(); }

#if !NR_RELEASE

        internal static void DevPump()
        {
            if (_b == null) return;
            if (_playing) FinishPlayback();
            PumpEvents();
            Refresh(true);
            ReportEnd();
        }
#endif

        private static bool Do(BattleAction a, string failHint)
        {
            if (!NRD.DirectorHost.Native) return DoBase(a, failHint);
            NRD.ResponseLog.Batch responseLogState = default;
            bool outcome = default;
            try
            {
                NRD.ResponseLog.Before(_b, a, out responseLogState);
                bool runBase = NRD.FixtureRoundGate.Allow(a, ref outcome);
                if (runBase) outcome = DoBase(a, failHint);
                return outcome;
            }
            finally
            {
                NRD.ResponseLog.Restore(responseLogState, _b, outcome);
            }
        }

        private static bool DoBase(BattleAction a, string failHint)
        {
            if (_b == null || _b.IsOver || _playing) return false;
            ProbeLog.Try("槽里的电池变了就重读", () => RunSession.ResyncHandCells());
            CloseMenu();
            ClearPending();

            WeaponSpec reloading = a.Type == ActionType.Reload ? _b.WeaponInHand(a.Hand) : null;
            HeldItem reloadHeld = reloading != null && a.Hand >= 0 && a.Hand < _b.MyHandCount ? _b.MyHand(a.Hand) : null;
            int loadedBefore = reloadHeld != null ? reloadHeld.Loaded : 0;
            AmmoKind kindBefore = reloadHeld != null ? reloadHeld.Rounds : AmmoKind.Standard;

            int cellAt = reloading != null && reloading.EatsCells ? EnergyCells.Choose(_b.MyCells, reloadHeld, a.PickCell, a.CellType) : -1;

            string noRoom = cellAt >= 0 ? GameBridge.CellNoRoom(_carried, a.Hand, cellAt) : null;
            if (noRoom != null) { _hint = noRoom; Refresh(false); return false; }
            List<string> logBefore = a.Type == ActionType.Move ? new List<string>(_log) : null;

            Dictionary<int, int> ammoBefore = reloading != null && reloading.IsGun ? _b.MyAmmoCopy() : null;

            if (a.Type == ActionType.EndTurn || a.Type == ActionType.Leave || a.Type == ActionType.Shed) ProbeLog.Try("收起箱子窗口", LootWindow.Close);
            SnapHp();
            bool ok = RecApply(a);
            if (!ok) ProbeLog.Try("记判定不成立", () => LogJudgeFail(a));
            ProbeLog.Try("打出来的弹壳放进包", () => RunSession.CollectCasings(_b));
            string cellNote = null;
            _undoLog = ok && _b.CanUndoMove ? logBefore : null;
            if (ok && reloading != null && reloading.EatsCells)
            {

                HeldItem h = _b.MyHand(a.Hand);
                GameBridge.SwapOldNote = null;
                ProbeLog.Try("换电池", () => GameBridge.SwapCellItem(_carried, a.Hand, loadedBefore, h, cellAt));

                cellNote = GameBridge.SwapOldNote;
            }
            else if (ok && reloading != null && reloading.IsGun)
            {

                HeldItem h = _b.MyHand(a.Hand);
                int key = AmmoKeys.Key(reloading.Caliber, h != null ? h.Rounds : AmmoKind.Standard), before, after;
                ammoBefore.TryGetValue(key, out before);
                after = _b.MyAmmoAt(key);
                int used = before - after;
                ProbeLog.Try("扣弹药", () => GameBridge.ConsumeAmmo(_carried, key, used));

                if (h != null && h.Rounds != kindBefore && loadedBefore > 0)
                    ProbeLog.Try("换下的子弹放回", () => cellNote = GameBridge.ReturnRounds(_carried, AmmoKeys.Key(reloading.Caliber, kindBefore), loadedBefore, RunSession.DropRounds));
            }
            _hint = ok ? "" : failHint;
            if (!ok) NoApIfRefused(a);
            StartPlayback();
            if (cellNote != null) LogLine(cellNote);
            if (!_playing)
            {
                Refresh(ok);
                ReportEnd();
            }
            return ok;
        }


        private static void ReportEnd()
        {
            if (_b == null || !_b.IsOver || _endedReported) return;
            _endedReported = true;
            Action ended = _onEnded;
            if (ended != null) ended();
        }
    }
}
