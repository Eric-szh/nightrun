using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal static partial class ActionDesk
    {
        private static ActionQuote CheckMove(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            int free = b.FreeStepsTo(actor, a.Cell);
            ActionPrice price = MoveBudget.Of(b, actor).Price(free, b.EngagedFoesAt(actor.Pos).Count > 0);
            if (!Ap(actor, price.Ap + price.DisengageAp, out no)) return no;
            if (!b.CanWalkTo(actor, a.Cell, b.MoveCellsOf(actor))) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a }, price);
        }


        private static bool PerformMove(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            if (!h.WalkTo(actor, q.Plan.Do.Cell, b.MoveCellsOf(actor))) return false;
            Pay(actor, q);
            if (q.FreeSteps == 0 && actor.SprintMoves > 0) actor.SprintMoves--;
            if (b.HasExit && actor.Pos == b.Exit && b.IsYou(actor)) h.ReachedExit();
            return true;
        }


        private static ActionQuote CheckCharge(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            if (actor.ChargeUsed) return ActionQuote.No("used");
            if (!CanPay(b, actor, ActionType.Charge, -1, out price, out no)) return no;
            if (b.BothHandsOnGunOf(actor) || TwoHands.Blocked(actor.Hands, a.Hand)) return ActionQuote.No("twohand");
            WeaponSpec w = b.WeaponInHand(actor, a.Hand);
            Unit t = b.Find(a.TargetId);
            if (w == null || !w.IsMelee) return ActionQuote.No("weapon");
            string why;
            if (b.ZapMeleeBlocked(actor, w, a.Hand, out why)) return ActionQuote.No(why);
            if (t == null || (t.Down && !t.Captive) || t.IsAlly) return ActionQuote.No("target");
            if (!b.Grid.InBounds(a.Cell) || !b.MeleeReachesFrom(a.Cell, w, t.Pos)) return ActionQuote.No("reach");
            if (!b.CanWalkTo(actor, a.Cell, b.ChargeCellsOf(actor))) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, price);
        }



        internal static bool ChargeStrikes(Battle b, Unit actor, WeaponSpec w, Unit t)
        {
            return !actor.Down && !b.IsOver && !(t.Down && !t.Captive) && b.MeleeReachesFrom(actor.Pos, w, t.Pos);
        }

        private static bool PerformCharge(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit t = q.Plan.Target;
            WeaponSpec w = b.WeaponInHand(actor, a.Hand);
            int dmgPct = b.ChargeDamagePct(actor.Pos, t.Pos);
            if (!h.WalkTo(actor, a.Cell, b.ChargeCellsOf(actor), t.Id)) return false;
            Pay(actor, q);
            actor.ChargeUsed = true;
            if (!ChargeStrikes(b, actor, w, t)) return true;
            int nth = b.Attacked(actor);
            List<Unit> up = h.StandCaptives();
            try { b.ResolveAttack(AttackSpecs.Charge(b, actor, w, t, a.Hand, dmgPct, nth)); }
            finally { h.SeatCaptives(up); }
            return true;
        }


        private static ActionQuote CheckSprint(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            if (!b.NoArmorWornOf(actor)) return ActionQuote.No("armor");
            if (actor.SprintMoves > 0) return ActionQuote.No("already");
            if (b.TrippedOf(actor)) return ActionQuote.No("tripped");
            if (!CanPay(b, actor, ActionType.Sprint, -1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, price);
        }

        private static void PerformSprint(Battle b, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            actor.SprintMoves = b.Cfg.SprintFreeMoves;
            b.Emit(EventType.Sprinted, actor.Id, 0, b.Cfg.SprintFreeMoves, actor.Pos, actor.Pos);
        }

        private static ActionQuote CheckLeave(Battle b, Unit actor, BattleAction a)
        {




            bool atDoor = actor.Pos == b.Entry || (b.HasExit && actor.Pos == b.Exit && b.ObjectiveDone);

            if (b.Corridor) atDoor = actor.Pos == b.Entry || (b.HasExit && actor.Pos == b.Exit);
            if (!atDoor && (b.Corridor || !(b.ObjectiveDone && b.Cleared))) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a }, default(ActionPrice));
        }

        private static void PerformLeave(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            h.HoldSurvives();
            foreach (Unit d in b.Units) if (b.Dazed(d)) h.WakeDazed(d);
            b.Outcome = Outcome.Left;
            b.Emit(EventType.Left, actor.Id, 0, 0, actor.Pos, actor.Pos);
        }


        private static ActionQuote CheckShed(Battle b, Unit actor, BattleAction a)
        {
            if (!b.PerkShed || !b.IsYou(actor)) return ActionQuote.No("perk");
            if (actor.AP < b.Cfg.ActionPoints) return ActionQuote.No("ap", b.Cfg.ActionPoints, actor.AP);
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = actor.AP, EndsAp = true });
        }

        private static void PerformShed(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            h.HoldSurvives();
            foreach (Unit d in b.Units) if (b.Dazed(d)) h.WakeDazed(d);
            b.ShedBag = true;
            b.Outcome = Outcome.Left;
            b.Emit(EventType.Left, actor.Id, 0, 0, actor.Pos, actor.Pos);
        }
    }
}
