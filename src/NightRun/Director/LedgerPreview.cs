using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Observe native action and draw decisions on a clone. Never supply a draw or
    // advances the live RNG. The original pool remains the upper bound on offers.
    internal sealed class LedgerPreview
    {
        [ThreadStatic] private static LedgerPreview active;
        private readonly Battle copy;
        private readonly Battle original;
        private TacticalBoard board;

        internal static TacticalBoard BoardFor(Battle battle, out Battle original)
        {
            original = null;
            if (active == null || !ReferenceEquals(active.copy, battle) ||
                active.original.Round != battle.Round) return null;
            original = active.original;
            return active.board;
        }
        private readonly Dictionary<int, HashSet<CardKind>> available = new Dictionary<int, HashSet<CardKind>>();

        private LedgerPreview(Battle battle)
        {
            original = battle;
            copy = battle.Clone(battle.Rng.State);
            copy.Grid = TacticalBoard.CopyGrid(battle.Grid);
            // HeldItem.Clone is shallow. A simulated shot must never wear down
            // an item in the real battle. Preserve aliases only within the copy.
            var weapons = new Dictionary<WeaponSpec, WeaponSpec>();
            WeaponSpec Isolate(WeaponSpec spec)
            {
                if (spec == null) return null;
                if (!weapons.TryGetValue(spec, out var cloned))
                    weapons[spec] = cloned = spec.Clone();
                return cloned;
            }
            void Detach(HeldItem item)
            {
                if (item != null) item.Weapon = Isolate(item.Weapon);
            }
            foreach (var actor in copy.Units)
            {
                if (actor.Hands != null) foreach (var hand in actor.Hands) Detach(hand);
                Detach(actor.Gun);
                Detach(actor.Gun2);
                Detach(actor.Grabbed);
                actor.HandUse = actor.HandUse?.Clone();
                actor.UtilityBlade = Isolate(actor.UtilityBlade);
            }
            copy.RecordEvents = false;
        }

        internal static bool Observe(Battle b, Unit actor, CardState state)
        {
            var p = active;
            if (p == null || !ReferenceEquals(p.copy, b)) return false;
            // After an unusable pile, Draw invokes DrawFrom again on the native refill.
            if (LedgerSelection.Eligible(b, actor, 0))
                p.available[actor.Id] = new HashSet<CardKind>(state.Pile.Select(k => (CardKind)k)
                    .Where(k => k != CardKind.None && b.CanDraw(actor, k)));
            return true;
        }

        internal static string Filter(Battle battle, TacticalBoard snapshot)
        {
            var offers = snapshot.Offers;
            var probe = new LedgerPreview(battle) { board = snapshot };
            foreach (var u in probe.copy.Units.Where(LedgerActions.Eligible))
            {
                var kind = u.Intent.Kind;
                if (kind == IntentKind.Zone || kind == IntentKind.WindUp || kind == IntentKind.Unleash ||
                    kind == IntentKind.Sweep || kind == IntentKind.Lever || kind == IntentKind.Charge ||
                    kind == IntentKind.OpenDoor || kind == IntentKind.Push)
                    snapshot.FixedLedger.Add(new { unit_id = u.Id, kind = kind.ToString(), card = u.Intent.Card.ToString(),
                        cells = probe.copy.IntentCells(u).Select(p => new[] { p.X, p.Y }).ToArray() });
            }
            var before = active;
            try
            {
                active = probe;
                if (!probe.copy.Apply(BattleAction.EndTurn()))
                    return "原版拒绝预演，保留当前候选";
                if (probe.copy.IsOver || probe.copy.Cleared)
                {
                    offers.Clear();
                    return "预演未进入下轮，仅选本轮行动";
                }
                if (probe.copy.Round != battle.Round + 1 || probe.available.Count == 0)
                    return "预演未取得抽牌结果，保留当前候选";
            }
            finally { active = before; }

            int count = offers.Count;
            var keep = new List<CardOffer>();
            foreach (var group in offers.GroupBy(o => o.Actor.Id))
            {
                var actor = probe.copy.Find(group.Key);
                if (actor == null || actor.Down || actor.Cards == null ||
                    actor.Cards.DrawnRound != probe.copy.Round ||
                    !probe.available.TryGetValue(group.Key, out var legal)) continue;
                // A forced close-range action can replace the drawn card. Do not
                // pretend the model controls it. Never add speculative refill cards.
                if (actor.Intent.Card == CardKind.Butt && actor.Cards.Drawn != (int)CardKind.Butt) continue;
                var options = group.Where(o => legal.Contains(o.Kind)).ToList();
                if (options.Count > 1) keep.AddRange(options);
            }
            offers.Clear();
            offers.AddRange(keep);
            return $"抽牌预演 · {count} 项中保留 {keep.Count} 项";
        }
    }
}
