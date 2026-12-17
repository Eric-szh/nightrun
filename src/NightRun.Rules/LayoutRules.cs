using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class LayoutRules
    {
        private static HashSet<Pos> LockedDoors(Battle b)
        {
            var locked = new HashSet<Pos>();
            foreach (Door d in b.Doors) if (d.Locked) locked.Add(d.Pos);
            return locked;
        }





        public static bool FlankPath(Battle b, Unit gun, out string why)
        {
            Grid g = b.Grid;
            HashSet<Pos> locked = LockedDoors(b);
            Func<Pos, bool> blocksSight = p => locked.Contains(p);

            Func<Pos, Pos> origin = p => b.Cfg.PeekShots ? g.ShotOrigin(gun.Pos, p, blocksSight, null) : gun.Pos;

            Func<Pos, bool> safe = p => { Pos bl; return g.Trace(origin(p), p, blocksSight, out bl) == Sight.Blocked || b.CoverAgainst(gun.Pos, p); };
            int[] dist = g.Flood(b.Entry, p => locked.Contains(p) || p == gun.Pos || !safe(p), 999, null);
            int best = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
                if (dist[i] >= 0) best = Math.Min(best, g.RangeCells(g.At(i), gun.Pos));
            why = "藏着走最近只到离他 " + best + " 格";
            return best <= 5;
        }





        public static void Crowd(string[] map, out int things, out int cells)
        {
            int w = map[0].Length, h = map.Length;
            things = 0; cells = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = map[y][x];
                    if (ch == ' ' || ch == '#' || ch == RoomRuleIds.ShelfChar || ch == Cartel.SwitchChar) continue;
                    cells++;
                    if (ch != '.' && ch != 'P' && ch != 'E' && ch != 'D' && ch != 'L' && ch != Cartel.ShutterChar) things++;
                }
        }


        public static bool PeopleStandWell(Battle b, out string why)
        {
            why = "";
            var seen = new HashSet<Pos>();
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly) continue;
                bool door = false;
                foreach (Door d in b.Doors) if (d.Pos == u.Pos) door = true;
                if (!b.Grid.Walkable(u.Pos) || u.Pos == b.Entry || (b.HasExit && u.Pos == b.Exit) || door) { why = u.Pos + " 不是空地"; return false; }
                if (!seen.Add(u.Pos)) { why = u.Pos + " 两个人"; return false; }
                if (Math.Abs(u.Pos.X - b.Entry.X) <= 1 && Math.Abs(u.Pos.Y - b.Entry.Y) <= 1) { why = u.Pos + " 挨着入口"; return false; }
            }
            if (b.PlacementFallbacks > 0) { why = b.PlacementFallbacks + " 人没挪过去"; return false; }
            return true;
        }


        public static bool Reachable(Battle b, Pos box)
        {
            HashSet<Pos> locked = LockedDoors(b);
            int[] dist = b.Grid.Flood(b.Entry, p => locked.Contains(p), 999, null);
            foreach (Pos s in b.Grid.Steps)
            {
                Pos n = box + s;
                if (b.Grid.InBounds(n) && dist[b.Grid.Index(n)] >= 0) return true;
            }
            return false;
        }


        public static bool GunnerCovered(Battle b, Unit g)
        {
            Pos left = new Pos(g.Pos.X - 1, g.Pos.Y);
            return b.Grid.InBounds(left) && b.Grid.Get(left) == Terrain.HalfCover && g.Facing == Dir.Left;
        }






        public static bool SneakPath(Battle start, int maxRounds, int maxStates, out List<SneakRoute.Turn> route, out int states)
        {
            route = null;
            states = 0;
            if (SneakRoute.Spotted(start)) return false;
            int box = SneakRoute.MarkedBox(start);
            if (box < 0) return false;
            var seen = new HashSet<string> { StateKey(start) };
            var frontier = new List<KeyValuePair<Battle, List<SneakRoute.Turn>>> { new KeyValuePair<Battle, List<SneakRoute.Turn>>(start, new List<SneakRoute.Turn>()) };
            for (int round = 0; round < maxRounds && frontier.Count > 0; round++)
            {
                var next = new List<KeyValuePair<Battle, List<SneakRoute.Turn>>>();
                foreach (var kv in frontier)
                    foreach (SneakRoute.Turn t in SneakRoute.Options(kv.Key, box))
                    {
                        Battle after = SneakRoute.Try(kv.Key, t);
                        if (after == null) continue;
                        var r = new List<SneakRoute.Turn>(kv.Value) { t };
                        if (t.Search >= 0) { route = r; return true; }
                        if (!seen.Add(StateKey(after))) continue;
                        states++;
                        if (maxStates > 0 && states > maxStates) return false;
                        next.Add(new KeyValuePair<Battle, List<SneakRoute.Turn>>(after, r));
                    }
                frontier = next;
            }
            return false;
        }

        private static string StateKey(Battle b)
        {
            var sb = new System.Text.StringBuilder();
            foreach (Unit u in b.Units) sb.Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append(',').Append((int)u.Facing).Append(',').Append(u.PatrolIndex).Append(';');
            return sb.ToString();
        }
    }
}
