using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal static partial class ActionDesk
    {
        private static ActionQuote CheckMove(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            int free = b.FreeStepsTo(actor, a.Cell, a.Way);
            ActionPrice price = MoveBudget.Of(b, actor).Price(free, b.EngagedFoesAt(actor.Pos).Count > 0);
            if (!Ap(actor, price.Ap + price.DisengageAp, out no)) return no;
            if (!b.CanWalkTo(actor, a.Cell, b.MoveCellsOf(actor), a.Way)) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a }, price);
        }


        private static bool PerformMove(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            if (!h.WalkTo(actor, q.Plan.Do.Cell, b.MoveCellsOf(actor), way: q.Plan.Do.Way)) return false;
            Pay(actor, q);
            if (q.FreeSteps == 0 && actor.SprintMoves > 0) actor.SprintMoves--;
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
            if (a.TargetId < 0) return CheckRam(b, actor, a, w, price);
            if (!CanTarget(t)) return ActionQuote.No("target");
            if (!CanWalkIn(b, actor, a, t)) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, price);
        }


        private static ActionQuote CheckRam(Battle b, Unit actor, BattleAction a, WeaponSpec w, ActionPrice price)
        {
            if (!w.Has(MeleeFx.Ram) || !b.Rammable(a.Cell, a.Cell2)) return ActionQuote.No("target");
            if (b.Grid.RangeCells(actor.Pos, a.Cell2) < b.Cfg.ChargeRunupCells) return ActionQuote.No("reach");
            if (!b.CanWalkTo(actor, a.Cell, b.WalkInCells(actor, a.Type))) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a }, price);
        }




        private static bool CanWalkIn(Battle b, Unit actor, BattleAction a, Unit t)
        {
            return b.Grid.InBounds(a.Cell) && ReachesFrom(b, actor, a, a.Cell, t)
                && (!ActionTraits.WalksIn(a, actor) || b.CanWalkTo(actor, a.Cell, b.WalkInCells(actor, a.Type)));
        }

        private static bool ReachesFrom(Battle b, Unit actor, BattleAction a, Pos from, Unit t)
        {
            return a.Type == ActionType.Cqb ? b.Grid.Adjacent(from, t.Pos) : b.MeleeReachesFrom(from, b.WeaponInHand(actor, a.Hand), t.Pos);
        }


        private static bool CanTarget(Unit t) { return t != null && !t.IsAlly && (!t.Down || t.Captive); }


        private static void Blow(IActionHost h, System.Action strike)
        {
            List<Unit> up = h.StandCaptives();
            try { strike(); }
            finally { h.SeatCaptives(up); }
        }


        internal static bool WalkIn(Battle b, IActionHost h, Unit actor, BattleAction a)
        {
            return !ActionTraits.WalksIn(a, actor) || h.WalkTo(actor, a.Cell, b.WalkInCells(actor, a.Type), a.TargetId);
        }



        internal static bool Strikes(Battle b, Unit actor, BattleAction a, Unit t)
        {
            return !actor.Down && !b.IsOver && !(t.Down && !t.Captive) && ReachesFrom(b, actor, a, actor.Pos, t);
        }

        private static bool PerformCharge(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit t = q.Plan.Target;
            WeaponSpec w = b.WeaponInHand(actor, a.Hand);
            if (a.TargetId < 0) return PerformRam(b, h, actor, q, w);
            int dmgPct = b.ChargeDamagePct(actor.Pos, t.Pos);
            if (!WalkIn(b, h, actor, a)) return false;
            Pay(actor, q);
            actor.ChargeUsed = true;
            if (!Strikes(b, actor, a, t)) return true;
            int nth = b.Attacked(actor);
            Blow(h, () => b.ResolveAttack(AttackSpecs.Charge(b, actor, w, t, SwingHand(actor, a), dmgPct, nth)));
            return true;
        }

        private static bool PerformRam(Battle b, IActionHost h, Unit actor, in ActionQuote q, WeaponSpec w)
        {
            BattleAction a = q.Plan.Do;
            int dmgPct = b.ChargeDamagePct(actor.Pos, a.Cell2);
            if (!WalkIn(b, h, actor, a)) return false;
            Pay(actor, q);
            actor.ChargeUsed = true;
            if (!b.RamLands(actor, a)) return true;
            b.Attacked(actor);
            h.RamCrash(actor, a.Cell2, w, dmgPct);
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
