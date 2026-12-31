using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnSolids
    {
        private static Action<string, string, Row> _solid;
        private static string _source;

        internal static void Register(string source, Func<string, object> lookup)
        {
            _solid = (Action<string, string, Row>)lookup("register_solid");
            _source = source;
            string[] one = { "" }, crate = { "", "_open", "_target" }, box = { "", "_open" };
            Box("nr_crate", crate, At(5, 13, 37, 19), At(9, 1, 32, 12), 60, 70);
            Box("nr_crate_den", crate, At(5, 11, 37, 20), At(10, 1, 32, 10), 60, 70);
            Box("nr_crate_cartel", crate, At(5, 11, 38, 19), At(7, 1, 34, 10), 60, 70);
            Box("nr_cover", one, At(4, 10, 37, 22), At(9, 1, 35, 9), 55, 90);
            Box("nr_cover_den0", one, At(7, 12, 30, 27), At(12, 1, 28, 11), 85, 70);
            Box("nr_cover_den1", one, At(5, 7, 38, 24), At(8, 1, 32, 6), 55, 70);
            Box("nr_upbox_prize", box, At(3, 18, 41, 24), At(5, 1, 37, 17), 90, 70);
            Box("nr_upbox_eng_modules", box, At(10, 1, 27, 40), null, 100, 45);
            Box("nr_upbox_eng_vault", box, At(10, 4, 27, 42), null, 96, 45, At(10, 0, 27, 4));
            Box("nr_upbox_med_cabinet", box, At(10, 5, 27, 42), null, 94, 45, At(10, 0, 27, 5));
            Box("nr_upbox_med_fridge", box, At(12, 1, 24, 45), null, 105, 50);
            Box("nr_upbox_sec_gear", box, At(10, 4, 27, 42), null, 96, 45, At(10, 0, 27, 4));
            Box("nr_upbox_sec_vault", box, At(10, 5, 28, 42), null, 94, 45, At(10, 0, 28, 5));
            Box("nr_upbox_security", new[] { "", "_open", "_sealed" }, At(5, 6, 37, 37), null, 88, 50, At(5, 0, 37, 6));
            Box("nr_upbox_ser_daily", box, At(12, 6, 24, 41), null, 92, 40, At(12, 0, 24, 6));
            Box("nr_upbox_ser_food", box, At(6, 3, 35, 45), null, 101, 40, At(6, 0, 35, 3));
            Box("nr_upbox_eng_parts", box, At(9, 3, 30, 24), null, 65, 60);
            Box("nr_upbox_sec_ammo", box, At(9, 3, 30, 26), null, 65, 60);
            Box("nr_upbox_ser_vault", box, At(9, 1, 30, 26), null, 65, 60);
            Box("nr_upbox_med_vault", box, At(8, 5, 32, 25), null, 55, 30, At(8, 0, 32, 5));
            foreach (string up in new[] { "o", "s", "w" })
            {
                int top = up == "o" ? 0 : 16;
                foreach (string side in new[] { "00", "01", "10", "11" })
                {
                    Shelf("nr_shelf_" + up + "f" + side, At(1, 40, 46, 24), At(1, top, 46, 40 - top));
                    Shelf("nr_shelf_" + up + "w" + side, At(1, 18, 46, 24), At(1, 17, 46, 1));
                    Shelf("nr_shelf_" + up + "s" + side, At(1, 63, 46, 1), At(1, top, 46, 63 - top));
                }
            }
            _solid(source, "nr_camp_oil_drum", OwnCamp.R("shape", "round", "front", new[] { 15, 4, 17, 29 }, "top", new[] { 12, 0, 23, 9 }, "high", 85, "wide", 64, "deep", 64));
            _solid(source, "nr_camp_barrel_fire", OwnCamp.R("shape", "round", "front", new[] { 14, 16, 18, 24 }, "rise", new[] { 15, 0, 17, 14 }, "high", 80, "wide", 64, "deep", 64));
            _solid(source, "nr_camp_water_barrel", OwnCamp.R("shape", "round", "front", new[] { 13, 10, 19, 27 }, "top", new[] { 11, 0, 25, 9 }, "high", 92, "wide", 66, "deep", 66));
            _solid(source, "nr_camp_water_jar", OwnCamp.R("shape", "round", "front", new[] { 12, 17, 24, 18 }, "top", new[] { 11, 0, 25, 13 }, "high", 80, "wide", 75, "deep", 75));
            _solid(source, "nr_camp_laundry", OwnCamp.R("shape", "round", "front", new[] { 11, 19, 25, 17 }, "top", new[] { 6, 0, 36, 17 }, "high", 65, "wide", 85, "deep", 85));
            _solid(source, "nr_camp_tyres", OwnCamp.R("shape", "round", "front", new[] { 14, 17, 19, 12 }, "top", new[] { 7, 0, 28, 15 }, "high", 50, "wide", 80, "deep", 80));
            _solid(source, "nr_camp_tank", OwnCamp.R("shape", "round", "front", new[] { 13, 9, 19, 28 }, "top", new[] { 12, 0, 21, 9 }, "high", 100, "wide", 62, "deep", 62));
            _solid(source, "nr_camp_sign", OwnCamp.R("shape", "board", "front", new[] { 0, 0, 29, 45 }, "high", 110, "wide", 70));
            _solid(source, "nr_camp_warning", OwnCamp.R("shape", "board", "front", new[] { 0, 0, 20, 44 }, "high", 108, "wide", 49));
            _solid(source, "nr_camp_tin_panel", OwnCamp.R("shape", "board", "front", new[] { 2, 0, 43, 29 }, "high", 70, "wide", 100));
            _solid(source, "nr_camp_partition", OwnCamp.R("shape", "board", "front", new[] { 0, 1, 48, 59 }, "high", 150, "wide", 100));
            _solid(source, "nr_camp_clothesline", OwnCamp.R("shape", "board", "front", new[] { 0, 0, 88, 69 }, "high", 170, "wide", 183));
        }

        private static int[] At(int left, int top, int wide, int high) { return new[] { left, top, wide, high }; }


        private static void Box(string name, string[] ends, int[] front, int[] top, int high, int deep, int[] rise = null)
        {
            foreach (string end in ends)
            {
                Row row = OwnCamp.R("front", front, "high", high, "wide", (front[2] + 3) * 100 / 48, "deep", deep);
                if (top != null) row["top"] = top;
                if (rise != null) { row["rise"] = rise; row["top"] = At(front[0], front[1] + 2, front[2], 1); }
                _solid(_source, name + end, row);
            }
        }


        private static void Shelf(string picture, int[] front, int[] top) { _solid(_source, picture, OwnCamp.R("front", front, "top", top, "side", At(1, 17, 46, 1), "high", 100, "wide", 100, "deep", 100)); }
    }
}
