using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal sealed partial class PonderScene
    {
        private const float FallTime = 0.34f, FallHeight = 110f, FloorSpan = 0.9f, DropGap = 0.14f, Landed = 0.25f;


        internal float Lead { get; private set; }

        private float _drop;
        private readonly List<Pos> _things = new List<Pos>();
        private readonly List<int> _people = new List<int>();
        private float _thingsAt, _peopleAt;

        private void PlanDrop()
        {
            if (_film.Focus != null && _film.Focus.Value > 0f) return;
            Battle start = _film.Opening;
            var doors = new List<Pos>();
            for (int x = 0; x < start.Grid.W; x++)
                for (int y = 0; y < start.Grid.H; y++)
                {
                    var p = new Pos(x, y);
                    string look;
                    Action<RectTransform, float, float> lay;
                    if (Thing(start, p, out look, out lay)) (start.Doors.Exists(d => d.Pos == p) ? doors : _things).Add(p);
                }
            _things.AddRange(doors);
            var there = new List<PonderBody>();
            foreach (List<PonderBody> track in _film.Bodies.Values)
            {
                PonderBody b = track.FindLast(x => x.At <= 0f);
                if (b != null && b.On) there.Add(b);
            }
            there.Sort((a, b) => a.Spot.X != b.Spot.X ? a.Spot.X.CompareTo(b.Spot.X) : a.Who.Id.CompareTo(b.Who.Id));
            foreach (PonderBody b in there) _people.Add(b.Who.Id);
            _thingsAt = FloorSpan + FallTime * 0.5f;
            _peopleAt = _thingsAt + _things.Count * DropGap + FallTime * 0.5f;
            Lead = _peopleAt + Math.Max(0, _people.Count - 1) * DropGap + FallTime + Landed;
        }

        private float TileAt(Pos p)
        {
            Vector2 c = Cell(p).center;
            return Mathf.Clamp01((c.x - Floor.x) / Floor.width * 0.85f + (Floor.yMax - c.y) / Floor.height * 0.15f) * FloorSpan;
        }


        private float ThingAt(Pos p) { return _thingsAt + _things.IndexOf(p) * DropGap; }

        private float PersonAt(int id) { int i = _people.IndexOf(id); return i < 0 ? float.NegativeInfinity : _peopleAt + i * DropGap; }


        private bool Fallen(float at, out float lift)
        {
            lift = 0f;
            if (_drop >= 0f) return true;
            float u = (_drop + Lead - at) / FallTime;
            if (u <= 0f) return false;
            u = Mathf.Min(1f, u);
            lift = FallHeight * (1f - u * u);
            _p.Alpha *= Mathf.Clamp01(u * 3f);
            return true;
        }
    }
}
