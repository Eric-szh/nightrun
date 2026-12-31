using System;

namespace NightRun.Rules
{




    public struct BodySize
    {

        public readonly double Half, Stand, Crouch;

        private BodySize(double half, double stand, double crouch) { Half = half; Stand = stand; Crouch = crouch; }


        internal static BodySize Of(RulesConfig c, double half, double stand) { return new BodySize(half, stand, Math.Min(stand, c.CrouchHeight)); }

        public static BodySize Man(RulesConfig c) { return Of(c, Ballistics.HalfWidth(c), c.StandHeight); }


        internal static BodySize Now(Battle b, Unit u)
        {
            if (u == null) return Man(b.Cfg);
            BodySize s = AllyRules.SizeOf(b, u) ?? u.Def.Size(b.Cfg);
            return Of(b.Cfg, s.Half * Grows(u), s.Stand * Grows(u));
        }

        public double Tall(bool crouch) { return crouch ? Crouch : Stand; }


        public double Wider(RulesConfig c) { return Half - Ballistics.HalfWidth(c); }


        public double Edge(RulesConfig c) { return c.BulletBodyEdgeMilli / 1000.0 + Wider(c); }


        public static double Grows(Unit u) { return 1 + 0.10 * u.Grown; }
    }
}
