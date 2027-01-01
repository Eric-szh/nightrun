using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class BattleView
    {



        private static Pos[] _pendWay;
        private static Pos[] _drag;
        private static bool _dragged;
        private static bool _swallowClick;


        private static BattleAction MoveTo(Pos p)
        {
            if (_drag != null && _drag.Length > 0 && _drag[_drag.Length - 1] == p) return Mine(BattleAction.Move(p, _drag));
            return Mine(BattleAction.Move(p, _pendMove && p == _pendMovePos ? _pendWay : null));
        }


        internal static void OnCellDown(int x, int y, bool right)
        {
            _swallowClick = false;
            _drag = null;
            if (_b == null || _b.IsOver || _playing || _menu != null || Picking || !(right || _moveMode)) return;
            Pos p = new Pos(x, y);
            if (_b.ActorOf(Mine(BattleAction.Move(p))).Pos != p) return;
            _drag = new Pos[0];
            _dragged = false;
        }


        private static void DragTo(Pos p)
        {
            Unit me = _b.ActorOf(Mine(BattleAction.Move(p)));
            if (p != me.Pos && !_dragged)
            {
                _dragged = true;
                _pendMove = false;
                _pendWay = null;
            }
            _drag = _b.DrawWay(me, _drag, p);
        }


        internal static void OnCellUp()
        {
            Pos[] way = _drag;
            _drag = null;
            if (way == null || !_dragged) return;

            _swallowClick = way.Length == 0;
            if (way.Length > 0) { PickMove(way[way.Length - 1], way); return; }
            ClearPending();
            _hint = Loc.T("nightrun.battle.cancelled");
            Refresh(false);
        }


        private static bool RouteShown(out Pos to)
        {
            if (_drag != null && _dragged)
            {
                to = _drag.Length > 0 ? _drag[_drag.Length - 1] : default(Pos);
                return _drag.Length > 0;
            }
            if (!FanOn() && HoverLanding(out to)) return true;
            to = _pendMovePos;
            return _pendMove;
        }


        private static bool HoverLanding(out Pos spot)
        {
            spot = default(Pos);
            return !PartCardUp() && HoverMoveSpot(out spot) && (_pendMove || ThingsAt(spot).Count == 0);
        }

        private static List<Pos> _walkedWay;
        private static int _walkedBy;

        private static void RememberDrawnWalk(BattleAction a)
        {
            _walkedWay = null;
            if (a.Way == null) return;
            Unit u = _b.ActorOf(Mine(a));
            _walkedBy = u.Id;
            _walkedWay = new List<Pos> { u.Pos };
            _walkedWay.AddRange(a.Way);
        }


        private static List<Pos> DrawnWalk(int moverId, Pos from, Pos to, int steps)
        {
            if (_walkedWay == null || moverId != _walkedBy) return null;
            int i = _walkedWay.IndexOf(from);
            return i >= 0 && i + steps < _walkedWay.Count && _walkedWay[i + steps] == to ? _walkedWay.GetRange(i, steps + 1) : null;
        }

        private static readonly Color RouteColor = new Color32(98, 178, 200, 235);
        private static readonly Color RouteHarm = new Color32(206, 78, 62, 235);
        private static readonly Color RouteEdge = new Color32(20, 16, 28, 235);
        private static readonly Color RouteHarmCell = new Color32(244, 84, 62, 55);


        internal static string DevRoute { get; private set; }


        private static void DrawRoute(Pos to)
        {
            BattleAction a = MoveTo(to);
            List<Pos> way = PlayScreen.Asked.RouteOf(a);
            if (way == null) return;
            Unit me = _b.ActorOf(a);
            HashSet<Pos> harms = _b.HarmsKnownTo(me);
            float k = _cell / 110f;
            var pts = new List<Vector2> { Center(me.Pos) };
            var dev = new List<string>();
            foreach (Pos c in way)
            {
                pts.Add(Center(c));
                bool bad = harms != null && harms.Contains(c);
                if (bad) Ui.Box(_aimLayer, _ox + c.X * _cell + 2f, _oy + c.Y * _cell + 2f, _cell - 4f, _cell - 4f, RouteHarmCell);
                dev.Add(c.X + ":" + c.Y + (bad ? "!" : ""));
            }
            DevRoute = string.Join(" ", dev.ToArray());
            int last = pts.Count - 1;
            Vector2 end = pts[last], dir = (end - pts[last - 1]).normalized;
            pts[last] = end - dir * 18f * k;
            for (int edge = 1; edge >= 0; edge--)
                for (int i = 0; i < last; i++)
                {
                    float w = (edge == 1 ? 10f : 6f) * k;
                    Vector2 d = (pts[i + 1] - pts[i]).normalized * (w / 2f);
                    Color col = edge == 1 ? RouteEdge : harms != null && harms.Contains(way[i]) ? RouteHarm : RouteColor;
                    Vector2 from = pts[i] - d, till = pts[i + 1] + (i == last - 1 ? Vector2.zero : d);
                    Ui.Line(_aimLayer, from.x, from.y, till.x, till.y, w, col);
                }
            Arrow(end, dir, -20f * k, 10f * k, 15f * k, RouteEdge);
            Arrow(end, dir, -17f * k, 4f * k, 11f * k, RouteColor);
        }


        private static void Arrow(Vector2 at, Vector2 dir, float back, float tip, float half, Color color)
        {
            const float step = 2f;
            Vector2 side = new Vector2(-dir.y, dir.x);
            for (float t = back; t < tip; t += step)
            {
                float h = half * (tip - t) / (tip - back);
                Vector2 m = at + dir * (t + step / 2f), p = m - side * h, q = m + side * h;
                Ui.Line(_aimLayer, p.x, p.y, q.x, q.y, step, color);
            }
        }
    }
}
