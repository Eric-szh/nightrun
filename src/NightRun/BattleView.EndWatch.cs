using NightRun.Rules;

namespace NightRun
{








    internal static partial class BattleView
    {

        internal const float EndGrace = 2f;
        private static float _overIdle;
        private static Battle _overIdleOf;


        internal static int DevEndWatchFired;


        internal static bool DevEndWatchExpected;

        internal static void EndWatch(float dt)
        {
            Battle _b = PlayScreen.Truth;
            if (_b == null || _holder == null || _endedReported || !_b.IsOver || _playing || _overIdleOf != _b)
            {
                _overIdle = 0f;
                _overIdleOf = _b;
                return;
            }
            _overIdle += dt;
            if (_overIdle < EndGrace) return;
            _overIdle = 0f;
            DevEndWatchFired++;
            ProbeLog.Line("!! [战斗] 这间房已经打完（" + _b.Outcome + "，第 " + _b.Round + " 回合）却没报结束，" + EndGrace + " 秒后补报（看板 217 兜底" + (DevEndWatchExpected ? "，无人测试预期" : "") + "）");
            ReportEnd();
        }
    }
}
