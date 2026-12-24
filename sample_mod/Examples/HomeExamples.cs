using System;
using UnityEngine;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》首页和“日志里的报错”的几段。没有登记，只供抄。
    /// The examples on the guide's home page and on Log Messages. Not registered; here to copy from.
    /// </summary>
    internal static class HomeExamples
    {
        internal static void Tag(GameItem item)
        {
            // [home_tag]
            item.ModifyTag("nightrun.gun_class", t => t.Enable().SetString("rifle"));
            // [/home_tag]
        }

        internal static void Register()
        {
            // [home_register]
            var gun = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_gun");
            if (gun != null) gun("yourmod.rifle", new Row { { "source", "yourmod" }, { "damage_pct", 150 } });
            // [/home_register]
        }

        internal static void CheckLookup()
        {
            // [check_lookup]
            var gun = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_gun");
            Debug.Log("[yourmod] register_gun: " + (gun != null));    // 写进 Player.log | goes to Player.log
            // [/check_lookup]
        }
    }
}
