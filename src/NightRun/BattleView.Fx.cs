using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{





    internal static partial class BattleView
    {
        internal struct FxPoint
        {
            public Vector2 Board;
            public float Row;
            public bool OnFloor;
            public float Col { get { return Spot.X; } }

            public float High { get { return OnFloor ? 0f : Spot.High; } }

            public ShotSpot Spot { get { return FlatPen.Spot(Board, Row, _ox, _oy, _cell); } }
            public static implicit operator Vector2(FxPoint p) { return p.Board; }
        }


        private static FxPoint FxBody(Pos c) { return new FxPoint { Board = Chest(c), Row = c.Y }; }

        private static FxPoint FxBody(float x, float y) { return new FxPoint { Board = ChestAt(x, y), Row = y }; }

        private static FxPoint FxLevel(Vector2 board) { return new FxPoint { Board = board, Row = (board.y - _oy) / _cell - ShotSpot.ChestLine }; }

        private static FxPoint FxAt(ShotSpot s) { return new FxPoint { Board = FlatPen.Put(s, _ox, _oy, _cell), Row = s.Y }; }

        private static FxPoint FxOver(Vector2 board, float row) { return new FxPoint { Board = board, Row = row }; }


        private static float FxBullet(FxPoint from, FxPoint to, bool pellet = false) { return FxBullet(new ShotPath(from.Spot, to.Spot, pellet)); }

        private static float FxBullet(ShotPath p, BattleEvent? shot = null)
        {
            if (_strike != null) { _strike.Shoot(p, shot); return p.Fly; }
            if (p.Nothing) return p.Fly;
#if !NR_RELEASE
            DevPath = p;
            Vector2 d = FxEnd(p).Board - FxAt(p.From).Board;
            DevAngles.Add(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (DevAngles.Count > 500) DevAngles.RemoveAt(0);
#endif
            ShotFx.Spawn(_fxLayer, "nightrun_bullet", _ox, _oy, _cell, (pen, t) => ShotArt.Bullet(pen, p, t));
            return p.Fly;
        }


        private static float Fly(FxPoint a, FxPoint b, bool pellet = false) { return new ShotPath(a.Spot, b.Spot, pellet).Fly; }

#if !NR_RELEASE

        internal static readonly List<float> DevAngles = new List<float>();

        internal static ShotPath DevPath;

        internal static int DevSparks;
#endif


        private static void FxFlash(int who, FxPoint from, FxPoint to, float big, bool atMuzzle)
        {
            if (_strike != null) { if (who == _strike.Me) _strike.Flash(big); return; }
            ShotSpot a = from.Spot, b = to.Spot;
            ShotFx.Spawn(_fxLayer, MuzzleName, _ox, _oy, _cell, (pen, t) => ShotArt.Flash(pen, a, b, big, atMuzzle, t));
        }
        private const string MuzzleName = "nightrun_muzzle";


        private static FxPoint FxEnd(ShotPath p) { return FxAt(p.To.OnChest); }


        private static void FxSparks(FxPoint at, FxPoint from)
        {
            if (_strike != null) return;
#if !NR_RELEASE
            DevSparks++;
#endif
            ShotSpot a = at.Spot, b = from.Spot;
            ShotFx.Spawn(_fxLayer, "nightrun_sparks", _ox, _oy, _cell, (pen, t) => ShotArt.Splash(pen, ShotArt.Fire, a, b, t));
        }


        private static Floater FxText(Pos tile, FxPoint at, string text, Color color, bool pinned = false, float big = 1f, List<Floater.Spot> spots = null)
        {
            if (_strike != null) { _strike.Say(tile, text, color, big, null, () => FxText(tile, at, text, color, pinned, big, spots)); return null; }
            return Floater.Spawn(_fxLayer, tile, at, text, color, _cell, pinned, big, spots);
        }


        private static void FxSay(Pos c, string text, Color color, float lift = 0f)
        {
            FxText(c, FxOver(Chest(c) - new Vector2(0f, _cell * lift), c.Y), text, color);
        }


        private static void FxSay(HitWord w) { FxSay(PosOf(w.Who), w.Text, w.Tint, w.Lift); }


        private static void FxSayFloor(Pos c, string text, Color color)
        {
            FxText(c, new FxPoint { Board = Center(c), Row = c.Y, OnFloor = true }, text, color);
        }

        private static void FxSayFloor(Pos c, HitWord w) { FxSayFloor(c, w.Text, w.Tint); }


        private static void FxDodge(int unitId, FxPoint from) { if (_strike == null) DodgeGhost(unitId, from); }



        private static void Shake(float amp = 0.05f, float dur = 0.15f)
        {
            if (!FeelOn || _pan == null || !ModSettings.ScreenShake) return;
            if (_strike != null) { _strike.Shake(amp); return; }
            ShakeFx s = _pan.GetComponent<ShakeFx>();
            if (s == null)
            {
                DevPanBeforeShake = _pan.anchoredPosition - _shakeOff;
                s = _pan.gameObject.AddComponent<ShakeFx>();
            }
            s.Begin(amp * OnCell, dur);
            DevShakes++;
        }
    }
}
