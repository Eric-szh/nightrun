using System;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 一条今晚情况、一条挑战、一条精锐词条、一件辅助格物品。和《附属模组指南》“地点”“敌人”“加成、状态和时机”三页的例子是同一份。
    /// One tonight event, one challenge, one elite affix and one utility slot item. Same code as the examples on the guide's Sites, Enemies and Modifiers pages.
    /// </summary>
    public static class GuideNight
    {
        public static void Register(Func<string, object> lookup)
        {
            if (lookup("register_tonight") == null) return;   // 接口版本 18 起 | interface version 18 and later
            Leak(lookup);
            Tired(lookup);
            ThickSkin(lookup);
            Rangefinder(lookup);
        }

        // 指南的今晚情况从这里开始 | The guide's tonight event starts here
        private static void Leak(Func<string, object> lookup)
        {
            var state = (Action<string, string, Row>)lookup("register_state");
            var line = (Action<string, string, string, Row, object>)lookup("register_stat_line");
            var tonight = (Action<string, string, Row>)lookup("register_tonight");
            state("yourmod", "leak", new Row { { "on", "room" }, { "ends", "room" } });
            // 蒸汽挡视线，两边开枪都少 10 点命中 | Steam blocks the view: 10 less hit chance for everyone's guns
            line("yourmod", "leak_hit", "hit", new Row { { "side", "all" }, { "ways", new[] { "gun" } }, { "state", "leak" }, { "row", "leak" } }, -10);
            tonight("yourmod", "leak", new Row
            {
                { "name", "leak" },
                { "desc", "leak_desc" },
                { "desc_nums", 10 },                                              // 填进说明的 {0} | Fills {0} in the description
                { "sites", new[] { "nightrun.rat_storage", "yourmod.depot" } },   // 鼠患和自己的地点 | The rat site and your own
                { "more", 1 },                                                    // 整个地点多 1 个人 | One more person on the whole site
                { "state", "leak" },                                              // 每间房都挂上它 | Put on every room
            });
        }
        // 指南的今晚情况到这里 | The guide's tonight event ends here

        // 指南的挑战从这里开始 | The guide's challenge starts here
        private static void Tired(Func<string, object> lookup)
        {
            var state = (Action<string, string, Row>)lookup("register_state");
            var line = (Action<string, string, string, Row, object>)lookup("register_stat_line");
            var challenge = (Action<string, string, Row>)lookup("register_challenge");
            state("yourmod", "tired", new Row { { "on", "room" }, { "ends", "room" } });
            line("yourmod", "tired_walk", "cells", new Row { { "side", "you" }, { "ways", new[] { "my_walk" } }, { "state", "tired" } }, -1);
            challenge("yourmod", "tired", new Row
            {
                { "name", "tired" },
                { "desc", "tired_desc" },
                { "desc_nums", new[] { 1, 10 } },
                { "points", 2 },
                { "hp_pct", 10 },        // 敌人的生命多 10% | Enemies have 10% more health
                { "state", "tired" },    // 勾了它的那一趟，每间房都挂 | Put on every room of a trip with this checked
            });
        }
        // 指南的挑战到这里 | The guide's challenge ends here

        // 指南的词条从这里开始 | The guide's affix starts here
        private static void ThickSkin(Func<string, object> lookup)
        {
            var state = (Action<string, string, Row>)lookup("register_state");
            var line = (Action<string, string, string, Row, object>)lookup("register_stat_line");
            var affix = (Action<string, string, Row>)lookup("register_elite_affix");
            state("yourmod", "thick_skin", new Row { { "ends", "room" } });
            line("yourmod", "thick_skin", "taken", new Row { { "side", "foe" }, { "state", "thick_skin" } }, -4);   // 每下少掉 4 点 | Loses 4 less per hit
            affix("yourmod", "thick_skin", new Row
            {
                { "name", "thick_skin" },
                { "desc", "thick_skin_desc" },
                { "desc_nums", 4 },
                { "gives", "last_stand" },      // 再加一样现成的 | Plus a built-in effect
                { "grudge", true },             // “旧仇”的仇家也抽得到 | The Old Grudge enemy can draw it too
                { "state", "thick_skin" },      // 挂在他身上 | Put on him
            });
        }
        // 指南的词条到这里 | The guide's affix ends here

        // 指南的辅助格物品从这里开始 | The guide's slot item starts here
        private static void Rangefinder(Func<string, object> lookup)
        {
            var state = (Action<string, string, Row>)lookup("register_state");
            var line = (Action<string, string, string, Row, object>)lookup("register_stat_line");
            var slot = (Action<string, string, Row>)lookup("register_slot_item");
            state("yourmod", "ranging", new Row { { "ends", "trip" } });
            line("yourmod", "ranging_hit", "hit", new Row { { "side", "you" }, { "ways", new[] { "gun" } }, { "state", "ranging" }, { "row", "rangefinder_name" } }, 5);
            slot("yourmod", "yourmod.rangefinder", new Row
            {
                { "desc", "rangefinder_slot" },
                { "desc_nums", new object[] { "config:BipodRangeBonus", 5 } },   // 长夜的数写 "config:名字" | The Long Night's own numbers are "config:name"
                { "gives", "long_range" },      // 枪的最合适距离更远 | Better distance for guns
                { "state", "ranging" },         // 放着就有，拿出来就没 | There while it is in the slot
            });
        }
        // 指南的辅助格物品到这里 | The guide's slot item ends here
    }
}
