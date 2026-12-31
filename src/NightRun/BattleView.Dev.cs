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



        internal static void DevFrame(float dt) { Step(dt); LateFrame(dt); }





        internal static bool IgnoreMouse;






        internal static bool RealInputBlocked { get { return IgnoreMouse || DevAutoTest.Active; } }

        private static float _lastBlockedNote = -10f;
        private static bool _devPointer;

#if !NR_RELEASE

        private static List<RaycastResult> DevRay(RectTransform target, Vector2 local, out PointerEventData ped)
        {
            Canvas c = target.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            ped = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(cam, target.TransformPoint(local)), button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, hits);
            return hits;
        }





        private static string DevPointer(RectTransform target)
        {
            if (target == null || EventSystem.current == null) return null;
            PointerEventData ped;
            List<RaycastResult> hits = DevRay(target, target.rect.center, out ped);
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
#endif


        internal static bool BlockClick(string where)
        {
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
            DevCamHome();
            PaintNow(true);
        }


        internal static void DevHover(int x, int y)
        {
            if (_b == null) return;
            _hoverX = x;
            _hoverY = y;
            PaintNow(false);
        }


        internal static void DevClick(int x, int y, bool right)
        {
            if (_b == null) return;
            if (_playing) FinishPlayback();
            OnCellClick(x, y, right);
            if (DevInspect.Running) DevPaintOwed();
        }


        internal static void DevPaintOwed()
        {
            _justAsked = false;
            PaintDue(); PaintDue(); PaintDue();
            HpAimDue();
        }

        internal static bool DevAllIntents { get { return _showAllIntents; } }

        internal static void DevShowAllIntents(bool on)
        {
            if (_b == null) return;
            _showAllIntents = on;
            PaintNow(false);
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


        internal static int DevLogCount { get { return _log.Count; } }


        internal static bool DevLogSince(int from, string part) { return DevLogHas(part, Math.Max(0, _log.Count - from)); }

        internal static bool DevLogHas(string part, int window = DevLogWindow)
        {
            return _log.FindIndex(Math.Max(0, _log.Count - window), x => x != null && x.Contains(part)) >= 0;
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


        internal static void DevSettle()
        {
            bool was = _playing;
            if (was) FinishPlayback();
            DevPaintOwed();
            if (!was) return;
            foreach (Dictionary<int, RectTransform> all in new[] { _uObj, _uOver })
                foreach (RectTransform r in all.Values) if (r != null) { StopMotions(r); r.anchoredPosition = Vector2.zero; }
        }


        internal static bool DevPlaying { get { return _playing; } }


        internal static void DevRedraw() { if (_b != null) PaintNow(true); }


        internal static void DevDropCards() { DropAllCards(); }





        internal static void DevReportEnd() { if (_b == null) return; PaintNow(true); ReportEnd(); }

#if !NR_RELEASE
        private static readonly HashSet<string> _devSumsBad = new HashSet<string>();


        private static void DevRowsMatch(string where, IEnumerable<string> rows, int want)
        {
            int sum = 0;
            var said = new List<string>();
            foreach (string row in rows)
            {
                string s = System.Text.RegularExpressions.Regex.Replace(row, "<[^>]*>", " ").Trim();
                var m = System.Text.RegularExpressions.Regex.Match(s, "[+-]?[0-9]+(?=[^0-9]*$)");
                int n;
                if (m.Success && int.TryParse(m.Value, out n)) sum += n;
                said.Add(s);
            }
            string line = where + "：各行加起来 " + sum + "，总命中率 " + want + "：" + string.Join("；", said.ToArray());
            if (sum != want && _devSumsBad.Add(line)) ProbeLog.Line("!! [拆项] " + line);
        }


        internal static void DevPump()
        {
            if (_b == null) return;
            if (_playing) FinishPlayback();
            PumpEvents();
            PaintNow(true);
            ReportEnd();
        }
#endif
    }
}
