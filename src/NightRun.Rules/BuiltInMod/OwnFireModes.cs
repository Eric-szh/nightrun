using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{




    internal static class OwnFireModes
    {
        public static void Register(string source, Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>> mode)
        {
            mode(source, "Burst", Def("burst", "tip_args", new[] { "next" }, "button_from", 0, "close_burst", true, "default", true, "start_option", 0, "one_pull_if_one", true,
                "one_name_key", "nightrun.battle.mode_single", "shell_name_key", "nightrun.tip.ap_shot"), AtAim);
            mode(source, "Single", Def("single", "tip_args", new[] { "next" }, "min_shots", 2, "button_from", 2, "fixed_shots", 1, "costs_as_single", true, "suppresses", false, "one_pull", true, "start_option", 1), AtAim);
            mode(source, "Sweep", Def("sweep", "tip_args", new[] { "next" }, "class_note_key", "nightrun.tip.class_mode_sweep", "min_shots", 2, "button_from", 2, "lists_targets", true, "close_burst", true, "start_option", 2), Sweep);
            mode(source, "Grenade", Def("grenade", "tip_args", new[] { "next" }, "fixed_shots", 1, "ap", "CostAttack", "suppresses", false), Whole);
            mode(source, "Triple", Def("triple", "tip_args", new[] { "next", "burst_recoil_pct" }, "class_note_key", "nightrun.tip.class_mode_triple", "min_shots", 3, "button_from", 3, "fixed_shots", 3, "class_recoil", true, "part_calibrates", true), AtAim);
            mode(source, "Band", Def("band", "tip_args", new[] { "next", "burst_recoil_pct", "band_shots" }, "class_note_key", "nightrun.tip.class_mode_band", "panel_note_key", "nightrun.tip.panel_band", "button_from", 2, "ground", true), Band);
            mode(source, "OneBarrel", Def("barrel", "tip_args", new[] { "next", "burst_recoil_pct", "band_shots", "all_barrels_stamina", "ap_now", "ap", "barrel_follow_ap" }, "fixed_shots", 1, "suppresses", false), Whole);
            mode(source, "AllBarrels", Def("barrels", "tip_args", new[] { "next", "burst_recoil_pct", "band_shots", "all_barrels_stamina", "ap_now" }, "suppresses", false), Whole);

            mode(source, "Pour", Def("pour", "tip_args", new[] { "next", "ap", "min_spread" }, "button_from", 0, "ap", "PourCost", "min_spread", "PourMinSpreadDeg", "auto_mode", "Burst", "once_per_round", true, "needs_walk", true), AtAim);
        }

        private static Dictionary<string, object> Def(string key, params object[] pairs)
        {
            var d = new Dictionary<string, object> { { "name_key", "nightrun.battle.mode_" + key }, { "label_key", "nightrun.battle.mode_label_" + key }, { "tip_key", "nightrun.battle.mode_tip_" + key } };
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }


        private static void AtAim(Dictionary<string, object> raw)
        {
            var c = new FireContext(raw);
            if (c.Shape != "bullets") { c.FireWhole(c.Aim); return; }
            int can = c.Pull(c.Shots);
            for (int i = 0; i < can; i++) c.Shoot(c.Aim);
        }


        private static void Sweep(Dictionary<string, object> raw)
        {
            var c = new FireContext(raw);
            if (c.Shape != "bullets") { c.FireWhole(c.Aim); return; }
            int[] who = c.SweepTargets(c.Aim, c.Shots);
            int can = c.Pull(c.Shots, plan: who);
            for (int i = 0; i < can; i++) c.Shoot(who[i]);
        }


        private static void Band(Dictionary<string, object> raw)
        {
            var c = new FireContext(raw);
            if (c.Line == null) AtAim(raw);
            else c.FireLine(c.Line["from"], c.Line["to"]);
        }


        private static void Whole(Dictionary<string, object> raw)
        {
            var c = new FireContext(raw);
            c.FireWhole(c.Aim);
        }
    }
}
