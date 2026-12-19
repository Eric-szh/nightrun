using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NightRunRatDirector
{
    internal sealed partial class DeepSeekRequest : IDisposable
    {
        private readonly ICommandReply request;
        private readonly Stopwatch elapsed = Stopwatch.StartNew();
        internal bool IsDone => request.Done;
        internal bool Expired => elapsed.ElapsedMilliseconds >= 10000;
        internal bool HttpOk => IsDone && request.Code==200;
        internal bool AuthenticationRejected => IsDone && request.Code == 401;
        internal string Audit = "未完成请求";
        internal int PayloadBytes { get; }

        internal DeepSeekRequest(string key, TacticalBoard snapshot) : this(
            key,
            snapshot.Hive ? HiveOrders.Instruction :
            snapshot.Ledger ? LedgerSelection.Instruction :
            BattleMemory.Instruction +
            "The player has ended their actions in the rat boss room. You know their current position globally, even behind cover. Respect terrain, native action limits and the selected difficulty. Only use offered card IDs. Native refills are tentative. " +
            "Coordinates are [x,y], from the top-left. Terrain rows use . for floor, + for half cover, # for wall, and space for void. " +
            "For this round, choose where a rat on current_movement should land using the exact offered card_id. " +
            "For post_bite_dash, choose a retreat away from the player that uses shelter or frees a teammate's route. Dash does not attack. " +
            "Copy an exact at coordinate from that card's legal_landings. Optionally add up to two backup_landings from the same list, in preference order, in case the first path is blocked. " +
            "Use pack_strategy for this turn's moves, backups and next cards. suggested_moves is a coordinated starting plan, not a command. Improve it if useful. Never duplicate landing cells. " +
            "For spread, avoid adjacent clusters and repeated sectors relative to the player. Approach from multiple sides, maintain pressure, and prefer RatFlank with opposite support. Use landing_sector and adjacent_rats_at_landing in next card previews. " +
            "For rush, maximize the number of contact attacks now, then minimize distance. Do not detour just to spread out. Favor immediate contact cards over wind-ups when possible. " +
            "For unknown, use normal board tactics without guessing equipment. Respect mandatory retreats and wounded MeatRat survival in every strategy. " +
            "Use current_fixed_actions and enemy_action_order to coordinate around already announced actions. " +
            "Do not issue a replacement for a locked action. Keep allies that act earlier out of a committed charge lane when possible. " +
            "Keep a wounded MeatRat alive. Low HP alone never triggers Devour. It must first attack the player and have a reachable living ordinary rat when the next round is planned. " +
            "Prioritize contact cells marked possible_prey_after_attack for the wounded MeatRat, favoring sheltered ones. These prey IDs are estimates. Keep one nearby and leave the approach open. " +
            "Otherwise advance toward contact through shelter when possible instead of waiting repeatedly. For use_cover_first, only leave shelter for a marked attack. " +
            "Choose a devour_id per unit from current_devour for the native devour already planned. Prefer shelter and leave its prey available. Never invent a devour. " +
            "Separately, choose at most one card per rat from next_cards for the next round. Those cards do not change this round's movement or attacks. " +
            "Use the native previews: a RatScreech grants other rats a non-stacking movement bonus in the round after it is played. " +
            "Prefer one useful screech over redundant screeches. Charges need a clear straight lane, and MeatCrush or RatSwarm lock their threats when winding up. " +
            "For wounded MeatRats with eligible prey, favor cards likely to attack soon and enable Devour over delayed attacks. " +
            "Do not specify next-round coordinates. " +
            "Also return an intent string in Simplified Chinese, up to 80 Chinese characters. Summarize the tactical purpose of your actual choices " +
            "in one or two short clauses. When choosing both moves and cards, distinguish this round's movement from the next round's cards. " +
            "Briefly explain how the observed equipment affects your choices if known. Describe plans, not outcomes. Include goal, plan and review as above. Output JSON only, for example " +
            "{ \"moves\": [{ \"card_id\": \"2:RatBite\", \"landing\": [5, 4], \"backup_landings\": [[4, 4]] }], " +
            "\"devours\": [], \"card_ids\": [\"5:RatCharge\"], " +
            "\"goal\":\"保全肉鼠\",\"plan\":\"两轮内寻找安全吞食机会\",\"review\":\"continue\",\"intent\": \"本轮2号鼠贴近玩家；下轮让5号鼠用冲锋压住直线。\" }.",
            snapshot.Data,
            1472)
        {
        }

        internal static byte[] BuildPayload(string instruction, object options, int maxTokens)
        {
            if (!WhaleDialogue.Enabled) instruction=instruction.Replace(WhaleLine.Instruction,string.Empty);
            else if(instruction.Contains(WhaleLine.Instruction))
                instruction+=" Include emotion, taunt, player_win and player_loss in that same JSON object alongside the tactical fields.";
            var payload = new
            {
                model = ModelName,
                reasoning_effort = "none",
                temperature = 0,
                max_tokens = maxTokens,
                response_format = new { type = "json_object" },
                messages = new[]
                {
                    new { role = "system", content = instruction },
                    new { role = "user", content = JsonConvert.SerializeObject(options, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }) }
                }
            };
            return Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(payload));
        }

        private DeepSeekRequest(string key, string instruction, object options, int maxTokens)
            : this(key, BuildPayload(instruction, options, maxTokens), null) { }

        // No request object or header is created while producing/validating the board.
        internal DeepSeekRequest(string key, byte[] bytes, Action<string> stage)
        {
            PayloadBytes = bytes.Length;
            request = (Online.Provider ?? throw new InvalidOperationException("联网指挥扩展尚未启用"))
                .Send(bytes, key, stage);
        }

        private JObject ReadResponse(out string status)
        {
            long ms = elapsed.ElapsedMilliseconds;
            if (AuthenticationRejected)
            {
                status = FormatHttpFailure(401, ms);
                return null;
            }
            if (!IsDone || Expired || request.Code == 0)
            {
                status = $"DeepSeek 连接未完成（{ms} ms）";
                return null;
            }
            if (!request.Success)
            {
                status = FormatHttpFailure(request.Code, ms);
                return null;
            }
            return Decode(request.Text,ms,out status);
        }

        internal static JObject Decode(string json,long ms,out string status)
        {
            try
            {
                var choices=JObject.Parse(json ?? "")["choices"] as JArray;
                var content=((choices?.First as JObject)?["message"] as JObject)?["content"] as JValue;
                var result = JObject.Parse(content?.Value as string ?? "");
                status = $"DeepSeek HTTP 200（{ms} ms）";
                return result;
            }
            catch (Exception error) when (error is JsonException || error is InvalidOperationException || error is ArgumentException)
            {
                status = $"DeepSeek HTTP 200，回复无法解析（{ms} ms）";
                return null;
            }
        }

        private static string FormatHttpFailure(long statusCode, long ms) =>
            $"DeepSeek HTTP {statusCode}（{ms} ms）" + (statusCode == 401 ? " · API 密钥认证失败" : "");

        internal ModelCardOrders Result(TacticalBoard snapshot, out string status, out string intent)
        {
            var reply = ReadResponse(out status);
            Audit = status;
            intent = ReadDecisionIntent(reply);
            if (reply == null)
                return null;
            var orders = ParseOrders(reply, snapshot, out string detail);
            status += detail;
            Audit = status + " " + CommandLog.Counts(reply, orders);
            if (orders != null && orders.Cards.Count == 0 && orders.Actions.Count == 0 &&
                orders.Landings.Count == 0 && orders.Devours.Count == 0)
                return null;
            return orders;
        }

        private static string ReadDecisionIntent(JObject reply)
        {
            const int maxLength = 120;
            if (reply == null)
                return null;
            string raw = (reply["intent"] as JValue)?.Value as string;
            string intent = raw == null ? "" : Regex.Replace(raw, @"[\s\p{Cc}\p{Cf}]+", " ").Trim();
            if (intent.Length == 0)
                return "模型未返回决策意图。";
            if (intent.Length <= maxLength)
                return intent;
            int end = char.IsHighSurrogate(intent[maxLength - 1]) ? maxLength - 1 : maxLength;
            return intent.Substring(0, end).TrimEnd() + "…";
        }

        internal static ModelCardOrders ParseOrders(JObject reply, TacticalBoard snapshot, out string detail)
        {
            var moves = reply["moves"] as JArray;
            var cards = reply["card_ids"] as JArray;
            var devours = reply["devours"] as JArray;
            if (snapshot.Ledger)
            {
                if (cards == null && !(reply["action_ids"] is JArray))
                {
                    detail = "，账房行动和选牌格式无效";
                    return null;
                }
                // Accept candidate IDs only. Coordinates are never trusted.
                cards ??= new JArray();
                moves = null;
                devours = null;
            }
            if (moves == null && cards == null && devours == null)
            {
                detail = "，选位和选牌回复格式无效";
                return null;
            }

            var orders = new ModelCardOrders();
            BattleMemory.ReadPlan(reply, orders);
            detail = "";
            if (cards != null)
            {
                int invalid = 0;
                var duplicates = new HashSet<int>();
                foreach (var token in cards)
                {
                    string id = (token as JValue)?.Value as string;
                    var offer = snapshot.Offers.Find(option => option.Id == id);
                    if (offer == null) { invalid++; continue; }
                    if (orders.Cards.ContainsKey(offer.Actor.Id))
                    {
                        duplicates.Add(offer.Actor.Id);
                        continue;
                    }
                    orders.Cards.Add(offer.Actor.Id, offer.Kind);
                }
                foreach (int id in duplicates) orders.Cards.Remove(id);
                if (invalid + duplicates.Count > 0)
                    detail += $"，{invalid + duplicates.Count} 项非法或重复选牌已忽略，未知选牌={invalid} 重复单位={duplicates.Count}";
                int badBackups=0;
                if (snapshot.Ledger && reply["backup_card_ids"] is JArray backups)
                {
                    var repeated = new HashSet<int>();
                    foreach (var token in backups)
                    {
                        string id = (token as JValue)?.Value as string;
                        var offer = snapshot.Offers.Find(option => option.Id == id);
                        if (offer == null || !orders.Cards.TryGetValue(offer.Actor.Id, out var first) ||
                            first == offer.Kind || offer.Kind == NightRun.Rules.CardKind.CartelBinge) { badBackups++; continue; }
                        if (orders.BackupCards.ContainsKey(offer.Actor.Id)) repeated.Add(offer.Actor.Id);
                        else orders.BackupCards.Add(offer.Actor.Id, offer.Kind);
                    }
                    foreach (int unit in repeated) orders.BackupCards.Remove(unit);
                    if(badBackups+repeated.Count>0) detail += $"，无效备选牌={badBackups} 重复单位={repeated.Count}";
                }
                if (snapshot.Ledger)
                {
                    int bad = LedgerActions.Read(reply, snapshot, orders);
                    snapshot.Pressure?.Apply(orders);
                    if (bad > 0) detail += $"，{bad} 项非法或重复行动已忽略";
                    if (orders.Cards.Count == 0 && orders.Actions.Count == 0)
                    {
                        detail += "，无有效行动或选牌";
                        return null;
                    }
                }
            }

            if (devours != null)
            {
                int rejectedDevours = 0;
                foreach (var token in devours)
                {
                    var entry = token as JObject;
                    var id = (entry?["devour_id"] as JValue)?.Value as string;
                    if (entry == null || !TryCoordinate(entry["unit_id"], out int rat) ||
                        !snapshot.DevourOffers.TryGetValue(rat, out var pool) ||
                        orders.Devours.ContainsKey(rat) || pool.Find(pick => pick.Id == id) is not Candidate choice)
                    {
                        rejectedDevours++;
                        continue;
                    }
                    orders.Devours.Add(rat, choice);
                }
                if (rejectedDevours > 0)
                    detail += $"，{rejectedDevours} 个吞食候选无效";
            }

            if (moves == null)
                return orders;
            int unknown=0, outside=0;
            var validMoves = new List<(CardOffer Offer, NightRun.Rules.Pos Landing, NightRun.Rules.Pos[] Backups)>();
            foreach (var token in moves)
            {
                var row = token as JObject;
                string id = (row?["card_id"] as JValue)?.Value as string;
                if (id == null || !snapshot.MoveOffers.TryGetValue(id, out var offer)) { unknown++; continue; }
                if (!TryLanding(row["landing"], snapshot.Landings[id], out var cell)) { outside++; continue; }
                var backups = new List<NightRun.Rules.Pos>(2);
                if (row["backup_landings"] is JArray alternates)
                {
                    foreach (var alternate in alternates.Take(2))
                    {
                        if (TryLanding(alternate, snapshot.Landings[id], out var backup) &&
                            backup != cell && !backups.Contains(backup))
                            backups.Add(backup);
                    }
                }
                validMoves.Add((offer, cell, backups.ToArray()));
            }

            var repeatedActors = new HashSet<int>(validMoves.GroupBy(pick => pick.Offer.Actor.Id)
                .Where(group => group.Count() > 1).Select(group => group.Key));
            var repeatedCells = new HashSet<NightRun.Rules.Pos>(validMoves.GroupBy(pick => pick.Landing)
                .Where(group => group.Count() > 1).Select(group => group.Key));
            foreach (var pick in validMoves)
            {
                if (repeatedActors.Contains(pick.Offer.Actor.Id) || repeatedCells.Contains(pick.Landing))
                    continue;
                orders.Landings.Add(pick.Offer, pick.Landing);
                if (pick.Backups.Length > 0)
                    orders.Backups.Add(pick.Offer, pick.Backups);
            }
            int rejected = moves.Count - orders.Landings.Count;
            if (rejected > 0)
                detail += $"，{rejected} 个无效或重复落点交回原版，未知移动={unknown} 非候选坐标={outside} 重复单位={repeatedActors.Count} 冲突格={repeatedCells.Count}";
            return orders;
        }

        private static bool TryLanding(JToken token, NightRun.Rules.Pos[] allowed, out NightRun.Rules.Pos cell)
        {
            cell = default;
            if (!(token is JArray xy) || xy.Count != 2 || !TryCoordinate(xy[0], out int x) ||
                !TryCoordinate(xy[1], out int y))
                return false;
            cell = new NightRun.Rules.Pos(x, y);
            return Array.IndexOf(allowed, cell) >= 0;
        }

        private static bool TryCoordinate(JToken token, out int coordinate)
        {
            coordinate = 0;
            return token?.Type == JTokenType.Integer && int.TryParse(token.ToString(Formatting.None), out coordinate);
        }

        public void Dispose()
        {
            request.Dispose();
        }
    }
}

