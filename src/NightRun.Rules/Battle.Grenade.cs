using System;
using System.Collections.Generic;

namespace NightRun.Rules
{












    public sealed partial class Battle
    {



        public static AmmoKind GrenadeKindOf(HeldItem held)
        {
            if (held == null || held.Weapon == null) return AmmoKind.Standard;
            return held.Weapon.UnderNow ? held.Weapon.UnderKind : held.Rounds;
        }


        public static int GrenadeRing(Pos c, Pos at) { return Math.Max(Math.Abs(c.X - at.X), Math.Abs(c.Y - at.Y)); }


        public int GrenadeRadius(AmmoKind k)
        {
            return k == AmmoKind.Airburst || k == AmmoKind.Piercing ? 1 : Math.Max(1, Cfg.GrenadeHeRadius);
        }


        public bool InGrenade(AmmoKind k, Pos c, Pos at) { return GrenadeRing(c, at) <= GrenadeRadius(k); }





        public DamageCalc GrenadeRawOf(AmmoKind k, Pos c, Pos at)
        {
            int ring = GrenadeRing(c, at);
            if (ring > GrenadeRadius(k)) return DamageCalc.Of(0);
            switch (k)
            {
                case AmmoKind.Airburst: return DamageCalc.Of(Cfg.GrenadeAirburstDamage);
                case AmmoKind.Piercing: return DamageCalc.Of(ring == 0 ? Cfg.GrenadePierceDamage : Cfg.GrenadePierceFrag);
                case AmmoKind.NonLethal: return HeRaw(ring).Pct(100 - Cfg.NonLethalDamagePct);
                default: return HeRaw(ring);
            }
        }

        private DamageCalc HeRaw(int ring) { return DamageCalc.Of(ring == 0 ? Cfg.GrenadeDamageCenter : ring == 1 ? Cfg.GrenadeDamageEdge : Cfg.GrenadeDamageOuter); }


        public static bool GrenadePierces(AmmoKind k, Pos c, Pos at) { return k == AmmoKind.Piercing && at == c; }


        public bool GrenadeShielded(AmmoKind k, Pos c, Pos at)
        {
            if (k == AmmoKind.Airburst || at == c) return false;
            return !Grid.LineOfSight(c, at, ClosedDoorAt);
        }







        public int GrenadeDodgeChance(Unit u, AmmoKind k, Pos c)
        {
            if (u == null || k == AmmoKind.Airburst || GrenadePierces(k, c, u.Pos)) return 0;
            int p = StandingDodge(u) + Cfg.GrenadeDodgeBonus + (BoxShields(u.Pos, c) ? Cfg.GrenadeCoverDodgeBonus : 0);
            return Math.Max(0, Math.Min(Cfg.GrenadeDodgeMax, p));
        }




        public bool BoxShields(Pos at, Pos c)
        {
            if (at == c) return false;
            double ax = at.X + 0.5, ay = at.Y + 0.5, dx = c.X - at.X, dy = c.Y - at.Y;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oy == 0) continue;
                    Pos n = new Pos(at.X + ox, at.Y + oy);
                    if (n == c || !Grid.InBounds(n) || Grid.Get(n) != Terrain.HalfCover) continue;
                    if (SegmentThrough(ax, ay, dx, dy, n.X, n.Y)) return true;
                }
            return false;
        }


        private static bool SegmentThrough(double ax, double ay, double dx, double dy, int x, int y)
        {
            double t0 = 0, t1 = 1;
            if (!Slab(ax, dx, x, x + 1, ref t0, ref t1)) return false;
            if (!Slab(ay, dy, y, y + 1, ref t0, ref t1)) return false;
            return t1 - t0 > 1e-9;
        }

        private static bool Slab(double a, double d, double lo, double hi, ref double t0, ref double t1)
        {
            if (Math.Abs(d) < 1e-12) return a > lo && a < hi;
            double ta = (lo - a) / d, tb = (hi - a) / d;
            if (ta > tb) { double s = ta; ta = tb; tb = s; }
            t0 = Math.Max(t0, ta);
            t1 = Math.Min(t1, tb);
            return t1 > t0;
        }


        private struct GrenadeHit
        {
            public Unit U;
            public DamageCalc Raw;
            public bool Shielded, Pierce, NonLethal;
            public int Dodge;
        }





        private List<GrenadeHit> GrenadeTargets(AmmoKind k, Pos c)
        {
            var list = new List<GrenadeHit>();
            Unit mid = UnitAt(c);
            if (mid != null && !mid.Down) list.Add(GrenadeHitOf(k, c, mid));
            int r = GrenadeRadius(k);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        Unit u = Units[i];
                        if (u.Down || u.Pos.X != c.X + dx || u.Pos.Y != c.Y + dy || u == mid) continue;
                        bool dup = false;
                        foreach (GrenadeHit h in list) if (h.U == u) { dup = true; break; }
                        if (!dup) list.Add(GrenadeHitOf(k, c, u));
                    }
                }
            return list;
        }

        private GrenadeHit GrenadeHitOf(AmmoKind k, Pos c, Unit u)
        {
            var h = new GrenadeHit { U = u, Raw = GrenadeRawOf(k, c, u.Pos), Shielded = GrenadeShielded(k, c, u.Pos), Pierce = GrenadePierces(k, c, u.Pos), NonLethal = k == AmmoKind.NonLethal };
            h.Dodge = h.Shielded ? 0 : GrenadeDodgeChance(u, k, c);
            return h;
        }


        public List<Unit> GrenadeHits(AmmoKind k, Pos c)
        {
            var list = new List<Unit>();
            foreach (GrenadeHit h in GrenadeTargets(k, c)) if (!h.Shielded) list.Add(h.U);
            return list;
        }


        public int GrenadeDamageTo(AmmoKind k, Pos c, Unit u)
        {
            if (u == null || GrenadeShielded(k, c, u.Pos)) return 0;
            DamageCalc raw = GrenadeRawOf(k, c, u.Pos);
            return ArmorCut(raw, u, ArmorDefs.GrenadeStrike(GrenadePierces(k, c, u.Pos), Cfg));
        }




        public List<Pos> GrenadeCells(AmmoKind k, Pos c)
        {
            var list = new List<Pos>();
            int r = GrenadeRadius(k);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    Pos p = new Pos(c.X + dx, c.Y + dy);
                    if (!Grid.InBounds(p)) continue;
                    Terrain t = Grid.Get(p);
                    if (t == Terrain.Void || t == Terrain.FullCover) continue;
                    if (GrenadeShielded(k, c, p)) continue;
                    list.Add(p);
                }
            return list;
        }




        public bool GrenadeReach(Pos stand, Pos c, AmmoKind k, out string why)
        {
            why = null;
            if (!Grid.InBounds(c)) { why = "target"; return false; }
            Terrain t = Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || ClosedDoorAt(c)) { why = "target"; return false; }
            if (InGrenade(k, c, stand)) { why = "close"; return false; }
            if (!Grid.Within(stand, c, Cfg.GrenadeRangeMax)) { why = "far"; return false; }
            return true;
        }







        public double GrenadeSpreadHalf(Unit shooter, WeaponSpec w, int layers)
        {
            if (w == null) return 0;
            return Ballistics.SpreadHalfAngle(Cfg, Math.Max(1, w.HitPct), layers, RangeMaxFor(shooter, w));
        }





        private Pos LandAt(Pos origin, Pos aim, double theta, int r1, int r2, int n)
        {
            if (theta <= 0 || origin == aim || n <= 0) return aim;
            double a1 = ((r1 + 0.5) / n * 2.0 - 1.0) * theta, a2 = ((r2 + 0.5) / n * 2.0 - 1.0) * theta;
            double ox = origin.X + 0.5, oy = origin.Y + 0.5, tx = aim.X + 0.5, ty = aim.Y + 0.5;
            double dx = tx - ox, dy = ty - oy, d = Math.Sqrt(dx * dx + dy * dy);
            double ux = dx / d, uy = dy / d, lat = d * Math.Tan(a1), lon = d * Math.Tan(a2);
            double px = tx - lat * uy + lon * ux, py = ty + lat * ux + lon * uy;
            Pos land = new Pos((int)Math.Floor(px), (int)Math.Floor(py));
            if (GrenadeFlies(origin, land)) return land;

            double fx = px - ox, fy = py - oy, len = Math.Sqrt(fx * fx + fy * fy);
            int steps = Math.Max(1, (int)Math.Ceiling(len / 0.05));
            Pos last = origin;
            for (int i = 1; i <= steps; i++)
            {
                double t = (double)i / steps;
                Pos c = new Pos((int)Math.Floor(ox + fx * t), (int)Math.Floor(oy + fy * t));
                if (c == last) continue;
                if (!GrenadeFlies(origin, c)) return last;
                last = c;
            }
            return last;
        }


        private bool GrenadeFlies(Pos origin, Pos c)
        {
            if (!Grid.InBounds(c)) return false;
            Terrain t = Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || ClosedDoorAt(c)) return false;
            return c == origin || Grid.LineOfSight(origin, c, ClosedDoorAt);
        }

        private int ScatterSteps { get { return Math.Max(1, Cfg.GrenadeScatterSteps); } }


        private Pos RollLanding(Unit shooter, WeaponSpec w, int layers, Pos origin, Pos aim)
        {
            double th = Cfg.GrenadeScatter ? GrenadeSpreadHalf(shooter, w, layers) : 0;
            if (th <= 0 || origin == aim) return aim;
            int n = ScatterSteps;
            int r1 = _spread.Next(n), r2 = _spread.Next(n);            return LandAt(origin, aim, th, r1, r2, n);
        }





        private sealed class LandingCache
        {
            public Battle B;
            public Pos Origin, Aim;
            public double Theta;
            public int Stamp, Round;
            public Dictionary<Pos, int> Counts;
        }

        private static LandingCache _landCache;





        private Dictionary<Pos, int> LandingCounts(Unit shooter, WeaponSpec w, int layers, Pos origin, Pos aim, out int total)
        {
            double th = Cfg.GrenadeScatter ? GrenadeSpreadHalf(shooter, w, layers) : 0;
            int n = ScatterSteps;
            if (th <= 0 || origin == aim) { total = 1; return new Dictionary<Pos, int> { { aim, 1 } }; }
            total = n * n;
            int stamp = Events.Count;
            LandingCache lc = _landCache;
            if (lc != null && ReferenceEquals(lc.B, this) && lc.Origin == origin && lc.Aim == aim && lc.Theta == th && lc.Stamp == stamp && lc.Round == Round) return lc.Counts;
            var d = new Dictionary<Pos, int>();
            for (int r1 = 0; r1 < n; r1++)
                for (int r2 = 0; r2 < n; r2++)
                {
                    Pos p = LandAt(origin, aim, th, r1, r2, n);
                    int have;
                    d.TryGetValue(p, out have);
                    d[p] = have + 1;
                }
            _landCache = new LandingCache { B = this, Origin = origin, Aim = aim, Theta = th, Stamp = stamp, Round = Round, Counts = d };
            return d;
        }


        private void FillLanding(ref ShotPreview v, Unit shooter, WeaponSpec w, int layers, Pos origin, Pos aim)
        {
            int total;
            Dictionary<Pos, int> d = LandingCounts(shooter, w, layers, origin, aim, out total);
            int atAim;
            d.TryGetValue(aim, out atAim);
            v.LandPct = (int)((long)atAim * 100 / Math.Max(1, total));
            var cells = new List<Pos>(d.Keys);
            cells.Sort((p, q) => p == aim ? -1 : q == aim ? 1 : p.Y != q.Y ? p.Y.CompareTo(q.Y) : p.X.CompareTo(q.X));
            v.LandCells = cells;
            v.LandPermille = new List<int>();
            foreach (Pos p in cells) v.LandPermille.Add((int)((long)d[p] * 1000 / Math.Max(1, total)));
        }






        public static bool ReadyToFire(HeldItem held)
        {
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return false;
            if (held.Weapon.UnderNow) return held.Weapon.UnderLoaded > 0;
            return held.FireBlock == null;
        }






        private bool DoGrenadeAt(Unit actor, int hand, HeldItem held, Pos c, bool dry, out string why)
        {
            bool under = held.Weapon.UnderNow;
            if (under) { if (held.Weapon.UnderLoaded <= 0) { why = "underempty"; return false; } }
            else
            {
                if (held.Jammed) { why = "jammed"; return false; }
                if (held.Loaded <= 0) { why = "empty"; return false; }
            }
            if (!GrenadeReach(actor.Pos, c, GrenadeKindOf(held), out why)) return false;
            Pos origin;
            if (!CanAimAt(c, out origin)) { why = "sight"; return false; }
            if (dry) return true;
            actor.AP -= Cfg.CostAttack;
            Attacked();
            if (under) FireUnder(hand, held, c, origin);
            else FireCore(hand, held, ShotTargetAt(c), c, origin);
            return true;
        }





        private void FireUnder(int hand, HeldItem held, Pos c, Pos origin)
        {
            WeaponSpec w = held.Weapon;
            ActingAlly.Facing = DirUtil.Toward(ActingAlly.Pos, c, ActingAlly.Facing);
            Stats.ShootActions++;
            w.UnderLoaded = Math.Max(0, w.UnderLoaded - 1);
            GrenadeBlastBy(hand, w, w.UnderKind, c, origin, 2, true);
        }


        private void FireGrenade(int hand, HeldItem held, Pos c, Pos origin)
        {
            WeaponSpec w = held.Weapon;
            held.Loaded -= 1;
            w.Care = Math.Max(0, w.Care - Weapons.CareLossPerShot(w, Cfg));
            GrenadeBlastBy(hand, w, held.Rounds, c, origin, 1, w.Suppressed <= 0);
        }





        private void GrenadeBlastBy(int hand, WeaponSpec w, AmmoKind ammo, Pos aim, Pos origin, int kind, bool flash)
        {
            bool aimed = AimedWith(hand);
            Pos c = RollLanding(ActingAlly, w, aimed ? AimLayers : 0, origin, aim);
            bool calmBefore = AnyoneCalmNear(c);
            Stats.BulletsFired++;
            LoudShots++;
            _silentGun = false;
            List<GrenadeHit> hits = GrenadeTargets(ammo, c);
            int count = 0;
            foreach (GrenadeHit h in hits)
            {
                if (h.Shielded) continue;
                count++;
                if (!h.U.IsAlly && h.U.Mood != Mood.Unaware) HitAware = true;
            }
            EmitBlast(ActingAlly.Id, kind, count, origin, c, ammo);
            _burstDepth++;
            foreach (GrenadeHit h in hits) if (!h.Shielded && !h.U.Down) GrenadeStrike(ActingAlly, true, c, h);
            _burstDepth--;
            foreach (GrenadeHit h in hits) if (!h.Shielded && !h.U.IsAlly && !h.U.Pest) OnPlayerAttacked(h.U);
            AnnounceClear();
            if (aimed) { ActingAlly.Aimed = false; ActingAlly.AimStacks = 0; }
            else if (!_dualKeepAim) DropAim(ActingAlly);
            MakeNoise(Cfg.GrenadeNoise, c, NoiseKind.Bang, calmBefore);
            if (flash) Flash(ActingAlly.Pos);
        }




        public List<Pos> SquareCells(Pos c, int r)
        {
            var list = new List<Pos>();
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    Pos p = new Pos(c.X + dx, c.Y + dy);
                    if (Grid.InBounds(p)) list.Add(p);
                }
            return list;
        }


        public List<Pos> ThrownBlastCells(Pos c, int radius)
        {
            var list = new List<Pos>();
            for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++)
                {
                    Pos p = new Pos(c.X + dx, c.Y + dy);
                    if (!Grid.InBounds(p)) continue;
                    Terrain t = Grid.Get(p);
                    if (t == Terrain.Void || t == Terrain.FullCover || GrenadeShielded(AmmoKind.Standard, c, p)) continue;
                    list.Add(p);
                }
            return list;
        }





        internal void ThrownBlast(Unit thrower, Pos c, int damage, int radius)
        {
            var hits = new List<GrenadeHit>();
            foreach (Unit u in Units)
            {
                if (u.Down || u == thrower) continue;
                int ring = GrenadeRing(c, u.Pos);
                if (ring > radius || GrenadeShielded(AmmoKind.Standard, c, u.Pos)) continue;
                var h = new GrenadeHit { U = u, Raw = DamageCalc.Of(damage * (3 - ring) / 3) };
                h.Dodge = GrenadeDodgeChance(u, AmmoKind.Standard, c);
                hits.Add(h);
            }
            foreach (GrenadeHit h in hits) if (!h.U.IsAlly && h.U.Mood != Mood.Unaware) HitAware = true;
            LoudShots++;
            _silentGun = false;
            _burstDepth++;
            foreach (GrenadeHit h in hits) if (!h.U.Down) GrenadeStrike(thrower, thrower.IsAlly, c, h, false);
            _burstDepth--;
            if (thrower.IsAlly) foreach (GrenadeHit h in hits) if (!h.U.IsAlly && !h.U.Pest) OnPlayerAttacked(h.U);
            AnnounceClear();
        }


        private void EmitBlast(int unitId, int kind, int count, Pos origin, Pos c, AmmoKind ammo)
        {
            Emit(EventType.GrenadeBlast, unitId, kind, count, origin, c);
            if (RecordEvents && Events.Count > 0)
            {
                BattleEvent e = Events[Events.Count - 1];
                e.Roll = (int)ammo;
                Events[Events.Count - 1] = e;
            }
        }





        private void GrenadeStrike(Unit shooter, bool byYou, Pos c, GrenadeHit h, bool bullet = true)
        {
            Unit u = h.U;
            DamageCalc raw = h.Raw;
            if (h.Dodge > 0 && _spread.Next(100) < h.Dodge)
            {
                raw = raw.Pct(Cfg.GrenadeDodgeKeepPct);
                Emit(EventType.GrenadeDodged, u.Id, shooter.Id, h.Dodge, c, u.Pos);
            }
            ArmorStrike gs = ArmorDefs.GrenadeStrike(h.Pierce, Cfg);
            if (byYou)
            {
                if (bullet && !u.IsAlly) Stats.BulletsHit++;
                Hurt(u, ArmorCut(raw, u, gs), WeaponClass.Gun, h.NonLethal, Absorbed(raw, u, gs), h.Pierce, strike: gs);
                return;
            }
            if (u.IsAlly) Stats.EnemyHits++;
            raw = raw.Pct(EnemyDamagePct);
            int absorbed, guarded;
            int dmg = Incoming(u, raw, gs, out absorbed, out guarded);
            Hurt(u, dmg, WeaponClass.Gun, h.NonLethal, absorbed, h.Pierce, guarded, strike: gs);
        }







        private void EnemyFireGrenade(Unit u, HeldItem g, Pos origin, Pos c, bool calmBefore)
        {
            WeaponSpec w = g.Weapon;
            string why;
            if (!GrenadeReach(u.Pos, c, g.Rounds, out why)) return;
            if (!Dummies && GunJam(u, g, JamChance(w)))
            {
                EnemyJamAt(u, g, TargetFor(u).Id, c);
                return;
            }
            g.Loaded -= 1;
            EnemyWear(w, 1);
            EnemyBlast(u, w, g.Rounds, origin, c, calmBefore, 1, w.Suppressed <= 0);
            if (Dummies) g.Loaded = w.Magazine;
        }





        private bool EnemyFireUnder(Unit u, Pos origin, Pos c, bool calmBefore)
        {
            string why;
            if (u.UnderLoaded <= 0 || !GrenadeReach(u.Pos, c, EnemyUnderKind, out why)) return false;
            u.UnderLoaded--;
            EnemyBlast(u, u.Gun != null ? u.Gun.Weapon : null, EnemyUnderKind, origin, c, calmBefore, 2, true);
            return true;
        }


        public const AmmoKind EnemyUnderKind = AmmoKind.Standard;




        private bool HasEnemyGrenade(Unit u, out bool under)
        {
            under = false;
            if (u == null || u.Gun == null || u.Gun.Weapon == null) return false;
            if (u.Gun.Weapon.Grenade) return CanFire(u.Gun);
            under = u.UnderLoaded > 0 && (CanFire(u.Gun) || CanFire(u.Gun2));
            return under;
        }


        public AmmoKind EnemyGrenadeKind(Unit u) { return u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Grenade ? u.Gun.Rounds : EnemyUnderKind; }





        private bool ApplyGrenade(Unit u, CardKind k, CardDef c, HashSet<int> claimed)
        {
            bool under;
            if (c == null || !c.IsGun || k == CardKind.Butt || !HasEnemyGrenade(u, out under)) return false;
            if (under && !(c.Mode == CardMode.Semi && k != CardKind.GunSuppress || k == CardKind.PinShot && c.Opens > 0)) return false;
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            if (s.GrenadeRound != Round) s.GrenadeAt = p.Pos;
            Intent keep = u.Intent;
            u.Intent = new Intent { Kind = IntentKind.Zone, Card = CardKind.GrenadeShot, From = u.Pos, PlanAt = s.GrenadeAt, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
            bool fires;
            Pos stand = SeekGrenade(u, p.Pos, out fires);
            if (under && !fires) { u.Intent = keep; return false; }
            s.GrenadeRound = Round;
            u.Intent.Dest = stand;
            if (Grid.InBounds(stand)) claimed.Add(Grid.Index(stand));
            return true;
        }


        public List<Pos> GrenadeLockCells(Unit u) { return Square(u.Intent.PlanAt, Cfg.CardGrenadeRadius); }





        public Pos GrenadeAim(Unit u, Pos playerAt)
        {
            Pos c = u.Intent.PlanAt;
            int r = Cfg.CardGrenadeRadius;
            var want = new Pos(Math.Max(c.X - r, Math.Min(c.X + r, playerAt.X)), Math.Max(c.Y - r, Math.Min(c.Y + r, playerAt.Y)));
            if (GrenadeAimable(want)) return want;
            Pos best = c;
            int bestScore = int.MaxValue;
            foreach (Pos q in GrenadeLockCells(u))
            {
                if (!GrenadeAimable(q)) continue;
                int score = Cheb(q, playerAt) * 100 + Grid.Distance(q, playerAt);
                if (score < bestScore) { best = q; bestScore = score; }
            }
            return best;
        }

        private bool GrenadeAimable(Pos q)
        {
            if (!Grid.InBounds(q)) return false;
            Terrain t = Grid.Get(q);
            return t != Terrain.FullCover && t != Terrain.Void && !ClosedDoorAt(q);
        }





        public Pos SeekGrenade(Unit u, Pos playerAt, out bool fires)
        {
            fires = false;
            CardDef c = CurrentCard(u);
            if (c == null || u.Gun == null || u.Gun.Weapon == null) return u.Pos;
            Pos aim = GrenadeAim(u, playerAt);
            AmmoKind k = EnemyGrenadeKind(u);
            Unit target = TargetFor(u);
            Unit ign = MovedAway(target, playerAt);
            string why;
            Func<Pos, bool> ok = q => GrenadeReach(q, aim, k, out why) && CanShoot(u, q, aim, ign);
            if (ok(u.Pos)) { fires = true; return u.Pos; }
            int[] dist = Grid.Flood(u.Pos, BlockedFor(target, playerAt), CardMove(u, c), null);
            int pick = -1;
            for (int i = 0; i < dist.Length; i++)
                if (dist[i] > 0 && (pick < 0 || dist[i] < dist[pick]) && ok(Grid.At(i))) pick = i;
            if (pick >= 0) { fires = true; return Grid.At(pick); }
            int[] toAim = Grid.Flood(aim, q => ClosedDoorAt(q) || AlarmBlocks(q), 9999, null);
            int near = -1;
            for (int i = 0; i < dist.Length; i++)
                if (dist[i] >= 0 && toAim[i] >= 0 && !InGrenade(k, aim, Grid.At(i))
                    && (near < 0 || toAim[i] < toAim[near] || toAim[i] == toAim[near] && dist[i] < dist[near])) near = i;
            return near >= 0 ? Grid.At(near) : u.Pos;
        }


        private void ActGrenade(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            bool fires;
            Pos stand = SeekGrenade(u, p.Pos, out fires);
            Pos aim = GrenadeAim(u, p.Pos);
            EnemyMoveToward(u, stand, CardMove(u, c));
            if (u.Down || IsOver || WaylayCutNow(u)) return;
            u.Facing = DirUtil.Toward(u.Pos, aim, u.Facing);
            bool under;
            if (!HasEnemyGrenade(u, out under)) return;
            Pos origin = ShotOrigin(u, u.Pos, aim);
            string why;
            if (!fires || u.Pos != stand || !GrenadeReach(u.Pos, aim, EnemyGrenadeKind(u), out why) || !CanSee(origin, aim))
            {
                Emit(EventType.EnemyShotVoid, u.Id, p.Id, 0, u.Pos, aim);
                return;
            }
            Stats.EnemyAttacks++;
            if (!u.Pest) Stats.Spotted++;
            NoteSawYou(u);
            bool calmBefore = AnyoneCalmNear(u.Pos);
            if (under) EnemyFireUnder(u, origin, aim, calmBefore);
            else EnemyFireGun(u, u.Gun, origin, calmBefore, 0, aim);
        }


        private ShotPreview GrenadeCardPreview(Unit u, Pos playerAt)
        {
            bool fires, under;
            Unit tgt = TargetFor(u);
            Pos stand = SeekGrenade(u, playerAt, out fires);
            Pos aim = GrenadeAim(u, playerAt);
            Pos from = ShotOrigin(u, stand, aim, MovedAway(tgt, playerAt));
            var v = new ShotPreview { From = from, Stand = stand, Peek = from != stand, BlockedAt = aim, Distance = Grid.RangeCells(stand, aim), Aim = aim };
            if (u.Gun == null || u.Gun.Weapon == null || !HasEnemyGrenade(u, out under)) return v;
            AmmoKind k = EnemyGrenadeKind(u);
            v.HasGun = true;
            v.Grenade = true;
            v.GrenadeKind = k;
            v.Visible = true;
            v.Loaded = true;
            v.Shots = 1;
            v.Guns = 1;
            v.ShotChances = new[] { 100 };
            v.Recoil = new[] { 0 };
            v.BlockerId = -1;
            if (!fires) return v;
            v.Chance = 100;
            v.FanCells = GrenadeCells(k, aim);
            if (InGrenade(k, aim, playerAt) && !GrenadeShielded(k, aim, playerAt))
                v.Damage = ArmorCut(GrenadeRawOf(k, aim, playerAt).Pct(EnemyDamagePct), tgt, ArmorDefs.GrenadeStrike(GrenadePierces(k, aim, playerAt), Cfg));
            v.HpDamage = v.Damage;
            FillLanding(ref v, u, u.Gun.Weapon, 0, from, aim);
            return v;
        }


        private void EnemyBlast(Unit u, WeaponSpec w, AmmoKind ammo, Pos origin, Pos aim, bool calmBefore, int kind, bool flash)
        {
            Pos c = RollLanding(u, w, 0, origin, aim);
            List<GrenadeHit> hits = GrenadeTargets(ammo, c);
            int count = 0;
            foreach (GrenadeHit h in hits) if (!h.Shielded) count++;
            EmitBlast(u.Id, kind, count, origin, c, ammo);
            foreach (GrenadeHit h in hits)
            {
                if (h.Shielded || h.U.Down) continue;
                GrenadeStrike(u, false, c, h);
            }
            MakeNoise(Cfg.GrenadeNoise, c, NoiseKind.Bang, calmBefore);
            if (flash) Flash(u.Pos);
        }


        internal void RollUnderGrenade(Unit u)
        {
            if (Dummies || u == null || u.IsAlly || u.Gun == null) return;
            if (u.LedgerBoss) { if (Cfg.CartelBossUnderGrenade) u.UnderLoaded = 1; return; }
            if (!u.Def.UnderGrenade) return;
            if (Cfg.CartelUnderGrenadeChance > 0 && _gear.Percent(Cfg.CartelUnderGrenadeChance)) u.UnderLoaded = 1;
        }







        public bool UnderReloadDue(int hand)
        {
            HeldItem held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            return held != null && held.Weapon != null && held.Weapon.CanUnder && held.Weapon.UnderLoaded <= 0 && ActingAlly.Grenades25 > 0;
        }


        public bool UnderReloadKind(int hand, out AmmoKind kind)
        {
            kind = AmmoKind.Standard;
            HeldItem held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.CanUnder) return false;
            return UnderRounds.Pick(ActingAlly.Grenades25By, held.Weapon.UnderKind, out kind);
        }


        private bool DoUnderReload(Unit actor, int hand, bool pick, AmmoKind rounds, bool dry, out string why)
        {
            HeldItem held;
            if (!GunIn(hand, out held, out why)) return false;
            if (!held.Weapon.CanUnder) { why = "weapon"; return false; }
            if (held.Weapon.UnderLoaded > 0) { why = "full"; return false; }
            AmmoKind kind = rounds;
            if (pick ? UnderRounds.Of(actor.Grenades25By, rounds) <= 0 : !UnderRounds.Pick(actor.Grenades25By, held.Weapon.UnderKind, out kind)) { why = "noammo"; return false; }
            int cost = UnderReloadCost;
            if (!NeedAp(cost, out why)) return false;
            if (dry) return true;
            actor.AP -= cost;
            int[] left = UnderRounds.Copy(actor.Grenades25By);
            left[(int)kind]--;
            actor.Grenades25By = left;
            held.Weapon.UnderLoaded = 1;
            held.Weapon.UnderKind = kind;
            Emit(EventType.UnderLoaded, actor.Id, hand, (int)kind, actor.Pos, actor.Pos);
            return true;
        }







        private void GrenadePreview(ref ShotPreview v, int hand, HeldItem held, Pos origin, Pos c)
        {
            AmmoKind k = GrenadeKindOf(held);
            v.Grenade = true;
            v.GrenadeKind = k;
            v.Chance = 100;
            v.Shots = 1;
            v.ShotChances = new[] { 100 };
            v.Recoil = new[] { 0 };
            v.Strays = new List<StrayOdds>();
            v.Sneak = false; v.SneakDamage = 0;
            v.PierceId = -1;
            v.ShieldId = 0;
            v.CritPermille = 0; v.CritStyle = 0;
            v.Aim = c;
            v.FanCells = GrenadeCells(k, c);
            v.Fan = new List<FanHit>();
            foreach (GrenadeHit h in GrenadeTargets(k, c))
            {
                int dmg = h.Shielded ? 0 : ArmorCut(h.Raw, h.U, ArmorDefs.GrenadeStrike(h.Pierce, Cfg));
                int half = h.Shielded ? 0 : ArmorCut(h.Raw.Pct(Cfg.GrenadeDodgeKeepPct), h.U, ArmorDefs.GrenadeStrike(h.Pierce, Cfg));
                v.Fan.Add(new FanHit { UnitId = h.U.Id, Pos = h.U.Pos, Chance = h.Shielded ? 0 : 100, Damage = dmg, Dodge = h.Dodge, DodgeDamage = half, Shielded = h.Shielded });
            }
            Unit mid = UnitAt(c);
            v.Damage = mid != null && !mid.Down ? GrenadeDamageTo(k, c, mid) : GrenadeRawOf(k, c, c).Ceil();
            v.LaterDamage = v.Damage;
            WeaponSpec w = held.Weapon;
            FillLanding(ref v, ActingAlly, w, AimedWith(hand) ? AimLayers : 0, origin, c);
        }





        private void EnemyGrenadePreview(ref ShotPreview v, Unit u, Unit tgt, Pos from, Pos playerAt, bool under)
        {
            AmmoKind k = under ? EnemyUnderKind : u.Gun.Rounds;
            v.Grenade = true;
            v.GrenadeKind = k;
            v.Chance = 100;
            DamageCalc raw = GrenadeRawOf(k, playerAt, playerAt).Pct(EnemyDamagePct);
            v.Damage = ArmorCut(raw, tgt, ArmorDefs.GrenadeStrike(GrenadePierces(k, playerAt, playerAt), Cfg));
            v.HpDamage = v.Damage; v.PoolDamage = 0;
            v.FanCells = GrenadeCells(k, playerAt);
            FillLanding(ref v, u, u.Gun.Weapon, 0, from, playerAt);
        }


        public int EnemyGrenadeDodge(Unit u, Pos playerAt, bool under)
        {
            AmmoKind k = under ? EnemyUnderKind : (u != null && u.Gun != null ? u.Gun.Rounds : AmmoKind.Standard);
            Unit tgt = TargetFor(u);
            if (tgt == null) return 0;
            if (k == AmmoKind.Airburst || GrenadePierces(k, playerAt, playerAt)) return 0;
            return Math.Max(0, Math.Min(Cfg.GrenadeDodgeMax, StandingDodge(tgt) + Cfg.GrenadeDodgeBonus));
        }
    }
}
