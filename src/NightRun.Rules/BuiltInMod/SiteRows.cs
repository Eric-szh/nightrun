using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal abstract class SiteRows
    {

        internal static Row Site(params object[] pairs)
        {
            var d = new Row { { "source", "nightrun" } };
            for (int i = 0; i < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }


        internal static readonly string[] MeleePeople = { "thief", "thief_knife", "den_carrier", "cartel_melee" };

















        internal static Row S(int col, int row, string kind, int danger, string rooms, params string[] flags)
        {
            var d = new Row { { "col", col }, { "row", row }, { "kind", kind }, { "danger", danger }, { "rooms", rooms } };
            foreach (string f in flags) d[f] = true;
            return d;
        }

        internal static Row Rest(int col, int row) { return new Row { { "col", col }, { "row", row }, { "kind", "rest" } }; }

        internal static Row Boss(int col, int row, int danger, string rooms) { return S(col, row, "clear", danger, rooms, "boss"); }

        internal static Row L(object a, object b, string kind = "normal", string path = null, int mid = 0)
        {
            var d = new Row { { "a", a }, { "b", b }, { "kind", kind } };
            if (path != null) d["path"] = path;
            if (mid != 0) d["mid"] = mid;
            return d;
        }

        internal static int[] P(int col, int row) { return new[] { col, row }; }

        internal static Row X(int col, int row, string goods) { return new Row { { "col", col }, { "row", row }, { "goods", goods } }; }




        internal sealed class Layout : Row
        {
            internal Layout() { }

            internal Layout(Layout from) : base(from) { }
            private Layout Put(string field, object value) { this[field] = value; return this; }

            internal Layout Patrols(params int[][] routes) { return Put("patrols", routes); }

            internal Layout Spots(params Row[] people) { return Put("spots", people); }

            internal Layout Budget(params Row[] cells) { return Put("budget_spots", cells); }

            internal Layout Watch(params Row[][] sets) { return Put("watch_sets", sets); }

            internal Layout Boxes(params string[] kinds) { return Put("box_kinds", kinds); }

            internal Layout Private() { return Put("private", true); }

            internal Layout Fold() { return Put("fold", true); }
        }


        internal static Row Who(int x, int y, string can, params Row[] also)
        {
            var d = new Row { { "who", new[] { x, y } }, { "can", Can(can) } };
            if (also.Length > 0) d["also"] = also;
            return d;
        }

        internal static Row At(int x, int y, string face, string can, int toX = -1, int toY = -1)
        {
            var d = new Row { { "at", new[] { x, y } }, { "face", face }, { "can", Can(can) } };
            if (toX >= 0) d["patrol"] = new[] { toX, toY };
            return d;
        }

        internal static Row Slot(int x, int y, string can, bool gun = false, int toX = -1, int toY = -1)
        {
            Row d = At(x, y, "left", can, toX, toY);
            d["gun"] = gun;
            return d;
        }

        internal static Row[] Cells(int rows, bool gun, params int[] xy)
        {
            var d = new Row[xy.Length / 2];
            for (int i = 0; i < d.Length; i++) d[i] = Slot(xy[2 * i], rows > 0 ? rows - 1 - xy[2 * i + 1] : xy[2 * i + 1], "", gun);
            return d;
        }

        internal static Row[] Set(params Row[] people) { return people; }

        internal static Row Post(int x, int y, string face) { return new Row { { "who", P(x, y) }, { "do", "post" }, { "face", face } }; }

        internal static Row Watches(int x, int y, int targetX, int targetY, string away) { return new Row { { "who", P(x, y) }, { "do", "watch" }, { "target", P(targetX, targetY) }, { "away", away } }; }

        internal static Row Checks(int x, int y, int[][] people, params int[][] loop) { return new Row { { "who", P(x, y) }, { "do", "check" }, { "loop", loop }, { "checks", people } }; }

        private static string[] Can(string letters)
        {
            return System.Array.ConvertAll(letters.ToCharArray(), c => c == 'p' ? "patrol" : c == 'l' ? "look" : c == 'w' ? "wander" : c == 'e' ? "erratic" : c.ToString());
        }

        internal static string[] Flipped(string[] map) { var rows = (string[])map.Clone(); System.Array.Reverse(rows); return rows; }

        internal static Row With(Row d, string field, object value) { d[field] = value; return d; }


        internal static Row Group(string name, string slug, Row[] layouts) { return new Row { { "layouts", layouts }, { "name", name }, { "slug", slug } }; }

        internal static Layout Room(int holes, params string[] map) { return new Layout { { "holes", holes }, { "map", map } }; }

        internal static int[] At(int x, int y) { return new[] { x, y }; }

        internal static int[] Walk(int x, int y, int toX, int toY) { return new[] { x, y, toX, toY }; }




        internal static Dictionary<string, int> Weights(params object[] pairs)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i < pairs.Length; i += 2) d.Add((string)pairs[i], (int)pairs[i + 1]);
            return d;
        }

        internal static Row Goods(string name, params string[] items) { return new Row { { "name", name }, { "items", items } }; }

        internal static string[] Config(params string[] names) { return System.Array.ConvertAll(names, n => "config:" + n); }
    }
}
