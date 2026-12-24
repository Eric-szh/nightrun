using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    internal static class AttackSpecs
    {
        private static AttackSpec Ours(Unit by, Pull first, SecondPull second, int hit, int dmgPct, int nth) { return new AttackSpec(by, by, first, second, hit, dmgPct, false, nth); }
        private static AttackSpec Foes(Unit by, Pull first, SecondPull second, int hit, int dmgPct, bool sure) { return new AttackSpec(by, ByUs(by), first, second, hit, dmgPct, sure, 0); }

        private static Unit ByUs(Unit by) { return by != null && by.IsAlly ? by : null; }


        internal static AttackSpec Of(Battle b, Unit by, BattleAction a, int nth)
        {
            switch (a.Type)
            {
                case ActionType.Shoot:
                    return Ours(by, AtUnit(b, by, a.Hand, b.Find(a.TargetId), GunUse.Plain, true), null, 0, 100, nth);
                case ActionType.ShootAt:
                    return Ours(by, OfGun(b, by, a.Hand, null, a.Cell, GunUse.Plain, true), null, 0, 100, nth);
                case ActionType.Volley:
                {
                    int h1 = a.Hand == 1 ? 1 : 0, h2 = 1 - h1;
                    Unit t2 = b.Find(a.TargetId2);
                    return Ours(by, AtUnit(b, by, h1, b.Find(a.TargetId), GunUse.VolleyFirst), new SecondPull(h2, by.Hands[h2], t2, t2.Pos, 0), -b.Cfg.VolleyHitPenalty, 100, nth);
                }
                default: throw new ArgumentException("这个动作没有填法：" + a.Type);
            }
        }





        internal static Pull NextPull(Battle b, AttackSpec s)
        {
            if (!s.By.IsAlly) return Battle.CanFire(s.Second.Held) ? FoeGun(b, s.By, s.Second.Held, s.First.Origin, b.TargetFor(s.By).Pos, s.Second.Shots) : null;
            return b.IsOver ? null : AtUnit(b, s.By, s.Second.Hand, s.Second.Target, GunUse.VolleySecond);
        }


        internal static AttackSpec Second(Battle b, Unit by, int hand, Unit t, bool cut, int nth) { return Ours(by, AtUnit(b, by, hand, t, GunUse.Plain), null, cut ? b.Cfg.CqbShotBonus : 0, 100, nth); }


        internal static AttackSpec Watch(Battle b, Unit by, Unit t, int hand) { return Reply(by, AtUnit(b, by, hand, t, GunUse.Watch), -b.Cfg.WatchHitPenalty); }


        internal static AttackSpec Grenade(Battle b, Unit by, int hand, Pos c, int nth) { return Ours(by, OfGun(b, by, hand, b.ShotTargetAt(c), c, GunUse.Plain), null, 0, 100, nth); }


        internal static AttackSpec Card(Battle b, Unit by, int hand, Unit t) { return Ours(by, AtUnit(b, by, hand, t, GunUse.Plain, true), null, 0, 100, 0); }


        internal static AttackSpec Band(Battle b, Unit by, int hand, BandPlan plan, int nth) { return Ours(by, BandPull(b, by, hand, plan, b.ModeOf(by.Hands[hand].Weapon).Mode, nth), null, 0, 100, nth); }


        internal static Pull BandPull(Battle b, AttackSpec s, Pull first, BandPlan plan) { return BandPull(b, s.By, first.Hand, plan, first.Mode, s.CaffeineNth); }

        private static Pull BandPull(Battle b, Unit by, int hand, BandPlan plan, FireMode mode, int nth)
        {
            for (int i = 0; i < plan.Victims.Count; i++)
            {
                BandVictim v = plan.Victims[i];
                v.Odds = b.HitAtCell(Paid(b, by, nth), by.Hands[hand].Weapon, b.Find(v.UnitId));
                plan.Victims[i] = v;
            }
            Pos mid = plan.Cells[plan.Cells.Count / 2];
            return new Pull(AttackRules.Band, hand, by.Hands[hand], null, mid, by.Pos, plan, null, plan.Total, mode, b.AimedWith(by, hand), false, 0);
        }


        internal static AttackSpec Thrown(Battle b, Unit by, Pos c, int damage, int radius) { return new AttackSpec(by, ByUs(by), new Pull(by.IsAlly ? AttackRules.Thrown : AttackRules.FoeThrown, c, b.ThrownTargets(by, c, damage, radius)), null, 0, 100, false, 0); }




        internal static AttackSpec Melee(Battle b, Unit by, WeaponSpec w, Unit t, int hand, bool light, bool power, bool pushes, int nth)
        {
            return Swung(b, AttackRules.Melee, by, w, t, hand, light, power, pushes, light ? w.LightPct : 100, 0, nth);
        }


        internal static AttackSpec Charge(Battle b, Unit by, WeaponSpec w, Unit t, int hand, int dmgPct, int nth) { return Swung(b, AttackRules.Melee, by, w, t, hand, false, false, false, dmgPct, 0, nth); }


        internal static AttackSpec Twin(Battle b, Unit by, Unit t, int hand, int nth) { return Swung(b, AttackRules.Melee, by, by.Hands[hand].Weapon, t, hand, false, false, false, 100, -b.Cfg.TwinStrikeHitPenalty, nth); }


        internal static AttackSpec Cut(Battle b, Unit by, Unit t, int hand, int nth) { return Swung(b, AttackRules.Melee, by, by.Hands[hand].Weapon, t, hand, false, false, false, 100, 0, nth); }


        internal static AttackSpec Reaction(Battle b, Unit by, WeaponSpec w, Unit t) { return Reply(by, Blade(b, AttackRules.MeleeReaction, by, w, t, -1, false, false, false), 0); }


        private static AttackSpec Reply(Unit by, Pull p, int hit) { return new AttackSpec(by, by, p, null, hit, 100, false, 0); }
        private static AttackSpec Swung(Battle b, AttackRule r, Unit by, WeaponSpec w, Unit t, int hand, bool light, bool power, bool pushes, int dmgPct, int hit, int nth)
        {
            return Ours(by, Blade(b, r, by, w, t, hand, light, power, pushes), null, hit, dmgPct, nth);
        }

        private static Pull Blade(Battle b, AttackRule r, Unit by, WeaponSpec w, Unit t, int hand, bool light, bool power, bool pushes)
        {
            var g = new Swing(w, w.Damage, w.BleedPct, 0, light, power, pushes);

            return new Pull(r, hand, null, t, by.Pos, b.MeleeAimed(by, w, hand), b.SneakOn(by, t) && !w.Has(MeleeFx.Ram), g);
        }


        private static Hitter Paid(Battle b, Unit by, int nth) { return new Hitter(by, nth * b.Cfg.CaffeineHitPenalty); }


        internal static AttackSpec HandShot(Battle b, Unit by, Unit t, int nth)
        {
            HandFx hf = by.UtilityHand;
            HandShotOdds o = b.PreviewHandShot(Paid(b, by, nth), t);
            return Ours(by, new Pull(AttackRules.HandShot, -1, null, t, by.Pos, false, o.Sneak, new Swing(null, hf.ShotDmg, hf.ShotBleed, o.Chance, o.CritPermille, null)), null, 0, 100, nth);
        }


        internal static AttackSpec Zap(Battle b, Unit by, Unit t, int hand, int nth)
        {
            ZapOdds o = b.PreviewZap(Paid(b, by, nth), hand, t);
            HeldItem held = by.Hands[hand];
            return Ours(by, new Pull(AttackRules.Zap, hand, held, t, o.From, false, false, new Swing(held.Weapon, held.Weapon.Damage, 0, o.Chance, o.CritPermille, o)), null, 0, 100, nth);
        }


        internal static AttackSpec Thorn(Battle b, Unit by, Unit attacker)
        {
            HandFx hf = by.UtilityHand;
            return Ours(by, new Pull(AttackRules.Thorn, -1, null, attacker, by.Pos, false, false, new Swing(null, hf.ThornDmg, hf.ThornBleed, 0, false, false, false)), null, 0, 100, 0);
        }




        internal static AttackSpec FoeStrike(Battle b, Unit by, Unit t, int hit, int dmg) { return FoeSwung(b, AttackRules.FoeMelee, by, t, b.MeleeBase(by) + dmg, b.CardBleed(by), 0, hit); }


        internal static AttackSpec FoeKnife(Battle b, Unit by, Unit t) { return FoeSwung(b, AttackRules.FoeKnife, by, t, by.AttackDamage, by.AttackBleedChance, 0, 0); }


        internal static AttackSpec FoeButt(Battle b, Unit by, Unit t) { return FoeSwung(b, AttackRules.FoeButt, by, t, b.Cfg.CaptainButtDamage, 0, b.Cfg.CaptainButtPain, 0); }

        private static AttackSpec FoeSwung(Battle b, AttackRule r, Unit by, Unit t, int dmg, int bleed, int pain, int hit)
        {
            return Foes(by, new Pull(r, -1, null, t, by.Pos, false, false, new Swing(null, dmg, bleed, pain, false, false, false)), null, hit, 100, false);
        }




        internal static AttackSpec Shove(Battle b, Unit by, Unit t, int pain, int otherId) { return Sure(b, AttackRules.Shove, by, t, t.Pos, new SureHit(pain, 0, otherId)); }
        internal static AttackSpec FoeShove(Battle b, Unit by, Unit t, int pain) { return Sure(b, AttackRules.FoeShove, by, t, t.Pos, new SureHit(pain, 0, -1)); }
        internal static AttackSpec FoeLegBash(Battle b, Unit by, Unit t) { return Sure(b, AttackRules.FoeLegBash, by, t, t.Pos, new SureHit(b.Cfg.MercCrippleExtraPain, 0, -1)); }
        internal static AttackSpec Shelf(Battle b, Unit by, Unit t) { return Sure(b, AttackRules.Shelf, by, t, t.Pos, new SureHit(b.Cfg.ShelfTipPain, b.Cfg.ShelfTipStun, -1)); }
        internal static AttackSpec Pour(Battle b, Unit by, Unit t) { return Sure(b, AttackRules.Pour, by, t, by.Pos, new SureHit(b.Cfg.AlcoholPourPain, 0, -1)); }

        internal static AttackSpec FoeTrap(Battle b, Unit t, Trap trap) { return Sure(b, AttackRules.FoeTrap, null, t, trap.Pos, new SureHit(Battle.FoeTrapPain, 0, -1)); }

        internal static AttackSpec FoeAche(Battle b, Unit by, Unit t, int pain) { return Sure(b, AttackRules.FoeTrap, by, t, t.Pos, new SureHit(pain, 0, -1)); }

        internal static AttackSpec Pool(Battle b, Unit t, Pos at, int dmg) { return Sure(b, AttackRules.FoeHoleBite, null, t, at, new SureHit(dmg, WeaponClass.Blunt), b.EnemyDamagePct); }
        internal static AttackSpec PoolPain(Battle b, Unit t, Pos at, int pain) { return Sure(b, AttackRules.FoeTrap, null, t, at, new SureHit(pain, 0, -1)); }
        internal static AttackSpec Trap(Battle b, Unit whose, Unit t, Trap trap) { return new AttackSpec(null, whose, new Pull(AttackRules.Trap, t, trap.Pos, new SureHit(Math.Max(1, t.Hp), WeaponClass.Blunt)), null, 0, 100, false, 0); }


        internal static AttackSpec HoleBite(Battle b, Unit t, Pos hole)
        {
            return Sure(b, AttackRules.FoeHoleBite, null, t, hole, new SureHit(b.Cfg.RatBiteDamage, WeaponClass.Blade), t.IsAlly ? b.EnemyDamagePct : 100);
        }


        internal static AttackSpec Flash(Battle b, Unit by, Pos c, Unit t, int turns)
        {
            return Sure(b, AttackRules.Flash, by, t, c, new SureHit(0, t.IsAlly ? b.Cfg.EnemyFlashStunPlayer : turns > 0 ? turns : b.Cfg.FlashStunTurns, -1));
        }

        private static AttackSpec Sure(Battle b, AttackRule r, Unit by, Unit t, Pos origin, SureHit h, int dmgPct = 100) { return Foes(by, new Pull(r, t, origin, h), null, 0, dmgPct, false); }







        internal static AttackSpec FoeShoot(Battle b, Unit by, Pos origin, int shots, bool sure)
        {
            Pos aim = b.TargetFor(by).Pos;
            string why;
            if (shots <= 0 && by.UnderLoaded > 0 && Battle.EnemyShootsOnce(by) && b.GrenadeReach(by.Pos, aim, Battle.EnemyUnderKind, out why)) return FoeGrenade(b, by, true, origin, aim);
            bool main = Battle.CanFire(by.Gun);
            return Foes(by, FoeGun(b, by, main ? by.Gun : by.Gun2, origin, aim, shots), main && by.Gun2 != null ? new SecondPull(1, by.Gun2, null, aim, shots) : null, 0, b.HardShotPct(by), sure);
        }


        internal static AttackSpec FoeBlast(Battle b, Unit by, Pos origin, Pos aim, int shots) { return Foes(by, FoeGun(b, by, by.Gun, origin, aim, shots, true), null, 0, b.HardShotPct(by), false); }


        internal static AttackSpec FoeGrenade(Battle b, Unit by, bool under, Pos origin, Pos aim)
        {
            return Foes(by, new Pull(under ? AttackRules.FoeGrenadeUnder : AttackRules.FoeGrenade, 0, by.Gun, b.TargetFor(by), aim, origin, null, null, 1, FireMode.Burst, false, false, 0), null, 0, 100, false);
        }


        internal static AttackSpec FoeSpray(Battle b, Unit by, List<Unit> who, Pos aim, int shots)
        {
            return Foes(by, new Pull(AttackRules.FoeSpray, 0, by.Gun, b.TargetFor(by), aim, by.Pos, null, who, Math.Min(shots, by.Gun.Loaded), FireMode.Burst, false, false, 0), null, 0, 100, false);
        }


        internal static AttackSpec FoeSlug(Battle b, Unit by, List<Pos> line)
        {
            var who = new List<Unit>();
            foreach (Pos q in line) { Unit t = b.UnitAt(q); if (t != null && t != by && !t.Down) who.Add(t); }
            return Foes(by, new Pull(AttackRules.FoeSlug, 0, by.Gun, b.TargetFor(by), line[line.Count - 1], by.Pos, null, who, 1, FireMode.Burst, false, false, 0), null, 0, Battle.DoubleShotPct, false);
        }


        internal static AttackSpec FoeBand(Battle b, Unit by, BandPlan plan, Pos aim)
        {
            return Foes(by, new Pull(AttackRules.FoeBand, 0, by.Gun, b.TargetFor(by), aim, by.Pos, plan, null, plan.Total, FireMode.Burst, false, false, (int)CardKind.GunBand), null, 0, 100, false);
        }


        private static Pull FoeGun(Battle b, Unit by, HeldItem g, Pos origin, Pos aim, int shots, bool locked = false)
        {
            WeaponSpec w = g.Weapon;
            Unit t = b.TargetFor(by);
            int n;
            if (w.Grenade) n = 1;
            else if (w.Barrels > 0 && w.Shotgun) n = Battle.EnemyBlasts(g, shots);
            else if (w.Shotgun) n = shots > 0 ? shots : w.ShotsPerAction;
            else n = shots > 0 ? Math.Min(shots, g.Loaded) : Battle.OpenShots(w, b.EnemyWantsSingle(by, g, by.Pos, t.Pos), g.Loaded);
            return new Pull(AttackRules.ForFoeGun(w, locked), g == by.Gun2 ? 1 : 0, g, t, aim, origin, null, null, n, FireMode.Burst, false, false, 0);
        }

        private static Pull AtUnit(Battle b, Unit by, int hand, Unit t, GunUse use, bool own = false) { return OfGun(b, by, hand, t, t.Pos, use, own); }

        private static Pull OfGun(Battle b, Unit by, int hand, Unit t, Pos aim, GunUse use, bool own = false)
        {
            WeaponSpec w = by.Hands[hand].Weapon;

            FireModeDef mode = b.ModeOf(w);
            FireModeDef auto = own ? null : b.AutoOf(mode);
            return GunPull(b, by, hand, t, aim, AttackRules.ForGun(w, use), auto != null ? auto.Mode : mode.Mode);
        }


        internal static Pull Again(Battle b, Unit by, Pull first, Unit t, Pos aim)
        {
            return GunPull(b, by, first.Hand, t, aim, first.Line == null ? first.Rule : AttackRules.ForGun(first.Held.Weapon, GunUse.Plain), first.Mode);
        }

        private static Pull GunPull(Battle b, Unit by, int hand, Unit t, Pos aim, AttackRule row, FireMode mode)
        {
            HeldItem held = by.Hands[hand];
            WeaponSpec w = held.Weapon;
            return new Pull(row, hand, held, t, aim, b.ShotOrigin(by, by.Pos, aim), null, null,
                b.ShotsNow(by, held, b.ModeDef(mode), held.Loaded), mode, w.FiresGrenade ? b.AimedWith(by, hand) : b.AimedAt(by, hand, t), t != null && b.RangedSneak(by, w, t), 0);
        }
    }
}
