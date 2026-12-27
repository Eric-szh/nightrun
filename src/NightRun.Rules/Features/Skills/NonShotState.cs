namespace NightRun.Rules
{




    public sealed class NonShotState : UnitState
    {
        public override string Id { get { return "nonshot"; } }
        public override Ends Ends { get { return Ends.Round; } }
        public override bool Blank { get { return false; } }
        public override BattleState Copy() { return new NonShotState(); }
        public override void Visit(RecVisitor v) { }


        internal static bool Now(Unit u) { return u.State<NonShotState>() != null; }

        internal static void Mark(Unit u) { u.States.Put(new NonShotState()); }
    }
}
