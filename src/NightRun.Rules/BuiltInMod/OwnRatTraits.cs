using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnRatTraits
    {
        public const string Source = "nightrun";

        private const int ElderFrom = 5, ElderPct = 10, Half = 50, Grumpy = 2, SweetCells = 2, RevengeDamage = 10, RevengeHit = 80, HoardPermille = 100;
        private const string Hoarder = "hoarder", Junk = "scrap_metal";
        private const string Key = "nightrun.rat_trait.", Food = "nightrun.rat_food.";

        private const int EarlyNights = 2, EarlyGrow = 35;

        public static void Register(string source, Func<string, object> lookup)
        {
            var add = (Action<string, string, Row>)lookup("register_trait");
            Action<string, int, object[]> serious = (name, chance, more) => add(source, name, Line(Key + name, more, "chance", chance));
            Action<string, object[]> filler = (name, more) => add(source, name, Line(Key + name, more, "chance", 1, "filler", true));
            Action<string, int, string, object[]> fed = (name, order, food, more) => add(source, name, Line(Food + name, more, "food", food, "food_order", order));

            serious("early", 17, new object[] { "not_with", "long", "life_pct", -50, "hunger_pct", 25,
                "grow_pct", new Func<Row, int>(at => (int)at["age"] <= EarlyNights ? EarlyGrow : 0) });
            serious("litter", 17, new object[] { "litter", 2, "max_health_pct", -25 });
            serious("revenge", 17, new object[] { "on_death", new Action<Row>(Revenge) });
            serious("long", 9, new object[] { "not_with", "early", "life_pct", 50, "grow_pct", -20, "hunger_pct", -20 });
            serious("grip", 9, new object[] { "pack", Pack(at => (int)at["pct"] >= Half ? One("turns", 1) : null) });
            serious("fang", 9, new object[] { "pack", Pack(at => One("bleed", (int)at["pct"])) });
            serious("elder", 7, new object[] { "weight_pct", new Func<Row, int>(at => Math.Max(0, (int)at["age"] - ElderFrom) * ElderPct) });
            serious(OwnRatSkills.Split, 5, new object[0]);
            serious(OwnRatSkills.HandBite, 5, new object[0]);
            serious(OwnRatSkills.Bloodlust, 5, new object[0]);

            filler("clean", new object[] { "clean", true, "immunity_pct", 30 });
            filler("sweettooth", new object[] { "likes", "sweet", "hunger_pct", 15 });
            filler("bold", new object[] { "not_with", "timid", "take_order", -1, "max_health_pct", 10 });
            filler("timid", new object[] { "not_with", "bold", "take_order", 1 });
            filler(Hoarder, new object[0]);
            filler("grumpy", new object[] { "pack", Pack(at => (bool)at["fresh"] ? One("damage", Grumpy) : null) });
            filler("restless", new object[] { "restless", true });
            filler("chatty", new object[] { "calls", true, "fertility_pct", 20 });


            fed("fat", 1, "greasy", new object[] { "max_health_pct", 30 });
            fed("sweet", 2, "sweet", new object[] { "pack", Pack(at => (int)at["pct"] >= Half ? One("cells", SweetCells) : null) });
            fed("protein", 3, "protein", new object[] { "grow_pct", 30 });

            ((Action<string, string, string, Row, Action<Row>>)lookup("register_moment"))(source, "rat_hoard", "cleared", null, Hoard);
        }

        private static Func<Row, Row> Pack(Func<Row, Row> f) { return f; }
        private static Row One(string key, int n) { return new Row { { key, n } }; }


        private static void Revenge(Row ctx)
        {
            if ((string)ctx["way"] != "melee" || !(bool)ctx["near"]) return;
            var strike = (Func<Row, Row>)ctx["strike"];
            for (int i = 0; i < (int)ctx["dead"]; i++)
                strike(new Row { { "target", ((Row)ctx["by"])["id"] }, { "melee", true }, { "blade", true }, { "damage", RevengeDamage }, { "hit", RevengeHit } });
        }


        private static void Hoard(Row ctx)
        {
            var look = (Func<Row, Row>)ctx["look"];
            var get = (Func<Row, Row>)ctx["get_state"];
            var rolled = new HashSet<int>();
            foreach (Row u in (Row[])look(new Row())["units"])
            {
                if (!(bool)u["ours"] || (bool)u["down"] || !(bool)get(new Row { { "target", u["id"] }, { "name", Hoarder } })["has"]) continue;
                if (!rolled.Add(OwnRatPack.MainOf(get, (int)u["id"]))) continue;
                if ((bool)((Func<Row, Row>)ctx["roll"])(new Row { { "chance", HoardPermille } })["yes"])
                    ((Func<Row, Row>)ctx["drop_item"])(new Row { { "item", Junk }, { "x", u["x"] }, { "y", u["y"] } });
            }
        }

        private static Row Line(string key, object[] more, params object[] first)
        {
            var row = new Row { { "name", key }, { "tip", key + "_tip" } };
            for (int i = 0; i + 1 < first.Length; i += 2) row[(string)first[i]] = first[i + 1];
            for (int i = 0; i + 1 < more.Length; i += 2) row[(string)more[i]] = more[i + 1];
            return row;
        }
    }
}
