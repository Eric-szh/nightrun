namespace NightRun.Rules
{




    public sealed class ChallengedState : UnitState
    {
        private int _who = Battle.HeroId;

        public ChallengedState(int who) { _who = who; }

        public override string Id { get { return "challenged"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _who == Battle.HeroId; } }
        public override BattleState Copy() { return new ChallengedState(_who); }
        public override void Visit(RecVisitor v) { _who = v.I("Who", _who); }


        internal static void Ask(Unit u, Unit who)
        {
            if (who.Id == Battle.HeroId) u.States.Drop<ChallengedState>();
            else u.States.Put(new ChallengedState(who.Id));
        }


        internal static Unit Of(Battle b, Unit u)
        {
            ChallengedState s = u.State<ChallengedState>();
            Unit t = s == null ? b.Hero : b.Find(s._who);
            return t != null && Battle.InPlay(t) ? t : null;
        }
    }
}
