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


        public ShotLine PelletLine(Unit shooter, Pos stand, Pos origin, WeaponSpec w, Unit target, Pos aim)
        {
            var L = new ShotLine
            {
                Shooter = shooter, Target = target, Gun = w, Stand = stand, From = origin, At = aim, Real = false, Body = 100, Theta = GunGrowth.ConeHalfDeg(Cfg, w) * Math.PI / 180.0,
                P = 0, Cover = 0, CoverCell = aim, Pellet = true, Muzzle = Cfg.ShotgunMuzzle, Cap = w.RangeMax + 0.5 - Cfg.ShotgunMuzzle,
            };
            L.Aim = Math.Atan2(aim.Y - L.BY, aim.X - L.BX);


            if (Cfg.ShotgunMuzzle > 0 && aim != stand && Grid.PointBlank(stand, aim))
            {
                Unit at = target ?? UnitAt(aim);
                if (at != null && !at.Down && at != shooter)
                {
                    double bx, by;
                    CoverGeometry.BodyCenter(Cfg, Grid, ClosedDoorAt, aim, out bx, out by);
                    double d = Math.Sqrt((bx - L.BX) * (bx - L.BX) + (by - L.BY) * (by - L.BY));
                    L.Aim = Math.Atan2(by - L.BY, bx - L.BX);
                    L.Muzzle = Math.Max(Cfg.ShotgunMuzzle, d - Cfg.ShotgunMuzzle);
                    L.Cap = w.RangeMax + 0.5 - L.Muzzle;
                }
            }
            return L;
        }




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






        private int BarrelDamage(Unit by, WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int barrels, int mult = 1, int critPct = 100, bool faced = true)
        {
            if (k <= 0 || target == null) return 0;
            int guards = GuardReady(target) ? target.Stamina / Math.Max(1, Cfg.GuardStaminaPerHit) : 0;
            if (barrels <= 1) return Barrel(by, w, aimed, target, rounds, k, mult, critPct, faced, ref guards);
            int per = PelletCount(by, w), rest = per * (barrels - 1);
            double sum = 0, total = 0;
            for (int a = Math.Max(0, k - rest); a <= Math.Min(per, k); a++)
            {
                double p = Binom(per, a) * Binom(rest, k - a);
                total += p;
                int left = guards;
                int d = Barrel(by, w, aimed, target, rounds, a, mult, critPct, faced, ref left);
                for (int i = 0; i < barrels - 1; i++) d += Barrel(by, w, false, target, rounds, Share(k - a, barrels - 1, i), 1, critPct, faced, ref left);
                sum += p * d;
            }
            return total > 0 ? (int)Math.Round(sum / total) : 0;
        }


        private int Barrel(Unit by, WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult, int critPct, bool faced, ref int guards)
        {
            int d = PelletGuarded(by, w, aimed, target, rounds, k, mult, critPct, guards > 0);
            if (guards > 0 && PelletGuarded(by, w, aimed, target, rounds, k, mult, critPct, false) > 0) guards--;
            return faced ? AttackMath.Faced(this, by, target, d) : PastCuts(by, target, d);
        }

        internal int PelletAbsorbed(Unit by, WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult, int critPct)
        {
            if (k <= 0) return 0;
            return PelletAbsorbedBy(DamageLine.Pellets(this, by, w, aimed, target, rounds, k, mult, critPct), k, target, StrikeOf(w, rounds));
        }





        internal int PelletArmorCut(DamageCalc raw, int k, Unit t, ArmorStrike s, Pos? from = null) { return k <= 0 ? 0 : AttackMath.PelletFrac(this, raw, k, t, s, KitAgainst(t, from)).Ceil(); }


        internal int PelletAbsorbedBy(DamageCalc raw, int k, Unit t, ArmorStrike s) { return k <= 0 ? 0 : Math.Max(0, OverPenAp(raw, t, s).Ceil() - PelletArmorCut(raw, k, t, s)); }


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




        private Dictionary<string, double> PelletChains(ShotLine L)
        {
            var acc = new Dictionary<string, double>();
            List<Unit> cands = LineCandidates(L, L.Theta);
            if (cands.Count == 0 || L.Theta <= 0) return acc;
            IntegrateAll(L, cands, phi =>
            {
                var list = new List<KeyValuePair<string, double>>();
                Flight f = MakeFlight(L, cands, phi, ShotOutcome.None, true);
                Chain(f, 0, 1.0, "", list);
                return list;
            }, acc);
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


        internal struct PassNeed
        {
            public int No, Crit;
            public double P;
            public PassNeed(int no, int crit, double p) { No = no; Crit = crit; P = p; }
            public static readonly PassNeed All = new PassNeed(0, 0, 0);
            public static readonly PassNeed None = new PassNeed(-1, -1, 0);

            public static int Of(int k, int n) { return k > 0 && k < n ? k : -1; }
        }





        private static Dictionary<int, double[]> PassMix(Dictionary<string, double> chains, int n, Dictionary<int, PassNeed> need)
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
                runs.Add(new KeyValuePair<double, Dictionary<int, double[]>>(w, one.Count > 0 ? PassDistribution(chains, n, one) : new Dictionary<int, double[]>()));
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
                    if (!r.Value.TryGetValue(id, out d)) { double q; first.TryGetValue(id, out q); d = BinomDist(n, q); }
                    for (int k = 0; k <= n && k < d.Length; k++) pk[k] += r.Key * d[k];
                }
                mix[id] = pk;
            }
            return mix;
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





        private static Dictionary<int, double[]> PassDistribution(Dictionary<string, double> chains, int n, Dictionary<int, int> need)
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
                if (track.Count > 10 || n > 63) continue;
                var cur = new Dictionary<ulong, double> { { 0UL, 1.0 } };
                for (int p = 0; p < n; p++)
                {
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





        internal Dictionary<int, double[]> PelletSpread(ShotLine L, int n, Dictionary<int, double> one, Func<Unit, PassNeed> needOf,
            Func<Unit, Unit> shieldOf = null, Func<Unit, int, bool, int> lossOf = null, Func<Unit, double> critOf = null, bool passes = true, Func<Unit, int, bool, Unit> afterOf = null)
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
            foreach (Unit u in LineCandidates(L, L.Theta)) { PassNeed k = needOf(u); if (k.No >= 0 || k.Crit >= 0) need[u.Id] = k; }
            if (need.Count > 0) foreach (KeyValuePair<int, double[]> kv in PassMix(PelletChains(L), n, need)) spread[kv.Key] = kv.Value;
            if (shieldOf != null && lossOf != null) GuardFalls(L, n, one, need, null, spread, shieldOf, lossOf, critOf, passes, afterOf);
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
            List<Unit> cands = LineCandidates(L, L.Theta);
            if (cands.Count == 0 || L.Theta <= 0) return acc;
            var firsts = new Dictionary<int, double>();
            IntegrateAll(L, cands, phi => PelletLeaves(L, cands, phi), firsts);
            foreach (KeyValuePair<int, double> kv in firsts) if (kv.Key >= 0) acc[kv.Key] = kv.Value;
            return acc;
        }


        private void IntegrateAll<TKey>(ShotLine L, List<Unit> cands, Func<double, List<KeyValuePair<TKey, double>>> leaves, Dictionary<TKey, double> acc)
        {
            double H = L.Theta, hw = Ballistics.HalfWidth(Cfg);
            var cuts = new List<double> { -H, H };
            for (int i = 1; i < 48; i++) cuts.Add(-H + 2 * H * i / 48.0);
            foreach (Unit u in cands)
            {
                Pos up = PosOf(L, u);
                double bx, by;
                BodyOf(L, u, out bx, out by);
                double vx = bx - L.OX, vy = by - L.OY, D = Math.Sqrt(vx * vx + vy * vy);
                double a = Wrap(Math.Atan2(vy, vx) - L.Aim);
                double beta = Math.Asin(Math.Min(1.0, hw / Math.Max(1e-9, D)));
                cuts.Add(a - beta); cuts.Add(a + beta);

                foreach (Pos box in CoverGeometry.BoxesBeside(Grid, up))
                {
                    double h = Cfg.BoxSize / 2.0;
                    for (int k = 0; k < 4; k++)
                    {
                        double cx = box.X + ((k & 1) == 0 ? -h : h), cy = box.Y + ((k & 2) == 0 ? -h : h);
                        cuts.Add(Wrap(Math.Atan2(cy - L.OY, cx - L.OX) - L.Aim));
                    }
                }
            }
            cuts.Sort();
            double prev = double.NaN;
            foreach (double c0 in cuts)
            {
                double c = Math.Max(-H, Math.Min(H, c0));
                if (!double.IsNaN(prev) && c > prev + 1e-15) Integrate(leaves, prev, c, acc, 0, 2 * H);
                prev = double.IsNaN(prev) ? c : Math.Max(prev, c);
            }
        }

        private List<KeyValuePair<int, double>> PelletLeaves(ShotLine L, List<Unit> cands, double phi)
        {
            var list = new List<KeyValuePair<int, double>>();
            Flight f = MakeFlight(L, cands, phi, ShotOutcome.None, true);
            WalkLine(f, 0, 1.0, null, (w, e) => list.Add(new KeyValuePair<int, double>(e.Victim != null ? e.Victim.Id : -1, w)));
            return list;
        }

        private static string LeafKey<TKey>(List<KeyValuePair<TKey, double>> leaves)
        {
            var sb = new System.Text.StringBuilder();
            foreach (KeyValuePair<TKey, double> kv in leaves) sb.Append(kv.Key).Append(':').Append(Math.Round(kv.Value, 9).ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
            return sb.ToString();
        }

        private static void Integrate<TKey>(Func<double, List<KeyValuePair<TKey, double>>> leaves, double x0, double x1, Dictionary<TKey, double> acc, int depth, double span)
        {
            double width = x1 - x0, m = 0.5 * (x0 + x1), eps = Math.Min(1e-12, width * 1e-4);
            List<KeyValuePair<TKey, double>> mid = leaves(m);
            if (depth < 40 && width > 1e-10)
            {
                string km = LeafKey(mid);
                if (LeafKey(leaves(x0 + eps)) != km || LeafKey(leaves(x1 - eps)) != km)
                {
                    Integrate(leaves, x0, m, acc, depth + 1, span);
                    Integrate(leaves, m, x1, acc, depth + 1, span);
                    return;
                }
            }
            foreach (KeyValuePair<TKey, double> kv in mid)
            {
                double v;
                acc.TryGetValue(kv.Key, out v);
                acc[kv.Key] = v + kv.Value * width / span;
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

        private static double Binom(int n, int k)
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
            f.PassedThrough = true;
            f.PassFrom = from;
        }


        private int EnemyPelletLoss(Unit t, WeaponSpec w, Unit u, int k, int critPct, Pos? from = null)
        {
            return PelletLifeLoss(null, t, EnemyPelletHurt(t, w, u, k, critPct, from ?? u.Pos));
        }


        internal int EnemyPelletHurt(Unit t, WeaponSpec w, Unit u, int k, int critPct, Pos from, Pos? at = null)
        {
            return AttackMath.Cut(this, GuardWhen.InDamage, t, DamageLine.FoePellets(this, u, w, t, k, critPct, stand: from, at: at), EnemyStrike(u, w), from, k).Dmg;
        }


        private void EnemyPassPreview(ref FanHit me, ShotLine L, Unit u, WeaponSpec w, Unit tgt, Func<int, int> dmg)
        {
            int n = PelletCount(u, w);
            var need = new Dictionary<int, PassNeed>();
            foreach (Unit x in LineCandidates(L, L.Theta))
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










        private Dictionary<string, double> GuardFalls(ShotLine L, int n, Dictionary<int, double> odds, Dictionary<int, PassNeed> need, Dictionary<string, double> chains,
            Dictionary<int, double[]> passed, Func<Unit, Unit> shieldOf, Func<Unit, int, bool, int> lossOf, Func<Unit, double> critOf, bool passes, Func<Unit, int, bool, Unit> afterOf)
        {
            List<Unit> cands = LineCandidates(L, L.Theta);
            Unit boss = null, guard = null;
            int fallNo = 0, fallCrit = 0;
            foreach (Unit u in cands)
            {
                Unit s = shieldOf(u);
                if (s == null || !CanGoDown(s)) continue;
                var two = new List<Unit> { s, u };
                SortByMuzzle(L, two, 0);
                if (two[0] != u) continue;
                Unit g = s;
                int mn = PelletsToDown(g.Hp, n, j => lossOf(g, j, false)), mc = PelletsToDown(g.Hp, n, j => lossOf(g, j, true));
                if (mn <= 0 && mc <= 0) continue;
                boss = u; guard = g; fallNo = mn; fallCrit = mc;
                break;
            }
            if (boss == null) return null;
            double pc = critOf != null ? Math.Max(0, Math.Min(1, critOf(guard))) : 0;
            Dictionary<string, double> all = chains ?? PelletChains(L);
            var bare = new Dictionary<int, PassNeed>(need);
            bare.Remove(boss.Id);
            bare.Remove(guard.Id);

            double[,] first = CountJoint(all, n, bare, boss.Id, guard.Id, passes);
            if (first == null) return null;
            var pb = new double[n + 1];
            for (int a = 0; a <= n; a++) for (int k = 0; k <= n; k++) pb[a] += first[a, k];
            if (pb[0] >= 1 - 1e-12) return null;

            var who = new List<int> { guard.Id };
            string gid = guard.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), bid = boss.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foreach (KeyValuePair<string, double> kv in all)
            {
                string[] parts = kv.Key.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                int ag = Array.IndexOf(parts, gid), ab = Array.IndexOf(parts, bid);
                int at = ag < 0 ? ab : ab < 0 ? ag : Math.Min(ag, ab);
                for (int i = at + 1; passes && at >= 0 && i < parts.Length; i++)
                {
                    int id = int.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture);
                    if (id != boss.Id && !who.Contains(id)) who.Add(id);
                }
            }
            var mix = new Dictionary<int, double[]>();
            foreach (int id in who) mix[id] = new double[n + 1];
            var memo = new Dictionary<string, double[,]>();

            for (int a = 0; a <= n; a++)
            {
                if (pb[a] < 1e-15) continue;
                int left = n - a;
                for (int ci = 0; ci < 2; ci++)
                {
                    bool crit = ci == 1;
                    double wc = crit ? pc : 1 - pc;
                    if (wc < 1e-15 || a == 0 && crit) continue;
                    if (a == 0) wc = 1;
                    int fall = crit ? fallCrit : fallNo;
                    bool down = fall > 0 && a >= fall;
                    var needA = new Dictionary<int, PassNeed>(bare);
                    if (down && passes) needA[guard.Id] = PassNeed.All;
                    else if (!down && passes && left > 0)
                    {
                        Unit g = a > 0 ? afterOf(guard, a, crit) : guard;
                        var own = new PassNeed(PassNeed.Of(PelletsToDown(g.Hp, left, j => lossOf(g, j, false)), left), PassNeed.Of(PelletsToDown(g.Hp, left, j => lossOf(g, j, true)), left), pc);
                        if (own.No >= 0 || own.Crit >= 0) needA[guard.Id] = own;
                    }
                    PassNeed gn;
                    string mk = needA.TryGetValue(guard.Id, out gn) ? gn.No + "/" + gn.Crit + "/" + gn.P.ToString("R", System.Globalization.CultureInfo.InvariantCulture) : "-";
                    foreach (int id in who)
                    {
                        double[,] j;
                        if (!memo.TryGetValue(id + ":" + mk, out j))
                        {
                            j = CountJoint(all, n, needA, boss.Id, id, passes);
                            if (j == null) return null;
                            memo[id + ":" + mk] = j;
                        }
                        double[] d = mix[id];
                        for (int k = 0; k <= n; k++)
                        {
                            if (id == guard.Id && down) d[0] += wc * j[a, k];
                            else d[k] += wc * j[a, k];
                        }
                    }
                }
            }
            foreach (KeyValuePair<int, double[]> kv in mix) if (kv.Value[0] < 1 - 1e-12) passed[kv.Key] = kv.Value;
            if (passes && !need.ContainsKey(guard.Id)) need[guard.Id] = PassNeed.All;
            return all;
        }









        internal double[] GuardGoneFirst(ShotLine L, int n, Func<Unit, PassNeed> needOf, bool passes, Unit boss, Unit guard, Dictionary<string, double> chains, out double share)
        {
            share = 0;
            if (guard == null || !CanGoDown(guard)) return null;
            var two = new List<Unit> { guard, boss };
            SortByMuzzle(L, two, 0);
            if (two[0] != guard) return null;
            var need = new Dictionary<int, PassNeed>();
            foreach (Unit u in LineCandidates(L, L.Theta)) { if (u == boss) continue; PassNeed k = needOf(u); if (k.No >= 0 || k.Crit >= 0) need[u.Id] = k; }
            if (!need.ContainsKey(guard.Id)) return null;
            double[,] joint = GoneJoint(chains ?? PelletChains(L), n, need, boss.Id, guard.Id, passes);
            if (joint == null) return null;
            var gone = new double[n + 1];
            double hit = 0, down = 0;
            for (int k = 0; k <= n; k++)
            {
                double all = joint[k, 0] + joint[k, 1];
                gone[k] = all > 1e-15 ? joint[k, 1] / all : 0;
                if (k > 0) { hit += all; down += joint[k, 1]; }
            }
            if (down <= 1e-12) return null;
            share = hit > 1e-12 ? down / hit : 0;
            return gone;
        }


        internal static PassNeed DownNeed(Unit g, int n, Func<Unit, int, bool, int> lossOf, Func<Unit, double> critOf)
        {
            int no = PelletsToDown(g.Hp, n, j => lossOf(g, j, false)), crit = PelletsToDown(g.Hp, n, j => lossOf(g, j, true));
            return new PassNeed(no > 0 ? no : -1, crit > 0 ? crit : -1, critOf != null ? Math.Max(0, Math.Min(1, critOf(g))) : 0);
        }





        private static double[,] GoneJoint(Dictionary<string, double> chains, int n, Dictionary<int, PassNeed> need, int bossId, int guardId, bool passes)
        {
            var joint = new double[n + 1, 2];
            bool ok = WalkPellets(chains, n, need, new List<int> { bossId, guardId }, passes, (w, full, cur) =>
            {
                foreach (KeyValuePair<ulong, double> st in cur)
                {
                    int kb = (int)(st.Key & 63UL), kg = (int)((st.Key >> 6) & 63UL);
                    joint[kb, full[1] >= 0 && kg >= full[1] ? 1 : 0] += w * st.Value;
                }
            });
            return ok ? joint : null;
        }





        private static double[,] CountJoint(Dictionary<string, double> chains, int n, Dictionary<int, PassNeed> need, int aId, int bId, bool passes)
        {
            var joint = new double[n + 1, n + 1];
            var track = new List<int> { aId, bId };
            bool ok = WalkPellets(chains, n, need, track, passes, (w, full, cur) =>
            {
                int ts = track.Count * 6;
                foreach (KeyValuePair<ulong, double> st in cur) joint[(int)(st.Key & 63UL), (int)((st.Key >> ts) & 63UL)] += w * st.Value;
            }, 1);
            return ok ? joint : null;
        }







        private static bool WalkPellets(Dictionary<string, double> chains, int n, Dictionary<int, PassNeed> need, List<int> track, bool passes, Action<double, int[], Dictionary<ulong, double>> sink, int tally = -1)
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

            for (int t = 0; passes && t < track.Count; t++)
                foreach (KeyValuePair<int[], double> c in list)
                {
                    int at = Array.IndexOf(c.Key, track[t]);
                    for (int i = 0; i < at; i++) if (need.ContainsKey(c.Key[i]) && !track.Contains(c.Key[i])) track.Add(c.Key[i]);
                }
            int ts = track.Count;
            if (ts + (tally >= 0 ? 1 : 0) > 10 || n > 63) return false;
            var vary = new List<int>();
            foreach (int id in track) { PassNeed k; if (need.TryGetValue(id, out k) && k.No != k.Crit && k.P > 1e-9 && k.P < 1 - 1e-9) vary.Add(id); }
            if (vary.Count > 5) vary.Clear();
            var full = new int[track.Count];
            for (int mask = 0; mask < 1 << vary.Count; mask++)
            {
                double w = 1;
                for (int s = 0; s < track.Count; s++)
                {
                    PassNeed k;
                    if (!need.TryGetValue(track[s], out k)) { full[s] = -1; continue; }
                    int at = vary.IndexOf(track[s]);
                    bool crit = at >= 0 ? ((mask >> at) & 1) == 1 : k.P >= 1 - 1e-9;
                    if (at >= 0) w *= crit ? k.P : 1 - k.P;
                    full[s] = crit ? k.Crit : k.No;
                }
                if (w < 1e-15) continue;
                var cur = new Dictionary<ulong, double> { { 0UL, 1.0 } };
                for (int p = 0; p < n; p++)
                {
                    var next = new Dictionary<ulong, double>();
                    foreach (KeyValuePair<ulong, double> st in cur)
                    {
                        Add(next, st.Key, st.Value * Math.Max(0, 1.0 - any));
                        foreach (KeyValuePair<int[], double> c in list)
                        {
                            ulong key = st.Key;
                            foreach (int id in c.Key)
                            {
                                int slot = track.IndexOf(id);
                                if (slot < 0) break;
                                if (slot == tally) key += 1UL << (ts * 6);
                                int have = (int)((key >> (slot * 6)) & 63UL);
                                if (passes && full[slot] >= 0 && have >= full[slot]) continue;
                                key += 1UL << (slot * 6);
                                break;
                            }
                            Add(next, key, st.Value * c.Value);
                        }
                    }
                    cur = next;
                }
                sink(w, full, cur);
            }
            return true;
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

            var need = new Dictionary<int, PassNeed>();
            if (rounds != AmmoKind.NonLethal)
                foreach (Unit u in LineCandidates(L, L.Theta))
                {
                    if (ShieldFor(by, u) != null || !CanGoDown(u)) continue;
                    int mul = u == t && RangedSneak(by, w, t) ? RangedSneakMulOf(Cfg) : 1;
                    Unit v = u;
                    var k = new PassNeed(PassNeed.Of(PelletsToDown(v.Hp, n, j => LandedLoss(v, BarrelDamage(by, w, aimed, v, rounds, j, barrels, mul, 100, false))), n),
                        PassNeed.Of(PelletsToDown(v.Hp, n, j => LandedLoss(v, BarrelDamage(by, w, aimed, v, rounds, j, barrels, mul, Cfg.CritDamagePct, false))), n), CritChance(by, Ways.Gun, w, v) / 1000.0);
                    if (k.No >= 0 || k.Crit >= 0) need[u.Id] = k;
                }
            Dictionary<string, double> chains = need.Count > 0 ? PelletChains(L) : null;
            Dictionary<int, double[]> passed = chains != null ? PassMix(chains, n, need) : new Dictionary<int, double[]>();
            var own = new Dictionary<int, PassNeed>(need);
            Dictionary<string, double> lines = chains;
            Func<Unit, int, bool, int> loss = (g, k, c) => LandedLoss(g, BarrelDamage(by, w, aimed, g, rounds, k, barrels, 1, c ? Cfg.CritDamagePct : 100, false));
            Func<Unit, double> critOf = g => CritChance(by, Ways.Gun, w, g) / 1000.0;
            chains = GuardFalls(L, n, odds, need, chains, passed, u => ShieldFor(by, u), loss, critOf, rounds != AmmoKind.NonLethal,
                (g, k, c) => AttackResolver.GhostAfter(this, by, g, BarrelDamage(by, w, aimed, g, rounds, k, barrels, 1, c ? Cfg.CritDamagePct : 100, false), PelletStrike(StrikeOf(w, rounds), k).Tear)) ?? chains;
            var list = new List<FanHit>();
            foreach (Unit u in BlastPeople(L, cells, id => { double q; return passed.ContainsKey(id) || odds.TryGetValue(id, out q) && q > 1e-12; }))
            {
                double q;
                odds.TryGetValue(u.Id, out q);
                Unit shield = ShieldFor(by, u);
                double gone;
                double[] goneAt = GuardGoneFirst(L, n, rounds != AmmoKind.NonLethal ? x => { PassNeed k; return own.TryGetValue(x.Id, out k) ? k : PassNeed.None; } : (Func<Unit, PassNeed>)(x => DownNeed(x, n, loss, critOf)),
                    rounds != AmmoKind.NonLethal, u, shield, lines, out gone);
                Unit after = goneAt != null ? ShieldFor(by, u, shield) ?? u : u;
                Unit recv = shield != null && gone < 0.5 ? shield : after;
                Func<int, int> dmg = k => BarrelDamage(by, w, aimed, recv, rounds, k, barrels);
                if (goneAt != null) dmg = k => (int)Math.Round((1 - goneAt[k]) * BarrelDamage(by, w, aimed, shield, rounds, k, barrels) + goneAt[k] * BarrelDamage(by, w, aimed, after, rounds, k, barrels));
                FanHit hit = PelletHit(u, PosOf(L, u), q, n, dmg, CritChance(by, Ways.Gun, w, recv));
                if (recv != u) hit.ShieldId = recv.Id;
                double[] pk;
                if (passed.TryGetValue(u.Id, out pk)) Passed(ref hit, pk, dmg, PassSource(chains, u.Id, need.ContainsKey));
                if (u == t && RangedSneak(by, w, t))
                {
                    int sm = RangedSneakMulOf(Cfg);
                    Func<int, int> sd = goneAt != null ? k => (int)Math.Round((1 - goneAt[k]) * BarrelDamage(by, w, aimed, shield, rounds, k, barrels) + goneAt[k] * BarrelDamage(by, w, aimed, after, rounds, k, barrels, after == u ? sm : 1))
                        : (Func<int, int>)(k => BarrelDamage(by, w, aimed, recv, rounds, k, barrels, recv == u ? sm : 1));
                    double avg, any;
                    int mn, mx;
                    if (hit.Dist != null) PelletStatsOf(hit.Dist, sd, out avg, out mn, out mx, out any);
                    else PelletStats(q, n, sd, out avg, out mn, out mx, out any);
                    sneak = (int)Math.Round(avg);
                }                list.Add(hit);
            }
            return list;
        }
    }
}
