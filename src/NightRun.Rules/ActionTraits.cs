using System;

namespace NightRun.Rules
{

    internal enum CaptiveUse { Never, Always, Blow }


    internal enum CaptainEye { Ignores = -1, Steps = CaptainCard.Steps, Fire = CaptainCard.Fire, Hands = CaptainCard.Hands }


    internal enum ActBy
    {

        Picked,

        Hero,

        HeroPicked,

        DoorPicked,
    }




    internal sealed class ActionTraits
    {
        public readonly ActionType Type;
        public readonly ActBy By;

        public readonly bool IsGun;

        public readonly bool FiresNow;

        public readonly bool Walks;

        public readonly bool StepsIn;

        public readonly bool CrossesWatch;




        public readonly CaptiveUse Captives;

        public readonly CaptainEye Captain;

        public readonly bool KickInside;

        public readonly bool Quiet;

        private ActionTraits(ActionType type, ActBy by, bool isGun, bool firesNow, bool walks, bool crossesWatch, CaptiveUse captives, CaptainEye captain, bool kickInside, bool quiet, bool stepsIn = false)
        {
            Type = type; By = by; IsGun = isGun; FiresNow = firesNow; Walks = walks; CrossesWatch = crossesWatch;
            Captives = captives; Captain = captain; KickInside = kickInside; Quiet = quiet; StepsIn = stepsIn;
        }


        public static bool WalksIn(BattleAction a, Unit actor) { ActionTraits k = Of(a.Type); return k.Walks || (k.StepsIn && a.Cell != actor.Pos); }

        public static ActionTraits Of(ActionType t) { return ByType[(int)t]; }

        private static readonly ActionTraits[] Rows =
        {
            new ActionTraits(ActionType.Move, by: ActBy.Picked, isGun: false, firesNow: false, walks: true, crossesWatch: true, captives: CaptiveUse.Never, captain: CaptainEye.Steps, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Charge, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: true, crossesWatch: true, captives: CaptiveUse.Blow, captain: CaptainEye.Steps, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Shoot, by: ActBy.HeroPicked, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.Melee, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Aim, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Reload, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.ClearJam, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.UseItem, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Search, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.OpenDoor, by: ActBy.DoorPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Give, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Rescue, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Leave, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.EndTurn, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.FoesDecide, by: ActBy.Picked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Equip, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Unlock, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Throw, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.CutAlarm, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Eat, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Drink, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Ingest, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Watch, by: ActBy.HeroPicked, isGun: true, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Retaliate, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.SetTrap, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TakeTrap, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Dazzle, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Volley, by: ActBy.HeroPicked, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.TwinStrike, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Cqb, by: ActBy.HeroPicked, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Blow, captain: CaptainEye.Fire, kickInside: true, quiet: false, stepsIn: true),
            new ActionTraits(ActionType.Pry, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Breathe, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Guard, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Sprint, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: true, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Steps, kickInside: false, quiet: false),
            new ActionTraits(ActionType.ShootAt, by: ActBy.HeroPicked, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.FireMode, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: true),
            new ActionTraits(ActionType.Zap, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.CellIn, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.FixArmor, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Laser, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.PressSwitch, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Bolt, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Band, by: ActBy.HeroPicked, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.SetPart, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: true),
            new ActionTraits(ActionType.LightMelee, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.HandShot, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.KnockMelee, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Snipe, by: ActBy.HeroPicked, isGun: true, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Pour, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Shed, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.SwipeCard, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TipShelf, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TakeGateCard, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.PowerShock, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.BashShutter, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.ShootShutter, by: ActBy.HeroPicked, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.Registered, by: ActBy.Picked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Popper, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.CandyCane, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.OpenGift, by: ActBy.Hero, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TakeApart, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.PryBox, by: ActBy.HeroPicked, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
        };

        private static readonly ActionTraits[] ByType = Index();

        private static ActionTraits[] Index()
        {
            var all = new ActionTraits[Enum.GetValues(typeof(ActionType)).Length];
            foreach (ActionTraits r in Rows)
            {
                if (all[(int)r.Type] != null) throw new InvalidOperationException("动作特性表里有两行 " + r.Type);
                all[(int)r.Type] = r;
            }
            for (int i = 0; i < all.Length; i++)
                if (all[i] == null) throw new InvalidOperationException("动作特性表里没有 " + (ActionType)i);
            return all;
        }
    }
}
