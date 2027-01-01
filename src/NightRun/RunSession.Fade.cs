using System;
using System.Collections;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static partial class RunSession
    {
        private const float FadeSeconds = 0.2f;
        private static float _fadeStart = -10f;


        private static void EnterFromMap(RouteNode n)
        {
            StoreUIManager ui = StoreUIManager.Instance;
            if (ui == null || _route == null || !RoomKinds.Fights(n.Kind) || _route.RubbleGate(n) != null) { RoomEntry.Go(n); return; }

            if (Time.unscaledTime - _fadeStart < FadeSeconds * 2f)
            {
                ProbeLog.Line("[过场] 正在黑屏，不理这次进 #" + n.Id);
                return;
            }
            _fadeStart = Time.unscaledTime;
            Route route = _route;
            ProbeLog.Line("[过场] 黑屏进 #" + n.Id);
            ThroughBlack(ui, () =>
            {

                if (_route != route || !RouteView.IsOpen) { ProbeLog.Line("[过场] 全黑时路线图已经关了，不进 #" + n.Id); return; }
                ProbeLog.Try("黑屏中进房间", () => RoomEntry.Go(n));
                ProbeLog.Flush();
            });
        }


        private static void ThroughBlack(StoreUIManager ui, Action atBlack)
        {
            ui.StartBlackscreenSequence(false, () =>
            {
                try { atBlack(); }
                finally
                {

                    if (ModHelper.StartCoroutine(NightRunMod.Id, Lift(ui.blackscreen)) == null) ui.blackscreen.gameObject.SetActive(false);
                }
            }, null, 0f, FadeSeconds);
        }


        private static IEnumerator Lift(Image black)
        {
            bool blocks = black.raycastTarget;
            black.raycastTarget = false;
            try
            {
                yield return null;
                yield return null;
                Color c = black.color;
                for (float t = 0f; t < FadeSeconds; )
                {
                    yield return null;
                    t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
                    c.a = 1f - Mathf.Clamp01(t / FadeSeconds);
                    black.color = c;
                }
                ProbeLog.Line("[过场] 淡出完");
            }
            finally
            {
                black.gameObject.SetActive(false);
                black.raycastTarget = blocks;
            }
        }
    }
}
