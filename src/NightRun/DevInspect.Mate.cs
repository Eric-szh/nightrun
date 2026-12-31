#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private const string MateMod = "nr_dev_post";
        private static Unit _mateU, _mateFoe, _mateBad, _mateWide;
        private static string _mateBefore, _mateTip;
        private static int _mateLog, _mateHp, _mateAsks, _mateTurns;


        private static string MtYou(Battle b)
        {
            Rect? bar = BattleView.DevMeBarRect();
            return "头顶[" + BattleView.DevHeadNames(b.Hero) + "] 血条[" + BattleView.DevMeHpText + "] 点数 " + BattleView.DevMeApLit
                + " 条在 " + (bar.HasValue ? Mathf.RoundToInt(bar.Value.x) + "," + Mathf.RoundToInt(bar.Value.y) : "没画")
                + " 状态[" + Plain(BattleView.DevTags) + "] 称呼[" + Plain(BattleView.DevNameOf(b.Hero.Id)) + "]";
        }



        private static void MtRegister()
        {
            var ally = (Action<string, string, Dictionary<string, object>>)GunApi.Lookup("register_ally");
            Func<Dictionary<string, object>, object> boom = at => { throw new InvalidOperationException("检查：故意出错"); };
            ally(MateMod, "post", new Dictionary<string, object>
            {
                { "name", "nightrun.battle.unit_carrier" }, { "desc", "nightrun:nightrun.battle.desc_carrier" }, { "hp", 40 }, { "ap", 1 }, { "eats", new[] { "bleed", "hobble" } },
                { "picture", (Func<Dictionary<string, object>, object>)(at => "nr_scav") },
                { "head", (Func<Dictionary<string, object>, object>)(at => { _mateAsks++; return new object[] { "nightrun.status.turns_left", _mateTurns }; }) },
                { "tip", (Func<Dictionary<string, object>, object>)(at => new object[] { "nightrun.status.turns_left_in_room", 4 }) }
            });
            ally(MateMod, "wide", new Dictionary<string, object>
            {
                { "name", "nightrun.battle.desc_carrier" }, { "picture", "nr_scav" }, { "hp", 10 }, { "head", new object[] { "nightrun.status.turns_left_in_room", 12 } }
            });
            ally(MateMod, "broken", new Dictionary<string, object>
            {
                { "name", "nightrun.battle.unit_scav" }, { "icon", "nr_rat" }, { "picture", boom }, { "head", boom }, { "tip", boom }
            });
        }


        private static string MtWide(Unit wide)
        {
            string tip = Plain(BattleView.DevHoverInfo), name = Plain(BattleView.DevNameOf(wide.Id)), bad = "";
            bad += MtWant("说明框里没有 " + name + "：" + tip.Replace("\n", " / "), tip.Replace("\n", "").Contains(name));
            Rect? r = BattleView.DevHoverBoxRect;
            bad += MtWant("说明框没画或出了战斗画面", r.HasValue && BattleView.DevTipInside(r.Value));
            foreach (string l in BattleView.DevTipWraps) if (l.StartsWith("掉字") || l.StartsWith("拆词")) bad += "；" + l;
            return (bad == "" ? "对：" : "不对：" + bad.Substring(1) + "；") + tip.Replace("\n", " / ");
        }

        private static void MtUnregister()
        {
            ModRegistry.Remove(MateMod);
            _mateU = _mateFoe = _mateBad = _mateWide = null;
        }

        private static string MtWant(string what, bool ok) { return ok ? "" : "；" + what; }


        private static string MtCheck(Battle b)
        {
            string mate = Plain(BattleView.DevNameOf(_mateU.Id)), you = MtYou(b), bad = "";
            bad += MtWant("你的几样变了：" + _mateBefore + " → " + you, you == _mateBefore);
            bad += MtWant("木桩叫“" + mate + "”", mate.Contains(Loc.T("nightrun.battle.unit_carrier")) && mate != Plain(BattleView.DevNameOf(b.Hero.Id)));
            Rect? mine = BattleView.DevBarRect(b.Hero), its = BattleView.DevBarRect(_mateU);
            bad += MtWant("木桩头上没有血条，或和你的叠着", mine.HasValue && its.HasValue && !mine.Value.Overlaps(its.Value));
            bad += MtWant("木桩的图 " + BattleView.DevAllyPicture(_mateU) + "、头顶小字 " + BattleView.DevAllyTag(_mateU),
                BattleView.DevAllyPicture(_mateU) == "nr_scav" && BattleView.DevAllyTag(_mateU) == Loc.T("nightrun.status.turns_left", _mateTurns));
            int asked = _mateAsks;
            for (int x = 1; x < 6; x++) BattleView.DevHover(x, 1);
            bad += MtWant("鼠标挪几格，作者的函数又被问了 " + (_mateAsks - asked) + " 次", _mateAsks == asked);
            BattleView.DevRedraw();
            bad += MtWant("重画一次，作者的函数问了 " + (_mateAsks - asked) + " 次", _mateAsks == asked + 1);
            string marks = BattleView.DevHeadNames(_mateU);
            bad += MtWant("木桩头上画着你的流血：" + marks, !marks.Contains(Plain(Loc.T("nightrun.status.bleed"))));
            BattleView.DevHover(_mateU.Pos.X, _mateU.Pos.Y);
            string tip = Plain(BattleView.DevHoverInfo);
            bad += MtWant("木桩的说明框：" + tip.Replace("\n", " / "), tip.Contains(mate) && tip.Contains(_mateU.Hp + "/" + _mateU.MaxHp)
                && tip.Contains(Plain(Loc.T("nightrun.battle.desc_carrier"))) && tip.Contains(Plain(Loc.T("nightrun.status.turns_left_in_room", 4)))
                && tip.Contains(Loc.T("nightrun.card.status_hobbled")) && !tip.Contains(Loc.T("nightrun.status.bleed")));
            BattleView.DevHover(_mateFoe.Pos.X, _mateFoe.Pos.Y);
            string foe = Plain(BattleView.DevHoverInfo), card = Plain(BattleView.DevCardText(_mateFoe));
            bad += MtWant("小偷的说明框没写打的是木桩：" + foe.Replace("\n", " / "), foe.Contains(Plain(Loc.T("nightrun.battle.et_shot_ally", mate))));
            bad += MtWant("小偷的意图卡没写木桩：" + card.Replace("\n", " / "), card.Contains(Plain(Loc.T("nightrun.card.tip_hits_ally", mate))));
            bad += MtWant("你脚下描了红框，他打的是木桩", !BattleView.DevYouFramed);
            string his = Plain(BattleView.DevLineOf(new BattleEvent { Type = NightRun.Rules.EventType.ShotHit, UnitId = _mateU.Id, TargetId = _mateFoe.Id }));
            string yours = Plain(BattleView.DevLineOf(new BattleEvent { Type = NightRun.Rules.EventType.ShotHit, UnitId = b.Hero.Id, TargetId = _mateFoe.Id }));
            bad += MtWant("记录分不出谁开的枪：" + his + " | " + yours, his.Contains(mate) && !yours.Contains(mate) && his.EndsWith(yours));
            _note = you + "；木桩 " + mate + "；说明框 '" + foe.Replace("\n", " / ") + "'；卡 '" + card.Replace("\n", " / ") + "'；记录 '" + his + "'";
            return (bad == "" ? "对：" : "不对：" + bad.Substring(1) + "；") + _note;
        }

        private static void AddMateSteps()
        {
            MtUnregister();
            MtRegister();
            _mateTurns = 3;
            _steps.Add(new Step
            {
                Slug = "mate-in", Name = "木桩站在你和拿枪的小偷中间，正在操控的是你", Look = "你头顶是你的血条、行动点条和流血；木桩借拾荒客的图、叫“搬运工1”，头顶是自己的血条和“剩余 3 回合”；瞄准线、红框指着木桩，不指你",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _mateFoe = EtPut(b, new Pos(11, 3), (id, p) => Enemies.GunThief(id, p, b.Cfg, Enemies.Nestfire(b.Cfg), new Rng(5)));
                    b.Player.States.Put(new BleedState(true, 0));
                    b.Player.AP = 2; b.Player.Hp = Math.Max(1, b.Player.MaxHp - 13);
                    ForceCard(b, _mateFoe, CardKind.SteadyFire);
                    BattleView.DevRedraw();
                    _mateBefore = MtYou(b);
                    string why;
                    _mateU = AllyRules.Place(b, MateMod + ":post", new Pos(8, 3), out why);
                    if (_mateU == null) return Fail("木桩没放下：" + why);
                    _mateU.AP = 1; _mateU.Hp = 31; _mateU.HobbledRound = b.Round;
                    ForceCard(b, _mateFoe, CardKind.SteadyFire);
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateFoe.Pos.X, _mateFoe.Pos.Y);
                    return true;
                },
                Check = () => { Battle b = Cur(); return b == null ? "不对：房间没了" : MtCheck(b); }
            });
            _steps.Add(new Step
            {
                Slug = "mate-control", Name = "把正在操控的换成木桩", Look = "你头顶的条和流血还在你头上、数没变；木桩头顶没有多出你的条；鼠标指着木桩，说明框是木桩的",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateU == null) return Fail("上一步没摆出木桩");
                    b.Player = _mateU;
                    _mateTurns = 2;
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateU.Pos.X, _mateU.Pos.Y);
                    return true;
                },
                Check = () => { Battle b = Cur(); return b == null ? "不对：房间没了" : MtCheck(b); }
            });
            _steps.Add(new Step
            {
                Slug = "mate-both", Name = "小偷锁一片，同时盖住你和木桩", Look = "你和木桩脚下都有红框；意图小卡最底下说“你”；说明框的数是木桩的，末尾补一句会打到你",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateU == null) return Fail("上一步没摆出木桩");
                    b.Player = b.Hero;
                    _mateU.Pos = new Pos(7, 3); _mateFoe.Pos = new Pos(10, 3);
                    ForceCard(b, _mateFoe, CardKind.Volley);
                    if (_mateFoe.Intent.Kind != IntentKind.Zone || !b.CardHitsAt(_mateFoe, b.Hero.Pos) || !b.CardHitsAt(_mateFoe, _mateU.Pos))
                        return Fail("那一片没有同时打得到两个人：" + _mateFoe.Intent.Kind);
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateFoe.Pos.X, _mateFoe.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string tip = Plain(BattleView.DevHoverInfo), card = Plain(BattleView.DevCardText(_mateFoe)), you = Plain(Loc.T("nightrun.card.tip_hits")), bad = "";
                    bad += MtWant("小卡没说会打到你：" + card.Replace("\n", " / "), card.Contains(you));
                    bad += MtWant("说明框没补会打到你：" + tip.Replace("\n", " / "), tip.Contains(you) && tip.Contains(Plain(BattleView.DevNameOf(_mateU.Id))));
                    bad += MtWant("你脚下没描红框", BattleView.DevYouFramed);
                    return (bad == "" ? "对：" : "不对：" + bad.Substring(1) + "；") + card.Replace("\n", " / ");
                }
            });
            _steps.Add(new Step
            {
                Slug = "mate-broken", Name = "再来一根作者函数全会出错的木桩", Look = "左上多一个人：画登记时写死的小图（老鼠），叫“拾荒客2”，头顶只有血条",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateU == null) return Fail("上一步没摆出木桩");
                    string why;
                    _mateBad = AllyRules.Place(b, MateMod + ":broken", new Pos(4, 1), out why);
                    if (_mateBad == null) return Fail("木桩没放下：" + why);
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateBad.Pos.X, _mateBad.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string tip = Plain(BattleView.DevHoverInfo), name = Plain(BattleView.DevNameOf(_mateBad.Id)), bad = "";
                    bad += MtWant("名字 " + name + "、说明框 " + tip.Replace("\n", " / "), name.Contains(Loc.T("nightrun.battle.unit_scav")) && tip.Contains(name));
                    bad += MtWant("没退回登记的小图：" + BattleView.DevAllyPicture(_mateBad), BattleView.DevAllyPicture(_mateBad) == "nr_rat");
                    bad += MtWant("头顶多了字：" + BattleView.DevAllyTag(_mateBad), BattleView.DevAllyTag(_mateBad) == "");
                    b.Units.Remove(_mateBad);
                    return (bad == "" ? "对：" : "不对：" + bad.Substring(1) + "；") + tip.Replace("\n", " / ");
                }
            });
            _steps.Add(new Step
            {
                Slug = "mate-wide", Name = "两个友方挨着站，右边那个名字和小字都很长", Look = "两人的血条、小字各在自己那一格里，互不压；长的那句缩小或省略；满血 10 点的血条是绿的；说明框里长名字不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateU == null) return Fail("上一步没摆出木桩");
                    string why;
                    _mateWide = AllyRules.Place(b, MateMod + ":wide", new Pos(_mateU.Pos.X + 1, _mateU.Pos.Y), out why);
                    if (_mateWide == null) return Fail("木桩没放下：" + why);
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateWide.Pos.X, _mateWide.Pos.Y);
                    return true;
                },
                Check = () => MtWide(_mateWide)
            });
            _steps.Add(new Step
            {
                Slug = "mate-wide-foe", Name = "小偷冲着名字很长的那个", Look = "说明框“向……射击”的长名字不出框、不压数；瞄准线、红框在他身上",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateWide == null) return Fail("上一步没摆出木桩");
                    ForceCard(b, _mateFoe, CardKind.SteadyFire);
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateFoe.Pos.X, _mateFoe.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string r = MtWide(_mateWide);
                    Cur().Units.Remove(_mateWide);
                    return r;
                }
            });
            _steps.Add(new Step
            {
                Slug = "mate-down", Name = "木桩倒下", Look = "地上一个扁方块，瞄准线、红框改指你；方块头顶没有条、没有图标，身上没写“昏迷”；你那几样照旧",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateU == null) return Fail("上一步没摆出木桩");
                    _mateU.Pos = new Pos(8, 3); _mateFoe.Pos = new Pos(11, 3);
                    _mateU.Hp = 0; _mateU.Down = true;
                    _mateU.States.Put(new BleedState(true, 0));
                    ForceCard(b, _mateFoe, CardKind.SteadyFire);
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateU.Pos.X, _mateU.Pos.Y);
                    _mateTip = Plain(BattleView.DevHoverInfo);
                    BattleView.DevHover(_mateFoe.Pos.X, _mateFoe.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string mate = Plain(BattleView.DevNameOf(_mateU.Id)), marks = BattleView.DevHeadNames(_mateU), tip = _mateTip, you = MtYou(b), bad = "";
                    string line = Plain(BattleView.DevLineOf(new BattleEvent { Type = NightRun.Rules.EventType.PlayerDown, UnitId = _mateU.Id }));
                    bad += MtWant("记录写成“" + line + "”", line == Plain(Loc.T("nightrun.log.unit_down", mate)));
                    bad += MtWant("倒下了头顶还挂着：" + marks, marks == "");
                    bad += MtWant("说明框：" + tip, tip.Contains(mate) && !tip.Contains(Loc.T("nightrun.battle.body_ko")));
                    bad += MtWant("你的几样变了：" + _mateBefore + " → " + you, you == _mateBefore);
                    bad += MtWant("木桩倒了，小偷没改成冲着你", BattleView.DevYouFramed && Plain(BattleView.DevHoverInfo).Contains(Plain(Loc.T("nightrun.battle.et_shot"))));
                    _mateU.Hp = 31; _mateU.Down = false; _mateU.States.Drop<BleedState>();
                    return (bad == "" ? "对：" : "不对：" + bad.Substring(1) + "；") + line + "；" + tip;
                }
            });
            _steps.Add(new Step
            {
                Slug = "mate-turn", Name = "换回你，过一个敌人回合：他朝木桩开枪", Look = "", Shot = false, Pause = 6f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateU == null) return Fail("上一步没摆出木桩");
                    b.Player = b.Hero;
                    b.Hero.States.Drop<BleedState>();
                    _mateFoe.Gun.Weapon.JamPermille = 0;
                    BattleView.DevRedraw();
                    _mateLog = BattleView.DevLogCount; _mateHp = b.Hero.Hp;
                    BattleView.DevDo(BattleAction.EndTurn());
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "mate-out", Name = "看记录写的是木桩；再把木桩拿走", Look = "场上只剩你和小偷，你头顶的条照旧，瞄准线指着你",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _mateU == null) return Fail("上一步没摆出木桩");
                    string mate = Plain(BattleView.DevNameOf(_mateU.Id)), bad = "";
                    bad += MtWant("过了敌人回合，记录里没提木桩", BattleView.DevLogSince(_mateLog, mate));
                    bad += MtWant("打木桩的一枪掉了你的血 " + _mateHp + " → " + b.Hero.Hp, b.Hero.Hp == _mateHp);
                    bad += MtWant("还在播", !BattleView.DevPlaying);
                    b.Units.Remove(_mateU);
                    ModRegistry.Remove(MateMod);
                    if (!Ready(b)) return false;
                    b.Player.States.Put(new BleedState(true, 0));
                    b.Player.AP = 2; b.Player.Hp = Math.Max(1, b.Player.MaxHp - 13);
                    ForceCard(b, _mateFoe, CardKind.SteadyFire);
                    BattleView.DevRedraw();
                    BattleView.DevHover(_mateFoe.Pos.X, _mateFoe.Pos.Y);
                    string you = MtYou(b);
                    bad += MtWant("拿走以后和没塞之前不一样：" + _mateBefore + " → " + you, you == _mateBefore);
                    bad += MtWant("说明框没换回“你”", Plain(BattleView.DevHoverInfo).Contains(Loc.T("nightrun.battle.et_shot")));
                    _mateBefore = bad;
                    _note = you;
                    return true;
                },
                Check = () => (string.IsNullOrEmpty(_mateBefore) ? "对：" : "不对：" + _mateBefore.Substring(1) + "；") + _note
            });
        }
    }
}
#endif
