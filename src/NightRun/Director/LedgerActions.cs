using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed class LedgerOption
    {
        internal string Id;
        internal Pos At;
        internal int Steps;
        internal int? Target, Partner;
        internal bool Native, Cover, Contact;
        internal int? Score, NextDistance, LaterDistance;
        internal bool? NextContact, LaterContact;
        internal bool Matches(LedgerOption other) => other != null && At == other.At &&
            Target == other.Target && Contact == other.Contact && (!Partner.HasValue || Partner == other.Partner);
        internal string Label => $"({At.X},{At.Y})" + (Target.HasValue ? $" → 队友{Target}" : "");
    }

    internal sealed class LedgerActionSet
    {
        internal Battle Owner;
        internal int Round, Actor;
        internal Pos From, Player;
        internal Intent Announced;
        internal List<LedgerOption> Options;
        internal string Name => Announced.Card == CardKind.CartelInject ? "注射" :
            Announced.Kind == IntentKind.Reposition ? "换位" : "追击";

        internal object Describe() => new
        {
            unit_id = Actor, from = new[] { From.X, From.Y }, card = Announced.Card.ToString(),
            action = Name, options = Options.Select(o => new
            {
                action_id = o.Id, at = new[] { o.At.X, o.At.Y }, steps = o.Steps,
                support_target = o.Target, cross_partner = o.Partner,
                cover = o.Cover, action_in_range = o.Contact, native = o.Native,
                pressure_score = o.Score, next_path = o.NextDistance, later_path = o.LaterDistance,
                contact_in_one = o.NextContact, contact_in_two = o.LaterContact
            }).ToArray()
        };
    }

    internal sealed class LedgerActionOrder
    {
        internal LedgerActionSet Set;
        internal LedgerOption First, Backup, Used;
        internal Pos? Actual;
        internal bool Success;
        internal string Reason = "未触发原动作";
    }

    internal static class LedgerActions
    {
        internal static bool Eligible(Unit u) => u != null && !u.IsAlly && !u.Down && !u.Escaped &&
            !u.Surrendered && u.StunTurns <= 0 && u.Mood == Mood.Hostile && Battle.IsCartel(u.Kind);

        // The same routine runs at the unit's exact turn on the preview copy and again
        // on the real board. The native attack flag and announced action are never changed.
        internal static List<LedgerOption> Options(Battle b, Unit actor, Pos native, bool contact, Unit support)
        {
            var result = new List<LedgerOption>();
            var it = actor.Intent;
            bool inject = it.Card == CardKind.CartelInject;
            bool reposition = it.Kind == IntentKind.Reposition;
            bool bare = it.Card == CardKind.None;
            if (!Eligible(actor) || (!inject && !reposition && it.Kind != IntentKind.Pursue && it.Kind != IntentKind.LockOn))
                return result;
            if (inject && support == null) return result;
            if (!inject && b.TargetFor(actor) != b.Player) return result;
            var g = b.Grid;
            var player = b.Player.Pos;
            int budget = bare ? b.MoveOf(actor) : b.CardMove(actor);
            if (budget < 0 || (!inject && budget == 0)) return result;
            var paths = g.Flood(actor.Pos, p => p != actor.Pos && b.IsOccupied(p), budget, null);
            var reach = inject || bare ? null : new HashSet<Pos>(b.CardReach(actor));
            var recipients = inject ? b.Units.Where(t => t != actor && !t.IsAlly && !t.Down &&
                !t.Escaped && !t.Surrendered && t.Mood == Mood.Hostile && Battle.IsCartel(t.Kind) && !b.IsNumb(t)).ToArray() : null;
            bool cross = it.Card == CardKind.GunCross && contact;
            bool needPartner = cross && b.CrossPartner(actor, native, player) != null;
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i] < 0 || paths[i] > budget) continue;
                var at = g.At(i);
                if (at != actor.Pos && b.IsOccupied(at) || reach != null && !reach.Contains(at)) continue;
                if (!inject && at == actor.Pos && !contact && native != at) continue;
                if (inject)
                {
                    foreach (var ally in recipients)
                        if (g.Adjacent(at, ally.Pos))
                            result.Add(new LedgerOption { At = at, Steps = paths[i], Target = ally.Id, Contact = true,
                                Cover = b.CoverAgainst(player, at), Native = native == at && ally == support });
                    continue;
                }
                int? partner = null;
                if (reposition)
                {
                    if (actor.Gun?.Weapon == null || actor.Gun.Weapon.Grenade) continue;
                    if (!bare && !Battle.InCone(it.From, it.HasPlanAt ? it.PlanAt : player, at, b.Cfg.CardConeGun)) continue;
                    bool can = b.CanShoot(actor, at, player, null) && (!it.MinHit ||
                        b.EnemyShotChance(actor, at, player, 0) >= b.Cfg.EnemyLowHitPct);
                    if (contact != can) continue;
                    if (cross) partner = b.CrossPartner(actor, at, player)?.Id;
                    if (needPartner && !partner.HasValue) continue;
                }
                else if (contact != g.Adjacent(at, player)) continue;
                result.Add(new LedgerOption { At = at, Steps = paths[i], Contact = contact, Partner = partner,
                    Native = at == native, Cover = b.CoverAgainst(player, at) });
            }
            return result;
        }

        internal static void Record(TacticalBoard board, Battle original, Unit u, List<LedgerOption> options)
        {
            if (options.Count < 2 || board.Actions.Any(a => a.Actor == u.Id)) return;
            var live = original.Find(u.Id);
            if (live == null || live.Intent.Card != u.Intent.Card || live.Intent.Kind != u.Intent.Kind) return;
            // Keep the native choice and at least one option per reachable support target.
            var ranked = options.OrderByDescending(o => o.Native).ThenByDescending(o => o.Partner.HasValue)
                .ThenByDescending(o => o.Cover).ThenBy(o => o.Steps).ToArray();
            var selected = ranked.GroupBy(o => o.Target).Select(g => g.First()).Union(ranked).Take(12).ToList();
            for (int i = 0; i < selected.Count; i++) selected[i].Id = $"r{original.Round}u{u.Id}a{i}";
            board.Actions.Add(new LedgerActionSet { Owner = original, Actor = u.Id, From = u.Pos,
                Round = original.Round, Player = original.Player.Pos, Announced = live.Intent, Options = selected });
        }

        internal static int Read(JObject reply, TacticalBoard snapshot, ModelCardOrders orders)
        {
            int bad = 0;
            var byId = snapshot.Actions.SelectMany(s => s.Options.Select(o => (Set:s, Option:o)))
                .ToDictionary(x => x.Option.Id);
            var repeated = new HashSet<int>();
            if (reply["action_ids"] is JArray ids)
                foreach (var token in ids)
                {
                    if (!((token as JValue)?.Value is string id) || !byId.TryGetValue(id, out var x))
                    { bad++; continue; }
                    if (orders.Actions.ContainsKey(x.Set.Actor)) { repeated.Add(x.Set.Actor); continue; }
                    orders.Actions.Add(x.Set.Actor, new LedgerActionOrder { Set = x.Set, First = x.Option });
                }
            foreach (int actor in repeated) orders.Actions.Remove(actor);
            bad += repeated.Count;
            repeated.Clear();
            if (reply["backup_action_ids"] is JArray backups)
                foreach (var token in backups)
                {
                    if (!((token as JValue)?.Value is string id) || !byId.TryGetValue(id, out var x) ||
                        !orders.Actions.TryGetValue(x.Set.Actor, out var order) || x.Option == order.First)
                    { bad++; continue; }
                    if (order.Backup != null) repeated.Add(x.Set.Actor);
                    else order.Backup = x.Option;
                }
            foreach (int actor in repeated) orders.Actions[actor].Backup = null;
            return bad + repeated.Count;
        }

        internal static string Report(IReadOnlyDictionary<int, LedgerActionOrder> orders)
        {
            return string.Join("\n", orders.Values.Select(o =>
            {
                string requested = $"单位{o.Set.Actor} {o.Set.Name} ({o.Set.From.X},{o.Set.From.Y}) → {o.First.Label}";
                string used = o.Used == o.Backup && o.Used != null ? $" · 备选 {o.Used.Label}" : "";
                string at = o.Actual.HasValue ? $" · 实际 ({o.Actual.Value.X},{o.Actual.Value.Y})" : "";
                return requested + used + at + " · " + o.Reason;
            }));
        }
    }
}
