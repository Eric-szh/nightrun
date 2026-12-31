using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static partial class OwnRatPack
    {
        public const string Part = "ratpart";
        private const string Prey = "rat_prey", Bitten = "rat_bit", Back = "rat_back", PartBite = "ratpart_bite";


        private const int Wide = 130, Tall = 85;
        private const int SplitN = 3, PartAp = 2, PartBase = 5;

        private const int Far = 10000;

        private static void RegisterSplit(string source, Func<string, object> lookup)
        {
            var state = (Action<string, string, Row>)lookup("register_state");
            var ally = (Action<string, string, Row>)lookup("register_ally");
            var act = (Action<string, string, Row, Action<Row>>)lookup("register_action");

            state(source, Prey, R("ends", "trip", "fields", R("foe", 0, "main", 0)));
            state(source, Bitten, R("ends", "round"));
            ally(source, Part, R(
                "name", Key + "part", "desc", Key + "part_desc", "icon", "nr_ratpack_s", "picture", "nr_ratpack_s", "body_width", Wide, "body_height", Tall,
                "hp", Ask(at => Math.Max(1, Pack.Of(Who(at)).Full)),
                "ap", PartAp, "move", Ask(at => Move + Pack.Of(Who(at)).Cells), "control", "self", "brain", new Func<Row, object>(Chase),
                "eats", new[] { "stun" }, "unseen", "ignore", "down", "gone",
                "head", Ask(at => new object[] { Key + "left", Pack.Of(Who(at)).Alive }),
                "tip", Ask(at => { Pack p = Pack.Of(Who(at)); return Tip(p, PartDamage(p), false); }),
                "on_hit", new Func<Row, Row>(x => Hurt(x, true))));
            act(source, PartBite, R("name", Key + "bite", "who", Part, "pick", "unit", "range", 1), x =>
            {
                Pack p = Pack.Of((Row)x["actor"]);
                if (!(bool)BiteHim(x, ((Row)x["target"])["id"], PartDamage(p), p.BleedPct)["ok"]) { Do(x, "refuse"); return; }
                Do(x, "set_state", "name", Bitten);
            });
            act(source, Back, R("name", Key + "recall", "who", Part, "ap", 0), x => Do(x, "take_back", "target", ((Row)x["actor"])["id"]));
        }

        private static int PartDamage(Pack p) { return PartBase + Pack.Round(p.Load) + p.ExtraDamage; }


        private static object Chase(Row at)
        {
            var me = (Row)at["who"];
            var states = (Row)me["states"];
            int foe = (int)((Row)states[Prey])["foe"];
            Row prey = null;
            foreach (Row u in (Row[])at["units"]) if ((int)u["id"] == foe) prey = u;
            if (prey == null || (bool)prey["down"]) return R("act", Back);
            if (states.ContainsKey(Bitten)) return null;
            foreach (Row a in (Row[])at["acts"]) if (((string)a["act"]).EndsWith(PartBite, StringComparison.Ordinal) && (int)a["target"] == foe) return R("act", PartBite, "target", foe);
            if ((int)at["ap"] < PartAp) return null;
            Row best = null;
            int near = Far + Gap((int)me["x"], (int)me["y"], prey) * 100;
            foreach (Row m in (Row[])at["moves"])
            {
                var c = (Row)m["move"];

                bool bites = NextTo(at, foe, new[] { (int)c["x"], (int)c["y"] });
                int gap = (bites ? 0 : Far + Gap((int)c["x"], (int)c["y"], prey) * 100) + (int)m["steps"];
                if (gap < near) { near = gap; best = m; }
            }
            return best;
        }


        internal static List<int[]> Around(int tx, int ty, int x, int y)
        {
            var cells = new List<int[]>();
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) cells.Add(new[] { tx + dx, ty + dy });
            cells.Sort((a, b) =>
            {
                int c = Math.Max(Math.Abs(a[0] - x), Math.Abs(a[1] - y)).CompareTo(Math.Max(Math.Abs(b[0] - x), Math.Abs(b[1] - y)));
                return c != 0 ? c : (Math.Abs(a[0] - x) + Math.Abs(a[1] - y)).CompareTo(Math.Abs(b[0] - x) + Math.Abs(b[1] - y));
            });
            return cells;
        }


        private static int Gap(int x, int y, Row other) { return Math.Max(Math.Abs(x - (int)other["x"]), Math.Abs(y - (int)other["y"])); }


        internal static object CanSplit(Row at)
        {
            object t;
            if (!at.TryGetValue("target", out t)) return null;
            var who = (Row)t;
            object prey;
            if ((bool)who["ours"]) return ((Row)who["states"]).TryGetValue(Prey, out prey) && (int)((Row)prey)["main"] == (int)((Row)at["actor"])["id"] ? null : (object)false;
            return Pack.Of((Row)at["actor"]).Alive - SplitN < Least ? Key + "split_few" : null;
        }


        private static List<int> Leavers(Pack p)
        {
            var pick = new List<int>();
            for (int i = 0; i < p.Hp.Length; i++) if (p.Hp[i] > 0) pick.Add(i);
            pick.Sort((a, b) =>
            {
                int c = p.Keep[a].CompareTo(p.Keep[b]);
                if (c == 0) c = (p.Hp[a] < p.Max[a]).CompareTo(p.Hp[b] < p.Max[b]);
                return c != 0 ? c : a.CompareTo(b);
            });
            return pick;
        }


        internal static Func<Row, bool, int[]> Extras;


        internal static object SplitTip(Row at)
        {
            var me = (Row)at["actor"];
            object s;
            bool fresh = ((Row)me["states"]).TryGetValue(Extra, out s) && (int)((Row)s)["fresh"] != 0;
            Row part = Table(me, Going(Pack.Of(me)));
            Pack p = Pack.From(part);
            int[] extra = Extras(part, fresh);
            p.Add(extra[0], extra[1], extra[2], extra[3]);
            return new object[] { Key + "split_tip", PartDamage(p), BiteHit, Least, SplitN };
        }


        private static int[] Going(Pack p)
        {
            List<int> pick = Leavers(p);
            var hp = new int[p.Hp.Length];
            for (int i = 0; i < hp.Length; i++) hp[i] = -1;
            for (int k = 0; k < SplitN && k < pick.Count; k++) hp[pick[k]] = p.Hp[pick[k]];
            return hp;
        }


        internal static void Split(Row ctx)
        {
            var target = (Row)ctx["target"];
            if ((bool)target["ours"]) { Recall(ctx); return; }
            var me = (Row)ctx["actor"];
            Pack p = Pack.Of(me);
            int[] out_ = Going(p), rest = (int[])p.Hp.Clone();
            for (int i = 0; i < out_.Length; i++) if (out_[i] >= 0) rest[i] = -1;

            Row part = Table(me, out_);
            int tx = (int)target["x"], ty = (int)target["y"];
            foreach (int[] c in Around(tx, ty, (int)me["x"], (int)me["y"]))
            {
                if (!NextTo(ctx, target["id"], c)) continue;
                Row got = Do(ctx, "place", "kind", Part, "part_of", me["id"], "x", c[0], "y", c[1], "ap", PartAp, "hp", Living(out_),
                    "states", R(Rats, part, Prey, R("foe", target["id"], "main", me["id"])), "rest", R("hp", Living(rest), "states", R(Rats, Table(me, rest))));
                if (!(bool)got["ok"]) continue;
                Do(ctx, "play", "sound", "rat_release");
                return;
            }
            Do(ctx, "refuse", "why", Key + "split_room");
        }


        private static Row Table(Row who, int[] hp)
        {
            var t = new Row((Row)((Row)who["states"])[Rats]);
            t["hp"] = hp;
            return t;
        }


        internal static int MainOf(Func<Row, Row> getState, int id)
        {
            Row got = getState(R("target", id, "name", Prey));
            return (bool)got["has"] ? (int)((Row)got["vars"])["main"] : id;
        }

        private static int Living(int[] hp) { int n = 0; foreach (int h in hp) if (h > 0) n += h; return n; }


        private static Row Merge(Row x)
        {
            var main = (Row)x["main"];
            int[] hp = (int[])Pack.Of(main).Hp.Clone(), part = Pack.Of((Row)x["part"]).Hp;
            for (int i = 0; i < hp.Length; i++) if (part[i] >= 0) hp[i] = part[i];
            return R("hp", Living(hp), "states", R(Rats, Table(main, hp)));
        }
    }
}
