using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 一个最小的夜行地点：一张图三站、两张布局、三个函数。和《附属模组指南》“地点”一页的例子是同一份。
    /// The smallest useful night site: one map with three stations, two layouts, three functions. Same code as the example in the guide.
    /// </summary>
    public static class GuideSite
    {
        public const string ModId = "yourmod", SiteId = ModId + ".depot";

        // 指南的例子从这里开始 | The guide's example starts here
        // [site_texts]
        static Row Depot()
        {
            return new Row
            {
                { "source", "yourmod" },              // 你的模组 ID | your mod ID
                { "name", "yourmod:depot_name" },     // 字都写"模组 ID:字表键" | text is always "mod ID:localization key"
                { "who", "yourmod:depot_who" },
                { "dangers", "yourmod:depot_dangers" },
                { "loot_text", "yourmod:depot_loot" },
                { "story", "yourmod:depot_story" },
                { "picture", "yourmod:depot_card" },  // Textures/Items/depot_card.png
                { "ambience", "yourmod:hum" },        // Sounds/hum.ogg
                { "tier", 0 },
                { "people", "scavengers" },
        // [/site_texts]
                // [site_map]
                { "maps", new[] { new Row
                    {
                        { "id", "main" },
                        // 入口 -> 0 清场 -> 1 休整 -> 2 取货（核心）-> 撤离点 | entry -> 0 clear -> 1 rest -> 2 fetch (core) -> exit
                        { "stations", new[]
                            {
                                new Row { { "col", 1 }, { "row", 1 }, { "kind", "clear" }, { "danger", 1 }, { "rooms", "yard" } },
                                new Row { { "col", 2 }, { "row", 1 }, { "kind", "rest" } },
                                new Row { { "col", 3 }, { "row", 1 }, { "kind", "fetch" }, { "danger", 2 }, { "rooms", "store" }, { "core", true } },
                            }
                        },
                        { "entries", new[] { new[] { 0, 1 } } },
                        { "exits", new[] { new Row { { "col", 4 }, { "row", 1 }, { "goods", "parts" } } } },
                        { "links", new[]
                            {
                                new Row { { "a", "E0" }, { "b", 0 } },
                                new Row { { "a", 0 }, { "b", 1 } },
                                new Row { { "a", 1 }, { "b", 2 } },
                                new Row { { "a", 2 }, { "b", "X0" } },
                            }
                        },
                    } }
                },
                // [/site_map]
                // [site_rooms]
                { "rooms", new Row
                    {
                        { "yard", new[] { new Row { { "map", new[]
                            {
                                "..........C",
                                "..h...w....",
                                "P.........E",
                                "....h..s...",
                                "...........",
                            } } } }
                        },
                        { "store", new[] { new Row { { "map", new[]
                            {
                                "......#...",
                                "..h...D..M",
                                "P.....#...",
                                "....s.#..C",
                                "......#...",
                            } } } }
                        },
                    }
                },
                // [/site_rooms]
                // [site_loot]
                { "loot", new Row
                    {
                        { "common", new Dictionary<string, int> { { "screwdriver", 30 }, { "wire", 20 }, { "yourmod.sealed_parcel", 20 } } },
                        { "good", new Dictionary<string, int> { { "metal_ingot", 20 }, { "common_medical", 20 } } },
                        { "hot", new Dictionary<string, int> { { "surgery_tool", 10 } } },
                        { "jackpot", new Dictionary<string, int> { { "portable_water_purifier", 1 } } },
                        { "classes", new Row
                            {
                                { "parts", new Row { { "name", "yourmod:goods_parts" }, { "items", new[] { "screwdriver", "wire", "metal_ingot" } } } },
                            }
                        },
                        { "prices", new Dictionary<string, int> { { "yourmod.sealed_parcel", 45 } } },   // 你自己的物品要写价 | your own items need a price
                    }
                },
            };
        }
                // [/site_loot]

        // [site_depart]
        // 出发：抽一间多两个人，记下是哪间 | On departure: pick a room, add two people, remember which
        static void Depart(Row ctx)
        {
            var open = new List<int>();
            foreach (Row room in (Row[])ctx["rooms"]) if ((string)room["kind"] != "rest") open.Add((int)room["id"]);
            int id = open[(int)Do(ctx, "pick", new Row { { "n", open.Count } })["at"]];
            Do(ctx, "extra_people", new Row { { "room", id }, { "n", 2 } });
            Do(ctx, "trip_set", new Row { { "name", "guarded" }, { "value", id + 1 } });   // 没写过是 0，所以存 id + 1 | unset reads as 0, so store id + 1
        }
        // [/site_depart]

        // [site_room_setup]
        // 进房前：那一间停电 | Before a room: cut the power in that one
        static void RoomSetup(Row ctx)
        {
            int guarded = (int)Do(ctx, "trip_get", new Row { { "name", "guarded" } })["value"] - 1;
            if ((int)((Row)ctx["room"])["id"] == guarded) Do(ctx, "dark", null);
        }
        // [/site_room_setup]

        // [site_trip_end]
        // 一趟结束：走出去的加 1 点下层区声望 | End of the trip: walking out gives 1 standing with the lower levels
        static void TripEnd(Row ctx)
        {
            if ((string)ctx["way"] == "left") Do(ctx, "add_rep", new Row { { "faction", "lower" }, { "n", 1 }, { "name", "yourmod:depot_thanks" } });
        }
        // [/site_trip_end]

        // [site_button]
        // 喊话：一趟一次 | Call out: once per trip
        static void Radio(Row ctx)
        {
            if ((int)Do(ctx, "trip_get", new Row { { "name", "yourmod.radio" } })["value"] == 1) { Do(ctx, "refuse", new Row()); return; }
            Do(ctx, "trip_set", new Row { { "name", "yourmod.radio" }, { "value", 1 } });
            Do(ctx, "play", new Row { { "sound", "radio" } });   // 换成你模组里声音的名字 | use the name of a sound in your mod
        }
        // [/site_button]

        // [site_do]
        static Row Do(Row ctx, string act, Row args) { return ((Func<Row, Row>)ctx[act])(args); }
        // [/site_do]
        // 指南的例子到这里 | The guide's example ends here

        /// <summary>lookup 就是 name => ModHelper.Lookup&lt;Delegate&gt;("nightrun", name) | Called from SampleMod.cs</summary>
        public static void Register(Func<string, object> lookup)
        {
            Row depot = Depot();
            GuideFoe.PutInYard(depot);   // 指南“敌人”一页的第 3 步；没做敌人就删掉这一行 | Step 3 of the Enemies page; delete this line if you have no enemy
            ((Action<string, Row>)lookup("register_site"))(SiteId, depot);
            var moment = (Action<string, string, string, string, Row, Action<Row>>)lookup("register_site_moment");
            moment(ModId, "guard", SiteId, "depart", null, Depart);
            moment(ModId, "power", SiteId, "room_setup", null, RoomSetup);
            moment(ModId, "thanks", SiteId, "trip_end", null, TripEnd);
            var action = lookup("register_action") as Action<string, string, Row, Action<Row>>;   // 旧版没有 | older versions lack it
            if (action != null) action(ModId, "radio", new Row { { "name", "yourmod:radio_name" }, { "desc", "yourmod:radio_desc" }, { "ap", 1 } }, Radio);
        }
    }
}
