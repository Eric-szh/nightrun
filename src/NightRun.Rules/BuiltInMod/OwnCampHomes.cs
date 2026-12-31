using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal static class OwnCampHomes
    {
        internal const string Keeper = "nightrun.camp_keeper", BigBox = "nightrun:camp_big_box", SmallBox = "nightrun:camp_small_box";
        internal static readonly int[] BoxRooms = { OwnCamp.TentA, OwnCamp.TentC, OwnCamp.Yard };

        private const int SmallX = 8, SmallY = 6;
        private const int CashLeast = 15, CashMost = 30;
        private static readonly int[] Tents = { OwnCamp.TentA, OwnCamp.TentB, OwnCamp.TentC };

        private static readonly List<string> KnowsYou = new List<string> { "tent_owner", "yard", "alley" };

        internal static void Register(string source, Func<string, object> lookup)
        {
            var foe = (Action<string, Row>)lookup("register_enemy");
            var act = (Action<string, string, Row, Action<Row>>)lookup("register_action");
            var moment = (Action<string, string, string, Row, Action<Row>>)lookup("register_moment");
            var box = (Action<string, string, Row>)lookup("register_locked_box");


            foe(Keeper, OwnCamp.R("source", source, "like", "scavenger", "name", OwnCamp.Text + "keeper", "desc", OwnCamp.Text + "keeper_desc", "carries", CashLeast, "runs_when_alerted", true));
            moment(source, "camp_dropped", "dropped", null, ctx => { if ((string)((Row)ctx["who"])["kind"] == Keeper) TakeCash(ctx); });
            act(source, "camp_bed_search", OwnCamp.R("name", OwnCamp.Text + "bed", "desc", OwnCamp.Text + "bed_desc", "pick", "thing", "on", new[] { "camp_bed", "camp_bed_floor" }, "ap", 1,
                "can", new Func<Row, object>(WhyNoCash)), ctx => { OwnCamp.Do(ctx, "steal"); TakeCash(ctx); });

            box(source, "camp_small_box", OwnCamp.R("name", OwnCamp.Text + "small_box", "picture", "nr_camp_small_box", "layers", new[] { Layer(4, 8, "good", 2) }));
            box(source, "camp_big_box", OwnCamp.R("name", OwnCamp.Text + "big_box", "picture", "nr_camp_big_box",
                "layers", new[] { Layer(5, 7, "any", 2), Layer(5, 7, "good", 1, "hot", 1) },
                "on_open", new Action<Row>(OwnCampJobs.BoxOpened), "on_take", new Action<Row>(OwnCampJobs.BoxTaken)));
        }

        private static Row Layer(int least, int most, params object[] goods) { return OwnCamp.R("steps", new[] { least, most }, "goods", OwnCamp.R(goods)); }

        internal static void Depart(Row ctx)
        {
            foreach (int tent in Tents) OwnCamp.Set(ctx, "camp.cash." + tent, CashLeast + OwnCamp.Pick(ctx, CashMost - CashLeast + 1));
            int first = OwnCamp.Pick(ctx, BoxRooms.Length);
            OwnCamp.Set(ctx, "camp.box." + BoxRooms[first], 1);
            if (OwnCamp.Pick(ctx, 2) == 1) OwnCamp.Set(ctx, "camp.box." + BoxRooms[(first + 1 + OwnCamp.Pick(ctx, BoxRooms.Length - 1)) % BoxRooms.Length], 1);
        }

        internal static void Room(Row ctx, int id, string kind)
        {
            if (!(bool)ctx["preview"]) { OwnCamp.Set(ctx, "camp.room", id); OwnCamp.Set(ctx, "camp.here", OwnCamp.Get(ctx, "camp.cash." + id)); }
            if (OwnCamp.Get(ctx, "camp.box." + id) != 0) OwnCamp.Do(ctx, "locked_box", OwnCamp.R("kind", SmallBox, "x", SmallX, "y", SmallY));
            int rep = OwnCamp.Rep(ctx);
            if ((KnowsYou.Contains(kind) || id == OwnCampSite.FrontTent((string)ctx["map"]) && OwnCamp.Get(ctx, "camp.sour." + id) == 0) && (OwnCampJobs.Open(ctx, OwnCampJobs.Box) || OwnCamp.Get(ctx, OwnCampJobs.Helped) != 0))
            {
                OwnCamp.Do(ctx, "calm");
                if (kind == "tent_owner")
                {
                    OwnCamp.Do(ctx, "locked_box", OwnCamp.R("kind", BigBox, "hired", true));
                    if (!(bool)ctx["preview"]) OwnCamp.Set(ctx, "camp.hired", 1);
                }
            }
            else if (rep <= OwnCamp.Hated || (bool)ctx["spotted"]) OwnCamp.Do(ctx, "wary");
            else
            {
                if (OwnCamp.Get(ctx, "camp.favor_room") == id) OwnCamp.Do(ctx, "let_go", OwnCamp.R("name", "camp.favor"));
                if (rep <= OwnCamp.Disliked) OwnCamp.Do(ctx, "no_challenge");
                else if (rep >= OwnCamp.Trusted) OwnCamp.Do(ctx, "let_go", OwnCamp.R("name", "camp.pass"));
            }
        }


        private static object WhyNoCash(Row ctx)
        {
            if (OwnCamp.Get(ctx, "camp.here") == 0) return OwnCamp.Text + "bed_empty";
            Row keeper = Array.Find((Row[])OwnCamp.Do(ctx, "look")["units"], u => (string)u["kind"] == Keeper);
            return keeper == null || (bool)keeper["hostile"] ? OwnCamp.Text + "bed_gone" : null;
        }

        private static void TakeCash(Row ctx)
        {
            int cash = OwnCamp.Get(ctx, "camp.here");
            if (cash == 0) return;
            OwnCamp.Do(ctx, "earn", OwnCamp.R("amount", cash, "stolen", true));
            OwnCamp.Set(ctx, "camp.here", 0);
            OwnCamp.Set(ctx, "camp.cash." + OwnCamp.Get(ctx, "camp.room"), 0);
        }
    }
}
