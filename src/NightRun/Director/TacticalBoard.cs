using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed class PlayerObservation
    {
        internal Pos Position;
        internal int Round;
        internal bool Visible;
        internal bool FixtureView;
        internal int? SelectedHand;
        internal int TestProfile;

        internal static PlayerObservation ForBoss(Battle battle, bool fixture, int profile) => new PlayerObservation
        {
            Position = battle.Player.Pos, Round = battle.Round, Visible = true,
            FixtureView = fixture, TestProfile = fixture ? profile : 0
        };
    }

    internal sealed class TacticalBoard
    {
        internal object Data;
        internal bool Ledger, Hive;
        internal BossPressure Pressure;
        internal string LedgerSummary;
        internal readonly List<LedgerActionSet> Actions = new List<LedgerActionSet>();
        internal readonly List<object> FixedLedger = new List<object>();
        internal bool HasLedgerChoice => Offers.Count != 0 || Actions.Count != 0;
        internal int Width;
        internal int Height;
        internal int Rats;
        internal int PreviewCount;
        internal int PreviewErrors;
        internal int LandingCount;
        internal string PlayerKnowledge;
        internal PackTactics Tactics;
        internal readonly List<CardOffer> Offers = new List<CardOffer>();
        internal readonly Dictionary<string, CardOffer> MoveOffers = new Dictionary<string, CardOffer>();
        internal readonly Dictionary<string, Pos[]> Landings = new Dictionary<string, Pos[]>();
        internal readonly HashSet<string> ProtectiveMoves = new HashSet<string>();
        internal readonly Dictionary<int, int> DevourApproaches = new Dictionary<int, int>();
        internal readonly Dictionary<int, List<Candidate>> DevourOffers = new Dictionary<int, List<Candidate>>();
        internal readonly List<(int UnitId, CardKind Card, IntentKind Kind)> FixedActions =
            new List<(int UnitId, CardKind Card, IntentKind Kind)>();

        internal static bool IsRat(Unit unit) => unit.Pest && !unit.IsAlly && !unit.Down;

        private static int[] Cell(Pos pos) => new[] { pos.X, pos.Y };

        internal static char TerrainSymbol(Terrain terrain)
        {
            switch (terrain)
            {
                case Terrain.Floor: return '.';
                case Terrain.HalfCover: return '+';
                case Terrain.FullCover: return '#';
                default: return ' ';
            }
        }

        internal static TacticalBoard Capture(Battle battle, int targetRound, List<CardOffer> offers,
            PlayerObservation observation, HashSet<int> claimed, Action<Battle, Unit, CardKind, HashSet<int>> apply)
        {
            var grid = battle.Grid;
            var rats = battle.Units.Where(IsRat).ToArray();
            var result = new TacticalBoard
            {
                Width = grid.W,
                Height = grid.H,
                Rats = rats.Length,
                Tactics = PackTactics.Observe(battle, observation),
                PlayerKnowledge = observation == null ? "unknown" : observation.Visible ? "visible" : "last_seen"
            };
            var terrain = new string[grid.H];
            for (int y = 0; y < grid.H; y++)
            {
                var row = new char[grid.W];
                for (int x = 0; x < grid.W; x++)
                    row[x] = TerrainSymbol(grid.Get(new Pos(x, y)));
                terrain[y] = new string(row);
            }

            bool canPreview = observation != null && grid.InBounds(observation.Position) &&
                (observation.Visible || grid.Walkable(observation.Position) && !battle.IsOccupied(observation.Position));
            var movements = new List<object>();
            var devours = new List<object>();
            if (observation?.Visible == true)
            {
                foreach (var actor in rats)
                {
                    bool dash = MovementSelection.IsDash(actor);
                    var prey = DevourSelection.CurrentOptions(battle, actor, claimed);
                    if (prey.Count > 0)
                    {
                        result.DevourOffers.Add(actor.Id, prey);
                        devours.Add(new
                        {
                            unit_id = actor.Id,
                            heal_gain = battle.Cfg.MeatRatGrowHp,
                            protect_meat_rat = MeatRatSurvival.Wounded(actor),
                            candidates = prey.Select(pick => new
                            {
                                devour_id = pick.Id,
                                prey_id = pick.Prey,
                                at = Cell(pick.Landing),
                                steps = pick.Steps,
                                sheltered = MeatRatSurvival.Sheltered(battle, observation.Position, pick.Landing)
                            }).ToArray()
                        });
                        continue;
                    }
                    var landings = MovementSelection.LegalLandings(battle, actor, claimed);
                    if (landings.Length == 0)
                        continue;
                    var protective = MeatRatSurvival.Wounded(actor)
                        ? MovementSelection.ShelteredLandings(battle, actor, landings) : Array.Empty<Pos>();
                    var approaches = new Dictionary<Pos, int[]>();
                    if (!dash && MeatRatSurvival.Wounded(actor) && DevourSelection.CanGrow(battle, actor))
                    {
                        foreach (var at in landings)
                        {
                            var targets = DevourSelection.PreyAfterAttack(battle, actor, at);
                            if (targets.Length > 0)
                                approaches[at] = targets;
                        }
                        result.DevourApproaches[actor.Id] = approaches.Count;
                    }
                    if (protective.Length > 0)
                        landings = protective.Union(approaches.Keys).ToArray();
                    var nativeLanding = dash ? actor.Intent.Dest : battle.PursuePreview(actor, out _);
                    if (!landings.Any(at => at != nativeLanding))
                        continue;
                    var offer = new CardOffer { Actor = actor, Kind = actor.Intent.Card, IsDash = dash };
                    result.MoveOffers.Add(offer.Id, offer);
                    result.Landings.Add(offer.Id, landings);
                    if (protective.Length > 0)
                        result.ProtectiveMoves.Add(offer.Id);
                    result.LandingCount += landings.Length;
                    movements.Add(new
                    {
                        card_id = offer.Id,
                        unit_id = actor.Id,
                        card = dash ? null : offer.Kind.ToString(),
                        action = dash ? "post_bite_dash" : "pursuit",
                        use_cover_first = protective.Length > 0,
                        from = Cell(actor.Pos),
                        native_landing = Cell(nativeLanding),
                        legal_landings = landings.Select(at => new
                        {
                            at = Cell(at),
                            sector = PackTactics.Sector(observation.Position, at),
                            contact = !dash && grid.Adjacent(at, observation.Position),
                            possible_prey_after_attack = approaches.TryGetValue(at, out var targets) ? targets : null,
                            distance = grid.Distance(at, observation.Position),
                            cover = battle.CoverAgainst(observation.Position, at),
                            line_of_sight_blocked = !battle.CanSee(observation.Position, at),
                            flank = offer.Kind == CardKind.RatFlank ? (bool?)battle.Flanks(actor, at, observation.Position) : null
                        }).ToArray()
                    });
                }
            }

            var fixedActions = new List<object>();
            foreach (var actor in rats)
            {
                var intent = actor.Intent;
                if (actor.StunTurns > 0)
                {
                    fixedActions.Add(new { unit_id = actor.Id, action = "stunned", locked = true });
                    continue;
                }
                if (!IsFixedAction(intent))
                {
                    bool dashWithoutChoices = intent.Kind == IntentKind.Dash && !result.MoveOffers.ContainsKey($"{actor.Id}:Dash");
                    bool devourWithoutChoices = intent.Kind == IntentKind.Devour && !result.DevourOffers.ContainsKey(actor.Id);
                    if (!dashWithoutChoices && !devourWithoutChoices)
                        continue;
                }
                result.FixedActions.Add((actor.Id, intent.Card, intent.Kind));
                var cells = battle.IntentCells(actor);
                fixedActions.Add(new
                {
                    unit_id = actor.Id,
                    card = intent.Card.ToString(),
                    action = intent.Kind.ToString(),
                    locked = true,
                    from = Cell(actor.Pos),
                    native_cells = cells.Select(Cell).ToArray(),
                    original_landing = intent.Kind == IntentKind.Dash || intent.Kind == IntentKind.Devour ? Cell(intent.Dest) : null,
                    devour_prey = intent.Kind == IntentKind.Devour ? (int?)intent.TargetId : null,
                    burrow_exit = intent.Card == CardKind.RatBurrow ? Cell(intent.Dest) : null,
                    effects = SpecialEffects(battle, actor, cells, observation?.Visible == true)
                });
            }

            var candidates = new List<object>(offers.Count);
            foreach (var option in offers)
            {
                object preview = null;
                if (canPreview)
                {
                    try
                    {
                        preview = Preview(battle, targetRound, option, observation, claimed, apply);
                    }
                    catch
                    {
                        result.PreviewErrors++;
                    }
                }

                result.Offers.Add(option);
                if (preview != null)
                    result.PreviewCount++;

                var known = observation?.Position;
                candidates.Add(new
                {
                    card_id = option.Id,
                    unit_id = option.Actor.Id,
                    card = option.Kind.ToString(),
                    copies = option.Copies,
                    after_native_refill = option.Refill,
                    mode = option.Rule.Mode.ToString(),
                    move_steps = option.Rule.Move,
                    damage_stat = option.Rule.Damage,
                    hit_bonus = option.Rule.HitBonus,
                    distance_to_target = known.HasValue ? (int?)grid.Distance(option.Actor.Pos, known.Value) : null,
                    supporting_rats_adjacent = known.HasValue
                        ? (int?)rats.Count(unit => unit != option.Actor && grid.Adjacent(unit.Pos, known.Value))
                        : null,
                    native_effects = option.Rule.Fx.ToString(),
                    preview
                });
            }

            var tactics = result.Tactics;
            var doors = battle.Doors.Select(door => new
            {
                at = Cell(door.Pos),
                open = door.Open,
                locked = door.Locked,
                shutter = door.Shutter
            }).ToArray();

            result.Data = new
            {
                board = new
                {
                    difficulty = battle.Difficulty.ToString(),
                    width = grid.W,
                    height = grid.H,
                    terrain_rows_y0_first = terrain,
                    diagonal_movement = grid.Diagonal,
                    doors,
                    burrows = battle.Holes.Select(hole => new
                    {
                        at = Cell(hole.Pos),
                        pending = hole.Pending,
                        occupied = battle.UnitAt(hole.Pos) != null
                    }).ToArray(),
                    smoke = battle.Smoke.Select(cloud => new { at = Cell(cloud.Center), rounds_left = cloud.RoundsLeft }).ToArray(),
                    reinforcements_left = battle.Reinforcements,
                    enemy_action_order = rats.Where(unit => unit.StunTurns == 0)
                        .OrderBy(unit => unit.Intent.Kind == IntentKind.Devour ? 0 : 1).Select(unit => unit.Id).ToArray(),
                    movement_round = battle.Round,
                    next_card_round = targetRound
                },
                player = new
                {
                    knowledge = result.PlayerKnowledge,
                    at = observation == null ? null : Cell(observation.Position),
                    seen_round = observation?.Round,
                    observed_equipment = tactics.Kind,
                    observed_gun = !tactics.Gun ? null : new
                    {
                        kind = tactics.Kind,
                        mode = tactics.Mode
                    }
                },
                pack_strategy = tactics.Strategy,
                simulated_equipment = tactics.Simulated,
                suggested_moves = tactics.Suggestions(battle, result, rats),
                rats = rats.Select(unit => new
                {
                    unit_id = unit.Id,
                    kind = unit.Kind,
                    at = Cell(unit.Pos),
                    hp = unit.Hp,
                    max_hp = unit.MaxHp,
                    protect_meat_rat = MeatRatSurvival.Wounded(unit),
                    pile_remaining = unit.Cards?.Pile?.Count,
                    growth = unit.Grown,
                    growth_limit = unit.Def == EnemyDefs.MeatRat ? (int?)battle.Cfg.MeatRatGrowMax : null,
                    eligible_prey = DevourSelection.EligiblePrey(unit),
                    stun_turns = unit.StunTurns,
                    facing = unit.Facing.ToString(),
                    rally_active_this_round = unit.Cards?.RallyRound == battle.Round,
                    intent = unit.Intent.Kind.ToString(),
                    current_card = unit.Intent.Card.ToString()
                }).ToArray(),
                current_movement = movements,
                current_devour = devours,
                current_fixed_actions = fixedActions,
                next_cards = candidates
            };
            return result;
        }

        private static bool IsFixedAction(Intent intent) =>
            intent.Kind == IntentKind.Charge || intent.Kind == IntentKind.Call ||
            intent.Kind == IntentKind.WindUp || intent.Kind == IntentKind.Unleash ||
            intent.Card == CardKind.RatBurrow;

        private sealed class ChargeTrace
        {
            internal Pos Landing;
            internal bool ReachesPlayer;
            internal string Stop;
            internal int? BlockingUnit;
            internal readonly List<int[]> Lane = new List<int[]>();
        }

        private static ChargeTrace TraceCharge(Battle battle, Unit actor, List<Pos> cells, bool visible)
        {
            var trace = new ChargeTrace { Landing = actor.Pos };
            foreach (var cell in cells)
            {
                trace.Lane.Add(Cell(cell));
                var unit = battle.UnitAt(cell);
                if (unit != null)
                {
                    trace.ReachesPlayer = unit == battle.Player;
                    trace.Stop = trace.ReachesPlayer ? "player" : "unit";
                    trace.BlockingUnit = trace.ReachesPlayer ? (int?)null : unit.Id;
                    break;
                }
                trace.Landing = cell;
                if (visible && battle.Traps.Any(trap => !trap.Sprung && trap.Pos == cell))
                {
                    trace.Stop = "trap";
                    break;
                }
            }
            return trace;
        }

        private static object SpecialEffects(Battle battle, Unit actor, List<Pos> cells, bool visible)
        {
            var intent = actor.Intent;
            if (intent.Kind == IntentKind.Charge && visible)
            {
                var trace = TraceCharge(battle, actor, cells, true);
                return new
                {
                    landing = Cell(trace.Landing),
                    contact = trace.ReachesPlayer,
                    path_before_stop = trace.Lane,
                    stopped_by = trace.Stop,
                    blocking_unit_id = trace.BlockingUnit
                };
            }
            switch (intent.Card)
            {
                case CardKind.RatScreech:
                    return new
                    {
                        affected_round = battle.Round + 1,
                        semi_melee_step_bonus = 2,
                        stacks = false,
                        recipients = battle.Units.Where(unit => unit != actor && IsRat(unit)).Select(unit => unit.Id).ToArray()
                    };
                case CardKind.RatBurrow:
                    bool blocked = visible && BurrowBlocked(battle, actor);
                    return new
                    {
                        exit = Cell(intent.Dest),
                        blocked = visible ? (bool?)blocked : null,
                        contact = visible ? (bool?)(!blocked && battle.Grid.Adjacent(intent.Dest, battle.Player.Pos)) : null
                    };
                case CardKind.MeatCall:
                    // Mirror CallableHoles in native hole order, including already pending arrivals.
                    int free = battle.Cfg.RatMaxOnBoard - battle.Units.Count(unit => !unit.IsAlly && !unit.Down)
                        - battle.Holes.Count(hole => hole.Pending);
                    var holes = battle.Holes.Where(hole => !hole.Pending && !battle.IsOccupied(hole.Pos)).Take(Math.Max(0, free));
                    return new { reinforcements_left = battle.Reinforcements, callable_holes = holes.Select(hole => Cell(hole.Pos)).ToArray() };
                case CardKind.MeatCrush:
                case CardKind.RatSwarm:
                    return new
                    {
                        release_round = intent.Kind == IntentKind.WindUp ? battle.Round + 1 : battle.Round,
                        committed_center = actor.Cards == null ? null : Cell(actor.Cards.WindUpAt),
                        threats = cells.Select(Cell).ToArray(),
                        player_in_threat = visible ? (bool?)cells.Contains(battle.Player.Pos) : null
                    };
                default:
                    return null;
            }
        }

        private static bool BurrowBlocked(Battle battle, Unit actor) =>
            !battle.Grid.Walkable(actor.Intent.Dest) || actor.Intent.Dest != actor.Pos && battle.IsOccupied(actor.Intent.Dest);

        private static object Preview(Battle real, int targetRound, CardOffer option, PlayerObservation observation,
            HashSet<int> claimed, Action<Battle, Unit, CardKind, HashSet<int>> apply)
        {
            var copy = real.Clone(1UL);
            copy.Grid = CopyGrid(real.Grid);
            copy.Round = targetRound;
            if (!observation.Visible)
                copy.Player.Pos = observation.Position;
            var actor = copy.Find(option.Actor.Id);
            if (actor == null || copy.TargetFor(actor) != copy.Player || !copy.CanDraw(actor, option.Kind))
                return null;

            var used = targetRound == real.Round ? new HashSet<int>(claimed) : new HashSet<int>();
            apply(copy, actor, option.Kind, used);
            var intent = actor.Intent;
            if (intent.Card != option.Kind)
                return null;

            var cells = copy.IntentCells(actor);
            Pos destination = option.Kind == CardKind.RatBurrow && !BurrowBlocked(copy, actor) ? intent.Dest : actor.Pos;
            bool? reaches = null;
            bool? flanks = null;
            List<int[]> lanes = null;
            object group = null;
            string chargeStop = null;
            int? chargeBlocker = null;
            switch (intent.Kind)
            {
                case IntentKind.Pursue:
                case IntentKind.LockOn:
                case IntentKind.Snatch:
                    destination = copy.PursuePreview(actor, out var canReach);
                    reaches = canReach;
                    if (option.Kind == CardKind.RatFlank)
                        flanks = canReach && copy.Flanks(actor, destination, copy.Player.Pos);
                    break;
                case IntentKind.Charge:
                    var trace = TraceCharge(copy, actor, cells, observation.Visible);
                    lanes = trace.Lane;
                    reaches = trace.ReachesPlayer;
                    destination = trace.Landing;
                    chargeStop = trace.Stop;
                    chargeBlocker = trace.BlockingUnit;
                    break;
                case IntentKind.WindUp:
                    if (option.Kind == CardKind.RatSwarm)
                        group = copy.Units.Where(unit => IsRat(unit) && unit.Intent.Card == CardKind.RatSwarm &&
                            unit.Intent.Kind == IntentKind.WindUp).Select(unit => new
                            {
                                unit_id = unit.Id,
                                lane = copy.IntentCells(unit).Select(Cell).ToArray()
                            }).ToArray();
                    break;
                case IntentKind.Flee:
                case IntentKind.Reposition:
                    destination = cells.Count == 0 ? intent.Dest : cells[0];
                    break;
            }

            return new
            {
                intent = intent.Kind.ToString(),
                attack_phase = intent.Kind == IntentKind.WindUp ? "following_round" : "this_plan_round",
                predicted_landing = Cell(destination),
                landing_sector = observation.Visible ? PackTactics.Sector(copy.Player.Pos, destination) : null,
                adjacent_rats_at_landing = observation.Visible ? (int?)copy.Units.Count(u => u != actor &&
                    IsRat(u) && copy.Grid.Adjacent(u.Pos, destination)) : null,
                native_intent_cells = cells.Select(Cell).ToArray(),
                movement_limit = copy.CardMove(actor, option.Rule),
                charge_range = intent.Kind == IntentKind.Charge ? (int?)copy.ChargeOf(actor) : null,
                player_in_threat_area = intent.Kind == IntentKind.WindUp ? (bool?)cells.Contains(copy.Player.Pos) : null,
                traversed_charge_lane = lanes,
                contact_with_player = reaches,
                flank_bonus_supported_now = flanks,
                cover_against_player_at_landing = copy.CoverAgainst(copy.Player.Pos, destination),
                charge_stop = chargeStop,
                blocking_unit_id = chargeBlocker,
                native_effect_preview = intent.Kind == IntentKind.Charge ? null : SpecialEffects(copy, actor, cells, observation.Visible),
                swarm_lanes = group
            };
        }

        internal static Grid CopyGrid(Grid source)
        {
            var copy = new Grid(source.W, source.H, source.Diagonal) { WallCore = source.WallCore };
            for (int y = 0; y < source.H; y++)
                for (int x = 0; x < source.W; x++)
                {
                    var pos = new Pos(x, y);
                    copy.Set(pos, source.Get(pos));
                }
            return copy;
        }
    }
}
