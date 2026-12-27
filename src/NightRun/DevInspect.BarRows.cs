#if !NR_RELEASE
using System;
using NightRun.Rules;
using UnityEngine;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRun
{



    internal static partial class DevInspect
    {
        private const string RowsMod = "nr_dev_rows";

        private static readonly LayoutEntry RowsRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "按钮多了", Slug = "barrows-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "..............",
                "..............",
                "P...........t.",
                "..............",
                "..............",
                "..............",
                "..............",
                "..............")
        };

        private static void AddBarRowsSteps()
        {
            ModRegistry.Remove(RowsMod);
            var act = (Action<string, string, Row, Action<Row>>)GunApi.Lookup("register_action");
            var state = (Action<string, string, Row>)GunApi.Lookup("register_state");
            Func<Row> button = () => new Row { { "name", "nightrun.skill.breathe" }, { "who", "hero" }, { "ap", 0 } };

            foreach (string tier in new[] { "g8", "g12" })
            {
                string t = tier;
                state(RowsMod, t, new Row { { "on", "unit" }, { "ends", "room" } });
                act(RowsMod, "add-" + t, button(), ctx => ((Func<Row, Row>)ctx["set_state"])(new Row { { "name", t } }));
            }
            for (int i = 0; i < 9; i++)
            {
                Row r = button();
                if (i >= 3) r["state"] = i < 5 ? "g8" : "g12";
                act(RowsMod, "b" + i, r, ctx => { });
            }
            PeekEnter(RowsRoom, "按钮多了");
            RowsCheck(6);
            RowsGrow("g8");
            RowsCheck(8);
            RowsGrow("g12");
            RowsCheck(12);
            _steps.Add(new Step { Slug = "barrows-end", Name = "撤掉这几个按钮", Shot = false, Stage = () => { ModRegistry.Remove(RowsMod); return true; } });
        }

        private static void RowsGrow(string tier)
        {
            _steps.Add(new Step
            {
                Slug = "barrows-add-" + tier, Name = "按钮再长一截", Shot = false,
                Stage = () => Cur() != null && BattleView.DevDo(BattleAction.Registered(RowsMod + ":add-" + tier, Cur().Hero.Id, Cur().Hero.Pos, 0))
            });
            WaitStep("barrows-add-" + tier + "-done", "等演完", SlDone);
        }

        private static void RowsCheck(int n)
        {
            _steps.Add(new Step
            {
                Slug = "barrows-" + n, Name = "技能区 " + n + " 个按钮", Look = "按钮和底栏别的按钮一样宽，多的排到上面一行",
                Stage = () => Cur() != null, Check = () => BattleView.DevSkillNarrow(n)
            });
        }
    }

    internal static partial class BattleView
    {

        internal static string DevSkillNarrow(int want)
        {
            int n = 0;
            float narrow = BarIconW;
            foreach (UiButton b in _skillRoot.GetComponentsInChildren<UiButton>(false))
            {
                n++;
                narrow = Mathf.Min(narrow, ((RectTransform)b.transform).rect.width);
            }
            if (narrow < BarIconW - 0.5f) return "不对：按钮被挤扁了（" + n + " 个，最窄 " + narrow + "，该是 " + BarIconW + "）";
            return n == want ? "对：" + n + " 个按钮都是 " + BarIconW + " 宽" : "不对：技能区是 " + n + " 个按钮，要 " + want;
        }
    }
}
#endif
