using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class ChaseCorridor
    {
        public const string Slug = "upper-chase";

        private static readonly string[] Map =
        {
            "...............",
            "..h....h....h..",
            "...............",
            "P.............E",
            "...............",
            "..h....h....h..",
            "...............",
        };

        public static CorridorRoom Build(string siteId = null)
        {
            var layout = new RoomLayout(0, Map) { Corridor = true };
            var def = new CorridorDef { Slug = Slug, Name = "半路的过道", Map = Map };
            return new CorridorRoom { SiteId = siteId ?? UpperRules.Site, Index = 0, Def = def, Kind = AmbushKind.Fight, People = 0, FromRight = false, Layout = layout, Ambush = false };
        }


        public static List<string> Problems()
        {
            var bad = new List<string>();
            if (Map.Length != 7) bad.Add("高不是 7");
            foreach (string r in Map) if (r.Length != 15) bad.Add("有一行长 " + r.Length + " 不是 15");
            if (bad.Count > 0) return bad;
            var seen = new bool[15, 7];
            var q = new Queue<int[]>();
            q.Enqueue(new[] { 0, 3 });
            seen[0, 3] = true;
            int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            while (q.Count > 0)
            {
                int[] c = q.Dequeue();
                foreach (int[] v in dirs)
                {
                    int x = c[0] + v[0], y = c[1] + v[1];
                    if (x < 0 || y < 0 || x >= 15 || y >= 7 || seen[x, y]) continue;
                    char ch = Map[y][x];
                    if (ch == '#' || ch == 'h' || ch == ' ') continue;
                    seen[x, y] = true;
                    q.Enqueue(new[] { x, y });
                }
            }
            if (!seen[14, 3]) bad.Add("P 走不到 E");
            return bad;
        }
    }
}
