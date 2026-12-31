using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{




    internal sealed class StrikePen : IShotPen
    {
        private readonly Vector3 _from, _by, _end;
        private readonly float _passes;
        private readonly bool _wall;
        private readonly ShotSpot _start, _stop;
        private readonly float _thin;

        private const float Slim = 0.45f;

        private Scene3D _scene;
        private Shot3D _shot;
        private readonly List<KeyValuePair<Vector2, float>> _dots = new List<KeyValuePair<Vector2, float>>();


        internal StrikePen(ShotPath path, Vector3 from, Vector3 by, float passes, ShotSpot stop, bool wall, float boardCell)
        {
            _start = path.From; _stop = stop; _from = from; _by = by; _passes = passes; _wall = wall; _thin = boardCell;
            _end = passes < 1f ? World(stop) : by;
        }

        internal static Vector3 World(ShotSpot s) { return new Vector3(s.X + 0.5f, s.High, -s.Y - 0.5f); }


        internal Vector3 By { get { return _by; } }
        internal Vector3 End { get { return _end; } }

        internal void Use(Scene3D scene, Shot3D shot) { _scene = scene; _shot = shot; _dots.Clear(); }

        private Vector3 Spot(float k) { return k < _passes ? Vector3.Lerp(_from, _by, k / _passes) : Vector3.Lerp(_by, _end, (k - _passes) / Mathf.Max(0.001f, 1f - _passes)); }

        public ShotDot At(ShotSpot s)
        {
            Vector2 way = new Vector2(_stop.X - _start.X, _stop.Y - _start.Y);
            float k = Mathf.Clamp01(Vector2.Dot(new Vector2(s.X - _start.X, s.Y - _start.Y), way) / way.sqrMagnitude);
            Vector3 p = _shot.Project(Spot(k));
            var at = new Vector2(p.x, -p.y);
            _dots.Add(new KeyValuePair<Vector2, float>(at, k));
            float cell = _shot.Ppu / Mathf.Max(0.8f, p.z) * Slim;
            return new ShotDot { At = at, Cell = cell, Unit = cell / _thin };
        }

        public ShotSpot Stop(ShotSpot from, ShotSpot end) { return _stop; }

        private float Along(Vector2 at) { return _dots.Find(d => d.Key == at).Value; }


        public void Line(Vector2 a, Vector2 b, float thick, Color c)
        {
            float from = Along(a), to = Along(b), wide = thick * _shot.Project(Spot(to)).z / _shot.Ppu / 2f;
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(Spot(from), Spot(to)) * 2f));
            Scene3D.Tile dot = Dot();
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Spot(Mathf.Lerp(from, to, i / (float)n)), q = Spot(Mathf.Lerp(from, to, (i + 1f) / n)), across = Vector3.Cross(q - p, _shot.Forward).normalized * wide;
                _scene.Pile(Front((from * (n - i - 1) + to * (i + 1)) / n));
                _scene.Face(p + across, q + across, p - across, dot, c);
            }
        }


        public void Box(Vector2 corner, float size, Color c)
        {
            _scene.Pile(Front(_dots[0].Value));
            _scene.Pane(new Vector2(corner.x, -corner.y), new Vector2(corner.x + size, -corner.y), new Vector2(corner.x, -corner.y - size), Dot(), c);
        }

        private Scene3D.Tile Dot() { return _scene.Of(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f)); }


        private Vector3 Front(float k)
        {
            Vector3 p = Spot(k), back = (_from - p).normalized * (_wall && k > _passes ? 0.05f : 0.4f);
            return new Vector3(p.x + back.x, 0f, p.z + back.z);
        }
    }


    internal sealed class MuzzlePen : IShotPen
    {
        internal static readonly ShotSpot Muzzle = new ShotSpot(0f, 0f, 0f), Ahead = new ShotSpot(100f, 0f, 0f);

        private readonly StrikeInk _ink;
        internal Vector2 Mid;
        internal float Turn, Cell;

        internal MuzzlePen(StrikeInk ink) { _ink = ink; }

        public ShotDot At(ShotSpot s) { return new ShotDot { At = new Vector2(s.X, s.Y), Cell = Cell, Unit = 1f }; }
        public ShotSpot Stop(ShotSpot from, ShotSpot end) { return end; }
        public void Line(Vector2 a, Vector2 b, float thick, Color c) { _ink.Line(Put(a), Put(b), thick, thick, c); }
        public void Box(Vector2 corner, float size, Color c)
        {
            _ink.Put(Put(corner), Put(corner + new Vector2(size, 0f)), Put(corner + new Vector2(size, size)), Put(corner + new Vector2(0f, size)), c);
        }

        private Vector2 Put(Vector2 p) { return Mid + (Vector2)(Quaternion.Euler(0f, 0f, Turn) * new Vector2(p.x, -p.y)); }
    }
}
