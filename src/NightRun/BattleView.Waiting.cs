using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    internal static partial class BattleView
    {
        private static bool _thinking;
        private static bool _thinkFriends;
        private static bool _thought;
        private static bool _thinkGiveUp;
        private static float _thinkFrom;
        private static float _thinkEnd;
        private static int _thinkSecs;
        private static TextMeshProUGUI _thinkText;
        private static RectTransform _thinkBar;


        private static bool FoesDeciding { get { return _thinking && !_thinkFriends; } }


        internal static string ThinkingWhy { get { return Loc.T(_thinking && _thinkFriends ? "nightrun.why.thinking_friends" : "nightrun.why.thinking"); } }


        internal static bool DevThinking { get { return _thinking; } }

        internal static string DevThinkingText { get { return _thinking && _thinkText != null ? _thinkText.text : ""; } }


        internal static void DevSkipWait() { OnEndButton(); }




        private static bool HoldForFoes()
        {
            Battle b = PlayScreen.Truth;
            if (b == null || b.IsOver || !b.FoesThinking()) return false;
            if (!_thinking)
            {
                _thinking = true;
                _thinkGiveUp = false;
                _thinkFriends = b.FriendsThinking();
                _thinkFrom = Time.realtimeSinceStartup;
                _thinkEnd = _thinkFrom + b.ThinkingSeconds();
                _thinkSecs = -1;
            }
            bool late = Time.realtimeSinceStartup >= _thinkEnd;
            BattleAction? go = b.FoesAnswer(late || _thinkGiveUp, _thinkGiveUp ? float.MaxValue : Time.realtimeSinceStartup - _thinkFrom);
            if (go == null) ShowThinking(b);
            else Resume(go.Value, late);
            _playing = true;
            return true;
        }


        private static void Resume(BattleAction go, bool late)
        {
            if (_thinkBar != null) ProbeLog.Line("[战斗] " + (_thinkFriends ? "友方" : "敌人") + "拿定主意：" + (_thinkGiveUp ? "玩家不等了" : late ? "到点了" : "回复到了"));
            HideThinking();

            for (; _queueAt < _queue.Count; _queueAt++) { Note(_queue[_queueAt], After(_queueAt)); WriteHeld(_queueAt + 1); }
            StopPlayback();
            _thought = true;
            PlayScreen.Begin();
            RecApply(go);
            try { StartPlayback(); } catch { PlayScreen.End(); throw; }
        }


        private static void ShowThinking(Battle b)
        {
            int left = Mathf.Max(0, Mathf.CeilToInt(_thinkEnd - Time.realtimeSinceStartup));
            if (left == _thinkSecs) return;
            _thinkSecs = left;
            string says = Loc.T(_thinkFriends ? "nightrun.battle.friends_thinking" : "nightrun.battle.foes_thinking", string.Join(", ", b.ThinkingMods()), left);
            if (_thinkText != null) { _thinkText.text = says; return; }
            ProbeLog.Line("[战斗] " + says);
            if (_view == null) return;
            float h = 32f, w = Mathf.Min(AreaW, 520f), y = Mathf.Round(AreaH * 0.18f);
            _thinkBar = Ui.Rect(_panFree != null ? _panFree : _view, "foes_thinking", Mathf.Round((AreaW - w) / 2f), (_panFree != null ? BoardY : 0f) + y, w, h);
            Ui.Box(_thinkBar, 0f, 0f, w, h, new Color(0.06f, 0.05f, 0.06f, 0.88f)).raycastTarget = false;
            Ui.Box(_thinkBar, 0f, 0f, 4f, h, Ui.Bad).raycastTarget = false;
            _thinkText = Ui.Text(_thinkBar, 14f, 4f, w - 22f, h - 8f, 16f, TextAlignmentOptions.Left, Ui.Ink, says);
            _thinkText.enableWordWrapping = false;
            _thinkText.overflowMode = TextOverflowModes.Ellipsis;
            _thinkText.raycastTarget = false;
            if (_btnEnd != null) SetBtn(_btnEnd, Loc.T("nightrun.battle.btn_no_wait"), true, true);
            RebuildSoon();
        }

        private static void HideThinking()
        {
            _thinking = false;
            _thinkText = null;
            if (_thinkBar == null) return;
            UnityEngine.Object.Destroy(_thinkBar.gameObject);
            _thinkBar = null;
            if (_btnEnd != null) SetBtn(_btnEnd, Loc.T("nightrun.battle.btn_end"), true, false);
        }


        private static HeadLook ThinkingHead(int id)
        {
            var look = new HeadLook { Tag = "", Acts = new List<HeadAct>(), Tip = Loc.T("nightrun.battle.foes_thinking_tip") };
            Unit u = _b.Find(id);
            if (u != null && !u.IsAlly && !u.Down && u.Mood == Mood.Hostile) look.Acts.Add(new HeadAct { Text = "……", TextColor = HdYellow });
            return look;
        }
    }
}
