namespace NightRun.Rules
{



    public sealed class StruckState : UnitState
    {

        private const int Left = -2;
        internal int By { get; private set; }

        public StruckState() { By = -1; }
        private StruckState(int by) { By = by; }

        public override string Id { get { return "struck_by"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return By == -1; } }
        public override BattleState Copy() { return new StruckState(By); }
        public override void Visit(RecVisitor v) { By = v.I("By", By); }


        internal static void Note(Unit t, Unit credit)
        {
            Write(t, AllyRules.IsFriend(credit) ? credit.Id : -1);
        }


        private static void Write(Unit t, int by) { if (by != -1) t.States.Put(new StruckState(by)); else t.States.Drop<StruckState>(); }


        internal static void Gone(Unit t, Unit who)
        {
            StruckState s = t.State<StruckState>();
            if (s != null && s.By == who.Id) Write(t, Left);
        }


        internal static Unit Of(Battle b, Unit t)
        {
            if (!t.LastHitByPlayer) return null;
            StruckState s = t.State<StruckState>();
            return s == null ? b.Hero : s.By == Left ? null : b.Find(s.By);
        }
    }
}
