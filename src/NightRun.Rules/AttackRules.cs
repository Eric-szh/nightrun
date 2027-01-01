using System.Collections.Generic;

namespace NightRun.Rules
{


















    internal enum AttackShape { Bullets, Pellets, Barrels, Runaway, Line, Spray, Slug, Shell, UnderShell, Landing, Melee, HandBlade, Zap, Thorn, Sure }

    internal enum JamRoll { Once, PerBarrel, Never }

    internal enum JamThen { Stops, ByGun, ByGunOrRunaway, FewerBarrels }

    internal enum JamShot { First, Rolled }

    internal enum ChamberUse { Cycles, MarksFull, Skips }

    internal enum AmmoUse { AllAtOnce, PerBlast }

    internal enum WearWhen { After, BeforeLanding, Never }

    internal enum RecoilWhen { AfterIfFits, AfterAlways, BeforeAlways, Never }

    internal enum RecoilPull { Planned, Fired }
    internal enum CaseWhen { After, Before, Never }

    internal enum KickUse { Settles, SettlesEarly, Never }

    internal enum HitRoll { Ledger, Plain, Spread, Never }

    internal enum CritWhen { PerTarget, Never }

    internal enum ShieldUse { Honors, FoeHonors, Ignores }

    internal enum LastRoundUse { Honors, Ignores }
    internal enum PartDamage { Honors, Ignores }
    internal enum PartWound { Honors, Ignores }

    internal enum HoldShout { IfMany, Always, Never }

    internal enum HoldClear { Holds, IfMany, Never }

    internal enum SuppressBy { HitsAndGrazes, HitsOnly, LayerPerRound, LayersOrAp, Never }

    internal enum AngerWhen { AfterAll, AtOnce, ByCaller, Never }

    internal enum AimUse { MayKeepOne, MayKeepOneSpareOther, Clears, ClearsKeepsLock, Untouched }

    internal enum HitStats { BulletsHit, BulletsHitOnFoes, StrayHits, EnemyHitsOnUs, MeleeHits, None }
    internal enum CalibrateUse { Marks, Never }

    internal enum TurnUse { Own, Reaction }

    internal enum PullEvent { None, DualShot }

    internal enum WhenDown { KeepsFiring, LetsGo, StopsFiring, SkipsHim, SkipsHimOrOver }

    internal enum PartsBurst { Planned, Fired }

    internal enum ShotRoundUse { Always, Never }

    internal enum NoteFoe { All, Never }

    internal enum RangeRefill { Refills, Never }

    internal enum GuardWhen { InDamage, AfterRounding }

    internal enum Interrupt { KnifeAndWatch, Knife, Never }

    internal enum VoidEvent { Says, IfCantFire, Never }




    internal enum MissAnger { All, AllButHostile, Never }

    internal enum BleedRoll { IfAny, Never }

    internal enum ArmWound { Weakens, Ignores }

    internal enum SweepUse { Never, ByCard }

    internal enum ThornUse { Fires, Never }

    internal enum CounterUse { Fires, Never }

    internal enum RiposteUse { Fires, Never }


    internal sealed class SwingRule
    {
        internal readonly MissAnger Miss;
        internal readonly BleedRoll Bleed;
        internal readonly ArmWound Wound;
        internal readonly SweepUse Sweep;
        internal readonly ThornUse Thorn;
        internal readonly CounterUse Counter;
        internal readonly RiposteUse Riposte;
        internal SwingRule(MissAnger miss, BleedRoll bleed, ArmWound wound, ThornUse thorn, CounterUse counter, RiposteUse riposte, SweepUse sweep)
        {
            Miss = miss; Bleed = bleed; Wound = wound; Thorn = thorn; Counter = counter; Riposte = riposte; Sweep = sweep;
        }
    }




    internal enum ArmorUse { Cuts, Ignores }

    internal enum HeavyPain { Halves, Ignores }

    internal enum PainScale { Discounts, Never }

    internal enum PeakPain { Records, Never }

    internal enum PainEvent { Crashed, CrashedIfFelt, Poured, Arced, Ached, Never }

    internal enum PainMark { HurtByPlayer, Attacked, Never }

    internal enum StunHow { Flash, Slam, Never }


    internal sealed class SureRule
    {
        internal readonly ArmorUse Armor;
        internal readonly HeavyPain Heavy;
        internal readonly PainScale Scale;
        internal readonly PeakPain Peak;
        internal readonly PainEvent Event;
        internal readonly PainMark Mark;
        internal readonly StunHow Stun;
        internal SureRule(ArmorUse armor, HeavyPain heavy, PainScale scale, PeakPain peak, PainEvent ev, PainMark mark, StunHow stun)
        {
            Armor = armor; Heavy = heavy; Scale = scale; Peak = peak; Event = ev; Mark = mark; Stun = stun;
        }
    }


    internal sealed class AttackRule
    {
        internal readonly string Name;
        internal readonly AttackShape Shape;
        internal readonly JamRoll Jam;
        internal readonly JamThen JamThen;
        internal readonly JamShot JamShot;
        internal readonly ChamberUse Chamber;
        internal readonly WearWhen Wear;
        internal readonly RecoilWhen Recoil;
        internal readonly RecoilPull RecoilPull;
        internal readonly CaseWhen Case;
        internal readonly KickUse Kick;
        internal readonly HitRoll HitRoll;
        internal readonly CritWhen Crit;
        internal readonly ShieldUse Shield;
        internal readonly LastRoundUse LastRound;
        internal readonly PartDamage PartDamage;
        internal readonly PartWound PartWound;
        internal readonly HoldShout Hold;
        internal readonly HoldClear HoldClear;
        internal readonly SuppressBy Suppress;
        internal readonly AngerWhen Anger;
        internal readonly AimUse Aim;
        internal readonly HitStats HitStats;
        internal readonly CalibrateUse Calibrate;
        internal readonly TurnUse Turn;
        internal readonly PullEvent Announce;
        internal readonly AmmoUse Ammo;
        internal readonly WhenDown WhenDown;
        internal readonly PartsBurst PartsBurst;
        internal readonly ShotRoundUse ShotRound;
        internal readonly NoteFoe NoteFoe;
        internal readonly RangeRefill Refill;
        internal readonly GuardWhen Guard;
        internal readonly Interrupt Interrupt;
        internal readonly VoidEvent Void;

        internal readonly SwingRule Swing;

        internal readonly SureRule Sure;

        internal AttackRule(string name, AttackShape shape, JamRoll jam, JamThen jamThen, JamShot jamShot, ChamberUse chamber,
            WearWhen wear, RecoilWhen recoil, RecoilPull recoilPull, CaseWhen cases, KickUse kick,
            HitRoll hitRoll, CritWhen crit, ShieldUse shield, LastRoundUse lastRound, PartDamage partDamage, PartWound partWound,
            HoldShout hold, HoldClear holdClear, SuppressBy suppress, AngerWhen anger, AimUse aim, HitStats hitStats, CalibrateUse calibrate, TurnUse turn, PullEvent announce,
            AmmoUse ammo, WhenDown whenDown, PartsBurst partsBurst, ShotRoundUse shotRound, NoteFoe noteFoe, RangeRefill refill, GuardWhen guard,
            Interrupt interrupt, VoidEvent voids, SwingRule swing, SureRule sure)
        {
            Name = name; Shape = shape; Jam = jam; JamThen = jamThen; JamShot = jamShot; Chamber = chamber;
            Wear = wear; Recoil = recoil; RecoilPull = recoilPull; Case = cases; Kick = kick;
            HitRoll = hitRoll; Crit = crit; Shield = shield; LastRound = lastRound; PartDamage = partDamage; PartWound = partWound;
            Hold = hold; HoldClear = holdClear; Suppress = suppress; Anger = anger; Aim = aim; HitStats = hitStats; Calibrate = calibrate; Turn = turn; Announce = announce;
            Ammo = ammo; WhenDown = whenDown; PartsBurst = partsBurst; ShotRound = shotRound; NoteFoe = noteFoe; Refill = refill; Guard = guard; Interrupt = interrupt; Void = voids; Swing = swing; Sure = sure;
            AttackRules.All.Add(this);
        }


        internal AttackRule With(string name, KickUse? kick = null, AimUse? aim = null, TurnUse? turn = null, PullEvent? announce = null, Interrupt? interrupt = null, VoidEvent? voids = null)
        {
            return new AttackRule(name, Shape, Jam, JamThen, JamShot, Chamber, Wear, Recoil, RecoilPull, Case, kick ?? Kick,
                HitRoll, Crit, Shield, LastRound, PartDamage, PartWound, Hold, HoldClear, Suppress, Anger, aim ?? Aim, HitStats, Calibrate, turn ?? Turn, announce ?? Announce,
                Ammo, WhenDown, PartsBurst, ShotRound, NoteFoe, Refill, Guard, interrupt ?? Interrupt, voids ?? Void, Swing, Sure);
        }
    }


    internal enum GunUse { Plain, VolleyFirst, VolleySecond, Watch }


    internal static class AttackRules
    {

        internal static readonly List<AttackRule> All = new List<AttackRule>();




        internal static readonly AttackRule Gun = new AttackRule("Gun", AttackShape.Bullets,
            JamRoll.Once, JamThen.ByGunOrRunaway, JamShot.Rolled, ChamberUse.Cycles,
            WearWhen.After, RecoilWhen.AfterIfFits, RecoilPull.Planned, CaseWhen.After, KickUse.Settles,
            HitRoll.Ledger, CritWhen.PerTarget, ShieldUse.Honors, LastRoundUse.Honors, PartDamage.Honors, PartWound.Honors,
            HoldShout.IfMany, HoldClear.Holds, SuppressBy.HitsAndGrazes, AngerWhen.AfterAll, AimUse.MayKeepOne, HitStats.BulletsHit, CalibrateUse.Marks, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);


        internal static readonly AttackRule Pellets = new AttackRule("Pellets", AttackShape.Pellets,
            JamRoll.Once, JamThen.Stops, JamShot.First, ChamberUse.Cycles,
            WearWhen.After, RecoilWhen.AfterIfFits, RecoilPull.Planned, CaseWhen.After, KickUse.Settles,
            HitRoll.Never, CritWhen.PerTarget, ShieldUse.Honors, LastRoundUse.Ignores, PartDamage.Ignores, PartWound.Ignores,
            HoldShout.Never, HoldClear.Never, SuppressBy.Never, AngerWhen.AtOnce, AimUse.MayKeepOne, HitStats.BulletsHit, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);


        internal static readonly AttackRule Barrels = new AttackRule("Barrels", AttackShape.Barrels,
            JamRoll.PerBarrel, JamThen.FewerBarrels, JamShot.First, ChamberUse.Cycles,
            WearWhen.After, RecoilWhen.AfterIfFits, RecoilPull.Planned, CaseWhen.After, KickUse.Settles,
            HitRoll.Never, CritWhen.PerTarget, ShieldUse.Honors, LastRoundUse.Ignores, PartDamage.Ignores, PartWound.Ignores,
            HoldShout.IfMany, HoldClear.IfMany, SuppressBy.Never, AngerWhen.AtOnce, AimUse.MayKeepOne, HitStats.BulletsHit, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.LetsGo, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);


        internal static readonly AttackRule Runaway = new AttackRule("Runaway", AttackShape.Runaway,
            JamRoll.Never, JamThen.Stops, JamShot.First, ChamberUse.Cycles,
            WearWhen.After, RecoilWhen.AfterIfFits, RecoilPull.Fired, CaseWhen.After, KickUse.Settles,
            HitRoll.Spread, CritWhen.PerTarget, ShieldUse.Ignores, LastRoundUse.Ignores, PartDamage.Honors, PartWound.Honors,
            HoldShout.Always, HoldClear.Holds, SuppressBy.HitsOnly, AngerWhen.AtOnce, AimUse.MayKeepOne, HitStats.BulletsHit, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);


        internal static readonly AttackRule Band = new AttackRule("Band", AttackShape.Line,
            JamRoll.Once, JamThen.ByGun, JamShot.Rolled, ChamberUse.Skips,
            WearWhen.After, RecoilWhen.BeforeAlways, RecoilPull.Fired, CaseWhen.Before, KickUse.Never,
            HitRoll.Ledger, CritWhen.PerTarget, ShieldUse.Ignores, LastRoundUse.Ignores, PartDamage.Honors, PartWound.Honors,
            HoldShout.Always, HoldClear.Holds, SuppressBy.LayerPerRound, AngerWhen.AfterAll, AimUse.Clears, HitStats.BulletsHitOnFoes, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.SkipsHim, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);


        internal static readonly AttackRule AllyShot = new AttackRule("AllyShot", AttackShape.Bullets,
            JamRoll.Never, JamThen.Stops, JamShot.First, ChamberUse.Skips,
            WearWhen.Never, RecoilWhen.Never, RecoilPull.Planned, CaseWhen.Never, KickUse.Never,
            HitRoll.Ledger, CritWhen.Never, ShieldUse.Honors, LastRoundUse.Ignores, PartDamage.Ignores, PartWound.Ignores,
            HoldShout.IfMany, HoldClear.Holds, SuppressBy.HitsAndGrazes, AngerWhen.AfterAll, AimUse.Untouched, HitStats.BulletsHit, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);


        internal static readonly AttackRule Grenade = new AttackRule("Grenade", AttackShape.Shell,
            JamRoll.Once, JamThen.Stops, JamShot.First, ChamberUse.Skips,
            WearWhen.BeforeLanding, RecoilWhen.Never, RecoilPull.Planned, CaseWhen.Never, KickUse.Never,
            HitRoll.Never, CritWhen.Never, ShieldUse.Ignores, LastRoundUse.Ignores, PartDamage.Ignores, PartWound.Ignores,
            HoldShout.Never, HoldClear.Holds, SuppressBy.Never, AngerWhen.AfterAll, AimUse.ClearsKeepsLock, HitStats.BulletsHitOnFoes, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);


        internal static readonly AttackRule GrenadeUnder = new AttackRule("GrenadeUnder", AttackShape.UnderShell,
            JamRoll.Never, JamThen.Stops, JamShot.First, ChamberUse.Skips,
            WearWhen.Never, RecoilWhen.Never, RecoilPull.Planned, CaseWhen.Never, KickUse.Never,
            HitRoll.Never, CritWhen.Never, ShieldUse.Ignores, LastRoundUse.Ignores, PartDamage.Ignores, PartWound.Ignores,
            HoldShout.Never, HoldClear.Holds, SuppressBy.Never, AngerWhen.AfterAll, AimUse.ClearsKeepsLock, HitStats.BulletsHitOnFoes, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
            AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, GuardWhen.AfterRounding, Interrupt.Never, VoidEvent.Never, null, null);




        internal static readonly AttackRule FoeGun = Foe("FoeGun", AttackShape.Bullets, JamRoll.Once, JamThen.ByGun, JamShot.Rolled, ChamberUse.MarksFull,
            AmmoUse.AllAtOnce, WearWhen.After, RecoilWhen.AfterAlways, RecoilPull.Planned, KickUse.Settles,
            HitRoll.Ledger, CritWhen.PerTarget, LastRoundUse.Honors, WhenDown.KeepsFiring, SuppressBy.Never,
            ShotRoundUse.Always, NoteFoe.All, RangeRefill.Refills, Interrupt.KnifeAndWatch, VoidEvent.Never);


        internal static readonly AttackRule FoePellets = FoeShotgun("FoePellets", AttackShape.Pellets, JamRoll.Once, JamThen.Stops, WhenDown.StopsFiring);

        internal static readonly AttackRule FoeDrumPellets = FoeShotgun("FoeDrumPellets", AttackShape.Pellets, JamRoll.Once, JamThen.FewerBarrels, WhenDown.StopsFiring);

        internal static readonly AttackRule FoeBarrels = FoeShotgun("FoeBarrels", AttackShape.Barrels, JamRoll.PerBarrel, JamThen.FewerBarrels, WhenDown.KeepsFiring);

        private static AttackRule FoeShotgun(string name, AttackShape shape, JamRoll jam, JamThen then, WhenDown whenDown)
        {
            return Foe(name, shape, jam, then, JamShot.First, ChamberUse.Skips,
                AmmoUse.PerBlast, WearWhen.After, RecoilWhen.Never, RecoilPull.Fired, KickUse.Settles,
                HitRoll.Never, CritWhen.PerTarget, LastRoundUse.Ignores, whenDown, SuppressBy.Never,
                ShotRoundUse.Always, NoteFoe.All, RangeRefill.Refills, Interrupt.KnifeAndWatch, VoidEvent.Never);
        }


        private static readonly AttackRule FoePelletsAt = Locked(FoePellets), FoeDrumPelletsAt = Locked(FoeDrumPellets), FoeBarrelsAt = Locked(FoeBarrels);

        private static AttackRule Locked(AttackRule r) { return r.With(r.Name + "At", interrupt: Interrupt.Knife, voids: VoidEvent.Says); }


        internal static AttackRule ForFoeGun(WeaponSpec w, bool locked)
        {
            if (w == null) return locked ? FoePelletsAt : FoeGun;
            if (w.Grenade) return FoeGrenade;
            if (!w.Shotgun) return FoeGun;
            if (w.Barrels > 0) return locked ? FoeBarrelsAt : FoeBarrels;
            if (w.RevolverFeed) return locked ? FoeDrumPelletsAt : FoeDrumPellets;
            return locked ? FoePelletsAt : FoePellets;
        }





        internal static AttackRule ForFoeCard(CardKind card, WeaponSpec w, bool locked)
        {
            if (card == CardKind.Spray || card == CardKind.MercClear) return FoeSpray;
            return ForFoeGun(w, locked);
        }


        internal static readonly AttackRule FoeSpray = Foe("FoeSpray", AttackShape.Spray, JamRoll.Once, JamThen.ByGun, JamShot.Rolled, ChamberUse.Skips,
            AmmoUse.AllAtOnce, WearWhen.After, RecoilWhen.AfterAlways, RecoilPull.Planned, KickUse.Settles,
            HitRoll.Ledger, CritWhen.PerTarget, LastRoundUse.Ignores, WhenDown.SkipsHimOrOver, SuppressBy.Never,
            ShotRoundUse.Always, NoteFoe.All, RangeRefill.Never, Interrupt.Never, VoidEvent.IfCantFire);


        internal static readonly AttackRule FoeSlug = Foe("FoeSlug", AttackShape.Slug, JamRoll.Once, JamThen.Stops, JamShot.First, ChamberUse.Skips,
            AmmoUse.AllAtOnce, WearWhen.After, RecoilWhen.Never, RecoilPull.Fired, KickUse.SettlesEarly,
            HitRoll.Ledger, CritWhen.PerTarget, LastRoundUse.Ignores, WhenDown.SkipsHimOrOver, SuppressBy.Never,
            ShotRoundUse.Always, NoteFoe.All, RangeRefill.Refills, Interrupt.Knife, VoidEvent.Says);


        internal static readonly AttackRule FoeBand = Foe("FoeBand", AttackShape.Line, JamRoll.Once, JamThen.ByGun, JamShot.Rolled, ChamberUse.MarksFull,
            AmmoUse.AllAtOnce, WearWhen.After, RecoilWhen.AfterAlways, RecoilPull.Fired, KickUse.Settles,
            HitRoll.Ledger, CritWhen.PerTarget, LastRoundUse.Ignores, WhenDown.SkipsHimOrOver, SuppressBy.LayersOrAp,
            ShotRoundUse.Always, NoteFoe.All, RangeRefill.Refills, Interrupt.KnifeAndWatch, VoidEvent.IfCantFire);


        internal static readonly AttackRule FoeGrenade = Foe("FoeGrenade", AttackShape.Shell, JamRoll.Once, JamThen.Stops, JamShot.First, ChamberUse.Skips,
            AmmoUse.AllAtOnce, WearWhen.BeforeLanding, RecoilWhen.Never, RecoilPull.Fired, KickUse.Settles,
            HitRoll.Never, CritWhen.Never, LastRoundUse.Ignores, WhenDown.KeepsFiring, SuppressBy.Never,
            ShotRoundUse.Always, NoteFoe.All, RangeRefill.Refills, Interrupt.KnifeAndWatch, VoidEvent.Never);


        internal static readonly AttackRule FoeGrenadeUnder = Foe("FoeGrenadeUnder", AttackShape.UnderShell, JamRoll.Never, JamThen.Stops, JamShot.First, ChamberUse.Skips,
            AmmoUse.AllAtOnce, WearWhen.Never, RecoilWhen.Never, RecoilPull.Fired, KickUse.Never,
            HitRoll.Never, CritWhen.Never, LastRoundUse.Ignores, WhenDown.KeepsFiring, SuppressBy.Never,
            ShotRoundUse.Always, NoteFoe.All, RangeRefill.Never, Interrupt.KnifeAndWatch, VoidEvent.Never);


        private static AttackRule Foe(string name, AttackShape shape, JamRoll jam, JamThen then, JamShot jamShot, ChamberUse chamber,
            AmmoUse ammo, WearWhen wear, RecoilWhen recoil, RecoilPull recoilPull, KickUse kick,
            HitRoll hitRoll, CritWhen crit, LastRoundUse lastRound, WhenDown whenDown, SuppressBy suppress,
            ShotRoundUse shotRound, NoteFoe noteFoe, RangeRefill refill, Interrupt interrupt, VoidEvent voids)
        {
            return new AttackRule(name, shape, jam, then, jamShot, chamber, wear, recoil, recoilPull, CaseWhen.Never, kick,
                hitRoll, crit, shape == AttackShape.Shell || shape == AttackShape.UnderShell ? ShieldUse.Ignores : ShieldUse.FoeHonors, lastRound, PartDamage.Ignores, PartWound.Ignores,
                HoldShout.Never, HoldClear.Never, suppress, AngerWhen.Never, AimUse.Untouched, HitStats.EnemyHitsOnUs, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
                ammo, whenDown, PartsBurst.Fired, shotRound, noteFoe, refill, GuardWhen.InDamage, interrupt, voids, null, null);
        }




        internal static readonly AttackRule ShieldHit = Landing("ShieldHit", CritWhen.PerTarget, LastRoundUse.Honors, SuppressBy.HitsAndGrazes, AngerWhen.AfterAll, HitStats.BulletsHit, CalibrateUse.Marks, GuardWhen.AfterRounding, HoldClear.Never);

        internal static readonly AttackRule FoeShieldHit = Landing("FoeShieldHit", CritWhen.PerTarget, LastRoundUse.Honors, SuppressBy.Never, AngerWhen.Never, HitStats.EnemyHitsOnUs, CalibrateUse.Never, GuardWhen.InDamage, HoldClear.Never);

        internal static AttackRule TakenRow(AttackRule r) { return r.Shield == ShieldUse.FoeHonors ? FoeShieldHit : ShieldHit; }

        internal static readonly AttackRule StrayHit = Landing("StrayHit", CritWhen.Never, LastRoundUse.Ignores, SuppressBy.HitsOnly, AngerWhen.AtOnce, HitStats.StrayHits, CalibrateUse.Never, GuardWhen.AfterRounding, HoldClear.Never);

        internal static readonly AttackRule FoeStrayHit = Landing("FoeStrayHit", CritWhen.Never, LastRoundUse.Ignores, SuppressBy.Never, AngerWhen.Never, HitStats.EnemyHitsOnUs, CalibrateUse.Never, GuardWhen.InDamage, HoldClear.Never);

        internal static readonly AttackRule PierceHit = Landing("PierceHit", CritWhen.Never, LastRoundUse.Ignores, SuppressBy.HitsOnly, AngerWhen.AtOnce, HitStats.None, CalibrateUse.Never, GuardWhen.AfterRounding, HoldClear.Never);

        internal static readonly AttackRule FoePierceHit = Landing("FoePierceHit", CritWhen.Never, LastRoundUse.Ignores, SuppressBy.Never, AngerWhen.Never, HitStats.EnemyHitsOnUs, CalibrateUse.Never, GuardWhen.InDamage, HoldClear.Never);

        internal static readonly AttackRule Thrown = Landing("Thrown", CritWhen.Never, LastRoundUse.Ignores, SuppressBy.Never, AngerWhen.AfterAll, HitStats.None, CalibrateUse.Never, GuardWhen.AfterRounding, HoldClear.Holds);

        internal static readonly AttackRule FoeThrown = Landing("FoeThrown", CritWhen.Never, LastRoundUse.Ignores, SuppressBy.Never, AngerWhen.Never, HitStats.None, CalibrateUse.Never, GuardWhen.AfterRounding, HoldClear.Never);


        private static AttackRule Landing(string name, CritWhen crit, LastRoundUse lastRound, SuppressBy suppress, AngerWhen anger, HitStats stats, CalibrateUse calibrate, GuardWhen guard, HoldClear clear)
        {
            return new AttackRule(name, AttackShape.Landing, JamRoll.Never, JamThen.Stops, JamShot.First, ChamberUse.Skips,
                WearWhen.Never, RecoilWhen.Never, RecoilPull.Planned, CaseWhen.Never, KickUse.Never,
                HitRoll.Never, crit, ShieldUse.Ignores, lastRound, PartDamage.Ignores, PartWound.Ignores,
                HoldShout.Never, clear, suppress, anger, AimUse.Untouched, stats, calibrate, TurnUse.Own, PullEvent.None,
                AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, NoteFoe.Never, RangeRefill.Never, guard, Interrupt.Never, VoidEvent.Never, null, null);
        }




        internal static readonly AttackRule Melee = Bare("Melee", AttackShape.Melee, HitRoll.Ledger, CritWhen.PerTarget, AngerWhen.AtOnce, AimUse.ClearsKeepsLock, HitStats.MeleeHits, NoteFoe.Never, GuardWhen.AfterRounding, Interrupt.Never,
            new SwingRule(MissAnger.AllButHostile, BleedRoll.IfAny, ArmWound.Ignores, ThornUse.Never, CounterUse.Never, RiposteUse.Fires, SweepUse.Never), null);

        internal static readonly AttackRule MeleeReaction = Melee.With("MeleeReaction", aim: AimUse.Untouched, turn: TurnUse.Reaction);

        internal static readonly AttackRule AllySwing = Bare("AllySwing", AttackShape.Melee, HitRoll.Ledger, CritWhen.Never, AngerWhen.AtOnce, AimUse.Untouched, HitStats.MeleeHits, NoteFoe.Never, GuardWhen.AfterRounding, Interrupt.Never,
            new SwingRule(MissAnger.AllButHostile, BleedRoll.IfAny, ArmWound.Ignores, ThornUse.Never, CounterUse.Never, RiposteUse.Fires, SweepUse.Never), null);

        internal static readonly AttackRule BladeSecond = Bare("BladeSecond", AttackShape.HandBlade, HitRoll.Ledger, CritWhen.Never, AngerWhen.AtOnce, AimUse.Untouched, HitStats.None, NoteFoe.Never, GuardWhen.AfterRounding, Interrupt.Never,
            new SwingRule(MissAnger.Never, BleedRoll.IfAny, ArmWound.Ignores, ThornUse.Never, CounterUse.Never, RiposteUse.Never, SweepUse.Never), null);

        internal static readonly AttackRule Cut = Bare("Cut", AttackShape.HandBlade, HitRoll.Never, CritWhen.Never, AngerWhen.Never, AimUse.Untouched, HitStats.None, NoteFoe.Never, GuardWhen.AfterRounding, Interrupt.Never,
            new SwingRule(MissAnger.Never, BleedRoll.IfAny, ArmWound.Ignores, ThornUse.Never, CounterUse.Never, RiposteUse.Never, SweepUse.Never), null);

        internal static readonly AttackRule HandShot = Bare("HandShot", AttackShape.HandBlade, HitRoll.Ledger, CritWhen.PerTarget, AngerWhen.AtOnce, AimUse.Untouched, HitStats.None, NoteFoe.Never, GuardWhen.AfterRounding, Interrupt.Never,
            new SwingRule(MissAnger.AllButHostile, BleedRoll.IfAny, ArmWound.Ignores, ThornUse.Never, CounterUse.Never, RiposteUse.Never, SweepUse.Never), null);

        internal static readonly AttackRule Zap = Bare("Zap", AttackShape.Zap, HitRoll.Plain, CritWhen.PerTarget, AngerWhen.AtOnce, AimUse.Untouched, HitStats.None, NoteFoe.Never, GuardWhen.AfterRounding, Interrupt.Never,
            new SwingRule(MissAnger.All, BleedRoll.Never, ArmWound.Ignores, ThornUse.Never, CounterUse.Never, RiposteUse.Never, SweepUse.Never), null);

        internal static readonly AttackRule Thorn = Bare("Thorn", AttackShape.Thorn, HitRoll.Never, CritWhen.Never, AngerWhen.Never, AimUse.Untouched, HitStats.None, NoteFoe.Never, GuardWhen.AfterRounding, Interrupt.Never,
            new SwingRule(MissAnger.Never, BleedRoll.IfAny, ArmWound.Ignores, ThornUse.Never, CounterUse.Never, RiposteUse.Never, SweepUse.Never), null);


        internal static readonly AttackRule FoeMelee = FoeSwung("FoeMelee", CritWhen.PerTarget, BleedRoll.IfAny, ArmWound.Weakens, ThornUse.Fires, Interrupt.KnifeAndWatch, null, SweepUse.ByCard);

        internal static readonly AttackRule FoeKnife = FoeSwung("FoeKnife", CritWhen.PerTarget, BleedRoll.IfAny, ArmWound.Weakens, ThornUse.Fires, Interrupt.Never, null);

        internal static readonly AttackRule FoeButt = FoeSwung("FoeButt", CritWhen.PerTarget, BleedRoll.Never, ArmWound.Weakens, ThornUse.Fires, Interrupt.Never,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Records, PainEvent.CrashedIfFelt, PainMark.Never, StunHow.Never));

        private static AttackRule FoeSwung(string name, CritWhen crit, BleedRoll bleed, ArmWound wound, ThornUse thorn, Interrupt interrupt, SureRule extra, SweepUse sweep = SweepUse.Never)
        {
            return Bare(name, AttackShape.Melee, HitRoll.Ledger, crit, AngerWhen.Never, AimUse.Untouched, HitStats.EnemyHitsOnUs, NoteFoe.All, GuardWhen.InDamage, interrupt,
                new SwingRule(MissAnger.Never, bleed, wound, thorn, CounterUse.Fires, RiposteUse.Never, sweep), extra);
        }


        private static AttackRule Bare(string name, AttackShape shape, HitRoll roll, CritWhen crit, AngerWhen anger, AimUse aim, HitStats stats, NoteFoe noteFoe, GuardWhen guard, Interrupt interrupt, SwingRule swing, SureRule sure)
        {
            return new AttackRule(name, shape, JamRoll.Never, JamThen.Stops, JamShot.First, ChamberUse.Skips,
                WearWhen.Never, RecoilWhen.Never, RecoilPull.Planned, CaseWhen.Never, KickUse.Never,
                roll, crit, ShieldUse.Ignores, LastRoundUse.Ignores, PartDamage.Ignores, PartWound.Ignores,
                HoldShout.Never, HoldClear.Never, SuppressBy.Never, anger, aim, stats, CalibrateUse.Never, TurnUse.Own, PullEvent.None,
                AmmoUse.AllAtOnce, WhenDown.KeepsFiring, PartsBurst.Planned, ShotRoundUse.Never, noteFoe, RangeRefill.Never, guard, interrupt, VoidEvent.Never, swing, sure);
        }




        internal static readonly AttackRule Shove = Sure("Shove", AngerWhen.ByCaller, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Never, PainEvent.Crashed, PainMark.HurtByPlayer, StunHow.Never));

        internal static readonly AttackRule FoeShove = Sure("FoeShove", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Records, PainEvent.Crashed, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule Shelf = Sure("Shelf", AngerWhen.ByCaller, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Records, PainEvent.Crashed, PainMark.Never, StunHow.Slam));

        internal static readonly AttackRule RamCrash = Sure("RamCrash", AngerWhen.ByCaller, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Cuts, HeavyPain.Ignores, PainScale.Never, PeakPain.Records, PainEvent.Never, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule Popper = Sure("Popper", AngerWhen.ByCaller, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Ignores, PainScale.Never, PeakPain.Never, PainEvent.Never, PainMark.Never, StunHow.Slam));

        internal static readonly AttackRule Pour = Sure("Pour", AngerWhen.AtOnce, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Never, PainEvent.Poured, PainMark.HurtByPlayer, StunHow.Never));

        internal static readonly AttackRule Arc = Sure("Arc", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Ignores, PainScale.Discounts, PeakPain.Never, PainEvent.Arced, PainMark.Attacked, StunHow.Never));

        internal static readonly AttackRule FoeLegBash = Sure("FoeLegBash", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Records, PainEvent.CrashedIfFelt, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule FoeTrap = Sure("FoeTrap", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Records, PainEvent.Never, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule FoeCardAche = Sure("FoeCardAche", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Halves, PainScale.Never, PeakPain.Records, PainEvent.Ached, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule Trap = Sure("Trap", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Ignores, PainScale.Never, PeakPain.Never, PainEvent.Never, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule FoeHoleBite = Sure("FoeHoleBite", AngerWhen.Never, GuardWhen.InDamage,
            new SureRule(ArmorUse.Cuts, HeavyPain.Ignores, PainScale.Never, PeakPain.Never, PainEvent.Never, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule AllyBeam = Sure("AllyBeam", AngerWhen.AtOnce, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Cuts, HeavyPain.Ignores, PainScale.Never, PeakPain.Never, PainEvent.Never, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule LinkPass = Sure("LinkPass", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Ignores, PainScale.Never, PeakPain.Never, PainEvent.Never, PainMark.Never, StunHow.Never));

        internal static readonly AttackRule Flash = Sure("Flash", AngerWhen.Never, GuardWhen.AfterRounding,
            new SureRule(ArmorUse.Ignores, HeavyPain.Ignores, PainScale.Never, PeakPain.Never, PainEvent.Never, PainMark.Never, StunHow.Flash));

        private static AttackRule Sure(string name, AngerWhen anger, GuardWhen guard, SureRule sure)
        {
            return Bare(name, AttackShape.Sure, HitRoll.Never, CritWhen.Never, anger, AimUse.Untouched, HitStats.None, NoteFoe.Never, guard, Interrupt.Never, null, sure);
        }



        private static readonly AttackRule[] GunRows = Uses(Gun), PelletRows = Uses(Pellets), BarrelRows = Uses(Barrels),
            GrenadeRows = Shells(Grenade), UnderRows = Shells(GrenadeUnder);


        private static readonly AttackRule[] RunawayRows =
        {
            Runaway,
            Runaway.With("RunawayVolleyFirst", aim: AimUse.MayKeepOneSpareOther),
            Runaway,
            Runaway.With("RunawayWatch", turn: TurnUse.Reaction)
        };


        internal static AttackRule RunawayOf(AttackRule gun) { return RunawayRows[System.Array.IndexOf(GunRows, gun)]; }

        private static AttackRule[] Uses(AttackRule r)
        {
            return new[]
            {
                r,
                r.With(r.Name + "VolleyFirst", aim: AimUse.MayKeepOneSpareOther, announce: PullEvent.DualShot),
                r.With(r.Name + "VolleySecond", announce: PullEvent.DualShot),
                r.With(r.Name + "Watch", turn: TurnUse.Reaction)
            };
        }


        private static AttackRule[] Shells(AttackRule r) { return new[] { r, r, r, r.With(r.Name + "Watch", kick: KickUse.Settles, turn: TurnUse.Reaction) }; }


        internal static AttackRule ForGun(WeaponSpec w, GunUse use)
        {
            AttackRule[] rows = w.UnderNow ? UnderRows : w.Barrels > 0 ? BarrelRows : w.Grenade ? GrenadeRows : w.Shotgun ? PelletRows : GunRows;
            return rows[(int)use];
        }
    }
}
