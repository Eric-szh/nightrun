using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    public static class OwnMarks
    {
        public const string Hole = "hole", ChipTop = "chip_top", ChipLeft = "chip_left", ChipRight = "chip_right", Case = "case", Scorch = "scorch", Blood = "blood", Splat = "splat";

        public static void Register(Action<string, string, Row> mark, string source)
        {
            Action<string, string[], bool, bool> add = (name, pictures, wall, darken) =>
                mark(source, name, new Row { { "pictures", pictures }, { "on", wall ? "wall" : "floor" }, { "darken", darken } });
            add(Hole, Numbered("nr_mark_hole", 4), true, false);
            add(ChipTop, Numbered("nr_mark_chip_top", 2), true, false);
            add(ChipLeft, Numbered("nr_mark_chip_left", 2), true, false);
            add(ChipRight, Numbered("nr_mark_chip_right", 2), true, false);
            add(Case, Numbered("nr_mark_case", 4), false, false);
            add(Scorch, new[] { "nr_mark_scorch" }, false, true);
            add(Blood, Numbered("nr_mark_blood", 2), false, false);
            add(Splat, Numbered("nr_mark_splat", 2), false, false);
        }

        private static string[] Numbered(string name, int n)
        {
            var all = new string[n];
            for (int i = 0; i < n; i++) all[i] = name + i;
            return all;
        }
    }
}
