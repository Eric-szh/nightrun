#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string SquadMod = "nr_dev_squad";
        private static Unit _sqMate, _sqFoe, _sqHolder;
        private static IntentKind _sqWas;
        private static string _sqBad;

        private static readonly LayoutEntry SquadRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "换人操控", Slug = "ally-room", Kind = RoomKind.Clear, Danger = 1,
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

        private static void SqRegister()
        {
            var ally = (Action<string, string, Dictionary<string, object>>)GunApi.Lookup("register_ally");
            var act = (Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>)GunApi.Lookup("register_action");
            ally(SquadMod, "turret", new Dictionary<string, object>
            {
                { "name", "nightrun.battle.unit_carrier" }, { "picture", "nr_scav" }, { "hp", 40 }, { "ap", 3 }, { "move", 2 }, { "control", "player" },
                { "tip", new object[] { "nightrun.status.turns_left_in_room", 4 } }
            });
            act(SquadMod, "shake", new Dictionary<string, object> { { "name", "nightrun.skill.breathe" }, { "who", "turret" } },
                ctx => ((Func<Dictionary<string, object>, Dictionary<string, object>>)ctx["lose_hp"])(new Dictionary<string, object> { { "amount", 1 } }));
            act(SquadMod, "zap", new Dictionary<string, object>
            {
                { "name", "nightrun.battle.btn_attack" }, { "who", "turret" }, { "pick", "unit" }, { "range", 12 },
                { "cells", (Func<Dictionary<string, object>, object>)(at => { var t = (Dictionary<string, object>)at["target"]; return new object[] { new Dictionary<string, object> { { "x", t["x"] }, { "y", t["y"] } } }; }) }
            }, ctx => ((Func<Dictionary<string, object>, Dictionary<string, object>>)ctx["lose_hp"])(new Dictionary<string, object> { { "target", ctx["target"] }, { "amount", 2 } }));

            ally(SquadMod, "holder", new Dictionary<string, object> { { "name", "nightrun.battle.unit_carrier" }, { "picture", "nr_scav" }, { "hp", 40 }, { "ap", 3 }, { "move", 2 }, { "control", "player" } });
            act(SquadMod, "hold", new Dictionary<string, object> { { "name", "nightrun.battle.btn_attack" }, { "who", "holder" }, { "pick", "unit" }, { "range", 1 }, { "ap", 1 } },
                ctx => ((Func<Dictionary<string, object>, Dictionary<string, object>>)ctx["hold"])(new Dictionary<string, object> { { "target", ctx["target"] }, { "turns", 2 } }));
            act(SquadMod, "release", new Dictionary<string, object> { { "name", "nightrun.skill.breathe" }, { "who", "holder" }, { "ap", 0 } },
                ctx => ((Func<Dictionary<string, object>, Dictionary<string, object>>)ctx["release"])(new Dictionary<string, object>()));
            ((Action<string, string, Dictionary<string, object>, Func<Dictionary<string, object>, object>>)GunApi.Lookup("register_hold_rule"))(SquadMod, "break", new Dictionary<string, object>(), at => "break");
        }

        private static void SqUnregister()
        {
            ModRegistry.Remove(SquadMod);
            _sqMate = _sqFoe = _sqHolder = null;
        }

        private static void SqStep(string slug, string name, string look, Func<Battle, bool> stage, Func<Battle, string> bad, bool shot = true)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Shot = shot,
                Stage = () => { Battle b = Cur(); return b != null && !b.IsOver && stage(b); },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    _sqBad = bad(b);
                    return (_sqBad == "" ? "对：" : "不对：" + _sqBad.Substring(1) + "；") + BattleView.DevSquadLine;
                }
            });
        }

        private static void AddSquadSteps()
        {
            SqUnregister();
            SqRegister();
            PeekEnter(SquadRoom, "换人操控");
            SqStep("ally-none", "场上只有主角", "地图左下角没有小队栏，脚下没有框，底栏照旧",
                b => { BattleView.DevReset(); _sqFoe = At(b, 8, 4); BattleView.DevRedraw(); return _sqFoe != null; },
                b => MtWant("画了小队栏或底栏换了", BattleView.DevSquadLine.StartsWith("栏 0 格；操控 0；余量 0,0")));
            SqStep("ally-in", "放下一个能操控的友方", "左下角两格小队栏，主角在前、框着；标题写主角的名字、生命、行动点；友方血条下面一条细的行动点",
                b =>
                {
                    string why;
                    _sqMate = AllyRules.Place(b, SquadMod + ":turret", new Pos(2, 8), out why, ap: 3);
                    if (_sqMate == null) return Fail("友方没放下：" + why);
                    BattleView.DevSquadStale();
                    BattleView.DevHover(_sqMate.Pos.X, _sqMate.Pos.Y);
                    return true;
                },
                b => MtWant("小队栏不是两格", BattleView.DevSquadLine.StartsWith("栏 2 格；操控 0；"))
                    + MtWant("说明框没写左键操控：" + Plain(BattleView.DevHoverInfo), Plain(BattleView.DevHoverInfo).Contains(Loc.T("nightrun.battle.tip_control"))));
            SqStep("ally-pick", "左键点地图上的友方", "脚下的框挪到友方；底栏是移动和他的两个按钮，攻击、瞄准、技能组没了；右栏是他的",
                b => { BattleView.DevHover(0, 0); BattleView.DevClick(_sqMate.Pos.X, _sqMate.Pos.Y, false); return true; },
                b => MtWant("没换过去", b.Player == _sqMate) + MtWant("换人花了点", b.Hero.AP == b.Cfg.ActionPoints && _sqMate.AP == 3)
                    + MtWant("底栏不对", BattleView.DevSquadLine.Contains("主角钮 关；他的按钮 2")));
            SqStep("ally-move", "右键两下让他走一格", "友方走到右边一格，撤销按钮亮着",
                b => { BattleView.DevClick(3, 8, true); BattleView.DevClick(3, 8, true); return true; },
                b => MtWant("没走到", _sqMate.Pos == new Pos(3, 8)) + MtWant("撤销点不了", b.CanUndoMove));
            SqStep("ally-undo", "换回主角再撤销", "撤的是友方那一步，框回到友方",
                b => { BattleView.DevClick(b.Hero.Pos.X, b.Hero.Pos.Y, false); bool swapped = b.Player == b.Hero; BattleView.DevUndo(); return swapped || Fail("点主角没换回来"); },
                b => MtWant("没撤回去", _sqMate.Pos == new Pos(2, 8)) + MtWant("没选中撤的那个", b.Player == _sqMate));
            SqStep("ally-aim", "点要选目标的按钮，再点一下敌人", "敌人那一格亮、盖住的格子涂红，左下写“再次点击以确认”",
                b => { if (!BattleView.DevActPress(SquadMod + ":zap")) return Fail("没有这个按钮"); BattleView.DevClick(_sqFoe.Pos.X, _sqFoe.Pos.Y, false); return true; },
                b => MtWant("没停在等确认", BattleView.DevSquadLine.Contains("选目标 " + SquadMod + ":zap 已选")) + MtWant("还没确认就花了点", _sqMate.AP == 3));
            SqStep("ally-fire", "再点一下敌人确认", "敌人掉血，友方花 1 点",
                b => { _mateHp = _sqFoe.Hp; BattleView.DevClick(_sqFoe.Pos.X, _sqFoe.Pos.Y, false); return true; },
                b => MtWant("敌人没掉血", _sqFoe.Hp < _mateHp) + MtWant("友方没花点 " + _sqMate.AP, _sqMate.AP == 2));

            SqStep("ally-hold-aim", "选好要拖住的敌人、还没确认", "敌人头顶的意图换成挣脱（两边带短线的那个图标），左下写需 2 回合挣脱；脚上还没有铁链",
                b =>
                {
                    string why;
                    _sqHolder = AllyRules.Place(b, SquadMod + ":holder", new Pos(_sqFoe.Pos.X + 1, _sqFoe.Pos.Y), out why, ap: 3);
                    if (_sqHolder == null) return Fail("没放下：" + why);
                    _sqFoe.Hp = _sqFoe.MaxHp; _sqFoe.Mood = Mood.Hostile;
                    b.Replan(_sqFoe);
                    _sqWas = _sqFoe.Intent.Kind;
                    BattleView.DevSquadStale(); BattleView.DevRedraw();
                    BattleView.DevClick(_sqHolder.Pos.X, _sqHolder.Pos.Y, false);
                    if (!BattleView.DevActPress(SquadMod + ":hold")) return Fail("没有拖住这个按钮");
                    BattleView.DevClick(_sqFoe.Pos.X, _sqFoe.Pos.Y, false);
                    return true;
                },
                b => MtWant("头顶没先画挣脱：" + BattleView.DevHeadIcon(_sqFoe), BattleView.DevHeadIcon(_sqFoe).StartsWith("nr_icon_shake"))
                    + MtWant("还没确认就真拖了", _sqFoe.State<PinnedState>() == null && _sqFoe.Intent.Kind == _sqWas && _sqHolder.AP == 3));
            SqStep("ally-hold", "再点一下敌人，拖住", "敌人脚上盖一圈铁链，头顶是挣脱、下面一个被拖住的小标带 ×2；战斗记录写谁拖住了谁；说明框写还需 2 回合",
                b => { BattleView.DevClick(_sqFoe.Pos.X, _sqFoe.Pos.Y, false); BattleView.DevHover(_sqFoe.Pos.X, _sqFoe.Pos.Y); return true; },
                b => MtWant("没拖住", _sqFoe.State<PinnedState>() != null && _sqFoe.Intent.Kind == IntentKind.Struggle)
                    + MtWant("没花点", _sqHolder.AP == 2)
                    + MtWant("说明框没写：" + Plain(BattleView.DevHoverInfo), Plain(BattleView.DevHoverInfo).Contains("2") && Plain(BattleView.DevHoverInfo).Contains(Loc.TN("nightrun.battle.intent_struggle", 2, 2).Substring(0, 2)))
                    + MtWant("战斗记录没写", BattleView.DevLogHas(Loc.T("nightrun.log.gripped_ally", BattleView.DevName(_sqHolder.Id), BattleView.DevName(_sqFoe.Id)))));
            SqStep("ally-release", "主动松开", "铁链和小标没了，头顶换回原来的意图；战斗记录写松开了",
                b => { BattleView.DevHover(0, 0); BattleView.DevClick(_sqHolder.Pos.X, _sqHolder.Pos.Y, false); return BattleView.DevActPress(SquadMod + ":release") || Fail("没有松开这个按钮"); },
                b => MtWant("没松开", _sqFoe.State<PinnedState>() == null) + MtWant("没换回原来的意图 " + _sqFoe.Intent.Kind, _sqFoe.Intent.Kind == _sqWas)
                    + MtWant("头顶还是挣脱", !BattleView.DevHeadIcon(_sqFoe).StartsWith("nr_icon_shake")));
            SqStep("ally-hold-out", "拖人的那个撤下场", "只剩原来那个友方",
                b => { b.DevLoseHp(_sqHolder, 999); BattleView.DevSquadStale(); BattleView.DevRedraw(); BattleView.DevClick(_sqMate.Pos.X, _sqMate.Pos.Y, false); return true; },
                b => MtWant("还在场上", _sqHolder.Down), false);
            SqStep("ally-end", "还有点的时候按结束回合", "左下提示剩几点，小队栏里还有点的两格闪黄框",
                b => { string what; BattleView.KeyAction(KeyBinds.EndTurn, out what); return true; },
                b => MtWant("没有先提醒", BattleView.DevSquadLine.Contains("等确认结束 是") && b.Round == 1));
            SqStep("ally-drag", "把地图往右上拖开", "地图挪开，小队栏底下原来盖住的格子露出来；栏自己不动",
                b => { BattleView.DevCancel(); BattleView.DevPanBy(-3000f, 3000f); return true; },
                b => MtWant("拖不动：" + BattleView.DevSquadLine, BattleView.DevSquadLine.Contains("镜头挪开 是")));
            SqStep("ally-down", "友方倒下（下一回合结束时算）", "框回到主角，小队栏没了，底栏换回来",
                b => { b.DevLoseHp(_sqMate, 999); string what; BattleView.KeyAction(KeyBinds.EndTurn, out what); BattleView.KeyAction(KeyBinds.EndTurn, out what); return true; },
                b => MtWant("没换回主角", b.Player == b.Hero) + MtWant("小队栏还在：" + BattleView.DevSquadLine, BattleView.DevSquadLine.StartsWith("栏 0 格；操控 0；余量 0,0") || BattleView.DevPlaying));
            _steps.Add(new Step { Slug = "ally-out", Name = "撤掉登记", Shot = false, Stage = () => { SqUnregister(); return true; } });
        }
    }
}
#endif
