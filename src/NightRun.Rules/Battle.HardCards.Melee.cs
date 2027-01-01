using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public sealed partial class Battle
    {

        public const int FlankBonus = 10;

        public const int ScreechCells = 2;

        public const int AshHitPenalty = 30;

        public const int AshCells = 3;

        public const int FoeTrapPain = 20;


        public readonly List<Trap> FoeTraps = new List<Trap>();


        internal bool TrippedOf(Unit by) { return by.TrippedRound > 0 && by.TrippedRound == Round; }
        public bool Tripped { get { return Player != null && TrippedOf(Player); } }


        public int FearPenalty(Unit u) { return FearState.LeftOn(u) == 0 ? 0 : IsChief(u) ? Cfg.FearBossHitPenalty : Cfg.FearHitPenalty; }


        public int AshPenalty(Unit u) { return u != null && u.IsAlly && AshedState.Now(u, Round) ? AshHitPenalty : 0; }


        internal int RallyBonus(Unit u, CardDef c)
        {
            if (u.Cards == null || u.Cards.RallyRound != Round || Round <= 0) return 0;
            if (c.Mode != CardMode.Semi && c.Mode != CardMode.Lock && c.Kind != CardKind.Pounce) return 0;
            if (!u.Pest) return 1;
            return c.Mode == CardMode.Semi ? ScreechCells : 0;
        }




        private bool HardUsable(Unit u, CardKind k, CardDef c, out bool ok)
        {
            ok = true;
            Unit p = TargetFor(u);
            switch (k)
            {
                case CardKind.RatScreech:
                    ok = OtherRats(u) > 0;
                    return true;
                case CardKind.RatBurrow:
                {
                    Pos src, exit;
                    ok = BurrowPlan(u, p.Pos, out src, out exit);
                    return true;
                }
                case CardKind.RatSwarm:
                    ok = !UltimateBusy(u);
                    return true;
                case CardKind.MeatCall:
                    ok = CallableHoles().Count > 0;
                    return true;
                case CardKind.ThiefAsh:
                    ok = AshZone(u.Pos, p.Pos).Contains(p.Pos);
                    return true;
                case CardKind.ThiefDisarm:
                {
                    if (u.Grabbed != null || DisarmHand(p) < 0) { ok = false; return true; }
                    bool reaches;
                    LandingCore(u, CardMove(u, c), Cfg.CardConeMelee, u.Pos, p.Pos, p.Pos, out reaches);
                    ok = reaches;
                    return true;
                }
                case CardKind.ScavTrap:
                    ok = TrapCellBetween(u.Pos, p.Pos, out Pos _);
                    return true;
                case CardKind.ScavCall:
                    ok = CallCell(out Pos _);
                    return true;
            }
            return false;
        }




        private bool ApplyHard(Unit u, CardKind k, CardDef c, HashSet<int> claimed)
        {
            Unit p = TargetFor(u);
            var it = new Intent { Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
            switch (k)
            {
                case CardKind.RatScreech:
                case CardKind.MeatCall:
                case CardKind.ScavCall:
                    it.Kind = IntentKind.Call;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    break;
                case CardKind.RatBurrow:
                {
                    Pos src, exit;
                    BurrowPlan(u, p.Pos, out src, out exit);
                    it.Kind = IntentKind.Zone; it.Dest = exit;
                    break;
                }
                case CardKind.ThiefAsh:
                    it.Kind = IntentKind.Zone;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    break;
                case CardKind.ScavTrap:
                {
                    Pos cell;
                    TrapCellBetween(u.Pos, p.Pos, out cell);
                    it.Kind = IntentKind.Zone; it.Dest = cell;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    break;
                }
                case CardKind.RatSwarm:
                    PlanSwarm(u);
                    return true;
                default:
                    return false;
            }
            u.Intent = it;
            if (k == CardKind.RatBurrow && Grid.InBounds(it.Dest)) claimed.Add(Grid.Index(it.Dest));
            return true;
        }




        private bool ActHard(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            IntentKind ik = u.Intent.Kind;
            if (ik == IntentKind.Pursue && (c.Kind == CardKind.RatFlank || c.Kind == CardKind.ThiefTrip || c.Kind == CardKind.ThiefDisarm || c.Kind == CardKind.ScavPilfer))
            {
                bool reaches;
                Pos at = CardLanding(u, p.Pos, out reaches);
                EnemyMoveToward(u, at, CardMove(u, c));
                if (u.Down || IsOver || !Grid.Adjacent(u.Pos, p.Pos)) return true;
                u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                if (c.Kind == CardKind.ThiefDisarm) { Disarm(u, p); return true; }
                int bonus = c.Kind == CardKind.RatFlank && Flanks(u, u.Pos, p.Pos) ? FlankBonus : 0;
                if (!EnemyAttack(u, p, c.HitBonus, bonus).Struck || IsOver || p.Down) return true;
                if (c.Kind == CardKind.ThiefTrip && OldMarks.Trip(this, p)) Emit(EventType.HardCard, u.Id, p.Id, (int)CardKind.ThiefTrip, u.Pos, p.Pos);
                if (c.Kind == CardKind.ScavPilfer) Pilfer(u, p);
                return true;
            }
            if (ik == IntentKind.Call)
            {
                switch (c.Kind)
                {
                    case CardKind.RatScreech: Screech(u); break;
                    case CardKind.MeatCall: CallHoles(u); break;
                    case CardKind.ScavCall: CallScav(u); break;
                }
                return true;
            }
            if (ik == IntentKind.Zone)
            {
                switch (c.Kind)
                {
                    case CardKind.RatBurrow: ActBurrow(u, c); return true;
                    case CardKind.ThiefAsh: ActAsh(u); return true;
                    case CardKind.ScavTrap: ActTrap(u); return true;
                }
                return false;
            }
            if (ik == IntentKind.Unleash && c.Kind == CardKind.RatSwarm) { SwarmRun(u); return true; }
            return false;
        }


        private bool HardHitsAt(Unit u, Pos at, out bool hits)
        {
            hits = false;
            switch (u.Intent.Card)
            {
                case CardKind.ThiefDisarm:
                {
                    if (u.Intent.Kind != IntentKind.Pursue) return false;
                    bool reaches;
                    CardLanding(u, at, out reaches);
                    hits = reaches && DisarmHand(TargetFor(u)) >= 0;
                    return true;
                }
                case CardKind.RatBurrow:
                    if (u.Intent.Kind != IntentKind.Zone) return false;
                    hits = at != u.Intent.Dest && Grid.Adjacent(at, u.Intent.Dest);
                    return true;
                case CardKind.ThiefAsh:
                    if (u.Intent.Kind != IntentKind.Zone) return false;
                    hits = ZoneCells(u).Contains(at) && CanSee(u.Pos, at);
                    return true;
                case CardKind.ScavTrap:
                    if (u.Intent.Kind != IntentKind.Zone) return false;
                    hits = at == u.Intent.Dest;
                    return true;
                case CardKind.RatScreech: case CardKind.MeatCall: case CardKind.ScavCall:
                    return true;
            }
            return false;
        }


        private List<Pos> HardZoneCells(Unit u)
        {
            switch (u.Intent.Card)
            {
                case CardKind.RatBurrow:
                {
                    var l = new List<Pos>();
                    Pos e = u.Intent.Dest;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            Pos q = new Pos(e.X + dx, e.Y + dy);
                            if (q != e && Grid.Walkable(q) && Grid.Adjacent(q, e)) l.Add(q);
                        }
                    return l;
                }
                case CardKind.ThiefAsh: return AshZone(u.Intent.From, u.Intent.PlanAt);
                case CardKind.ScavTrap: return Grid.InBounds(u.Intent.Dest) ? new List<Pos> { u.Intent.Dest } : new List<Pos>();
            }
            return null;
        }







        public bool Flanks(Unit u, Pos c, Pos playerAt)
        {
            if (!Grid.Adjacent(c, playerAt)) return false;
            foreach (Pos d in new[] { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) })
            {
                Pos w = new Pos(playerAt.X + d.X, playerAt.Y + d.Y);
                if (!Grid.InBounds(w)) return false;
                Terrain t = Grid.Get(w);
                if (t == Terrain.FullCover || t == Terrain.Void) return false;
            }
            Pos m = new Pos(2 * playerAt.X - c.X, 2 * playerAt.Y - c.Y);
            if (!Grid.InBounds(m)) return false;
            Unit o = UnitAt(m);
            return o != null && o != u && !o.IsAlly && !o.Down && o.Pest;
        }


        private bool FlankLanding(Unit u, int move, int half, Pos from, Pos toward, Pos playerAt, out Pos at)
        {
            at = u.Pos;
            int[] dist = Grid.Flood(u.Pos, StandWalls(u, TargetFor(u), playerAt), move, null);
            int best = -1, bestD = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                Pos c = Grid.At(i);
                if (half >= 0 && !InCone(from, toward, c, half)) continue;
                if (!Flanks(u, c, playerAt)) continue;
                if (dist[i] < bestD) { best = i; bestD = dist[i]; }
            }
            if (best < 0) return false;
            at = Grid.At(best);
            return true;
        }



        private int OtherRats(Unit u)
        {
            int n = 0;
            foreach (Unit o in Units) if (o != u && !o.IsAlly && !o.Down && o.Pest) n++;
            return n;
        }


        private void Screech(Unit u)
        {
            int n = 0;
            foreach (Unit o in Units)
            {
                if (o == u || o.IsAlly || o.Down || !o.Pest) continue;
                CardsOf(o).RallyRound = Round + 1;
                n++;
            }
            Emit(EventType.HardCard, u.Id, n, (int)CardKind.RatScreech, u.Pos, u.Pos);
        }


        private List<Hole> CallableHoles()
        {
            var l = new List<Hole>();
            int onBoard = 0, pending = 0;
            foreach (Unit o in Units) if (!o.IsAlly && !o.Down) onBoard++;
            foreach (Hole h in Holes) if (h.Pending) pending++;
            foreach (Hole h in Holes)
            {
                if (onBoard + pending + l.Count >= Cfg.RatMaxOnBoard) break;
                if (h.Pending || IsOccupied(h.Pos)) continue;
                l.Add(h);
            }
            return l;
        }


        private void CallHoles(Unit u)
        {
            List<Hole> l = CallableHoles();
            Emit(EventType.HardCard, u.Id, l.Count, (int)CardKind.MeatCall, u.Pos, u.Pos);
            foreach (Hole h in l)
            {
                h.Pending = true;
                if (Reinforcements > 0) Reinforcements--;
                Emit(EventType.HoleWarn, RoomUnit, 0, Reinforcements, h.Pos, h.Pos);
            }
        }


        private bool CallCell(out Pos cell)
        {
            cell = Entry;
            int[] d = Grid.Flood(Entry, q => ClosedDoorAt(q) || AlarmBlocks(q), 9999, null);
            int best = -1;
            for (int i = 0; i < d.Length; i++)
            {
                if (d[i] < 0) continue;
                Pos c = Grid.At(i);
                if (!Grid.Walkable(c) || IsOccupied(c) || BodyAt(c) != null) continue;
                if (best < 0 || d[i] < d[best]) best = i;
            }
            if (best < 0) return false;
            cell = Grid.At(best);
            return true;
        }


        private void CallScav(Unit u)
        {
            Pos c;
            if (!CallCell(out c)) { Emit(EventType.HardCard, u.Id, -1, (int)CardKind.ScavCall, u.Pos, u.Pos); return; }
            Unit s = Enemies.Scavenger(_nextId++, c, Cfg, false);
            s.Mood = Mood.Hostile;
            s.Facing = DirUtil.Toward(c, TargetFor(u).Pos, s.Facing);
            Toughen(s);
            Units.Add(s);
            Tape?.Hold(this, s, HeldPart.Whole);
            Emit(EventType.HardCard, u.Id, s.Id, (int)CardKind.ScavCall, u.Pos, c);
            Tape?.Release(s, HeldPart.Whole);
            Emit(EventType.Reinforced, s.Id, 0, 0, c, c);
        }







        private bool BurrowPlan(Unit u, Pos playerAt, out Pos src, out Pos exit)
        {
            src = u.Pos; exit = u.Pos;
            int best = -1, bestD = int.MaxValue;
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos q = Grid.At(i);
                bool hole = false;
                foreach (Hole h in Holes) if (h.Pos == q) hole = true;
                if (!hole && Grid.Get(q) != Terrain.HalfCover) continue;
                int d = Cheb(u.Pos, q);
                if (d < bestD) { best = i; bestD = d; }
            }
            if (best < 0) return false;
            src = Grid.At(best);
            int pick = -1, pickD = int.MaxValue;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    Pos q = new Pos(playerAt.X + dx, playerAt.Y + dy);
                    if (q == playerAt || !Grid.Walkable(q) || !Grid.Adjacent(q, playerAt) || ClosedDoorAt(q) || AlarmBlocks(q)) continue;
                    Unit o = UnitAt(q);
                    if (o != null && o != u) continue;
                    int d = Cheb(q, src);
                    if (d < pickD || (d == pickD && Grid.Index(q) < pick)) { pick = Grid.Index(q); pickD = d; }
                }
            if (pick < 0 || FearState.Shies(this, u, u.Pos, Grid.At(pick), FearState.YouAt(this, TargetFor(u), playerAt))) return false;
            exit = Grid.At(pick);
            return true;
        }


        private void ActBurrow(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            Pos exit = u.Intent.Dest, src, ignore;
            BurrowPlan(u, p.Pos, out src, out ignore);
            Unit o = UnitAt(exit);
            if (!Grid.Walkable(exit) || (o != null && o != u) || FearState.Shies(this, u, u.Pos, exit))
            {
                Emit(EventType.HardCard, u.Id, 0, (int)CardKind.RatBurrow, src, u.Pos);
                return;
            }
            List<Unit> near = Units.FindAll(a => InPlay(a) && Grid.Adjacent(exit, a.Pos));
            bool bites = near.Count > 0;
            Emit(EventType.HardCard, u.Id, bites ? 1 : 0, (int)CardKind.RatBurrow, src, exit);
            Pos from = u.Pos;
            u.Pos = exit;
            if (from != exit)
            {

                Pos mf = from; int ms = Math.Max(1, Cheb(from, exit));
                if (StepOn(new BattleCtx(this, u) { Walk = Walks.Burrow }, from, exit, ref mf, ref ms)) return;
                if (ms > 0) Emit(EventType.Moved, u.Id, 0, ms, mf, exit);
            }
            foreach (Unit t in near)
            {
                if (IsOver || t != near[0] && u.Down) return;
                u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
                EnemyAttack(u, t, c.HitBonus, 0);
            }
        }




        private List<Pos> SwarmLine(Unit r, Pos target, out Dir dir)
        {
            dir = DirUtil.Toward(r.Pos, target, r.Facing);
            Pos v = DirUtil.ToVec(dir);
            var l = new List<Pos>();
            Pos c = r.Pos;
            for (int i = 0; i < ChargeOf(r); i++)
            {
                c = c + v;
                if (!Grid.Walkable(c) || ClosedDoorAt(c) || AlarmBlocks(c)) break;
                Unit o = UnitAt(c);
                if (o != null && !o.IsAlly) break;
                l.Add(c);
            }
            return l;
        }





        private void PlanSwarm(Unit u)
        {
            Unit p = TargetFor(u);
            foreach (Unit r in Units)
            {
                if (r.IsAlly || r.Down || !r.Pest || r.StunTurns > 0 || Rooted(r)) continue;
                if (r != u && r.Def == EnemyDefs.MeatRat) continue;
                CardState rs = CardsOf(r);
                if (r != u && rs.WindUp != 0) continue;
                if (r != u) Tape?.Hold(this, r, HeldPart.Plan);
                Dir dir;
                List<Pos> line = SwarmLine(r, p.Pos, out dir);
                rs.WindUp = (int)CardKind.RatSwarm; rs.WindUpRound = Round; rs.WindUpAt = p.Pos; rs.WindUpCells = line;
                r.Facing = dir;
                r.Intent = new Intent { Kind = IntentKind.WindUp, Card = CardKind.RatSwarm, From = r.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = r.Pos, Dir = dir };
            }
        }


        private bool HoldSwarm(Unit u, CardState s)
        {
            if (s.WindUp != (int)CardKind.RatSwarm || s.WindUpRound != Round) return false;
            u.Intent = new Intent { Kind = IntentKind.WindUp, Card = CardKind.RatSwarm, From = u.Pos, PlanAt = s.WindUpAt, HasPlanAt = true, TargetId = TargetFor(u).Id, Dest = u.Pos, Dir = u.Facing };
            return true;
        }


        internal static Dir SwarmDir(Unit u, List<Pos> line)
        {
            return line.Count >= 2 ? DirUtil.Toward(line[0], line[1], u.Facing) : DirUtil.Toward(u.Pos, line[0], u.Facing);
        }


        private void SwarmRun(Unit u)
        {
            CardState s = u.Cards;
            try
            {
                List<Pos> line = s != null ? s.WindUpCells : null;
                if (line == null || line.Count == 0) return;
                Unit hit = EnemyRun(u, SwarmDir(u, line), ChargeOf(u));
                if (hit != null && hit.IsAlly && !IsOver) EnemyAttack(u, hit, Cfg.ChargeHitBonus, 0);
            }
            finally
            {
                if (s != null) { s.WindUp = 0; s.WindUpCells = null; }
            }
        }




        public List<Pos> AshZone(Pos from, Pos toward)
        {
            var l = new List<Pos>();
            for (int y = from.Y - AshCells; y <= from.Y + AshCells; y++)
                for (int x = from.X - AshCells; x <= from.X + AshCells; x++)
                {
                    Pos c = new Pos(x, y);
                    if (c == from || !Grid.Walkable(c)) continue;
                    if (InCone(from, toward, c, Cfg.CardConeMelee)) l.Add(c);
                }
            return l;
        }


        private void ActAsh(Unit u)
        {
            List<Unit> inside = AlliesIn(u, ZoneCells(u)).FindAll(t => CanSee(u.Pos, t.Pos) && AshedState.Hang(this, t));
            u.Facing = DirUtil.Toward(u.Pos, inside.Count > 0 ? inside[0].Pos : u.Intent.PlanAt, u.Facing);
            foreach (Unit t in inside) Emit(EventType.HardCard, u.Id, 1, (int)CardKind.ThiefAsh, u.Pos, t.Pos);
            if (inside.Count == 0) Emit(EventType.HardCard, u.Id, 0, (int)CardKind.ThiefAsh, u.Pos, u.Intent.PlanAt);
        }



        public Trap FoeTrapAt(Pos c)
        {
            foreach (Trap t in FoeTraps) if (t.Pos == c) return t;
            return null;
        }


        private bool TrapCellBetween(Pos a, Pos b, out Pos cell)
        {
            cell = a;
            List<Pos> line = MgBand.Line(a, b);
            line.RemoveAt(0);
            if (line.Count > 0) line.RemoveAt(line.Count - 1);
            if (line.Count == 0) return false;
            int mid = (line.Count - 1) / 2;
            for (int off = 0; off < line.Count; off++)
                foreach (int k in new[] { mid - off, mid + off })
                {
                    if (k < 0 || k >= line.Count) continue;
                    Pos q = line[k];
                    if (!Grid.Walkable(q) || ClosedDoorAt(q) || AlarmBlocks(q) || UnitAt(q) != null || FoeTrapAt(q) != null || TrapAt(q) != null || this.HasGroundItem(q)) continue;
                    cell = q;
                    return true;
                }
            return false;
        }


        private void ActTrap(Unit u)
        {
            Pos c = u.Intent.Dest;
            u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            if (!Grid.Walkable(c) || FoeTrapAt(c) != null || TrapAt(c) != null || this.HasGroundItem(c)) return;
            Emit(EventType.HardCard, u.Id, -1, (int)CardKind.ScavTrap, u.Pos, c);
            var t = new Trap { Pos = c };
            FoeTraps.Add(t);
            Tape?.Retake(this);
            Unit on = UnitAt(c);
            if (on != null) SpringFoeTrap(on, t);
        }


        private void SpringFoeTrap(Unit t, Trap trap)
        {
            FoeTraps.Remove(trap);
            Emit(EventType.HardCard, RoomUnit, t.Id, (int)CardKind.ScavTrap, trap.Pos, trap.Pos);
            ResolveAttack(AttackSpecs.FoeTrap(this, t, trap));
        }


        private int FoeTrapIndex(List<Pos> path)
        {
            if (FoeTraps.Count == 0 || path == null) return -1;
            for (int k = 0; k < path.Count; k++) if (FoeTrapAt(path[k]) != null) return k;
            return -1;
        }


        private void FoeTrapAfterWalk(Unit t)
        {
            Trap tr = FoeTrapAt(t.Pos);
            if (tr != null) SpringFoeTrap(t, tr);
        }


        private Trap FoeTrapOnPath(Unit u, Pos from, Pos to, int budget, ref int steps)
        {
            return FoeTraps.Count == 0 ? null : TrapOnWay(u, from, to, budget, FoeTrapAt, ref steps);
        }


        private Trap TrapOnWay(Unit u, Pos from, Pos to, int budget, Func<Pos, Trap> at, ref int steps)
        {
            List<Pos> path = FloodPath(u, from, to, budget);
            for (int k = 0; path != null && k < path.Count; k++)
            {
                Trap t = at(path[k]);
                if (t != null) { steps = k + 1; return t; }
            }
            return null;
        }




        public int DisarmHand() { return DisarmHand(Hero); }


        public int DisarmHand(Unit victim)
        {
            if (victim == null || victim.Hands == null || !AllyRules.Robbable(this, victim)) return -1;
            int best = -1, bestP = -1;
            for (int h = 0; h < victim.Hands.Length; h++)
            {
                HeldItem it = victim.Hands[h];
                if (it == null || it.Weapon == null) continue;
                int price = it.Weapon.Id != null ? Math.Max(0, SiteLoot.Price(it.Weapon.Id)) : 0;
                if (price > bestP) { best = h; bestP = price; }
            }
            return best;
        }


        private void Disarm(Unit u, Unit p)
        {
            if (u.Grabbed != null || HandsStopped(u)) return;
            int h = DisarmHand(p);
            if (h < 0) return;
            HeldItem it = p.Hands[h];
            EmptyHand(p, h, true);
            u.Grabbed = it;
            Emit(EventType.HardCard, u.Id, h, (int)CardKind.ThiefDisarm, u.Pos, p.Pos);
        }


        internal void EmptyHand(Unit p, int h, bool dropAim)
        {
            Tape?.Hold(this, p, HeldPart.Hands);
            p.Hands[h] = null;
            HandGone(p, h, dropAim);
            Tape?.Release(p, HeldPart.Hands);
        }


        internal void HandGone(Unit p, int h, bool dropAim)
        {
            if (dropAim) DropAim(p);
            if (p.Watching && p.WatchHand == h) LoseStance(p, 0, 2);
            if (p.Retaliating && p.CounterHand == h) LoseStance(p, 1, 2);
            if (p.Guarding && p.GuardHand == h) LoseStance(p, 2, 2);
        }


        public List<KeyValuePair<int, HeldItem>> DisarmDrops()
        {
            var l = new List<KeyValuePair<int, HeldItem>>();
            foreach (Unit u in Units)
                if (!u.IsAlly && (u.Panicked || (u.Down && !u.Escaped)) && u.Grabbed != null) l.Add(new KeyValuePair<int, HeldItem>(u.Id, u.Grabbed));
            return l;
        }



        private static bool PilferKind(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Food:
                case ItemKind.BasicBandage: case ItemKind.HemoBandage: case ItemKind.OintmentBandage: case ItemKind.SmellingSalts:
                case ItemKind.BloodBag: case ItemKind.RubbingAlcohol: case ItemKind.Salve: case ItemKind.SurgeryKit: case ItemKind.Phagimycin:
                case ItemKind.SkinGraft: case ItemKind.MedicalRoe: case ItemKind.CommonMedical: case ItemKind.RestrictedMedical:
                    return true;
            }
            return false;
        }


        public int PilferTarget() { return PilferTarget(Hero); }


        public int PilferTarget(Unit victim)
        {
            int best = -1, bestP = -1;
            if (!AllyRules.Robbable(this, victim)) return best;
            for (int k = 0; k < victim.Items.Length && k < ItemKinds.Count; k++)
            {
                if (IsYou(victim) && StealFilter != null && !StealFilter(k)) continue;
                if (victim.Items[k] <= 0 || !PilferKind((ItemKind)k)) continue;
                int pr = ItemPrice((ItemKind)k);
                if (pr > bestP) { best = k; bestP = pr; }
            }
            return best;
        }


        private void Pilfer(Unit u, Unit victim)
        {
            if (u.Stolen >= 0) return;
            int k = PilferTarget(victim);
            if (k < 0) return;
            victim.Items[k]--;
            u.Stolen = k;
            Emit(EventType.Stole, u.Id, victim.Id, k, u.Pos, victim.Pos);
        }
    }
}
