using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum AmbushBand { Quiet, Stir, Danger }


    public enum AmbushKind { Sneak, Fight, Question, Pass }


    public sealed class NetMove
    {

        public List<int> Path;

        public readonly List<int> Known = new List<int>();
        public int Food, Water;

        public bool IntoNew;
    }


    public sealed class AmbushScore
    {
        public int A, B;

        public double Base, Fight, Shots, Alarm, Alert;
        public double S;

        public double P;
        public int Bp;
        public AmbushBand Band;
    }


    public sealed class AmbushRoll
    {

        public int Stop = -1;

        public readonly List<int> Segs = new List<int>();
        public readonly List<AmbushScore> Scores = new List<AmbushScore>();
        public readonly List<int> Rolls = new List<int>();
    }









    public static class RouteNet
    {
        public const int EntryBase = -10, ExitBase = -20;

        public static int EntryRef(int i) { return EntryBase - i; }
        public static int ExitRef(int j) { return ExitBase - j; }
        public static bool IsEntry(int r) { return r <= EntryBase && r > ExitBase; }
        public static bool IsExit(int r) { return r <= ExitBase; }
        public static int EntryIndex(int r) { return EntryBase - r; }
        public static int ExitIndex(int r) { return ExitBase - r; }





        public static int ArtRef(Route r, int station)
        {
            if (r != null && IsExit(station))
            {
                int j = ExitIndex(station);
                if (j >= 0 && j < r.Exits.Count && r.Exits[j].FromEntry) return EntryRef(r.Exits[j].Entry);
            }
            return station;
        }


        public static int Here(Route r) { return r.Current >= 0 && !r.AtEntry ? r.Current : EntryRef(r.Entry); }


        public static int HereRoom(Route r) { return r.AtEntry ? -1 : r.Current; }

        private static bool IsDoneRoom(Route r, int v) { return v >= 0 && v < r.Nodes.Count && r.Nodes[v].Walkable; }


        private static bool Passable(Route r, int v) { return IsDoneRoom(r, v) || (IsEntry(v) && EntryIndex(v) == r.Entry); }


        public static bool KnownSeg(Route r, int a, int b)
        {
            bool ea = IsEntry(a) && EntryIndex(a) == r.Entry, eb = IsEntry(b) && EntryIndex(b) == r.Entry;
            bool ka = a >= 0 && a < r.Nodes.Count && r.Nodes[a].Familiar, kb = b >= 0 && b < r.Nodes.Count && r.Nodes[b].Familiar;

            return ka && kb || ea && kb || eb && ka;
        }


        private static bool MidOk(Route r, RouteEdge e)
        {
            return r.Usable(e) && (e.Kind != EdgeKind.Rubble || e.Cleared);
        }


        public static bool Familiar(Route r, RouteEdge e) { return MidOk(r, e) && KnownSeg(r, e.A, e.B); }





        private static bool LastOk(Route r, RouteEdge e, int w, int target)
        {
            if (r.Nodes[target].Familiar) return MidOk(r, e);
            if (!r.Usable(e) || !r.Reached(w)) return false;
            if (e.Kind == EdgeKind.Rubble && !e.Cleared) return r.RubbleGate(r.Nodes[target]) == e;
            return true;
        }

        private static int Other(RouteEdge e, int v) { return e.A == v ? e.B : e.B == v ? e.A : int.MinValue; }






        public static List<int> Path(Route r, int from, int to)
        {
            if (to < 0 || to >= r.Nodes.Count) return null;
            if (from == to) return new List<int> { from };

            var dist = new Dictionary<int, int> { { to, 0 } };
            var queue = new Queue<int>();
            queue.Enqueue(to);
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                foreach (RouteEdge e in r.Edges)
                {
                    int w = Other(e, u);
                    if (w == int.MinValue || dist.ContainsKey(w)) continue;
                    bool ok = u == to ? LastOk(r, e, w, to) : MidOk(r, e);
                    if (!ok) continue;
                    if (w == from) { dist[w] = dist[u] + 1; continue; }
                    if (!Passable(r, w)) continue;
                    dist[w] = dist[u] + 1;
                    queue.Enqueue(w);
                }
            }
            if (!dist.ContainsKey(from)) return null;

            var path = new List<int> { from };
            int cur = from;
            while (cur != to)
            {
                int best = int.MaxValue;
                foreach (RouteEdge e in r.Edges)
                {
                    int w = Other(e, cur);
                    if (w == int.MinValue || !dist.ContainsKey(w) || dist[w] != dist[cur] - 1) continue;
                    bool ok = w == to ? LastOk(r, e, cur, to) : MidOk(r, e) && Passable(r, w);
                    if (ok && w < best) best = w;
                }
                if (best == int.MaxValue) return null;
                path.Add(best);
                cur = best;
            }
            return path;
        }


        public static NetMove Move(Route r, int to, RulesConfig c)
        {
            return Move(r, Here(r), to, c);
        }

        public static NetMove Move(Route r, int from, int to, RulesConfig c)
        {
            var m = new NetMove { Path = Path(r, from, to) };
            if (m.Path == null) return m;
            m.IntoNew = !r.Nodes[to].Familiar;
            for (int i = 0; i + 1 < m.Path.Count; i++)
            {
                bool last = i + 2 == m.Path.Count;
                if (last && m.IntoNew) continue;
                if (!KnownSeg(r, m.Path[i], m.Path[i + 1])) continue;
                m.Known.Add(i);
                m.Food += c.NetTollFood;
                m.Water += c.NetTollWater;
            }
            return m;
        }





        public static void Walked(Route r, List<int> path)
        {
            if (r == null) return;
            r.CorridorFar = null;
            if (path == null || path.Count < 2) return;
            r.CameFrom = Math.Max(-1, path[path.Count - 2]);
        }


        public static void InCorridor(Route r, int a, int b)
        {
            if (r == null) return;
            r.CameFrom = Math.Max(-1, a);
            r.CorridorFar = b;
        }





        public static int ExitHere(Route r)
        {
            if (!r.Net || r.AtEntry || r.Current < 0 || !r.Nodes[r.Current].Walkable) return -1;
            foreach (RouteExit x in r.Exits)
                if (x.Room == r.Current && !x.Blocked) return x.Index;
            return -1;
        }





        public static int RoomDistance(Route r, int from, int to)
        {
            if (from < 0 || to < 0 || from >= r.Nodes.Count || to >= r.Nodes.Count) return -1;
            if (from == to) return 0;
            var dist = new Dictionary<int, int> { { from, 0 } };
            var queue = new Queue<int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                foreach (RouteEdge e in r.Edges)
                {
                    int w = Other(e, u);
                    if (w == int.MinValue || w < 0 || dist.ContainsKey(w)) continue;
                    dist[w] = dist[u] + 1;
                    if (w == to) return dist[w];
                    queue.Enqueue(w);
                }
            }
            return -1;
        }


        internal static bool TryAbsent(Route r, RouteNode n)
        {
            n.Absent = true;
            return n.Absent = AllReachable(r);
        }


        public static bool AllReachable(Route r)
        {
            var got = new HashSet<int>();
            foreach (RouteEdge e in r.Edges)
            {
                int first = Other(e, EntryRef(r.Entry));
                if (first < 0 || got.Contains(first) || !r.Usable(e)) continue;
                int[] far = RoomDist(r, first);
                for (int i = 0; i < far.Length; i++) if (far[i] >= 0) got.Add(i);
            }
            foreach (RouteNode n in r.Nodes) if (!n.Absent && !got.Contains(n.Id)) return false;
            return r.Exits.TrueForAll(x => !r.Nodes[x.Room].Absent);
        }




        public static int[] RoomDist(Route r, int target)
        {
            var dist = new int[r.Nodes.Count];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            if (target < 0 || target >= dist.Length) return dist;
            dist[target] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                foreach (RouteEdge e in r.Edges)
                {
                    int w = Other(e, u);
                    if (w == int.MinValue || w < 0 || w >= dist.Length || dist[w] >= 0 || !r.Usable(e)) continue;
                    dist[w] = dist[u] + 1;
                    queue.Enqueue(w);
                }
            }
            return dist;
        }





        public static NetMove ExitMove(Route r, int j, RulesConfig c)
        {
            var none = new NetMove();
            if (!r.Net || j < 0 || j >= r.Exits.Count) return none;
            int room = r.Exits[j].Room;
            if (room < 0 || room >= r.Nodes.Count || !r.Nodes[room].Walkable) return none;
            NetMove m = Move(r, room, c);
            if (m.Path == null) return none;
            m.Path.Add(ExitRef(j));
            m.IntoNew = false;
            return m;
        }





        public static List<int> Options(Route r, RulesConfig c)
        {
            var list = new List<int>();
            if (!r.Net) return list;
            int here = Here(r);
            for (int i = 0; i < r.Nodes.Count; i++) if (Path(r, here, i) != null) list.Add(i);
            for (int j = 0; j < r.Exits.Count; j++) if (ExitMove(r, j, c).Path != null) list.Add(ExitRef(j));
            list.Sort();
            return list;
        }






        public static void NoteRoom(RouteNode n, Battle b)
        {
            if (n == null || b == null) return;
            if (b.Stats.EnemyAttacks > 0 || b.HitAware) n.Fought = true;
            n.LoudShots += b.LoudShots;
            if (b.AlarmRungHere) n.AlarmHere = true;
            n.LeaveAlert = CleanedOut(b) ? 0 : b.AlertLevel;
        }


        public static bool CleanedOut(Battle b)
        {
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (!u.IsAlly && !u.Down && !u.Pest) return false;
            }
            return true;
        }






        public static AmbushScore Score(Route r, int a, int b, RulesConfig c)
        {
            var s = new AmbushScore { A = a, B = b, Base = c.AmbushBase / 100.0 };
            foreach (RouteNode n in r.Nodes)
            {
                double k = Nearness(r, n.Id, a, b, c) / 100.0;
                s.Fight += k * (n.Fought ? c.AmbushFought / 100.0 : 0);
                s.Shots += k * n.LoudShots * c.AmbushShot / 100.0;
                s.Alarm += k * (n.AlarmHere ? c.AmbushAlarm / 100.0 : 0);
                s.Alert += k * n.LeaveAlert * c.AmbushAlert / 100.0;
            }
            s.S = s.Base + s.Fight + s.Shots + s.Alarm + s.Alert;
            double p = 1.0 / (1.0 + Math.Exp(-s.S));
            p = Math.Max(c.AmbushMinPct / 100.0, Math.Min(c.AmbushMaxPct / 100.0, p));
            if (r.NoAmbush) p = 0;
            s.P = p;
            s.Bp = (int)Math.Round(p * 10000, MidpointRounding.AwayFromZero);
            s.Band = BandOf(s.Bp, c);
            return s;
        }





        private static int Nearness(Route r, int id, int a, int b, RulesConfig c)
        {
            if (id == a || id == b) return c.AmbushNearPct;
            foreach (RouteEdge e in r.Edges)
            {
                int other = e.A == id ? e.B : e.B == id ? e.A : int.MinValue;
                if (other >= 0 && (other == a || other == b)) return c.AmbushFarPct;
            }
            return c.AmbushBeyondPct;
        }


        public static AmbushBand BandOf(int bp, RulesConfig c)
        {
            if (bp < c.AmbushStirPct * 100) return AmbushBand.Quiet;
            if (bp < c.AmbushDangerPct * 100) return AmbushBand.Stir;
            return AmbushBand.Danger;
        }





        public static AmbushRoll Roll(Route r, NetMove move, Rng rng, RulesConfig c)
        {
            var res = new AmbushRoll();
            if (move == null || move.Path == null) return res;
            SiteDef site = Sites.ById(r.SiteId);
            if (site != null && site.Ambush.Rooms.Length == 0) return res;
            if (r.NoAmbush) return res;
            foreach (int i in move.Known)
            {
                AmbushScore s = Score(r, move.Path[i], move.Path[i + 1], c);
                int x = rng.Next(10000);
                res.Segs.Add(i);
                res.Scores.Add(s);
                res.Rolls.Add(x);
                if (x < s.Bp) { res.Stop = i; break; }
            }
            return res;
        }





        public static AmbushKind PickKind(string siteId, AmbushScore s, Rng rng, RulesConfig c, out double[] probs, string zone = null)
        {
            probs = new double[4];
            var allowed = new bool[4];
            int kinds = 0, only = 0;
            for (int i = 0; i < 4; i++) if (allowed[i] = Corridors.Has(siteId, (AmbushKind)i, zone)) { kinds++; only = i; }
            if (kinds == 1) { probs[only] = 1; return (AmbushKind)only; }
            double k = c.AmbushKindConst / 100.0;
            double[] score = { s.Alert, s.Fight + s.Shots + s.Alarm, k, k };
            double sum = 0;
            for (int i = 0; i < 4; i++) if (allowed[i]) { probs[i] = Math.Exp(score[i]); sum += probs[i]; }
            for (int i = 0; i < 4; i++) probs[i] /= sum;
            int x = rng.Next(10000), acc = 0, lastAllowed = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!allowed[i]) continue;
                lastAllowed = i;
                acc += (int)Math.Round(probs[i] * 10000);
                if (x < acc) return (AmbushKind)i;
            }
            return (AmbushKind)lastAllowed;
        }




        public const ulong AmbushSalt = 0xA3B05E1C0DE5UL;





        public static Rng AmbushRng(Route r)
        {
            if (r.AmbushRngCache == null) r.AmbushRngCache = new Rng(r.Seed ^ AmbushSalt);
            return r.AmbushRngCache;
        }




        public static AmbushRoll ForceFirst(Route r, NetMove move, RulesConfig c)
        {
            var res = new AmbushRoll();
            if (move == null || move.Path == null || move.Known.Count == 0) return res;
            int i = move.Known[0];
            res.Segs.Add(i);
            res.Scores.Add(Score(r, move.Path[i], move.Path[i + 1], c));
            res.Rolls.Add(0);
            res.Stop = i;
            return res;
        }





        public static NetMove Until(NetMove move, int stop, RulesConfig c)
        {
            var m = new NetMove();
            if (move == null || move.Path == null || stop < 0 || stop + 1 >= move.Path.Count) return m;
            m.Path = move.Path.GetRange(0, stop + 2);
            foreach (int i in move.Known)
            {
                if (i >= stop) break;
                m.Known.Add(i);
                m.Food += c.NetTollFood;
                m.Water += c.NetTollWater;
            }
            return m;
        }





        public static void Land(Route r, int station)
        {
            if (station >= 0 && station < r.Nodes.Count) r.Enter(r.Nodes[station]);
            else if (IsEntry(station)) r.AtEntry = true;
        }






        public static bool NoteCorridor(Route r, int a, int b, Battle bt, bool passed)
        {
            if (r == null || bt == null) return false;
            if (passed || !bt.Units.Exists(u => !u.IsAlly && !u.Down))
            {
                foreach (RouteNode n in r.Nodes) { n.Fought = false; n.LoudShots = 0; n.AlarmHere = false; n.LeaveAlert = 0; }
                return true;
            }
            foreach (int v in new[] { a, b })
            {
                if (v < 0 || v >= r.Nodes.Count) continue;
                RouteNode n = r.Nodes[v];
                if (bt.Stats.EnemyAttacks > 0 || bt.HitAware) n.Fought = true;
                n.LoudShots += bt.LoudShots;
                n.LeaveAlert = Math.Max(n.LeaveAlert, CleanedOut(bt) ? 0 : bt.AlertLevel);
            }
            return false;
        }
    }
}
