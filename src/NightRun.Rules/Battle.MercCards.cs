using System;
using System.Collections.Generic;

namespace NightRun.Rules
{












    public sealed partial class Battle
    {

        public bool MercPostSwipe;


        private void AlertOnSwipe()
        {
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (u.Mood != Mood.Hostile) BecomeHostile(u);
            }
        }

        public bool MercReturnRoom;

        private static readonly Pos[] Dirs8 = { new Pos(1, 0), new Pos(1, 1), new Pos(0, 1), new Pos(-1, 1), new Pos(-1, 0), new Pos(-1, -1), new Pos(0, -1), new Pos(1, -1) };

        public static bool IsMercCard(CardKind k) { return k >= CardKind.MercGuard && k <= CardKind.UseItem; }




        private DeckKind MercDeckFor(Unit u, bool gun, bool ammo)
        {
            bool post = MercPostSwipe;
            if (!gun || !ammo) return post ? DeckKind.MercMelee : DeckKind.MercMeleePre;
            if (IsCaptain(u)) return DeckKind.CaptainGun;
            WeaponSpec w = u.Gun.Weapon;
            if (w.Shotgun) return post ? DeckKind.MercShotgun : DeckKind.MercShotgunPre;
            switch (w.Kind)
            {
                case GunKind.Sniper: return DeckKind.MercSniper;
                case GunKind.Pistol: return post ? DeckKind.MercPistol : DeckKind.MercPistolPre;
                case GunKind.Rifle: return post ? DeckKind.MercRifle : DeckKind.MercRiflePre;
                default: return post ? DeckKind.MercSmg : DeckKind.MercSmgPre;
            }
        }




        private bool MercUsable(Unit u, CardKind k, CardDef c, out bool ok)
        {
            ok = true;
            if (!IsMercCard(k)) return false;
            Unit p = TargetFor(u);
            if (k == CardKind.UseItem) { ok = UseItemUsable(u); return true; }
            switch (k)
            {
                case CardKind.MercGuard:
                case CardKind.MercGuardTwo:
                    ok = AmmoAtLeast(u, 1) && u.Gun != null && !TooFarToHold(u, p.Pos) && GuardPick(u, p, k == CardKind.MercGuardTwo) != null;
                    return true;
                case CardKind.MercWatch:
                    ok = AmmoAtLeast(u, 1) && u.Gun != null && !TooFarToHold(u, p.Pos) && WatchFan(u, p.Pos).Count > 0;
                    return true;
                case CardKind.MercBackShot:
                    ok = AmmoAtLeast(u, 1) && u.Gun != null;
                    return true;
                case CardKind.MercClear:
                    ok = !UltimateBusy(u) && u.Gun != null && u.Gun.Weapon != null && u.Gun.Loaded >= Cfg.MercClearMinRounds && CanSee(u.Pos, p.Pos) && ClearBand(u, p.Pos).Contains(p.Pos);
                    return true;
                case CardKind.MercAim:
                    ok = !UltimateBusy(u) && AmmoAtLeast(u, 1) && CanShoot(u, u.Pos, p.Pos);
                    return true;
                case CardKind.MercRelocate:
                {
                    Pos spot;
                    ok = RelocateSpot(u, p.Pos, CardMove(u, c), out spot);
                    return true;
                }
                case CardKind.MercSmoke:
                    ok = u.Cards != null && !u.Cards.SmokeUsed && Cheb(u.Pos, p.Pos) >= Cfg.MercSmokeMinDist && CanSee(u.Pos, p.Pos) && Throwables.Of(ItemKind.Smoke) != null;
                    return true;
            }
            return true;
        }




        private bool TooFarToHold(Unit u, Pos at)
        {
            bool butt;
            if ((int)DeckFor(u, out butt) >= FoeCards.FirstDeck) return false;
            WeaponSpec w = u.Gun.Weapon;
            return (w.Kind == GunKind.Rifle || w.Kind == GunKind.Sniper) && Grid.RangeCells(u.Pos, at) > RangeMaxFor(u, w);
        }


        private List<Pos> GuardRay(Pos from, Pos v, int len)
        {
            var list = new List<Pos>();
            Pos c = from;
            for (int i = 0; i < len; i++)
            {
                c = new Pos(c.X + v.X, c.Y + v.Y);
                if (!Grid.InBounds(c) || !Grid.Walkable(c) || ClosedDoorAt(c)) break;
                list.Add(c);
            }
            return list;
        }


        private bool SwipeDoorCell(out Pos at)
        {
            foreach (Door d in Doors) if (d.CardDept > 0 && !d.Open) { at = d.Pos; return true; }
            at = default(Pos);
            return false;
        }


        private bool BetweenYouAndDoor(Pos q, Pos you, Pos door)
        {
            if (q == you || q == door) return false;
            return Cheb(q, you) + Cheb(q, door) <= Cheb(you, door);
        }


        private int[] YourReach(Unit p)
        {
            return Grid.Flood(p.Pos, _occupied, Math.Max(1, MoveCellsOf(p)), null);
        }






        private List<Pos>[] GuardPick(Unit u, Unit p, bool two)
        {
            int[] reach = YourReach(p);
            if (u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Shotgun)
            {
                List<Pos> fan = GuardFan(u, p.Pos);
                int n = 0;
                foreach (Pos q in fan) if (reach[Grid.Index(q)] > 0) n++;
                return n > 0 ? new[] { fan, new List<Pos>() } : null;
            }

            Pos door;
            bool hasDoor = SwipeDoorCell(out door);
            int best = -1, bestCover = 0, bestNear = int.MaxValue, bestBlock = 0;
            int second = -1, secondCover = -1, secondNear = int.MaxValue, secondBlock = 0;
            for (int i = 0; i < Dirs8.Length; i++)
            {
                List<Pos> line = GuardRay(u.Pos, Dirs8[i], Cfg.MercGuardLen);
                int cover = 0, near = int.MaxValue, block = 0;
                foreach (Pos q in line)
                {
                    if (q == p.Pos) continue;
                    if (reach[Grid.Index(q)] > 0) { cover++; if (hasDoor && BetweenYouAndDoor(q, p.Pos, door)) block = 1; }
                    near = Math.Min(near, Cheb(q, p.Pos));
                }
                if (cover > 0 && (block > bestBlock || (block == bestBlock && (cover > bestCover || (cover == bestCover && near < bestNear)))))
                {
                    second = best; secondCover = bestCover; secondNear = bestNear; secondBlock = bestBlock;
                    best = i; bestCover = cover; bestNear = near; bestBlock = block;
                }
                else if (block > secondBlock || (block == secondBlock && (cover > secondCover || (cover == secondCover && near < secondNear)))) { second = i; secondCover = cover; secondNear = near; secondBlock = block; }
            }
            if (best < 0) return null;
            var first = GuardRay(u.Pos, Dirs8[best], Cfg.MercGuardLen); first.Remove(p.Pos);
            var other = new List<Pos>();
            if (two && second >= 0) { other = GuardRay(u.Pos, Dirs8[second], Cfg.MercGuardLen); other.Remove(p.Pos); }
            return new[] { first, other };
        }


        private List<Pos> GuardFan(Unit u, Pos toward)
        {
            var list = new List<Pos>();
            int r = Cfg.MercShotgunGuardLen;
            for (int y = u.Pos.Y - r; y <= u.Pos.Y + r; y++)
                for (int x = u.Pos.X - r; x <= u.Pos.X + r; x++)
                {
                    Pos q = new Pos(x, y);
                    if (q == u.Pos || q == toward || !Grid.InBounds(q) || !Grid.Walkable(q)) continue;
                    if (Grid.RangeCells(u.Pos, q) > r || !InCone(u.Pos, toward, q, Cfg.MercShotgunGuardHalf) || !CanSee(u.Pos, q)) continue;
                    list.Add(q);
                }
            return list;
        }


        public List<Pos> WatchFan(Unit u, Pos toward)
        {
            var list = new List<Pos>();
            if (u.Gun == null || u.Gun.Weapon == null) return list;
            bool sniper = u.Gun.Weapon.Kind == GunKind.Sniper;
            int r = Math.Min(Math.Max(1, RangeMaxFor(u, u.Gun.Weapon)), sniper ? Cfg.MercWatchSniperRange : Cfg.MercWatchRange);
            for (int y = u.Pos.Y - r; y <= u.Pos.Y + r; y++)
                for (int x = u.Pos.X - r; x <= u.Pos.X + r; x++)
                {
                    Pos q = new Pos(x, y);
                    if (q == u.Pos || !Grid.InBounds(q) || !Grid.Walkable(q)) continue;
                    if (Grid.RangeCells(u.Pos, q) > r || !InCone(u.Pos, toward, q, Cfg.MercWatchHalf) || !CanSee(u.Pos, q)) continue;
                    list.Add(q);
                }
            return list;
        }


        public List<Pos> ClearBand(Unit u, Pos toward)
        {
            var list = new List<Pos>();
            double dx = toward.X - u.Pos.X, dy = toward.Y - u.Pos.Y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-9) return list;
            dx /= len; dy /= len;
            double half = Cfg.MercClearWide / 2.0;
            int r = Cfg.MercClearLen;
            for (int y = u.Pos.Y - r; y <= u.Pos.Y + r; y++)
                for (int x = u.Pos.X - r; x <= u.Pos.X + r; x++)
                {
                    Pos q = new Pos(x, y);
                    if (q == u.Pos || !Grid.InBounds(q) || !Grid.Walkable(q)) continue;
                    double vx = x - u.Pos.X, vy = y - u.Pos.Y;
                    double along = vx * dx + vy * dy, side = Math.Abs(-vx * dy + vy * dx);
                    if (along < 0.5 || along > r + 0.5 || side > half + 1e-9) continue;
                    if (CanSee(u.Pos, q)) list.Add(q);
                }
            return list;
        }


        private List<Pos> AimLine(Unit u, Pos at)
        {
            var list = new List<Pos>();
            int n = Math.Max(Math.Abs(at.X - u.Pos.X), Math.Abs(at.Y - u.Pos.Y));
            for (int i = 1; i <= n; i++)
            {
                var q = new Pos((int)Math.Round(u.Pos.X + (at.X - u.Pos.X) * (double)i / n), (int)Math.Round(u.Pos.Y + (at.Y - u.Pos.Y) * (double)i / n));
                if (Grid.InBounds(q) && !list.Contains(q)) list.Add(q);
            }
            return list;
        }


        private Pos SmokeSpot(Unit u, Pos at)
        {
            var mid = new Pos((u.Pos.X + at.X) / 2, (u.Pos.Y + at.Y) / 2);
            if (Grid.InBounds(mid) && Grid.Walkable(mid)) return mid;
            for (int r = 1; r <= 3; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        Pos q = new Pos(mid.X + dx, mid.Y + dy);
                        if (Grid.InBounds(q) && Grid.Walkable(q) && CanSee(u.Pos, q)) return q;
                    }
            return u.Pos;
        }




        private bool ApplyMerc(Unit u, CardKind k, CardDef c, HashSet<int> claimed)
        {
            if (!IsMercCard(k)) return false;
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            s.WindUpCells = null; s.Line2 = null;
            if (k == CardKind.UseItem) { ApplyUseItem(u, k, c, claimed); return true; }
            switch (k)
            {
                case CardKind.MercGuard:
                case CardKind.MercGuardTwo:
                case CardKind.MercWatch:
                {
                    u.Intent = new Intent { Kind = IntentKind.Zone, Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
                    if (k != CardKind.MercWatch)
                    {
                        List<Pos>[] lines = GuardPick(u, p, k == CardKind.MercGuardTwo);
                        if (lines == null) { u.Intent = new Intent { Kind = IntentKind.Zone, Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos }; s.WindUpCells = new List<Pos>(); }
                        else { s.WindUpCells = lines[0]; s.Line2 = lines[1].Count > 0 ? lines[1] : null; }
                    }
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    claimed.Add(Grid.Index(u.Pos));
                    return true;
                }
                case CardKind.MercBackShot:
                {

                    var away = new Pos(u.Pos.X + (u.Pos.X - p.Pos.X), u.Pos.Y + (u.Pos.Y - p.Pos.Y));
                    u.Intent = new Intent { Kind = IntentKind.Reposition, Card = k, From = u.Pos, PlanAt = away, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
                    bool fires;
                    u.Intent.Dest = SeekStand(u, p.Pos, out fires);
                    if (Grid.InBounds(u.Intent.Dest)) claimed.Add(Grid.Index(u.Intent.Dest));
                    return true;
                }
                case CardKind.MercRelocate:
                {
                    Pos spot;
                    RelocateSpot(u, p.Pos, CardMove(u, c), out spot);
                    u.Intent = new Intent { Kind = IntentKind.Relocate, Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = spot };
                    claimed.Add(Grid.Index(spot));
                    return true;
                }
                case CardKind.MercSmoke:
                {
                    Pos center = SmokeSpot(u, p.Pos);
                    u.Intent = new Intent { Kind = IntentKind.Zone, Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
                    s.WindUpAt = center;
                    bool reaches;
                    u.Intent.Dest = LandingCore(u, CardMove(u, c), -1, u.Pos, p.Pos, p.Pos, out reaches);
                    claimed.Add(Grid.Index(u.Intent.Dest));
                    return true;
                }
            }
            return false;
        }


        private List<Pos> MercZoneCells(Unit u)
        {
            CardKind k = u.Intent.Card;
            if (!IsMercCard(k)) return null;
            CardState s = u.Cards;
            if (k == CardKind.UseItem) return UseItemCells(u);
            switch (k)
            {
                case CardKind.MercGuard:
                case CardKind.MercGuardTwo:
                {
                    var l = new List<Pos>();
                    if (s != null && s.WindUpCells != null) l.AddRange(s.WindUpCells);
                    if (s != null && s.Line2 != null) foreach (Pos q in s.Line2) if (!l.Contains(q)) l.Add(q);
                    return l;
                }
                case CardKind.MercWatch: return WatchFan(u, u.Intent.HasPlanAt ? u.Intent.PlanAt : TargetFor(u).Pos);
                case CardKind.MercSmoke:
                {

                    ThrowableDef def = Throwables.Of(ItemKind.Smoke);
                    return def != null ? SmokeCells(s != null ? s.WindUpAt : u.Pos, def.Radius) : new List<Pos>();
                }
            }
            return new List<Pos>();
        }


        private List<Pos> MercWindUp(Unit u, CardDef c, Pos at)
        {
            if (c.Kind == CardKind.MercClear) return ClearBand(u, at);
            if (c.Kind == CardKind.MercAim) return AimLine(u, at);
            return null;
        }







        private Pos BackShotStand(Unit u, Pos playerAt, int move, out bool fires)
        {
            Unit target = TargetFor(u);
            Unit ign = MovedAway(target, playerAt);
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, BlockedFor(target, playerAt)), move, null);
            Pos from = u.Intent.From, toward = u.Intent.HasPlanAt ? u.Intent.PlanAt : playerAt;
            int best = -1, bestFar = -1, bestSteps = int.MaxValue, bestBlock = 0;
            Pos door;
            bool hasDoor = SwipeDoorCell(out door);
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                Pos q = Grid.At(i);
                if (!InCone(from, toward, q, Cfg.CardConeGun) || !CanShoot(u, q, playerAt, ign)) continue;
                int far = Cheb(q, playerAt);
                int block = hasDoor && BetweenYouAndDoor(q, playerAt, door) ? 1 : 0;
                if (block > bestBlock || (block == bestBlock && (far > bestFar || (far == bestFar && dist[i] < bestSteps)))) { best = i; bestBlock = block; bestFar = far; bestSteps = dist[i]; }
            }
            fires = best >= 0;
            return best >= 0 ? Grid.At(best) : u.Pos;
        }


        private bool RelocateSpot(Unit u, Pos playerAt, int move, out Pos spot)
        {
            Unit target = TargetFor(u);
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, BlockedFor(target, playerAt)), move, null);
            int best = -1, bestFar = Cheb(u.Pos, playerAt), bestSteps = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] <= 0) continue;
                Pos q = Grid.At(i);
                if (!BesideCover(q)) continue;
                int far = Cheb(q, playerAt);
                if (far > bestFar || (far == bestFar && best >= 0 && dist[i] < bestSteps)) { best = i; bestFar = far; bestSteps = dist[i]; }
            }
            spot = best >= 0 ? Grid.At(best) : u.Pos;
            return best >= 0;
        }

        private bool BesideCover(Pos q)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    Pos n = new Pos(q.X + dx, q.Y + dy);
                    if (!Grid.InBounds(n)) continue;
                    Terrain t = Grid.Get(n);
                    if (t == Terrain.HalfCover || t == Terrain.FullCover) return true;
                }
            return false;
        }




        private bool ActMerc(Unit u, CardDef c)
        {
            if (!IsMercCard(c.Kind)) return false;
            Unit p = TargetFor(u);
            if (c.Kind == CardKind.UseItem) { ActUseItem(u, c); return true; }
            switch (c.Kind)
            {
                case CardKind.MercGuard:
                case CardKind.MercGuardTwo:
                case CardKind.MercWatch:
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    return true;
                case CardKind.MercRelocate:
                    EnemyMoveToward(u, u.Intent.Dest, CardMove(u, c));
                    if (!u.Down && !IsOver) u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    return true;
                case CardKind.MercSmoke:
                    ActSmoke(u, c);
                    return true;
            }
            return false;
        }


        private SmokeCloud ComingSmoke(Unit u)
        {
            CardState s = u.Cards;
            ThrowableDef def = Throwables.Of(ItemKind.Smoke);
            if (u.Intent.Card != CardKind.MercSmoke || u.Intent.Kind != IntentKind.Zone || s == null || s.SmokeUsed || def == null || !Grid.InBounds(s.WindUpAt)) return null;
            return new SmokeCloud { Center = s.WindUpAt, Radius = def.Radius, RoundsLeft = def.SmokeRoundsOf(Cfg) };
        }


        private void ActSmoke(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            Pos center = s.WindUpAt;
            SmokeCloud coming = ComingSmoke(u);
            if (coming != null)
            {
                if (SnipeBeforeSmoke(u, coming)) return;
                s.SmokeUsed = true;
                u.Facing = DirUtil.Toward(u.Pos, center, u.Facing);
                Emit(EventType.EnemyThrown, u.Id, 0, (int)ItemKind.Smoke, u.Pos, center);
                RunThrow(Throwables.Of(ItemKind.Smoke), u, center);
            }
            if (u.Down || IsOver) return;
            bool reaches;
            Pos at = LandingCore(u, CardMove(u, c), -1, u.Pos, p.Pos, p.Pos, out reaches);
            EnemyMoveToward(u, at, CardMove(u, c));
            if (!u.Down && !IsOver) u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
        }


        private bool MercUnleash(Unit u, CardDef c, List<Pos> area)
        {
            Unit p = TargetFor(u);
            switch (c.Kind)
            {
                case CardKind.MercClear:
                    SprayFire(u, c, area);
                    return true;
                case CardKind.MercAim:
                    if (LostAim(u, p)) return true;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    if (!CanShoot(u, u.Pos, p.Pos)) { BreakWindUp(u, true); return true; }
                    EnemyShoot(u, Math.Max(1, c.Shots), SureShotCard(c.Kind));
                    return true;
            }
            return false;
        }


        internal static bool FollowsAim(CardDef c) { return SureShotCard(c.Kind) || c.Kind == CardKind.GunHeadshot || UnleashAs(c) == CardKind.CartelGunDrug; }


        private bool LostAim(Unit u, Unit now)
        {
            if (u.Intent.TargetId == now.Id) return false;
            BreakWindUp(u, true);
            return true;
        }


        internal static bool SureShotCard(CardKind k) { return k == CardKind.MercAim; }


        private bool SureShotNow(Unit u, ref ShotPreview v)
        {
            if (u.Intent.Kind != IntentKind.Unleash || !SureShotCard(u.Intent.Card)) return false;
            v.Chance = v.FirstPct = 100;
            v.DodgePct = 0;
            return true;
        }


        private void MercAfterHit(Unit u, CardDef c, Unit p)
        {
            if (p.Down) return;
            if ((c.Fx & CardFx.Grab) != 0 && OldMarks.Grab(this, u, p, c.Kind == CardKind.MercGrabHard ? Cfg.MercGrabHardAp : Cfg.MercGrabAp))
                Emit(EventType.Gripped, u.Id, p.Id, p.HeldCost, u.Pos, p.Pos);
            if ((c.Fx & CardFx.Cripple) != 0) ResolveAttack(AttackSpecs.FoeLegBash(this, u, p));
        }


        private bool MercHitsAt(Unit u, Pos at, out bool hits)
        {
            hits = false;
            CardKind k = u.Intent.Card;
            if (!IsMercCard(k)) return false;
            switch (k)
            {
                case CardKind.MercGuard:
                case CardKind.MercGuardTwo:
                    hits = u.Intent.Kind == IntentKind.Zone && !AllyAt(at) && ZoneCells(u).Contains(at) && CanShoot(u, u.Pos, at);
                    return true;
                case CardKind.MercWatch:
                    hits = u.Intent.Kind == IntentKind.Zone && ZoneCells(u).Contains(at) && CanShoot(u, u.Pos, at);
                    return true;
                case CardKind.MercSmoke:
                case CardKind.MercRelocate:
                    return true;
                case CardKind.MercAim:
                    if (u.Intent.Kind == IntentKind.Unleash) { hits = CanShoot(u, u.Pos, at, MovedAway(TargetFor(u), at)); return true; }
                    return false;
            }
            return false;
        }



        internal static bool MercTrapCard(CardKind k) { return k == CardKind.MercGuard || k == CardKind.MercGuardTwo || k == CardKind.MercWatch; }


        private bool MercCanAct(Unit g)
        {
            if (g == null || g.IsAlly || g.Down || g.Body != BodyState.Up || g.Mood != Mood.Hostile || g.StunTurns > 0) return false;
            if (PainStuck(g)) return false;
            return !HandsStopped(g);
        }

        private bool MercTrapArmed(Unit g)
        {
            return MercCanAct(g) && g.Intent.Kind == IntentKind.Zone && MercTrapCard(g.Intent.Card) && g.Gun != null && g.Gun.Weapon != null && CanFire(g.Gun);
        }

        internal bool AnyMercTrap()
        {
            for (int i = 0; i < Units.Count; i++) if (MercTrapArmed(Units[i])) return true;
            return false;
        }

        private bool AnyMercWatch()
        {
            for (int i = 0; i < Units.Count; i++) if (MercTrapArmed(Units[i]) && Units[i].Intent.Card == CardKind.MercWatch) return true;
            return false;
        }


        internal List<Unit> MercTrapsAt(Unit walker, Pos cell)
        {
            List<Unit> list = null;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit g = Units[i];
                if (!MercTrapArmed(g)) continue;
                if (!ZoneCells(g).Contains(cell)) continue;
                if (list == null) list = new List<Unit>();
                list.Add(g);
            }
            return list;
        }





        private bool MercFire(Unit g, Unit walker, Pos cell)
        {
            if (!CanShoot(g, g.Pos, walker.Pos)) return false;
            CardState s = g.Cards;
            CardKind k = g.Intent.Card;
            bool inFirst = s != null && s.WindUpCells != null && s.WindUpCells.Contains(cell);
            bool inSecond = s != null && s.Line2 != null && s.Line2.Contains(cell);
            int times = 1;
            if (k == CardKind.MercGuardTwo) times = (inFirst ? 1 : 0) + (inSecond ? 1 : 0);
            if (times == 0) return false;
            for (int i = 0; i < times && !walker.Down && !IsOver && MercCanAct(g); i++)
            {
                g.Facing = DirUtil.Toward(g.Pos, walker.Pos, g.Facing);
                Emit(EventType.GuardShot, g.Id, walker.Id, k == CardKind.MercWatch ? 1 : 0, g.Pos, walker.Pos);
                if (g.Gun.Weapon.Shotgun) EnemyBlastAt(g, walker.Pos, 1, walker);
                else EnemyShoot(g, 1, false, walker);
            }

            if (k == CardKind.MercWatch) { g.Intent.Kind = IntentKind.Wait; return true; }
            if (inFirst) s.WindUpCells = new List<Pos>();
            if (inSecond) s.Line2 = null;
            if (s.WindUpCells == null || s.WindUpCells.Count == 0) { if (s.Line2 == null || s.Line2.Count == 0) g.Intent.Kind = IntentKind.Wait; }
            return true;
        }


        internal bool MercTrapFire(List<Unit> traps, Unit walker, Pos cell)
        {
            bool any = false;
            foreach (Unit g in traps)
            {
                if (walker.Down || IsOver) break;
                if (!MercTrapArmed(g)) continue;
                any |= MercFire(g, walker, cell);
            }
            return any;
        }





        private bool MercBeforeAction(BattleAction a, Unit actor)
        {
            if (actor == null || !actor.IsAlly) return false;
            ActionTraits kind = ActionTraits.Of(a.Type);
            if (!kind.CrossesWatch && !kind.FiresNow) return false;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit g = Units[i];
                if (!MercTrapArmed(g) || g.Intent.Card != CardKind.MercWatch) continue;
                if (!ZoneCells(g).Contains(actor.Pos)) continue;
                MercFire(g, actor, actor.Pos);
                if (actor.Down || IsOver) return true;
            }
            return false;
        }




        public bool IsHeld(Unit p)
        {
            if (p == null || p.HeldBy1 <= 0) return false;
            Unit h = Find(p.HeldBy1 - 1);
            return h != null && !h.Down && h.StunTurns <= 0 && Grid.Adjacent(h.Pos, p.Pos);
        }


        internal void ReleaseGrips()
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].HeldBy1 > 0 && !IsHeld(Units[i])) Units[i].HeldBy1 = 0;
            PinRules.LetGo(this);
        }


        public int HeldBreakCost(Unit p) { return IsHeld(p) ? Priced(p, Stat.Ap, Ways.PayBreak, Math.Max(1, p.HeldCost)) : 0; }

    }
}
