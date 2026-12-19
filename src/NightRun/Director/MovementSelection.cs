using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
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
    [HarmonyPatch(typeof(Battle), "CardLanding")]
    internal static class PursuitLandingPatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Postfix(Battle __instance, Unit __0, Pos __1, ref bool __2, ref Pos __result)
        {
            var order = MovementSelection.OrderFor(__instance, __0);
            if (order == null || order.IsDash || __1 != __instance.Player.Pos)
                return;
            var landing = MovementSelection.SelectLanding(__instance, __0, order, null);
            if (!landing.HasValue)
                return;
            __result = landing.Value;
            __2 = __instance.Grid.Adjacent(landing.Value, __1);
        }
    }

    [HarmonyPatch(typeof(Battle), "ActCard")]
    internal static class PursuitResolutionPatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Prefix(Battle __instance, Unit __0, out MoveOrder __state)
        {
            __state = MovementSelection.OrderFor(__instance, __0);
            if (__state?.IsDash == true)
                __state = null;
            if (__state != null)
            {
                __state.StartedAt = __0.Pos;
                __state.UsedLanding = MovementSelection.SelectLanding(__instance, __0, __state, null);
            }
        }

        internal static void Postfix(Unit __0, MoveOrder __state)
        {
            if (__state != null)
            {
                __state.ResolvedAt = __0.Pos;
                __state.AttackFlag = __0.JustBit;
            }
        }
    }

    [HarmonyPatch(typeof(MeleeBrain), nameof(MeleeBrain.Act))]
    internal static class DashResolutionPatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Prefix(Battle __0, Unit __1, out MoveOrder __state)
        {
            __state = MovementSelection.OrderFor(__0, __1);
            if (__state?.IsDash != true)
            {
                __state = null;
                return;
            }
            __state.StartedAt = __1.Pos;
            __state.UsedLanding = MovementSelection.SelectLanding(__0, __1, __state, MovementSelection.InRound(__0).Claims);
            if (__state.UsedLanding.HasValue)
                __1.Intent.Dest = __state.UsedLanding.Value;
        }

        internal static void Postfix(Unit __1, MoveOrder __state)
        {
            if (__state != null)
                __state.ResolvedAt = __1.Pos;
        }
    }
}
