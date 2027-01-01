namespace NightRun.Rules
{



    public sealed class StruckState : UnitState
    {

        private const int Left = -2;
        internal int By { get; private set; }

        internal GunRef Gun { get; private set; }

        public StruckState() { By = -1; }
        private StruckState(int by, GunRef gun) { By = by; Gun = gun; }

        public override string Id { get { return "struck_by"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return By == -1 && Gun.No == 0; } }
        public override BattleState Copy() { return new StruckState(By, Gun); }
        public override void Visit(RecVisitor v) { By = v.I("By", By); Gun = new GunRef(v.S("Gun", Gun.Id), v.I("GunNo", Gun.No)); }


        internal static void Note(Unit t, Unit credit, GunRef gun)
        {
            Write(t, AllyRules.IsFriend(credit) ? credit.Id : -1, credit != null && gun.No != 0 ? gun : default(GunRef));
        }


        private static void Write(Unit t, int by, GunRef gun) { if (by != -1 || gun.No != 0) t.States.Put(new StruckState(by, gun)); else t.States.Drop<StruckState>(); }


        internal static void Gone(Unit t, Unit who)
        {
            StruckState s = t.State<StruckState>();
            if (s != null && s.By == who.Id) Write(t, Left, s.Gun);
        }


        internal static WeaponSpec GunOf(Battle b, Unit t)
        {
            StruckState s = t.LastHitByPlayer ? t.State<StruckState>() : null;
            if (s == null || s.Gun.No == 0) return null;
            foreach (Unit a in b.Units)
                if (a.IsAlly) foreach (HeldItem h in a.Hands) if (h != null && h.Weapon != null && h.Weapon.No == s.Gun.No) return h.Weapon;
            return null;
        }


        internal static Unit Of(Battle b, Unit t)
        {
            if (!t.LastHitByPlayer) return null;
            StruckState s = t.State<StruckState>();
            return s == null || s.By == -1 ? b.Hero : s.By == Left ? null : b.Find(s.By);
        }
    }
}
