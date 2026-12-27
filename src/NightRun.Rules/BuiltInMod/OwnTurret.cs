using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;






    internal static class OwnTurret
    {

        internal const string Kind = "turret", State = "turret", Item = "nightrun.turret";

        internal const string Cell = "cell", Draw = "draw", Gain = "gain", Most = "most", Armor = "armor";

        internal const string Paid = "paid";

        internal const string Has = "has_", Used = "used_", Data = "data_";
        internal const int GunCaliber = 10, Hp = 40;

        internal const int GunReach = 5;

        internal const int ArmAp = 0, GunShots = 1, GunDamage = 2, GunRecoil = 3, GunSuppress = 4, GunPierce = 5, GunPierceRecoil = 6;

        internal const int BeamDamage = 1, BeamRange = 2, BeamMore = 3, BeamSpare = 4, BeamBurn = 5;

        internal const int CallRange = 1, CallRounds = 2, CallPain = 3, CallCut = 4;

        internal const int MarkRange = 1, MarkCount = 2, MarkHit = 3, MarkCrit = 4, MarkBack = 5;




        internal const string Marked = "turret_marked", Rattled = "turret_rattled", Painter = "turret_painter";
        private const string Until = "until", Hit = "hit", Crit = "crit", Back = "back", Cut = "cut";

        private const string By = "by", Slot = "slot", Turn = "turn";
        private const int WholeRoom = 4;

        internal const int PlaceAp = 1, BackAp = 1, SwapAp = 2, AlertLo = 2, AlertHi = 4;





        internal static Func<object, Row> FromItem;
        internal static Action<object, int, int[]> ToItem;

        private sealed class Arm
        {
            internal string Name;

            internal int Fits;

            internal object[] Button;

            internal Func<Row, int[], int, bool> Do;

            internal int Reach = -1, Many = -1;

            internal Func<Row, int[], object> Cells;

            internal Action<Row, int[], List<Row>> Ahead;

            internal string Sound;

            internal Func<string, int[], object[]> Says;
        }

        private static readonly Arm[] Arms =
        {
            new Arm { Name = "gun", Fits = 4, Button = new object[] { "desc", "nightrun.turret.gun_desc", "icon", "nr_icon_act_turretgun", "pick", "unit" }, Do = (ctx, n, no) => Shoot(ctx, n),
                Says = (key, n) => new object[] { key, n[GunShots], n[GunDamage], GunReach } },
            new Arm { Name = "laser", Fits = 1, Button = new object[] { "desc", "nightrun.turret.laser_desc", "icon", "nr_icon_act_turretlaser", "pick", "dir8", "noise", WholeRoom }, Do = (ctx, n, no) => Beam(ctx, n), Cells = Lit, Ahead = LitFrom,
                Says = (key, n) => new object[] { n[BeamSpare] > 0 ? key + "_spare" : key, n[BeamRange], n[BeamDamage] } },
            new Arm { Name = "speaker", Fits = 4, Button = new object[] { "desc", "nightrun.turret.speaker_desc", "icon", "nr_icon_act_turretspeaker" }, Do = (ctx, n, no) => Call(ctx, n), Cells = Around, Ahead = (at, n, l) => Ring(at, n[CallRange], l), Sound = "turret_speaker",
                Says = (key, n) => new object[] { key, n[CallRange], n[CallRounds] } },
            new Arm { Name = "marker", Fits = 9, Button = new object[] { "desc", "nightrun.turret.marker_desc", "icon", "nr_icon_act_turretmark", "pick", "unit" }, Do = Mark, Ahead = (at, n, l) => Ring(at, n[MarkRange], l), Reach = MarkRange, Many = MarkCount, Sound = "turret_marker",
                Says = (key, n) => new object[] { n[MarkCount] > 1 ? key + "_many" : key, n[MarkHit], n[MarkCount] } },
        };


        internal static bool Knows(string button)
        {
            foreach (Arm a in Arms) for (int i = 1; i <= a.Fits; i++) if (a.Name + i == button) return true;
            return false;
        }

        public static void Register(string source, Func<string, object> lookup)
        {
            var ally = (Action<string, string, Row>)lookup("register_ally");
            var state = (Action<string, string, Row>)lookup("register_state");
            var moment = (Action<string, string, string, Row, Action<Row>>)lookup("register_moment");
            var action = (Action<string, string, Row, Action<Row>>)lookup("register_action");
            var line = (Action<string, string, string, Row, object>)lookup("register_stat_line");
            var item = (Action<string, string, Row>)lookup("register_ally_item");

            var fields = new Row { { Cell, 0 }, { Draw, 100 }, { Gain, 2 }, { Most, 4 }, { Paid, 0 }, { Armor, new int[0] } };
            foreach (Arm a in Arms)
                for (int i = 1; i <= a.Fits; i++) { fields[Has + a.Name + i] = 0; fields[Used + a.Name + i] = 0; fields[Data + a.Name + i] = new int[0]; }

            state(source, State, new Row { { "on", "unit" }, { "ends", "trip" }, { "fields", fields } });

            ally(source, Kind, new Row
            {
                { "name", "nightrun.item.turret_name" }, { "desc", "nightrun.turret.desc" }, { "icon", "nr_turret" }, { "picture", Ask(Picture) }, { "hp", Hp },
                { "armor", Ask(Plates) }, { "armor_plain", true }, { "eats", new[] { "stun" } }, { "stun_keeps", true },
                { "control", "player" }, { "down", "stay" }, { "unseen", "look" }, { "leave", "stay" },

                { "ap", 0 }, { "ap_keep", true }, { "ap_start", 0 }, { "ap_max", Ask(who => Var(who, Most)) },
                { "head", Ask(who => Powered(who) ? null : "nightrun.turret.no_power") }, { "tip", Ask(Lines) },
            });
            moment(source, "turret_charge", "turn_start", new Row { { "who", Kind } }, Charge);
            foreach (Arm a in Arms) for (int i = 1; i <= a.Fits; i++) Button(source, action, a, i);


            state(source, Marked, new Row { { "on", "unit" }, { "ends", "room" }, { "badge", "nightrun.turret.marked" }, { "fields", new Row { { Hit, 0 }, { Crit, 0 }, { Back, 0 }, { By, 0 }, { Slot, 0 }, { Turn, 0 } } } });
            state(source, Rattled, new Row { { "on", "unit" }, { "ends", "room" }, { "badge", "nightrun.turret.rattled" }, { "fields", new Row { { Until, 0 }, { Cut, 0 } } } });
            state(source, Painter, new Row { { "on", "unit" }, { "ends", "room" } });
            moment(source, Rattled + "_over", "unit_end", new Row { { "state", Rattled } }, ctx => Expire(ctx, Rattled));
            moment(source, "turret_mark_back", "downed", new Row { { "state", Marked } }, Refund);

            foreach (string[] who in new[] { new[] { "you", Painter, "" }, new[] { "ally", State, "_turret" } })
            {
                line(source, "turret_mark_cover" + who[2], "through_cover", new Row { { "side", who[0] }, { "state", who[1] } }, Value(q => On(q, "vs", Marked) != null ? 1 : 0));
                line(source, "turret_mark_hit" + who[2], "hit", new Row { { "side", who[0] }, { "state", who[1] }, { "row", "nightrun.turret.marked" }, { "show_source", false } },
                    Value(q => { Row m = On(q, "vs", Marked); return m != null ? (int)m[Hit] : 0; }));
            }
            line(source, "turret_mark_crit", "crit", new Row { { "side", "you" }, { "state", Painter }, { "row", "nightrun.turret.marked" }, { "show_source", false } },
                Value(q => { Row m = On(q, "vs", Marked); return m != null ? (int)m[Crit] * 10 : 0; }));
            line(source, "turret_rattle_hit", "hit", new Row { { "side", "foe" }, { "state", Rattled }, { "row", "nightrun.turret.rattled" }, { "show_source", false } }, Value(q => -(int)On(q, "who", Rattled)[Cut]));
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
            action(source, "turret_place", new Row { { "name", "nightrun.turret.place" }, { "desc", "nightrun.turret.place_desc" }, { "icon", "nr_icon_act_turretplace" }, { "from_item", mine }, { "pick", "near" }, { "ap", PlaceAp }, { "cells", (Func<Row, object>)Ahead } }, ctx =>
            {
                Row put = Do(ctx, "place", "item", ctx["item"], "cell", ctx["cell"]);
                if (!(bool)put["ok"]) { Do(ctx, "refuse"); return; }
                Do(ctx, "add_ap", "target", put["id"], "amount", -99);
                Do(ctx, "alert", "lo", AlertLo, "hi", AlertHi);
            });
            action(source, "turret_back", Beside("back", "nr_icon_act_turretback", BackAp, true, at => null), ctx =>
            {
                if (!(bool)Do(ctx, "take_back", "target", ctx["target"])["ok"]) Do(ctx, "refuse");
            });
            action(source, "turret_battery", Beside("battery", "nr_icon_act_turretbattery", SwapAp, false, at => (int)((Row)at["hero"])["spare_cells"] == 0 ? "nightrun.turret.no_spare" : null), ctx =>
            {
                Row got = Do(ctx, "swap_cell", "target", ctx["target"]);
                if (!(bool)got["ok"]) { Do(ctx, "refuse", "why", "nightrun.turret.no_spare"); return; }
                Do(ctx, "set_state", "target", ctx["target"], "name", State, "vars", new Row { { Cell, (int)got["left"] * 10 } });
            });
        }


        private static object Ahead(Row at)
        {
            Row s = StateIn((Row)at["item"]);
            var l = new List<Row>();
            if (s == null) return l;
            foreach (Arm a in Arms)
                for (int i = 1; i <= a.Fits && a.Ahead != null; i++)
                    if ((int)s[Has + a.Name + i] == 1) a.Ahead(at, (int[])s[Data + a.Name + i], l);
            return l;
        }


        private static Row Beside(string name, string icon, int ap, bool fallen, Func<Row, object> why)
        {
            return new Row
            {
                { "name", "nightrun.turret." + name }, { "desc", "nightrun.turret." + name + "_desc" }, { "icon", icon }, { "items", new[] { Item } }, { "pick", "unit" }, { "side", "ally" }, { "range", 1 }, { "fallen", fallen }, { "ap", ap },
                { "can", (Func<Row, object>)(at => { object t; return at.TryGetValue("target", out t) && StateIn((Row)t) == null ? (object)false : why(at); }) },
            };
        }


        private static void Button(string source, Action<string, string, Row, Action<Row>> action, Arm arm, int no)
        {
            string key = arm.Name + no;
            var row = new Row { { "name", "nightrun.turret." + arm.Name }, { "who", Kind }, { "state", new object[] { State, Has + key, 1 } } };
            for (int k = 0; k + 1 < arm.Button.Length; k += 2) row[(string)arm.Button[k]] = arm.Button[k + 1];

            row["ap"] = Own(key, (at, n) => Cost(arm, n, (int)StateIn((Row)at["actor"])[Used + key]));
            var says = (string)row["desc"];
            row["desc"] = Own(key, (at, n) => arm.Says(says, n));
            if (arm.Reach >= 0) row["range"] = Own(key, (at, n) => n[arm.Reach]);
            if (arm.Cells != null) row["cells"] = Own(key, arm.Cells);
            action(source, "turret_" + key, row, ctx =>
            {
                Row s = StateIn((Row)ctx["actor"]);
                if (!arm.Do(ctx, (int[])s[Data + key], no)) { Do(ctx, "refuse"); return; }
                if (arm.Sound != null) Do(ctx, "play", "sound", arm.Sound);
                Do(ctx, "set_state", "name", State, "vars", new Row { { Used + key, (int)s[Used + key] + 1 }, { Paid, Math.Max(0, (int)s[Paid] - Cost(arm, (int[])s[Data + key], (int)s[Used + key])) } });
            });
        }


        private static int Cost(Arm arm, int[] n, int used)
        {
            int many = arm.Many < 0 ? 1 : n[arm.Many];
            return used % many != 0 ? 0 : n[ArmAp] + used / many;
        }


        private static Func<Row, object> Own(string key, Func<Row, int[], object> f) { return at => f(at, (int[])StateIn((Row)at["actor"])[Data + key]); }




        private static void Charge(Row ctx)
        {
            Row s = StateIn((Row)ctx["who"]);
            if (s == null) return;
            var vars = new Row();
            foreach (string k in s.Keys) if (k.StartsWith(Used, StringComparison.Ordinal)) vars[k] = 0;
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
        }


        private static object GiveBack(Row at)
        {
            var item = (Row)at["item"];
            Row s = StateIn(item);
            if (s == null) return null;
            int cell = (int)s[Cell], n = Math.Min((int)item["ap"], (int)s[Paid]);
            int left = Math.Max(cell, Math.Min((int)item["energy_max"] * 10, cell + (int)s[Draw] * n));
            return new Row { { "energy", Whole(left) - Whole(cell) }, { "states", new Row { { State, new Row { { Cell, left }, { Paid, 0 } } } } } };
        }


        private static int Whole(int tenths) { return (tenths + 9) / 10; }

        private static bool Powered(Row who) { Row s = StateIn(who); return s == null || (int)s[Cell] >= (int)s[Draw]; }




        private static bool Shoot(Row ctx, int[] n)
        {
            bool pierce = n[GunPierce] > 0 && Armored(ctx);
            return (bool)Do(ctx, "strike", "target", ctx["target"], "shots", n[GunShots], "damage", n[GunDamage], "caliber", pierce ? n[GunPierce] : GunCaliber, "ammo", pierce ? "piercing" : "standard",
                "gun_class", "smg", "range", GunReach, "recoil", n[pierce ? GunPierceRecoil : GunRecoil], "suppress", n[GunSuppress] > 0, "noise", WholeRoom)["ok"];
        }


        private static bool Armored(Row ctx)
        {
            int id = (int)((Row)ctx["target"])["id"];
            foreach (Row u in Units(ctx)) if ((int)u["id"] == id) return (int)u["armor"] > 0;
            return false;
        }


        private static bool Beam(Row ctx, int[] n)
        {
            var a = new List<object> { "range", n[BeamRange], "damage", n[BeamDamage], "through", true, "more", n[BeamMore], "wear", n[BeamBurn], "sound", "turret_laser", "look", "laser" };
            if (n[BeamSpare] > 0) { a.Add("spare"); a.Add("hero"); }
            return (bool)Do(ctx, "strike_line", a.ToArray())["ok"];
        }


        private static object Lit(Row at, int[] n) { return Do(at, "line", "range", n[BeamRange], "through", true)["cells"]; }


        private static void LitFrom(Row at, int[] n, List<Row> l)
        {
            l.AddRange((Row[])Do(at, "line", "from", at["cell"], "dir", "all", "range", n[BeamRange], "through", true)["cells"]);
        }





        private static bool Call(Row ctx, int[] n)
        {
            var me = (Row)ctx["actor"];
            bool any = false, drawn = false;
            foreach (Row u in Units(ctx))
            {
                if ((bool)u["ours"] || (bool)u["down"] || !Within((int)u["x"] - (int)me["x"], (int)u["y"] - (int)me["y"], n[CallRange])) continue;
                Row called = Do(ctx, "retarget", "target", u["id"], "rounds", n[CallRounds], "why", "nightrun.turret.drawn");
                bool moved = (bool)called["ok"];
                if (!moved && !called.ContainsKey("already")) continue;
                drawn = true;
                if (Rattle(ctx, u["id"], n) || moved) any = true;
            }
            if (any) return true;

            if (drawn) { Do(ctx, "refuse", "why", "nightrun.turret.drawn_already"); return false; }
            Row lured = Do(ctx, "lure", "about", me, "range", n[CallRange]);
            if ((bool)lured["ok"]) { Rattle(ctx, lured["id"], n); return true; }
            Do(ctx, "refuse", "why", "nightrun.turret.nobody");
            return false;
        }


        private static bool Rattle(Row ctx, object id, int[] n)
        {
            bool hurt = n[CallPain] > 0 && (int)Do(ctx, "add_pain", "target", id, "amount", n[CallPain])["done"] != 0;
            bool off = n[CallCut] > 0 && Raise(ctx, id, Rattled, new Row { { Until, (int)ctx["round"] + n[CallRounds] - 1 }, { Cut, n[CallCut] } });
            return hurt || off;
        }


        private static bool Mark(Row ctx, int[] n, int slot)
        {
            int me = (int)((Row)ctx["actor"])["id"], id = (int)((Row)ctx["target"])["id"], last = 0;
            var mine = new List<KeyValuePair<int, int>>();
            Row[] all = Units(ctx);
            foreach (Row u in all)
            {
                Row m = (bool)u["ours"] || (bool)u["down"] ? null : (Row)Do(ctx, "get_state", "target", u["id"], "name", Marked)["vars"];
                if (m == null || m.Count == 0) continue;
                last = Math.Max(last, (int)m[Turn]);

                if ((int)u["id"] != id && ((int)m[By] == me && (int)m[Slot] == slot || !Array.Exists(all, x => (int)x["id"] == (int)m[By] && !(bool)x["down"]))) mine.Add(new KeyValuePair<int, int>((int)m[Turn], (int)u["id"]));
            }
            var vars = new Row { { Hit, n[MarkHit] }, { Crit, n[MarkCrit] }, { Back, n[MarkBack] }, { By, me }, { Slot, slot }, { Turn, last + 1 } };
            if (!Raise(ctx, id, Marked, vars)) { Do(ctx, "refuse", "why", "nightrun.turret.marked_already"); return false; }
            mine.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i <= mine.Count - n[MarkCount]; i++) Do(ctx, "drop_state", "target", mine[i].Value, "name", Marked);
            Do(ctx, "set_state", "target", ctx["hero"], "name", Painter);
            return true;
        }


        private static bool Raise(Row ctx, object id, string name, Row vars)
        {
            Row now = Do(ctx, "get_state", "target", id, "name", name);
            var old = (Row)now["vars"];
            bool more = !(bool)now["has"];
            if (!more)
                foreach (string k in new List<string>(vars.Keys))
                    if (k == By || k == Slot || k == Turn) continue;
                    else if ((int)old[k] < (int)vars[k]) more = true; else vars[k] = old[k];
            return more && (bool)Do(ctx, "set_state", "target", id, "name", name, "vars", vars)["ok"];
        }


        private static void Expire(Row ctx, string name)
        {
            if ((int)On(ctx, "who", name)[Until] <= (int)ctx["round"]) Do(ctx, "drop_state", "name", name);
        }


        private static void Refund(Row ctx)
        {
            Row m = On(ctx, "who", Marked);
            if ((int)m[Back] > 0) Do(ctx, "add_ap", "target", m[By], "amount", m[Back]);
        }


        private static object Around(Row at, int[] n)
        {
            var l = new List<Row>();
            Circle((Row)at["actor"], n[CallRange], false, l);
            return l;
        }


        private static void Ring(Row at, int r, List<Row> l) { Circle((Row)at["cell"], r, true, l); }

        private static void Circle(Row mid, int r, bool soft, List<Row> l)
        {
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (Within(x, y, r)) l.Add(new Row { { "x", (int)mid["x"] + x }, { "y", (int)mid["y"] + y }, { "soft", soft } });
        }


        private static bool Within(int dx, int dy, int r) { return 4 * (dx * dx + dy * dy) <= (2 * r + 1) * (2 * r + 1); }




        private static object Picture(Row who) { return (bool)who["down"] || Powered(who) ? "nr_turret" : "nr_turret_off"; }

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
