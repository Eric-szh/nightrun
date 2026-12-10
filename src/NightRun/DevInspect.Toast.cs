#if !NR_RELEASE
namespace NightRun
{







    internal static partial class DevInspect
    {
        private const string ToastLine = "厨刀已经磨利过了。";
        private const string ToastInfoLine = "运气不错，你躲过了一次受伤！";

        private static void AddToastSteps()
        {
            _room = "toast";
            KeepAfterLeave = true;
            MCheck("toast-vanilla", "原版提示条的样子（只记下来）", () => "记下：" + Toast.DevVanillaInfo());
            MCheck("toast-font", "原版那条还没弹过时弹一条：中文量得出宽度（原版那条的字体这时没挂中文后备字，要换借来的字体）", () =>
            {
                Toast.DevClear();
                Toast.Bad(ToastLine);
                float w = Toast.DevLastTextW;
                Toast.DevClear();
                bool ok = w > 12f * ToastLine.Length * 0.6f;
                return (ok ? "对" : "不对") + "：字宽 " + w.ToString("0.0") + "（" + ToastLine.Length + " 个字，要大于 " + (12f * ToastLine.Length * 0.6f).ToString("0") + "），字体 " + Toast.DevLastFont;
            });
            ExpEnter("den-core-1", "提示条摆在战斗画面上");
            ToastShot("battle");
            MCheck("toast-gear", "战斗里装备格拒收（BattleView.GearHint，原来写底栏提示行）改弹红条", () =>
            {
                Toast.DevClear();
                BattleView.GearHint("测试：装备格拒收");
                bool ok = Toast.DevLast == "测试：装备格拒收" && Toast.DevLastBad && Toast.DevShownCount == 1 && !BattleView.DevHintLine.Contains("测试：装备格拒收");
                Toast.DevClear();
                return (ok ? "对" : "不对") + "：提示条 '" + Toast.DevLast + "' 红 " + Toast.DevLastBad + "，底栏提示行 '" + BattleView.DevHintLine + "'";
            });
            _steps.Add(new Step
            {
                Slug = "toast-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () => { Toast.DevClear(); if (RunSession.Active) ModHelper.ReturnFromAfterhour(false); _room = "toast-shop"; return true; }
            });
            ToastShot("shop");
            MCheck("toast-same", "同一句连弹两次只留一条；再弹三句不同的，最多三条，新的在最上", () =>
            {
                Toast.DevClear();
                Toast.Bad(ToastLine);
                Toast.Bad(ToastLine);
                int one = Toast.DevShownCount;
                Toast.Info("一"); Toast.Info("二"); Toast.Info("三");
                int three = Toast.DevShownCount;
                string order = Toast.DevShownText();
                Toast.DevClear();
                bool ok = one == 1 && three == 3 && order.StartsWith("三（灰）") && order.Contains("；一（灰）") && !order.Contains(ToastLine);
                return (ok ? "对" : "不对") + "：同一句两次 " + one + " 条（要 1），共四句 " + three + " 条（要 3），从上到下 " + order;
            });
        }

        private static void ToastShot(string where)
        {
            _steps.Add(new Step
            {
                Slug = "toast-" + where,
                Name = (where == "battle" ? "战斗里" : "店里") + "：原版那条和我们的同时弹",
                Look = "顶上原版小条写'" + ToastLine + "'；紧挨着下面是我们的红条同一句，再下面灰条'" + ToastInfoLine + "'；"
                    + "底图、字体和原版那条一样，字大一圈；不出屏幕，两条不互相压",
                Pause = 0.8f,
                Stage = () =>
                {
                    if (where == "battle" && Cur() == null) return Fail("不在房间里");
                    if (where == "shop" && RunSession.Active) return Fail("还没回到店里");
                    Toast.DevClear();
                    if (StoreUIManager.Instance != null) StoreUIManager.Instance.Notify(ToastLine, "default");
                    Toast.Info(ToastInfoLine);
                    Toast.Bad(ToastLine);
                    return true;
                },
                Check = () =>
                {
                    string order = Toast.DevShownText();
                    bool ok = Toast.DevShownCount == 2 && order.StartsWith(ToastLine + "（红）");
                    return (ok ? "对" : "不对") + "：从上到下 " + order;
                }
            });
        }
    }
}
#endif
