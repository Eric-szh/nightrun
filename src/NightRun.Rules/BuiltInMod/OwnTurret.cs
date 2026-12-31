using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;






    public static partial class OwnTurret
    {

        internal const string Kind = "turret", State = "turret", Item = "nightrun.turret";

        internal const string Cell = "cell", Draw = "draw", Gain = "gain", Most = "most", Armor = "armor";

        internal const string Paid = "paid";

        internal const string Has = "has_", Used = "used_", Data = "data_";
        internal const int Hp = 40;
        private const int WholeRoom = 4;

        internal const int PlaceAp = 1, BackAp = 1, SwapAp = 2, AlertLo = 2, AlertHi = 4;





        internal static Func<object, Row> FromItem;
        internal static Action<object, int, int[]> ToItem;

        internal static Func<Row, object> Ahead;

        public static void Register(string source, Func<string, object> lookup)
        {
            var ally = (Action<string, string, Row>)lookup("register_ally");
            var state = (Action<string, string, Row>)lookup("register_state");
            var moment = (Action<string, string, string, Row, Action<Row>>)lookup("register_moment");
            var action = (Action<string, string, Row, Action<Row>>)lookup("register_action");
            var item = (Action<string, string, Row>)lookup("register_ally_item");


            state(source, State, new Row { { "on", "unit" }, { "ends", "trip" }, { "fields", new Row { { Cell, 0 }, { Draw, 100 }, { Gain, 2 }, { Most, 4 }, { Paid, 0 }, { Armor, new int[0] } } } });

            ally(source, Kind, new Row
            {
                { "name", "nightrun.item.turret_name" }, { "desc", Ask(who => TreeVar(who, Walk) > 0 ? "nightrun.turret.desc_wheel" : "nightrun.turret.desc") }, { "icon", "nr_turret" }, { "picture", Ask(Picture) }, { "body_width", 105 }, { "body_height", 114 }, { "hp", Ask(who => Hp + TreeVar(who, UpHp)) }, { "move", Ask(who => TreeVar(who, Walk)) }, { "opens_doors", Ask(who => TreeVar(who, Walk) > 0) }, { "on_hit", (Func<Row, Row>)Soak }, { "on_hit_when", Ask(who => TreeVar(who, Shield) > 0) },
                { "armor", Ask(Plates) }, { "armor_plain", true }, { "eats", new[] { "stun" } }, { "stun_keeps", true },
                { "control", "player" }, { "down", "stay" }, { "unseen", "look" }, { "leave", "stay" },

                { "ap", 0 }, { "ap_keep", true }, { "ap_start", 0 }, { "ap_max", Ask(who => Var(who, Most)) },
                { "head", Ask(who => Powered(who) ? null : "nightrun.turret.no_power") }, { "down_head", Ask(who => TreeVar(who, Rising) == 1 ? "nightrun.turret.rising" : null) }, { "tip", Ask(Lines) },
                { "sounds", new Row { { "place", "turret_place" }, { "back", "turret_back" }, { "hurt", "hit_armor" }, { "down", "turret_down" }, { "move", "turret_walk" } } },
            });
            moment(source, "turret_charge", "turn_start", new Row { { "who", Kind } }, Charge);
            RegisterParts(source, lookup);
            RegisterBoard(source, lookup);
            RegisterTree(source, lookup);

            item(source, Item, new Row
            {
                { "ally", Kind }, { "from", "utility" }, { "leave", "stay" }, { "extract", "lose" }, { "weapon", true }, { "cell", true },
                { "refund", (Func<Row, object>)GiveBack },
                { "read", (Func<Row, Row>)(x => FromItem != null ? FromItem(x["item"]) : null) },
                { "write", (Action<Row>)(x => { if (ToItem != null) ToItem(x["item"], (int)x["hp"], (int[])x["armor_dur"]); }) },
            });
            HeroButtons(source, action);
        }



        private static void HeroButtons(string source, Action<string, string, Row, Action<Row>> action)
        {
            var mine = new[] { Item };
            action(source, "turret_place", new Row { { "name", "nightrun.turret.place" }, { "desc", "nightrun.turret.place_desc" }, { "icon", "nr_icon_act_turretplace" }, { "from_item", mine }, { "pick", "near" }, { "ap", PlaceAp }, { "cells", (Func<Row, object>)(at => Ahead(at)) } }, ctx =>
            {
                Row put = Do(ctx, "place", "item", ctx["item"], "cell", ctx["cell"]);
                if (!(bool)put["ok"]) { Do(ctx, "refuse"); return; }
                Do(ctx, "add_ap", "target", put["id"], "amount", -99);
                Placed(ctx, put["id"]);
                Do(ctx, "alert", "lo", AlertLo, "hi", AlertHi);
            });
            action(source, "turret_back", Beside("back", "nr_icon_act_turretback", BackAp, true, at => null), ctx =>
            {
                var t = (Row)ctx["target"];
                if (StateIn(t, Tree) != null)
                {
                    Set(ctx, t["id"], Tree, new Row { { BackAt, ctx["round"] } });
                    Do(ctx, "set_state", "name", TookBack);
                }
                if (!(bool)Do(ctx, "take_back", "target", t)["ok"]) Do(ctx, "refuse");
            });
            action(source, "turret_battery", Beside("battery", "nr_icon_act_turretbattery", SwapAp, false, at => (int)((Row)at["hero"])["spare_cells"] == 0 ? "nightrun.turret.no_spare" : null), ctx =>
            {
                Row got = Do(ctx, "swap_cell", "target", ctx["target"]);
                if (!(bool)got["ok"]) { Do(ctx, "refuse", "why", "nightrun.turret.no_spare"); return; }
                Do(ctx, "set_state", "target", ctx["target"], "name", State, "vars", new Row { { Cell, (int)got["left"] * 10 } });
                if (StateIn((Row)ctx["target"], Tree) != null) Do(ctx, "set_state", "target", ctx["target"], "name", Tree, "vars", new Row { { Full, (int)got["max"] * 10 } });
            });
        }


        private static Row Beside(string name, string icon, int ap, bool fallen, Func<Row, object> why)
        {
            return new Row
            {
                { "name", "nightrun.turret." + name }, { "desc", "nightrun.turret." + name + "_desc" }, { "icon", icon }, { "items", new[] { Item } }, { "pick", "unit" }, { "side", "ally" }, { "range", 1 }, { "fallen", fallen }, { "ap", ap },
                { "can", (Func<Row, object>)(at => { object t; return at.TryGetValue("target", out t) && StateIn((Row)t) == null ? (object)false : why(at); }) },
            };
        }




        private static void Charge(Row ctx)
        {
            Row s = StateIn((Row)ctx["who"]);
            if (s == null) return;
            Row vars = Unused(s);
            int cell = (int)s[Cell], draw = (int)s[Draw];
            int n = (bool)ctx["stunned"] ? 0 : Math.Min((int)s[Gain], Math.Min((int)s[Most] - (int)ctx["ap"], cell / draw));
            int paid = Math.Min((int)s[Paid], (int)ctx["ap"]);
            if (n > 0)
            {
                int got = (int)Do(ctx, "add_ap", "amount", n)["done"], left = cell - draw * got;
                paid += got;
                vars[Cell] = left;
                Do(ctx, "drain", "amount", Whole(cell) - Whole(left));
            }
            vars[Paid] = paid;
            Do(ctx, "set_state", "name", State, "vars", vars);
            if (StateIn((Row)ctx["who"], Tree) != null) Do(ctx, "set_state", "name", Tree, "vars", new Row { { Shot, new int[0] }, { Free, FreeLeft(TreeVar((Row)ctx["who"], Free), (int)ctx["ap"]) } });
        }


        private static Row Unused(Row s)
        {
            var vars = new Row();
            foreach (string k in s.Keys) if (k.StartsWith(Used, StringComparison.Ordinal) && (int)s[k] != 0) vars[k] = 0;
            return vars;
        }


        internal static int Price(int[] n, int used, int many) { return used % many != 0 ? 0 : n[AtAp] + used / many; }


        internal static Row After(Row s, string key, int used, int cost) { return new Row { { Used + key, used + 1 }, { Paid, Math.Max(0, (int)s[Paid] - cost) } }; }


        private static int FreeLeft(int free, int ap) { return Math.Min(free, ap); }


        private static object GiveBack(Row at)
        {
            var item = (Row)at["item"];
            Row s = StateIn(item);
            if (s == null) return null;
            if (TreeVar(item, Wait) > 0) return new Row { { "states", new Row { { Tree, new Row { { Kept, item["ap"] } } } } } };

            int ap = (int)item["ap"], cell = (int)s[Cell], n = Math.Min(ap - FreeLeft(TreeVar(item, Free), ap), (int)s[Paid]);
            int left = Math.Max(cell, Math.Min((int)item["energy_max"] * 10, cell + (int)s[Draw] * n));
            return new Row { { "energy", Whole(left) - Whole(cell) }, { "states", new Row { { State, new Row { { Cell, left }, { Paid, 0 } } } } } };
        }


        private static int Whole(int tenths) { return (tenths + 9) / 10; }

        private static bool Powered(Row who) { Row s = StateIn(who); return s == null || (int)s[Cell] >= (int)s[Draw]; }




        private static object Picture(Row who) { return (TreeVar(who, Walk) > 0 ? "nr_turret_wheel" : "nr_turret") + ((bool)who["down"] || Powered(who) ? "" : "_off"); }

        private static object Lines(Row who)
        {
            Row s = StateIn(who);
            if (s == null) return null;
            return new[] { new object[] { "nightrun.turret.tip_cell", (int)s[Cell] / 10 }, new object[] { "nightrun.turret.tip_gain", (int)s[Gain], (int)s[Most] } };
        }

        private static object Plates(Row who)
        {
            Row s = StateIn(who);
            var a = s != null ? (int[])s[Armor] : new int[0];
            if (a.Length < 5) return null;
            var l = new List<Row>();
            for (int i = 0; i + 4 < a.Length; i += 5) l.Add(new Row { { "prot", a[i] }, { "eff", a[i + 1] }, { "dur", a[i + 2] }, { "max", a[i + 3] }, { "temp", a[i + 4] } });
            return l;
        }




        private static Func<Row, object> Ask(Func<Row, object> f) { return at => f((Row)at["who"]); }

        private static object Var(Row who, string key) { Row s = StateIn(who); return s != null ? s[key] : null; }


        private static Row StateIn(Row who) { return StateIn(who, State); }
        private static Row StateIn(Row who, string name) { object v; return ((Row)who["states"]).TryGetValue(name, out v) ? (Row)v : null; }


        private static Row On(Row at, string key, string name) { object v; return at.TryGetValue(key, out v) ? StateIn((Row)v, name) : null; }


        private static Func<Row, Row> Value(Func<Row, int> f) { return q => new Row { { "value", f(q) } }; }

        private static Row[] Units(Row ctx) { return (Row[])Do(ctx, "look")["units"]; }

        private static Row Do(Row ctx, string act, params object[] pairs)
        {
            var a = new Row();
            for (int i = 0; i + 1 < pairs.Length; i += 2) a[(string)pairs[i]] = pairs[i + 1];
            return ((Func<Row, Row>)ctx[act])(a);
        }
    }
}
