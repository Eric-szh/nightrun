using NightRun.Rules;
using UnityEngine;

namespace NightRun
{







    internal static partial class RunSession
    {
        private const float FadeSeconds = 0.2f, FadeDark = 0.25f;
        private static float _fadeStart = -10f;


        private static void EnterFromMap(RouteNode n)
        {
            StoreUIManager ui = StoreUIManager.Instance;
            if (ui == null || _route == null || !RoomKinds.Fights(n.Kind) || _route.RubbleGate(n) != null) { RoomEntry.Go(n); return; }

            if (Time.unscaledTime - _fadeStart < FadeSeconds * 2f + FadeDark)
            {
                ProbeLog.Line("[过场] 正在黑屏，不理这次进 #" + n.Id);
                return;
            }
            _fadeStart = Time.unscaledTime;
            Route route = _route;
            ProbeLog.Line("[过场] 黑屏进 #" + n.Id);
            ui.StartBlackscreenSequence(true, () =>
            {

                if (_route != route || !RouteView.IsOpen) { ProbeLog.Line("[过场] 全黑时路线图已经关了，不进 #" + n.Id); return; }
                ProbeLog.Try("黑屏中进房间", () => RoomEntry.Go(n));
                ProbeLog.Flush();
            }, () => ProbeLog.Line("[过场] 淡出完"), FadeDark, FadeSeconds);
        }
    }
}
