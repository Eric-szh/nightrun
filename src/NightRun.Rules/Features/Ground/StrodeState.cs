namespace NightRun.Rules
{




    public sealed class StrodeState : UnitState
    {
        private static readonly Pos None = new Pos(-1, -1);

        public Pos Cell { get; private set; }

        public StrodeState(Pos cell) { Cell = cell; }

        public override string Id { get { return "strode"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Cell == None; } }
        public override BattleState Copy() { return new StrodeState(Cell); }
        public override void Visit(RecVisitor v) { Cell = v.P("StrodeAt", Cell); }

        internal static StrodeState Empty() { return new StrodeState(None); }


        internal static void Note(Unit u) { u.States.Put(new StrodeState(u.Pos)); }


        internal static void Forget(Unit u) { u.States.Drop<StrodeState>(); }


        internal static bool Here(Unit u)
        {
            StrodeState s = u.State<StrodeState>();
            return s != null && s.Cell == u.Pos;
        }
    }
}
