using System;
using System.Collections.Generic;

namespace NightRun.Rules
{











    public sealed partial class Battle
    {

        public int PelletCount(Unit shooter, WeaponSpec w)
        {
            int n = w.Pellets;
            if (shooter != null && shooter.FeelsPain && shooter.Pain >= Cfg.PainSevereFrom) n -= Cfg.ShotgunPainPelletLoss;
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
            var b = new Battle(new RoomSetup { Map = map, Loadout = new Loadout() }, c, 1);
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
            return L;
        }


        private double PelletAngle(ShotLine L)
        {
            double u = (_spread.NextU64() >> 11) * (1.0 / 9007199254740992.0);
            return (2.0 * u - 1.0) * L.Theta;
        }


        private Dictionary<int, int> FirePellets(ShotLine L, int n, List<BulletEnd> ends)
        {
            var counts = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
            {
                double phi = PelletAngle(L);
                Flight f = MakeFlight(L, LineCandidates(L, Math.Abs(phi)), phi, ShotOutcome.None, true);
                BulletEnd res = default(BulletEnd);
                WalkLine(f, 0, 1.0, true, (w, e) => res = e);
                ends.Add(res);
                if (res.Victim != null) { int c; counts.TryGetValue(res.Victim.Id, out c); counts[res.Victim.Id] = c + 1; }
            }
            return counts;
        }


        public Dictionary<int, int> RollPellets(ShotLine L, int n) { return FirePellets(L, n, new List<BulletEnd>()); }


        private void EmitPellets(ShotLine L, List<BulletEnd> ends)
        {
            int sid = L.Shooter == null || L.Shooter.IsAlly ? 0 : L.Shooter.Id;
            for (int i = 0; i < ends.Count; i++)
            {
                BulletEnd e = ends[i];
                Emit(EventType.ShotgunPellet, sid, e.Victim != null ? e.Victim.Id : -1, i, L.From, e.Cell);
                if (!RecordEvents || Events.Count == 0) continue;
                BattleEvent ev = Events[Events.Count - 1];
                ev.Outcome = (int)(e.Victim != null ? ShotOutcome.Hit : e.Stuck ? ShotOutcome.Cover : ShotOutcome.Pass);
                ev.StartX = (int)Math.Round(L.OX * 1000.0);
                ev.StartY = (int)Math.Round(L.OY * 1000.0);
                ev.HasStart = true;
                ev.EndX = (int)Math.Round(e.EndX * 1000.0);
                ev.EndY = (int)Math.Round(e.EndY * 1000.0);
                Events[Events.Count - 1] = ev;
            }
        }




        private List<Unit> BlastPeople(ShotLine L, List<Pos> fan, Func<int, bool> touched)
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




        private DamageCalc PelletRaw(WeaponSpec w, bool aimed, AmmoKind rounds, int k)
        {
            int base0 = Math.Max(0, k) * Weapons.PelletDamageOf(Cfg, w);
            DamageCalc d = aimed ? AimedCalcWith(Cfg, base0, AimLayers, 0) : DamageCalc.Of(base0);
            return d.Pct(AmmoDamagePct(rounds));
        }


        public int PelletDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult = 1, int critPct = 100)
        {
            if (k <= 0 || target == null) return 0;
            DamageCalc raw = PelletRaw(w, aimed, rounds, k).Mul(Math.Max(1, mult), 1).Pct(critPct);
            return PelletArmorCut(raw, k, target, StrikeOf(w, rounds));
        }

        private int PelletAbsorbed(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult, int critPct)
        {
            if (k <= 0) return 0;
            return PelletAbsorbedBy(PelletRaw(w, aimed, rounds, k).Mul(Math.Max(1, mult), 1).Pct(critPct), k, target, StrikeOf(w, rounds));
        }





        internal int PelletArmorCut(DamageCalc raw, int k, Unit t, ArmorStrike s) { return k <= 0 ? 0 : PelletArmorFrac(raw, k, t, s).Ceil(); }

        private DamageCalc PelletArmorFrac(DamageCalc raw, int k, Unit t, ArmorStrike s)
        {
            DamageCalc total = OverPenAp(raw, t, s);
            if (t.Kit != null && k > 0) total = t.Kit.Absorb(total.Mul(1, k), s.Pierce, Cfg).Mul(k, 1);
            return total.Sub(ArmorCutPoints(t));
        }


        internal int PelletAbsorbedBy(DamageCalc raw, int k, Unit t, ArmorStrike s) { return k <= 0 ? 0 : Math.Max(0, OverPenAp(raw, t, s).Ceil() - PelletArmorCut(raw, k, t, s)); }


        internal static ArmorStrike PelletStrike(ArmorStrike s, int k) { return ArmorStrike.Of(s.Pierce, s.Tear * Math.Max(0, k), s.Ap); }


        private void EnemyPelletsHurt(Unit t, DamageCalc raw, int k, ArmorStrike s)
        {
            DamageCalc over = OverPenAp(raw, t, s), cut = PelletArmorFrac(raw, k, t, s);
            int noGuard = cut.Ceil();
            int absorbed = Math.Max(0, over.Ceil() - noGuard), guarded = -1, dmg = noGuard;
            if (GuardReady(t) && noGuard > 0)
            {
                dmg = cut.Pct(100 - Cfg.GuardBlockPct).Ceil();
                guarded = noGuard - dmg;
            }
            Hurt(t, dmg, WeaponClass.Gun, false, absorbed, false, guarded, strike: PelletStrike(s, k));
        }


        public DamageCalc EnemyPelletRaw(WeaponSpec w, int k) { return DamageCalc.Of(Math.Max(0, k) * Weapons.PelletDamageOf(Cfg, w)).Pct(EnemyDamagePct); }







        private void FireShotgun(int hand, HeldItem held, Unit t, Pos aim, Pos origin, bool aimed, int sneakMul = 1)
        {
            WeaponSpec w = held.Weapon;
            int band = ShotgunBand(ActingAlly, ActingAlly.Pos, aim);
            List<Pos> fan = ShotgunCells(ActingAlly.Pos, origin, aim, w);
            ShotLine L = PelletLine(ActingAlly, ActingAlly.Pos, origin, w, t, aim);
            var ends = new List<BulletEnd>();
            Dictionary<int, int> counts = FirePellets(L, PelletCount(ActingAlly, w), ends);
            List<Unit> who = BlastPeople(L, fan, id => counts.ContainsKey(id));

            var critBy = new Dictionary<int, int>();
            foreach (Unit u in who) critBy[u.Id] = CritChance(w, u);
            Emit(EventType.ShotgunBlast, ActingAlly.Id, band, who.Count, origin, aim);
            EmitPellets(L, ends);
            int n = 0;
            bool zeroUsed = false;
            foreach (Unit u in who)
            {
                bool first = !zeroUsed && (u == t || u.Pos == aim);
                if (first) zeroUsed = true;
                int idx = first ? 0 : ++n;
                Stats.BulletsFired++;
                int k;
                counts.TryGetValue(u.Id, out k);
                if (k <= 0) { Emit(EventType.ShotMiss, ActingAlly.Id, u.Id, idx, origin, u.Pos); continue; }
                Stats.BulletsHit++;
                Unit shield = ShieldFor(u);
                if (shield != null)
                {
                    Emit(EventType.ShotHit, ActingAlly.Id, shield.Id, idx, origin, shield.Pos);
                    Emit(EventType.Shielded, u.Id, shield.Id, idx, origin, shield.Pos);
                    int sc = RollCrit(CritChance(w, shield), ActingAlly, shield, idx);
                    Hurt(shield, PelletDamage(w, aimed, shield, held.Rounds, k, 1, sc), WeaponClass.Gun, held.Rounds == AmmoKind.NonLethal, PelletAbsorbed(w, aimed, shield, held.Rounds, k, 1, sc), strike: PelletStrike(StrikeOf(w, held.Rounds), k));
                    OnPlayerAttacked(shield);
                    continue;
                }
                Emit(EventType.ShotHit, ActingAlly.Id, u.Id, idx, origin, u.Pos);
                int mul = u == t ? sneakMul : 1;
                int cp;
                critBy.TryGetValue(u.Id, out cp);
                int crit = RollCrit(cp, ActingAlly, u, idx);
                Hurt(u, PelletDamage(w, aimed, u, held.Rounds, k, mul, crit), WeaponClass.Gun, held.Rounds == AmmoKind.NonLethal, PelletAbsorbed(w, aimed, u, held.Rounds, k, mul, crit), strike: PelletStrike(StrikeOf(w, held.Rounds), k));
                if (u != t) OnPlayerAttacked(u);
            }
        }






        private void EnemyFireShotgun(Unit u, HeldItem g, Pos origin, Pos aim, int blasts)
        {
            WeaponSpec w = g.Weapon;
            Unit tgt = TargetFor(u);
            int critP = Dummies ? 0 : CritChance(w, tgt);
            for (int b = 0; b < blasts && g.Loaded > 0; b++)
            {
                if (b > 0 && (tgt.Down || IsOver)) break;
                g.Loaded--;
                EnemyWear(w, 1);
                List<Pos> fan = ShotgunFan(u, u.Pos, aim);
                ShotLine L = PelletLine(u, u.Pos, origin, w, null, aim);
                var ends = new List<BulletEnd>();
                Dictionary<int, int> counts = FirePellets(L, PelletCount(u, w), ends);
                List<Unit> who = BlastPeople(L, fan, id => counts.ContainsKey(id));
                Emit(EventType.ShotgunBlast, u.Id, ShotgunBand(u, u.Pos, aim), who.Count, origin, aim);
                EmitPellets(L, ends);
                int n = 0;
                bool zeroUsed = false;
                foreach (Unit t in who)
                {
                    bool first = !zeroUsed && t.Pos == aim;
                    if (first) zeroUsed = true;
                    int idx = first ? 0 : ++n;
                    int k;
                    counts.TryGetValue(t.Id, out k);
                    if (k <= 0) { Emit(EventType.EnemyShotMiss, u.Id, t.Id, idx, origin, t.Pos); continue; }
                    Emit(EventType.EnemyShotHit, u.Id, t.Id, idx, origin, t.Pos);
                    if (t.IsAlly)
                    {
                        Stats.EnemyHits++;
                        int crit = RollCrit(critP, u, t, idx);
                        EnemyPelletsHurt(t, EnemyPelletRaw(w, k).Pct(crit), k, EnemyStrike(u, w));
                    }
                    else EnemyPelletsHurt(t, EnemyPelletRaw(w, k), k, EnemyStrike(u, w));
                }
            }
        }








        public Dictionary<int, double> PelletOdds(ShotLine L)
        {
            var acc = new Dictionary<int, double>();
            List<Unit> cands = LineCandidates(L, L.Theta);
            if (cands.Count == 0 || L.Theta <= 0) return acc;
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
                if (!double.IsNaN(prev) && c > prev + 1e-15) Integrate(L, cands, prev, c, acc, 0, 2 * H);
                prev = double.IsNaN(prev) ? c : Math.Max(prev, c);
            }
            return acc;
        }

        private List<KeyValuePair<int, double>> PelletLeaves(ShotLine L, List<Unit> cands, double phi)
        {
            var list = new List<KeyValuePair<int, double>>();
            Flight f = MakeFlight(L, cands, phi, ShotOutcome.None, true);
            WalkLine(f, 0, 1.0, false, (w, e) => list.Add(new KeyValuePair<int, double>(e.Victim != null ? e.Victim.Id : -1, w)));
            return list;
        }

        private static string LeafKey(List<KeyValuePair<int, double>> leaves)
        {
            var sb = new System.Text.StringBuilder();
            foreach (KeyValuePair<int, double> kv in leaves) sb.Append(kv.Key).Append(':').Append(Math.Round(kv.Value, 9).ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
            return sb.ToString();
        }

        private void Integrate(ShotLine L, List<Unit> cands, double x0, double x1, Dictionary<int, double> acc, int depth, double span)
        {
            double width = x1 - x0, m = 0.5 * (x0 + x1), eps = Math.Min(1e-12, width * 1e-4);
            List<KeyValuePair<int, double>> mid = PelletLeaves(L, cands, m);
            if (depth < 40 && width > 1e-10)
            {
                string km = LeafKey(mid);
                if (LeafKey(PelletLeaves(L, cands, x0 + eps)) != km || LeafKey(PelletLeaves(L, cands, x1 - eps)) != km)
                {
                    Integrate(L, cands, x0, m, acc, depth + 1, span);
                    Integrate(L, cands, m, x1, acc, depth + 1, span);
                    return;
                }
            }
            foreach (KeyValuePair<int, double> kv in mid)
            {
                if (kv.Key < 0) continue;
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
            double cdf = 0;
            int k05 = -1, k95 = -1;
            for (int k = 0; k <= n; k++)
            {
                double pk = Binom(n, k) * Math.Pow(q, k) * Math.Pow(1 - q, n - k);
                int d = k > 0 ? dmg(k) : 0;
                avg += pk * d;
                cdf += pk;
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





        private List<FanHit> YourPelletFan(WeaponSpec w, bool aimed, AmmoKind rounds, Pos origin, Pos aim, Unit t, List<Pos> cells)
        {
            ShotLine L = PelletLine(ActingAlly, ActingAlly.Pos, origin, w, t, aim);
            int n = PelletCount(ActingAlly, w);
            Dictionary<int, double> odds = PelletOdds(L);
            var list = new List<FanHit>();
            foreach (Unit u in BlastPeople(L, cells, id => { double q; return odds.TryGetValue(id, out q) && q > 1e-12; }))
            {
                if (u.IsAlly) continue;
                double q;
                odds.TryGetValue(u.Id, out q);
                Unit recv = ShieldFor(u) ?? u;
                list.Add(PelletHit(u, PosOf(L, u), q, n, k => PelletDamage(w, aimed, recv, rounds, k), CritChance(w, recv)));
            }
            return list;
        }
    }
}
