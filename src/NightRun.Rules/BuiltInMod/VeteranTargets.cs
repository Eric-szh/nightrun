using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunBuiltIn
{




    internal static class VeteranTargets
    {

        private const string Wrecker = "wrecker";
        private const string Why = "nightrun.elite.aim.";

        private static readonly string[] Sweeping = { "", "shotgun", "smg", "mg" };


        private const int SureHit = 50, EvenHit = 25, EvenCells = 4;

        public static void Register(string source, Func<string, object> lookup)
        {
            var rule = (Action<string, string, Row, Func<Row, object>>)lookup("register_target_rule");
            rule(source, "wrecker", new Row { { "order", 100 }, { "tiers", new[] { "elite" } } }, Break);
            rule(source, "wrecker_squad", new Row { { "order", 101 }, { "led", true } }, Follow);
            rule(source, "situation", new Row { { "order", 102 }, { "tiers", new[] { "veteran", "elite" } } }, Weigh);
        }


        private static object Break(Row at)
        {
            var foe = (Row)at["foe"];
            if (Array.IndexOf((string[])foe["gives"], Wrecker) < 0) return null;
            List<Row> friends = new List<Row>((Row[])at["targets"]).FindAll(t => !Is(t, "hero"));
            if (friends.Count == 0) return null;
            string why;
            return Answer(Best(foe, friends, out why), "wrecker");
        }


        private static object Follow(Row at)
        {
            var foe = (Row)at["foe"];
            if (Array.IndexOf((string[])foe["leader_gives"], Wrecker) < 0) return null;
            Row t = Array.Find((Row[])at["targets"], x => (int)x["id"] == (int)foe["leader_target"]);
            return t == null || Is(t, "hero") ? null : Answer(t, "squad");
        }

        private static object Weigh(Row at)
        {
            string why;
            Row t = Best((Row)at["foe"], new List<Row>((Row[])at["targets"]), out why);
            return Answer(t, why);
        }






        private static Row Best(Row foe, List<Row> left, out string why)
        {
            var gun = (string)foe["gun_class"];
            string said = null;
            Action<string, Predicate<Row>> keep = (name, ok) =>
            {
                List<Row> some = left.FindAll(ok);
                if (some.Count == 0 || some.Count == left.Count) return;
                left = some;
                said = name;
            };
            keep("kill", t => Is(t, "kill") && (int)t["hit"] >= SureHit);
            if (Array.IndexOf(Sweeping, gun) >= 0 || !Is(foe, "fires")) keep("held", t => Is(t, "holding"));
            keep("reach", t => Is(t, "reach"));
            int most = 0, near = int.MaxValue;
            foreach (Row t in left) { most = Math.Max(most, (int)t["hit"]); near = Math.Min(near, (int)t["dist"]); }
            if (most > 0)
            {
                keep("easy", t => (int)t["hit"] >= most - EvenHit);
                keep("open", t => !Is(t, "cover"));
            }
            else keep("close", t => (int)t["dist"] <= near + EvenCells);
            Row best = left.Find(t => Is(t, "hero"));
            string tie = best != null ? "you" : "near";
            if (best == null)
                foreach (Row t in left) if (best == null || (int)t["dist"] < (int)best["dist"]) best = t;
            why = said ?? tie;
            return best;
        }

        private static bool Is(Row t, string key) { object v; return t.TryGetValue(key, out v) && v is bool && (bool)v; }
        private static object Answer(Row t, string why) { return new Row { { "target", t["id"] }, { "why", Why + why } }; }
    }
}
