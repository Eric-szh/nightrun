#if !NR_RELEASE
using System;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static int FcMode(int mode)
        {
            var f = ModHelper.Lookup<Func<int, int>>(SxMod, "sample_commander");
            return f == null ? -2 : f(mode);
        }

        private static bool FcAnswer(bool good)
        {
            var f = ModHelper.Lookup<Func<bool, bool>>(SxMod, "sample_answer");
            return f != null && f(good);
        }


        private static bool FcTurn(int mode, bool play)
        {
            Battle b; Unit z;
            if (!FxReady(out b, out z)) return false;
            if (FcMode(mode) == -2) return Fail("测试小 mod 是旧的（先跑 tools\\install_testkit.ps1）");
            z.Mood = Mood.Hostile;
            if (z.Intent.Card != CardKind.Walk) { z.Cards = null; z.Intent = new Intent { Kind = IntentKind.Wait }; }
            b.Player.Hp = b.Player.MaxHp;
            if (!BattleView.DevDo(BattleAction.EndTurn())) return Fail("结束不了回合");
            if (!play) BattleView.DevSettle();
            return true;
        }

        private static string FcWalks(string what)
        {
            Battle b; Unit z;
            if (!FxReady(out b, out z)) return "不对：" + _why;
            int cell = FcMode(-1);
            bool ok = !b.FoesThinking() && !BattleView.DevThinking && z.Intent.Card == CardKind.Walk && z.Intent.Dest.X * 100 + z.Intent.Dest.Y == cell;
            return FxLine(ok, what + "：亮的 " + z.Intent.Card + " 去 " + z.Intent.Dest + "，叫它去 " + cell + "，小卡：" + BattleView.DevCardText(z).Replace("\n", " / "));
        }

        private static string FcOwn(string what)
        {
            Battle b; Unit z;
            if (!FxReady(out b, out z)) return "不对：" + _why;
            return FxLine(!b.FoesThinking() && !BattleView.DevThinking && z.Intent.Card != CardKind.Walk && z.Intent.Card != CardKind.None, what + "：照自己的打，亮的 " + z.Intent.Card);
        }


        private static void FcWait(string slug, int mode, string name, string look)
        {
            Pk(slug + "-go", name, () => FcTurn(mode, true), new Till { What = "停下来等回复", Ok = () => BattleView.DevThinkingText != "" });
            if (mode == 3) return;
            Func<string> check = () =>
            {
                Battle b = Cur();
                string says = BattleView.DevThinkingText;
                bool shut = b.Quote(BattleAction.EndTurn()).Why == "thinking";
                return FxLine(b.FoesThinking() && shut && says.Contains(SxMod), "条上：" + says + "，别的动作不收 " + shut);
            };
            FcShow(slug, name, look, check);
        }

        private static void FcGoesOn(string slug, string name, Func<bool> act, Func<string> check, string look)
        {
            Pk(slug + "-go", name, act, new Till { What = "接着往下走", Ok = () => !BattleView.DevPlaying });
            FcShow(slug, name, look, check);
        }

        private static void FcShow(string slug, string name, string look, Func<string> check)
        {
            if (look == "") MCheck(slug, name, check);
            else _steps.Add(new Step { Slug = slug, Name = name, Look = look, Stage = () => true, Check = check });
        }

        private static void AddFoeCommandSteps()
        {
            _room = "foe-command";
            Pos went = default(Pos);
            _steps.Add(new Step
            {
                Slug = "fc-walk", Name = "当场给指令：僵尸亮“走位”，指着它", Pause = 1.5f,
                Look = "头顶是走路的图标；说明写“走位”；地上标出它要去的那一格",
                Stage = () =>
                {
                    if (!FxRegister(1)) return false;
                    FcMode(1);
                    if (!FxEnter() || !FcTurn(1, false)) return false;
                    Unit z = FxZombie(Cur());
                    went = z.Intent.Dest;
                    BattleView.DevReset();
                    BattleView.DevHover(z.Pos.X, z.Pos.Y);
                    return true;
                },
                Check = () => FcWalks("当场给的"),
            });
            FcWait("fc-wait", 2, "下一回合要等回复：停下来等", "上方一条写着敌人在决策、模组名和秒数；僵尸头上是“……”；沙漏按钮写“跳过等待”；字没叠、没出框");
            MCheck("fc-went", "等的时候：上一回合叫它去的那一格，它真走到了", () =>
            {
                Unit z = FxZombie(Cur());
                return FxLine(z.Pos == went && Cur().Player.Hp == Cur().Player.MaxHp, "该在 " + went + "，在 " + z.Pos + "，你的生命 " + Cur().Player.Hp);
            });
            FcGoesOn("fc-answer", "回复到了：照指令走", () => FcAnswer(true) || Fail("没人在等"), () => FcWalks("等回来的"), "条没了，僵尸头上换成走路的图标，按钮变回“结束”");
            FcWait("fc-wait2", 2, "再等一次", "");
            FcGoesOn("fc-skip", "点“跳过等待”：照自己的打", () => { BattleView.DevSkipWait(); return true; }, () => FcOwn("点了跳过"), "条没了，僵尸头上是它自己抽的卡");
            FcWait("fc-late", 3, "只等 1 秒的", "");
            FcGoesOn("fc-timeout", "到点没回：照自己的打，晚到的不算", () => true, () => { FcAnswer(true); return FcOwn("到点了，晚回的不算"); }, "");
            FcWait("fc-wait3", 2, "再等一次，这次回一份坏的", "");
            FcGoesOn("fc-bad", "回来的不是指令：照自己的打", () => FcAnswer(false) || Fail("没人在等"), () => FcOwn("坏的回复"), "");
            FcWait("fc-wait4", 2, "再等一次，这次离开房间", "");
            MCheck("fc-leave", "等到一半离开、再回复，不出错；重进照常", () =>
            {
                RunSession.DevAbandonRoom();
                bool late = FcAnswer(true);
                if (!FxRegister(1) || !FxEnter() || !FcTurn(0, false)) return "不对：" + _why;
                return FcOwn("离开后才回（有人等过 " + late + "），重进、不指挥了");
            });
            MCheck("fc-clean", "收尾：拿掉样板", () => { FcMode(0); return FxRegister(0) ? "对：拿掉了" : "不对：" + _why; });
        }
    }
}
#endif
