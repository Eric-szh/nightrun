namespace NightRun.Rules
{




    public sealed class HookedState : UnitState
    {
        private int _by;

        public HookedState(int by) { _by = by; }

        internal static void Hang(Unit u, int by) { u.States.Put(new HookedState(by)); }

        public override string Id { get { return "cane_hooked"; } }
        public override Ends Ends { get { return Ends.Round; } }
        public override bool Blank { get { return false; } }
        public override BattleState Copy() { return new HookedState(_by); }
        public override void Visit(RecVisitor v) { _by = v.I("By", _by); }


        internal sealed class Taker : BulletTaker
        {
            internal override bool Covers(Battle b, TakeAsk a) { return !a.By.IsAlly && a.At.IsAlly && !a.Passed; }

            internal override bool Takes(Battle b, TakeAsk a, Unit u)
            {
                HookedState s = u.States.Get<HookedState>();
                return s != null && s._by == a.At.Id && u.StunTurns > 0 && !u.Down && u.Body == BodyState.Up && b.Grid.Adjacent(a.Cell, u.Pos);
            }

            internal override int Far(Battle b, TakeAsk a, Unit u) { return b.Grid.RangeCells(a.Cell, u.Pos); }
        }
    }
}
