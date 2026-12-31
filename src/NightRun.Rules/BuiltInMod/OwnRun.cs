using System;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunBuiltIn
{





    internal static class OwnRun
    {
        private const int Frames = 16, Step = Frames / 2;


        private static readonly double[][] Side =
        {
            P(0, 0, 0), P(-13, 0, 20), P(-14, -5, 50), P(-13.5, -9, 65), P(-11.5, -11, 65), P(-8.5, -11, 58), P(-5, -10.5, 48), P(-1.5, -10.5, 36),
            P(2, -10, 22), P(5.5, -9.5, 10), P(8.5, -9, 0), P(11, -8, -6), P(13, -6.5, -10), P(14, -5, -12), P(14, -3, -8), P(13, 0, 0),
        };
        private static readonly double[][] Front =
        {
            P(-7, 0), P(-11, 1), P(-12, 1), P(-12, 1), P(-12, 1), P(-11.5, 1), P(-10.5, 1), P(-9.5, 1),
            P(-8, 1), P(-6, 1), P(-4, 1), P(-2, 1), P(0, 1), P(2, 1), P(4, 1), P(6, 0),
        };
        private static readonly double[][] Back =
        {
            P(5, 0), P(6, 1), P(4, 1), P(2, 1), P(0, 1), P(-2, 1), P(-4, 1), P(-5.5, 1),
            P(-6.5, 1), P(-7.5, 1), P(-8.5, 1), P(-9, 1), P(-9.5, 1), P(-10, 1), P(-10, 1), P(-8, 0),
        };
        private static readonly double[] Bob = { 1.6, 0.8, -0.6, -3.4, -4.6, -3.2, 0.2, 1.2 };


        internal static Row Motion(Func<double, object[]> side, Func<double, object[]> front, Func<double, object[]> back)
        {
            return R("frames", Frames, "loop", true,
                "side", Keys(side, (f, swing) => R("bob", Bob[f % Step], "lean", 4, "head", P(2, 0), "coat", 26 + 8 * Math.Cos(2 * Math.PI * f / Step),
                    "feet", R("near", Side[f], "far", Side[(f + Step) % Frames]))),
                "front", Keys(front, (f, swing) => Upright(Front, f, swing)),
                "back", Keys(back, (f, swing) => Upright(Back, f, swing)));
        }

        private static Row Upright(double[][] feet, int f, double swing)
        {
            double[] left = feet[f], right = feet[(f + Step) % Frames];
            return R("bob", Bob[f % Step] * 0.8, "lean", -swing, "coat", 7 * swing,
                "feet", R("left", P(-Apart(left), left[0], left[1]), "right", P(Apart(right), right[0], right[1])));
        }


        private static double Apart(double[] foot) { return foot[1] > 0 ? 4.2 : 3.6; }

        private static object[][] Keys(Func<double, object[]> hold, Func<int, double, Row> body)
        {
            var all = new object[Frames][];
            for (int f = 0; f < Frames; f++)
            {
                double swing = Math.Cos(2 * Math.PI * (f + 1) / Frames);
                Row pose = body(f, swing);
                foreach (var kv in R(hold(swing))) pose[kv.Key] = kv.Value;
                all[f] = new object[] { f, pose };
            }
            return all;
        }

        private static Row R(params object[] pairs) { return OwnBodies.R(pairs); }
        private static double[] P(params double[] v) { return v; }
    }
}
