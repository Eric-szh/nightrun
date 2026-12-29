namespace NightRun.Rules
{

    public sealed class AllyStart : AllyLeft
    {

        public string Kind;

        public Pos Pos;

        public long Pack;

        public bool Hid;

        internal static void Visit(RecVisitor v, AllyStart s)
        {
            s.Kind = v.S("Kind", s.Kind);
            s.Pos = v.P("Pos", s.Pos);
            s.VisitNumbers(v);
            s.Pack = v.L("Pack", s.Pack);
            s.Hid = v.B("Hid", s.Hid);
            s.VisitWorn(v);
        }
    }


    public sealed class AllyPlacedState : UnitState
    {
        public int Round { get; private set; }

        public AllyPlacedState(int round) { Round = round; }

        public override string Id { get { return "ally_placed"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Round == 0; } }
        public override BattleState Copy() { return new AllyPlacedState(Round); }
        public override void Visit(RecVisitor v) { Round = v.I("Round", Round); }
    }
}
