using System;

namespace NightRun.Rules
{





    internal readonly struct MoveBudget
    {
        public readonly int Ap, Sprints, FreeSteps;

        public readonly int Step, Disengage;

        private MoveBudget(int ap, int sprints, int freeSteps, int step, int disengage)
        {
            Ap = ap; Sprints = sprints; FreeSteps = freeSteps; Step = step; Disengage = disengage;
        }

        public static MoveBudget Of(Battle b, Unit by) { return Of(b, by, by.AP); }


        public static MoveBudget Of(Battle b, Unit by, int ap)
        {
            bool eased = AllyRules.IsFriend(by) || (b.Cfg.MeleeIgnoresEngage && Battle.HoldsMelee(by));
            int leave = eased ? 0 : b.Priced(by, Stat.Ap, Ways.PayLeave, Math.Max(0, b.Cfg.DisengageExtraAp));
            return new MoveBudget(ap, by.SprintMoves, by.FreeSteps, b.Cfg.CostOther, leave);
        }


        public int Cost(bool engaged) { return Sprints > 0 ? 0 : Step + (engaged ? Disengage : 0); }


        public int Reach(bool engaged, int cells) { return Ap >= Cost(engaged) ? cells : Math.Min(FreeSteps, cells); }


        public ActionPrice Price(int steps, bool engaged)
        {
            if (Sprints <= 0 && steps > 0 && steps <= FreeSteps) return new ActionPrice { FreeSteps = steps };
            int all = Cost(engaged), extra = Sprints > 0 || !engaged ? 0 : Disengage;
            return new ActionPrice { Ap = all - extra, DisengageAp = extra };
        }


        public bool FreeUsable { get { return Sprints <= 0 && FreeSteps > 0; } }


        public MoveBudget AfterWalk(bool engaged) { return new MoveBudget(Ap - Cost(engaged), Math.Max(0, Sprints - 1), FreeSteps, Step, Disengage); }


        public int PlainWalks(int keep) { return Ap <= keep ? 0 : Step <= 0 ? 9 : (Ap - keep) / Step; }
    }
}
