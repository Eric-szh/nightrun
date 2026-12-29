using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnPonders
    {
        private const string Text = "nightrun.ponder.", Smg = "smg", Special = "nightrun.plate_special", Heavy = "nightrun.plate_heavy";

        internal static void Register(string source, Func<string, object> lookup)
        {
            var add = (Action<string, string, Row>)lookup("register_ponder");


            add(source, "armor", R("title", Text + "armor", "group", "armor", "order", 1, "on", new[] { "kind:armor" },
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
            add(source, "durability", R("title", Text + "durability", "group", "armor", "order", 2, "on", new[] { "kind:armor" },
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
            add(source, "piercing", R("title", Text + "piercing", "group", "armor", "order", 3, "on", new[] { "ammo:piercing", "kind:armor" },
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


            add(source, "reload", R("title", Text + "reload", "group", "shooting", "order", 1, "on", new[] { "button:reload", "button:ammo", "kind:gun" },
                "you", R("gun", Smg, "loaded", 0, "spare", R("standard", 40, "piercing", 20)),
                "steps", new[]
                {
                    R("focus", "hand"), Say("reload.1", "hand"),
                    R("glow", "hand.mag"), Say("reload.2", "hand.mag"),
                    R("click", "reload", "as", "r1"),
                    R("glow", "ap"), Say("reload.3", "ap"),
                    R("do", "shoot", "to", "foe", "want", "101000", "as", "b1"),
                    R("do", "end_turn"),
                    R("click", "reload"),
                    R("glow", "hand.spare"), Say("reload.4", "hand.spare"),
                    R("click", "ammo", "rounds", "piercing", "slow", 1),
                    Say("reload.5", "menu:piercing"),
                    R("glow", "hand.ammo"), Say("reload.6", "hand.mag"),
                }));
            add(source, "modes", R("title", Text + "modes", "group", "shooting", "order", 2, "on", new[] { "button:mode", "gun_class:smg", "kind:gun" },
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
        }

        private static Row Say(string key, string at) { return R("say", Text + key, "at", at); }
        private static int[] At(int x, int y) { return new[] { x, y }; }
        private static Row R(params object[] kv)
        {
            var d = new Row();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }
    }
}
