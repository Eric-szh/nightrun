using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    [Flags]
    public enum GunPart
    {
        None = 0, Compensator = 1, Laser = 2, Capture = 4, Guardian = 8, Buckler = 16, Bipod = 32, AmmoDisplay = 64, MatchBarrel = 128, Trigger = 256,

        SmgKit = 512, ChaseBarrel = 1024, SkeletonStock = 2048,

        PistolGrip = 4096,

        VariableScope = 8192, CompactScope = 16384, ExpressGrip = 32768,

        SharedSight = 65536,

        LaserSight = 1 << 17, CloseStock = 1 << 18, SteadyGrip = 1 << 19, HidingBarrel = 1 << 20,
        QuietBarrel = 1 << 21, LongScope = 1 << 22, MagSleeve = 1 << 23
    }


    public struct GunPartFx
    {

        public bool Retarget;

        public bool KeepAimAlive;

        public bool KeepAimKill;

        public bool WatchChains;

        public bool StepOnKill;

        public bool StillThroughCover;

        public bool FreeReloadOnLastKill;

        public bool OnlyTarget;

        public bool StopOnDown;

        public bool Pour;

        public bool TripleCalibrated;

        public bool StepOnCalibratedHit;

        public bool Snipe;

        public bool Watch;

        public bool StepOnAim;

        public bool QuickDraw;



        public bool SharedSight;

        public bool KickMore;

        public bool CloseBurst;

        public bool SteadySwitch;

        public bool HidesBody;

        public bool QuietSniper;

        public bool FarAim;

        public bool Glint;

        public bool QuickReload;
    }


    public sealed class GunPartDef
    {
        public GunPart Part;

        public string Id;

        public string Name;

        public string TipKey;

        public Func<RulesConfig, object[]> Args;

        public string NamedTipKey;

        public string NoteKey;
        public GunPartFx Fx;
    }

    public static class GunParts
    {

        public const string PistolGripId = "double_barrel_pistol_grip";

        public const string VariableScopeId = "scope_variable";

        public static readonly GunPartDef[] All =
        {
            new GunPartDef { Part = GunPart.Compensator, Id = "compensator", Name = "retarget", TipKey = "nightrun.part.compensator", Fx = new GunPartFx { Retarget = true } },
            new GunPartDef { Part = GunPart.Laser, Id = "laser", Name = "keep_aim", TipKey = "nightrun.part.laser", Fx = new GunPartFx { KeepAimAlive = true } },
            new GunPartDef { Part = GunPart.Capture, Id = "laser2", Name = "keep_aim_kill", TipKey = "nightrun.part.capture", Fx = new GunPartFx { KeepAimKill = true } },
            new GunPartDef { Part = GunPart.Guardian, Id = "stock", Name = "watch_chains", TipKey = "nightrun.part.guardian", Fx = new GunPartFx { WatchChains = true } },
            new GunPartDef { Part = GunPart.Buckler, Id = "short_stock", Name = "step_on_kill", TipKey = "nightrun.part.buckler", Fx = new GunPartFx { StepOnKill = true } },
            new GunPartDef { Part = GunPart.Bipod, Id = "bipod", Name = "still_through_cover", TipKey = "nightrun.part.bipod", Fx = new GunPartFx { StillThroughCover = true } },
            new GunPartDef { Part = GunPart.AmmoDisplay, Id = "ammo_display", Name = "last_kill_free_reload", TipKey = "nightrun.part.ammo_display", Fx = new GunPartFx { FreeReloadOnLastKill = true } },
            new GunPartDef { Part = GunPart.MatchBarrel, Id = "match_barrel", Name = "only_target", TipKey = "nightrun.part.match_barrel", NoteKey = "nightrun.part.match_barrel_note", Fx = new GunPartFx { OnlyTarget = true } },
            new GunPartDef { Part = GunPart.Trigger, Id = "trigger_group", Name = "stop_on_down", TipKey = "nightrun.part.trigger_group", Fx = new GunPartFx { StopOnDown = true } },

            new GunPartDef { Part = GunPart.PistolGrip, Id = PistolGripId, Name = "one_hand", TipKey = "nightrun.part.pistol_grip" },
            new GunPartDef { Part = GunPart.SmgKit, Id = "l9_smgkit", Name = "pour", TipKey = "nightrun.part.smgkit", NamedTipKey = "nightrun.part.pour", Fx = new GunPartFx { Pour = true } },
            new GunPartDef { Part = GunPart.ChaseBarrel, Id = "mh7_barrel_combo", Name = "triple_calibrated", TipKey = "nightrun.part.zhuifeng", Fx = new GunPartFx { TripleCalibrated = true } },
            new GunPartDef { Part = GunPart.SkeletonStock, Id = "mh7_stock", Name = "step_on_calibrated", TipKey = "nightrun.part.mh7_stock", Fx = new GunPartFx { StepOnCalibratedHit = true } },
            new GunPartDef { Part = GunPart.VariableScope, Id = VariableScopeId, Name = "snipe", TipKey = "nightrun.part.scope_variable", Fx = new GunPartFx { Snipe = true, Watch = true } },
            new GunPartDef { Part = GunPart.CompactScope, Id = "scope_compact", Name = "step_on_aim", TipKey = "nightrun.part.scope_compact", Fx = new GunPartFx { StepOnAim = true } },
            new GunPartDef { Part = GunPart.ExpressGrip, Id = "grip_express", Name = "quick_draw", TipKey = "nightrun.part.grip_express", Fx = new GunPartFx { QuickDraw = true } },

            new GunPartDef { Part = GunPart.SharedSight, Id = "sight_ar_reflex", Name = "shared_sight", TipKey = "nightrun.part.sight_ar_reflex", Fx = new GunPartFx { SharedSight = true } },
            new GunPartDef { Part = GunPart.LaserSight, Id = "lin_smg_optic_laser", Name = "laser_sight", TipKey = "nightrun.part.laser_sight", Args = c => new object[] { c.LaserSightKickPct }, Fx = new GunPartFx { Watch = true, KeepAimAlive = true, KickMore = true } },
            new GunPartDef { Part = GunPart.CloseStock, Id = "lin_smg_stock", Name = "close_burst", TipKey = "nightrun.part.close_burst", Args = c => new object[] { c.CloseBurstRange, c.CloseBurstShots }, Fx = new GunPartFx { CloseBurst = true } },
            new GunPartDef { Part = GunPart.SteadyGrip, Id = "lin_smg_foregrip", Name = "steady_switch", TipKey = "nightrun.part.steady_switch", Fx = new GunPartFx { SteadySwitch = true } },
            new GunPartDef { Part = GunPart.HidingBarrel, Id = "lin_smg_suppressor", Name = "hide_body", TipKey = "nightrun.part.hide_body", Args = c => new object[] { c.HiddenBodyGrace }, Fx = new GunPartFx { HidesBody = true } },
            new GunPartDef { Part = GunPart.QuietBarrel, Id = "lin_sr_barrel", Name = "quiet_sniper", TipKey = "nightrun.part.quiet_sniper", Args = c => new object[] { c.QuietSniperRange, c.QuietSniperAlertLo, c.QuietSniperAlertHi }, Fx = new GunPartFx { QuietSniper = true } },
            new GunPartDef { Part = GunPart.LongScope, Id = "lin_sr_scope", Name = "long_scope", TipKey = "nightrun.part.long_scope", Args = c => new object[] { c.LongScopeRange, c.LongScopeGlint }, Fx = new GunPartFx { Watch = true, FarAim = true, Glint = true } },
            new GunPartDef { Part = GunPart.MagSleeve, Id = "lin_sr_sleeve", Name = "quick_reload", TipKey = "nightrun.part.quick_reload", Args = c => new object[] { c.MagSleeveReload }, Fx = new GunPartFx { QuickReload = true } },
        };


        public const string FxTag = "nightrun.part_fx";


        public static GunPart Of(string id, string tag = null, Action<string> unknown = null)
        {
            GunPart p = GunPart.None;
            foreach (GunPartDef d in All) if (d.Id == id) p |= d.Part;
            if (tag == null) return p;
            foreach (string raw in tag.Split(','))
            {
                string name = raw.Trim().ToLowerInvariant();
                GunPartDef d = Array.Find(All, x => x.Name == name);
                if (d != null) p |= d.Part;
                else if (name.Length > 0 && unknown != null) unknown(name);
            }
            return p;
        }

        public static GunPartFx Fx(GunPart p)
        {
            var f = new GunPartFx();
            if (p == GunPart.None) return f;
            foreach (GunPartDef d in All)
            {
                if ((p & d.Part) == 0) continue;
                GunPartFx o = d.Fx;
                f.Retarget |= o.Retarget; f.KeepAimAlive |= o.KeepAimAlive; f.KeepAimKill |= o.KeepAimKill; f.WatchChains |= o.WatchChains;
                f.StepOnKill |= o.StepOnKill; f.StillThroughCover |= o.StillThroughCover; f.FreeReloadOnLastKill |= o.FreeReloadOnLastKill;
                f.OnlyTarget |= o.OnlyTarget; f.StopOnDown |= o.StopOnDown;
                f.Pour |= o.Pour; f.TripleCalibrated |= o.TripleCalibrated; f.StepOnCalibratedHit |= o.StepOnCalibratedHit;
                f.Snipe |= o.Snipe; f.Watch |= o.Watch; f.StepOnAim |= o.StepOnAim; f.QuickDraw |= o.QuickDraw; f.SharedSight |= o.SharedSight;
                f.KickMore |= o.KickMore; f.CloseBurst |= o.CloseBurst; f.SteadySwitch |= o.SteadySwitch; f.HidesBody |= o.HidesBody;
                f.QuietSniper |= o.QuietSniper; f.FarAim |= o.FarAim; f.Glint |= o.Glint; f.QuickReload |= o.QuickReload;
            }
            return f;
        }






        internal static List<Unit> Foes(Battle b, WeaponSpec w, Unit shooter)
        {
            var foes = new List<Unit>();
            if (!w.PartFx.Retarget) return foes;
            foreach (Unit u in b.Units)
                if (u != shooter && !u.Down && (shooter.IsAlly ? b.SweepEligible(u) && !b.BipodBlocks(shooter, u) : u.IsAlly)) foes.Add(u);
            return foes;
        }


        internal static int CloseBurst(Battle b, Unit by, WeaponSpec w, FireModeDef d, Unit t)
        {
            return d.CloseBurst && by.IsAlly && t != null && t != by && w.ShotsPerAction > 1 && w.PartFx.CloseBurst && b.Grid.Within(by.Pos, t.Pos, b.Cfg.CloseBurstRange) ? b.Cfg.CloseBurstShots : 0;
        }


        internal static bool Holds(WeaponSpec w, Unit target, int burst) { return burst >= 2 && target.Down && w.PartFx.StopOnDown; }


        internal static void AfterAim(Battle b, Unit actor, WeaponSpec w, Unit t, bool aimed, bool keepOtherAim)
        {
            if (!aimed) { if (!keepOtherAim) b.DropAim(actor); return; }
            GunPartFx f = w.PartFx;
            bool alive = t != null && !t.Down && f.KeepAimAlive, killed = t != null && t.Down && f.KeepAimKill;
            if (alive || killed)
            {
                actor.AimStacks = 1; actor.AimOnId = alive ? t.Id : 0;
                b.Emit(EventType.AimKept, actor.Id, t.Id, killed ? 1 : 0, actor.Pos, t.Pos);
            }
            else { actor.Aimed = false; actor.AimStacks = 0; actor.AimOnId = 0; }
        }


        internal static void AfterAimAction(Battle b, Unit actor)
        {
            int h = actor.AimedHand;
            WeaponSpec w = h >= 0 && h < actor.Hands.Length && actor.Hands[h] != null ? actor.Hands[h].Weapon : null;
            if (w == null || !w.PartFx.StepOnAim) return;
            ApLedger.GiveSteps(b, actor, b.Cfg.CompactStepCells, ApWhy.CompactSight);
        }


        internal static void AfterKills(Battle b, Unit actor, HeldItem held, int kills, bool ownTurn, int per = 1)
        {
            if (kills <= 0) return;
            GunPartFx f = held.Weapon.PartFx;
            if (f.StepOnKill && ownTurn) ApLedger.GiveSteps(b, actor, kills * b.Cfg.BucklerStepsPerKill, ApWhy.Buckler);
            if (f.FreeReloadOnLastKill && held.Loaded < per && !held.Weapon.EatsCells) held.Weapon.FreeReloadReady = true;
        }
    }
}
