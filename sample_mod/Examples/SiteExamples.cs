using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》"地点"一页的小例子。没有登记，只供抄；能进游戏的完整地点在 GuideSite.cs。
    /// Small examples from the guide's Sites page. Not registered; here to copy from. The complete, playable site is in GuideSite.cs.
    /// </summary>
    internal static class SiteExamples
    {
        // 下面几段里提到的字典和函数，全文在 GuideSite.cs | The full versions of these are in GuideSite.cs
        private static Row Depot() { return new Row(); }
        private static void Depart(Row ctx) { }
        private static void RoomSetup(Row ctx) { }
        private static void TripEnd(Row ctx) { }

        // [site_register]
        private static void RegisterDepot()
        {
            var site = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_site");
            if (site == null) return;                        // 没装长夜，或者版本低于 0.3.7 | The Long Night is missing or older than 0.3.7
            site("yourmod.depot", Depot());                  // 地点 ID：模组 ID、一个点、名字 | Site ID: mod ID, a dot, a name
        }
        // [/site_register]

        // [site_register_moments]
        private static void RegisterDepotMoments()
        {
            var moment = ModHelper.Lookup<Action<string, string, string, string, Row, Action<Row>>>("nightrun", "register_site_moment");
            if (moment == null) return;
            moment("yourmod", "guard", "yourmod.depot", "depart", null, Depart);
            moment("yourmod", "power", "yourmod.depot", "room_setup", null, RoomSetup);
            moment("yourmod", "thanks", "yourmod.depot", "trip_end", null, TripEnd);
        }
        // [/site_register_moments]

        // [site_second_map]
        private static Row BackMap()
        {
            return new Row
            {
                { "id", "back" },                            // 和第一张的 "main" 不同 | Must differ from "main", the first map
                { "stations", new[]
                    {
                        new Row { { "col", 1 }, { "row", 0 }, { "kind", "clear" }, { "danger", 1 }, { "rooms", "yard" } },
                        new Row { { "col", 1 }, { "row", 2 }, { "kind", "fetch" }, { "danger", 1 }, { "rooms", "store" } },
                        new Row { { "col", 2 }, { "row", 1 }, { "kind", "fetch" }, { "danger", 2 }, { "rooms", "store" }, { "core", true } },
                    }
                },
                { "entries", new[] { new[] { 0, 0 }, new[] { 0, 2 } } },
                { "exits", new[] { new Row { { "col", 3 }, { "row", 1 }, { "goods", "parts" } } } },
                { "links", new[]
                    {
                        new Row { { "a", "E0" }, { "b", 0 } },
                        new Row { { "a", "E1" }, { "b", 1 } },
                        new Row { { "a", 0 }, { "b", 2 } },  // 先横后竖 | Across, then down
                        new Row { { "a", 1 }, { "b", 2 } },
                        new Row { { "a", 2 }, { "b", "X0" } },
                    }
                },
            };
        }
        // [/site_second_map]

        // [site_side_and_shortcut]
        private static Row MapWithShortcut()
        {
            return new Row
            {
                { "id", "main" },
                { "stations", new[]
                    {
                        new Row { { "col", 1 }, { "row", 1 }, { "kind", "clear" }, { "danger", 1 }, { "rooms", "yard" } },
                        new Row { { "col", 2 }, { "row", 1 }, { "kind", "rest" } },
                        new Row { { "col", 3 }, { "row", 1 }, { "kind", "fetch" }, { "danger", 2 }, { "rooms", "store" }, { "core", true } },
                        new Row { { "col", 1 }, { "row", 0 }, { "kind", "fetch" }, { "danger", 1 }, { "rooms", "store" }, { "side", true } },   // 旁支 | The side branch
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
                        new Row { { "a", 0 }, { "b", 3 } },  // 去旁支的普通线 | The normal link to the side branch
                        new Row { { "a", 3 }, { "b", 2 }, { "kind", "shortcut" } },   // 检修通道：旁支直通核心房 | The shortcut: side branch straight to the core room
                    }
                },
            };
        }
        // [/site_side_and_shortcut]

        // [site_gauntlet]
        // 加在 stations 最后，它是第 3 站 | Goes last in stations, so it is station 3
        private static Row GauntletStation()
        {
            return new Row { { "col", 3 }, { "row", 2 }, { "kind", "clear" }, { "danger", 3 }, { "rooms", "den" }, { "boss", true } };
        }

        // 加进 links：从核心房进 | Goes in links: entered from the core room
        private static Row GauntletLink()
        {
            return new Row { { "a", 2 }, { "b", 3 } };
        }

        // 加进 rooms，组名 "den" | Goes in rooms, under the group name "den"
        private static Row[] GauntletRooms()
        {
            return new[]
            {
                new Row { { "map", new[]
                    {
                        "...........",
                        "...h....b..",
                        "P......B..M",
                        "...h....b..",
                        "..........C",
                    } }
                },
            };
        }

        // 地点的 boss 一栏 | The site's boss field
        private static Row GauntletSettings()
        {
            return new Row
            {
                { "hp_expert", 10 },
                { "hp_master", 20 },
                { "extras", new Dictionary<string, int> { { "yourmod.sealed_parcel", 1 } } },   // 必出一件 | One always drops
                { "gun_mods", new[] { "rds", "laser" } },    // 两样里必出一样 | One of the two always drops
            };
        }
        // [/site_gauntlet]

        // [site_sneak]
        // 站：kind 写 sneak | The station: kind is sneak
        private static Row HallStation()
        {
            return new Row { { "col", 1 }, { "row", 1 }, { "kind", "sneak" }, { "danger", 1 }, { "rooms", "hall" } };
        }

        // 加进 rooms，组名 "hall" | Goes in rooms, under the group name "hall"
        private static Row[] HallRooms()
        {
            return new[]
            {
                new Row
                {
                    { "private", true },                     // 别人的家 | Someone's home
                    { "patrols", new[] { new[] { 9, 1, 12, 1 } } },   // 第 9 列第 1 行的人，走到第 12 列再走回来 | The person at column 9, row 1 walks to column 12 and back
                    { "map", new[]
                        {
                            "......#......C",
                            "..h...#..s....",
                            "......#.......",
                            "P............E",
                            "...#......h...",
                            "...#..s.......",
                            "...#..........",
                        }
                    },
                },
            };
        }
        // [/site_sneak]

        // [site_own_loot]
        private static Row OwnLoot()
        {
            return new Row
            {
                { "common", new Dictionary<string, int> { { "wire", 30 }, { "yourmod.sealed_parcel", 10 } } },   // 第一件常货 75% 是 wire、25% 是包裹 | The first common item is wire 75% of the time and a parcel 25%
                { "good", new Dictionary<string, int> { { "metal_ingot", 1 } } },
                { "hot", new Dictionary<string, int> { { "surgery_tool", 1 } } },
                { "jackpot", new Dictionary<string, int> { { "portable_water_purifier", 1 } } },
                { "tier_basis", new[] { 5000, 3500, 1300, 200 } },   // 常货 50%、好货 35%、抢手货 13%、头彩 2% | Common 50%, good 35%, hot 13%, jackpot 2%
                { "per_box", new[] { 2, 3, 5 } },            // 普通箱 2 件，目标箱 3 件，核心房目标箱 5 件 | Container 2, target 3, core room target 5
                { "classes", new Row
                    {
                        { "parts", new Row { { "name", "yourmod:goods_parts" }, { "items", new[] { "wire", "yourmod.sealed_parcel" } } } },
                    }
                },
                { "prices", new Dictionary<string, int> { { "yourmod.sealed_parcel", 45 } } },
            };
        }
        // [/site_own_loot]

        // [site_small_fields]
        private static void Decorate(Row site)
        {
            site["ground_junk"] = 3;                         // 每间房地上 3 件小垃圾 | 3 pieces of junk on the floor of every room
            site["alarm_pct"] = 30;                          // 能装警报的房，每间 30% | Each eligible room has a 30% chance of an alarm
            site["look"] = "den";                            // 换一套掩体和箱子的图 | Another set of cover and container art
            site["ambience"] = "dumping_ground";             // 垃圾场的环境音 | The dumping ground's ambience
        }
        // [/site_small_fields]

        // [site_core_guards]
        private static void GuardTheCore(Row ctx)
        {
            foreach (Row room in (Row[])ctx["rooms"])
                if ((bool)room["core"]) Do(ctx, "extra_people", new Row { { "room", room["id"] }, { "n", 2 } });
        }
        // [/site_core_guards]

        // [site_same_when_scouted]
        // 登在 depart：三成的趟，里面的人有防备 | Registered on depart: on 30% of trips the people are on guard
        private static void DecideMood(Row ctx)
        {
            bool wary = (bool)Do(ctx, "roll", new Row { { "chance", 300 } })["yes"];   // 千分之 300 | 300 in a thousand
            Do(ctx, "trip_set", new Row { { "name", "wary" }, { "value", wary ? 1 : 0 } });
        }

        // 登在 room_setup：照记下的数做 | Registered on room_setup: follow the stored number
        private static void ApplyMood(Row ctx)
        {
            if ((int)Do(ctx, "trip_get", new Row { { "name", "wary" } })["value"] == 1) Do(ctx, "wary", null);
        }
        // [/site_same_when_scouted]

        // [site_reputation]
        private static void Reputation(Row ctx)
        {
            bool left = (string)ctx["way"] == "left";
            int rooms = ((int[])ctx["done"]).Length;         // 做完了几间 | How many rooms were completed
            if (left && rooms >= 3) Do(ctx, "add_rep", new Row { { "faction", "lower" }, { "n", 2 }, { "name", "yourmod:depot_thanks" } });
        }
        // [/site_reputation]

        // [site_count_trips]
        private static void CountTrips(Row ctx)
        {
            int trips = ModHelper.GetModDataInt("yourmod", "depot_trips", 0);
            ModHelper.SetModDataInt("yourmod", "depot_trips", trips + 1);
        }
        // [/site_count_trips]

        private static Row Do(Row ctx, string act, Row args) { return ((Func<Row, Row>)ctx[act])(args); }
    }
}
