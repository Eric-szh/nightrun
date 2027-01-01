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

        // [site_solid]
        private static void RegisterCrate()
        {
            var solid = ModHelper.Lookup<Action<string, string, Row>>("nightrun", "register_solid");
            if (solid == null) return;                       // 接口版本 17 起 | Interface version 17
            solid("yourmod", "yourmod:crate", new Row
            {
                { "front", new[] { 5, 13, 37, 19 } },        // 图上的正面：左、上、宽、高 | The front in the picture: left, top, width, height
                { "top", new[] { 9, 1, 32, 12 } },           // 图上的顶面 | The top in the picture
                { "deep", 70 },                              // 深 0.7 格 | 0.7 tiles deep
            });
        }
        // [/site_solid]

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

        // [site_zones]
        private static Row SquareMap(Row site)
        {
            site["zones"] = new[]
            {
                new Row { { "id", "square" }, { "name", "yourmod:zone_square" }, { "color", "#529A97" }, { "spotted", false }, { "crowd", false }, { "alarm", false }, { "needs", false }, { "headscarf_anytime", true } },   // 广场：公共场合 | The square is a public place
                new Row { { "id", "inside" }, { "name", "yourmod:zone_inside" }, { "color", "#C87145" } },              // 里面：什么都不写就照常 | Inside: the usual rules
            };
            return new Row
            {
                { "id", "square" },
                { "entry_exit", true },                      // 从哪进来，就能从哪撤 | You can leave the way you came in
                { "stations", new[]
                    {
                        new Row { { "col", 1 }, { "row", 1 }, { "kind", "trade" }, { "danger", 1 }, { "rooms", "market" }, { "zone", "square" }, { "never_blocks", true } },
                        new Row { { "col", 2 }, { "row", 1 }, { "kind", "fetch" }, { "danger", 3 }, { "rooms", "store" }, { "zone", "inside" }, { "name", "yourmod:room_store" }, { "vault", true } },   // 没有核心房，好货在这间 | No core room; the best loot is here
                        new Row { { "col", 1 }, { "row", 2 }, { "kind", "stop" }, { "zone", "square" } },   // 不打仗的一站 | A station without a fight
                    }
                },
                { "entries", new[] { new[] { 0, 1 } } },
                { "exits", new[] { new Row { { "col", 3 }, { "row", 1 }, { "goods", "parts" } } } },
                { "links", new[]
                    {
                        new Row { { "a", "E0" }, { "b", 0 } },
                        new Row { { "a", 0 }, { "b", 1 } },
                        new Row { { "a", 0 }, { "b", 2 } },
                        new Row { { "a", "X0" }, { "b", 1 } },
                    }
                },
            };
        }
        // [/site_zones]

        // [site_stop]
        // 登在 depart：一半的趟，这一站不在 | Registered on depart: the station is missing on half of the trips
        private static void MaybeAway(Row ctx)
        {
            if ((bool)Do(ctx, "roll", new Row { { "chance", 500 } })["yes"]) Do(ctx, "absent", new Row { { "room", 2 } });
        }

        // 登在 arrive：走到了，接下一件事，右栏挂一行 | Registered on arrive: take on a job and show a line in the right column
        private static void TakeJob(Row ctx)
        {
            if ((bool)ctx["preview"]) return;
            if ((int)Do(ctx, "trip_get", new Row { { "name", "yourmod.job" } })["value"] != 0) return;   // 接过了 | Already taken
            Do(ctx, "trip_set", new Row { { "name", "yourmod.job" }, { "value", 1 } });
            Do(ctx, "trip_set", new Row { { "name", "yourmod.pass" }, { "value", 1 } });   // 里面的人放行一次 | People inside let you pass once
            Do(ctx, "route_note", new Row { { "name", "job" }, { "text", "yourmod:depot_job" } });
            Do(ctx, "complete", null);
        }

        // 登在 room_done：1 号房做完，事情办成，那一行拿掉 | Registered on room_done: room 1 completed, job done, line removed
        private static void JobDone(Row ctx)
        {
            if ((bool)ctx["preview"] || (int)((Row)ctx["room"])["id"] != 1) return;
            if ((int)Do(ctx, "trip_get", new Row { { "name", "yourmod.job" } })["value"] != 1) return;
            Do(ctx, "trip_set", new Row { { "name", "yourmod.job" }, { "value", 2 } });
            Do(ctx, "route_note", new Row { { "name", "job" } });
        }
        // [/site_stop]

        // [dialog]
        // 弹一个对话框：清掉就换东西，也可以花 30 信用点买 | Show a dialog: bring the thing back for a reward, or buy one for 30 credits
        private static void Keeper(Row ctx)
        {
            if (ctx.ContainsKey("preview") && (bool)ctx["preview"]) return;
            if (ctx.ContainsKey("complete")) Do(ctx, "complete", null);   // 当 stop 站的 arrive 用时要标成完成，不然后面的站走不到 | as a stop's arrive it must mark the station done, or the stations behind it stay unreachable
            bool rich = (int)Do(ctx, "cash", null)["value"] >= 30;
            Do(ctx, "show_dialog", new Row
            {
                { "who", "yourmod:keeper" },
                { "look", "maleScav1" },                                        // 原版顾客的立绘 | A portrait of the base game's customers
                { "lines", new[] { "yourmod:keeper_hello", "yourmod:keeper_offer" } },   // 一句一页 | One page per line
                { "choices", new[]
                    {
                        new Row { { "text", "yourmod:keeper_trade" }, { "pays", "yourmod:keeper_reward" }, { "act", new Action<Row>(Trade) } },
                        new Row { { "text", "yourmod:keeper_buy" }, { "can", rich ? (object)true : "yourmod:keeper_poor" }, { "act", new Action<Row>(Buy) } },
                        new Row { { "text", "yourmod:keeper_leave" } },          // 不写 act：只关掉 | No act: just closes
                    }
                },
            });
        }

        // 收两卷线缆，照优质那一档抽一件给他 | Take two coils of wire, then give one item of the good tier
        private static void Trade(Row ctx)
        {
            if ((bool)Do(ctx, "take_item", new Row { { "item", "wire" }, { "count", 2 } })["ok"]) Do(ctx, "draw_loot", new Row { { "tier", "good" } });
            else Do(ctx, "show_dialog", new Row { { "who", "yourmod:keeper" }, { "look", "maleScav1" }, { "lines", "yourmod:keeper_no_wire" } });
        }

        // 付了钱才给 | Give it only once the money is paid
        private static void Buy(Row ctx)
        {
            if ((bool)Do(ctx, "pay", new Row { { "amount", 30 } })["ok"]) Do(ctx, "give_item", new Row { { "item", "bandage_item" }, { "count", 2 } });
        }
        // [/dialog]

        // [counter]
        // 摆摊：卖三样，收东西打七折，手上带 200 | A stall: three goods, buys at 70%, carries 200
        private static void Shop(Row ctx)
        {
            Do(ctx, "open_trade", new Row
            {
                { "name", "shop" }, { "who", "yourmod:keeper" }, { "look", "maleScav1" }, { "lines", "yourmod:keeper_shop" },
                { "goods", new object[] { "bandage_item", new Row { { "item", "wire" }, { "count", 2 } }, new Row { { "tier", "good" } } } },
                { "sell", 120 }, { "buy", 70 }, { "budget", 200 },
                { "refuses", new[] { "metal_ingot" } },
            });
        }

        // 交两卷线缆、一卷绷带，换一支手电筒和 30 信用点 | Hand over two wires and a bandage for a flashlight and 30 credits
        private static void Errand(Row ctx)
        {
            Do(ctx, "open_handover", new Row
            {
                { "who", "yourmod:keeper" }, { "look", "maleScav1" }, { "lines", "yourmod:keeper_errand" },
                { "wants", new object[] { new Row { { "item", "wire" }, { "count", 2 } }, "bandage_item" } },
                { "gives", new object[] { "flashlight" } }, { "pays", "yourmod:keeper_errand_pays" },   // 手电筒单子上自己会列，pays 只写那 30 信用点 | The list shows the flashlight by itself; pays is only for the 30 credits
                { "act", new Action<Row>(ErrandDone) },          // 交成了才叫 | Called only after the handover
            });
        }

        // 单子上写的 30 信用点在这里给 | Gives the 30 credits written on the list
        private static void ErrandDone(Row ctx) { Do(ctx, "earn", new Row { { "amount", 30 } }); }
        // [/counter]

        // [site_room_rules]
        // 登在 room_setup：接了事的，头一个看见你的人放行 | Registered on room_setup: with the job, the first person to see you lets you pass
        private static void KnownFace(Row ctx)
        {
            if ((int)((Row)ctx["room"])["id"] != 1) return;
            Do(ctx, "no_challenge", null);                   // 不喝问，看见就翻脸 | Hostile on sight, no challenge first
            Do(ctx, "let_go", new Row { { "name", "yourmod.pass" } });   // 照 yourmod.pass 里的数放几次 | As many times as the number in yourmod.pass
            Do(ctx, "people", new Row { { "n", -1 } });      // 少一个人 | One person fewer
            Do(ctx, "notice", new Row { { "n", 1 } });       // 每个人多看 1 格 | Everyone notices from 1 tile farther
            Do(ctx, "send_home", new Row { { "item", "furnace" } });   // 地上一台搬不走的熔炉，做完这间、撤离时送回店 | A furnace that stays put; complete the room and it is sent to the store on extraction
        }
        // [/site_room_rules]

        // [site_locked_box]
        // 和地点一起登记，在 register_site 之前 | Register it with the site, before register_site
        private static void RegisterCrate(Func<string, object> lookup)
        {
            var box = lookup("register_locked_box") as Action<string, string, Row>;
            if (box == null) return;                         // 长夜的接口版本低于 10 | The Long Night is older than API version 10
            box("yourmod", "crate", new Row
            {
                { "name", "yourmod:crate" },
                { "layers", new[]
                    {
                        new Row { { "steps", new[] { 5, 7 } }, { "goods", new Row { { "any", 2 } } } },   // 外层：照普通箱子抽 2 件 | Outer layer: 2 items at ordinary odds
                        new Row { { "steps", new[] { 5, 7 } }, { "goods", new Row { { "good", 1 }, { "hot", 1 } } } },   // 里层：好货、抢手货各 1 件 | Inner layer: 1 good and 1 hot item
                    }
                },
                { "on_take", (Action<Row>)TookFromCrate },
            });
        }

        // 布局里的 L 是它 | L in a layout is this box
        private static Row CrateLegend() { return new Row { { "L", "yourmod:crate" } }; }

        // 登在 room_setup：接了主人的活，2 号房那只随便拆，同屋别的箱子照旧算偷 | Registered on room_setup: hired by the owner, you may open the one in room 2; other containers there are still theft
        private static void HiredToOpen(Row ctx)
        {
            if ((int)((Row)ctx["room"])["id"] != 2 || (int)Do(ctx, "trip_get", new Row { { "name", "yourmod.job" } })["value"] != 1) return;
            Do(ctx, "locked_box", new Row { { "kind", "yourmod:crate" }, { "not_theft", true } });
        }

        // 从箱子里拿走一件叫一次 | Called for each item taken out
        private static void TookFromCrate(Row ctx)
        {
            if ((bool)((Row)ctx["box"])["not_theft"]) Do(ctx, "trip_set", new Row { { "name", "yourmod.kept" }, { "value", 1 } });   // 记下来，trip_end 里再算账 | Remember it and settle up in trip_end
        }
        // [/site_locked_box]

        // [site_event]
        // 和 register_site 一起登；站上写 { "kind", "stop" }, { "events", true } 就会抽到它 | Register it along with your site; a station with { "kind", "stop" }, { "events", true } can draw it
        private static void RegisterEvents()
        {
            var add = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_event");
            if (add == null) return;   // 长夜太旧 | The Long Night is too old
            add("yourmod.lost_porter", new Row
            {
                { "source", "yourmod" },
                { "sites", new[] { "yourmod.depot" } },   // 不写就是哪里都出 | Leave out to allow every site
                { "weight", 2 },
                { "when", (Func<Row, bool>)(ctx => (int)ctx["day"] >= 3) },
                { "still", (Func<Row, bool>)(ctx => Unseen(ctx) >= 0) },   // 没有没进过的房间，就换下一件 | If every room has been entered, the next event takes its place
                { "who", "yourmod:porter_name" },
                { "lines", new[] { "yourmod:porter_line" } },
                { "choices", new[]
                    {
                        new Row
                        {
                            { "text", "yourmod:porter_cut_power" }, { "pays", "yourmod:porter_cut_power_note" },
                            { "can", (Func<Row, string>)(ctx => (bool)ctx["spotted"] ? "yourmod:porter_scared" : null) },   // 被发现过就灰着，写原因 | Greyed out with a reason once spotted
                            { "act", (Action<Row>)(ctx => Do(ctx, "dark", new Row { { "room", Unseen(ctx) } })) },
                        },
                        new Row { { "text", "yourmod:porter_pass" } },   // 什么都不做 | Does nothing
                    }
                },
            });
        }

        // 头一间没进过、要打仗的房；没有是 -1 | The first room with a fight that has not been entered; -1 if there is none
        private static int Unseen(Row ctx)
        {
            foreach (Row room in (Row[])ctx["rooms"])
                if (!(bool)room["entered"] && (string)room["kind"] != "stop" && (string)room["kind"] != "rest") return (int)room["id"];
            return -1;
        }
        // [/site_event]

        // [site_ambush]
        private static void AddAmbush(Row site)
        {
            site["ambush"] = new Row
            {
                { "fight", new[] { "scavenger", "thief_knife" } },   // 第 1 个是拾荒客，第 2 个拿刀，再多的用第一个名字 | The first is a scavenger, the second has a knife, any more use the first name
                { "question", "scavenger" },         // 盘问的人 | Someone who questions you
                { "fight_count", new[] { 2, 3 } },   // 开打来 2 到 3 个 | Two or three people in a fight
                { "rooms", new[] { new Row
                    {
                        { "map", new[]
                            {
                                "....h.......",
                                "P..........E",
                                ".....h...h..",
                            }
                        },
                        { "fight", new[] { new[] { 7, 0 }, new[] { 9, 1 }, new[] { 7, 2 } } },   // 开打的人站哪 | Where they stand in a fight
                        { "talk", new[] { new[] { 4, 1 } } },   // 盘问的人站哪 | Where the one who questions you stands
                    } }
                },
            };
        }
        // [/site_ambush]

        // [site_theme]
        private static void AddColdStore(Row site)
        {
            // 两种箱子：冷柜，和隔间里的保险柜 | Two kinds of containers: a fridge, and a safe for the vault
            site["box_kinds"] = new[]
            {
                new Row { { "id", "yourmod.fridge" }, { "name", "yourmod:fridge_name" }, { "picture", "fridge" } },   // Textures/Items/fridge.png、fridge_open.png | Textures/Items/fridge.png and fridge_open.png
                new Row { { "id", "yourmod.safe" }, { "name", "yourmod:safe_name" }, { "picture", "safe" } },
            };
            site["themes"] = new[] { new Row
                {
                    { "id", "yourmod.cold_store" }, { "name", "yourmod:cold_store_name" },
                    { "rules", new[] { "cold" } },           // 站着不动会疼 | Standing still hurts
                    { "card", "med" },                       // 刷卡门收医疗部的卡 | The card door takes a medical card
                    { "item_box", new Row { { "common_medical", "yourmod.fridge" }, { "blood_bag", "yourmod.fridge" } } },
                    { "loot", new Row
                        {
                            { "common", new Dictionary<string, int> { { "common_medical", 1 } } },
                            { "good", new Dictionary<string, int> { { "blood_bag", 1 } } },
                            { "tier_basis", new[] { 7000, 3000, 0, 0 } },   // 几率是 0 的档不用写 | Tiers with odds of 0 can be left out
                        }
                    },
                    { "vault", new Row
                        {
                            { "box", "yourmod.safe" },
                            { "loot", new Row { { "hot", new Dictionary<string, int> { { "surgery_tool", 1 } } }, { "tier_basis", new[] { 0, 0, 10000, 0 } } } },
                        }
                    },
                } };
            ((Row)site["rooms"])["cold"] = new[] { new Row
                {
                    { "map", new[]
                        {
                            "C...#..C",
                            "P...d...",
                            "..s.#...",
                        }
                    },
                    { "box_kinds", new[] { "yourmod.fridge", "yourmod.safe" } },   // 照图上从左往右、从上往下 | Left to right, top to bottom
                } };
        }

        // 站写 theme | The station names its theme
        private static Row ColdStation()
        {
            return new Row { { "col", 2 }, { "row", 1 }, { "kind", "clear" }, { "danger", 2 }, { "rooms", "cold" }, { "theme", "yourmod.cold_store" } };
        }
        // [/site_theme]

        // [site_spots]
        // 加进 HallRooms() 那张布局 | Add to the layout in HallRooms()
        private static void MovePeople(Row layout)
        {
            layout["spots"] = new[]
            {
                // 第 9 列第 1 行的人：在原位巡逻或张望，或者换到第 8 列第 4 行 | The person at column 9, row 1 patrols or looks around there, or stands at column 8, row 4
                new Row { { "who", new[] { 9, 1 } }, { "can", new[] { "patrol", "look" } }, { "also", new[] { new Row { { "at", new[] { 8, 4 } }, { "can", new[] { "look" } } } } } },
                new Row { { "who", new[] { 6, 5 } } },
            };
            // 只有一套：一个站岗，另一个盯着他 | A single set: one stands guard, the other watches them
            layout["watch_sets"] = new[] { new[]
                {
                    new Row { { "who", new[] { 6, 5 } }, { "do", "post" } },
                    new Row { { "who", new[] { 9, 1 } }, { "do", "watch" }, { "target", new[] { 6, 5 } }, { "away", "up" } },
                } };
        }
        // [/site_spots]

        // [site_config]
        private static void FollowTheCamp(Row site)
        {
            site["normal_fewer"] = "config:NormalFewerScav";     // 普通难度少几个人 | People fewer on normal difficulty
            Row loot = (Row)site["loot"];
            loot["core_hot"] = "config:CoreHotScav";             // 核心房保底几件抢手货 | Guaranteed hot items in the core room
            loot["per_box"] = "config:LootPerBoxScav";           // 每箱几件 | Items per container
        }
        // [/site_config]

        // [site_was]
        private static void Renamed(Row site)
        {
            site["was"] = "oldmod.depot";   // 模组以前叫 oldmod：旧存档里的记录接到现在这个地点上 | the mod used to be oldmod: records in old saves carry over to this site
        }
        // [/site_was]

        // [site_person]
        // 和 register_site 一起登；站上写 { "people", new Row { { "vendor", 1 } } }，布局写 { "people_at", new Row { { "vendor", new[] { new[] { 4, 1 } } } } } | Register along with your site; the station has { "people", new Row { { "vendor", 1 } } } and the layout has { "people_at", new Row { { "vendor", new[] { new[] { 4, 1 } } } } }
        private static void RegisterPeople()
        {
            var add = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_person");
            if (add == null) return;   // 长夜太旧 | The Long Night is too old
            add("yourmod.mechanic", new Row
            {
                { "source", "yourmod" }, { "group", "vendor" },
                { "sites", new[] { "yourmod.depot" } },
                { "name", "yourmod:mechanic_name" }, { "look", "maleScav1" }, { "piece", "yourmod:mechanic" },   // Textures/Items/mechanic.png
                { "enemy", "scavenger" },   // 动起手来照拾荒者 | Fights like a scavenger
                { "weight", 3 },
                { "hello", new[] { "yourmod:mechanic_hello", "yourmod:mechanic_story" } },   // 一句一页 | One page each
                { "again", "yourmod:mechanic_again" },
                { "refuse", (Func<Row, object>)(ctx => (int)((Row)ctx["standing"])["lower"] < 0 ? "yourmod:mechanic_refuse" : null) },   // 下层区声望是负的，不搭理 | Refuses while standing with the lower deck is negative
                { "trade", new Row   // 按钮“交易”，开柜台 | The "Trade" button opens a counter
                    {
                        { "lines", "yourmod:mechanic_shop" }, { "goods", new object[] { "wire", new Row { { "tier", "good" } } } },
                        { "sell", 120 }, { "buy", 70 }, { "budget", 200 },
                    }
                },
                { "options", new[]
                    {
                        new Row
                        {
                            { "text", "yourmod:mechanic_patch" }, { "pays", "yourmod:mechanic_patch_price" },
                            { "can", (Func<Row, string>)(ctx => (int)Do(ctx, "cash", null)["value"] >= 30 ? null : "yourmod:mechanic_poor") },   // 钱不够就灰着，写原因 | Greyed out with a reason when short of money
                            { "act", (Action<Row>)(ctx => { if ((bool)Do(ctx, "pay", new Row { { "amount", 30 } })["ok"]) Do(ctx, "give_item", new Row { { "item", "wire" } }); }) },
                        },
                    }
                },
            });
        }
        // [/site_person]

        // [site_job]
        // 和上面的 register_person 一起登 | Register along with the person above
        private static void RegisterJobs()
        {
            var add = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_job");
            if (add == null) return;   // 长夜太旧 | The Long Night is too old
            // 清两间房，回来找他领钱 | Clear two rooms, then go back to him for the money
            add("yourmod.clear_rooms", new Row
            {
                { "source", "yourmod" }, { "who", "yourmod.mechanic" },
                { "name", "yourmod:clear_name" }, { "line", "yourmod:clear_line" },   // 键的字里 {0} 是办到几，{1} 是要办几次 | {0} is the progress, {1} the goal
                { "lines", new Row { { "offer", "yourmod:clear_offer" }, { "busy", "yourmod:clear_busy" }, { "ready", "yourmod:clear_ready" } } },
                { "goal", 2 }, { "pay", "yourmod:clear_pay" },
                { "reward", (Action<Row>)(ctx =>
                    {
                        Do(ctx, "earn", new Row { { "amount", 200 } });
                        Do(ctx, "add_rep", new Row { { "faction", "lower" }, { "n", 2 }, { "name", "yourmod:depot_thanks" } });
                    })
                },
            });
            // 要两卷线缆，交了就算 | Wants two coils of wire
            add("yourmod.bring_wire", new Row
            {
                { "source", "yourmod" }, { "who", "yourmod.mechanic" },
                { "name", "yourmod:wire_name" }, { "line", "yourmod:wire_line" },
                { "lines", new Row { { "offer", "yourmod:wire_offer" }, { "busy", "yourmod:wire_busy" } } },
                { "wants", new Row { { "wants", new object[] { new Row { { "item", "wire" }, { "count", 2 } } } } } },
                { "reward", (Action<Row>)(ctx => Do(ctx, "earn", new Row { { "amount", 90 } })) },
            });
        }

        // 登在 room_done：没接这件的时候什么都不发生 | Registered on room_done; does nothing while the job is not taken
        private static void CountRoom(Row ctx) { Do(ctx, "job_step", new Row { { "id", "yourmod.clear_rooms" } }); }
        // [/site_job]

        // [camp_order]
        private static void RegisterOrders()
        {
            var add = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_camp_order");
            if (add == null) return;   // 长夜太旧 | The Long Night is too old
            add("yourmod.soap", new Row { { "source", "yourmod" }, { "class", "daily" }, { "item", "yourmod_soap" }, { "markup", 40 } });
        }
        // [/camp_order]

        private static Row Do(Row ctx, string act, Row args) { return ((Func<Row, Row>)ctx[act])(args); }
    }
}
