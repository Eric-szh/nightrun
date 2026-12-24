namespace NightRun.Rules
{

    public sealed class EliteHandsState : UnitState
    {

        public int Extra { get; private set; }

        public EliteHandsState(int extra) { Extra = extra; }

        public override string Id { get { return "elite_hands"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Extra == 0; } }
        public override BattleState Copy() { return new EliteHandsState(Extra); }
        public override void Visit(RecVisitor v) { Extra = v.I("ExtraActs", Extra); }

        public static int Of(Unit u)
        {
            EliteHandsState s = u.State<EliteHandsState>();
            return s != null ? s.Extra : 0;
        }

        internal static void Add(Unit u) { u.States.Put(new EliteHandsState(Of(u) + 1)); }


        internal static void Clear(Unit u) { u.States.Drop<EliteHandsState>(); }
    }
}
