using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    internal sealed partial class PelletWalk
    {

        static partial void TallyWalk();
        static partial void TallyPair();
        static partial void TallyEnumeration();

        private const int Fallen = -1;

        private const int Most = 300;


        private const double Rare = 1e-8, Crumbs = 1e-3;


        internal struct Struck
        {
            public Unit After;
            public int Shown, Sneak;

            public int Lost;

            public bool Holds;
        }


        internal class Tube
        {
            public double[] Got;
            public readonly Dictionary<int, double> By = new Dictionary<int, double>();


            public int? Taker { get { int? id = null; double p = 0; foreach (KeyValuePair<int, double> kv in By) if (kv.Value > p + 1e-9) { id = kv.Key; p = kv.Value; } return id; } }
        }



        internal sealed class Told : Tube
        {
            public double[] Hurt;
            public double Avg, Sneak;
            internal double Seen;
            public Tube[] Tubes;

            public List<KeyValuePair<int, Landing>>[] Fell;
        }



        internal sealed class Landing { public double[] All, Got; public double Hurt; }


        private sealed class Beam
        {
            public List<KeyValuePair<int[], double>> Ways;
            public double[] Lands;

            public bool Past;
        }

        private sealed class Case
        {

            public int[] Look;

            public int Down, Air;
            public double P;

            public double[] Got, Hurt;

            public double[] Calm;

            public double[] Clean;
        }


        private struct Part
        {
            public int Front, Back;
            public double P;
            public List<KeyValuePair<int[], double>> Hits;
        }


        private struct Fall
        {
            public double W;
            public int[] Look;
            public int Down, Shown, Sneak, Past;

            public double[] Back;
        }

        private static double Calm(double[] back, int i, double w) { return back != null ? w * back[i] : w; }


        private sealed class Gone
        {

            public bool[] Has;

            public readonly Dictionary<int, int> Then = new Dictionary<int, int>();

            public readonly Dictionary<long, int> Beyond = new Dictionary<long, int>();
            public readonly Dictionary<long, List<KeyValuePair<int, double>>> Flies = new Dictionary<long, List<KeyValuePair<int, double>>>();
        }

        private readonly Func<Unit, int, int, bool, bool, Struck> _strike;
        private readonly Func<Unit, string> _marks;
        private readonly Func<Unit, Func<Unit, bool>, bool, Unit> _shieldOf;
        private readonly bool _passes, _apart, _each;
        private readonly int _n, _tubes, _wide;
        private readonly Func<Predicate<Unit>, Dictionary<string, double>> _chains;

        private readonly bool[] _bends;

        private readonly List<Gone> _gones = new List<Gone>();
        private readonly Dictionary<string, int> _goneOf = new Dictionary<string, int>();
        private readonly Dictionary<int, int> _muzzles = new Dictionary<int, int>();
        private readonly List<Unit> _people;
        private readonly double[] _crit;

        private readonly bool[] _solid;
        private readonly Told[] _told;

        internal readonly Dictionary<int, double> Lost = new Dictionary<int, double>();
        private readonly List<List<Unit>> _looks = new List<List<Unit>>();

        private readonly Dictionary<string, Case> _end = new Dictionary<string, Case>();
        private readonly List<Dictionary<string, int>> _lookOf = new List<Dictionary<string, int>>();
        private readonly List<Beam> _beams = new List<Beam>();
        private readonly Dictionary<string, int> _beamOf = new Dictionary<string, int>();
        private readonly Dictionary<long, int> _missed = new Dictionary<long, int>();

        private readonly List<int[]> _airs = new List<int[]>();
        private readonly Dictionary<string, int> _airOf = new Dictionary<string, int>();
        private readonly Dictionary<long, double[]> _lands = new Dictionary<long, double[]>();

        private readonly Dictionary<long, List<KeyValuePair<int[], double>>[]> _hits = new Dictionary<long, List<KeyValuePair<int[], double>>[]>();
        private readonly Dictionary<long, KeyValuePair<int, Struck>> _struck = new Dictionary<long, KeyValuePair<int, Struck>>();
        private readonly Dictionary<long, int> _takers = new Dictionary<long, int>();


        internal readonly HashSet<int> Felled = new HashSet<int>();







        internal PelletWalk(Func<Predicate<Unit>, Dictionary<string, double>> chains, Predicate<Unit> bends, List<Unit> people, int n, int tubes, bool passes,
            Func<Unit, int, int, bool, bool, Struck> strike, Func<Unit, Func<Unit, bool>, bool, Unit> shieldOf, Func<Unit, double> critOf, Func<Unit, string> marks, bool apart = false, bool each = false, Ghosts after = null)
        {
            _marks = marks; _apart = apart; _each = each;
            _chains = chains; _people = people; _n = n; _tubes = tubes; _wide = n * tubes + 1; _passes = passes; _strike = strike; _shieldOf = shieldOf;
            _crit = new double[people.Count];
            _solid = new bool[people.Count];
            _told = new Told[people.Count];
            _bends = new bool[people.Count];
            GoneOf(new bool[people.Count]);
            for (int i = 0; i < people.Count; i++)
            {
                Unit u = people[i];
                _bends[i] = bends(u);
                _crit[i] = Math.Max(0, Math.Min(0.99, critOf(u)));
                Unit now = after != null ? after.Of(u).Clone() : u;
                if (now.Hp <= 0 && !after.SameAct) now = u;
                _solid[i] = after == null && marks(u) == null && u.Kit == null && !u.Guarding && Battle.TempOf(u) == 0 && strike(u, 0, n * tubes, true, true).After != null;
                _told[i] = new Told { Got = new double[_wide], Hurt = new double[_wide], Tubes = new Tube[tubes], Fell = new List<KeyValuePair<int, Landing>>[tubes] };
                _looks.Add(new List<Unit>());
                _lookOf.Add(new Dictionary<string, int>());
                LookOf(i, now);
            }
            TallyWalk();
            Walk(after);
        }


        internal Dictionary<int, Told> Reached()
        {
            var r = new Dictionary<int, Told>();
            for (int i = 0; i < _people.Count; i++) if (_told[i].Taker.HasValue) r[_people[i].Id] = _told[i];
            return r;
        }

        private int GoneOf(bool[] has)
        {
            var key = new char[has.Length];
            for (int i = 0; i < has.Length; i++) key[i] = has[i] ? '1' : '0';
            string s = new string(key);
            int id;
            if (_goneOf.TryGetValue(s, out id)) return id;
            _gones.Add(new Gone { Has = has });
            return _goneOf[s] = _gones.Count - 1;
        }


        private int With(int down, int who)
        {
            Gone g = _gones[down];
            if (g.Has[who]) return down;
            int id;
            if (g.Then.TryGetValue(who, out id)) return id;
            var has = (bool[])g.Has.Clone();
            has[who] = true;
            return g.Then[who] = GoneOf(has);
        }


        private bool Fell(int down, Unit u)
        {
            int i = _people.IndexOf(u);
            return i >= 0 && _gones[down].Has[i];
        }


        private int Muzzle(int down)
        {
            int beam, key = 0;
            for (int i = 0; i < _people.Count; i++) if (_bends[i] && _gones[down].Has[i]) key = With(key, i);
            if (!_muzzles.TryGetValue(key, out beam))
            {
                var ways = new List<KeyValuePair<int[], double>>();
                foreach (KeyValuePair<string, double> kv in _chains(u => Fell(key, u)))
                {
                    string[] ids = kv.Key.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    ways.Add(new KeyValuePair<int[], double>(Array.ConvertAll(ids, x => _people.FindIndex(u => u.Id == int.Parse(x, System.Globalization.CultureInfo.InvariantCulture))), kv.Value));
                }
                _muzzles[key] = beam = BeamOf(ways, false);
            }
            return Beyond(beam, -1, down);
        }


        private Case Start(PelletWalk before, Case was, Ghosts after)
        {
            var c = new Case { Look = new int[_people.Count], P = was != null ? was.P : 1, Got = new double[_people.Count * _wide], Hurt = new double[_people.Count * _wide], Calm = new double[2 * _people.Count], Clean = new double[_people.Count] };
            for (int i = 0; i < _people.Count; i++)
            {
                c.Got[i * _wide] = c.Calm[2 * i] = c.Clean[i] = c.P;
                int j = was == null ? -1 : before._people.FindIndex(u => u.Id == _people[i].Id);
                if (j >= 0) c.Look[i] = was.Look[j] == Fallen ? Fallen : LookOf(i, before._looks[j][was.Look[j]]);
                else if (after != null && _looks[i][0].Hp <= 0) c.Look[i] = Fallen;
                if (c.Look[i] == Fallen) c.Down = With(c.Down, i);
            }
            return c;
        }

        private void Walk(Ghosts after)
        {
            PelletWalk before = after != null ? after.Pellets : null;
            var cur = new List<Case>();
            if (before == null || before._end.Count == 0) cur.Add(Start(null, null, after));
            else foreach (Case was in before.Fold(before._end)) cur.Add(Start(before, was, after));
            for (int t = 0; t < _tubes; t++)
            {
                var loaded = new Dictionary<string, Case>();
                foreach (Case c in cur) Add(loaded, c, c.Look, c.Down, AirOf(new List<int> { Muzzle(c.Down), _n }), 1, null, t, 0, -1, 0, 0, -1, -1);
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


        private int Taker(int who, int down, bool past = false)
        {
            int at;
            long key = (long)down << 32 | (uint)(who << 1 | (past ? 1 : 0));
            if (_takers.TryGetValue(key, out at)) return at;
            Unit g = _shieldOf(_people[who], u => Fell(down, u), past);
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



        private int BeamOf(List<KeyValuePair<int[], double>> ways, bool past)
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
            string key = past ? "+" + sb : sb.ToString();
            int id;
            if (_beamOf.TryGetValue(key, out id)) return id;
            var beam = new Beam { Past = past, Ways = new List<KeyValuePair<int[], double>>(sum.Values), Lands = new double[_people.Count] };
            foreach (KeyValuePair<int[], double> w in beam.Ways) beam.Lands[w.Key[0]] = Math.Min(1, beam.Lands[w.Key[0]] + w.Value);
            _beams.Add(beam);
            return _beamOf[key] = _beams.Count - 1;
        }


        private int Missed(int beam, int who)
        {
            long key = (long)beam << 32 | (uint)who;
            int r;
            if (_missed.TryGetValue(key, out r)) return r;
            double rest = 1 - _beams[beam].Lands[who];
            var ways = new List<KeyValuePair<int[], double>>();
            foreach (KeyValuePair<int[], double> w in _beams[beam].Ways) if (w.Key[0] != who && rest > 1e-12) ways.Add(new KeyValuePair<int[], double>(w.Key, w.Value / rest));
            return _missed[key] = BeamOf(ways, _beams[beam].Past);
        }


        private int Beyond(int beam, int who, int down)
        {
            long key = (long)beam << 32 | (uint)(who + 1);
            Gone gone = _gones[down];
            int r;
            if (gone.Beyond.TryGetValue(key, out r)) return r;
            var ways = new List<KeyValuePair<int[], double>>();
            foreach (KeyValuePair<int[], double> w in _beams[beam].Ways)
            {
                if (who >= 0 && w.Key[0] != who) continue;
                int at = who < 0 ? 0 : 1;
                while (at < w.Key.Length && gone.Has[w.Key[at]]) at++;
                if (at >= w.Key.Length || w.Key[at] < who) continue;
                var left = new int[w.Key.Length - at];
                Array.Copy(w.Key, at, left, 0, left.Length);
                ways.Add(new KeyValuePair<int[], double>(left, who < 0 ? w.Value : w.Value / _beams[beam].Lands[who]));
            }
            return gone.Beyond[key] = BeamOf(ways, who >= 0 && _apart);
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
            long key = (long)air << 32 | (uint)who;
            if (_lands.TryGetValue(key, out pk)) return pk;
            pk = new double[_n + 1];
            List<KeyValuePair<int[], double>>[] by = Hits(air, who);
            for (int k = 0; k <= _n; k++) foreach (KeyValuePair<int[], double> h in by[k]) pk[k] += h.Value;
            return _lands[key] = pk;
        }

        private List<KeyValuePair<int[], double>>[] Hits(int air, int who)
        {
            List<KeyValuePair<int[], double>>[] by;
            long key = (long)air << 32 | (uint)who;
            if (_hits.TryGetValue(key, out by)) return by;
            by = new List<KeyValuePair<int[], double>>[_n + 1];
            for (int k = 0; k <= _n; k++) by[k] = new List<KeyValuePair<int[], double>>();
            TallyPair();
            Each(_airs[air], who, 0, new int[_airs[air].Length / 2], 1, 0, (hits, p, k) => by[k].Add(new KeyValuePair<int[], double>((int[])hits.Clone(), p)));
            return _hits[key] = by;
        }


        private List<KeyValuePair<int, double>> Flies(int air, int who, int k, int past, int down)
        {
            long key = (long)air << 32 | (long)who << 12 | (long)k << 6 | (long)past;
            Gone gone = _gones[down];
            List<KeyValuePair<int, double>> r;
            if (gone.Flies.TryGetValue(key, out r)) return r;
            return gone.Flies[key] = FlyOn(air, who, Hits(air, who)[k], k, past, down, null);
        }


        private List<KeyValuePair<int, double>> FlyOn(int air, int who, List<KeyValuePair<int[], double>> landed, int from, int past, int down, bool? only)
        {
            int[] a = _airs[air];
            var sum = new Dictionary<int, double>();
            foreach (KeyValuePair<int[], double> h in landed)
            {
                int[] hits = h.Key;
                var left = new List<int>();
                for (int b = 0; b < hits.Length; b++) if (a[2 * b + 1] > hits[b]) { left.Add(Missed(a[2 * b], who)); left.Add(a[2 * b + 1] - hits[b]); }
                if (only != null)
                {
                    hits = (int[])hits.Clone();
                    for (int b = 0; b < hits.Length; b++) if (_beams[a[2 * b]].Past != only) hits[b] = 0;
                }
                Draw(a, who, hits, 0, past, down, left, h.Value / Battle.Binom(from, past), (to, w) => Put(sum, AirOf(to), w));
            }
            return new List<KeyValuePair<int, double>>(sum);
        }


        private void Each(int[] air, int who, int at, int[] hits, double p, int k, Action<int[], double, int> then)
        {
            if (at == 0) TallyEnumeration();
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
            var fell = told.Fell[tube] = new List<KeyValuePair<int, Landing>>();
            double stood = 0;
            foreach (Case c in cur)
            {
                bool gone = c.Look[who] == Fallen;
                if (!gone) stood += c.P;
                int front = gone ? who : Taker(who, c.Down), back = gone || !_apart ? front : Taker(who, c.Down, true);
                double fresh = c.Got[who * _wide];
                foreach (Part part in back == front ? Together(c.Air, who) : Apart(c.Air, who))
                {
                    double pk = part.P;
                    int k = part.Front + part.Back;
                    if (pk * c.P < Rare) continue;
                    told.Tubes[tube].Got[gone ? 0 : k] += pk * fresh;
                    any.Got[gone ? 0 : k] += pk * c.P;
                    if (gone || k == 0) { Go(next, c, c.Look, c.Down, who, part, null, _passes ? k : 0, 1, null, tube, 0, 0, -1, -1); continue; }
                    foreach (int taker in back == front ? new[] { front } : new[] { front, back })
                    {
                        int on = taker == front ? part.Front : part.Back;
                        if (on == 0) continue;
                        double share = on == k ? pk : pk * on / k;
                        Put(any.By, _people[taker].Id, share * c.P);
                        Put(told.By, _people[taker].Id, share * fresh);
                        Put(told.Tubes[tube].By, _people[taker].Id, share * fresh);
                    }
                    int hitA = part.Front > 0 ? front : -1, hitB = part.Back > 0 ? back : -1;
                    Landing one = Into(fell, hitA), two = Into(fell, hitB);
                    if (one != null) { one.All[part.Front] += pk * c.P; one.Got[part.Front] += pk * c.Clean[front]; }
                    if (two != null) { two.All[part.Back] += pk * c.P; two.Got[part.Back] += pk * c.Clean[back]; }
                    foreach (Fall f in Falls(c, c.Look, c.Down, who, front, part.Front, tube, pk * c.P))
                    {
                        told.Sneak += pk * c.Calm[2 * who] * f.Sneak;
                        if (one != null) one.Hurt += pk * c.P * f.W * f.Shown;
                        if (part.Back == 0) { Go(next, c, f.Look, f.Down, who, part, back == front ? (bool?)null : false, f.Past, f.W, f.Back, tube, k, f.Shown, hitA, hitB); continue; }
                        foreach (Fall g in Falls(c, f.Look, f.Down, who, back, part.Back, tube, pk * c.P * f.W))
                        {
                            if (two != null) two.Hurt += pk * c.P * f.W * g.W * g.Shown;
                            double[] both = g.Back;
                            if (f.Back != null) for (int i = 0; i < both.Length; i++) both[i] *= f.Back[i];
                            Go(next, c, g.Look, g.Down, who, part, front == who ? false : true, front == who ? f.Past : g.Past, f.W * g.W, both, tube, k, f.Shown + g.Shown, hitA, hitB);
                        }
                    }
                }
            }
            foreach (KeyValuePair<int, Landing> f in fell)
            {
                int on = _people.FindIndex(u => u.Id == f.Key);
                double clean = 0;
                foreach (Case c in cur) clean += c.Clean[on];
                f.Value.Hurt /= stood;
                Rest(f.Value.All, stood);
                if (clean > 1e-9) Rest(f.Value.Got, clean); else f.Value.Got = f.Value.All;
            }
            return next;
        }


        private Landing Into(List<KeyValuePair<int, Landing>> fell, int on)
        {
            if (!_each || on < 0) return null;
            int id = _people[on].Id, at = fell.FindIndex(f => f.Key == id);
            if (at >= 0) return fell[at].Value;
            fell.Add(new KeyValuePair<int, Landing>(id, new Landing { All = new double[_n + 1], Got = new double[_n + 1] }));
            return fell[fell.Count - 1].Value;
        }


        private static void Rest(double[] pk, double all)
        {
            double hit = 0;
            for (int k = 1; k < pk.Length; k++) hit += pk[k] /= all;
            pk[0] = Math.Max(0, 1 - hit);
        }


        private List<Part> Together(int air, int who)
        {
            double[] pk = Lands(air, who);
            var l = new List<Part>(pk.Length);
            for (int k = 0; k < pk.Length; k++) l.Add(new Part { Front = k, P = pk[k] });
            return l;
        }


        private List<Part> Apart(int air, int who)
        {
            int[] a = _airs[air];
            var at = new Dictionary<int, int>();
            var l = new List<Part>();
            List<KeyValuePair<int[], double>>[] by = Hits(air, who);
            for (int k = 0; k <= _n; k++)
                foreach (KeyValuePair<int[], double> h in by[k])
                {
                    int past = 0, i;
                    for (int b = 0; b < h.Key.Length; b++) if (_beams[a[2 * b]].Past) past += h.Key[b];
                    if (!at.TryGetValue(k << 6 | past, out i)) { at[k << 6 | past] = i = l.Count; l.Add(new Part { Front = k - past, Back = past, Hits = new List<KeyValuePair<int[], double>>() }); }
                    Part p = l[i];
                    p.P += h.Value;
                    p.Hits.Add(h);
                    l[i] = p;
                }
            return l;
        }


        private List<Fall> Falls(Case c, int[] was, int wasDown, int who, int taker, int k, int tube, double reach)
        {
            var l = new List<Fall>(2);
            if (k == 0) { l.Add(new Fall { W = 1, Look = was, Down = wasDown }); return l; }
            Put(Lost, _people[taker].Id, reach * Strike(taker, was[taker], tube, k, false, taker == who).Value.Lost);
            var of = new bool[_people.Count];
            for (int i = 0; i < _people.Count; i++) of[i] = i == taker || c.Look[i] != Fallen && (Taker(i, c.Down) == taker || _apart && Taker(i, c.Down, true) == taker);
            for (int i = 0; i < 2; i++)
            {
                bool crit = i == 1;
                double w = crit ? _crit[taker] : 1 - _crit[taker];
                if (w * reach < Rare) continue;
                KeyValuePair<int, Struck> s = Strike(taker, was[taker], tube, k, crit, taker == who);
                int past = 0, down = wasDown;
                int[] look = was;
                if (s.Key != look[taker]) { look = (int[])look.Clone(); look[taker] = s.Key; }
                if (s.Key == Fallen) down = With(down, taker);
                if (s.Key == Fallen && taker == who && _passes)
                    for (int j = 1; j < k && past == 0; j++) if (Downs(Strike(who, was[who], tube, j, crit, true))) past = k - j;

                if (s.Key == Fallen && _passes && (past > 0 || tube < _tubes - 1 || taker > who && InAir(c.Air) > k)) Felled.Add(_people[taker].Id);
                l.Add(new Fall { W = w, Look = look, Down = down, Shown = s.Value.Shown, Sneak = crit ? 0 : s.Value.Sneak - s.Value.Shown, Past = past, Back = Array.ConvertAll(of, x => x ? crit ? 0 : 1 / w : 1.0) });
            }
            return l;
        }


        private void Go(Dictionary<string, Case> next, Case c, int[] look, int down, int who, Part part, bool? only, int past, double p, double[] roll, int tube, int got, int hurt, int hitA, int hitB)
        {
            bool last = tube == _tubes - 1;
            if (last)
            {
                Told f = _told[who];
                double w = p * part.P;
                for (int g = got, m = who * _wide; g < _wide; g++, m++) { f.Got[g] += w * c.Got[m]; f.Hurt[g] += w * (c.Hurt[m] + hurt * c.Got[m]); }
                double calm = Calm(roll, who, w);
                f.Seen += calm * c.Calm[2 * who]; f.Avg += calm * (c.Calm[2 * who + 1] + hurt * c.Calm[2 * who]);
                if (who == _people.Count - 1) { Ended(look, down, w * c.P); return; }
            }
            List<KeyValuePair<int, double>> flies = only == null ? Flies(c.Air, who, part.Front, past, down) : FlyOn(c.Air, who, part.Hits, only.Value ? part.Back : part.Front, past, down, only);
            foreach (KeyValuePair<int, double> to in flies) Add(next, c, look, down, to.Key, p * to.Value, roll, tube, last ? who + 1 : 0, who, got, hurt, hitA, hitB);
        }


        private void Ended(int[] look, int down, double p)
        {
            var key = new char[look.Length];
            for (int i = 0; i < look.Length; i++) key[i] = (char)(look[i] + 1);
            string s = new string(key);
            Case d;
            if (!_end.TryGetValue(s, out d)) _end[s] = d = new Case { Look = look, Down = down, Got = new double[0], Hurt = new double[0], Calm = new double[0], Clean = new double[0] };
            d.P += p;
        }


        private void Add(Dictionary<string, Case> to, Case c, int[] look, int down, int air, double w, double[] roll, int tube, int from, int who, int got, int hurt, int hitA, int hitB)
        {
            var key = new char[look.Length + 2];
            for (int i = 0; i < look.Length; i++) key[i] = (char)(look[i] + 1);
            key[look.Length] = (char)air;
            key[look.Length + 1] = (char)(air >> 16);
            Case d;
            string s = new string(key);
            if (!to.TryGetValue(s, out d)) to[s] = d = new Case { Look = look, Down = down, Air = air, Got = new double[c.Got.Length], Hurt = new double[c.Got.Length], Calm = new double[c.Calm.Length], Clean = new double[look.Length] };
            d.P += w * c.P;
            if (_each) for (int i = 0; i < look.Length; i++) if (i != hitA && i != hitB) d.Clean[i] += w * c.Clean[i];
            int top = Math.Min(_wide, _n * (tube + 1) + 1);
            for (int i = from; i < _people.Count; i++)
            {
                int up = i == who ? got : 0;
                double calm = Calm(roll, i, w);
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
                        for (int g = 0; g < c.Clean.Length; g++) best.Clean[g] += c.Clean[g];
                    }
                    kept.Add(best);
                    i = j;
                }
            }
            return kept;
        }
    }
}
