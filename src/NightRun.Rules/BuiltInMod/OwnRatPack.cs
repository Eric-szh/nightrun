using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;






    internal static partial class OwnRatPack
    {
        public const string Kind = "ratpack";
        private const string Rats = "rats", Extra = "rat_sum", Out = "rat_out", Key = "nightrun.ratpack.";


        internal const string Spread = "rat_spread";
        private const int Least = 3, Ap = 3, Move = 4;
        private const int BiteBase = 10, BiteHit = 80, BleedPerWeight = 2;
        private const int SpreadDodge = 20;

        private const int WeightPerTurn = 400;
        private const int MidFrom = 5, LargeFrom = 9;

        private const int OutAp = 1, BackAp = 1, FollowRange = 4;





        internal static Func<object, Row> FromItem;
        internal static Action<object, Row> ToItem;


        public static void Register(string source, string item, Func<string, object> lookup)
        {
            var state = (Action<string, string, Row>)lookup("register_state");
            var ally = (Action<string, string, Row>)lookup("register_ally");
            var act = (Action<string, string, Row, Action<Row>>)lookup("register_action");

            state(source, Rats, R("ends", "trip", "fields", R("hp", new int[0], "max", new int[0], "weight", new int[0], "slot", new int[0], "tr", new int[0], "bw", new int[0], "ord", new int[0], "mad", new int[0], "keep", new int[0])));

            state(source, Extra, R("ends", "trip", "fields", R("damage", 0, "bleed", 0, "turns", 0, "cells", 0, "fresh", 0, "by", 0, "way", 0, "lost", new int[0])));
            state(source, Spread, R("ends", "round", "badge", Key + "scatter", "fields", R("dodge", SpreadDodge)));
            state(source, Out, R("ends", "trip"));

            ally(source, Kind, R(
                "name", Key + "name", "desc", Key + "desc", "icon", "nr_ratpack_m",
                "picture", Ask(at => "nr_ratpack_" + Look(Who(at))),
                "body", Ask(at => source + ":pack_" + Look(Who(at))),
                "body_width", Wide, "body_height", Tall,
                "hp", Ask(at => Math.Max(1, Pack.Of(Who(at)).Full)),
                "dodge", Ask(at => Has(Who(at), Spread) ? SpreadDodge : 0),
                "ap", Ap, "move", Ask(at => Move + Pack.Of(Who(at)).Cells), "control", "player", "eats", new[] { "stun" }, "unseen", "ignore", "down", "gone",
                "head", Ask(at => new object[] { Key + "left", Pack.Of(Who(at)).Alive }),
                "tip", Ask(at => Tip(Pack.Of(Who(at)))),
                "pin_name", Key + "pinned", "pin_desc", Key + "pinned_tip", "pin_picture", "nr_ratpack_hold",
                "on_hit", new Func<Row, Row>(x => Hurt(x, false))));

            act(source, "rat_pin", R("name", Key + "pin", "desc", Ask(at => new object[] { Key + "pin_tip", Pack.Of((Row)at["actor"]).HoldTurns }), "icon", "nr_icon_act_ratpin", "who", Kind, "pick", "unit", "range", 1,
                "can", Ask(at => { object t; return at.TryGetValue("target", out t) && HeldBy((Row)t, (Row)at["actor"]) ? Key + "pinning" : null; })), Pin);
            act(source, "rat_bite", R("name", Key + "bite", "desc", Ask(at => { Pack p = Pack.Of((Row)at["actor"]); return new object[] { Key + "bite_tip", p.BiteDamage, BiteHit, p.BleedPct }; }),
                "icon", "nr_icon_act_ratbite", "who", Kind, "pick", "unit", "range", 1), Bite);
            act(source, "rat_scatter", R("name", Key + "scatter", "desc", new object[] { Key + "scatter_tip", SpreadDodge }, "icon", "nr_icon_act_ratscatter", "who", Kind,
                "can", Ask(at => Has((Row)at["actor"], Spread) ? Key + "scattered" : null)), Scatter);

            ((Action<string, string, Row>)lookup("register_ally_item"))(source, item, R(
                "ally", Kind, "from", "backpack", "extract", "lose",
                "merge", new Func<Row, Row>(Merge),
                "read", new Func<Row, Row>(x => Carried(FromItem != null ? FromItem(x["item"]) : null)),
                "write", new Action<Row>(x => { object v; if (ToItem != null && ((Row)x["states"]).TryGetValue(Rats, out v)) ToItem(x["item"], (Row)v); }),
                "ready", Ask(at => Pack.Of((Row)at["item"]).Alive < Least ? Key + "few" : null),
                "leave", Ask(at => (int)at["distance"] <= FollowRange && !(bool)at["holding"] ? "follow" : "stay")));
            act(source, "rat_release", R("name", Key + "release", "desc", Key + "release_tip", "icon", "nr_icon_act_ratrelease", "from_item", new[] { item }, "pick", "near", "ap", OutAp), Release);
            act(source, "rat_recall", R("name", Key + "recall", "desc", Key + "recall_tip", "icon", "nr_icon_act_turretback", "state", Out, "pick", "unit", "side", "ally", "range", 1, "ap", BackAp,
                "can", Ask(CanRecall)), Recall);

            RegisterSplit(source, lookup);
            RegisterMad(source, lookup);
            OwnRatSkills.Register(source, lookup);
        }


        private static object CanRecall(Row at)
        {
            object t;
            if (!at.TryGetValue("target", out t)) return null;
            var who = (Row)t;
            if (!Has(who, Rats) || Has(who, Prey)) return false;
            Pack p = Pack.Of(who);
            for (int i = 0; i < p.Hp.Length; i++) if (p.Mad[i] > 0 && p.Hp[i] != 0) return Key + "mad";
            return null;
        }




        internal static int[] Shown(Row rats, int[] extra)
        {
            Pack p = Pack.From(rats);
            p.Add(extra[0], extra[1], extra[2], extra[3]);
            return new[] { p.BiteDamage, BiteHit, p.BleedPct, p.HoldTurns, Move + p.Cells };
        }


        private sealed class Pack
        {
            internal int[] Hp, Max, Weight, Bite, Ord, Mad, Keep;
            private int _damage, _bleed, _turns;
            internal int Cells;

            internal static Pack Of(Row person)
            {
                var states = (Row)person["states"];
                return Of(name => { object v; return states.TryGetValue(name, out v) ? v as Row : null; });
            }


            internal static Pack Of(Func<string, Row> state)
            {
                Pack p = From(state(Rats));
                Row x = state(Extra);
                if (x != null) p.Add((int)x["damage"], (int)x["bleed"], (int)x["turns"], (int)x["cells"]);
                return p;
            }

            internal static Pack From(Row s)
            {
                var p = new Pack { Hp = List(s, "hp"), Max = List(s, "max"), Weight = List(s, "weight"), Bite = List(s, "bw"), Ord = List(s, "ord"), Mad = List(s, "mad"), Keep = List(s, "keep") };
                if (p.Bite.Length != p.Hp.Length) p.Bite = p.Weight;
                if (p.Ord.Length != p.Hp.Length) p.Ord = new int[p.Hp.Length];
                if (p.Mad.Length != p.Hp.Length) p.Mad = new int[p.Hp.Length];
                if (p.Keep.Length != p.Hp.Length) p.Keep = new int[p.Hp.Length];
                return p;
            }

            internal int ExtraDamage { get { return _damage; } }
            internal void Add(int damage, int bleed, int turns, int cells) { _damage = damage; _bleed = bleed; _turns = turns; Cells = cells; }

            private static int[] List(Row s, string key) { return s != null ? (int[])((int[])s[key]).Clone() : new int[0]; }

            internal int Alive { get { int n = 0; foreach (int h in Hp) if (h > 0) n++; return n; } }

            internal int Full { get { int n = 0; for (int i = 0; i < Hp.Length; i++) if (Hp[i] >= 0) n += Max[i]; return n; } }
            internal bool AnyMad { get { for (int i = 0; i < Hp.Length; i++) if (Hp[i] > 0 && Mad[i] > 0) return true; return false; } }

            internal int Load { get { int w = 0; for (int i = 0; i < Hp.Length; i++) if (Hp[i] > 0) w += Bite[i]; return w; } }
            internal int BiteDamage { get { return BiteBase + Round(Load) + _damage; } }

            internal int BleedPct { get { return 100 - (100 - Math.Min(100, Round(Load * BleedPerWeight))) * (100 - _bleed) / 100; } }

            internal int HoldTurns { get { return Math.Max(1, (Load + WeightPerTurn - 1) / WeightPerTurn) + _turns; } }

            internal static int Round(int hundredths) { return (hundredths + 50) / 100; }


            internal List<int> Order()
            {
                var l = new List<int>();
                for (int i = 0; i < Hp.Length; i++) if (Hp[i] > 0) l.Add(i);
                l.Sort((a, b) =>
                {
                    bool ha = Hp[a] < Max[a], hb = Hp[b] < Max[b];
                    if (ha != hb) return ha ? -1 : 1;
                    int c = ha ? Hp[a].CompareTo(Hp[b]) : Ord[a].CompareTo(Ord[b]);
                    if (c == 0) c = Weight[a].CompareTo(Weight[b]);
                    return c != 0 ? c : a.CompareTo(b);
                });
                return l;
            }


            internal int Take(int i, int n)
            {
                int lost = Math.Max(0, Math.Min(n, Hp[i]));
                Hp[i] -= lost;
                return lost;
            }

            internal Row Vars() { return R("hp", Hp); }
        }




        private static Row Hurt(Row at, bool part)
        {
            var who = (Row)at["who"];
            var hits = (int[])at["hits"];
            Pack p = Pack.Of(who);
            if ((bool)at["heal"]) return Heal(p, Sum(hits));
            int before = p.Alive, lost = 0;
            bool spread = Has(who, Spread);
            if ((bool)at["area"])
            {
                List<int> order = p.Order();
                int n = spread ? (order.Count + 1) / 2 : order.Count, most = 0;
                foreach (int h in hits) most = Math.Max(most, h);
                for (int k = 0; k < n; k++) lost += p.Take(order[k], most);
            }
            else
            {
                int n = spread && (bool)at["pellets"] ? (hits.Length + 1) / 2 : hits.Length;
                for (int k = 0; k < n; k++)
                {
                    List<int> order = p.Order();
                    if (order.Count == 0) break;
                    lost += p.Take(order[0], hits[k]);
                }
            }
            int dead = before - p.Alive;
            Row r = R("lose", lost, "states", R(Rats, p.Vars()));
            if (dead == 0) return r;

            bool gone = !part && p.Alive < Least && !p.AnyMad;
            if (gone) r["gone"] = "room";
            r["say"] = new object[] { Key + (gone && p.Alive > 0 ? "log_hide" : "log_dead"), dead };
            r["sound"] = "rat_kill";
            return r;
        }


        private static Row Heal(Pack p, int n)
        {
            int gain = 0;
            while (gain < n)
            {
                int at = -1;
                for (int i = 0; i < p.Hp.Length; i++) if (p.Hp[i] > 0 && p.Hp[i] < p.Max[i] && (at < 0 || p.Max[i] - p.Hp[i] > p.Max[at] - p.Hp[at])) at = i;
                if (at < 0) break;
                int add = Math.Min(n - gain, p.Max[at] - p.Hp[at]);
                p.Hp[at] += add;
                gain += add;
            }
            return R("gain", gain, "states", R(Rats, p.Vars()));
        }



        private static void Bite(Row ctx)
        {
            var me = (Row)ctx["actor"];
            Pack p = Pack.Of(me);
            if (!(bool)BiteHim(ctx, ((Row)ctx["target"])["id"], p.BiteDamage, p.BleedPct)["ok"]) Do(ctx, "refuse");
        }


        internal static Row BiteHim(Row ctx, object target, int damage, int bleed, object by = null, int hit = BiteHit)
        {
            object who = by ?? ((Row)ctx["actor"])["id"];
            Do(ctx, "play", "sound", "rat_bite", "by", who);
            Row got = Do(ctx, "strike", "by", who, "target", target, "melee", true, "blade", true, "damage", damage, "hit", hit, "bleed", bleed);
            if (by == null && (bool)got["ok"]) Do(ctx, "drop_state", "name", Spread);
            return got;
        }


        internal static bool NextTo(Row ctx, object target, int[] cell = null, object by = null)
        {
            Row ask = R("target", target);
            if (cell != null) ask["cell"] = R("x", cell[0], "y", cell[1]);
            if (by != null) ask["by"] = by;
            return (bool)((Func<Row, Row>)ctx["next_to"])(ask)["ok"];
        }


        internal static Row BiteHim(Row ctx, object target) { Pack p = Pack.Of((Row)ctx["actor"]); return BiteHim(ctx, target, p.BiteDamage, p.BleedPct); }

        private static void Release(Row ctx)
        {
            if (!(bool)Do(ctx, "place", "item", ctx["item"], "cell", ctx["cell"])["ok"]) { Do(ctx, "refuse"); return; }
            Do(ctx, "set_state", "name", Out);
            Do(ctx, "play", "sound", "rat_release");
        }

        private static void Recall(Row ctx) { if (!(bool)Do(ctx, "take_back", "target", ctx["target"])["ok"]) Do(ctx, "refuse"); }


        private static Row Carried(Row rats) { return rats == null ? null : R("hp", Math.Max(1, Sum((int[])rats["hp"])), "states", R(Rats, rats)); }


        private static void Pin(Row ctx)
        {
            if (!(bool)Do(ctx, "hold", "target", ctx["target"], "turns", Pack.Of((Row)ctx["actor"]).HoldTurns)["ok"]) { Do(ctx, "refuse"); return; }
            Do(ctx, "drop_state", "name", Spread);
            Do(ctx, "set_state", "name", Held, "vars", R("foe", ((Row)ctx["target"])["id"]));
        }


        private static bool HeldBy(Row who, Row by) { object l; return who.TryGetValue("held_by", out l) && Array.IndexOf((int[])l, (int)by["id"]) >= 0; }


        private static void Scatter(Row ctx)
        {
            Do(ctx, "release");
            Do(ctx, "drop_state", "name", Held);
            Do(ctx, "set_state", "name", Spread);
        }




        private static string Look(Row who)
        {
            if (Has(who, Spread)) return "spread";
            int n = Pack.Of(who).Alive;
            return n >= LargeFrom ? "l" : n >= MidFrom ? "m" : "s";
        }


        private static object[][] Tip(Pack p) { return Tip(p, p.BiteDamage, true); }


        private static object[][] Tip(Pack p, int bite, bool holds)
        {
            var l = new List<object[]>();
            l.Add(new object[] { Key + "tip_bite", bite, BiteHit, p.BleedPct });
            if (holds) l.Add(new object[] { Key + "tip_hold", p.HoldTurns });
            var seen = new List<int[]>();
            foreach (int i in p.Order())
            {
                int[] same = seen.Find(x => x[1] == p.Hp[i] && x[2] == p.Max[i]);
                if (same != null) same[0]++; else seen.Add(new[] { 1, p.Hp[i], p.Max[i] });
            }
            foreach (int[] x in seen) l.Add(new object[] { Key + "tip_hp", x[0], x[1], x[2] });
            return l.ToArray();
        }



        private static Func<Row, object> Ask(Func<Row, object> f) { return f; }
        private static Row Who(Row at) { return (Row)at["who"]; }
        private static bool Has(Row person, string state) { return ((Row)person["states"]).ContainsKey(state); }
        internal static Row Do(Row ctx, string act, params object[] pairs) { return ((Func<Row, Row>)ctx[act])(R(pairs)); }
        private static int Sum(int[] l) { int n = 0; foreach (int x in l) n += x; return n; }

        private static Row R(params object[] pairs)
        {
            var d = new Row();
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }
    }
}
