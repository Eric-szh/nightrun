using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // These are preferences for the model. Only the native movement and card pools grant actions.
    internal sealed class PackTactics
    {
        internal string Strategy = "unknown";
        internal string Label = "装备未知 · 常规决策";
        internal string Kind;
        internal string Mode;
        internal bool Simulated;
        internal bool Gun;

        internal static PackTactics Observe(Battle battle, PlayerObservation sight)
        {
            if (sight?.Visible != true)
                return new PackTactics();
            var selected = sight.SelectedHand;
            WeaponSpec weapon;
            if (selected.HasValue && selected.Value >= -1 && selected.Value < battle.Player.Hands.Length)
            {
                weapon = battle.WeaponInHand(battle.Player, selected.Value);
                if (weapon == null && battle.MyHand(selected.Value) != null)
                    return new PackTactics();
            }
            else
            {
                // With no UI selection, only infer a weapon if the observation is unambiguous.
                var held = battle.Player.Hands.Where(hand => hand?.Weapon != null).ToArray();
                if (held.Length != 1)
                    return new PackTactics();
                weapon = held[0].Weapon;
            }
            if (weapon == null || weapon.Class == WeaponClass.Unarmed)
                return Profile("Unarmed", "徒手", false, false, false);
            if (weapon.IsMelee)
                return Profile("Melee", "近战", false, false, false);
            if (!weapon.IsGun)
                return new PackTactics();

            var mode = weapon.ModeNow;
            var kind = weapon.Kind;
            bool spread = kind == GunKind.Smg || kind == GunKind.Shotgun || kind == GunKind.Mg ||
                mode == FireMode.Sweep || mode == FireMode.Grenade || mode == FireMode.Band;
            string name = kind switch
            {
                GunKind.Smg => "冲锋枪",
                GunKind.Shotgun => "霰弹枪",
                GunKind.Pistol => "手枪",
                GunKind.Rifle => mode == FireMode.Single ? "半自动步枪" : "步枪",
                GunKind.Sniper => "狙击步枪",
                GunKind.Mg => "机枪",
                _ => kind.ToString()
            };
            return Profile(kind.ToString(), name, spread, true, false, mode.ToString());
        }

        private static PackTactics Profile(string kind, string name, bool spread, bool gun, bool simulated, string mode = null) =>
            new PackTactics
            {
                Kind = kind, Mode = mode, Gun = gun, Simulated = simulated,
                Strategy = spread ? "spread" : "rush",
                Label = (simulated ? "模拟" : "") + name + (spread ? " · 分散包围" : " · 直接进攻")
            };

        // Eight board sectors relative to the player, y grows downwards.
        internal static string Sector(Pos center, Pos at)
        {
            int x = at.X - center.X, y = at.Y - center.Y;
            if (Math.Abs(x) > 2 * Math.Abs(y)) return x > 0 ? "E" : "W";
            if (Math.Abs(y) > 2 * Math.Abs(x)) return y > 0 ? "S" : "N";
            if (x == 0 && y == 0) return "center";
            return (y > 0 ? "S" : "N") + (x > 0 ? "E" : "W");
        }

        internal static string Formation(CardSchedule plan)
        {
            var cells = plan.Moves.Values.Where(move => !move.IsDash && move.ResolvedAt.HasValue)
                .Select(move => move.ResolvedAt.Value).ToArray();
            if (cells.Length < 2) return null;
            var grid = plan.Battle.Grid;
            int contacts = cells.Count(p => grid.Adjacent(plan.PlayerAt, p));
            int sectors = cells.Select(p => Sector(plan.PlayerAt, p)).Distinct().Count();
            int neighbors = 0;
            for (int i = 0; i < cells.Length; i++)
                for (int j = i + 1; j < cells.Length; j++)
                    if (grid.Adjacent(cells[i], cells[j])) neighbors++;
            return $"追击 {cells.Length} 只 · {sectors} 个方向 · 相邻 {neighbors} 对 · 贴身 {contacts} 只";
        }

        internal object[] Suggestions(Battle battle, TacticalBoard board, Unit[] rats)
        {
            if (Strategy == "unknown" || board.MoveOffers.Count == 0)
                return Array.Empty<object>();
            var player = battle.Player.Pos;
            var grid = battle.Grid;
            var projected = rats.ToDictionary(u => u.Id, u => u.Pos);
            var reserved = new HashSet<Pos>();
            var lanes = new HashSet<Pos>();
            foreach (var unit in rats.Where(u => u.StunTurns == 0))
            {
                if (unit.Intent.Kind == IntentKind.Charge)
                    lanes.UnionWith(battle.IntentCells(unit));
                if (unit.Intent.Kind == IntentKind.Devour || unit.Intent.Card == CardKind.RatBurrow)
                    reserved.Add(unit.Intent.Dest);
            }
            var suggestions = new List<object>();
            var plans = new List<(CardOffer Offer, Pos[] Ranked)>();
            foreach (var offer in board.MoveOffers.Values.OrderByDescending(o => board.DevourApproaches.TryGetValue(o.Actor.Id, out int n) && n > 0)
                .ThenBy(o => board.Landings[o.Id].Length).ThenBy(o => o.Actor.Id))
            {
                var actor = offer.Actor;
                var others = projected.Where(pair => pair.Key != actor.Id).Select(pair => pair.Value).ToArray();
                int Score(Pos at)
                {
                    int distance = grid.Distance(player, at);
                    int score = lanes.Contains(at) ? -60 : 0;
                    if (offer.IsDash)
                        score += distance * 3 + (MeatRatSurvival.Sheltered(battle, player, at) ? 16 : 0);
                    else
                    {
                        score -= distance * (Strategy == "rush" ? 24 : 9);
                        if (grid.Adjacent(player, at)) score += Strategy == "rush" ? 80 : 28;
                        if (MeatRatSurvival.Wounded(actor))
                        {
                            if (DevourSelection.PreyAfterAttack(battle, actor, at).Length > 0) score += 160;
                            if (MeatRatSurvival.Sheltered(battle, player, at)) score += 12;
                        }
                        if (offer.Kind == CardKind.RatFlank && battle.Flanks(actor, at, player)) score += 10;
                    }
                    if (Strategy == "spread")
                    {
                        string side = Sector(player, at);
                        score -= 20 * others.Count(p => Sector(player, p) == side);
                        score -= 12 * others.Count(p => grid.Adjacent(p, at));
                    }
                    return score;
                }
                var ranked = board.Landings[offer.Id].Where(at => !reserved.Contains(at))
                    .OrderByDescending(Score).ThenBy(at => grid.Distance(actor.Pos, at)).ThenBy(at => grid.Index(at)).ToArray();
                if (ranked.Length == 0) continue;
                projected[actor.Id] = ranked[0];
                reserved.Add(ranked[0]);
                plans.Add((offer, ranked));
            }
            foreach (var plan in plans)
            {
                var cell = plan.Ranked[0];
                suggestions.Add(new
                {
                    card_id = plan.Offer.Id,
                    landing = new[] { cell.X, cell.Y },
                    sector = Sector(player, cell),
                    backup_landings = plan.Ranked.Skip(1).Where(p => !reserved.Contains(p)).Take(2)
                        .Select(p => new[] { p.X, p.Y }).ToArray()
                });
            }
            return suggestions.ToArray();
        }
    }
}
