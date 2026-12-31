using System;
using System.Collections.Generic;
using NightRun.Rules;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{

    internal enum FigureAct { None, Strike, StrikeMiss, Reload, Throw, Hit, Walk, Named }




    internal static class FigureActs
    {

        internal static WeaponClass MeleeClass(Func<int, WeaponSpec> inHand, int count, int hand, params int[] order)
        {
            foreach (int h in hand >= 0 ? new[] { hand } : order)
            {
                WeaponSpec w = h < count ? inHand(h) : null;
                if (w != null && w.IsMelee) return w.Class;
            }
            return WeaponClass.Unarmed;
        }

        internal static FigureAct Of(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.MeleeHit: case EventType.EnemyHit: return FigureAct.Strike;
                case EventType.MeleeMiss: case EventType.EnemyMiss: return FigureAct.StrikeMiss;
                case EventType.Reloaded: case EventType.EnemyReloaded: return FigureAct.Reload;
                case EventType.Thrown: case EventType.EnemyThrown: return FigureAct.Throw;
                case EventType.Damaged: return e.Amount > 0 ? FigureAct.Hit : FigureAct.None;
                case EventType.Moved: return FigureAct.Walk;
                case EventType.AllySaid: return e.Note != null && e.Note.Motion != null ? FigureAct.Named : FigureAct.None;
                default: return FigureAct.None;
            }
        }





        internal static string Death(IList<BattleEvent> events, int index, int id, Pos at, ref bool left,
            Func<int, Unit> find, Func<int, Pos> posOf, Func<Unit, int, WeaponClass> cls, Func<Pos, bool> open)
        {
            int shot = -1;
            for (int i = Math.Min(index, events.Count) - 1; i >= 0; i--)
            {
                BattleEvent e = events[i];
                if (e.Type == EventType.RoundStart || e.Type == EventType.DualShot) break;
                if (e.Type == EventType.GrenadeBlast)
                {
                    if (shot >= 0) break;
                    Face(e.To, at, ref left);
                    return MotionSlots.FallFlip;
                }
                if (e.Type == EventType.ShotgunBlast)
                {
                    if (shot < 0) continue;
                    if (shot != e.UnitId) break;
                    Face(e.From, at, ref left);
                    var behind = new Pos(at.X + (left ? 1 : -1), at.Y);
                    return open(behind) ? MotionSlots.FallBlast : MotionSlots.Fall;
                }
                if (e.TargetId != id) continue;
                if (e.Type == EventType.StrayHit) break;
                if (shot < 0 && (e.Type == EventType.ShotHit || e.Type == EventType.EnemyShotHit)) shot = e.UnitId;
                if (e.Type == EventType.MeleeHit || e.Type == EventType.EnemyHit)
                {
                    if (shot >= 0) break;
                    Unit by = find(e.UnitId);
                    if (by == null) break;
                    Face(posOf(e.UnitId), at, ref left);
                    WeaponClass c = cls(by, e.Hand);
                    return c == WeaponClass.Blade || c == WeaponClass.HeavyBlade ? MotionSlots.FallSlash : MotionSlots.Fall;
                }
            }
            return MotionSlots.Fall;
        }

        private static void Face(Pos from, Pos at, ref bool left) { if (from.X != at.X) left = from.X < at.X; }
    }
}
