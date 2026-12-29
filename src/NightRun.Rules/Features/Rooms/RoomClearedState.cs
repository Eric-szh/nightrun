namespace NightRun.Rules
{




    public sealed class RoomClearedState : RoomState
    {
        public override string Id { get { return "room_cleared"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return false; } }
        public override BattleState Copy() { return new RoomClearedState(); }
        public override void Visit(RecVisitor v) { v.B("On", true); }

        internal static void Tell(Battle b)
        {
            if (b.Moments.Cleared.Steps.Length == 0 || b.IsOver || !b.ClearedSaid || b.States.Get<RoomClearedState>() != null) return;
            b.States.Put(new RoomClearedState());
            b.NoUndo();
            b.Moments.Cleared.Run(new BattleCtx(b));
        }
    }
}
