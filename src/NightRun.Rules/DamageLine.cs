using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    internal static class DamageLine
    {
        private static DamageCalc Of(DamageCalc start, in StatAsk q, List<StatRow> rows = null)
        {
            return StatLines.Mul(Stat.Damage, q, start.Plus(StatLines.Add(Stat.Damage, q, rows)), rows).Plus(StatLines.Late(Stat.Damage, q, rows));
        }


        private static StatAsk Ask(Battle b, Ways way, Unit by, Unit t, WeaponSpec w, Pos? stand = null, Pos? at = null)
        {
            var q = new StatAsk(b, way, by, t) { W = w, Foe = by == null, Hit = HitFacts.Plain };
            if (by != null) q.Stand = stand ?? by.Pos;
            if (t != null) q.At = at ?? t.Pos;
            return q;
        }







        internal static DamageCalc Shot(Battle b, Hitter h, WeaponSpec w, bool aimed, Unit t, AmmoKind rounds, int dist, int hitCut = 0, int sneak = 1, int crit = 100, int part = 100, bool stray = false, int act = 100, List<StatRow> rows = null, int overflow = 0)
        {
            StatAsk q = Ask(b, Ways.Gun, h.By, t, w);
            q.Caffeine = h.Caffeine;
            q.Hit.Layers = aimed ? Battle.AimLayersOf(h.By) : 0;
            q.Hit.Overflow = stray ? overflow : b.ShotOverflow(h, w, t, q.Hit.Layers, hitCut);
            q.Hit.Rounds = rounds;
            q.Hit.SneakTimes = Math.Max(1, sneak);
            q.Hit.CritPct = crit;
            q.Hit.PartPct = part;
            q.Hit.ActPct = act;
            return Of(DamageCalc.Of(b.BaseDamage(w, dist)), q, rows);
        }


        internal static DamageCalc Pellets(Battle b, Unit by, WeaponSpec w, bool aimed, Unit t, AmmoKind rounds, int k, int sneak = 1, int crit = 100, List<StatRow> rows = null)
        {
            StatAsk q = Ask(b, Ways.Gun, by, t, w);
            q.Hit.Pellets = Math.Max(0, k);
            q.Hit.Layers = aimed ? Battle.AimLayersOf(by) : 0;
            q.Hit.Rounds = rounds;
            q.Hit.SneakTimes = Math.Max(1, sneak);
            q.Hit.CritPct = crit;
            return Of(DamageCalc.Of(q.Hit.Pellets * Weapons.PelletDamageOf(b.Cfg, w)), q, rows);
        }


        internal static DamageCalc FoeShot(Battle b, Unit by, WeaponSpec w, Unit t, int dist, int crit = 100, int card = 100, List<StatRow> rows = null, Pos? stand = null, Pos? at = null)
        {
            StatAsk q = Ask(b, Ways.Gun, by, t, w, stand, at);
            q.Hit.CritPct = crit;
            q.Hit.ActPct = card;
            bool boss = by != null && by.Gun2 != null && by.Shields && b.Cfg.CampBossShotDamage > 0;
            return Of(DamageCalc.Of(boss ? b.CampBossShot : b.BaseDamage(w, dist)), q, rows);
        }


        internal static DamageCalc FoePellets(Battle b, Unit by, WeaponSpec w, Unit t, int k, int crit = 100, List<StatRow> rows = null, Pos? stand = null, Pos? at = null)
        {
            StatAsk q = Ask(b, Ways.Gun, by, t, w, stand, at);
            q.Hit.Pellets = Math.Max(0, k);
            q.Hit.CritPct = crit;
            return Of(DamageCalc.Of(q.Hit.Pellets * Weapons.PelletDamageOf(b.Cfg, w)), q, rows);
        }


        internal static DamageCalc Shell(Battle b, Unit by, Unit t, WeaponSpec w, AmmoKind kind, DamageCalc start, bool dodged, Pos? stand = null, Pos? at = null)
        {
            StatAsk q = Ask(b, Ways.Shell, by, t, w, stand, at);
            q.Hit.Rounds = kind;
            q.Hit.Dodged = dodged;
            return Of(start, q);
        }




        internal static DamageCalc Melee(Battle b, Unit by, Unit t, WeaponSpec w, bool aimed, bool sneak, int act, int crit = 100)
        {
            StatAsk q = Ask(b, Ways.Melee, by, t, w);
            q.Hit.Layers = aimed ? 1 : 0;
            q.Hit.Sneak = sneak;
            q.Hit.ActPct = act;
            q.Hit.CritPct = crit;
            return Of(DamageCalc.Of(w.Damage), q);
        }


        internal static DamageCalc Blade(Battle b, Ways way, Unit by, Unit t, int points, bool sneak = false, int crit = 100)
        {
            StatAsk q = Ask(b, way, by, t, null);
            q.Hit.Sneak = sneak;
            q.Hit.CritPct = crit;
            return Of(DamageCalc.Of(points), q);
        }


        internal static DamageCalc Zap(Battle b, Unit by, Unit t, WeaponSpec w, int crit = 100, List<StatRow> rows = null)
        {
            StatAsk q = Ask(b, Ways.Zap, by, t, w);
            q.Hit.CritPct = crit;
            return Of(DamageCalc.Of(w.Damage), q, rows);
        }


        internal static DamageCalc FoeSwing(Battle b, Unit by, Unit t, int points, bool spared = false, int crit = 100, List<StatRow> rows = null)
        {
            StatAsk q = Ask(b, Ways.Melee, by, t, null);
            q.Hit.ArmSpared = spared;
            q.Hit.CritPct = crit;
            return Of(DamageCalc.Of(points), q, rows);
        }
    }
}
