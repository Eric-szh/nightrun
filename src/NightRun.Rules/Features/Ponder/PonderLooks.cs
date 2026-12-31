using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public struct PonderTag
    {
        public int Who, Hit, Damage;
        public bool Melee;

        public static PonderTag Of(Battle b, Unit t)
        {
            HeldItem[] hands = b.Find(Battle.HeroId).Hands;
            HeldItem first = hands[PonderMoves.GunHand];
            if (first != null && first.Weapon != null && first.Weapon.IsGun)
            {
                ShotPreview v = b.PreviewShot(PonderMoves.GunHand, t);
                return new PonderTag { Who = t.Id, Hit = v.Chance, Damage = v.Written };
            }
            MeleeOdds mo = b.PreviewMelee(t, PonderMoves.GunHand);
            int damage = mo.Written;
            if (!b.MyMeleeReaches(PonderMoves.GunHand, t))
            {

                List<BattleAction> to = b.ChargeActions(PonderMoves.GunHand, t);
                if (to.Count > 0) damage = b.PreviewCharge(to[0]).Odds.Written;
            }
            return new PonderTag { Who = t.Id, Hit = mo.Chance, Damage = damage, Melee = true };
        }
    }


    internal static class PonderTiles
    {

        internal static List<Pos> Of(Battle b, string what)
        {
            var list = new List<Pos>();
            Unit you = b.Find(Battle.HeroId);
            if (what == "noise")
            {
                Door locked = b.Doors.Find(d => d.Locked && !d.Open);
                if (locked != null)
                    for (int y = 0; y < b.Grid.H; y++)
                        for (int x = 0; x < b.Grid.W; x++)
                            if (b.Grid.Walkable(new Pos(x, y)) && b.Grid.RangeCells(locked.Pos, new Pos(x, y)) <= b.Cfg.NoiseRadius(b.Cfg.LockCrowbarNoise)) list.Add(new Pos(x, y));
                return list;
            }
            HeldItem held = you.Hands[PonderMoves.GunHand];
            WeaponSpec gun = held != null && held.Weapon.IsGun ? held.Weapon : null;
            int far = what == "charge" ? b.ChargeCellsOf(you) : gun == null ? 0 : what == "range" ? gun.RangeMax : what == "dodge" ? DodgeReach(b, gun) : 0;
            if (far <= 0) return list;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    var p = new Pos(x, y);
                    if (p == you.Pos || !b.Grid.Walkable(p)) continue;
                    if (b.Grid.RangeCells(you.Pos, p) <= far) list.Add(p);
                }
            return list;
        }


        internal static int DodgeReach(Battle b, WeaponSpec w)
        {
            if (w.Grenade || w.Pellets > 0 || b.Cfg.Class(w.Kind).Dodge.Length == 0) return 0;
            int[] by = b.Cfg.Class(w.Kind).Dodge;
            int far = 0;
            for (int i = 0; i < by.Length; i++) if (by[i] > 0) far = i + 1;
            return far;
        }
    }
}
