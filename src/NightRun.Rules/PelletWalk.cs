using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public static class PelletTally
    {
        public static int Walks, Enumerations, Pairs;
    }







    internal sealed class PelletWalk
    {
        private const int Fallen = -1;

        private const int Most = 300;


        private const double Rare = 1e-8, Crumbs = 1e-3;


        internal struct Struck
        {
            public Unit After;
            public int Shown, Sneak;

            public bool Holds;
        }


        internal class Tube
        {
            public double[] Got;
            public readonly Dictionary<int, double> By = new Dictionary<int, double>();


            public int Taker { get { int id = 0; double p = 0; foreach (KeyValuePair<int, double> kv in By) if (kv.Value > p + 1e-9) { id = kv.Key; p = kv.Value; } return id; } }
        }



        internal sealed class Told : Tube
        {
            public double[] Hurt;
            public double Avg, Sneak;
            internal double Seen;
            public Tube[] Tubes;
        }


        private sealed class Beam
        {
            public List<KeyValuePair<int[], double>> Ways;
            public double[] Lands;
        }

        private sealed class Case
        {

            public int[] Look;

            public int Down, Air;
            public double P;

            public double[] Got, Hurt;

            public double[] Calm;
        }


        private struct Roll
        {
            public int Of;
            public double Back;
        }

        private readonly Func<Unit, int, int, bool, bool, Struck> _strike;
        private readonly Func<Unit, string> _marks;
        private readonly Func<Unit, Func<Unit, bool>, Unit> _shieldOf;
        private readonly bool _passes;
        private readonly int _n, _tubes, _wide;
        private readonly Func<Predicate<Unit>, Dictionary<string, double>> _chains;

        private readonly int _bends;
        private readonly Dictionary<int, int> _muzzles = new Dictionary<int, int>();
        private readonly List<Unit> _people;
        private readonly double[] _crit;

        private readonly bool[] _solid;
        private readonly Told[] _told;
        private readonly List<List<Unit>> _looks = new List<List<Unit>>();
        private readonly List<Dictionary<string, int>> _lookOf = new List<Dictionary<string, int>>();
        private readonly List<Beam> _beams = new List<Beam>();
        private readonly Dictionary<string, int> _beamOf = new Dictionary<string, int>();
        private readonly Dictionary<long, int> _split = new Dictionary<long, int>();

        private readonly List<int[]> _airs = new List<int[]>();
        private readonly Dictionary<string, int> _airOf = new Dictionary<string, int>();
        private readonly Dictionary<int, double[]> _lands = new Dictionary<int, double[]>();

        private readonly Dictionary<int, List<KeyValuePair<int[], double>>[]> _hits = new Dictionary<int, List<KeyValuePair<int[], double>>[]>();
        private readonly Dictionary<ulong, List<KeyValuePair<int, double>>> _flies = new Dictionary<ulong, List<KeyValuePair<int, double>>>();
        private readonly Dictionary<long, KeyValuePair<int, Struck>> _struck = new Dictionary<long, KeyValuePair<int, Struck>>();
        private readonly Dictionary<int, int> _takers = new Dictionary<int, int>();


        internal readonly HashSet<int> Felled = new HashSet<int>();





        internal PelletWalk(Func<Predicate<Unit>, Dictionary<string, double>> chains, Predicate<Unit> bends, List<Unit> people, int n, int tubes, bool passes,
            Func<Unit, int, int, bool, bool, Struck> strike, Func<Unit, Func<Unit, bool>, Unit> shieldOf, Func<Unit, double> critOf, Func<Unit, string> marks)
        {
            _marks = marks;
            _chains = chains; _people = people; _n = n; _tubes = tubes; _wide = n * tubes + 1; _passes = passes; _strike = strike; _shieldOf = shieldOf;
            _crit = new double[people.Count];
            _solid = new bool[people.Count];
            _told = new Told[people.Count];
            for (int i = 0; i < people.Count; i++)
            {
                Unit u = people[i];
                if (bends(u)) _bends |= 1 << i;
                _crit[i] = Math.Max(0, Math.Min(0.99, critOf(u)));
                _solid[i] = marks(u) == null && u.Kit == null && !u.Guarding && Battle.TempOf(u) == 0 && strike(u, 0, n * tubes, true, true).After != null;
                _told[i] = new Told { Got = new double[_wide], Hurt = new double[_wide], Tubes = new Tube[tubes] };
                _looks.Add(new List<Unit>());
                _lookOf.Add(new Dictionary<string, int>());
                LookOf(i, u);
            }
            PelletTally.Walks++;
            Walk();
        }


        internal Dictionary<int, Told> Reached()
        {
            var r = new Dictionary<int, Told>();
            for (int i = 0; i < _people.Count; i++) if (_told[i].Taker > 0) r[_people[i].Id] = _told[i];
            return r;
        }


        private int Muzzle(int down)
        {
            int beam, key = down & _bends;
            if (!_muzzles.TryGetValue(key, out beam))
            {
                var ways = new List<KeyValuePair<int[], double>>();
                foreach (KeyValuePair<string, double> kv in _chains(u => (key >> _people.IndexOf(u) & 1) == 1))
                {
                    string[] ids = kv.Key.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    ways.Add(new KeyValuePair<int[], double>(Array.ConvertAll(ids, x => _people.FindIndex(u => u.Id == int.Parse(x, System.Globalization.CultureInfo.InvariantCulture))), kv.Value));
                }
                _muzzles[key] = beam = BeamOf(ways);
            }
            return Beyond(beam, -1, down);
        }

        private void Walk()
        {
            int all = _people.Count * _wide;
            var start = new Case { Look = new int[_people.Count], P = 1, Got = new double[all], Hurt = new double[all], Calm = new double[2 * _people.Count] };
            for (int i = 0; i < _people.Count; i++) start.Got[i * _wide] = start.Calm[2 * i] = 1;
            var cur = new List<Case> { start };
            for (int t = 0; t < _tubes; t++)
            {
                var loaded = new Dictionary<string, Case>();
                foreach (Case c in cur) Add(loaded, c, c.Look, c.Down, AirOf(new List<int> { Muzzle(c.Down), _n }), 1, new Roll(), t, 0, -1, 0, 0);
                cur = Fold(loaded);
                for (int who = 0; who < _people.Count; who++)
                {
                    _told[who].Tubes[t] = new Tube { Got = new double[_n + 1] };
                    var any = new Tube { Got = new double[_n + 1] };
                    cur = Fold(Turn(cur, t, who, any));
                    if (Array.TrueForAll(_told[who].Tubes[t].Got, p => p == 0)) _told[who].Tubes[t] = any;
                    Whole(_told[who].Tubes[t]);
                }
            }
            foreach (Told f in _told)
            {
                double got = 0, hurt = 0;
                for (int k = 0; k < _wide; k++) { got += f.Got[k]; hurt += f.Hurt[k]; }
                f.Avg = f.Seen > 0 ? f.Avg / f.Seen : got > 0 ? hurt / got : 0;
                f.Sneak += f.Avg;
                for (int k = 0; k < _wide; k++) if (f.Got[k] > 0) f.Hurt[k] /= f.Got[k];
                Whole(f);
            }
        }


        private static void Whole(Tube t)
        {
            double all = 0, hit = 0;
            foreach (double p in t.Got) all += p;
            for (int k = 0; all > 0 && k < t.Got.Length; k++) t.Got[k] /= all;
            foreach (double p in t.By.Values) hit += p;
            foreach (int id in new List<int>(t.By.Keys)) t.By[id] /= hit;
        }

        private static void Put(Dictionary<int, double> by, int id, double p) { double old; by.TryGetValue(id, out old); by[id] = old + p; }




        private int LookOf(int who, Unit g)
        {
            var sb = new System.Text.StringBuilder().Append(g.Hp).Append('|').Append(g.Stamina).Append('|').Append(Battle.TempOf(g));
            if (g.Kit != null) foreach (ArmorPiece p in g.Kit.Pieces) sb.Append('|').Append(p.Dur);
            sb.Append('|').Append(_marks(g));
            string key = sb.ToString();
            int at;
            if (_lookOf[who].TryGetValue(key, out at)) return at;
            _looks[who].Add(g);
            return _lookOf[who][key] = _looks[who].Count - 1;
        }


        private int Taker(int who, int down)
        {
            int at, key = down << 5 | who;
            if (_takers.TryGetValue(key, out at)) return at;
            Unit g = _shieldOf(_people[who], u => (down >> _people.IndexOf(u) & 1) == 1);
            return _takers[key] = g == null ? who : _people.IndexOf(g);
        }

        private KeyValuePair<int, Struck> Strike(int who, int look, int tube, int k, bool crit, bool own)
        {
            long key = (((long)who << 20 | (long)look) << 8 | (long)k) << 7 | (long)tube << 2 | (crit ? 2L : 0L) | (own ? 1L : 0L);
            KeyValuePair<int, Struck> r;
            if (_struck.TryGetValue(key, out r)) return r;
            Struck s = _strike(_looks[who][look], tube, k, crit, own);
            return _struck[key] = new KeyValuePair<int, Struck>(s.After == null ? Fallen : _solid[who] ? look : LookOf(who, s.After), s);
        }


        private static bool Downs(KeyValuePair<int, Struck> s) { return s.Key == Fallen && !s.Value.Holds; }



        private int BeamOf(List<KeyValuePair<int[], double>> ways)
        {
            var sum = new SortedDictionary<string, KeyValuePair<int[], double>>(StringComparer.Ordinal);
            foreach (KeyValuePair<int[], double> w in ways)
            {
                string k = string.Join(",", w.Key);
                KeyValuePair<int[], double> old;
                sum[k] = new KeyValuePair<int[], double>(w.Key, w.Value + (sum.TryGetValue(k, out old) ? old.Value : 0));
            }
            var sb = new System.Text.StringBuilder();
            foreach (KeyValuePair<string, KeyValuePair<int[], double>> kv in sum)
                sb.Append(kv.Key).Append(':').Append(Math.Round(kv.Value.Value, 12).ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
            string key = sb.ToString();
            int id;
            if (_beamOf.TryGetValue(key, out id)) return id;
            var beam = new Beam { Ways = new List<KeyValuePair<int[], double>>(sum.Values), Lands = new double[_people.Count] };
            foreach (KeyValuePair<int[], double> w in beam.Ways) beam.Lands[w.Key[0]] = Math.Min(1, beam.Lands[w.Key[0]] + w.Value);
            _beams.Add(beam);
            return _beamOf[key] = _beams.Count - 1;
        }


        private int Missed(int beam, int who)
        {
            long key = (long)beam << 40 | (long)who << 34;
            int r;
            if (_split.TryGetValue(key, out r)) return r;
            double rest = 1 - _beams[beam].Lands[who];
            var ways = new List<KeyValuePair<int[], double>>();
            foreach (KeyValuePair<int[], double> w in _beams[beam].Ways) if (w.Key[0] != who && rest > 1e-12) ways.Add(new KeyValuePair<int[], double>(w.Key, w.Value / rest));
            return _split[key] = BeamOf(ways);
        }


        private int Beyond(int beam, int who, int down)
        {
            long key = (long)beam << 40 | (long)(who + 1) << 34 | (long)(uint)down << 1 | 1L;
            int r;
            if (_split.TryGetValue(key, out r)) return r;
            var ways = new List<KeyValuePair<int[], double>>();
            foreach (KeyValuePair<int[], double> w in _beams[beam].Ways)
            {
                if (who >= 0 && w.Key[0] != who) continue;
                int at = who < 0 ? 0 : 1;
                while (at < w.Key.Length && (down >> w.Key[at] & 1) == 1) at++;
                if (at >= w.Key.Length || w.Key[at] < who) continue;
                var left = new int[w.Key.Length - at];
                Array.Copy(w.Key, at, left, 0, left.Length);
                ways.Add(new KeyValuePair<int[], double>(left, who < 0 ? w.Value : w.Value / _beams[beam].Lands[who]));
            }
            return _split[key] = BeamOf(ways);
        }


        private int AirOf(List<int> air)
        {
            var sum = new SortedDictionary<int, int>();
            for (int i = 0; i < air.Count; i += 2)
            {
                if (_beams[air[i]].Ways.Count == 0) continue;
                int n;
                sum.TryGetValue(air[i], out n);
                sum[air[i]] = n + air[i + 1];
            }
            var pack = new List<int>();
            foreach (KeyValuePair<int, int> kv in sum) { pack.Add(kv.Key); pack.Add(kv.Value); }
            string key = string.Join(",", pack);
            int id;
            if (_airOf.TryGetValue(key, out id)) return id;
            _airs.Add(pack.ToArray());
            return _airOf[key] = _airs.Count - 1;
        }


        private int InAir(int air)
        {
            int n = 0;
            for (int i = 1; i < _airs[air].Length; i += 2) n += _airs[air][i];
            return n;
        }


        private double[] Lands(int air, int who)
        {
            double[] pk;
            if (_lands.TryGetValue(air << 5 | who, out pk)) return pk;
            pk = new double[_n + 1];
            List<KeyValuePair<int[], double>>[] by = Hits(air, who);
            for (int k = 0; k <= _n; k++) foreach (KeyValuePair<int[], double> h in by[k]) pk[k] += h.Value;
            return _lands[air << 5 | who] = pk;
        }

        private List<KeyValuePair<int[], double>>[] Hits(int air, int who)
        {
            List<KeyValuePair<int[], double>>[] by;
            if (_hits.TryGetValue(air << 5 | who, out by)) return by;
            by = new List<KeyValuePair<int[], double>>[_n + 1];
            for (int k = 0; k <= _n; k++) by[k] = new List<KeyValuePair<int[], double>>();
            PelletTally.Pairs++;
            Each(_airs[air], who, 0, new int[_airs[air].Length / 2], 1, 0, (hits, p, k) => by[k].Add(new KeyValuePair<int[], double>((int[])hits.Clone(), p)));
            return _hits[air << 5 | who] = by;
        }


        private List<KeyValuePair<int, double>> Flies(int air, int who, int k, int past, int down)
        {
            ulong key = (ulong)air << 44 | (ulong)who << 39 | (ulong)k << 33 | (ulong)past << 27 | (uint)down;
            List<KeyValuePair<int, double>> r;
            if (_flies.TryGetValue(key, out r)) return r;
            int[] a = _airs[air];
            var sum = new Dictionary<int, double>();
            foreach (KeyValuePair<int[], double> h in Hits(air, who)[k])
            {
                int[] hits = h.Key;
                var left = new List<int>();
                for (int b = 0; b < hits.Length; b++) if (a[2 * b + 1] > hits[b]) { left.Add(Missed(a[2 * b], who)); left.Add(a[2 * b + 1] - hits[b]); }
                Draw(a, who, hits, 0, past, down, left, h.Value / Battle.Binom(k, past), (to, w) => Put(sum, AirOf(to), w));
            }
            return _flies[key] = new List<KeyValuePair<int, double>>(sum);
        }


        private void Each(int[] air, int who, int at, int[] hits, double p, int k, Action<int[], double, int> then)
        {
            if (at == 0) PelletTally.Enumerations++;
            if (at >= hits.Length) { then(hits, p, k); return; }
            double q = _beams[air[2 * at]].Lands[who];
            int n = air[2 * at + 1];
            for (int h = 0; h <= n; h++)
            {
                double b = p * Battle.Binom(n, h) * Math.Pow(q, h) * Math.Pow(1 - q, n - h);
                if (b <= 0) continue;
                hits[at] = h;
                Each(air, who, at + 1, hits, b, k + h, then);
            }
        }

        private void Draw(int[] air, int who, int[] hits, int b, int past, int down, List<int> left, double w, Action<List<int>, double> then)
        {
            if (past == 0) { then(left, w); return; }
            if (b >= hits.Length) return;
            for (int m = Math.Min(past, hits[b]); m >= 0; m--)
            {
                List<int> more = left;
                if (m > 0) more = new List<int>(left) { Beyond(air[2 * b], who, down), m };
                Draw(air, who, hits, b + 1, past - m, down, more, w * Battle.Binom(hits[b], m), then);
            }
        }




        private Dictionary<string, Case> Turn(List<Case> cur, int tube, int who, Tube any)
        {
            var next = new Dictionary<string, Case>();
            Told told = _told[who];
            foreach (Case c in cur)
            {
                bool gone = c.Look[who] == Fallen;
                int taker = gone ? who : Taker(who, c.Down);
                double fresh = c.Got[who * _wide];
                double[] pk = Lands(c.Air, who);
                for (int k = 0; k < pk.Length; k++)
                {
                    if (pk[k] * c.P < Rare) continue;
                    told.Tubes[tube].Got[gone ? 0 : k] += pk[k] * fresh;
                    any.Got[gone ? 0 : k] += pk[k] * c.P;
                    if (k > 0 && !gone) Put(any.By, _people[taker].Id, pk[k] * c.P);
                    if (gone || k == 0) { Go(next, c, c.Look, c.Down, who, k, _passes ? k : 0, 1, new Roll(), tube, 0, 0); continue; }
                    Put(told.By, _people[taker].Id, pk[k] * fresh);
                    Put(told.Tubes[tube].By, _people[taker].Id, pk[k] * fresh);
                    int of = 0;
                    for (int i = 0; i < _people.Count; i++) if (i == taker || c.Look[i] != Fallen && Taker(i, c.Down) == taker) of |= 1 << i;
                    for (int i = 0; i < 2; i++)
                    {
                        bool crit = i == 1;
                        double w = crit ? _crit[taker] : 1 - _crit[taker];
                        if (w * pk[k] * c.P < Rare) continue;
                        KeyValuePair<int, Struck> s = Strike(taker, c.Look[taker], tube, k, crit, taker == who);
                        if (!crit) told.Sneak += pk[k] * c.Calm[2 * who] * (s.Value.Sneak - s.Value.Shown);
                        int past = 0, down = c.Down;
                        int[] look = c.Look;
                        if (s.Key != look[taker]) { look = (int[])look.Clone(); look[taker] = s.Key; }
                        if (s.Key == Fallen) down |= 1 << taker;
                        if (s.Key == Fallen && taker == who && _passes)
                            for (int j = 1; j < k && past == 0; j++) if (Downs(Strike(who, c.Look[who], tube, j, crit, true))) past = k - j;

                        if (s.Key == Fallen && _passes && (past > 0 || tube < _tubes - 1 || taker > who && InAir(c.Air) > k)) Felled.Add(_people[taker].Id);
                        Go(next, c, look, down, who, k, past, w, new Roll { Of = of, Back = crit ? 0 : 1 / w }, tube, k, s.Value.Shown);
                    }
                }
            }
            return next;
        }


        private void Go(Dictionary<string, Case> next, Case c, int[] look, int down, int who, int k, int past, double p, Roll roll, int tube, int got, int hurt)
        {
            bool last = tube == _tubes - 1;
            if (last)
            {
                Told f = _told[who];
                double w = p * Lands(c.Air, who)[k];
                for (int g = got, m = who * _wide; g < _wide; g++, m++) { f.Got[g] += w * c.Got[m]; f.Hurt[g] += w * (c.Hurt[m] + hurt * c.Got[m]); }
                double calm = (roll.Of >> who & 1) == 1 ? w * roll.Back : w;
                f.Seen += calm * c.Calm[2 * who]; f.Avg += calm * (c.Calm[2 * who + 1] + hurt * c.Calm[2 * who]);
                if (who == _people.Count - 1) return;
            }
            foreach (KeyValuePair<int, double> to in Flies(c.Air, who, k, past, down)) Add(next, c, look, down, to.Key, p * to.Value, roll, tube, last ? who + 1 : 0, who, got, hurt);
        }


        private void Add(Dictionary<string, Case> to, Case c, int[] look, int down, int air, double w, Roll roll, int tube, int from, int who, int got, int hurt)
        {
            var key = new char[look.Length + 2];
            for (int i = 0; i < look.Length; i++) key[i] = (char)(look[i] + 1);
            key[look.Length] = (char)air;
            key[look.Length + 1] = (char)(air >> 16);
            Case d;
            string s = new string(key);
            if (!to.TryGetValue(s, out d)) to[s] = d = new Case { Look = look, Down = down, Air = air, Got = new double[c.Got.Length], Hurt = new double[c.Got.Length], Calm = new double[c.Calm.Length] };
            d.P += w * c.P;
            int top = Math.Min(_wide, _n * (tube + 1) + 1);
            for (int i = from; i < _people.Count; i++)
            {
                int up = i == who ? got : 0;
                double calm = (roll.Of >> i & 1) == 1 ? w * roll.Back : w;
                d.Calm[2 * i] += calm * c.Calm[2 * i];
                d.Calm[2 * i + 1] += calm * (c.Calm[2 * i + 1] + (up > 0 ? hurt * c.Calm[2 * i] : 0));
                for (int m = i * _wide, end = m + top - up; m < end; m++)
                {
                    if (c.Got[m] == 0) continue;
                    d.Got[m + up] += w * c.Got[m];
                    d.Hurt[m + up] += w * (c.Hurt[m] + (up > 0 ? hurt * c.Got[m] : 0));
                }
            }
        }


        private List<Case> Fold(Dictionary<string, Case> cases)
        {
            if (cases.Count <= Most) return new List<Case>(cases.Values);

            var all = new List<Case>(cases.Values);
            all.Sort((a, b) => a.P.CompareTo(b.P));
            int skip = 0;
            for (double lost = 0; skip < all.Count - Most && (lost += all[skip].P) < Crumbs;) skip++;
            all.RemoveRange(0, skip);
            if (all.Count <= Most) return all;
            var groups = new Dictionary<long, List<KeyValuePair<int, Case>>>();
            foreach (Case c in all)
            {
                int hp = 0;
                for (int i = 0; i < c.Look.Length; i++) if (c.Look[i] != Fallen) hp += _looks[i][c.Look[i]].Hp;
                long key = (long)c.Down << 32 | (uint)c.Air;
                List<KeyValuePair<int, Case>> l;
                if (!groups.TryGetValue(key, out l)) groups[key] = l = new List<KeyValuePair<int, Case>>();
                l.Add(new KeyValuePair<int, Case>(hp, c));
            }
            var kept = new List<Case>();
            foreach (List<KeyValuePair<int, Case>> l in groups.Values)
            {
                l.Sort((a, b) => a.Key.CompareTo(b.Key));
                for (int i = 0; i < l.Count;)
                {
                    Case best = l[i].Value;
                    double p = 0;
                    int j = i;
                    for (; j < l.Count && (j == i || p + l[j].Value.P <= 1.0 / Most); j++) { p += l[j].Value.P; if (l[j].Value.P > best.P) best = l[j].Value; }
                    for (int m = i; m < j; m++)
                    {
                        Case c = l[m].Value;
                        if (c == best) continue;
                        best.P += c.P;
                        for (int g = 0; g < c.Got.Length; g++) { best.Got[g] += c.Got[g]; best.Hurt[g] += c.Hurt[g]; }
                        for (int g = 0; g < c.Calm.Length; g++) best.Calm[g] += c.Calm[g];
                    }
                    kept.Add(best);
                    i = j;
                }
            }
            return kept;
        }
    }
}
