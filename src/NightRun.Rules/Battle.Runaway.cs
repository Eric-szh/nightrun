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


        private void Runaway(HeldItem held, Unit t, Pos origin, int shots)
        {
            WeaponSpec w = held.Weapon;
            Emit(EventType.Runaway, ActingAlly.Id, t.Id, shots, ActingAlly.Pos, t.Pos);
            int half = RunawayHalfAngle(w);
            double baseAngle = Math.Atan2(t.Pos.Y - origin.Y, t.Pos.X - origin.X);
            double reach = Dist(origin, t.Pos) + Math.Max(0, Cfg.StrayCells);
            var hpBefore = new Dictionary<Unit, int>();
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
                if (victim == null) { Emit(EventType.ShotMiss, ActingAlly.Id, t.Id, i, origin, end); continue; }
                int chance = ClampYou(HitSum(w, victim, 0, i, 0, shots), victim);
                bool hit = _spread.Percent(chance);
                int roll = _spread.LastPercentRoll;
                if (!hit)
                {
                    Emit(EventType.ShotMiss, ActingAlly.Id, victim.Id, i, origin, end);
                    StampRoll(roll, chance);
                    continue;
                }
                Stats.BulletsHit++;
                Emit(EventType.ShotHit, ActingAlly.Id, victim.Id, i, origin, at);
                StampRoll(roll, chance);
                int dist = Grid.RangeCells(ActingAlly.Pos, victim.Pos);
                BodyPartDef part = BodyParts.Aimed(this, ActingAlly, w, victim);
                int crit = RollCrit(CritChance(w, victim), ActingAlly, victim, i) * part.DamagePct(Cfg) / 100;
                if (!hpBefore.ContainsKey(victim)) hpBefore[victim] = victim.Hp;
                NoteSuppressHit(victim);
                Hurt(victim, ShotDamage(w, false, victim, held.Rounds, dist, 1, crit), WeaponClass.Gun, held.Rounds == AmmoKind.NonLethal,
                    ShotAbsorbed(w, false, victim, held.Rounds, dist, 1, crit), strike: StrikeOf(w, held.Rounds));
                if (victim != t) OnPlayerAttacked(victim);
            }
            _burstDepth--;
            ReleaseShouts();
            foreach (KeyValuePair<Unit, int> kv in hpBefore) BodyParts.Apply(this, ActingAlly, kv.Key, BodyParts.Aimed(this, ActingAlly, w, kv.Key), kv.Value - Math.Max(0, kv.Key.Hp));
            AnnounceClear();
        }
    }
}
