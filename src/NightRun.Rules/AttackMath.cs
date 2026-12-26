using System;

namespace NightRun.Rules
{

    internal enum ToldTo { Cut, Front, Landed, Life }





    internal static class AttackMath
    {



        internal static DamageCalc OverPenAp(RulesConfig c, DamageCalc raw, ArmorKit kit, ArmorStrike s)
        {
            return s.Ap && (kit == null || !kit.Guards) ? raw.Pct(c.ArmorOverPenPct) : raw;
        }


        private static DamageCalc WholeFrac(Battle b, DamageCalc over, Unit t, ArmorStrike s, ArmorKit kit)
        {
            DamageCalc d = over.Sub(b.ArmorCutPoints(t));
            return kit != null ? kit.Absorb(d, s.Pierce, b.Cfg) : d;
        }


        internal static DamageCalc PelletFrac(Battle b, DamageCalc raw, int k, Unit t, ArmorStrike s, ArmorKit kit)
        {
            DamageCalc total = OverPenAp(b.Cfg, raw, kit, s);
            if (kit != null && k > 0) total = kit.Absorb(total.Mul(1, k), s.Pierce, b.Cfg).Mul(k, 1);
            return total.Sub(b.ArmorCutPoints(t));
        }


        internal static int FrontOf(int dmg, int pct) { return dmg > 0 && pct != 100 ? Guards.Most(((long)dmg * pct + 99) / 100, "正面挨打封顶") : dmg; }


        internal static int Faced(Battle b, Unit by, Unit t, int dmg) { return FrontOf(dmg, DefenseSheets.FrontPct(b, by, t)); }


        internal static int ArmorCut(Battle b, DamageCalc raw, Unit t, ArmorStrike s, Pos? from)
        {
            ArmorKit kit = b.KitAgainst(t, from);
            return WholeFrac(b, OverPenAp(b.Cfg, raw, kit, s), t, s, kit).Ceil();
        }


        internal static int Absorbed(Battle b, DamageCalc raw, Unit t, ArmorStrike s)
        {
            return Math.Max(0, OverPenAp(b.Cfg, raw, t.Kit, s).Ceil() - ArmorCut(b, raw, t, s, null));
        }

        internal const int NotPellets = -1;





        internal static ArmorCutResult Cut(Battle b, GuardWhen guard, Unit t, DamageCalc raw, ArmorStrike s, Pos? from, int pellets)
        {
            ArmorKit kit = b.KitAgainst(t, from);
            DamageCalc over = OverPenAp(b.Cfg, raw, kit, s);
            DamageCalc cut = pellets != NotPellets ? PelletFrac(b, raw, pellets, t, s, kit) : WholeFrac(b, over, t, s, kit);
            int noGuard = cut.Ceil();
            int absorbed = Math.Max(0, over.Ceil() - noGuard);
            if (guard != GuardWhen.InDamage || !b.GuardReady(t) || noGuard <= 0) return new ArmorCutResult(noGuard, absorbed, -1);
            int dmg = cut.Pct(100 - b.Cfg.GuardBlockPct).Ceil();
            return new ArmorCutResult(dmg, absorbed, noGuard - dmg);
        }




        internal static int AfterGuard(RulesConfig c, bool guards, int dmg) { return guards && dmg > 0 ? DamageCalc.Of(dmg).Pct(100 - c.GuardBlockPct).Ceil() : dmg; }


        internal static int Land(int dmg, int cardCut, int frontPct, int numbCut)
        {
            if (dmg > 0) dmg = Math.Max(0, dmg - cardCut);
            dmg = FrontOf(dmg, frontPct);
            if (dmg > 0) dmg = Math.Max(0, dmg - numbCut);
            return dmg;
        }





        internal static int Told(Battle b, Unit t, int cut, ToldTo to, in HitSource from)
        {
            if (OwnHurt.Asks(b, t)) return OwnHurt.Shown(b, t, b.PelletLifeLoss(AttackSpecs.ByUs(from.By), t, cut), from);
            switch (to)
            {
                case ToldTo.Cut: return cut;
                case ToldTo.Front: return Faced(b, from.By, t, cut);
                case ToldTo.Landed: return DefenseSheets.Land(b, AttackSpecs.ByUs(from.By), t, cut);
                default: return b.PelletLifeLoss(AttackSpecs.ByUs(from.By), t, cut);
            }
        }


        internal static int Told(Battle b, Unit t, int cut, int lost) { return OwnHurt.Asks(b, t) ? lost : cut; }


        internal static bool Fells(Battle b, Unit by, Unit t, int cut, int shots)
        {
            if (!OwnHurt.Asks(b, t)) return cut * shots >= t.Hp + Battle.TempOf(t);
            Unit g = t;
            for (int i = 0; i < shots && g.Hp > 0; i++) g = AttackResolver.GhostAfter(b, by, g, cut, 0, false, 0);
            return g.Hp <= 0;
        }


        internal static bool Fells(Battle b, Unit t, int told) { return told >= t.Hp + (OwnHurt.Asks(b, t) ? 0 : Battle.TempOf(t)); }





        internal static BlowPlan Compute(RulesConfig c, Blow h, DefenseSheet d, Func<int, int> taken = null)
        {
            var p = new BlowPlan { GuardBlocked = -1 };
            int dmg = h.Dmg;
            if (d.Guards)
            {
                if (h.Guarded >= 0) p.GuardBlocked = h.Guarded;
                else if (dmg > 0)
                {
                    int left = AfterGuard(c, true, dmg);
                    p.GuardBlocked = dmg - left;
                    dmg = left;
                }
            }
            int uncut = dmg;
            dmg = Land(dmg, d.CardCut, d.FrontPct, d.NumbCut);
            p.Blocked = h.Absorbed + System.Math.Max(0, uncut - dmg);
            p.Soak = dmg > 0 ? Math.Min(dmg, d.Temp) : 0;
            p.ToHp = dmg - p.Soak;
            if (taken != null) p.ToHp = taken(p.ToHp);

            bool feels = d.Feels && !d.PainLocked, hurts = feels && !d.Numb;
            int before = d.Pain, pain = before;
            if (p.ToHp > 0 && hurts) pain += h.Cls == WeaponClass.Blunt ? p.ToHp * c.BluntPainMultiplier : p.ToHp;
            if (h.NonLethal && h.Cls == WeaponClass.Gun && hurts) pain += c.NonLethalPainBonus;
            int direct = pain - before;
            int absorbed = h.Absorbed + p.Soak;
            int armor = c.ArmorPainPct > 0 && absorbed > 0 && h.Cls != WeaponClass.Shock && hurts ? absorbed * c.ArmorPainPct / 100 : 0;
            bool shocked = h.Cls == WeaponClass.Shock || h.Zap;
            int shock = shocked && feels ? c.ShockPain : 0;
            p.PainTo = Math.Min(c.PainMax, Scaled(d, before, direct + armor, shock));
            if (armor > 0) p.LinerShare = p.PainTo - Math.Min(c.PainMax, Scaled(d, before, direct, shock));
            if (shocked && !d.StunProof) { p.Stun = d.ShockImmune ? StunKind.Shrugged : StunKind.Shock; p.StunTurns = h.StunTurns; }
            return p;
        }


        private static int Scaled(DefenseSheet d, int before, int add, int shock)
        {
            int p = before + add;
            if (d.HeavyPain && p > before) p = before + (p - before) / 2;
            p += shock;
            return p > before ? before + d.PainPct.Each(p - before) : p;
        }


        internal static double SegmentDistance(double ax, double ay, double bx, double by, double px, double py)
        {
            double vx = bx - ax, vy = by - ay, l2 = vx * vx + vy * vy;
            double t = l2 < 1e-12 ? 0 : Math.Max(0, Math.Min(1, ((px - ax) * vx + (py - ay) * vy) / l2));
            double qx = ax + t * vx - px, qy = ay + t * vy - py;
            return Math.Sqrt(qx * qx + qy * qy);
        }
    }
}
