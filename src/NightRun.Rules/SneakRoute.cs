using System.Collections.Generic;

namespace NightRun.Rules
{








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
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                int need = (dist[i] + m - 1) / m;
                List<Pos> path = g.WayBack(parent, p.Pos, g.At(i));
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
            int from = b.AlertLevel, clock = b.AlertClockRise, sus = b.Cfg.AlertSuspectAt;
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
