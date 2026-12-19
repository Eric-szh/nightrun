using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed class CardOffer
    {
        internal Unit Actor;
        internal CardKind Kind;
        internal CardDef Rule;
        internal bool IsDash;
        internal int Copies;
        internal bool Refill;

        internal string Id => IsDash ? $"{Actor.Id}:Dash" : $"{Actor.Id}:{Kind}";
    }

    internal static class CardSelection
    {
        internal static bool CanOffer(Unit actor, int stunLimit) =>
            actor.Cards != null && actor.Cards.WindUp == 0 && !actor.Down && !actor.IsAlly &&
            actor.Pest && actor.StunTurns <= stunLimit && actor.Brain is MeleeBrain;

        internal static List<CardOffer> Offers(Battle battle, Unit actor, bool untilNextRound = false, List<int> pile = null)
        {
            if (!CanOffer(actor, untilNextRound ? 1 : 0))
                return new List<CardOffer>();
            return Available(battle, actor, pile);
        }

        internal static List<CardOffer> Available(Battle battle, Unit actor, List<int> pile = null)
        {
            var offers = new List<CardOffer>();
            var cards = actor.Cards;
            var source = pile ?? cards.Pile;
            foreach (int value in source.Distinct())
            {
                var kind = (CardKind)value;
                if (kind == CardKind.None || !battle.CanDraw(actor, kind))
                    continue;
                var definition = battle.CardDefOf(cards.Deck, kind);
                if (definition != null)
                    offers.Add(new CardOffer { Actor = actor, Kind = kind, Rule = definition, Copies = source.Count(v => v == value), Refill = pile != null });
            }
            return offers;
        }

        internal static List<CardOffer> NextOffers(Battle battle)
        {
            return NextPools(battle, false);
        }

        internal static List<CardOffer> NextPools(Battle battle, bool ledger)
        {
            var choices = new List<CardOffer>();
            foreach (var actor in battle.Units)
            {
                if (ledger ? !LedgerSelection.Eligible(battle, actor, 1) : !CanOffer(actor, 1)) continue;
                var pool = Available(battle, actor);
                if (pool.Count == 0 && !actor.Cards.Pile.Any(v => battle.CanDraw(actor, (CardKind)v)))
                    pool = Available(battle, actor, battle.DeckList(actor).Select(k => (int)k).ToList());
                if (pool.Count > 1) choices.AddRange(pool);
            }
            return choices;
        }

        internal static bool TryDraw(Battle battle, Unit unit, CardState state, CardKind choice)
        {
            if (unit.Down || unit.IsAlly || !unit.Pest || unit.StunTurns > 0 ||
                !ReferenceEquals(unit.Cards, state) || choice == CardKind.None)
                return false;
            return Consume(battle, unit, state, choice);
        }

        internal static bool Consume(Battle battle, Unit unit, CardState state, CardKind choice)
        {
            int index = state.Pile.IndexOf((int)choice);
            if (index < 0 || battle.CardDefOf(state.Deck, choice) == null || !battle.CanDraw(unit, choice))
                return false;
            state.Pile.RemoveAt(index);
            return true;
        }
    }

    internal sealed class ModelCardOrders
    {
        internal string Intent, Goal, Plan, Review, Adjustment;
        internal WhaleLine Line;
        internal readonly Dictionary<int, LedgerActionOrder> Actions = new Dictionary<int, LedgerActionOrder>();
        internal readonly Dictionary<int, CardKind> Cards = new Dictionary<int, CardKind>();
        internal readonly Dictionary<int, CardKind> BackupCards = new Dictionary<int, CardKind>();
        internal readonly Dictionary<CardOffer, Pos> Landings = new Dictionary<CardOffer, Pos>();
        internal readonly Dictionary<CardOffer, Pos[]> Backups = new Dictionary<CardOffer, Pos[]>();
        internal readonly Dictionary<int, Candidate> Devours = new Dictionary<int, Candidate>();
    }

    internal enum LedgerOrigin { None, Fixture, Run, Playback }

    internal sealed class CardSchedule
    {
        internal Battle Battle;
        internal int Round;
        internal Pos PlayerAt;
        internal IReadOnlyDictionary<int, CardKind> Picks;
        internal IReadOnlyDictionary<int, CardKind> BackupCards;
        internal readonly Dictionary<int, string> Rejections = new Dictionary<int, string>();
        internal readonly Dictionary<int, CardKind> Applied = new Dictionary<int, CardKind>();
        internal readonly Dictionary<int, MoveOrder> Moves = new Dictionary<int, MoveOrder>();
        internal readonly Dictionary<int, DevourOrder> Devours = new Dictionary<int, DevourOrder>();
        internal HashSet<int> Claims;
        internal bool IsFixture;
        internal LedgerOrigin Origin;
        internal bool IsLedger => Origin != LedgerOrigin.None && IsFixture == (Origin == LedgerOrigin.Fixture);
        internal IReadOnlyDictionary<int, LedgerActionOrder> Current;

    }

    [HarmonyPatch(typeof(Battle), "DrawFrom")]
    internal static class DrawFromPatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [ThreadStatic] internal static CardSchedule Schedule;

        internal static bool Prefix(Battle __instance, Unit u, CardState s, ref CardKind __result)
        {
            if (LedgerPreview.Observe(__instance, u, s)) return true;
            var order = Schedule;
            if (order == null || !ReferenceEquals(order.Battle, __instance) || order.Round != __instance.Round ||
                __instance.Player.Pos != order.PlayerAt || order.Applied.ContainsKey(u.Id) ||
                order.Picks == null || !order.Picks.TryGetValue(u.Id, out var wanted) ||
                (!order.IsFixture && !__instance.Boss && !HiveSite.Is(__instance)))
                return true;
            if (order.IsLedger != __instance.LedgerRoom) return true;
            if(HiveSite.Is(__instance))
            {
                if(!HiveOrders.Eligible(__instance,u,0) || !ReferenceEquals(u.Cards,s) ||
                    wanted==CardKind.None || !CardSelection.Consume(__instance,u,s,wanted)) return true;
            }
            else if (order.IsLedger)
            {
                if (!LedgerSelection.Eligible(__instance, u, 0) ||
                    !ReferenceEquals(u.Cards, s) || wanted == CardKind.None) return true;
                if (!CardSelection.Consume(__instance, u, s, wanted))
                {
                    order.Rejections[u.Id] = !s.Pile.Contains((int)wanted) ? "实际牌堆无此牌" :
                        wanted == CardKind.CartelBinge ? "集体服药不可用或已有蓄力" : "抽牌时条件不满足";
                    if (order.BackupCards == null || !order.BackupCards.TryGetValue(u.Id, out var backup) ||
                        backup == CardKind.None || !CardSelection.Consume(__instance, u, s, backup)) return true;
                    wanted = backup;
                }
                else order.Rejections.Remove(u.Id);
            }
            else if (!CardSelection.TryDraw(__instance, u, s, wanted))
                return true;
            order.Applied.Add(u.Id, wanted);
            __result = wanted;
            return false;
        }
    }
}
