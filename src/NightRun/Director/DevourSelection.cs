using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;
using NightLoadout = NightRun.Rules.Loadout;

namespace NightRunRatDirector
{
    internal sealed class Candidate
    {
        internal readonly int Prey;
        internal readonly Pos Landing;
        internal readonly int Steps;
        internal readonly bool Covered;

        internal Candidate(int prey, Pos landing, int steps, bool covered)
        {
            Prey = prey;
            Landing = landing;
            Steps = steps;
            Covered = covered;
        }

        internal string Id => $"rat{Prey}-x{Landing.X}-y{Landing.Y}";
    }

    internal static class DevourSelection
    {
        internal static List<Candidate> CurrentOptions(Battle battle, Unit actor, HashSet<int> claimed)
        {
            if (actor.Def != EnemyDefs.MeatRat || actor.Down || actor.StunTurns > 0 || actor.Intent.Kind != IntentKind.Devour ||
                battle.Difficulty == RunDifficulty.Normal || actor.Grown >= battle.Cfg.MeatRatGrowMax)
                return new List<Candidate>();
            var reserved = new HashSet<int>(claimed);
            if (battle.Grid.InBounds(actor.Intent.Dest))
                reserved.Remove(battle.Grid.Index(actor.Intent.Dest));
            var options = TiedCandidates(battle, actor, reserved);
            if (!MeatRatSurvival.Wounded(actor))
                return options;
            var sheltered = options.Where(pick => MeatRatSurvival.Sheltered(battle, battle.Player.Pos, pick.Landing)).ToList();
            return sheltered.Count > 0 ? sheltered : options;
        }

        internal static bool EligiblePrey(Unit prey) =>
            !prey.IsAlly && !prey.Down && prey.Def == EnemyDefs.Rat && prey.Body == BodyState.Up;

        internal static bool CanGrow(Battle battle, Unit actor) =>
            actor.Def == EnemyDefs.MeatRat && actor.DashesAfterBite && !actor.Down &&
            battle.Difficulty != RunDifficulty.Normal && actor.Grown < battle.Cfg.MeatRatGrowMax;

        // Next round's reservations and other rats' moves are unknown. Never issue Devour from this forecast.
        internal static int[] PreyAfterAttack(Battle battle, Unit actor, Pos at)
        {
            if (!CanGrow(battle, actor) || !battle.Grid.Adjacent(at, battle.Player.Pos))
                return Array.Empty<int>();
            return FindNearest(battle, actor, at, null).Select(p => p.Prey).Distinct().ToArray();
        }

        internal static List<Candidate> TiedCandidates(Battle battle, Unit actor, HashSet<int> claimed) =>
            FindNearest(battle, actor, actor.Pos, claimed);

        private static List<Candidate> FindNearest(Battle battle, Unit actor, Pos origin, HashSet<int> claimed)
        {
            var grid = battle.Grid;
            int movement = battle.MoveOf(actor);
            var distances = grid.Flood(origin, at => at != actor.Pos && battle.IsOccupied(at), movement, null);
            var best = new List<Candidate>();
            int minimum = int.MaxValue;
            foreach (var prey in battle.Units)
            {
                if (prey == actor || !EligiblePrey(prey))
                    continue;
                foreach (var step in grid.Steps)
                {
                    var landing = prey.Pos + step;
                    if (!grid.InBounds(landing))
                        continue;
                    int index = grid.Index(landing);
                    int distance = landing == origin ? 0 : distances[index];
                    if (distance < 0 || distance > movement || distance > minimum ||
                        (distance > 0 && claimed != null && claimed.Contains(index)))
                        continue;
                    if (distance < minimum)
                    {
                        best.Clear();
                        minimum = distance;
                    }
                    best.Add(new Candidate(prey.Id, landing, distance, battle.CoverAgainst(battle.Player.Pos, landing)));
                }
            }
            return best;
        }

    }

    internal sealed class DevourOrder
    {
        internal Candidate Requested;
        internal Candidate Used;
        internal bool Protect;
        internal int GrowthBefore;
        internal Pos Landing;
        internal bool Devoured;
    }

    [HarmonyPatch(typeof(MeleeBrain), nameof(MeleeBrain.Act))]
    internal static class DevourResolutionPatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Prefix(Battle __0, Unit __1, out DevourOrder __state)
        {
            __state = null;
            var plan = MovementSelection.InRound(__0);
            if (plan == null || !plan.Devours.TryGetValue(__1.Id, out var order))
                return;
            var options = DevourSelection.CurrentOptions(__0, __1, plan.Claims);
            if (options.Count == 0)
                return;
            var chosen = options.Find(pick => pick.Id == order.Requested.Id) ??
                options.Find(pick => pick.Prey == __1.Intent.TargetId && pick.Landing == __1.Intent.Dest) ??
                options[0];
            var intent = __1.Intent;
            intent.TargetId = chosen.Prey;
            intent.Dest = chosen.Landing;
            __1.Intent = intent;
            order.Used = chosen;
            order.GrowthBefore = __1.Grown;
            __state = order;
        }

        internal static void Postfix(Unit __1, DevourOrder __state)
        {
            if (__state == null)
                return;
            __state.Landing = __1.Pos;
            __state.Devoured = __1.Grown > __state.GrowthBefore;
        }
    }

}
