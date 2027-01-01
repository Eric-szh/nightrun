using System;
using System.Collections.Generic;
using NightRun.Rules;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {

        private const float NoBeat = -1f;






        private static readonly Dictionary<EventType, Func<BattleEvent, int, float>> Beats = new Dictionary<EventType, Func<BattleEvent, int, float>>
        {

            { EventType.Moved, WalkBeat },
            { EventType.MeleeHit, MeleeBeat }, { EventType.MeleeMiss, MeleeBeat },
            { EventType.ZapHit, ZapBeat }, { EventType.ZapMiss, ZapBeat },
            { EventType.EnemyHit, EnemyMeleeBeat }, { EventType.EnemyMiss, EnemyMeleeBeat },

            { EventType.ShotHit, ShotBeat }, { EventType.ShotMiss, ShotBeat },
            { EventType.EnemyShotHit, EnemyShotBeat }, { EventType.EnemyShotMiss, EnemyShotBeat },
            { EventType.ShotgunBlast, PlayBlast },
            { EventType.GrenadeBlast, PlayGrenade },
            { EventType.BandShot, PlayBandShot },
            { EventType.EnemyShotVoid, NoSightBeat },
            { EventType.Jammed, JamBeat }, { EventType.EnemyJammed, JamBeat }, { EventType.EnemyJamCleared, JamClearedBeat },
            { EventType.Misfire, MisfireBeat }, { EventType.EnemyMisfire, MisfireBeat },
            { EventType.EnemyReloaded, EnemyReloadBeat },

            { EventType.Shielded, ShieldBeat },
            { EventType.Damaged, DamagedBeat },
            { EventType.ArmorHit, ArmorHitBeat }, { EventType.LinerSoak, LinerSoakBeat }, { EventType.TempSoak, TempSoakBeat },
            { EventType.Poured, PouredBeat },
            { EventType.Dressed, (e, i) => 0f },
            { EventType.BleedStart, BleedStartBeat }, { EventType.BleedTick, BleedTickBeat },
            { EventType.Aimed, AimedBeat }, { EventType.AimLost, AimLostBeat },
            { EventType.UnitDown, DownBeat }, { EventType.PlayerDown, PlayerDownBeat },

            { EventType.AlliesActed, AlliesActedBeat },
            { EventType.Shouted, ShoutBeat }, { EventType.Warned, WarnBeat },
            { EventType.Noise, NoiseBeat },
            { EventType.HeardNoise, (e, i) => 0f },
            { EventType.Surrendered, GiveUpBeat }, { EventType.Fled, GiveUpBeat },
            { EventType.Emerged, (e, i) => 0.22f },
            { EventType.AlarmRun, AlarmRunBeat }, { EventType.AlarmRung, AlarmRungBeat }, { EventType.AlarmCut, AlarmCutBeat },
            { EventType.Reinforced, ReinforceBeat }, { EventType.LedgerSpawned, ReinforceBeat },
            { EventType.Returned, ReturnedBeat },
            { EventType.Gnawed, GnawBeat },

            { EventType.Stole, StoleBeat },
            { EventType.Escaped, EscapedBeat }, { EventType.CarrierLeft, EscapedBeat },
            { EventType.Pushed, PushedBeat },
            { EventType.KickedBack, (e, i) => KickBeat(e) },
            { EventType.Hobbled, HobbledBeat },
            { EventType.WindUpBroken, WindUpBrokenBeat },
            { EventType.AttackBroken, AttackBrokenBeat },
            { EventType.Junk, JunkBeat },
            { EventType.Rallied, RalliedBeat },
            { EventType.HardCardFx, HardCardBeat },

            { EventType.Reacted, ReactedBeat },
            { EventType.Countered, (e, i) => 0.22f },
            { EventType.TrapSprung, TrapSprungBeat },
            { EventType.EnemyThrown, EnemyThrownBeat },
            { EventType.DualShot, DualShotBeat }, { EventType.FiredAgain, FiredAgainBeat }, { EventType.DualStrike, DualStrikeBeat },
            { EventType.CqbStep, CqbStepBeat },
            { EventType.Pried, PriedBeat }, { EventType.Knocked, KnockedBeat },
            { EventType.Crashed, AchedBeat }, { EventType.Ached, AchedBeat },
            { EventType.ShelfTipped, TipBeat },
            { EventType.HandShot, HandShotBeat }, { EventType.HandThorn, HandThornBeat },

            { EventType.AllyBeam, AllyBeamBeat },
            { EventType.AllyBlast, (e, i) => AirBlastBeat(e) }, { EventType.AllyDrop, (e, i) => AirDropBeat(e) },
            { EventType.AllySaid, AllySaidBeat },
            { EventType.Pinned, PinnedBeat }, { EventType.Struggled, StruggledBeat },
            { EventType.Unpinned, (e, i) => 0.15f },
            { EventType.Shifted, ShiftedBeat },
            { EventType.PopperFired, (e, i) => PopperBeat(e) },
            { EventType.CaneHooked, (e, i) => CaneBeat(e) },
            { EventType.Linked, (e, i) => 0.15f },
            { EventType.Shattered, (e, i) => ShatterBeat(e) },
            { EventType.FeatureFx, FeatureBeat },

            { EventType.GroundHit, (e, i) => { _beatShakeId = e.UnitId; return 0.25f; } },
            { EventType.GroundLaid, (e, i) => 0.15f }, { EventType.GroundLifted, (e, i) => 0.15f }, { EventType.GroundGone, (e, i) => 0.15f },

            { EventType.ShutterHit, (e, i) => { ShutterHitSound(); return 0.25f; } },
            { EventType.LockPartOff, (e, i) => { LockSound((LockPartKind)e.Amount); return 0.1f; } },
            { EventType.LockLayerOpen, (e, i) => 0.25f }, { EventType.LockPryFailed, (e, i) => 0.25f },
            { EventType.Unlocked, BrokenOpenBeat },
            { EventType.ShutterRaised, ShutterSwitchBeat }, { EventType.ShutterLowered, ShutterSwitchBeat },
            { EventType.ShuttersFlipped, ShutterFlipBeat }, { EventType.DoorOrdered, ShutterFlipBeat },
        };
    }
}
