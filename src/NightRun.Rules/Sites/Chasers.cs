using System;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{

    public sealed class ChaserMan
    {
        public char Ch;
        public int Hp = -1;
        public ulong Seed;

        public int Squad = -1, Slot = -1;

        public int Zone;

        public GearLeft Left;

        public bool Behind;

        public ChaserMan Copy() { return new ChaserMan { Ch = Ch, Hp = Hp, Seed = Seed, Squad = Squad, Slot = Slot, Zone = Zone, Left = Left == null ? null : Left.Copy(), Behind = Behind }; }
    }






    public sealed class ChaserSquad
    {
        public int Id;
        public bool Fast;
        public int At;
        public bool Skip;
        public int Delay;
        public bool Fight;

        public int From = -1;
        public List<ChaserMan> Men = new List<ChaserMan>();

        public ChaserSquad Clone()
        {
            var s = new ChaserSquad { Id = Id, Fast = Fast, At = At, Skip = Skip, Delay = Delay, Fight = Fight, From = From };
            s.Men.AddRange(Men);
            return s;
        }




        public ChaserMan[] ForBattle(Route r)
        {
            bool behind = r.ByEntryDoor(From);
            var a = new ChaserMan[Men.Count];
            for (int i = 0; i < a.Length; i++) { a[i] = Men[i].Copy(); a[i].Squad = Id; a[i].Slot = i; a[i].Zone = Fast ? MercZones.ChaserFast : MercZones.ChaserSlow; a[i].Behind = behind; }
            return a;
        }
    }


    public sealed class ChaseHit
    {

        public bool Corridor;

        public int Step, A, B;

        public readonly List<int> Placed = new List<int>(), Arriving = new List<int>();
    }





    public sealed class ChasePlan
    {
        public List<int> Path;
        public ChaseHit Hit;
        public List<ChaserSquad> After;
    }









    public static class Chasers
    {



        public static ChaserSquad NewSquad(Route r, RulesConfig c, int id, bool fast, int at, int delay)
        {
            var s = new ChaserSquad { Id = id, Fast = fast, At = at, Delay = delay, Skip = !fast };
            string chars = fast ? "am" : "iH";
            bool more = r.Difficulty == RunDifficulty.Expert || r.Difficulty == RunDifficulty.Master;
            if (more) chars += fast ? "p" : "i";
            var rng = new Rng(Placements.Mix(r.Seed, 0x4348415345UL + (ulong)id * 7919UL));
            foreach (char ch in chars) s.Men.Add(new ChaserMan { Ch = ch, Seed = rng.NextU64() });
            return s;
        }


        private static List<RouteExit> OpenExits(Route r)
        {
            var list = new List<RouteExit>();
            foreach (RouteExit x in r.Exits) if (!x.FromEntry && !x.Blocked) list.Add(x);
            return list;
        }





        public static List<ChaserSquad> Spawn(Route r, RulesConfig c, int count)
        {
            var made = new List<ChaserSquad>();
            GateTrip t = GateTrip.Of(r);
            if (t == null) return made;
            List<RouteExit> open = OpenExits(r);
            if (open.Count == 0) foreach (RouteExit x in r.Exits) if (!x.FromEntry) open.Add(x);
            if (open.Count == 0) return made;
            for (int k = 0; k < count; k++)
            {
                RouteExit x = open[k % open.Count];
                int delay = k >= open.Count ? 1 : 0;
                int id = t.SquadSeq++;
                ChaserSquad s = NewSquad(r, c, id, id % 2 == 0, x.Room, delay);
                t.Squads.Add(s);
                made.Add(s);
            }
            return made;
        }




        public static int Anchor(Route r)
        {
            if (r == null) return -1;
            if (!r.AtEntry && r.Current >= 0) return r.Current;
            int er = RouteNet.EntryRef(r.Entry);
            foreach (RouteEdge e in r.Edges)
            {
                if (e.A == er && e.B >= 0) return e.B;
                if (e.B == er && e.A >= 0) return e.A;
            }
            return -1;
        }

        private static void Go(ChaserSquad s, int next)
        {
            s.From = s.At;
            s.At = next;
        }


        public static int StepToward(Route r, int from, int[] dist)
        {
            if (from < 0 || from >= dist.Length || dist[from] <= 0) return from;
            int best = int.MaxValue;
            foreach (RouteEdge e in r.Edges)
            {
                int w = e.A == from ? e.B : e.B == from ? e.A : -1;
                if (w < 0 || w >= dist.Length || !r.Usable(e) || dist[w] != dist[from] - 1) continue;
                if (w < best) best = w;
            }
            return best == int.MaxValue ? from : best;
        }








        public static ChasePlan Plan(Route r, List<int> path)
        {
            var plan = new ChasePlan { Path = path, After = new List<ChaserSquad>() };
            foreach (ChaserSquad s in GateTrip.SquadsOf(r)) plan.After.Add(s.Clone());
            if (path == null || plan.After.Count == 0) return plan;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                int a = path[i], b = path[i + 1];
                if (b < 0 || b >= r.Nodes.Count) break;
                if (a < 0 || a >= r.Nodes.Count) a = b;
                int[] toA = RouteNet.RoomDist(r, a), toB = RouteNet.RoomDist(r, b);
                var from = new int[plan.After.Count];
                var moved = new bool[plan.After.Count];
                for (int k = 0; k < plan.After.Count; k++)
                {
                    ChaserSquad s = plan.After[k];
                    from[k] = s.At;
                    if (s.Fight) continue;
                    if (s.Delay > 0) { s.Delay--; continue; }
                    bool go = s.Fast || !s.Skip;
                    if (!s.Fast) s.Skip = go;
                    if (!go) continue;
                    int next = s.At == a && a != b ? StepToward(r, s.At, toB) : StepToward(r, s.At, toA);
                    moved[k] = next != s.At;
                    Go(s, next);
                }

                var hit = new ChaseHit { Step = i, A = a, B = b };
                for (int k = 0; k < plan.After.Count; k++)
                {
                    ChaserSquad s = plan.After[k];
                    if (s.Fight || s.Delay > 0) continue;
                    if (a != b && moved[k] && from[k] == b && s.At == a) { hit.Corridor = true; hit.Arriving.Add(s.Id); }
                }
                if (hit.Corridor)
                {
                    foreach (ChaserSquad s in plan.After) if (hit.Arriving.Contains(s.Id)) { s.At = b; s.Fight = true; }
                    plan.Hit = hit;
                    return plan;
                }
                for (int k = 0; k < plan.After.Count; k++)
                {
                    ChaserSquad s = plan.After[k];
                    if (s.Fight || s.Delay > 0 || s.At != b) continue;
                    if (from[k] == b) hit.Placed.Add(s.Id); else hit.Arriving.Add(s.Id);
                }
                if (hit.Placed.Count + hit.Arriving.Count > 0)
                {
                    foreach (ChaserSquad s in plan.After) if (hit.Placed.Contains(s.Id) || hit.Arriving.Contains(s.Id)) s.Fight = true;
                    plan.Hit = hit;
                    plan.Path = path.GetRange(0, i + 2);
                    return plan;
                }
            }
            return plan;
        }


        public static void Commit(Route r, ChasePlan p)
        {
            GateTrip t = GateTrip.Of(r);
            if (t == null || p == null || p.After == null) return;
            t.Squads.Clear();
            t.Squads.AddRange(p.After);
        }


        public static ChaserSquad Find(Route r, int id)
        {
            foreach (ChaserSquad s in GateTrip.SquadsOf(r)) if (s.Id == id) return s;
            return null;
        }


        public static ChaserMan[] BattleMen(Route r, List<int> ids)
        {
            var list = new List<ChaserMan>();
            foreach (int id in ids)
            {
                ChaserSquad s = Find(r, id);
                if (s != null) list.AddRange(s.ForBattle(r));
            }
            return list.ToArray();
        }







        public static List<ChaserSquad> RoomTick(Route r, int room)
        {
            var arrived = new List<ChaserSquad>();
            List<ChaserSquad> squads = GateTrip.SquadsOf(r);
            if (room < 0 || squads.Count == 0) return arrived;
            int[] to = RouteNet.RoomDist(r, room);
            foreach (ChaserSquad s in squads)
            {
                if (s.Fight) continue;
                if (s.Delay > 0) { s.Delay--; continue; }
                bool go = s.Fast || !s.Skip;
                if (!s.Fast) s.Skip = go;
                if (!go) continue;
                Go(s, StepToward(r, s.At, to));
                if (s.At == room) { s.Fight = true; arrived.Add(s); }
            }
            return arrived;
        }


        public static List<ChaserSquad> ShoutStep(Route r, int room)
        {
            var arrived = new List<ChaserSquad>();
            List<ChaserSquad> squads = GateTrip.SquadsOf(r);
            if (room < 0 || squads.Count == 0) return arrived;
            int[] to = RouteNet.RoomDist(r, room);
            ChaserSquad near = null;
            foreach (ChaserSquad s in squads)
            {
                if (s.Fight || s.At < 0 || s.At >= to.Length || to[s.At] <= 0) continue;
                if (near == null || to[s.At] < to[near.At]) near = s;
            }
            if (near == null) return arrived;
            near.Delay = 0;
            Go(near, StepToward(r, near.At, to));
            if (near.At == room) { near.Fight = true; arrived.Add(near); }
            return arrived;
        }


        public static int StepsLeft(Route r, int room)
        {
            if (room < 0 || r == null) return -1;
            int[] to = RouteNet.RoomDist(r, room);
            int best = -1;
            foreach (ChaserSquad s in GateTrip.SquadsOf(r))
            {
                if (s.Fight || s.At < 0 || s.At >= to.Length || to[s.At] < 0) continue;
                int d = to[s.At];
                if (d <= 0) continue;
                int steps = s.Fast ? d : (s.Skip ? d * 2 : d * 2 - 1);
                steps += s.Delay;
                if (best < 0 || steps < best) best = steps;
            }
            return best;
        }


        public static int Heading(Route r, ChaserSquad s, int room)
        {
            if (s == null || room < 0) return -1;
            int n = StepToward(r, s.At, RouteNet.RoomDist(r, room));
            return n == s.At ? -1 : n;
        }


        public static int NextStation(Route r, ChaserSquad s, int room)
        {
            if (s == null || s.Fight || s.Delay > 0 || room < 0) return -1;
            if (!s.Fast && s.Skip) return -1;
            int n = StepToward(r, s.At, RouteNet.RoomDist(r, room));
            return n == s.At ? -1 : n;
        }




        public sealed class Outcome
        {
            public int Squad, Slot, Hp;
            public bool Alive;
            public GearLeft Left;
        }





        public static void Settle(Route r, List<Outcome> results, List<int> squads, int stayAt)
        {
            foreach (Outcome o in results)
            {
                ChaserSquad s = Find(r, o.Squad);
                if (s == null || o.Slot < 0 || o.Slot >= s.Men.Count) continue;
                if (o.Alive) { s.Men[o.Slot].Hp = Math.Max(1, o.Hp); s.Men[o.Slot].Left = o.Left; }
                else s.Men[o.Slot] = null;
            }
            foreach (int id in squads)
            {
                ChaserSquad s = Find(r, id);
                if (s == null) continue;
                s.Men.RemoveAll(m => m == null);
                s.Fight = false;
                s.From = -1;
                if (stayAt >= 0) s.At = stayAt;
                if (s.Men.Count == 0) GateTrip.SquadsOf(r).Remove(s);
            }
        }




        public static string ToText(Route r) { return ToText(GateTrip.Of(r) ?? new GateTrip()); }

        public static string ToText(GateTrip t)
        {
            var sb = new StringBuilder();
            sb.Append(t.SquadSeq);
            foreach (ChaserSquad s in t.Squads)
            {
                sb.Append(';').Append(s.Id).Append(',').Append(s.Fast ? 1 : 0).Append(',').Append(s.At).Append(',').Append(s.Skip ? 1 : 0).Append(',').Append(s.Delay).Append(',').Append(s.Fight ? 1 : 0).Append(',');
                for (int i = 0; i < s.Men.Count; i++)
                {
                    if (i > 0) sb.Append('/');
                    ChaserMan m = s.Men[i];
                    sb.Append(m.Ch).Append(':').Append(m.Hp).Append(':').Append(m.Seed);
                    if (m.Left != null) sb.Append(':').Append(m.Left.ToText());
                }
                if (s.From >= 0) sb.Append(',').Append(s.From);
            }
            return sb.ToString();
        }


        public static bool FromText(Route r, string text)
        {
            var list = new List<ChaserSquad>();
            int seq;
            try
            {
                string[] parts = (text ?? "").Split(';');
                if (!int.TryParse(parts[0], out seq)) return false;
                for (int p = 1; p < parts.Length; p++)
                {
                    string[] f = parts[p].Split(',');
                    if (f.Length != 7 && f.Length != 8) return false;
                    var s = new ChaserSquad { Id = int.Parse(f[0]), Fast = f[1] == "1", At = int.Parse(f[2]), Skip = f[3] == "1", Delay = int.Parse(f[4]), Fight = f[5] == "1" };
                    if (f.Length == 8) s.From = int.Parse(f[7]);
                    foreach (string m in f[6].Split('/'))
                    {
                        if (m.Length == 0) continue;
                        string[] g = m.Split(':');
                        if ((g.Length != 3 && g.Length != 4) || g[0].Length != 1) return false;
                        s.Men.Add(new ChaserMan { Ch = g[0][0], Hp = int.Parse(g[1]), Seed = ulong.Parse(g[2]), Left = g.Length == 4 ? GearLeft.Parse(g[3]) : null });
                    }
                    list.Add(s);
                }
            }
            catch (FormatException) { return false; }
            catch (OverflowException) { return false; }
            GateTrip t = GateTrip.Of(r);
            if (t == null) return false;
            t.SquadSeq = seq;
            t.Squads.Clear();
            t.Squads.AddRange(list);
            return true;
        }



        public static string[] Encode(ChaserMan[] men)
        {
            if (men == null || men.Length == 0) return null;
            var a = new string[men.Length];
            for (int i = 0; i < a.Length; i++) a[i] = men[i].Squad + "," + men[i].Slot + "," + men[i].Ch + "," + men[i].Hp + "," + men[i].Seed

                + (men[i].Zone == 0 && men[i].Left == null && !men[i].Behind ? "" : "," + men[i].Zone + "," + (men[i].Left != null ? men[i].Left.ToText() : "") + (men[i].Behind ? ",1" : ""));
            return a;
        }

        public static ChaserMan[] Decode(string[] a)
        {
            if (a == null) return null;
            var men = new ChaserMan[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                string[] f = a[i].Split(',');
                men[i] = new ChaserMan { Squad = int.Parse(f[0]), Slot = int.Parse(f[1]), Ch = f[2][0], Hp = int.Parse(f[3]), Seed = ulong.Parse(f[4]) };
                if (f.Length < 7) continue;
                men[i].Zone = int.Parse(f[5]);
                if (f[6].Length > 0) men[i].Left = GearLeft.Parse(f[6]);
                men[i].Behind = f.Length > 7 && f[7] == "1";
            }
            return men;
        }
    }
}
