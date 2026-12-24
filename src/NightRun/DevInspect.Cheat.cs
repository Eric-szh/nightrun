#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void CheatStep(string slug, string name, System.Func<Battle, string> check)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Pause = 0.8f, Look = name,
                Stage = () => { Battle b = Cur(); return b != null && Ready(b); },
                Check = () => { Battle b = Cur(); return b == null ? "不对：不在战斗里" : check(b); }
            });
        }

        private static Unit CheatFoe(Battle b)
        {
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && u.Hp > 5) return u;
            return null;
        }

        private static void AddCheatSteps()
        {
            PeekEnter(CardsCampRoom, "试玩用的无敌、秒杀");
            CheatStep("cheat-gate", "没强开：按钮有没有只看测试小 mod 加载没加载；不允许时开关设成开也不生效", b =>
            {
                Cheats.DevForce = false;
                Cheats.God = Cheats.OneShot = !Cheats.TestKitLoaded;
                BattleView.DevRedraw();
                string btn = BattleView.DevCheatButtons();
                bool ok = Cheats.TestKitLoaded ? btn.Length > 0 : btn.Length == 0 && !b.CheatGod && !b.CheatOneShot;
                Cheats.God = Cheats.OneShot = false;
                BattleView.DevRedraw();
                return (ok ? "对：" : "不对：") + "测试小 mod " + (Cheats.TestKitLoaded ? "加载着" : "没加载") + "，按钮 [" + btn + "]";
            });
            CheatStep("cheat-nokit", "当作测试小 mod 没装：没有按钮，开关设成开、重画、挨打都照常", b =>
            {
                Cheats.DevLookFor("nightrun_no_such_mod");
                Cheats.God = Cheats.OneShot = true;
                BattleView.DevRedraw();
                string btn = BattleView.DevCheatButtons();
                bool ok = !Cheats.TestKitLoaded && btn.Length == 0 && !b.CheatGod && !b.CheatOneShot;
                Unit p = b.Player;
                int hp = p.Hp;
                p.Luck = 0;
                b.DevStrike(p, 10);
                ok = ok && (p.Hp < hp || p.Pain > 0);
                string say = "按钮 [" + btn + "]，生命 " + hp + " → " + p.Hp + "，疼 " + p.Pain;
                Cheats.God = Cheats.OneShot = false;
                Cheats.DevLookFor(null);
                p.Hp = p.MaxHp; p.Pain = 0; p.States.Drop<BleedState>();
                BattleView.DevRedraw();
                return (ok ? "对：" : "不对：") + say;
            });
            CheatStep("cheat-god", "按无敌，挨 999 点利器、再打出流血", b =>
            {
                Cheats.DevForce = true;
                BattleView.DevRedraw();
                BattleView.DevCheatToggle(true);
                Unit p = b.Player;
                int hp = p.Hp;
                b.DevStrike(p, 999);
                b.DevSetPlayerBleed(true);
                bool ok = b.CheatGod && !p.Down && p.Hp == hp && p.Pain == 0 && !BleedState.Now(p.States) && !b.IsOver;
                return (ok ? "对：" : "不对：") + "按钮 [" + BattleView.DevCheatButtons() + "]，生命 " + hp + " → " + p.Hp + "，疼 " + p.Pain + "，流血 " + BleedState.Now(p.States) + "，倒下 " + p.Down;
            });
            CheatStep("cheat-god-off", "再按一下关掉，挨 30 点", b =>
            {
                BattleView.DevCheatToggle(true);
                Unit p = b.Player;
                int hp = p.Hp, soak = 0;
                p.Luck = 0;
                b.DevStrike(p, 30);
                bool ok = !b.CheatGod && (p.Hp < hp || p.Pain > soak);
                return (ok ? "对：" : "不对：") + "生命 " + hp + " → " + p.Hp + "，疼 " + p.Pain;
            });
            CheatStep("cheat-oneshot-off", "秒杀关着：我方打敌人 1 点，他不倒", b =>
            {
                Unit u = CheatFoe(b);
                if (u == null) return "不对：房里没有站着的敌人";
                int hp = u.Hp;
                b.DevStrikeAsPlayer(u, 1);
                return (!u.Down ? "对：" : "不对：") + "敌人 " + u.Id + " 生命 " + hp + " → " + u.Hp;
            });
            CheatStep("cheat-oneshot", "按秒杀：我方打敌人 1 点，他倒", b =>
            {
                BattleView.DevCheatToggle(false);
                Unit u = CheatFoe(b);
                if (u == null) return "不对：房里没有站着的敌人";
                int hp = u.Hp;
                b.DevStrikeAsPlayer(u, 1);
                bool ok = b.CheatOneShot && u.Down && u.Hp == 0;
                string btn = BattleView.DevCheatButtons();
                Cheats.God = Cheats.OneShot = false;
                Cheats.DevForce = false;
                Cheats.Apply(b);
                return (ok ? "对：" : "不对：") + "按钮 [" + btn + "]，敌人 " + u.Id + " 生命 " + hp + " → " + u.Hp + "，倒下 " + u.Down;
            });
        }
    }
}
#endif
