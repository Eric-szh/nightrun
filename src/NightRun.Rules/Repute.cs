using System;
using System.Collections.Generic;

namespace NightRun.Rules
{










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

        public int LedgerRep;

        public readonly List<string> Waived = new List<string>();

        public readonly List<string> GainCapped = new List<string>();

        public int NoWitnessRooms;

        public int MaskedRooms;

        public string GloatFaction;

        public int GloatRep;
    }

    public static class Repute
    {

        public const string HeadscarfId = "nightrun.headscarf";







        public static RepTrip Trip(IEnumerable<Incident> incidents, string theftFaction, int theftRep, RulesConfig c, bool noLoss = false, int ledgerWins = 0, bool unrecognized = false, bool robinHood = false)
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
                bool unseen = false, masked = false, soft = false, died = false;
                var mild = new Dictionary<string, int>();
                var killed = new Dictionary<string, int>();
                var target = new Dictionary<string, int>();
                int targetSec = 0;
                foreach (Incident i in room.Value)
                {
                    unseen |= i.Unseen;
                    masked |= i.Masked;
                    died |= i.Kind == IncidentKind.Killed;
                    var one = Economy.Reputation(new[] { i }, c);

                    if (robinHood && i.Calm)
                        foreach (string f in new List<string>(one.Keys))
                            if (one[f] < 0) one[f] = RoundAway(one[f] * c.RepRobinCalmPct / 100.0);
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
                r.Died |= died;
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
                    if (robinHood && RobinFaction(f))
                    {
                        if (sum > 0) sum = sum * c.RepRobinGainPct / 100.0;
                        gain = gain * c.RepRobinGainPct / 100.0;
                    }
                    Add(r.Discounted, f, RoundAway(sum + gain));
                }
                targetSecurity += RoundAway(targetSec * tp / 100.0 * (robinHood ? c.RepRobinGainPct / 100.0 : 1.0));
                if (half && soft) { r.NoWitnessRooms++; if (masked && !unseen) r.MaskedRooms++; }
            }
            if (targetSecurity != 0) Add(r.Discounted, Factions.Security, targetSecurity);


            if (theftRep != 0 && !string.IsNullOrEmpty(theftFaction))
            {
                Add(r.Raw, theftFaction, theftRep);
                Add(r.Discounted, theftFaction, theftRep);
            }


            r.LedgerRep = ledgerWins > 0 ? ledgerWins * c.RepLedgerCleared : 0;
            var sums = new Dictionary<string, int>(r.Discounted);
            if (r.LedgerRep != 0 && !sums.ContainsKey(Factions.BlackMarket)) sums[Factions.BlackMarket] = 0;
            foreach (var kv in sums)
            {
                int v = kv.Value;
                int lo = -r.LossCap, hi = r.GainCap(kv.Key, c);
                if (noLoss && v < 0) { v = 0; r.Waived.Add(kv.Key); }
                if (v < lo) { v = lo; r.Capped.Add(kv.Key); }
                if (kv.Key == Factions.BlackMarket) { r.BlackMarketLoss = v < 0 ? v : 0; v += r.LedgerRep; }
                if (v > hi) { v = hi; r.GainCapped.Add(kv.Key); }
                if (v != 0) r.Final[kv.Key] = v;
            }
            return r;
        }


        public static readonly string[] GloatFactions = { Factions.Revolution, Factions.Upper, Factions.Security };






        public static void CartelGloat(RepTrip t, bool cartelSite, Rng rng, RulesConfig c)
        {
            if (t == null || !cartelSite || c.RepCartelGloatPct <= 0 || rng == null) return;
            int bm = t.BlackMarketLoss;
            if (bm >= 0) return;
            int gain = -bm * c.RepCartelGloatPct / 100;
            if (gain <= 0) return;
            string f = GloatFactions[rng.Next(GloatFactions.Length)];
            t.GloatFaction = f;
            t.GloatRep = gain;
            int cur;
            t.Final.TryGetValue(f, out cur);
            if (t.RobinHood && RobinFaction(f)) gain = RoundAway(gain * c.RepRobinGainPct / 100.0);
            t.GloatRep = gain;
            int v = cur + gain, hi = t.GainCap(f, c);
            if (v > hi) { v = hi; if (!t.GainCapped.Contains(f)) t.GainCapped.Add(f); }
            if (v == 0) t.Final.Remove(f); else t.Final[f] = v;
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
