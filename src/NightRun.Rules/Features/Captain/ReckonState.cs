namespace NightRun.Rules
{

    public sealed class ReckonState : UnitState
    {
        public int Count { get; private set; }

        public ReckonState(int count) { Count = count; }

        public override string Id { get { return "captain_reckon"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Count == 0; } }
        public override BattleState Copy() { return new ReckonState(Count); }
        public override void Visit(RecVisitor v) { Count = v.I("Count", Count); }

        public static int Of(Unit u)
        {
            ReckonState s = u.State<ReckonState>();
            return s != null ? s.Count : 0;
        }

        internal static void Add(Unit u) { u.States.Put(new ReckonState(Of(u) + 1)); }

        internal static void Clear(Unit u) { u.States.Drop<ReckonState>(); }


        internal static void Back(Unit u, int n)
        {
            Clear(u);
            for (int i = 0; i < n; i++) Add(u);
        }
    }
}
