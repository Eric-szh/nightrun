using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnAffixes
    {
        public static void Register(string source, Func<string, object> lookup)
        {
            var reg = (Action<string, string, Row>)lookup("register_elite_affix");
            var config = (Func<string, object>)lookup("read_config");

            object nums = new object[] { "config:EliteShieldFrontPct", "config:EliteSwiftCells", "config:EliteLastStandPct" };
            int n = 0;
            Action<string, object[]> add = (name, more) =>
            {
                n++;
                var row = new Row { { "name", "nightrun.elite.affix." + n }, { "desc", "nightrun.elite.desc." + n }, { "gives", name }, { "desc_nums", nums } };
                reg(source, name, row.And(more));
            };

            add("shield", new object[] { "grudge", true });
            add("pierce_cover", new object[] { "melee", false, "grudge", true });
            add("retaliate", new object[] { "gun", false, "grudge", true });
            add("swift", new object[] { "grudge", true });
            add("frenzy", new object[0]);
            add("overwatch", new object[0]);
            add("cover", new object[0]);
            add("last_stand", new object[0]);
            add("wrecker", new object[] { "needs_ally", true, "desc_nums", (int)config("EliteWreckerPct") - 100 });
        }
    }
}
