using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    public static partial class OwnTurret
    {
        public const string GunId = "nightrun.tp_gun", LaserId = "nightrun.tp_laser", SpeakerId = "nightrun.tp_speaker", MarkerId = "nightrun.tp_marker", PlateId = "nightrun.tp_plate", LiningId = "nightrun.tp_lining",
            CapacitorId = "nightrun.tp_capacitor", ChargerId = "nightrun.tp_charger", SaverId = "nightrun.tp_saver", BoosterId = "nightrun.tp_booster", WheelId = "nightrun.tp_wheel";


        public const int CapacitorAp = 2, CapacitorPerLevel = 1, ChargerAp = 1, SaverAp = 1, ChargerSavePct = 15, LeastAp = 1;

        public const int WheelMove = 2;

        public const int PlatePerLevel = 20;

        public const int GunShots = 3, GunReach = 5, BoostShots = 1, GunCaliber = 10;




        private static readonly int[] PierceCalibers = { 0, 10, 45 };

        public const int LaserRange = 8, LaserDamage = 90, BoostLaserPct = 25;

        public const int CallRange = 4, CallRounds = 1, BoostCallRange = 2;

        public const int MarkRange = 6, MarkHit = 15, MarkCount = 1, BoostMarks = 1;


        public const int AtAp = 0, AtShots = 1, AtDamage = 2, AtRecoil = 3, AtSuppress = 4, AtPierce = 5, AtPierceRecoil = 6;

        public const int AtBeamDamage = 1, AtBeamRange = 2, AtMore = 3, AtSpare = 4, AtBurn = 5;

        public const int AtCallRange = 1, AtCallRounds = 2, AtPain = 3, AtCut = 4;

        public const int AtMarkRange = 1, AtMarkCount = 2, AtMarkHit = 3, AtCrit = 4, AtBack = 5;




        internal const string Marked = "turret_marked", Rattled = "turret_rattled", Painter = "turret_painter";
        private const string Until = "until", Hit = "hit", Crit = "crit", Back = "back", Cut = "cut";

        private const string By = "by", Slot = "slot", Turn = "turn";

        private static void RegisterParts(string source, Func<string, object> lookup)
        {
            var part = (Action<string, string, Row>)lookup("register_turret_part");
            var state = (Action<string, string, Row>)lookup("register_state");
            var moment = (Action<string, string, string, Row, Action<Row>>)lookup("register_moment");
            var line = (Action<string, string, string, Row, object>)lookup("register_stat_line");
            foreach (KeyValuePair<string, Row> p in PartRows()) part(source, p.Key, p.Value);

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
        }


        internal static KeyValuePair<string, Row>[] PartRows()
        {
            return new[]
            {
                Weapon(GunId, "gun", 2, 1, 180, 2, "WEAPON", Press, new[] { Up("gun_damage", 3, 10, "gun_part", 2), Up("gun_pierce", 2, 1, "metal_ingot", 3), Up("gun_steady", 2, 25, "kotton_fabric", 2), Up("gun_suppress", 1, 1, "rare", 1, "system_module_overclock", 3) },
                    BoostShots, new[] { AtAp, AtShots, AtDamage, -GunReach },
                    "button", Face("gun", "turretgun", (key, n) => new object[] { key, n[AtShots], n[AtDamage], GunReach }, "pick", "unit"),
                    "data", (Func<Row, object>)(at =>
                    {
                        var up = (int[])at["gains"];
                        int recoil = 100 - up[2], ap = PierceCalibers[((int[])at["levels"])[1]];
                        return new[] { GunShots + BoostShots * (int)at["boosts"], More((int)Caliber(at, GunCaliber)["damage"], up[0]), recoil, up[3], ap, ap == 0 ? recoil : SameKick(at, ap, recoil) };
                    })),
                Weapon(LaserId, "laser", 2, 2, 320, 3, "WEAPON", ctx => Beam(ctx, N(ctx)), new[] { Up("laser_damage", 3, 10, "wire", 5), Up("laser_chain", 2, 10, "current_converter", 1), Up("laser_spare", 1, 1, "rare", 1), Up("laser_burn", 1, 40, "rare", 1, "welder", 3) },
                    BoostLaserPct, new[] { AtAp, AtBeamDamage, AtBeamRange },
                    "button", Face("laser", "turretlaser", (key, n) => new object[] { n[AtSpare] > 0 ? key + "_spare" : key, n[AtBeamRange], n[AtBeamDamage] }, "pick", "dir8", "noise", WholeRoom, "cells", (Func<Row, object>)(at => Lit(at, N(at)))),
                    "ahead", (Func<Row, object>)(at => LitFrom(at, N(at))),

                    "desc", (Func<Row, object>)(at => new object[] { "nightrun.item.tp_laser_desc" + (((int[])at["levels"])[2] > 0 ? "_spare" : ""), LaserRange }),

                    "data", (Func<Row, object>)(at => { var up = (int[])at["gains"]; return new[] { More(LaserDamage, up[0] + BoostLaserPct * (int)at["boosts"]), LaserRange, up[1], up[2], up[3] }; })),
                Weapon(SpeakerId, "speaker", 2, 1, 140, 2, "TOOL", ctx => Call(ctx, N(ctx)) && Sound(ctx, "turret_speaker"), new[] { Up("speaker_range", 3, 1, "common", 1, "printer_plastic", 2), Up("speaker_pain", 2, 10, "restricted_chemical", 1), Up("speaker_rattle", 2, 10, "neuroactive_perfume", 1), Up("speaker_hold", 1, 1, "rare", 1, "pheromone_perfume", 1) },
                    BoostCallRange, new[] { AtAp, AtCallRange, AtCallRounds },
                    "button", Face("speaker", "turretspeaker", (key, n) => new object[] { key, n[AtCallRange], n[AtCallRounds] }, "cells", (Func<Row, object>)(at => Circle((Row)at["actor"], N(at)[AtCallRange], false))),
                    "ahead", (Func<Row, object>)(at => Circle((Row)at["cell"], N(at)[AtCallRange], true)),
                    "data", (Func<Row, object>)(at => { var up = (int[])at["gains"]; return new[] { CallRange + up[0] + BoostCallRange * (int)at["boosts"], CallRounds + up[3], up[1], up[2] }; })),
                Weapon(MarkerId, "marker", 1, 1, 150, 1, "TOOL", ctx => Mark(ctx, N(ctx), (int)((Row)ctx["part"])["no"]) && Sound(ctx, "turret_marker"), new[] { Up("marker_range", 3, 2, "common", 1), Up("marker_crit", 2, 10, "system_module_overclock", 2), Up("marker_hit", 1, 10, "laser2", 1), Up("marker_back", 1, 1, "rare", 1, "current_converter", 1) },
                    BoostMarks, new[] { AtAp, AtMarkRange, AtMarkCount, AtMarkHit },
                    "button", Face("marker", "turretmark", (key, n) => new object[] { n[AtMarkCount] > 1 ? key + "_many" : key, n[AtMarkHit], n[AtMarkCount] }, "pick", "unit", "range", (Func<Row, object>)(at => N(at)[AtMarkRange])),
                    "ahead", (Func<Row, object>)(at => Circle((Row)at["cell"], N(at)[AtMarkRange], true)), "presses", AtMarkCount,
                    "data", (Func<Row, object>)(at => { var up = (int[])at["gains"]; return new[] { MarkRange + up[0], MarkCount + BoostMarks * (int)at["boosts"], MarkHit + up[2], up[1], up[3] }; })),

                Plate(PlateId, 2, 1, 110, "prot", 20, "dur", 100, "temp", 10),
                Plate(LiningId, 1, 1, 70, "eff", 15, "dur", 60, "temp", 5),

                Small(CapacitorId, 90, 3, "gives", (Func<Row, object>)(at => new Row { { "most", CapacitorAp + CapacitorPerLevel * (int)at["level"] } }), "level_line", new object[] { "nightrun.turret.up_capacitor", CapacitorPerLevel },
                    "lines", (Func<Row, object>)(at => new[] { new object[] { "nightrun.turret.part_capacitor", CapacitorAp + CapacitorPerLevel * (int)at["level"] } })),
                Small(ChargerId, 130, 2, "gives", (Func<Row, object>)(at => new Row { { "gain", ChargerAp }, { "save_pct", ChargerSavePct * (int)at["level"] } }), "level_line", new object[] { "nightrun.turret.up_charger", ChargerSavePct },
                    "lines", (Func<Row, object>)(at =>
                    {
                        var l = new List<object[]> { new object[] { "nightrun.turret.part_charger", ChargerAp } };
                        if ((int)at["level"] > 0) l.Add(new object[] { "nightrun.turret.part_charger_save", ChargerSavePct * (int)at["level"] });
                        return l;
                    })),

                Small(SaverId, 120, 1, "next", new Row { { "ap", SaverAp } }, "lines", (Func<Row, object>)(at => new[] { new object[] { "nightrun.turret.part_saver", SaverAp, LeastAp } })),
                Small(BoosterId, 120, 1, "next", new Row { { "boost", 1 } }, "lines", (Func<Row, object>)(at => new[] { new object[] { "nightrun.turret.part_booster" } })),
                Part(WheelId, 2, 1, 160, new[] { "MODULE" }, new object[] { "desc", (Func<Row, object>)(at => new object[] { "nightrun.item.tp_wheel_desc", WheelMove }), "gives", new Row { { "move", WheelMove } }, "lines",(Func<Row, object>)(at => new[] { new object[] { "nightrun.turret.part_wheel", WheelMove } }) }),
            };
        }



        private static KeyValuePair<string, Row> Part(string id, int w, int h, int price, string[] types, object[] more)
        {
            var row = new Row { { "size", new Row { { "w", w }, { "h", h } } }, { "price", price }, { "types", types } };
            return new KeyValuePair<string, Row>(id, row.And(more));
        }


        private static KeyValuePair<string, Row> Weapon(string id, string arm, int w, int h, int price, int ap, string type, Func<Row, object> act, object[][] nodes, int boost, int[] says, params object[] more)
        {
            KeyValuePair<string, Row> p = Part(id, w, h, price, new[] { type, "MODULE" }, more);
            Row row = p.Value;
            row["arm"] = arm;
            row["ap"] = ap;
            row["act"] = act;
            row["nodes"] = nodes;
            row["boost_line"] = new object[] { "nightrun.turret.boost_" + arm, boost };
            row["line"] = (Func<Row, object>)(at =>
            {
                var n = (int[])at["data"];
                var l = new List<object> { "nightrun.turret.arm_" + arm };
                foreach (int i in says) l.Add(i < 0 ? -i : n[i]);
                return l.ToArray();
            });
            return p;
        }


        private static Row Face(string arm, string icon, Func<string, int[], object[]> says, params object[] more)
        {
            var row = new Row { { "name", "nightrun.turret." + arm }, { "desc", (Func<Row, object>)(at => says("nightrun.turret." + arm + "_desc", N(at))) }, { "icon", "nr_icon_act_" + icon } };
            return row.And(more);
        }


        private static object[] Up(string text, int max, int step, params object[] need)
        {
            var l = new object[need.Length / 2];
            for (int i = 0; i < l.Length; i++) l[i] = new[] { need[i * 2], need[i * 2 + 1] };
            return new object[] { "nightrun.turret.node_" + text, max, step, l };
        }

        private static KeyValuePair<string, Row> Plate(string id, int w, int h, int price, params object[] armor)
        {
            var a = new Row();
            for (int i = 0; i < armor.Length; i += 2) a[(string)armor[i]] = armor[i + 1];
            return Part(id, w, h, price, new[] { "ARMOR", "MODULE" }, new object[] { "armor", a, "levels", 3, "level_dur", PlatePerLevel, "level_line", new object[] { "nightrun.turret.up_dur", PlatePerLevel } });
        }

        private static KeyValuePair<string, Row> Small(string id, int price, int levels, params object[] more)
        {
            KeyValuePair<string, Row> p = Part(id, 1, 1, price, new[] { "MODULE" }, more);
            p.Value["levels"] = levels;
            return p;
        }


        private static int[] N(Row at) { return (int[])((Row)at["part"])["data"]; }

        private static bool Sound(Row ctx, string name) { Do(ctx, "play", "sound", name); return true; }


        private static int More(int n, int pct) { return (n * (100 + pct) + 99) / 100; }

        private static Row Caliber(Row at, int caliber) { return ((Func<Row, Row>)at["caliber"])(new Row { { "caliber", caliber } }); }


        private static int SameKick(Row at, int caliber, int pct)
        {
            int own = (int)Caliber(at, GunCaliber)["recoil"], his = (int)Caliber(at, caliber)["recoil"];
            return (own * pct + his - 1) / his;
        }




        private static Row Shoot(Row ctx, int[] n, params object[] more)
        {
            bool pierce = n[AtPierce] > 0 && Armored(ctx);
            var a = new List<object> { "target", ctx["target"], "shots", n[AtShots], "damage", n[AtDamage], "caliber", pierce ? n[AtPierce] : GunCaliber, "ammo", pierce ? "piercing" : "standard",
                "gun_class", "smg", "range", GunReach, "recoil", n[pierce ? AtPierceRecoil : AtRecoil], "suppress", n[AtSuppress] > 0, "noise", WholeRoom };
            a.AddRange(more);
            return Do(ctx, "strike", a.ToArray());
        }


        private static object Press(Row ctx)
        {
            Row got = Shoot(ctx, N(ctx));
            if (!(bool)got["ok"] && (string)got["why"] == "sight") Do(ctx, "refuse", "why", "nightrun.turret.hidden");
            return got["ok"];
        }


        private static bool Armored(Row ctx)
        {
            int id = (int)((Row)ctx["target"])["id"];
            foreach (Row u in Units(ctx)) if ((int)u["id"] == id) return (int)u["armor"] > 0;
            return false;
        }


        private static bool Beam(Row ctx, int[] n, params object[] more)
        {
            var a = new List<object> { "range", n[AtBeamRange], "damage", n[AtBeamDamage], "through", true, "more", n[AtMore], "wear", n[AtBurn], "sound", "turret_laser", "look", "laser" };
            if (n[AtSpare] > 0) { a.Add("spare"); a.Add("hero"); }
            a.AddRange(more);
            return (bool)Do(ctx, "strike_line", a.ToArray())["ok"];
        }


        private static object Lit(Row at, int[] n) { return Do(at, "line", "range", n[AtBeamRange], "through", true)["cells"]; }


        private static object LitFrom(Row at, int[] n) { return Do(at, "line", "from", at["cell"], "dir", "all", "range", n[AtBeamRange], "through", true)["cells"]; }





        private static bool Call(Row ctx, int[] n)
        {
            var me = (Row)ctx["actor"];
            bool any = false, drawn = false;
            foreach (Row u in Units(ctx))
            {
                if ((bool)u["ours"] || (bool)u["down"] || !Within((int)u["x"] - (int)me["x"], (int)u["y"] - (int)me["y"], n[AtCallRange])) continue;
                Row called = Do(ctx, "retarget", "target", u["id"], "rounds", n[AtCallRounds], "why", "nightrun.turret.drawn");
                bool moved = (bool)called["ok"];
                if (!moved && !called.ContainsKey("already")) continue;
                drawn = true;
                if (Rattle(ctx, u["id"], n) || moved) any = true;
            }
            if (any) return true;

            if (drawn) { Do(ctx, "refuse", "why", "nightrun.turret.drawn_already"); return false; }
            Row lured = Do(ctx, "lure", "about", me, "range", n[AtCallRange]);
            if ((bool)lured["ok"]) { Rattle(ctx, lured["id"], n); return true; }
            Do(ctx, "refuse", "why", "nightrun.turret.nobody");
            return false;
        }


        private static bool Rattle(Row ctx, object id, int[] n)
        {
            bool hurt = n[AtPain] > 0 && (int)Do(ctx, "add_pain", "target", id, "amount", n[AtPain])["done"] != 0;
            bool off = n[AtCut] > 0 && Raise(ctx, id, Rattled, new Row { { Until, (int)ctx["round"] + n[AtCallRounds] - 1 }, { Cut, n[AtCut] } });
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
            var vars = new Row { { Hit, n[AtMarkHit] }, { Crit, n[AtCrit] }, { Back, n[AtBack] }, { By, me }, { Slot, slot }, { Turn, last + 1 } };
            if (!Raise(ctx, id, Marked, vars)) { Do(ctx, "refuse", "why", "nightrun.turret.marked_already"); return false; }
            mine.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i <= mine.Count - n[AtMarkCount]; i++) Do(ctx, "drop_state", "target", mine[i].Value, "name", Marked);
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
            if ((int)m[Back] == 0) return;
            foreach (Row u in Units(ctx))
                if (u["id"].Equals(m[By]))
                {
                    int got = (int)Do(ctx, "add_ap", "target", m[By], "amount", m[Back])["done"];
                    Row t = Vars(ctx, m[By], Tree);
                    if (t != null) Set(ctx, m[By], Tree, new Row { { Free, FreeLeft((int)t[Free], (int)u["ap"]) + got } });
                }
        }


        private static List<Row> Circle(Row mid, int r, bool soft)
        {
            var l = new List<Row>();
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (Within(x, y, r)) l.Add(new Row { { "x", (int)mid["x"] + x }, { "y", (int)mid["y"] + y }, { "soft", soft } });
            return l;
        }


        private static bool Within(int dx, int dy, int r) { return 4 * (dx * dx + dy * dy) <= (2 * r + 1) * (2 * r + 1); }
    }
}
