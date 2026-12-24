using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public static class GunScores
    {

        internal static readonly object Gate = new object();

        private static readonly Dictionary<string, double> _scores = new Dictionary<string, double>();
        private static string _scoreCfg;
        private static RulesConfig _lastCfg;
        private static string _lastPrint;


        private sealed class Ledger
        {
            public readonly Dictionary<string, int> Tenths = new Dictionary<string, int>(StringComparer.Ordinal);
            public readonly HashSet<string> Done = new HashSet<string>(StringComparer.Ordinal);
        }
        private const int KeepLedgers = 8;
        private static readonly Dictionary<string, Ledger> _ledgers = new Dictionary<string, Ledger>(StringComparer.Ordinal);





        internal static string Print(RulesConfig c)
        {
            lock (Gate)
            {
                if (ReferenceEquals(c, _lastCfg) && _lastPrint != null) return _lastPrint;
                var sb = new System.Text.StringBuilder();
                foreach (System.Reflection.FieldInfo f in typeof(RulesConfig).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    Type t = f.FieldType;
                    if (!t.IsPrimitive && !t.IsEnum && t != typeof(string)) continue;
                    sb.Append(f.GetValue(c)).Append('|');
                }
                sb.Append(string.Join(",", c.GunScoreStartWeights)).Append('|');
                sb.Append(string.Join(",", c.GunTierPct)).Append('|').Append(string.Join(",", c.CritCapTierPct)).Append('|');
                foreach (GunClassDef d in c.GunClasses)
                    foreach (System.Reflection.FieldInfo f in typeof(GunClassDef).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                    {
                        object x = f.GetValue(d);
                        sb.Append(x is int[] ? string.Join(",", (int[])x) : Convert.ToString(x)).Append('|');
                    }
                _lastCfg = c;
                _lastPrint = sb.ToString();
                return _lastPrint;
            }
        }


        internal static int Cached { get { return _scores.Count; } }


        internal static void Clear() { lock (Gate) { _scores.Clear(); _scoreCfg = null; _lastCfg = null; _lastPrint = null; } }


        public static double Of(WeaponSpec w, GunTable table, RulesConfig c)
        {
            if (table.RowKey(w.Id) == "") return Basic(w, c);
            if (GunScoreTable.Of(w.Id) == null) return GunScoreFormula.Score(w);
            lock (Gate) return Changed(w, table, c) / 10.0;
        }


        private static double Basic(WeaponSpec w, RulesConfig c)
        {
            lock (Gate)
            {
                string print = Print(c);
                GunTable basic = GunRegistry.Basic(c);
                if (_scoreCfg != print) { _scores.Clear(); Load(c, basic); _scoreCfg = print; }
                string key = GunScore.FullKey(w);
                double s;
                if (!_scores.TryGetValue(key, out s))
                {
                    s = GunScoreTable.Of(w.Id) == null ? GunScoreFormula.Score(w) : GunScore.Measure(w, c, c.GunScoreSel, c.GunScoreRuns, basic);
                    _scores[key] = s;
                }
                return s;
            }
        }


        private static void Load(RulesConfig c, GunTable basic)
        {
            foreach (string id in basic.Order)
            {
                VanillaGun g = basic.BaseOf(id);
                ushort[] t = g != null ? GunScoreTable.Of(id) : null;
                if (t == null) continue;
                List<string[]> combos = GunMods.Combos(g, GunScoreTable.MaxMods);
                if (t.Length != combos.Count) continue;
                for (int i = 0; i < t.Length; i++) _scores[GunScore.FullKey(GunMods.Spec(g, combos[i], c, basic))] = t[i] / 10.0;
            }
            if (GunScoreTable.Boss > 0) _scores[GunScore.FullKey(GunMods.Spec(c.CampBossGun, c.CampBossGunMods, c, basic))] = GunScoreTable.Boss / 10.0;
        }

        private static int Tenths(double s) { return (int)Math.Round(s * 10, MidpointRounding.AwayFromZero); }

        private static int Changed(WeaponSpec w, GunTable table, RulesConfig c)
        {
            string key = Print(c) + "\n" + table.Key;
            Ledger book;
            if (!_ledgers.TryGetValue(key, out book))
            {
                if (_ledgers.Count >= KeepLedgers) _ledgers.Clear();
                _ledgers[key] = book = new Ledger();
            }
            if (book.Done.Add(w.Id)) Fill(book, w.Id, table, c);
            string mine = GunScore.FullKey(w);
            int s;
            if (!book.Tenths.TryGetValue(mine, out s)) book.Tenths[mine] = s = Tenths(GunScore.Measure(w, c, c.GunScoreSel, c.GunScoreRuns, table));
            return s;
        }


        private static void Fill(Ledger book, string id, GunTable table, RulesConfig c)
        {
            VanillaGun now = table.BaseOf(id), was = GunRegistry.Basic(c).BaseOf(id);
            if (now == null || was == null) return;
            GunTable basic = GunRegistry.Basic(c);
            var none = new string[0];
            WeaponSpec bare = GunMods.Spec(now, none, c, table);
            long before = Tenths(Basic(GunMods.Spec(was, none, c, basic), c));
            if (before <= 0) return;
            long after = Tenths(GunScore.Measure(bare, c, c.GunScoreSel, c.GunScoreRuns, table));
            double f0 = GunScoreFormula.Score(bare);
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string[] m in GunMods.Combos(was, GunScoreTable.MaxMods)) known.Add(string.Join("+", m));
            foreach (string[] m in GunMods.Combos(now, Math.Max(GunScoreTable.MaxMods, c.EnemyGunMaxMods)))
            {
                WeaponSpec w = GunMods.Spec(now, m, c, table);

                book.Tenths[GunScore.FullKey(w)] = known.Contains(string.Join("+", m)) ? Scale(Tenths(Basic(GunMods.Spec(was, m, c, basic), c)), after, before)
                    : f0 > 0 ? Tenths(after / 10.0 * GunScoreFormula.Score(w) / f0) : 0;
            }
            if (id == c.CampBossGun)
                book.Tenths[GunScore.FullKey(GunMods.Spec(now, c.CampBossGunMods, c, table))] = Scale(Tenths(Basic(GunMods.Spec(was, c.CampBossGunMods, c, basic), c)), after, before);
        }

        private static int Scale(long mine, long after, long before) { return (int)((mine * after + before / 2) / before); }
    }
}
