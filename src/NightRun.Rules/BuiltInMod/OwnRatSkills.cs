using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnRatSkills
    {
        public const string Split = "split", HandBite = "handbite", Bloodlust = "bloodlust";
        private const string Key = "nightrun.ratpack.";
        private const int HandAp = 2, HandHit = 80;

        public static void Register(string source, Func<string, object> lookup)
        {
            var act = (Action<string, string, Row, Action<Row>>)lookup("register_action");
            act(source, "rat_split", Line(Split, 1, "pick", "unit", "side", "any", "range", 1, "can", new Func<Row, object>(OwnRatPack.CanSplit),
                "desc", new Func<Row, object>(OwnRatPack.SplitTip)), OwnRatPack.Split);
            act(source, "rat_handbite", Line(HandBite, HandAp, "pick", "unit", "range", 1, "can", new Func<Row, object>(HasGun), "desc", new object[] { Key + "handbite_tip", HandHit }), Hand);
            act(source, "rat_bloodlust", Line(Bloodlust, 1, "pick", "unit", "can", new Func<Row, object>(Bleeding)), Rush);
        }

        private static Row Line(string name, int ap, params object[] more)
        {
            var row = new Row { { "name", Key + name }, { "desc", Key + name + "_tip" }, { "icon", "nr_icon_act_rat" + name }, { "who", OwnRatPack.Kind }, { "state", name }, { "ap", ap } };
            for (int i = 0; i + 1 < more.Length; i += 2) row[(string)more[i]] = more[i + 1];
            return row;
        }


        private static object HasGun(Row at)
        {
            object t;
            return at.TryGetValue("target", out t) && (int)((Row)t)["has_gun"] == 0 ? Key + "nogun" : null;
        }


        private static void Hand(Row ctx)
        {
            object id = ((Row)ctx["target"])["id"];
            Row got = OwnRatPack.BiteHim(ctx, id, 0, 0, hit: HandHit);
            if (!(bool)got["ok"]) { OwnRatPack.Do(ctx, "refuse"); return; }
            if ((bool)got["hit"]) OwnRatPack.Do(ctx, "break_attack", "target", id, "only", "gun");
        }

        private static object Bleeding(Row at)
        {
            object t;
            return at.TryGetValue("target", out t) && (int)((Row)t)["bleeding"] == 0 ? Key + "nobleed" : null;
        }


        private static void Rush(Row ctx)
        {
            var me = (Row)ctx["actor"];
            var t = (Row)ctx["target"];
            int x = (int)me["x"], y = (int)me["y"], tx = (int)t["x"], ty = (int)t["y"];
            if (!OwnRatPack.NextTo(ctx, t["id"]))
            {
                bool went = false;
                foreach (int[] c in OwnRatPack.Around(tx, ty, x, y))
                    if (went = OwnRatPack.NextTo(ctx, t["id"], c) && (bool)OwnRatPack.Do(ctx, "shift", "how", "walk", "cell", new Row { { "x", c[0] }, { "y", c[1] } })["ok"]) break;
                if (!went) { OwnRatPack.Do(ctx, "refuse", "why", Key + "noway"); return; }
            }
            OwnRatPack.BiteHim(ctx, t["id"]);
        }
    }
}
