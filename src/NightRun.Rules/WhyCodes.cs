using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum WhyNumber { None, Ap, Stamina, Cells, Count }




    public static class WhyCodes
    {
        private static readonly Dictionary<string, WhyNumber> Known = Build();

        public static bool Has(string code) { return code != null && Known.ContainsKey(code); }
        public static WhyNumber Number(string code) { return Known[code]; }
        public static IEnumerable<string> All { get { return Known.Keys; } }

        private static Dictionary<string, WhyNumber> Build()
        {
            var d = new Dictionary<string, WhyNumber>(StringComparer.Ordinal);

            Add(d, WhyNumber.Ap, "ap", "held");
            Add(d, WhyNumber.Stamina, "stamina");

            Add(d, WhyNumber.Cells, "far", "range", "close");
            Add(d, WhyNumber.None, "reach", "wall");

            Add(d, WhyNumber.None, "unseen", "target", "sight", "facing", "tired", "numb", "whole", "impure", "notchem");

            Add(d, WhyNumber.None, "heavy", "boss", "woke", "line", "blocked");

            Add(d, WhyNumber.None, "weapon", "jammed", "notjammed", "empty", "bolt", "nobolt", "noammo", "nocell", "underempty", "full", "mode", "band", "short", "long", "walked", "onebarrel", "pour_used", "pour_not_walked", "mode_used", "mode_not_walked", "bipod", "nosight");

            Add(d, WhyNumber.None, "hand", "twohand", "nodual", "notool", "noitem", "nofabric", "nolight", "nolaser", "nopipe", "nocounter", "throw");
            Add(d, WhyNumber.Count, "few");

            Add(d, WhyNumber.None, "already", "again", "used", "spent", "attacked", "between", "stackmax", "useless", "nothing", "nokcal", "off", "zero", "perk", "gunshy", "armor", "tripped");

            Add(d, WhyNumber.None, "card", "tool", "locked", "shutter", "open", "notrap", "occupied", "pinned");
            Add(d, WhyNumber.None, "author");
            Add(d, WhyNumber.None, "allyout", "allyclear", "allydown", "allyhid");

            Add(d, WhyNumber.None, "over", "actor", "guard", "unknown", "thinking");
            return d;
        }

        private static void Add(Dictionary<string, WhyNumber> d, WhyNumber n, params string[] codes)
        {
            foreach (string c in codes) d.Add(c, n);
        }
    }
}
