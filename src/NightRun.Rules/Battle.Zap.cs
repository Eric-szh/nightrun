using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public sealed class ZapOdds
    {
        public bool Has;
        public int Distance;
        public bool InRange;
        public bool Visible;
        public Pos From;
        public int Base;
        public int Cover;
        public int Chance;
        public int CritPermille;
        public int Damage;
        public List<StatRow> Rows;
    }









    public sealed partial class Battle
    {

        internal bool ZapIn(Unit by, int hand, out HeldItem held)
        {
            held = hand >= 0 && hand < by.Hands.Length ? by.Hands[hand] : null;
            return held != null && held.Weapon != null && held.Weapon.Zap != ZapKind.None;
        }
        internal bool ZapIn(int hand, out HeldItem held) { return ZapIn(Player, hand, out held); }


        internal HeldItem ZapHeldFor(Unit by, WeaponSpec w, int hand)
        {
            if (w == null || w.Zap == ZapKind.None) return null;
            if (hand >= 0 && hand < by.Hands.Length && by.Hands[hand] != null && ReferenceEquals(by.Hands[hand].Weapon, w)) return by.Hands[hand];
            foreach (HeldItem h in by.Hands) if (h != null && ReferenceEquals(h.Weapon, w)) return h;
            return null;
        }


        public static bool ZapCharged(HeldItem held) { return held != null && held.Weapon != null && held.Weapon.Zap != ZapKind.None && held.Loaded > 0; }


        public int MeleeCost(WeaponSpec w) { return MeleeCost(Player, w); }
        internal int MeleeCost(Unit by, WeaponSpec w) { return Priced(by, Stat.Ap, Ways.PayMelee, AttackWays.MeleeAp(Cfg, w), w); }




        internal bool ZapMeleeBlocked(Unit by, WeaponSpec w, int hand, out string why)
        {
            why = null;
            if (w == null) return false;
            if (w.Zap == ZapKind.StunGun) { why = "weapon"; return true; }
            if (w.Zap == ZapKind.Tazer && !ZapCharged(ZapHeldFor(by, w, hand))) { why = "nocell"; return true; }
            return false;
        }




        internal string PowerShockBlock(Unit by, WeaponSpec w, int hand)
        {
            if (w == null || w.Zap != ZapKind.Baton || (w.Mods & MeleeMod.PowerShock) == 0) return "weapon";
            HeldItem h = ZapHeldFor(by, w, hand);
            int need = PowerShockEnergy(h);
            return need > 0 && EnergyCells.EnergyLeft(h) >= need ? null : "nocell";
        }


        public bool PowerShockReady(int hand) { return PowerShockBlock(Player, WeaponInHand(hand), hand) == null; }


        internal int PowerShockEnergy(HeldItem h) { return h != null && h.CellAt.MaxEnergy > 0 ? h.CellAt.MaxEnergy * Cfg.PowerShockCellPct / 100 : 0; }





        private int ZapCoverCut(Pos stand, Pos origin, Unit t, int hit, out bool shut)
        {
            double p0 = Math.Max(1, Math.Min(100, hit));
            CoverShot g = CoverGeometry.Solve(Cfg, Grid, ClosedDoorAt, MuzzleAt(stand.X, origin.X), MuzzleAt(stand.Y, origin.Y), t.Pos, SizeOf(t), p0, false);
            shut = g.Shut;
            return g.Any ? Math.Max(0, (int)Math.Round(p0 - g.Hit)) : 0;
        }





        internal ZapOdds PreviewZap(Hitter h, int hand, Unit t)
        {
            var o = new ZapOdds();
            HeldItem held;
            if (t == null || !ZapIn(h.By, hand, out held) || held.Weapon.Zap != ZapKind.StunGun) return o;
            WeaponSpec w = held.Weapon;
            o.Has = true;
            o.Distance = Grid.RangeCells(h.By.Pos, t.Pos);
            o.InRange = o.Distance <= w.RangeMax;
            o.From = ShotOrigin(h.By, h.By.Pos, t.Pos);
            o.Visible = CanSee(o.From, t.Pos);
            o.Base = w.HitPct;
            bool shut;
            o.Cover = ZapCoverCut(h.By.Pos, o.From, t, w.HitPct, out shut);
            o.Rows = new List<StatRow>();
            int open = SwingHit(o.Base - o.Cover, new StatAsk(this, Ways.Zap, h.By, t) { W = w, Stand = h.By.Pos, At = t.Pos, Caffeine = h.Caffeine }, o.Rows);
            o.Chance = shut ? 0 : ClampYou(open);
            o.CritPermille = CritChance(h.By, Ways.Zap, w, w.Style, GunTier.Mid, t);
            o.Damage = AttackMath.Faced(this, h.By, t, AttackMath.ArmorCut(this, DamageLine.Zap(this, h.By, t, w), t, default(ArmorStrike), null));
            return o;
        }
        public ZapOdds PreviewZap(int hand, Unit t) { return PreviewZap(NowHitting, hand, t); }

    }
}
