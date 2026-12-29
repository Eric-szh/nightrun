namespace NightRun.Rules
{

    public sealed class AllyStart
    {

        public string Kind;

        public Pos Pos;

        public int Hp = -1, Ap = -1;

        public int Pain;

        public long Pack;

        public bool Hid;

        internal bool Again;

        public ArmorPiece[] Worn;

        public StateBag States = new StateBag();

        internal static void Visit(RecVisitor v, AllyStart s)
        {
            s.Kind = v.S("Kind", s.Kind);
            s.Pos = v.P("Pos", s.Pos);
            s.Hp = v.I("Hp1", s.Hp + 1) - 1;
            s.Ap = v.I("Ap1", s.Ap + 1) - 1;
            s.Pain = v.I("Pain", s.Pain);
            s.Pack = v.L("Pack", s.Pack);
            s.Hid = v.B("Hid", s.Hid);
            if (v.Reading || s.Worn != null) s.Worn = RecCodec.ArmorPieces(v, "Worn", s.Worn);
            v.States("states", s.States);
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
