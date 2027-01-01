using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class LinkedState : UnitState
    {
        private int _a, _b, _until;

        public LinkedState() { _a = _b = -1; }
        private LinkedState(int a, int b, int until) { _a = a; _b = b; _until = until; }

        public override string Id { get { return "linked"; } }
        public override Ends Ends { get { return Ends.TurnEnd; } }
        public override bool Blank { get { return _a < 0; } }
        public override BattleState Copy() { return new LinkedState(_a, _b, _until); }
        public override void Visit(RecVisitor v) { _a = v.I("A", _a); _b = v.I("B", _b); _until = v.I("Until", _until); }


        internal static void Tie(Battle b, Unit by, Unit t)
        {
            by.States.Drop<LinkedState>();
            Unit to = Partner(b, t);
            if (to == null) return;
            by.States.Put(new LinkedState(t.Id, to.Id, b.Round + b.Cfg.LinkRounds));
            b.Emit(EventType.Linked, t.Id, to.Id, 0, t.Pos, to.Pos);
        }


        private static Unit Partner(Battle b, Unit t)
        {
            Unit best = null;
            int near = int.MaxValue;
            foreach (Unit u in b.Units)
            {
                if (u == t || u.IsAlly || !Up(b, u) || !u.Pest && u.Mood != Mood.Hostile) continue;
                if (!b.Grid.Within(t.Pos, u.Pos, b.Cfg.LinkRange) || !b.Grid.LineOfSight(t.Pos, u.Pos, b.ClosedDoorAt)) continue;
                int dx = u.Pos.X - t.Pos.X, dy = u.Pos.Y - t.Pos.Y, d = dx * dx + dy * dy;
                if (d < near || d == near && u.Id < best.Id) { best = u; near = d; }
            }
            return best;
        }


        private static bool Up(Battle b, Unit u) { return u != null && !u.Down && !u.Surrendered && !u.Panicked && !b.PainStuck(u); }


        internal static Unit Other(Battle b, Unit by, Unit t)
        {
            LinkedState s = by.State<LinkedState>();
            if (s == null || t.Id != s._a && t.Id != s._b) return null;
            Unit o = b.Find(t.Id == s._a ? s._b : s._a);
            return Up(b, o) ? o : null;
        }


        internal static void Check(Battle b, Unit by)
        {
            LinkedState s = by.State<LinkedState>();
            if (s != null && !s.Live(b)) by.States.Drop<LinkedState>();
        }

        private bool Live(Battle b) { return Up(b, b.Find(_a)) && Up(b, b.Find(_b)); }


        public static List<KeyValuePair<Unit, Unit>> Pairs(Battle b)
        {
            var list = new List<KeyValuePair<Unit, Unit>>();
            foreach (Unit u in b.Units)
            {
                LinkedState s = u.IsAlly ? u.State<LinkedState>() : null;
                if (s != null && s.Live(b)) list.Add(new KeyValuePair<Unit, Unit>(b.Find(s._a), b.Find(s._b)));
            }
            return list;
        }

        internal override bool OnEnd(Battle b, Unit u) { return b.Round >= _until || !Live(b); }
    }
}
