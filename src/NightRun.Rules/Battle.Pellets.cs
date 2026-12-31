using System;
using System.Collections.Generic;

namespace NightRun.Rules
{











    public sealed partial class Battle
    {

        public int PelletCount(Unit shooter, WeaponSpec w)
        {
            int n = w.Pellets;
            if (PainLevels.Of(shooter, Cfg) >= PainTier.Severe) n -= Cfg.ShotgunPainPelletLoss;
            return Math.Max(1, n);
        }





        public static int ShownHit(RulesConfig c, WeaponSpec w, int layers = 0)
        {
            return w.Shotgun ? PelletSharePct(c, w, ShownHitCells(w)) : AimedHit(c, w.HitPct, layers);
        }


        public static int ShownHitCells(WeaponSpec w) { return Math.Max(1, w.RangeMax); }


        public static int PelletSharePct(RulesConfig c, WeaponSpec w, int cells)
        {
            var map = new string[5];
            for (int y = 0; y < 5; y++)
            {
                char[] line = new string('.', cells + 3).ToCharArray();
                if (y == 2) { line[1] = 'P'; line[1 + cells] = 't'; }
                map[y] = new string(line);
            }
            var b = new Battle(new RoomSetup { Map = map, Loadout = new Loadout() }, c, 1, GunBook.Trial(c));
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly) continue;
                double q;
                b.PelletOdds(b.PelletLine(b.Player, b.Player.Pos, b.Player.Pos, w, u, u.Pos)).TryGetValue(u.Id, out q);
                return (int)Math.Round(q * 100.0);
            }
            return 0;
        }


        public ShotLine PelletLine(Unit shooter, Pos stand, Pos origin, WeaponSpec w, Unit target, Pos aim, bool atFell = false)
        {
            var L = new ShotLine
            {
                Shooter = shooter, Target = target, Gun = w, Stand = stand, From = origin, At = aim, Real = false, Theta = GunGrowth.ConeHalfDeg(Cfg, w) * Math.PI / 180.0,
                P = 0, P0 = 100, Cover = 0, CoverCell = aim, Pellet = true, Muzzle = Cfg.ShotgunMuzzle, Cap = w.RangeMax + 0.5 - Cfg.ShotgunMuzzle,
            };
            L.Aim = Math.Atan2(aim.Y - L.BY, aim.X - L.BX);


            Unit at = atFell ? null : target ?? UnitAt(aim);
            bool man = at != null && !at.Down && at != shooter;
            if (man && Cfg.ShotgunMuzzle > 0 && aim != stand && Grid.PointBlank(stand, aim))
            {
                double bx, by;
                BodyCenter(aim, out bx, out by);
                double d = Math.Sqrt((bx - L.BX) * (bx - L.BX) + (by - L.BY) * (by - L.BY));
                L.Aim = Math.Atan2(by - L.BY, bx - L.BX);
                L.Muzzle = Math.Max(Cfg.ShotgunMuzzle, d - Cfg.ShotgunMuzzle);
                L.Cap = w.RangeMax + 0.5 - L.Muzzle;
            }
            L.Geo = CoverGeometry.Cone(Cfg, Grid, ClosedDoorAt, L.OX, L.OY, aim, SizeOf(at), man, L.Theta, IgnoresBoxes(shooter, w, stand, aim));
            return L;
        }


        private List<Unit> PelletPeople(ShotLine L) { return LineCandidates(L, new RingDrop(this, L, true).Span); }




        internal List<Unit> BlastPeople(ShotLine L, List<Pos> fan, Func<int, bool> touched)
        {
            var list = new List<Unit>();
            foreach (Pos c in fan)
            {
                Unit u = L.Target != null && c == L.At ? L.Target : UnitAt(c);
                if (u == null || u.Down || u == L.Shooter || (L.Shooter != null && L.Shooter.IsAlly && u.IsAlly) || list.Contains(u)) continue;
                list.Add(u);
            }
            var extra = new List<Unit>();
            foreach (Unit u in Units)
                if (!u.Down && u != L.Shooter && !list.Contains(u) && touched(u.Id)) extra.Add(u);
            extra.Sort((a, b) =>
            {
                Pos pa = PosOf(L, a), pb = PosOf(L, b);
                int da = (pa.X - L.From.X) * (pa.X - L.From.X) + (pa.Y - L.From.Y) * (pa.Y - L.From.Y);
                int db = (pb.X - L.From.X) * (pb.X - L.From.X) + (pb.Y - L.From.Y) * (pb.Y - L.From.Y);
                return da != db ? da.CompareTo(db) : a.Id.CompareTo(b.Id);
            });
            list.AddRange(extra);
            return list;
        }




        internal int PelletDamage(Unit by, WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult = 1, int critPct = 100)
        {
            return AttackMath.Faced(this, by, target, PelletGuarded(by, w, aimed, target, rounds, k, mult, critPct, GuardReady(target)));
        }


        private int PelletGuarded(Unit by, WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult, int critPct, bool guards)
        {
            if (k <= 0 || target == null) return 0;
            DamageCalc raw = DamageLine.Pellets(this, by, w, aimed, target, rounds, k, mult, critPct);
            return AttackMath.AfterGuard(Cfg, guards, PelletArmorCut(raw, k, target, StrikeOf(w, rounds)));
        }
        public int PelletDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult = 1, int critPct = 100) { return PelletDamage(Player, w, aimed, target, rounds, k, mult, critPct); }





        internal int PelletArmorCut(DamageCalc raw, int k, Unit t, ArmorStrike s, Pos? from = null) { return k <= 0 ? 0 : AttackMath.PelletFrac(this, raw, k, t, s, KitAgainst(t, from)).Ceil(); }


        internal static ArmorStrike PelletStrike(ArmorStrike s, int k) { return ArmorStrike.Of(s.Pierce, s.Tear * Math.Max(0, k), s.Ap); }


        public DamageCalc EnemyPelletRaw(WeaponSpec w, int k) { return DamageLine.FoePellets(this, null, w, null, k); }




        internal void NotePelletDamage(Unit by, ShotReport r, WeaponSpec w, bool aimed, Unit u, AmmoKind rounds, int k, int mul, int crit, int critPermille)
        {
            r.Before(u);
            r.Base = Math.Max(0, k) * Weapons.PelletDamageOf(Cfg, w);
            r.Layers = aimed ? AimLayersOf(by) : 0;
            r.AmmoPct = AmmoDamagePct(rounds);
            r.Mul = Math.Max(1, mul);
            r.CritPct = crit;
            r.CritPermille = critPermille;
            r.Raw = OverPenAp(DamageLine.Pellets(this, by, w, aimed, u, rounds, k, r.Mul, crit, r.RowsFor(this)), u, StrikeOf(w, rounds)).Ceil();
        }


        internal void NoteEnemyPelletDamage(ShotReport r, Unit u, WeaponSpec w, Unit t, int k, int crit, int critPermille)
        {
            r.Before(t);
            r.Base = r.Plain(this, rows => DamageLine.FoePellets(this, u, w, t, k, 100, rows));
            r.CritPct = crit;
            r.CritPermille = critPermille;
            r.Raw = OverPenAp(DamageLine.FoePellets(this, u, w, t, k, crit, r.RowsFor(this)), t, EnemyStrike(u, w)).Ceil();
        }




        internal static int PelletsToDown(int hp, int n, Func<int, int> loss)
        {
            for (int k = 1; k <= n; k++) if (loss(k) >= hp) return k;
            return 0;
        }


        internal int PelletLifeLoss(Unit by, Unit t, int d) { return LandedLoss(t, PastCuts(by, t, d)); }


        internal int LandedLoss(Unit t, int landed) { return Math.Max(0, landed - TempOf(t)); }


        internal int LandedSoak(Unit t, int landed) { return Math.Min(TempOf(t), landed); }

        private int PastCuts(Unit by, Unit t, int d) { return DefenseSheets.Land(this, by, t, d); }


        internal bool CanGoDown(Unit t) { return !t.Down && DefenseSheets.DummyOf(this, t) == DummyKind.No && !Moments.WouldHold(Running.Ask(this, t)); }


        internal void SortByMuzzle(ShotLine L, List<Unit> who, int from)
        {
            who.Sort(from, who.Count - from, Comparer<Unit>.Create((a, b) =>
            {
                Pos pa = PosOf(L, a), pb = PosOf(L, b);
                double da = (pa.X - L.OX) * (pa.X - L.OX) + (pa.Y - L.OY) * (pa.Y - L.OY);
                double db = (pb.X - L.OX) * (pb.X - L.OX) + (pb.Y - L.OY) * (pb.Y - L.OY);
                return da != db ? da.CompareTo(db) : a.Id.CompareTo(b.Id);
            }));
        }





        private Dictionary<string, double> PelletChains(ShotLine L, Predicate<Unit> fell = null)
        {
            var acc = new Dictionary<string, double>();
            List<Unit> cands = PelletPeople(L);
            if (fell != null) cands.RemoveAll(fell);
            if (cands.Count == 0) return acc;
            IntegrateAll(L, cands, (f, w, list) => Chain(f, 0, w, "", list), acc);
            acc.Remove("");
            return acc;
        }

        private void Chain(Flight f, int k, double weight, string head, List<KeyValuePair<string, double>> list)
        {
            WalkLine(f, k, weight, null, (w, e) =>
            {
                if (e.Victim == null) { list.Add(new KeyValuePair<string, double>(head, w)); return; }
                Unit v = e.Victim;
                Chain(f, f.Ts.FindIndex(x => x.U == v && !x.IsTarget) + 1, w, head + v.Id + ",", list);
            });
        }


        private static Dictionary<ulong, double> Untouched(Dictionary<ulong, double> all, int slot)
        {
            var left = new Dictionary<ulong, double>();
            foreach (KeyValuePair<ulong, double> s in all) if (((s.Key >> (slot * 6)) & 63UL) == 0) left[s.Key] = s.Value;
            return left;
        }


        internal struct PassNeed
        {
            public int No, Crit;
            public double P;
            public PassNeed(int no, int crit, double p) { No = no; Crit = crit; P = p; }
            public static readonly PassNeed All = new PassNeed(0, 0, 0);
            public static readonly PassNeed None = new PassNeed(-1, -1, 0);

            public static int Of(int k, int n) { return k > 0 && k < n ? k : -1; }
        }






        private static Dictionary<int, double[]> PassMix(Dictionary<string, double> chains, int n, Dictionary<int, PassNeed> need, int before = 0)
        {
            var vary = new List<int>();
            foreach (KeyValuePair<int, PassNeed> kv in need) if (kv.Value.No != kv.Value.Crit && kv.Value.P > 1e-9 && kv.Value.P < 1 - 1e-9) vary.Add(kv.Key);
            if (vary.Count > 5) vary.Clear();
            var runs = new List<KeyValuePair<double, Dictionary<int, double[]>>>();
            for (int mask = 0; mask < 1 << vary.Count; mask++)
            {
                double w = 1;
                var one = new Dictionary<int, int>();
                foreach (KeyValuePair<int, PassNeed> kv in need)
                {
                    int at = vary.IndexOf(kv.Key);
                    bool crit = at >= 0 ? ((mask >> at) & 1) == 1 : kv.Value.P >= 1 - 1e-9;
                    if (at >= 0) w *= crit ? kv.Value.P : 1 - kv.Value.P;
                    int v = crit ? kv.Value.Crit : kv.Value.No;
                    if (v >= 0) one[kv.Key] = v;
                }
                if (w < 1e-15) continue;
                runs.Add(new KeyValuePair<double, Dictionary<int, double[]>>(w, one.Count > 0 ? PassDistribution(chains, n, one, before) : new Dictionary<int, double[]>()));
            }
            var ids = new HashSet<int>();
            foreach (KeyValuePair<double, Dictionary<int, double[]>> r in runs) foreach (int id in r.Value.Keys) ids.Add(id);
            var mix = new Dictionary<int, double[]>();
            if (ids.Count == 0) return mix;
            Dictionary<int, double> first = FirstHit(chains);
            foreach (int id in ids)
            {
                var pk = new double[n + 1];
                foreach (KeyValuePair<double, Dictionary<int, double[]>> r in runs)
                {
                    double[] d;
                    if (!r.Value.TryGetValue(id, out d)) { double q; first.TryGetValue(id, out q); d = BinomDist(n, q); for (int k = 0; k <= n; k++) d[k] *= Math.Pow(1 - q, before); }
                    for (int k = 0; k <= n && k < d.Length; k++) pk[k] += r.Key * d[k];
                }
                if (before > 0) Whole(pk);
                mix[id] = pk;
            }
            return mix;
        }


        private static void Whole(double[] pk)
        {
            double all = 0;
            foreach (double p in pk) all += p;
            if (all > 1e-15) for (int k = 0; k < pk.Length; k++) pk[k] /= all;
        }


        private static Dictionary<int, double> FirstHit(Dictionary<string, double> chains)
        {
            var r = new Dictionary<int, double>();
            foreach (KeyValuePair<string, double> kv in chains)
            {
                int cut = kv.Key.IndexOf(',');
                if (cut <= 0) continue;
                int id = int.Parse(kv.Key.Substring(0, cut), System.Globalization.CultureInfo.InvariantCulture);
                double v;
                r.TryGetValue(id, out v);
                r[id] = v + kv.Value;
            }
            return r;
        }

        private static double[] BinomDist(int n, double q)
        {
            q = Math.Max(0, Math.Min(1, q));
            var d = new double[n + 1];
            for (int k = 0; k <= n; k++) d[k] = Binom(n, k) * Math.Pow(q, k) * Math.Pow(1 - q, n - k);
            return d;
        }





        private static Dictionary<int, double[]> PassDistribution(Dictionary<string, double> chains, int n, Dictionary<int, int> need, int before)
        {
            var list = new List<KeyValuePair<int[], double>>();
            double any = 0;
            foreach (KeyValuePair<string, double> kv in chains)
            {
                string[] parts = kv.Key.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                var ids = new int[parts.Length];
                for (int i = 0; i < ids.Length; i++) ids[i] = int.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture);
                list.Add(new KeyValuePair<int[], double>(ids, kv.Value));
                any += kv.Value;
            }
            var result = new Dictionary<int, double[]>();
            var behind = new List<int>();
            foreach (KeyValuePair<int[], double> c in list)
                for (int i = 1; i < c.Key.Length; i++)
                    if (need.ContainsKey(c.Key[i - 1]) && !behind.Contains(c.Key[i])) behind.Add(c.Key[i]);
            foreach (int target in behind)
            {

                var track = new List<int> { target };
                for (int t = 0; t < track.Count; t++)
                    foreach (KeyValuePair<int[], double> c in list)
                    {
                        int at = Array.IndexOf(c.Key, track[t]);
                        for (int i = 0; i < at; i++) if (need.ContainsKey(c.Key[i]) && !track.Contains(c.Key[i])) track.Add(c.Key[i]);
                    }
                if (track.Count > 10 || before + n > 63) continue;
                var cur = new Dictionary<ulong, double> { { 0UL, 1.0 } };
                for (int p = 0; p < before + n; p++)
                {
                    if (p == before && p > 0) cur = Untouched(cur, 0);
                    var next = new Dictionary<ulong, double>();
                    foreach (KeyValuePair<ulong, double> s in cur)
                    {
                        Add(next, s.Key, s.Value * Math.Max(0, 1.0 - any));
                        foreach (KeyValuePair<int[], double> c in list)
                        {
                            ulong key = s.Key;
                            foreach (int id in c.Key)
                            {
                                int slot = track.IndexOf(id), full;
                                if (slot < 0) { if (need.ContainsKey(id)) break; else break; }
                                int have = (int)((key >> (slot * 6)) & 63UL);
                                if (need.TryGetValue(id, out full) && have >= full) continue;
                                key += 1UL << (slot * 6);
                                break;
                            }
                            Add(next, key, s.Value * c.Value);
                        }
                    }
                    cur = next;
                }
                var pk = new double[n + 1];
                foreach (KeyValuePair<ulong, double> s in cur) pk[(int)(s.Key & 63UL)] += s.Value;
                result[target] = pk;
            }
            return result;
        }





        internal Dictionary<int, double[]> PelletSpread(ShotLine L, int n, Dictionary<int, double> one, Func<Unit, PassNeed> needOf, int before = 0)
        {
            var spread = new Dictionary<int, double[]>();
            foreach (KeyValuePair<int, double> kv in one)
            {
                if (kv.Value <= 1e-12 || kv.Key < 0) continue;
                var pk = new double[n + 1];
                for (int k = 0; k <= n; k++) pk[k] = Binom(n, k) * Math.Pow(kv.Value, k) * Math.Pow(1 - kv.Value, n - k);
                spread[kv.Key] = pk;
            }
            var need = new Dictionary<int, PassNeed>();
            foreach (Unit u in PelletPeople(L)) { PassNeed k = needOf(u); if (k.No >= 0 || k.Crit >= 0) need[u.Id] = k; }
            if (need.Count > 0) foreach (KeyValuePair<int, double[]> kv in PassMix(PelletChains(L), n, need, before)) spread[kv.Key] = kv.Value;
            return spread;
        }

        private static void Add(Dictionary<ulong, double> d, ulong key, double v)
        {
            double old;
            d.TryGetValue(key, out old);
            d[key] = old + v;
        }


        private static int PassSource(Dictionary<string, double> chains, int id, Func<int, bool> inNeed)
        {
            int best = -1;
            double bp = 0;
            string key = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foreach (KeyValuePair<string, double> kv in chains)
            {
                string[] parts = kv.Key.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                int at = Array.IndexOf(parts, key);
                if (at <= 0 || kv.Value <= bp) continue;
                int prev = int.Parse(parts[at - 1], System.Globalization.CultureInfo.InvariantCulture);
                if (!inNeed(prev)) continue;
                best = prev;
                bp = kv.Value;
            }
            return best;
        }








        public Dictionary<int, double> PelletOdds(ShotLine L)
        {
            var acc = new Dictionary<int, double>();
            foreach (KeyValuePair<int, double> kv in PelletIntegral(L, e => e.Victim != null ? e.Victim.Id : -1)) if (kv.Key >= 0) acc[kv.Key] = kv.Value;
            return acc;
        }


        private Dictionary<int, double> PelletIntegral(ShotLine L, Func<BulletEnd, int> key)
        {
            var acc = new Dictionary<int, double>();
            List<Unit> cands = PelletPeople(L);
            if (cands.Count == 0) return acc;
            IntegrateAll(L, cands, (f, w, list) => WalkLine(f, 0, w, null, (x, e) => list.Add(new KeyValuePair<int, double>(key(e), x))), acc);
            return acc;
        }


        internal bool Pins(BulletEnd e) { return e.PinsCover || e.Victim == null && e.High >= 0 && Grid.Get(e.Cell) == Terrain.FullCover; }


        public double PinChance(ShotLine L, Pos cell)
        {
            double pin = 0;
            Func<BulletEnd, bool> on = e => e.Cell == cell && Pins(e);
            if (L.Pellet)
            {
                PelletIntegral(L, e => on(e) ? 1 : 0).TryGetValue(1, out pin);
                return pin;
            }
            var ring = new RingDrop(this, L, false);
            List<Unit> cands = LineCandidates(L, ring.Span);
            EachWalk(L, ring, cands, (w, e) => { if (on(e)) pin += w; });
            return pin;
        }




        private void EachWalk(ShotLine L, RingDrop ring, List<Unit> cands, Action<double, BulletEnd> leaf)
        {
            const double Golden = 0.6180339887498949;
            for (int from = 0, to; from < 100; from = to)
            {
                ShotOutcome fate = FateOf(L, from);
                for (to = from; to < 100 && FateOf(L, to) == fate; to++) { }
                int n = 2 * (to - from);
                for (int i = 0; i < n; i++)
                    WalkLine(MakeFlight(L, cands, ring.Of(fate, (i + 0.5) / n, (i + 0.5) * Golden % 1.0), fate, false), 0, 1.0 / 200.0, null, leaf);
            }
        }


        private void IntegrateAll<TKey>(ShotLine L, List<Unit> cands, Action<Flight, double, List<KeyValuePair<TKey, double>>> walk, Dictionary<TKey, double> acc)
        {
            const double Side = Math.PI / 2;
            var ring = new RingDrop(this, L, true);
            var cuts = new List<double> { -Side, Side };
            for (int i = 1; i < 48; i++) cuts.Add(-Side + 2 * Side * i / 48.0);
            foreach (Unit u in cands)
            {
                Pos up = PosOf(L, u);
                double bx, by;
                BodyOf(L, u, out bx, out by);
                double vx = bx - L.OX, vy = by - L.OY, D = Math.Sqrt(vx * vx + vy * vy);
                double a = Math.Atan2(vy, vx) - L.Aim;
                double beta = Math.Asin(Math.Min(1.0, SizeOf(u).Half / Math.Max(1e-9, D)));
                cuts.Add(ring.Column(a - beta)); cuts.Add(ring.Column(a + beta));

                foreach (Pos box in CoverGeometry.BoxesBeside(Grid, up))
                {
                    double h = Cfg.BoxSize / 2.0;
                    for (int k = 0; k < 4; k++)
                    {
                        double cx = box.X + ((k & 1) == 0 ? -h : h), cy = box.Y + ((k & 2) == 0 ? -h : h);
                        cuts.Add(ring.Column(Math.Atan2(cy - L.OY, cx - L.OX) - L.Aim));
                    }
                }
            }
            cuts.Sort();
            Func<double, List<KeyValuePair<TKey, double>>> leaves = a => ColumnLeaves(L, cands, ring, a, walk);
            for (int i = 1; i < cuts.Count; i++) if (cuts[i] > cuts[i - 1] + 1e-12) Integrate(leaves, cuts[i - 1], cuts[i], acc);
        }


        private List<KeyValuePair<TKey, double>> ColumnLeaves<TKey>(ShotLine L, List<Unit> cands, RingDrop ring, double a, Action<Flight, double, List<KeyValuePair<TKey, double>>> walk)
        {
            Heading lo = ring.Across(a, 0), hi = ring.Across(a, 1);
            Flight f = MakeFlight(L, cands, lo, ShotOutcome.None, true);
            var parts = new List<double> { 0, 1 };
            Action<double, double> cut = (t, high) =>
            {
                double p = ShotHeight.PartFor(this, lo, hi, t, high);
                if (p > 0 && p < 1) parts.Add(p);
            };
            foreach (Touch x in f.Ts)
            {
                cut(x.T, 0); cut(x.T, x.Top);
                if (x.Box) cut(x.T, Cfg.BoxHeight);
            }
            cut(f.Reach, 0);
            parts.Sort();
            double here = 2 * Math.Cos(a) * Math.Cos(a) / Math.PI;
            var list = new List<KeyValuePair<TKey, double>>();
            for (int i = 1; i < parts.Count; i++)
            {
                if (parts[i] - parts[i - 1] < 1e-12) continue;
                f.Aimed = ring.Across(a, 0.5 * (parts[i - 1] + parts[i]));
                walk(f, here * (parts[i] - parts[i - 1]), list);
            }
            return list;
        }

        private static bool SameKeys<TKey>(List<KeyValuePair<TKey, double>> a, List<KeyValuePair<TKey, double>> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (!a[i].Key.Equals(b[i].Key)) return false;
            return true;
        }

        private static void Integrate<TKey>(Func<double, List<KeyValuePair<TKey, double>>> leaves, double x0, double x1, Dictionary<TKey, double> acc)
        {
            double eps = (x1 - x0) * 1e-6;
            Integrate(leaves, x0, leaves(x0 + eps), x1, leaves(x1 - eps), acc);
        }





        private static void Integrate<TKey>(Func<double, List<KeyValuePair<TKey, double>>> leaves, double x0, List<KeyValuePair<TKey, double>> a, double x1, List<KeyValuePair<TKey, double>> b, Dictionary<TKey, double> acc)
        {
            const double Fine = 1e-6;
            double width = x1 - x0, m = 0.5 * (x0 + x1);
            if (width <= Fine) { Sum(acc, a, width / 2); Sum(acc, b, width / 2); return; }
            List<KeyValuePair<TKey, double>> mid = leaves(m);
            bool left = SameKeys(a, mid);
            if (left && SameKeys(b, mid)) { Sum(acc, a, width / 6); Sum(acc, mid, width * 4 / 6); Sum(acc, b, width / 6); return; }
            double lo = left ? m : x0, hi = left ? x1 : m;
            List<KeyValuePair<TKey, double>> before = left ? mid : a, after = left ? b : mid;
            while (hi - lo > Fine)
            {
                double at = 0.5 * (lo + hi);
                List<KeyValuePair<TKey, double>> here = leaves(at);
                if (SameKeys(a, here)) { lo = at; before = here; }
                else { hi = at; after = here; }
            }
            if (lo > x0) Integrate(leaves, x0, a, lo, before, acc);
            Sum(acc, before, (hi - lo) / 2); Sum(acc, after, (hi - lo) / 2);
            if (hi < x1) Integrate(leaves, hi, after, x1, b, acc);
        }

        private static void Sum<TKey>(Dictionary<TKey, double> acc, List<KeyValuePair<TKey, double>> list, double width)
        {
            foreach (KeyValuePair<TKey, double> x in list)
            {
                double v;
                acc.TryGetValue(x.Key, out v);
                acc[x.Key] = v + width * x.Value;
            }
        }




        public static void PelletStats(double q, int n, Func<int, int> dmg, out double avg, out int min, out int max, out double anyHit)
        {
            avg = 0; min = 0; max = 0;
            q = Math.Max(0, Math.Min(1, q));
            anyHit = 1.0 - Math.Pow(1.0 - q, n);
            if (q <= 0 || n <= 0) return;
            var pk = new double[n + 1];
            for (int k = 0; k <= n; k++) pk[k] = Binom(n, k) * Math.Pow(q, k) * Math.Pow(1 - q, n - k);
            double hit;
            PelletStatsOf(pk, dmg, out avg, out min, out max, out hit);
        }


        private static void PelletStatsOf(double[] pk, Func<int, int> dmg, out double avg, out int min, out int max, out double anyHit)
        {
            int n = pk.Length - 1;
            avg = 0; min = 0; max = 0;
            anyHit = Math.Max(0, Math.Min(1, 1.0 - pk[0]));
            double cdf = 0;
            int k05 = -1, k95 = -1;
            for (int k = 0; k <= n; k++)
            {
                int d = k > 0 ? dmg(k) : 0;
                avg += pk[k] * d;
                cdf += pk[k];
                if (k05 < 0 && cdf >= 0.05 - 1e-12) k05 = k;
                if (k95 < 0 && cdf >= 0.95 - 1e-12) k95 = k;
            }
            if (k05 < 0) k05 = n;
            if (k95 < 0) k95 = n;
            min = k05 > 0 ? dmg(k05) : 0;
            max = k95 > 0 ? dmg(k95) : 0;
        }

        internal static double Binom(int n, int k)
        {
            double r = 1;
            for (int i = 1; i <= k; i++) r = r * (n - k + i) / i;
            return r;
        }


        private static FanHit PelletHit(Unit u, Pos at, double q, int n, Func<int, int> dmg, int critPermille)
        {
            double avg, any;
            int min, max;
            PelletStats(q, n, dmg, out avg, out min, out max, out any);
            int anyPct = (int)Math.Round(any * 100.0), avgR = (int)Math.Round(avg);
            return new FanHit { UnitId = u.Id, Pos = at, Chance = anyPct, Damage = avgR, CritPermille = critPermille, AvgDamage = avgR, MinDamage = min, MaxDamage = max, AnyHitPct = anyPct, PelletOdds = q, Pellets = n };
        }


        private static void Passed(ref FanHit f, double[] pk, Func<int, int> dmg, int from)
        {
            double avg, any;
            int min, max;
            PelletStatsOf(pk, dmg, out avg, out min, out max, out any);
            f.Chance = f.AnyHitPct = (int)Math.Round(any * 100.0);
            f.Damage = f.AvgDamage = (int)Math.Round(avg);
            f.MinDamage = min; f.MaxDamage = max;
            f.Dist = pk;
            f.PassedThrough = from >= 0;
            f.PassFrom = from;
        }


        private int EnemyPelletLoss(Unit t, WeaponSpec w, Unit u, int k, int critPct, Pos? from = null)
        {
            return EnemyPelletTold(t, w, u, k, critPct, from ?? u.Pos, null, ToldTo.Life);
        }


        internal int EnemyPelletHurt(Unit t, WeaponSpec w, Unit u, int k, int critPct, Pos from, Pos? at = null)
        {
            return EnemyPelletTold(t, w, u, k, critPct, from, at, ToldTo.Cut);
        }

        private int EnemyPelletTold(Unit t, WeaponSpec w, Unit u, int k, int critPct, Pos from, Pos? at, ToldTo to)
        {
            int cut = AttackMath.Cut(this, GuardWhen.InDamage, t, DamageLine.FoePellets(this, u, w, t, k, critPct, stand: from, at: at), EnemyStrike(u, w), from, k).Dmg;
            return AttackMath.Told(this, t, cut, to, new HitSource(u, HitFrom.Gun, false, k));
        }


        private void EnemyPassPreview(ref FanHit me, ShotLine L, Unit u, WeaponSpec w, Unit tgt, Func<int, int> dmg)
        {
            int n = PelletCount(u, w);
            var need = new Dictionary<int, PassNeed>();
            foreach (Unit x in PelletPeople(L))
            {
                if (x == tgt || !CanGoDown(x)) continue;
                var k = new PassNeed(PassNeed.Of(PelletsToDown(x.Hp, n, j => EnemyPelletLoss(x, w, u, j, 100, L.Stand)), n),
                    PassNeed.Of(PelletsToDown(x.Hp, n, j => EnemyPelletLoss(x, w, u, j, Cfg.CritDamagePct, L.Stand)), n), Dummies ? 0 : CritChance(u, Ways.Gun, w, x, L.Stand) / 1000.0);
                if (k.No >= 0 || k.Crit >= 0) need[x.Id] = k;
            }
            if (need.Count == 0) return;
            Dictionary<string, double> chains = PelletChains(L);
            double[] pk;
            if (PassMix(chains, n, need).TryGetValue(tgt.Id, out pk)) Passed(ref me, pk, dmg, PassSource(chains, tgt.Id, need.ContainsKey));
        }







        private void ShotgunTargetPreview(Unit by, ref ShotPreview v, WeaponSpec w, Unit target, int sneak)
        {
            FanHit me = default(FanHit);
            bool found = false;
            foreach (FanHit f in v.Fan) if (f.UnitId == target.Id) { me = f; found = true; break; }
            v.Chance = found ? me.AnyHitPct : 0;
            v.Damage = found ? me.AvgDamage : 0;
            v.LaterDamage = v.Damage;
            if (!found) return;
            v.CritPermille = me.CritPermille;
            Unit recv = me.ShieldId > 0 ? Find(me.ShieldId) ?? target : target;
            if (recv.Id != (v.ShieldId > 0 ? v.ShieldId : target.Id))
            {
                v.ShieldId = recv == target ? 0 : recv.Id;
                v.OverPenCut = OverPenCut(by, w, recv);
                v.CritComposure = Composure(recv); v.CritImmune = CritImmune(recv);
                v.Sneak = recv == target && RangedSneak(by, w, target);
            }
            v.SneakDamage = v.Sneak ? sneak : 0;
        }





        private List<FanHit> YourPelletFan(Unit by, WeaponSpec w, bool aimed, AmmoKind rounds, Pos origin, Pos aim, Unit t, List<Pos> cells, int barrels)
        {
            int sneak;
            return YourPelletFan(by, w, aimed, rounds, origin, aim, t, cells, barrels, out sneak);
        }


        private List<FanHit> YourPelletFan(Unit by, WeaponSpec w, bool aimed, AmmoKind rounds, Pos origin, Pos aim, Unit t, List<Pos> cells, int barrels, out int sneak)
        {
            sneak = 0;
            ShotLine L = PelletLine(by, by.Pos, origin, w, t, aim);
            int n = PelletCount(by, w) * barrels;
            Dictionary<int, double> odds = PelletOdds(L);
            int sneaks = RangedSneak(by, w, t) ? RangedSneakMulOf(Cfg) : 1;
            PelletWalk walk = GuardedWalk(by, w, aimed, rounds, L, t, sneaks, barrels, u => CritChance(by, Ways.Gun, w, u) / 1000.0);
            Dictionary<string, double> chains = PelletChains(L);
            Dictionary<int, PelletWalk.Told> told = walk.Reached();
            var list = new List<FanHit>();
            foreach (Unit u in BlastPeople(L, cells, told.ContainsKey))
            {
                PelletWalk.Told f;
                double q;
                odds.TryGetValue(u.Id, out q);
                if (!told.TryGetValue(u.Id, out f)) { list.Add(PelletHit(u, PosOf(L, u), q, n, k => 0, CritChance(by, Ways.Gun, w, u))); continue; }
                Unit recv = Find(f.Taker.Value);
                Func<int, int> dmg = k => (int)Math.Round(f.Hurt[k]);
                FanHit hit = PelletHit(u, PosOf(L, u), q, n, dmg, CritChance(by, Ways.Gun, w, recv));
                Passed(ref hit, f.Got, dmg, PassSource(chains, u.Id, walk.Felled.Contains));
                hit.Damage = hit.AvgDamage = (int)Math.Round(f.Avg);
                if (hit.AnyHitPct == 0) { hit.PassedThrough = false; hit.PassFrom = -1; }
                if (recv != u) hit.ShieldId = recv.Id;
                if (u == t && sneaks > 1) sneak = (int)Math.Round(f.Sneak);
                list.Add(hit);
            }
            return list;
        }





        internal PelletWalk GuardedWalk(Unit by, WeaponSpec w, bool aimed, AmmoKind rounds, ShotLine L, Unit t, int mul, int tubes, Func<Unit, double> critOf)
        {
            return Walked(by, w, L, t, tubes, rounds != AmmoKind.NonLethal, critOf, (g, tube, k, crit, own, holds) =>
            {
                bool aims = aimed && tube == 0, guards = GuardReady(g);
                int x = own && g.Id == (t == null ? 0 : t.Id) && tube == 0 ? mul : 1, pct = crit ? Cfg.CritDamagePct : 100;
                int land = PastCuts(by, g, PelletGuarded(by, w, aims, g, rounds, k, x, pct, guards));
                Unit after = AttackResolver.GhostAfter(this, by, g, land, PelletStrike(StrikeOf(w, rounds), k).Tear,
                    guards && PelletGuarded(by, w, aims, g, rounds, k, x, pct, false) > 0, k);
                Func<int, int> shown = m => AttackMath.Told(this, g, PelletGuarded(by, w, aims, g, rounds, k, m, 100, guards), ToldTo.Front, new HitSource(by, HitFrom.Gun, false, k));
                int plain = shown(1);
                return new PelletWalk.Struck { After = after.Hp > 0 || holds ? after : null, Shown = plain, Sneak = x > 1 ? shown(x) : plain, Holds = OwnHurt.Leaves(this, by, g, LandedLoss(g, land), k) };
            });
        }




        internal PelletWalk FoeWalk(Unit by, WeaponSpec w, ShotLine L, int tubes, bool keeps, Func<Unit, double> critOf)
        {
            ShotLine back;
            if (!(keeps && AimsAgain(by, w, L, L.Target, tubes, out back)) && !PelletPeople(L).Exists(u => ShieldFor(new TakeAsk(by, u, L.Stand, PosOf(L, u), null, false)) != null || ShieldFor(new TakeAsk(by, u, L.Stand, PosOf(L, u), null, true)) != null)) return null;
            return Walked(by, w, L, L.Target, tubes, true, critOf, (g, tube, k, crit, own, holds) =>
            {
                Unit after = g.Clone();
                AttackResolver.StrikeGhost(this, null, after, AttackResolver.FoePelletBlow(this, by, w, g, k, crit ? Cfg.CritDamagePct : 100));
                int plain = EnemyPelletHurt(g, w, by, k, 100, L.Stand);
                return new PelletWalk.Struck { After = after.Hp > 0 || holds ? after : null, Shown = plain, Sneak = plain, Holds = OwnHurt.Leaves(this, by, g, EnemyPelletLoss(g, w, by, k, crit ? Cfg.CritDamagePct : 100, L.Stand), k) };
            });
        }


        private bool AimsAgain(Unit by, WeaponSpec w, ShotLine L, Unit t, int tubes, out ShotLine back)
        {
            back = PelletLine(by, L.Stand, L.From, w, t, L.At, true);
            return tubes > 1 && (t ?? UnitAt(L.At)) != null
                && !(back.Muzzle == L.Muzzle && back.Geo.CAng == L.Geo.CAng && back.Geo.Dist == L.Geo.Dist && back.Geo.Cx == L.Geo.Cx && back.Geo.Cy == L.Geo.Cy);
        }


        private PelletWalk Walked(Unit by, WeaponSpec w, ShotLine L, Unit t, int tubes, bool passes, Func<Unit, double> critOf, Func<Unit, int, int, bool, bool, bool, PelletWalk.Struck> strike)
        {
            List<Unit> people = PelletPeople(L);
            Unit near = t ?? UnitAt(L.At);
            ShotLine back;
            bool closes = AimsAgain(by, w, L, t, tubes, out back);
            if (closes) foreach (Unit u in PelletPeople(back)) if (!people.Contains(u)) people.Add(u);
            bool apart = false;
            foreach (Unit u in people.ToArray()) apart |= AddTakers(by, u, L.Stand, PosOf(L, u), people);
            SortByMuzzle(L, people, 0);
            var stays = new HashSet<int>();
            foreach (Unit u in people) if (!CanGoDown(u)) stays.Add(u.Id);
            return new PelletWalk(fell => PelletChains(closes && fell(near) ? back : L, fell), u => closes && u == near || CrouchesAt(PosOf(L, u)),
                people, PelletCount(by, w), tubes, passes, (g, tube, k, crit, own) => strike(g, tube, k, crit, own, stays.Contains(g.Id)),
                (u, down, past) => ShieldFor(new TakeAsk(by, u, L.Stand, PosOf(L, u), down, past)), critOf, u => OwnHurt.MarksKey(this, u), apart, !by.IsAlly);
        }
    }
}
