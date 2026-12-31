using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class RepPoint
    {
        public string Id, Faction;
        public int Points;

        public string Key;

        public string Say;

        public bool UnlessSpotted;
    }


    public enum RepWhy { KnockedOut, Rescued, Killed, FledHurt, Caught, Unseen, Masked, MaskedCatch, Robin, Theft, Loss, Waived, LossCap, Gain, GainCap }


    public sealed class RepLine
    {
        public string Faction, Key;
        public RepWhy Why;
        public int N, Points;
    }


    public sealed class RouteRep
    {
        private readonly List<RepPoint> _all = new List<RepPoint>();
        public IReadOnlyList<RepPoint> All { get { return _all; } }

        public void Set(string id, string faction, int points, string key, string say, bool unlessSpotted = false)
        {
            int i = _all.FindIndex(p => p.Id == id);
            if (points == 0) { if (i >= 0) _all.RemoveAt(i); return; }
            var q = new RepPoint { Id = id, Faction = faction, Points = points, Key = key, Say = say, UnlessSpotted = unlessSpotted };
            if (i >= 0) _all[i] = q; else _all.Add(q);
        }
    }











    public sealed class RepTrip
    {

        public readonly Dictionary<string, int> Raw = new Dictionary<string, int>();

        public readonly Dictionary<string, int> Discounted = new Dictionary<string, int>();

        public readonly Dictionary<string, int> Final = new Dictionary<string, int>();

        public readonly List<string> Capped = new List<string>();

        public bool RobinHood;


        public int GainCap(string faction, RulesConfig c)
        {
            int hi = c.RepGainCap(faction);
            return RobinHood && Repute.RobinFaction(faction) ? Repute.RoundAway(hi * c.RepRobinGainPct / 100.0) : hi;
        }


        public bool Unrecognized;

        public bool Died;

        public int LossCap;

        public int BlackMarketLoss;

        public readonly List<RepPoint> Road = new List<RepPoint>();

        public readonly List<string> Waived = new List<string>();

        public readonly List<string> GainCapped = new List<string>();

        public int NoWitnessRooms;

        public int MaskedRooms;

        public readonly List<RepPoint> AfterCap = new List<RepPoint>();


        public readonly List<RepLine> Lines = new List<RepLine>();


        internal void Note(string faction, RepWhy why, string key, int n, int points)
        {
            RepLine l = Lines.Find(x => x.Faction == faction && x.Why == why && x.Key == key);
            if (l == null)
            {
                l = new RepLine { Faction = faction, Why = why, Key = key };
                int at = Lines.FindLastIndex(x => x.Why <= why);
                Lines.Insert(at + 1, l);
            }
            l.N = why == RepWhy.LossCap || why == RepWhy.GainCap ? n : l.N + n;
            l.Points += points;
        }


        internal int Cap(string faction, int v, RulesConfig c)
        {
            int hi = GainCap(faction, c);
            if (v > hi) { if (!GainCapped.Contains(faction)) GainCapped.Add(faction); Note(faction, RepWhy.GainCap, "nightrun.rep.line_gain_cap", hi, hi - v); return hi; }
            if (v < -LossCap) { if (!Capped.Contains(faction)) Capped.Add(faction); Note(faction, RepWhy.LossCap, Unrecognized ? "nightrun.rep.line_quiet_cap" : "nightrun.rep.line_loss_cap", LossCap, -LossCap - v); return -LossCap; }
            return v;
        }




        public RepPoint AddAfterCap(string faction, int points, string key, RulesConfig c)
        {
            if (points > 0 && RobinHood && Repute.RobinFaction(faction)) points = Repute.RoundAway(points * c.RepRobinGainPct / 100.0);
            var p = new RepPoint { Faction = faction, Points = points, Key = key };
            AfterCap.Add(p);
            Note(faction, RepWhy.Gain, key, 0, points);
            int cur;
            Final.TryGetValue(faction, out cur);
            int v = Cap(faction, cur + points, c);
            if (v == 0) Final.Remove(faction); else Final[faction] = v;
            return p;
        }
    }

    public static class Repute
    {

        public static string OneOf(string[] factions, Rng rng) { return factions[rng.Next(factions.Length)]; }


        public const string HeadscarfId = "nightrun.headscarf";









        public static RepTrip Trip(IEnumerable<Incident> incidents, string theftFaction, int theftRep, RulesConfig c, bool noLoss = false, RouteRep road = null, bool spotted = false, bool unrecognized = false, bool robinHood = false, string theftKey = null)
        {
            var r = new RepTrip();
            r.RobinHood = robinHood;
            r.Unrecognized = unrecognized;
            r.LossCap = unrecognized ? c.RepQuietLossCap() : c.RepTripMax > 0 ? 0 : -c.RepTripMax;
            var list = new List<Incident>(incidents ?? new Incident[0]);


            foreach (var kv in Economy.Reputation(list, c)) Add(r.Raw, kv.Key, kv.Value);


            var rooms = new SortedDictionary<int, List<Incident>>();
            foreach (Incident i in list)
            {
                List<Incident> l;
                if (!rooms.TryGetValue(i.Room, out l)) rooms[i.Room] = l = new List<Incident>();
                l.Add(i);
            }
            int targetSecurity = 0;
            foreach (var room in rooms)
            {
                bool unseen = false, masked = false, soft = false, died = false, counts = false;
                var mild = new Dictionary<string, int>();
                var killed = new Dictionary<string, int>();
                var target = new Dictionary<string, int>();
                int targetSec = 0;
                foreach (Incident i in room.Value)
                {
                    unseen |= i.Unseen;
                    masked |= i.Masked;
                    died |= i.Kind == IncidentKind.Killed;
                    counts |= i.Kind == IncidentKind.Killed && !i.DeathIgnored;
                    var one = Economy.Reputation(new[] { i }, c);

                    RepWhy why = WhyOf(i);
                    foreach (var kv in one) r.Note(kv.Key, why, PeopleKeys[(int)why], 1, kv.Value);
                    if (robinHood && i.Calm)
                        foreach (string f in new List<string>(one.Keys))
                            if (one[f] < 0)
                            {
                                int twice = RoundAway(one[f] * c.RepRobinCalmPct / 100.0);
                                r.Note(f, RepWhy.Robin, RobinKey, 0, twice - one[f]);
                                one[f] = twice;
                            }
                    if (i.Identity == Identity.Target)
                    {
                        foreach (var kv in one)
                            if (kv.Key == Factions.Security) targetSec += kv.Value;
                            else Add(target, kv.Key, kv.Value);
                        continue;
                    }
                    bool dead = i.Kind == IncidentKind.Killed;
                    foreach (var kv in one) Add(dead ? killed : mild, kv.Key, kv.Value);
                    if (!dead && one.Count > 0) soft = true;
                }
                r.Died |= counts;
                bool half = (unseen || masked) && !died;
                int mp = half ? c.RepNoWitnessPct : 100, tp = masked ? c.RepMaskTargetPct : 100;
                var keys = new HashSet<string>(mild.Keys);
                keys.UnionWith(killed.Keys);
                keys.UnionWith(target.Keys);
                foreach (string f in keys)
                {
                    int m, k, t;
                    mild.TryGetValue(f, out m);
                    killed.TryGetValue(f, out k);
                    target.TryGetValue(f, out t);
                    double sum = m * mp / 100.0 + k, gain = t * tp / 100.0;

                    int people = RoundAway(sum) - (m + k), both = RoundAway(sum + gain) - (m + k + t);
                    bool less = masked && t != 0;
                    if (half && m != 0) r.Note(f, unseen ? RepWhy.Unseen : RepWhy.Masked, unseen ? "nightrun.rep.line_unseen" : "nightrun.rep.line_masked", 1, less ? people : both);
                    if (less) r.Note(f, RepWhy.MaskedCatch, "nightrun.rep.line_masked_catch", 0, both - people);
                    if (robinHood && RobinFaction(f))
                    {
                        if (sum > 0) sum = sum * c.RepRobinGainPct / 100.0;
                        gain = gain * c.RepRobinGainPct / 100.0;
                    }
                    int got = RoundAway(sum + gain);
                    if (robinHood) r.Note(f, RepWhy.Robin, RobinKey, 0, got - (m + k + t + both));
                    Add(r.Discounted, f, got);
                }
                if (targetSec != 0)
                {
                    int cut = RoundAway(targetSec * tp / 100.0) - targetSec, got = RoundAway(targetSec * tp / 100.0 * (robinHood ? c.RepRobinGainPct / 100.0 : 1.0));
                    if (masked) r.Note(Factions.Security, RepWhy.MaskedCatch, "nightrun.rep.line_masked_catch", 0, cut);
                    if (robinHood) r.Note(Factions.Security, RepWhy.Robin, RobinKey, 0, got - targetSec - cut);
                    targetSecurity += got;
                }
                if (half && soft) { r.NoWitnessRooms++; if (masked && !unseen) r.MaskedRooms++; }
            }
            if (targetSecurity != 0) Add(r.Discounted, Factions.Security, targetSecurity);


            if (!string.IsNullOrEmpty(theftFaction) && (theftRep != 0 || theftKey != null)) r.Note(theftFaction, RepWhy.Theft, theftKey ?? "nightrun.rep.line_theft", 0, theftRep);
            if (theftRep != 0 && !string.IsNullOrEmpty(theftFaction))
            {
                Add(r.Raw, theftFaction, theftRep);
                Add(r.Discounted, theftFaction, theftRep);
            }


            var gains = new Dictionary<string, int>();
            if (road != null)
                foreach (RepPoint p in road.All)
                {
                    if (p.UnlessSpotted && spotted) continue;
                    int v = p.Points;
                    if (v < 0) { r.Note(p.Faction, RepWhy.Loss, p.Key, 0, v); Add(r.Raw, p.Faction, v); Add(r.Discounted, p.Faction, v); continue; }
                    if (robinHood && RobinFaction(p.Faction)) v = RoundAway(v * c.RepRobinGainPct / 100.0);
                    Add(gains, p.Faction, v);
                    r.Road.Add(new RepPoint { Id = p.Id, Faction = p.Faction, Points = v, Key = p.Key, Say = p.Say });
                }
            var sums = new Dictionary<string, int>(r.Discounted);
            foreach (string f in gains.Keys) if (!sums.ContainsKey(f)) sums[f] = 0;
            foreach (var kv in sums)
            {
                int v = kv.Value, gain;
                if (noLoss && v < 0) { r.Note(kv.Key, RepWhy.Waived, "nightrun.rep.line_waived", 0, -v); v = 0; r.Waived.Add(kv.Key); }
                if (v < 0) v = r.Cap(kv.Key, v, c);
                if (kv.Key == Factions.BlackMarket) r.BlackMarketLoss = v < 0 ? v : 0;
                if (gains.TryGetValue(kv.Key, out gain)) v += gain;
                if (v > 0) v = r.Cap(kv.Key, v, c);
                if (v != 0) r.Final[kv.Key] = v;
            }
            foreach (RepPoint p in r.Road) r.Note(p.Faction, RepWhy.Gain, p.Key, 0, p.Points);
            r.Lines.RemoveAll(l => l.Points == 0 && l.Key != TheftUnseenKey);
            return r;
        }

        private const string RobinKey = "nightrun.perk.robinhood_name", TheftUnseenKey = "nightrun.rep.line_theft_unseen";


        private static readonly string[] PeopleKeys = { "nightrun.rep.line_ko", "nightrun.rep.line_rescued", "nightrun.rep.line_killed", "nightrun.rep.line_fled", "nightrun.rep.line_caught" };

        private static RepWhy WhyOf(Incident i)
        {
            if (i.Identity == Identity.Target) return RepWhy.Caught;
            switch (i.Kind)
            {
                case IncidentKind.Killed: return RepWhy.Killed;
                case IncidentKind.FledHurt: return RepWhy.FledHurt;
                case IncidentKind.RescuedPlain: case IncidentKind.RescuedGood: return RepWhy.Rescued;
                default: return RepWhy.KnockedOut;
            }
        }


        public static string TheftKey(long stolen, bool spotted, bool seen)
        {
            return stolen <= 0 ? null : seen ? "nightrun.rep.line_theft_seen" : spotted ? "nightrun.rep.line_theft" : TheftUnseenKey;
        }


        public static List<Incident> Bare(IEnumerable<Incident> incidents)
        {
            var l = new List<Incident>();
            foreach (Incident i in incidents) { Incident x = i; x.Masked = false; l.Add(x); }
            return l;
        }


        public static int Between(RepTrip a, RepTrip b)
        {
            int n = 0;
            foreach (int v in a.Final.Values) n += v;
            foreach (int v in b.Final.Values) n -= v;
            return n;
        }


        public static bool RobinFaction(string f) { return f == Factions.Security || f == Factions.Lower; }


        public static int RoundAway(double v)
        {
            return (int)Math.Round(v, MidpointRounding.AwayFromZero);
        }

        private static void Add(Dictionary<string, int> d, string key, int v)
        {
            int cur;
            d.TryGetValue(key, out cur);
            d[key] = cur + v;
        }
    }
}
