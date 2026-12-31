using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnBodies
    {
        internal static void Register(string source, Func<string, object> lookup)
        {
            var skeleton = (Action<string, string, Row>)lookup("register_skeleton");
            var body = (Action<string, string, Row>)lookup("register_body");

            skeleton(source, "man", R(
                "limbs", R(
                    "side", R(
                        "far", SideLeg(1.5), "near", SideLeg(-1),
                        "arm_far", SideArm(4, -12), "arm_near", SideArm(-2, -14)),
                    "front", R(
                        "left", Leg("L", -4, 13, "near"), "right", Leg("R", 4, 13, "far"),
                        "arm_left", Arm("L", -8, 1, "arm_near"), "arm_right", Arm("R", 8, -1, "arm_far")),
                    "back", R(
                        "left", Leg("L", -4, 11, "far"), "right", Leg("R", 4, 11, "near"),
                        "arm_left", Arm("L", -7.5, -1, "arm_far"), "arm_right", Arm("R", 6.5, 1, "arm_near"))),
                "fixed", R(
                    "side", R("pelvis", R("upper", false), "torso", R(), "bag", R("at", P(-7, -9), "swing", 0.4), "head", R("at", P(2, -17), "head", true)),
                    "front", Trunk(), "back", Trunk()),
                "order", R(
                    "side", new object[] { new object[] { "far", 66 }, new object[] { "arm_far", 72 }, "near pelvis", "skirt", "torso", "bag", "head", "hands" },
                    "front", new object[] { "hands_behind", "left|right", "skirt", "torso", "bag", "head", "hands" },
                    "back", new object[] { "hands_behind", "left|right", "skirt", "torso", "bag", "head", "hands" }),
                "hold", R(
                    "side", R("main", "arm_near", "off", "arm_far", "butt", P(5, -1.5)),
                    "front", R("main", "arm_left", "off", "arm_right", "butt", P(-2, -9), "shift", -2),
                    "back", R("main", "arm_right", "off", "arm_left", "butt", P(12, -12), "shift", 1)),
                "skirt", R("side", P(-7, 5, -3, -10, 7, 12, 0), "front", P(-7, 7, -1, -10, 10, 14, 0), "back", P(-7, 7, -1, -10, 10, 14, 2)),
                "colors", R(
                    "side", R("sleeve", "uarm", "pants", "thigh", "shin", "shin", "skin", "farm", "vest", new object[] { "torso", P(26, 36, 38, 36, 38, 43, 26, 43) }),
                    "front", R("sleeve", "uarmL", "pants", "legL", "skin", "farmL"),
                    "back", R("sleeve", "uarmL", "pants", "legL", "skin", "farmL", "vest", new object[] { "torso", P(92, 31, 103, 31, 103, 40, 92, 40) })),
                "motions", OwnMotions.Slots(source)));

            body(source, "man", R(
                "like", source + ":man", "skeleton", source + ":man", "scale", 100,
                "side", "nr_man_side", "front_back", "nr_man_front_back", "step_front", "nr_man_step_front", "step_back", "nr_man_step_back",
                "kneel_front", "nr_man_kneel_front", "kneel_back", "nr_man_kneel_back",
                "parts", R(
                    "side", R(
                        "head", R("src", "side", "poly", Box(20, 5, 46, 28), "a", P(33, 28), "dark", true),
                        "torso", R("src", "side", "poly", P(16, 28, 27, 28, 28, 34, 39, 35, 39, 45, 25, 45, 24, 47, 16, 47), "a", P(31, 45), "dark", true, "fill", Fill(24, 28, 38, 35, "vest")),
                        "pelvis", R("src", "side", "poly", Box(0, 0, 1, 1), "a", P(31, 45), "fill", Fill(28, 44, 37, 48, "pants")),
                        "thigh", R("src", "side", "poly", P(24, 45, 31, 47, 21, 56, 14, 50), "a", P(28, 46.5), "b", P(19.5, 51.5), "soft", "pants"),
                        "shin", R("src", "side", "poly", P(19, 48, 24, 53, 14, 58, 10, 53), "a", P(20, 51.5), "b", P(12.5, 55), "soft", "shin"),
                        "boot", R("src", "side", "poly", Box(37, 56, 48, 62), "a", P(40, 57), "dark", true),
                        "uarm", R("src", "side", "poly", Box(28, 28, 38, 35), "a", P(30, 31.5), "b", P(37, 31.5), "soft", "sleeve"),
                        "farm", R("src", "side", "poly", Box(38, 28, 56, 35), "a", P(41, 31.5), "b", P(52, 31.5), "dark", true)),
                    "front", With(Legs("step_front", R("poly", Box(25, 43, 32, 53), "a", P(28.5, 43), "b", P(28.5, 53)), true, R("poly", Box(33, 55, 40, 62), "a", P(36.5, 55)), false, R("poly", Box(26, 53, 32, 58), "a", P(29, 53)), true),
                        "head", R("src", "step_front", "poly", P(22, 3, 43, 3, 43, 23, 40, 26, 36, 29, 34, 29, 34, 27, 30, 27, 30, 29, 28, 28, 24, 25, 22, 23), "a", P(32, 28), "dark", true),
                        "torso", R("src", "front_back", "poly", P(24, 25, 41, 25, 41, 33, 42, 36, 42, 43, 26, 43, 25, 47, 19, 47, 19, 40, 21, 40, 21, 35, 24, 33), "a", P(33, 45), "dark", true),
                        "uarmL", Cut(Box(15, 26, 24, 33), 24, 29, 16, 29.5), "farmL", Cut(Box(2, 26, 16, 35), 15, 30, 6, 31),
                        "uarmR", Cut(Box(42, 26, 50, 33), 42, 29, 49, 29.5), "farmR", Cut(Box(49, 26, 62, 34), 50, 30, 58, 30.5)),
                    "back", With(Legs("step_back", R("poly", Box(25, 43, 32, 55), "a", P(28.5, 43), "b", P(28.5, 55)), true, R("poly", Box(24, 55, 32, 62), "a", P(28.5, 55)), true, R("poly", Box(33, 51, 40, 59), "a", P(36.5, 51)), false),
                        "head", R("src", "front_back", "poly", P(84, 2, 110, 2, 109, 25, 104, 27, 103, 29, 93, 29, 91, 27, 86, 25), "a", P(97.5, 28), "dark", true),
                        "torso", R("src", "front_back", "poly", P(89, 27, 105, 27, 106, 33, 107, 36, 109, 41, 109, 46, 107, 46, 107, 43, 88, 43, 87, 41, 87, 36, 89, 33), "a", P(97.5, 45), "dark", true, "fill", Fill(91, 25, 104, 29, "vest")),
                        "uarmL", Cut(Box(80, 25, 90, 33), 89, 29, 81, 29.5), "farmL", Cut(Box(66, 27, 81, 34), 80, 30, 70.5, 30.5),
                        "uarmR", Cut(Box(104, 25, 114, 33), 105, 29, 113, 29.5), "farmR", Cut(Box(113, 26, 128, 35), 114, 30, 123.5, 31)))));


            foreach (string who in Folk) body(source, who, Pictures(source + ":man", who));

            body(source, "camp_watch", Carrying(source, "camp_watch", "lantern", P(3, 1)));
            body(source, "camp_parts", Carrying(source, "camp_parts", "gear", P(5, 10)));
            body(source, "camp_vendor1", Carrying(source, "camp_vendor1", "cup", P(1, 9)));
            body(source, "camp_vendor2", With(Carrying(source, "camp_vendor2", "tray", null), "motions", R("idle_long", source + ":carry_idle", "walk_long", source + ":carry_walk")));

            body(source, "ledger", With(Pictures(source + ":man", "ledger"), "colors", R("sleeve", "#66212b", "pants", "#36353b", "shin", "#36353b")));
            body(source, "thief_gun", With(Pictures(source + ":man", "thief_gun"), "colors", R("skirt", "#757d91")));

            body(source, "cartel", With(Pictures(source + ":man", "cartel"), "kneel_front", "nr_cartel_kneel_front", "kneel_back", "nr_cartel_kneel_back"));

            body(source, "porter", R("like", source + ":thief", "motions", R("idle_long", source + ":carry_idle", "walk_long", source + ":carry_walk")));
        }

        private static readonly string[] Folk = { "thief", "scav", "merc", "merc_plate", "camp_owner", "camp_barter" };

        private static Row Pictures(string like, string who)
        {
            string at = "nr_" + who + "_";
            return R("like", like, "side", at + "side", "front_back", at + "front_back", "step_front", at + "step_front", "step_back", at + "step_back");
        }

        private static Row Carrying(string source, string who, string prop, double[] grip)
        {
            Row r = With(Pictures(source + ":man", who), "carry", "nr_camp_prop_" + prop);
            return grip == null ? r : With(r, "carry_grip", grip);
        }

        private static Row SideLeg(double x)
        {
            return R("from", P(x, 0), "parts", new[] { "thigh", "shin" }, "bones", P(10, 9), "joints", P(3.4, 2.7), "colors", new[] { "pants", "shin" },
                "rest", P(0, 15), "end", new[] { "boot" }, "pad", "pad", "bend", -1, "root_on_top", true);
        }

        private static Row SideArm(double x, double y)
        {
            return R("from", P(x, y), "parts", new[] { "uarm", "farm" }, "bones", P(8, 9), "joints", P(2.6, 2.6), "colors", new[] { "sleeve", "sleeve" }, "upper", true, "root_on_top", true);
        }

        private static Row Leg(string side, double x, double lifted, string like)
        {
            return R("from", P(x, 2), "parts", new[] { "leg" + side }, "joints", P(3.2), "colors", new[] { "pants" }, "middle", 3.4,
                "rest", P(0, 13), "rest_up", P(0, lifted), "end", new[] { "bootg" + side, "bootl" + side }, "pad", "pad" + side, "like", like);
        }

        private static Row Arm(string side, double x, int bend, string like)
        {
            return R("from", P(x, -13), "parts", new[] { "uarm" + side, "farm" + side }, "bones", P(7, 8.5), "joints", P(2.6, 2.5), "colors", new[] { "sleeve", "sleeve" }, "upper", true, "bend", bend, "like", like);
        }

        private static Row Trunk() { return R("torso", R("at", P(0, 3)), "bag", R("at", P(-11, -6), "swing", 1), "head", R("at", P(0, -14), "head", true)); }


        private static Row Cut(double[] poly, double ax, double ay, double bx, double by) { return R("src", "front_back", "poly", poly, "a", P(ax, ay), "b", P(bx, by), "dark", true); }


        private static Row Legs(string src, Row leg, bool legLeft, Row planted, bool plantedLeft, Row lifted, bool liftedLeft)
        {
            var all = new Row();
            Both(all, "leg", src, leg, legLeft); Both(all, "bootg", src, planted, plantedLeft); Both(all, "bootl", src, lifted, liftedLeft);
            return all;
        }

        private static void Both(Row all, string name, string src, Row part, bool left)
        {
            foreach (bool l in new[] { true, false }) all[name + (l ? "L" : "R")] = new Row(part) { { "src", src }, { "dark", true }, { "mirror", l != left } };
        }

        private static Row With(Row row, params object[] pairs) { foreach (KeyValuePair<string, object> kv in R(pairs)) row[kv.Key] = kv.Value; return row; }

        internal static Row R(params object[] pairs)
        {
            var d = new Row();
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }
        internal static double[] P(params double[] v) { return v; }
        private static double[] Box(double x0, double y0, double x1, double y1) { return new[] { x0, y0, x1, y0, x1, y1, x0, y1 }; }
        private static object[] Fill(int x0, int y0, int x1, int y1, string color) { return new object[] { new object[] { x0, y0, x1, y1, color } }; }
    }
}
