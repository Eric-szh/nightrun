using System.Collections.Generic;

namespace NightRun.Rules
{

    internal readonly struct ArmorCutResult
    {
        internal readonly int Dmg, Absorbed, Guarded;
        internal ArmorCutResult(int dmg, int absorbed, int guarded) { Dmg = dmg; Absorbed = absorbed; Guarded = guarded; }
    }


    internal enum HitFrom { Gun, Melee, Blast, Hole, Mod, Wound }


    internal readonly struct HitSource
    {
        internal readonly Unit By;
        internal readonly HitFrom From;
        internal readonly bool Area;
        internal readonly int Pellets;
        internal HitSource(Unit by, HitFrom from, bool area, int pellets) { By = by; From = from; Area = area; Pellets = pellets; }
    }


    internal readonly struct Blow
    {
        internal readonly int Dmg, Absorbed, Guarded, StunTurns;
        internal readonly WeaponClass Cls;

        internal readonly bool NonLethal;

        internal readonly bool Zap;

        internal readonly bool HoldShout;
        internal readonly ArmorStrike Strike;

        internal readonly bool Silent;

        internal readonly WeaponSpec Weapon;

        internal readonly HitSource Cause;

        internal readonly int Crit;

        internal Blow(ArmorCutResult cut, WeaponClass cls, bool nonLethal, bool zap, int stunTurns, bool holdShout, ArmorStrike strike, bool silent, WeaponSpec weapon, HitSource cause, int crit)
        {
            Cause = cause;
            Crit = crit;
            Weapon = weapon;
            Dmg = cut.Dmg; Absorbed = cut.Absorbed; Guarded = cut.Guarded;
            Cls = cls; NonLethal = nonLethal; Zap = zap; StunTurns = stunTurns; HoldShout = holdShout; Strike = strike; Silent = silent;
        }
    }

    internal enum StunKind { None, Shock, Shrugged }


    internal struct BlowPlan
    {

        internal int GuardBlocked;

        internal int Blocked;

        internal int Soak;
        internal int ToHp;

        internal int PainTo;

        internal int LinerShare;
        internal StunKind Stun;
        internal int StunTurns;

        internal HurtTold Told;
    }


    internal struct TargetResult
    {

        internal bool Struck;

        internal int ToHp;
    }


    internal enum DummyKind { No, You, GunDummy }




    internal sealed class DefenseSheet
    {

        internal bool Guards;

        internal int CardCut;

        internal int FrontPct;

        internal int NumbCut;
        internal int Temp;
        internal int Pain;

        internal PctList PainPct;

        internal bool HeavyPain;
        internal bool Feels, PainLocked, Numb;

        internal bool ShockImmune;

        internal bool StunProof;

        internal bool KeepAimHurt;

        internal bool BleedOnHurt;
        internal DummyKind Dummy;
    }


    internal sealed class Swing
    {

        internal readonly WeaponSpec Weapon;

        internal readonly int Dmg;

        internal readonly int Bleed;

        internal readonly int ExtraPain;

        internal readonly bool Light, Power, Pushes;

        internal readonly HitOdds Odds;
        internal readonly int CritPermille;

        internal readonly ZapOdds Zap;

        internal Swing(WeaponSpec weapon, int dmg, int bleed, int extraPain, bool light, bool power, bool pushes)
        {
            Weapon = weapon; Dmg = dmg; Bleed = bleed; ExtraPain = extraPain; Light = light; Power = power; Pushes = pushes;
        }

        internal Swing(WeaponSpec weapon, int dmg, int bleed, int chance, int critPermille, ZapOdds zap)
        {
            Weapon = weapon; Dmg = dmg; Bleed = bleed; Odds = new HitOdds { A = chance, P = chance }; CritPermille = critPermille; Zap = zap;
        }
    }


    internal sealed class SureHit
    {

        internal readonly bool Strikes;
        internal readonly int Dmg, Pain, StunTurns;
        internal readonly WeaponClass Cls;

        internal readonly int OtherId;


        internal readonly HitFrom From;
        internal readonly bool Area;
        internal readonly int Wear;

        internal readonly bool Bleeds;

        internal readonly bool Quiet;

        internal SureHit(int dmg, WeaponClass cls, HitFrom from, bool area, int wear, bool quiet = false) { Quiet = quiet; Strikes = true; Dmg = dmg; Cls = cls; OtherId = -1; From = from; Area = area; Wear = wear; }

        internal readonly DamageCalc Raw;
        internal readonly WeaponSpec With;
        internal SureHit(DamageCalc raw, WeaponSpec with) { Strikes = true; Raw = raw; With = with; Cls = with.Class; OtherId = -1; From = HitFrom.Melee; Area = true; }
        internal SureHit(int pain, int stunTurns, int otherId, bool bleeds = false) { Pain = pain; StunTurns = stunTurns; OtherId = otherId; Bleeds = bleeds; }
    }


    internal sealed class Pull
    {
        internal readonly AttackRule Rule;
        internal readonly int Hand;
        internal readonly HeldItem Held;

        internal readonly Unit Target;
        internal readonly Pos Aim, Origin;

        internal readonly BandPlan Line;

        internal readonly List<Unit> Targets;

        internal readonly List<GrenadeHit> Blast;

        internal readonly Swing Swing;

        internal readonly SureHit Sure;

        internal readonly int Shots;

        internal readonly FireMode Mode;

        internal readonly bool Aimed, Sneak;

        internal readonly int Tag;

        internal Pull(AttackRule rule, int hand, HeldItem held, Unit target, Pos aim, Pos origin, BandPlan line, List<Unit> targets, int shots, FireMode mode, bool aimed, bool sneak, int tag)
        {
            Rule = rule; Hand = hand; Held = held; Target = target; Aim = aim; Origin = origin; Line = line; Targets = targets; Shots = shots; Mode = mode; Aimed = aimed; Sneak = sneak; Tag = tag;
        }


        internal Pull(AttackRule rule, Pos at, List<GrenadeHit> blast) { Rule = rule; Aim = Origin = at; Blast = blast; }


        internal Pull(AttackRule rule, int hand, HeldItem held, Unit target, Pos origin, bool aimed, bool sneak, Swing swing)
        {
            Rule = rule; Hand = hand; Held = held; Target = target; Aim = target.Pos; Origin = origin; Aimed = aimed; Sneak = sneak; Swing = swing;
        }


        internal Pull(AttackRule rule, Unit target, Pos origin, SureHit sure) { Rule = rule; Hand = -1; Target = target; Aim = target.Pos; Origin = origin; Sure = sure; }


        internal Pull On(Unit t) { return Sure != null ? new Pull(Rule, t, Origin, Sure) : new Pull(Rule, Hand, Held, t, Origin, Aimed, Sneak, Swing); }
    }


    internal sealed class SecondPull
    {
        internal readonly int Hand;
        internal readonly HeldItem Held;

        internal readonly Unit Target;

        internal readonly Pos Aim;

        internal readonly int Shots;
        internal SecondPull(int hand, HeldItem held, Unit target, Pos aim, int shots) { Hand = hand; Held = held; Target = target; Aim = aim; Shots = shots; }
    }


    internal readonly struct Hitter
    {
        internal readonly Unit By;
        internal readonly int Caffeine;
        internal Hitter(Unit by, int caffeine) { By = by; Caffeine = caffeine; }
    }


    internal sealed class AttackSpec
    {

        internal readonly Unit By;

        internal readonly Unit Credit;
        internal readonly Pull First;

        internal readonly SecondPull Second;

        internal readonly int Hit;

        internal readonly int DmgPct;

        internal readonly bool Sure;

        internal readonly int CaffeineNth;

        internal AttackSpec(Unit by, Unit credit, Pull first, SecondPull second, int hit, int dmgPct, bool sure, int caffeineNth)
        {
            By = by; Credit = credit; First = first; Second = second; Hit = hit; DmgPct = dmgPct; Sure = sure; CaffeineNth = caffeineNth;
        }


        internal Hitter Hits(RulesConfig c) { return new Hitter(By, CaffeineNth * c.CaffeineHitPenalty); }


        internal Unit Seen { get { return Credit ?? By; } }
    }


    internal struct AttackResult
    {

        internal bool Kicked;

        internal bool MainLanded;

        internal bool Struck;


        internal static AttackResult Nothing { get { return default(AttackResult); } }
    }
}
