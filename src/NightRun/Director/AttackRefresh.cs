using System;
using System.Collections;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRunRatDirector
{
    // The same battle and queue objects are reused across actions. Never carry
    // a painted cursor from one playback into the next, even on a fast skip.
    internal static class AttackPlayback
    {
        internal static void Before(Battle battle) => AttackRefresh.Begin(battle);
    }

    internal static class AttackRefresh
    {
        delegate ICollection Marks(Unit unit, out bool frozen);
        static Marks HeadMarks;
        internal static bool Supported => HeadMarks != null;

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

        internal static void Before(Battle sourceBattle, bool playing, GameObject holder, bool lightOk,
            ref bool rebuildDue, List<BattleEvent> queue, int queueAt,
            float cell, float ox, float oy, HashSet<int> visStanding,
            Dictionary<int, HeadRow.Stack> headStack, out Frame state)
        {
            state = default;
            if (!playing || !rebuildDue || !Current.TryGetTarget(out var battle) ||
                !ReferenceEquals(battle, sourceBattle) || holder == null) return;
            state = new Frame { Cursor = queueAt, Standing = visStanding.Count,
                Units = battle.Units.Count, Cell = cell, X = ox, Y = oy };
            try
            {
                // Only omit the object pass. FlushRebuild still processes
                // _statusDue, and Refresh(true) at playback end is untouched.
                if (lightOk && Reusable(battle, queue, state, headStack))
                {
                    rebuildDue = false;
                }
            }
            catch (Exception)
            {
                // An incompatible status provider must not block playback.
                Failed.SetTarget(battle);
                Current.SetTarget(null);
                state = default;
            }
        }

        internal static void After(Frame state)
        {
            if (state.Cursor > 0) painted = state;
        }
    }
}
