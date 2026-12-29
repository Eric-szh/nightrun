using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 一个友方：机器狗。主角按“放出机器狗”把它放在身边，你点了结束回合以后它自己冲过去咬人。和《附属模组指南》“友方”一页的例子是同一份。
    /// An ally: a robot dog. The hero releases it from a button; after you end the turn it runs at the enemy and bites. Same code as the examples on the guide's Allies page.
    /// </summary>
    public static class GuideAlly
    {
        // 指南的机器狗从这里开始 | The guide's dog starts here
        static Row Dog()
        {
            return new Row
            {
                { "name", "yourmod:dog" },                    // 字都写"模组 ID:字表键" | text is always "mod ID:localization key"
                { "desc", "yourmod:dog_desc" },
                { "picture", "yourmod:zombie" },              // 借样板的图，换成你自己的 | borrows a sample picture, use your own
                { "hp", 30 },
                { "ap", 3 },                                  // 每回合 3 点行动点 | 3 AP each turn
                { "move", 3 },                                // 走一次 3 格 | 3 tiles per move
                { "control", "self" },                        // 自己行动 | acts by itself
                { "brain", new Func<Row, object>(Hunt) },
                { "plan", new Func<Row, object>(ctx => "yourmod:dog_plan") },
                { "down", "gone" },                           // 倒下就没了 | gone once it goes down
            };
        }
        // 指南的机器狗到这里 | The guide's dog ends here

        // 指南的挨打从这里开始 | The guide's on_hit starts here
        // 一发最多掉 8 点；挨完剩不到 10 点，它就退出战斗 | At most 8 damage per bullet; below 10 HP afterwards it pulls out
        static Row TakeHit(Row ctx)
        {
            if ((bool)ctx["heal"]) return null;                  // 回血照平常算 | healing works as usual
            int lose = 0;
            foreach (int hit in (int[])ctx["hits"]) lose += Math.Min(hit, 8);
            var back = new Row { { "lose", lose } };
            int left = (int)((Row)ctx["who"])["hp"] - lose;
            if (left > 0 && left < 10) back["gone"] = true;      // 下场，不算倒下 | leaves, not counted as downed
            return back;
        }
        // 指南的挨打到这里 | The guide's on_hit ends here

        // 指南的脑子从这里开始 | The guide's brain starts here
        // 只对翻了脸的下口：咬得到就咬，不然走到离他最近的一格 | Only go after people who turned hostile: bite when it can, otherwise move next to the nearest one
        static object Hunt(Row ctx)
        {
            // 不理人的中立者咬了要扣声望 | biting a neutral bystander costs standing
            Row[] foes = Array.FindAll((Row[])ctx["units"], u => (bool)u["hostile"] && !(bool)u["down"]);
            Row bite = Array.Find((Row[])ctx["acts"], a => (string)a["act"] == "bite" && Array.Exists(foes, f => (int)f["id"] == (int)a["target"]));
            if (bite != null) return bite;                                   // 原样交回就是照它做 | hand an entry back as it is
            Row best = null;
            int least = Far((Row)ctx["who"], foes);                          // 比现在近才走 | only move if it gets closer
            foreach (Row move in (Row[])ctx["moves"])
            {
                int far = Far((Row)move["move"], foes);
                if (far < least) { best = move; least = far; }
            }
            return best;                                                     // null 是这回合不动了 | null ends its turn
        }

        // 离最近的敌人几格，斜着一步也算一格 | Tiles to the nearest enemy, a diagonal step counts as one
        static int Far(Row from, Row[] foes)
        {
            int least = int.MaxValue;
            foreach (Row foe in foes) least = Math.Min(least, Math.Max(Math.Abs((int)foe["x"] - (int)from["x"]), Math.Abs((int)foe["y"] - (int)from["y"])));
            return least;
        }
        // 指南的脑子到这里 | The guide's brain ends here

        // 指南的咬从这里开始 | The guide's bite starts here
        static Row BiteButton()
        {
            return new Row
            {
                { "name", "yourmod:bite" },
                { "who", "dog" },                             // 只有机器狗有这个按钮 | only the dog has this button
                { "pick", "unit" },                           // 按下去要选一个人 | pick a person
                { "range", 1 },                               // 挨着的才选得到 | adjacent only
                { "ap", 2 },                                  // 走一次，还够咬一口 | one move still leaves enough for a bite
            };
        }

        static void Bite(Row ctx)
        {
            var strike = (Func<Row, Row>)ctx["strike"];
            strike(new Row { { "target", ctx["target"] }, { "melee", true }, { "damage", 12 }, { "hit", 85 } });
        }
        // 指南的咬到这里 | The guide's bite ends here

        // 指南的放狗从这里开始 | The guide's release button starts here
        static Row ReleaseButton()
        {
            return new Row
            {
                { "name", "yourmod:release_dog" },
                { "desc", "yourmod:release_dog_desc" },
                { "who", "hero" },                            // 主角的按钮 | the hero's button
                { "pick", "near" },                           // 选身边一个空格 | pick an empty adjacent tile
                { "ap", 1 },
                // 一间房只放一条 | one dog per room
                { "can", new Func<Row, object>(ctx => ((Row)ctx["room"]).ContainsKey("dog_out") ? "yourmod:dog_out" : null) },
            };
        }

        static void ReleaseDog(Row ctx)
        {
            var place = (Func<Row, Row>)ctx["place"];
            Row placed = place(new Row { { "kind", "dog" }, { "cell", ctx["cell"] } });
            if (!(bool)placed["ok"]) { ((Func<Row, Row>)ctx["refuse"])(new Row()); return; }    // 没放下就退点 | refund if it could not be placed
            ((Func<Row, Row>)ctx["set_state"])(new Row { { "name", "dog_out" } });
        }
        // 指南的放狗到这里 | The guide's release button ends here

        // 指南的登记从这里开始 | The guide's registration starts here
        public static void Register(Func<string, object> lookup)
        {
            var ally = lookup("register_ally") as Action<string, string, Row>;
            var action = lookup("register_action") as Action<string, string, Row, Action<Row>>;
            var state = lookup("register_state") as Action<string, string, Row>;
            // 没装长夜，或者接口版本低于 6 | The Long Night is missing, or its interface version is below 6
            if (ally == null || action == null || state == null) return;
            ally("yourmod", "dog", Dog());
            action("yourmod", "bite", BiteButton(), Bite);
            state("yourmod", "dog_out", new Row { { "on", "room" }, { "ends", "room" } });
            action("yourmod", "release_dog", ReleaseButton(), ReleaseDog);
        }
        // 指南的登记到这里 | The guide's registration ends here
    }
}
