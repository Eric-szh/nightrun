using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    internal static partial class RouteMap
    {
        private enum Trail { Plain, Walked, Next, Far }

        private const float TrailWide = Thick + 10f, NextFrame = 6f, NextRing = RingR + 8f;

        private const float WalkedFade = 0.12f, FarFade = 0.25f, FarLineFade = 0.55f;


        private static readonly List<Graphic> _bright = new List<Graphic>();

        private static Trail TrailOf(RouteNode n, bool here, bool canEnter, bool marked)
        {
            if (here || !marked) return Trail.Plain;
            return n.Walkable ? Trail.Walked : canEnter ? Trail.Next : Trail.Far;
        }


        private static void DrawRoads(RectTransform root, Route route, RouteMapDef m, List<Path> paths)
        {
            var walked = new List<Path>();
            for (int i = 0; i < paths.Count; i++)
            {
                RouteEdge e = paths[i].Edge;
                if (route.Gone(e)) continue;
                if (RouteNet.Familiar(route, e)) { walked.Add(paths[i]); continue; }
                int from = root.childCount;
                DrawLine(root, route, m, i, paths[i]);
                if (route.Current >= 0 && !route.Reached(e.A) && !route.Reached(e.B)) Fade(root, from, FarLineFade);
            }
            foreach (Path p in walked) DrawPath(root, p, TrailWide + 2f * Edge, Outline);
            foreach (Path p in walked) DrawPath(root, p, TrailWide, Ui.Ring);
        }

        private static void TrailStation(RectTransform root, Vector2 c, Trail t, Color hole, bool dim)
        {
            if (t == Trail.Walked)
            {
                int disc = root.childCount;
                Ui.Station(root, c.x, c.y, RingR + 2f, Ui.Ring, 0f);
                for (int k = disc; k < root.childCount; k++) Keep(root.GetChild(k));
            }
            else if (t == Trail.Next) Ui.Station(root, c.x, c.y, NextRing, hole, 8f, Ui.Cyan);
            else Ui.Station(root, c.x, c.y, RingR, hole, RingHole, dim || t == Trail.Far ? RingOff : Ui.Ring);
        }


        private static void TrailCard(RectTransform root, int from, Rect card, Trail t)
        {
            if (t == Trail.Walked) Fade(root, from, WalkedFade);
            else if (t == Trail.Far) Fade(root, from, FarFade);
            else if (t == Trail.Next) Ui.Frame(root, card.x, card.y, card.width, card.height, NextFrame, Ui.Cyan);
        }

        private static void Keep(Component c) { _bright.AddRange(c.GetComponentsInChildren<Graphic>(true)); }

        private static void Fade(Transform root, int from, float t)
        {
            for (int k = from; k < root.childCount; k++)
                foreach (Graphic g in root.GetChild(k).GetComponentsInChildren<Graphic>(true))
                {
                    if (_bright.Contains(g)) continue;
                    Color c = Color.Lerp(g.color, Ui.MapBg, t);
                    c.a = g.color.a;
                    g.color = c;
                }
        }
    }
}
