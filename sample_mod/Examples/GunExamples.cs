using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》“枪和弹药”一页的例子。没有登记，只供抄。
    /// The examples from the guide's Guns and Ammo page. Not registered; here to copy from.
    /// </summary>
    internal static class GunExamples
    {
        // ---------------------------------------------------------------- 标签 | Tags

        // [gun_ammo_item]
        private static GameItem RifleAmmo()
        {
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.rifle_ammo");
            item.SetSpriteAndShape("Items/items_sec", "heavy_pistol_ammo");              // 换成你自己的图 | Use your own sprite here
            item.name = ModHelper.GetLocalized("yourmod", "rifle_ammo_name");
            item.SetValue(30);
            item.SetGameItemType("AMMUNITION");
            item.ModifyTag("GUN_CALIBER_TAG", t => t.Enable().SetInt(762));              // 和枪的口径一样 | Same caliber as the gun
            item.ModifyTag("AMMO_TYPE_TAG", t => t.Enable().SetString("NORMAL_AMMO"));   // 普通弹 | Standard ammo
            return item;
        }
        // [/gun_ammo_item]

        private static void Tags(GameItem item, GameItem ammo, GameItem magazine, GameItem part)
        {
            // [gun_class_rifle]
            item.ModifyTag("nightrun.gun_class", t => t.Enable().SetString("rifle"));    // 步枪 | Rifle
            // [/gun_class_rifle]

            // [gun_class_one_hand]
            item.ModifyTag("nightrun.gun_class", t => t.Enable().SetString("smg"));      // 冲锋枪 | SMG
            item.ModifyTag("nightrun.gun_one_hand", t => t.Enable());                    // 一只手拿 | Held in one hand
            // [/gun_class_one_hand]

            // [gun_caliber_as]
            ammo.ModifyTag("nightrun.caliber_as", t => t.Enable().SetInt(762));          // 各项数照 762 | Use the numbers of 762
            // [/gun_caliber_as]

            // [gun_caliber_numbers]
            ammo.ModifyTag("nightrun.caliber_damage", t => t.Enable().SetFloat(4.6f));   // 每发 46：以 10 为单位 | 46 per round: the unit is 10
            ammo.ModifyTag("nightrun.caliber_noise", t => t.Enable().SetInt(3));         // 枪声 3 | Noise 3
            ammo.ModifyTag("nightrun.caliber_range", t => t.Enable().SetInt(7));         // 合适距离 7 格 | Optimal range 7 tiles
            ammo.ModifyTag("nightrun.caliber_falloff", t => t.Enable().SetInt(4));       // 再远时命中掉得多快 | How fast hit chance drops past that
            ammo.ModifyTag("nightrun.caliber_recoil", t => t.Enable().SetInt(30));       // 每发加 30 点后坐力 | 30 recoil per round
            // [/gun_caliber_numbers]

            // [gun_rounds_per_item]
            ammo.ModifyTag("nightrun.rounds_per_item", t => t.Enable().SetInt(25));      // 一件是 25 发 | One item is 25 rounds
            // [/gun_rounds_per_item]

            // [gun_mag_capacity]
            magazine.ModifyTag("nightrun.mag_capacity", t => t.Enable().SetInt(30));     // 装 30 发 | Holds 30 rounds
            // [/gun_mag_capacity]

            // [gun_part_fx]
            part.ModifyTag("nightrun.part_fx", t => t.Enable().SetString("keep_aim,step_on_kill"));   // 两条都有 | Both effects
            // [/gun_part_fx]
        }

        // ---------------------------------------------------------------- 登记 | Registering

        private static void Register()
        {
            // [gun_damage]
            var gun = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_gun");
            if (gun == null) return;             // 没装长夜，或者版本低于 0.3.7 | No Long Night, or older than 0.3.7
            gun("yourmod.rifle", new Row
            {
                { "source", "yourmod" },         // 你的模组 ID | Your mod ID
                { "damage_pct", 150 },           // 每发伤害乘 150% | 150% damage per round
            });
            // [/gun_damage]

            // [gun_costs]
            gun("yourmod.rifle", new Row
            {
                { "source", "yourmod" },
                { "damage_pct", 150 },
                { "shot_ap", 3 },                // 连发一次 3 点行动点 | 3 AP per burst
                { "single_ap", 2 },              // 单发一次 2 点 | 2 AP per single shot
                { "reload_ap", 1 },              // 换弹固定 1 点 | Reloading always costs 1 AP
                { "magazine", 20 },              // 没装弹匣时装 20 发 | 20 rounds with no magazine fitted
            });
            // [/gun_costs]

            // [gun_modes]
            gun("yourmod.rifle", new Row
            {
                { "source", "yourmod" },
                { "modes", new[] { "Single", "yourmod.two_shots", "Burst" } },
            });
            // [/gun_modes]

            // [gun_pierce]
            gun("yourmod.lance", new Row
            {
                { "source", "yourmod" },
                { "pierce", new Row
                    {
                        { "people", 3 },             // 最多穿到身后 3 个人，0 是不限 | Up to 3 people behind, 0 is no limit
                        { "cells", 2 },              // 每个人和前一个相隔不超过 2 格 | Each within 2 tiles of the last
                        { "hit_loss", 10 },          // 每多一个人命中减 10 | Hit chance -10 per person
                        { "damage_pct", 70 },        // 每多一个人伤害乘 70% | Damage x70% per person
                    } },
            });
            // [/gun_pierce]

            // [gun_cell_register]
            gun("yourmod.cell_pistol", new Row
            {
                { "source", "yourmod" },
                { "gun_class", "pistol" },
                { "cells", true },               // 弹匣是能量电池 | The magazine is an energy cell
                { "cell_per_shot", 5 },          // 每发耗 5 格电 | 5 energy per shot
                { "damage_pct", 150 },
            });
            // [/gun_cell_register]

            // [gun_enemy]
            gun("yourmod.old_rifle", new Row
            {
                { "source", "yourmod" },
                { "gun_class", "rifle" },                              // 敌人手里不看标签，类别写在这里 | Tags are not read in enemy hands, so set the class here
                { "damage_pct", 90 },
                { "enemy_pool", "all" },                               // 哪些敌人拿得到 | Which enemies can carry it
                { "pool_base", new Row                                 // 敌人拿的那把枪的基础属性 | Base stats of the copy enemies carry
                    {
                        { "caliber", 762 },
                        { "stats", new[] { 30, 45, 35, 42, 50, 40 } }, // 火力、精准度、后坐力控制、可靠性、人机工效、风格 | Firepower, accuracy, recoil control, reliability, ergonomics, style
                        { "slots", new[] { "Rail" } },                 // 只会装导轨上的配件 | Rail attachments only
                    }
                },
            });
            // [/gun_enemy]

            // [gun_enemy_none]
            gun("yourmod.rifle", new Row { { "source", "yourmod" }, { "enemy_pool", "none" } });
            // [/gun_enemy_none]
        }

        // ---------------------------------------------------------------- 换手里的图 | The picture in hand

        private static void RegisterLook(Action<string, Row> gun)
        {
            // [gun_look]
            gun("yourmod.rifle", new Row
            {
                { "source", "yourmod" },
                { "look", (Func<Row, string>)Look },
            });
            // [/gun_look]
        }

        // [gun_look_function]
        private static string Look(Row x)
        {
            var states = (Row)x["states"];
            if (states.ContainsKey("overload")) return "rifle_overload";       // 枪上挂着你的 overload 状态 | Your overload state is on the gun
            if ((int)x["loaded"] == 0) return "rifle_empty";                   // 打空了 | Empty
            if ((string)x["mode"] == "yourmod.tap") return "rifle_tap";        // 切到自己那一档射击模式 | Switched to your own fire mode
            return null;                                                       // 画物品自己的图 | The item's own picture
        }
        // [/gun_look_function]

        private static void Config()
        {
            // [gun_with_config]
            var withConfig = ModHelper.Lookup<Action<string, Action<Func<string, object>, Action<string, Row>>>>("nightrun", "register_with_config");
            if (withConfig == null) return;
            withConfig("yourmod", (read, add) =>
            {
                int pct = (int)read("GunLowTierDamagePct");                                      // 读长夜现在的数：90 | Read The Long Night's current number: 90
                add("yourmod.zipgun", new Row { { "source", "yourmod" }, { "damage_pct", pct } });    // 照这个数登记 | Register with that number
            });
            // [/gun_with_config]
        }

        // ---------------------------------------------------------------- 吃能量电池的枪 | A gun that runs on energy cells

        // [gun_cell_item]
        private static bool IsCell(GameItem it) => it.IsTag("power_source_item") && it.GetTagReadonly("power_source_item_max_energy").GetInt() > 0;

        private static GameItem CellPistol()
        {
            var w = GunModHelper.CreateGunModWindow(true, true, 5);
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.cell_pistol");
            item.SetContentWindow(w.Item1);
            item.SetSpriteAndShape("Items/items_misc", "manual1");                       // 换成你自己的图 | Use your own sprite here
            item.name = ModHelper.GetLocalized("yourmod", "cell_pistol_name");
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("FIREARM");
            AudioHelper.InitPistol(item);
            // 火力、风格、可靠性、后坐力控制、人机工效、精准度、口径 | firepower, style, reliability, recoil control, ergonomics, accuracy, caliber
            GunHelper.InitGun(item, 40, 50, 80, 50, 70, 60, 7301);
            w.Item4.mayInventoryAddItemFunc = (it, inv) => IsCell(it) && GeneralHelper.IsItemOwned(it);    // 弹匣槽只收能量电池 | The magazine slot takes energy cells only
            GunModHelper.EnableStockSlot(w.Item2);
            GunModHelper.EnableRailSlot(w.Item3);
            GunModHelper.EnableUnderbarrelSlot(w.Item5);
            GunModHelper.EnableBarrelSlot(w.Item6);
            GunModHelper.EnableSpecialSlot(w.Item7);
            GunModHelper.EnableSpecialSlot(w.Item8);
            GunModHelper.EnableSpecialSlot(w.Item9);
            item.SetValue(300);
            GunHelper.SetEquipmentCondition(item, ItemFeatureList.EquipmentCondition.Good);
            return item;
        }
        // [/gun_cell_item]
    }
}
