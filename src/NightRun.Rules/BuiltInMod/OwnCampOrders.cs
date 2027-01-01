using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;






    public static class OwnCampOrders
    {

        public static Func<string> Load;
        public static Action<string> Save;
        public static Func<string, int> Price;

        private const int PageSize = 4;
        private static readonly int[] Counts = { 1, 3, 5, 10 };
        private static readonly string[] Classes = { "daily", "food", "medicine", "material" };
        private static readonly string[][] Own =
        {
            new[] { "shampoo", "toilet_paper", "paper_towel", "toothpaste", "water_filter" },
            new[] { "cup_noodle", "processed_meat", "nutrifruit", "galaxy_blend", "water_ration_small" },
            new[] { "bandage_item", "hemostatic_bandage_item", "topical_bandage_item", "rubbing_alcohol", "salve" },
            new[] { "nuts_metal", "wire", "printer_plastic", "common_ore", "kotton_fabric" },
        };
        private static Func<Row[]> _list;

        internal static void Register(Func<string, object> lookup)
        {
            var add = (Action<string, Row>)lookup("register_camp_order");
            _list = (Func<Row[]>)lookup("camp_orders");
            for (int c = 0; c < Classes.Length; c++)
                foreach (string item in Own[c]) add("nightrun.order_" + item, OwnCamp.R("source", "nightrun", "class", Classes[c], "item", item));
        }




        internal static void Depart(Row ctx)
        {
            string saved = Load != null ? Load() : "";
            string[] s = (saved ?? "").Split('|');
            int n, paid;
            if (s.Length != 3 || !int.TryParse(s[1], out n) || !int.TryParse(s[2], out paid)) return;
            OwnCamp.Set(ctx, "camp.order_at", Array.FindIndex(_list(), o => (string)o["item"] == s[0]) + 1);
            OwnCamp.Set(ctx, "camp.order_n", n);
            OwnCamp.Set(ctx, "camp.order_paid", paid);
        }


        internal static void End(Row ctx)
        {
            if (Save == null) return;
            int at = OwnCamp.Get(ctx, "camp.order_new_at");
            if (at > 0) Save((string)_list()[at - 1]["item"] + "|" + OwnCamp.Get(ctx, "camp.order_new_n") + "|" + OwnCamp.Get(ctx, "camp.order_new_paid"));
            else if (OwnCamp.Get(ctx, "camp.order_got") != 0) Save("");
        }



        private static bool Due(Row x) { return OwnCamp.Get(x, "camp.order_n") > 0 && OwnCamp.Get(x, "camp.order_got") == 0; }


        internal static object Buttons(Row x, int no)
        {
            var l = new List<object>();
            bool due = Due(x);
            if (due)
            {
                int at = OwnCamp.Get(x, "camp.order_at");
                object text = at > 0 ? new object[] { OwnCamp.Text + "order_take_what", Item((string)_list()[at - 1]["item"]), OwnCamp.Get(x, "camp.order_n") } : (object)(OwnCamp.Text + "order_take");
                l.Add(OwnCamp.R("first", true, "text", text, "act", Act(y => Take(y, no))));
            }
            Row order = OwnCamp.R("text", OwnCamp.Text + "order", "pays", OwnCamp.Text + "order_how", "act", Act(y => Say(y, no, "order_ask", ClassButtons(no))));
            if (due || OwnCamp.Get(x, "camp.order_new_at") > 0) order["can"] = OwnCamp.Text + "order_waiting";
            else if (OwnCamp.Rep(x) < OwnCamp.Trusted) order["can"] = new object[] { OwnCamp.Text + "order_need_rep", OwnCamp.Trusted };
            l.Add(order);
            return l.ToArray();
        }

        private static object[] ClassButtons(int no)
        {
            var l = new List<object>();
            foreach (string c in Classes)
            {
                string cls = c;
                l.Add(OwnCamp.R("text", OwnCamp.Text + "order_" + cls, "act", Act(y => ItemPage(y, no, cls, 0))));
            }
            l.Add(Leave());
            return l.ToArray();
        }


        private static void ItemPage(Row x, int no, string cls, int page)
        {
            Row[] all = _list();
            var mine = new List<int>();
            for (int i = 0; i < all.Length; i++) if ((string)all[i]["class"] == cls) mine.Add(i);
            bool pages = mine.Count > PageSize;
            int from = pages ? page * (PageSize - 1) : 0, to = pages ? Math.Min(mine.Count, from + PageSize - 1) : mine.Count;
            var l = new List<object>();
            for (int i = from; i < to; i++)
            {
                int at = mine[i];
                string item = (string)all[at]["item"];
                l.Add(OwnCamp.R("text", new object[] { OwnCamp.Text + "order_item", Item(item), Total(all[at], 1) }, "act", Act(y => CountPage(y, no, at))));
            }
            if (pages) l.Add(OwnCamp.R("text", "nightrun.pick.next", "act", Act(y => ItemPage(y, no, cls, to < mine.Count ? page + 1 : 0))));
            l.Add(Leave());
            Say(x, no, "order_ask", l.ToArray());
        }

        private static void CountPage(Row x, int no, int at)
        {
            Row o = _list()[at];
            int cash = (int)OwnCamp.Do(x, "cash")["value"];
            var l = new List<object>();
            foreach (int count in Counts)
            {
                int n = count, total = Total(o, n);
                Row b = OwnCamp.R("text", new object[] { OwnCamp.Text + "order_count", n, total, o["markup"] }, "act", Act(y => Buy(y, no, at, n)));
                if (cash < total) b["can"] = "nightrun.run.ins_no_money";
                l.Add(b);
            }
            l.Add(Leave());
            Say(x, no, "order_how_many", l.ToArray());
        }

        private static void Buy(Row x, int no, int at, int n)
        {
            int total = Total(_list()[at], n);
            if (!(bool)OwnCamp.Do(x, "pay", OwnCamp.R("amount", total))["ok"]) return;
            OwnCamp.Set(x, "camp.order_new_at", at + 1);
            OwnCamp.Set(x, "camp.order_new_n", n);
            OwnCamp.Set(x, "camp.order_new_paid", total);
            Say(x, no, "order_ok");
        }

        private static void Take(Row x, int no)
        {
            int at = OwnCamp.Get(x, "camp.order_at");
            OwnCamp.Set(x, "camp.order_got", 1);
            if (at == 0)
            {
                OwnCamp.Do(x, "earn", OwnCamp.R("amount", OwnCamp.Get(x, "camp.order_paid")));
                Say(x, no, "order_gone");
                return;
            }
            OwnCamp.Do(x, "give_item", OwnCamp.R("item", _list()[at - 1]["item"], "count", OwnCamp.Get(x, "camp.order_n")));
            Say(x, no, "order_here");
        }


        private static int Total(Row order, int n)
        {
            int price = Price != null ? Price((string)order["item"]) : 0;
            return Math.Max(1, (int)(((long)price * n * (100 + (int)order["markup"]) + 99) / 100));
        }

        private static void Say(Row x, int no, string line, object[] choices = null)
        {
            OwnCamp.Do(x, "show_dialog", OwnCamp.R("who", OwnCamp.Text + "vendor" + (no + 1), "look", OwnCampPeople.VendorLooks[no], "lines", OwnCamp.Text + line, "choices", choices ?? new object[0]));
        }

        private static Row Item(string id) { return OwnCamp.R("item", id); }
        private static Row Leave() { return OwnCamp.R("text", "nightrun.battle.btn_leave"); }
        private static Action<Row> Act(Action<Row> f) { return f; }
    }
}
