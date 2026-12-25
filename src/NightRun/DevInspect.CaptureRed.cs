#if !NR_RELEASE
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static Transform _crBefore;
        private static bool _crAtOnce;

        static partial void AddCaptureRedSteps()
        {
            _steps.Add(new Step
            {
                Slug = "capture-redraw-once", Name = "缴获那条路同一帧叫 9 次重画路线图", Shot = false,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    if (!RunSession.Active) RunSession.Arrive();
                    if (RunSession.DevRoute == null && !RunSession.DevGo(Sites.All[0].Id)) return false;
                    RunSession.DevShowRoute();
                    _crBefore = RouteView.DevWindow;
                    if (_crBefore == null) return false;
                    for (int i = 0; i < 9; i++) RunSession.RoomCapture.RedrawRouteForCapture();
                    _crAtOnce = !ReferenceEquals(RouteView.DevWindow, _crBefore);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "capture-redraw-later", Name = "过一会儿路线图换过一张", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    Transform now = RouteView.DevWindow;
                    bool later = now != null && !ReferenceEquals(now, _crBefore);
                    bool ok = !_crAtOnce && later;
                    return (ok ? "对" : "不对") + "：同一帧叫 9 次重画，" + (_crAtOnce ? "当场就重画了" : "当场没画") + "，过一会儿" + (later ? "换了一张" : "还是原来那张");
                }
            });
        }
    }
}
#endif
