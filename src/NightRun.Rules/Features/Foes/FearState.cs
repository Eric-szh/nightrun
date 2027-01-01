using System;

namespace NightRun.Rules
{




    public sealed class FearState : UnitState
    {

        public int Left { get; private set; }

        public int Calm { get; private set; }


        private bool _waiting;

        public FearState(int left, int calm, bool waiting = false) { Left = left; Calm = calm; _waiting = waiting; }

        public override string Id { get { return "fear"; } }
        public override Ends Ends { get { return Ends.Round; } }
        public override bool Blank { get { return Left == 0 && Calm == 0; } }
        public override BattleState Copy() { return new FearState(Left, Calm, _waiting); }

        public override void Visit(RecVisitor v)
        {
            Left = v.I("FearLeft", Left);
            Calm = v.I("FearCalm", Calm);
            _waiting = v.B("FearWait", _waiting);
        }


        public static int LeftOn(Unit u)
        {
            FearState s = u != null ? u.State<FearState>() : null;
            return s != null ? s.Left : 0;
        }


        internal static bool Hang(Battle b, Unit u)
        {
            if (u.IsAlly || u.Down) return false;
            FearState s = u.State<FearState>();
            if (s != null && (s.Left > 0 || s.Calm == b.Round)) return false;
            int rounds = b.IsChief(u) ? b.Cfg.FearBossRounds : b.Cfg.FearRounds;
            u.States.Put(new FearState(rounds, 0, true));
            b.Emit(EventType.Feared, u.Id, 0, rounds, u.Pos, u.Pos);
            b.Replan(u);
            return true;
        }


        internal static void Turn(Unit u)
        {
            FearState s = u.State<FearState>();
            if (s != null) s._waiting = false;
        }

        internal override bool OnEnd(Battle b, Unit u)
        {
            if (Left == 0) return false;
            if (_waiting) return false;
            if (--Left > 0) return false;
            Calm = b.Round + 1;
            if (!u.Down) b.Emit(EventType.FearWorn, u.Id, 0, 0, u.Pos, u.Pos);
            return false;
        }


        internal static Pos YouAt(Battle b, Unit target, Pos at) { return target == b.Hero ? at : b.Hero.Pos; }





        internal static bool Shies(Battle b, Unit u, Pos from, Pos to, Pos? you = null)
        {
            if (LeftOn(u) == 0) return false;
            Pos at = you ?? b.Hero.Pos;
            return b.Grid.Distance(to, at) < b.Grid.Distance(from, at) || Battle.Cheb(to, at) < Battle.Cheb(from, at);
        }


        internal static Func<Pos, bool> Walls(Battle b, Unit u, Func<Pos, bool> plain, Pos? you = null)
        {
            if (LeftOn(u) == 0) return plain;
            Pos from = u.Pos, at = you ?? b.Hero.Pos;
            return q => plain(q) || Shies(b, u, from, q, at);
        }
    }
}
