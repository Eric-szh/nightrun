namespace NightRun.Rules
{




    public sealed class AlertSpillState : RoomState
    {
        private int _units;

        public AlertSpillState(int units) { _units = units; }

        public int Units { get { return _units; } }

        public static int Of(StateBag bag) { AlertSpillState s = bag.Get<AlertSpillState>(); return s == null ? 0 : s.Units; }

        public static void Keep(StateBag bag, int units)
        {
            if (units == Of(bag)) return;
            if (units == 0) bag.Drop<AlertSpillState>();
            else bag.Put(new AlertSpillState(units));
        }
        public override string Id { get { return "alert_spill"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _units == 0; } }
        public override BattleState Copy() { return new AlertSpillState(_units); }
        public override void Visit(RecVisitor v) { _units = v.I("Units", _units); }
    }
}
