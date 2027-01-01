using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal static class OwnCampWild
    {
        internal const string Dog = "nightrun.wild_dog", Machine = "nightrun:camp_machine";

        internal static readonly string[] Dens = { "dogs_heap", "dogs_scrap", "dogs_poison" };
        private const int DogGuard = 4, SpreadAt = 2;
        private const int SmallMachinePerMille = 800;
        private const string Hunting = "dog_hunting", Helper = "camp_helper", HelperHp = "camp.helper";
        private const int HelperFull = 50, HelperHurt = -5;

        internal static void Register(string source, Func<string, object> lookup)
        {
            ((Action<string, Row>)lookup("register_enemy"))(Dog, OwnCamp.R("source", source, "like", "rat", "name", OwnCamp.Text + "dog", "desc", OwnCamp.Text + "dog_desc", "picture", "nightrun:nr_wild_dog", "body", source + ":dog", "body_width", 110, "body_height", 105,
                "hp", 35, "move", 5, "damage", 10, "hit", 75, "pack", "wild_dogs", "guard", DogGuard, "rout_pct", 50, "deck", OwnCamp.R("rat_flank", 4), "dash", false));
            var state = (Action<string, string, Row>)lookup("register_state");
            var moment = (Action<string, string, string, Row, Action<Row>>)lookup("register_moment");
            state(source, Hunting, OwnCamp.R("ends", "room", "fields", OwnCamp.R("turns", 0)));
            moment(source, "camp_dog_turn", "acted", null, CountDogTurn);
            ((Action<string, string, Row, Func<Row, object>>)lookup("register_commander"))(source, "camp_dogs", OwnCamp.R("foes", Dog), Lead);

            var ground = (Action<string, string, Row>)lookup("register_ground");
            ground(source, "camp_poison", Thing("poison", "patch", "picture", "nr_camp_poison", "damage", 10, "avoid", true, "leave", "stay"));
            ground(source, "camp_scrap", Thing("scrap", "patch", "damage", 5, "bleed", true, "avoid", true, "leave", "stay", "picture", Array.ConvertAll(new[] { "a", "b", "c", "d", "e", "f" }, c => "nr_camp_scrap_" + c)));
            ground(source, "camp_heap", Thing("heap", "tall", "picture", "nr_camp_heap", "leave", "stay", "topple", OwnCamp.R("cells", 2, "pain", 40, "stun", 1, "ap", 1, "into", "camp_heap_down", "into_wide", "camp_heap_down_wide")));
            ground(source, "camp_heap_down", Thing("heap_down", "cover", "picture", "nr_camp_heap_down", "leave", "stay"));
            ground(source, "camp_heap_down_wide", Thing("heap_down", "cover", "picture", "nr_camp_heap_down_wide", "width", 2, "leave", "stay"));

            var fallen = (Action<string, string, int>)((id, picture, width) => ground(source, "shelf_" + id, Thing("shelf_down", "cover", "picture", "nr_shelf_down_" + picture, "width", width, "leave", "stay")));
            foreach (string way in new[] { "n", "s", "e", "w" }) fallen("fallen_" + way, way, 1);
            foreach (string way in new[] { "e", "w" }) fallen("wide_" + way, "wide_" + way, 2);
            foreach (string way in new[] { "n", "s" }) { fallen("up_" + way, way + "_up", 1); fallen("low_" + way, way + "_low", 1); }
            ground(source, "camp_machine", Thing("machine", "tall", "picture", "item:ruined_machine_small", "desc", OwnCamp.Text + "ground_machine_desc", "leave", "stay"));
            foreach (string name in new[] { "shell", "tank" }) ground(source, "camp_" + name, Thing(name, "tall", "picture", "nr_camp_" + name, "leave", "stay"));
            foreach (string name in new[] { "pipe", "shelf_down", "slab", "dumpster" }) ground(source, "camp_" + name, Cover(name, 2));
            foreach (string name in new[] { "concrete", "rubble_wall", "tin_panel", "sandbags", "engine", "tyres", "oil_drum", "valve" }) ground(source, "camp_" + name, Cover(name, 1));
            foreach (string name in new[] { "warning", "rebar" }) ground(source, "camp_" + name, Standing(name));
            foreach (string name in new[] { "stones", "cable" }) ground(source, "camp_" + name, Decor(name));

            ground(source, "camp_stall", Cover("stall", 2));
            foreach (string name in new[] { "locker", "crates", "partition", "wardrobe" }) ground(source, "camp_" + name, Thing(name, "tall", "picture", "nr_camp_" + name, "leave", "stay"));
            foreach (string name in new[] { "counter_tin", "counter_cloth", "locker_down", "barrel_fire", "water_barrel", "spool_table", "parts_crate", "seat_crate" }) ground(source, "camp_" + name, Cover(name, 1));
            foreach (string name in new[] { "sign", "chair", "lamp_post" }) ground(source, "camp_" + name, Standing(name));
            foreach (string name in new[] { "rug_red", "rug_ochre", "pallet" }) ground(source, "camp_" + name, Decor(name));

            foreach (string name in new[] { "bed", "bed_floor" }) ground(source, "camp_" + name, Cover(name, 2));
            foreach (string name in new[] { "dresser", "can_shelf", "water_jar", "wash_stand", "suitcases", "stool", "laundry", "stove" }) ground(source, "camp_" + name, Cover(name, 1));
            foreach (string name in new[] { "cushion", "boots", "bear", "clothesline", "plant", "lantern", "books" }) ground(source, "camp_" + name, Standing(name));

            RegisterHelper(source, lookup, moment);
        }

        private static Row Thing(string name, string form, params object[] more)
        {
            Row r = OwnCamp.R(more);
            r["name"] = OwnCamp.Text + "ground_" + name;
            r["form"] = form;
            return r;
        }

        private static Row Cover(string name, int width) { return Thing(name, "cover", "picture", "nr_camp_" + name, "width", width, "sturdy", true, "leave", "stay"); }

        private static Row Decor(string name) { return Thing(name, "patch", "picture", "nr_camp_" + name, "side", "none", "leave", "stay"); }

        private static Row Standing(string name) { Row r = Decor(name); r["stands"] = true; return r; }

        internal static void Depart(Row ctx, int rep)
        {
            OwnCamp.Set(ctx, "camp.machine", OwnCamp.Roll(ctx, SmallMachinePerMille) ? 1 : 2);
            foreach (Row room in (Row[])ctx["rooms"])
            {
                int den = Array.IndexOf(Dens, (string)room["rooms"]);
                if (den >= 0) OwnCamp.Set(ctx, "camp.dogs", den);
            }
            if (rep >= OwnCamp.Sworn) OwnCamp.Set(ctx, HelperHp, HelperFull);
        }

        internal static void Room(Row ctx, string kind)
        {
            if (!kind.StartsWith("dogs_")) return;
            string hard = (string)ctx["difficulty"];
            int fewer = hard == "master" ? 0 : hard == "expert" ? 1 : 2;
            if (fewer > 0) OwnCamp.Do(ctx, "people", OwnCamp.R("n", -fewer));
            OwnCamp.Do(ctx, "send_home", OwnCamp.R("item", OwnCamp.Get(ctx, "camp.machine") == 2 ? "ruined_machine_medium" : "ruined_machine_small"));
        }



        private static void CountDogTurn(Row ctx)
        {
            var who = (Row)ctx["who"];
            if ((string)who["kind"] == Dog && (int)who["hostile"] == 1) OwnCamp.Do(ctx, "set_state", OwnCamp.R("name", Hunting, "vars", OwnCamp.R("turns", Turns(who) + 1)));
        }

        private static int Turns(Row dog)
        {
            object s;
            return ((Row)dog["states"]).TryGetValue(Hunting, out s) ? (int)((Row)s)["turns"] : 0;
        }

        private static object Lead(Row ctx)
        {
            var units = (Row[])ctx["units"];
            Row hero = Array.Find(units, u => (bool)u["hero"]);
            var orders = new List<Row>();
            var taken = new List<Row>();
            foreach (Row foe in (Row[])ctx["foes"])
            {
                Row dog = Array.Find(units, u => (int)u["id"] == (int)foe["id"]);
                bool spread = Turns(dog) % 2 == 0;
                string name = spread ? "move" : "rat_flank";
                Row card = Array.Find((Row[])foe["cards"], c => (string)c["card"] == name);
                if (card == null) continue;
                if (!spread) { orders.Add(OwnCamp.R("who", foe["id"], "card", name)); continue; }
                var cells = new List<Row>((Row[])card["cells"]);
                if (cells.Count == 0) continue;

                cells.Sort((a, b) => Order(a, b, hero, taken));
                taken.Add(cells[0]);
                orders.Add(OwnCamp.R("who", foe["id"], "card", name, "cells", cells.GetRange(0, Math.Min(6, cells.Count)).ToArray(), "hold", true));
            }
            return orders;
        }

        private static int Order(Row a, Row b, Row hero, List<Row> taken)
        {
            int d = Math.Abs(Far(a, hero) - SpreadAt) - Math.Abs(Far(b, hero) - SpreadAt);
            if (d != 0) return d;
            d = Apart(b, taken) - Apart(a, taken);
            if (d != 0) return d;
            d = (int)a["y"] - (int)b["y"];
            return d != 0 ? d : (int)a["x"] - (int)b["x"];
        }

        private static int Apart(Row cell, List<Row> taken)
        {
            int least = 99;
            foreach (Row t in taken) least = Math.Min(least, Far(cell, t));
            return least;
        }


        private static int Far(Row a, Row b) { return Math.Max(Math.Abs((int)a["x"] - (int)b["x"]), Math.Abs((int)a["y"] - (int)b["y"])); }



        private static void RegisterHelper(string source, Func<string, object> lookup, Action<string, string, string, Row, Action<Row>> moment)
        {
            var ally = (Action<string, string, Row>)lookup("register_ally");
            var act = (Action<string, string, Row, Action<Row>>)lookup("register_action");
            ally(source, Helper, OwnCamp.R("name", OwnCamp.Text + "helper", "desc", OwnCamp.Text + "helper_desc", "picture", "nr_scav", "body", "nightrun:scav", "hp", HelperFull, "ap", 3, "move", 4,
                "eats_not", new string[0], "control", "self", "brain", new Func<Row, object>(Fight), "down", "stay", "leave", "gone"));
            act(source, "camp_helper_hit", OwnCamp.R("name", OwnCamp.Text + "helper_hit", "who", Helper, "pick", "unit", "range", 1, "ap", 2),
                ctx => OwnCamp.Do(ctx, "strike", OwnCamp.R("target", ctx["target"], "melee", true, "damage", 18, "hit", 75)));
            moment(source, "camp_helper_in", "round_start", null, Enter);
            moment(source, "camp_helper_hp", "unit_end", OwnCamp.R("who", Helper), ctx => { if (!(bool)ctx["preview"]) OwnCamp.Set(ctx, HelperHp, (int)((Row)ctx["who"])["hp"]); });
            moment(source, "camp_helper_down", "downed", OwnCamp.R("who", Helper), ctx =>
            {
                OwnCamp.Set(ctx, HelperHp, 0);
                object by;
                if (ctx.TryGetValue("by", out by) && (bool)((Row)by)["hero"]) OwnCamp.AddRep(ctx, HelperHurt, "rep_helper");
            });
        }


        private static void Enter(Row ctx)
        {
            if ((int)ctx["round"] != 1 || OwnCamp.Get(ctx, "camp.in_wild") == 0) return;
            int hp = OwnCamp.Get(ctx, HelperHp);
            if (hp == 0) return;
            var hero = (Row)ctx["hero"];
            for (int i = 0; i < 9; i++)
            {
                Row cell = OwnCamp.R("x", (int)hero["x"] + 1 - i / 3, "y", (int)hero["y"] + 1 - i % 3);
                if ((bool)OwnCamp.Do(ctx, "place", OwnCamp.R("kind", Helper, "cell", cell, "hp", hp))["ok"]) return;
            }
        }


        private static object Fight(Row ctx)
        {
            var units = (Row[])ctx["units"];
            Row[] foes = Array.FindAll(units, u => !(bool)u["ours"] && !(bool)u["down"] && (bool)u["hostile"]);
            Row hit = Array.Find((Row[])ctx["acts"], a => (string)a["act"] == "camp_helper_hit" && Array.Exists(foes, f => (int)f["id"] == (int)a["target"]));
            if (hit != null) return hit;
            bool quiet = foes.Length == 0;
            Row[] to = quiet ? new[] { (Row)ctx["hero"] } : foes;
            object v;
            Row[] ground = ctx.TryGetValue("ground", out v) ? (Row[])v : new Row[0];
            Row best = null;
            int least = Math.Max(Near((Row)ctx["who"], to), quiet ? 2 : 0);
            foreach (Row move in (Row[])ctx["moves"])
            {
                var cell = (Row)move["move"];
                int far = Near(cell, to);
                if (far >= least || quiet && Array.Exists(ground, g => InRing(g, cell))) continue;
                best = move;
                least = far;
            }
            return best;
        }

        private static bool InRing(Row thing, Row cell) { return ((string)thing["kind"]).EndsWith("camp_machine") && Far(thing, cell) <= DogGuard; }

        private static int Near(Row from, Row[] to)
        {
            int least = 99;
            foreach (Row t in to) least = Math.Min(least, Far(from, t));
            return least;
        }
    }
}
