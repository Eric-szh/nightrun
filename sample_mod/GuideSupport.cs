using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 主角的“呼叫支援”按钮：选一格，那里挨一轮轰炸，朝那边扫射一条线，再空投一盒子弹。一趟只能叫一次。和《附属模组指南》“友方”一页的例子是同一份。
    /// The hero's "call support" button: pick a tile to shell it, strafe a line toward it and drop a box of ammo. Once per trip. Same code as the example on the guide's Allies page.
    /// </summary>
    public static class GuideSupport
    {
        // 指南的呼叫支援从这里开始 | The guide's support button starts here
        static Row SupportButton()
        {
            return new Row
            {
                { "name", "yourmod:support" },
                { "desc", "yourmod:support_desc" },
                { "who", "hero" },
                { "pick", "cell" },                           // 选一格 | pick a tile
                { "sight", false },                           // 看不见的格子也能叫 | tiles out of sight are fine
                { "ap", 1 },
                // 这一趟叫过了就按不了 | unavailable once used this trip
                { "can", new Func<Row, object>(ctx => ((Row)((Row)ctx["hero"])["states"]).ContainsKey("support_used") ? "yourmod:support_used" : null) },
                { "cells", new Func<Row, object>(SupportCells) },
            };
        }

        // 指着时涂红：炸得到的格子，加上扫射那条线 | painted while aiming: the blast area plus the strafing line
        static object SupportCells(Row ctx)
        {
            var blast = (Func<Row, Row>)ctx["blast"];
            var cells = new List<Row>((Row[])blast(new Row { { "cell", ctx["cell"] }, { "radius", 1 } })["cells"]);
            string dir = Toward((Row)ctx["hero"], (Row)ctx["cell"]);
            if (dir != null) cells.AddRange((Row[])((Func<Row, Row>)ctx["line"])(new Row { { "dir", dir }, { "range", 8 } })["cells"]);
            return cells.ToArray();
        }

        static void Support(Row ctx)
        {
            // 先轰炸：这一格炸不了就退点 | shell first: refund if this tile cannot be shelled
            var boom = (Func<Row, Row>)ctx["strike_blast"];
            Row hit = boom(new Row { { "cell", ctx["cell"] }, { "damage", 60 }, { "radius", 1 }, { "spare", "hero" } });
            if (!(bool)hit["ok"]) { ((Func<Row, Row>)ctx["refuse"])(new Row()); return; }

            // 再朝那边扫射 | then strafe toward it
            string dir = Toward((Row)ctx["hero"], (Row)ctx["cell"]);
            if (dir != null) ((Func<Row, Row>)ctx["strike_line"])(new Row { { "dir", dir }, { "range", 8 }, { "damage", 20 }, { "spare", "hero" } });

            // 空投两盒子弹，落在这间房的地面里 | drop two boxes of ammo onto the room's ground
            ((Func<Row, Row>)ctx["drop_item"])(new Row { { "item", "nightrun.ammo_45" }, { "count", 2 }, { "cell", ctx["cell"] } });

            ((Func<Row, Row>)ctx["set_state"])(new Row { { "name", "support_used" } });
        }

        // 从主角到那一格是八个方向里的哪一个；就是主角那格时没有方向 | which of the eight directions; null on the hero's own tile
        static string Toward(Row from, Row to)
        {
            int dx = (int)to["x"] - (int)from["x"], dy = (int)to["y"] - (int)from["y"];
            string across = dx != 0 && Math.Abs(dx) * 2 >= Math.Abs(dy) ? (dx > 0 ? "right" : "left") : null;
            string along = dy != 0 && Math.Abs(dy) * 2 >= Math.Abs(dx) ? (dy > 0 ? "down" : "up") : null;
            return along == null ? across : across == null ? along : along + "_" + across;
        }

        public static void Register(Func<string, object> lookup)
        {
            var version = lookup("api_version") as Func<int>;
            // 这三个动作从接口版本 7 起 | these three need interface version 7
            if (version == null || version() < 7) return;
            var action = lookup("register_action") as Action<string, string, Row, Action<Row>>;
            var state = lookup("register_state") as Action<string, string, Row>;
            // 一趟只能一次：挂在主角身上、留到这一趟结束 | once per trip: a state on the hero that lasts until the trip ends
            state("yourmod", "support_used", new Row { { "on", "unit" }, { "ends", "trip" } });
            action("yourmod", "support", SupportButton(), Support);
        }
        // 指南的呼叫支援到这里 | The guide's support button ends here

        // 按钮收进一组、摆到“离开”旁边 | put a button in a group, next to Leave
        static void Grouped(Row row)
        {
            row["group"] = "yourmod:support";       // 组名，玩家指着这一组时看到的也是它 | also the name shown when pointing at the group
            row["group_icon"] = "yourmod:radio";    // 写在组里头一个按钮上 | on the first button of the group
            row["place"] = "leave";                 // 摆到“离开”旁边 | next to the Leave button
        }

        static void RegisterClear(Action<string, string, Row, Action<Row>> action)
        {
            // 给自己的毒气加一个“清掉” | A "clear" button on your own gas
            var row = new Row { { "name", "yourmod:clear" }, { "pick", "thing" }, { "on", "gas" }, { "ap", 1 } };
            action("yourmod", "clear", row, ctx =>
                ((Func<Row, Row>)ctx["lift"])(new Row { { "thing", ctx["thing"] } }));
        }

        // 格子上的东西和点东西弹出的按钮从接口版本 8 起 | tile things and popup buttons need interface version 8
        public static void RegisterExtras(Func<string, object> lookup)
        {
            var version = lookup("api_version") as Func<int>;
            if (version == null || version() < 8) return;
            RegisterClear(lookup("register_action") as Action<string, string, Row, Action<Row>>);
        }
    }
}
