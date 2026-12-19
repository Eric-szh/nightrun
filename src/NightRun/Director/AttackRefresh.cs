using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRunRatDirector
{
    // The same battle and queue objects are reused across actions. Never carry
    // a painted cursor from one playback into the next, even on a fast skip.
    [HarmonyPatch("NightRun.BattleView", "StartPlayback", MethodType.Normal)]
    internal static class AttackPlayback
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (AttackRefresh.CanPatch());
        static void Prefix(Battle ____b) => AttackRefresh.Begin(____b);
    }

    [HarmonyPatch("NightRun.BattleView", "FlushRebuild", MethodType.Normal)]
    internal static class AttackRefresh
    {
        delegate ICollection Marks(Unit unit, out bool frozen);
        static Marks HeadMarks;
        internal static bool Supported => HeadMarks != null;

        // PatchAll runs before ModLoader registers this assembly. At this point
        // check only the signatures used by Harmony. Never bind a delegate here.
        internal static bool CanPatch()
        {
            var view = typeof(Battle).Assembly.GetType(Practice.View);
            return view != null && AccessTools.Method(view, "StartPlayback", Type.EmptyTypes) != null &&
                AccessTools.Method(view, "FlushRebuild", Type.EmptyTypes) != null &&
                AccessTools.Method(view, "MeBarSet", new[] { typeof(Unit) }) != null &&
                AccessTools.Field(view, "_playing") != null && AccessTools.Field(view, "_b") != null &&
                AccessTools.Field(view, "_holder") != null && AccessTools.Field(view, "_rebuildDue") != null &&
                AccessTools.Field(view, "_queue") != null && AccessTools.Field(view, "_queueAt") != null &&
                AccessTools.Field(view, "_cell") != null && AccessTools.Field(view, "_ox") != null &&
                AccessTools.Field(view, "_oy") != null && AccessTools.Field(view, "_lightOk") != null &&
                AccessTools.Field(view, "_visStanding") != null && AccessTools.Field(view, "_headStack") != null;
        }

        static bool Prepare() => !DirectorHost.UseLegacy && (CanPatch());

        static readonly WeakReference<Battle> Current = new WeakReference<Battle>(null);
        static readonly WeakReference<Battle> Failed = new WeakReference<Battle>(null);
        
        internal static void PrepareMarks()=>HeadMarks??=
            ModReflect.StaticMethod<Marks>(typeof(Battle).Assembly.GetType(Practice.View),"HeadMarks");
        static bool BindView(Battle b)
        {
            if (Failed.TryGetTarget(out var previous) && ReferenceEquals(previous, b)) return false;
            if (Supported) return true;
            try
            {
                PrepareMarks();
                if (Supported) return true;
            }
            catch (Exception) { /* Retry on the next battle, not on every beat. */ }
            Failed.SetTarget(b);
            return false;
        }
        static Frame painted;
        internal struct Frame
        {
            internal int Cursor, Standing, Units;
            internal float Cell, X, Y;
        }

        internal static void Begin(Battle b)
        {
            painted = default;
            bool supported = Director.HiveAvailable && b != null &&
                (HiveCommand.InDistrict(b) || b.Boss && (b.LedgerRoom ||
                    b.Units.Exists(u => u.Def == EnemyDefs.MeatRat)));
            bool active = supported && BindView(b);
            Current.SetTarget(active ? b : null);
        }

        // DrawSide already calls MeBarSet with the staged HP and armour. BeatAnims
        // moves the existing transforms. HeadMarks can unfreeze as the queue
        // advances, changing the height of the stack, even for a missed shot.
        static bool SameRow(Battle b, Dictionary<int, HeadRow.Stack> rows, int id)
        {
            if (!rows.TryGetValue(id, out var row)) return false;
            var unit = b.Find(id);
            return unit != null && (row.Status.H > 0) == (HeadMarks(unit, out _).Count != 0);
        }

        static bool Reusable(Battle b, List<BattleEvent> queue, Frame next,
                             Dictionary<int, HeadRow.Stack> rows)
        {
            if (painted.Cursor <= 0 || next.Cursor <= painted.Cursor || next.Cursor > queue.Count ||
                next.Cell != painted.Cell || next.X != painted.X || next.Y != painted.Y ||
                next.Standing != painted.Standing || next.Units != painted.Units ||
                b.Player == null || b.Player.Down) return false;

            // Multiple events may be drained by Step in one frame. Accept only
            // an entirely safe interval. TempSoak changes HP pip spacing, and
            // damage to another unit requires its own native gauge update.
            int player = b.Player.Id;
            for (int i = painted.Cursor; i < next.Cursor; i++)
            {
                var e = queue[i];
                switch (e.Type)
                {
                    case EventType.EnemyHit:
                    case EventType.EnemyMiss:
                    case EventType.EnemyShotHit:
                    case EventType.EnemyShotMiss:
                        if (e.TargetId != player || !SameRow(b, rows, e.UnitId)) return false;
                        break;
                    case EventType.ArmorHit:
                    case EventType.LinerSoak:
                    case EventType.Damaged:
                        if (e.UnitId != player) return false;
                        // TargetId here is a number, but StatusPending checks it
                        // as an id too. Keep the native layout if a row changes.
                        if (e.TargetId != player && rows.ContainsKey(e.TargetId) &&
                            !SameRow(b, rows, e.TargetId)) return false;
                        break;
                    default: return false;
                }
            }
            return SameRow(b, rows, player);
        }

        static void Prefix(Battle ____b, bool ____playing, GameObject ____holder, bool ____lightOk,
            ref bool ____rebuildDue, List<BattleEvent> ____queue, int ____queueAt,
            float ____cell, float ____ox, float ____oy, HashSet<int> ____visStanding,
            Dictionary<int, HeadRow.Stack> ____headStack, out Frame __state)
        {
            __state = default;
            if (!____playing || !____rebuildDue || !Current.TryGetTarget(out var battle) ||
                !ReferenceEquals(battle, ____b) || ____holder == null) return;
            __state = new Frame { Cursor = ____queueAt, Standing = ____visStanding.Count,
                Units = battle.Units.Count, Cell = ____cell, X = ____ox, Y = ____oy };
            try
            {
                // Only omit the object pass. FlushRebuild still processes
                // _statusDue, and Refresh(true) at playback end is untouched.
                if (____lightOk && Reusable(battle, ____queue, __state, ____headStack))
                {
                    ____rebuildDue = false;
                }
            }
            catch (Exception)
            {
                // An incompatible status provider must not block playback.
                Failed.SetTarget(battle);
                Current.SetTarget(null);
                __state = default;
            }
        }

        static void Postfix(Frame __state)
        {
            if (__state.Cursor > 0) painted = __state;
        }
    }
}
