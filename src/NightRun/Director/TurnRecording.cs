using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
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

    [HarmonyPatch(typeof(RecCodec), nameof(RecCodec.EncodeAction))]
    internal static class WriteTurnOrders
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Combat == null);

        internal static void Postfix(BattleAction __0, Battle __1, ref string __result)
        {
            if (__0.Type != ActionType.EndTurn || __1 == null || (!__1.Boss && !HiveSite.Is(__1))) return;
            var data = TurnRecording.Capture(__1);
            if (data == null) return;
            WhaleDialogue.Record(__1,data);
            // Retain the original JSON verbatim, especially the game's integer precision.
            int end = __result.LastIndexOf('}');
            __result = __result.Insert(end, ",\"" + (TurnRecording.KeyOf(__1)) + "\":" + data.ToString(Formatting.None));
        }
    }

    [HarmonyPatch(typeof(RecCodec), nameof(RecCodec.DecodeAction))]
    internal static class ReadTurnOrders
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Combat == null);

        internal static void Postfix(Dictionary<string, object> __0, Battle __1, BattleAction __result)
        {
            if (__1 == null) return;
            TurnRecording.Pending.Remove(__1);
            if (__result.Type == ActionType.EndTurn && (__1.Boss || HiveSite.Is(__1)) && __0 != null &&
                __0.TryGetValue(TurnRecording.KeyOf(__1), out var data) && data is Dictionary<string, object> obj)
                TurnRecording.Pending.Add(__1, JObject.FromObject(obj));
        }
    }

    [HarmonyPatch(typeof(Battle), nameof(Battle.Apply))]
    internal static class ReplayTurnOrders
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Combat == null);

        internal sealed class Scope { internal CardSchedule Previous; }
        internal static void Prefix(Battle __instance, BattleAction __0, HashSet<int> ____claimed, out Scope __state)
        {
            __state = null;
            if (!TurnRecording.Pending.TryGetValue(__instance, out var data)) return;
            TurnRecording.Pending.Remove(__instance);
            if (__0.Type != ActionType.EndTurn) return;
            __state = new Scope { Previous = DrawFromPatch.Schedule };
            DrawFromPatch.Schedule = TurnRecording.Restore(__instance, ____claimed, data);
            WhaleDialogue.Stage(__instance,WhaleLine.Parse(data["whale_v1"] as JObject));
        }

        internal static void Finalizer(Battle __instance, Scope __state)
        {
            if (__state == null) return;
            MovementSelection.Forget(__instance);
            DrawFromPatch.Schedule = __state.Previous;
        }
    }
}
