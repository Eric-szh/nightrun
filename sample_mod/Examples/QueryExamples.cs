using System;
using System.Collections.Generic;
using UnityEngine;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》“查询和消息”一页的例子。没有登记，只供抄。
    /// The examples from the guide's Queries and Messages page. Not registered; here to copy from.
    /// </summary>
    internal static class QueryExamples
    {
        // [query_first]
        private static void PrintGun(GameItem gun)
        {
            var stats = ModHelper.Lookup<Func<GameItem, Row>>("nightrun", "gun_stats");
            if (stats == null) return;                           // 没有长夜 | The Long Night is not there
            Row s = stats(gun);
            if (s == null) return;                               // 这件不是枪 | This item is not a gun
            Debug.Log("[yourmod] damage " + s["damage"] + ", shots " + s["shots"]);
        }
        // [/query_first]

        // [query_version]
        private static bool NightRunReady()
        {
            var version = ModHelper.Lookup<Func<int>>("nightrun", "api_version");
            return version != null && version() >= 3;            // 没有长夜，或者低于 3，都是假 | False without The Long Night, or below 3
        }
        // [/query_version]

        // [query_version_use]
        private static void Register(ModItemDirectory dir)
        {
            // 你自己的物品照常加，不受影响 | Add your own items as usual; this does not affect them
            if (!NightRunReady()) return;                        // 低于 3 就跳过长夜的部分 | Below 3, skip the Night Run part
            // 在这里登记枪、射击模式、地点 | Register guns, fire modes and sites here
        }
        // [/query_version_use]

        // [query_in_run]
        private static bool OnNightRun()
        {
            var inRun = ModHelper.Lookup<Func<bool>>("nightrun", "in_run");
            return inRun != null && inRun();
        }
        // [/query_in_run]

        // [query_in_battle]
        private static bool InRoom()
        {
            var inBattle = ModHelper.Lookup<Func<bool>>("nightrun", "in_battle");
            return inBattle != null && inBattle();
        }
        // [/query_in_battle]

        // [query_is_gun]
        private static bool UsableGun(GameItem item)
        {
            var isGun = ModHelper.Lookup<Func<GameItem, bool>>("nightrun", "is_gun");
            return isGun != null && isGun(item);
        }
        // [/query_is_gun]

        // [query_gun_stats]
        private static int FullBurstDamage(GameItem gun)
        {
            var stats = ModHelper.Lookup<Func<GameItem, Row>>("nightrun", "gun_stats");
            Row s = stats != null ? stats(gun) : null;
            if (s == null) return 0;
            int pellets = Math.Max(1, (int)s["pellets"]);        // 不是霰弹枪时 pellets 是 0 | pellets is 0 unless it is a shotgun
            return (int)s["damage"] * (int)s["shots"] * pellets;
        }
        // [/query_gun_stats]

        // [query_tooltip]
        private static string NightRunText(GameItem item)
        {
            var tooltip = ModHelper.Lookup<Func<GameItem, string>>("nightrun", "item_tooltip");
            return tooltip != null ? tooltip(item) : "";
        }
        // [/query_tooltip]

        // [query_kills]
        private static int Kills(GameItem weapon)
        {
            var kills = ModHelper.Lookup<Func<GameItem, int>>("nightrun", "weapon_kills");
            return kills != null ? kills(weapon) : 0;
        }
        // [/query_kills]

        // [query_gun_changed]
        private static void AfterRefit(GameItem gun)
        {
            var changed = ModHelper.Lookup<Action<GameItem>>("nightrun", "gun_changed");
            if (changed != null) changed(gun);
        }
        // [/query_gun_changed]

        // [query_config]
        private static int AttackCost()
        {
            var read = ModHelper.Lookup<Func<string, object>>("nightrun", "read_config");
            object v = read != null ? read("CostAttack") : null;
            return v is int ? (int)v : 2;                        // 读不到就用自己的缺省值 | Falls back to your own default
        }
        // [/query_config]

        // [query_fields]
        private static void PrintGunFields()
        {
            var fields = ModHelper.Lookup<Func<Dictionary<string, string>>>("nightrun", "gun_fields");
            if (fields == null) return;
            foreach (KeyValuePair<string, string> f in fields()) Debug.Log(f.Key + ": " + f.Value);
        }
        // [/query_fields]

        // [message_arrived]
        private static void ListenArrived()
        {
            ModHelper.OnMessage("yourmod", "nightrun:arrived", (sender, payload) =>
            {
                Debug.Log("[yourmod] the Night Run begins");
            });
        }
        // [/message_arrived]

        // [message_left]
        private static void ListenLeft()
        {
            ModHelper.OnMessage("yourmod", "nightrun:left", (sender, payload) =>
            {
                var p = (Row)payload;
                if (p.ContainsKey("stale")) return;              // 读档或回主菜单，这一趟不算 | A save was loaded or the player quit to the menu; this trip does not count
                if (!(bool)p["departed"]) return;                // 看了目标板就回来了，没出发 | Came back from the objective board without setting out
                Debug.Log("[yourmod] back from " + p["location"]);
            });
        }
        // [/message_left]

        // [message_destroyed]
        private static void ListenDestroyed()
        {
            ModHelper.OnMessage("yourmod", "nightrun:item_destroyed", (sender, payload) =>
            {
                var p = (Row)payload;
                Debug.Log("[yourmod] destroyed " + p["id"] + ", value " + (long)p["value"] + ", count " + (int)p["count"]);
            });
        }
        // [/message_destroyed]

        // [message_boss_prize]
        private static void ListenBossPrize()
        {
            ModHelper.OnMessage("yourmod", "nightrun:boss_prize", (sender, payload) =>
            {
                var p = (Row)payload;
                Debug.Log("[yourmod] prize " + p["item"] + " at " + p["location"] + ", gate " + (int)p["gate"]);
            });
        }
        // [/message_boss_prize]

        // [query_preview_gun_stats]
        private static int DamageWith(GameItem gun, string muzzleId)
        {
            var preview = ModHelper.Lookup<Func<object, Row, Row>>("nightrun", "preview_gun_stats");
            Row s = preview != null ? preview(gun, new Row { { "barrel", muzzleId } }) : null;
            if (s == null || s.ContainsKey("refused")) return -1;
            return (int)s["damage"];
        }
        // [/query_preview_gun_stats]

        // [query_can_fit_attachment]
        private static bool Fits(GameItem gun, string partId)
        {
            var canFit = ModHelper.Lookup<Func<object, Row, string, object, Row>>("nightrun", "can_fit_attachment");
            Row r = canFit != null ? canFit(gun, null, null, partId) : null;
            return r != null && (bool)r["fits"];
        }
        // [/query_can_fit_attachment]

        // [query_attachment_definition]
        private static string SlotTypeOf(string partId)
        {
            var define = ModHelper.Lookup<Func<string, Row>>("nightrun", "attachment_definition");
            Row d = define != null ? define(partId) : null;
            return d != null ? (string)d["type"] : null;
        }
        // [/query_attachment_definition]

        // [query_rules_revision]
        private static bool Outdated(string savedGunRevision)
        {
            var revision = ModHelper.Lookup<Func<string, string>>("nightrun", "rules_revision");
            return revision != null && revision("gun") != savedGunRevision;
        }
        // [/query_rules_revision]

        // [message_rules_changed]
        private static void ListenRules()
        {
            ModHelper.OnMessage("yourmod", "nightrun:rules_changed", (sender, payload) =>
            {
                var kinds = (string[])((Row)payload)["kinds"];
                Debug.Log("[yourmod] recalculate " + string.Join(",", kinds));
            });
        }
        // [/message_rules_changed]

        // ---------------------------------------------------------------- 倒下不丢 | Kept when going down

        // [keep_pouch]
        private static void KeepPouch()
        {
            var keep = ModHelper.Lookup<Action<string, string, Func<GameItem, bool>>>("nightrun", "register_keepsake");
            if (keep == null) return;                            // 没有长夜，或者低于 6 | No Long Night, or below version 6
            keep("yourmod", "pouch", item => item.identifier == "yourmod.pouch");
        }
        // [/keep_pouch]

        // [keep_layer]
        private static GameInventory _layer;                    // 你加在背包上的那块格子。读档、换背包后要换成新的那块 | The extra grid you added to the backpack. Set it again after a load or a new backpack

        private static void KeepLayer()
        {
            var keep = ModHelper.Lookup<Action<string, string, Func<GameItem, bool>>>("nightrun", "register_keepsake");
            if (keep == null) return;
            keep("yourmod", "layer", item => _layer != null && item.parentInventory == _layer);
        }
        // [/keep_layer]

        // ---------------------------------------------------------------- 加在护甲上的格子 | Grids added to armor

        // [gear_item]
        private static GameItem WornArmor()
        {
            var worn = ModHelper.Lookup<Func<string, GameItem>>("nightrun", "gear_item");
            if (worn == null) return null;
            return worn("nightrun_armor") ?? worn("nightrun_armor2");
        }
        // [/gear_item]

        // [carried_grid]
        // 穿着的护甲上你加的那块格子。每次现找，不要存起来 | Your grid on the armor worn now. Look it up every time, do not store it
        private static GameInventory[] PouchGrids()
        {
            var worn = ModHelper.Lookup<Func<string, GameItem>>("nightrun", "gear_item");
            var grids = new List<GameInventory>();
            if (worn == null) return grids.ToArray();            // 没有长夜，或者低于 19 | No Long Night, or below version 19
            foreach (string slot in new[] { "nightrun_armor", "nightrun_armor2" })
            {
                GameItem armor = worn(slot);
                if (armor == null) continue;                     // 这一格没穿东西 | Nothing worn in this slot
                GameInventory pouch = FindPouch(armor);
                if (pouch != null) grids.Add(pouch);
            }
            return grids.ToArray();
        }

        // 换成你自己认格子的办法。这里认护甲上 4 列 1 行的那块 | Replace with your own way to tell your grid. This one looks for a 4 by 1 grid on the armor
        private static GameInventory FindPouch(GameItem armor)
        {
            foreach (GameGridInventory grid in GraphUtils.FindAllChildrenType<GameGridInventory>(armor))
                if (grid.GetParentItem() == armor && grid.inventoryShape.width == 4 && grid.inventoryShape.height == 1) return grid;
            return null;
        }

        private static void CarryPouch()
        {
            var carry = ModHelper.Lookup<Action<string, string, Func<GameInventory[]>>>("nightrun", "register_carried_grid");
            if (carry == null) return;
            carry("yourmod", "pouch", PouchGrids);
        }
        // [/carried_grid]

        // [carried_grid_keep]
        private static void KeepArmorPouch()
        {
            var keep = ModHelper.Lookup<Action<string, string, Func<GameItem, bool>>>("nightrun", "register_keepsake");
            if (keep == null) return;
            keep("yourmod", "armor_pouch", item => item.parentInventory != null && Array.IndexOf(PouchGrids(), item.parentInventory) >= 0);
        }
        // [/carried_grid_keep]

        // [grid_filter]
        private static void FilterPouch(GameInventory pouch)
        {
            // 只答收不收，不弹提示 | Only answer yes or no. Show no message here
            pouch.mayInventoryAddItemFunc = (item, grid) => GeneralHelper.IsItemOwned(item) && item.IsGameItemType("AMMO");
        }
        // [/grid_filter]

        // [message_gear_changed]
        private static void ListenGear()
        {
            ModHelper.OnMessage("yourmod", "nightrun:gear_changed", (sender, payload) =>
            {
                var p = (Row)payload;
                var item = (GameItem)p["item"];                  // 空了是 null | null when the slot is empty
                if (item != null) Debug.Log("[yourmod] " + p["slot"] + " now holds " + item.identifier);
            });
        }
        // [/message_gear_changed]

        // [query_preview_melee_stats]
        private static int DamageWithIngot(GameItem blade)
        {
            var preview = ModHelper.Lookup<Func<object, string[], Row>>("nightrun", "preview_melee_stats");
            Row s = preview != null ? preview(blade, new[] { "metal_ingot" }) : null;
            if (s == null || s.ContainsKey("refused")) return -1;
            return (int)s["damage"];
        }
        // [/query_preview_melee_stats]

        // [query_preview_gear]
        private static string WeightWithout(string role)
        {
            var preview = ModHelper.Lookup<Func<Row, Row>>("nightrun", "preview_gear");
            Row r = preview != null ? preview(new Row { { role, null } }) : null;
            return r != null && r.ContainsKey("weight") ? (string)r["weight"] : null;
        }
        // [/query_preview_gear]

        // [query_item_access]
        private static bool MayTake(GameItem item)
        {
            var access = ModHelper.Lookup<Func<GameItem, string, string, Row>>("nightrun", "item_access");
            Row r = access != null ? access(item, "take", null) : null;
            return r == null || (bool)r["ok"];          // 长夜不在就照你自己的 | Without The Long Night, use your own rule
        }
        // [/query_item_access]
    }
}
