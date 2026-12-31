using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 一个自己的敌人：僵尸，会朝你吐酸。和《附属模组指南》“敌人”一页的例子是同一份，摆在 GuideSite 的 yard 里。
    /// An enemy of your own: a zombie that spits acid. Same code as the examples in the guide; GuideSite puts it in the yard.
    /// </summary>
    public static class GuideFoe
    {
        // 指南的敌人从这里开始 | The guide's enemy starts here
        static Row Zombie()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "like", "thief" },                  // 没写的栏全跟小偷 | every field left out follows the thief
                { "name", "yourmod:zombie" },
                { "desc", "yourmod:zombie_desc" },
                { "picture", "yourmod:zombie" },      // Textures/Items/zombie.png
                { "body", "yourmod:zombie" },         // 会动的人（接口版本 16），见 GuideFigure.cs；旧版照上面那张图画 | an animated figure (interface 16); older versions draw the picture above
                { "hp", 90 },
                { "move", 3 },
                { "damage", 14 },
                { "attack", "unarmed" },
                { "feels_pain", false },
                { "firm", true },
                { "rep", false },
                { "drops", new Row { { "raw_meat", 40 } } },
                { "deck", new Row { { "pursue", 3 }, { "yourmod.acid", 2 } } },
            };
        }
        // 指南的敌人到这里 | The guide's enemy ends here

        // 指南的卡从这里开始 | The guide's card starts here
        static Row Acid()
        {
            return new Row
            {
                { "source", "yourmod" },
                { "name", "yourmod:acid" },
                { "desc", "yourmod:acid_desc" },
                { "aim", "square" },                  // 你站的那格为中心一块 | a block centred on the cell you stand in
                { "reach", 6 },
                { "size", 1 },
                { "windup", true },
                { "leave", new Row { { "rounds", 3 }, { "damage", 4 }, { "name", "yourmod:acid_pool" }, { "color", "#7FBF3F" } } },
            };
        }

        // 酸喷到了人，他回 5 点生命 | When the acid hits someone, he heals 5
        static void AfterAcid(Row ctx)
        {
            if ((string)ctx["card"] != "yourmod.acid" || ((int[])ctx["hit"]).Length == 0) return;
            ((Func<Row, Row>)ctx["heal"])(new Row { { "target", ((Row)ctx["who"])["id"] }, { "amount", 5 } });
        }
        // 指南的卡到这里 | The guide's card ends here

        // 指南的指挥从这里开始 | The guide's commander starts here
        // 有酸就吐；没有就从离得远的那一侧贴上来，几只僵尸自然围成一圈 | Spit acid when it can; otherwise come in from the far side, so several zombies end up around the player
        static object Lead(Row ctx)
        {
            var orders = new List<Row>();
            bool spat = false;                                                                    // 蓄力的一间房同时只能有一个 | only one wind-up at a time in a room
            foreach (Row foe in (Row[])ctx["foes"])
            {
                Row acid = Card(foe, "yourmod.acid"), chase = Card(foe, "pursue");
                if (acid != null && !spat) { spat = true; orders.Add(new Row { { "who", foe["id"] }, { "card", "yourmod.acid" } }); }
                else if (chase != null)
                {
                    Row[] cells = Array.FindAll((Row[])chase["cells"], c => (bool)c["hits"]);     // 站在那里打得到玩家的 | cells from which it can hit the player
                    Array.Sort(cells, (a, b) => (int)b["steps"] - (int)a["steps"]);               // 走得远的排前面 | the longest walk first
                    orders.Add(new Row { { "who", foe["id"] }, { "card", "pursue" }, { "cells", cells } });
                }
            }
            return orders;                                                                        // 没写到的人照长夜的打 | anyone you leave out acts on their own
        }

        static Row Card(Row foe, string name) { return Array.Find((Row[])foe["cards"], c => (string)c["card"] == name); }

        private static void RegisterLead(Func<string, object> lookup)
        {
            var command = lookup("register_commander") as Action<string, string, Row, Func<Row, object>>;
            if (command == null) return;                          // 没装长夜，或者接口版本低于 6 | The Long Night is missing, or its interface version is below 6
            command("yourmod", "zombie_lead", new Row { { "foes", new[] { "yourmod.zombie" } } }, Lead);
        }
        // 指南的指挥到这里 | The guide's commander ends here

        /// <summary>摆进旧仓库的清场房：对照表加一栏，布局里的 w 换成 Z | Places him in the Old Depot's clear room: adds the legend and swaps w for Z in the layout</summary>
        public static void PutInYard(Row site)
        {
            object had;
            Row legend = site.TryGetValue("legend", out had) ? (Row)had : new Row();   // 地点原有的对照表留着 | keep the legend the site already has
            legend["Z"] = "yourmod.zombie";
            site["legend"] = legend;
            var map = (string[])((Row[])((Row)site["rooms"])["yard"])[0]["map"];
            for (int y = 0; y < map.Length; y++) map[y] = map[y].Replace('w', 'Z');
        }

        /// <summary>lookup 就是 name => ModHelper.Lookup&lt;Delegate&gt;("nightrun", name) | Called from SampleMod.cs</summary>
        public static void Register(Func<string, object> lookup)
        {
            ((Action<string, Row>)lookup("register_card"))("yourmod.acid", Acid());
            ((Action<string, Row>)lookup("register_enemy"))("yourmod.zombie", Zombie());
            ((Action<string, string, string, Row, Action<Row>>)lookup("register_moment"))("yourmod", "acid_heal", "card_played", null, AfterAcid);
            RegisterLead(lookup);
        }
    }
}
