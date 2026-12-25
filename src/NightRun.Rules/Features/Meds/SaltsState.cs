namespace NightRun.Rules
{

    public sealed class SaltsState : UnitState
    {
        public bool Used { get; private set; }

        public SaltsState(bool used) { Used = used; }

        public override string Id { get { return "salts"; } }
        public override Ends Ends { get { return Ends.Trip; } }
        public override bool Blank { get { return !Used; } }
        public override BattleState Copy() { return new SaltsState(Used); }
        public override void Visit(RecVisitor v) { Used = v.B("SaltsUsed", Used); }


        public static bool Spent(StateBag bag)
        {
            SaltsState s = bag.Get<SaltsState>();
            return s != null && s.Used;
        }


        internal static bool Ready(Unit u) { return u.IsAlly && Ready(u.States, u.Items); }

        private static bool Ready(StateBag bag, int[] items) { return !Spent(bag) && items[(int)ItemKind.SmellingSalts] > 0; }

        private static void Take(StateBag bag, int[] items)
        {
            items[(int)ItemKind.SmellingSalts]--;
            bag.Put(new SaltsState(true));
        }


        internal static void Stand(BattleCtx c)
        {
            Take(c.U.States, c.U.Items);
            c.U.Hp = c.B.Cfg.SaltsHp;
            c.B.StatsOf(c.U).SaltsUsed++;
            c.B.Emit(EventType.Revived, c.U.Id, 0, 0, c.U.Pos, c.U.Pos);
            c.Stop = true;
        }


        internal static bool Stand(Loadout lo, RulesConfig c)
        {
            if (!Ready(lo.States, lo.Items)) return false;
            Take(lo.States, lo.Items);
            lo.Hp = c.SaltsHp;
            return true;
        }
    }
}
