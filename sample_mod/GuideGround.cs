using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 两种放在格子上的东西（毒气、推得倒的杂物垛）和放它们的按钮。和《附属模组指南》“友方”一页的例子是同一份。
    /// Two things left on tiles (gas, a stack that topples) and the buttons that lay them. Same code as the examples on the guide's Allies page.
    /// </summary>
    public static class GuideGround
    {
        // 指南的毒气从这里开始 | The guide's gas example starts here
        static Row GasButton()
        {
            return new Row
            {
                { "name", "yourmod:gas" },
                { "desc", "yourmod:gas_desc" },
                { "who", "hero" },
                { "pick", "cell" },
                { "ap", 1 },
                // 指着时涂红放得下的那几格 | paint the tiles the gas can go on
                { "cells", new Func<Row, object>(ctx => ((Func<Row, Row>)ctx["can_lay"])(new Row { { "kind", "gas" }, { "cells", Around((Row)ctx["cell"]) } })["cells"]) },
            };
        }

        // 那一格和它上下左右 | the tile and its four neighbours
        static Row[] Around(Row c)
        {
            int x = (int)c["x"], y = (int)c["y"];
            return new[] { Tile(x, y), Tile(x - 1, y), Tile(x + 1, y), Tile(x, y - 1), Tile(x, y + 1) };
        }

        static Row Tile(int x, int y) { return new Row { { "x", x }, { "y", y } }; }

        static void Gas(Row ctx)
        {
            Row put = ((Func<Row, Row>)ctx["lay"])(new Row { { "kind", "gas" }, { "cells", Around((Row)ctx["cell"]) }, { "rounds", 3 } });
            // 一格都放不下就退点 | refund if nothing fits
            if (!(bool)put["ok"]) ((Func<Row, Row>)ctx["refuse"])(new Row());
        }

        public static void Register(Func<string, object> lookup)
        {
            // 旧版长夜没有这个函数 | older versions do not have this function
            var ground = lookup("register_ground") as Action<string, string, Row>;
            if (ground == null) return;
            var action = lookup("register_action") as Action<string, string, Row, Action<Row>>;
            // 走进去、回合末还站着各掉一次血，敌我都算 | hurts anyone who walks in, and again if they end the round there
            ground("yourmod", "gas", new Row { { "name", "yourmod:gas_name" }, { "form", "patch" }, { "color", "#7FBF3F" }, { "side", "any" }, { "damage", 10 } });
            action("yourmod", "gas", GasButton(), Gas);
        }
        // 指南的毒气到这里 | The guide's gas example ends here

        // 指南的杂物垛从这里开始 | The guide's stack example starts here
        // 一人高的杂物垛 | a stack taller than a person
        static Row StackButton() { return new Row { { "name", "yourmod:stack" }, { "desc", "yourmod:stack_desc" }, { "who", "hero" }, { "pick", "cell" }, { "ap", 1 } }; }

        static void Stack(Row ctx)
        {
            Row put = ((Func<Row, Row>)ctx["lay"])(new Row { { "kind", "stack" }, { "cell", ctx["cell"] } });
            if (!(bool)put["ok"]) ((Func<Row, Row>)ctx["refuse"])(new Row());
        }

        public static void RegisterStack(Func<string, object> lookup)
        {
            // 接口版本 10 起有 topple | topple needs interface version 10
            var version = lookup("api_version") as Func<int>;
            if (version == null || version() < 10) return;
            var ground = lookup("register_ground") as Action<string, string, Row>;
            var action = lookup("register_action") as Action<string, string, Row, Action<Row>>;
            // 推一把或打一枪就朝另一面倒，压两格，疼 40、晕一回合 | a push or a shot topples it the other way: two tiles, 40 pain, stunned for one round
            ground("yourmod", "stack", new Row { { "name", "yourmod:stack_name" }, { "form", "tall" }, { "topple", new Row { { "cells", 2 }, { "pain", 40 }, { "stun", 1 } } } });
            action("yourmod", "stack", StackButton(), Stack);
        }
        // 指南的杂物垛到这里 | The guide's stack example ends here
    }
}
