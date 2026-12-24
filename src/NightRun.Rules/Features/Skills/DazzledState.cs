namespace NightRun.Rules
{




    public sealed class DazzledState : UnitState
    {
        public bool On { get; private set; }

        public int Round { get; private set; }

        public DazzledState(bool on, int round) { On = on; Round = round; }

        public override string Id { get { return "dazzled"; } }
        public override Ends Ends { get { return Ends.Round; } }
        public override bool Blank { get { return !On && Round == 0; } }
        public override BattleState Copy() { return new DazzledState(On, Round); }

        public override void Visit(RecVisitor v)
        {
            On = v.B("Dazzled", On);
            Round = v.I("DazzledRound", Round);
        }


        public static bool Now(Unit u)
        {
            DazzledState s = u != null ? u.State<DazzledState>() : null;
            return s != null && s.On;
        }

        internal override bool OnEnd(Battle b, Unit u)
        {
            if (!On) return false;
            On = false;
            if (!u.Down) b.Emit(EventType.DazzleWorn, u.Id, 0, 0, u.Pos, u.Pos);
            return false;
        }
    }
}
