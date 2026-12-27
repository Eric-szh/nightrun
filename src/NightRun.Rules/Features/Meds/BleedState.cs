namespace NightRun.Rules
{




    public sealed class BleedState : UnitState
    {
        public bool On { get; private set; }

        public int Left { get; private set; }


        public int TickedRound { get; private set; }

        public BleedState(bool on, int left) { On = on; Left = left; }

        public override string Id { get { return "bleed"; } }
        public override Ends Ends { get { return Ends.Round; } }
        public override bool Blank { get { return !On && Left == 0; } }
        public override BattleState Copy() { return new BleedState(On, Left) { TickedRound = TickedRound }; }

        public override void Visit(RecVisitor v)
        {
            On = v.B("Bleeding", On);
            Left = v.I("BleedLeft", Left);
            TickedRound = v.I("BleedRound", TickedRound);
        }


        internal override BattleState Carry() { return On ? Copy() : null; }


        public static bool Now(StateBag bag)
        {
            BleedState s = bag.Get<BleedState>();
            return s != null && s.On;
        }


        public static int LeftOf(StateBag bag)
        {
            BleedState s = bag.Get<BleedState>();
            return s != null ? s.Left : 0;
        }


        internal static bool Takes(Battle b, Unit u) { return AllyRules.Takes(b, u, AllyFields.Bleed); }


        internal static void Start(Battle b, Unit u)
        {
            if ((b.CheatGod && b.IsYou(u)) || !Takes(b, u)) return;
            if (u.Dressing != null && u.Dressing.Wrapped) return;
            if (b.Dummies && !u.IsAlly && u.Gun != null) return;
            bool was = Now(u.States);
            if (was && !u.IsAlly) return;
            u.States.Put(new BleedState(true, u.IsAlly ? b.Cfg.BleedTurns : 0));
            if (!was) b.Emit(EventType.BleedStart, u.Id, 0, 0, u.Pos, u.Pos);
        }


        internal static void Stop(Unit u)
        {
            BleedState s = u.State<BleedState>();
            if (s == null) return;
            s.On = false;
            if (u.IsAlly) s.Left = 0;
            if (s.Blank) u.States.Drop<BleedState>();
        }

        internal override bool OnEnd(Battle b, Unit u)
        {
            if (!On) return false;
            if (!u.IsAlly)
            {
                if (TickedRound == b.Round) return false;
                TickedRound = b.Round;
            }
            b.LoseHp(u, b.Cfg.BleedPerTurn, HpLoss.Bleed, 0, b.Cfg.BleedPerTurn);
            if (!u.IsAlly || b.Cfg.BleedTurns <= 0 || b.IsOver || u.Down || !On) return false;
            if (Left <= 0) Left = b.Cfg.BleedTurns;
            if (--Left > 0) return false;
            On = false;
            b.Emit(EventType.BleedStopped, u.Id, 0, 0, u.Pos, u.Pos);
            return true;
        }
    }
}
