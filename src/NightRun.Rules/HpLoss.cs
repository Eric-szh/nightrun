namespace NightRun.Rules
{

    internal enum LossKind { Lethal, AsLastHit }

    internal enum LossFloor { None, Zero }

    internal enum LossHold { Holds, Ignored }

    internal enum LossStat { Bled, None }


    internal sealed class HpLoss
    {
        internal readonly LossKind Kind;
        internal readonly LossFloor Floor;
        internal readonly LossHold Hold;
        internal readonly LossStat Stat;

        internal readonly EventType? Event;

        private HpLoss(LossKind kind, LossFloor floor, LossHold hold, LossStat stat, EventType? ev) { Kind = kind; Floor = floor; Hold = hold; Stat = stat; Event = ev; }


        internal static readonly HpLoss Bleed = new HpLoss(LossKind.Lethal, LossFloor.None, LossHold.Holds, LossStat.Bled, EventType.BleedTick);

        internal static readonly HpLoss OverSafe = new HpLoss(LossKind.AsLastHit, LossFloor.None, LossHold.Holds, LossStat.None, EventType.OverSafe);

        internal static readonly HpLoss Overdose = new HpLoss(LossKind.AsLastHit, LossFloor.Zero, LossHold.Ignored, LossStat.None, EventType.Overdosed);

        internal static readonly HpLoss Mod = new HpLoss(LossKind.AsLastHit, LossFloor.None, LossHold.Holds, LossStat.None, null);

        internal static readonly HpLoss HoldOver = new HpLoss(LossKind.AsLastHit, LossFloor.Zero, LossHold.Holds, LossStat.None, null);
    }
}
