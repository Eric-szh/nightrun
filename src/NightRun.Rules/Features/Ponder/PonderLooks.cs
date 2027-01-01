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
                if (to.Count > 0) damage = b.PreviewWalkIn(to[0]).Odds.Written;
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
            HeldItem held = you.Hands[PonderMoves.GunHand];
            WeaponSpec gun = held != null && held.Weapon.IsGun ? held.Weapon : null;
            Func<Pos, bool> lit = null;
            if (what == "noise" && b.Doors.Exists(d => d.Locked && !d.Open)) lit = p => b.CrowbarReaches(you.Pos, p);
            else if (what == "charge") lit = p => p != you.Pos && b.CanWalkTo(you, p, b.ChargeCellsOf(you));
            else if (what == "range" && gun != null) lit = p => p != you.Pos && b.Grid.RangeCells(you.Pos, p) <= b.RangeMaxFor(you, gun);
            else if (what == "dodge" && gun != null) lit = p => p != you.Pos && Ballistics.CloseDodge(b.Cfg, gun, b.Grid.RangeCells(you.Pos, p), 0) > 0;
            if (lit == null) return list;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    var p = new Pos(x, y);
                    if (b.Grid.Walkable(p) && lit(p)) list.Add(p);
                }
            return list;
        }
    }
}
