using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum PlanWhen
    {
        None,

        Round,

        Rush,

        Extra,

        Again
    }







    internal static class IntentPlan
    {

        internal static bool Make(Battle b, Unit u, PlanWhen when, HashSet<int> claimed, CardKind same = CardKind.None)
        {
            bool held = Fill(b, u, when, claimed, same);
            AttackBreakState.Recast(b, u);
            return held;
        }

        private static bool Fill(Battle b, Unit u, PlanWhen when, HashSet<int> claimed, CardKind same)
        {
            u.Intent = new Intent();
            var c = new BattleCtx(b, u) { When = when, Claimed = claimed, Same = same };
            b.Moments.Planning.Run(c);
            if (c.Stop) return true;

            bool opening = when == PlanWhen.Round || when == PlanWhen.Rush;
            if (opening && u.Panicked) b.PlanPanic(u, claimed);
            else if (when != PlanWhen.Extra && u.Id == b.AlarmRunnerId) b.PlanAlarm(u, claimed);
            else if (when == PlanWhen.Round && b.Investigating(u)) b.PlanInvestigate(u);
            else if (when == PlanWhen.Round && b.PlanChain(u)) { }
            else Hand(b, u, claimed, same);
            return false;
        }


        internal static void Hand(Battle b, Unit u, HashSet<int> claimed, CardKind same)
        {
            if (same != CardKind.None) b.ApplyCard(u, same, claimed);
            else if (u.Brain != null) u.Brain.Plan(b, u, claimed);
        }
    }
}
