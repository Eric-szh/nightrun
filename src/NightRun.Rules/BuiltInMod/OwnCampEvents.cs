using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal static class OwnCampEvents
    {
        private const int RatsDriven = -3, FewerRats = -2, MoreRats = 1, Distracted = -1;

        internal static void Register(Func<string, object> lookup)
        {
            var add = (Action<string, Row>)lookup("register_event");
            Row rats = Event("rats", "femaleScav3",
                Choice("rats_homes", ctx => Masked(ctx) ?? (Fresh(ctx, Homes).Count == 0 ? OwnCamp.Text + "why_homes" : null), DriveHome),
                Choice("rats_ruin", ctx => Masked(ctx) ?? (Fresh(ctx, WildRooms).Count == 0 ? OwnCamp.Text + "why_wild" : null), DriveOut),
                Choice("event_pass", Masked, null));
            add("nightrun.camp_event_rats", rats);

            Row judge = Event("judge", "maleScav4",
                Choice("judge_a", Masked, ctx => Judge(ctx, OwnCamp.TentA, OwnCamp.TentC)),
                Choice("judge_b", Masked, ctx => Judge(ctx, OwnCamp.TentC, OwnCamp.TentA)),
                Choice("judge_mine", Masked, Keep),
                Choice("event_pass", Masked, null));
            judge["when"] = new Func<Row, bool>(ctx => OwnCamp.Rep(ctx) > OwnCamp.Hated);
            judge["still"] = new Func<Row, bool>(ctx => Fresh(ctx, r => (string)r["rooms"] == "tent").Count == 2);
            add("nightrun.camp_event_judge", judge);
        }

        private static Row Event(string name, string look, params Row[] choices)
        {
            return OwnCamp.R("source", "nightrun", "sites", new[] { OwnCamp.Site }, "look", look, "who", OwnCamp.Text + name + "_who", "lines", new[] { OwnCamp.Text + name + "_line" }, "choices", choices);
        }

        private static Row Choice(string name, Func<Row, string> can, Action<Row> act)
        {
            Row r = OwnCamp.R("text", OwnCamp.Text + name, "can", can);
            if (act == null) return r;
            r["pays"] = OwnCamp.Text + name + "_pays";
            r["act"] = act;
            return r;
        }

        private static string Masked(Row ctx) { return (bool)ctx["masked"] ? OwnCamp.Text + "why_mask" : null; }
        private static bool Homes(Row room) { var k = (string)room["rooms"]; return k == "tent" || k == "tent_owner" || k == "yard" || k == "alley" || k == "stash"; }
        private static bool WildRooms(Row room) { var k = (string)room["rooms"]; return k != "scav_boss" && k != null && OwnCamp.Wild(k); }


        private static List<int> Fresh(Row ctx, Predicate<Row> which)
        {
            var l = new List<int>();
            foreach (Row room in (Row[])ctx["rooms"]) if (!(bool)room["entered"] && which(room)) l.Add((int)room["id"]);
            return l;
        }

        private static void DriveHome(Row ctx)
        {
            foreach (int id in Fresh(ctx, r => r["rooms"] != null && ((string)r["rooms"]).EndsWith("_rat"))) OwnCamp.Do(ctx, "people", OwnCamp.R("n", FewerRats, "room", id));
            foreach (int id in Fresh(ctx, Homes)) OwnCamp.Do(ctx, "notice", OwnCamp.R("n", Distracted, "room", id));
            OwnCamp.AddRep(ctx, RatsDriven, "rep_rats");
        }

        private static void DriveOut(Row ctx)
        {
            foreach (int id in Fresh(ctx, WildRooms))
            {
                OwnCamp.Do(ctx, "people", OwnCamp.R("n", MoreRats, "foe", "rat", "room", id));
                OwnCamp.Set(ctx, "camp.driven." + id, 1);
            }
        }


        private static void Sour(Row ctx, int room)
        {
            OwnCamp.Set(ctx, "camp.sour." + room, 1);
            OwnCamp.Do(ctx, "wary", OwnCamp.R("room", room));
        }

        private static void Judge(Row ctx, int winner, int loser)
        {
            OwnCamp.Set(ctx, "camp.favor", 1);
            OwnCamp.Set(ctx, "camp.favor_room", winner);
            Sour(ctx, loser);
        }

        private static void Keep(Row ctx)
        {
            OwnCamp.Do(ctx, "draw_loot", OwnCamp.R("tier", "good", "stolen", true));
            OwnCamp.Do(ctx, "theft_seen");
            foreach (int id in Fresh(ctx, r => (string)r["rooms"] == "tent")) Sour(ctx, id);
        }
    }
}
