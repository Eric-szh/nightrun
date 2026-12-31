namespace NightRun.Rules
{



    public sealed class ClearSaidState : RoomState
    {

        public int Gone { get; private set; }

        public bool Again { get; private set; }

        public ClearSaidState() { }
        private ClearSaidState(int gone, bool again) { Gone = gone; Again = again; }

        public override string Id { get { return "clear_said"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return false; } }
        public override BattleState Copy() { return new ClearSaidState(Gone, Again); }

        public override void Visit(RecVisitor v)
        {
            Gone = v.I("Gone", Gone);
            Again = v.B("Again", Again);
        }


        internal static bool SomeoneLeft(Battle b)
        {
            int gone = 0;
            foreach (Unit u in b.Units) if (!u.IsAlly && (u.Down || u.Surrendered)) gone++;
            ClearSaidState s = b.States.Get<ClearSaidState>();
            if (gone <= (s != null ? s.Gone : 0)) return false;
            if (s == null) b.States.Put(s = new ClearSaidState());
            s.Gone = gone;
            return true;
        }


        internal static void Stir(Battle b)
        {
            ClearSaidState s = b.States.Get<ClearSaidState>();
            if (s != null) s.Again = true;
        }


        internal static void Said(Battle b) { b.States.Get<ClearSaidState>().Again = false; }


        internal static bool Stirred(Battle b)
        {
            ClearSaidState s = b.States.Get<ClearSaidState>();
            return s != null && s.Again;
        }
    }
}
