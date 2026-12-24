using System;

namespace NightRun.Rules
{




    public sealed class SuppressedState : UnitState
    {
        public int Layers { get; private set; }

        public int Extra { get; private set; }

        public int Due { get; private set; }

        public int ApRound { get; private set; }

        public SuppressedState(int layers, int extra, int apRound) { Layers = layers; Extra = extra; ApRound = apRound; }

        public override string Id { get { return "suppress"; } }
        public override Ends Ends { get { return Ends.Acted; } }
        public override bool Blank { get { return Layers == 0 && Extra == 0 && Due == 0 && ApRound == 0; } }
        public override BattleState Copy() { return new SuppressedState(Layers, Extra, ApRound) { Due = Due }; }


        public override void Visit(RecVisitor v) { VisitLayers(v); VisitExtra(v); VisitApRound(v); }
        internal void VisitLayers(RecVisitor v) { Layers = v.I("SuppressLayers", Layers); Due = v.I("SuppressDue", Due); }
        internal void VisitExtra(RecVisitor v) { Extra = v.I("PinnedExtraCells", Extra); }
        internal void VisitApRound(RecVisitor v) { ApRound = v.I("PinnedApRound", ApRound); }


        public static int LayersOn(Unit u)
        {
            SuppressedState s = u.State<SuppressedState>();
            return s != null ? s.Layers : 0;
        }


        public static int ApRoundOf(Unit u)
        {
            SuppressedState s = u.State<SuppressedState>();
            return s != null ? s.ApRound : 0;
        }


        internal static void Pin(Unit u, int layers, int extra)
        {
            SuppressedState s = On(u);
            s.Layers += layers;
            s.Extra += extra;
        }


        internal static void PinAp(Unit u, int round) { On(u).ApRound = round; }


        internal static void Mark(Unit u)
        {
            SuppressedState s = u.State<SuppressedState>();
            if (s != null) s.Due = s.Layers;
        }

        internal override bool OnEnd(Battle b, Unit u)
        {
            Layers = Math.Max(0, Layers - Due);
            Due = 0;
            Extra = 0;
            return false;
        }

        private static SuppressedState On(Unit u)
        {
            SuppressedState s = u.State<SuppressedState>();
            if (s == null) u.States.Put(s = new SuppressedState(0, 0, 0));
            return s;
        }
    }
}
