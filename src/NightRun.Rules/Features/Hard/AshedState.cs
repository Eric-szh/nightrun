namespace NightRun.Rules
{

    public sealed class AshedState : UnitState
    {

        public int Round { get; private set; }

        public AshedState(int round) { Round = round; }

        public override string Id { get { return "ashed"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Round == 0; } }
        public override BattleState Copy() { return new AshedState(Round); }
        public override void Visit(RecVisitor v) { Round = v.I("AshRound", Round); }


        internal static bool Hang(Battle b, Unit t)
        {
            if (!AllyRules.Takes(b, t, AllyFields.Ash)) return false;
            t.States.Put(new AshedState(b.Round + 1));
            return true;
        }


        public static bool Now(Unit u, int round)
        {
            AshedState s = u != null ? u.State<AshedState>() : null;
            return s != null && s.Round > 0 && s.Round == round;
        }
    }
}
