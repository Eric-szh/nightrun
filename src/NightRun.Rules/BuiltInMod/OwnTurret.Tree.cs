using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    public static partial class OwnTurret
    {
        internal const string Tree = "turret_tree";

        internal const string UpHp = "hp", UpBoard = "board", Shield = "shield", Mend = "mend", Guard = "guard", Wait = "wait", Overload = "overload", Reboot = "reboot";

        private const string Full = "full", Walk = "walk", Kept = "kept", Rising = "rising", BaseHp = "base_hp", BaseDur = "base_dur", Shot = "shot", GuardOff = "guard_off", Free = "free", BackAt = "back_at", TookBack = "turret_took_back";

        private const string Guarded = "turret_guarded", Fixer = "turret_fixer";


        internal const int HpPerLevel = 20, MendHp = 30, MendDur = 40, MendAp = 1, BlastMost = 60, BlastRadius = 2, RiseMost = 60;

        internal const int ShieldPct = 1, ShieldStop = 50, RiseLeast = 10;
        private const string Scrap = "scrap_metal";


        internal static Action<object, int> Grow;



        private static void RegisterTree(string source, Func<string, object> lookup)
        {
            var tree = (Action<string, string, Row>)lookup("register_upgrade_tree");
            var up = (Action<string, string, string, Row>)lookup("register_upgrade");
            var state = (Action<string, string, Row>)lookup("register_state");
            var moment = (Action<string, string, string, Row, Action<Row>>)lookup("register_moment");
            var action = (Action<string, string, Row, Action<Row>>)lookup("register_action");

            tree(source, Kind, new Row { { "item", Item }, { "title", "nightrun.turret.tree" } });
            var says = new Row();
            Action<string, object[]> say = (name, nums) => { var l = new List<object> { "nightrun.turret.tree_" + name + "_desc" }; l.AddRange(nums); says[name] = l.ToArray(); };
            say(UpHp, new object[] { HpPerLevel }); say(UpBoard, new object[0]); say(Shield, new object[] { ShieldPct, ShieldStop }); say(Mend, new object[] { MendAp, MendHp, MendDur });
            say(Guard, new object[0]); say(Wait, new object[0]); say(Overload, new object[] { BlastRadius, BlastMost }); say(Reboot, new object[] { RiseMost });
            Action<string, int, double, object, int, int, object, Row> add = (name, col, row, material, need, levels, after, more) =>
            {
                more["name"] = "nightrun.turret.tree_" + name; more["col"] = col; more["row"] = row; more["material"] = material; more["need"] = need; more["levels"] = levels;
                more["desc"] = says[name];
                if (after != null) more["after"] = after;
                up(source, Kind, name, more);
            };
            Func<string, Row> fork = name => new Row { { "fork", name }, { "fork_name", "nightrun.turret.fork_" + name } };
            object hp1 = new[] { new Row { { "upgrade", UpHp }, { "level", 1 } } }, board1 = new[] { new Row { { "upgrade", UpBoard }, { "level", 1 } } };
            object both = new[] { new[] { Shield, Mend }, new[] { Guard, Wait } };

            add(UpHp, 0, 0.5, "metal_ingot", 1, 3, null, new Row { { "on_upgrade", (Action<Row>)(x => { if (Grow != null) Grow(x["item"], HpPerLevel); }) } });
            add(UpBoard, 0, 2.5, Two("module_bay_expansion_kit", 1, "printer_plastic", 5), 1, 2, null, new Row { { "board", "turret" } });
            add(Shield, 1, 0, "system_module_overclock", 1, 1, hp1, fork("hit"));
            add(Mend, 1, 1, "welder", 1, 1, hp1, fork("hit"));
            add(Guard, 1, 2, "common", 5, 1, board1, fork("rest"));
            add(Wait, 1, 3, "wire", 10, 1, board1, fork("rest"));
            add(Overload, 2, 1, Two("rare", 1, "system_module_overclock", 3), 1, 1, both, fork("down"));
            add(Reboot, 2, 2, "rare", 2, 1, both, fork("down"));

            state(source, Tree, new Row { { "on", "unit" }, { "ends", "trip" }, { "fields", new Row {
                { UpHp, 0 }, { Shield, 0 }, { Mend, 0 }, { Guard, 0 }, { Wait, 0 }, { Overload, 0 }, { Reboot, 0 },
                { Full, 0 }, { Walk, 0 }, { Kept, 0 }, { Rising, 0 }, { BaseHp, 0 }, { BaseDur, new int[0] }, { Shot, new int[0] }, { GuardOff, 0 }, { BackAt, 0 }, { Free, 0 } } } });
            state(source, Guarded, new Row { { "on", "room" }, { "ends", "room" } });
            state(source, TookBack, new Row { { "on", "room" }, { "ends", "room" } });
            state(source, Fixer, new Row { { "on", "unit" }, { "ends", "trip" } });

            moment(source, "turret_round", "round_start", new Row(), RoundStart);
            moment(source, "turret_down", "downed", new Row { { "who", Kind } }, Fell);
            moment(source, "turret_guard", "stepped", new Row { { "state", Guarded }, { "walks", new[] { "move", "run", "alarm", "haul", "burrow", "patrol", "wander", "check", "look" } },
                { "when", (Func<Row, bool>)(x => { var who = (Row)x["who"]; return !(bool)who["ours"] && (int)who["hostile"] == 1; }) } }, GuardStep);
            foreach (bool on in new[] { true, false })
            {
                int to = on ? 2 : 1;
                action(source, on ? "turret_guard_on" : "turret_guard_off", new Row
                {
                    { "name", on ? "nightrun.turret.guard_on" : "nightrun.turret.guard_off" }, { "desc", "nightrun.turret.guard_desc" }, { "icon", "nr_icon_act_guard" },
                    { "who", Kind }, { "state", new object[] { Tree, Guard, on ? 1 : 2 } }, { "ap", 0 },
                }, ctx => Do(ctx, "set_state", "name", Tree, "vars", new Row { { Guard, to }, { GuardOff, on ? 1 : 0 } }));
            }
            Row mend = Beside("mend", "nr_icon_act_turretback", MendAp, true, CanMend);
            mend["state"] = Fixer;
            mend["desc"] = new object[] { "nightrun.turret.mend_desc", MendHp, MendDur };
            action(source, "turret_mend", mend, MendNow);
        }

        private static object[] Two(string a, int n, string b, int m) { return new object[] { new object[] { a, n }, new object[] { b, m } }; }


        internal static Row TreeOf(Row ups, int full, int walk)
        {
            var r = new Row { { Full, full }, { Walk, walk }, { UpHp, MoreHp(ups) } };
            bool any = walk > 0 || Level(ups, UpHp) > 0;
            foreach (string k in new[] { Shield, Mend, Guard, Wait, Overload, Reboot }) { r[k] = Level(ups, k); any |= Level(ups, k) > 0; }
            return any ? r : null;
        }


        internal static int MoreHp(Row ups) { return HpPerLevel * Level(ups, UpHp); }
        private static int Level(Row ups, string name) { object v; return ups.TryGetValue(name, out v) ? (int)v : 0; }

        private static int TreeVar(Row who, string key) { Row s = StateIn(who, Tree); return s != null ? (int)s[key] : 0; }




        private static void Placed(Row ctx, object id)
        {
            Row t = Vars(ctx, id, Tree);
            if (t == null) return;
            if ((int)t[Kept] > 0) Do(ctx, "add_ap", "target", id, "amount", t[Kept]);

            if (!((int)t[BackAt] == (int)ctx["round"] && (bool)Do(ctx, "get_state", "name", TookBack)["has"])) Set(ctx, id, State, Unused(Vars(ctx, id, State)));

            Set(ctx, id, Tree, new Row { { Kept, 0 }, { BackAt, 0 }, { Guard, (int)t[Guard] != 0 && (int)t[GuardOff] == 1 ? 2 : (int)t[Guard] } });
            Remember(ctx, id);
            if ((int)t[Guard] != 0) Do(ctx, "set_state", "name", Guarded);
            if ((int)t[Mend] != 0) Do(ctx, "set_state", "target", ((Row)ctx["hero"])["id"], "name", Fixer);
        }

        private static void Remember(Row ctx, object id)
        {
            foreach (Row u in Units(ctx)) if (u["id"].Equals(id)) Set(ctx, id, Tree, new Row { { BaseHp, Math.Max(0, (int)u["hp"]) }, { BaseDur, Durs(u) } });
        }


        private static void RoundStart(Row ctx)
        {
            foreach (Row u in Mine(ctx))
            {
                object id = u["id"];
                Row t = Vars(ctx, id, Tree);
                if (t == null) continue;
                if ((int)ctx["round"] == 1)
                {
                    Remember(ctx, id);
                    if ((int)t[Guard] != 0) Do(ctx, "set_state", "name", Guarded);
                }
                if ((int)t[Rising] == 0) continue;
                int cell = (int)Vars(ctx, id, State)[Cell];

                if ((int)Do(ctx, "heal", "target", id, "amount", RiseMost / 10 * (cell * 10 / Math.Max(1, (int)t[Full])), "fallen", true)["done"] == 0) continue;
                Set(ctx, id, Tree, new Row { { Rising, 0 } });
                Spend(ctx, id, cell, 0);
                Do(ctx, "play", "sound", "turret_place", "by", id);
            }
        }


        private static void Fell(Row ctx)
        {
            var who = (Row)ctx["who"];
            int cell = (int)Var(who, Cell), full = TreeVar(who, Full);
            if (full == 0 || cell == 0) return;
            if (TreeVar(who, Overload) > 0)
            {
                Spend(ctx, who["id"], cell, 0);
                Do(ctx, "strike_blast", "by", who["id"], "x", who["x"], "y", who["y"], "damage", BlastMost * cell / full, "radius", BlastRadius);
            }
            else if (TreeVar(who, Reboot) > 0 && cell * 100 >= full * RiseLeast) Set(ctx, who["id"], Tree, new Row { { Rising, 1 } });
        }


        private static void Spend(Row ctx, object id, int cell, int left)
        {
            Set(ctx, id, State, new Row { { Cell, left } });
            Do(ctx, "drain", "target", id, "amount", Whole(cell) - Whole(left));
        }




        private static Row Soak(Row at)
        {
            var who = (Row)at["who"];
            if ((bool)at["heal"] || TreeVar(who, Shield) == 0) return null;
            int full = TreeVar(who, Full), cell = (int)Var(who, Cell), spare = cell - full * ShieldStop / 100, all = 0;
            foreach (int n in (int[])at["hits"]) all += n;
            if (spare <= 0 || all <= 0) return null;
            int stop = Math.Min(all, (spare * 100 + full * ShieldPct - 1) / (full * ShieldPct)), left = cell - Math.Min(spare, (stop * full * ShieldPct + 99) / 100);
            var r = new Row { { "lose", all - stop }, { "drain", Whole(cell) - Whole(left) }, { "states", new Row { { State, new Row { { Cell, left } } } } }, { "say", new object[] { "nightrun.turret.shield_hit", stop * ShieldPct } } };
            if (all == stop) r["sound"] = "turret_shield";
            return r;
        }



        private static object CanMend(Row at)
        {
            object v;
            if (!at.TryGetValue("target", out v)) return null;
            var t = (Row)v;
            if (TreeVar(t, Mend) == 0) return false;
            if ((bool)t["down"]) return Array.Exists((Row[])Do(at, "carried")["items"], x => (string)x["id"] == Scrap) ? null : "nightrun.turret.mend_scrap";
            return MendRoom(t) ? null : "nightrun.turret.mend_full";
        }


        private static bool MendRoom(Row t)
        {
            Row s = StateIn(t, Tree);
            int[] now = Durs(t);
            var was = (int[])s[BaseDur];
            for (int i = 0; i < now.Length; i++) if (now[i] < was[i]) return true;
            return (int)t["hp"] < (int)s[BaseHp];
        }

        private static void MendNow(Row ctx)
        {
            var t = (Row)ctx["target"];
            object id = t["id"];
            Row s = StateIn(t, Tree);
            if ((bool)t["down"])
            {
                if ((int)Do(ctx, "heal", "target", id, "amount", MendHp, "fallen", true)["done"] == 0) { Do(ctx, "refuse", "why", "nightrun.turret.mend_blocked"); return; }
                Do(ctx, "use_item", "item", Scrap);
                Set(ctx, id, Tree, new Row { { Rising, 0 } });
                Do(ctx, "mend_armor", "target", id, "amount", MendDur);
            }
            else
            {
                Do(ctx, "heal", "target", id, "amount", Math.Min(MendHp, Math.Max(0, (int)s[BaseHp] - (int)t["hp"])));
                Do(ctx, "mend_armor", "target", id, "amount", MendDur, "cap", s[BaseDur]);
            }
            Do(ctx, "play", "sound", "turret_mend", "by", id);
        }




        private static void GuardStep(Row ctx)
        {
            object foe = ((Row)ctx["who"])["id"];
            foreach (Row u in Mine(ctx))
            {
                object id = u["id"];
                Row t = Vars(ctx, id, Tree);
                if (t == null || (int)t[Guard] != 1 || (bool)u["down"] || (bool)u["stunned"] || Array.IndexOf((int[])t[Shot], (int)foe) >= 0) continue;
                if (!Array.Exists(Units(ctx), x => x["id"].Equals(foe) && !(bool)x["down"] && (bool)x["hostile"])) return;
                Row s = Vars(ctx, id, State);
                if (!GuardWith(ctx, u, s, "gun", GuardShot) && !GuardWith(ctx, u, s, "laser", GuardBeam)) continue;
                Set(ctx, id, Tree, new Row { { Shot, new List<int>((int[])t[Shot]) { (int)foe }.ToArray() } });
            }
        }


        private static bool GuardWith(Row ctx, Row u, Row s, string arm, Func<Row, Row, int[], bool> fire)
        {
            for (int i = 1; s.ContainsKey(Has + arm + i) && (int)s[Has + arm + i] != 0; i++)
            {
                string key = arm + i;
                var n = (int[])s[Data + key];
                int used = (int)s[Used + key], cost = Price(n, used, 1);
                if (cost > (int)u["ap"]) continue;
                Do(ctx, "add_ap", "target", u["id"], "amount", -cost);
                Set(ctx, u["id"], State, After(s, key, used, cost));
                if (fire(ctx, u, n)) return true;
                Do(ctx, "add_ap", "target", u["id"], "amount", cost);
                Set(ctx, u["id"], State, new Row { { Used + key, used }, { Paid, s[Paid] } });
            }
            return false;
        }


        private static bool GuardShot(Row ctx, Row u, int[] n)
        {
            var who = (Row)ctx["who"];
            return Within((int)who["x"] - (int)u["x"], (int)who["y"] - (int)u["y"], GunReach) && (bool)Shoot(new Row(ctx) { ["target"] = who }, n, "by", u["id"], "say", "nightrun.turret.guard_say")["ok"];
        }


        private static bool GuardBeam(Row ctx, Row u, int[] n)
        {
            var who = (Row)ctx["who"];
            int dx = (int)who["x"] - (int)u["x"], dy = (int)who["y"] - (int)u["y"];
            if (dx != 0 && dy != 0 && Math.Abs(dx) != Math.Abs(dy)) return false;
            string way = (dy < 0 ? "up" : dy > 0 ? "down" : "") + (dx != 0 && dy != 0 ? "_" : "") + (dx < 0 ? "left" : dx > 0 ? "right" : "");
            var lit = (Row[])Do(ctx, "line", "from", u, "dir", way, "range", n[AtBeamRange], "through", true)["cells"];
            if (!Array.Exists(lit, c => Same(c, who)) || n[AtSpare] == 0 && Array.Exists(lit, c => Same(c, (Row)ctx["hero"]))) return false;
            return Beam(ctx, n, "by", u["id"], "dir", way, "say", "nightrun.turret.guard_say");
        }

        private static bool Same(Row a, Row b) { return a["x"].Equals(b["x"]) && a["y"].Equals(b["y"]); }




        private static List<Row> Mine(Row ctx)
        {
            var l = new List<Row>();
            foreach (Row u in Units(ctx)) if ((string)u["kind"] == "nightrun:" + Kind) l.Add(u);
            return l;
        }


        private static int[] Durs(Row u) { object v; return u.TryGetValue("armor_dur", out v) ? (int[])v : new int[0]; }


        private static Row Vars(Row ctx, object id, string name) { Row r = Do(ctx, "get_state", "target", id, "name", name); return (bool)r["has"] ? (Row)r["vars"] : null; }
        private static void Set(Row ctx, object id, string name, Row vars) { Do(ctx, "set_state", "target", id, "name", name, "vars", vars); }
    }
}
