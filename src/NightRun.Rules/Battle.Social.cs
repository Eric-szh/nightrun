using System;
using System.Collections.Generic;

namespace NightRun.Rules
{












    public sealed partial class Battle
    {






        public bool Sees(Unit u, Pos target, bool anyDirection)
        {
#if !NR_RELEASE

            if (DevSpotFix != 0 && u != null && !u.IsAlly && u.Mood == Mood.Unaware && AllyAt(target))
                return DevSpotFix > 0 && Sees(u, target, true, Eyes(u) + Conspicuous());
#endif
            return Sees(u, target, anyDirection, Eyes(u) + Conspicuous());
        }


        public int DarkLoss(Unit u) { return Dark && u != null && !u.IsAlly ? Cfg.DarkVisionLoss : 0; }


        private int Eyes(Unit u) { return RoomRulesState.Eyes(this, u) - DarkLoss(u); }


        public bool Sees(Unit u, Pos target, bool anyDirection, int range)
        {
            int dx = target.X - u.Pos.X, dy = target.Y - u.Pos.Y;
            if (dx == 0 && dy == 0) return false;
            if (!Grid.Within(u.Pos, target, range)) return false;
            if (!anyDirection)
            {
                Pos f = DirUtil.ToVec(u.Facing);
                int ahead = dx * f.X + dy * f.Y, side = Math.Abs(dx * f.Y - dy * f.X);
                if (ahead <= 0 || side > ahead) return false;
            }
            return CanSee(u.Pos, target);
        }





        public int Conspicuous() { return Conspicuous(Player); }


        public int Conspicuous(Unit a)
        {
            int n = a.ArmorWeight == ArmorWeight.Heavy ? Cfg.VisionHeavyArmorBonus : 0;
            for (int h = 0; h < a.Hands.Length; h++)
                if (a.Hands[h] != null && a.Hands[h].Weapon != null && a.Hands[h].Weapon.Long)
                {
                    n += Cfg.VisionLongGunBonus;
                    break;
                }

            int spot = 0;
            for (int h = 0; h < a.Hands.Length; h++)
                if (a.Hands[h] != null && a.Hands[h].Weapon != null) spot = Math.Max(spot, a.Hands[h].Weapon.SpotPlus);
            n += spot;

            bool lit = LightOnOf(a);
            if (lit) n += Cfg.LightVisionBonus;

            if (lit && Dark) n += Cfg.DarkVisionLoss;
            return n;
        }





        private void TurnFromDoor()
        {
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Mood != Mood.Unaware) continue;
                bool far = false, near = false;
                foreach (Unit a in Units)
                {
                    if (!InPlay(a) || AllySight.Ignored(this, a) || !SeesAlly(u, a, false)) continue;
                    far = true;
                    if (Sees(u, a.Pos, false, Eyes(u))) near = true;
                }
                if (far && !near) u.Facing = DirUtil.Toward(u.Pos, new Pos(2 * u.Pos.X - Entry.X, 2 * u.Pos.Y - Entry.Y), u.Facing);
            }
        }



        private bool HeroAt(Pos p) { Unit h = Hero; return h != null && h.Pos == p; }





        internal static bool InPlay(Unit u) { return u.IsAlly && (!u.Down || u.Id == HeroId); }


        internal BattleStats StatsOf(Unit u) { return u == null || !u.IsAlly || IsYou(u) ? Stats : new BattleStats(); }




        public bool SeesAlly(Unit u, Unit a, bool anyDirection)
        {
#if !NR_RELEASE

            if (DevSpotFix != 0 && u != null && !u.IsAlly && u.Mood == Mood.Unaware)
                return DevSpotFix > 0 && Sees(u, a.Pos, true, Eyes(u) + Conspicuous(a));
#endif
            return Sees(u, a.Pos, anyDirection, Eyes(u) + Conspicuous(a));
        }


        public bool SeesAllyAt(Unit u, Unit a, Pos at, bool anyDirection)
        {
            return Sees(u, at, anyDirection, Eyes(u) + Conspicuous(a));
        }


        public Unit SeenAlly(Unit u, bool anyDirection)
        {
            for (int i = 0; i < Units.Count; i++)
                if (InPlay(Units[i]) && AllySight.GivesAway(this, Units[i]) && SeesAlly(u, Units[i], anyDirection)) return Units[i];
            return null;
        }


        public Unit AllyNear(Pos p)
        {
            Unit best = null;
            long bestD = long.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit a = Units[i];
                if (!InPlay(a) || !AllySight.GivesAway(this, a)) continue;
                long dx = a.Pos.X - p.X, dy = a.Pos.Y - p.Y, d = dx * dx + dy * dy;
                if (d < bestD) { best = a; bestD = d; }
            }
            return best ?? Hero;
        }


        private long AllyDist2(Pos p)
        {
            Unit a = AllyNear(p);
            long dx = p.X - a.Pos.X, dy = p.Y - a.Pos.Y;
            return dx * dx + dy * dy;
        }


        private int AllyRange(Pos p)
        {
            int best = int.MaxValue;
            for (int i = 0; i < Units.Count; i++)
                if (InPlay(Units[i])) best = Math.Min(best, Grid.RangeCells(p, Units[i].Pos));
            return best == int.MaxValue ? Grid.RangeCells(p, Hero.Pos) : best;
        }


        private bool AllyAt(Pos p)
        {
            for (int i = 0; i < Units.Count; i++) if (InPlay(Units[i]) && Units[i].Pos == p) return true;
            return false;
        }


        private Unit TellAt(Pos p)
        {
            for (int i = 0; i < Units.Count; i++) if (InPlay(Units[i]) && Units[i].Pos == p && AllySight.GivesAway(this, Units[i])) return Units[i];
            return null;
        }


        private bool AllyAdjacent(Pos p)
        {
            for (int i = 0; i < Units.Count; i++) if (InPlay(Units[i]) && Grid.Adjacent(p, Units[i].Pos)) return true;
            return false;
        }


        private int[] FloodFromAllies(Func<Pos, bool> wall)
        {
            int[] best = null;
            for (int i = 0; i < Units.Count; i++)
            {
                if (!InPlay(Units[i])) continue;
                int[] d = Grid.Flood(Units[i].Pos, wall, 9999, null);
                if (best == null) { best = d; continue; }
                for (int k = 0; k < best.Length; k++)
                    if (d[k] >= 0 && (best[k] < 0 || d[k] < best[k])) best[k] = d[k];
            }
            return best ?? Grid.Flood(Hero.Pos, wall, 9999, null);
        }


        internal bool Flip(int percent) { return _rng.Percent(percent); }






        public List<Pos> NextVision(Unit u, out Pos pos, out Dir facing)
        {
            pos = u.Pos; facing = u.Facing;
            if (u.IsAlly || u.Down || u.Brain == null || Dazed(u) || (u.Mood != Mood.Unaware && u.Mood != Mood.Pacified)) return null;

            if (u.Trait == Trait.Erratic && u.Mood == Mood.Unaware && !Examining(u.Id)) return null;
            Battle sim = Clone(1);
            Unit su = sim.Find(u.Id);
            if (su == null || su.Brain == null) return null;
            if (sim.Investigating(su)) { sim.LookersSetOff(); sim.ActInvestigate(su); }
            else if (sim.ActChain(su)) { }
            else su.Brain.Act(sim, su);
            pos = su.Pos; facing = su.Facing;
            if (pos == u.Pos && facing == u.Facing) return null;
            return sim.VisionOf(su);
        }


        public List<Pos> VisionIfFacing(Unit u, Dir d)
        {
            Dir old = u.Facing;
            u.Facing = d;
            List<Pos> cells = VisionOf(u);
            u.Facing = old;
            return cells;
        }


        public List<Pos> VisionOf(Unit u) { return VisionOf(u, Player); }


        public List<Pos> VisionOf(Unit u, Unit a)
        {
            if (Dazed(u) || Packs.Guarding(u)) return new List<Pos>();


            var cells = new List<Pos>();
            int r = Eyes(u) + Conspicuous(a);
            if (r < 0) return cells;
            int x0 = Math.Max(0, u.Pos.X - r), x1 = Math.Min(Grid.W - 1, u.Pos.X + r);
            int y0 = Math.Max(0, u.Pos.Y - r), y1 = Math.Min(Grid.H - 1, u.Pos.Y + r);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Pos c = new Pos(x, y);
                    if (Grid.Get(c) == Terrain.Floor && Sees(u, c, false, r)) cells.Add(c);
                }
            return cells;
        }


        internal void Glint(Unit a, int hand)
        {
            WeaponSpec w = WeaponInHand(a, hand);
            if (w == null || !w.PartFx.Glint || !AllySight.GivesAway(this, a)) return;
            foreach (Unit u in Units.ToArray())
            {
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware || !Sees(u, a.Pos, false, Eyes(u) + Conspicuous(a) + Cfg.LongScopeGlint)) continue;
                Alert(u, a);
                Warn(u);
            }
        }


        internal void Notice()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware) continue;
                Unit seen = SeenAlly(u, false);
                if (seen != null) { Alert(u, seen); Warn(u); }
            }
            AllySight.LookAround(this);
        }






        internal void PatrolWalk(Unit u, Pos target, int budget, int[] field = null)
        {
            if (u.Down) return;
            Pos start = u.Pos;
            int steps = 0, seg = 0;
            Unit spotted = null;
            var walk = new BattleCtx(this, u) { Walk = Walks.Patrol };
            if (field == null && this.Shuns(u)) field = WayField(u, target);
            while (steps < budget && u.Pos != target)
            {
                int one;

                Pos next = field != null ? StepDown(u.Pos, field) : BestToward(u, target, 1, out one);
                if (next == u.Pos) break;
                u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                Pos prev = u.Pos;
                u.Pos = next;
                steps++; seg++;
                if (StepOn(walk, prev, next, ref start, ref seg) || CasingWalkOf(u.Id) != null) return;
                if (u.Mood == Mood.Unaware && ((spotted = SeenAlly(u, false)) != null || AllySight.Draws(this, u))) break;
            }
            if (steps == 0) { u.Facing = DirUtil.Toward(u.Pos, target, u.Facing); return; }
            if (seg > 0) Emit(EventType.Moved, u.Id, 0, seg, start, u.Pos);
            AfterEnemyMove(u);
            if (spotted != null && !IsOver && !u.Down && u.Mood == Mood.Unaware) { Alert(u, spotted); Warn(u); }
        }


        private int[] WayField(Unit u, Pos target) { return Grid.Flood(target, this.WallsFor(u, p => ClosedDoorAt(p) || AlarmBlocks(p), target), 9999, null); }


        private Pos StepDown(Pos from, int[] field)
        {
            int here = field[Grid.Index(from)];
            if (here <= 0) return from;
            foreach (Pos d in Grid.Steps)
            {
                Pos n = from + d;
                if (!Grid.Walkable(n) || IsOccupied(n)) continue;
                if (field[Grid.Index(n)] == here - 1) return n;
            }
            return from;
        }






        internal void ReturnWalk(Unit u, int budget)
        {
            if (u.Down || u.Patrol == null) return;
            Pos target = u.Patrol[u.Patrol.Length - 1];
            int[] field = WayField(u, target);
            if (u.Pos != target && field[Grid.Index(u.Pos)] > 0) PatrolWalk(u, target, budget, field);
            if (u.Down || u.Mood != Mood.Unaware && u.Mood != Mood.Pacified) return;
            int left = field[Grid.Index(u.Pos)];
            if (u.Pos == target || left < 0 || left <= 1 && IsOccupied(target))
            {
                u.Patrol = null;
                u.PatrolOneWay = false;
            }
        }






        private Pos ReturnGoal(Pos at)
        {
            Func<Pos, bool> wall = p => ClosedDoorAt(p) || AlarmBlocks(p);
            int[] fromEntry = Grid.Flood(Entry, wall, 9999, null);
            Func<Pos, bool> ok = c => Grid.Walkable(c) && fromEntry[Grid.Index(c)] >= 0 && !Doorway(c) && !ClosedDoorAt(c) && !AlarmBlocks(c);
            Pos best = new Pos(-1, -1);
            int bestD = -1;
            foreach (Container box in Containers)
            {
                if (box.Cover) continue;
                Pos stand = new Pos(-1, -1);
                int standD = int.MaxValue;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Pos c = new Pos(box.Pos.X + dx, box.Pos.Y + dy);
                        if ((dx == 0 && dy == 0) || !Grid.InBounds(c) || !ok(c) || !Grid.Adjacent(c, box.Pos)) continue;
                        int d = fromEntry[Grid.Index(c)];
                        if (d < standD || d == standD && Grid.Index(c) < Grid.Index(stand)) { stand = c; standD = d; }
                    }
                if (stand.X >= 0 && standD > bestD) { best = stand; bestD = standD; }
            }
            if (best.X >= 0) return best;
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos c = Grid.At(i);
                if (!ok(c)) continue;
                if (fromEntry[i] > bestD) { best = c; bestD = fromEntry[i]; }
            }
            return best.X >= 0 ? best : at;
        }





        private void NoticeAlong(Unit walker, List<Pos> path)
        {
            if (!AllySight.GivesAway(this, walker)) return;
            bool anyDir = false;
#if !NR_RELEASE

            if (DevSpotFix < 0) return;
            anyDir = DevSpotFix > 0;
#endif
            for (int k = 0; k + 1 < path.Count; k++)
                for (int i = 0; i < Units.Count; i++)
                {
                    Unit u = Units[i];
                    if (u.IsAlly || u.Down || u.Mood != Mood.Unaware) continue;
                    if (SeesAllyAt(u, walker, path[k], anyDir)) { Alert(u, walker); Warn(u); }
                }
        }









        private void Warn(Unit u)
        {
            if (!Cfg.ThiefWarns || u.Warned || u.Silenced || IsMute(u) || u.Down || u.Pest || u.Mood != Mood.Hostile || !Enemies.IsHuman(u)) return;
            if (u.StunTurns > 0 || u.Panicked || PainStuck(u)) return;
            if (!AnyoneCalmNear(u.Pos, u)) return;
            u.Warned = true;
            Emit(EventType.Warned, u.Id, AllyNear(u.Pos).Id, 0, u.Pos, AllyNear(u.Pos).Pos);
            Sound(u.Pos, Cfg.ShoutRadius, NoiseKind.Warn, true, u);
        }


        private HashSet<Pos> WatchedCells(Unit walker)
        {
            var cells = new HashSet<Pos>();
            if (walker.IsAlly && AllySight.Ignored(this, walker)) return cells;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware) continue;
                foreach (Pos c in VisionOf(u, walker.IsAlly ? walker : Player)) cells.Add(c);
            }
            return cells;
        }


        public const int LetGoMark = 1;


        private void Alert(Unit u, Unit seen = null)
        {
            if (Dazed(u)) return;
            if (seen == null) seen = AllyNear(u.Pos);
            Stats.Noticed++;
            if (!u.Pest) Stats.Spotted++;
            NoteSawYou(u);
            if (u.Id == InvestigatorId) EndInvestigation(0);
            EndCasingWalk(u.Id, false);
            u.Facing = DirUtil.Toward(u.Pos, seen.Pos, u.Facing);

            if (Masked && (u.Attitude == Attitude.Territorial || u.Attitude == Attitude.Parley)) { BecomeHostile(u, seen); return; }
            if (u.Attitude == Attitude.Territorial && RoomRulesState.TakeLetGo(this))
            {
                u.Mood = Mood.Pacified;
                Emit(EventType.Pacified, u.Id, seen.Id, LetGoMark, u.Pos, seen.Pos);
                Moments.Noticed.Run(new BattleCtx(this, u));
            }
            else if (u.Attitude == Attitude.Territorial && !RoomRulesState.Hostile(this))
            {
                u.Mood = Mood.Challenging;
                u.ChallengeLeft = Cfg.ChallengeTurns;
                ChallengedState.Ask(u, seen);
                u.ChallengeDepth = Grid.Distance(seen.Pos, Entry);
                Emit(EventType.Challenged, u.Id, seen.Id, u.ChallengeLeft, u.Pos, seen.Pos);
                ClearSaidState.Stir(this);
                Moments.Noticed.Run(new BattleCtx(this, u));
            }
            else if (u.Attitude == Attitude.Parley)
            {
                u.Mood = Mood.Waiting;
            }
            else BecomeHostile(u, seen);
        }




        public bool Dazed(Unit u) { return u != null && u.ZapDazed && u.StunTurns > 0 && !u.Down; }


        private void WakeDazed(Unit u)
        {
            u.ZapDazed = false;
            if (u.Down || u.Mood != Mood.Unaware) return;
            u.Rushed = true;
            BecomeHostile(u);
        }


        internal void BecomeHostile(Unit u, Unit at = null)
        {
            if (u.Down || u.Surrendered || u.Panicked || u.Mood == Mood.Hostile || Dazed(u)) return;
            if (!u.Pest) Stats.Spotted++;
            NoteSawYou(u);
            bool calm = u.Mood == Mood.Unaware;
            u.Mood = Mood.Hostile;
            ClearSaidState.Stir(this);
            if (at == null || !InPlay(at)) at = TargetFor(u);
            u.Facing = DirUtil.Toward(u.Pos, at.Pos, u.Facing);
            Emit(EventType.TurnedHostile, u.Id, at.Id, 0, u.Pos, at.Pos);
            if (calm) Moments.Noticed.Run(new BattleCtx(this, u));
            Packs.Spread(this, u, at);
        }









        public List<Unit> TheftWitnesses() { return TheftWitnesses(Player); }


        public List<Unit> TheftWitnesses(Unit thief)
        {
            var list = new List<Unit>();
            if (!Private) return list;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (u.Mood != Mood.Pacified && u.Mood != Mood.Waiting && u.Mood != Mood.Challenging) continue;
                if (SeesAlly(u, thief, u.Mood != Mood.Pacified)) list.Add(u);
            }
            return list;
        }


        private void CaughtStealing(Unit thief)
        {
            foreach (Unit u in TheftWitnesses(thief))
            {
                Stats.TheftSeen++;
                Emit(EventType.CaughtStealing, u.Id, thief.Id, 0, u.Pos, thief.Pos);
                BecomeHostile(u, thief);
            }
        }


        internal void Calm(Unit u) { Emit(EventType.CalmedDown, u.Id, 0, 0, u.Pos, u.Pos); }





        private void MakeNoise(int noise, Pos source, int kind)
        {
            MakeNoise(noise, source, kind, AnyoneCalmNear(source));
        }






        internal void MakeNoise(int noise, Pos source, int kind, bool calmBefore)
        {
            if (noise <= 0) return;
            int radius = Cfg.NoiseRadius(noise);
            Sound(source, radius, kind, calmBefore, null);
        }









        public bool Hears(Pos source, int radius, Pos at)
        {
            if (!Grid.Within(source, at, radius)) return false;

            if (Grid.LineOfSight(source, at, ClosedDoorAt)) return true;
            return Grid.Within(source, at, ThroughWallRadius(radius));
        }


        public int ThroughWallRadius(int radius)
        {
            return radius * Cfg.NoiseThroughWallPct / 100;
        }


        private bool Ring(Pos source, ref int radius, int kind, bool calm)
        {
            if (!calm) return false;
            radius = HoodRadius(source, radius);
            if (radius <= 0) return false;
            Emit(EventType.Noise, RoomUnit, kind, radius, source, source);
            return true;
        }


        internal void QuietGunshot(int noise, Pos source, bool calmBefore)
        {
            int radius = Cfg.NoiseRadius(noise);
            if (noise > 0) Ring(source, ref radius, NoiseKind.Gunshot, calmBefore);
        }


        internal void QuietHit(Unit t) { if (!IsOver) RaiseAlert(RollAlertOf(AlertSource.Sniper), true, AlertSource.Sniper, t.Id); }





        private void Sound(Pos source, int radius, int kind, bool calm, Unit except)
        {



            if (!Ring(source, ref radius, kind, calm)) return;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware || u == except || Dazed(u)) continue;
                if (!Hears(source, radius, u.Pos)) continue;
                Emit(EventType.HeardNoise, u.Id, 0, kind, source, u.Pos);
                Alert(u);
            }
        }








        private void Shout(Unit t, WeaponClass cls, bool silentGun, Unit by)
        {
            if (t.Surrendered || t.Panicked) return;
            bool heard = AnyoneCalmNear(t.Pos, t);
            if (_shoutHold == 0) { ShoutNow(t, cls, silentGun, heard, by); return; }

            if (heard && by != null && !t.Hurt && t.StunTurns == 0 && Enemies.IsHuman(t)) BecomeHostile(t, by);
            var held = new HeldShout { Who = t, Cls = cls, Silent = silentGun, Heard = heard, By = by };
            int i = _heldShouts.FindIndex(h => h.Who == t);
            if (i < 0) { _heldShouts.Add(held); return; }
            held.Heard = _heldShouts[i].Heard;
            _heldShouts[i] = held;
        }

        private struct HeldShout { public Unit Who, By; public WeaponClass Cls; public bool Silent; public bool Heard; }
        private int _shoutHold;
        private readonly List<HeldShout> _heldShouts = new List<HeldShout>();

        internal void HoldShouts() { _shoutHold++; }

        internal void ReleaseShouts()
        {
            if (--_shoutHold > 0) return;
            foreach (HeldShout h in _heldShouts) ShoutNow(h.Who, h.Cls, h.Silent, h.Heard, h.By);
            _heldShouts.Clear();
        }

        private void ShoutNow(Unit t, WeaponClass cls, bool silentGun, bool heard, Unit by)
        {
            bool first = !t.Hurt;
            t.Hurt = true;
            if (!Enemies.IsHuman(t)) return;
            if (t.StunTurns > 0) return;

            if (t.Body != BodyState.Up && !(cls == WeaponClass.Gun && !silentGun)) return;
            if (!first) return;
            if (t.Body == BodyState.Up && PainStuck(t)) { t.ShoutOwed = true; return; }
            if (heard) CallOut(t, by);
        }


        public bool PainStuck(Unit u) { return u.FeelsPain && u.Pain >= Cfg.PainMax && !IsNumb(u); }


        internal void CallOut(Unit t, Unit by)
        {


            if (by != null) BecomeHostile(t, by);
            if (t.Silenced || IsMute(t)) return;
            Emit(EventType.Shouted, t.Id, 0, 0, t.Pos, t.Pos);
            Sound(t.Pos, Cfg.ShoutRadius, NoiseKind.Shout, true, t);
        }







        public bool AnyoneCalmNear(Pos source, Unit except = null)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u == except || u.Down || u.Pest || u.Mood == Mood.Hostile) continue;
                if (Grid.Within(source, u.Pos, Cfg.NoiseShowRadius)) return true;
            }
            return false;
        }








        internal void Flash(Pos source)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Unaware || u.Pos == source || Dazed(u)) continue;


                if (!Sees(u, source, false, Cfg.FlashSightCells)) continue;
                Emit(EventType.HeardNoise, u.Id, 0, NoiseKind.Flash, source, u.Pos);
                Alert(u);
            }
        }


        internal void Provoke(Unit t, Unit by) { if (t.Pest) Packs.Stir(this); else OnPlayerAttacked(t, by); }








        internal void OnPlayerAttacked(Unit victim, Unit by, List<Unit> hushed = null)
        {
            bool quiet = hushed != null && hushed.Contains(victim);
            int unseenWitness = 0;
            Dictionary<int, Dir> onlookers = null;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (hushed != null && hushed.Contains(u)) { if (u == victim) MarkAttack(u); continue; }
                if (u == victim) { MarkAttack(u); if (u.Mood != Mood.Hostile) u.CalmAct = _actSeq; BecomeHostile(u, by); continue; }
                if (Dazed(u) || Packs.Neutral(u)) continue;

                bool watching = u.Mood == Mood.Hostile;
                bool seesYou = SeesAlly(u, by, watching);
                bool turned = false;
                if (!seesYou && !Sees(u, victim.Pos, watching, Eyes(u))) continue;



                if (!seesYou && u.Mood == Mood.Unaware && AlertShown)
                {
                    if (!SeesAlly(u, by, true))
                    {
                        Emit(EventType.Witnessed, u.Id, victim.Id, 0, u.Pos, victim.Pos);
                        if (onlookers == null) onlookers = new Dictionary<int, Dir>();
                        onlookers[u.Id] = u.Facing;
                        u.Facing = DirUtil.Toward(u.Pos, victim.Pos, u.Facing);
                        Tape?.Retake(this);
                        unseenWitness = u.Id;
                        continue;
                    }
                    turned = true;
                }
                if (u.Mood != Mood.Hostile) { Emit(EventType.Witnessed, u.Id, victim.Id, turned ? 2 : seesYou ? 1 : 0, u.Pos, victim.Pos); u.CalmAct = _actSeq; }
                BecomeHostile(u, by);
            }
            if (!quiet)
            {
                Packs.Spread(this, victim, by);
                Packs.Stir(this);
            }
            if (onlookers != null && !IsOver)
            {
                LookAtFallen(victim, onlookers);
                if (!quiet) RaiseAlert(RollAlertOf(AlertSource.Mate), true, AlertSource.Mate, unseenWitness);
            }
        }

        private int _actSeq;


        private void MarkAttack(Unit u)
        {
            if (u.CalmHit != 0) return;
            u.CalmHit = u.Mood != Mood.Hostile || (u.CalmAct != 0 && u.CalmAct == _actSeq) ? 1 : 2;
        }







        internal void SetBodyState(Unit t)
        {
            RollGunLeft(t);
            if (t.Pest) { t.Body = BodyState.Dead; return; }
            if (_lastLethal)
            {
                t.Body = BodyState.Bleeding;
                t.BleedOutLeft = Cfg.BleedOutTurns;
                Emit(EventType.DownBleeding, t.Id, 0, t.BleedOutLeft, t.Pos, t.Pos);
            }
            else
            {
                t.Body = BodyState.Unconscious;
                Emit(EventType.KnockedOut, t.Id, 0, 0, t.Pos, t.Pos);
            }
        }





        private void RollGunLeft(Unit t)
        {
            if (t.Surrendered || t.Panicked || t.Gun == null || t.Gun.Weapon == null || t.Body != BodyState.Up) return;
            int dropPct = Cfg.GunDropChance * Math.Max(0, t.LootPct) / 100;
            t.LeavesGun = _rng.Percent(dropPct) || t.Grudge;
            if (t.Gun2 != null && t.Gun2.Weapon != null) t.LeavesGun2 = _rng.Percent(dropPct);
        }


        private List<Unit> StandCaptives()
        {
            List<Unit> held = null;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.Captive) continue;
                if (held == null) held = new List<Unit>();
                held.Add(u);
                Tape?.Hold(this, u, HeldPart.Body);
                u.Down = false;
                u.Body = BodyState.Up;
            }
            return held;
        }

        private void SeatCaptives(List<Unit> held)
        {
            if (held == null) return;
            foreach (Unit u in held)
            {
                if (u.Down) { u.Surrendered = false; continue; }
                u.Down = true;
                u.Body = BodyState.Fled;
                BleedState.Stop(u);
                u.StunTurns = 0;
                Tape?.Release(u, HeldPart.Body);
            }
        }


        internal void TickBleedOut()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.Body != BodyState.Bleeding) continue;
                if (--u.BleedOutLeft > 0) continue;
                u.Body = BodyState.Dead;
                Emit(EventType.BledOut, u.Id, 0, 0, u.Pos, u.Pos);
            }
        }




        internal bool PainBreaks(Unit u) { return PainLevels.Of(u, Cfg) >= PainTier.Severe && !HoldsFirm(u) && !UnderOverwatch(u); }


        internal bool IsChief(Unit u) { return IsCaptain(u) || MapFoes.IsChief(u); }


        internal bool HoldsFirm(Unit u) { AuthorFoe f = u.Def.Theirs; return IsChief(u) || FoeTiers.Of(u).Firm || f != null && f.Firm; }


        private static bool IsMute(Unit u) { AuthorFoe f = u.Def.Theirs; return f != null && f.Mute; }






        internal void Flee(Unit u)
        {
            RollGunLeft(u);
            u.Intent = new Intent();
            u.Surrendered = Cfg.SurrenderRange > 0 && u.HurtByPlayer && !TargetFor(u).Down && Grid.RangeCells(u.Pos, TargetFor(u).Pos) <= Cfg.SurrenderRange;
            u.Waylays = false;
            if (u.Surrendered) { u.Down = true; u.Body = BodyState.Fled; u.Mood = Mood.Pacified; u.StunTurns = 0; BleedState.Stop(u); }
            else
            {
                u.Panicked = true;
                u.DropAt = u.Pos;
                u.ShoutOwed = false;
                if (u.Cards != null) { u.Cards.WindUp = 0; u.Cards.WindUpCells = null; }
                if (u.Id == AlarmRunnerId) AlarmRunnerId = -1;
            }
            Emit(u.Surrendered ? EventType.Surrendered : EventType.Fled, u.Id, 0, 0, u.Pos, u.Pos);
            Packs.Drop(this, u);
            Packs.Scatter(this, u);
            AnnounceClear();
        }







        public Unit BodyAt(Pos p)
        {
            Unit best = null;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.Down || u.Pest || u.Body == BodyState.Fled || u.Pos != p || (u.IsAlly && u.Escaped)) continue;
                if (best == null || BodyRank(u) < BodyRank(best)) best = u;
            }
            return best;
        }


        private static int BodyRank(Unit u)
        {
            if (u.Body == BodyState.Bleeding) return u.BleedOutLeft;
            return u.Body == BodyState.Unconscious ? 1000 : 2000;
        }









        public bool AcceptsGift(Unit t)
        {
            if (t == null || t.IsAlly || t.Down || t.Surrendered || t.Panicked || t.Pest) return false;
            if (Masked) return false;
            if (IsCartel(t.Kind) && !CartelTakesGifts) return false;
            if (t.Mood == Mood.Challenging || t.Mood == Mood.Waiting) return true;
            if (t.Mood == Mood.Hostile && t.Intent.Kind == IntentKind.Truce) return true;
            if (Barter && t.Barters && t.Mood == Mood.Pacified) return true;
            return t.Mood == Mood.Unaware && (t.Attitude == Attitude.Territorial || t.Attitude == Attitude.Parley);
        }




        public bool Dark;

        public bool Barter;

        public int ReturnersLeft, ReturnersArrived;


        internal static bool JoinsBarter(Unit u) { return !u.IsAlly && !u.Pest && !u.Grudge && u.Identity != Identity.Target && StandingPeople.Of(u.Kind) == null; }





        private void StartBarter()
        {
            foreach (Unit u in Units)
            {
                if (!JoinsBarter(u)) continue;
                u.Attitude = Attitude.Parley;
                if (u.Mood == Mood.Challenging) u.Mood = Mood.Waiting;
                u.Barters = true;
            }
        }







        private void RemoveForTonight(int count, int layoutUnits)
        {
            if (count <= 0) return;
            var cands = new List<Unit>();
            foreach (Unit u in Units) if (!u.IsAlly && u.Id <= layoutUnits && StandingPeople.Of(u.Kind) == null) cands.Add(u);
            cands.Sort((a, b) =>
            {
                int ka = (a.Gun != null ? 2 : 0) + (a.Patrol != null ? 1 : 0), kb = (b.Gun != null ? 2 : 0) + (b.Patrol != null ? 1 : 0);
                return ka != kb ? ka.CompareTo(kb) : b.Id.CompareTo(a.Id);
            });
            int left = count;
            var removed = new HashSet<int>();
            foreach (Unit u in cands)
            {
                if (left <= 0) break;
                Units.Remove(u);
                removed.Add(u.Id);
                TonightRemoved++;
                left--;
            }
            PruneChains(removed);
            if (left > 0 && Holes.Count > 0 && Reinforcements > 0)
            {
                int cut = Math.Min(left, Reinforcements);
                Reinforcements -= cut;
                TonightRemoved += cut;
            }
        }


        public int TonightRemoved;

        public int TonightGunsAdded, TonightGunsRemoved;





        private void SwapWeapons(int toGun, int toPipe)
        {
            for (int i = 0; i < Units.Count && toGun > 0; i++)
            {
                Unit u = Units[i];
                if (!u.IsAlly && u.Gun == null && IsCartel(u.Kind) && u.Def.Theirs == null)
                {

                    Unit cg = Cartel.Soldier(u.Id, u.Pos, Cfg, true, _rng, GunSeedFor(u.Id), Firepower, guns: Guns);
                    cg.Facing = u.Facing;
                    cg.Identity = u.Identity; cg.Attitude = u.Attitude; cg.Mood = u.Mood;
                    Units[i] = cg;
                    TonightGunsAdded++;
                    toGun--;
                    continue;
                }
                if (u.IsAlly || u.Gun != null || !Enemies.IsThief(u.Kind)) continue;
                Unit g = DenGunThief(u.Id, u.Pos, Enemies.Nestfire(Cfg, Guns));
                g.Facing = u.Facing;
                Units[i] = g;
                TonightGunsAdded++;
                toGun--;
            }
            for (int i = 0; i < Units.Count && toPipe > 0; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Gun == null || !Enemies.IsThief(u.Kind)) continue;
                Unit t = Enemies.Thief(u.Id, u.Pos, Cfg);
                t.Facing = u.Facing;
                Units[i] = t;
                TonightGunsRemoved++;
                toPipe--;
            }
        }







        internal void UpdateReturners()
        {
            if (ReturnersLeft <= 0 || IsOver) return;
            int first = Math.Max(1, Cfg.TonightReturnRound), gap = Math.Max(1, Cfg.TonightReturnGap);
            bool devNow = false;
#if !NR_RELEASE
            devNow = DevReturnNext;
#endif
            if (!devNow && (Round < first || (Round - first) % gap != 0)) return;
            Func<Pos, bool> wall = p => ClosedDoorAt(p) || AlarmBlocks(p);
            int[] fromEntry = Grid.Flood(Entry, wall, 9999, null);
            int[] fromYou = FloodFromAllies(wall);
            var cands = new List<int>();
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos c = Grid.At(i);
                if (fromEntry[i] < 0 || fromYou[i] < 2 || !Grid.Walkable(c) || IsOccupied(c) || BodyAt(c) != null) continue;

                if (Doorway(c)) continue;
                cands.Add(i);
            }
            cands.Sort((a, b) => fromEntry[a] != fromEntry[b] ? fromEntry[a].CompareTo(fromEntry[b]) : a.CompareTo(b));
            Pos at = new Pos(-1, -1);
            for (int pass = 0; pass < 2 && at.X < 0; pass++)
                foreach (int i in cands)
                {
                    Pos c = Grid.At(i);
                    if (pass == 0 && Crowded(c, false)) continue;
                    at = c;
                    break;
                }
            if (at.X < 0) return;
            bool lateRoom = Cleared && ObjectiveDone;
            Unit u = Enemies.Thief(_nextId++, at, Cfg);
            u.CarriesGoods = true;
            u.LateReturner = lateRoom;
            u.Facing = DirUtil.Toward(Entry, at, Dir.Right);
            Pos goal = ReturnGoal(at);
            if (goal != at)
            {

                u.Patrol = new[] { at, goal };
                u.PatrolIndex = 1;
                u.PatrolOneWay = true;
            }
            Toughen(u);
            Units.Add(u);
            ReturnersLeft--;
#if !NR_RELEASE
            DevReturnNext = false;
#endif
            ReturnersArrived++;
            Emit(EventType.Returned, u.Id, 0, 0, at, at);
            Notice();
        }


        public List<int> GoodsDrops()
        {
            var list = new List<int>();
            foreach (Unit u in Units)
                if (u.CarriesGoods && u.Down && (u.Body != BodyState.Fled || u.Surrendered)) list.Add(u.Id);
            return list;
        }





        private void CutStart()
        {
            if (_wasDone || Corridor || Objective == RoomObjective.Trade || !Allies.Exists(a => a.Incision != null)) return;
            bool foes = RatsInHoles > 0;
            for (int i = 0; i < Units.Count; i++) foes |= !Units[i].IsAlly && !Units[i].Down;
            if (!foes) return;
            _cutRoom = true;
            foreach (Unit p in Allies)
            {
                if (p.Incision == null) continue;
                int before = p.Pain;
                if (!PainLocked(p)) p.Pain = Math.Max(before, Math.Min(Cfg.PainMax, Math.Max(before + p.Incision.Fresh, p.Incision.Pain)));
                p.Incision = p.Incision.Clone();
                p.Incision.Fresh = 0;
                if (p.Pain > before) Emit(EventType.CutAche, p.Id, 0, p.Pain - before, p.Pos, p.Pos);
            }
        }


        private bool TradeDone()
        {

            if (Barter)
            {
                bool traded = Stats.Bartered > 0, waiting = false;
                for (int i = 0; i < Units.Count; i++)
                {
                    Unit u = Units[i];
                    if (u.IsAlly || u.Down) continue;
                    if (u.IsThreat) return false;
                    if (u.Mood == Mood.Waiting) waiting = true;
                }
                return traded || !waiting;
            }
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down) continue;
                if (u.Mood == Mood.Waiting || u.IsThreat) return false;
            }
            return true;
        }







        public List<Incident> Incidents()
        {
            var list = new List<Incident>();
            bool unseen = Witnesses().Count == 0;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Pest || u.Grudge || !u.HurtByPlayer || (!u.Down && !u.Panicked)) continue;

                if (u.DownedByOther) continue;
                IncidentKind kind;
                if (u.Body == BodyState.Dead || u.Body == BodyState.Bleeding) kind = IncidentKind.Killed;
                else if (u.Body == BodyState.Unconscious) kind = !u.Rescued ? IncidentKind.KnockedOut : u.RescuedGood ? IncidentKind.RescuedGood : IncidentKind.RescuedPlain;

                else if (u.Body == BodyState.Fled && u.Surrendered) kind = IncidentKind.KnockedOut;

                else if ((u.Body == BodyState.Fled || (u.Body == BodyState.Up && u.Panicked)) && FledCountsForRep(u)) kind = IncidentKind.FledHurt;

                else continue;
                list.Add(new Incident
                {
                    Identity = u.Identity, FactionId = u.FactionId, Kind = kind, UnitKind = u.Kind,
                    GunId = u.Gun != null && u.Gun.Weapon != null ? u.Gun.Weapon.Id : null,
                    Unseen = unseen, Masked = FaceHidden, Calm = u.CalmHit == 1, BountyPct = u.LootPct
                });
            }
            return list;
        }
    }
}
