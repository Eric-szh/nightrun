using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    internal abstract class LineDice
    {

        internal abstract int DodgeRoll();

        internal abstract bool ComradeDodges(int pct);

        internal abstract bool Pierces(int pct);
    }


    internal sealed partial class AttackResolver
    {
        private sealed class LiveDice : LineDice
        {
            private readonly Battle _b;
            internal LiveDice(Battle b) { _b = b; }
            private IAttackHost Host { get { return _b; } }
            internal override int DodgeRoll()
            {
                int roll = Host.Spread.Next(100);
#if !NR_RELEASE
                if (_b.DevForceFate == ShotOutcome.Dodge) roll = 0;
                else if (_b.DevForceFate == ShotOutcome.Hit) roll = 99;
#endif
                return roll;
            }
#if !NR_RELEASE
            internal override bool ComradeDodges(int pct) { return DevTape.Roll(_b, TapeKind.Comrade, pct, 100, Host.Spread.Percent(pct)); }
            internal override bool Pierces(int pct) { return DevTape.Roll(_b, TapeKind.Pierce, pct, 100, Host.Pierce.Percent(pct)); }
#else
            internal override bool ComradeDodges(int pct) { return Host.Spread.Percent(pct); }
            internal override bool Pierces(int pct) { return Host.Pierce.Percent(pct); }
#endif
        }


        private static LineDice Dice(Battle b) { return new LiveDice(b); }




        private void FlyBullets(Shot x)
        {
            ReadyBullets(x);
            for (int i = 0; i < x.Shots; i++) OneBullet(x, x.T);
            if (x.JamAt > 0 && JamVoid(x)) x.JamAt = -1;
        }


        private static void ReadyBullets(Shot x)
        {
            x.Foes = GunParts.Foes(x.B, x.W, x.By);
            x.Vol = Volley(x, VolleyKind.Gun, x.T != null ? x.T.Id : -1);
        }


        private static bool JamVoid(Shot x)
        {
            if (x.Rule.Shape != AttackShape.Bullets) return false;
            if (x.Rule.PartsBurst != PartsBurst.Planned) return x.Kept > 0;
            Unit held = x.Plan != null ? Swapped(x, x.Plan[Math.Min(x.JamAt, x.Plan.Length - 1)]) : x.Last;
            return held != null && GunParts.Holds(x.W, held, x.Planned);
        }






        private void OneBullet(Shot x, Unit want)
        {
            Battle b = x.B;
            Unit by = x.By, t = x.T;
            WeaponSpec w = x.W;
            int hand = x.Pull.Hand, i = x.Index++;
            Pos origin = x.Pull.Origin;
            bool yours = by.IsAlly;
            int burst = x.Rule.PartsBurst == PartsBurst.Planned ? x.Planned : x.Shots;

            Unit ti = Retarget(x, want, burst);
            if (!yours) x.Now = ti;
            bool switched = i > 0 && ti != x.Last;
            x.Last = ti;
            if (GunParts.Holds(w, ti, burst)) { x.Kept++; return; }
            x.Out(1);
            if (i == x.Dud)
            {
                x.Duds++;
                if (yours) YouMisfire(b, by, t, x.Pull.Aim);
                else b.Emit(EventType.EnemyMisfire, by.Id, ti.Id, 0, by.Pos, ti.Pos);
                return;
            }
            x.AimedAt.Add(ti);

            if (ti != t) Anger(x, x.Rule, ti);
            if (yours) b.StatsOf(by).BulletsFired++;

            ShotLine line = BulletLine(x, ti, i, switched);
            ShotReport rep = ShotReport.Add(x.Vol, line, i);
            int ev0 = b.Events.Count;
            if (rep != null && !yours) { rep.HasCalc = true; rep.Calc = b.EnemyHitRows(by, w, ti, i, x.Planned, x.Spec.Sure); }
            else if (rep != null)
            {
                rep.HasCalc = true;
                rep.Switch = b.SwitchCut(w, switched);
                b.YourHitRows(x.H, ref rep.Calc, hand, ti, w, line.Layers, i, rep.Switch + x.HitCut, x.Planned);
                ActRow(x, ref rep.Calc);
                Battle.ModeHitRow(ref rep.Calc, b.ModeDef(x.Pull.Mode), x.HitAdd);
                rep.Calc.Distance = b.Grid.RangeCells(by.Pos, ti.Pos);
            }
            BulletEnd be; int roll;
            if (!Reaches(x, line, i, rep, ev0, out be, out roll)) return;
            Arrives(b, x, line, ti, i, be, roll, rep, ev0);
        }


        private void Arrives(Battle b, Shot x, ShotLine line, Unit ti, int i, BulletEnd be, int roll, ShotReport rep, int ev0)
        {
            Unit by = x.By;
            Pos origin = x.Pull.Origin;
            int dist = b.Grid.RangeCells(by.Pos, ti.Pos);
            bool aimed = x.Aimed && i == x.First;
            Unit shield = TakerOf(x, ti);
            Unit hit = shield ?? ti;
            AttackRule r = shield != null ? AttackRules.TakenRow(x.Rule) : x.Rule;
            Count(b, r, by, hit);
            b.Emit(by.IsAlly ? EventType.ShotHit : EventType.EnemyShotHit, by.Id, hit.Id, i, origin, hit.Pos);
            b.StampRoll(roll, line.P);
            if (shield != null) { be.EndX = shield.Pos.X; be.EndY = shield.Pos.Y; be.Cell = shield.Pos; be.High = ShotHeight.On(b, by, x.W, shield, shield.Pos, true, i); }
            b.StampShot(be);
            if (shield != null) NoteTaken(x, ti, shield, i, origin, rep);
            NoteGraze(x, origin, hit.Pos.X, hit.Pos.Y, u => u == hit);
            Carry carry = Carried(x, ti, aimed);
            Lands(x, r, hit, i, x.Crit(r, hit), aimed, shield == null && i == x.First ? x.SneakMul : 1, dist, rep, ev0, shield != null ? BodyPart.None : be.On);
            if (shield != null) Anger(x, r, shield);
            else PierceDone(b, x, line, be, i, carry);
        }


        private static Unit TakerOf(Shot x, Unit u, bool passed = false) { return x.Rule.Shield == ShieldUse.Ignores ? null : x.B.ShieldFor(x.By, u, null, passed); }


        private static void NoteTaken(Shot x, Unit u, Unit taker, int n, Pos from, ShotReport rep)
        {
            x.B.Emit(EventType.Shielded, u.Id, taker.Id, n, from, taker.Pos);
            if (rep != null) rep.ShieldId = taker.Id;
        }


        private static ShotLine BulletLine(Shot x, Unit t, int i, bool switched)
        {
            Battle b = x.B;
            Pos origin = x.Pull.Origin;
            if (!x.By.IsAlly) return b.EnemyLine(x.By, x.W, x.By.Pos, origin, t, t.Pos, i, x.Planned, x.Spec.Sure);
            return b.YourLine(x.H, x.Held, x.Pull.Hand, t, i, b.SwitchCut(x.W, switched) + x.HitCut, origin, x.Planned, x.Lead);
        }


        private static List<Pos> BlastFan(Shot x, Unit t, out ShotLine line)
        {
            Battle b = x.B;
            Unit by = x.By;
            Pos origin = x.Pull.Origin, aim = x.Pull.Aim;
            if (!by.IsAlly)
            {
                line = b.PelletLine(by, by.Pos, origin, x.W, null, aim);
                return b.ShotgunFan(by, by.Pos, aim);
            }
            line = b.PelletLine(by, by.Pos, origin, x.W, t, aim);
            return b.ShotgunCells(by.Pos, origin, aim, x.W);
        }


        private static HitOdds SlugOdds(Battle b, Unit by, Unit t) { return t.IsAlly ? b.EnemyShotOdds(by, t, by.Pos, t.Pos, 0) : b.AllyShotOdds(by, t, 0); }


        private static AttackRule StrayRule(Unit by) { return by.IsAlly ? AttackRules.StrayHit : AttackRules.FoeStrayHit; }

        private static AttackRule ThroughRule(Unit by) { return by.IsAlly ? AttackRules.PierceHit : AttackRules.FoePierceHit; }


        private bool Reaches(Shot x, ShotLine line, int i, ShotReport rep, int ev0, out BulletEnd be, out int roll)
        {
            Battle b = x.B;
            bool landed = FireBullet(b, x, line, i, out be, out roll);
            if (rep == null) return landed;
            rep.Roll = roll; rep.DodgeRoll = be.DodgeRoll; rep.Outcome = be.Kind;
            rep.BlockerId = be.BlockedBy != null ? be.BlockedBy.Id : -1;
            if (landed) return true;
            rep.Attach(b.Events, ev0);
            if (be.Victim != null)
            {
                rep.VictimId = be.Victim.Id; rep.HpMax = be.Victim.MaxHp; rep.HpAfter = be.Victim.Hp; rep.Down = be.Victim.Down;
            }
            return false;
        }


        private static bool Skips(Shot x, Unit u) { return u.Down || x.Rule.WhenDown == WhenDown.SkipsHimOrOver && x.B.IsOver; }


        private void FlySpray(Shot x)
        {
            Battle b = x.B;
            Unit by = x.By;
            WeaponSpec w = x.W;
            Pos origin = x.Pull.Origin;
            List<Unit> who = x.Pull.Targets;
            var vols = new Dictionary<int, ShotVolley>();
            foreach (Unit t in who) vols[t.Id] = Volley(x, VolleyKind.Spray, t.Id);
            bool open = false;
            for (int i = 0; i < x.Shots; i++)
            {
                x.Out(1);
                if (i == x.Dud)
                {
                    x.Duds++;
                    b.Emit(EventType.EnemyMisfire, by.Id, x.T.Id, 0, by.Pos, x.T.Pos);
                    continue;
                }
                if (who.TrueForAll(t => Skips(x, t)))
                {
                    b.Emit(EventType.BandShot, by.Id, 0, i, origin, x.Pull.Aim);
                    open = true;
                }
                foreach (Unit t in who)
                {
                    if (Skips(x, t)) continue;
                    ShotLine line = b.EnemyLine(by, w, by.Pos, origin, t, t.Pos, i, x.Planned);
                    if (who.Count > 1) line.OnlyTarget = false;
                    ShotReport rep = ShotReport.Add(vols[t.Id], line, i);
                    int ev0 = b.Events.Count;
                    if (rep != null) { rep.HasCalc = true; rep.Calc = b.EnemyHitRows(by, w, t, i, x.Planned); }
                    BulletEnd be; int roll;
                    if (!Reaches(x, line, i, rep, ev0, out be, out roll)) continue;
                    Arrives(b, x, line, t, i, be, roll, rep, ev0);
                }
            }
            if (open) b.Emit(EventType.BandDone, by.Id, 0, 0, by.Pos, x.Pull.Aim);
        }


        private static void StampDodge(Battle b, Unit by, WeaponSpec w, Unit on, Pos origin, double endX, double endY, Pos cell, int n)
        {
            double dx = endX - origin.X, dy = endY - origin.Y;
            b.StampShot(new BulletEnd { Kind = ShotOutcome.Dodge, EndX = endX, EndY = endY, Cell = cell, High = ShotHeight.Past(b, by, w, on, origin, on.Pos, Math.Sqrt(dx * dx + dy * dy), n) });
        }


        private void FlySlug(Shot x)
        {
            Battle b = x.B;
            Unit by = x.By;
            Pos origin = x.Pull.Origin, end = x.Pull.Aim;
            List<Unit> who = x.Pull.Targets;
            x.Out(x.Shots);
            b.Emit(EventType.ShotgunBlast, by.Id, b.ShotgunBand(by, by.Pos, end), who.Count, origin, end);
            for (int i = 0; i < who.Count; i++)
            {
                Unit t = who[i];
                if (Skips(x, t)) continue;
#if !NR_RELEASE
                DevTape.Now(x.Rule, i);
#endif
                HitOdds odds = SlugOdds(b, by, t);
                ShotReport rep = ShotReport.Add(Volley(x, VolleyKind.Slug, t.Id), t.Id, odds, 0);
                if (rep != null) { rep.HasCalc = true; rep.Calc = b.EnemyHitRows(by, x.W, t, 0, 0); }
                int ev0 = b.Events.Count, roll, dodgeRoll;
                bool hit = RollBoth(b, x.Rule, by, t, odds, out roll, out dodgeRoll);
                if (rep != null) rep.Rolled(roll, dodgeRoll, hit);
                Unit shield = hit ? TakerOf(x, t) : null, on = shield ?? t;
                b.Emit(hit ? EventType.EnemyShotHit : EventType.EnemyShotMiss, by.Id, on.Id, i, origin, on.Pos);
                b.StampRoll(roll, odds.A);
                if (!hit && dodgeRoll >= 0) StampDodge(b, by, x.W, t, origin, end.X, end.Y, end, i);
                if (shield != null) NoteTaken(x, t, shield, i, origin, rep);
                if (rep != null) rep.Attach(b.Events, ev0);
                if (!hit) continue;
                AttackRule r = shield != null ? AttackRules.TakenRow(x.Rule) : x.Rule;
                Count(b, r, by, on);
                Lands(x, r, on, i, x.Crit(r, on), false, 1, b.ShotgunBand(by, by.Pos, t.Pos), rep, ev0, BodyPart.None);
            }
        }







        private void FlyRunaway(Shot x)
        {
            Battle b = x.B;
            Rng spread = ((IAttackHost)b).Spread;
            Unit by = x.By, t = x.T;
            WeaponSpec w = x.W;
            int hand = x.Pull.Hand, shots = x.Shots;
            Pos origin = x.Pull.Origin;
            b.Emit(EventType.Runaway, by.Id, t.Id, shots, by.Pos, t.Pos);
            int half = b.RunawayHalfAngle(w);
            double baseAngle = Math.Atan2(t.Pos.Y - origin.Y, t.Pos.X - origin.X);
            double reach = Battle.Dist(origin, t.Pos) + Math.Max(0, b.Cfg.StrayCells);
            ShotVolley vol = Volley(x, VolleyKind.Runaway, t.Id);
            for (int i = 0; i < shots; i++)
            {
                x.Out(1);
                b.StatsOf(by).BulletsFired++;
#if !NR_RELEASE
                DevTape.Now(x.Rule, i);
#endif
                int deg = spread.Next(2 * half + 1) - half;
                double dir = baseAngle + deg * Math.PI / 180.0, flown;
                bool wall;
                List<Pos> path = b.Grid.BulletRay(origin, dir, reach, b.ClosedDoorAt, out wall, out flown);
                Pos end = path.Count > 0 ? path[path.Count - 1] : origin;
                Unit victim = null;
                Pos at = end;
                for (int k = 0; k < path.Count; k++)
                {
                    if (wall && k == path.Count - 1) break;
                    Unit u = b.UnitAt(path[k]);
                    if (u == null || u.IsAlly || (w.PartFx.OnlyTarget && shots <= 1 && u != t)) continue;
                    victim = u; at = path[k];
                    break;
                }
                if (_gun != null) _gun.Along(path, wall && victim == null ? path.Count - 1 : path.IndexOf(at) + 1);
                int ev0 = b.Events.Count;
                if (victim == null)
                {
                    b.Emit(EventType.ShotMiss, by.Id, t.Id, i, origin, end);
                    ShotReport none = ShotReport.Add(vol, t.Id, default(HitOdds), i);
                    if (none != null) { none.NoOne = true; none.Attach(b.Events, ev0); }
                    continue;
                }
                ShotLine line = b.YourLine(x.H, x.Held, hand, victim, i, x.HitCut, b.ShotOrigin(by, by.Pos, victim.Pos), shots, false);
                HitOdds odds = line.Odds;
                ShotReport rep = ShotReport.Add(vol, victim.Id, odds, i);
                int dist = b.Grid.RangeCells(by.Pos, victim.Pos);
                if (rep != null)
                {
                    rep.HasCalc = true;
                    b.YourHitRows(x.H, ref rep.Calc, hand, victim, w, 0, i, x.HitCut, shots);
                    ActRow(x, ref rep.Calc);
                    Battle.ModeHitRow(ref rep.Calc, b.ModeDef(x.Pull.Mode), x.HitAdd);
                    rep.Calc.Distance = dist;
                }
                int roll, dodgeRoll;
                bool hit = RollBoth(b, x.Rule, by, victim, odds, out roll, out dodgeRoll);
                if (rep != null) rep.Rolled(roll, dodgeRoll, hit);
                if (hit) Count(b, x.Rule, x.By, victim);
                b.Emit(hit ? EventType.ShotHit : EventType.ShotMiss, by.Id, victim.Id, i, origin, hit ? at : end);
                b.StampRoll(roll, odds.A);
                if (!hit)
                {

                    if (dodgeRoll >= 0) StampDodge(b, by, x.W, victim, origin, origin.X + Math.Cos(dir) * flown, origin.Y + Math.Sin(dir) * flown, end, i);
                    if (rep != null) rep.Attach(b.Events, ev0);
                    continue;
                }
                Lands(x, x.Rule, victim, i, x.Crit(x.Rule, victim), false, 1, dist, rep, ev0, Spot(b, line).On);
                if (victim != t) Anger(x, x.Rule, victim);
            }
        }


        private static void StampPast(Battle b, Unit by, WeaponSpec w, Unit on, Pos from, Pos at, int n)
        {
            double dir = Math.Atan2(at.Y - from.Y, at.X - from.X), flown;
            bool wall;
            List<Pos> path = b.Grid.BulletRay(from, dir, Battle.Dist(from, at) + Math.Max(0, b.Cfg.StrayCells), b.ClosedDoorAt, out wall, out flown);
            StampDodge(b, by, w, on, from, from.X + Math.Cos(dir) * flown, from.Y + Math.Sin(dir) * flown, path.Count > 0 ? path[path.Count - 1] : at, n);
        }


        private void FlyLine(Shot x)
        {
            Battle b = x.B;
            Unit by = x.By;
            BandPlan p = x.Pull.Line;
            bool yours = by.IsAlly;
            int fired = 0;
            for (int i = 0; i < p.Fed.Count && fired < x.Shots; i++)
            {
                Pos cell = p.Fed[i], from = yours ? p.From[i] : b.ShotOrigin(by, by.Pos, cell);
                for (int k = 0; k < p.Shots[i] && fired < x.Shots; k++, fired++)
                {
                    x.Out(1);
                    if (fired == x.Dud)
                    {
                        x.Duds++;
                        if (yours) YouMisfire(b, by, null, cell);
                        else b.Emit(EventType.EnemyMisfire, by.Id, x.T.Id, 0, by.Pos, cell);
                        continue;
                    }
                    if (yours) b.StatsOf(by).BulletsFired++;
                    if (_gun != null) _gun.Through(b, from, cell);

                    if (yours || !p.Victims.Exists(o => o.Cell == cell && !Skips(x, b.Find(o.UnitId)))) b.Emit(EventType.BandShot, by.Id, 0, fired, from, cell);
                    foreach (BandVictim v in p.Victims)
                    {
                        if (v.Cell != cell) continue;
                        Unit u = b.Find(v.UnitId);
                        if (u.Down) continue;
                        int n; x.SupHits.TryGetValue(u.Id, out n); x.SupHits[u.Id] = n + 1;
                        if (Skips(x, u)) continue;
                        ShotVolley vol;
                        x.LineVolleys.TryGetValue(u.Id, out vol);
                        ShotReport rep = ShotReport.Add(vol, u.Id, v.Odds, vol != null ? vol.Shots.Count : 0);
                        if (rep != null) { rep.HasCalc = true; rep.Calc = x.LineRows[u.Id]; }
                        int ev0 = b.Events.Count, roll, dodgeRoll;
#if !NR_RELEASE
                        DevTape.Now(x.Rule, fired);
#endif
                        bool hit = RollBoth(b, x.Rule, by, u, v.Odds, out roll, out dodgeRoll);
                        if (rep != null) rep.Rolled(roll, dodgeRoll, hit);
                        Unit shield = hit ? TakerOf(x, u) : null, on = shield ?? u;
                        Pos end = shield != null ? shield.Pos : v.Cell;
                        Heading spot = hit && shield == null ? Spot(b, v.Line) : default(Heading);
                        b.Emit(hit ? yours ? EventType.ShotHit : EventType.EnemyShotHit : yours ? EventType.ShotMiss : EventType.EnemyShotMiss, by.Id, on.Id, fired, from, end);
                        b.StampRoll(roll, v.Odds.A);

                        if (!yours && !hit && dodgeRoll >= 0) StampPast(b, by, x.W, on, from, end, fired);
                        else b.StampShot(new BulletEnd { Kind = hit ? ShotOutcome.Hit : dodgeRoll >= 0 ? ShotOutcome.Dodge : ShotOutcome.Pass, EndX = end.X, EndY = end.Y, Cell = end, High = spot.On != BodyPart.None ? spot.High : ShotHeight.On(b, by, x.W, on, end, hit || dodgeRoll >= 0, fired) });
                        if (shield != null) NoteTaken(x, u, shield, fired, from, rep);
                        if (rep != null) rep.Attach(b.Events, ev0);
                        if (!hit) continue;
                        AttackRule r = shield != null ? AttackRules.TakenRow(x.Rule) : x.Rule;
                        Count(b, r, by, on);
                        Lands(x, r, on, fired, x.Crit(r, on), false, 1, b.Grid.RangeCells(by.Pos, v.Cell), rep, ev0, spot.On);
                        if (!on.IsAlly) Anger(x, r, on);
                    }
                }
            }
            foreach (BandVictim v in p.Victims) x.AimedAt.Add(b.Find(v.UnitId));
        }


        private static void LineReports(Shot x)
        {
            Battle b = x.B;
            if (!b.RecordEvents) return;
            foreach (BandVictim v in x.Pull.Line.Victims)
            {
                var row = new ShotPreview();
                if (!x.By.IsAlly) row = b.EnemyHitRows(x.By, x.W, b.Find(v.UnitId), 0, 0);
                else { b.YourHitRows(x.H, ref row, x.Pull.Hand, b.Find(v.UnitId), x.W, 0, 0, x.HitCut, 0); ActRow(x, ref row); }
                row.Distance = b.Grid.RangeCells(x.By.Pos, v.Cell);
                x.LineRows[v.UnitId] = row;
                x.LineVolleys[v.UnitId] = Volley(x, VolleyKind.Gun, v.UnitId);
            }
        }


        private static void ActRow(Shot x, ref ShotPreview v)
        {
            int n = x.Spec.Hit;
            if (x.Rule.Turn == TurnUse.Reaction) v.WatchPenalty = -n;
            else if (x.Spec.Second != null) v.VolleyPenalty = -n;
        }

        private static ShotVolley Volley(Shot x, VolleyKind kind, int targetId)
        {
            Battle b = x.B;
            if (!b.RecordEvents) return null;
            return new ShotVolley { Kind = kind, Round = b.Round, ShooterId = x.By.Id, TargetId = targetId, Gun = x.W, Mode = x.By.IsAlly ? x.Pull.Mode : FoeMode(x), Rounds = x.Rounds };
        }

        private static FireMode FoeMode(Shot x)
        {
            switch (x.Rule.Shape)
            {
                case AttackShape.Line: return FireMode.Band;
                case AttackShape.Spray: return FireMode.Burst;
                case AttackShape.Bullets: return x.Shots > 1 ? FireMode.Burst : FireMode.Single;
                default: return FireMode.Single;
            }
        }




        private sealed class Blast
        {
            internal ShotLine Line;

            internal readonly List<BulletEnd> Ends = new List<BulletEnd>();
            internal readonly List<Flight> Flights = new List<Flight>();

            internal readonly Dictionary<int, int> Counts = new Dictionary<int, int>();

            internal List<Unit> Who;

            internal readonly HashSet<int> Past = new HashSet<int>(), Taken = new HashSet<int>();

            internal int Split;

            internal int HeadAt = -1;
        }





        internal static int BlastsOf(AttackRule r, int shots) { return r.Shape == AttackShape.Barrels || r.Ammo == AmmoUse.PerBlast ? shots : 1; }

        private int FireBlasts(Shot x)
        {
            Battle b = x.B;
            int blasts = BlastsOf(x.Rule, x.Shots);
            bool clear = HoldsClear(x.Rule, blasts), shout = HoldsShout(x.Rule, blasts);
            int fired = 0;
            if (clear) b._burstDepth++;
            if (shout) b.HoldShouts();
            try
            {
                for (int i = 0; i < blasts; i++)
                {
                    if (i > 0 && x.Rule.WhenDown == WhenDown.StopsFiring && (x.T.Down || b.IsOver)) break;
                    if (x.Rule.Ammo == AmmoUse.PerBlast)
                    {
                        if (x.Held.Loaded <= 0) break;
                        x.Held.Loaded--;
                    }
                    else x.Out(blasts == x.Shots ? 1 : x.Shots);
                    fired++;
#if !NR_RELEASE
                    DevTape.Now(x.Rule, i);
#endif
                    FlyPellets(x, x.T != null && x.T.Down && x.Rule.WhenDown == WhenDown.LetsGo ? null : x.T, x.Aimed && i == 0, i == 0 ? x.SneakMul : 1, x.Rule.Shape == AttackShape.Barrels ? i : 0);
                }
            }
            finally
            {
                if (clear) b._burstDepth--;
                if (shout) b.ReleaseShouts();
            }
            if (clear) b.AnnounceClear();
            return fired;
        }





        private void FlyPellets(Shot x, Unit t, bool aimed, int sneakMul, int barrel)
        {
            Battle b = x.B;
            Unit by = x.By;
            WeaponSpec w = x.W;
            Pos origin = x.Pull.Origin, aim = x.Pull.Aim;
            AttackRule r = x.Rule;
            bool yours = by.IsAlly;
            int byId = by.Id;
            int band = b.ShotgunBand(by, by.Pos, aim);
            ShotLine line;
            List<Pos> fan = BlastFan(x, t, out line);
            var c = new Blast { Line = line };
            FirePellets(b, c, b.PelletCount(by, w));
            c.Who = b.BlastPeople(c.Line, fan, id => c.Counts.ContainsKey(id));
            b.SortByMuzzle(c.Line, c.Who, 0);

            b.Emit(EventType.ShotgunBlast, byId, band, c.Who.Count, origin, aim);
            if (b.RecordEvents)
            {
                c.HeadAt = b.Events.Count - 1;
                BattleEvent head = b.Events[c.HeadAt];
                head.Barrel = barrel;
                b.Events[c.HeadAt] = head;
            }
            EmitPellets(b, c);
            ShotVolley vol = Volley(x, VolleyKind.Pellets, t != null ? t.Id : -1);
            int n = 0;
            bool zeroUsed = false;
            for (int i = 0; i < c.Who.Count; i++)
            {
                Unit u = c.Who[i];
                if (u.Down)
                {
                    c.Who.RemoveAt(i--);
                    PassOnDown(b, c, u, x.Rounds == AmmoKind.NonLethal ? int.MaxValue : 0, i);
                    continue;
                }
                bool first = !zeroUsed && u.Pos == aim;
                if (first) zeroUsed = true;
                int idx = first ? 0 : ++n;
                if (yours) b.StatsOf(by).BulletsFired++;
                int k;
                c.Counts.TryGetValue(u.Id, out k);

                Unit shield = k > 0 ? TakerOf(x, u) : null, behind = shield;
                List<int> past = c.Past.Count > 0 ? PelletsOn(c, u, true) : null;
                if (past != null && past.Count > 0) behind = TakerOf(x, u, true);
                if (behind == shield) { BlastLands(x, c, vol, t, u, shield, k, idx, aimed, sneakMul, i); continue; }
                if (past.Count < k)
                {
                    if (shield != null) c.Taken.UnionWith(PelletsOn(c, u, false));
                    c.Split++;
                    ShowPeople(b, c);
                    BlastLands(x, c, vol, t, u, shield, k - past.Count, idx, aimed, sneakMul, i);
                    if (u.Down) continue;
                    idx = ++n;
                }
                if (behind != null) c.Taken.UnionWith(past);
                BlastLands(x, c, vol, t, u, behind, past.Count, idx, aimed, sneakMul, i);
            }
            foreach (BulletEnd e in c.Ends) Stopped(b, x, c.Line, e, Weapons.PelletDamageOf(b.Cfg, w));
            if (vol != null) vol.Pellets = PelletShot.Of(b, c.Line, c.Ends, c.Who);
        }


        private static List<int> PelletsOn(Blast c, Unit u, bool past)
        {
            var l = new List<int>();
            for (int p = 0; p < c.Ends.Count; p++) if (c.Ends[p].Victim == u && c.Past.Contains(p) == past) l.Add(p);
            return l;
        }


        private void BlastLands(Shot x, Blast c, ShotVolley vol, Unit t, Unit u, Unit shield, int k, int idx, bool aimed, int sneakMul, int i)
        {
            Battle b = x.B;
            Unit by = x.By;
            WeaponSpec w = x.W;
            Pos origin = x.Pull.Origin;
            AttackRule r = x.Rule;
            bool yours = by.IsAlly;
            int byId = by.Id;
            ShotReport rep = ShotReport.AddPerson(vol, u.Id, k);
            int ev0 = b.Events.Count;
            if (k <= 0)
            {
                b.Emit(yours ? EventType.ShotMiss : EventType.EnemyShotMiss, byId, u.Id, idx, origin, u.Pos);
                if (rep != null) rep.Attach(b.Events, ev0);
                return;
            }
            Unit hit = shield ?? u;
            Count(b, r, by, hit);
            b.Emit(yours ? EventType.ShotHit : EventType.EnemyShotHit, byId, hit.Id, idx, origin, hit.Pos);
            if (shield != null) NoteTaken(x, u, shield, idx, origin, rep);
            int mul = shield == null && u == t ? sneakMul : 1;
            int cp = x.Crit(r, hit);
            int crit = RollCrit(b, cp, by, hit, idx, false);

            DefenseSheet sheet = DefenseSheets.Of(b, x.Credit, u);
            int need = shield == null && x.Rounds != AmmoKind.NonLethal && b.CanGoDown(u)
                ? Battle.PelletsToDown(u.Hp, k, j => Plan(b, u, PelletBlow(x, u, j, aimed, mul, crit), sheet, false).ToHp) : 0;
            if (rep != null)
            {
                rep.Attach(b.Events, ev0);
                if (yours) b.NotePelletDamage(by, rep, w, aimed, hit, x.Rounds, k, mul, crit, cp);
                else b.NoteEnemyPelletDamage(rep, by, w, hit, k, crit, cp);
            }
            int ev = b.Events.Count;
            x.NoteLanded(hit);
            Impact(b, x.Credit, hit, PelletBlow(x, hit, k, aimed, mul, crit));
            if (rep != null) rep.After(hit, b.Events, ev);
            if (shield != null || u != t) Anger(x, r, hit);
            if (need > 0 && u.Down) PassOnDown(b, c, u, need, i);
        }

        private static Blow PelletBlow(Shot x, Unit u, int k, bool aimed, int mul, int crit)
        {
            Battle b = x.B;
            if (!x.By.IsAlly) return FoePelletBlow(b, x.By, x.W, u, k, crit);
            ArmorCutResult cut = AttackMath.Cut(b, x.Rule.Guard, u, DamageLine.Pellets(b, x.By, x.W, aimed, u, x.Rounds, k, mul, crit), x.Strike, null, k);
            return new Blow(cut, WeaponClass.Gun, x.Rounds == AmmoKind.NonLethal, false, 1, false, Battle.PelletStrike(x.Strike, k), x.W.Suppressed > 0, x.W, new HitSource(x.By, HitFrom.Gun, false, k), crit);
        }


        internal static Blow FoePelletBlow(Battle b, Unit by, WeaponSpec w, Unit u, int k, int crit)
        {
            ArmorStrike s = b.EnemyStrike(by, w);
            ArmorCutResult cut = AttackMath.Cut(b, AttackRules.FoePellets.Guard, u, DamageLine.FoePellets(b, by, w, u, k, crit), s, by.Pos, k);
            return new Blow(cut, WeaponClass.Gun, false, false, 1, false, Battle.PelletStrike(s, k), false, w, new HitSource(by, HitFrom.Gun, false, k), crit);
        }


        private static int CritOf(Shot x, Unit u) { return !x.By.IsAlly && x.B.Dummies ? 0 : x.B.CritChance(x.By, Ways.Gun, x.W, u); }


        private static void FirePellets(Battle b, Blast c, int n)
        {
            var ring = new RingDrop(b, c.Line, true);
            for (int i = 0; i < n; i++)
            {
                double q, part;
                RollSpot(b, out q, out part);
                Heading aimed = ring.Of(ShotOutcome.None, q, part);
                Flight f = b.MakeFlight(c.Line, b.LineCandidates(c.Line, Math.Abs(aimed.Phi)), aimed, ShotOutcome.None, true);
                BulletEnd res = default(BulletEnd);
                b.WalkLine(f, 0, 1.0, Dice(b), (w, e) => res = e);
                if (b.RecordEvents) res.High = ShotHeight.At(b, f, res);
                c.Ends.Add(res);
                c.Flights.Add(f);
                if (res.Victim != null) { int k; c.Counts.TryGetValue(res.Victim.Id, out k); c.Counts[res.Victim.Id] = k + 1; }
            }
        }


        private static void EmitPellets(Battle b, Blast c)
        {
            ShotLine L = c.Line;
            int sid = L.Shooter == null ? 0 : L.Shooter.Id;
            for (int i = 0; i < c.Ends.Count; i++)
            {
                BulletEnd e = c.Ends[i];
                b.Emit(EventType.ShotgunPellet, sid, e.Victim != null ? e.Victim.Id : -1, i, L.From, e.Cell);
                if (!b.RecordEvents || b.Events.Count == 0) continue;
                BattleEvent ev = b.Events[b.Events.Count - 1];
                ev.StartX = (int)Math.Round(L.OX * 1000.0);
                ev.StartY = (int)Math.Round(L.OY * 1000.0);
                ev.HasStart = true;
                b.Events[b.Events.Count - 1] = PelletEnds(ev, e);
            }
        }

        private static BattleEvent PelletEnds(BattleEvent ev, BulletEnd e)
        {
            ev.Outcome = (int)(e.Victim != null ? ShotOutcome.Hit : e.Stuck ? ShotOutcome.Cover : ShotOutcome.Pass);
            Battle.PutEnd(ref ev, e);
            return ev;
        }


        private static void StampPellet(Battle b, int at, BulletEnd e)
        {
            if (!b.RecordEvents || at < 0 || at >= b.Events.Count || b.Events[at].Type != EventType.ShotgunPellet) return;
            BattleEvent ev = b.Events[at];
            ev.TargetId = e.Victim != null ? e.Victim.Id : -1;
            ev.To = e.Cell;
            b.Events[at] = PelletEnds(ev, e);
        }




        private static void PassOnDown(Battle b, Blast c, Unit u, int need, int i)
        {
            List<Unit> got = PassPellets(b, c, u, need);
            for (int p = 0; p < c.Ends.Count; p++) StampPellet(b, c.HeadAt + 1 + p, c.Ends[p]);
            foreach (Unit v in got)
            {
                if (!c.Who.Contains(v)) c.Who.Add(v);
                b.Emit(EventType.Pierced, u.Id, v.Id, 2, u.Pos, v.Pos);
            }
            b.SortByMuzzle(c.Line, c.Who, i + 1);
            ShowPeople(b, c);
        }


        private static void ShowPeople(Battle b, Blast c)
        {
            if (!b.RecordEvents || c.HeadAt < 0 || c.HeadAt >= b.Events.Count) return;
            BattleEvent head = b.Events[c.HeadAt];
            head.Amount = c.Who.Count + c.Split;
            b.Events[c.HeadAt] = head;
        }




        private static List<Unit> PassPellets(Battle b, Blast c, Unit dead, int need)
        {
            var got = new List<Unit>();
            int kept = 0;
            for (int i = 0; i < c.Ends.Count; i++)
            {
                if (c.Ends[i].Victim != dead || c.Taken.Contains(i) || kept++ < need) continue;
                Flight f = c.Flights[i];
                Unit from = dead;
                BulletEnd res = default(BulletEnd);
                do
                {
                    Unit after = from;
                    b.WalkLine(f, f.Ts.FindIndex(x => x.U == after && !x.IsTarget) + 1, 1.0, Dice(b), (w, e) => res = e);
                    from = res.Victim;
                }
                while (from != null && from.Down);
                if (b.RecordEvents) res.High = ShotHeight.At(b, f, res);
                c.Ends[i] = res;
                c.Counts[dead.Id]--;
                if (res.Victim == null) continue;
                c.Past.Add(i);
                int k;
                c.Counts.TryGetValue(res.Victim.Id, out k);
                c.Counts[res.Victim.Id] = k + 1;
                if (!got.Contains(res.Victim)) got.Add(res.Victim);
            }
            return got;
        }




        private static Pos RollLanding(Battle b, Unit shooter, WeaponSpec w, int layers, Pos origin, Pos aim)
        {
            double th = b.Cfg.GrenadeScatter ? b.GrenadeSpreadHalf(shooter, w, layers) : 0;
            if (th <= 0 || origin == aim) return aim;
            Rng spread = ((IAttackHost)b).Spread;
            int n = b.ScatterSteps;
            int r1 = spread.Next(n), r2 = spread.Next(n);
            return b.LandAt(origin, aim, th, r1, r2, n);
        }


        private static void EmitBlast(Battle b, int unitId, int kind, int count, Pos origin, Pos c, AmmoKind ammo)
        {
            b.Emit(EventType.GrenadeBlast, unitId, kind, count, origin, c);
            if (!b.RecordEvents || b.Events.Count == 0) return;
            BattleEvent e = b.Events[b.Events.Count - 1];
            e.Roll = (int)ammo;
            b.Events[b.Events.Count - 1] = e;
        }


        private void Explode(Battle b, AttackSpec s, AttackRule r, WeaponSpec w, AmmoKind kind, Pos c, List<GrenadeHit> hits)
        {
            bool anger = r.Anger == AngerWhen.AfterAll, clear = HoldsClear(r, hits.Count);
            if (anger) foreach (GrenadeHit h in hits) if (!h.U.IsAlly && h.U.Mood != Mood.Unaware) b.HitAware = true;
            if (clear) b._burstDepth++;
            try { foreach (GrenadeHit h in AllyItems.BlastOrder(hits)) if (!h.U.Down) BlastOne(b, s, r, w, kind, c, h); }
            finally { if (clear) b._burstDepth--; }
            if (anger) foreach (GrenadeHit h in hits) if (!h.U.IsAlly) b.Provoke(h.U, s.Seen);
            if (clear) b.AnnounceClear();
        }





        private void BlastOne(Battle b, AttackSpec spec, AttackRule r, WeaponSpec w, AmmoKind kind, Pos c, GrenadeHit h)
        {
            Unit by = spec.By, u = h.U;
            int roll;
            bool dodged = RollDodge(b, u, h.Dodge, out roll);
            if (dodged) b.Emit(EventType.GrenadeDodged, u.Id, by.Id, h.Dodge, c, u.Pos);
            Count(b, r, by, u);
            Impact(b, spec.Credit, u, BlastBlow(b, spec, r, w, kind, h, dodged));
        }

        private static Blow BlastBlow(Battle b, AttackSpec spec, AttackRule r, WeaponSpec w, AmmoKind kind, GrenadeHit h, bool dodged)
        {
            DamageCalc raw = DamageLine.Shell(b, spec.By, h.U, w, kind, h.Raw, dodged);
            ArmorStrike s = ArmorDefs.GrenadeStrike(h.Pierce, b.Cfg);
            ArmorCutResult cut = AttackMath.Cut(b, r.Guard, h.U, raw, s, null, AttackMath.NotPellets);
            return new Blow(cut, WeaponClass.Gun, h.NonLethal, false, 1, false, s, false, w, new HitSource(spec.By, HitFrom.Blast, true, 0), 100);
        }




        private static Heading Spot(Battle b, ShotLine L)
        {
            if (L.Geo.Aimed == BodyPart.None) return default(Heading);
            double q, part;
            RollSpot(b, out q, out part);
            return new RingDrop(b, L, false).Of(ShotOutcome.Hit, q, part);
        }


        private void Lands(Shot x, AttackRule r, Unit u, int i, int critP, bool aimed, int mul, int dist, ShotReport rep, int ev0, BodyPart on)
        {
            Battle b = x.B;
            AmmoKind rounds = x.Rounds;
#if !NR_RELEASE
            DevTape.Now(r, i, on);
#endif
            int crit = RollCrit(b, critP, x.By, u, i, r.LastRound == LastRoundUse.Honors && i == x.SureAt);
            int part = PartPct(x, r, on);
            if (r.Suppress == SuppressBy.HitsAndGrazes || r.Suppress == SuppressBy.HitsOnly) NoteSuppressHit(x, u);
            if (rep != null)
            {
                rep.Attach(b.Events, ev0);
                rep.On = on;
                if (x.By.IsAlly) b.NoteShotDamage(x.H, rep, x.W, aimed, u, rounds, dist, mul, crit, part, critP, x.HitCut, x.DmgPct);
                else b.NoteEnemyShotDamage(rep, x.By, x.W, u, dist, crit, x.Spec.DmgPct, critP);
            }
            int ev = b.Events.Count;
            x.NoteLanded(u);
            int toHp = Impact(b, x.Credit, u, HitBlow(x, r, u, dist, crit, aimed, mul, on)).ToHp;
            if (x.Rule.PartWound == PartWound.Honors && on != BodyPart.None)
            {
                int[] lost;
                if (!x.PartLost.TryGetValue(u, out lost)) x.PartLost[u] = lost = new int[BodyParts.All.Length];
                lost[(int)on] += toHp;
            }
            RollBleed(b, u, toHp, ShotBleed(x));
            if (rep != null) rep.After(u, b.Events, ev);
            if (r.Calibrate == CalibrateUse.Marks) CalibrateHit(x, u);
        }


        private static int ShotBleed(Shot x) { return x.W.BleedPct; }

        private static int PartPct(Shot x, AttackRule r, BodyPart on) { return r.PartDamage == PartDamage.Honors ? BodyParts.Of(on).DamagePct(x.B.Cfg) : 100; }




        private static Blow HitBlow(Shot x, AttackRule r, Unit u, int dist, int crit, bool aimed, int mul, BodyPart on)
        {
            if (!x.By.IsAlly) return FoeBlow(x, r, u, dist, crit, x.Spec.DmgPct);
            return GunBlow(x, r, u, DamageLine.Shot(x.B, x.H, x.W, aimed, u, x.Rounds, dist, x.HitCut, mul, crit, PartPct(x, r, on), false, x.DmgPct), crit);
        }





        private struct Carry
        {
            internal bool Aimed;
            internal int Overflow;
        }

        private static Carry Carried(Shot x, Unit front, bool aimed)
        {
            if (!x.By.IsAlly) return default(Carry);
            return new Carry { Aimed = aimed, Overflow = x.B.ShotOverflow(x.H, x.W, front, aimed ? Battle.AimLayersOf(x.H.By) : 0, x.HitCut) };
        }


        private static Blow StrayBlow(Shot x, AttackRule r, Unit u, int crit, int pct = 100, Carry carry = default(Carry))
        {
            int dist = x.B.Grid.RangeCells(x.By.Pos, u.Pos);
            if (!x.By.IsAlly) return FoeBlow(x, r, u, dist, crit, pct);
            return GunBlow(x, r, u, DamageLine.Shot(x.B, x.H, x.W, carry.Aimed, u, x.Rounds, dist, 0, 1, crit, 100, true, x.DmgPct * pct / 100, null, carry.Overflow), crit);
        }

        private static Blow GunBlow(Shot x, AttackRule r, Unit u, DamageCalc raw, int crit)
        {
            ArmorStrike s = x.Strike;
            return new Blow(AttackMath.Cut(x.B, r.Guard, u, raw, s, null, AttackMath.NotPellets), WeaponClass.Gun, x.Rounds == AmmoKind.NonLethal, false, 1, x.Hushes(u), s, x.W.Suppressed > 0, x.W, new HitSource(x.By, HitFrom.Gun, false, 0), crit);
        }

        private static Blow FoeBlow(Shot x, AttackRule r, Unit u, int dist, int crit, int dmgPct)
        {
            Battle b = x.B;
            Unit by = x.By;
            WeaponSpec w = x.W;
            ArmorStrike s = b.EnemyStrike(by, w);
            return new Blow(AttackMath.Cut(b, r.Guard, u, DamageLine.FoeShot(b, by, w, u, dist, crit, dmgPct), s, by.Pos, AttackMath.NotPellets), WeaponClass.Gun, false, false, 1, false, s, false, w, new HitSource(by, HitFrom.Gun, false, 0), crit);
        }


        private static void Count(Battle b, AttackRule r, Unit by, Unit u)
        {
            switch (r.HitStats)
            {
                case HitStats.BulletsHit: b.StatsOf(by).BulletsHit++; break;
                case HitStats.MeleeHits: b.StatsOf(by).MeleeHits++; break;
                case HitStats.BulletsHitOnFoes: if (!u.IsAlly) b.StatsOf(by).BulletsHit++; break;
                case HitStats.StrayHits: b.StatsOf(by).StrayHits++; break;
                case HitStats.EnemyHitsOnUs: if (u.IsAlly) b.StatsOf(u).EnemyHits++; break;
            }
        }


        private static void Anger(Shot x, AttackRule r, Unit u)
        {
            if (r.Anger == AngerWhen.AtOnce) x.B.OnPlayerAttacked(u, x.Spec.Seen);
            else if (r.Anger == AngerWhen.AfterAll && !x.Angered.Contains(u)) x.Angered.Add(u);
        }




        private static void CalibrateHit(Shot x, Unit hit)
        {
            WeaponSpec w = x.W;
            if ((w.Special & GunSpecial.Calibrate) == 0 || !x.B.SinglePull(w)) return;
            Unit a = x.By;
            if (x.Rule.Turn == TurnUse.Own && w.PartFx.StepOnCalibratedHit && a.CalibratedId == hit.Id && a.CalibratedGun == w.Id)
                ApLedger.GiveSteps(x.B, a, x.B.Cfg.CalibratedStepCells, ApWhy.Calibrated);
            a.CalibratedId = hit.Id;
            a.CalibratedGun = w.Id;
        }








        private bool FireBullet(Battle b, Shot x, ShotLine L, int shotIndex, out BulletEnd be, out int roll)
        {
            bool gone = L.Target.Down;
#if !NR_RELEASE
            DevTape.Now(x.Rule, shotIndex);
#endif
            roll = gone ? 0 : HitDie(b, x.Rule, L.Shooter, L.Target, L.P);
            be = FlyLive(b, L, roll, gone);
            Stopped(b, x, L, be, x.W.Damage);
            if (!gone && be.Kind == ShotOutcome.Hit) return true;
            MissedBullet(b, x, L, be, shotIndex, roll, gone ? 0 : L.P);
            return false;
        }


        private void Stopped(Battle b, Shot x, ShotLine L, BulletEnd e, int raw)
        {
            if (_gun != null) _gun.Through(b, L, e);
            if (b.Pins(e)) b.CoverPinned(e.Cell, raw, b.CoverPct(x.Rounds), L.Shooter.Pos);
        }


        private static void RollSpot(Battle b, out double q, out double part)
        {
            const double Half = 1.0 / 4294967296.0;
            ulong at = ((IAttackHost)b).Spread.NextU64();
            q = (at >> 32) * Half;
            part = (uint)at * Half;
        }


        private static BulletEnd FlyLive(Battle b, ShotLine L, int r, bool gone)
        {
#if !NR_RELEASE
            if (b.DevForceFate != ShotOutcome.None && !gone) r = b.DevRollFor(L, r);
#endif
            ShotOutcome fate = gone ? ShotOutcome.None : Battle.FateOf(L, r);
            double q, part;
            RollSpot(b, out q, out part);
            Heading aimed = new RingDrop(b, L, gone).Of(fate, q, part);
            Flight f = b.MakeFlight(L, b.LineCandidates(L, Math.Abs(aimed.Phi)), aimed, fate, true);
            BulletEnd res = default(BulletEnd);
            b.WalkLine(f, 0, 1.0, Dice(b), (w, e) => res = e);
            res.DodgeRoll = f.DodgeRoll;
            if (b.RecordEvents) res.High = ShotHeight.At(b, f, res);
            return res;
        }





        private void MissedBullet(Battle b, Shot x, ShotLine L, BulletEnd be, int shotIndex, int roll, int chance)
        {
            Unit shooter = L.Shooter, target = L.Target, victim = be.Victim;
            int shooterId = shooter.Id;
            b.Emit(shooter.IsAlly ? EventType.ShotMiss : EventType.EnemyShotMiss, shooterId, target.Id, shotIndex, L.From, be.Cell);
            if (be.Kind == ShotOutcome.Dodge) Dodges(b, shooter, target, HitFrom.Gun);
            b.StampRoll(roll, chance);
            b.StampShot(be);
            NoteGraze(x, L.From, be.EndX, be.EndY, u => u == victim || (be.Pierced != null && be.Pierced.Exists(s => s.U == u && s.Odds > 0)));
            if (victim != null)
            {
                b.Emit(EventType.StrayHit, shooterId, victim.Id, shotIndex, L.From, victim.Pos);
                b.StampShot(be);
                StrayLands(b, x, StrayRule(shooter), victim, shotIndex);
            }
            PierceDone(b, x, L, be, shotIndex);
        }


        private void StrayLands(Battle b, Shot x, AttackRule r, Unit victim, int shotIndex, int pct = 100, Carry carry = default(Carry))
        {
#if !NR_RELEASE
            DevTape.Now(r);
#endif
            Count(b, r, x.By, victim);
            x.NoteLanded(victim);
            Impact(b, x.Credit, victim, StrayBlow(x, r, victim, RollCrit(b, x.Crit(r, victim), x.By, victim, shotIndex, false), pct, carry));
            if (r.Anger == AngerWhen.AtOnce) b.OnPlayerAttacked(victim, x.Spec.Seen, x.Hushed);
            if (r.Suppress == SuppressBy.HitsOnly) NoteSuppressHit(x, victim);
        }




        private void PierceDone(Battle b, Shot x, ShotLine L, BulletEnd be, int shotIndex, Carry carry = default(Carry))
        {
            if (be.Pierced == null) return;
            Unit from = be.Victim ?? L.Target;
            foreach (PierceStep s in be.Pierced)
            {
                bool hit = s.Odds > 0;
                b.Emit(EventType.Pierced, from.Id, s.U.Id, hit ? 1 : 0, from.Pos, s.U.Pos);
                if (!hit) continue;
                if (x.Hushed != null && s.U.Mood == Mood.Unaware) x.Hushed.Add(s.U);
                StrayLands(b, x, ThroughRule(x.By), s.U, shotIndex, s.DamagePct, carry);
                from = s.U;
            }
        }





        private static Unit Retarget(Shot x, Unit want, int burst)
        {
            Unit old = Swapped(x, want);
            if (!old.Down || burst < 2 || !x.W.PartFx.Retarget) return old;
            Battle b = x.B;
            Pos origin = x.Pull.Origin;
            var near = new List<Unit>();
            foreach (Unit u in x.Foes)
            {
                if (u.Down || Math.Max(Math.Abs(u.Pos.X - old.Pos.X), Math.Abs(u.Pos.Y - old.Pos.Y)) != 1) continue;
                if (u.Pos == origin || !b.CanShootFrom(x.By, x.W, x.By.Pos, origin, u.Pos)) continue;
                near.Add(u);
            }
            if (near.Count == 0) return old;
            Unit next = near[((IAttackHost)b).Spread.Next(near.Count)];
            (x.Swaps ?? (x.Swaps = new Dictionary<Unit, Unit>()))[old] = next;
            return next;
        }


        private static Unit Swapped(Shot x, Unit u)
        {
            Unit next;
            while (x.Swaps != null && x.Swaps.TryGetValue(u, out next)) u = next;
            return u;
        }




        private bool SwingOnce(Battle b, AttackSpec s, Pull p, ref bool struck)
        {
            switch (p.Rule.Shape)
            {
                case AttackShape.Melee: return s.By.IsAlly ? YourMelee(b, s, p) : FoeMelee(b, s, p, ref struck);
                case AttackShape.HandBlade: return ShootBlade(b, s, p);
                case AttackShape.Zap: return ZapOnce(b, s, p);
                case AttackShape.Thorn: BladeLands(b, s, p.Rule, p.Target, DamageLine.Blade(b, Ways.Thorn, s.By, p.Target, p.Swing.Dmg), p.Swing.Bleed, false, null, 100); return true;
                default: throw new ArgumentException("这一行不该不扣扳机：" + p.Rule.Name);
            }
        }


        private bool YourMelee(Battle b, AttackSpec s, Pull p)
        {
            var host = (IAttackHost)b;
            Unit by = s.By, t = p.Target;

            bool two = by.UtilityHand != null && by.UtilityHand.BladeDmg > 0;
            int hpBefore = t.Hp;
            HitOdds odds;
            bool landed = MainBlow(b, s, p, two, out odds);
            if (two)
            {
                SecondBlade(b, s, t, odds);
                if (t.Hp < hpBefore) host.Shout(t, WeaponClass.Blade, false, s.Credit);
            }
            if (p.Rule.Swing.Riposte == RiposteUse.Fires) host.EliteRetort(by, t);
            return landed;
        }

        private bool MainBlow(Battle b, AttackSpec s, Pull p, bool holdShout, out HitOdds odds)
        {
            var host = (IAttackHost)b;
            AttackRule r = p.Rule;
            Swing g = p.Swing;
            WeaponSpec w = g.Weapon;
            Unit by = s.By, t = p.Target;
            int hand = SwungBy(by, w, p.Hand);
            by.Facing = DirUtil.Toward(by.Pos, t.Pos, by.Facing);
            b.StatsOf(by).MeleeSwings++;
            if (!t.IsAlly && t.Mood != Mood.Unaware) b.HitAware = true;
            int critP = r.Crit == CritWhen.Never ? 0 : b.CritChance(by, Ways.Melee, w, t);
            if (w.Has(MeleeFx.Ram)) b.MakeNoise(b.Cfg.RamNoise, by.Pos, NoiseKind.Thud, b.AnyoneCalmNear(by.Pos));
            odds = MainOdds(b, s, p);
            int roll, dodgeRoll;
            bool landed = RollBoth(b, r, by, t, odds, out roll, out dodgeRoll);
            if (w.DrawFirstHit > 0) by.QuickDrawRound = 0;
            if (p.Aimed && r.Aim == AimUse.ClearsKeepsLock) { by.Aimed = false; by.AimStacks = 0; }
            if (!landed)
            {
                b.Emit(EventType.MeleeMiss, by.Id, t.Id, 0, by.Pos, t.Pos);
                b.MarkDodged(dodgeRoll);
                b.MarkSwing(g.Light, hand);
                Missed(b, s, r, t);
                return false;
            }
            Count(b, r, by, t);

            bool zap = g.Power ? SpendPowerShock(b, by, w, p.Hand) : SpendZap(b, by, w, p.Hand, g.Light);

            List<Unit> arced = zap && w.Zap == ZapKind.Baton && (w.Mods & MeleeMod.ArcShock) != 0 ? ArcTargets(b, t) : null;
            b.Emit(EventType.MeleeHit, by.Id, t.Id, 0, by.Pos, t.Pos);
            b.MarkSwing(g.Light, hand);
            if (w.Has(MeleeFx.Link)) LinkedState.Tie(b, by, t);
            if (w.Has(MeleeFx.Silence)) t.Silenced = true;
            if (p.Sneak) b.Emit(EventType.SneakAttack, by.Id, t.Id, 0, by.Pos, t.Pos);
            int crit = RollCrit(b, critP, by, t, 0, false);
            int painBefore = t.Pain;
            int toHp = Impact(b, s.Credit, t, MeleeBlow(b, s, p, crit, zap, holdShout)).ToHp;
#if !NR_RELEASE
            if (arced != null) DevTape.Now(AttackRules.Arc);
#endif
            if (arced != null) foreach (Unit u in arced) if (!u.Down) AddPain(b, AttackRules.Arc.Sure, by, u, b.Cfg.ShockPain, t.Id);
#if !NR_RELEASE
            DevTape.Now(r);
            int painHit = t.Pain;
#endif
            if (!t.Down && Hurts(b, t)) t.Pain = BladePain(b.Cfg, w, painBefore, t.Pain, toHp);
            b.Tape?.Retake(b);
#if !NR_RELEASE
            DevTape.Extra(b, t, t.Pain - painHit, 0);
#endif
            if (r.Anger == AngerWhen.AtOnce) b.OnPlayerAttacked(t, s.Seen);
            Bleeds(b, r, t, toHp, g.Bleed);
            if (g.Pushes && w.Has(MeleeFx.Heavy) && !t.Down && !b.IsOver) host.KnockBack(by, t);
            if (Brittle.Breaks(w, g.Light)) Shatter(b, by, t, w, hand);
            return true;
        }


        private static void Shatter(Battle b, Unit by, Unit t, WeaponSpec w, int hand)
        {
            if (hand < 0 || by.Hands[hand] == null || by.Hands[hand].Weapon != w) return;
            b.EmptyHand(by, hand, by.Aimed && b.AimHand(by) == hand);
            b.Emit(EventType.Shattered, by.Id, t.Id, hand, by.Pos, t.Pos);
        }


        private static int SwungBy(Unit by, WeaponSpec w, int hand)
        {
            if (hand >= 0) return hand;
            if (w.Class != WeaponClass.Unarmed) return Array.FindIndex(by.Hands, x => x != null && x.Weapon == w);
            int empty = Array.LastIndexOf(by.Hands, null);
            return empty >= 0 ? empty : Array.FindIndex(by.Hands, x => x.Weapon == null);
        }


        private static WeaponClass HitsAs(WeaponSpec w) { return w.Zap == ZapKind.Baton ? WeaponClass.Blunt : w.Class; }


        private static HitOdds MainOdds(Battle b, AttackSpec s, Pull p)
        {
            return b.YourOdds(b.YourSwingHit(s.Hits(b.Cfg), p.Target, p.Aimed ? p.Hand : -1, p.Swing.Weapon, s.Hit), b.DodgeTotal(p.Target, 0));
        }


        private static Blow MeleeBlow(Battle b, AttackSpec s, Pull p, int crit, bool zap, bool holdShout)
        {
            Swing g = p.Swing;
            WeaponSpec w = g.Weapon;
            DamageCalc raw = DamageLine.Melee(b, s.By, p.Target, w, p.Aimed, p.Sneak, Brittle.HitPct(b.Cfg, w, g.Light, s.DmgPct), crit);
            ArmorStrike strike = b.StrikeOf(w, AmmoKind.Standard);
            return new Blow(AttackMath.Cut(b, p.Rule.Guard, p.Target, raw, strike, null, AttackMath.NotPellets), HitsAs(w), false, zap, g.Power ? b.Cfg.PowerShockStunTurns : 1, holdShout, strike, false, w, new HitSource(s.By, HitFrom.Melee, false, 0), crit);
        }





        private static int BladePain(RulesConfig c, WeaponSpec w, int before, int after, int toHp)
        {
            int painBase = HitsAs(w) == WeaponClass.Blunt ? 100 * c.BluntPainMultiplier : 100;
            if (w.PainPct == painBase || toHp <= 0 || after <= before) return after;
            return Math.Max(before, Math.Min(c.PainMax, after + toHp * (w.PainPct - painBase) / 100));
        }





        private void SecondBlade(Battle b, AttackSpec s, Unit t, HitOdds odds)
        {
            Unit by = s.By;
            if (t.Down && t.Body != BodyState.Unconscious) return;
            int roll, dodgeRoll;
            if (!RollBoth(b, AttackRules.BladeSecond, by, t, odds, out roll, out dodgeRoll)) return;
            BladeLands(b, s, AttackRules.BladeSecond, t, SecondBladeRaw(b, by, t), by.UtilityHand.BladeBleed, true, s.First.Swing.Weapon, 100);
        }

        private static DamageCalc SecondBladeRaw(Battle b, Unit by, Unit t) { return DamageLine.Blade(b, Ways.SecondBlade, by, t, by.UtilityHand.BladeDmg); }
        private static DamageCalc HandBladeRaw(Battle b, Unit by, Pull p, int crit) { return DamageLine.Blade(b, Ways.HandShot, by, p.Target, p.Swing.Dmg, p.Sneak, crit); }


        private static Blow BladeBlow(Battle b, AttackRule r, Unit by, Unit t, DamageCalc raw, bool holdShout, WeaponSpec with, int crit)
        {
            ArmorStrike strike = ArmorDefs.MeleeClassStrike(WeaponClass.Blade, b.Cfg);
            return new Blow(AttackMath.Cut(b, r.Guard, t, raw, strike, null, AttackMath.NotPellets), WeaponClass.Blade, false, false, 1, holdShout, strike, false, with, new HitSource(by, HitFrom.Melee, false, 0), crit);
        }


        private void BladeLands(Battle b, AttackSpec s, AttackRule r, Unit t, DamageCalc raw, int bleed, bool holdShout, WeaponSpec with, int crit)
        {
            Blow h = BladeBlow(b, r, s.By, t, raw, holdShout, with, crit);
            int toHp = 0;
#if !NR_RELEASE
            DevTape.Now(r);
#endif
            if (t.Down) CutUnconscious(b, AttackRules.Cut.Swing, t, h.Dmg, h.Strike.Tear, bleed);
            else toHp = Impact(b, s.Credit, t, h).ToHp;
            if (r.Anger == AngerWhen.AtOnce) b.OnPlayerAttacked(t, s.Seen);
            Bleeds(b, r, t, toHp, bleed);
        }


        private bool ShootBlade(Battle b, AttackSpec s, Pull p)
        {
            Unit by = s.By, t = p.Target;
            Swing g = p.Swing;
            int critP = p.Rule.Crit == CritWhen.Never ? 0 : g.CritPermille;
            by.Facing = DirUtil.Toward(by.Pos, t.Pos, by.Facing);
            if (t.Mood != Mood.Unaware) b.HitAware = true;
            int roll, dodgeRoll;
            bool landed = RollBoth(b, p.Rule, by, t, g.Odds, out roll, out dodgeRoll);
            b.Emit(EventType.HandShot, by.Id, t.Id, landed ? 1 : 0, by.Pos, t.Pos);
            if (!landed) { Missed(b, s, p.Rule, t); return false; }
            if (p.Sneak) b.Emit(EventType.SneakAttack, by.Id, t.Id, 0, by.Pos, t.Pos);
            int crit = RollCrit(b, critP, by, t, 0, false);
            BladeLands(b, s, p.Rule, t, HandBladeRaw(b, by, p, crit), g.Bleed, false, null, crit);
            return true;
        }


        private bool ZapOnce(Battle b, AttackSpec s, Pull p)
        {
            Unit by = s.By, t = p.Target;
            Swing g = p.Swing;
            int critP = p.Rule.Crit == CritWhen.Never ? 0 : g.CritPermille;
            by.Facing = DirUtil.Toward(by.Pos, t.Pos, by.Facing);
            ShotVolley vol = b.RecordEvents ? new ShotVolley { Kind = VolleyKind.Zap, Round = b.Round, ShooterId = by.Id, TargetId = t.Id, Gun = g.Weapon, Mode = FireMode.Single } : null;
            ShotReport rep = ShotReport.Add(vol, t.Id, g.Odds, 0);
            if (rep != null) rep.Zap = g.Zap;
            int ev0 = b.Events.Count;
            int roll, dodgeRoll;
            bool landed = RollBoth(b, p.Rule, by, t, g.Odds, out roll, out dodgeRoll);
            if (rep != null) rep.Rolled(roll, dodgeRoll, landed);
            if (landed)
            {
                p.Held.Loaded--;
                b.StatsOf(by).ZapsUsed++;
            }
            b.Emit(landed ? EventType.ZapHit : EventType.ZapMiss, by.Id, t.Id, 0, p.Origin, t.Pos);
            b.StampRoll(roll, g.Odds.A);
            if (!landed)
            {
                if (rep != null) rep.Attach(b.Events, ev0);
                Missed(b, s, p.Rule, t);
                return false;
            }
            int crit = RollCrit(b, critP, by, t, 0, false);
            if (rep != null)
            {
                rep.Attach(b.Events, ev0);
                rep.Before(t);
                rep.Base = g.Dmg;
                rep.CritPct = crit; rep.CritPermille = critP; rep.Raw = DamageLine.Zap(b, by, t, g.Weapon, crit, rep.RowsFor(b)).Ceil();
            }
            int ev = b.Events.Count;
            Impact(b, s.Credit, t, ZapBlow(b, by, p, crit));
            if (rep != null) rep.After(t, b.Events, ev);
            if (p.Rule.Anger == AngerWhen.AtOnce) b.OnPlayerAttacked(t, s.Seen);
            return true;
        }

        private static Blow ZapBlow(Battle b, Unit by, Pull p, int crit)
        {
            ArmorStrike strike = default(ArmorStrike);
            ArmorCutResult cut = AttackMath.Cut(b, p.Rule.Guard, p.Target, DamageLine.Zap(b, by, p.Target, p.Swing.Weapon, crit), strike, null, AttackMath.NotPellets);
            return new Blow(cut, WeaponClass.Shock, false, false, 1, false, strike, false, p.Swing.Weapon, new HitSource(by, HitFrom.Melee, false, 0), crit);
        }


        private static int FoeMeleeCrit(Battle b, AttackRule r, Unit by, Unit t) { return r.Crit == CritWhen.Never ? 0 : b.EnemyMeleeCrit(by, t); }

        private static Blow FoeMeleeBlow(Battle b, AttackSpec s, Pull p, int crit)
        {
            Unit by = s.By;
            DamageCalc raw = DamageLine.FoeSwing(b, by, p.Target, p.Swing.Dmg, p.Rule.Swing.Wound != ArmWound.Weakens, crit);
            ArmorStrike strike = b.MeleeStrikeOf(by);
            return new Blow(AttackMath.Cut(b, p.Rule.Guard, p.Target, raw, strike, by.Pos, AttackMath.NotPellets), by.AttackClass, false, false, 1, false, strike, false, null, new HitSource(by, HitFrom.Melee, p.Rule.Swing.Sweep == SweepUse.ByCard && b.Sweeping(by), 0), crit);
        }


        private bool FoeMelee(Battle b, AttackSpec s, Pull p, ref bool struck)
        {
            var host = (IAttackHost)b;
            AttackRule r = p.Rule;
            Swing g = p.Swing;
            Unit by = s.By, t = p.Target;
            int critP = FoeMeleeCrit(b, p.Rule, by, t);
            int roll, dodgeRoll;
            bool landed = RollBoth(b, r, by, t, b.EnemyMeleeOdds(by, s.Hit, t), out roll, out dodgeRoll);
            b.Emit(landed ? EventType.EnemyHit : EventType.EnemyMiss, by.Id, t.Id, 0, by.Pos, t.Pos);
            if (!landed) b.MarkDodged(dodgeRoll);
            else
            {
                Count(b, r, by, t);
                TargetResult hit = Impact(b, s.Credit, t, FoeMeleeBlow(b, s, p, RollCrit(b, critP, by, t, 0, false)));
                struck = hit.Struck;
                if (r.Sure != null && hit.Struck) AddPain(b, r.Sure, by, t, g.ExtraPain, -1);
                Bleeds(b, r, t, hit.ToHp, g.Bleed);
                if (hit.Struck && r.Swing.Thorn == ThornUse.Fires) host.HandThorn(by, t);
            }
            if (t.IsAlly && r.Swing.Counter == CounterUse.Fires) host.Counter(by, t);
            return landed;
        }




        private static void Missed(Battle b, AttackSpec s, AttackRule r, Unit t)
        {
            if (r.Swing.Miss == MissAnger.Never) return;
            bool stealth = b.Cfg.Stealth && !t.Pest;
            if (stealth && t.Mood == Mood.Unaware) ((IAttackHost)b).MissedUnaware(t);
            else if (r.Swing.Miss == MissAnger.All || (stealth && t.Mood != Mood.Hostile)) b.OnPlayerAttacked(t, s.Seen);
        }
    }
}
