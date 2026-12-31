using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnLooks
    {

        internal static readonly string[] Outfits = { "jacket", "satchel" };
        internal static readonly string[] Hairs = { "messy", "short", "ponytail", "bob" };

        internal static void Register(string source, Func<string, object> lookup)
        {
            var look = (Action<string, string, Row>)lookup("register_look");
            look(source, Outfits[0], Outfit("a", null));
            look(source, Outfits[1], Outfit("b", Satchel()));
            for (int i = 0; i < Hairs.Length; i++)
                look(source, Hairs[i], R("slot", "hair", "name", "nightrun.look.row_hair",
                    "m", HairPictures("m", i), "f", HairPictures("f", i),

                    "parts", R("back", R("head", R("src", "front_back", "poly", P(84, 2, 110, 2, 109, 25, 104, 27, 103, 29, 93, 29, 91, 27, 86, 25), "a", P(97.5, 28), "dark", true)))));
        }

        private static Row Outfit(string letter, Row parts)
        {
            Row row = R("slot", "outfit", "name", "nightrun.look.row_outfit", "m", Pictures("m_" + letter), "f", Pictures("f_" + letter));
            if (parts != null) row["parts"] = parts;
            return row;
        }

        private static Row Pictures(string name)
        {
            string at = "nr_hero_" + name + "_";
            string arms = "nr_near_arms_" + name[0] + "_";
            return R("side", at + "side", "front_back", at + "front_back", "step_front", at + "step_front", "step_back", at + "step_back",
                "shoulder", "nr_near_body_" + name, "shoulder_arms", new object[] { arms + "long", arms + "pistol", arms + "dual" });
        }

        private static Row HairPictures(string sex, int n)
        {
            string at = "nr_hero_" + sex + "_hair" + n + "_";
            return R("side", at + "side", "front_back", at + "front_back", "step_front", at + "step_front", "shoulder", "nr_near_hair_" + sex + "_" + Hairs[n]);
        }

        private const string Strap = "#5c403a", Band = "#7a5747";


        private static Row Satchel()
        {
            Row side = R(
                "torso", R("src", "side", "poly", P(84, 28, 92, 28, 92, 34, 103, 35, 103, 45, 87, 45, 87, 39, 84, 39), "a", P(95, 45), "dark", true,
                    "fill", new object[] { Fill(87, 28, 102, 35, "vest"), Fill(99, 33, 101, 35, Strap), Fill(100, 31, 102, 33, Strap), Fill(101, 29, 103, 31, Strap),
                        Fill(88, 29, 90, 33, Band), Fill(87, 33, 89, 39, Band) }),
                "bag", R("src", "side", "poly", P(140, 38, 144, 37, 152, 38, 153, 40, 153, 49, 140, 49), "a", P(147, 38), "dark", true),
                "pad", R("src", "side", "poly", Box(0, 0, 1, 1), "a", P(40, 49.5),
                    "fill", new object[] { Fill(40, 47, 44, 52, "#747275"), Fill(41, 47, 43, 50, "#9b9895"), Fill(39, 51, 44, 52, "#463f49") }),
                "boot", R("src", "side", "poly", Box(165, 54, 176, 62), "a", P(168, 57), "dark", true));

            Row front = R(
                "torso", R("src", "front_back", "poly", P(24, 27, 41, 27, 41, 38, 42, 43, 25, 43, 25, 36, 24, 33), "a", P(34, 44.5), "dark", true),
                "bag", R("src", "front_back", "poly", P(16, 35, 25, 34, 25, 47, 17, 47), "a", P(23, 36), "dark", true));
            foreach (string s in new[] { "L", "R" })
                front["pad" + s] = R("src", "step_front", "poly", Box(0, 0, 1, 1), "a", P(28.5, 48), "dark", true, "mirror", s == "R",
                    "fill", new object[] { Fill(26, 46, 31, 50, "#747275"), Fill(27, 46, 29, 48, "#9b9895"), Fill(25, 50, 32, 51, "#463f49") });

            Row back = R(
                "torso", R("src", "front_back", "poly", P(89, 27, 105, 27, 105, 43, 88, 43, 89, 33), "a", P(96.5, 44.5), "dark", true, "fill", new object[] { Fill(92, 25, 104, 28, "vest") }),
                "bag", R("src", "front_back", "poly", P(105, 35, 112, 36, 112, 47, 104, 47, 104, 39), "a", P(106, 37), "dark", true));
            Both(back, "leg", R("poly", Box(25, 41, 32, 54), "a", P(28.5, 42), "b", P(28.5, 54)));
            Both(back, "bootg", R("poly", Box(25, 54, 32, 62), "a", P(28.5, 54)));
            Both(back, "bootl", R("poly", Box(25, 54, 32, 60), "a", P(28.5, 54)));
            return R("side", side, "front", front, "back", back);
        }


        private static void Both(Row all, string name, Row part)
        {
            foreach (string s in new[] { "L", "R" }) all[name + s] = new Row(part) { { "src", "step_back" }, { "dark", true }, { "mirror", s == "R" } };
        }

        private static Row R(params object[] pairs) { return OwnBodies.R(pairs); }
        private static double[] P(params double[] v) { return v; }
        private static double[] Box(double x0, double y0, double x1, double y1) { return new[] { x0, y0, x1, y0, x1, y1, x0, y1 }; }
        private static object[] Fill(int x0, int y0, int x1, int y1, string color) { return new object[] { x0, y0, x1, y1, color }; }
    }
}
