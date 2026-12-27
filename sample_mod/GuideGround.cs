using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 一种放在格子上的东西（毒气）和布它的按钮。和《附属模组指南》“友方”一页的例子是同一份。
    /// Something left on tiles (gas) and the button that lays it. Same code as the example on the guide's Allies page.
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
    }
}
