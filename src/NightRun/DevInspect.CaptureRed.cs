#if !NR_RELEASE
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static int _crBefore;
        private static bool _crAtOnce;

        static partial void AddCaptureRedSteps()
        {
            AddOutStep("capture-redraw-out");
            _steps.Add(new Step
            {
                Slug = "capture-redraw-once", Name = "缴获那条路同一帧叫 9 次重画路线图", Shot = false,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    if (RunSession.DevRoute == null && !RunSession.DevGo(Sites.All[0].Id)) return false;
                    RunSession.DevShowRoute();
                    _crBefore = RouteView.DevShows;
                    if (!RouteView.IsOpen) return false;
                    for (int i = 0; i < 9; i++) RunSession.RoomCapture.RedrawRouteForCapture();
                    _crAtOnce = RouteView.DevShows != _crBefore;
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "capture-redraw-later", Name = "过一会儿路线图画过一次", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    int n = RouteView.DevShows - _crBefore;
                    bool later = n == 1;
                    bool ok = !_crAtOnce && later;
                    return (ok ? "对" : "不对") + "：同一帧叫 9 次重画，" + (_crAtOnce ? "当场就重画了" : "当场没画") + "，过一会儿" + "画了 " + n + " 次";
                }
            });
        }
    }
}
#endif
