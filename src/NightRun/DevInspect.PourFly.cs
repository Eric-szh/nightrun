#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddPourFlySteps()
        {
            PfStep("pf-spawn", "清空地面，右手放一把装倾泻套件的 L9", 1f, "ground clear all=1", "spawn lin_l9 where=right fit=l9_smgkit");
            PfStep("pf-room", "进拾荒客那间房", 3f, "goto room scav-stash-1");
            PfStep("pf-ready", "装满，摆人", 1f, "set loaded 20 hand=right", "dev place 1 3 4");
            _steps.Add(new Step
            {
                Slug = "pf-mode", Name = "射击模式切到倾泻", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        HeldItem h = RunSession.Current == null ? null : RunSession.Current.Player.Hands[1];
                        if (h == null || h.Weapon == null) return Fail("右手没有枪");
                        if (h.Weapon.ModeNow == FireMode.Pour) return true;
                        DevConsole.RunInProcess("act mode hand=right");
                    }
                    return Fail("切不到倾泻");
                }
            });
            _steps.Add(new Step
            {
                Slug = "pf-popup", Name = "原版的通知框开着就关掉（开着时战斗画面停着不播）", Shot = false, Pause = 1f,
                Stage = () => { DevConsole.RunInProcess("click 确认"); return true; }
            });
            PfStep("pf-walk", "往右走一格（倾泻要走过才能用）", 2f, "act move x=2 y=3");
            _steps.Add(new Step
            {
                Slug = "pf-shoot", Name = "倾泻打第一个人，剩下的子弹接着飞", Frames = 36, IntervalMs = 35, LogTail = 12,
                Look = "第一个人倒下以后的几发各有各的角度，不叠成一根连到后面那人的线",
                Stage = () => RunSession.Current != null || Fail("不在房间里"),
                Act = () =>
                {
                    Battle b = RunSession.Current;
                    Unit t = b == null ? null : b.UnitAt(new Pos(3, 4));
                    if (t == null) return Fail("(3,4) 没人");
                    bool ok;

                    string r = DevConsole.RunInProcess("act shoot hand=right target=" + t.Id + " play=1", out ok);
                    return ok || Fail(r);
                }
            });
        }


        private static void PfStep(string slug, string name, float pause, params string[] lines)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = false, Pause = pause,
                Stage = () =>
                {
                    foreach (string line in lines)
                    {
                        bool ok;
                        string r = DevConsole.RunInProcess(line, out ok);
                        if (!ok) return Fail(line + " → " + r);
                    }
                    return true;
                }
            });
        }
    }
}
#endif
