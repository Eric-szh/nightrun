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






        public DamageCalc GrenadeRawOf(AmmoKind k, Pos c, Pos at, int pct = 100)
        {
            DamageCalc d = GrenadeBase(k, c, at);
            return pct == 100 ? d : d.Pct(pct);
        }


        public int GrenadePctOf(Unit by, WeaponSpec w) { return by != null && by.IsAlly && w != null && w.Grenade && !w.UnderNow ? w.DamagePctOf(Cfg) : 100; }

        private DamageCalc GrenadeBase(AmmoKind k, Pos c, Pos at)
        {
            int ring = GrenadeRing(c, at);
            return ring > GrenadeRadius(k) ? DamageCalc.Of(0) : GrenadeRingRaw(k, ring, Cfg);
        }


        public static DamageCalc GrenadeRingRaw(AmmoKind k, int ring, RulesConfig c)
        {
            switch (k)
            {
                case AmmoKind.Airburst: return DamageCalc.Of(c.GrenadeAirburstDamage);
                case AmmoKind.Piercing: return DamageCalc.Of(ring == 0 ? c.GrenadePierceDamage : c.GrenadePierceFrag);
                case AmmoKind.NonLethal: return GrenadeRingRaw(AmmoKind.Standard, ring, c).Pct(100 - c.NonLethalDamagePct);
                default: return DamageCalc.Of(ring == 0 ? c.GrenadeDamageCenter : ring == 1 ? c.GrenadeDamageEdge : c.GrenadeDamageOuter);
            }
        }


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





        internal List<GrenadeHit> GrenadeTargets(AmmoKind k, Pos c, int pct = 100)
        {
            var list = new List<GrenadeHit>();
            Unit mid = UnitAt(c);
            if (mid != null && !mid.Down) list.Add(GrenadeHitOf(k, c, mid, pct));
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
                        if (!dup) list.Add(GrenadeHitOf(k, c, u, pct));
                    }
                }
            return list;
        }

        private GrenadeHit GrenadeHitOf(AmmoKind k, Pos c, Unit u, int pct)
        {
            var h = new GrenadeHit { U = u, Raw = GrenadeRawOf(k, c, u.Pos, pct), Shielded = GrenadeShielded(k, c, u.Pos), Pierce = GrenadePierces(k, c, u.Pos), NonLethal = k == AmmoKind.NonLethal };
            h.Dodge = h.Shielded ? 0 : GrenadeDodgeChance(u, k, c);
            return h;
        }


        public List<Unit> GrenadeHits(AmmoKind k, Pos c)
        {
            var list = new List<Unit>();
            foreach (GrenadeHit h in GrenadeTargets(k, c)) if (!h.Shielded) list.Add(h.U);
            return list;
        }


        private int BlastShown(Unit by, Unit u, int cut) { return AttackMath.Told(this, u, cut, ToldTo.Front, new HitSource(by, HitFrom.Blast, true, 0)); }


        public int GrenadeDamageTo(AmmoKind k, Pos c, Unit u, int pct = 100) { return GrenadeDamageTo(Player, k, c, u, pct); }


        internal int GrenadeDamageTo(Unit by, AmmoKind k, Pos c, Unit u, int pct)
        {
            if (u == null || GrenadeShielded(k, c, u.Pos)) return 0;
            DamageCalc raw = DamageLine.Shell(this, by, u, GrenadeRawOf(k, c, u.Pos, pct), false);
            int cut = AttackMath.AfterGuard(Cfg, GuardReady(u), AttackMath.ArmorCut(this, raw, u, ArmorDefs.GrenadeStrike(GrenadePierces(k, c, u.Pos), Cfg), null));
            return BlastShown(by, u, cut);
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





        internal Pos LandAt(Pos origin, Pos aim, double theta, int r1, int r2, int n)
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

        internal int ScatterSteps { get { return Math.Max(1, Cfg.GrenadeScatterSteps); } }





        private sealed class LandingCache
        {
            public Battle B;
            public Pos Origin, Aim;
            public double Theta;
            public int Stamp, Seq, Round;
            public Dictionary<Pos, int> Counts;
        }

        private static LandingCache _landCache;





        private Dictionary<Pos, int> LandingCounts(Unit shooter, WeaponSpec w, int layers, Pos origin, Pos aim, out int total)
        {
            double th = Cfg.GrenadeScatter ? GrenadeSpreadHalf(shooter, w, layers) : 0;
            int n = ScatterSteps;
            if (th <= 0 || origin == aim) { total = 1; return new Dictionary<Pos, int> { { aim, 1 } }; }
            total = n * n;
            int stamp = Events.Count, seq = _actSeq;
            LandingCache lc = _landCache;
            if (lc != null && ReferenceEquals(lc.B, this) && lc.Origin == origin && lc.Aim == aim && lc.Theta == th && lc.Stamp == stamp && lc.Seq == seq && lc.Round == Round) return lc.Counts;
            var d = new Dictionary<Pos, int>();
            for (int r1 = 0; r1 < n; r1++)
                for (int r2 = 0; r2 < n; r2++)
                {
                    Pos p = LandAt(origin, aim, th, r1, r2, n);
                    int have;
                    d.TryGetValue(p, out have);
                    d[p] = have + 1;
                }
            _landCache = new LandingCache { B = this, Origin = origin, Aim = aim, Theta = th, Stamp = stamp, Seq = seq, Round = Round, Counts = d };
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






        public bool ReadyToFire(HeldItem held)
        {
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return false;
            if (held.Weapon.UnderNow) return held.Weapon.UnderLoaded > 0;
            return held.FireBlock(this) == null;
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





        internal List<GrenadeHit> ThrownTargets(Unit skip, Pos c, int damage, int radius)
        {
            var hits = new List<GrenadeHit>();
            foreach (Unit u in Units)
            {
                if (u.Down || u == skip) continue;
                int ring;
                if (!BlastReaches(AmmoKind.Standard, c, u.Pos, radius, out ring)) continue;
                hits.Add(new GrenadeHit { U = u, Raw = DamageCalc.Of(ThrownRingDamage(damage, ring)), Dodge = GrenadeDodgeChance(u, AmmoKind.Standard, c) });
            }
            return hits;
        }


        private static int ThrownRingDamage(int damage, int ring) { return damage * (3 - ring) / 3; }


        internal bool BlastReaches(AmmoKind k, Pos c, Pos at, int radius, out int ring)
        {
            ring = GrenadeRing(c, at);
            return ring <= radius && !GrenadeShielded(k, c, at);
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


        internal bool ShootsGrenades(Unit u) { bool under; return HasEnemyGrenade(u, out under) && !under; }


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

        internal bool GrenadeAimable(Pos q)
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
            Pos at = p.Id == u.Intent.TargetId ? p.Pos : u.Intent.PlanAt;
            Pos stand = SeekGrenade(u, at, out fires);
            Pos aim = GrenadeAim(u, at);
            EnemyMoveToward(u, stand, CardMove(u, c));
            bool under, loaded = HasEnemyGrenade(u, out under);
            if (IsOver || AttackStopped(under ? AttackRules.FoeGrenadeUnder : AttackRules.FoeGrenade, u, p, loaded, aim)) return;
            u.Facing = DirUtil.Toward(u.Pos, aim, u.Facing);
            Pos origin = ShotOrigin(u, u.Pos, aim);
            string why;
            if (!fires || u.Pos != stand || !GrenadeReach(u.Pos, aim, EnemyGrenadeKind(u), out why) || !CanSee(origin, aim))
            {
                Emit(EventType.EnemyShotVoid, u.Id, p.Id, 0, u.Pos, aim);
                return;
            }
            ResolveAttack(AttackSpecs.FoeGrenade(this, u, p, under, origin, aim));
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
            int ring;
            if (BlastReaches(k, aim, playerAt, GrenadeRadius(k), out ring))
            {
                v.Damage = AttackMath.Cut(this, (under ? AttackRules.FoeGrenadeUnder : AttackRules.FoeGrenade).Guard, tgt, DamageLine.Shell(this, u, tgt, GrenadeRawOf(k, aim, playerAt), false, stand, playerAt), ArmorDefs.GrenadeStrike(GrenadePierces(k, aim, playerAt), Cfg), null, AttackMath.NotPellets).Dmg;
                Owned(ref v, u, tgt, HitFrom.Blast, true);
            }
            v.HpDamage = v.Damage;
            FillLanding(ref v, u, u.Gun.Weapon, 0, from, aim);
            return v;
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
            HeldItem held = hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null;
            return held != null && held.Weapon != null && held.Weapon.CanUnder && held.Weapon.UnderLoaded <= 0 && Player.Grenades25 > 0;
        }


        public bool UnderReloadKind(int hand, out AmmoKind kind)
        {
            kind = AmmoKind.Standard;
            HeldItem held = hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.CanUnder) return false;
            return UnderRounds.Pick(Player.Grenades25By, held.Weapon.UnderKind, out kind);
        }







        private void GrenadePreview(ref ShotPreview v, Unit by, int hand, HeldItem held, Pos origin, Pos c)
        {
            AmmoKind k = GrenadeKindOf(held);
            int pct = GrenadePctOf(by, held.Weapon);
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
            foreach (GrenadeHit h in GrenadeTargets(k, c, pct))
            {
                bool guards = GuardReady(h.U);
                int dmg = h.Shielded ? 0 : BlastShown(by, h.U, AttackMath.AfterGuard(Cfg, guards, AttackMath.ArmorCut(this, DamageLine.Shell(this, by, h.U, h.Raw, false), h.U, ArmorDefs.GrenadeStrike(h.Pierce, Cfg), null)));
                int half = h.Shielded ? 0 : BlastShown(by, h.U, AttackMath.AfterGuard(Cfg, guards, AttackMath.ArmorCut(this, DamageLine.Shell(this, by, h.U, h.Raw, true), h.U, ArmorDefs.GrenadeStrike(h.Pierce, Cfg), null)));
                v.Fan.Add(new FanHit { UnitId = h.U.Id, Pos = h.U.Pos, Chance = h.Shielded ? 0 : 100, Damage = dmg, Dodge = h.Dodge, DodgeDamage = half, Shielded = h.Shielded });
            }
            Unit mid = UnitAt(c);
            v.Damage = mid != null && !mid.Down ? GrenadeDamageTo(by, k, c, mid, pct) : DamageLine.Shell(this, by, null, GrenadeRawOf(k, c, c, pct), false).Ceil();
            v.LaterDamage = v.Damage;
            WeaponSpec w = held.Weapon;
            FillLanding(ref v, by, w, AimedWith(by, hand) ? AimLayersOf(by) : 0, origin, c);
        }





        private void EnemyGrenadePreview(ref ShotPreview v, Unit u, Unit tgt, Pos from, Pos playerAt, bool under)
        {
            AmmoKind k = under ? EnemyUnderKind : u.Gun.Rounds;
            v.Grenade = true;
            v.GrenadeKind = k;
            v.Chance = 100;
            DamageCalc raw = DamageLine.Shell(this, u, tgt, GrenadeRawOf(k, playerAt, playerAt), false, v.Stand, playerAt);
            v.Damage = AttackMath.Cut(this, (under ? AttackRules.FoeGrenadeUnder : AttackRules.FoeGrenade).Guard, tgt, raw, ArmorDefs.GrenadeStrike(GrenadePierces(k, playerAt, playerAt), Cfg), null, AttackMath.NotPellets).Dmg;
            Owned(ref v, u, tgt, HitFrom.Blast, true);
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


    internal struct GrenadeHit
    {
        public Unit U;
        public DamageCalc Raw;
        public bool Shielded, Pierce, NonLethal;
        public int Dodge;
    }
}
