#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{
    using Row = Dictionary<string, object>;





    internal static partial class DevInspect
    {
        private const string GrpMod = "nr_dev_grp";

        internal static readonly LayoutEntry GrpRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "按钮成组", Slug = "actgroup-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "..............",
                "..............",
                "PC..........t.",
                "..............",
                "..............",
                "..............",
                "..............",
                "..............")
        };


        public static string DevGroupBar(int n, out bool ok)
        {
            ok = RunSession.Current == null;
            if (!ok) return "要在进房之前挂";
            ModRegistry.Remove(GrpMod);
            GrpRegister(n);
            return "挂上测试按钮，技能区按 " + n + " 个摆";
        }

        private static void GrpRegister(int flat = 0)
        {
            var act = (Action<string, string, Row, Action<Row>>)GunApi.Lookup("register_action");
            Action<Row> nothing = ctx => { };
            Func<string, Row> button = name => new Row { { "name", name }, { "who", "hero" }, { "ap", 1 } };

            string[] names = { "nightrun.run.preset_pull", "nightrun.battle.btn_attack", "nightrun.skill.breathe" };
            for (int i = 0; i < 3; i++)
            {
                Row r = button(names[i]);
                r["group"] = "nightrun.run.preset_pull";
                r["place"] = "leave";
                act(GrpMod, "call" + i, r, nothing);
            }
            Row one = button("nightrun.skill.breathe");
            one["place"] = "leave";
            act(GrpMod, "one", one, nothing);
            for (int i = 0; i < 2; i++)
            {
                Row r = button(names[i + 1]);
                r["group"] = "nightrun.battle.btn_attack";
                act(GrpMod, "air" + i, r, nothing);
            }
            act(GrpMod, "lay", new Row { { "name", "nightrun.battle.btn_attack" }, { "who", "hero" }, { "pick", "cell" }, { "ap", 0 } },
                ctx => ((Func<Row, Row>)ctx["lay"])(new Row { { "kind", (int)((Row)ctx["cell"])["y"] < 4 ? "cover" : "mine" }, { "cell", ctx["cell"] } }));
            act(GrpMod, "remove", new Row { { "name", "nightrun.battle.menu_cut" }, { "who", "hero" }, { "pick", "thing" }, { "on", new[] { "box", "mine", "cover" } }, { "ap", 0 } },
                ctx =>
                {
                    var thing = (Row)ctx["thing"];
                    if ((string)thing["kind"] != "box") ((Func<Row, Row>)ctx["lift"])(new Row { { "thing", thing } });
                });

            var state = (Action<string, string, Row>)GunApi.Lookup("register_state");
            state(GrpMod, GrpTall, new Row { { "on", "unit" }, { "ends", "room" } });
            var tiers = new string[16];
            for (int i = 2; i < tiers.Length; i++) tiers[i] = GrpTall;
            if (flat > 0) tiers = new string[flat - 3];
            for (int i = 0; i < tiers.Length; i++)
            {
                Row r = button(names[i % 3]);
                if (tiers[i] != null) r["state"] = tiers[i];
                act(GrpMod, "more" + i, r, nothing);
            }
            act(GrpMod, "grow", new Row { { "name", "nightrun.skill.breathe" }, { "who", "hero" }, { "pick", "thing" }, { "on", "box" }, { "ap", 0 } },
                ctx => ((Func<Row, Row>)ctx["set_state"])(new Row { { "name", GrpTall } }));
        }

        internal static readonly LayoutEntry GrpClickRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "点格子点人", Slug = "actclick-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "..............",
                ".#............",
                "PC..........t.",
                "..............",
                "..............",
                "..............",
                "..............",
                "..............")
        };


        private static void GrpRegisterClicks()
        {
            var act = (Action<string, string, Row, Action<Row>>)GunApi.Lookup("register_action");
            ((Action<string, string, Row>)GunApi.Lookup("register_ally"))(GrpMod, "mate", new Row { { "name", "nightrun.skill.breathe" }, { "picture", "nr_player" }, { "hp", 20 }, { "ap", 1 }, { "control", "player" } });
            act(GrpMod, "hack", new Row { { "name", "nightrun.battle.menu_cut" }, { "who", "hero" }, { "pick", "thing" }, { "on", "cell" }, { "at", new[] { new Row { { "x", 1 }, { "y", 3 } } } }, { "ap", 0 } }, ctx => { });
            act(GrpMod, "patch", new Row { { "name", "nightrun.battle.menu_bandage" }, { "who", "hero" }, { "pick", "thing" }, { "on", "unit" }, { "side", "any" }, { "fallen", true }, { "ap", 0 } }, ctx => { });
            act(GrpMod, "mate_in", new Row { { "name", "nightrun.skill.breathe" }, { "who", "hero" }, { "pick", "near" }, { "ap", 0 } },
                ctx => ((Func<Row, Row>)ctx["place"])(new Row { { "kind", "mate" }, { "cell", ctx["cell"] } }));
            act(GrpMod, "mate_down", new Row { { "name", "nightrun.skill.breathe" }, { "who", "hero" }, { "pick", "unit" }, { "side", "ally" }, { "ap", 0 } },
                ctx => ((Func<Row, Row>)ctx["lose_hp"])(new Row { { "target", ctx["target"] }, { "amount", 999 } }));
        }


        private static void AddActClickSteps()
        {
            ModRegistry.Remove(GrpMod);
            GrpRegisterClicks();
            PeekEnter(GrpClickRoom, "点墙、点人弹小菜单");
            GrpStep("actclick-wall", "点墙上的终端", "墙旁弹小菜单，标题“墙”，一项“剪断”", () => { BattleView.DevClick(1, 3, false); return true; }, "剪断");
            _steps.Add(new Step
            {
                Slug = "actclick-wall-tip", Name = "指着墙", Look = "说明框里墙的说明下面接着按钮的名字",
                Stage = () => { BattleView.DevCloseAll(); BattleView.DevHover(1, 3); return true; },
                Check = () => BattleView.DevHoverInfo.Contains("剪断") ? "对：说明框有按钮名" : "不对：说明框是“" + BattleView.DevHoverInfo + "”"
            });
            GrpStep("actclick-foe", "点远处的敌人", "敌人旁弹小菜单：攻击，和一项变灰写着原因的“包扎”", () => { BattleView.DevHover(-1, -1); BattleView.DevCloseAll(); BattleView.DevClick(12, 4, false); return true; }, "包扎");
            _steps.Add(new Step
            {
                Slug = "actclick-mate-in", Name = "在右边放一个友方", Shot = false,
                Stage = () => { BattleView.DevCloseAll(); return Cur() != null && BattleView.DevDo(BattleAction.Registered(GrpMod + ":mate_in", Cur().Hero.Id, new Pos(0, 5), 0)); }
            });
            WaitStep("actclick-mate-wait", "等演完", SlDone);
            GrpStep("actclick-mate", "点活着的友方", "友方旁弹小菜单：操控排头一项，下面是包扎", () => { BattleView.DevClick(MateAt().X, MateAt().Y, false); return true; }, "操控");
            _steps.Add(new Step
            {
                Slug = "actclick-mate-hurt", Name = "把友方打倒", Shot = false,
                Stage = () => { BattleView.DevCloseAll(); Unit m = Cur().Units.First(u => u.IsAlly && u != Cur().Hero); return BattleView.DevDo(BattleAction.Registered(GrpMod + ":mate_down", Cur().Hero.Id, m.Pos, m.Id)); }
            });
            WaitStep("actclick-down-wait", "等演完", SlDone);
            GrpStep("actclick-down", "点倒下的友方", "倒下的人旁弹小菜单：包扎", () => { BattleView.DevClick(MateAt().X, MateAt().Y, false); return true; }, "包扎");
            _steps.Add(new Step { Slug = "actclick-end", Name = "撤掉这几个按钮", Shot = false, Stage = () => { BattleView.DevReset(); ModRegistry.Remove(GrpMod); return true; } });
        }

        private static Pos MateAt() { return Cur().Units.First(u => u.IsAlly && u != Cur().Hero).Pos; }

        private const string GrpTall = "g8";


        private static void GrpCool(string slug)
        {
            float from = -1f;
            WaitStep(slug, "等按钮认下一次点", new Till
            {
                What = "过四分之一秒",
                Ok = () => { if (from < 0f) from = Time.unscaledTime; return Time.unscaledTime - from > 0.3f; }
            });
        }


        private static void GrpClose(string slug, int i)
        {
            GrpCool(slug + "-cool");
            _steps.Add(new Step { Slug = slug, Name = "再点一次收起", Shot = false, Stage = () => BattleView.DevGroupPress(i), Check = () => BattleView.DevMenuOpen ? "不对：没收起" : "对：收起了" });
        }

        private static string GrpMenu(string want)
        {
            string s = BattleView.DevMenuLabels();
            return (s.Contains(want) ? "对：" : "不对：") + "小菜单里是“" + s + "”";
        }

        private static void GrpStep(string slug, string name, string look, Func<bool> stage, string want)
        {
            _steps.Add(new Step { Slug = slug, Name = name, Look = look, Stage = stage, Check = () => GrpMenu(want) });
        }

        private static float _grpPanFrom;

        private static void AddActGroupSteps()
        {
            ModRegistry.Remove(GrpMod);
            GrpRegister();
            PeekEnter(GrpRoom, "按钮成组和点东西的小菜单");
            _steps.Add(new Step
            {
                Slug = "actgroup-lay", Name = "在脚边放一颗地雷", Shot = false,
                Stage = () => Cur() != null && BattleView.DevDo(BattleAction.Registered(GrpMod + ":lay", Cur().Hero.Id, new Pos(1, 5), 0))
            });
            WaitStep("actgroup-laid", "等演完", SlDone);
            _steps.Add(new Step
            {
                Slug = "actgroup-bar", Name = "底栏：“离开”旁边两个按钮，技能区一个组", Look = "“离开”右边一个组按钮、一个单按钮，不压提示文字；技能区多一个组按钮",
                Stage = () => Cur() != null, Check = () => BattleView.DevNameFitBad()
            });
            GrpStep("actgroup-leave-menu", "点“离开”旁边那一组", "小菜单开在按钮上方，两列三项，不出画面",
                () => BattleView.DevGroupPress(0), "补齐装备");
            GrpClose("actgroup-leave-close", 0);
            GrpCool("actgroup-air-open-cool");
            GrpStep("actgroup-air-menu", "点技能区那一组", "小菜单开在按钮上方，两项", () => BattleView.DevGroupPress(1), "调息");
            GrpClose("actgroup-air-close", 1);
            GrpStep("actgroup-box", "点箱子", "箱子旁弹小菜单：搜索、剪断", () => { BattleView.DevClick(1, 4, false); return true; }, "搜索");
            _steps.Add(new Step
            {
                Slug = "actgroup-cover-lay", Name = "在头顶那格架一块掩体", Shot = false,
                Stage = () => { BattleView.DevCloseAll(); return Cur() != null && BattleView.DevDo(BattleAction.Registered(GrpMod + ":lay", Cur().Hero.Id, new Pos(0, 3), 0)); }
            });
            WaitStep("actgroup-cover-laid", "等演完", SlDone);
            GrpStep("actgroup-cover", "点掩体", "掩体旁弹小菜单：剪断", () => { BattleView.DevClick(0, 3, false); return true; }, "剪断");
            _steps.Add(new Step { Slug = "actgroup-cover-close", Name = "关掉小菜单", Shot = false, Stage = () => { BattleView.DevCloseAll(); return true; } });
            GrpStep("actgroup-mine", "点地雷", "地雷旁弹小菜单：剪断", () => { BattleView.DevClick(1, 5, false); return true; }, "剪断");
            _steps.Add(new Step { Slug = "actgroup-cut", Name = "按“剪断”", Shot = false, Stage = () => BattleView.DevMenuPick("剪断　0 行动点") });
            WaitStep("actgroup-cut-done", "等演完", SlDone);
            _steps.Add(new Step
            {
                Slug = "actgroup-cut-after", Name = "地雷没了", Look = "脚边那颗地雷不见了", Stage = () => Cur() != null,
                Check = () => ((Row[])Cur().ListGround(GrpMod)["things"]).All(t => (string)t["kind"] != "mine") ? "对：地雷没了" : "不对：地雷还在"
            });
            _steps.Add(new Step { Slug = "actgroup-close-box", Name = "关掉箱子和小菜单", Shot = false, Stage = () => { BattleView.DevCloseAll(); return true; } });
            _steps.Add(new Step
            {
                Slug = "actgroup-grow", Name = "按钮长到两行", Shot = false,
                Stage = () => Cur() != null && BattleView.DevDo(BattleAction.Registered(GrpMod + ":grow", Cur().Hero.Id, new Pos(1, 4), 0))
            });
            WaitStep("actgroup-grow-done", "等演完", SlDone);
            _steps.Add(new Step
            {
                Slug = "actgroup-rows8", Name = "技能区排成两行", Look = "多的排到上面一行；框连成一块，不叠小队栏和说明",
                Stage = () => Cur() != null, Check = () => BattleView.DevRowsBad()
            });
            GrpStep("actgroup-rows8-menu", "两行时点技能区那一组", "小菜单从这个按钮上面弹，盖在上面一行之上，看得全", () => BattleView.DevGroupPress(1), "取消");
            GrpClose("actgroup-rows8-menu-close", 1);
            _steps.Add(new Step
            {
                Slug = "actgroup-pan", Name = "两行时把地图往上拖到头", Look = "地图往上挪了一截，最下面一排格子露在上面那行按钮上边",
                Stage = () => { _grpPanFrom = BattleView.DevPanShown.y; BattleView.DevPanBy(0f, 200f); return true; },
                Check = () => BattleView.DevPanShown.y > _grpPanFrom ? "对：" + BattleView.DevPanNote() : "不对：拖不动"
            });

            _steps.Add(new Step { Slug = "actgroup-end", Name = "撤掉这几个按钮", Shot = false, Stage = () => { BattleView.DevReset(); ModRegistry.Remove(GrpMod); return true; } });
        }
    }

    internal static partial class BattleView
    {

        internal static bool DevGroupPress(int i)
        {
            return i < _groupBtns.Count && _groupBtns[i].Value != null && DevPointer((RectTransform)_groupBtns[i].Value.transform) != null;
        }


        internal static void DevCloseAll()
        {
            CloseMenu();
            DevReset();
        }


        internal static string DevRowsBad()
        {
            var seen = new HashSet<Vector2>();
            RectTransform up = null;
            foreach (UiButton b in _skillRoot.GetComponentsInChildren<UiButton>(false))
            {
                var r = (RectTransform)b.transform;
                if (r.parent != _skillRoot) continue;
                if (!seen.Add(r.anchoredPosition)) return "不对：两个按钮叠在一起";
                if (r.anchoredPosition.y > -_barRowY && (up == null || r.anchoredPosition.x > up.anchoredPosition.x)) up = r;
            }
            if (up == null) return "不对：没有上面一行";
            UnityEngine.EventSystems.PointerEventData ped;
            var hits = DevRay(up, new Vector2(up.rect.xMin - 3f, up.rect.center.y), out ped);
            bool own = hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(_skillRoot);
            return own ? "对：两行，缝里点不穿" : "不对：点穿到了 " + (hits.Count == 0 ? "空" : hits[0].gameObject.name);
        }
    }
}
#endif
