namespace NightRun.Rules
{

    public enum FreeUse { None, Aim, Aid, Reload, Pillbox, LightHit, Toolbox }


    internal struct ActionPrice
    {
        public int Ap, DisengageAp, FreeSteps, Stamina, Charge, Kcal, Water;
        public FreeUse Free;
        public bool EndsAp;
    }


    internal sealed class ActionPlan
    {

        public BattleAction Do;
        public int Hand = -1, Hand2 = -1;
        public HeldItem Held;
        public Unit Target, Target2;
        public Pos Cell;
        public BandPlan Band;

        public int Index;
        public AmmoKind Rounds;
        public FireMode Mode;

        public System.Collections.Generic.List<Pos> Cells;

        public bool Again;

        public bool ToCartel;

        public ActDef Act;
        public ActChoice Choice;

        internal string WhyUndone { get { return Act != null ? ActDef.Refused : "reach"; } }

        public bool Grenade;
    }




    public readonly struct ActionQuote
    {
        public readonly bool Allowed;

        public readonly string Why;

        public readonly int Need, Have;

        public readonly int BaseAp, BreakGripAp, DisengageAp, Ap;
        public readonly int FreeSteps, Stamina;
        public readonly int Charge, Kcal, Water;
        public readonly FreeUse Free;

        public readonly bool EndsAp;
        internal readonly ActionPlan Plan;

        public readonly AllyText Says;



        public bool ShortOfAp { get { return !Allowed && WhyCodes.Has(Why) && WhyCodes.Number(Why) == WhyNumber.Ap; } }

        public bool ShortOfPoints { get { return ShortOfAp || (!Allowed && WhyCodes.Has(Why) && WhyCodes.Number(Why) == WhyNumber.Stamina); } }

        public bool ShortOfOwnAp { get { return !Allowed && Why == "ap"; } }

        public bool OutOfReach { get { return !Allowed && Why == "reach"; } }

        public bool NoCell { get { return !Allowed && Why == "nocell"; } }

        public bool BandOnly { get { return !Allowed && Why == "band"; } }



        internal ActionQuote WithGrip(int grip)
        {
            if (!Allowed) return Why == "ap" ? No(Why, Need + grip, Have + grip) : this;
            return new ActionQuote(null, 0, 0, new ActionPrice { Ap = BaseAp, DisengageAp = DisengageAp, FreeSteps = FreeSteps, Stamina = Stamina, Charge = Charge, Kcal = Kcal, Water = Water, Free = Free, EndsAp = EndsAp }, grip, Plan);
        }

        private ActionQuote(string why, int need, int have, ActionPrice p, int grip, ActionPlan plan, AllyText says = null)
        {
            Says = says;
            Allowed = why == null; Why = why; Need = need; Have = have;
            BaseAp = p.Ap; BreakGripAp = grip; DisengageAp = p.DisengageAp; Ap = p.Ap + grip + p.DisengageAp;
            FreeSteps = p.FreeSteps; Stamina = p.Stamina; Charge = p.Charge; Kcal = p.Kcal; Water = p.Water;
            Free = p.Free; EndsAp = p.EndsAp; Plan = plan;
        }

        internal static ActionQuote No(string why, int need = 0, int have = 0) { return new ActionQuote(why, need, have, default(ActionPrice), 0, null); }
        internal static ActionQuote No(string why, AllyText says) { return new ActionQuote(why, 0, 0, default(ActionPrice), 0, null, says); }
        internal static ActionQuote Yes(ActionPlan plan, ActionPrice price) { return new ActionQuote(null, 0, 0, price, 0, plan); }
    }
}
