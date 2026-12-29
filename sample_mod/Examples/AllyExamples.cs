using System;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》“友方”一页的其余例子。没有登记，只供抄。
    /// The other examples from the guide's Allies page. Not registered; here to copy from.
    /// </summary>
    internal static class AllyExamples
    {
        // [ally_player]
        private static void MakeControllable(Row dog)
        {
            dog["control"] = "player";                            // 玩家操控，不用写 brain | the player controls it, no brain needed
        }
        // [/ally_player]

        // [ally_switch]
        private static void SwitchByState(Row dog)
        {
            // 主角身上有 remote 状态时归玩家管，没有时自己行动 | player-controlled while the hero has the remote state
            dog["control"] = new Func<Row, object>(ctx => ((Row)((Row)ctx["hero"])["states"]).ContainsKey("remote") ? "player" : "self");
        }
        // [/ally_switch]

        // [ally_recall]
        private static void RegisterRecall(Action<string, string, Row, Action<Row>> action)
        {
            var row = new Row { { "name", "yourmod:recall_dog" }, { "who", "hero" }, { "pick", "unit" }, { "side", "ally" }, { "fallen", true } };
            action("yourmod", "recall_dog", row, ctx =>
            {
                Row taken = ((Func<Row, Row>)ctx["take_back"])(new Row { { "target", ctx["target"] } });
                if (!(bool)taken["ok"]) ((Func<Row, Row>)ctx["refuse"])(new Row());
            });
        }
        // [/ally_recall]

        // [ally_shoot]
        private static void Shoot(Row ctx)
        {
            var strike = (Func<Row, Row>)ctx["strike"];
            Row result = strike(new Row { { "target", ctx["target"] }, { "damage", 8 }, { "hit", 60 }, { "shots", 3 } });
            if (!(bool)result["ok"]) ((Func<Row, Row>)ctx["refuse"])(new Row());     // 没打成，退点 | nothing was fired, refund
        }
        // [/ally_shoot]

        // [ally_push]
        private static void Push(Row ctx)
        {
            var shift = (Func<Row, Row>)ctx["shift"];
            shift(new Row { { "target", ctx["target"] }, { "how", "push" }, { "cells", 2 } });
        }
        // [/ally_push]

        // [ally_later]
        private static object AskServer(Row ctx)
        {
            var later = (Func<int, Action<object>>)ctx["later"];
            Action<object> answer = later(5);                 // 最多等 5 秒 | wait at most 5 seconds
            MyServer.Ask(ctx, step => answer(step));          // 回来以后，从哪个线程叫都行 | call it from any thread when the reply arrives
            return null;                                      // 先不给这一步 | no step yet
        }
        // [/ally_later]

        // [ally_sounds]
        private static void LookAndSound(Row dog)
        {
            // 声音文件在 Sounds 里，写名字 | sound files live in Sounds/, written by name
            dog["sounds"] = new Row { { "place", "hum" }, { "down", "hum" } };
            dog["desc"] = new Func<Row, object>(at => (int)((Row)at["who"])["hp"] < 10 ? "yourmod:dog_hurt" : "yourmod:dog_desc");
            dog["down_head"] = "yourmod:dog_broken";              // 倒下以后身上的小字 | small line over it while it is down
        }
        // [/ally_sounds]

        // [ally_revive]
        private static void RegisterRevive(Action<string, string, Row, Action<Row>> action)
        {
            var row = new Row { { "name", "yourmod:fix_dog" }, { "who", "hero" }, { "pick", "unit" }, { "side", "ally" }, { "range", 1 }, { "fallen", true } };
            action("yourmod", "fix_dog", row, ctx =>
            {
                Row got = ((Func<Row, Row>)ctx["heal"])(new Row { { "target", ctx["target"] }, { "amount", 15 }, { "fallen", true } });
                if ((int)got["done"] == 0) ((Func<Row, Row>)ctx["refuse"])(new Row());     // 没加上血，退点 | nothing healed, refund
            });
        }
        // [/ally_revive]

        // [ally_last]
        private static void RegisterLastShot(Action<string, string, string, Row, Action<Row>> moment)
        {
            // 机器狗倒下的那一下炸开一次 | the dog explodes as it goes down
            moment("yourmod", "dog_bang", "downed", new Row { { "who", "dog" } }, ctx =>
                ((Func<Row, Row>)ctx["strike_blast"])(new Row { { "x", ((Row)ctx["who"])["x"] }, { "y", ((Row)ctx["who"])["y"] }, { "damage", 30 }, { "radius", 1 } }));
        }
        // [/ally_last]

        // [ally_mend]
        private static void RegisterMend(Action<string, string, Row, Action<Row>> action)
        {
            var row = new Row { { "name", "yourmod:mend_dog" }, { "who", "hero" }, { "pick", "unit" }, { "side", "ally" }, { "range", 1 } };
            action("yourmod", "mend_dog", row, ctx =>
            {
                Row got = ((Func<Row, Row>)ctx["mend_armor"])(new Row { { "target", ctx["target"] }, { "amount", 20 } });
                if ((int)got["done"] == 0) ((Func<Row, Row>)ctx["refuse"])(new Row());     // 护甲是满的，或者没有护甲 | armor is full, or there is none
            });
        }
        // [/ally_mend]

        // [ally_say]
        private static void Shout(Row ctx)
        {
            var strike = (Func<Row, Row>)ctx["strike"];
            strike(new Row { { "target", ctx["target"] }, { "damage", 8 }, { "say", "yourmod:dog_say" } });    // 开枪前头顶飘一句 | a line floats up before the shot
        }
        // [/ally_say]

        /// <summary>你自己的联网代码，这里只占个位 | Your own network code; only a placeholder here</summary>
        private static class MyServer
        {
            public static void Ask(Row ctx, Action<object> done) { done(null); }
        }
    }
}
