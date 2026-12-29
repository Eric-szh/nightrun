using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 一棵升级树、长夜炮塔树上的一格、一种零件盘扩展、三件炮塔零件（接口版本 12）。和《附属模组指南》“升级树和炮塔零件”一页的例子是同一份。
    /// An upgrade tree, one upgrade on the turret's tree, a board extension and three turret parts (interface version 12). Same code as the examples on the guide's Upgrade Trees and Turret Parts page.
    /// </summary>
    internal static class GuideUpgrade
    {
        // 指南的电钻从这里开始 | The guide's drill starts here
        public static GameItem Drill()
        {
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.drill");
            item.SetSpriteAndShape("Items/items_misc", "manual1");    // 借原版的图，换成你自己的 | a vanilla picture; use your own
            item.name = ModHelper.GetLocalized("yourmod", "drill_name");
            item.SetValue(120);
            return item;
        }
        // 指南的电钻到这里 | The guide's drill ends here

        // 指南的升级树从这里开始 | The guide's tree starts here
        static void RegisterDrill(Action<string, string, Row> tree, Action<string, string, string, Row> upgrade)
        {
            tree("yourmod", "drill", new Row { { "item", "yourmod.drill" }, { "title", "yourmod:drill_tree" } });
            upgrade("yourmod", "drill", "motor", new Row
            {
                { "name", "yourmod:motor" },
                { "desc", new object[] { "yourmod:motor_desc", 20 } },    // 说明里的 {0} 是 20 | {0} in the text is 20
                { "need", 2 },                                            // 每级 2 个普通电子元件 | 2 common electronics per level
                { "levels", 2 },
                { "on_upgrade", new Action<Row>(Upgraded) },
            });
            upgrade("yourmod", "drill", "bit", new Row
            {
                { "name", "yourmod:bit" },
                { "desc", "yourmod:bit_desc" },
                { "material", "rare" },
                { "col", 1 },                                             // 画在右边一列 | drawn one column to the right
                { "after", new[] { new Row { { "upgrade", "motor" }, { "level", 1 } } } },   // 电机到 1 级才能升 | needs motor level 1
            });
        }

        // 升完一级叫一次 | called after each level
        static void Upgraded(Row x)
        {
            var item = (GameItem)x["item"];
            int level = (int)x["level"];
            item.ModifyTag("yourmod.motor", t => t.Enable().SetInt(level), true);    // 记在物品上，你的模组别处照它算 | kept on the item for the rest of your mod to read
            item.SyncModifiedState();
        }
        // 指南的升级树到这里 | The guide's tree ends here

        // 指南的试用从这里开始 | The guide's try-it starts here
        // 试的时候用：每次读档往店里放一把 | For testing: puts one in your store on every load
        public static void PutDrillInStore()
        {
            ModHook.OnGameLoadedLate += () =>
            {
                GameItem drill = ModHelper.SpawnItem("yourmod.drill");
                if (drill != null) ModHelper.MoveItemToInventory(drill);
            };
        }
        // 指南的试用到这里 | The guide's try-it ends here

        // 指南的炮塔树从这里开始 | The guide's turret upgrade starts here
        static void RegisterTurretUpgrade(Action<string, string, string, Row> upgrade)
        {
            upgrade("yourmod", "nightrun:turret", "paint", new Row
            {
                { "name", "yourmod:paint" },
                { "desc", "yourmod:paint_desc" },
                { "col", 0 },
                { "row", 3.5 },                                           // 长夜的格画到第 2.5 行 | The Long Night's own go down to row 2.5
                { "need", 2 },
                { "after", new[] { new Row { { "upgrade", "nightrun:hp" }, { "level", 1 } } } },   // 生命上限到 1 级 | needs Max HP level 1
                { "on_upgrade", new Action<Row>(Painted) },
            });
        }

        static void Painted(Row x)
        {
            var turret = (GameItem)x["item"];
            turret.ModifyTag("yourmod.paint", t => t.Enable().SetInt((int)x["level"]), true);
            turret.SyncModifiedState();
        }
        // 指南的炮塔树到这里 | The guide's turret upgrade ends here

        // 指南的扩展从这里开始 | The guide's board piece starts here
        static void RegisterBoard(Action<string, string, Row> piece)
        {
            piece("yourmod", "corner", new Row
            {
                { "board", "turret" },
                { "name", "yourmod:corner" },
                { "cells", new[] { At(0, 0), At(0, 1), At(0, 2), At(1, 2) } },   // L 形，4 格 | an L of 4 cells
            });
        }

        static Row At(int x, int y) { return new Row { { "x", x }, { "y", y } }; }
        // 指南的扩展到这里 | The guide's board piece ends here

        // 指南的零件物品从这里开始 | The guide's part items start here
        public static GameItem Cap() { return PartItem("yourmod.spare_cap", "spare_cap", 60); }      // spare_cap.png 16×16 像素，占 1×1 格 | 16x16 pixels, 1x1 cells
        public static GameItem Scrap() { return PartItem("yourmod.scrap_plate", "scrap_plate", 40); } // 32×16 像素，占 2×1 格 | 32x16 pixels, 2x1 cells
        public static GameItem Buzzer() { return PartItem("yourmod.buzzer", "buzzer", 150); }        // 32×16 像素，占 2×1 格 | 32x16 pixels, 2x1 cells

        static GameItem PartItem(string id, string picture, int value)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(id);
            item.SetSpriteAndShapeFromMod("yourmod", picture);        // Textures/Items/
            item.name = ModHelper.GetLocalized("yourmod", picture + "_name");
            item.shortDescription = ModHelper.GetLocalized("yourmod", picture + "_desc");
            item.SetValue(value);
            return item;
        }
        // 指南的零件物品到这里 | The guide's part items end here

        // 指南的小件从这里开始 | The guide's small parts start here
        static void RegisterSmallParts(Action<string, string, Row> part)
        {
            part("yourmod", "yourmod.spare_cap", new Row
            {
                { "size", new Row { { "w", 1 }, { "h", 1 } } },
                { "gives", new Row { { "most", 1 } } },                   // 最多攒的行动点 +1 | holds 1 more AP
                { "lines", new Func<Row, object>(x => new[] { new object[] { "yourmod:spare_cap_line", 1 } }) },
            });
            part("yourmod", "yourmod.scrap_plate", new Row
            {
                { "size", new Row { { "w", 2 }, { "h", 1 } } },
                { "armor", new Row { { "prot", 10 }, { "dur", 80 } } },   // 防护 10，耐久 80 | protection 10, durability 80
            });
        }
        // 指南的小件到这里 | The guide's small parts end here

        // 指南的武器零件从这里开始 | The guide's weapon part starts here
        static void RegisterWeaponPart(Action<string, string, Row> part)
        {
            part("yourmod", "yourmod.buzzer", new Row
            {
                { "size", new Row { { "w", 2 }, { "h", 1 } } },
                { "ap", 2 },
                // 这串数里只有伤害；挨着一件增效件多 5 | one number, the damage; 5 more per adjacent booster
                { "data", new Func<Row, object>(x => new[] { 10 + 5 * (int)x["boosts"] }) },
                { "line", new Func<Row, object>(x => new object[] { "yourmod:buzz_line", ((int[])x["data"])[1] }) },
                { "button", new Row
                    {
                        { "name", "yourmod:buzz" },
                        { "desc", new Func<Row, object>(at => new object[] { "yourmod:buzz_desc", Damage(at) }) },
                        { "pick", "unit" },
                        { "range", 4 },
                    }
                },
                { "act", new Func<Row, object>(Buzz) },
            });
        }

        // data 的第 0 个是几点电，后面才是你交回的 | data[0] is the AP cost, yours follow
        static int Damage(Row at) { return ((int[])((Row)at["part"])["data"])[1]; }

        static object Buzz(Row ctx)
        {
            var strike = (Func<Row, Row>)ctx["strike"];
            Row hit = strike(new Row { { "target", ctx["target"] }, { "damage", Damage(ctx) }, { "hit", 80 } });
            return (bool)hit["ok"];                                   // 交回 false 就退点 | false refunds the AP
        }
        // 指南的武器零件到这里 | The guide's weapon part ends here

        // 指南的升级登记从这里开始 | The guide's upgrade registration starts here
        public static void Register(Func<string, object> lookup)
        {
            var tree = lookup("register_upgrade_tree") as Action<string, string, Row>;
            var upgrade = lookup("register_upgrade") as Action<string, string, string, Row>;
            var piece = lookup("register_board_piece") as Action<string, string, Row>;
            var part = lookup("register_turret_part") as Action<string, string, Row>;
            // 没装长夜，或者接口版本低于 12 | The Long Night is missing, or its interface version is below 12
            if (tree == null || upgrade == null || piece == null || part == null) return;
            RegisterDrill(tree, upgrade);
            RegisterTurretUpgrade(upgrade);
            RegisterBoard(piece);
            RegisterSmallParts(part);
            RegisterWeaponPart(part);
        }
        // 指南的升级登记到这里 | The guide's upgrade registration ends here
    }
}
