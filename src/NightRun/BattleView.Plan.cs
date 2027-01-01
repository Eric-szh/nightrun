using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {
        private enum AttackWay { Zap, Shoot, Melee, Charge }

        private struct AttackPlan
        {
            public AttackWay Way;
            public BattleAction Action;
            public bool Ok;
            public bool Band;
            public bool NoCell;
        }


        private static AttackWay WayOf(Unit t)
        {
            if (ZapGunHand() >= 0) return AttackWay.Zap;
            if (GunHand() >= 0) return AttackWay.Shoot;
            return _b.MyMeleeReaches(MeleeHand(), t) ? AttackWay.Melee : AttackWay.Charge;
        }


        private static BattleAction StrikeAction(Unit t)
        {
            switch (WayOf(t))
            {
                case AttackWay.Zap: return BattleAction.Zap(ZapGunHand(), t.Id);
                case AttackWay.Shoot: return BattleAction.Shoot(GunHand(), t.Id);
                default: return BattleAction.Melee(MeleeHand(), t.Id);
            }
        }

        private static AttackPlan PlanAttack(Unit t)
        {
            var plan = new AttackPlan { Way = WayOf(t), Action = StrikeAction(t) };
            string why;
            if (plan.Way == AttackWay.Shoot)
            {
                ActionQuote q = PlayScreen.Asked.Quote(Mine(plan.Action));
                plan.Ok = q.Allowed;
                plan.Band = !q.Allowed && q.BandOnly;
            }
            else if (plan.Way != AttackWay.Charge) plan.Ok = CanDo(plan.Action, out why);
            else
            {
                plan.NoCell = MeleeNoCell(MeleeHand(), t);

                if (!plan.NoCell) plan.Action = NearestLanding(t, ChargeTo(MeleeHand(), t), out plan.Ok);
            }
            return plan;
        }
    }
}
