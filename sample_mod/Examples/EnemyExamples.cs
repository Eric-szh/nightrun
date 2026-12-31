using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》"敌人"一页的小例子。没有登记，只供抄；能进游戏的僵尸在 GuideFoe.cs。
    /// Small examples from the guide's Enemies page. Not registered; here to copy from. The playable zombie is in GuideFoe.cs.
    /// </summary>
    internal static class EnemyExamples
    {
        // 下面提到的字典和函数，全文在 GuideFoe.cs | The full versions of these are in GuideFoe.cs
        private static Row Zombie() { return new Row(); }
        private static Row Acid() { return new Row(); }
        private static void AfterAcid(Row ctx) { }

        // [foe_register]
        private static void RegisterZombie()
        {
            var enemy = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_enemy");
            if (enemy == null) return;                       // 没装长夜，或者接口版本低于 4 | The Long Night is missing or its interface version is below 4
            enemy("yourmod.zombie", Zombie());               // 敌人 ID：模组 ID、一个点、名字 | Enemy ID: mod ID, a dot, a name
        }
        // [/foe_register]

        // [foe_register_card]
        private static void RegisterAcid()
        {
            var card = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_card");
            var moment = ModHelper.Lookup<Action<string, string, string, Row, Action<Row>>>("nightrun", "register_moment");
            if (card == null || moment == null) return;
            card("yourmod.acid", Acid());
            moment("yourmod", "acid_heal", "card_played", null, AfterAcid);
        }
        // [/foe_register_card]

        // [foe_gunner]
        private static Row Guard()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "like", "thief_gun" },                     // 拿枪的，开枪、换弹都照他 | Shoots and reloads like him
                { "name", "yourmod:guard" },
                { "gun", "yourmod.enemy_rifle" },            // 你登记过、写了 pool_base 的枪 | A gun you registered with pool_base
                { "armor", "standard" },
                { "hp", 80 },
                { "attitude", "territorial" },               // 先喝问 | Challenges the player first
            };
        }
        // [/foe_gunner]

        // [foe_elite]
        private static Row Brute()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "like", "scavenger" },
                { "name", "yourmod:brute" },
                { "affix", "thick_skin" },                   // 一出场就是精锐，带这条词条 | An elite from the start, with this affix
                { "hp", 120 },
            };
        }
        // [/foe_elite]

        // [foe_borrow]
        private static Row Hound()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "like", "thief_knife" },
                { "name", "yourmod:hound" },
                { "move", 6 },
                { "deck", "rat" },                           // 照老鼠的打法 | Fights the way rats do
            };
        }
        // [/foe_borrow]

        // [foe_tuned]
        private static Row TunedDeck()
        {
            return new Row
            {
                { "pursue", 3 },                             // 追击 3 张 | Three Pursue cards
                { "sweep", 1 },
                { "rush", new Row { { "count", 2 }, { "move_add", 2 }, { "damage_add", -5 }, { "name", "yourmod:lunge" } } },
            };
        }
        // [/foe_tuned]

        // [foe_card_ring]
        private static Row Slam()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "name", "yourmod:slam" },
                { "desc", "yourmod:slam_desc" },
                { "aim", "ring" },                           // 他身边一圈 | Everything around him
                { "reach", 2 },
                { "windup", true },
                { "pain", 10 },
                { "push", true },
            };
        }
        // [/foe_card_ring]

        // [foe_card_trail]
        private static Row Drip()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "name", "yourmod:drip" },
                { "desc", "yourmod:drip_desc" },
                { "aim", "line" },
                { "reach", 5 },
                { "strike", false },                         // 不直接打人，只留一条 | Does not hit, only leaves a line
                { "leave", new Row { { "rounds", 2 }, { "pain", 5 }, { "name", "yourmod:goo" } } },
            };
        }
        // [/foe_card_trail]

        // [foe_target]
        private static object GoForDog(Row ctx)
        {
            // 场上有站着的友方，就让他们都去打它；没有就照长夜的打 | If an ally is standing, send everyone after it; otherwise they act on their own
            Row dog = Array.Find((Row[])ctx["units"], u => (bool)u["ours"] && !(bool)u["hero"] && !(bool)u["down"]);
            if (dog == null) return null;
            var orders = new List<Row>();
            foreach (Row foe in (Row[])ctx["foes"]) orders.Add(new Row { { "who", foe["id"] }, { "target", dog["id"] } });
            return orders;
        }
        // [/foe_target]

        // [foe_ask]
        private static object AskServer(Row ctx)
        {
            var later = (Func<int, Action<object>>)ctx["later"];
            Action<object> answer = later(8);                  // 最多等 8 秒 | wait up to 8 seconds
            MyServer.Ask(ctx, orders => answer(orders));       // 回来以后，从哪个线程叫都行 | call it from any thread when the reply arrives
            return null;                                       // 先不给指令 | no orders yet
        }
        // [/foe_ask]

        /// <summary>你自己的联网代码，这里只占个位 | Your own network code; only a placeholder here</summary>
        private static class MyServer
        {
            public static void Ask(Row ctx, Action<object> done) { done(null); }
        }

        // 三只守着一圈，圈外不理你；倒下一半，剩下的就散 | Three of them watch a circle and leave you alone outside it; once half are down, the rest run
        private static Row WildDog()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "like", "rat" },
                { "name", "yourmod:wild_dog" },
                { "hp", 35 },
                { "damage", 10 },
                { "pack", "wild_dogs" },
                { "guard", 4 },
                { "rout_pct", 50 },
            };
        }

        // 揣着 25 的信使：谁也不惹，翻了脸就往门口跑 | A courier carrying 25: bothers nobody, and runs for the door once he turns hostile
        private static Row Courier()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "like", "scavenger" },
                { "name", "yourmod:courier" },
                { "attitude", "neutral" },
                { "carries", 25 },
                { "runs_when_alerted", true },
            };
        }

        // 登在时机 dropped 上：他倒下，记下这一趟捡到多少 | Registered on the dropped moment: count what he had for this trip
        private static void Dropped(Row ctx)
        {
            if (!(ctx["carries"] is int)) return;
            var get = (Func<Row, Row>)ctx["trip_get"];
            var set = (Func<Row, Row>)ctx["trip_set"];
            int had = (int)get(new Row { { "name", "found" } })["value"];
            set(new Row { { "name", "found" }, { "value", had + (int)ctx["carries"] } });
        }
    }
}
