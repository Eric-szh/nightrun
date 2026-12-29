using System;
using UnityEngine;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 两种老鼠特性：一种生来带着、会遗传，一种吃出来的，外加鼠群的一个按钮。和《附属模组指南》“友方”一页的例子是同一份。
    /// Two rat traits, one inherited and one grown from food, and a button for the rat pack. Same code as the example on the guide's Allies page.
    /// </summary>
    public static class GuideRats
    {
        // 占一半以上时每口多 3 点 | 3 more damage per bite when at least half the pack has it
        static Row Tough(Row ctx) { return (int)ctx["pct"] >= 50 ? new Row { { "damage", 3 } } : null; }

        // 死了还咬一口：打死它的人就在旁边，扣 5 点生命 | One last bite: the killer loses 5 health if they stand next to the pack
        static void LastBite(Row ctx)
        {
            if (!(bool)ctx["near"]) return;
            ((Func<Row, Row>)ctx["lose_hp"])(new Row { { "target", ((Row)ctx["by"])["id"] }, { "amount", 5 } });
        }

        static void Screech(Row ctx) { ((Func<Row, Row>)ctx["break_attack"])(new Row { { "target", ctx["target"] } }); }

        public static void Register(Func<string, object> lookup)
        {
            var trait = lookup("register_trait") as Action<string, string, Row>;
            var action = lookup("register_action") as Action<string, string, Row, Action<Row>>;
            if (trait == null || action == null) return;

            // 生来带着，会传给小鼠 | Born with it, passed on to its young
            trait("yourmod", "tough", new Row
            {
                { "name", "yourmod:tough" }, { "tip", "yourmod:tough_tip" }, { "chance", 10 },
                { "life_pct", -20 }, { "max_health_pct", 20 },
                { "pack", new Func<Row, Row>(Tough) }, { "on_death", new Action<Row>(LastBite) },
            });

            // 连着两顿吃猫咪巧克力棒长成 | Grown from two chocolate cat bars in a row
            trait("yourmod", "choco", new Row
            {
                { "name", "yourmod:choco" }, { "tip", "yourmod:choco_tip" },
                { "food", new Func<object, bool>(item => ((GameItem)item).identifier == "cat_bar") },
                { "grow_pct", 50 }, { "hunger_pct", 20 },
            });

            // 群里有活着的 tough 才有的按钮 | A button the pack has only while a rat with tough is alive
            var row = new Row { { "name", "yourmod:screech" }, { "desc", "yourmod:screech_desc" }, { "who", "nightrun:ratpack" }, { "state", "tough" }, { "pick", "unit" }, { "range", 1 }, { "ap", 1 } };
            action("yourmod", "screech", row, Screech);
        }

        // 给自己造的老鼠带上特性 | Give traits to a rat your mod creates
        public static void MakeTough(GameItem rat)
        {
            var read = ModHelper.Lookup<Func<GameItem, string[]>>("nightrun", "traits_of");
            var write = ModHelper.Lookup<Action<GameItem, string[]>>("nightrun", "set_traits");
            if (read == null || write == null) return;
            write(rat, new[] { "yourmod:tough", "nightrun:clean" });
            Debug.Log("[yourmod] " + string.Join(", ", read(rat)));
        }
    }
}
