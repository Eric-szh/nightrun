using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // A tape stores the meaning of a choice, never an index in a sorted list.
    // Rebuild the candidates on a copy, then repeat the live checks on the acting unit.
    internal static class LedgerRecording
    {
        internal const string Key = "ledger_director_v1";

        private static string Token(LedgerActionSet s, LedgerOption o) =>
            FormattableString.Invariant($"{s.Actor}:{s.Announced.Card}:{s.Announced.Kind}:{s.From.X},{s.From.Y}:{o.At.X},{o.At.Y}:{o.Target}:{o.Partner}:{(o.Contact ? 1 : 0)}");

        private static JArray Cards(IReadOnlyDictionary<int, CardKind> choices)
        {
            var ids = new JArray();
            if (choices != null)
                foreach (var pair in choices) ids.Add(pair.Key + ":" + pair.Value);
            return ids;
        }

        internal static JObject Capture(Battle b, CardSchedule plan)
        {
            if (plan == null || plan.Origin != LedgerOrigin.Run || plan.IsFixture || !b.LedgerRoom || !b.Boss ||
                !ReferenceEquals(plan.Battle, b) || plan.Round != b.Round + 1 || plan.PlayerAt != b.Player.Pos)
                return null;
            var first = new JArray();
            var backup = new JArray();
            if (plan.Current != null)
                foreach (var order in plan.Current.Values)
                {
                    first.Add(Token(order.Set, order.First));
                    if (order.Backup != null) backup.Add(Token(order.Set, order.Backup));
                }
            var picks = Cards(plan.Picks);
            if (first.Count + picks.Count == 0) return null;
            return new JObject
            {
                ["round"] = b.Round, ["difficulty"] = (int)b.Difficulty,
                ["actions"] = first, ["alternates"] = backup,
                ["card_ids"] = picks, ["backup_card_ids"] = Cards(plan.BackupCards)
            };
        }

        internal static CardSchedule Restore(Battle b, JObject data)
        {
            if (!b.LedgerRoom || !b.Boss || b.IsOver || b.Cleared ||
                (int?)data["round"] != b.Round || (int?)data["difficulty"] != (int)b.Difficulty ||
                !(data["actions"] is JArray actions) || !(data["alternates"] is JArray alternates) ||
                !(data["card_ids"] is JArray cards) || !(data["backup_card_ids"] is JArray backups) ||
                actions.Count + cards.Count == 0 || actions.Count > b.Units.Count || alternates.Count > actions.Count ||
                cards.Count > b.Units.Count || backups.Count > cards.Count)
                throw new InvalidOperationException("账房录像指令与当前回合不符");

            var board = new TacticalBoard { Ledger = true };
            // The reduced-board fallback can offer cards that a preview would filter out.
            // Recheck those against the real pile at draw time, just as in live play.
            if (actions.Count > 0) LedgerPreview.Filter(b, board);
            board.Offers.AddRange(CardSelection.NextPools(b, true));
            var byToken = board.Actions.SelectMany(s => s.Options.Select(o =>
                new { Key = Token(s, o), o.Id })).ToDictionary(x => x.Key, x => x.Id);
            JArray Decode(JArray rows)
            {
                var ids = new JArray();
                foreach (var row in rows)
                {
                    if (!((row as JValue)?.Value is string key) || !byToken.TryGetValue(key, out var id))
                        throw new InvalidOperationException("账房录像中的行动已不在合法候选内");
                    ids.Add(id);
                }
                return ids;
            }
            var reply = new JObject
            {
                ["action_ids"] = Decode(actions), ["backup_action_ids"] = Decode(alternates),
                ["card_ids"] = cards, ["backup_card_ids"] = backups
            };
            var result = DeepSeekRequest.ParseOrders(reply, board, out var detail);
            if (result == null || detail.Length != 0 || result.Cards.Count != cards.Count ||
                result.BackupCards.Count != backups.Count || result.Actions.Count != actions.Count ||
                result.Actions.Values.Count(o => o.Backup != null) != alternates.Count)
                throw new InvalidOperationException("账房录像包含无效或重复指令");
            return new CardSchedule
            {
                Battle = b, Origin = LedgerOrigin.Playback, PlayerAt = b.Player.Pos, Round = b.Round + 1,
                Picks = result.Cards, BackupCards = result.BackupCards, Current = result.Actions
            };
        }
    }
}
