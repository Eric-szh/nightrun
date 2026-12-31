using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnPonders
    {
        private const string Text = "nightrun.ponder.", Smg = "smg", Special = "nightrun.plate_special", Heavy = "nightrun.plate_heavy";
        private const string Pistol = "heavy_handmade_pistol", Shotgun = "shotgun", Rifle = "nightrun.gun_meridian_rifle", Sniper = "nightrun.gun_meridian_sniper", Mg = "nightrun.gun_meridian_mg";
        private const string Cleaver = "kitchen_cleaver", Pipe = "pipe_weapon", HeavyPlate = "nightrun.plate_heavy";

        internal static void Register(string source, Func<string, object> lookup)
        {
            var add = (Action<string, string, Row>)lookup("register_ponder");


            add(source, "armor", R("title", Text + "armor", "group", new[] { "armor", "shooting" }, "order", 1, "icon", "nightrun.plate_standard", "on", new[] { "kind:armor" },
                "you", R("gun", Smg, "mode", "Single"),
                "foes", R("foe", R("at", At(4, 1), "armor", Special)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("armor.1", "foe"),
                    R("glow", "foe.guard"), Say("armor.2", "foe.guard"),
                    R("glow", "foe.eff"), Say("armor.3", "foe.eff"),
                    Say("armor.4", "you.ammo"),
                    R("do", "shoot", "to", "foe", "want", "1", "as", "s1", "slow", 2),
                    Say("armor.5", "foe.armor"),
                    Say("armor.6", "foe.armor"),
                    R("glow", "foe.hp"), Say("armor.7", "foe.hp"),
                }));
            add(source, "durability", R("title", Text + "durability", "group", new[] { "armor", "shooting" }, "order", 2, "icon", "nightrun.plate_heavy", "on", new[] { "kind:armor" },
                "you", R("gun", Smg, "mode", "Single", "spare", R("standard", 90)),
                "foes", R("foe", R("at", At(4, 1), "armor", Heavy)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("durability.1", "foe.guard"),
                    R("do", "shoot", "to", "foe", "want", "1", "as", "s1", "slow", 1),
                    Say("durability.2", "foe.armor"),
                    R("glow", "foe.dur"), Say("durability.3", "foe.dur"),
                    Say("durability.4", "foe.guard"),
                    R("do", "shoot", "to", "foe", "times", "hurt", "as", "s2"),
                    R("glow", "foe.guard"), Say("durability.5", "foe.guard"),
                    R("do", "shoot", "to", "foe", "times", "down", "as", "s3"),
                    Say("durability.6", "foe"),
                }));
            add(source, "piercing", R("title", Text + "piercing", "group", new[] { "armor", "shooting" }, "order", 3, "icon", "nr_icon_act_knock", "on", new[] { "ammo:piercing", "kind:armor" },
                "you", R("gun", Smg, "mode", "Single", "spare", R("standard", 90, "piercing", 90)),
                "foes", R("plain", R("at", At(4, 1), "armor", Heavy), "foe", R("at", At(4, 1), "armor", Heavy), "bare", R("at", At(4, 1))),
                "steps", new[]
                {

                    R("show", "plain", "off", true), R("do", "shoot", "to", "plain", "times", 1, "as", "n1", "off", true), R("do", "shoot", "to", "plain", "times", "down", "as", "n2", "off", true), R("hide", "plain", "off", true),
                    R("do", "end_turn", "off", true), R("do", "ammo", "rounds", "piercing", "off", true),
                    R("show", "foe"),
                    Say("piercing.1", "you.ammo"),
                    R("do", "shoot", "to", "foe", "want", "1", "as", "s1", "slow", 2),
                    Say("piercing.2", "foe.armor"),
                    Say("piercing.3", "foe.armor"),
                    R("glow", "foe.dur"), Say("piercing.4", "foe.dur"),
                    R("do", "shoot", "to", "foe", "times", "down", "as", "s2"),
                    Say("piercing.5", "foe"),
                    R("hide", "foe"), R("show", "bare"),
                    Say("piercing.6", "bare"),
                    R("do", "shoot", "to", "bare", "times", 1, "as", "s3", "slow", 1),
                    Say("piercing.7", "bare"),
                }));


            add(source, "reload", R("title", Text + "reload", "group", "shooting", "order", 1, "icon", "nr_icon_reload", "on", new[] { "button:reload", "button:ammo", "kind:gun" },
                "you", R("gun", Smg, "mode", "Single", "loaded", 0, "spare", R("standard", 40, "piercing", 20)),
                "foes", R("foe", R("at", At(4, 1), "hp", 500)),
                "steps", new[]
                {
                    R("focus", "hand"), Say("reload.1", "hand"),
                    R("glow", "hand.mag"), Say("reload.2", "hand.mag"),
                    R("click", "reload", "as", "r1"),
                    R("glow", "ap"), Say("reload.3", "ap"),
                    R("do", "shoot", "to", "foe", "times", 6, "as", "b1"),
                    R("do", "end_turn"),
                    R("click", "reload"),
                    R("glow", "hand.spare"), Say("reload.4", "hand.spare"),
                    R("click", "ammo", "rounds", "piercing", "slow", 1),
                    Say("reload.5", "menu:piercing"),
                    R("glow", "hand.ammo"), Say("reload.6", "hand.mag"),
                }));
            add(source, "modes", R("title", Text + "modes", "group", "shooting", "order", 2, "icon", "nr_icon_act_volley", "on", new[] { "button:mode", "gun_class:smg", "kind:gun" },
                "you", R("gun", Smg, "mode", "Single", "spare", R("standard", 30)),
                "foes", R("a", R("at", At(4, 1)), "b", R("at", At(3, 0)), "c", R("at", At(5, 1))),
                "steps", new[]
                {
                    R("focus", "hand.mode"),
                    R("show", "a"), R("show", "b"), R("show", "c"),
                    R("glow", "hand.mode"), Say("modes.1", "hand.mode"),
                    R("do", "shoot", "to", "a", "want", "1", "as", "s1"), Say("modes.2", "a"),
                    R("click", "mode", "mode", "Burst"),
                    R("glow", "ap"), Say("modes.3", "ap"),
                    R("do", "end_turn"),
                    R("do", "shoot", "to", "b", "want", "100100", "as", "s2"),
                    R("glow", "hand.recoil"), Say("modes.4", "hand.recoil"),
                    R("do", "end_turn"),
                    R("show", "b"),
                    R("click", "reload"),
                    R("click", "mode", "mode", "Sweep"),
                    R("do", "shoot", "to", "a", "want", "100110", "as", "s3"), Say("modes.5", "a"),
                    Say("modes.6", "hand.mode"),
                }));

            Fighting(add, source);
            Others(add, source);
            MorePonders.Register(add, source);
        }


        private static void Fighting(Action<string, string, Row> add, string source)
        {
            string[] open = { ".......", "P......", "......." };


            add(source, "flight", R("title", Text + "flight", "group", "shooting", "order", 3, "icon", "nr_icon_act_handshot", "on", new[] { "button:fire", "kind:ammo" },
                "map", open,
                "you", R("gun", Smg, "mode", "Single", "spare", R("standard", 60)),
                "foes", R("a", R("at", At(4, 1), "hp", 300), "far", R("at", At(5, 1), "hp", 300), "mid", R("at", At(3, 1), "hp", 300),
                    "gunman", R("at", At(4, 1), "hp", 300, "gun", Pistol), "friend", R("at", At(2, 1), "hp", 300), "back", R("at", At(4, 1), "hp", 300), "c", R("at", At(2, 1), "hp", 300), "d", R("at", At(4, 1), "hp", 300), "down", R("at", At(2, 1), "hp", 30)),
                "steps", new[]
                {
                    R("show", "a"),
                    Say("flight.33", "a"),
                    R("do", "shoot", "to", "a", "want", "0", "slow", 1),
                    R("hide", "a"), R("show", "far"),
                    Say("flight.34", "far"),
                    R("do", "end_turn"),
                    R("do", "shoot", "to", "far", "want", "0"),
                    R("show", "mid"), R("do", "end_turn"),
                    R("do", "shoot", "to", "far", "need", "stray:mid"),
                    Say("flight.35", "mid"),
                    R("hide", "mid"), R("hide", "far"), R("show", "gunman"), R("show", "friend"),
                    R("foe", "shoot", "by", "gunman", "want", "1"),
                    Say("flight.35a", "friend"),
                    R("hide", "gunman"), R("hide", "friend"), R("do", "end_turn"),
                    R("show", "c"), R("show", "back"),
                    R("do", "shoot", "to", "c", "need", "stray:back"),
                    Say("flight.36", "back"),
                    R("hide", "back"), R("hide", "c"), R("show", "d"), R("do", "end_turn"), R("put", "wall", "cell", At(6, 0)), R("put", "wall", "cell", At(6, 1)), R("put", "wall", "cell", At(6, 2)),
                    R("do", "shoot", "to", "d", "want", "0", "need", "end:6,1"),
                    Say("flight.37", At(6, 1)),
                    R("put", "floor", "cell", At(6, 0)), R("put", "floor", "cell", At(6, 1)), R("put", "floor", "cell", At(6, 2)), R("do", "end_turn"),
                    R("hide", "d"), R("show", "a"), R("show", "down"), R("do", "shoot", "to", "down", "times", "down", "off", true),
                    R("do", "end_turn", "off", true),
                    R("do", "shoot", "to", "a", "want", "1", "slow", 1),
                    Say("flight.38", "down"),
                }));
            add(source, "cover", R("title", Text + "cover", "group", "shooting", "order", 4, "icon", "nr_icon_guard", "on", new[] { "cell:box", "cell:wall" },
                "map", open,
                "you", R("gun", Smg, "mode", "Single", "spare", R("standard", 60)),
                "foes", R("foe", R("at", At(4, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"), R("tag", "foe", "as", "t1"),
                    Say("cover.39", "foe.tag"),
                    R("put", "box", "cell", At(3, 1)), R("tag", "foe", "as", "t2"),
                    Say("cover.40", "foe.tag"),
                    R("do", "shoot", "to", "foe", "want", "0", "need", "end:3,1"),
                    Say("cover.41", At(3, 1)),
                    R("put", "floor", "cell", At(3, 1)), R("put", "box", "cell", At(3, 0)), R("tag", "foe"),
                    Say("cover.42", "foe.tag"),
                    R("put", "floor", "cell", At(3, 0)), R("put", "box", "cell", At(3, 1)),
                    R("do", "end_turn"),
                    R("click", "aim"), R("tag", "foe", "as", "t3"),
                    Say("cover.43", "foe.tag"),
                    R("tag", ""), R("put", "floor", "cell", At(3, 1)), R("put", "wall", "cell", At(4, 0)),
                    Say("cover.44", "foe"),
                    R("put", "floor", "cell", At(4, 0)), R("put", "box", "cell", At(1, 1)),
                    R("do", "end_turn"),
                    R("do", "shoot", "to", "foe", "want", "1"),
                    Say("cover.45", At(1, 1)),
                }));
            add(source, "dodge", R("title", Text + "dodge", "group", "shooting", "order", 5,
                "icon", "nr_icon_act_sprint", "on", new[] { "gun_class:pistol", "gun_class:smg", "gun_class:shotgun", "gun_class:rifle", "gun_class:sniper", "gun_class:mg" },
                "map", open,
                "you", R("gun", Rifle, "mode", "Single", "spare", R("standard", 60)),
                "foes", R("far", R("at", At(5, 1), "hp", 500), "near", R("at", At(1, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "far"), R("tag", "far", "as", "t1"),
                    Say("dodge.46", "far.tag"),
                    R("tag", ""), R("hide", "far"), R("show", "near"), R("tag", "near", "as", "t2"),
                    R("do", "shoot", "to", "near", "want", "0"),
                    Say("dodge.47", "near.tag"),
                    R("tag", ""), R("hide", "near"), R("tiles", "dodge", "as", "r4"),
                    Say("dodge.48", At(3, 1)),
                    R("hold", R("gun", Smg, "mode", "Single")), R("tiles", "dodge", "as", "r2"),
                    Say("dodge.49", At(2, 1)),
                    R("hold", R("gun", Shotgun)), R("tiles", "dodge"),
                    Say("dodge.50", "hand.name"),
                    R("tiles", ""), R("hold", R("gun", Rifle, "mode", "Single")), R("do", "end_turn"),
                    R("show", "near"), R("tag", "near"),
                    R("click", "aim"), R("tag", "near", "as", "t3"),
                    Say("dodge.51", "near.tag"),
                    Say("dodge.52", "you.accuracy"),
                }));
            add(source, "aim", R("title", Text + "aim", "group", "shooting", "order", 6, "icon", "nr_icon_aim", "on", new[] { "button:aim" },
                "map", open,
                "you", R("gun", Pistol, "spare", R("standard", 30)),
                "foes", R("foe", R("at", At(4, 1), "hp", 500), "gunman", R("at", At(3, 0), "hp", 500, "gun", Pistol)),
                "steps", new[]
                {
                    R("show", "foe"), R("tag", "foe", "as", "t0"),
                    R("click", "aim", "as", "c"),
                    Say("aim.53", "button:aim"),
                    R("tag", "foe", "as", "t1"),
                    Say("aim.54", "foe.tag"),
                    R("glow", "ap"), Say("aim.55", "ap"),
                    R("tag", ""), R("hold", R("gun", Smg, "mode", "Single")),
                    R("click", "aim"),
                    Say("aim.56", "ap"),
                    R("do", "end_turn"), R("do", "move", "cell", At(2, 1)),
                    Say("aim.57", "you"),
                    R("show", "gunman"),
                    R("foe", "shoot", "by", "gunman", "want", "1"),
                    Say("aim.58", "you"),
                    R("hide", "gunman"), R("hold", R("melee", Pipe)), R("do", "end_turn"),
                    R("click", "aim"),
                    Say("aim.59", "you"),
                }));


            add(source, "pistol", R("title", Text + "pistol", "group", "guns", "order", 0, "icon", "heavy_handmade_pistol", "on", new[] { "gun_class:pistol" },
                "map", open,
                "you", R("gun", Pistol, "spare", R("standard", 40)),
                "foes", R("foe", R("at", At(3, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("do", "shoot", "to", "foe", "want", "1", "as", "s1"),
                    R("glow", "ap"), Say("pistol.60", "ap"),
                    R("do", "shoot", "to", "foe", "times", 2, "as", "s2"),
                    Say("pistol.61", "ap"),
                    R("hold", R("gun", Pistol, "other", Cleaver)),
                    Say("pistol.62", "you"),
                    R("wait", 0.8), R("hold", R("gun", Pistol, "other", "flashlight")),
                    R("wait", 0.8), R("hold", R("gun", Pistol, "other", Pistol)),
                    R("do", "end_turn"),
                    R("do", "volley", "to", "foe"),
                    Say("pistol.63", "you"),
                    R("do", "end_turn"),
                    R("hold", R("gun", "double_barrel_shotgun", "parts", "double_barrel_pistol_grip", "other", Pistol, "spare", R("standard", 10))),
                    R("do", "volley", "to", "foe"),
                    R("hide", "foe"), R("hold", R("gun", Pistol)), R("tiles", "range", "as", "r1"),
                    R("wait", 1.0), R("hold", R("gun", Smg)), R("tiles", "range"),
                    Say("pistol.64", At(5, 1)),
                    R("tiles", ""), R("show", "foe"), R("do", "end_turn"),
                    R("hold", R("gun", Pistol, "parts", "pistol_switch", "mode", "Burst")),
                    R("do", "shoot", "to", "foe", "want", "10"),
                    R("glow", "foe.state"), Say("pistol.65", "foe.state"),
                }));
            add(source, "smg", R("title", Text + "smg", "group", "guns", "order", 1, "icon", "smg", "on", new[] { "gun_class:smg" },
                "map", open,
                "you", R("gun", Smg, "mode", "Burst", "spare", R("standard", 60)),
                "foes", R("a", R("at", At(2, 1), "hp", 500), "b", R("at", At(3, 0), "hp", 500), "c", R("at", At(3, 2), "hp", 500), "near", R("at", At(1, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "a"),
                    R("do", "shoot", "to", "a", "want", "101100", "as", "s1"),
                    R("glow", "ap"), Say("smg.66", "ap"),
                    Say("smg.67", "hand.mag"),
                    R("glow", "a.state"), Say("smg.68", "a.state"),
                    R("show", "b"), R("show", "c"), R("do", "end_turn"),
                    R("click", "reload"), R("click", "mode", "mode", "Sweep"), R("do", "end_turn"),
                    R("do", "shoot", "to", "a", "want", "111011"),
                    Say("smg.69", "a"),
                    R("hide", "a"), R("hide", "b"), R("hide", "c"), R("do", "end_turn"),
                    R("show", "near"), R("click", "mode", "mode", "Burst"), R("tag", "near"),
                    R("click", "aim"), R("tag", "near", "as", "t1"),
                    Say("smg.70", "near.tag"),
                }));
            add(source, "shotgun", R("title", Text + "shotgun", "group", "guns", "order", 2, "icon", "shotgun", "on", new[] { "gun_class:shotgun" },
                "map", open,
                "you", R("gun", Shotgun, "spare", R("standard", 60)),
                "foes", R("a", R("at", At(3, 1), "hp", 900), "b", R("at", At(3, 0), "hp", 900), "near", R("at", At(1, 1), "hp", 900), "far", R("at", At(5, 1), "hp", 900)),
                "steps", new[]
                {
                    R("show", "a"),
                    R("do", "shoot", "to", "a", "as", "s1", "slow", 1),
                    Say("shotgun.71", "a"),
                    R("show", "b"), R("do", "end_turn"),
                    R("do", "shoot", "to", "a", "want", "11"),
                    Say("shotgun.72", "b"),
                    R("hide", "a"), R("hide", "b"), R("show", "near"), R("do", "end_turn"),
                    R("do", "shoot", "to", "near", "want", "1"),
                    Say("shotgun.73", "near"),
                    R("do", "end_turn"), R("tag", "near"),
                    R("click", "aim"), R("tag", "near", "as", "t1"),
                    Say("shotgun.74", "near.tag"),
                    R("tag", ""), R("hide", "near"), R("show", "far"), R("do", "end_turn"),
                    R("do", "shoot", "to", "far"),
                    Say("shotgun.75", "far"),
                    R("hide", "far"), R("do", "end_turn"), R("do", "move", "cell", At(1, 1)), R("show", "a"), R("hold", R("gun", Shotgun)), R("do", "end_turn"),
                    R("do", "shoot", "to", "a", "as", "s4"),
                    R("glow", "hand.recoil"), Say("shotgun.76", "hand.recoil"),
                    Say("shotgun.76a", "hand.recoil"),
                    R("do", "end_turn"), R("do", "shoot", "to", "a"),
                    R("do", "end_turn"), R("do", "shoot", "to", "a"),
                    R("do", "end_turn"), R("do", "shoot", "to", "a"),
                    Say("shotgun.77", "you"),
                    R("hide", "a"), R("do", "end_turn"), R("do", "move", "cell", At(1, 1)), R("put", "wall", "cell", At(0, 1)),
                    R("hold", R("gun", Shotgun)), R("show", "a"), R("do", "end_turn"),
                    R("do", "shoot", "to", "a"), R("do", "end_turn"), R("do", "shoot", "to", "a"), R("do", "end_turn"), R("do", "shoot", "to", "a"),
                    R("do", "end_turn"), R("do", "shoot", "to", "a"),
                    Say("shotgun.78", "you"),
                    R("do", "end_turn"),
                    Say("shotgun.79", "hand.recoil"),
                }));
            add(source, "rifle", R("title", Text + "rifle", "group", "guns", "order", 3, "icon", "nightrun.gun_meridian_rifle", "on", new[] { "gun_class:rifle" },
                "map", open,
                "you", R("gun", Rifle, "mode", "Single", "spare", R("standard", 90)),
                "foes", R("foe", R("at", At(5, 1), "hp", 900), "near", R("at", At(2, 1), "hp", 900)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("do", "shoot", "to", "foe", "want", "1", "as", "s1"),
                    R("click", "mode", "mode", "Burst"),
                    R("do", "shoot", "to", "foe", "want", "10", "as", "s2"),
                    R("glow", "ap"), Say("rifle.80", "ap"),
                    R("do", "end_turn"), R("click", "mode", "mode", "Single"),
                    R("do", "move", "cell", At(1, 1)), R("do", "shoot", "to", "foe", "want", "1"), R("do", "move", "cell", At(0, 1)),
                    Say("rifle.81", "ap"),
                    R("hold", R("gun", Rifle, "firepower", 90, "mode", "Triple", "spare", R("standard", 90))), R("do", "end_turn"),
                    R("do", "shoot", "to", "foe", "want", "111", "as", "s3"),
                    Say("rifle.82", "hand.recoil"),
                    R("glow", "foe.state"), Say("rifle.83", "foe.state"),
                    R("hide", "foe"), R("show", "near"), R("do", "end_turn"), R("tiles", "dodge", "as", "r4"),
                    R("do", "shoot", "to", "near", "want", "101"),
                    Say("rifle.84", "near"),
                }));
            add(source, "sniper", R("title", Text + "sniper", "group", "guns", "order", 4, "icon", "nightrun.gun_meridian_sniper", "on", new[] { "gun_class:sniper" },
                "map", open,
                "you", R("gun", Sniper, "spare", R("standard", 30)),
                "foes", R("five", R("at", At(5, 1), "hp", 900), "three", R("at", At(3, 1), "hp", 900), "two", R("at", At(2, 1), "hp", 900), "one", R("at", At(1, 1), "hp", 900)),
                "steps", new[]
                {
                    R("show", "five"),
                    R("do", "shoot", "to", "five", "want", "1", "as", "s1"),
                    R("glow", "ap"), Say("sniper.85", "ap"),
                    R("do", "end_turn"), R("tag", "five", "as", "t1"),
                    Say("sniper.86", "five.tag"),
                    R("tag", ""), R("hide", "five"), R("show", "three"), R("tag", "three"),
                    Say("sniper.87", "three.tag"),
                    R("wait", 0.8), R("tag", ""), R("hide", "three"), R("show", "two"), R("tag", "two"),
                    R("wait", 0.8), R("tag", ""), R("hide", "two"), R("show", "one"), R("tag", "one"),
                    Say("sniper.88", "one.tag"),
                    R("tag", ""), R("hide", "one"), R("do", "move", "cell", At(1, 1)), R("show", "five"),
                    R("hold", R("gun", Sniper, "firepower", 50, "spare", R("standard", 30))), R("do", "end_turn"),
                    R("do", "shoot", "to", "five", "want", "1"),
                    Say("sniper.89", "button:bolt"),
                    R("do", "bolt", "as", "b"), R("wait", 1.2),
                    R("do", "end_turn"),
                    R("do", "shoot", "to", "five", "want", "1"),
                    Say("sniper.90", "hand.recoil"),
                    Say("shotgun.76a", "hand.recoil"),
                }));
            add(source, "mg", R("title", Text + "mg", "group", "guns", "order", 5, "icon", "nightrun.gun_meridian_mg", "on", new[] { "gun_class:mg" },
                "map", open,
                "you", R("gun", Mg, "mode", "Band", "spare", R("standard", 120)),
                "foes", R("a", R("at", At(4, 0), "hp", 900), "b", R("at", At(4, 2), "hp", 900), "near", R("at", At(2, 1), "hp", 900)),
                "steps", new[]
                {
                    R("show", "a"), R("show", "b"),
                    Say("mg.91", "hand.mode"),
                    R("do", "band", "cell", At(4, 0), "cell2", At(4, 2), "as", "b1"),
                    Say("mg.92", At(4, 1)),
                    R("glow", "a.state"), Say("mg.93", "a.state"),
                    R("do", "end_turn"), R("do", "move", "cell", At(1, 1)),
                    Say("mg.94", "you"),
                    R("do", "end_turn"),
                    R("click", "reload", "as", "r"),
                    R("glow", "ap"), Say("mg.95", "ap"),
                    R("do", "end_turn"), R("hide", "a"), R("hide", "b"), R("show", "near"),
                    R("do", "mode", "mode", "Burst"), R("tiles", "dodge", "as", "r4"),
                    R("do", "shoot", "to", "near", "want", "0000"),
                    Say("mg.96", "near"),
                }));


            add(source, "strikes", R("title", Text + "strikes", "group", "melee", "order", 1, "icon", "kitchen_cleaver", "on", new[] { "kind:melee" },
                "map", open,
                "you", R("melee", Cleaver),
                "foes", R("foe", R("at", At(1, 1), "hp", 500), "weak", R("at", At(1, 1), "hp", 20), "cut", R("at", At(1, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("strikes.97", "you"),
                    R("do", "heavy", "to", "foe", "want", "1", "as", "h"),
                    Say("strikes.98", "foe.hp"),
                    R("do", "light", "to", "foe", "want", "1", "as", "l"),
                    Say("strikes.99", "foe.hp"),
                    R("hold", R("melee", "kitchen_knife")),
                    Say("strikes.100", "hand.name"),
                    R("hold", R("melee", Cleaver)), R("hide", "foe"), R("show", "cut"), R("do", "end_turn"),
                    R("do", "heavy", "to", "cut", "want", "1", "need", "bleed"),
                    Say("strikes.101", "cut.state"),
                    R("do", "end_turn"),
                    R("hide", "cut"), R("show", "weak"),
                    R("do", "heavy", "to", "weak", "want", "1"),
                    Say("strikes.102", "weak.state"),
                    R("hide", "weak"), R("show", "foe"), R("hold", R("melee", Pipe)), R("do", "end_turn"),
                    R("do", "heavy", "to", "foe", "want", "1", "as", "p"),
                    Say("strikes.103", "foe.pain"),
                    R("hide", "foe"), R("show", "weak"), R("do", "end_turn"),
                    R("do", "heavy", "to", "weak", "want", "1"),
                    Say("strikes.104", "weak"),
                }));
            add(source, "charge", R("title", Text + "charge", "group", "melee", "order", 2, "icon", "nr_icon_act_charge", "on", new[] { "button:charge" },
                "map", open,
                "you", R("melee", Pipe),
                "foes", R("foe", R("at", At(5, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("click", "charge", "to", "foe", "cell", At(4, 1), "want", "1", "as", "c"),
                    Say("charge.105", "button:charge"),
                    R("do", "end_turn"), R("hold", R("gun", Smg)),
                    Say("charge.106", "button:charge"),
                    R("hold", R("melee", Pipe)), R("hide", "foe"), R("do", "move", "cell", At(2, 1)), R("do", "end_turn"), R("do", "move", "cell", At(0, 1)), R("do", "end_turn"),
                    R("tiles", "charge"),
                    Say("charge.107", At(4, 1)),
                    R("hold", R("armor", HeavyPlate)), R("tiles", "charge"),
                    R("wait", 1.0), R("tiles", ""),
                    R("show", "foe"), R("tag", "foe", "as", "t5"),
                    Say("charge.108", "foe.tag"),
                    R("tag", ""), R("click", "charge", "to", "foe", "want", "1"),
                    Say("charge.109", "button:charge"),
                }));
        }


        private static void Others(Action<string, string, Row> add, string source)
        {
            string[] open = { ".......", ".P.....", "......." }, corner = { "P......", ".......", "......." };


            add(source, "intents", R("title", Text + "intents", "group", "foes", "order", 1, "icon", "nr_icon_intent", "on", new[] { "button:intents", "intent" },
                "map", open,
                "foes", R("thief", R("at", At(4, 1), "mood", "hostile", "face", "left", "card", "Pursue"),
                    "gun", R("at", At(5, 1), "mood", "hostile", "face", "left", "look", "thief_gun"),
                    "a", R("at", At(4, 0), "mood", "hostile", "card", "Pursue"), "b", R("at", At(5, 1), "mood", "hostile", "card", "Pursue"), "c", R("at", At(4, 2), "mood", "hostile", "card", "Pursue")),
                "steps", new[]
                {
                    R("show", "thief"),
                    Say("intents.110", "thief.intent"),
                    R("show", "gun"),
                    R("glow", "thief.intent"), Say("intents.111", "thief.intent"),
                    Say("intents.112", "thief.intent"),
                    R("hide", "gun"),
                    R("hover", "thief"), Say("intents.113", "thief"),
                    Say("intents.113a", "thief"),
                    R("do", "move", "cell", At(0, 1)), R("hover", "thief"),
                    Say("intents.114", At(2, 1)),
                    Say("intents.114a", At(2, 1)),
                    Say("intents.114b", At(2, 1)),
                    R("hover", ""), R("hide", "thief"), R("do", "end_turn", "off", true), R("show", "gun"),
                    R("hover", "gun"), Say("intents.115", "gun"),
                    R("put", "box", "cell", At(2, 1)), R("do", "move", "cell", At(1, 1)), R("hover", "gun"), R("wait", 1.5),
                    R("hover", ""), R("hide", "gun"), R("put", "floor", "cell", At(2, 1)), R("show", "a"), R("show", "b"), R("show", "c"),
                    R("point", "button:intents"), R("intents", true),
                    Say("intents.116", "button:intents"),
                }));
            add(source, "windup", R("title", Text + "windup", "group", "foes", "order", 2, "icon", "nr_icon_alert", "on", new[] { "state:windup" },
                "map", open,
                "you", R("melee", Pipe),
                "foes", R("foe", R("at", At(2, 1), "mood", "hostile", "card", "Haymaker", "hp", 500),
                    "weak", R("at", At(2, 1), "mood", "hostile", "card", "Haymaker", "hp", 12),
                    "tough", R("at", At(2, 1), "mood", "hostile", "card", "Haymaker", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"), R("intents", true),
                    Say("windup.117", "foe"),
                    R("do", "end_turn"),
                    Say("windup.118", "foe"),
                    R("do", "move", "cell", At(0, 1)),
                    Say("windup.119", At(1, 1)),
                    R("do", "end_turn"), R("wait", 1.0),
                    R("hide", "foe"), R("show", "weak"), R("do", "move", "cell", At(1, 1)),
                    R("do", "heavy", "to", "weak", "want", "1"),
                    Say("windup.120", "weak"),
                    R("hide", "weak"), R("show", "tough"), R("do", "end_turn", "off", true),
                    R("do", "heavy", "to", "tough", "want", "1"),
                    Say("windup.121", "tough"),
                }));
            add(source, "suppression", R("title", Text + "suppression", "group", "foes", "order", 3, "icon", "nr_icon_suppress3", "on", new[] { "state:suppressed" },
                "map", open,
                "you", R("gun", Smg, "mode", "Burst", "spare", R("standard", 90)),
                "foes", R("foe", R("at", At(5, 1), "mood", "hostile", "card", "Pursue", "hp", 2000)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("do", "shoot", "to", "foe", "want", "110000"),
                    Say("suppression.122", "foe"),
                    R("glow", "foe.state"), Say("suppression.123", "foe.state"),
                    R("hover", "foe"), Say("suppression.124", "foe"),
                    R("hover", ""), R("hide", "foe"), R("do", "end_turn"), R("hold", R("gun", Mg, "spare", R("standard", 90))), R("show", "foe"),
                    R("do", "mode", "mode", "Band"), R("do", "band", "cell", At(5, 0), "cell2", At(5, 2), "want", "100", "as", "m"),
                    R("hover", "foe"), Say("suppression.125", "foe"),
                    R("do", "end_turn"),
                    Say("suppression.126", "foe"),
                    R("hover", ""), R("hide", "foe"), R("do", "end_turn"), R("hold", R("gun", Pistol)), R("show", "foe"),
                    R("do", "shoot", "to", "foe", "want", "1"),
                    Say("suppression.127", "foe"),
                }));


            add(source, "sight", R("title", Text + "sight", "group", "stealth", "order", 1, "icon", "nr_icon_act_watch", "on", new[] { "state:unaware" },
                "map", corner,
                "you", R("melee", Cleaver),
                "foes", R("foe", R("at", At(6, 1), "mood", "unaware", "face", "left", "turn", "up", "hp", 500), "back", R("at", At(5, 1), "mood", "unaware", "face", "left", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("sight.128", At(3, 1)),
                    Say("sight.129", "foe"),
                    R("do", "move", "cell", At(2, 1)),
                    Say("sight.130", "foe"),
                    R("hide", "foe"), R("do", "move", "cell", At(0, 0)), R("do", "end_turn"), R("show", "foe"), R("hover", "foe"),
                    Say("sight.131", "foe"),
                    R("hover", ""), R("put", "wall", "cell", At(3, 1)),
                    Say("sight.132", At(3, 1)),
                    R("put", "floor", "cell", At(3, 1)), R("hold", R("armor", HeavyPlate)),
                    Say("sight.133", "you"),
                    R("hold", R("armor", new string[0])), R("hide", "foe"), R("do", "move", "cell", At(3, 0)), R("do", "move", "cell", At(6, 1)), R("do", "end_turn"),
                    R("show", "back"), R("tag", "back"),
                    Say("sight.134", "back.tag"),
                    R("tag", ""), R("do", "heavy", "to", "back", "want", "1"),
                }));
            add(source, "alert", R("title", Text + "alert", "group", "stealth", "order", 2, "icon", "nr_icon_alarm", "on", new[] { "bar:alert" },
                "map", corner,
                "you", R("melee", Cleaver),
                "foes", R("foe", R("at", At(4, 1), "mood", "unaware", "face", "up", "hp", 500),
                    "other", R("at", At(6, 0), "mood", "unaware", "face", "right", "hp", 20)),
                "steps", new[]
                {
                    R("show", "foe"), R("show", "other"),
                    Say("alert.135", "alert"),
                    R("hide", "other"),
                    R("do", "move", "cell", At(1, 2)), R("do", "move", "cell", At(3, 2)),
                    Say("alert.136", "alert"),
                    R("do", "move", "cell", At(6, 2)),
                    Say("alert.137", "alert"),
                    R("do", "end_turn"), R("do", "end_turn"),
                    Say("alert.138", "alert"),
                    R("show", "other"), R("do", "move", "cell", At(6, 1)), R("do", "heavy", "to", "other", "want", "1"),
                    R("do", "end_turn"),
                    Say("alert.139", "alert"),
                    R("do", "end_turn"), R("do", "end_turn"), R("do", "end_turn"),
                    R("reset", true), R("show", "foe"),
                    R("do", "move", "cell", At(1, 2)), R("do", "move", "cell", At(3, 2)), R("do", "move", "cell", At(6, 2)),
                    R("do", "end_turn"), R("do", "move", "cell", At(3, 2)), R("do", "move", "cell", At(6, 2)),
                    R("do", "end_turn"), R("do", "move", "cell", At(3, 2)),
                    Say("alert.140", "foe.intent"),

                    R("reset", true), R("show", "foe"), R("show", "other"),
                    R("do", "move", "cell", At(1, 2), "off", true), R("do", "move", "cell", At(3, 2), "off", true), R("do", "move", "cell", At(6, 2), "off", true),
                    R("do", "end_turn", "off", true), R("do", "end_turn", "off", true), R("do", "move", "cell", At(6, 1), "off", true), R("do", "heavy", "to", "other", "want", "1", "off", true),
                    R("do", "end_turn", "off", true), R("do", "end_turn", "off", true), R("do", "end_turn", "off", true), R("do", "end_turn", "off", true),
                    R("do", "end_turn"),
                    Say("alert.141", "foe"),
                    R("reset", true), R("show", "foe"),
                    R("do", "move", "cell", At(1, 2)), R("do", "move", "cell", At(3, 2)), R("do", "move", "cell", At(0, 2)), R("do", "end_turn"),
                    Say("alert.142", "alert"),
                    R("reset", true), R("show", "foe"), R("show", "other"), R("do", "move", "cell", At(3, 0)),
                    Say("alert.143", "foe"),
                }));
            add(source, "challenge", R("title", Text + "challenge", "group", "stealth", "order", 3, "icon", "nr_icon_question", "on", new[] { "state:challenge" },
                "map", open,
                "you", R("melee", Pipe, "items", R("food", 3)),
                "foes", R("foe", R("at", At(4, 1), "mood", "challenge", "face", "left", "hp", 500),
                    "near", R("at", At(2, 1), "mood", "challenge", "face", "left", "hp", 500), "mate", R("at", At(3, 0), "mood", "challenge", "face", "left", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("challenge.144", "foe.intent"),
                    Say("challenge.145", "foe.intent"),
                    R("do", "end_turn"), R("wait", 1.0),
                    R("put", "wall", "cell", At(2, 1)), R("do", "move", "cell", At(0, 1)), R("do", "end_turn"),
                    Say("challenge.146", "foe"),
                    R("put", "floor", "cell", At(2, 1)), R("hide", "foe"), R("do", "move", "cell", At(3, 0)), R("do", "end_turn"), R("do", "move", "cell", At(1, 1)), R("do", "end_turn"), R("show", "foe"),
                    R("do", "end_turn"), R("do", "end_turn"),
                    Say("challenge.147", "foe.intent"),
                    R("hide", "foe"), R("do", "end_turn"), R("show", "foe"), R("do", "move", "cell", At(3, 1)),
                    R("do", "end_turn"),
                    Say("challenge.148", "foe.intent"),
                    R("hide", "foe"), R("do", "move", "cell", At(1, 1)), R("do", "end_turn"), R("show", "near"),
                    R("do", "give", "to", "near", "as", "g"),
                    Say("challenge.149", "near"),
                    R("hide", "near"), R("do", "end_turn"), R("show", "near"), R("show", "mate"),
                    R("do", "heavy", "to", "near", "want", "1"),
                    R("do", "end_turn"),
                    Say("challenge.150", "mate"),
                }));


            add(source, "moving", R("title", Text + "moving", "group", "controls", "order", 1, "icon", "nr_icon_move", "on", new[] { "button:move", "button:undo", "bar:ap" },
                "map", open,
                "foes", R("foe", R("at", At(2, 0), "mood", "hostile", "card", "Pursue", "look", "thief_knife"),
                    "far", R("at", At(5, 1), "mood", "unaware", "face", "left")),
                "steps", new[]
                {
                    Say("moving.157", "ap"),
                    R("do", "move", "cell", At(2, 1), "as", "m"),
                    Say("moving.158", "ap"),
                    R("do", "end_turn"), R("hold", R("armor", HeavyPlate)), R("wait", 1.5), R("hold", R("armor", new string[0])),
                    R("do", "move", "cell", At(1, 1)), R("do", "end_turn"), R("show", "foe"),
                    R("do", "move", "cell", At(0, 2), "as", "k"),
                    Say("moving.159", "ap"),
                    R("hide", "foe"), R("do", "end_turn"), R("do", "move", "cell", At(1, 1)), R("do", "end_turn"), R("hold", R("melee", Pipe)), R("show", "foe"),
                    R("do", "move", "cell", At(1, 2)),
                    Say("moving.160", "ap"),
                    R("click", "undo"),
                    Say("moving.161", "button:undo"),
                    R("hide", "foe"), R("do", "end_turn"), R("show", "far"), R("glow", "button:undo"),
                    R("do", "move", "cell", At(3, 1)),
                    Say("moving.162", "button:undo"),
                    R("hide", "far"), R("do", "end_turn"), R("do", "move", "cell", At(0, 1)), R("do", "move", "cell", At(2, 1)), R("do", "move", "cell", At(0, 0)),
                    R("click", "end_turn"),
                    Say("moving.163", "button:end"),
                }));
            add(source, "clicks", R("title", Text + "clicks", "group", "controls", "order", 2, "icon", "nr_icon_mouse", "on", new[] { "button:move" },
                "map", open,
                "you", R("gun", Smg, "mode", "Single", "items", R("bandage", 2)),
                "foes", R("foe", R("at", At(5, 1), "mood", "hostile", "card", "Pursue", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("point", "foe"), R("select", "foe"),
                    Say("clicks.151", "foe"),
                    R("point", "foe"), R("do", "shoot", "to", "foe", "want", "1"),
                    Say("clicks.152", "foe"),
                    R("do", "end_turn", "off", true),
                    R("point", At(0, 1), "right", true), R("select", At(0, 1)),
                    Say("clicks.153", At(0, 1)),
                    R("point", At(0, 1), "right", true), R("select", ""), R("do", "move", "cell", At(0, 1)),
                    R("select", "foe"), R("wait", 1.0), R("point", At(3, 2), "right", true), R("select", ""),
                    Say("clicks.154", "foe"),
                    R("hover", At(1, 0)),
                    Say("clicks.155", At(1, 0)),
                    R("hover", ""), R("pack", "bandage"), R("point", "pack"), R("point", "pack"),
                    Say("clicks.156", "pack"),
                }));
            add(source, "search", R("title", Text + "search", "group", "controls", "order", 3, "icon", "nr_icon_search", "on", new[] { "cell:crate", "cell:door", "item:bandage_item" },
                "map", new[] { "...L...", ".P.D...", "..C...." },
                "you", R("melee", Cleaver, "items", R("bandage", 3, "wire", 1, "crowbar", 1)),
                "foes", R("foe", R("at", At(0, 1), "mood", "hostile", "hp", 12), "gunman", R("at", At(0, 1), "gun", Pistol)),
                "steps", new[]
                {
                    R("point", At(2, 2)), R("do", "search", "cell", At(2, 2), "as", "s"), R("pack", "food"),
                    Say("search.164", At(2, 2)),
                    R("pack", ""), R("do", "end_turn"), R("do", "move", "cell", At(2, 1)),
                    R("point", At(3, 1)), R("do", "open", "cell", At(3, 1), "as", "o"),
                    Say("search.165", At(3, 1)),
                    R("do", "end_turn"), R("point", At(3, 0)), R("menu", At(3, 0)),
                    Say("search.166", "menu"),
                    R("glow", "menu.1"), Say("search.167", "menu.1"),
                    R("glow", "menu.2"), R("tiles", "noise"), Say("search.168", "menu.2"),
                    R("menu", ""),
                    R("tiles", ""), R("hover", ""), R("do", "crowbar", "cell", At(3, 0)),
                    R("show", "gunman"), R("foe", "shoot", "by", "gunman", "want", "1"), R("hide", "gunman"),
                    R("pack", "bandage"), R("point", "pack"), R("point", "pack"),
                    Say("search.169", "pack"),
                    R("do", "bandage"), R("pack", ""), R("do", "end_turn"), R("do", "move", "cell", At(1, 1)), R("do", "end_turn"), R("show", "foe"),
                    R("do", "heavy", "to", "foe", "want", "1", "need", "bleed"), R("do", "end_turn"),
                    R("point", "foe"), R("menu", "foe"), R("wait", 1.0), R("point", "menu"), R("menu", ""), R("pack", "bandage"), R("point", "pack"), R("point", "pack"),
                    R("do", "rescue", "to", "foe"), R("pack", ""),
                    Say("search.170", "foe"),
                }));
            add(source, "give", R("title", Text + "give", "group", "controls", "order", 4, "icon", "nr_icon_give", "on", new[] { "state:peaceful" },
                "map", open,
                "you", R("items", R("food", 3)),
                "foes", R("foe", R("at", At(2, 1), "mood", "challenge", "face", "left"),
                    "a", R("at", At(2, 1), "mood", "trade", "face", "left"), "b", R("at", At(4, 0), "mood", "trade", "face", "left"), "c", R("at", At(4, 2), "mood", "trade", "face", "left"),
                    "boss", R("at", At(2, 1), "mood", "challenge", "face", "left", "look", "cartel_melee"),
                    "back", R("at", At(2, 1), "mood", "trade", "face", "right")),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("point", "foe"), R("menu", "foe"),
                    Say("give.171", "menu"),
                    R("point", "menu"), R("menu", ""), R("select", "foe"), R("pack", "food"), R("point", "pack"), R("point", "pack"),
                    Say("give.172", "pack"),
                    R("select", ""), R("pack", ""), R("do", "give", "to", "foe", "as", "g"),
                    Say("give.173", "ap"),
                    Say("give.174", "foe"),
                    Say("give.174a", "foe"),
                    R("hide", "foe"), R("do", "end_turn"), R("show", "a"), R("show", "b"), R("show", "c"),
                    R("do", "give", "to", "a"),
                    Say("give.175", "b"),
                    R("hide", "a"), R("hide", "b"), R("hide", "c"), R("do", "end_turn"), R("show", "boss"),
                    R("point", "boss"), R("menu", "boss"),
                    Say("give.176", "boss"),
                    R("menu", ""), R("hide", "boss"), R("show", "back"), R("wait", 1.5),
                    R("do", "give", "to", "back"),
                    Say("give.177", "back"),
                }));
        }

        private static Row Say(string key, string at) { return R("say", Text + key, "at", at); }
        private static Row Say(string key, int[] cell) { return R("say", Text + key, "at", cell); }
        private static int[] At(int x, int y) { return new[] { x, y }; }
        private static Row R(params object[] kv)
        {
            var d = new Row();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }
    }
}
