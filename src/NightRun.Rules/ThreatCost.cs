using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class ThreatCost
    {

        public static readonly int[] Dists = { 2, 3, 4, 6, 8 };


        public const string Rat = "rat", MeatRat = "rat_meat", Scavenger = "scavenger";
        public const string RaiderPipe = "raider_pipe", RaiderCrowbar = "raider_crowbar", RaiderHatchet = "raider_hatchet", CampBoss = "camp_boss";
        public const string ThiefPipe = "thief_pipe", ThiefKnife = "thief_knife", ThiefGun = "thief_gun";
        public const string ThugPipe = "thug_pipe", ThugKnife = "thug_knife";
        public const string CartelMelee = "cartel_melee", CartelGun = "cartel_gun", LedgerBoss = "ledger_boss";


        public static string GunKey(string body, string gunId) { return body + ":" + gunId; }

        public static bool Has(string key) { return ThreatCostTable.Of(key) != null; }


        public static int Fire(string key, RulesConfig c)
        {
            if (key.StartsWith("rat", StringComparison.Ordinal)) return c.BudgetFireRat;
            if (key.StartsWith("cartel", StringComparison.Ordinal) || key == LedgerBoss) return c.BudgetFireCartel;
            if (key.StartsWith("thief", StringComparison.Ordinal) || key.StartsWith("thug", StringComparison.Ordinal)) return c.BudgetFireDen;
            return c.BudgetFireScav;
        }


        public static double Price(string key, RulesConfig c)
        {
            if (key.IndexOf(':') >= 0) return FromCurve(GunRow(key), 1, Fire(key, c));
            ushort[] row = ThreatCurveTable.Of(key);
            if (row == null) throw new ArgumentException("标价表里没有这一行: " + key);
            return FromCurve(row, 1, Fire(key, c));
        }





        public static double At(string key, int steps, bool cover, RulesConfig c) { return Price(key, c) * Position(key, steps, cover); }


        public static double BotAt(string key, int steps, bool cover)
        {
            ushort[] row = ThreatCostTable.Of(key);
            if (row == null) throw new ArgumentException("标价表里没有这一行: " + key);
            return row[DistIndex(steps) * 2 + (cover ? 1 : 0)] / 10.0;
        }


        public static double Position(string key, int steps, bool cover)
        {
            double p = BotAt(key, 4, false);
            return p > 0 ? BotAt(key, steps, cover) / p : 1.0;
        }

        private static int DistIndex(int steps)
        {
            int best = 0;
            for (int i = 1; i < Dists.Length; i++)
                if (Math.Abs(steps - Dists[i]) < Math.Abs(steps - Dists[best])) best = i;
            return best;
        }


        private static double FromCurve(ushort[] row, int at, int fire)
        {
            double turns = (double)row[0] / Math.Max(1, fire), v = 0;
            for (int t = 0; t < ThreatCurveTable.Turns && t < turns; t++) v += row[at + t] / 10.0 * Math.Min(1.0, turns - t);
            return v;
        }

        private static ushort[] GunRow(string key)
        {
            ushort[] all = ThreatCurveTable.Guns(key);
            if (all == null) throw new ArgumentException("标价表里没有这一行: " + key);
            return all;
        }

        private static readonly object Gate = new object();
        private static readonly Dictionary<string, Dictionary<string, int>> _combos = new Dictionary<string, Dictionary<string, int>>();
        private static RulesConfig _combosCfg;


        private static int ComboOf(WeaponSpec w, RulesConfig c)
        {
            if (GunRegistry.For(c).RowKey(w.Id) != "") return -1;
            GunTable basic = GunRegistry.Basic(c);
            lock (Gate)
            {
                if (!ReferenceEquals(_combosCfg, c)) { _combos.Clear(); _combosCfg = c; }
                Dictionary<string, int> map;
                if (!_combos.TryGetValue(w.Id, out map))
                {
                    _combos[w.Id] = map = new Dictionary<string, int>();
                    List<string[]> list = GunMods.Combos(w.Id, ThreatCurveTable.MaxMods);
                    for (int i = 0; i < list.Count; i++) map[GunScore.FullKey(GunMods.Spec(w.Id, list[i], c, basic))] = i;
                }
                int at;
                return map.TryGetValue(GunScore.FullKey(w), out at) ? at : -1;
            }
        }




        public static double GunAt(string body, WeaponSpec w, RulesConfig c, int steps, bool cover)
        {
            string key = GunKey(body, w.Id);
            ushort[] all = GunRow(key);
            int i = ComboOf(w, c), step = ThreatCurveTable.Turns;
            if (i >= 0 && 1 + (i + 1) * step <= all.Length) return FromCurve(all, 1 + i * step, Fire(key, c)) * Position(key, steps, cover);
            double bare = GunPool.BareScore(w.Id, c);
            return At(key, steps, cover, c) * (bare > 0 ? GunPool.Score(w, c) / bare : 1.0);
        }


        public static double Crowd(int n, bool rats)
        {
            ushort[] t = rats ? ThreatCostTable.RatCrowd() : ThreatCostTable.Crowd();
            if (n <= 1) return 1.0;
            return t[Math.Min(n, t.Length) - 1] / 100.0;
        }
    }
}
