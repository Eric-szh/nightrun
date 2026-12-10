using System.Collections.Generic;
using static NightRun.Rules.Placements;

namespace NightRun.Rules
{














    public static class ThievesDen
    {
        internal static readonly RoomLayout[] Clear =
        {

            new RoomLayout(0, new[] { new[] { 9, 1, 9, 4 } },
                ".....#......C",
                "..h..#...t...",
                ".....#.......",
                "P............",
                "...h...#.....",
                ".......#..k..",
                ".......#.....")
                .With(Who(9, 1, P | L | W | E, At(12, 3, Dir.Left, P | L | W | E, 8, 3), At(8, 2, Dir.Down, L | W | E)),
                      Who(10, 5, L | W | E, At(8, 5, Dir.Left, L | W | E), At(6, 6, Dir.Left, L | W | E)))
                .Budget(S(3, 1, L | W, true), S(4, 4, L | W, true)),

            new RoomLayout(0, new[] { new[] { 10, 1, 10, 0 } },
                "....h.......",
                "P.........t.",
                ".......#....",
                "..C....#....",
                "....h..#..k.",
                "............")
                .With(Who(10, 1, P | L | W | E, At(8, 0, Dir.Left, P | L | W | E, 11, 0), At(6, 5, Dir.Left, L | W | E)),
                      Who(10, 4, L | W | E, At(11, 5, Dir.Left, L | W | E), At(8, 5, Dir.Left, L | W | E)))
                .Budget(S(5, 0, L | W, true), S(5, 4, L | W, true)),

            new RoomLayout(0, new[] { new[] { 11, 2, 13, 2 } },
                ".............C",
                "...h....#.....",
                "........#..t..",
                "P.............",
                "........#.....",
                "...h....#..k..",
                "..............")
                .With(Who(11, 2, P | L | W | E, At(10, 1, Dir.Left, P | L | W | E, 13, 1), At(12, 6, Dir.Left, L | W | E)),
                      Who(11, 5, L | W | E, At(10, 6, Dir.Left, L | W | E), At(9, 3, Dir.Left, L | W | E)))
                .Budget(S(4, 1, L | W, true), S(4, 5, L | W, true)),

            new RoomLayout(0, new[] { new[] { 17, 1, 17, 4 }, new[] { 19, 7, 15, 7 } },
                "......................",
                "..h......#.......t....",
                ".........#............",
                "P........#.....h......",
                "......................",
                "..............#.......",
                "...h....k.....#.......",
                "..............#....t..",
                "..C...................",
                ".................C....")
                .With(Who(17, 1, P | L | W | E, At(12, 1, Dir.Left, P | L | W | E, 12, 4), At(20, 2, Dir.Left, L | W | E)),
                      Who(19, 7, P | L | W | E, At(20, 5, Dir.Left, P | L | W | E, 20, 8), At(11, 8, Dir.Left, P | L | W | E, 11, 5)),
                      Who(8, 6, L | W | E, At(6, 9, Dir.Up, L | W | E), At(13, 9, Dir.Left, L | W | E)))
                .Budget(S(16, 3, L | W, true)),
        };







        internal static readonly RoomLayout[] Entry =
        {
            Armed(Clear[0], 11, 6),
            Armed(Clear[1], 11, 2),
            Armed(Clear[2], 12, 4),
            Armed(Clear[3], 18, 6),
        };


        private static RoomLayout Armed(RoomLayout l, int x, int y)
        {
            string[] map = (string[])l.Map.Clone();
            char[] row = map[y].ToCharArray();
            if (row[x] != '.' || (row[x - 1] != '.' && row[x - 1] != 'h'))
                throw new System.ArgumentException("ThievesDen.Armed：(" + x + "," + y + ") 放不下拿枪的人");
            row[x] = 'g';
            row[x - 1] = 'h';
            map[y] = new string(row);

            var people = new List<PersonSlots>();
            if (l.People != null) people.AddRange(l.People);
            people.Add(Who(x, y, L));
            RoomLayout made = new RoomLayout(l.Reinforcements, l.Patrols, map) { Private = l.Private }.With(people.ToArray());

            if (l.Slots != null) made.Budget(l.Slots);
            return made;
        }


        private static BudgetSlot S(int x, int y, TraitMask can, bool gun = false, int toX = -1, int toY = -1)
        {
            return RoomBudget.Spot(x, y, Dir.Left, can, gun, toX, toY);
        }

        internal static readonly RoomLayout[] Fetch =
        {


            new RoomLayout(0, new[] { new[] { 5, 6, 1, 6 } },
                ".......#....M",
                "..h....#.....",
                ".......#..hg.",
                "P............",
                ".......####..",
                "..C..........",
                ".....t.......")
                .With(Who(11, 2, L),
                      Who(5, 6, P | L | W | E, At(9, 5, Dir.Left, P | L | W | E, 12, 5), At(5, 1, Dir.Down, L | W | E)))
                .Budget(S(3, 5, L | W, true), S(9, 0, L | W), S(12, 4, L | W), S(8, 6, P | L | W, false, 12, 6)),

            new RoomLayout(0,
                "..h.....#...",
                "P.......#...",
                "........#.hg",
                "...C........",
                "....###.....",
                ".k.........M")
                .With(Who(11, 2, L),
                      Who(1, 5, L | W | E, At(6, 5, Dir.Left, P | L | W | E, 9, 5), At(9, 3, Dir.Left, L | W | E)))
                .Budget(S(4, 3, L | W, true), S(3, 0, L | W, true), S(10, 0, L | W), S(11, 4, P | L | W, false, 7, 4)),


            new RoomLayout(0, new[] { new[] { 8, 1, 4, 1 } },
                "...............",
                "..h.....t....M.",
                "P..............",
                "...##########..",
                "...C...........",
                "...........hg..",
                "..h............")
                .With(Who(8, 1, P | L | W | E, At(12, 0, Dir.Left, P | L | W | E, 8, 0), At(6, 5, Dir.Left, L | W | E)),
                      Who(12, 5, L))
                .Budget(S(3, 6, L | W, true), S(4, 4, L | W, true), S(14, 2, L | W), S(9, 6, P | L | W, false, 14, 6)),
        };

        internal static readonly RoomLayout[] Core =
        {









            new RoomLayout(0, new[] { new[] { 11, 6, 6, 6 } },
                "################",
                "#.....D......M.#",
                "#.....#.k..hG..#",
                "P.....#...####.#",
                "#####.#........#",
                "#.C.#........h.#",
                "#...L......t...#",
                "################")
                .With(Who(8, 2, L | W, At(7, 3, Dir.Up, L | W), At(9, 1, Dir.Left, L | W)),
                      Who(12, 2, L),

                      Who(11, 6, P | W, At(7, 5, Dir.Right, P | W, 12, 5), At(9, 6, Dir.Left, W)))
                .Budget(S(14, 5, L, true)),









            new RoomLayout(0, new[] { new[] { 9, 6, 13, 6 }, new[] { 13, 2, 9, 2 } },
                "################",
                "#.......#.hG..M#",
                "#..h....#....t.#",
                "P..........h...#",
                "####....#####..#",
                "#.C.#..........#",
                "#...L....t.....#",
                "################")
                .With(Who(11, 1, L),

                      Who(13, 2, P | L | W, At(12, 2, Dir.Left, L | W), At(10, 2, Dir.Left, L)),
                      Who(9, 6, P | W, At(7, 5, Dir.Left, P | W, 12, 5), At(14, 6, Dir.Left, W)))
                .Budget(S(12, 3, L, true)),





            new RoomLayout(0, new[] { new[] { 9, 5, 13, 5 } },
                "################",
                "#.....D.......M#",
                "#.h...#.....hG.#",
                "P.....########.#",
                "###L#..........#",
                "#.C.#....t.....#",
                "#...#.....k....#",
                "################")
                .With(Who(13, 2, L),
                      Who(9, 5, P | L | W, At(7, 4, Dir.Left, P | L | W, 13, 4), At(12, 6, Dir.Left, L | W)),
                      Who(10, 6, L | W, At(7, 6, Dir.Left, L | W), At(13, 6, Dir.Left, L | W)))
                .Budget(S(9, 1, L | W), S(10, 2, L | W)),
        };









        internal static readonly RoomLayout[] Boss =
        {

            new RoomLayout(0, BossMap).Budget(RoomBudget.Spots(0, false, 4, 2, 4, 4, 4, 6, 3, 3, 5, 5, 3, 7)),
            new RoomLayout(0, Flipped(BossMap)).Budget(RoomBudget.Spots(8, false, 4, 2, 4, 4, 4, 6, 3, 3, 5, 5, 3, 7)),
        };

        private static string[] BossMap
        {
            get
            {
                return new[]
                {
                    "................",
                    "...h...........X",
                    "....K.......c...",
                    "P.....C..c......",
                    "....T...c...h...",
                    "..h...c.........",
                    "....K...h....h..",
                    "................",
                };
            }
        }


        private static string[] Flipped(string[] map)
        {
            var rows = (string[])map.Clone();
            System.Array.Reverse(rows);
            return rows;
        }
    }









    public static class SneakRoute
    {

        public sealed class Turn
        {
            public readonly List<Pos> Stops = new List<Pos>();
            public readonly List<Pos> Cells = new List<Pos>();
            public Pos Dest;
            public int Search = -1;
        }


        public static bool Spotted(Battle b)
        {
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (u.IsAlly || u.Down) continue;
                if (u.Mood != Mood.Unaware && u.Mood != Mood.Pacified) return true;
            }
            return false;
        }


        public static int MarkedBox(Battle b)
        {
            for (int i = 0; i < b.Containers.Count; i++)
                if (b.Containers[i].Marked && !b.Containers[i].Searched) return i;
            return -1;
        }


        public static HashSet<Pos> Watched(Battle b)
        {
            var cells = new HashSet<Pos>();
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware) continue;
                foreach (Pos c in b.VisionOf(u)) cells.Add(c);
            }
            return cells;
        }


        public static List<Turn> Options(Battle b, int box)
        {
            var list = new List<Turn>();
            Unit p = b.Player;
            Grid g = b.Grid;
            int m = b.MoveCellsOf(p), cost = b.Cfg.CostOther;
            int moves = cost > 0 ? p.AP / cost : 0;
            HashSet<Pos> watched = Watched(b);
            int[] parent = new int[g.Count];
            int[] dist = g.Flood(p.Pos, q => b.IsOccupied(q) || watched.Contains(q), moves * m, parent);
            Container c = box >= 0 && box < b.Containers.Count ? b.Containers[box] : null;
            int start = g.Index(p.Pos);
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                int need = (dist[i] + m - 1) / m;
                var path = new List<Pos>();
                for (int k = i; k != start && path.Count <= g.Count; k = parent[k]) path.Add(g.At(k));
                path.Reverse();
                var t = new Turn { Dest = g.At(i) };
                t.Cells.AddRange(path);
                for (int s = m; s < path.Count; s += m) t.Stops.Add(path[s - 1]);
                if (path.Count > 0) t.Stops.Add(path[path.Count - 1]);
                list.Add(t);
                if (c != null && !c.Searched && g.Adjacent(t.Dest, c.Pos) && need + 1 <= moves)
                {
                    var ts = new Turn { Dest = t.Dest, Search = box };
                    ts.Cells.AddRange(t.Cells);
                    ts.Stops.AddRange(t.Stops);
                    list.Add(ts);
                }
            }
            return list;
        }


        public static bool Do(Battle b, Turn t, bool endTurn)
        {
            foreach (Pos s in t.Stops) if (!b.Apply(BattleAction.Move(s))) return false;
            if (t.Search >= 0 && !b.Apply(BattleAction.Search(t.Search))) return false;
            if (endTurn && !b.IsOver) b.Apply(BattleAction.EndTurn());
            return true;
        }


        public static Battle Try(Battle b, Turn t)
        {
            Battle c = b.Clone(7);
            if (!Do(c, t, false) || Spotted(c)) return null;
            c.Apply(BattleAction.EndTurn());
            return c.IsOver || Spotted(c) ? null : c;
        }


        public static int[] DistanceToBox(Battle b, int box)
        {
            Grid g = b.Grid;
            var best = new int[g.Count];
            for (int i = 0; i < best.Length; i++) best[i] = -1;
            if (box < 0 || box >= b.Containers.Count) return best;
            Pos bp = b.Containers[box].Pos;
            for (int i = 0; i < g.Count; i++)
            {
                Pos s = g.At(i);
                if (!g.Walkable(s) || b.ClosedDoorAt(s) || !g.Adjacent(s, bp)) continue;
                int[] d = g.Flood(s, b.ClosedDoorAt, 999, null);
                for (int k = 0; k < d.Length; k++)
                    if (d[k] >= 0 && (best[k] < 0 || d[k] < best[k])) best[k] = d[k];
            }
            return best;
        }


        public static int Exposure(Battle b, Pos p)
        {
            int n = 0;
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware) continue;
                if (b.Sees(u, p, true)) n++;
            }
            return n;
        }







        public static Turn Next(Battle b, int box, int[] toBox)
        {
            var picks = new List<KeyValuePair<int, KeyValuePair<Turn, Battle>>>();
            foreach (Turn t in Options(b, box))
            {
                Battle after = Try(b, t);
                if (after == null) continue;
                bool risky = AlertRisk(b, t);
                if (t.Search >= 0 && !risky) return t;
                int d = toBox[b.Grid.Index(t.Dest)];
                if (d < 0) d = 999;
                int score = d * 4 + Exposure(after, t.Dest) * ExposureCost * 4 + (t.Dest == b.Player.Pos ? 1 : 0) + (risky ? AlertRiskCost : 0);
                picks.Add(new KeyValuePair<int, KeyValuePair<Turn, Battle>>(score, new KeyValuePair<Turn, Battle>(t, after)));
            }
            if (picks.Count == 0) return null;
            picks.Sort((x, y) => x.Key.CompareTo(y.Key));
            bool anySafe = picks[0].Key < AlertRiskCost;
            for (int i = 0; i < picks.Count && i < EscapeTries; i++)
            {
                if (anySafe && picks[i].Key >= AlertRiskCost) break;
                if (Escapable(picks[i].Value.Value, box)) return picks[i].Value.Key;
            }
            return picks[0].Value.Key;
        }








        public static bool AlertRisk(Battle b, Turn t)
        {
            if (!b.AlertShown) return false;
            int worst = 0;
            if (t.Stops.Count > 0)
            {
                Battle c = b.Clone(7);
                foreach (Pos s in t.Stops)
                {
                    Battle.AlertPreview v = c.PreviewMoveAlert(s);
                    if (v.Shown && v.AnyNear) return true;
                    if (v.Shown) worst += v.Hi - v.From;
                    if (!c.Apply(BattleAction.Move(s))) break;
                }
            }
            if (worst == 0) return false;
            int from = b.AlertLevel, clock = b.AlertClock, sus = b.Cfg.AlertSuspectAt;
            if (from + worst + clock >= b.Cfg.AlertBarMax) return true;
            if (from >= sus || from + worst + clock < sus) return false;
            Battle w = b.Clone(7);
            w.AlertSoft = System.Math.Max(0, sus - 1 - w.AlertSolid);
            if (!Do(w, t, true)) return true;
            return w.IsOver || Spotted(w);
        }


        public const int AlertRiskCost = 100000;




        public static bool Escapable(Battle after, int box)
        {
            var still = new List<int>();
            for (int i = 0; i < after.Units.Count; i++)
            {
                Unit u = after.Units[i];
                if (!u.IsAlly && !u.Down && u.Patrol == null && u.Mood == Mood.Unaware && after.TraitOf(u) == Trait.Look) still.Add(i);
            }
            if (still.Count > 8) return true;
            for (int mask = 0; mask < (1 << still.Count); mask++)
            {
                Battle w = after.Clone(7);
                for (int k = 0; k < still.Count; k++)
                {
                    Unit u = w.Units[still[k]];
                    u.HasNextFacing = true;
                    u.NextFacing = (mask & (1 << k)) == 0 ? u.Facing : Clockwise(u.Facing);
                }
                bool any = false;
                foreach (Turn t in Options(w, box))
                    if (Try(w, t) != null) { any = true; break; }
                if (!any) return false;
            }
            return true;
        }


        public static Dir Clockwise(Dir d)
        {
            return d == Dir.Up ? Dir.Right : d == Dir.Right ? Dir.Down : d == Dir.Down ? Dir.Left : Dir.Up;
        }


        public const int EscapeTries = 12;


        public const int ExposureCost = 1;
    }
}
