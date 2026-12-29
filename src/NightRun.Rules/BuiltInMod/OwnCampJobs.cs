using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal static class OwnCampJobs
    {
        internal const string Dogs = "nightrun.camp_job_dogs", Clear = "nightrun.camp_job_clear", Big = "nightrun.camp_job_big", Box = "nightrun.camp_job_box";
        private const string PartsJob = "nightrun.camp_job_parts";

        internal const string Good = "good", Broken = "broken", Took = "took";
        private const int RepJob = 2, RepBig = 5, RepBroken = 1;


        private static readonly object[][] Baskets =
        {
            new object[] { "wire", 2 },
            new object[] { "wire", 1, "common_ore", 1 },
            new object[] { "scrap_metal", 2, "printer_plastic", 1 },
            new object[] { "common_ore", 2 },
        };


        internal const string Helped = "camp.helped";


        private static readonly string[] Tools = { "screwdriver", "wire_cutter" };
        private static readonly int[] ToolPrices = { 25, 40 };

        internal static void Register(Func<string, object> lookup)
        {
            var add = (Action<string, Row>)lookup("register_job");
            add(Dogs, Job(OwnCampPeople.Watch, "dogs", "ready", "pay_good", ctx => Pay(ctx, "good", true, RepJob, Good)));
            add(Clear, Job(OwnCampPeople.Watch, "clear", "ready", "pay_good", ctx => Pay(ctx, "good", true, RepJob, Good)));
            Row big = Job(OwnCampPeople.Watch, "big", "ready", "pay_hot", ctx => Pay(ctx, "hot", true, RepBig, Good));
            big["when"] = new Func<Row, bool>(ctx => !(bool)ctx["boss_cleared"]);
            add(Big, big);

            Row box = Job(OwnCampPeople.Owner, "box", "ready", "pay_box", HandBox);
            box["hand_in"] = "now";
            box["taken"] = new Action<Row>(Lend);
            box["dropped"] = new Action<Row>(ctx => { TakeBack(ctx); OwnCamp.Set(ctx, "camp.hired", 0); });
            add(Box, box);

            for (int i = 0; i < Baskets.Length; i++)
            {
                object[] basket = Baskets[i];
                var wants = new object[basket.Length / 2];
                for (int k = 0; k < wants.Length; k++) wants[k] = OwnCamp.R("item", basket[2 * k], "count", basket[2 * k + 1]);
                Row parts = Job(OwnCampPeople.Parts, "parts" + (i + 1), null, "pay_good", ctx => Pay(ctx, "good", false, RepJob, Good));
                parts["wants"] = OwnCamp.Handover("wants", wants, "stolen", "none");
                add(PartsJob + (i + 1), parts);
            }
        }

        private static Row Job(string who, string name, string ready, string pay, Action<Row> reward)
        {
            string key = OwnCamp.Text + "job_" + name;
            Row lines = OwnCamp.R("offer", key + "_offer", "busy", key + "_busy");
            if (ready != null) lines["ready"] = key + "_" + ready;
            return OwnCamp.R("source", "nightrun", "who", who, "name", key, "line", key + "_line", "lines", lines, "pay", OwnCamp.Text + pay, "reward", reward);
        }

        internal static bool Open(Row ctx, string job)
        {
            Row info = OwnCamp.Do(ctx, "job_info", OwnCamp.R("id", job));
            return (bool)info["taken"] && !(bool)info["done"];
        }


        internal static void Step(Row ctx, string job)
        {
            Row r = OwnCamp.Do(ctx, "job_step", OwnCamp.R("id", job));
            if ((bool)r["ok"] && (bool)r["done"]) OwnCamp.Set(ctx, "camp.done." + job, 1);
        }


        internal static void Remember(Row ctx)
        {
            foreach (string job in new[] { Dogs, Clear, Big })
                if (OwnCamp.Get(ctx, "camp.done." + job) != 0) OwnCamp.Do(ctx, "job_keep", OwnCamp.R("id", job, "name", "seen", "value", (bool)ctx["spotted"] ? 1 : 0));
        }

        private static void Pay(Row ctx, string tier, bool challenge, int rep, string word, params object[] more)
        {
            var job = (Row)ctx["job"];
            object seen;
            OwnCamp.Do(ctx, "draw_loot", OwnCamp.R("tier", tier, "challenge", challenge));
            bool before = ((Row)job["keep"]).TryGetValue("seen", out seen);
            string to = before ? "camp.rep_old" : "camp.rep";
            bool counts = !before || (int)seen == 0;
            if (counts) OwnCamp.Set(ctx, to, OwnCamp.Get(ctx, to) + rep);

            var lines = new List<object> { !counts ? (object)(OwnCamp.Text + "done_rep_none")
                : new object[] { OwnCamp.Text + (before ? "done_rep" : "done_rep_unseen"), rep } };
            lines.AddRange(more);
            OwnCamp.Do(ctx, "job_end", OwnCamp.R("word", word, "lines", lines.ToArray()));
        }



        private static void Lend(Row ctx)
        {
            foreach (string tool in Tools) if (OwnCamp.Get(ctx, "camp.owed." + tool) == 0) OwnCamp.Do(ctx, "give_item", OwnCamp.R("item", tool));
        }


        private static string TakeBack(Row ctx)
        {
            int paid = 0, owed = 0;
            for (int i = 0; i < Tools.Length; i++)
            {
                bool back = (bool)OwnCamp.Do(ctx, "take_item", OwnCamp.R("item", Tools[i], "ground", true))["ok"];
                if (!back && (bool)OwnCamp.Do(ctx, "pay", OwnCamp.R("amount", ToolPrices[i]))["ok"]) { back = true; paid += ToolPrices[i]; }
                if (!back) owed++;
                OwnCamp.Set(ctx, "camp.owed." + Tools[i], back ? 0 : 1);
            }
            return OwnCamp.Text + (owed > 0 ? "done_tools_owed" : paid > 0 ? "done_tools_paid" : "done_tools_back");
        }


        internal static void BoxOpened(Row ctx)
        {
            if ((bool)ctx["preview"]) return;
            if ((string)ctx["how"] != "clean") OwnCamp.Set(ctx, "camp.box_broken", 1);
            var box = (Row)ctx["box"];
            if ((int)box["opened"] < (int)box["layers"]) return;
            if (Open(ctx, Box)) Step(ctx, Box);
            else OwnCamp.Do(ctx, "job_drop", OwnCamp.R("id", Box));
        }

        private static void HandBox(Row ctx)
        {
            bool broken = OwnCamp.Get(ctx, "camp.box_broken") != 0;
            string tools = TakeBack(ctx);
            Pay(ctx, broken ? "common" : "good", true, broken ? RepBroken : RepJob, broken ? Broken : Good, tools);
            OwnCamp.Set(ctx, Helped, 1);
        }


        internal static void BoxTaken(Row ctx)
        {
            if (OwnCamp.Get(ctx, "camp.hired") == 0) return;
            OwnCamp.Do(ctx, "theft_seen");
            OwnCamp.Set(ctx, Helped, 0);
            if (Open(ctx, Box)) OwnCamp.Do(ctx, "job_drop", OwnCamp.R("id", Box, "word", Took));
        }
    }
}
