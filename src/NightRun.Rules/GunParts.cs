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

        VariableScope = 8192, CompactScope = 16384, ExpressGrip = 32768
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

        public bool StepOnAim;

        public bool QuickDraw;
    }


    public sealed class GunPartDef
    {
        public GunPart Part;

        public string Id;

        public string TipKey;
        public GunPartFx Fx;
    }

    public static class GunParts
    {

        public const string PistolGripId = "double_barrel_pistol_grip";

        public const string VariableScopeId = "scope_variable";

        public static readonly GunPartDef[] All =
        {
            new GunPartDef { Part = GunPart.Compensator, Id = "compensator", TipKey = "nightrun.part.compensator", Fx = new GunPartFx { Retarget = true } },
            new GunPartDef { Part = GunPart.Laser, Id = "laser", TipKey = "nightrun.part.laser", Fx = new GunPartFx { KeepAimAlive = true } },
            new GunPartDef { Part = GunPart.Capture, Id = "laser2", TipKey = "nightrun.part.capture", Fx = new GunPartFx { KeepAimKill = true } },
            new GunPartDef { Part = GunPart.Guardian, Id = "stock", TipKey = "nightrun.part.guardian", Fx = new GunPartFx { WatchChains = true } },
            new GunPartDef { Part = GunPart.Buckler, Id = "short_stock", TipKey = "nightrun.part.buckler", Fx = new GunPartFx { StepOnKill = true } },
            new GunPartDef { Part = GunPart.Bipod, Id = "bipod", TipKey = "nightrun.part.bipod", Fx = new GunPartFx { StillThroughCover = true } },
            new GunPartDef { Part = GunPart.AmmoDisplay, Id = "ammo_display", TipKey = "nightrun.part.ammo_display", Fx = new GunPartFx { FreeReloadOnLastKill = true } },
            new GunPartDef { Part = GunPart.MatchBarrel, Id = "match_barrel", TipKey = "nightrun.part.match_barrel", Fx = new GunPartFx { OnlyTarget = true } },
            new GunPartDef { Part = GunPart.Trigger, Id = "trigger_group", TipKey = "nightrun.part.trigger_group", Fx = new GunPartFx { StopOnDown = true } },

            new GunPartDef { Part = GunPart.PistolGrip, Id = PistolGripId, TipKey = "nightrun.part.pistol_grip" },
            new GunPartDef { Part = GunPart.SmgKit, Id = "l9_smgkit", TipKey = "nightrun.part.smgkit", Fx = new GunPartFx { Pour = true } },
            new GunPartDef { Part = GunPart.ChaseBarrel, Id = "mh7_barrel_combo", TipKey = "nightrun.part.zhuifeng", Fx = new GunPartFx { TripleCalibrated = true } },
            new GunPartDef { Part = GunPart.SkeletonStock, Id = "mh7_stock", TipKey = "nightrun.part.mh7_stock", Fx = new GunPartFx { StepOnCalibratedHit = true } },
            new GunPartDef { Part = GunPart.VariableScope, Id = VariableScopeId, TipKey = "nightrun.part.scope_variable", Fx = new GunPartFx { Snipe = true } },
            new GunPartDef { Part = GunPart.CompactScope, Id = "scope_compact", TipKey = "nightrun.part.scope_compact", Fx = new GunPartFx { StepOnAim = true } },
            new GunPartDef { Part = GunPart.ExpressGrip, Id = "grip_express", TipKey = "nightrun.part.grip_express", Fx = new GunPartFx { QuickDraw = true } },
        };


        public static GunPart Of(Func<string, bool> has)
        {
            GunPart p = GunPart.None;
            foreach (GunPartDef d in All) if (has(d.Id)) p |= d.Part;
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
                f.Snipe |= o.Snipe; f.StepOnAim |= o.StepOnAim; f.QuickDraw |= o.QuickDraw;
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





        internal static void Retarget(Battle b, WeaponSpec w, Pos origin, Unit[] who, int i, int burst, List<Unit> foes)
        {
            Unit old = who[i];
            if (!old.Down || burst < 2 || !w.PartFx.Retarget) return;
            var near = new List<Unit>();
            foreach (Unit u in foes)
            {
                if (u.Down || Math.Max(Math.Abs(u.Pos.X - old.Pos.X), Math.Abs(u.Pos.Y - old.Pos.Y)) != 1) continue;
                if (u.Pos == origin || !b.CanSee(origin, u.Pos)) continue;
                near.Add(u);
            }
            if (near.Count == 0) return;
            Unit next = b.PickOne(near);
            for (int j = i; j < who.Length; j++) if (who[j] == old) who[j] = next;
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
            actor.FreeSteps += b.Cfg.CompactStepCells;
            b.Emit(EventType.FreeStep, actor.Id, 0, actor.FreeSteps, actor.Pos, actor.Pos);
        }


        internal static void AfterKills(Battle b, Unit actor, HeldItem held, int kills, bool ownTurn)
        {
            if (kills <= 0) return;
            GunPartFx f = held.Weapon.PartFx;
            if (f.StepOnKill && ownTurn)
            {
                actor.FreeSteps += kills * b.Cfg.BucklerStepsPerKill;
                b.Emit(EventType.FreeStep, actor.Id, 0, actor.FreeSteps, actor.Pos, actor.Pos);
            }
            if (f.FreeReloadOnLastKill && held.Loaded <= 0 && !held.Weapon.EatsCells) held.Weapon.FreeReloadReady = true;
        }
    }
}
