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


        internal void AddKick(Unit u, HeldItem g, int shots)
        {
            if (shots <= 0 || !KickCells.Has(g.Weapon)) return;
            KickCells.Set(g, u.KickClock, KickNow(u, g) + shots * KickCells.PerShot(Cfg, g.Weapon));
        }

        private bool Overloaded(Unit u, HeldItem g)
        {
            return g != null && g.Weapon != null && KickCells.Has(g.Weapon) && KickNow(u, g) > KickCells.Cap(Cfg, g.Weapon);
        }


        private bool KickDest(Unit u, Pos aim, out Pos dest)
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






        internal bool SettleKick(Unit u, Pos aim, bool ownTurn, HeldItem g1, HeldItem g2 = null)
        {
            bool over = false;
            foreach (HeldItem g in new[] { g1, g2 })
                if (Overloaded(u, g)) { KickCells.Set(g, u.KickClock, 0); over = true; }
            if (!over || u.Down || IsOver) return over;
            Pos from = u.Pos, to;
            bool moved = KickDest(u, aim, out to);
            if (moved) u.Pos = to;
            bool debt = u.IsAlly && (!ownTurn || u.AP <= 0);
            if (debt) u.KickDebt = true;
            else if (u.IsAlly) u.AP = 0;
            Emit(EventType.KickedBack, u.Id, 0, (moved ? 0 : 1) | (debt ? 2 : 0), from, to);
            return true;
        }


        private static bool SpendsOnShot(ActionType t)
        {
            return t == ActionType.Shoot || t == ActionType.ShootAt || t == ActionType.Band || t == ActionType.Volley || t == ActionType.Cqb;
        }


        public KickPreview PreviewKick(int hand, Pos aim, int apCost = -1)
        {
            var k = new KickPreview { To = ActingAlly.Pos };
            HeldItem g = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            if (g == null || !KickCells.Has(g.Weapon) || g.Weapon.UnderNow) return k;
            k.Has = true;
            k.Now = KickNow(ActingAlly, g);
            k.Cap = KickCells.Cap(Cfg, g.Weapon);
            k.Add = ShotsNow(g.Weapon, g.Loaded) * KickCells.PerShot(Cfg, g.Weapon);
            k.Over = k.Now + k.Add > k.Cap;
            if (!k.Over) return k;
            k.Moves = KickDest(ActingAlly, aim, out k.To);
            k.NextTurn = ActingAlly.AP - (apCost >= 0 ? apCost : ShotCost(g.Weapon)) <= 0;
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


        private static int EnemyBlasts(HeldItem g, int cardShots)
        {
            int n = Math.Max(1, cardShots);
            if (g.Weapon.Barrels > 0 && n > 1) n = g.Weapon.Barrels;
            return Math.Min(n, Math.Max(1, g.Loaded));
        }


        private void EnemyKickRest(Unit u) { u.KickClock += u.ShotRound == Round ? Cfg.KickClearFired : Cfg.ActionPoints; }
    }
}
