using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal static class OwnCampPeople
    {
        internal const string Owner = "nightrun.camp_owner", Watch = "nightrun.camp_watch", Parts = "nightrun.camp_parts";
        private static readonly string[] Vendors = { "nightrun.camp_vendor", "nightrun.camp_vendor2" };
        internal static readonly string[] VendorLooks = { "femaleScav1", "maleScav4" };
        private const string Barter = "nightrun.camp_barter";
        private const int TipFrom = 3;


        private static readonly string[][] Shelf =
        {
            new[] { "cup_noodle", "galaxy_blend", "processed_meat", "energy_drink", "nutrifruit", "water_ration_small" },
            new[] { "bandage_item", "hemostatic_bandage_item", "topical_bandage_item", "rubbing_alcohol", "smelling_salt", "salve" },
            new[] { "screwdriver", "wire_cutter", "flashlight", "crowbar" },
            new[] { "wire", "scrap_metal", "printer_plastic", "common_ore", "metal_ingot", "kotton_fabric", "gun_part" },
            new[] { "water_filter", "scratcher", "packet_red_cigarette", "nudka", "common_electronic" },
        };


        private static readonly string[] Swaps = { "crowbar", "welder", "salve", "kotton_fabric", "nudka", "packet_red_cigarette" };
        private static readonly string[] SwapTags = { "FOOD", "BREVAGE", "MEDICAL", "TOOL" }, SwapNames = { "food", "drink", "medical", "tool" };

        internal static void Register(Func<string, object> lookup)
        {
            var add = (Action<string, Row>)lookup("register_person");
            add(Owner, Person("regulars", "owner", "maleScav1", "always", true, "hello", Ask(OwnerHello)));
            add(Watch, Person("regulars", "watch", "maleScav2", "always", true, "hello", Ask(WatchHello)));
            add(Parts, Person("regulars", "parts", "maleScav3", "always", true, "hello", Ask(PartsHello)));
            for (int i = 0; i < Vendors.Length; i++)
            {
                int no = i;
                add(Vendors[i], Person("vendor", "vendor" + (i + 1), VendorLooks[i], "hello", OwnCamp.Text + "vendor_hello", "trade", Ask(x => Stall(x, no)), "options", Ask(x => OwnCampOrders.Buttons(x, no))));
            }
            add(Barter, Person("barter", "barter", "femaleScav2", "hello", Ask(x => OwnCamp.Text + "barter_hello_" + SwapNames[OwnCamp.Get(x, "camp.swap_for")]), "swap", Ask(Swap)));
        }

        private static Row Person(string group, string name, string look, params object[] more)
        {
            Row r = OwnCamp.R(more);
            r["source"] = "nightrun";
            r["sites"] = new[] { OwnCamp.Site };
            r["group"] = group;
            r["name"] = OwnCamp.Text + name;
            r["look"] = look;
            r["piece"] = "nightrun:nr_camp_man_" + name;
            r["body"] = "nightrun:camp_" + name;
            r["enemy"] = "scavenger";
            r["refuse"] = Ask(Refuse);
            return r;
        }

        private static Func<Row, object> Ask(Func<Row, object> f) { return f; }

        private static object Refuse(Row x)
        {
            return (bool)((Row)x["hero"])["masked"] ? OwnCamp.Text + "refuse_mask" : OwnCamp.Rep(x) <= OwnCamp.Hated ? OwnCamp.Text + "refuse_hated" : null;
        }




        internal static void Stock(Row ctx)
        {
            for (int v = 0; v < Vendors.Length; v++)
                for (int i = 0; i < Shelf.Length; i++) OwnCamp.Set(ctx, "camp.shelf." + v + "." + i, OwnCamp.Pick(ctx, Shelf[i].Length));
            OwnCamp.Set(ctx, "camp.swap", OwnCamp.Pick(ctx, Swaps.Length));
            OwnCamp.Set(ctx, "camp.swap_for", OwnCamp.Pick(ctx, SwapTags.Length));
        }

        private static object Stall(Row x, int no)
        {
            var goods = new object[Shelf.Length];
            for (int i = 0; i < goods.Length; i++) goods[i] = Shelf[i][OwnCamp.Get(x, "camp.shelf." + no + "." + i)];
            return OwnCamp.R("text", OwnCamp.Text + "vendor_look", "lines", OwnCamp.Text + "vendor_open", "goods", goods, "sell", 100, "buy", 75, "budget", 100, "stolen", "not_here", "counts", new[] { "crime" });
        }

        private static object Swap(Row x)
        {
            int tag = OwnCamp.Get(x, "camp.swap_for");
            return OwnCamp.Handover("lines", OwnCamp.Text + "barter_open_" + SwapNames[tag], "takes", new[] { SwapTags[tag] }, "worth_pct", 70,
                "gives", new object[] { Swaps[OwnCamp.Get(x, "camp.swap")] }, "stolen", "not_here");
        }



        private static object WatchHello(Row x)
        {
            string id = LastId(x);
            return Lines(x, id == OwnCampJobs.Dogs ? "watch_dogs" : id == OwnCampJobs.Clear ? "watch_clear" : id == OwnCampJobs.Big ? "watch_big" : null, Asks(x) ? "watch_hello" : "watch_idle", "tip_" + OwnCampWild.Dens[OwnCamp.Get(x, "camp.dogs")]);
        }

        private static object PartsHello(Row x)
        {
            return Lines(x, LastId(x) != null ? "parts_used" : null, Asks(x) ? "parts_hello" : "parts_idle", OwnCamp.Get(x, "camp.machine") == 2 ? "tip_machine_medium" : "tip_machine_small");
        }

        private static object OwnerHello(Row x)
        {
            string end = Last(x);
            var tips = new List<string>();
            foreach (int room in OwnCampHomes.BoxRooms)
                if (OwnCamp.Get(x, "camp.box." + room) != 0) tips.Add(room == OwnCamp.TentA ? "tip_box_tent_a" : room == OwnCamp.TentC ? "tip_box_tent_c" : "tip_box_yard");
            return Lines(x, end == OwnCampJobs.Good ? "owner_good" : end == OwnCampJobs.Broken ? (Asks(x) ? "owner_broken" : "owner_broken_idle") : end == OwnCampJobs.Took ? "owner_took" : null, Asks(x) ? "owner_hello" : "owner_idle", tips.ToArray());
        }


        private static bool Asks(Row x) { return (bool)((Row)x["jobs"])["any"]; }

        private static string LastId(Row x) { object v; return ((Row)x["jobs"]).TryGetValue("last", out v) ? v as string : null; }
        private static string Last(Row x) { object v; return ((Row)x["jobs"]).TryGetValue("last_end", out v) ? v as string : null; }


        private static object Lines(Row x, string memory, string hello, params string[] tips)
        {
            var lines = new List<object> { OwnCamp.Text + (memory ?? hello) };
            if ((int)((Row)x["jobs"])["total"] < TipFrom) return lines.ToArray();
            foreach (string tip in tips)
            {
                lines.Add(OwnCamp.Text + tip);
                OwnCamp.Do(x, "route_note", OwnCamp.R("name", "camp." + tip, "text", OwnCamp.Text + tip + "_note"));
            }
            return lines.ToArray();
        }
    }
}
