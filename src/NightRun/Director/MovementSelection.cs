using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed class MoveOrder
    {
        internal CardKind Card;
        internal bool IsDash;
        internal Pos Landing;
        internal Pos[] Backups;
        internal bool Protect;
        internal bool AttackFlag;
        internal Pos? UsedLanding;
        internal Pos StartedAt;
        internal Pos? ResolvedAt;
    }

    internal static class MeatRatSurvival
    {
        internal const int ThresholdPercent = 45;

        internal static bool Wounded(Unit actor) => actor.Def == EnemyDefs.MeatRat &&
            !actor.Down && actor.Hp > 0 && actor.Hp * 100 <= actor.MaxHp * ThresholdPercent;

        internal static bool Sheltered(Battle battle, Pos player, Pos landing) =>
            battle.CoverAgainst(player, landing) || !battle.CanSee(player, landing);
    }

    internal static class MovementSelection
    {
        private static readonly ConditionalWeakTable<Battle, CardSchedule> plans = new ConditionalWeakTable<Battle, CardSchedule>();

        internal static bool Supports(CardKind card)
        {
            switch (card)
            {
                case CardKind.RatDart:
                case CardKind.RatBite:
                case CardKind.RatTear:
                case CardKind.RatAnkle:
                case CardKind.RatFlank:
                case CardKind.MeatRam:
                case CardKind.MeatGnaw:
                    return true;
                default:
                    return false;
            }
        }

        internal static bool IsDash(Unit actor) => actor.DashesAfterBite &&
            actor.Intent.Kind == IntentKind.Dash && actor.Intent.Card == CardKind.None;

        internal static bool CanSteer(Battle battle, Unit actor) =>
            HiveSite.Is(battle) ? HiveOrders.Eligible(battle,actor,0) &&
                actor.Intent.Kind==IntentKind.Pursue && actor.Intent.Card!=CardKind.None &&
                battle.TargetFor(actor)==battle.Player :
            TacticalBoard.IsRat(actor) && actor.StunTurns == 0 &&
            (IsDash(actor) || actor.Intent.Kind == IntentKind.Pursue && Supports(actor.Intent.Card)) &&
            battle.TargetFor(actor) == battle.Player;

        internal static Pos[] LegalLandings(Battle battle, Unit actor, HashSet<int> claimed) => CanSteer(battle, actor)
            ? ReachableLandings(battle, actor, claimed)
            : Array.Empty<Pos>();

        private static Pos[] DashLandings(Battle battle, Unit actor, HashSet<int> claimed)
        {
            // PlanDash uses this same movement budget and requires a landing farther from the target.
            var grid = battle.Grid;
            int startingDistance = grid.Distance(actor.Pos, battle.Player.Pos);
            int budget = battle.MoveOf(actor);
            int[] steps = grid.Flood(actor.Pos, battle.IsOccupied, budget, null);
            var cells = new List<Pos>();
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] <= 0 || steps[i] > budget)
                    continue;
                var cell = grid.At(i);
                if (grid.Distance(cell, battle.Player.Pos) > startingDistance &&
                    (cell == actor.Intent.Dest || claimed == null || !claimed.Contains(i)))
                    cells.Add(cell);
            }
            return cells.ToArray();
        }

        private static Pos[] ReachableLandings(Battle battle, Unit actor, HashSet<int> claimed)
        {
            if (IsDash(actor))
                return DashLandings(battle, actor, claimed);
            // CardReach allows crossing the player for previews. EnemyMoveToward treats that cell as occupied.
            bool wounded = MeatRatSurvival.Wounded(actor);
            var paths = battle.Grid.Flood(actor.Pos, battle.IsOccupied, battle.CardMove(actor), null);
            return battle.CardReach(actor).Where(cell => cell == actor.Pos
                ? wounded && (MeatRatSurvival.Sheltered(battle, battle.Player.Pos, cell)
                    || DevourSelection.PreyAfterAttack(battle, actor, cell).Length > 0)
                : cell != battle.Player.Pos && !battle.IsOccupied(cell) &&
                    paths[battle.Grid.Index(cell)] > 0).ToArray();
        }

        internal static Pos[] ShelteredLandings(Battle battle, Unit actor, IEnumerable<Pos> reachable)
        {
            var player = battle.Player.Pos;
            return reachable.Where(cell => MeatRatSurvival.Sheltered(battle, player, cell))
                .OrderByDescending(cell => battle.Grid.Adjacent(cell, player))
                .ThenByDescending(cell => !battle.CanSee(player, cell))
                .ThenBy(cell => battle.Grid.Distance(player, cell))
                .ToArray();
        }

        internal static bool TrackMovement(CardSchedule plan, CardOffer choice, Pos landing, Pos[] backups, bool protect)
        {
            var actor = plan.Battle.Find(choice.Actor.Id);
            if (actor != choice.Actor || actor.Intent.Card != choice.Kind || !CanSteer(plan.Battle, actor) ||
                choice.IsDash != IsDash(actor))
                return false;
            var order = new MoveOrder { Card = choice.Kind, IsDash = choice.IsDash, Landing = landing, Backups = backups, Protect = protect };
            if (!SelectLanding(plan.Battle, actor, order, plan.Claims).HasValue)
                return false;
            Remember(plan);
            plan.Moves.Add(actor.Id, order);
            return true;
        }

        internal static void Remember(CardSchedule plan)
        {
            if (InRound(plan.Battle) != plan)
            {
                plans.Remove(plan.Battle);
                plans.Add(plan.Battle, plan);
            }
        }

        internal static CardSchedule InRound(Battle battle) => battle != null && plans.TryGetValue(battle, out var plan) &&
            battle.Round == plan.Round ? plan : null;

        // Only the current movement choices matter for this hover. Never let
        // simulated resolution record its outcome on the live orders.
        internal static void CopyHiveMoves(Battle from, Battle sim)
        {
            var plan = InRound(from);
            if (plan == null || plan.Moves.Count == 0 || !HiveSite.Is(from)) return;
            var copy = new CardSchedule { Battle = sim, Round = sim.Round, PlayerAt = plan.PlayerAt };
            foreach (var pair in plan.Moves)
            {
                var move = pair.Value;
                copy.Moves.Add(pair.Key, new MoveOrder {
                    Card = move.Card, IsDash = move.IsDash, Landing = move.Landing,
                    Backups = move.Backups, Protect = move.Protect
                });
            }
            Remember(copy);
        }

        internal static void Forget(Battle battle)
        {
            if (battle != null)
                plans.Remove(battle);
        }

        internal static MoveOrder OrderFor(Battle battle, Unit actor)
        {
            var plan = InRound(battle);
            return plan != null && plan.Moves.TryGetValue(actor.Id, out var order) &&
                order.Card == actor.Intent.Card && order.IsDash == IsDash(actor) &&
                CanSteer(battle, actor) ? order : null;
        }

        internal static Pos? SelectLanding(Battle battle, Unit actor, MoveOrder order, HashSet<int> claimed)
        {
            var reachable = ReachableLandings(battle, actor, claimed);
            var protectedCells = order.Protect && MeatRatSurvival.Wounded(actor)
                ? ShelteredLandings(battle, actor, reachable) : Array.Empty<Pos>();
            bool Allowed(Pos at) => reachable.Contains(at) && (protectedCells.Length == 0 ||
                protectedCells.Contains(at) || DevourSelection.PreyAfterAttack(battle, actor, at).Length > 0);
            if (Allowed(order.Landing))
                return order.Landing;
            foreach (var backup in order.Backups)
            {
                if (Allowed(backup))
                    return backup;
            }
            return protectedCells.Length > 0 ? protectedCells[0] : (Pos?)null;
        }
    }

    // The same native landing is read by ApplyCard, the intent preview and both pursuit action branches.
    internal static class PursuitLandingPatch
    {
        internal static void After(Battle battle, Unit u, Pos playerAt, ref bool reaches, ref Pos result)
        {
            var order = MovementSelection.OrderFor(battle, u);
            if (order == null || order.IsDash || playerAt != battle.Player.Pos)
                return;
            var landing = MovementSelection.SelectLanding(battle, u, order, null);
            if (!landing.HasValue)
                return;
            result = landing.Value;
            reaches = battle.Grid.Adjacent(landing.Value, playerAt);
        }
    }

    internal static class PursuitResolutionPatch
    {
        internal static void Before(Battle battle, Unit u, out MoveOrder state)
        {
            state = MovementSelection.OrderFor(battle, u);
            if (state?.IsDash == true)
                state = null;
            if (state != null)
            {
                state.StartedAt = u.Pos;
                state.UsedLanding = MovementSelection.SelectLanding(battle, u, state, null);
            }
        }

        internal static void After(Unit u, MoveOrder state)
        {
            if (state != null)
            {
                state.ResolvedAt = u.Pos;
                state.AttackFlag = u.JustBit;
            }
        }
    }

    internal static class DashResolutionPatch
    {
        internal static void Before(Battle battle, Unit u, out MoveOrder state)
        {
            state = MovementSelection.OrderFor(battle, u);
            if (state?.IsDash != true)
            {
                state = null;
                return;
            }
            state.StartedAt = u.Pos;
            state.UsedLanding = MovementSelection.SelectLanding(battle, u, state, MovementSelection.InRound(battle).Claims);
            if (state.UsedLanding.HasValue)
                u.Intent.Dest = state.UsedLanding.Value;
        }

        internal static void After(Unit u, MoveOrder state)
        {
            if (state != null)
                state.ResolvedAt = u.Pos;
        }
    }
}
