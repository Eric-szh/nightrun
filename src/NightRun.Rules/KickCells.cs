using System;

namespace NightRun.Rules
{





    public static class KickCells
    {

        public static bool Has(WeaponSpec w) { return w != null && w.IsGun && !w.Grenade && w.ShotsPerAction == 1 && GunClassDef.Of(w.Kind).KicksBack; }


        public static int Cap(RulesConfig c, WeaponSpec w) { return Math.Max(1, 1 + w.RecoilControl / c.KickControlPerCell); }


        public static int NextAt(RulesConfig c, WeaponSpec w) { return Cap(c, w) * c.KickControlPerCell; }


        public static int PerShot(RulesConfig c, WeaponSpec w) { return w.RecoilWater <= c.KickWaterOne ? 1 : w.RecoilWater <= c.KickWaterTwo ? 2 : 3; }


        public static int ShotsFit(RulesConfig c, WeaponSpec w) { return Cap(c, w) / PerShot(c, w); }


        public static int ShotsFitAt(RulesConfig c, WeaponSpec w) { return ((ShotsFit(c, w) + 1) * PerShot(c, w) - 1) * c.KickControlPerCell; }


        public static int Left(HeldItem g, int clock) { return g == null ? 0 : Math.Max(0, g.KickCells - Math.Max(0, clock - g.KickClock)); }

        public static void Set(HeldItem g, int clock, int cells) { g.KickCells = cells; g.KickClock = clock; }
    }


    public struct KickPreview
    {

        public bool Has;

        public int Now, Add, Cap;

        public bool Over;

        public bool Moves;
        public Pos To;

        public bool NextTurn;
    }

    public sealed partial class Battle
    {

        public int KickNow(Unit u, HeldItem g) { return u == null ? 0 : KickCells.Left(g, u.KickClock); }

        internal bool Overloaded(Unit u, HeldItem g)
        {
            return g != null && g.Weapon != null && KickCells.Has(g.Weapon) && KickNow(u, g) > KickCells.Cap(Cfg, g.Weapon);
        }


        internal bool KickDest(Unit u, Pos aim, out Pos dest)
        {
            dest = u.Pos;
            Pos d = KickDir(aim.X - u.Pos.X, aim.Y - u.Pos.Y);
            var to = new Pos(u.Pos.X - d.X, u.Pos.Y - d.Y);
            if (to == u.Pos || IsHeavy(u) || !Grid.InBounds(to) || !Grid.Walkable(to) || ClosedDoorAt(to) || AlarmBlocks(to) || UnitAt(to) != null || !Grid.Adjacent(u.Pos, to)) return false;
            dest = to;
            return true;
        }


        public static Pos KickDir(int dx, int dy)
        {
            int ax = Math.Abs(dx), ay = Math.Abs(dy);

            bool x = ax * 10000 > ay * 4142, y = ay * 10000 > ax * 4142;
            return new Pos(x ? Math.Sign(dx) : 0, y ? Math.Sign(dy) : 0);
        }


        public KickPreview PreviewKick(int hand, Pos aim, int apCost = -1)
        {
            var k = new KickPreview { To = Player.Pos };
            HeldItem g = hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null;
            if (g == null || !KickCells.Has(g.Weapon) || g.Weapon.UnderNow) return k;
            k.Has = true;
            k.Now = KickNow(Player, g);
            k.Cap = KickCells.Cap(Cfg, g.Weapon);
            k.Add = AttackResolver.PlanOf(this, Player, hand, UnitAt(aim)).Shots * KickCells.PerShot(Cfg, g.Weapon);
            k.Over = k.Now + k.Add > k.Cap;
            if (!k.Over) return k;
            k.Moves = KickDest(Player, aim, out k.To);
            k.NextTurn = Player.AP - (apCost >= 0 ? apCost : ShotCost(g.Weapon)) <= 0;
            return k;
        }


        public bool EnemyWillKick(Unit u)
        {
            if (u == null || u.IsAlly || u.Down || u.Gun == null || !KickCells.Has(u.Gun.Weapon) || !CanFire(u.Gun)) return false;
            if (!u.Intent.Ranged && u.Intent.Kind != IntentKind.Unleash) return false;
            CardDef c = CurrentCard(u);
            if (c != null && ((c.Fx & CardFx.Gun) == 0 || c.Kind == CardKind.GrenadeShot)) return false;
            int shots = EnemyBlasts(u.Gun, c != null ? c.Shots : 0) * (c != null ? c.OpenCount : 1);
            return KickNow(u, u.Gun) + Math.Min(shots, u.Gun.Loaded) * KickCells.PerShot(Cfg, u.Gun.Weapon) > KickCells.Cap(Cfg, u.Gun.Weapon);
        }


        internal static int EnemyBlasts(HeldItem g, int cardShots)
        {
            int n = Math.Max(1, cardShots);
            if (g.Weapon.Barrels > 0 && n > 1) n = g.Weapon.Barrels;
            return Math.Min(n, Math.Max(1, g.Loaded));
        }


        internal void EnemyKickRest(Unit u) { u.KickClock += u.ShotRound == Round ? Cfg.KickClearFired : Cfg.ActionPoints; }
    }
}
