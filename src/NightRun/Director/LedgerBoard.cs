using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static partial class LedgerSelection
    {
        private static int RoomAt(Battle b, Pos p) => Ledger.RoomOf(b.Grid.W, b.Grid.H, p);

        private static object PlayerInfo(Battle b, int? selectedHand)
        {
            var p = b.Player;
            var primary = b.MyHand(1);
            return new
            {
                unit_id = p.Id, at = Cell(p.Pos), room = RoomAt(b, p.Pos), hp = p.Hp, max_hp = p.MaxHp,
                ap = p.AP, stun = p.StunTurns, bleeding = p.Bleeding, facing = p.Facing.ToString(),
                watching = p.Watching, guarding = p.Guarding, aimed = p.Aimed,
                selected_hand = selectedHand, right_hand = primary?.Weapon?.Id, loaded = primary?.Loaded,
                ammo_kind = primary?.Rounds.ToString(), jammed = primary?.Jammed,
                utility_crowbar = p.UtilityCrowbar, can_pry = b.HasCrowbar,
                pry_ap = b.Cfg.ShutterPryCost, pry_percent = b.ShutterPryChance
            };
        }

        // Keep 0.3.4-only references outside the methods JIT-compiled on older versions.
        // Older clients never produce OpenDoor or Push intents.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static Door OrderedDoor(Battle b) => b.OrderedDoor;

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static int PushBonus(Battle b, Unit u) => b.LedgerPushBonus(u);

        private static object ActorInfo(Battle b, Unit u)
        {
            var p = b.Player.Pos;
            var intent = u.Intent;
            bool sight = b.TraceSightNow(u.Pos, p, out var obstruction);
            return new
            {
                unit_id = u.Id, boss = u.LedgerBoss, ally_of_player = u.IsAlly, role = u.Kind.ToString(),
                at = Cell(u.Pos), room = RoomAt(b, u.Pos), facing = u.Facing.ToString(),
                hp = u.Hp, max_hp = u.MaxHp, bleeding = u.Bleeding, stun = u.StunTurns,
                mood = u.Mood.ToString(), surrendered = u.Surrendered, deck = u.Cards?.Deck.ToString(),
                wind_up = u.Cards?.WindUp, numb_until = u.Cards?.NumbUntil,
                sight_to_player = sight, blocked_at = sight ? null : Cell(obstruction),
                cover_from_player = b.CoverAgainst(p, u.Pos), player_in_cover = b.CoverAgainst(u.Pos, p),
                push_bonus = b.LedgerBoss?.Intent.Kind == IntentKind.Push && LedgerActions.Eligible(u)
                    ? PushBonus(b, u) : 0,
                current_card = intent.Card.ToString(), current_action = intent.Kind.ToString(),
                intent_dest = intent.Kind != IntentKind.None && b.Grid.InBounds(intent.Dest) ? Cell(intent.Dest) : null,
                plan_at = intent.HasPlanAt ? Cell(intent.PlanAt) : null,
                attack_target = intent.Attacks ? (int?)intent.TargetId : null
            };
        }

        private static readonly Pos[] Neighbours =
            { new Pos(-1, 0), new Pos(1, 0), new Pos(0, -1), new Pos(0, 1) };

        // ShutterBeat in 0.3.3 includes the reversal on the due round. The
        // player sees LedgerCycle first, then LedgerFlip runs before enemies.
        // Model those two phases explicitly, including on 0.3.2.x.
        internal readonly struct ShutterForecast
        {
            readonly bool open, cycles;
            readonly int phase, openRounds, period, flip, now;
            internal readonly bool Busy, Ordered;
            internal bool Blocked => Busy && cycles;

            internal ShutterForecast(Battle b, Door d, int pending)
            {
                now = b.Round;
                open = d.Open;
                cycles = d.Beat && !d.Pried && !b.LedgerOpen;
                Busy = b.UnitAt(d.Pos) != null || b.BodyAt(d.Pos) != null;
                // Only present occupancy is certain. A blocked flip skips the phase change too.
                flip = cycles && pending > 0 && !(Busy && pending == now) ? pending : 0;
                // 0.3.4 processes the command AFTER LedgerFlip. Use the native getter
                // so stun, pain and pried shutters cancel the order on the same turn.
                Ordered = cycles && b.LedgerBoss?.Intent.Kind == IntentKind.OpenDoor &&
                    ReferenceEquals(d, OrderedDoor(b));
                if (Ordered && flip == now) flip = 0;
                phase = Ordered ? 1 - now : d.Phase;
                openRounds = b.Cfg.ShutterOpenRounds;
                period = Math.Max(1, openRounds + b.Cfg.ShutterClosedRounds);
            }

            internal bool Start(int round)
            {
                if (round == now || !cycles) return open;
                int shift = flip > 0 && round > flip ? openRounds : 0;
                int beat = Math.Max(1, round) - 1 + phase + shift;
                return (beat % period + period) % period < openRounds;
            }

            internal bool Enemy(int round) => (Ordered && round == now) || (flip > 0 && flip == round ? !Start(round) : Start(round));
        }

        internal sealed class LedgerForecast
        {
            internal readonly int[] Rounds;
            internal readonly object[] Doors;
            internal readonly object Reinforcements;
            internal readonly string Summary;

            internal LedgerForecast(Battle b)
            {
                Rounds = new[] { b.Round + 1, b.Round + 2, b.Round + 3 };
                int flip = b.PendingFlipRound;
                int[] openCounts = new int[Rounds.Length];
                int nextEnemyOpen = 0, busyCount = 0;
                var opening = new List<string>();
                var closing = new List<string>();
                Doors = b.Doors.Select(d =>
                {
                    var shutter = new ShutterForecast(b, d, flip);
                    if (shutter.Blocked) busyCount++;
                    var future = Rounds.Select(shutter.Start).ToArray();
                    for (int i = 0; i < future.Length; i++)
                        if (future[i]) openCounts[i]++;
                    bool next = shutter.Enemy(Rounds[0]);
                    if (next) nextEnemyOpen++;
                    if (next != d.Open) (next ? opening : closing).Add(At(d.Pos));
                    return (object)new
                    {
                        id = d.Id, at = Cell(d.Pos),
                        rooms = Neighbours.Select(step => RoomAt(b, d.Pos + step)).Where(room => room >= 0).Distinct().ToArray(),
                        open = d.Open, pried = d.Pried, busy_now = shutter.Busy,
                        ordered_open = shutter.Ordered, current_enemy_open = shutter.Enemy(b.Round),
                        start_open = future, next_enemy_open = next
                    };
                }).ToArray();
                Reinforcements = SpawnInfo(b, out string spawnText);
                string flipText = flip == 0 ? "" : $" · 第{flip}轮行动后翻转" +
                    (flip == b.LeverFlipRound ? "（已排定）" : "（预告）");
                Summary = $"全图 {b.Grid.W}×{b.Grid.H} · 玩家 ({b.Player.Pos.X},{b.Player.Pos.Y})" +
                    $" · 已开 {b.Doors.Count(d => d.Open)}/{Doors.Length}\n" +
                    $"第{Rounds[0]}–{Rounds[2]}轮开局预计开门 {string.Join("/", openCounts)}" +
                    $" · 下轮敌方行动前 {nextEnemyOpen}" + flipText +
                    (busyCount > 0 ? $" · 门口占用 {busyCount}，可能有变" : "") +
                    (opening.Count == 0 ? "" : "\n预计将开 " + string.Join(" ", opening)) +
                    (closing.Count == 0 ? "" : "\n预计将关 " + string.Join(" ", closing)) + "\n" + spawnText;
            }
        }

        // Only a native warning queues a spawn. Future windows follow the round
        // schedule, including skipped waves. Successful spawns alone advance the role.
        private static object SpawnInfo(Battle b, out string summary)
        {
            int first = Math.Max(1, b.Cfg.LedgerSpawnFirst);
            int every = Math.Max(1, b.Cfg.LedgerSpawnEvery);
            int left = Math.Max(0, b.Cfg.LedgerSpawnMax - b.LedgerSpawned);
            int free = Math.Max(0, b.Cfg.LedgerSpawnCap - b.LedgerSoldiers);
            int count = b.LedgerSpawns.Count;
            string inactive = count == 0 ? "no_spawn_points" : b.LedgerOpen ? "boss_down" : left == 0 ? "budget_spent" : null;
            bool active = inactive == null;
            var windows = new List<object>();
            var notices = new List<string>();
            if (active)
            {
                // The warning check for round + 1 has already run at StartRound.
                int wave = Math.Max(0, (b.Round + 2 - first + every - 1) / every);
                for (int i = 0; i < Math.Min(2, left); i++, wave++)
                {
                    int arrival = first + wave * every;
                    int source = wave % count;
                    windows.Add(new { point = source, warning_round = arrival - 1, arrival_round = arrival });
                    if (i == 0)
                        notices.Add($"候选 · 第{arrival - 1}轮检查，满足条件则第{arrival}轮到达 {At(b.LedgerSpawns[source].Cell)}");
                }
            }
            var points = b.LedgerSpawns.Select((s, i) =>
            {
                bool queued = active && s.Warned;
                var landing = active ? SpawnLanding(b, s) : null;
                if (queued)
                {
                    string where = landing == null ? "当前无空位" : $"预计落点 ({landing[0]},{landing[1]})";
                    notices.Insert(0, $"已预警 · 第{b.Round + 1}轮尝试增援 {At(s.Cell)}，{where}");
                }
                return new
                {
                    id = i, at = Cell(s.Cell), room = s.Room, side = s.Side.ToString(),
                    warned = queued, arrival_round = queued ? (int?)(b.Round + 1) : null,
                    possible_landing_now = landing
                };
            }).ToArray();
            summary = $"士兵 {b.LedgerSoldiers} · " + (inactive switch
            {
                "no_spawn_points" => "本局无增援点",
                "boss_down" => "头目倒下，增援停止",
                "budget_spent" => "增援次数已用完",
                _ => $"上限 {b.Cfg.LedgerSpawnCap} · 剩余增援 {left}" + (free == 0 ? " · 满员暂缓" : "") +
                    "\n" + string.Join("\n", notices)
            });
            return new
            {
                active, inactive_reason = inactive, soldiers = b.LedgerSoldiers, soldier_cap = b.Cfg.LedgerSpawnCap,
                slots_now = active ? free : 0,
                spawned = b.LedgerSpawned, max_total = b.Cfg.LedgerSpawnMax, budget_left = active ? left : 0,
                next_role = active ? (b.LedgerSpawned % 2 == 0 ? "melee" : "gun") : null,
                first_arrival = first, interval = every, points, conditional_windows = windows
            };
        }

        private static string At(Pos p) => $"({p.X},{p.Y})";

        // Mirror SpawnSpot's row-major tie break without spawning or advancing RNG.
        private static int[] SpawnLanding(Battle b, LedgerSpawn s)
        {
            Ledger.RoomRect(b.Grid.W, b.Grid.H, s.Room, out int x0, out int y0, out int w, out int h);
            int best = int.MaxValue;
            Pos? result = null;
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                int dist = Math.Abs(x - s.Cell.X) + Math.Abs(y - s.Cell.Y);
                if (dist >= best) continue;
                var p = new Pos(x, y);
                if (!b.Grid.Walkable(p) || b.IsOccupied(p) || b.BodyAt(p) != null || b.TrapAt(p) != null) continue;
                result = p;
                best = dist;
            }
            return result.HasValue ? Cell(result.Value) : null;
        }
    }
}
