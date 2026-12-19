using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // The vanilla recorder serializes the player action immediately before Battle.Apply.
    // Attach only validated inputs. Native execution still determines the actual event and RNG digests.
    internal static class TurnRecording
    {
        internal static string KeyOf(Battle b) => HiveSite.Is(b) ? "hive_director_v1" : b.LedgerRoom ? LedgerRecording.Key : Key;
        internal const string Key = "rat_director_v1";
        internal static readonly ConditionalWeakTable<Battle, JObject> Pending = new ConditionalWeakTable<Battle, JObject>();
        private static JArray Cell(Pos p) => new JArray(p.X, p.Y);

        internal static JObject Capture(Battle battle)
        {
            if (battle.LedgerRoom) return LedgerRecording.Capture(battle, DrawFromPatch.Schedule);
            var now = MovementSelection.InRound(battle);
            var next = DrawFromPatch.Schedule;
            if (next?.Battle != battle || next.Round != battle.Round + 1 || next.IsFixture) next = null;
            if (now?.IsFixture == true || (now == null && next == null)) return null;
            var moves = new JArray();
            var devours = new JArray();
            var cards = new JArray();
            if (now != null)
            {
                foreach (var pair in now.Moves)
                {
                    var move = pair.Value;
                    moves.Add(new JObject
                    {
                        ["card_id"] = pair.Key + ":" + (move.IsDash ? "Dash" : move.Card.ToString()),
                        ["landing"] = Cell(move.Landing),
                        ["backup_landings"] = new JArray(move.Backups.Select(Cell))
                    });
                }
                foreach (var pair in now.Devours)
                    devours.Add(new JObject { ["unit_id"] = pair.Key, ["devour_id"] = pair.Value.Requested.Id });
            }
            if (next?.Picks != null)
                foreach (var pair in next.Picks)
                    cards.Add(pair.Key + ":" + pair.Value);
            if (cards.Count + moves.Count + devours.Count == 0) return null;
            return new JObject
            {
                ["round"] = battle.Round, ["difficulty"] = (int)battle.Difficulty,
                ["moves"] = moves, ["devours"] = devours, ["card_ids"] = cards
            };
        }

        internal static CardSchedule Restore(Battle battle, HashSet<int> claims, JObject data)
        {
            if (battle.LedgerRoom) return LedgerRecording.Restore(battle, data);
            if ((int?)data["round"] != battle.Round || (int?)data["difficulty"] != (int)battle.Difficulty ||
                (!HiveSite.Is(battle) && (!battle.Boss || !battle.Units.Any(u => u.Def == EnemyDefs.MeatRat))))
                throw new InvalidOperationException("流窜AI指挥回合或房间不匹配");
            // Use the original legal pools but skip all hypothetical card previews and network calls.
            var snapshot = HiveSite.Is(battle) ? HiveOrders.Capture(battle,claims) : TacticalBoard.Capture(battle, battle.Round + 1, new List<CardOffer>(),
                PlayerObservation.ForBoss(battle, false, 0), claims, null);
            if (!HiveSite.Is(battle)) snapshot.Offers.AddRange(CardSelection.NextOffers(battle));
            var orders = DeepSeekRequest.ParseOrders(data, snapshot, out var detail);
            if (orders == null || detail.Length != 0)
                throw new InvalidOperationException("流窜AI指挥录制指令无效" + detail);
            var movement = new CardSchedule { Battle = battle, PlayerAt = battle.Player.Pos, Round = battle.Round, Claims = claims };
            Director.StageRoundOrders(snapshot, movement, orders);
            if (movement.Moves.Count != orders.Landings.Count || movement.Devours.Count != orders.Devours.Count)
                throw new InvalidOperationException("流窜AI指挥录制落点已变化");
            return orders.Cards.Count == 0 ? null : new CardSchedule
            {
                Battle = battle, PlayerAt = battle.Player.Pos, Round = battle.Round + 1, Picks = orders.Cards
            };
        }
    }

    internal static class WriteTurnOrders
    {
        internal static void After(BattleAction a, Battle battle, ref string result)
        {
            if (a.Type != ActionType.EndTurn || battle == null || (!battle.Boss && !HiveSite.Is(battle))) return;
            var data = TurnRecording.Capture(battle);
            if (data == null) return;
            WhaleDialogue.Record(battle,data);
            // Retain the original JSON verbatim, especially the game's integer precision.
            int end = result.LastIndexOf('}');
            result = result.Insert(end, ",\"" + (TurnRecording.KeyOf(battle)) + "\":" + data.ToString(Formatting.None));
        }
    }

    internal static class ReadTurnOrders
    {
        internal static void After(Dictionary<string, object> o, Battle battle, BattleAction result)
        {
            if (battle == null) return;
            TurnRecording.Pending.Remove(battle);
            if (result.Type == ActionType.EndTurn && (battle.Boss || HiveSite.Is(battle)) && o != null &&
                o.TryGetValue(TurnRecording.KeyOf(battle), out var data) && data is Dictionary<string, object> obj)
                TurnRecording.Pending.Add(battle, JObject.FromObject(obj));
        }
    }

    internal static class ReplayTurnOrders
    {
        internal sealed class Scope { internal CardSchedule Previous; }
        internal static void Before(Battle battle, BattleAction a, HashSet<int> claimed, out Scope state)
        {
            state = null;
            if (!TurnRecording.Pending.TryGetValue(battle, out var data)) return;
            TurnRecording.Pending.Remove(battle);
            if (a.Type != ActionType.EndTurn) return;
            state = new Scope { Previous = DrawFromPatch.Schedule };
            DrawFromPatch.Schedule = TurnRecording.Restore(battle, claimed, data);
            WhaleDialogue.Stage(battle,WhaleLine.Parse(data["whale_v1"] as JObject));
        }

        internal static void Restore(Battle battle, Scope state)
        {
            if (state == null) return;
            MovementSelection.Forget(battle);
            DrawFromPatch.Schedule = state.Previous;
        }
    }
}
