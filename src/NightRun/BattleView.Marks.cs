using System;
using System.Collections.Generic;
using NightRun.Rules;
using NightRunBuiltIn;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{







    internal static partial class BattleView
    {
        private static RectTransform _markLayer;
        private static int _markSig;

        private static List<SceneMarksState.Mark> _marksNow = new List<SceneMarksState.Mark>();

        private static SceneMarksState _shotMarks = new SceneMarksState();

        private sealed class WallHole { internal int Mark = -1; internal Pos Wall; internal Vector3 At, Out; internal float Low; }
        private const float WallMost = BoardScene.WallHigh - 0.1f;
        private static readonly List<WallHole> _wallHoles = new List<WallHole>();


        private static void ShotSpan(BattleEvent e, out Vector2 from, out Vector2 to)
        {
            from = e.HasStart ? new Vector2(e.StartX, e.StartY) / 1000f : new Vector2(e.From.X, e.From.Y);
            to = new Vector2(e.EndX, e.EndY) / 1000f;
        }


        private static bool BareWall(Pos c) { return !DoorAt(c) && IsWall(c.X, c.Y) && PoolsState.Thing(_b, c) == null; }


        private static Unit StoppedBy(Vector2 to) { return _b.UnitAt(new Pos(Mathf.RoundToInt(to.x), Mathf.RoundToInt(to.y))); }


        private static Pos Beyond(Vector2 to, Vector2 dir) { return new Pos(Mathf.RoundToInt(to.x + dir.x * 0.15f), Mathf.RoundToInt(to.y + dir.y * 0.15f)); }





        private static bool SideHit(Pos wall, ref float dx, float dy)
        {
            if (Mathf.Abs(dx) >= Mathf.Abs(dy))
            {
                Pos next = new Pos(wall.X + (dx < 0f ? -1 : 1), wall.Y);
                if (!(_b.Grid.InBounds(next) ? Solid(next) : BoardScene.OutWall(next.X, next.Y))) return true;
            }
            dx = Mathf.Clamp(dx, -0.4f, 0.4f);
            return false;
        }


        private static WallHole HoleOf(BattleEvent e)
        {
            if (e.Outcome != (int)ShotOutcome.Pass && e.Outcome != (int)ShotOutcome.Dodge) return null;
            Vector2 from, to;
            ShotSpan(e, out from, out to);
            Pos wall = Beyond(to, (to - from).normalized);
            if (_b.Grid.InBounds(wall) ? !DoorAt(wall) && !BareWall(wall) : !BoardScene.OutWall(wall.X, wall.Y)) return null;
            float dx = to.x - wall.X, dy = to.y - wall.Y;
            bool side = SideHit(wall, ref dx, dy);
            Vector3 at = FootAt(wall.X + dx, to.y);
            at.y = Mathf.Min(e.EndHigh / 1000f, WallMost);
            return new WallHole { Wall = wall, At = at, Out = side ? new Vector3(dx < 0f ? -1f : 1f, 0f, 0f) : new Vector3(0f, 0f, dy > 0f ? -1f : 1f) };
        }

        private const int ShotNo = 100000;
        private static readonly System.Random _markDice = new System.Random();


        private static List<SceneMarksState.Mark> RoomMarks()
        {
            List<SceneMarksState.Mark> all = SceneMarksState.All(_b);
            foreach (SceneMarksState.Mark m in _shotMarks.List())
            {
                SceneMarksState.Mark c = m;
                c.No += ShotNo;
                all.Add(c);
            }
            return all;
        }


        private static void LeaveMark(string name, Pos cell, float x, float y, WallHole hole = null)
        {
            if (_b == null || !_b.Grid.InBounds(cell) || _markLayer == null) return;
            MarkKind k = _b.Guns.Mods.MarkOf(GunRegistry.BuiltInSource + ":" + name);
            if (k == null) return;
            Record(_shotMarks, name, cell, x, y);
            List<SceneMarksState.Mark> mine = _shotMarks.List();
            SceneMarksState.Mark m = mine[mine.Count - 1];
            m.No += ShotNo;
            if (hole != null) { hole.Mark = m.No; hole.Low = y < 0f ? -y : 1f - y; }
            _wallHoles.RemoveAll(h => h.Mark >= 0 && !mine.Exists(k2 => k2.No + ShotNo == h.Mark));
            RectTransform layer = k.OnWall ? _objS[cell.Y * _b.Grid.W + cell.X] : _markLayer;
            DrawMark(layer, k, m, _ox + cell.X * _cell, _oy + cell.Y * _cell);
        }

        private static void Record(SceneMarksState to, string name, Pos cell, float x, float y)
        {
            int px = Mathf.RoundToInt(x * 100f), py = Mathf.RoundToInt(y * 100f);
            to.Add(_b.Guns.Mods.MarkOf(GunRegistry.BuiltInSource + ":" + name), cell, px == -1 ? -2 : px, py == -1 ? -2 : py);
        }


        private static void MarkCasing(Pos shooter)
        {
            Vector2 at = CasingAt(_markDice);
            LeaveMark(OwnMarks.Case, shooter, at.x, at.y);
        }


        internal static Vector2 CasingAt(System.Random dice) { return new Vector2(0.6f + 0.65f * (float)dice.NextDouble(), 0.55f + 0.45f * (float)dice.NextDouble()); }

        private static void MarkScorch(Pos at) { LeaveMark(OwnMarks.Scorch, at, 0.5f, 0.6f); }


        private static void MarkDown(int unitId)
        {
            Unit u = _b.Find(unitId);
            if (u == null || TurretBuild.Is(u)) return;
            ShotScar pool = PoolOf(PosOf(unitId));
            LeaveMark(pool.Mark, pool.Cell, pool.X, pool.Y);
        }


        internal static ShotScar PoolOf(Pos at) { return new ShotScar { Mark = OwnMarks.Blood, Cell = at, X = 0.62f, Y = 0.72f }; }





        private static ShotScar? ScarOf(BattleEvent e, Func<int, Pos> where)
        {
            if (e.Outcome == 0) return null;
            ShotOutcome how = (ShotOutcome)e.Outcome;
            Vector2 start, to;
            ShotSpan(e, out start, out to);
            float x = to.x, y = to.y;
            Vector2 dir = to - start;
            if (dir.sqrMagnitude < 0.01f) return null;
            dir.Normalize();
            if (how == ShotOutcome.Hit || how == ShotOutcome.Blocked)
            {
                Unit u = how == ShotOutcome.Hit ? _b.Find(e.TargetId) : StoppedBy(to);
                if (u == null || TurretBuild.Is(u)) return null;
                return new ShotScar { Mark = OwnMarks.Splat, Cell = where(u.Id), X = 0.5f + dir.x * 0.55f, Y = 0.65f + dir.y * 0.35f };
            }
            Pos w;
            if (how == ShotOutcome.Cover || how == ShotOutcome.BlockedCover)
            {
                w = e.To;
                if (!Solid(w))
                {
                    bool across = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
                    float bx = across ? (dir.x > 0f ? 0.185f : 0.815f) : Mathf.Clamp(x - w.X + 0.5f, 0.2f, 0.8f);
                    return OnWall(OwnMarks.Hole, w, bx, 0.15f + (y - w.Y + 0.5f) * 0.7f);
                }
            }
            else
            {
                w = Beyond(to, dir);
                bool top = w.Y < 0 && w.X >= 0 && w.X < _b.Grid.W;
                if (!top && (!_b.Grid.InBounds(w) || !Solid(w))) return null;
            }
            float dx = x - w.X, dy = y - w.Y;
            bool side = SideHit(w, ref dx, dy);
            if (w.Y < 0) return OnWall(OwnMarks.Hole, new Pos(w.X, 0), dx + 0.5f, -0.22f);
            if (side) return OnWall(dx < 0f ? OwnMarks.ChipLeft : OwnMarks.ChipRight, w, dx < 0f ? 0.03f : 0.97f, dy + 0.05f);
            if (dy > 0f) return OnWall(OwnMarks.Hole, w, dx + 0.5f, 0.8f);
            return OnWall(OwnMarks.ChipTop, w, dx + 0.5f, -0.39f);
        }


        private static void LandShot(BattleEvent e, FxPoint from)
        {
            if (_b == null) return;
            WallHole hole = HoleOf(e);
            if (hole != null) _wallHoles.Add(hole);
            ShotScar? s = ScarOf(e, PosOf);
            if (s == null) return;
            if (s.Value.Mark != null) LeaveMark(s.Value.Mark, s.Value.Cell, s.Value.X, s.Value.Y, hole);
            if (s.Value.Sparks) FxSparks(FxAt(s.Value.Spot), from);
        }


        internal struct ShotScar
        {
            internal string Mark;
            internal Pos Cell;
            internal float X, Y;
            internal bool Sparks;
            internal ShotSpot Spot { get { return new ShotSpot(Cell.X + X - 0.5f, Cell.Y, 1f - Y); } }
        }


        private static bool Solid(Pos c)
        {
            if (TallAt(c.X, c.Y)) return true;
            foreach (Door d in _b.Doors) if (d.Pos == c && !d.Open) return true;
            return false;
        }


        private static ShotScar? OnWall(string name, Pos cell, float x, float y)
        {
            if (y > 0.55f && TallAt(cell.X, cell.Y + 1)) return null;
            int row = y < 0f && cell.Y == 0 ? -1 : cell.Y;
            if (y > 0.5f || row < 0)
            {
                foreach (Lamp l in _lamps) if (Hung(l) == row && Mathf.Abs(l.At.X - cell.X) <= (l.Def.Steam ? 1 : 0)) return null;
                foreach (ShutterSwitch s in _b.Switches) if (s.Pos == cell) return null;
            }

            return new ShotScar { Mark = name != OwnMarks.ChipTop || !_b.IsShelf(cell) ? name : null, Cell = cell, X = x, Y = y, Sparks = true };
        }


        private static void DrawFloorMarks()
        {
            List<SceneMarksState.Mark> all = _marksNow;
            int now = 17;
            foreach (SceneMarksState.Mark m in all) now = now * 31 + m.No + 1;
            if (now == _markSig) return;
            _markSig = now;
            for (int i = _markLayer.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_markLayer.GetChild(i).gameObject);
            foreach (SceneMarksState.Mark m in all)
            {
                MarkKind k = _b.Guns.Mods.MarkOf(m.Kind);
                if (k != null && !k.OnWall) DrawMark(_markLayer, k, m, _ox + m.Cell.X * _cell, _oy + m.Cell.Y * _cell);
            }
        }


        private static void DrawWallMarks(Pos c, float px, float py)
        {
            foreach (SceneMarksState.Mark m in _marksNow)
            {
                if (m.Cell != c || m.No >= ShotNo && !StillThere(m)) continue;
                MarkKind k = _b.Guns.Mods.MarkOf(m.Kind);
                if (k != null && k.OnWall) DrawMark(_objectLayer, k, m, px, py);
            }
        }


        private static bool StillThere(SceneMarksState.Mark m)
        {
            return m.Cell.Y == 0 && m.Y < 0 || Solid(m.Cell) || _b.Grid.Get(m.Cell) == Terrain.HalfCover;
        }


        private static Sprite MarkPicture(MarkKind k, Pos cell, int no, out uint h)
        {
            h = UpHash(cell.X, cell.Y, (uint)no + 101u);
            return ModPicture(k.Source, k.Pictures[(int)(h % (uint)k.Pictures.Length)]);
        }


        private static void DrawMark(RectTransform layer, MarkKind k, SceneMarksState.Mark m, float px, float py)
        {
            uint h;
            Sprite s = MarkPicture(k, m.Cell, m.No, out h);
            if (s != null && k.Darken) s = Darkening(s);
            if (s == null) return;
            float x = m.X == -1 ? 0.15f + (h >> 8 & 255) / 255f * 0.7f : m.X / 100f, y = m.Y == -1 ? 0.15f + (h >> 16 & 255) / 255f * 0.7f : m.Y / 100f;
            float w = ArtSize(s).x, tall = ArtSize(s).y;
            Image img = Ui.Box(layer, px + x * _cell - w / 2f, py + y * _cell - tall / 2f, w, tall, Ambient);
            img.sprite = s;
            if (m.No >= ShotNo) img.name = ShotMarkName;
            if (_wallHoles.Exists(h => h.Mark == m.No)) img.gameObject.AddComponent<StandMark>().Kind = StandKind.Board;
        }


        private const string ShotMarkName = "shot_mark";

        private static readonly Dictionary<Sprite, Sprite> _darkening = new Dictionary<Sprite, Sprite>();


        private static Sprite Darkening(Sprite s)
        {
            Sprite made;
            if (_darkening.TryGetValue(s, out made) && made != null) return made;
            Pix p = HeldDownscale.SpritePixels(s);
            if (p == null) return null;
            for (int i = 0; i < p.P.Length; i++)
            {
                Color32 c = p.P[i];
                int grey = (c.r * 3 + c.g * 6 + c.b) / 10;
                p.P[i] = new Color32(0, 0, 0, (byte)(c.a * (255 - grey) / 255));
            }
            return _darkening[s] = p.ToSprite(false);
        }
    }
}
