using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnMotions
    {
        private static readonly string[] Names =
        {
            "idle_long", "idle_hand", "idle_melee", "walk_long", "walk_hand", "walk_melee", "fire_auto", "fire_heavy", "fire_hand", "swing", "stab", "swing_miss", "stab_miss", "throw", "search", "hit", "fall", "fall_blast", "fall_slash", "fall_flip", "reload_long", "reload_hand",
            "swing_light", "stab_light", "swing_miss_light", "stab_miss_light", "hit_light", "punch_light", "punch_miss_light", "shock", "shocked"
        };


        internal static Row Slots(string source)
        {
            var d = new Row();
            foreach (string n in Names) d[n] = source + ":" + n;
            return d;
        }

        internal static void Register(string source, Func<string, object> lookup)
        {
            var add = (Action<string, string, Row>)lookup("register_motion");


            object[][] idleLongFront =
            {
                K(0, "bob", 0, "feet", R("left", P(-6, 0, 0), "right", P(6, 0, 0))),
                K(11, "bob", 0),
                K(12, "bob", 1),
            };
            object[][] idleLongSide =
                {
                    K(0, "bob", -2, "coat", 0, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0))),
                    K(11, "bob", -2, "coat", 0),
                    K(12, "bob", -1, "coat", 2),
                };
            add(source, "idle_long", R("frames", 24, "loop", true,
                "side", idleLongSide,
                "front", idleLongFront,
                "back", idleLongFront));

            object[] side = { "hand", P(6, 11), "off", P(6, 10), "lean", -2, "head", P(1, 0) };
            add(source, "carry_idle", R("frames", 24, "loop", true,
                "side", Hugging(idleLongSide, side), "front", Hugging(idleLongFront, "low", 7), "back", Hugging(idleLongFront, "low", 5)));
            add(source, "idle_hand", R("frames", 24, "loop", true,
                "side", new[]
                {
                    K(0, "bob", -2, "lean", 1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0))),
                    K(11, "bob", -2),
                    K(12, "bob", -1),
                },
                "front", idleLongFront,
                "back", idleLongFront));
            add(source, "idle_melee", R("frames", 24, "loop", true,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                    K(11, "bob", -1),
                    K(12, "bob", 0),
                }));


            Func<double, object[]> carried = swing => new object[] { "carry", 1 };
            add(source, "walk_long", OwnRun.Motion(swing => new object[] { "carry", 18, "low", 2 }, carried, carried));
            add(source, "walk_hand", OwnRun.Motion(swing => new object[] { "carry", 34, "low", 4, "reach", 11 }, carried, carried));
            add(source, "carry_walk", OwnRun.Motion(swing => side, swing => new object[] { "low", 7 }, swing => new object[] { "low", 5 }));
            add(source, "walk_melee", OwnRun.Motion(
                swing => new object[] { "carry", 0, "hand", P(4 - 4.8 * swing, 11.4), "wang", 22 - 13.4 * swing, "off", P(3 + 5.7 * swing, 11.4) },
                swing => new object[] { "carry", 1, "chest", 1, "swing", 2 * swing, "wang", 60 + 10 * swing },
                swing => new object[] { "carry", 1, "swing", 2 * swing, "wang", 60 + 10 * swing }));


            object[][] fireAutoFront =
            {
                K(0, "kick", 2.5, "jerk", -4, "bob", 0),
                K(1, "kick", 1.5, "jerk", -2, "bob", 0),
                K(2, "kick", 0.5, "jerk", -1, "bob", 0),
            };
            add(source, "fire_auto", R("frames", 3, "flash", new[] { 0 },
                "side", new[]
                {
                    K(0, "kick", 2.5, "jerk", -4, "lean", -1, "bob", -2, "coat", 7.5, "head", P(-1, 0)),
                    K(1, "kick", 1.5, "jerk", -2, "lean", -0.6, "bob", -2, "coat", 4.5, "head", P(-1, 0)),
                    K(2, "kick", 0.5, "jerk", -1, "lean", -0.2, "bob", -2, "coat", 1.5, "head", P(0, 0)),
                },
                "front", fireAutoFront,
                "back", fireAutoFront));
            object[][] fireHeavyFront =
            {
                K(0, "kick", 5, "jerk", -10, "bob", 0),
                K(1, "kick", 5, "jerk", -16, "bob", 0),
                K(2, "kick", 4, "jerk", -13, "bob", 0),
                K(3, "kick", 3, "jerk", -9, "bob", 0),
                K(4, "kick", 2, "jerk", -5, "bob", 0),
                K(5, "kick", 1.5, "jerk", -3, "bob", 0),
                K(6, "kick", 1, "jerk", -1, "bob", 0),
                K(7, "kick", 0, "jerk", 0, "bob", 0),
            };
            add(source, "fire_heavy", R("frames", 8, "flash", new[] { 0 },
                "side", new[]
                {
                    K(0, "kick", 5, "jerk", -10, "lean", -2.5, "bob", -2, "coat", 15, "head", P(-2, 0)),
                    K(1, "kick", 5, "jerk", -16, "lean", -2.5, "bob", -2, "coat", 15, "head", P(-2, 0)),
                    K(2, "kick", 4, "jerk", -13, "lean", -2, "bob", -2, "coat", 12, "head", P(-2, 0)),
                    K(3, "kick", 3, "jerk", -9, "lean", -1.5, "bob", -2, "coat", 9, "head", P(-1, 0)),
                    K(4, "kick", 2, "jerk", -5, "lean", -1, "bob", -2, "coat", 6, "head", P(-1, 0)),
                    K(5, "kick", 1.5, "jerk", -3, "lean", -0.75, "bob", -2, "coat", 4.5, "head", P(-1, 0)),
                    K(6, "kick", 1, "jerk", -1, "lean", -0.5, "bob", -2, "coat", 3, "head", P(0, 0)),
                    K(7, "kick", 0, "jerk", 0, "lean", 0, "bob", -2, "coat", 0, "head", P(0, 0)),
                },
                "front", fireHeavyFront,
                "back", fireHeavyFront));
            object[][] fireHandFront =
            {
                K(0, "point", 1, "kick", 4),
                K(1, "kick", 3),
                K(2, "point", 1, "kick", 1.5),
                K(3, "point", 0.6, "kick", 0),
                K(4, "point", 0.25),
                K(5, "point", 0),
            };
            add(source, "fire_hand", R("frames", 6, "flash", new[] { 0 },
                "side", new[]
                {
                    K(0, "kick", 3.5, "jerk", -14, "lean", -0.4, "bob", -2, "coat", 10.5),
                    K(1, "kick", 3, "jerk", -18, "lean", -0.2, "bob", -2, "coat", 9),
                    K(2, "kick", 2, "jerk", -11, "lean", 0.2, "bob", -2, "coat", 6),
                    K(3, "kick", 1, "jerk", -5, "lean", 0.6, "bob", -2, "coat", 3),
                    K(4, "kick", 0, "jerk", -1, "lean", 1, "bob", -2, "coat", 0),
                    K(5, "kick", 0, "jerk", 0, "lean", 1, "coat", 0),
                },
                "front", fireHandFront,
                "back", fireHandFront));


            add(source, "swing", R("frames", 18,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "rot", 0, "move", P(0, 0), "chest", 1),
                    K(1, "chest", 0.4),
                    K(3, "arm", P(-82, 44, -12), "out", P(40, 4, -4), "turn", P(0.3, 0), "off", P(13, -2), "lean", -6, "bob", 0, "feet", R("near", P(-7, 0, 0), "far", P(6, 0, 0)), "coat", -12, "head", P(-2, 0), "rot", -5, "move", P(-2, 0), "chest", 0),
                    K(5, "arm", P(-92, 54, -18), "out", P(42, 4, -4), "turn", P(0.3, 0), "off", P(14, -3), "lean", -8, "bob", 0, "feet", R("near", P(-7, 0, 0), "far", P(6, 0, 0)), "coat", -16, "head", P(-2, 0), "rot", -7, "move", P(-3, 0)),
                    K(6, "arm", P(6, 8, 6), "out", P(6, -16, -8), "lean", 11, "coat", 30, "turn", P(1, 0), "off", P(-6, 7), "bob", 3, "feet", R("near", P(-12, 0, 14), "far", P(13, 0, 0)), "head", P(2, 1), "rot", 7, "move", P(7, 0)),
                    K(7, "arm", P(16, 8, 10), "out", P(4, -20, -8), "lean", 11, "coat", 18, "turn", P(1, 0), "off", P(-6, 7), "bob", 3, "feet", R("near", P(-12, 0, 14), "far", P(13, 0, 0)), "head", P(2, 1), "rot", 7, "move", P(7, 0)),
                    K(10, "arm", P(18, 9, 10), "out", P(4, -20, -8), "lean", 11, "coat", 8, "turn", P(1, 0), "off", P(-6, 7), "bob", 3, "feet", R("near", P(-12, 0, 14), "far", P(13, 0, 0)), "head", P(2, 1), "rot", 7, "move", P(7, 0)),
                    K(12, "arm", P(50, 16, 8), "out", P(2, -26, -10), "turn", P(1, 0), "off", P(-4, 8), "lean", 7, "bob", 2, "feet", R("near", P(-12, 0, 14), "far", P(13, 0, 0)), "coat", 4, "head", P(1, 1), "rot", 3, "move", P(3, 0), "chest", 0),
                    K(17, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "rot", 0, "move", P(0, 0), "chest", 1),
                }));
            add(source, "stab", R("frames", 12,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                    K(1, "chest", 0.75),
                    K(2, "chest", 0.3),
                    K(3, "arm", P(152, 142, -8), "out", P(20, -8, 0), "turn", P(0.3, 0.5), "off", P(10, 1), "lean", -3, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 0),
                    K(4, "arm", P(8, 10, 2), "out", P(4, -10, -6), "turn", P(1, 0), "off", P(-3, 9), "lean", 7, "bob", 0, "feet", R("near", P(-14, 0, 12), "far", P(12, 0, 0)), "coat", 18, "head", P(1, 0)),
                    K(6, "arm", P(10, 12, 4), "out", P(4, -10, -6), "turn", P(1, 0), "off", P(-3, 9), "lean", 6, "bob", 0, "feet", R("near", P(-14, 0, 12), "far", P(12, 0, 0)), "coat", 12, "head", P(1, 0)),
                    K(7, "chest", 0),
                    K(8, "chest", 0.4),
                    K(9, "chest", 0.8),
                    K(10, "chest", 1),
                    K(11, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                }));
            add(source, "swing_miss", R("frames", 18,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "rot", 0, "move", P(0, 0), "chest", 1),
                    K(1, "chest", 0.4),
                    K(3, "arm", P(-82, 44, -12), "out", P(40, 4, -4), "turn", P(0.3, 0), "off", P(13, -2), "lean", -6, "bob", 0, "feet", R("near", P(-7, 0, 0), "far", P(6, 0, 0)), "coat", -12, "head", P(-2, 0), "rot", -5, "move", P(-2, 0), "chest", 0),
                    K(5, "arm", P(-92, 54, -18), "out", P(42, 4, -4), "turn", P(0.3, 0), "off", P(14, -3), "lean", -8, "bob", 0, "feet", R("near", P(-7, 0, 0), "far", P(6, 0, 0)), "coat", -16, "head", P(-2, 0), "rot", -7, "move", P(-3, 0)),
                    K(6, "arm", P(6, 8, 6), "out", P(6, -16, -8), "lean", 5, "coat", 30, "turn", P(1, 0), "off", P(-6, 7), "bob", 3, "feet", R("near", P(-12, 0, 14), "far", P(8, 0, 0)), "head", P(2, 1), "rot", 3, "move", P(2, 0)),
                    K(7, "arm", P(16, 8, 10), "out", P(4, -20, -8), "lean", 5, "coat", 18, "turn", P(1, 0), "off", P(-6, 7), "bob", 3, "feet", R("near", P(-12, 0, 14), "far", P(8, 0, 0)), "head", P(2, 1), "rot", 3, "move", P(2, 0)),
                    K(10, "arm", P(18, 9, 10), "out", P(4, -20, -8), "lean", 5, "coat", 8, "turn", P(1, 0), "off", P(-6, 7), "bob", 3, "feet", R("near", P(-12, 0, 14), "far", P(8, 0, 0)), "head", P(2, 1), "rot", 3, "move", P(2, 0)),
                    K(12, "arm", P(50, 16, 8), "out", P(2, -26, -10), "turn", P(1, 0), "off", P(-4, 8), "lean", 1, "bob", 2, "feet", R("near", P(-12, 0, 14), "far", P(8, 0, 0)), "coat", 4, "head", P(1, 1), "rot", 1, "move", P(1, 0), "chest", 0),
                    K(17, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "rot", 0, "move", P(0, 0), "chest", 1),
                }));
            add(source, "stab_miss", R("frames", 12,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                    K(1, "chest", 0.75),
                    K(2, "chest", 0.3),
                    K(3, "arm", P(152, 142, -8), "out", P(20, -8, 0), "turn", P(0.3, 0.5), "off", P(10, 1), "lean", -3, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 0),
                    K(4, "arm", P(8, 10, 2), "out", P(4, -10, -6), "turn", P(1, 0), "off", P(-3, 9), "lean", 1, "bob", 0, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 18, "head", P(1, 0)),
                    K(6, "arm", P(10, 12, 4), "out", P(4, -10, -6), "turn", P(1, 0), "off", P(-3, 9), "lean", 1, "bob", 0, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 12, "head", P(1, 0)),
                    K(7, "chest", 0),
                    K(8, "chest", 0.4),
                    K(9, "chest", 0.8),
                    K(10, "chest", 1),
                    K(11, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                }));


            add(source, "shock", R("frames", 34,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1, "jerk", 0),
                    K(1, "chest", 0.75),
                    K(2, "chest", 0.3),
                    K(3, "arm", P(152, 142, -8), "out", P(20, -8, 0), "turn", P(0.3, 0.5), "off", P(10, 1), "lean", -3, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 0),
                    K(4, "arm", P(8, 10, 2), "out", P(4, -10, -6), "turn", P(1, 0), "off", P(-3, 9), "lean", 7, "bob", 0, "feet", R("near", P(-14, 0, 12), "far", P(12, 0, 0)), "coat", 18, "head", P(1, 0)),
                    K(6, "arm", P(10, 12, 4), "lean", 6, "coat", 10),
                    K(8, "lean", 6, "jerk", 0, "coat", 9),
                    K(10, "lean", 7, "jerk", 3, "coat", 12),
                    K(12, "lean", 6, "jerk", 0, "coat", 9),
                    K(14, "lean", 7, "jerk", 3, "coat", 12),
                    K(16, "lean", 6, "jerk", 0, "coat", 9),
                    K(18, "lean", 7, "jerk", 3, "coat", 12),
                    K(20, "lean", 6, "jerk", 0, "coat", 9),
                    K(22, "lean", 7, "jerk", 3, "coat", 12),
                    K(24, "lean", 6, "jerk", 0, "coat", 9),
                    K(26, "arm", P(10, 12, 4), "out", P(4, -10, -6), "turn", P(1, 0), "off", P(-3, 9), "lean", 6, "bob", 0, "feet", R("near", P(-14, 0, 12), "far", P(12, 0, 0)), "coat", 9, "head", P(1, 0), "chest", 0, "jerk", 0),
                    K(33, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1, "jerk", 0),
                }));


            add(source, "swing_light", R("frames", 9,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                    K(1, "chest", 0.6),
                    K(2, "arm", P(62, 118, -62), "out", P(22, 2, 4), "turn", P(0.15, 0), "off", P(9, 5), "lean", 0, "coat", -3, "chest", 0.2),
                    K(3, "arm", P(34, 34, 28), "out", P(10, -6, -4), "turn", P(0.8, 0), "off", P(3, 8), "lean", 4, "bob", 0, "coat", 9, "head", P(1, 0), "chest", 0),
                    K(4, "arm", P(40, 36, 42), "out", P(10, -8, -6), "turn", P(0.8, 0), "off", P(3, 8), "lean", 4, "bob", 0, "coat", 5, "head", P(1, 0), "chest", 0),
                    K(8, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                }));
            add(source, "stab_light", R("frames", 7,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                    K(1, "chest", 0.6),
                    K(2, "arm", P(118, 124, -24), "out", P(20, -4, 4), "turn", P(0.2, 0.3), "off", P(9, 4), "lean", -1, "bob", -1, "coat", 0, "head", P(0, 0), "chest", 0.2),
                    K(3, "arm", P(26, 34, -2), "out", P(8, -8, -4), "turn", P(0.8, 0), "off", P(2, 8), "lean", 3, "bob", -1, "coat", 8, "head", P(1, 0), "chest", 0),
                    K(4, "arm", P(28, 36, 0), "out", P(8, -8, -4), "turn", P(0.8, 0), "off", P(2, 8), "lean", 3, "bob", -1, "coat", 5, "head", P(1, 0), "chest", 0),
                    K(6, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                }));
            add(source, "swing_miss_light", R("frames", 9,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                    K(1, "chest", 0.6),
                    K(2, "arm", P(62, 118, -62), "out", P(22, 2, 4), "turn", P(0.15, 0), "off", P(9, 5), "lean", 0, "coat", -3, "chest", 0.2),
                    K(3, "arm", P(34, 34, 28), "out", P(10, -6, -4), "turn", P(0.8, 0), "off", P(3, 8), "lean", 2, "bob", 0, "coat", 6, "head", P(1, 0), "chest", 0),
                    K(4, "arm", P(40, 36, 42), "out", P(10, -8, -6), "turn", P(0.8, 0), "off", P(3, 8), "lean", 2, "bob", 0, "coat", 2, "head", P(1, 0), "chest", 0),
                    K(8, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                }));
            add(source, "stab_miss_light", R("frames", 7,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                    K(1, "chest", 0.6),
                    K(2, "arm", P(118, 124, -24), "out", P(20, -4, 4), "turn", P(0.2, 0.3), "off", P(9, 4), "lean", -1, "bob", -1, "coat", 0, "head", P(0, 0), "chest", 0.2),
                    K(3, "arm", P(26, 34, -2), "out", P(8, -8, -4), "turn", P(0.8, 0), "off", P(2, 8), "lean", 1, "bob", -1, "coat", 5, "head", P(1, 0), "chest", 0),
                    K(4, "arm", P(28, 36, 0), "out", P(8, -8, -4), "turn", P(0.8, 0), "off", P(2, 8), "lean", 1, "bob", -1, "coat", 2, "head", P(1, 0), "chest", 0),
                    K(6, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 1),
                }));

            add(source, "punch_light", R("frames", 9,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "coat", 0, "head", P(0, 0), "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "chest", 1),
                    K(1, "chest", 0.6),
                    K(2, "arm", P(70, 122, -40), "out", P(22, 2, 4), "turn", P(0.15, 0), "off", P(9, 5), "lean", -1, "coat", -3, "chest", 0.2),
                    K(3, "arm", P(4, 4, 4), "out", P(8, -6, -4), "turn", P(1, 0), "off", P(1, 9), "lean", 11, "bob", 1, "coat", 14, "head", P(2, 1), "chest", 0),
                    K(4, "arm", P(8, 8, 6), "out", P(8, -6, -4), "turn", P(1, 0), "off", P(1, 9), "lean", 10, "bob", 1, "coat", 9, "head", P(2, 1), "chest", 0),
                    K(8, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "coat", 0, "head", P(0, 0), "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "chest", 1),
                }));
            add(source, "punch_miss_light", R("frames", 9,
                "side", new[]
                {
                    K(0, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "coat", 0, "head", P(0, 0), "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "chest", 1),
                    K(1, "chest", 0.6),
                    K(2, "arm", P(70, 122, -40), "out", P(22, 2, 4), "turn", P(0.15, 0), "off", P(9, 5), "lean", -1, "coat", -3, "chest", 0.2),
                    K(3, "arm", P(4, 4, 4), "out", P(8, -6, -4), "turn", P(1, 0), "off", P(1, 9), "lean", 6, "bob", 1, "coat", 14, "head", P(1, 1), "chest", 0),
                    K(4, "arm", P(8, 8, 6), "out", P(8, -6, -4), "turn", P(1, 0), "off", P(1, 9), "lean", 5, "bob", 1, "coat", 9, "head", P(1, 1), "chest", 0),
                    K(8, "arm", P(85, 78, -52), "out", P(20, 4, 8), "turn", P(0, 0), "off", P(8, 7), "lean", 1, "bob", -1, "coat", 0, "head", P(0, 0), "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "chest", 1),
                }));


            add(source, "hit", R("frames", 8, "add", true,
                "side", new[]
                {
                    K(0, "lean", -2.5, "head", P(-1, 0), "bob", 0.75, "coat", -7.5, "jerk", -10, "wang", 12.5),
                    K(1, "lean", -5, "head", P(-2, 1), "bob", 1.5, "coat", -15, "jerk", -20, "wang", 25),
                    K(2, "lean", -4.5, "head", P(-2, 1), "bob", 1.35, "coat", -13.5, "jerk", -18, "wang", 22.5),
                    K(3, "lean", -3.5, "head", P(-2, 1), "bob", 1.05, "coat", -10.5, "jerk", -14, "wang", 17.5),
                    K(4, "lean", -2.5, "head", P(-1, 0), "bob", 0.75, "coat", -7.5, "jerk", -10, "wang", 12.5),
                    K(5, "lean", -1.5, "head", P(-1, 0), "bob", 0.45, "coat", -4.5, "jerk", -6, "wang", 7.5),
                    K(6, "lean", -0.8, "head", P(0, 0), "bob", 0.24, "coat", -2.4, "jerk", -3.2, "wang", 4),
                    K(7, "lean", -0.3, "head", P(0, 0), "bob", 0.09, "coat", -0.9, "jerk", -1.2, "wang", 1.5),
                },
                "front", new[]
                {
                    K(0, "bob", 1.25, "lean", 1, "head", P(1, -1)),
                    K(1, "bob", 2.5, "lean", 2, "head", P(2, -2)),
                    K(2, "bob", 2.25, "lean", -2, "head", P(1, -2)),
                    K(3, "bob", 1.75, "lean", -2, "head", P(1, -1)),
                    K(4, "bob", 1.25, "lean", 1, "head", P(1, -1)),
                    K(5, "bob", 0.75, "lean", 1, "head", P(0, -1)),
                    K(6, "bob", 0.4, "lean", 0, "head", P(0, 0)),
                    K(7, "bob", 0.15, "lean", 0, "head", P(0, 0)),
                },
                "back", new[]
                {
                    K(0, "bob", -0.75, "lean", 1, "head", P(1, 1)),
                    K(1, "bob", -1.5, "lean", 2, "head", P(2, 2)),
                    K(2, "bob", -1.35, "lean", -2, "head", P(1, 2)),
                    K(3, "bob", -1.05, "lean", -2, "head", P(1, 1)),
                    K(4, "bob", -0.75, "lean", 1, "head", P(1, 1)),
                    K(5, "bob", -0.45, "lean", 1, "head", P(0, 1)),
                    K(6, "bob", -0.24, "lean", 0, "head", P(0, 0)),
                    K(7, "bob", -0.09, "lean", 0, "head", P(0, 0)),
                }));


            add(source, "shocked", R("frames", 18, "add", true,
                "side", new[]
                {
                    K(0, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(1, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(2, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(3, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(4, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(5, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(6, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(7, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(8, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(9, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(10, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(11, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(12, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(13, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(14, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(15, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                    K(16, "lean", -5, "head", P(1, 0), "bob", 0, "coat", 6, "jerk", 12, "wang", -14),
                    K(17, "lean", -1, "head", P(-1, 1), "bob", 1, "coat", -6, "jerk", -12, "wang", 14),
                },
                "front", new[]
                {
                    K(0, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(1, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(2, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(3, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(4, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(5, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(6, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(7, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(8, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(9, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(10, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(11, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(12, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(13, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(14, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(15, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(16, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(17, "lean", 2, "head", P(1, 0), "bob", 1),
                },
                "back", new[]
                {
                    K(0, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(1, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(2, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(3, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(4, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(5, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(6, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(7, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(8, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(9, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(10, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(11, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(12, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(13, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(14, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(15, "lean", 2, "head", P(1, 0), "bob", 1),
                    K(16, "lean", -2, "head", P(-1, 0), "bob", 0),
                    K(17, "lean", 2, "head", P(1, 0), "bob", 1),
                }));


            add(source, "hit_light", R("frames", 4, "add", true,
                "side", new[]
                {
                    K(0, "lean", -1, "head", P(0, 0), "bob", 0.3, "coat", -3, "jerk", -4, "wang", 5),
                    K(1, "lean", -2, "head", P(-1, 0), "bob", 0.6, "coat", -6, "jerk", -8, "wang", 10),
                    K(2, "lean", -1, "head", P(0, 0), "bob", 0.3, "coat", -3, "jerk", -4, "wang", 5),
                    K(3, "lean", 0, "head", P(0, 0), "bob", 0, "coat", 0, "jerk", 0, "wang", 0),
                },
                "front", new[]
                {
                    K(0, "bob", 0.5, "lean", 0, "head", P(0, 0)),
                    K(1, "bob", 1, "lean", 1, "head", P(1, -1)),
                    K(2, "bob", 0.5, "lean", 0, "head", P(0, 0)),
                    K(3, "bob", 0, "lean", 0, "head", P(0, 0)),
                },
                "back", new[]
                {
                    K(0, "bob", -0.5, "lean", 0, "head", P(0, 0)),
                    K(1, "bob", -1, "lean", 1, "head", P(1, 1)),
                    K(2, "bob", -0.5, "lean", 0, "head", P(0, 0)),
                    K(3, "bob", 0, "lean", 0, "head", P(0, 0)),
                }));


            add(source, "fall", R("frames", 10,
                "side", new[]
                {
                    K(0, "rot", -6, "move", P(0, 0), "lean", -4, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", -6, "head", P(-1, 0), "drop", P(12, -10, 0), "hand", P(6, 6), "off", P(9, 3)),
                    K(1, "hand", P(7, 1), "off", P(10, 0)),
                    K(2, "hand", P(8, -4), "off", P(11, -3)),
                    K(3, "rot", -34, "move", P(8, -4), "lean", -4, "bob", 1, "feet", R("near", P(-4, -1, -8), "far", P(8, -5, -18)), "coat", 16, "head", P(1, 1), "drop", P(20, -12, 70), "hand", P(9, -9), "off", P(12, -6)),
                    K(4, "hand", P(11.7035, -7.6249), "off", P(13.7522, 1.012)),
                    K(5, "hand", P(14.8101, 3.9155), "off", P(9.1237, 11.6584)),
                    K(6, "rot", -90, "move", P(27, -6), "lean", -1, "bob", 0, "feet", R("near", P(-3, 1, 0), "far", P(6, -3, -14)), "coat", 44, "head", P(0, 0), "drop", P(22, 14, 160), "hand", P(7.6246, 14.5833), "off", P(2.2509, 15.852)),
                    K(7, "rot", -84, "move", P(27, -7), "lean", -1, "bob", 0, "feet", R("near", P(-4, 2, 0), "far", P(3, 0, -6)), "coat", 44, "head", P(1, 0), "drop", P(22, 12, 170), "hand", P(3.7187, 16.791), "off", P(-2.4889, 16.8217)),
                    K(8, "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(9, "rot", -90, "move", P(27, -6), "lean", -1, "bob", 0, "feet", R("near", P(-5, 3.5, 0), "far", P(-2, 3, 0)), "coat", 46, "head", P(0, 0), "drop", P(22, 17, 180), "hand", P(3.5, 17), "off", P(-3, 17)),
                }));


            add(source, "fall_blast", R("frames", 12,
                "side", new[]
                {
                    K(0, "rot", 0, "move", P(0, 0), "lean", 0, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "drop", P(12, -10, 0), "hand", P(8, 8), "off", P(9, 7)),
                    K(1, "rot", -11, "move", P(1.3375, -0.9684), "lean", -2, "bob", 1, "feet", R("near", P(-5.5, -1.5, -10), "far", P(10, -3, -15)), "coat", 15, "head", P(1, 0.5), "drop", P(9.3333, -14, -40), "hand", P(10, 2), "off", P(11.5, 3.5)),
                    K(2, "rot", -22, "move", P(2.6751, -1.9368), "lean", -4, "bob", 0, "feet", R("near", P(-2, -3, -20), "far", P(13, -6, -30)), "coat", 30, "head", P(2, 1), "drop", P(6.6667, -18, -80), "hand", P(12, -4), "off", P(14, 0)),
                    K(3, "rot", -33, "move", P(-0.1722, -4.9172), "lean", -3.6667, "bob", 0, "feet", R("near", P(0, -3, -21.6667), "far", P(12.6667, -6.6667, -30)), "coat", 35, "head", P(2, 1), "drop", P(4, -22, -120), "hand", P(12.6667, -6), "off", P(14.3333, -2)),
                    K(4, "rot", -44, "move", P(-3.0196, -7.8975), "lean", -3.3333, "bob", 0, "feet", R("near", P(2, -3, -23.3333), "far", P(12.3333, -7.3333, -30)), "coat", 40, "head", P(2, 1), "drop", P(1, -13, -140), "hand", P(13.6401, -7.5784), "off", P(14.8499, -3.5347)),
                    K(5, "rot", -55, "move", P(-5.8669, -10.8778), "lean", -3, "bob", 0, "feet", R("near", P(4, -3, -25), "far", P(12, -8, -30)), "coat", 45, "head", P(2, 1), "drop", P(-2, -4, -160), "hand", P(16.4082, -5.2902), "off", P(16.3826, -0.9943)),
                    K(6, "rot", -66.6667, "move", P(-8.5779, -8.5852), "lean", -2.3333, "bob", 0, "feet", R("near", P(1.6667, -1.6667, -16.6667), "far", P(10, -6.6667, -24.6667)), "coat", 44.6667, "head", P(1.3333, 0.6667), "drop", P(-5, 5, -180), "hand", P(16.2987, 2.3872), "off", P(12.5091, 9.7609)),
                    K(7, "rot", -78.3333, "move", P(-11.289, -6.2926), "lean", -1.6667, "bob", 0, "feet", R("near", P(-0.6667, -0.3333, -8.3333), "far", P(8, -5.3333, -19.3333)), "coat", 44.3333, "head", P(0.6667, 0.3333), "drop", P(-8, 14, -200), "hand", P(10.5168, 12.6202), "off", P(4.5378, 15.3207)),
                    K(8, "rot", -90, "move", P(-14, -4), "lean", -1, "bob", 0, "feet", R("near", P(-3, 1, 0), "far", P(6, -4, -14)), "coat", 44, "head", P(0, 0), "drop", P(-9, 13.5, -195), "hand", P(5.1588, 16.0571), "off", P(-0.4762, 16.5731)),
                    K(9, "rot", -83, "move", P(-18.9548, -5.3886), "lean", -1, "bob", 0, "feet", R("near", P(-4, 2, 0), "far", P(3, -1, -6)), "coat", 44, "head", P(1, 0), "drop", P(-10, 13, -190), "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(10, "rot", -86.5, "move", P(-19.9774, -4.6943), "lean", -1, "bob", 0, "feet", R("near", P(-4.5, 2.5, 0), "far", P(0.5, 1, -3)), "coat", 45, "head", P(0.5, 0), "drop", P(-10.5, 15, -185), "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(11, "rot", -90, "move", P(-21, -4), "lean", -1, "bob", 0, "feet", R("near", P(-5, 3, 0), "far", P(-2, 3, 0)), "coat", 46, "head", P(0, 0), "drop", P(-11, 17, -180), "hand", P(3.5, 17), "off", P(-3, 17)),
                }));


            add(source, "fall_slash", R("frames", 20,
                "side", new[]
                {
                    K(0, "rot", 0, "move", P(0, 0), "lean", 0, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "drop", P(12, -10, 0), "hand", P(8, 8), "off", P(9, 7)),
                    K(1, "rot", 0, "move", P(0, 0), "lean", -1.5, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(-1, 0), "drop", P(12.4, -7.6, 8), "hand", P(7, 7), "off", P(10, 5)),
                    K(2, "rot", 0, "move", P(0, 0), "lean", -3, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(-2, 0), "drop", P(12.8, -5.2, 16), "hand", P(6, 6), "off", P(11, 3)),
                    K(3, "rot", 0, "move", P(0, 0), "lean", -1.75, "bob", 3.5, "feet", R("near", P(-9.75, 0.75, 18.75), "far", P(3.25, 0.75, 18.75)), "coat", 1, "head", P(-1, 0.75), "drop", P(13.2, -2.8, 24), "hand", P(5.25, 8), "off", P(9.5, 5.75)),
                    K(4, "rot", 0, "move", P(0, 0), "lean", -0.5, "bob", 5, "feet", R("near", P(-10.5, 1.5, 37.5), "far", P(-0.5, 1.5, 37.5)), "coat", 2, "head", P(0, 1.5), "drop", P(13.6, -0.4, 32), "hand", P(4.5, 10), "off", P(8, 8.5)),
                    K(5, "rot", 0, "move", P(0, 0), "lean", 0.75, "bob", 6.5, "feet", R("near", P(-11.25, 2.25, 56.25), "far", P(-4.25, 2.25, 56.25)), "coat", 3, "head", P(1, 2.25), "drop", P(14, 2, 40), "hand", P(3.75, 12), "off", P(6.5, 11.25)),
                    K(6, "rot", 0, "move", P(0, 0), "lean", 2, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2, 3), "drop", P(14.6667, 7, 30), "hand", P(3, 14), "off", P(5, 14)),
                    K(7, "rot", 0.4, "move", P(0, 0), "lean", 2.4, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2.2, 3.2), "drop", P(15.3333, 12, 20), "hand", P(3.0205, 14.1228), "off", P(4.7003, 14.2068)),
                    K(8, "rot", 0.8, "move", P(0, 0), "lean", 2.8, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2.4, 3.4), "drop", P(16, 17, 10), "hand", P(3.079, 14.4738), "off", P(3.8109, 14.7605)),
                    K(9, "rot", 1.2, "move", P(0, 0), "lean", 3.2, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2.6, 3.6), "drop", P(18.5, 17, 9.25), "hand", P(3.1374, 14.8247), "off", P(2.8825, 15.2548)),
                    K(10, "rot", 1.6, "move", P(0, 0), "lean", 3.6, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2.8, 3.8), "drop", P(21, 17, 8.5), "hand", P(3.1959, 15.1756), "off", P(1.9284, 15.687)),
                    K(11, "rot", 2, "move", P(0, 0), "lean", 4, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(3, 4), "drop", P(23.5, 17, 7.75), "hand", P(3.2544, 15.5264), "off", P(0.9616, 16.0566)),
                    K(12, "rot", 15.3333, "move", P(-0.6667, -4), "lean", 4, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2.6667, 3.3333), "drop", P(26, 17, 7), "hand", P(3.9453, 15.5369), "off", P(0.6496, 16.0358)),
                    K(13, "rot", 28.6667, "move", P(-1.3333, -8), "lean", 4, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2.3333, 2.6667), "drop", P(28.5, 17, 6.25), "hand", P(4.2575, 15.819), "off", P(-0.0889, 16.3035)),
                    K(14, "rot", 42, "move", P(-2, -12), "lean", 4, "bob", 8, "feet", R("near", P(-12, 3, 75), "far", P(-8, 3, 75)), "coat", 4, "head", P(2, 2), "drop", P(31, 17, 5.5), "hand", P(4.1692, 16.3049), "off", P(-1.2351, 16.6824)),
                    K(15, "rot", 66, "move", P(-10, -16), "lean", 3, "bob", 4.5, "feet", R("near", P(-8.5, 1.5, 37.5), "far", P(-2.5, 1.5, 37.5)), "coat", 4, "head", P(1, 1.5), "drop", P(33.5, 17, 4.75), "hand", P(3.6817, 16.8482), "off", P(-2.7996, 16.9324)),
                    K(16, "rot", 90, "move", P(-18, -20), "lean", 2, "bob", 1, "feet", R("near", P(-5, 0, 0), "far", P(3, 0, 0)), "coat", 4, "head", P(0, 1), "drop", P(36, 17, 4), "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(17, "rot", 84, "move", P(-18, -22), "lean", 2, "bob", 1, "feet", R("near", P(-5, 0, 0), "far", P(3, 0, 0)), "coat", 4, "head", P(0, 1), "drop", P(36, 17, 4), "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(18, "rot", 87, "move", P(-18, -21), "lean", 2, "bob", 1, "feet", R("near", P(-5, 0, 0), "far", P(3, 0, 0)), "coat", 4, "head", P(0, 1), "drop", P(36, 17, 4), "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(19, "rot", 90, "move", P(-18, -20), "lean", 2, "bob", 1, "feet", R("near", P(-5, 0, 0), "far", P(3, 0, 0)), "coat", 4, "head", P(0, 1), "drop", P(36, 17, 4), "hand", P(3.5, 17), "off", P(-3, 17)),
                }));


            add(source, "fall_flip", R("frames", 14,
                "side", new[]
                {
                    K(0, "rot", 0, "move", P(0, 0), "lean", 0, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 40, "head", P(0, 0), "drop", P(12, -10, 0), "hand", P(8, 8), "off", P(9, 7)),
                    K(1, "rot", -20, "move", P(6.6224, -6.7571), "lean", 0, "bob", 0, "feet", R("near", P(-10.25, -1.5, -7.5), "far", P(8.5, -2, 7.5)), "coat", 40, "head", P(0, 0), "drop", P(7.5, -19.5, -50), "hand", P(8.75, 3.25), "off", P(4.5, 2.75)),
                    K(2, "rot", -40, "move", P(12.6874, -17.1619), "lean", 0, "bob", 0, "feet", R("near", P(-11.5, -3, -15), "far", P(10, -4, 15)), "coat", 40, "head", P(0, 0), "drop", P(3, -29, -100), "hand", P(9.5, -1.5), "off", P(0, -1.5)),
                    K(3, "rot", -70, "move", P(19.1387, -35.1012), "lean", 0, "bob", 0, "feet", R("near", P(-12.75, -4.5, -22.5), "far", P(11.5, -6, 22.5)), "coat", 40, "head", P(0, 0), "drop", P(-1.5, -38.5, -150), "hand", P(10.25, -6.25), "off", P(-4.5, -5.75)),
                    K(4, "rot", -100, "move", P(18.5861, -57.3006), "lean", 0, "bob", 0, "feet", R("near", P(-14, -6, -30), "far", P(13, -8, 30)), "coat", 40, "head", P(0, 0), "drop", P(-6, -48, -200), "hand", P(11, -11), "off", P(-9, -10)),
                    K(5, "rot", -135, "move", P(8.4558, -75.9706), "lean", 0, "bob", 0, "feet", R("near", P(-14, -6, -30), "far", P(13, -8, 30)), "coat", 40, "head", P(0, 0), "drop", P(-3.2, -35, -232), "hand", P(11.9661, -10.1558), "off", P(-10.0767, -9.3504)),
                    K(6, "rot", -170, "move", P(-10.8817, -88.5023), "lean", 0, "bob", 0, "feet", R("near", P(-14, -6, -30), "far", P(13, -8, 30)), "coat", 40, "head", P(0, 0), "drop", P(-0.4, -22, -264), "hand", P(14.625, -6.4954), "off", P(-13.1771, -5.8015)),
                    K(7, "rot", -200, "move", P(-30.6224, -82.2429), "lean", 0, "bob", 0, "feet", R("near", P(-14, -6, -30), "far", P(13, -8, 30)), "coat", 40, "head", P(0, 0), "drop", P(2.4, -9, -296), "hand", P(16.241, 1.5013), "off", P(-14.7521, 2.9737)),
                    K(8, "rot", -230, "move", P(-49.1246, -67.8799), "lean", 0, "bob", 0, "feet", R("near", P(-14, -6, -30), "far", P(13, -8, 30)), "coat", 40, "head", P(0, 0), "drop", P(5.2, 4, -328), "hand", P(12.7357, 10.6752), "off", P(-10.6428, 11.5422)),
                    K(9, "rot", -250, "move", P(-59.1387, -46.8988), "lean", 0, "bob", 0, "feet", R("near", P(-14, -6, -30), "far", P(13, -8, 30)), "coat", 40, "head", P(0, 0), "drop", P(8, 17, -360), "hand", P(7.7388, 15.0529), "off", P(-6.3435, 15.0705)),
                    K(10, "rot", -270, "move", P(-66, -24), "lean", 0, "bob", 0, "feet", R("near", P(-12, -3.3333, -20), "far", P(9.6667, -4.6667, 20)), "coat", 30, "head", P(0, 0), "drop", P(8, 17, -360), "hand", P(4.342, 16.5053), "off", P(-3.2291, 16.1397)),
                    K(11, "rot", -278, "move", P(-67.5431, -24.7664), "lean", 0, "bob", 0, "feet", R("near", P(-10, -0.6667, -10), "far", P(6.3333, -1.3333, 10)), "coat", 20, "head", P(0, 0), "drop", P(8, 17, -360), "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(12, "rot", -274, "move", P(-68.3455, -21.3927), "lean", 0, "bob", 0, "feet", R("near", P(-8, 2, 0), "far", P(3, 2, 0)), "coat", 10, "head", P(0, 0), "drop", P(8, 17, -360), "hand", P(3.5, 17), "off", P(-3, 17)),
                    K(13, "rot", -270, "move", P(-69, -18), "lean", 0, "bob", 0, "feet", R("near", P(-8, 2, 0), "far", P(3, 2, 0)), "coat", 10, "head", P(0, 0), "drop", P(8, 17, -360), "hand", P(3.5, 17), "off", P(-3, 17)),
                }));


            add(source, "throw", R("frames", 12,
                "side", new[]
                {
                    K(0, "arm", P(80, 60, 0), "out", P(16, 4, 0), "turn", P(0, 0), "off", P(9, 5), "lean", 1, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0), "chest", 0),
                    K(3, "arm", P(172, 24, 0), "out", P(30, 14, 0), "turn", P(0, 0), "off", P(13, -1), "lean", -4, "bob", -3, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(-1, 0)),
                    K(5, "arm", P(272, 30, 0), "out", P(22, 8, 0), "turn", P(0, 0), "off", P(8, 4), "lean", 3, "bob", -2, "feet", R("near", P(-14, 0, 12), "far", P(12, 0, 0)), "coat", 14, "head", P(1, 0)),
                    K(6, "empty", true),
                    K(7, "arm", P(384, 12, 0), "out", P(6, -12, 0), "turn", P(0, 0), "off", P(-4, 9), "lean", 7, "bob", 0, "feet", R("near", P(-14, 0, 12), "far", P(12, 0, 0)), "coat", 18, "head", P(1, 1)),
                    K(11, "arm", P(440, 60, 0), "out", P(16, 4, 0), "turn", P(0, 0), "off", P(9, 5), "lean", 1, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "coat", 0, "head", P(0, 0)),
                }));


            add(source, "reload_long", R("frames", 16,
                "side", new[]
                {
                    K(0, "carry", 8, "low", 1, "lean", 2, "bob", -2, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "head", P(0, 0), "off", P(12, 3), "kick", 0),
                    K(1, "carry", 8, "low", 1),
                    K(2, "carry", -10, "low", 3, "head", P(0, 0)),
                    K(3, "carry", -24, "head", P(1, 1), "off", P(2, 12)),
                    K(4, "mag", true),
                    K(5, "off", P(3, 12)),
                    K(8, "off", P(12, 9)),
                    K(9, "kick", 0),
                    K(10, "off", P(12, 6), "mag", false, "kick", 1.5),
                    K(11, "off", P(12, 9), "kick", 0),
                    K(12, "carry", -24, "head", P(1, 1)),
                    K(13, "carry", -10, "low", 3, "head", P(0, 0)),
                    K(14, "carry", 8, "low", 1),
                    K(15, "off", P(12, 3)),
                },
                "front", new[]
                {
                    K(0, "bob", 0, "low", 1, "head", P(0, 0), "off", P(-2, 9), "kick", 0),
                    K(1, "low", 1),
                    K(2, "low", 3, "head", P(0, 0)),
                    K(3, "head", P(0, 1), "off", P(3, 13)),
                    K(4, "mag", true),
                    K(5, "off", P(2, 14)),
                    K(8, "off", P(-3, 14)),
                    K(9, "kick", 0),
                    K(10, "off", P(-3, 11), "mag", false, "kick", 1.5),
                    K(11, "off", P(-3, 13), "kick", 0),
                    K(12, "head", P(0, 1)),
                    K(13, "low", 3, "head", P(0, 0)),
                    K(14, "low", 1),
                    K(15, "off", P(-2, 9)),
                },
                "back", new[]
                {
                    K(0, "bob", 0, "low", 0, "off", P(-2, 9), "kick", 0),
                    K(3, "off", P(3, 13)),
                    K(4, "mag", true),
                    K(5, "off", P(2, 14)),
                    K(8, "off", P(-3, 14)),
                    K(9, "kick", 0),
                    K(10, "off", P(-3, 11), "mag", false, "kick", 1.5),
                    K(11, "off", P(-3, 13), "kick", 0),
                    K(15, "off", P(-2, 9)),
                }));

            object[][] reloadHandFront =
            {
                K(0, "off", P(-3, 9)),
                K(3, "off", P(2, 13)),
                K(4, "mag", true),
                K(5, "off", P(1, 14)),
                K(8, "off", P(-4, 13)),
                K(9, "mag", false),
                K(11, "off", P(-3, 9)),
            };
            add(source, "reload_hand", R("frames", 12,
                "side", new[]
                {
                    K(0, "carry", 0, "reach", 16.5, "bob", -2, "lean", 1, "feet", R("near", P(-6, 0, 0), "far", P(5, 0, 0)), "off", P(11, 6)),
                    K(3, "carry", -20, "reach", 12, "off", P(2, 12)),
                    K(4, "mag", true),
                    K(5, "off", P(3, 12)),
                    K(8, "off", P(11, 8)),
                    K(9, "carry", -20, "reach", 12, "off", P(11, 6), "mag", false),
                    K(11, "carry", 0, "reach", 16.5, "off", P(11, 7)),
                },
                "front", reloadHandFront,
                "back", reloadHandFront));


            add(source, "search", R("frames", 12, "loop", true,
                "side", new[]
                {
                    K(0, "hand", P(12, 9), "off", P(10, 10), "empty", true, "bob", 10, "lean", 6, "head", P(2, 2), "coat", 12, "low", 0, "feet", R("near", P(-13, 1, 62), "far", P(9, 0, 0))),
                    K(1, "hand", P(11, 11), "off", P(11, 8)),
                    K(2, "hand", P(10.5, 12), "off", P(11.5, 7)),
                    K(3, "hand", P(10.5, 12), "off", P(11.5, 7)),
                    K(4, "hand", P(11, 11), "off", P(11, 8)),
                    K(5, "hand", P(12, 9), "off", P(10, 10)),
                    K(6, "hand", P(13, 7), "off", P(9, 12)),
                    K(7, "hand", P(13.5, 6), "off", P(8.5, 13)),
                    K(8, "hand", P(13.5, 6), "off", P(8.5, 13)),
                    K(9, "hand", P(13, 7), "off", P(9, 12)),
                    K(10, "hand", P(12, 9), "off", P(10, 10)),
                    K(11, "hand", P(12, 9), "off", P(10, 10)),
                },
                "front", new[]
                {
                    K(0, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, 2), "empty", true, "kneel", true),
                    K(1, "hand", P(0.5, 13, -1.2, 6.2), "off", P(-2.5, 9, 1.2, 6.2), "bob", 7, "head", P(1, 2)),
                    K(2, "hand", P(0, 14, -1.2, 6.2), "off", P(-3, 8, 1.2, 6.2), "bob", 7, "head", P(1, 2)),
                    K(3, "hand", P(0, 14, -1.2, 6.2), "off", P(-3, 8, 1.2, 6.2), "bob", 7, "head", P(1, 2)),
                    K(4, "hand", P(0.5, 13, -1.2, 6.2), "off", P(-2.5, 9, 1.2, 6.2), "bob", 7, "head", P(1, 2)),
                    K(5, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, 2)),
                    K(6, "hand", P(2.5, 9, -1.2, 6.2), "off", P(-0.5, 13, 1.2, 6.2), "bob", 6, "head", P(-1, 2)),
                    K(7, "hand", P(3, 8, -1.2, 6.2), "off", P(0, 14, 1.2, 6.2), "bob", 6, "head", P(-1, 2)),
                    K(8, "hand", P(3, 8, -1.2, 6.2), "off", P(0, 14, 1.2, 6.2), "bob", 6, "head", P(-1, 2)),
                    K(9, "hand", P(2.5, 9, -1.2, 6.2), "off", P(-0.5, 13, 1.2, 6.2), "bob", 6, "head", P(-1, 2)),
                    K(10, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, 2)),
                    K(11, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, 2)),
                },
                "back", new[]
                {
                    K(0, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, -1), "empty", true, "kneel", true),
                    K(1, "hand", P(0.5, 13, -1.2, 6.2), "off", P(-2.5, 9, 1.2, 6.2), "bob", 7, "head", P(1, -1)),
                    K(2, "hand", P(0, 14, -1.2, 6.2), "off", P(-3, 8, 1.2, 6.2), "bob", 7, "head", P(1, -1)),
                    K(3, "hand", P(0, 14, -1.2, 6.2), "off", P(-3, 8, 1.2, 6.2), "bob", 7, "head", P(1, -1)),
                    K(4, "hand", P(0.5, 13, -1.2, 6.2), "off", P(-2.5, 9, 1.2, 6.2), "bob", 7, "head", P(1, -1)),
                    K(5, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, -1)),
                    K(6, "hand", P(2.5, 9, -1.2, 6.2), "off", P(-0.5, 13, 1.2, 6.2), "bob", 6, "head", P(-1, -1)),
                    K(7, "hand", P(3, 8, -1.2, 6.2), "off", P(0, 14, 1.2, 6.2), "bob", 6, "head", P(-1, -1)),
                    K(8, "hand", P(3, 8, -1.2, 6.2), "off", P(0, 14, 1.2, 6.2), "bob", 6, "head", P(-1, -1)),
                    K(9, "hand", P(2.5, 9, -1.2, 6.2), "off", P(-0.5, 13, 1.2, 6.2), "bob", 6, "head", P(-1, -1)),
                    K(10, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, -1)),
                    K(11, "hand", P(1.5, 11, -1.2, 6.2), "off", P(-1.5, 11, 1.2, 6.2), "bob", 6, "head", P(0, -1)),
                }));
        }


        private static object[][] Hugging(object[][] keys, params object[] pose)
        {
            var all = new object[keys.Length][];
            for (int i = 0; i < keys.Length; i++)
            {
                var one = new Row((Row)keys[i][1]);
                one.Remove("carry");
                one.Remove("low");
                foreach (KeyValuePair<string, object> kv in R(pose)) one[kv.Key] = kv.Value;
                all[i] = new[] { keys[i][0], one };
            }
            return all;
        }

        private static object[] K(int frame, params object[] pose) { return new object[] { frame, R(pose) }; }

        private static Row R(params object[] pairs) { return OwnBodies.R(pairs); }
        private static double[] P(params double[] v) { return v; }
    }
}
