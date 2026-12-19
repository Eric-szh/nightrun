#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static int _ghostsBefore;


        private static bool GhostStand(Battle b, out Unit target, out Pos stand)
        {
            foreach (Unit t in Others(b))
                for (int dx = -2; dx <= 2; dx += 4)
                {
                    var s = new Pos(t.Pos.X + dx, t.Pos.Y);
                    if (t.Pos.Y < 2 || !b.Grid.InBounds(s) || (s != b.Player.Pos && !Free(b, s)) || !b.CanShoot(b.Player, s, t.Pos)) continue;
                    target = t; stand = s;
                    return true;
                }
            return StandAt(b, 1, out target, out stand);
        }

        private static void AddGhostSteps()
        {
            ExpEnter("range-half", "闪避残影");
            string[] names = { "轻", "中", "强" };
            for (int i = 1; i <= 3; i++)
            {
                int style = i;
                _steps.Add(new Step
                {
                    Slug = "ghost-foe-" + style, Name = "残影" + names[style - 1] + "：贴着木人打一枪，他必闪开",
                    Look = "木人往旁边一偏再回来，偏过的地方留淡出的影子；飘'躲过'",
                    Frames = 24, IntervalMs = 40,
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || !Ready(b)) return false;
                        BattleView.DevReset();
                        if (!HoldGun(b, RevolverId, "兰斯维尔左轮")) return false;
                        Unit t; Pos s;
                        if (!GhostStand(b, out t, out s)) return Fail("找不到贴着木人、打得到他的空格");
                        Teleport(b, s);
                        _spT = t;
                        BattleView.GhostStyle = style;
                        _ghostsBefore = BattleView.DevGhosts;
                        BattleView.DevReset();
                        return true;
                    },
                    Act = () => ShootForced(_spT, 0, 100),
                    Check = () =>
                    {
                        int n = BattleView.DevGhosts - _ghostsBefore;
                        return (n >= 1 ? "对：" : "不对：") + "出残影 " + n + " 次（要至少 1）";
                    }
                });
                _steps.Add(new Step
                {
                    Slug = "ghost-me-" + style, Name = "残影" + names[style - 1] + "：主角闪一下（直接放特效）",
                    Look = "主角往旁边一偏再回来，影子是主角自己的样子和手里的枪",
                    Frames = 18, IntervalMs = 40,
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || _spT == null || !Ready(b)) return false;
                        BattleView.GhostStyle = style;
                        _ghostsBefore = BattleView.DevGhosts;
                        BattleView.DevReset();
                        return true;
                    },
                    Act = () => { BattleView.DevDodge(Cur().Player.Id, _spT.Pos); return true; },
                    Check = () =>
                    {
                        int n = BattleView.DevGhosts - _ghostsBefore;
                        BattleView.GhostStyle = 3;
                        return (n == 1 ? "对：" : "不对：") + "出残影 " + n + " 次（要 1）";
                    }
                });
            }
        }
    }
}
#endif
