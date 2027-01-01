using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;






    internal static class OwnCamp
    {
        internal const string Site = "nightrun.scav_camp", Text = "nightrun.camp.";

        internal const int Square = 0, TentA = 1, TentB = 2, TentC = 3, Yard = 4, Stash = 5, Back = 6, Scrap = 7, Poison = 8, HeapA = 9, HeapB = 10, EventStop = 11, Ruin = 12;
        internal const string Lower = "lower";

        internal const int Hated = -60, Disliked = -20, Liked = 20, Trusted = 60, Sworn = 80;
        private const int EventPerMille = 500, RatsCleared = 3;

        internal static void Register(string source, Func<string, object> lookup)
        {
            var moment = (Action<string, string, string, string, Row, Action<Row>>)lookup("register_site_moment");
            moment(source, "camp_depart", Site, "depart", null, Depart);
            moment(source, "camp_room", Site, "room_setup", null, Room);
            moment(source, "camp_done", Site, "room_done", null, Done);
            moment(source, "camp_end", Site, "trip_end", null, End);
            OwnCampHomes.Register(source, lookup);
            OwnCampWild.Register(source, lookup);
            OwnCampOrders.Register(lookup);
            OwnCampPeople.Register(lookup);
            OwnCampJobs.Register(lookup);
            OwnCampEvents.Register(lookup);
        }

        private static void Depart(Row ctx)
        {
            int rep = Rep(ctx);
            Set(ctx, Standing, rep);
            Do(ctx, "set_jobs", R("n", rep <= Hated ? 0 : rep >= Trusted ? 2 : 1, "most", rep <= Hated ? 0 : rep <= Disliked ? 1 : 2, "rest", true));
            Do(ctx, "set_people", R("room", Square, "group", "vendor", "n", rep >= Liked ? 2 : 1));
            if (rep <= Disliked && rep > Hated) Do(ctx, "set_people", R("room", Square, "group", "barter", "n", 0));
            if (rep >= Trusted) Set(ctx, "camp.pass", 1);
            if (!Roll(ctx, EventPerMille)) Do(ctx, "absent", R("room", EventStop));
            OwnCampPeople.Stock(ctx);
            OwnCampOrders.Depart(ctx);
            OwnCampHomes.Depart(ctx);
            OwnCampWild.Depart(ctx, rep);
        }

        private static void Room(Row ctx)
        {
            var room = (Row)ctx["room"];
            string kind = (string)room["rooms"];
            bool wild = Wild(kind);
            if (!(bool)ctx["preview"]) Set(ctx, "camp.in_wild", wild ? 1 : 0);
            if (wild) OwnCampWild.Room(ctx, kind); else if (kind != "square") OwnCampHomes.Room(ctx, (int)room["id"], kind);
        }

        private static void Done(Row ctx)
        {
            if ((bool)ctx["preview"]) return;
            var room = (Row)ctx["room"];
            string kind = (string)room["rooms"];
            if (kind.StartsWith("dogs_")) OwnCampJobs.Step(ctx, OwnCampJobs.Dogs);
            else if (Crooks(kind)) OwnCampJobs.Step(ctx, OwnCampJobs.Clear);
            else if (kind == "scav_boss") OwnCampJobs.Step(ctx, OwnCampJobs.Big);
            if (Get(ctx, "camp.driven." + room["id"]) != 0) Set(ctx, "camp.drive_done", 1);
        }

        private static void End(Row ctx)
        {
            OwnCampJobs.Remember(ctx);
            OwnCampOrders.End(ctx);
            bool seen = (bool)ctx["spotted"];
            int jobs = Get(ctx, "camp.rep_old") + (seen ? 0 : Get(ctx, "camp.rep"));
            if (jobs != 0) AddRep(ctx, jobs, "rep_jobs");
            if (seen && Get(ctx, "camp.rep") != 0) AddRep(ctx, 0, "rep_jobs_seen");
            if (Get(ctx, "camp.drive_done") != 0) AddRep(ctx, seen ? 0 : RatsCleared, seen ? "rep_rats_gone_seen" : "rep_rats_gone");
        }


        internal static void AddRep(Row ctx, int n, string word) { Do(ctx, "add_rep", R("faction", Lower, "n", n, "name", "nightrun:" + Text + word)); }


        internal static bool Wild(string kind) { return Crooks(kind) || kind.StartsWith("dogs_") || kind == "scav_boss"; }

        internal static bool Crooks(string kind) { return kind.EndsWith("_thief") || kind.EndsWith("_rat"); }

        private const string Standing = "camp.standing";

        internal static int Rep(Row ctx) { return ctx.ContainsKey("standing") ? (int)((Row)ctx["standing"])[Lower] : Get(ctx, Standing); }
        internal static Row Do(Row ctx, string act, Row args = null) { return ((Func<Row, Row>)ctx[act])(args ?? new Row()); }
        internal static int Get(Row ctx, string name) { return (int)Do(ctx, "trip_get", R("name", name))["value"]; }
        internal static void Set(Row ctx, string name, int value) { Do(ctx, "trip_set", R("name", name, "value", value)); }
        internal static bool Roll(Row ctx, int perMille) { return (bool)Do(ctx, "roll", R("chance", perMille))["yes"]; }
        internal static int Pick(Row ctx, int n) { return (int)Do(ctx, "pick", R("n", n))["at"]; }


        internal static Row Handover(params object[] pairs)
        {
            Row r = R(pairs);
            r["stolen_line"] = "nightrun.counter.stolen_here";
            return r;
        }

        internal static Row R(params object[] pairs)
        {
            var d = new Row();
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }
    }
}
