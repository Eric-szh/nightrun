using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;






    internal static partial class OwnBeasts
    {
        private const double Ground = 20;


        private struct Rat
        {
            public readonly string Fur; public readonly double K, X, Y;
            public Rat(string fur, double k, double x, double y) { Fur = fur; K = k; X = x; Y = y; }
        }

        private static Rat Small(string fur, double x, double y) { return new Rat(fur, PackK, x, y); }

        internal static void Register(string source, Func<string, object> lookup)
        {
            var to = new Target
            {
                Source = source,
                Skeleton = (Action<string, string, Row>)lookup("register_skeleton"),
                Body = (Action<string, string, Row>)lookup("register_body"),
                Motion = (Action<string, string, Row>)lookup("register_motion"),
            };
            Single(to, "rat", 1, RatParts());
            Single(to, "rat_meat", MeatK, RatMeatParts());

            Pack(to, "pack_s", Small("_b", -7, -10), Small("_w", -8, 0), Small("_w", 10, 1));
            Pack(to, "pack_m", Small("_b", -10, -13), Small("_g", 7, -14), Small("_g", -1, -7), Small("_w", -10, 0), Small("_w", 10, 1));
            Pack(to, "pack_l", Small("_b", -12, -14), Small("_w", 2, -17), Small("_g", 13, -12), Small("_g", -1, -8), Small("_w", -11, 0), Small("_w", 10, 1));
            Pack(to, "pack_spread", Small("_w", -13, -13), Small("_w", 11, -12), Small("_w", -11, 1), Small("_b", 13, 2));
            Dog(to);
        }

        private sealed class Target
        {
            public string Source;
            public Action<string, string, Row> Skeleton, Body, Motion;
        }



        private static void Single(Target to, string name, double k, Row parts)
        {
            var one = new Rat("", k, 0, 0);
            Row limbs = new Row(), blocks = new Row();
            var order = new List<object>();
            Stand(one, "", limbs, blocks, order);
            for (int i = 0; i < Belly.Length; i++) blocks[Belly[i]] = R("part", "none", "alt", "belly", "at", At(one, BellyX[i], BellyY));
            order.AddRange(new object[] { new object[] { "belly_hf", 80 }, new object[] { "belly_ff", 80 }, "belly_hn", "belly_fn" });
            Enter(to, name, name, limbs, blocks, order, parts);

            Func<Row[], Row[]> scaled = frames => Array.ConvertAll(frames, p => Placed(p, one, ""));
            Row stand = Placed(RatStand()[0], one, "");
            Add(to, name, "idle", true, Breathing(stand, Breathe(stand, "torso", "head")));
            Add(to, name, "run", true, scaled(RatRun()));
            Add(to, name, "bite", false, scaled(RatBite()));
            Add(to, name, "hit", false, scaled(RatHit()));
            Add(to, name, "fall", false, scaled(RatFall()));
        }


        private static void Pack(Target to, string name, params Rat[] rats)
        {
            Row limbs = new Row(), blocks = new Row();
            var order = new List<object>();
            for (int n = 0; n < rats.Length; n++) Stand(rats[n], n.ToString(), limbs, blocks, order);
            Enter(to, name, "rat_pack", limbs, blocks, order, RatPackParts());


            Func<int, Func<int, int, Row>, Row[]> frames = (count, of) =>
            {
                var all = new Row[count];
                for (int i = 0; i < count; i++)
                {
                    Row feet = new Row(), moved = new Row();
                    for (int n = 0; n < rats.Length; n++)
                    {
                        Row p = Placed(of(i, n), rats[n], n.ToString());
                        foreach (KeyValuePair<string, object> f in (Row)p["feet"]) feet[f.Key] = f.Value;
                        foreach (KeyValuePair<string, object> f in (Row)p["parts"]) moved[f.Key] = f.Value;
                    }
                    all[i] = R("feet", feet, "parts", moved);
                }
                return all;
            };
            Func<int, int> late = n => (rats.Length - 1 - n) % 3;
            Func<Row[], int, Row> held = (of, i) => of[Math.Max(0, Math.Min(of.Length - 1, i))];
            Row[] stand = RatStand(), run = RatRun(), bite = RatBite(), hit = RatHit(), flop = RatFlop();
            Row still = frames(1, (i, n) => stand[0])[0];
            var odd = new List<string>(); var even = new List<string>();
            for (int n = 0; n < rats.Length; n++) (n % 2 == 0 ? even : odd).AddRange(new[] { "torso" + n, "head" + n });
            Add(to, name, "idle", true, Breathing(Breathe(still, odd.ToArray()), Breathe(still, even.ToArray())));
            Add(to, name, "run", true, frames(run.Length, (i, n) => run[(i + n * 3) % run.Length]));
            Add(to, name, "bite", false, frames(bite.Length + 2, (i, n) => held(bite, i - late(n))));
            Add(to, name, "hit", false, frames(hit.Length, (i, n) => held(hit, i - late(n))));
            Add(to, name, "fall", false, frames(flop.Length + 4, (i, n) => held(flop, i - late(n) * 2)));
        }


        private static double[] At(Rat r, double x, double y) { return P(x * r.K + r.X, Ground + (y - Ground) * r.K + r.Y); }


        private static void Stand(Rat r, string tag, Row limbs, Row blocks, List<object> order)
        {
            for (int i = 0; i < Legs.Length; i++)
                limbs[Legs[i] + tag] = R("from", At(r, LegX[i], LegY), "parts", new[] { "up" + r.Fur, "low" + r.Fur }, "bones", P(RatBone * r.K, RatBone * r.K),
                    "rest", P(0, At(r, 0, 18.6)[1]), "end", new[] { "paw" + r.Fur });
            Row rat = RatAt();
            Func<string, double[]> at = n => At(r, ((double[])rat[n])[0], ((double[])rat[n])[1]);
            limbs["tail" + tag] = R("from", at("tail"), "parts", new[] { "tail1" + r.Fur, "tail2" + r.Fur }, "bones", P(9 * r.K, 9 * r.K), "rest", P(0, 0), "bend", -1);
            blocks["torso" + tag] = R("part", "torso" + r.Fur, "at", at("torso"));
            blocks["head" + tag] = R("part", "head" + r.Fur, "alt", "head_open" + r.Fur, "at", at("head"));
            order.AddRange(new object[] { new object[] { "hf" + tag, 68 }, new object[] { "ff" + tag, 68 }, "tail" + tag, "torso" + tag, "hn" + tag, "fn" + tag, "head" + tag });
        }


        private static Row Placed(Row pose, Rat r, string tag)
        {
            bool alone = tag.Length == 0;
            var feet = new Row();
            foreach (KeyValuePair<string, object> f in (Row)pose["feet"])
            {
                var v = (double[])f.Value;
                feet[f.Key + tag] = f.Key == "tail" ? At(r, v[0], v[1]) : P(v[0] * r.K + r.X, v[1] * r.K);
            }
            var moved = new Row();
            foreach (KeyValuePair<string, object> f in (Row)pose["parts"])
            {
                if (!alone && Array.IndexOf(Belly, f.Key) >= 0) continue;
                var v = (double[])((double[])f.Value).Clone();
                v[0] *= r.K; v[1] *= r.K;
                moved[f.Key + tag] = v;
            }
            Row o = R("feet", feet, "parts", moved);
            if (!alone) return o;
            var move = (double[])pose["move"];
            o["rot"] = pose["rot"]; o["move"] = P(move[0] * r.K, move[1] * r.K);
            return o;
        }



        private static void Dog(Target to)
        {
            Row at = DogAt();
            Func<string, string, string, double[], Row> leg = (name, upper, lower, bones) =>
                R("from", at[name], "parts", new[] { upper, lower }, "bones", bones, "rest", P(0, 18.3), "end", new[] { "paw" }, "root_on_top", true);
            Row limbs = R("hf", leg("hf", "hind", "shin_far", DogHind), "ff", leg("ff", "fore", "pastern_far", DogFore),
                "hn", leg("hn", "hind", "shin", DogHind), "fn", leg("fn", "fore", "pastern", DogFore),
                "neck", R("from", at["neck"], "parts", new[] { "neck" }, "rest", P(0, 0)));
            Row blocks = R("tail", R("at", at["tail"]), "torso", R("at", at["torso"]), "head", R("at", at["head"], "alt", "head_open"));
            var order = new List<object> { new object[] { "hf", 62 }, new object[] { "ff", 62 }, "tail", "torso neck hn fn head" };
            Enter(to, "dog", "dog", limbs, blocks, order, DogParts());

            Row stand = DogStand()[0], low = Breathe(stand, "torso", "head", "neck", "tail");
            var neck = (double[])((Row)stand["feet"])["neck"];
            ((Row)low["feet"])["neck"] = P(neck[0], neck[1] + 1);
            Add(to, "dog", "idle", true, Breathing(stand, low));
            Add(to, "dog", "run", true, DogRun());
            Add(to, "dog", "bite", false, DogBite());
            Add(to, "dog", "hit", false, DogHit());
            Add(to, "dog", "fall", false, DogFall());
        }




        private static void Enter(Target to, string name, string sheet, Row limbs, Row blocks, List<object> order, Row parts)
        {
            string own = to.Source + ":" + name;
            var motions = R("idle_melee", own + "_idle", "walk_melee", own + "_run", "swing", own + "_bite", "hit", own + "_hit", "fall", own + "_fall");
            to.Skeleton(to.Source, name, R("limbs", R("side", limbs), "fixed", R("side", blocks), "order", R("side", order.ToArray()), "motions", motions));
            to.Body(to.Source, name, R("like", own, "skeleton", own, "side", "nr_" + sheet + "_side", "parts", R("side", parts)));
        }


        private static void Add(Target to, string name, string motion, bool loop, Row[] frames)
        {
            var keys = new object[frames.Length];
            for (int i = 0; i < frames.Length; i++) keys[i] = new object[] { i, frames[i] };
            to.Motion(to.Source, name + "_" + motion, R("skeleton", to.Source + ":" + name, "frames", frames.Length, "loop", loop, "side", keys));
        }


        private static Row[] Breathing(Row one, Row other)
        {
            var frames = new Row[24];
            for (int i = 0; i < frames.Length; i++) frames[i] = i < 12 ? one : other;
            return frames;
        }


        private static Row Breathe(Row pose, params string[] names)
        {
            var moved = new Row((Row)pose["parts"]);
            foreach (string n in names)
            {
                var v = (double[])((double[])moved[n]).Clone();
                v[1] += 1;
                moved[n] = v;
            }
            var o = new Row(pose);
            o["parts"] = moved; o["feet"] = new Row((Row)pose["feet"]);
            return o;
        }

        private static Row R(params object[] pairs) { return OwnBodies.R(pairs); }
        private static double[] P(params double[] v) { return v; }
    }
}
