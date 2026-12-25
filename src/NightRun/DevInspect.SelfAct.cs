#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{
    using Row = Dictionary<string, object>;





    internal static partial class DevInspect
    {
        private const string SelfMod = "nr_dev_self";

        private static int _slMode, _slHp, _slRound;
        private static Unit _slDog, _slFoe;
        private static Pos _slFrom;
        private static Action<object> _slReply;
        private static object _slStep;

        private static readonly LayoutEntry SelfRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "自己行动", Slug = "ally-self-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "..............",
                "..............",
                "........t.....",
                "..............",
                "..............",
                "..............",
                "P.............",
                "..............")
        };

        private static void SlRegister()
        {
            var ally = (Action<string, string, Row>)GunApi.Lookup("register_ally");
            var act = (Action<string, string, Row, Action<Row>>)GunApi.Lookup("register_action");
            ally(SelfMod, "dog", new Row
            {
                { "name", "nightrun.battle.unit_carrier" }, { "picture", "nr_scav" }, { "hp", 40 }, { "ap", 3 }, { "move", 2 }, { "control", "self" },
                { "brain", (Func<Row, object>)SlBrain },
                { "plan", (Func<Row, object>)(at => "nightrun.battle.btn_attack") }
            });
            act(SelfMod, "bite", new Row { { "name", "nightrun.battle.btn_attack" }, { "who", "dog" }, { "pick", "unit" }, { "range", 1 } },
                ctx => ((Func<Row, Row>)ctx["lose_hp"])(new Row { { "target", ctx["target"] }, { "amount", 1 } }));
        }


        private sealed class SlBroken : Exception { public SlBroken() : base("测试：脑子坏了") { } }

        private static object SlBrain(Row at)
        {
            if (_slMode == 2) throw new SlBroken();
            object step = SlHunt(at);
            if (_slMode == 0 || step == null) return step;
            _slStep = step;
            _slReply = ((Func<int, Action<object>>)at["later"])(8);
            return null;
        }


        private static object SlHunt(Row at)
        {
            Row bite = ((Row[])at["acts"]).FirstOrDefault(a => (string)a["act"] == "bite");
            if (bite != null) return bite;
            Row foe = ((Row[])at["units"]).FirstOrDefault(u => !(bool)u["ours"] && !(bool)u["down"]);
            var moves = (Row[])at["moves"];
            if (foe == null || moves.Length == 0) return null;
            Func<Row, int> far = c => Math.Abs(Convert.ToInt32(foe["x"]) - Convert.ToInt32(c["x"])) + Math.Abs(Convert.ToInt32(foe["y"]) - Convert.ToInt32(c["y"]));
            return moves.OrderBy(m => far((Row)m["move"])).First();
        }


        private static bool SlTurn(int mode, bool act = false)
        {
            Battle b = Cur();
            if (b == null || b.IsOver || _slDog == null) return Fail("房间没了");
            _slMode = mode;
            _slReply = null;
            _slFoe.Mood = Mood.Hostile;
            _slFoe.StunTurns = 0;
            ForceCard(b, _slFoe, CardKind.Pursue);
            _slFoe.StunTurns = act ? 0 : 9;
            b.Hero.Hp = b.Hero.MaxHp;
            _slHp = _slFoe.Hp; _slRound = b.Round; BattleView.DevBannerSaid = ""; _slFrom = _slDog.Pos;
            return BattleView.DevDo(BattleAction.EndTurn()) || Fail("结束不了回合");
        }

        private static void SlCheck(string slug, string name, string look, Func<Battle, string> bad)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Stage = () => Cur() != null,
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string s = bad(b);
                    return (s == "" ? "对：" : "不对：" + s.Substring(1) + "；") + "他在 " + _slDog.Pos + "，敌人 " + _slHp + " → " + _slFoe.Hp + "，第 " + b.Round + " 回合，横幅 " + BattleView.DevBannerSaid + "，条上 " + BattleView.DevThinkingText;
                }
            });
        }

        private static readonly Till SlDone = new Till { What = "播完这一回合", Ok = () => !BattleView.DevPlaying };
        private static readonly Till SlHeld = new Till { What = "停下来等回复", Ok = () => BattleView.DevThinkingText != "" };

        private static string SlNext(Battle b)
        {
            return MtWant("没轮到下一回合", b.Round == _slRound + 1 && !b.FoesThinking() && !BattleView.DevPlaying);
        }

        private static void AddSelfActSteps()
        {
            ModRegistry.Remove(SelfMod);
            SlRegister();
            PeekEnter(SelfRoom, "友方自己行动");
            _steps.Add(new Step
            {
                Slug = "ally-self-go", Name = "点结束：他自己走过去咬，再轮到敌人", Look = "先看见他走过去、敌人掉血，之后才出“敌人回合”横幅，再出“你的回合”",
                Frames = 16, IntervalMs = 200,
                Stage = () =>
                {
                    Battle b = Cur();
                    string why;
                    BattleView.DevReset();
                    _slFoe = At(b, 8, 4);
                    if (_slFoe == null) return Fail("没有敌人");
                    _slDog = AllyRules.Place(b, SelfMod + ":dog", new Pos(5, 6), out why);
                    if (_slDog == null) return Fail("友方没放下：" + why);
                    BattleView.DevRedraw();
                    return true;
                },
                Act = () => SlTurn(0, true)
            });
            WaitStep("ally-self-went", "等这一回合播完", SlDone);
            SlCheck("ally-self-bit", "他站在敌人旁边，头顶写着打算", "他挨着敌人，头顶写“攻击”；左下角没有小队栏；敌人掉了血",
                b => SlNext(b) + MtWant("没走到敌人旁边", _slDog.Pos != _slFrom && Math.Max(Math.Abs(_slDog.Pos.X - _slFoe.Pos.X), Math.Abs(_slDog.Pos.Y - _slFoe.Pos.Y)) <= 1)
                    + MtWant("敌人没掉血", _slFoe.Hp < _slHp) + MtWant("横幅不是先敌后你", BattleView.DevBannerSaid == "敌你")
                    + MtWant("没记打算", AllyRules.Plan(_slDog) != null) + MtWant("他进了小队栏", BattleView.DevSquadLine.StartsWith("栏 0 格")));
            Pk("ally-self-hold", "下一回合要等回复", () => SlTurn(1), SlHeld);
            SlCheck("ally-self-wait", "停下来等：条上写的是友方", "上方一条写着友方在想、模组名和秒数；敌人头上还是原来的意图，不是“……”；沙漏按钮写“跳过等待”；还没出“敌人回合”",
                b => MtWant("没停住", b.FriendsThinking() && b.Quote(BattleAction.EndTurn()).Why == "thinking") + MtWant("条上没写模组名", BattleView.DevThinkingText.Contains(SelfMod))
                    + MtWant("先出了横幅", BattleView.DevBannerSaid == "") + MtWant("敌人头上空了", BattleView.DevHeadIcon(_slFoe) != "") + MtWant("还没回就动了", _slFoe.Hp == _slHp));
            Pk("ally-self-reply", "回复到了：接着做，做完一步再问又停一次",
                () => { Action<object> r = _slReply; if (r == null) return Fail("没人在等"); _slReply = null; r(_slStep); return true; },
                new Till { What = "做完一步又停下来", Ok = () => _slReply != null && BattleView.DevThinkingText != "" });
            SlCheck("ally-self-again", "回来的那一口咬了，第二步还在等", "敌人掉了血；条还在",
                b => MtWant("没停住", b.FriendsThinking()) + MtWant("没咬", _slFoe.Hp == _slHp - 1));
            Pk("ally-self-skip", "点“跳过等待”", () => { BattleView.DevSkipWait(); return true; }, SlDone);
            SlCheck("ally-self-skipped", "跳过以后轮到下一回合", "条没了，按钮变回“结束”；敌人只掉了刚才那一口",
                b => SlNext(b) + MtWant("跳过了还在咬", _slFoe.Hp == _slHp - 1) + MtWant("该只出一条你的回合", BattleView.DevBannerSaid == "你"));
            Pk("ally-self-bad", "函数出错的一回合", () => SlTurn(2), SlDone);
            SlCheck("ally-self-off", "出错：站着，回合照走", "他没动，敌人没掉血，照常轮到你",
                b => SlNext(b) + MtWant("他动了", _slDog.Pos == _slFrom && _slFoe.Hp == _slHp));
            _steps.Add(new Step { Slug = "ally-self-out", Name = "撤掉登记", Shot = false, Stage = () => { ModRegistry.Remove(SelfMod); _slDog = _slFoe = null; _slReply = null; return true; } });
        }
    }
}
#endif
