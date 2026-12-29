using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static partial class OwnRatPack
    {
        private const string Held = "rat_held";
        private const int MadBase = 5;

        private static void RegisterMad(string source, Func<string, object> lookup)
        {
            ((Action<string, string, Row>)lookup("register_state"))(source, Held, R("ends", "trip", "fields", R("foe", -1)));
            ((Action<string, string, string, Row, Action<Row>>)lookup("register_moment"))(source, "rat_mad", "turn_end", null, MadBite);
        }

        private static void MadBite(Row ctx)
        {
            var units = (Row[])Do(ctx, "look")["units"];
            foreach (Row u in units)
            {
                if (!(bool)u["ours"] || (bool)u["down"] || (bool)u["hero"]) continue;

                Pack p = Pack.Of(name => { Row got = Do(ctx, "get_state", "target", u["id"], "name", name); return (bool)got["has"] ? (Row)got["vars"] : null; });
                int load = 0;
                for (int i = 0; i < p.Hp.Length; i++) if (p.Hp[i] > 0 && p.Mad[i] > 0) load += p.Bite[i];
                if (!p.AnyMad) continue;

                Row held = Do(ctx, "get_state", "target", u["id"], "name", Held);
                int first = (bool)held["has"] ? (int)((Row)held["vars"])["foe"] : -1;
                var foes = new List<Row>();
                foreach (Row f in units) if (!(bool)f["ours"] && !(bool)f["down"] && NextTo(ctx, f["id"], null, u["id"])) foes.Add(f);
                foes.Sort((a, b) =>
                {
                    int c = ((int)a["id"] != first).CompareTo((int)b["id"] != first);
                    if (c == 0) c = (Math.Abs((int)a["x"] - (int)u["x"]) + Math.Abs((int)a["y"] - (int)u["y"])).CompareTo(Math.Abs((int)b["x"] - (int)u["x"]) + Math.Abs((int)b["y"] - (int)u["y"]));
                    return c != 0 ? c : ((int)a["id"]).CompareTo((int)b["id"]);
                });
                foreach (Row f in foes) if ((bool)BiteHim(ctx, f["id"], MadBase + Pack.Round(load) + p.ExtraDamage, p.BleedPct, u["id"])["ok"]) break;
            }
        }
    }
}
