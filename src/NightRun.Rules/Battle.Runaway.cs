using System;
using System.Collections.Generic;

namespace NightRun.Rules
{








    public sealed partial class Battle
    {

        public int RunawayHalfAngle(WeaponSpec w)
        {
            int rc = w != null ? Math.Max(0, w.RecoilControl) : 0;
            int half = Cfg.RunawayConeBase - rc * Cfg.RunawayConePerRecoilPermille / 1000;
            int lo = Math.Min(Cfg.RunawayConeMin, Cfg.RunawayConeBase);
            return Math.Max(lo, Math.Min(Cfg.RunawayConeBase, half));
        }


        private void Runaway(int hand, HeldItem held, Unit t, Pos origin, int shots)
        {
            WeaponSpec w = held.Weapon;
            Emit(EventType.Runaway, ActingAlly.Id, t.Id, shots, ActingAlly.Pos, t.Pos);
            int half = RunawayHalfAngle(w);
            double baseAngle = Math.Atan2(t.Pos.Y - origin.Y, t.Pos.X - origin.X);
            double reach = Dist(origin, t.Pos) + Math.Max(0, Cfg.StrayCells);
            var hpBefore = new Dictionary<Unit, int>();
            ShotVolley vol = RecordEvents ? new ShotVolley { Kind = VolleyKind.Runaway, Round = Round, ShooterId = ActingAlly.Id, TargetId = t.Id, Gun = w, Mode = w.ModeNow, Rounds = held.Rounds } : null;
            _burstDepth++;
            HoldShouts();
            for (int i = 0; i < shots; i++)
            {
                Stats.BulletsFired++;
                int deg = _spread.Next(2 * half + 1) - half;
                bool wall;
                List<Pos> path = Grid.BulletRay(origin, baseAngle + deg * Math.PI / 180.0, reach, ClosedDoorAt, out wall);
                Pos end = path.Count > 0 ? path[path.Count - 1] : origin;
                Unit victim = null;
                Pos at = end;
                for (int k = 0; k < path.Count; k++)
                {
                    if (wall && k == path.Count - 1) break;
                    Unit u = UnitAt(path[k]);
                    if (u == null || u.IsAlly || (w.PartFx.OnlyTarget && shots <= 1 && u != t)) continue;
                    victim = u; at = path[k];
                    break;
                }
                int ev0 = Events.Count;
                if (victim == null)
                {
                    Emit(EventType.ShotMiss, ActingAlly.Id, t.Id, i, origin, end);
                    ShotReport none = ShotReport.Add(vol, t.Id, default(HitOdds), i);
                    if (none != null) { none.NoOne = true; none.Attach(Events, ev0); }
                    continue;
                }
                HitOdds odds = YourShotOdds(w, victim, 0, i, 0, shots);
                int chance = odds.A;
                ShotReport rep = ShotReport.Add(vol, victim.Id, odds, i);
                if (rep != null)
                {
                    rep.HasCalc = true;
                    YourHitRows(ref rep.Calc, hand, victim, w, 0, i, 0, shots);
                    rep.Calc.Distance = Grid.RangeCells(ActingAlly.Pos, victim.Pos);
                }
                bool hit = _spread.Percent(chance);
                int roll = _spread.LastPercentRoll, dodgeRoll = -1;
                if (hit && RollDodge(odds.G, out dodgeRoll)) { victim.DodgesTaken++; hit = false; }
                if (rep != null) rep.Rolled(roll, dodgeRoll, hit);
                if (!hit)
                {
                    Emit(EventType.ShotMiss, ActingAlly.Id, victim.Id, i, origin, end);
                    StampRoll(roll, chance);
                    MarkDodged(dodgeRoll);
                    if (rep != null) rep.Attach(Events, ev0);
                    continue;
                }
                Stats.BulletsHit++;
                Emit(EventType.ShotHit, ActingAlly.Id, victim.Id, i, origin, at);
                StampRoll(roll, chance);
                int dist = Grid.RangeCells(ActingAlly.Pos, victim.Pos);
                BodyPartDef part = BodyParts.Aimed(this, ActingAlly, w, victim);
                int critP = CritChance(w, victim);
                int crit0 = RollCrit(critP, ActingAlly, victim, i);
                int crit = crit0 * part.DamagePct(Cfg) / 100;
                if (!hpBefore.ContainsKey(victim)) hpBefore[victim] = victim.Hp;
                NoteSuppressHit(victim);
                if (rep != null)
                {
                    rep.Attach(Events, ev0);
                    rep.Calc.Part = part.Part;
                    NoteShotDamage(rep, w, false, victim, held.Rounds, dist, 1, crit0, part.DamagePct(Cfg), critP);
                }
                int hev = Events.Count;
                Hurt(victim, ShotDamage(w, false, victim, held.Rounds, dist, 1, crit), WeaponClass.Gun, held.Rounds == AmmoKind.NonLethal,
                    ShotAbsorbed(w, false, victim, held.Rounds, dist, 1, crit), strike: StrikeOf(w, held.Rounds));
                if (rep != null) rep.After(victim, Events, hev);
                if (victim != t) OnPlayerAttacked(victim);
            }
            _burstDepth--;
            ReleaseShouts();
            foreach (KeyValuePair<Unit, int> kv in hpBefore) BodyParts.Apply(this, ActingAlly, kv.Key, BodyParts.Aimed(this, ActingAlly, w, kv.Key), kv.Value - Math.Max(0, kv.Key.Hp));
            AnnounceClear();
        }
    }
}
