using System;

namespace NightRun.Rules
{




    public abstract class AllyLeft
    {

        public int Hp = -1;

        public int Ap = -1, ApRound;

        public int Pain, Stun;

        public ArmorPiece[] Worn;

        public StateBag States = new StateBag();


        internal void Take(Battle b, Unit u)
        {
            Hp = Math.Max(0, u.Hp);
            Ap = u.AP;
            ApRound = b.Round;
            Pain = u.Pain;
            Stun = u.StunTurns;
            Worn = u.Kit != null ? u.Kit.CopyPieces() : null;
            States = new StateBag();
            for (int i = 0; i < u.States.Count; i++)
            {
                BattleState s = u.States[i];
                if (!StateDefs.OldKeys(s) && (s.Ends == Ends.Trip || s.Ends == Ends.Room) && !(s is AllyItemState || s is AllyPlacedState || s is AllyStaysState)) States.Put(s.Copy());
            }
        }


        internal void Give(Battle b, AllyDef d, Unit u, int ap, bool again)
        {
            for (int i = 0; i < States.Count; i++) if (!StateDefs.OldKeys(States[i])) u.States.Put(States[i].Copy());
            RatTraitBattle.Placed(u);
            u.States.Drop<AllyPlacedState>();
            u.MaxHp = AllyRules.FullHp(b, d, u);
            u.Hp = Hp < 0 ? u.MaxHp : Math.Max(1, Math.Min(u.MaxHp, Hp));
            AllyRules.Dress(b, d, u, Worn, again);
            u.AP = AllyRules.ApOnPlace(b, d, u, ap);
            if (u.FeelsPain) u.Pain = Pain;
            u.StunTurns = Stun;
        }


        protected AllyLeft Twin()
        {
            var x = (AllyLeft)MemberwiseClone();
            x.States = States.Copy();
            x.Worn = Worn == null ? null : Array.ConvertAll(Worn, p => p.Clone());
            return x;
        }


        internal void LeaveRoom()
        {
            ApRound = 0;
            Stun = 0;
            States = States.Carry();
        }




        protected void VisitNumbers(RecVisitor v)
        {
            Hp = v.I("Hp1", Hp + 1) - 1;
            Ap = v.I("Ap1", Ap + 1) - 1;
            ApRound = v.I("ApRound", ApRound);
            Pain = v.I("Pain", Pain);
            Stun = v.I("Stun", Stun);
        }


        protected void VisitWorn(RecVisitor v)
        {
            if (v.Reading || Worn != null) Worn = RecCodec.ArmorPieces(v, "Worn", Worn);
            v.States("states", States);
        }
    }
}
