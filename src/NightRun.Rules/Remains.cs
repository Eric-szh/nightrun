using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class PredecessorRemains
    {

        public const string WornLiningId = "nightrun.remains_lining";


        public static List<BoxItem> Contents(RulesConfig c)
        {
            return new List<BoxItem>
            {
                new BoxItem { Id = "kitchen_knife" },
                new BoxItem { Id = "pipe_weapon" },
                new BoxItem { Id = WornLiningId },
                new BoxItem { Id = "bandage_item", Units = c.RemainsBandages },
                new BoxItem { Id = SiteLoot.WaterBottle },
                new BoxItem { Id = "satchel" }
            };
        }






        public static bool PickCell(RoomLayout layout, RulesConfig c, Pos? avoid, out Pos cell)
        {
            cell = default(Pos);
            if (layout == null || layout.Map == null || layout.Map.Length == 0 || layout.Corridor || layout.Dummies) return false;
            string[] map = layout.Map;
            int h = map.Length, w = map[0].Length;
            var g = new Grid(w, h, c.Diagonal);
            Pos entry = new Pos(-1, -1);
            var doors = new HashSet<Pos>();
            var locked = new HashSet<Pos>();
            var boxes = new List<Pos>();
            var near = new HashSet<Pos>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = map[y][x];
                    Pos p = new Pos(x, y);
                    switch (ch)
                    {
                        case '#': case 'X': case RoomRuleIds.ShelfChar: g.Set(p, Terrain.FullCover); break;
                        case ' ': g.Set(p, Terrain.Void); break;
                        case 'h': g.Set(p, Terrain.HalfCover); break;
                        case 'C': case 'M': g.Set(p, Terrain.HalfCover); boxes.Add(p); break;
                        case 'P': entry = p; break;
                        case 'D': doors.Add(p); break;
                        case 'L': locked.Add(p); break;
                    }
                    if (ch == 'P' || ch == 'E' || ch == 'D' || ch == 'L' || ch == 'o')
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++) near.Add(new Pos(x + dx, y + dy));
                }
            if (entry.X < 0) return false;
            var patrol = new HashSet<Pos>();
            if (layout.Patrols != null)
                foreach (int[] r in layout.Patrols)
                {
                    Pos a = new Pos(r[0], r[1]), b = new Pos(r[2], r[3]);
                    patrol.Add(a); patrol.Add(b);
                    if (a.X == b.X) for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++) patrol.Add(new Pos(a.X, y));
                    else if (a.Y == b.Y) for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++) patrol.Add(new Pos(x, a.Y));
                }
            int[] fromEntry = g.Flood(entry, q => locked.Contains(q), 9999, null);
            int best = int.MaxValue;
            for (int i = 0; i < g.Count; i++)
            {
                Pos p = g.At(i);
                if (map[p.Y][p.X] != '.' || fromEntry[i] < c.RemainsMinFromEntry) continue;
                if (near.Contains(p) || patrol.Contains(p) || (avoid.HasValue && avoid.Value == p)) continue;
                int score = Math.Abs(fromEntry[i] - c.RemainsFromEntry) * 2 + (Alarms.WallBeside(g, p) ? 0 : 1);
                if (score >= best) continue;
                string why;
                if (!Alarms.KeepsPaths(g, p, q => doors.Contains(q) || locked.Contains(q), boxes, c.AlarmMaxDetour, out why)) continue;
                best = score;
                cell = p;
            }
            return best != int.MaxValue;
        }
    }
}
