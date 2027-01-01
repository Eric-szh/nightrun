using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{

    internal static partial class BattleView
    {

        private static readonly Dictionary<int, KeyValuePair<string, bool>> _fell = new Dictionary<int, KeyValuePair<string, bool>>();

        internal static bool Bloody(Unit u) { return u.Hp * 2 < u.MaxHp; }
        private static bool Cracked(Unit u) { return Battle.ArmorMaxOf(u) > 0 && Battle.ArmorDurOf(u) <= 0; }


        private static Unit NearestThreat(Unit u)
        {
            Unit best = null;
            int far = int.MaxValue;
            foreach (Unit e in _b.Units)
            {
                if (e.IsAlly == u.IsAlly || e.Down || e.Pest || !e.IsAlly && e.Mood != Mood.Hostile) continue;
                int d = Math.Abs(e.Pos.X - u.Pos.X) + Math.Abs(e.Pos.Y - u.Pos.Y);
                if (d < far) { far = d; best = e; }
            }
            return best;
        }


        private static float CrouchKeeps(Unit u) { BodySize s = _b.SizeOf(u); return (float)(s.Crouch / s.Stand); }





        private static FigurePosture PostureOf(Unit u)
        {
            var p = new FigurePosture { Hurt = Bloody(u), Keep = CrouchKeeps(u) };
            Unit threat = u.IsAlly || u.Mood == Mood.Hostile && !u.Def.Carrier && !u.Panicked ? NearestThreat(u) : null;
            if (threat == null || p.Keep >= 1f) return p;
            int dx = Math.Sign(threat.Pos.X - u.Pos.X), dy = Math.Sign(threat.Pos.Y - u.Pos.Y);
            bool across = Math.Abs(threat.Pos.X - u.Pos.X) >= Math.Abs(threat.Pos.Y - u.Pos.Y);
            var sides = new[] { new Pos(dx, 0), new Pos(0, dy) };
            if (!across) Array.Reverse(sides);
            foreach (Terrain want in new[] { Terrain.HalfCover, Terrain.FullCover })
                foreach (Pos s in sides)
                {
                    Pos at = u.Pos + s;
                    if (s == new Pos(0, 0) || !_b.Grid.InBounds(at) || _b.Grid.Get(at) != want) continue;
                    p.Crouch = want == Terrain.HalfCover; p.Lean = !p.Crouch;
                    p.Dx = s.X; p.Dy = s.Y;
                    return p;
                }
            return p;
        }


        private static Vector2? AimedAt(Unit u)
        {
            Vector2? strike = StrikeFaces(u.Id);
            if (strike != null) return strike;
            if (_hoverX < 0 || !HoldsGun(u)) return null;
            var at = new Pos(_hoverX, _hoverY);
            foreach (Unit t in _b.Units)
                if (t.Pos == at && !t.IsAlly && !t.Down) return Chest(at) - Chest(PosOf(u.Id));
            return null;
        }

        private static bool HoldsGun(Unit u)
        {
            foreach (HeldItem h in u.Hands) if (h != null && h.Weapon != null && h.Weapon.IsGun) return true;
            return false;
        }


        private static void HeroPoints()
        {
            Vector2? way = AimedAt(_b.Find(Battle.HeroId));
            FigureActor a = ActorOf(Battle.HeroId);
            if (a != null) a.Point(Angle(way));
            else GunKick.Aim(way);
        }

        private static double? Angle(Vector2? way)
        {
            return way != null ? FigureView.Of(way.Value) : (double?)null;
        }


        private static string DeathOf(int id, int index, out bool left)
        {
            left = ShownFacing(_b.Find(id)) == Dir.Left;
            return FigureActs.Death(_queue, index, id, PosOf(id), ref left, _b.Find, PosOf, (by, hand) => by.IsAlly ? StrikerClass(by.Id, hand) : by.AttackClass,
                behind => _b.Grid.InBounds(behind) && _b.Grid.Walkable(behind) && StandingAt(behind).Count == 0);
        }
    }
}
