using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》“加成、状态和时机”一页的例子。没有登记，只供抄。
    /// The examples from the guide's Modifiers, States and Moments page. Not registered; here to copy from.
    /// </summary>
    internal static class StateExamples
    {
        // ---------------------------------------------------------------- 三步做出护身符 | The charm, in three steps

        private static void FirstLine()
        {
            // [state_first_line]
            var line = ModHelper.Lookup<Action<string, string, string, Row, object>>("nightrun", "register_stat_line");
            if (line == null) return;                        // 没装长夜，或者版本低于 0.3.7 | The Long Night is missing or older than 0.3.7
            line("yourmod", "rifle_hit", "hit", new Row      // 模组 ID、你起的名字、改哪个数 | mod ID, a name you pick, which number to change
            {
                { "side", "you" },                           // 只算玩家 | the player only
                { "ways", new[] { "gun" } },                 // 只算开枪 | gunfire only
                { "items", new[] { "yourmod.rifle" } },      // 只算用这把枪 | with this gun only
                { "row", "rifle_hit" },                      // 命中预览里这一行叫什么，字表里的键 | what the hit preview calls it, a localization key
            }, 3);                                           // 加 3 个百分点 | add 3 points
            // [/state_first_line]
        }

        // [state_helpers]
        private static void Line(string name, string stat, Row options, object value)
        {
            var f = ModHelper.Lookup<Action<string, string, string, Row, object>>("nightrun", "register_stat_line");
            if (f != null) f("yourmod", name, stat, options, value);
        }

        private static void State(string name, Row options)
        {
            var f = ModHelper.Lookup<Action<string, string, Row>>("nightrun", "register_state");
            if (f != null) f("yourmod", name, options);
        }

        private static void Moment(string name, string moment, Row options, Action<Row> act)
        {
            var f = ModHelper.Lookup<Action<string, string, string, Row, Action<Row>>>("nightrun", "register_moment");
            if (f != null) f("yourmod", name, moment, options, act);
        }

        // 时机函数里做一个动作 | Carry out one action inside a moment function
        private static Row Do(Row ctx, string action, Row args = null)
        {
            return ((Func<Row, Row>)ctx[action])(args);
        }

        // 玩家的编号 | The player's number
        private static int Me(Row ctx)
        {
            foreach (Row u in (Row[])Do(ctx, "look")["units"])
                if ((bool)u["ours"]) return (int)u["id"];
            return -1;
        }
        // [/state_helpers]

        private static void Charm()
        {
            // [state_charm]
            State("charm", new Row
            {
                { "ends", "trip" },                          // 留到这一趟结束 | lasts until the trip ends
                { "badge", "charm" },                        // 状态小块上的字，字表里的键 | text on the status chip, a localization key
            });
            Line("rifle_hit", "hit", new Row
            {
                { "side", "you" }, { "ways", new[] { "gun" } }, { "items", new[] { "yourmod.rifle" } }, { "row", "rifle_hit" },
                { "state", "charm" },                        // 身上有 charm 才加 | only while the charm state is on
            }, 3);
            // [/state_charm]
        }

        private static void PutCharm()
        {
            // [state_put_charm]
            Moment("charm_check", "turn_start", null, ctx =>
            {
                if ((int)ctx["round"] != 1) return;                // 每间房第一回合查一次 | check once, in the first turn of each room
                foreach (GameItem item in EmporiumEntry.Instance.GetAllAfterhourOwnedItems())    // 背包、口袋和地上的东西 | backpack, pockets and floor
                    if (item.identifier == "yourmod.charm")
                    {
                        Do(ctx, "set_state", new Row { { "name", "charm" } });    // 不写 target 就是玩家；已经挂着的不变 | no target means the player; no change if it is already on
                        return;
                    }
            });
            // [/state_put_charm]
        }

        private static void CharmSaves()
        {
            // [state_charm_save]
            State("charm", new Row
            {
                { "ends", "trip" },
                { "badge", "charm" },
                { "fields", new Row { { "left", 1 } } },             // 还能用几次，从 1 开始 | uses left, starting at 1
            });
            Moment("charm_save", "before_down", new Row
            {
                { "state", new object[] { "charm", "left", 1 } },    // 有 charm，而且 left 是 1 | charm is on and left is 1
                { "when", new Func<Row, bool>(at => true) },         // 这个时机必须写 when | required for this moment
            }, ctx =>
            {
                Do(ctx, "revive", new Row { { "hp", 10 } });
                Do(ctx, "set_state", new Row { { "name", "charm" }, { "vars", new Row { { "left", 0 } } } });
                Do(ctx, "tell", new Row { { "amount", 10 } });       // 写进战斗记录、飘字 | combat log and floating text
            });
            // [/state_charm_save]
        }

        // ---------------------------------------------------------------- 常见做法 | Common recipes

        private static void SneakDamage()
        {
            // [state_sneak]
            Line("sneak_more", "damage", new Row { { "side", "you" }, { "seg", "mul" }, { "row", "sneak_more" } },
                new Func<Row, Row>(at => (bool)at["sneak"] ? new Row { { "pct", 150 } } : null));    // 返回 null 是不改 | null means no change
            // [/state_sneak]
        }

        private static void Regen()
        {
            // [state_regen]
            Moment("regen", "turn_start", null, ctx => Do(ctx, "heal", new Row { { "amount", 2 } }));
            // [/state_regen]
        }

        private static void ApOnDown()
        {
            // [state_ap_on_down]
            Moment("rush", "downed", null, ctx =>
                Do(ctx, "add_ap", new Row { { "target", Me(ctx) }, { "amount", 1 } }));    // 不写 target 就是倒下的那个敌人 | without target it means the enemy who went down
            // [/state_ap_on_down]
        }

        private static void QuickSwap()
        {
            // [state_quick_swap]
            State("dry", new Row { { "ends", "trip" }, { "on", "gun" } });

            Moment("ran_dry", "fired", null, ctx =>
            {
                if ((int)ctx["loaded"] == 0 && !(bool)ctx["under"]) Do(ctx, "set_state", new Row { { "name", "dry" } });
            });
            Moment("filled", "reloaded", null, ctx =>
            {
                if ((string)ctx["what"] != "under") Do(ctx, "drop_state", new Row { { "name", "dry" } });
            });

            Moment("filled_outside", "turn_start", null, ctx =>
            {
                foreach (Row gun in (Row[])((Row)ctx["hero"])["guns"])
                    if ((int)gun["loaded"] > 0) Do(ctx, "drop_state", new Row { { "name", "dry" }, { "gun", gun } });
            });

            Line("quick_swap", "ap", new Row { { "ways", new[] { "pay_reload" } }, { "state", "dry" } }, -1);
            // [/state_quick_swap]
        }

        private static void QuietSteps()
        {
            // [state_quiet_steps]
            Line("quiet_steps", "alert_gain", new Row { { "side", "you" }, { "seg", "mul" }, { "ways", new[] { "alert_near" } } }, 70);    // 70 是剩百分之七十 | 70 means 70% is left
            // [/state_quiet_steps]
        }

        private static void SecondWind()
        {
            // [state_second_wind]
            Moment("second_wind", "turn_start", null, ctx => Do(ctx, "add_stamina", new Row { { "amount", 1 } }));
            // [/state_second_wind]
        }

        private static void LoudSteps()
        {
            // [state_loud_steps]
            Moment("loud_steps", "stepped", new Row
            {
                { "walks", new[] { "mine" } },                                  // 只管玩家走路 | the player's movement only
                { "when", new Func<Row, bool>(at => (int)at["cell"] >= 2) },    // 从 0 数，2 是第三格 | counted from 0, so 2 is the third tile
            }, ctx =>
            {
                var to = (Row)ctx["to"];
                Do(ctx, "sound", new Row { { "x", to["x"] }, { "y", to["y"] }, { "noise", 1 } });
            });
            // [/state_loud_steps]
        }

        private static void Coward()
        {
            // [state_coward]
            Moment("coward", "turn_start", null, ctx =>
            {
                foreach (Row u in (Row[])Do(ctx, "look")["units"])
                    if (!(bool)u["ours"] && !(bool)u["down"] && (int)u["hp"] <= 20)
                        Do(ctx, "break_attack", new Row { { "target", u["id"] } });
            });
            // [/state_coward]
        }

        private static void ThickSkin()
        {
            // [state_thick_skin]
            Line("thick_skin", "taken", new Row { { "side", "you" } }, -2);
            // [/state_thick_skin]
        }

        private static void FireAgain()
        {
            // [state_again]
            Line("lucky_trigger", "again", new Row { { "items", new[] { "yourmod.rifle" } } }, 30);
            // [/state_again]
        }

        private static void Streak()
        {
            // [state_streak]
            State("streak", new Row { { "ends", "trip" }, { "fields", new Row { { "n", 0 } } }, { "badge", "streak" } });

            Moment("streak_up", "downed", null, ctx =>
            {
                int me = Me(ctx), n = 0;
                Row now = Do(ctx, "get_state", new Row { { "name", "streak" }, { "target", me } });
                if ((bool)now["has"]) n = (int)((Row)now["vars"])["n"];
                Do(ctx, "set_state", new Row { { "name", "streak" }, { "target", me }, { "vars", new Row { { "n", n + 1 } } } });
            });

            Line("streak_damage", "damage", new Row { { "side", "you" }, { "state", "streak" }, { "row", "streak_row" } },
                new Func<Row, Row>(at =>
                {
                    var states = (Row)((Row)at["who"])["states"];
                    return new Row { { "value", ((Row)states["streak"])["n"] } };
                }));
            // [/state_streak]
        }

        // [state_grudge]
        private static void Grudge()
        {
            State("grudge", new Row { { "ends", "round" } });

            // 敌人打中了玩家，记在打人的敌人身上 | An enemy hit the player: mark that enemy
            Moment("grudge_mark", "hurt", null, ctx =>
            {
                if (!ctx.ContainsKey("by") || !(bool)((Row)ctx["who"])["ours"] || (bool)((Row)ctx["by"])["ours"]) return;
                Do(ctx, "set_state", new Row { { "name", "grudge" }, { "target", ((Row)ctx["by"])["id"] } });
            });

            // 他行动完了，玩家回敬一下；by 要写，不写是这个敌人自己 | Once he has acted, the player hits back; by is required, or it would be the enemy himself
            Moment("grudge_hit", "acted", null, ctx =>
            {
                if (!(bool)Do(ctx, "get_state", new Row { { "name", "grudge" } })["has"]) return;
                Do(ctx, "drop_state", new Row { { "name", "grudge" } });
                Do(ctx, "strike", new Row { { "target", ((Row)ctx["who"])["id"] }, { "by", Me(ctx) }, { "damage", 6 }, { "hit", 1000 } });
            });
        }
        // [/state_grudge]

        private static void ListKeys()
        {
            // [state_stat_fields]
            var fields = ModHelper.Lookup<Func<string, Dictionary<string, string>>>("nightrun", "stat_fields");
            if (fields != null)
                foreach (KeyValuePair<string, string> kv in fields("damage")) UnityEngine.Debug.Log(kv.Key + ": " + kv.Value);
            // [/state_stat_fields]
        }

        /// <summary>规则检查用：名字对登记 | For tests: name to registration</summary>
        internal static readonly Dictionary<string, Action> All = new Dictionary<string, Action>
        {
            { "first_line", FirstLine }, { "charm", Charm }, { "put_charm", PutCharm }, { "charm_save", CharmSaves }, { "sneak", SneakDamage }, { "regen", Regen },
            { "ap_on_down", ApOnDown }, { "loud_steps", LoudSteps }, { "quiet_steps", QuietSteps }, { "second_wind", SecondWind }, { "thick_skin", ThickSkin }, { "again", FireAgain }, { "streak", Streak }, { "grudge", Grudge }, { "fields", ListKeys },
        };
    }
}
