using System;
using System.Collections.Generic;
using NightRunBuiltIn;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 一把 7.62 步枪，带一档自己写的射击模式。敌人也会带着它，打赢了能缴获。
    /// A 7.62 rifle with a fire mode of its own. Enemies carry it too, so you can take one from them.
    /// </summary>
    internal static class SampleGun
    {
        private const string Rifle = "yourmod.rifle", Tap = "yourmod.tap";
        // 火力、精准度、后坐力控制、可靠性、人机工效、风格 | firepower, accuracy, recoil control, reliability, ergonomics, style
        private static readonly int[] Stats = { 90, 70, 60, 90, 50, 40 };

        public static void Register(ModItemDirectory dir)
        {
            dir.Add(Rifle, Create);

            // 先登模式，再把它的 id 写进枪的 modes | Register the mode, then list its id in the gun's modes
            var mode = ModHelper.Lookup<Action<string, string, Row, Action<Row>>>("nightrun", "register_fire_mode");
            var gun = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_gun");
            if (mode == null || gun == null) return;
            mode("yourmod", Tap, new Row
            {
                { "name_key", "yourmod.tap" }, { "label_key", "yourmod.tap" }, { "tip_key", "yourmod.tap_tip" }, { "icon", "tap" }, { "ap", 3 }, { "min_shots", 2 },
            }, DoubleTap);
            gun(Rifle, new Row
            {
                { "source", "yourmod" },
                { "gun_class", "rifle" },
                { "one_hand", false },
                { "damage_pct", 110 },
                { "modes", new[] { "Single", Tap } },     // 连发总有，不用写 | Burst is always there
                { "pool_base", new Row                    // 敌人拿的那把 | The one enemies carry
                    {
                        { "caliber", 762 },
                        { "stats", Stats },
                        { "slots", new[] { "Rail", "Magazine" } },
                    }
                },
            });
        }

        /// <summary>
        /// 先打两发：第一发打倒了人，第二发换给离你最近的人；两发都没打倒，有三成几率再补一枪。
        /// Two shots. If the first downs the target, the second goes to the nearest enemy; if neither does, 30% for one more.
        /// </summary>
        private static void DoubleTap(Row raw)
        {
            var x = new FireContext(raw);
            if (x.Pull(2) == 0) return;
            bool down = x.Read(x.Shoot(x.Aim)).Down;
            int next = down ? Nearest(x) : -1;
            if (!down) down = x.Read(x.Shoot(x.Aim)).Down;
            else if (next >= 0) x.Shoot(next);
            if (!down && x.Roll(300) && x.Pull(1) > 0) x.Shoot(x.Aim);
        }

        private static int Nearest(FireContext x)
        {
            int best = -1, near = 9999;
            foreach (Row u in x.Look())
            {
                if ((bool)u["ours"] || (bool)u["down"]) continue;
                object hostile;
                if (u.TryGetValue("hostile", out hostile) && !(bool)hostile) continue;   // 没翻脸的不打，打中立者要扣声望 | leave the calm ones alone; shooting a neutral costs standing
                int dx = (int)u["x"] - (int)x.Shooter["x"], dy = (int)u["y"] - (int)x.Shooter["y"], d = dx * dx + dy * dy;
                if (d < near) { near = d; best = (int)u["id"]; }
            }
            return best;
        }

        /// <summary>照原版的办法造一把枪，长夜没启用时它就是一把普通的枪 | An ordinary vanilla gun; it works without The Long Night</summary>
        private static GameItem Create()
        {
            // 改枪窗口：能拖、居中、最少 5 格宽。Item1 窗口，Item2 枪托，Item3 导轨，Item4 弹匣，Item5 下挂，Item6 枪管，Item7 到 Item9 特殊
            // The modding window: draggable, centered, at least 5 wide. Item1 window, Item2 stock, Item3 rail, Item4 magazine, Item5 underbarrel, Item6 barrel, Item7 to Item9 special
            var window = GunModHelper.CreateGunModWindow(true, true, 5);
            GameItem item = ItemDirectory.CreateEmptyItem(Rifle);
            item.SetContentWindow(window.Item1);
            item.SetSpriteAndShape("Items/items_misc", "manual1");     // 换成你自己的图 | Use your own sprite here
            item.name = ModHelper.GetLocalized("yourmod", "rifle_name");
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("FIREARM");
            AudioHelper.InitGun(item);
            // 火力、风格、可靠性、后坐力控制、人机工效、精准度、口径、可修复性、能不能改装 | firepower, style, reliability, recoil, ergonomics, accuracy, caliber, repairability, moddable
            GunHelper.InitGun(item, Stats[0], Stats[5], Stats[3], Stats[2], Stats[4], Stats[1], 762, 100, true);
            GunModHelper.EnableRailSlot(window.Item3);
            GunModHelper.EnableMagazineSlot(window.Item4, "pistol_reload");     // 换弹匣的声音 | The reload sound
            item.SetValue(300);
            GunHelper.SetEquipmentCondition(item, ItemFeatureList.EquipmentCondition.Good);
            return item;
        }
    }
}
