using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public static class UpperSecurity
    {
        public const string BoxKind = "nightrun.box.security";
        public const int MinStops = 3, MaxStops = 4;
        private const ulong PickSalt = 0x5345435552495459UL;


        public static List<int> Candidates(Route r)
        {
            var list = new List<int>();
            int g = r.CaptainGate;
            if (g < 0) return list;
            int from = r.Exits[g].Room;
            foreach (RouteNode n in r.Nodes)
            {
                if (!IsOutside(n.Theme)) continue;
                int d = RouteNet.RoomDistance(r, from, n.Id);
                if (d >= MinStops && d <= MaxStops) list.Add(n.Id);
            }
            return list;
        }

        private static bool IsOutside(string theme)
        {
            return theme == UpperStorage.ThemeMedOut || theme == UpperStorage.ThemeSecOut || theme == UpperStorage.ThemeEngOut || theme == UpperStorage.ThemeSerOut;
        }


        public static void Place(Route r)
        {
            r.SecurityRoom = -1;
            if (!r.GateRun) return;
            List<int> c = Candidates(r);
            if (c.Count == 0) throw new InvalidOperationException("上层区这张图挑不出安保室（队长守 " + r.CaptainGate + "）");
            r.SecurityRoom = c[(int)(Placements.Mix(r.Seed, PickSalt) % (ulong)c.Count)];
            RouteNode n = r.Nodes[r.SecurityRoom];
            n.Layout = WithCabinet(n.Layout);
        }


        public static Pos CabinetCell(RoomLayout l)
        {
            string[] m = l.Map;
            int h = m.Length, w = m[0].Length;
            foreach (int y in new[] { 1, h - 2 })
                for (int k = 0; k < w; k++)
                {

                    int x = w / 2 + (k % 2 == 0 ? k / 2 : -(k / 2 + 1));
                    if (x < 3 || x > w - 4 || m[y][x] != '.') continue;
                    if (m[y][x - 1] != '.' || m[y][x + 1] != '.') continue;
                    if (OnPatrol(l, x, y) || Cuts(m, new Pos(x, y))) continue;
                    return new Pos(x, y);
                }
            throw new InvalidOperationException("这张布局放不下安保柜：" + string.Join(" / ", m));
        }


        private static bool Cuts(string[] m, Pos at)
        {
            var g = new Grid(m[0].Length, m.Length, false);
            var boxes = new List<Pos>();
            for (int y = 0; y < m.Length; y++)
                for (int x = 0; x < m[y].Length; x++)
                {
                    char ch = m[y][x];
                    var p = new Pos(x, y);
                    if (ch == '#' || ch == RoomRuleIds.ShelfChar) g.Set(p, Terrain.FullCover);
                    else if (ch == ' ') g.Set(p, Terrain.Void);
                    else if (ch == 'h') g.Set(p, Terrain.HalfCover);
                    else if (ch == 'C') { g.Set(p, Terrain.HalfCover); boxes.Add(p); }
                }
            string why;
            return !Alarms.KeepsPaths(g, at, q => false, boxes, g.Count, out why);
        }

        private static bool OnPatrol(RoomLayout l, int x, int y)
        {
            if (l.Patrols == null) return false;
            foreach (int[] p in l.Patrols)
                if (x >= Math.Min(p[0], p[2]) && x <= Math.Max(p[0], p[2]) && y >= Math.Min(p[1], p[3]) && y <= Math.Max(p[1], p[3])) return true;
            return false;
        }


        public static RoomLayout WithCabinet(RoomLayout l)
        {
            Pos at = CabinetCell(l);
            var map = (string[])l.Map.Clone();
            char[] row = map[at.Y].ToCharArray();
            row[at.X] = 'C';
            map[at.Y] = new string(row);
            var kinds = new List<string>(l.BoxKinds ?? new string[0]);
            kinds.Insert(IndexAt(map, at), BoxKind);
            var o = l.Patrols != null ? new RoomLayout(l.Reinforcements, l.Patrols, map) : new RoomLayout(l.Reinforcements, map);
            o.Private = l.Private;
            o.BoxKinds = kinds.ToArray();
            o.Origin = l;
            return o;
        }

        private static int IndexAt(string[] map, Pos at)
        {
            int i = 0;
            for (int y = 0; y < map.Length; y++)
                for (int x = 0; x < map[y].Length; x++)
                {
                    if (x == at.X && y == at.Y) return i;
                    if (map[y][x] == 'C' || map[y][x] == 'M') i++;
                }
            return i;
        }


        public static int BoxIndex(Route r)
        {
            if (r == null || r.SecurityRoom < 0 || r.SecurityRoom >= r.Nodes.Count) return -1;
            RoomLayout l = r.Nodes[r.SecurityRoom].Layout;
            return l != null && l.BoxKinds != null ? Array.IndexOf(l.BoxKinds, BoxKind) : -1;
        }




        public static void ResetCabinet(Route r)
        {
            int i = BoxIndex(r);
            if (i < 0) return;
            List<List<BoxItem>> boxes = r.Nodes[r.SecurityRoom].Boxes;
            if (boxes == null || i >= boxes.Count) return;
            boxes[i].Clear();
            if (r.SecurityDropped) boxes[i].Add(new BoxItem { Id = KeyCards.PassId, Tier = 0 });
        }


        public static void Arm(Route r)
        {
            if (r.SecurityDropped) return;
            r.SecurityDropped = true;
            int i = BoxIndex(r);
            if (i < 0) return;
            RouteNode n = r.Nodes[r.SecurityRoom];
            if (n.Memory != null) n.Memory.EmptiedContainers.Remove(i);
            if (n.Boxes != null && i < n.Boxes.Count) n.Boxes[i].Add(new BoxItem { Id = KeyCards.PassId, Tier = 0 });
        }


        public static int CardState(Route r)
        {
            if (r == null || !r.SecurityDropped) return 0;
            int i = BoxIndex(r);
            if (i < 0) return 0;
            List<List<BoxItem>> boxes = r.Nodes[r.SecurityRoom].Boxes;
            if (boxes == null || i >= boxes.Count) return 1;
            foreach (BoxItem b in boxes[i]) if (b.Id == KeyCards.PassId) return 1;
            return 2;
        }




        public static string MissTheme(int gate)
        {
            return gate == 1 ? UpperStorage.ThemeSec : gate == 2 ? UpperStorage.ThemeEng : UpperStorage.ThemeMed;
        }




        public static BoxItem PrizeItem(int gate, string prizeId, int pct, int roll, Rng rng)
        {
            if (!string.IsNullOrEmpty(prizeId) && roll < pct) return new BoxItem { Id = prizeId, Tier = (int)LootTier.Jackpot };
            UpperStorage.Register();
            SiteLootTable t = RoomThemes.Get(MissTheme(gate)).Table;
            int total = 0;
            foreach (KeyValuePair<string, int> e in t.Tier(LootTier.Hot)) total += e.Value;
            if (total <= 0) throw new InvalidOperationException("头奖箱没中时要放的抢手货表是空的：" + MissTheme(gate));
            int x = rng.Next(total);
            foreach (KeyValuePair<string, int> e in t.Tier(LootTier.Hot))
            {
                if (x < e.Value) return new BoxItem { Id = e.Key, Tier = (int)LootTier.Hot };
                x -= e.Value;
            }
            throw new InvalidOperationException("抽不到抢手货");
        }
    }
}
