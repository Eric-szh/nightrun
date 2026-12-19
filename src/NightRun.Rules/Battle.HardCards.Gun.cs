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
            return CanSee(u.Pos, at) && Grid.Within(u.Pos, at, Cfg.ThrowRange) && Grid.LineOfSight(u.Pos, at, ClosedDoorAt) && !InBlast(at, u.Pos);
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
                if (o == u || o.IsAlly || Incapacitated(o) || o.Pest || o.Mood != Mood.Hostile || o.StunTurns > 0 || !Armed(o) || o.Pos == at) continue;
                long dot = (long)(stand.X - at.X) * (o.Pos.X - at.X) + (long)(stand.Y - at.Y) * (o.Pos.Y - at.Y);
                if (dot > 0) continue;
                if (CanShoot(o, o.Pos, at)) return o;
            }
            return null;
        }




        internal bool CrossIgnoresBoxes(Unit shooter, Pos stand, Pos at)
        {
            bool outcome = shooter != null && !shooter.IsAlly && shooter.Intent.Card == CardKind.GunCross && shooter.Intent.Kind == IntentKind.Reposition && CrossPartner(shooter, stand, at) != null;
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.CalibrationCross.After(this, shooter, stand, at, ref outcome);
#endif
            return outcome;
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
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return HardShotPctBase(u);
            int outcome = HardShotPctBase(u);
            NRD.CalPower.After(this, u, ref outcome);
            return outcome;
        }

        private int HardShotPctBase(Unit u)
#endif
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
                if (u.Down || WaylayCutNow(u) || !CanFire(g) || line.Count == 0) { Emit(EventType.EnemyShotVoid, u.Id, p.Id, 0, u.Pos, u.Pos); return; }
                WeaponSpec w = g.Weapon;
                Pos end = line[line.Count - 1];
                u.Facing = DirUtil.Toward(u.Pos, end, u.Facing);
                Stats.EnemyAttacks++;
                bool calm = AnyoneCalmNear(u.Pos);
                if (!Dummies && GunJam(u, g, JamChance(w)))
                {
                    EnemyJamAt(u, g, p.Id, p.Pos);
                    return;
                }
                u.ShotRound = Round;
                g.Loaded--;
                EnemyWear(w, 1);
                AddKick(u, g, 1);
                var who = new List<Unit>();
                foreach (Pos q in line) { Unit t = UnitAt(q); if (t != null && t != u && !t.Down) who.Add(t); }
                Emit(EventType.ShotgunBlast, u.Id, ShotgunBand(u, u.Pos, end), who.Count, u.Pos, end);
                int critP = Dummies ? 0 : CritChance(w, p);
                for (int i = 0; i < who.Count; i++)
                {
                    Unit t = who[i];
                    if (t.Down || IsOver) continue;
                    HitOdds odds = t.IsAlly ? EnemyShotOdds(u, u.Pos, t.Pos, 0) : AllyShotOdds(u, t, 0);
                    int chance = odds.A, roll, dodgeRoll;
                    ShotVolley vol = RecordEvents ? new ShotVolley { Kind = VolleyKind.Slug, Round = Round, ShooterId = u.Id, TargetId = t.Id, Gun = w, Mode = FireMode.Single, Rounds = AmmoKind.Standard } : null;
                    ShotReport rep = ShotReport.Add(vol, t.Id, odds, 0);
                    if (rep != null) { rep.HasCalc = true; rep.Calc = EnemyHitRows(u, w, t, 0, 0); }
                    int ev0 = Events.Count;
                    bool hit = RollBothSeen(u, t, odds, out roll, out dodgeRoll);
                    if (rep != null) rep.Rolled(roll, dodgeRoll, hit);
                    if (!hit)
                    {
                        Emit(EventType.EnemyShotMiss, u.Id, t.Id, i, u.Pos, t.Pos); StampRoll(roll, chance);
                        if (rep != null) rep.Attach(Events, ev0);
                        continue;
                    }
                    Emit(EventType.EnemyShotHit, u.Id, t.Id, i, u.Pos, t.Pos);
                    StampRoll(roll, chance);
                    int dist = ShotgunBand(u, u.Pos, t.Pos);
                    int crit = 100;
                    if (t.IsAlly) { Stats.EnemyHits++; crit = RollCrit(critP, u, t, i); }
                    if (rep != null)
                    {
                        rep.Attach(Events, ev0);
                        NoteEnemyShotDamage(rep, u, w, t, dist, crit, DoubleShotPct, t.IsAlly ? critP : 0);
                    }
                    int hev = Events.Count;
                    HurtBy(t, EnemyGunRaw(u, w, dist).Pct(DoubleShotPct).Pct(crit), WeaponClass.Gun, EnemyStrike(u, w), u);
                    if (rep != null) rep.After(t, Events, hev);
                }
                MakeNoise(w.Noise, u.Pos, NoiseKind.Gunshot, calm);
                if (w.Suppressed <= 0) Flash(u.Pos);
                if (Dummies) g.Loaded = w.Magazine;
                SettleKick(u, end, false, g);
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
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return InjectSpotBase(u, out spot, out target);
            bool outcome = InjectSpotBase(u, out spot, out target);
            NRD.LedgerSupportPatch.After(this, u, ref spot, ref target, outcome);
            return outcome;
        }

        private bool InjectSpotBase(Unit u, out Pos spot, out Unit target)
#endif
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
            if (u.Down || IsOver || t.Down || !Grid.Adjacent(u.Pos, t.Pos)) return;
            u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
            CardState ts = CardsOf(t);
            ts.NumbUntil = Math.Max(ts.NumbUntil, Round + Math.Max(1, Cfg.CardNumbRounds));
            Emit(EventType.HardCardFx, u.Id, t.Id, (int)CardKind.CartelInject, u.Pos, t.Pos);
        }




        private void ActFlashCard(Unit u)
        {
            Unit p = TargetFor(u);
            Pos c = u.Intent.PlanAt;
            if (!Grid.InBounds(c) || !Grid.Within(u.Pos, c, Cfg.ThrowRange) || (c != u.Pos && !Grid.LineOfSight(u.Pos, c, ClosedDoorAt)))
            {
                Emit(EventType.EnemyThrowVoid, u.Id, 0, (int)ItemKind.Flashbang, u.Pos, c);
                return;
            }
            u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            bool calm = AnyoneCalmNear(c);
            Emit(EventType.EnemyThrown, u.Id, 0, (int)ItemKind.Flashbang, u.Pos, c);
            if (FlashReaches(c, p.Pos))
            {
                u.Cards.FlashRound = Round + 1;
                Emit(EventType.HardCardFx, u.Id, p.Id, (int)CardKind.GunFlash, u.Pos, p.Pos);
            }
            MakeNoise(Cfg.FlashNoise, c, NoiseKind.Bang, calm);
        }


        private void ActPowder(Unit u)
        {
            Unit p = TargetFor(u);
            Pos c = u.Intent.PlanAt;
            u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            bool caught = ZoneCells(u).Contains(p.Pos) && (p.Pos == c || Grid.LineOfSight(c, p.Pos, ClosedDoorAt)) && Grid.Within(u.Pos, c, Cfg.ThrowRange);
            if (caught)
            {
                u.Cards.PowderFrom = Round + 1;
                u.Cards.PowderUntil = Round + PowderRounds;
            }
            Emit(EventType.HardCardFx, u.Id, caught ? p.Id : -1, (int)CardKind.CartelPowder, u.Pos, c);
        }


        public int PowderDazeHit(Unit u)
        {
            if (u == null || !u.IsAlly) return 0;
            return PowderRoundsLeft() > 0 ? Substances.DazeHit(PowderDazeLevel, Cfg) : 0;
        }


        public int PowderRoundsLeft()
        {
            int left = 0;
            foreach (Unit o in Units)
            {
                CardState s = o.Cards;
                if (o.IsAlly || s == null || s.PowderUntil <= 0 || Round < s.PowderFrom || Round > s.PowderUntil) continue;
                left = Math.Max(left, s.PowderUntil - Round + 1);
            }
            return left;
        }


        public void PendingApLoss(out int suppress, out int flash)
        {
            suppress = 0; flash = 0;
            foreach (Unit o in Units)
            {
                CardState s = o.Cards;
                if (o.IsAlly || s == null) continue;
                if (s.SuppressRound == Round + 1 && !o.Down && CanSee(o.Pos, Player.Pos)) suppress = SuppressApLoss;
                if (s.FlashRound == Round + 1) flash = FlashApLoss;
            }
            if (Player.PinnedApRound == Round + 1) suppress = SuppressApLoss;
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.CalPreviewLoss.After(this, ref suppress, ref flash);
#endif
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


        private bool PressSwitchWelded(Unit actor, int id, bool dry, out string why)
        {
            bool ok = DoPressSwitch(actor, id, dry, out why);
            if (!ok || dry) return ok;
            int n = 0;
            Pos at = actor.Pos;
            foreach (Door d in Doors) if (d.Welded && d.Open) { d.Open = false; n++; at = d.Pos; }
            if (n > 0) Emit(EventType.HardCardFx, actor.Id, -1, (int)CardKind.CartelWeld, actor.Pos, at);
            return ok;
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


        private static void HardGunForget(CardState s) { s.SuppressRound = 0; s.FlashRound = 0; s.PowderFrom = 0; s.PowderUntil = 0; }







        private void HardGunRoundStart(Unit p)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.CalResolveLoss.Before(this, p);
#endif
            foreach (Door d in Doors) if (d.Welded && d.Open) d.Welded = false;
            bool suppressed = false;
            foreach (Unit u in Units)
            {
                CardState s = u.Cards;
                if (u.IsAlly || s == null) continue;
                if (s.SuppressRound == Round)
                {
                    s.SuppressRound = 0;
                    if (!u.Down && CanSee(u.Pos, p.Pos))
                    {
                        p.AP = Math.Max(0, p.AP - SuppressApLoss);
                        suppressed = true;
                        Emit(EventType.HardCardFx, u.Id, p.Id, (int)CardKind.GunSuppress, u.Pos, p.Pos);
                    }
                }
                if (s.FlashRound == Round)
                {
                    s.FlashRound = 0;
                    p.AP = Math.Max(0, p.AP - FlashApLoss);
                }
                if (!u.Down && u.StunTurns <= 0 && s.WindUp == (int)CardKind.CartelBinge && s.WindUpRound == Round - 1)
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


            if (p.PinnedApRound == Round)
            {
                if (!suppressed) p.AP = Math.Max(0, p.AP - SuppressApLoss);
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
                    if (u.Down || IsOver) return true;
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
                    if (sees && !u.Down && u.Cards != null) u.Cards.SuppressRound = Round + 1;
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
                if (k == CardKind.GunHeadshot || (k == CardKind.CartelBinge && c != null && c.IsGun)) { hits = CanShoot(u, u.Pos, at, ign); return true; }
                if (k == CardKind.ShotgunSlug) { hits = WindUpCells(u).Contains(at); return true; }
            }
            if (kind == IntentKind.Shutter && (k == CardKind.CartelInject || k == CardKind.CartelWeld)) return true;
            return false;
        }
    }
}
