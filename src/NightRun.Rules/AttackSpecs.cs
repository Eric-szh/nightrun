using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    internal static class AttackSpecs
    {
        private static AttackSpec Ours(Unit by, Pull first, SecondPull second, int hit, int dmgPct, int nth) { return new AttackSpec(by, by, first, second, hit, dmgPct, false, nth); }
        private static AttackSpec Foes(Unit by, Pull first, SecondPull second, int hit, int dmgPct, bool sure) { return new AttackSpec(by, ByUs(by), first, second, hit, dmgPct, sure, 0); }

        internal static Unit ByUs(Unit by) { return by != null && by.IsAlly ? by : null; }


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
            if (!s.By.IsAlly)
            {
                Unit t = s.First.Target ?? b.TargetFor(s.By);
                return Battle.CanFire(s.Second.Held) ? FoeGun(b, s.By, t, s.Second.Held, s.First.Origin, t.Pos, s.Second.Shots) : null;
            }
            return b.IsOver ? null : AtUnit(b, s.By, s.Second.Hand, s.Second.Target, GunUse.VolleySecond);
        }


        internal static AttackSpec Second(Battle b, Unit by, int hand, Unit t, int nth) { return Ours(by, AtUnit(b, by, hand, t, GunUse.Plain), null, 0, 100, nth); }


        internal static AttackSpec Watch(Battle b, Unit by, Unit t, int hand) { return Reply(by, AtUnit(b, by, hand, t, GunUse.Watch), -WatchStance.Penalty(by, b.Cfg)); }


        internal static AttackSpec Grenade(Battle b, Unit by, int hand, Pos c, int nth) { return Ours(by, OfGun(b, by, hand, b.ShotTargetAt(c), c, GunUse.Plain), null, 0, 100, nth); }


        internal static AttackSpec Shutter(Battle b, Unit by, int hand, Pos door, int nth) { return Ours(by, OfGun(b, by, hand, null, door, GunUse.Plain, true), null, 0, 100, nth); }


        internal static AttackSpec Card(Battle b, Unit by, int hand, Unit t) { return Ours(by, AtUnit(b, by, hand, t, GunUse.Plain, true), null, 0, 100, 0); }


        internal static AttackSpec Band(Battle b, Unit by, int hand, BandPlan plan, int nth) { return Ours(by, BandPull(b, by, hand, plan, b.ModeOf(by.Hands[hand].Weapon).Mode, nth), null, 0, 100, nth); }


        internal static Pull BandPull(Battle b, AttackSpec s, Pull first, BandPlan plan) { return BandPull(b, s.By, first.Hand, plan, first.Mode, s.CaffeineNth); }

        private static Pull BandPull(Battle b, Unit by, int hand, BandPlan plan, FireMode mode, int nth)
        {
            for (int i = 0; i < plan.Victims.Count; i++)
            {
                BandVictim v = plan.Victims[i];
                plan.Victims[i] = v.Aim(b.LineAtCell(Paid(b, by, nth), by.Hands[hand].Weapon, b.Find(v.UnitId)));
            }
            Pos mid = plan.Cells[plan.Cells.Count / 2];
            return new Pull(AttackRules.Band, hand, by.Hands[hand], null, mid, by.Pos, plan, null, plan.Total, mode, b.AimedWith(by, hand), false, 0);
        }


        internal static AttackSpec Thrown(Battle b, Unit by, Pos c, int damage, int radius) { return Burst(by, c, b.ThrownTargets(by, c, damage, radius)); }


        internal static AttackSpec Burst(Unit by, Pos c, List<GrenadeHit> hits) { return new AttackSpec(by, ByUs(by), new Pull(by.IsAlly ? AttackRules.Thrown : AttackRules.FoeThrown, c, hits), null, 0, 100, false, 0); }




        internal static AttackSpec AllyShot(Battle b, Unit by, Unit t, HeldItem g, int shots)
        {
            return Ours(by, new Pull(AttackRules.AllyShot, -1, g, t, t.Pos, b.ShotOrigin(by, by.Pos, t.Pos), null, null, shots, FireMode.Burst, false, false, 0), null, 0, 100, 0);
        }


        internal static AttackSpec AllySwing(Battle b, Unit by, Unit t, WeaponSpec w, int hitBase)
        {
            return Ours(by, new Pull(AttackRules.AllySwing, -1, null, t, by.Pos, false, false, new Swing(w, w.Damage, w.BleedPct, 0, false, false, false)), null, hitBase - b.Cfg.MeleeHit, 100, 0);
        }


        internal static AttackSpec AllyBeam(Battle b, Unit by, Unit t, Pos from, int dmg, int pct, int wear)
        {
            return Sure(b, AttackRules.AllyBeam, by, t, from, new SureHit(dmg, WeaponClass.Gun, HitFrom.Gun, true, wear), pct);
        }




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
            var g = new Swing(w, w.Damage, Brittle.BleedPct(w, light), 0, light, power, pushes);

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
        internal static AttackSpec Shelf(Battle b, Unit by, Unit t, Topple how) { return Sure(b, AttackRules.Shelf, by, t, t.Pos, new SureHit(how.Pain, how.Stun, -1)); }

        internal static AttackSpec RamCrash(Battle b, Unit by, Unit t, WeaponSpec w, int dmgPct)
        {
            return Sure(b, AttackRules.RamCrash, by, t, by.Pos, new SureHit(DamageLine.Melee(b, by, t, w, false, false, dmgPct), w));
        }
        internal static AttackSpec Popper(Battle b, Unit by, Unit t) { return Sure(b, AttackRules.Popper, by, t, t.Pos, new SureHit(0, b.Cfg.PopperStun, -1)); }

        internal static AttackSpec Cane(Battle b, Unit by, Unit t) { return Sure(b, AttackRules.Popper, by, t, t.Pos, new SureHit(0, b.Cfg.CaneStun, -1)); }

        internal static AttackSpec LinkPass(Battle b, Unit by, Unit t, Pos from, int dmg) { return Sure(b, AttackRules.LinkPass, by, t, from, new SureHit(dmg, WeaponClass.Blade, HitFrom.Melee, false, 0)); }
        internal static AttackSpec Pour(Battle b, Unit by, Unit t) { return Sure(b, AttackRules.Pour, by, t, by.Pos, new SureHit(b.Cfg.AlcoholPourPain, 0, -1)); }

        internal static AttackSpec FoeTrap(Battle b, Unit t, Trap trap) { return Sure(b, AttackRules.FoeTrap, null, t, trap.Pos, new SureHit(Battle.FoeTrapPain, 0, -1)); }

        internal static AttackSpec FoeAche(Battle b, Unit by, Unit t, int pain) { return Sure(b, AttackRules.FoeCardAche, by, t, t.Pos, new SureHit(pain, 0, -1)); }

        internal static AttackSpec Pool(Battle b, Unit t, Pos at, int dmg, int dmgPct, bool quiet = false) { return Sure(b, AttackRules.FoeHoleBite, null, t, at, new SureHit(dmg, WeaponClass.Blunt, HitFrom.Mod, true, 0, quiet), dmgPct); }
        internal static AttackSpec PoolPain(Battle b, Unit t, Pos at, int pain, bool bleeds = false) { return Sure(b, AttackRules.FoeCardAche, null, t, at, new SureHit(pain, 0, -1, bleeds)); }
        internal static AttackSpec Trap(Battle b, Unit whose, Unit t, Trap trap) { return new AttackSpec(null, whose, new Pull(AttackRules.Trap, t, trap.Pos, new SureHit(Math.Max(1, t.Hp), WeaponClass.Blunt, HitFrom.Melee, false, 0)), null, 0, 100, false, 0); }


        internal static AttackSpec HoleBite(Battle b, Unit t, Pos hole)
        {
            return Sure(b, AttackRules.FoeHoleBite, null, t, hole, new SureHit(b.Cfg.RatBiteDamage, WeaponClass.Blade, HitFrom.Hole, false, 0), t.IsAlly ? b.EnemyDamagePct : 100);
        }


        internal static AttackSpec Flash(Battle b, Unit by, Pos c, Unit t, int turns)
        {
            return Sure(b, AttackRules.Flash, by, t, c, new SureHit(0, t.IsAlly ? b.Cfg.EnemyFlashStunPlayer : turns > 0 ? turns : b.Cfg.FlashStunTurns, -1));
        }

        private static AttackSpec Sure(Battle b, AttackRule r, Unit by, Unit t, Pos origin, SureHit h, int dmgPct = 100) { return Foes(by, new Pull(r, t, origin, h), null, 0, dmgPct, false); }







        internal static AttackSpec FoeShoot(Battle b, Unit by, Unit t, Pos origin, int shots, bool sure)
        {
            Pos aim = t.Pos;
            string why;
            if (shots <= 0 && by.UnderLoaded > 0 && Battle.EnemyShootsOnce(by) && b.GrenadeReach(by.Pos, aim, Battle.EnemyUnderKind, out why)) return FoeGrenade(b, by, t, true, origin, aim);
            bool main = Battle.CanFire(by.Gun);
            return Foes(by, FoeGun(b, by, t, main ? by.Gun : by.Gun2, origin, aim, shots), main && by.Gun2 != null ? new SecondPull(1, by.Gun2, null, aim, shots) : null, 0, b.HardShotPct(by), sure);
        }


        internal static AttackSpec FoeBlast(Battle b, Unit by, Unit t, Pos origin, Pos aim, int shots) { return Foes(by, FoeGun(b, by, t, by.Gun, origin, aim, shots, true), null, 0, b.HardShotPct(by), false); }


        internal static AttackSpec FoeGrenade(Battle b, Unit by, Unit t, bool under, Pos origin, Pos aim)
        {
            return Foes(by, new Pull(under ? AttackRules.FoeGrenadeUnder : AttackRules.FoeGrenade, 0, by.Gun, t, aim, origin, null, null, 1, FireMode.Burst, false, false, 0), null, 0, 100, false);
        }


        private static Unit Lead(Battle b, Unit by, bool heroIn) { return heroIn ? b.Hero : b.TargetFor(by); }


        internal static AttackSpec FoeSpray(Battle b, Unit by, List<Unit> who, Pos aim, int shots)
        {
            return Foes(by, new Pull(AttackRules.FoeSpray, 0, by.Gun, Lead(b, by, who.Exists(b.IsYou)), aim, by.Pos, null, who, Math.Min(shots, by.Gun.Loaded), FireMode.Burst, false, false, 0), null, 0, 100, false);
        }


        internal static AttackSpec FoeSlug(Battle b, Unit by, List<Pos> line)
        {
            var who = new List<Unit>();
            foreach (Pos q in line) { Unit t = b.UnitAt(q); if (t != null && t != by && !t.Down) who.Add(t); }
            return Foes(by, new Pull(AttackRules.FoeSlug, 0, by.Gun, Lead(b, by, who.Exists(b.IsYou)), line[line.Count - 1], by.Pos, null, who, 1, FireMode.Burst, false, false, 0), null, 0, Battle.DoubleShotPct, false);
        }


        internal static AttackSpec FoeBand(Battle b, Unit by, BandPlan plan, Pos aim)
        {
            return Foes(by, new Pull(AttackRules.FoeBand, 0, by.Gun, Lead(b, by, plan.Fed.Contains(b.Hero.Pos)), aim, by.Pos, plan, null, plan.Total, FireMode.Burst, false, false, (int)CardKind.GunBand), null, 0, 100, false);
        }


        private static Pull FoeGun(Battle b, Unit by, Unit t, HeldItem g, Pos origin, Pos aim, int shots, bool locked = false)
        {
            WeaponSpec w = g.Weapon;
            bool single = shots <= 0 && !w.Shotgun && !w.Grenade && b.EnemyWantsSingle(by, g, by.Pos, t.Pos, t);
            int n = Battle.FoeShots(w, shots, single, g.Loaded);
            return new Pull(AttackRules.ForFoeGun(w, locked), g == by.Gun2 ? 1 : 0, g, t, aim, origin, null, null, n, FireMode.Burst, false, false, 0);
        }

        private static Pull AtUnit(Battle b, Unit by, int hand, Unit t, GunUse use, bool own = false) { return OfGun(b, by, hand, t, t.Pos, use, own); }

        private static Pull OfGun(Battle b, Unit by, int hand, Unit t, Pos aim, GunUse use, bool own = false)
        {
            WeaponSpec w = by.Hands[hand].Weapon;

            FireModeDef mode = b.ModeOf(w);
            FireModeDef auto = own ? null : b.AutoOf(mode);
            return GunPull(b, by, hand, by.Hands[hand], t, aim, AttackRules.ForGun(w, use), auto != null ? auto.Mode : mode.Mode);
        }


        internal static Pull Again(Battle b, Unit by, Pull first, Unit t, Pos aim)
        {
            return GunPull(b, by, first.Hand, first.Held, t, aim, first.Line == null ? first.Rule : AttackRules.ForGun(first.Held.Weapon, GunUse.Plain), first.Mode);
        }

        private static Pull GunPull(Battle b, Unit by, int hand, HeldItem held, Unit t, Pos aim, AttackRule row, FireMode mode)
        {
            WeaponSpec w = held.Weapon;
            return new Pull(row, hand, held, t, aim, b.ShotOrigin(by, by.Pos, aim), null, null,
                b.ShotsNow(by, held, b.ModeDef(mode), held.Loaded, row.Turn == TurnUse.Own ? t : null), mode, w.FiresGrenade ? b.AimedWith(by, hand) : b.AimedAt(by, hand, t), t != null && b.RangedSneak(by, w, t), 0);
        }
    }
}
