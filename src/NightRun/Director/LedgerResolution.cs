using System;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Only bind choices while the native brain is actually acting. Planning,
    // UI previews, card eligibility checks and subsequent rounds cannot consume them.
    [HarmonyPatch(typeof(Battle), "ActCard")]
    internal sealed class LedgerResolution
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [ThreadStatic] private static LedgerResolution active;
        private Battle battle, original;
        private Unit actor;
        private TacticalBoard preview;
        private LedgerActionOrder order;
        // HardCardFx moved from 159 to 161 in NightRun 0.3.4.
        private static readonly EventType SupportEvent = (EventType)Enum.Parse(typeof(EventType), "HardCardFx");
        private int eventStart;
        private bool checkedSpot;

        private static LedgerResolution Open(Battle b, Unit u)
        {
            if (!b.LedgerRoom || !b.Boss || b.IsOver || !LedgerActions.Eligible(u)) return null;
            var preview = LedgerPreview.BoardFor(b, out var original);
            LedgerActionOrder order = null;
            if (preview == null)
            {
                var schedule = DrawFromPatch.Schedule;
                if (schedule == null || !schedule.IsLedger ||
                    !ReferenceEquals(schedule.Battle, b) || schedule.Round != b.Round + 1 ||
                    schedule.PlayerAt != b.Player.Pos || schedule.Current == null ||
                    !schedule.Current.TryGetValue(u.Id, out order) || order.Actual.HasValue) return null;
                var s = order.Set;
                if (!ReferenceEquals(s.Owner, b) || s.Round != b.Round || s.Player != b.Player.Pos ||
                    u.Id != s.Actor || u.Pos != s.From || s.Announced.Card != u.Intent.Card ||
                    s.Announced.Kind != u.Intent.Kind || s.Announced.TargetId != u.Intent.TargetId ||
                    s.Announced.Dest != u.Intent.Dest || s.Announced.PlanAt != u.Intent.PlanAt ||
                    s.Announced.HasPlanAt != u.Intent.HasPlanAt || s.Announced.From != u.Intent.From ||
                    s.Announced.MinHit != u.Intent.MinHit)
                {
                    order.Reason = "局面或预告已变化，沿用原版";
                    return null;
                }
            }
            return new LedgerResolution { battle = b, actor = u, preview = preview,
                original = original, order = order, eventStart = b.Events?.Count ?? 0 };
        }

        private static void Prefix(Battle __instance, Unit __0, out LedgerResolution __state)
        {
            __state = active;
            active = Open(__instance, __0);
        }

        private static void Finalizer(LedgerResolution __state) => active = __state;

        private static void Postfix(Battle __instance, Unit __0)
        {
            if (active != null && active.battle == __instance && active.actor == __0)
                active.Finish();
        }

        private void Finish()
        {
            if (order == null) return;
            order.Actual = actor.Pos;
            if (order.Used == null) return;
            bool arrived = actor.Pos == order.Used.At;
            bool supported = !order.Used.Target.HasValue || battle.Events != null && battle.Events.Skip(eventStart).Any(e =>
                e.Type == SupportEvent && e.UnitId == actor.Id &&
                e.TargetId == order.Used.Target.Value && e.Amount == (int)CardKind.CartelInject);
            order.Success = arrived && supported;
            order.Reason = !arrived ? "途中受阻或中断" : !supported ? "已到位，未触发注射" :
                order.Used.Target.HasValue ? "注射已生效" : "到达";
        }

        private LedgerOption Choose(Pos native, bool contact, Unit target)
        {
            if (checkedSpot) return null;
            checkedSpot = true;
            // The original result remains untouched until all live conditions pass.
            try
            {
                var legal = LedgerActions.Options(battle, actor, native, contact, target);
                if (preview != null)
                {
                    LedgerActions.Record(preview, original, actor, legal);
                    return null;
                }
                if (legal.Any(o => order.First.Matches(o))) order.Used = order.First;
                else if (order.Backup != null && legal.Any(o => order.Backup.Matches(o))) order.Used = order.Backup;
                else
                {
                    var choice = order.First;
                    var ally = choice.Target.HasValue ? battle.Find(choice.Target.Value) : null;
                    string cause = choice.Target.HasValue && (ally == null || ally.Down || battle.IsNumb(ally)) ? "注射目标失效" :
                        choice.At != actor.Pos && battle.IsOccupied(choice.At) ? "落点已占用" : "路径、范围或配合条件变化";
                    order.Reason = cause + (order.Backup == null ? "" : "，备选也已失效") + "，沿用原版";
                }
                return order.Used;
            }
            catch (Exception error)
            {
                if (preview != null) preview.PreviewErrors++;
                if (order != null) order.Reason = "复核失败，沿用原版（" + error.GetType().Name + "）";
                return null;
            }
        }

        internal static void PickPosition(Battle b, Unit u, Pos player, bool contact, bool gun, ref Pos at)
        {
            var a = active;
            if (a == null || a.battle != b || a.actor != u || b.Player.Pos != player ||
                (gun ? u.Intent.Kind != IntentKind.Reposition :
                    u.Intent.Kind != IntentKind.Pursue && u.Intent.Kind != IntentKind.LockOn)) return;
            var pick = a.Choose(at, contact, null);
            if (pick != null) at = pick.At;
        }

        internal static void PickSupport(Battle b, Unit u, ref Pos spot, ref Unit target)
        {
            var a = active;
            if (a == null || a.battle != b || a.actor != u || u.Intent.Card != CardKind.CartelInject ||
                u.Intent.Kind != IntentKind.Shutter || target == null) return;
            var pick = a.Choose(spot, true, target);
            if (pick?.Target == null) return;
            target = b.Find(pick.Target.Value);
            spot = pick.At;
        }

        internal static LedgerResolution Bare(Battle b, Unit u, ref Pos goal, int steps)
        {
            if (active != null || !b.LedgerRoom || u.Intent.Card != CardKind.None ||
                (u.Intent.Kind != IntentKind.Pursue && u.Intent.Kind != IntentKind.Reposition) ||
                u.Intent.Dest != goal || steps != b.MoveOf(u)) return null;
            var a = Open(b,u);
            if (a == null) return null;
            bool gun = u.Intent.Kind == IntentKind.Reposition;
            Pos native = gun ? b.RepositionPreview(u) : b.PursuePreview(u, out _);
            bool contact = gun ? b.CanShoot(u, native, b.Player.Pos, null) : b.Grid.Adjacent(native, b.Player.Pos);
            var pick = a.Choose(native, contact, null);
            if (pick != null) goal = pick.At;
            return a;
        }

        internal static void FinishBare(LedgerResolution state) => state?.Finish();
    }

    [HarmonyPatch(typeof(Battle), "CardLanding")]
    internal static class LedgerPursuePatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Postfix(Battle __instance, Unit __0, Pos __1, bool __2, ref Pos __result)
            => LedgerResolution.PickPosition(__instance, __0, __1, __2, false, ref __result);
    }

    [HarmonyPatch(typeof(Battle), "SeekStand")]
    internal static class LedgerStandPatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Postfix(Battle __instance, Unit __0, Pos __1, bool __2, ref Pos __result)
            => LedgerResolution.PickPosition(__instance, __0, __1, __2, true, ref __result);
    }

    [HarmonyPatch(typeof(Battle), "InjectSpot")]
    internal static class LedgerSupportPatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Postfix(Battle __instance, Unit __0, ref Pos __1, ref Unit __2, bool __result)
        {
            if (__result) LedgerResolution.PickSupport(__instance, __0, ref __1, ref __2);
        }
    }

    [HarmonyPatch(typeof(Battle), "EnemyMoveToward")]
    internal static class LedgerBareMovePatch
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Prefix(Battle __instance, Unit __0, ref Pos __1, int __2, out LedgerResolution __state)
            => __state = LedgerResolution.Bare(__instance, __0, ref __1, __2);
        internal static void Postfix(LedgerResolution __state) => LedgerResolution.FinishBare(__state);
    }
}
