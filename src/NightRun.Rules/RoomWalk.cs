using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class RoomWalk
    {
        public static List<string> Unreachable(string[] map, RulesConfig c) { return Unreachable(new Battle(new RoomSetup { Map = map, Loadout = new Loadout() }, c, 1)); }

        public static List<string> Unreachable(Battle b)
        {
            Grid g = b.Grid;
            HashSet<Pos> shut = StuckShutters(b);
            int[] dist = g.Flood(b.Entry, shut.Contains, 9999, null);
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
                if (!Beside(g, dist, box.Pos)) bad.Add("箱子 " + box.Pos);
            }
            return bad;
        }


        private static HashSet<Pos> StuckShutters(Battle b)
        {
            var shut = new HashSet<Pos>();
            if (b.LedgerRoom) return shut;
            foreach (Door d in b.Doors) if (d.Shutter) shut.Add(d.Pos);
            for (bool more = shut.Count > 0; more;)
            {
                more = false;
                int[] dist = b.Grid.Flood(b.Entry, shut.Contains, 9999, null);
                foreach (ShutterSwitch s in b.Switches)
                    if (Beside(b.Grid, dist, s.Pos))
                        foreach (int id in s.Doors) more |= shut.Remove(b.Doors[id].Pos);
            }
            return shut;
        }


        internal static List<string> BehindCards(Battle b, RoomLayout l)
        {
            var cards = new HashSet<Pos>();
            foreach (Door d in b.Doors) if (d.CardDept > 0) cards.Add(d.Pos);
            var bad = new List<string>();
            if (cards.Count == 0) return bad;
            Grid g = b.Grid;
            int[] dist = g.Flood(b.Entry, cards.Contains, 9999, null);
            if (b.HasExit && dist[g.Index(b.Exit)] < 0) bad.Add("出口 " + b.Exit);
            foreach (Container box in b.Containers) if (box.Marked && !Beside(g, dist, box.Pos)) bad.Add("目标箱 " + box.Pos);
            foreach (ShutterSwitch s in b.Switches) if (!Beside(g, dist, s.Pos)) bad.Add("开关 " + s.Pos);
            var stands = new HashSet<Pos>();
            foreach (Unit u in b.Units) if (!u.IsAlly) stands.Add(u.Pos);
            foreach (PersonSlots who in l.People ?? new PersonSlots[0]) foreach (PersonSpot s in who.Spots) stands.Add(s.Pos);
            foreach (ChainBatch set in l.Chains ?? new ChainBatch[0]) foreach (ChainMember m in set.Members) stands.Add(m.Pos);
            foreach (BudgetSlot s in l.Slots ?? new BudgetSlot[0]) stands.Add(s.Pos);
            foreach (Pos p in stands) if (dist[g.Index(p)] < 0) bad.Add("人 " + p);
            return bad;
        }


        private static bool Beside(Grid g, int[] dist, Pos p)
        {
            for (int i = 0; i < g.Count; i++) if (dist[i] >= 0 && g.Adjacent(g.At(i), p)) return true;
            return false;
        }
    }
}
