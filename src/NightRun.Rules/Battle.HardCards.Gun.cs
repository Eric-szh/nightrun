using System;
using System.Collections.Generic;

namespace NightRun.Rules
{









    public sealed partial class Battle
    {

        public const int SuppressApLoss = 1;

        public const int FlashApLoss = 2;

        public const int PowderRounds = 3;

        public const int PowderDazeLevel = 2;

        public const int SlugCells = 6;

        public const int DoubleShotPct = 200;


        public static bool IsHardGunCard(CardKind k)
        {
            switch (k)
            {
                case CardKind.GunSuppress: case CardKind.GunCross: case CardKind.GunHeadshot: case CardKind.GunFlash:
                case CardKind.ShotgunBreach: case CardKind.ShotgunSlug:
                case CardKind.CartelPowder: case CardKind.CartelInject: case CardKind.CartelWeld: case CardKind.CartelBinge:
                    return true;
            }
            return false;
        }


        public static CardKind UnleashAs(CardDef c)
        {
            if (c == null) return CardKind.None;
            if (c.Kind == CardKind.CartelBinge) return c.IsGun ? CardKind.CartelGunDrug : CardKind.CartelDrug;
            return c.Kind;
        }








        private bool HardGunUsable(Unit u, CardKind k, CardDef c)
        {
            Unit p = TargetFor(u);
            switch (k)
            {
                case CardKind.GunCross: return CrossAlly(u) != null;
                case CardKind.GunHeadshot: return AmmoAtLeast(u, 1) && CanShoot(u, u.Pos, p.Pos);
                case CardKind.GunFlash:
                case CardKind.CartelPowder: return ThrowReaches(u, p.Pos);
                case CardKind.ShotgunSlug: return AmmoAtLeast(u, 1) && SlugLine(u.Pos, p.Pos).Contains(p.Pos);
                case CardKind.CartelInject: { Pos spot; Unit t; return InjectSpot(u, out spot, out t); }
                case CardKind.CartelWeld: return ShutterUsable(u);
            }
            return true;
        }

        private static bool AmmoAtLeast(Unit u, int n)
        {
            return u.Gun != null && u.Gun.Weapon != null && u.Gun.Loaded + u.SpareMags * Math.Max(1, u.Gun.Weapon.Magazine) >= n;
        }


        private bool ThrowReaches(Unit u, Pos at)
        {
            return CanSee(u.Pos, at) && Grid.Within(u.Pos, at, Throwables.BaseRange(Cfg)) && Grid.LineOfSight(u.Pos, at, ClosedDoorAt) && !InBlast(at, u.Pos);
        }

        private static bool Armed(Unit o) { return o.Gun != null && o.Gun.Weapon != null && o.Gun.Weapon.IsGun && (o.Gun.Loaded > 0 || o.SpareMags > 0); }


        private Unit CrossAlly(Unit u)
        {
            foreach (Unit o in Units)
                if (o != u && !o.IsAlly && !o.Down && !o.Pest && !o.Panicked && o.Mood == Mood.Hostile && Armed(o)) return o;
            return null;
        }







        public Unit CrossPartner(Unit u, Pos stand, Pos at)
        {
            if (stand == at) return null;
            foreach (Unit o in Units)
            {
                if (o == u || o.IsAlly || o.Down || o.Pest || o.Mood != Mood.Hostile || o.StunTurns > 0 || !Armed(o) || o.Pos == at) continue;
                long dot = (long)(stand.X - at.X) * (o.Pos.X - at.X) + (long)(stand.Y - at.Y) * (o.Pos.Y - at.Y);
                if (dot > 0) continue;
                if (CanShoot(o, o.Pos, at)) return o;
            }
            return null;
        }




        internal bool CrossIgnoresBoxes(Unit shooter, Pos stand, Pos at)
        {
            return shooter != null && !shooter.IsAlly && shooter.Intent.Card == CardKind.GunCross && shooter.Intent.Kind == IntentKind.Reposition && CrossPartner(shooter, stand, at) != null;
        }


        private bool PickCross(Unit u, int[] dist, Pos from, Pos toward, int half, Pos playerAt, Func<Pos, bool> ok, out Pos spot)
        {
            int best = -1, bestSteps = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0 || dist[i] >= bestSteps) continue;
                Pos q = Grid.At(i);
                if (!InCone(from, toward, q, half) || !ok(q) || CrossPartner(u, q, playerAt) == null) continue;
                best = i; bestSteps = dist[i];
            }
            spot = best >= 0 ? Grid.At(best) : u.Pos;
            return best >= 0;
        }




        public int HardShotPct(Unit u)
        {
            if (u == null || u.IsAlly) return 100;
            CardKind k = u.Intent.Card;
            if ((k == CardKind.GunHeadshot || k == CardKind.ShotgunSlug) && (u.Intent.Kind == IntentKind.Unleash || u.Intent.Kind == IntentKind.WindUp)) return DoubleShotPct;
            return 100;
        }


        public List<Pos> SlugLine(Pos from, Pos toward)
        {
            var list = new List<Pos>();
            double dx = toward.X - from.X, dy = toward.Y - from.Y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-9) return list;
            dx /= len; dy /= len;
            for (double t = 0.25; t <= SlugCells + 0.5; t += 0.25)
            {
                var c = new Pos((int)Math.Round(from.X + dx * t), (int)Math.Round(from.Y + dy * t));
                if (c == from) continue;
                if (!Grid.InBounds(c) || Grid.RangeCells(from, c) > SlugCells) break;
                Terrain tt = Grid.Get(c);
                if (tt == Terrain.FullCover || tt == Terrain.Void || ClosedDoorAt(c)) break;
                if (tt == Terrain.Floor && !list.Contains(c)) list.Add(c);
            }
            return list;
        }


        private void ActHeadshot(Unit u, CardDef c)
        {
            CardState s = u.Cards;
            try
            {
                Unit p = TargetFor(u);
                if (LostAim(u, p)) return;
                u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                if (!CanShoot(u, u.Pos, p.Pos)) { BreakWindUp(u, true); return; }
                EnemyShoot(u, Math.Max(1, c.Shots));
            }
            finally { if (s != null) { s.WindUp = 0; s.WindUpCells = null; } }
        }





        private void ActSlug(Unit u, CardDef c)
        {
            CardState s = u.Cards;
            Unit p = TargetFor(u);
            List<Pos> line = s != null && s.WindUpCells != null ? new List<Pos>(s.WindUpCells) : new List<Pos>();
            try
            {
                HeldItem g = u.Gun;
                if (AttackStopped(AttackRules.FoeSlug, u, p, CanFire(g) && line.Count > 0, u.Pos)) return;
                u.Facing = DirUtil.Toward(u.Pos, line[line.Count - 1], u.Facing);
                ResolveAttack(AttackSpecs.FoeSlug(this, u, line));
            }
            finally { if (s != null) { s.WindUp = 0; s.WindUpCells = null; } }
        }




        public bool BreachCell(Pos from, Pos at, out Pos cell)
        {
            cell = at;
            int sx = Math.Sign(from.X - at.X), sy = Math.Sign(from.Y - at.Y);
            var cands = new List<Pos>();
            if (sx != 0) cands.Add(new Pos(at.X + sx, at.Y));
            if (sy != 0) cands.Add(new Pos(at.X, at.Y + sy));
            foreach (Pos c in cands)
            {
                if (!Grid.InBounds(c) || Grid.Get(c) != Terrain.HalfCover || c == from) continue;
                bool special = Alarm != null && Alarm.Cell == c;
                foreach (Container k in Containers) if (k.Pos == c) special = true;
                foreach (Machine m in Machines) if (m.Pos == c) special = true;
                foreach (ShutterSwitch w in Switches) if (w.Pos == c) special = true;
                if (special) continue;
                cell = c;
                return true;
            }
            return false;
        }


        private void BlastCover(Unit u, Pos c)
        {
            var g = new Grid(Grid.W, Grid.H, Grid.Diagonal) { WallCore = Grid.WallCore };
            for (int i = 0; i < Grid.Count; i++) { Pos q = Grid.At(i); g.Set(q, Grid.Get(q)); }
            g.Set(c, Terrain.Floor);
            Grid = g;
            Emit(EventType.HardCardFx, u.Id, -1, (int)CardKind.ShotgunBreach, u.Pos, c);
        }




        private bool InjectSpot(Unit u, out Pos spot, out Unit target)
        {
            spot = u.Pos; target = null;
            CardDef c = CardDefOf(u.Cards != null ? u.Cards.Deck : DeckKind.CartelMelee, CardKind.CartelInject);
            int move = c != null ? CardMove(u, c) : 3;
            int[] dist = Grid.Flood(u.Pos, q => q != u.Pos && _occupied(q), move, null);
            int best = int.MaxValue;
            foreach (Unit o in Units)
            {
                if (o == u || o.IsAlly || o.Down || !IsCartel(o.Kind) || o.Mood != Mood.Hostile || IsNumb(o)) continue;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] < 0 || dist[i] >= best) continue;
                    Pos q = Grid.At(i);
                    if (!Grid.Adjacent(q, o.Pos)) continue;
                    best = dist[i]; spot = q; target = o;
                }
            }
            return target != null;
        }


        private bool ApplyHardGun(Unit u, CardKind k, CardDef c, HashSet<int> claimed)
        {
            if (k != CardKind.CartelInject) return false;
            Pos spot; Unit t;
            bool ok = InjectSpot(u, out spot, out t);
            u.Intent = new Intent { Kind = IntentKind.Shutter, Card = k, From = u.Pos, PlanAt = TargetFor(u).Pos, HasPlanAt = false, TargetId = ok ? t.Id : -1, Dest = ok ? spot : u.Pos };
            if (Grid.InBounds(u.Intent.Dest)) claimed.Add(Grid.Index(u.Intent.Dest));
            return true;
        }


        private void ActInject(Unit u, CardDef c)
        {
            Pos spot; Unit t;
            if (!InjectSpot(u, out spot, out t)) return;
            if (spot != u.Pos) EnemyMoveToward(u, spot, CardMove(u, c));
            if (u.Down || IsOver || WaylayCutNow(u) || t.Down || !Grid.Adjacent(u.Pos, t.Pos)) return;
            u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
            CardState ts = CardsOf(t);
            ts.NumbUntil = Math.Max(ts.NumbUntil, Round + Math.Max(1, Cfg.CardNumbRounds));
            Emit(EventType.HardCardFx, u.Id, t.Id, (int)CardKind.CartelInject, u.Pos, t.Pos);
        }




        private void ActFlashCard(Unit u)
        {
            Pos c = u.Intent.PlanAt;
            if (!Grid.InBounds(c) || !Grid.Within(u.Pos, c, Throwables.RangeOf(ItemKind.Flashbang, Cfg)) || (c != u.Pos && !Grid.LineOfSight(u.Pos, c, ClosedDoorAt)))
            {
                Emit(EventType.EnemyThrowVoid, u.Id, 0, (int)ItemKind.Flashbang, u.Pos, c);
                return;
            }
            u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            bool calm = AnyoneCalmNear(c);
            Emit(EventType.EnemyThrown, u.Id, 0, (int)ItemKind.Flashbang, u.Pos, c);
            List<Unit> caught = Units.FindAll(a => InPlay(a) && FlashReaches(c, a.Pos) && AllyRules.Takes(this, a, AllyFields.Flash));
            if (caught.Count > 0)
            {
                u.Cards.FlashRound = Round + 1;
                u.Cards.FlashWho = Who(caught);
                foreach (Unit t in caught) Emit(EventType.HardCardFx, u.Id, t.Id, (int)CardKind.GunFlash, u.Pos, t.Pos);
            }
            MakeNoise(Cfg.FlashNoise, c, NoiseKind.Bang, calm);
        }


        private static List<int> Who(List<Unit> hit)
        {
            return hit.Count == 1 && hit[0].Id == HeroId ? null : hit.ConvertAll(t => t.Id);
        }

        private static bool On(List<int> who, Unit p) { return who == null ? p.Id == HeroId : who.Contains(p.Id); }


        private void ActPowder(Unit u)
        {
            Pos c = u.Intent.PlanAt;
            u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            List<Unit> caught = AlliesIn(u, ZoneCells(u)).FindAll(t => (t.Pos == c || Grid.LineOfSight(c, t.Pos, ClosedDoorAt)) && Grid.Within(u.Pos, c, Throwables.BaseRange(Cfg)) && AllyRules.Takes(this, t, AllyFields.Powder));
            foreach (Unit t in caught)
            {
                if (IsYou(t)) { u.Cards.PowderFrom = Round + 1; u.Cards.PowderUntil = Round + PowderRounds; }
                else PowderMate(u.Cards, t.Id);
                Emit(EventType.HardCardFx, u.Id, t.Id, (int)CardKind.CartelPowder, u.Pos, c);
            }
            if (caught.Count == 0) Emit(EventType.HardCardFx, u.Id, -1, (int)CardKind.CartelPowder, u.Pos, c);
        }


        private void PowderMate(CardState s, int id)
        {
            var l = new List<int>();
            for (int i = 0; s.PowderMates != null && i + 2 < s.PowderMates.Count; i += 3)
                if (s.PowderMates[i] != id) l.AddRange(s.PowderMates.GetRange(i, 3));
            l.Add(id); l.Add(Round + 1); l.Add(Round + PowderRounds);
            s.PowderMates = l;
        }


        public int PowderDazeHit(Unit u)
        {
            if (u == null || !u.IsAlly) return 0;
            return PowderRoundsLeft(u) > 0 ? Substances.DazeHit(PowderDazeLevel, Cfg) : 0;
        }


        public int PowderRoundsLeft() { return PowderRoundsLeft(Player); }


        public int PowderRoundsLeft(Unit p)
        {
            int left = 0;
            foreach (Unit o in Units)
            {
                CardState s = o.Cards;
                if (o.IsAlly || s == null) continue;
                int from = s.PowderFrom, until = s.PowderUntil;
                if (!IsYou(p))
                {
                    int i = 0, n = s.PowderMates == null ? 0 : s.PowderMates.Count;
                    while (i < n && s.PowderMates[i] != p.Id) i += 3;
                    if (i >= n) continue;
                    from = s.PowderMates[i + 1]; until = s.PowderMates[i + 2];
                }
                if (until <= 0 || Round < from || Round > until) continue;
                left = Math.Max(left, until - Round + 1);
            }
            return left;
        }


        public void PendingApLoss(out int suppress, out int flash) { PendingApLoss(Player, out suppress, out flash); }

        public void PendingApLoss(Unit u, out int suppress, out int flash)
        {
            suppress = 0; flash = 0;
            foreach (Unit o in Units)
            {
                CardState s = o.Cards;
                if (o.IsAlly || s == null) continue;
                if (s.SuppressRound == Round + 1 && s.SuppressOn == u.Id && !o.Down && CanSee(o.Pos, u.Pos)) suppress = SuppressApLoss;
                if (s.FlashRound == Round + 1 && On(s.FlashWho, u)) flash = FlashApLoss;
            }
            if (SuppressedState.ApRoundOf(u) == Round + 1) suppress = SuppressApLoss;
        }




        private void ActWeld(Unit u, CardDef c)
        {
            int id = u.Intent.TargetId;
            ShutterSwitch s = id >= 0 && id < Switches.Count ? Switches[id] : null;
            var wasOpen = new List<Door>();
            if (s != null && s.Doors != null) foreach (int d in s.Doors) if (Doors[d].Open) wasOpen.Add(Doors[d]);
            ActShutter(u, CardMove(u, c));
            int n = 0;
            foreach (Door d in wasOpen) if (!d.Open) { d.Welded = true; n++; }
            if (n > 0) Emit(EventType.HardCardFx, u.Id, s.Id, (int)CardKind.CartelWeld, u.Pos, s.Pos);
        }


        public bool Welded(Door d) { return d != null && d.Welded && !d.Open; }

        private void HardGunRemember(RoomMemory m)
        {
            foreach (Door d in Doors) if (d.Shutter && d.Welded && !d.Open) m.WeldedShutters.Add(d.Id);
        }

        private void HardGunStart(RoomMemory mem)
        {
            if (mem == null || mem.WeldedShutters == null) return;
            foreach (Door d in Doors) if (d.Shutter && mem.WeldedShutters.Contains(d.Id)) { d.Welded = true; d.Open = false; }
        }


        private static void HardGunForget(CardState s) { s.SuppressRound = 0; s.SuppressOn = 0; s.FlashRound = 0; s.FlashWho = null; s.PowderFrom = 0; s.PowderUntil = 0; s.PowderMates = null; }








        internal void HardGunRoundStart(Unit p)
        {
            foreach (Door d in Doors) if (d.Welded && d.Open) d.Welded = false;
            bool suppressed = false, last = Units.FindLast(InPlay) == p;
            foreach (Unit u in Units)
            {
                CardState s = u.Cards;
                if (u.IsAlly || s == null) continue;
                if (s.SuppressRound == Round)
                {
                    bool mine = s.SuppressOn == p.Id;
                    if (last) { s.SuppressRound = 0; s.SuppressOn = 0; }
                    if (mine && !u.Down && CanSee(u.Pos, p.Pos))
                    {
                        ApLedger.LoseAp(this, p, SuppressApLoss, ApWhy.Suppressed);
                        suppressed = true;
                        Emit(EventType.HardCardFx, u.Id, p.Id, (int)CardKind.GunSuppress, u.Pos, p.Pos);
                    }
                }
                if (s.FlashRound == Round)
                {
                    bool mine = On(s.FlashWho, p);
                    if (last) { s.FlashRound = 0; s.FlashWho = null; }
                    if (mine) ApLedger.LoseAp(this, p, FlashApLoss, ApWhy.Flashed);
                }
                if (IsYou(p) && !u.Down && u.StunTurns <= 0 && s.WindUp == (int)CardKind.CartelBinge && s.WindUpRound == Round - 1)
                {
                    int n = 0;
                    foreach (Unit o in Units)
                    {
                        if (o.IsAlly || o.Down || !IsCartel(o.Kind) || o.Mood != Mood.Hostile) continue;
                        CardState os = CardsOf(o);
                        os.NumbUntil = Math.Max(os.NumbUntil, Round + Math.Max(1, Cfg.CardNumbRounds) - 1);
                        n++;
                    }
                    Emit(EventType.HardCardFx, u.Id, n, (int)CardKind.CartelBinge, u.Pos, u.Pos);
                }
            }


            if (SuppressedState.ApRoundOf(p) == Round)
            {
                if (!suppressed) ApLedger.LoseAp(this, p, SuppressApLoss, ApWhy.Suppressed);
            }
        }


        private bool ActHardGun(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            IntentKind kind = u.Intent.Kind;
            switch (c.Kind)
            {
                case CardKind.GunSuppress:
                case CardKind.ShotgunBreach:
                {
                    if (kind != IntentKind.Reposition) return false;
                    bool fires;
                    Pos stand = SeekStand(u, p.Pos, out fires);
                    EnemyMoveToward(u, stand, CardMove(u, c));
                    if (u.Down || IsOver || WaylayCutNow(u)) return true;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    if (!fires || u.Pos != stand) return true;
                    if (c.Kind == CardKind.ShotgunBreach)
                    {
                        Pos cell;
                        if (CanFire(u.Gun) && BreachCell(u.Pos, p.Pos, out cell)) BlastCover(u, cell);
                        EnemyShoot(u);
                        return true;
                    }
                    bool sees = CanShoot(u, u.Pos, p.Pos) && CanFire(u.Gun);
                    EnemyShoot(u, Math.Max(1, c.Shots));
                    if (sees && !u.Down && u.Cards != null && AllyRules.Takes(this, p, AllyFields.Suppress)) { u.Cards.SuppressRound = Round + 1; u.Cards.SuppressOn = p.Id; }
                    return true;
                }
                case CardKind.GunFlash:
                    if (kind != IntentKind.Zone) return false;
                    ActFlashCard(u);
                    return true;
                case CardKind.CartelPowder:
                    if (kind != IntentKind.Zone) return false;
                    ActPowder(u);
                    return true;
                case CardKind.GunHeadshot:
                    if (kind != IntentKind.Unleash) return false;
                    ActHeadshot(u, c);
                    return true;
                case CardKind.ShotgunSlug:
                    if (kind != IntentKind.Unleash) return false;
                    ActSlug(u, c);
                    return true;
                case CardKind.CartelWeld:
                    if (kind != IntentKind.Shutter) return false;
                    ActWeld(u, c);
                    return true;
                case CardKind.CartelInject:
                    if (kind != IntentKind.Shutter) return false;
                    ActInject(u, c);
                    return true;
            }
            return false;
        }


        private bool HardGunHitsAt(Unit u, Pos at, out bool hits)
        {
            hits = false;
            CardKind k = u.Intent.Card;
            IntentKind kind = u.Intent.Kind;
            Unit ign = MovedAway(TargetFor(u), at);
            if (kind == IntentKind.Zone && (k == CardKind.GunFlash || k == CardKind.CartelPowder))
            {
                Pos c = u.Intent.PlanAt;
                hits = ZoneCells(u).Contains(at) && (at == c || Grid.LineOfSight(c, at, ClosedDoorAt));
                return true;
            }
            if (kind == IntentKind.Unleash)
            {
                CardDef c = CurrentCard(u);
                if (k == CardKind.GunHeadshot || (k == CardKind.CartelBinge && c != null && c.IsGun)) { hits = CanShoot(u, u.Pos, at, ign) && (k == CardKind.GunHeadshot || PelletsReach(u, u.Pos, at)); return true; }
                if (k == CardKind.ShotgunSlug) { hits = WindUpCells(u).Contains(at); return true; }
            }
            if (kind == IntentKind.Shutter && (k == CardKind.CartelInject || k == CardKind.CartelWeld)) return true;
            return false;
        }
    }
}
