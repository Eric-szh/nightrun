using System;

namespace NightRun.Rules
{

    internal enum CaptiveUse { Never, Always, Blow }


    internal enum CaptainEye { Ignores = -1, Steps = CaptainCard.Steps, Fire = CaptainCard.Fire, Hands = CaptainCard.Hands }




    internal sealed class ActionTraits
    {
        public readonly ActionType Type;

        public readonly bool IsGun;

        public readonly bool FiresNow;

        public readonly bool Walks;

        public readonly bool CrossesWatch;




        public readonly CaptiveUse Captives;

        public readonly CaptainEye Captain;

        public readonly bool KickInside;

        public readonly bool Quiet;

        private ActionTraits(ActionType type, bool isGun, bool firesNow, bool walks, bool crossesWatch, CaptiveUse captives, CaptainEye captain, bool kickInside, bool quiet)
        {
            Type = type; IsGun = isGun; FiresNow = firesNow; Walks = walks; CrossesWatch = crossesWatch;
            Captives = captives; Captain = captain; KickInside = kickInside; Quiet = quiet;
        }

        public static ActionTraits Of(ActionType t) { return ByType[(int)t]; }

        private static readonly ActionTraits[] Rows =
        {
            new ActionTraits(ActionType.Move, isGun: false, firesNow: false, walks: true, crossesWatch: true, captives: CaptiveUse.Never, captain: CaptainEye.Steps, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Charge, isGun: false, firesNow: false, walks: true, crossesWatch: true, captives: CaptiveUse.Blow, captain: CaptainEye.Steps, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Shoot, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.Melee, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Aim, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Reload, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.ClearJam, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.UseItem, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Search, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.OpenDoor, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Give, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Rescue, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Leave, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.EndTurn, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.FoesDecide, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Equip, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Unlock, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Throw, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.CutAlarm, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Eat, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Drink, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Ingest, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Watch, isGun: true, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Retaliate, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.SetTrap, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TakeTrap, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Dazzle, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Volley, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.TwinStrike, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Cqb, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.Pry, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Breathe, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Guard, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Sprint, isGun: false, firesNow: false, walks: true, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Steps, kickInside: false, quiet: false),
            new ActionTraits(ActionType.ShootAt, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.FireMode, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: true),
            new ActionTraits(ActionType.Zap, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.CellIn, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.FixArmor, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Laser, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.PressSwitch, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Bolt, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Band, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.SetPart, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: true),
            new ActionTraits(ActionType.LightMelee, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.HandShot, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.KnockMelee, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Snipe, isGun: true, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Pour, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Shed, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.SwipeCard, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TipShelf, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TakeGateCard, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.PowerShock, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.BashShutter, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Fire, kickInside: false, quiet: false),
            new ActionTraits(ActionType.ShootShutter, isGun: true, firesNow: true, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Fire, kickInside: true, quiet: false),
            new ActionTraits(ActionType.Registered, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.Popper, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Always, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.CandyCane, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Hands, kickInside: false, quiet: false),
            new ActionTraits(ActionType.OpenGift, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.TakeApart, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
            new ActionTraits(ActionType.PryBox, isGun: false, firesNow: false, walks: false, crossesWatch: false, captives: CaptiveUse.Never, captain: CaptainEye.Ignores, kickInside: false, quiet: false),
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
