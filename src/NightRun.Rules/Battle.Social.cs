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
                return DevSpotFix > 0 && Sees(u, target, true, u.VisionCells - DarkLoss(u) + Conspicuous());
#endif
            return Sees(u, target, anyDirection, u.VisionCells - DarkLoss(u) + Conspicuous());
        }


        public int DarkLoss(Unit u) { return Dark && u != null && !u.IsAlly ? Cfg.DarkVisionLoss : 0; }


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
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.MachineInit.Before(this);
#endif
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Mood != Mood.Unaware) continue;
                bool far = false, near = false;
                foreach (Unit a in Units)
                {
                    if (!a.IsAlly || !SeesAlly(u, a, false)) continue;
                    far = true;
                    if (Sees(u, a.Pos, false, u.VisionCells - DarkLoss(u))) near = true;
                }
                if (far && !near) u.Facing = DirUtil.Toward(u.Pos, new Pos(2 * u.Pos.X - Entry.X, 2 * u.Pos.Y - Entry.Y), u.Facing);
            }
        }






        public bool SeesAlly(Unit u, Unit a, bool anyDirection)
        {
#if !NR_RELEASE

            if (DevSpotFix != 0 && u != null && !u.IsAlly && u.Mood == Mood.Unaware)
                return DevSpotFix > 0 && Sees(u, a.Pos, true, u.VisionCells - DarkLoss(u) + Conspicuous(a));
#endif
            return Sees(u, a.Pos, anyDirection, u.VisionCells - DarkLoss(u) + Conspicuous(a));
        }


        public bool SeesAllyAt(Unit u, Unit a, Pos at, bool anyDirection)
        {
            return Sees(u, at, anyDirection, u.VisionCells - DarkLoss(u) + Conspicuous(a));
        }


        public Unit SeenAlly(Unit u, bool anyDirection)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && SeesAlly(u, Units[i], anyDirection)) return Units[i];
            return null;
        }


        public bool SeesAnyAlly(Unit u, bool anyDirection) { return SeenAlly(u, anyDirection) != null; }


        public Unit AllyNear(Pos p)
        {
            Unit best = null;
            long bestD = long.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit a = Units[i];
                if (!a.IsAlly) continue;
                long dx = a.Pos.X - p.X, dy = a.Pos.Y - p.Y, d = dx * dx + dy * dy;
                if (d < bestD) { best = a; bestD = d; }
            }
            return best ?? Player;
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
                if (Units[i].IsAlly) best = Math.Min(best, Grid.RangeCells(p, Units[i].Pos));
            return best == int.MaxValue ? Grid.RangeCells(p, Player.Pos) : best;
        }


        private bool AllyAt(Pos p)
        {
            for (int i = 0; i < Units.Count; i++) if (Units[i].IsAlly && Units[i].Pos == p) return true;
            return false;
        }


        private bool AllyAdjacent(Pos p)
        {
            for (int i = 0; i < Units.Count; i++) if (Units[i].IsAlly && Grid.Adjacent(p, Units[i].Pos)) return true;
            return false;
        }


        private int[] FloodFromAllies(Func<Pos, bool> wall)
        {
            int[] best = null;
            for (int i = 0; i < Units.Count; i++)
            {
                if (!Units[i].IsAlly) continue;
                int[] d = Grid.Flood(Units[i].Pos, wall, 9999, null);
                if (best == null) { best = d; continue; }
                for (int k = 0; k < best.Length; k++)
                    if (d[k] >= 0 && (best[k] < 0 || d[k] < best[k])) best[k] = d[k];
            }
            return best ?? Grid.Flood(Player.Pos, wall, 9999, null);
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
            if (sim.Investigating(su)) sim.ActInvestigate(su);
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


        public List<Pos> VisionOf(Unit u)
        {
            if (Dazed(u)) return new List<Pos>();


            var cells = new List<Pos>();
            int r = u.VisionCells - DarkLoss(u) + Conspicuous();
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


        private void Notice()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware) continue;
                Unit seen = SeenAlly(u, false);
                if (seen != null) { Alert(u, seen); Warn(u); }
            }
        }






        internal void PatrolWalk(Unit u, Pos target, int budget, int[] field = null)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.HiveWaypoint.Before(this, u, target, ref field);
#endif
            if (u.Down) return;
            Pos start = u.Pos;
            int steps = 0;
            Unit spotted = null;
            while (steps < budget && u.Pos != target)
            {
                int one;

                Pos next = field != null ? StepDown(u.Pos, field) : BestToward(u.Pos, target, 1, out one);
                if (next == u.Pos) break;
                u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                u.Pos = next;
                steps++;
                if (u.Mood == Mood.Unaware && (spotted = SeenAlly(u, false)) != null) break;
            }
            if (steps == 0) { u.Facing = DirUtil.Toward(u.Pos, target, u.Facing); return; }
            Emit(EventType.Moved, u.Id, 0, steps, start, u.Pos);
            AfterEnemyMove(u);
            if (spotted != null && !IsOver && !u.Down && u.Mood == Mood.Unaware) { Alert(u, spotted); Warn(u); }
        }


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
            Func<Pos, bool> wall = p => ClosedDoorAt(p) || AlarmBlocks(p);
            int[] field = Grid.Flood(target, wall, 9999, null);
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
            Func<Pos, bool> ok = c => Grid.Walkable(c) && fromEntry[Grid.Index(c)] >= 0 && c != Entry && !(HasExit && c == Exit) && !ClosedDoorAt(c) && !AlarmBlocks(c);
            Pos best = new Pos(-1, -1);
            int bestD = -1;
            foreach (Container box in Containers)
            {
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
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                NoticeAlongBase(walker, path);
                return;
            }
            NoticeAlongBase(walker, path);
            NRD.VaultWalk.After(this, walker, path);
        }

        private void NoticeAlongBase(Unit walker, List<Pos> path)
#endif
        {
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
            if (!Cfg.ThiefWarns || u.Warned || u.Silenced || u.Down || u.Pest || u.Mood != Mood.Hostile || !Enemies.IsHuman(u)) return;
            if (u.StunTurns > 0 || u.Panicked || PainStuck(u)) return;
            if (!AnyoneCalmNear(u.Pos, u)) return;
            u.Warned = true;
            Emit(EventType.Warned, u.Id, AllyNear(u.Pos).Id, 0, u.Pos, AllyNear(u.Pos).Pos);
            Sound(u.Pos, Cfg.ShoutRadius, NoiseKind.Warn, true, u);
        }


        private HashSet<Pos> WatchedCells()
        {
            var cells = new HashSet<Pos>();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware) continue;
                foreach (Pos c in VisionOf(u)) cells.Add(c);
            }
            return cells;
        }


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

            if (Masked && (u.Attitude == Attitude.Territorial || u.Attitude == Attitude.Parley)) { BecomeHostile(u); return; }
            if (u.Attitude == Attitude.Territorial)
            {
                u.Mood = Mood.Challenging;
                u.ChallengeLeft = Cfg.ChallengeTurns;
                u.ChallengeDepth = Grid.Distance(seen.Pos, Entry);
                Emit(EventType.Challenged, u.Id, seen.Id, u.ChallengeLeft, u.Pos, seen.Pos);
            }
            else if (u.Attitude == Attitude.Parley)
            {
                u.Mood = Mood.Waiting;
            }
            else BecomeHostile(u);
        }




        public bool Dazed(Unit u) { return u != null && u.ZapDazed && u.StunTurns > 0 && !u.Down; }


        private void WakeDazed(Unit u)
        {
            u.ZapDazed = false;
            if (u.Down || u.Mood != Mood.Unaware) return;
            u.Rushed = true;
            BecomeHostile(u);
        }

        internal void BecomeHostile(Unit u)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                BecomeHostileBase(u);
                return;
            }
            BecomeHostileBase(u);
            NRD.Awake.After(this, u);
        }

        private void BecomeHostileBase(Unit u)
#endif
        {
            if (u.Down || u.Surrendered || u.Panicked || u.Mood == Mood.Hostile || Dazed(u)) return;
            if (!u.Pest) Stats.Spotted++;
            NoteSawYou(u);
            u.Mood = Mood.Hostile;
            u.Facing = DirUtil.Toward(u.Pos, TargetFor(u).Pos, u.Facing);
            Emit(EventType.TurnedHostile, u.Id, TargetFor(u).Id, 0, u.Pos, TargetFor(u).Pos);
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
                BecomeHostile(u);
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





        private void Sound(Pos source, int radius, int kind, bool calm, Unit except)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                SoundBase(source, radius, kind, calm, except);
                return;
            }
            List<Unit> machineSoundState = default;
            NRD.MachineSound.Before(this, ref radius, kind, except, out machineSoundState);
            SoundBase(source, radius, kind, calm, except);
            NRD.MachineSound.After(this, source, radius, kind, except, _actingAllyId, machineSoundState);
        }

        private void SoundBase(Pos source, int radius, int kind, bool calm, Unit except)
#endif
        {



            if (!calm) return;
            radius = HoodRadius(source, radius);
            if (radius <= 0) return;
            Emit(EventType.Noise, RoomUnit, kind, radius, source, source);
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware || u == except || Dazed(u)) continue;
                if (!Hears(source, radius, u.Pos)) continue;
                Emit(EventType.HeardNoise, u.Id, 0, kind, source, u.Pos);
                Alert(u);
            }
        }








        private void Shout(Unit t, WeaponClass cls)
        {
            if (t.Surrendered || t.Panicked) return;
            bool heard = AnyoneCalmNear(t.Pos, t);
            if (_shoutHold == 0) { ShoutNow(t, cls, _silentGun, heard); return; }

            if (heard && AllyActing && !t.Hurt && t.StunTurns == 0 && Enemies.IsHuman(t)) BecomeHostile(t);
            var held = new HeldShout { Who = t, Cls = cls, Silent = _silentGun, Heard = heard };
            int i = _heldShouts.FindIndex(h => h.Who == t);
            if (i < 0) { _heldShouts.Add(held); return; }
            held.Heard = _heldShouts[i].Heard;
            _heldShouts[i] = held;
        }

        private struct HeldShout { public Unit Who; public WeaponClass Cls; public bool Silent; public bool Heard; }
        private int _shoutHold;
        private readonly List<HeldShout> _heldShouts = new List<HeldShout>();

        internal void HoldShouts() { _shoutHold++; }

        internal void ReleaseShouts()
        {
            if (--_shoutHold > 0) return;
            foreach (HeldShout h in _heldShouts) ShoutNow(h.Who, h.Cls, h.Silent, h.Heard);
            _heldShouts.Clear();
        }

        private void ShoutNow(Unit t, WeaponClass cls, bool silentGun, bool heard)
        {
            bool first = !t.Hurt;
            t.Hurt = true;
            if (!Enemies.IsHuman(t)) return;
            if (t.StunTurns > 0) return;

            if (t.Body != BodyState.Up && !(cls == WeaponClass.Gun && !silentGun)) return;
            if (!first) return;
            if (t.Body == BodyState.Up && PainStuck(t)) { t.ShoutOwed = true; return; }
            if (heard) CallOut(t);
        }


        private bool PainStuck(Unit u) { return u.FeelsPain && u.Pain >= Cfg.PainMax && !IsNumb(u); }


        private void CallOut(Unit t)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.MachineCallOut.Allow(this, t)) return;
#endif


            if (AllyActing) BecomeHostile(t);
            if (t.Silenced) return;
            Emit(EventType.Shouted, t.Id, 0, 0, t.Pos, t.Pos);
            Sound(t.Pos, Cfg.ShoutRadius, NoiseKind.Shout, true, t);
        }







        public bool AnyoneCalmNear(Pos source, Unit except = null)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                bool outcome = default;
                if (!NRD.SignalCheck.Allow(this, source, except, ref outcome)) return outcome;
            }
#endif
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






        internal void OnPlayerAttacked(Unit victim)
        {

            Unit by = ActingAlly;
            int unseenWitness = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (u == victim) { MarkAttack(u); if (u.Mood != Mood.Hostile) u.CalmAct = _actSeq; BecomeHostile(u); continue; }
                if (Dazed(u)) continue;

                bool watching = u.Mood == Mood.Hostile;
                bool seesYou = SeesAlly(u, by, watching);
                bool turned = false;
                if (!seesYou && !Sees(u, victim.Pos, watching)) continue;



                if (!seesYou && u.Mood == Mood.Unaware && AlertShown)
                {
                    if (!SeesAlly(u, by, true))
                    {
                        Emit(EventType.Witnessed, u.Id, victim.Id, 0, u.Pos, victim.Pos);
                        u.Facing = DirUtil.Toward(u.Pos, victim.Pos, u.Facing);
                        unseenWitness = u.Id;
                        continue;
                    }
                    turned = true;
                }
                if (u.Mood != Mood.Hostile) { Emit(EventType.Witnessed, u.Id, victim.Id, turned ? 2 : seesYou ? 1 : 0, u.Pos, victim.Pos); u.CalmAct = _actSeq; }
                BecomeHostile(u);
            }
            if (unseenWitness != 0 && !IsOver) RaiseAlert(RollAlert(Cfg.AlertMissLo, Cfg.AlertMissHi), true, AlertSource.Mate, unseenWitness);
        }

        private int _actSeq;


        private void MarkAttack(Unit u)
        {
            if (u.CalmHit != 0) return;
            u.CalmHit = u.Mood != Mood.Hostile || (u.CalmAct != 0 && u.CalmAct == _actSeq) ? 1 : 2;
        }







        private void SetBodyState(Unit t)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.StripDeath.Allow(this, t)) return;
#endif


            t.Bleeding = false;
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
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                RollGunLeftBase(t);
                return;
            }
            NRD.Machine machineRollState = default;
            bool runBase = NRD.MachineRoll.Allow(this, t, out machineRollState);
            if (runBase) RollGunLeftBase(t);
            NRD.MachineRoll.After(t, machineRollState);
        }

        private void RollGunLeftBase(Unit t)
#endif
        {
            if (t.Surrendered || t.Panicked || t.Gun == null || t.Gun.Weapon == null || t.Body != BodyState.Up) return;
            int dropPct = Cfg.GunDropChance * Math.Max(0, t.LootPct) / 100;
            t.LeavesGun = _rng.Percent(dropPct) || t.Grudge;
            if (t.Gun2 != null && t.Gun2.Weapon != null) t.LeavesGun2 = _rng.Percent(dropPct);
        }


        private void TickBleedOut()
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




        internal bool PainBreaks(Unit u) { return u.FeelsPain && !IsBoss(u) && !IsCaptain(u) && !EliteHoldsOn(u) && u.Pain >= Cfg.PainSevereFrom; }


        private static bool IsBoss(Unit u) { return u.Shields || u.LedgerBoss; }






        internal void Flee(Unit u)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.NoRetreat.Allow(this, u)) return;
#endif
            RollGunLeft(u);
            u.Intent = new Intent();
            u.Surrendered = Cfg.SurrenderRange > 0 && u.HurtByPlayer && !TargetFor(u).Down && Grid.RangeCells(u.Pos, TargetFor(u).Pos) <= Cfg.SurrenderRange;
            u.Waylays = false;
            if (u.Surrendered) { u.Down = true; u.Body = BodyState.Fled; u.Mood = Mood.Pacified; u.StunTurns = 0; u.Bleeding = false; }
            else
            {
                u.Panicked = true;
                u.DropAt = u.Pos;
                u.ShoutOwed = false;
                if (u.Cards != null) { u.Cards.WindUp = 0; u.Cards.WindUpCells = null; }
                if (u.Id == AlarmRunnerId) AlarmRunnerId = -1;
            }
            Emit(u.Surrendered ? EventType.Surrendered : EventType.Fled, u.Id, 0, 0, u.Pos, u.Pos);
            AnnounceClear();
        }







        public Unit BodyAt(Pos p)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return BodyAtBase(p);
            Unit outcome = BodyAtBase(p);
            NRD.PatientBody.After(this, p, ref outcome);
            return outcome;
        }

        private Unit BodyAtBase(Pos p)
#endif
        {
            Unit best = null;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.Down || u.Pest || u.Body == BodyState.Fled || u.Pos != p) continue;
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







        private bool DoGive(Unit actor, BattleAction a, bool dry, out string why)
        {
            Unit ct = Find(a.TargetId);
            if (ct != null && !ct.IsAlly && IsCartel(ct.Kind)) return DoGiveCartel(actor, a, ct, dry, out why);
            if (!NeedAp(Cfg.CostOther, out why)) return false;

            if (a.Item != ItemKind.Food && a.Item != ItemKind.Water && a.Item != ItemKind.ZeroChew) { why = "useless"; return false; }
            if (actor.Items[(int)a.Item] <= 0) { why = "noitem"; return false; }
            Unit t = Find(a.TargetId);
            if (t == null || t.IsAlly || t.Down || t.Pest) { why = "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, t.Pos)) { why = "reach"; return false; }
            if (!AcceptsGift(t)) { why = "useless"; return false; }
            if (dry) return true;

            actor.AP -= Cfg.CostOther;
            actor.Items[(int)a.Item]--;
            if (t.Mood == Mood.Unaware)
            {
                Stats.Noticed++;
                Stats.Spotted++;
                t.Facing = DirUtil.Toward(t.Pos, actor.Pos, t.Facing);
            }
            NoteSawYou(t);
            Emit(EventType.Gave, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);

            bool barter = Barter && t.Barters;
            if (barter) t.Barters = false;
            bool group = t.Attitude == Attitude.Parley && !barter;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down) continue;
                if (u == t || (group && u.Attitude == Attitude.Parley && (u.Mood == Mood.Waiting || u.Mood == Mood.Unaware)))
                {
                    u.Mood = Mood.Pacified;
                    u.Intent = new Intent();
                    Emit(EventType.Pacified, u.Id, 0, 0, u.Pos, u.Pos);
                }
            }
            if (barter)
            {
                Stats.Bartered++;
                Emit(EventType.Bartered, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);
            }
            CheckObjective();
            return true;
        }




        public bool Dark;

        public bool Barter;

        public int ReturnersLeft, ReturnersArrived;





        private void StartBarter()
        {
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Pest || u.Identity == Identity.Target) continue;
                u.Attitude = Attitude.Parley;
                if (u.Mood == Mood.Challenging) u.Mood = Mood.Waiting;
                u.Barters = true;
            }
        }







        private void RemoveForTonight(int count, int layoutUnits)
        {
            if (count <= 0) return;
            var cands = new List<Unit>();
            foreach (Unit u in Units) if (!u.IsAlly && u.Id <= layoutUnits) cands.Add(u);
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
                if (!u.IsAlly && u.Gun == null && IsCartel(u.Kind))
                {

                    Unit cg = Cartel.Soldier(u.Id, u.Pos, Cfg, true, _rng, GunSeedFor(u.Id), Firepower);
                    cg.Facing = u.Facing;
                    cg.Identity = u.Identity; cg.Attitude = u.Attitude; cg.Mood = u.Mood;
                    Units[i] = cg;
                    TonightGunsAdded++;
                    toGun--;
                    continue;
                }
                if (u.IsAlly || u.Gun != null || !Enemies.IsThief(u.Kind)) continue;
                Unit g = DenGunThief(u.Id, u.Pos, Enemies.Nestfire(Cfg));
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







        private void UpdateReturners()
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

                if (c == Entry || HasExit && c == Exit) continue;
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









        private bool DoPour(Unit actor, BattleAction a, bool dry, out string why)
        {
            if (!NeedAp(Cfg.CostOther, out why)) return false;
            if (actor.Items[(int)ItemKind.RubbingAlcohol] <= 0) { why = "noitem"; return false; }
            Unit t = Find(a.TargetId);
            if (t == null || t.IsAlly || t.Down || t.Pest) { why = "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, t.Pos) || !CanSee(actor.Pos, t.Pos)) { why = "reach"; return false; }
            if (!t.FeelsPain || IsNumb(t)) { why = "numb"; return false; }
            if (t.Hp >= t.MaxHp) { why = "whole"; return false; }
            if (dry) return true;

            actor.AP -= Cfg.CostOther;
            ItemKinds.Spend(actor.Items, ref actor.UsesLeft, ItemKind.RubbingAlcohol, Cfg);
            int add = IsHeavy(t) ? Cfg.AlcoholPourPain / 2 : Cfg.AlcoholPourPain;
            add = Math.Max(0, Math.Min(add, Cfg.PainMax - t.Pain));
            t.Pain += add;
            t.HurtByPlayer = true;
            Emit(EventType.Poured, actor.Id, t.Id, add, actor.Pos, t.Pos);
            OnPlayerAttacked(t);
            return true;
        }





        private void CutStart()
        {
            if (_wasDone || Corridor || Objective == RoomObjective.Trade || !Allies.Exists(a => a.Incision != null)) return;
            bool foes = Reinforcements > 0;
            for (int i = 0; i < Holes.Count; i++) foes |= Holes[i].Pending;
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

        private bool DoRescue(Unit actor, BattleAction a, bool dry, out string why)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return DoRescueBase(actor, a, dry, out why);
            bool outcome = default;
            why = default;
            bool runBase = NRD.SavePatient.Allow(this, actor, a, ref why, ref outcome);
            if (runBase) outcome = DoRescueBase(actor, a, dry, out why);
            NRD.SavePatient.After(this, a, dry, outcome);
            return outcome;
        }

        private bool DoRescueBase(Unit actor, BattleAction a, bool dry, out string why)
#endif
        {
            int rescueCost = FirstAidCost(actor, Cfg.CostOther);
            if (!NeedAp(rescueCost, out why)) return false;
            if (!ItemKinds.Rescues(a.Item)) { why = "useless"; return false; }
            if (actor.Items[(int)a.Item] <= 0) { why = "noitem"; return false; }
            Unit t = Find(a.TargetId);
            if (t == null || t.Body != BodyState.Bleeding) { why = "target"; return false; }
            if (actor.Pos != t.Pos && !Grid.Adjacent(actor.Pos, t.Pos)) { why = "reach"; return false; }
            if (dry) return true;

            if (rescueCost == 0 && Cfg.CostOther > 0) SpendFirstAid(actor);
            actor.AP -= rescueCost;
            ItemKinds.Spend(actor.Items, ref actor.UsesLeft, a.Item, Cfg);
            Stats.BandagesUsed++;
            t.Body = BodyState.Unconscious;
            t.Bleeding = false;
            t.Rescued = true;

            t.RescuedGood = a.Item != ItemKind.BasicBandage || actor.Items[(int)ItemKind.SurgeryKit] > 0;
            Emit(EventType.Rescued, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);
            return true;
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

                else if ((u.Body == BodyState.Fled || (u.Body == BodyState.Up && u.Panicked)) && Cfg.FledCountsHalfKnockout && u.Identity != Identity.Target) kind = IncidentKind.FledHurt;
                else continue;
                list.Add(new Incident
                {
                    Identity = u.Identity, FactionId = u.FactionId, Kind = kind, UnitKind = u.Kind,
                    GunId = u.Gun != null && u.Gun.Weapon != null ? u.Gun.Weapon.Id : null,
                    Unseen = unseen, Masked = Masked, Calm = u.CalmHit == 1, BountyPct = u.LootPct
                });
            }
            return list;
        }
    }
}
