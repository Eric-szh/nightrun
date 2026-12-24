using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class RoomWalk
    {
        public static List<string> Unreachable(string[] map, RulesConfig c) { return Unreachable(new Battle(new RoomSetup { Map = map, Loadout = new Loadout() }, c, 1)); }

        public static List<string> Unreachable(Battle b)
        {
            Grid g = b.Grid;
            int[] dist = g.Flood(b.Entry, null, 9999, null);
            var bad = new List<string>();
            for (int i = 0; i < g.Count; i++)
            {
                Pos p = g.At(i);
                if (!g.Walkable(p) || dist[i] >= 0) continue;

                foreach (Pos s in g.Steps) if (g.Walkable(p + s)) { bad.Add("地面 " + p); break; }
            }
            foreach (Container box in b.Containers)
            {
                if (box.Absent) continue;
                bool reach = false;
                for (int i = 0; i < g.Count && !reach; i++) reach = dist[i] >= 0 && g.Adjacent(g.At(i), box.Pos);
                if (!reach) bad.Add("箱子 " + box.Pos);
            }
            return bad;
        }
    }
}
