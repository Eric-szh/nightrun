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


        private double PelletAngle(ShotLine L)
        {
            double u = (_spread.NextU64() >> 11) * (1.0 / 9007199254740992.0);
            return (2.0 * u - 1.0) * L.Theta;
        }


        private Dictionary<int, int> FirePellets(ShotLine L, int n, List<BulletEnd> ends, List<Flight> flights = null)
        {
            var counts = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
            {
                double phi = PelletAngle(L);
                Flight f = MakeFlight(L, LineCandidates(L, Math.Abs(phi)), phi, ShotOutcome.None, true);
                BulletEnd res = default(BulletEnd);
                WalkLine(f, 0, 1.0, true, (w, e) => res = e);
                ends.Add(res);
                if (flights != null) flights.Add(f);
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





        private int BarrelDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int barrels, int mult = 1)
        {
            if (barrels <= 1 || k <= 0) return PelletDamage(w, aimed, target, rounds, k, mult);
            int per = PelletCount(ActingAlly, w), rest = per * (barrels - 1);
            double sum = 0, total = 0;
            for (int a = Math.Max(0, k - rest); a <= Math.Min(per, k); a++)
            {
                double p = Binom(per, a) * Binom(rest, k - a);
                total += p;
                int d = PelletDamage(w, aimed, target, rounds, a, mult);
                for (int i = 0; i < barrels - 1; i++) d += PelletDamage(w, false, target, rounds, Share(k - a, barrels - 1, i));
                sum += p * d;
            }
            return total > 0 ? (int)Math.Round(sum / total) : 0;
        }

        private int PelletAbsorbed(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int k, int mult, int critPct)
        {
            if (k <= 0) return 0;
            return PelletAbsorbedBy(PelletRaw(w, aimed, rounds, k).Mul(Math.Max(1, mult), 1).Pct(critPct), k, target, StrikeOf(w, rounds));
        }





        internal int PelletArmorCut(DamageCalc raw, int k, Unit t, ArmorStrike s, Pos? from = null) { return k <= 0 ? 0 : PelletArmorFrac(raw, k, t, s, KitAgainst(t, from)).Ceil(); }

        private DamageCalc PelletArmorFrac(DamageCalc raw, int k, Unit t, ArmorStrike s, ArmorKit kit)
        {
            DamageCalc total = OverPenAp(raw, kit, s);
            if (kit != null && k > 0) total = kit.Absorb(total.Mul(1, k), s.Pierce, Cfg).Mul(k, 1);
            return total.Sub(ArmorCutPoints(t));
        }


        internal int PelletAbsorbedBy(DamageCalc raw, int k, Unit t, ArmorStrike s) { return k <= 0 ? 0 : Math.Max(0, OverPenAp(raw, t, s).Ceil() - PelletArmorCut(raw, k, t, s)); }


        internal static ArmorStrike PelletStrike(ArmorStrike s, int k) { return ArmorStrike.Of(s.Pierce, s.Tear * Math.Max(0, k), s.Ap); }


        private void EnemyPelletsHurt(Unit t, DamageCalc raw, int k, ArmorStrike s, Unit from = null)
        {
            int absorbed, guarded;
            int dmg = EnemyPelletDamage(t, raw, k, s, out absorbed, out guarded, from);
            Hurt(t, dmg, WeaponClass.Gun, false, absorbed, false, guarded, strike: PelletStrike(s, k));
        }


        private int EnemyPelletDamage(Unit t, DamageCalc raw, int k, ArmorStrike s, out int absorbed, out int guarded, Unit from = null)
        {
            ArmorKit kit = KitAgainst(t, from != null ? from.Pos : (Pos?)null);
            DamageCalc over = OverPenAp(raw, kit, s), cut = PelletArmorFrac(raw, k, t, s, kit);
            int noGuard = cut.Ceil();
            absorbed = Math.Max(0, over.Ceil() - noGuard);
            guarded = -1;
            int dmg = noGuard;
            if (GuardReady(t) && noGuard > 0)
            {
                dmg = cut.Pct(100 - Cfg.GuardBlockPct).Ceil();
                guarded = noGuard - dmg;
            }
            return dmg;
        }


        public DamageCalc EnemyPelletRaw(WeaponSpec w, int k) { return DamageCalc.Of(Math.Max(0, k) * Weapons.PelletDamageOf(Cfg, w)).Pct(EnemyDamagePct); }







        private void FireShotgun(int hand, HeldItem held, Unit t, Pos aim, Pos origin, bool aimed, int sneakMul = 1)
        {
            WeaponSpec w = held.Weapon;
            int band = ShotgunBand(ActingAlly, ActingAlly.Pos, aim);
            List<Pos> fan = ShotgunCells(ActingAlly.Pos, origin, aim, w);
            ShotLine L = PelletLine(ActingAlly, ActingAlly.Pos, origin, w, t, aim);
            var ends = new List<BulletEnd>();
            var flights = new List<Flight>();
            Dictionary<int, int> counts = FirePellets(L, PelletCount(ActingAlly, w), ends, flights);
            List<Unit> who = BlastPeople(L, fan, id => counts.ContainsKey(id));
            SortByMuzzle(L, who, 0);

            var critBy = new Dictionary<int, int>();
            foreach (Unit u in who) critBy[u.Id] = CritChance(w, u);
            Emit(EventType.ShotgunBlast, ActingAlly.Id, band, who.Count, origin, aim);
            int blast = RecordEvents ? Events.Count - 1 : -1;
            EmitPellets(L, ends);
            ShotVolley vol = RecordEvents ? new ShotVolley { Kind = VolleyKind.Pellets, Round = Round, ShooterId = ActingAlly.Id, TargetId = t != null ? t.Id : -1, Gun = w, Mode = w.ModeNow, Rounds = held.Rounds } : null;
            int n = 0;
            bool zeroUsed = false;
            for (int i = 0; i < who.Count; i++)
            {
                Unit u = who[i];
                bool first = !zeroUsed && (u == t || u.Pos == aim);
                if (first) zeroUsed = true;
                int idx = first ? 0 : ++n;
                Stats.BulletsFired++;
                int k;
                counts.TryGetValue(u.Id, out k);
                ShotReport rep = ShotReport.AddPerson(vol, u.Id, k);
                int ev0 = Events.Count;
                if (k <= 0)
                {
                    Emit(EventType.ShotMiss, ActingAlly.Id, u.Id, idx, origin, u.Pos);
                    if (rep != null) rep.Attach(Events, ev0);
                    continue;
                }
                Stats.BulletsHit++;
                Unit shield = ShieldFor(u);
                if (shield != null)
                {
                    Emit(EventType.ShotHit, ActingAlly.Id, shield.Id, idx, origin, shield.Pos);
                    Emit(EventType.Shielded, u.Id, shield.Id, idx, origin, shield.Pos);
                    int scp = CritChance(w, shield);
                    int sc = RollCrit(scp, ActingAlly, shield, idx);
                    if (rep != null)
                    {
                        rep.Attach(Events, ev0);
                        rep.ShieldId = shield.Id;
                        NotePelletDamage(rep, w, aimed, shield, held.Rounds, k, 1, sc, scp);
                    }
                    int sev = Events.Count;
                    Hurt(shield, PelletDamage(w, aimed, shield, held.Rounds, k, 1, sc), WeaponClass.Gun, held.Rounds == AmmoKind.NonLethal, PelletAbsorbed(w, aimed, shield, held.Rounds, k, 1, sc), strike: PelletStrike(StrikeOf(w, held.Rounds), k));
                    if (rep != null) rep.After(shield, Events, sev);
                    OnPlayerAttacked(shield);
                    continue;
                }
                Emit(EventType.ShotHit, ActingAlly.Id, u.Id, idx, origin, u.Pos);
                int mul = u == t ? sneakMul : 1;
                int cp;
                if (!critBy.TryGetValue(u.Id, out cp)) cp = CritChance(w, u);
                int crit = RollCrit(cp, ActingAlly, u, idx);

                int need = held.Rounds != AmmoKind.NonLethal && CanGoDown(u)
                    ? PelletsToDown(u.Hp, k, j => PelletLifeLoss(u, PelletDamage(w, aimed, u, held.Rounds, j, mul, crit))) : 0;
                if (rep != null)
                {
                    rep.Attach(Events, ev0);
                    NotePelletDamage(rep, w, aimed, u, held.Rounds, k, mul, crit, cp);
                }
                int hev = Events.Count;
                Hurt(u, PelletDamage(w, aimed, u, held.Rounds, k, mul, crit), WeaponClass.Gun, held.Rounds == AmmoKind.NonLethal, PelletAbsorbed(w, aimed, u, held.Rounds, k, mul, crit), strike: PelletStrike(StrikeOf(w, held.Rounds), k));
                if (rep != null) rep.After(u, Events, hev);
                if (u != t) OnPlayerAttacked(u);
                PassOnDown(L, flights, ends, counts, u, need, who, i, blast);
            }
            if (vol != null) vol.Pellets = PelletShot.Of(this, L, ends, who);
        }


        private void NotePelletDamage(ShotReport r, WeaponSpec w, bool aimed, Unit u, AmmoKind rounds, int k, int mul, int crit, int critPermille)
        {
            r.Before(u);
            r.Base = Math.Max(0, k) * Weapons.PelletDamageOf(Cfg, w);
            r.Layers = aimed ? AimLayers : 0;
            r.AmmoPct = AmmoDamagePct(rounds);
            r.Mul = Math.Max(1, mul);
            r.CritPct = crit;
            r.CritPermille = critPermille;
            r.Raw = OverPenAp(PelletRaw(w, aimed, rounds, k).Mul(r.Mul, 1).Pct(crit), u, StrikeOf(w, rounds)).Ceil();
        }






        private int EnemyFireShotgun(Unit u, HeldItem g, Pos origin, Pos aim, int blasts)
        {
            int fired = 0;
            WeaponSpec w = g.Weapon;
            Unit tgt = TargetFor(u);
            int critP = Dummies ? 0 : CritChance(w, tgt);
            for (int b = 0; b < blasts && g.Loaded > 0; b++)
            {
                if (b > 0 && w.Barrels == 0 && (tgt.Down || IsOver)) break;
                g.Loaded--;
                fired++;
                EnemyWear(w, 1);
                List<Pos> fan = ShotgunFan(u, u.Pos, aim);
                ShotLine L = PelletLine(u, u.Pos, origin, w, null, aim);
                var ends = new List<BulletEnd>();
                var flights = new List<Flight>();
                Dictionary<int, int> counts = FirePellets(L, PelletCount(u, w), ends, flights);
                List<Unit> who = BlastPeople(L, fan, id => counts.ContainsKey(id));
                SortByMuzzle(L, who, 0);
                Emit(EventType.ShotgunBlast, u.Id, ShotgunBand(u, u.Pos, aim), who.Count, origin, aim);
                int blast = RecordEvents ? Events.Count - 1 : -1;
                EmitPellets(L, ends);
                ShotVolley vol = RecordEvents ? new ShotVolley { Kind = VolleyKind.Pellets, Round = Round, ShooterId = u.Id, TargetId = tgt.Id, Gun = w, Mode = FireMode.Single, Rounds = AmmoKind.Standard } : null;
                int n = 0;
                bool zeroUsed = false;
                for (int i = 0; i < who.Count; i++)
                {
                    Unit t = who[i];
                    bool first = !zeroUsed && t.Pos == aim;
                    if (first) zeroUsed = true;
                    int idx = first ? 0 : ++n;
                    int k;
                    counts.TryGetValue(t.Id, out k);
                    ShotReport rep = ShotReport.AddPerson(vol, t.Id, k);
                    int ev0 = Events.Count;
                    if (k <= 0)
                    {
                        Emit(EventType.EnemyShotMiss, u.Id, t.Id, idx, origin, t.Pos);
                        if (rep != null) rep.Attach(Events, ev0);
                        continue;
                    }
                    Emit(EventType.EnemyShotHit, u.Id, t.Id, idx, origin, t.Pos);
                    int crit = 100;
                    if (t.IsAlly)
                    {
                        Stats.EnemyHits++;
                        crit = RollCrit(critP, u, t, idx);
                    }
                    int need = CanGoDown(t) ? PelletsToDown(t.Hp, k, j => EnemyPelletLoss(t, w, u, j, crit)) : 0;
                    if (rep != null)
                    {
                        rep.Attach(Events, ev0);
                        rep.Before(t);
                        rep.Base = EnemyPelletRaw(w, k).Ceil();
                        rep.CritPct = crit; rep.CritPermille = t.IsAlly ? critP : 0;
                        rep.Raw = OverPenAp(EnemyPelletRaw(w, k).Pct(crit), t, EnemyStrike(u, w)).Ceil();
                    }
                    int hev = Events.Count;
                    EnemyPelletsHurt(t, EnemyPelletRaw(w, k).Pct(crit), k, EnemyStrike(u, w), u);
                    if (rep != null) rep.After(t, Events, hev);
                    PassOnDown(L, flights, ends, counts, t, need, who, i, blast);
                }
                if (vol != null) vol.Pellets = PelletShot.Of(this, L, ends, who);
            }
            return fired;
        }




        private static int PelletsToDown(int hp, int n, Func<int, int> loss)
        {
            for (int k = 1; k <= n; k++) if (loss(k) >= hp) return k;
            return 0;
        }


        private int PelletLifeLoss(Unit t, int d)
        {
            d = Math.Max(0, d - CardCut(t) - PlayerNumbCut(t));
            return Math.Max(0, d - TempOf(t));
        }


        private bool CanGoDown(Unit t) { return !t.Down && !HoldsOn(t) && !(t.IsAlly && !t.SaltsUsed && t.Items[(int)ItemKind.SmellingSalts] > 0); }





        private List<Unit> PassPellets(List<Flight> flights, List<BulletEnd> ends, Dictionary<int, int> counts, Unit dead, int need)
        {
            var got = new List<Unit>();
            int kept = 0;
            for (int i = 0; i < ends.Count; i++)
            {
                if (ends[i].Victim != dead || kept++ < need) continue;
                Flight f = flights[i];
                Unit from = dead;
                BulletEnd res = default(BulletEnd);
                do
                {
                    Unit after = from;
                    WalkLine(f, f.Ts.FindIndex(x => x.U == after && !x.IsTarget) + 1, 1.0, true, (w, e) => res = e);
                    from = res.Victim;
                }
                while (from != null && from.Down);
                ends[i] = res;
                counts[dead.Id]--;
                if (res.Victim == null) continue;
                int c;
                counts.TryGetValue(res.Victim.Id, out c);
                counts[res.Victim.Id] = c + 1;
                if (!got.Contains(res.Victim)) got.Add(res.Victim);
            }
            return got;
        }


        private void SortByMuzzle(ShotLine L, List<Unit> who, int from)
        {
            who.Sort(from, who.Count - from, Comparer<Unit>.Create((a, b) =>
            {
                Pos pa = PosOf(L, a), pb = PosOf(L, b);
                double da = (pa.X - L.OX) * (pa.X - L.OX) + (pa.Y - L.OY) * (pa.Y - L.OY);
                double db = (pb.X - L.OX) * (pb.X - L.OX) + (pb.Y - L.OY) * (pb.Y - L.OY);
                return da != db ? da.CompareTo(db) : a.Id.CompareTo(b.Id);
            }));
        }




        private void PassOnDown(ShotLine L, List<Flight> flights, List<BulletEnd> ends, Dictionary<int, int> counts, Unit u, int need, List<Unit> who, int i, int blast)
        {
            if (need <= 0 || !u.Down) return;
            List<Unit> got = PassPellets(flights, ends, counts, u, need);
            for (int p = 0; p < ends.Count; p++) StampPellet(blast + 1 + p, ends[p]);
            foreach (Unit v in got)
            {
                if (!who.Contains(v)) who.Add(v);
                Emit(EventType.Pierced, u.Id, v.Id, 2, u.Pos, v.Pos);
            }
            SortByMuzzle(L, who, i + 1);
            if (!RecordEvents || blast < 0 || blast >= Events.Count) return;
            BattleEvent head = Events[blast];
            head.Amount = who.Count;
            Events[blast] = head;
        }


        private void StampPellet(int at, BulletEnd e)
        {
            if (!RecordEvents || at < 0 || at >= Events.Count || Events[at].Type != EventType.ShotgunPellet) return;
            BattleEvent ev = Events[at];
            ev.TargetId = e.Victim != null ? e.Victim.Id : -1;
            ev.To = e.Cell;
            ev.Outcome = (int)(e.Victim != null ? ShotOutcome.Hit : e.Stuck ? ShotOutcome.Cover : ShotOutcome.Pass);
            ev.EndX = (int)Math.Round(e.EndX * 1000.0);
            ev.EndY = (int)Math.Round(e.EndY * 1000.0);
            Events[at] = ev;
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
            WalkLine(f, k, weight, false, (w, e) =>
            {
                if (e.Victim == null) { list.Add(new KeyValuePair<string, double>(head, w)); return; }
                Unit v = e.Victim;
                Chain(f, f.Ts.FindIndex(x => x.U == v && !x.IsTarget) + 1, w, head + v.Id + ",", list);
            });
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

        private static void Add(Dictionary<ulong, double> d, ulong key, double v)
        {
            double old;
            d.TryGetValue(key, out old);
            d[key] = old + v;
        }


        private static int PassSource(Dictionary<string, double> chains, int id, Dictionary<int, int> need)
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
                if (!need.ContainsKey(prev)) continue;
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
            WalkLine(f, 0, 1.0, false, (w, e) => list.Add(new KeyValuePair<int, double>(e.Victim != null ? e.Victim.Id : -1, w)));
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


        private int EnemyPelletLoss(Unit t, WeaponSpec w, Unit u, int k, int critPct)
        {
            int absorbed, guarded;
            return PelletLifeLoss(t, EnemyPelletDamage(t, EnemyPelletRaw(w, k).Pct(critPct), k, EnemyStrike(u, w), out absorbed, out guarded, u));
        }


        private void EnemyPassPreview(ref FanHit me, ShotLine L, Unit u, WeaponSpec w, Unit tgt, Func<int, int> dmg)
        {
            int n = PelletCount(u, w);
            var need = new Dictionary<int, int>();
            foreach (Unit x in LineCandidates(L, L.Theta))
            {
                if (x == tgt || !CanGoDown(x)) continue;
                int k = PelletsToDown(x.Hp, n, j => EnemyPelletLoss(x, w, u, j, 100));
                if (k > 0 && k < n) need[x.Id] = k;
            }
            if (need.Count == 0) return;
            Dictionary<string, double> chains = PelletChains(L);
            double[] pk;
            if (PassDistribution(chains, n, need).TryGetValue(tgt.Id, out pk)) Passed(ref me, pk, dmg, PassSource(chains, tgt.Id, need));
        }





        private List<FanHit> YourPelletFan(WeaponSpec w, bool aimed, AmmoKind rounds, Pos origin, Pos aim, Unit t, List<Pos> cells, int barrels)
        {
            ShotLine L = PelletLine(ActingAlly, ActingAlly.Pos, origin, w, t, aim);
            int n = PelletCount(ActingAlly, w) * barrels;
            Dictionary<int, double> odds = PelletOdds(L);

            var need = new Dictionary<int, int>();
            if (rounds != AmmoKind.NonLethal)
                foreach (Unit u in LineCandidates(L, L.Theta))
                {
                    if (ShieldFor(u) != null || !CanGoDown(u)) continue;
                    int mul = u == t && RangedSneak(w, t) ? Cfg.RangedSneakMultiplier : 1;
                    int k = PelletsToDown(u.Hp, n, j => PelletLifeLoss(u, BarrelDamage(w, aimed, u, rounds, j, barrels, mul)));
                    if (k > 0 && k < n) need[u.Id] = k;
                }
            Dictionary<string, double> chains = need.Count > 0 ? PelletChains(L) : null;
            Dictionary<int, double[]> passed = chains != null ? PassDistribution(chains, n, need) : new Dictionary<int, double[]>();
            var list = new List<FanHit>();
            foreach (Unit u in BlastPeople(L, cells, id => { double q; return passed.ContainsKey(id) || odds.TryGetValue(id, out q) && q > 1e-12; }))
            {
                if (u.IsAlly) continue;
                double q;
                odds.TryGetValue(u.Id, out q);
                Unit recv = ShieldFor(u) ?? u;
                FanHit hit = PelletHit(u, PosOf(L, u), q, n, k => BarrelDamage(w, aimed, recv, rounds, k, barrels), CritChance(w, recv));
                double[] pk;
                if (passed.TryGetValue(u.Id, out pk)) Passed(ref hit, pk, k => BarrelDamage(w, aimed, recv, rounds, k, barrels), PassSource(chains, u.Id, need));
                list.Add(hit);
            }
            return list;
        }
    }
}
