namespace NightRun.Rules
{






    public sealed class SantaHatState : RoomState
    {
        public const string ItemId = "nightrun.santa_hat";

        public const int Price = 30;

        private bool _worn, _came, _used, _foes, _planned;

        private int _due, _who;

        public override string Id { get { return "santa_hat"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return !_worn && !_came && !_used && !_foes && !_planned && _due == 0 && _who == 0; } }
        public override BattleState Copy() { return (SantaHatState)MemberwiseClone(); }

        public override void Visit(RecVisitor v)
        {
            _worn = v.B("Worn", _worn);
            _came = v.B("Came", _came);
            _used = v.B("Used", _used);
            _foes = v.B("Foes", _foes);
            _planned = v.B("Planned", _planned);
            _due = v.I("Due", _due);
            _who = v.I("Who", _who);
        }


        public static bool Gaping(Battle b, Unit u)
        {
            SantaHatState s = b != null ? b.States.Get<SantaHatState>() : null;
            return s != null && u != null && !u.IsAlly && s._who == u.Id && u.StunTurns > 0;
        }


        public static bool Worn(Battle b)
        {
            SantaHatState s = b.States.Get<SantaHatState>();
            return s != null && s._worn;
        }


        public static void Wear(Battle b, bool on)
        {
            SantaHatState s = b.States.Get<SantaHatState>();
            if (s != null) s._worn = on && s._came;
        }


        internal static void RoomIn(Battle b, Loadout lo, RoomMemory mem)
        {
            bool used = mem != null && mem.SantaHatUsed;
            if (lo.SantaHat || used) b.States.Put(new SantaHatState { _worn = lo.SantaHat, _came = lo.SantaHat, _used = used });
        }

        internal static void RoomOut(Battle b, RoomMemory m, RoomMemory prev)
        {
            SantaHatState s = b.States.Get<SantaHatState>();
            m.SantaHatUsed = (prev != null && prev.SantaHatUsed) || (s != null && s._used);
        }


        internal static void Noticed(Battle b, Unit u)
        {
            SantaHatState s = b.States.Get<SantaHatState>();
            if (s == null || !s._worn) return;

            Unit held = s._due != 0 ? s.Find(b, s._due) : null;
            if (held != null && b.StunFreeNext(held)) { s._used = false; s._due = 0; }
            if (s._used || u.IsAlly || u.Pest || b.StunFreeNow(u) || b.StunFreeNext(u)) return;
            s._used = true;
            u.Warned = true;
            u.Rushed = true;

            if (!s._planned || (!s._foes && u.Mood == Mood.Challenging)) s.Daze(b, u);
            else s._due = u.Id;
        }

        private void Daze(Battle b, Unit u)
        {
            _who = u.Id;
            AttackResolver.Daze(b, u, 1);
        }


        internal static void FoesBegin(Battle b)
        {
            SantaHatState s = b.States.Get<SantaHatState>();
            if (s != null) s._foes = true;
        }


        internal static void Planned(Battle b)
        {
            SantaHatState s = b.States.Get<SantaHatState>();
            if (s != null) s._planned = true;
        }


        internal static void NewRound(Battle b)
        {
            SantaHatState s = b.States.Get<SantaHatState>();
            if (s == null) return;
            s._foes = s._planned = false;

            if (b.Round > 1) s._who = 0;
            if (s._due == 0) return;
            Unit u = s.Find(b, s._due);
            s._due = 0;
            if (u == null || u.Down || u.Surrendered || u.Panicked) return;
            if (u.Mood != Mood.Hostile && u.Mood != Mood.Challenging) { s._used = false; return; }

            if (b.StunFreeNow(u)) { s._used = false; return; }
            s.Daze(b, u);
        }

        private Unit Find(Battle b, int id)
        {
            foreach (Unit u in b.Units) if (u.Id == id) return u;
            return null;
        }
    }
}
