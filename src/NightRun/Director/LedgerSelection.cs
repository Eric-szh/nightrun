using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using Newtonsoft.Json.Linq;

namespace NightRunRatDirector
{
    internal static partial class LedgerSelection
    {
        internal const string Instruction = BattleMemory.Instruction +
            "Follow boss_strategy. With prioritize_contact prefer a safe route to contact and an offered offensive card over repeated support. " +
            "With protect_low_hp prefer cover and safe contact. Higher pressure_score is better. Forecasts assume a stationary player, not guaranteed attacks. " +
            "You direct the opposing team in a turn-based Ledger board game after the player finishes acting. " +
            "Two independent tasks. THIS round: choose one exact action_id per unit in current_actions and optionally one distinct backup from the same unit. " +
            "Only choose listed IDs. Never repeat destinations across primary moves. A pair of landing and support target is indivisible. " +
            "Respect the announced card and fixed_previews. A native flag marks the predicted original choice. Each preview assumes prior units followed their original plans. " +
            "NEXT round: choose cards. Empty lists require empty answers. " +
            "For each unit in next_cards choose exactly one of its offered card_id strings. No coordinates or extra actions. " +
            "Use CartelBinge (集体服药) at most once across the team. Never translate or invent IDs. " +
            "For each primary choose one different backup_card_ids entry from the SAME unit's list if possible, excluding CartelBinge. " +
            "Use the full map. Coordinates [x,y] start at top left, x right, y down. Rooms 0..8 are row-major, -1 is a divider. " +
            "Door data overrides terrain at door cells. Check player position, cover and sight now, then which rooms will connect when the chosen cards act. " +
            "The player can pry closed shutters with a utility crowbar. A pried shutter stays open. " +
            "start_open lists projected openings at the start of each forecast round. next_enemy_open is after any due flip before next round's enemies act. " +
            "Assume clear doorways for forecasts. Occupants and bodies can prevent closing or flipping. An announced lever can be interrupted. " +
            "Only warned spawns are queued. Later windows depend on free slots, budget and room space. Yielding the marked cell can change the landing. " +
            "When the boss falls shutters stay open, reinforcements stop and remaining units keep playing. " +
            "CartelOpen resets the ordered shutter's cycle after this turn's flip. CartelPush grants the listed push_bonus to guards. Both are fixed when announced. " +
            "Lever schedules a delayed door reversal. Inject helps a teammate even if the action type says Shutter. " +
            "Refill offers and future openings are tentative. Terrain . floor, + half cover, # full cover, space void. " +
            "Return only JSON with goal, plan, review, action_ids, backup_action_ids, card_ids, backup_card_ids (four arrays of exact strings), " +
            "and intent (one short Simplified Chinese sentence on current choices and next cards, up to 80 characters).";

        internal static bool Eligible(Battle b, Unit u, int stunLimit) =>
            b.Boss && b.LedgerRoom && !u.IsAlly && !u.Down && !u.Surrendered && !u.Escaped &&
            u.Mood == Mood.Hostile && u.Cards != null && u.Cards.WindUp == 0 && u.StunTurns <= stunLimit &&
            (u.Def == EnemyDefs.CartelMelee || u.Def == EnemyDefs.CartelGun) &&
            (u.Brain is GunBrain || u.Brain is ResidentBrain);

        private static int[] Cell(Pos p) => new[] { p.X, p.Y };

        internal static TacticalBoard Capture(Battle b) => CaptureForHand(b, null);

        internal static TacticalBoard CaptureForHand(Battle b, int? selectedHand) => CaptureCore(b, selectedHand, false);

        internal static TacticalBoard Project(Battle b, int? selectedHand) => CaptureCore(b, selectedHand, true);

        private static TacticalBoard CaptureCore(Battle b, int? selectedHand, bool preview)
        {
            if (!b.LedgerRoom || !b.Boss) throw new InvalidOperationException("Not a Ledger room");
            var snapshot = new TacticalBoard { Ledger = true, Width = b.Grid.W, Height = b.Grid.H };
            if (!b.IsOver && !b.Cleared) snapshot.Offers.AddRange(CardSelection.NextPools(b, true));
            if (b.IsOver || b.Cleared) return snapshot;
            if (preview)
                snapshot.LedgerSummary = LedgerPreview.Filter(b, snapshot);
            if (!snapshot.HasLedgerChoice) return snapshot;
            if (preview && BattleMemory.Get(b) != null)
            {
                snapshot.Pressure = BossPressure.Evaluate(b,snapshot);
                if (snapshot.Pressure != null) snapshot.LedgerSummary += "\n" + snapshot.Pressure.Label;
            }
            var rows = new string[b.Grid.H];
            for (int y = 0; y < rows.Length; y++)
            {
                var row = new char[b.Grid.W];
                for (int x = 0; x < row.Length; x++)
                    row[x] = TacticalBoard.TerrainSymbol(b.Grid.Get(new Pos(x, y)));
                rows[y] = new string(row);
            }

            var forecast = new LedgerForecast(b);
            snapshot.LedgerSummary = preview ? snapshot.LedgerSummary + "\n" + forecast.Summary : forecast.Summary;
            snapshot.Data = new
            {
                room = "cartel_boss", round = b.Round, next_round = b.Round + 1,
                difficulty = b.Difficulty.ToString(), width = b.Grid.W, height = b.Grid.H,
                terrain = rows, entry = Cell(b.Entry), exit = Cell(b.Exit),
                smoke = b.Smoke.Select(s => new { at = Cell(s.Center), rounds_left = s.RoundsLeft }).ToArray(),
                traps = b.Traps.Where(t => !t.Sprung).Select(t => Cell(t.Pos)).ToArray(),
                bodies = b.Units.Where(u => u.Down && b.BodyAt(u.Pos) != null).Select(u => Cell(u.Pos)).ToArray(),
                player = PlayerInfo(b, selectedHand),
                boss_down = b.LedgerOpen, pending_flip_round = b.PendingFlipRound,
                flip_source = b.PendingFlipRound == 0 ? "none" :
                    b.LeverFlipRound == b.PendingFlipRound ? "scheduled" : "announced",
                forecast_rounds = forecast.Rounds, doors = forecast.Doors,
                reinforcements = forecast.Reinforcements,
                actors = b.Units.Where(u => !u.Down && !u.Escaped && u != b.Player)
                    .Select(u => ActorInfo(b, u)).ToArray(),
                boss_strategy = snapshot.Pressure?.Describe(),
                current_actions = snapshot.Actions.Select(a => a.Describe()).ToArray(), fixed_previews = snapshot.FixedLedger,
                next_cards = snapshot.Offers.Select(o => new
                {
                    card_id = o.Id, unit_id = o.Actor.Id, name = Name(o.Kind), copies = o.Copies,
                    native_mode = o.Rule.Mode.ToString(), native_effects = o.Rule.Fx.ToString(),
                    after_native_refill = o.Refill
                }).ToArray()
            };
            return snapshot;
        }

        internal static TacticalBoard Prepare(Battle battle, Func<TacticalBoard> project, bool online,
            Action<string> stage, Action<Exception> recover, out byte[] bytes)
        {
            bytes = null;
            try
            {
                stage("预演与生成全局棋盘");
                var board = project();
                BattleMemory.Attach(battle,board);
                if (online && board.HasLedgerChoice)
                {
                    stage("编码全局棋盘");
                    bytes = DeepSeekRequest.BuildPayload(Instruction, board.Data, 1472);
                }
                return board;
            }
            catch (Exception error) when (error is InvalidOperationException || error is Newtonsoft.Json.JsonException ||
                error is ArgumentException || error is NullReferenceException || error is IndexOutOfRangeException)
            {
                recover(error);
                stage("生成基础棋盘");
                var basic = BasicBoard(battle);
                BattleMemory.Attach(battle,basic);
                if (online && basic.Offers.Count > 0)
                {
                    stage("编码基础棋盘");
                    bytes = DeepSeekRequest.BuildPayload(BasicInstruction, basic.Data, 1472);
                }
                return basic;
            }
        }

        // Independent of predicted sight, projected doors and spawn calculations.
        // Keep the original per-unit eligibility and deck filtering even in recovery.
        internal static TacticalBoard BasicBoard(Battle b)
        {
            if (!b.LedgerRoom || !b.Boss) throw new InvalidOperationException();
            var snapshot = new TacticalBoard { Ledger = true, Width = b.Grid.W, Height = b.Grid.H,
                LedgerSummary = "基础棋盘 · 原版牌堆与当前门态" };
            if (!b.IsOver && !b.Cleared) snapshot.Offers.AddRange(CardSelection.NextPools(b, true));
            if (snapshot.Offers.Count == 0) return snapshot;
            var actors = new JArray();
            var doors = new JArray();
            var choices = new JArray();
            foreach (var u in b.Units)
                if (!u.IsAlly && !u.Down && !u.Escaped)
                    actors.Add(new JObject { ["unit_id"] = u.Id, ["boss"] = u.LedgerBoss,
                        ["at"] = new JArray(Cell(u.Pos)), ["hp"] = u.Hp, ["stun"] = u.StunTurns,
                        ["current_card"] = u.Intent.Card.ToString() });
            foreach (var door in b.Doors)
                doors.Add(new JObject { ["at"] = new JArray(Cell(door.Pos)), ["open"] = door.Open, ["pried"] = door.Pried });
            foreach (var o in snapshot.Offers)
                choices.Add(new JObject { ["card_id"] = o.Id, ["unit_id"] = o.Actor.Id,
                    ["name"] = Name(o.Kind), ["copies"] = o.Copies, ["after_native_refill"] = o.Refill });
            snapshot.Data = new JObject
            {
                ["room"] = "cartel_boss", ["round"] = b.Round, ["next_round"] = b.Round + 1,
                ["difficulty"] = b.Difficulty.ToString(), ["boss_down"] = b.LedgerOpen,
                ["player"] = new JObject { ["at"] = new JArray(Cell(b.Player.Pos)), ["hp"] = b.Player.Hp,
                    ["utility_crowbar"] = b.Player.UtilityCrowbar },
                ["actors"] = actors, ["doors"] = doors, ["next_cards"] = choices
            };
            return snapshot;
        }

        internal const string BasicInstruction = BattleMemory.Instruction +
            "Turn-based Ledger board game. Choose one offered card_id per unit from next_cards for next round. " +
            "Current actions and all rules remain native. Return JSON with goal, plan, review, card_ids and backup_card_ids (arrays of exact strings) and intent (one short Simplified Chinese sentence).";

        internal static string Actor(Unit u) => (u.LedgerBoss ? "头目" : "士兵") + u.Id;

        internal static string Name(CardKind card) => card switch
        {
            CardKind.CartelOpen => "开门", CardKind.CartelPush => "督战",
            CardKind.CartelLever => "拉闸", CardKind.CartelPress => "逼近", CardKind.CartelSmash => "重击",
            CardKind.CartelRally => "召集同伙", CardKind.CartelSweep => "横扫", CardKind.CartelShutter => "关闭卷帘门",
            CardKind.CartelDrug or CardKind.CartelGunDrug => "服药强攻", CardKind.CartelPowder => "抛撒药粉",
            CardKind.CartelInject => "注射药剂", CardKind.CartelWeld => "焊死卷帘门", CardKind.CartelBinge => "集体服药",
            CardKind.GunSuppress => "压制射击", CardKind.GunCross => "交叉射击", CardKind.LockOn => "紧逼",
            CardKind.SeekFire => "寻找射界", CardKind.RunFire => "移动射击", CardKind.SteadyFire => "稳定射击",
            CardKind.Volley => "定点连射", CardKind.DoubleTap => "连续射击", CardKind.PinShot => "定点射击",
            CardKind.Hesitate => "迟疑", CardKind.RunGun => "游走射击", CardKind.Flee => "逃离",
            CardKind.Pursue => "追击", CardKind.Butt => "近身反击", CardKind.None => "未出牌",
            _ => card.ToString()
        };

        internal static string Announced(Unit u)
        {
            string action = u.Intent.Kind.ToString();
            if (u.Intent.Card != CardKind.None)
                return Name(u.Intent.Card) + (action == "WindUp" ? "（蓄力）" : action == "Unleash" ? "（释放）" : "");
            if (u.StunTurns > 0) return "眩晕";
            return action switch
            {
                "Reload" => "装填", "Wait" => "等待", "ClearJam" => "排障",
                "None" => "待命", "Reposition" => "调整站位", "Flee" => "逃离", _ => action
            };
        }

        internal static bool Adopted(CardSchedule plan, Unit u, CardKind wanted) =>
            u != null && !u.Down && plan.Battle.Round == plan.Round && u.Cards != null &&
            plan.Applied.TryGetValue(u.Id, out var drawn) && drawn == wanted &&
            u.Cards.DrawnRound == plan.Round && u.Cards.Drawn == (int)wanted && u.Intent.Card == wanted;

        internal static string Report(CardSchedule plan, out int count)
        {
            count = 0;
            var lines = new List<string>();
            if (plan.Picks == null) return "";
            foreach (var pair in plan.Picks)
            {
                var u = plan.Battle.Find(pair.Key);
                string actor = u == null ? "单位" + pair.Key : Actor(u);
                string reason;
                if (Adopted(plan, u, pair.Value))
                {
                    count++;
                    reason = "已采纳";
                }
                else if (plan.BackupCards != null && plan.BackupCards.TryGetValue(pair.Key, out var backup) &&
                    Adopted(plan, u, backup))
                {
                    count++;
                    reason = (plan.Rejections.TryGetValue(pair.Key, out var rejected) ? rejected + " · " : "") +
                        "采纳备选 " + Name(backup);
                }
                else if (u == null || u.Down) reason = "已离场或倒下";
                else if (plan.Battle.Round != plan.Round) reason = "未进入下一轮";
                else if (plan.Applied.ContainsKey(pair.Key)) reason = "原版改为" + Announced(u);
                else if (plan.Battle.Player.Pos != plan.PlayerAt) reason = "玩家位置变化";
                else if (u.Cards?.DrawnRound != plan.Round) reason = "未抽牌 · " + Announced(u);
                else if (plan.Rejections.TryGetValue(pair.Key, out var why)) reason = why + " · 原版" + Announced(u);
                else reason = "未进入可控抽牌 · 原版" + Announced(u);
                lines.Add(actor + " " + Name(pair.Value) + " → " + reason);
            }
            return string.Join("\n", lines);
        }
    }
}
