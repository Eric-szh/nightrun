#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        static partial void AddDrinkRedSteps()
        {
            _steps.Add(new Step
            {
                Slug = "paste-fedfull", Name = "饱食满、水没满：双击繁星果糊", Shot = false,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    if (HNeeds() == null) RunSession.DevStartNeeds();
                    RunSession.DevShowRoute();
                    return HNeeds() != null;
                },
                Check = () =>
                {
                    Needs n = HNeeds();
                    GameItem paste = XFood("galaxy_blend");
                    if (n == null || paste == null) return "不对：没有饱食和水分，或者果糊放不出来";
                    int fed = n.Fed, water = n.Water;
                    n.Fed = RunSession.Config.FedMax; n.Water = RunSession.Config.WaterMax - 400;
                    string why;
                    bool used = RunSession.DevUseThis(paste, out why);
                    bool ok = used && n.Water > RunSession.Config.WaterMax - 400;
                    string line = (ok ? "对" : "不对") + "：饱食满时繁星果糊补不补得上水分：" + (Gone(paste) ? "果糊用掉了" : "果糊还在" + (used ? "" : "（" + why + "）")) + "，水分现在 " + n.Water;
                    n.Fed = fed; n.Water = water;
                    if (!Gone(paste)) paste.Destroy();
                    return line;
                }
            });
        }
    }
}
#endif
