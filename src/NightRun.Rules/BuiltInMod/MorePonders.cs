using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal static class MorePonders
    {
        private const string Text = "nightrun.ponder.", Smg = "smg", Pistol = "heavy_handmade_pistol", Knife = "combat_knife", Pipe = "pipe_weapon";

        internal static void Register(Action<string, string, Row> add, string source)
        {
            string[] open = { ".......", "P......", "......." };

            add(source, "overwatch", R("title", Text + "overwatch", "group", new[] { "shooting", "melee" }, "order", 20, "icon", "nr_icon_act_watch", "on", new[] { "button:watch", "button:retaliate" },
                "map", open,
                "you", R("gun", Smg, "mode", "Single", "parts", new[] { "rds" }, "spare", R("standard", 60)),
                "foes", R("foe", R("at", At(5, 1), "mood", "hostile", "card", "Pursue", "look", "thief_knife", "hp", 500), "other", R("at", At(1, 1), "mood", "hostile", "card", "Slash", "look", "thief_knife", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("overwatch.80", "hand"),
                    R("do", "watch"), R("wait", 1.0),
                    Say("overwatch.81", "foe"),
                    R("do", "end_turn"),
                    Say("overwatch.82", "foe"),
                    R("hide", "foe"), R("hold", R("melee", Knife)), R("show", "other"),
                    R("do", "retaliate"),
                    Say("overwatch.83", "other"),
                    R("do", "end_turn"), R("wait", 1.0),
                }));
            add(source, "throwables", R("title", Text + "throwables", "group", new[] { "gear", "stealth" }, "order", 1, "icon", "nr_icon_grenade", "on", new[] { "item:flashbang", "item:smoke_grenade" },
                "map", open,
                "you", R("gun", Smg, "mode", "Single", "items", R("flash", 2, "smoke", 2), "spare", R("standard", 60)),
                "foes", R("a", R("at", At(5, 1), "hp", 500), "b", R("at", At(5, 0), "hp", 500), "gunman", R("at", At(5, 1), "mood", "hostile", "gun", Pistol, "hp", 500)),
                "steps", new[]
                {
                    R("show", "a"), R("show", "b"),
                    Say("throwables.84", "ap"),
                    R("do", "flash", "cell", At(5, 1)),
                    Say("throwables.85", "a"),
                    R("do", "end_turn"),
                    R("do", "smoke", "cell", At(3, 1)),
                    Say("throwables.86", At(3, 1)),
                    R("reset", true), R("show", "gunman"),
                    Say("throwables.87", "gunman"),
                }));
            add(source, "stamina", R("title", Text + "stamina", "group", "resource", "order", 1, "icon", "nr_icon_breathe", "on", new[] { "button:breathe" },
                "map", open,
                "you", R("gun", Smg, "mode", "Single", "spare", R("standard", 60)),
                "foes", R("foe", R("at", At(4, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("do", "aim"),
                    Say("stamina.97", "stamina"),
                    R("do", "end_turn"),
                    R("do", "breathe"),
                    Say("stamina.98", "ap"),
                    R("say", Text + "stamina.99"),
                    R("say", Text + "stamina.100"),
                }));
            add(source, "combo", R("title", Text + "combo", "group", "melee", "order", 20, "icon", "nr_icon_act_twin", "on", new[] { "button:twin", "button:cqb", "button:pry", "item:crowbar" },
                "map", open,
                "you", R("melee", Knife, "other", Knife),
                "foes", R("foe", R("at", At(1, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("do", "twin", "to", "foe", "want", "11"),
                    Say("combo.101", "foe"),
                    R("do", "end_turn"),
                    R("hold", R("gun", Pistol, "other", Knife)),
                    R("do", "cqb", "to", "foe", "want", "11"),
                    Say("combo.102", "foe"),
                    R("do", "end_turn"),
                    R("reset", true), R("show", "foe"), R("hold", R("melee", "crowbar")),
                    R("do", "pry", "to", "foe"),
                    Say("combo.103", "foe"),
                    R("reset", true), R("show", "foe"), R("hold", R("melee", "crowbar")),
                    R("put", "wall", "cell", At(2, 1)),
                    R("do", "pry", "to", "foe"),
                    Say("combo.104", "foe"),
                }));
            add(source, "dazzle", R("title", Text + "dazzle", "group", new[] { "gear", "stealth" }, "order", 2, "icon", "nr_icon_act_dazzle", "on", new[] { "button:dazzle", "item:flashlight" },
                "map", open,
                "you", R("gun", Pistol, "slot", "flashlight", "spare", R("standard", 30)),
                "foes", R("foe", R("at", At(2, 1), "mood", "hostile", "gun", Pistol, "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("dazzle.92", "hand"),
                    Say("dazzle.93", "foe"),
                    R("do", "dazzle", "to", "foe"),
                    Say("dazzle.94", "foe"),
                    R("do", "shoot", "to", "foe", "want", "1"),
                    R("do", "end_turn"),
                    Say("dazzle.95", "foe"),
                    Say("dazzle.96", "you"),
                }));
            add(source, "parts", R("title", Text + "parts", "group", "shooting", "order", 19, "icon", "nr_icon_aim", "on", new[] { "button:part" },
                "map", open,
                "you", R("gun", Smg, "mode", "Single", "slot", "match_barrel", "spare", R("standard", 60)),
                "foes", R("foe", R("at", At(4, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("parts.105", "hand"),
                    R("do", "head"),
                    Say("parts.106", "foe"),
                    R("do", "shoot", "to", "foe", "want", "1"),
                    Say("parts.107", "foe"),
                    R("do", "end_turn"), R("do", "arm"), R("do", "shoot", "to", "foe", "want", "1"),
                    Say("parts.108", "foe"),
                    R("do", "end_turn"), R("do", "leg"), R("do", "shoot", "to", "foe", "want", "1"),
                    Say("parts.109", "foe"),
                    Say("parts.110", "foe"),
                }));
            add(source, "lure", R("title", Text + "lure", "group", "stealth", "order", 20, "icon", "nr_icon_throw", "on", new[] { "button:laser", "item:casing", "item:glass_shards" },
                "map", open,
                "you", R("items", R("junk", 3, "casing", 30, "laser", 1)),
                "foes", R("foe", R("at", At(5, 1), "mood", "unaware", "face", "right", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("do", "junk", "cell", At(3, 0)),
                    Say("lure.88", "foe"),
                    R("reset", true), R("show", "foe"),
                    R("do", "laser", "cell", At(6, 0)),
                    Say("lure.89", At(6, 0)),
                    R("reset", true), R("show", "foe"),
                    R("do", "casing", "cell", At(3, 0)),
                    Say("lure.90", At(3, 0)),
                    R("do", "end_turn"),
                    Say("lure.91", "alert"),
                }));
            add(source, "jam", R("title", Text + "jam", "group", new[] { "care", "shooting" }, "order", 1, "icon", "nr_icon_reload_jam_s", "on", new[] { "button:unjam" },
                "map", open,
                "you", R("gun", Smg, "mode", "Burst", "care", 10, "spare", R("standard", 90)),
                "foes", R("foe", R("at", At(4, 1), "hp", 500), "gunman", R("at", At(4, 1), "gun", Pistol, "care", 5, "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    R("say", Text + "jam.65", "at", "hand"),
                    R("say", Text + "jam.66", "at", "hand"),
                    R("do", "shoot", "to", "foe", "need", "jam"),
                    Say("jam.67", "hand"),
                    Say("jam.68", "hand.ammo"),
                    R("do", "clear"),
                    Say("jam.69", "ap"),
                    R("say", Text + "jam.70"),
                    R("say", Text + "jam.71"),
                    R("say", Text + "jam.72"),
                    R("say", Text + "jam.73"),
                    R("hide", "foe"), R("show", "gunman"),
                    R("foe", "shoot", "by", "gunman", "want", "1", "need", "jam"),
                    Say("jam.74", "gunman"),
                }));
            add(source, "care", R("title", Text + "care", "group", "care", "order", 2, "icon", "nr_icon_reload", "on", new[] { "item:gun_parts" },
                "map", open,
                "you", R("gun", Smg, "mode", "Burst", "care", 40, "spare", R("standard", 90)),
                "foes", R("foe", R("at", At(4, 1), "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("care.75", "hand"),
                    R("do", "shoot", "to", "foe", "need", "jam"),
                    Say("care.76", "hand"),
                    R("do", "clear"),
                    R("do", "end_turn"),
                    R("do", "shoot", "to", "foe"),
                    Say("care.77", "hand.name"),
                    Say("care.78", "hand"),
                    Say("care.79", "foe"),
                }));
            add(source, "alarm", R("title", Text + "alarm", "group", new[] { "foes", "stealth" }, "order", 20, "icon", "nr_icon_alarm", "on", new[] { "state:alarm" },
                "map", open,
                "foes", R("foe", R("at", At(5, 1), "mood", "hostile", "hp", 500)),
                "steps", new[]
                {
                    R("put", "wall", "cell", At(2, 0)), R("put", "wall", "cell", At(2, 1)), R("put", "wall", "cell", At(2, 2)), R("put", "alarm", "cell", At(5, 0)),
                    R("show", "foe"),
                    R("do", "end_turn"),
                    Say("alarm.60", "foe"),
                    R("do", "end_turn"),
                    Say("alarm.61", At(5, 0)),
                    R("do", "end_turn"),
                    Say("alarm.62", At(5, 0)),
                    R("say", Text + "alarm.63"),
                    Say("alarm.64", At(5, 0)),
                }));
            SurvivalRooms(add, source, open);
            SummonRooms(add, source, open);
        }


        private static void SurvivalRooms(Action<string, string, Row> add, string source, string[] open)
        {
            add(source, "needs", R("title", Text + "needs", "group", "food", "order", 1, "icon", "bottled_water",
                "on", new[] { "item:cup_noodle", "item:processed_meat", "item:nutrifruit" },
                "map", open,
                "you", R("fed", 405, "water", 320),
                "foes", R("foe", R("at", At(5, 1), "hp", 500)),
                "steps", new[]
                {
                    Say("needs.1", "vitals"),
                    Say("needs.2", "fed"),
                    R("do", "end_turn"),
                    Say("needs.3", "chips"),
                    Say("needs.4", "water"),
                    R("do", "eat", "item", R("kcal", 400)),
                    Say("needs.5", "fed"),
                }));
            add(source, "water", R("title", Text + "water", "group", "food", "order", 2, "icon", "bottled_water", "on", new[] { "item:bottled_water" },
                "map", open,
                "you", R("fed", 900, "water", 200),
                "steps", new[]
                {
                    R("do", "drink", "item", R("ml", 200, "grade", "Rust")),
                    Say("water.6", "water"),
                    Say("water.7", "water"),
                    R("do", "drink", "item", R("ml", 500, "grade", "Ghost", "microbe", 4)),
                    Say("water.8", "chips"),
                    R("do", "drink", "item", R("ml", 500, "grade", "Base", "toxic", 10)),
                    Say("water.9", "vitals"),
                    R("do", "end_turn"),
                    R("do", "drink", "item", R("ml", 500, "grade", "Gutter", "toxic", 25)),
                    Say("water.10", "chips"),
                    Say("water.11", "chips"),
                    Say("water.12", "water"),
                    Say("water.13", "water"),
                    Say("water.14", "chips"),
                }));
            add(source, "traits", R("title", Text + "traits", "group", "food", "order", 3,
                "on", new[] { "item:galaxy_blend", "item:energy_drink" },
                "map", open,
                "you", R("fed", 500, "water", 600, "pain", 60),
                "steps", new[]
                {
                    R("do", "eat", "item", R("kcal", 100, "fx", new[] { "sweet" })),
                    Say("traits.15", "chips"),
                    Say("traits.16", "fed"),
                    R("do", "eat", "item", R("kcal", 100, "fx", new[] { "warm" })),
                    Say("traits.17", "pain"),
                    R("do", "drink", "item", R("ml", 200, "grade", "Base", "fx", new[] { "chilled" })),
                    Say("traits.18", "water"),
                    R("do", "end_turn"),
                    R("do", "eat", "item", R("kcal", 100, "fx", new[] { "luxury" })),
                    Say("traits.19", "chips"),
                    R("do", "eat", "item", R("kcal", 100, "fx", new[] { "salty" })),
                    Say("traits.20", "water"),
                    Say("traits.21", "vitals"),
                }));
            add(source, "pain", R("title", Text + "pain", "group", "resource", "order", 3, "icon", "nr_icon_alert",
                "on", new[] { "bar:pain" },
                "map", open,
                "you", R("pain", 20),
                "foes", R("foe", R("at", At(1, 1), "mood", "hostile", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("pain.22", "pain"),
                    R("do", "end_turn"),
                    Say("pain.23", "pain"),
                    Say("pain.24", "chips"),
                    Say("pain.25", "foe"),
                    Say("pain.26", "foe"),
                }));
            add(source, "booze", R("title", Text + "booze", "group", "drugs", "order", 1, "icon", "red_beer", "on", new[] { "item:red_beer", "item:nudka", "item:cigarettes" },
                "map", open,
                "you", R("pain", 50),
                "steps", new[]
                {
                    Say("booze.27", "pain"),
                    R("do", "ingest", "item", R("kind", "Liquid", "ml", 330, "booze", 1)),
                    Say("booze.28", "chips"),
                    Say("booze.29", "pain"),
                }));
            add(source, "drugs", R("title", Text + "drugs", "group", "drugs", "order", 2, "icon", "fanta_pill", "on", new[] { "item:dream_dust", "item:oxymo", "item:fanta_pill", "item:caffeine_pill", "item:nomore" },
                "map", open,
                "you", R("pain", 90),
                "steps", new[]
                {
                    Say("drugs.30", "pain"),
                    R("do", "ingest", "item", R("kind", "DreamDust", "layers", 1)),
                    Say("drugs.31", "chips"),
                    R("do", "ingest", "item", R("kind", "Oxymo", "layers", 1)),
                    Say("drugs.32", "chips"),
                    R("do", "end_turn"),
                    R("do", "ingest", "item", R("kind", "FantaPill", "layers", 1)),
                    Say("drugs.33", "chips"),
                    R("do", "ingest", "item", R("kind", "Caffeine", "layers", 1)),
                    Say("drugs.34", "vitals"),
                    R("do", "ingest", "item", R("kind", "Nomore", "layers", 1)),
                    Say("drugs.35", "chips"),
                    Say("drugs.36", "chips"),
                }));
            add(source, "overdose", R("title", Text + "overdose", "group", "drugs", "order", 3, "icon", "dream_dust",
                "on", new[] { "item:fanta_pill", "item:dream_dust" },
                "map", open,
                "you", R("pain", 60),
                "steps", new[]
                {
                    Say("overdose.37", "vitals"),
                    R("do", "ingest", "item", R("kind", "DreamDust", "layers", 4)),
                    Say("overdose.38", "chips"),
                    Say("overdose.39", "chips"),
                    Say("overdose.40", "chips"),
                    Say("overdose.41", "chips"),
                    Say("overdose.42", "chips"),
                }));
            add(source, "mixture", R("title", Text + "mixture", "group", new[] { "drugs", "food" }, "order", 4, "icon", "nudka",
                "on", new[] { "item:bottled_water", "item:red_beer" },
                "map", open,
                "you", R("fed", 500, "water", 500, "pain", 60),
                "steps", new[]
                {
                    Say("mixture.43", "vitals"),
                    R("do", "ingest", "item", R("kind", "Liquid", "ml", 300, "booze", 2, "kcal", 300)),
                    Say("mixture.44", "chips"),
                    Say("mixture.45", "chips"),
                    Say("mixture.46", "fed"),
                    Say("mixture.47", "chips"),
                    Say("mixture.48", "vitals"),
                    Say("mixture.49", "vitals"),
                }));
            add(source, "scarf", R("title", Text + "scarf", "group", new[] { "identity", "gear" }, "order", 1, "icon", "nightrun.headscarf", "on", new[] { "item:nightrun.headscarf" },
                "map", open,
                "you", R("scarf", 34),
                "foes", R("foe", R("at", At(4, 1), "mood", "challenge", "face", "left", "hp", 500)),
                "steps", new[]
                {
                    Say("scarf.50", "you"),
                    Say("scarf.51", "you"),
                    R("show", "foe"),
                    Say("scarf.52", "foe"),
                    Say("scarf.53", "foe"),
                    Say("scarf.54", "you"),
                    Say("scarf.55", "you"),
                }));
            add(source, "witness", R("title", Text + "witness", "group", "identity", "order", 2, "icon", "nr_icon_question",
                "on", new[] { "state:unaware" },
                "map", open,
                "you", R("melee", Pipe),
                "foes", R("foe", R("at", At(1, 1), "mood", "unaware", "face", "right", "hp", 30), "other", R("at", At(5, 1), "mood", "unaware", "face", "right", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"), R("show", "other"),
                    Say("witness.56", "other"),
                    Say("witness.57", "foe"),
                    R("do", "heavy", "to", "foe"),
                    Say("witness.58", "foe"),
                    Say("witness.59", "foe"),
                }));
            add(source, "leave", R("title", Text + "leave", "group", "leave", "order", 1, "icon", "smelling_salt",
                "on", new[] { "button:leave", "item:smelling_salt" },
                "map", open,
                "you", R("hp", 1, "items", R("salts", 1)),
                "foes", R("foe", R("at", At(1, 1), "mood", "hostile", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("leave.111", "you"),
                    Say("leave.112", "you"),
                    Say("leave.113", "you"),
                    R("do", "end_turn"),
                    Say("leave.114", "you"),
                }));
        }


        private static void SummonRooms(Action<string, string, Row> add, string source, string[] open)
        {
            var rats = new Row();
            foreach (string k in new[] { "hp", "max" }) rats[k] = new[] { 12, 12, 12, 12 };
            foreach (string k in new[] { "weight", "bw" }) rats[k] = new[] { 250, 250, 250, 250 };
            rats["slot"] = rats["ord"] = new[] { 0, 1, 2, 3 };
            rats["tr"] = rats["mad"] = rats["keep"] = new[] { 0, 0, 0, 0 };

            add(source, "turret", R("title", Text + "turret", "group", new[] { "gear" }, "order", 3, "icon", "nr_icon_act_turretplace",
                "on", new[] { "item:nightrun.turret", "button:" + source + ":turret_place" },
                "map", open,
                "you", R("packs", new object[] { R("item", "nightrun.turret", "energy", 100, "states", R("turret", R("cell", 1000, "draw", 100, "gain", 2, "most", 4))) }),
                "foes", R("foe", R("at", At(5, 1), "mood", "unaware", "face", "right", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("turret.115", "you"),
                    R("do", "button:" + source + ":turret_place", "cell", At(1, 1)),
                    Say("turret.116", At(1, 1)),
                    R("do", "end_turn"),
                    Say("turret.117", At(1, 1)),
                    Say("turret.118", At(1, 1)),
                }));
            add(source, "ratpack", R("title", Text + "ratpack", "group", new[] { "gear" }, "order", 4, "icon", "nr_icon_act_ratrelease",
                "on", new[] { "item:nightrun.ratpack", "button:" + source + ":rat_release" },
                "map", open,
                "you", R("packs", new object[] { R("item", "nightrun.ratpack", "hp", 48, "states", R("rats", rats)) }),
                "foes", R("foe", R("at", At(2, 1), "mood", "hostile", "hp", 500)),
                "steps", new[]
                {
                    R("show", "foe"),
                    Say("ratpack.119", "you"),
                    R("do", "button:" + source + ":rat_release", "cell", At(1, 1)),
                    R("do", "button:" + source + ":rat_pin", "to", "foe"),
                    Say("ratpack.120", "foe"),
                    R("do", "end_turn"),
                    R("do", "button:" + source + ":rat_bite", "to", "foe"),
                    Say("ratpack.121", At(1, 1)),
                    R("do", "button:" + source + ":rat_scatter"),
                    Say("ratpack.122", At(1, 1)),
                    Say("ratpack.123", "you"),
                }));
        }

        private static Row Say(string key, string at) { return R("say", Text + key, "at", at); }
        private static Row Say(string key, int[] cell) { return R("say", Text + key, "at", cell); }
        private static int[] At(int x, int y) { return new[] { x, y }; }
        private static Row R(params object[] kv)
        {
            var d = new Row();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }
    }
}
