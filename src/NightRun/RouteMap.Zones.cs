using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{




    internal static partial class RouteMap
    {
        private sealed class ZoneLook
        {
            public string Id;
            public Color Color;

            public string Name;

            public bool Framed;

            public Color? Head { get { return Framed ? (Color?)null : Color.Lerp(Color, Color.black, 0.45f); } }
        }


        private static readonly ZoneLook UnknownLook = new ZoneLook { Id = "?", Color = new Color32(160, 108, 176, 255) };


        private static readonly Dictionary<string, ZoneLook> _siteZones = new Dictionary<string, ZoneLook>();

        private static void ReadZones(Route route)
        {
            _siteZones.Clear();
            SiteDef site = Sites.ById(route.SiteId);
            if (site == null) return;
            foreach (SiteZone z in site.Zones)
            {
                if (z.Color == null) continue;
                int c = z.Color.Value;
                _siteZones[z.Id] = new ZoneLook { Id = z.Id, Color = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255), Name = z.NameKey.Length > 0 ? Loc.T(z.NameKey) : null };
            }
        }


        private static ZoneLook ZoneOf(RouteNode n)
        {
            ZoneLook z = null;
            if (n.Zone != null) _siteZones.TryGetValue(n.Zone, out z);
            return z ?? ZoneOf(n.Theme);
        }


        private static ZoneLook LookOf(RouteNode n) { return n.Unknown ? UnknownLook : ZoneOf(n); }


        private static bool Zoned(Route route) { return GateTrip.On(route) || _siteZones.Count > 0 || route.Nodes.Exists(n => n.Unknown); }


        private static bool Bare(RouteNode n) { return n.Kind == RoomKind.Stop && !n.Done; }

        private static readonly ZoneLook[] ZoneLooks =
        {
            new ZoneLook { Id = "lobby", Framed = true, Color = new Color32(150, 128, 200, 255) },
            new ZoneLook { Id = "med", Framed = true, Color = new Color32(88, 172, 200, 255) },
            new ZoneLook { Id = "sec", Framed = true, Color = new Color32(196, 176, 66, 255) },
            new ZoneLook { Id = "eng", Framed = true, Color = new Color32(226, 132, 48, 255) },
            new ZoneLook { Id = "ser", Framed = true, Color = new Color32(206, 88, 118, 255) },
        };

        private const string ZonePrefix = "nightrun.theme.upper_";
        private const float ZonePad = 10f, ZoneLabelH = 30f, ZoneLabelSize = 22f, PlainNameSize = 28f;

        private static ZoneLook ZoneOf(string theme)
        {
            if (string.IsNullOrEmpty(theme) || !theme.StartsWith(ZonePrefix)) return null;
            string rest = theme.Substring(ZonePrefix.Length);
            foreach (ZoneLook z in ZoneLooks) if (rest == z.Id || rest == z.Id + "_out") return z;
            return null;
        }


        private static string ZoneRoomTitle(RouteNode n)
        {
            return ZoneOf(n.Theme) != null ? Loc.T(n.Theme + ".short") : null;
        }


        private static string ZoneLoot(RouteNode n)
        {
            if (n.CardText != null) return Loc.T(n.CardText);
            return KeyCards.DeptOfTheme(n.Theme) > 0 && ZoneOf(n.Theme) != null ? Loc.T(n.Theme + ".loot") : null;
        }

        private static readonly Color ZoneLootColor = new Color32(255, 219, 130, 255);
        private static readonly Color GateOpenColor = new Color32(132, 196, 84, 255);


        internal static string ExitWord(Route route, int j)
        {
            return Loc.T(GateTrip.On(route) && !route.Exits[j].FromEntry ? "nightrun.gate." + j : "nightrun.route.exit");
        }


        private static string GateWord(Route route, int j, out Color color)
        {
            color = GateOpenColor;
            if (!GateTrip.On(route) || GateTrip.SwipedOf(route) <= 0 || route.Exits[j].FromEntry) return null;
            bool shut = route.Exits[j].Blocked;
            if (shut) color = Ui.Bad;
            return Loc.T(shut ? "nightrun.gate.word_closed" : "nightrun.gate.word_open", Loc.T("nightrun.gate." + j));
        }


        private static void DashUnknown(Route route, List<Path> paths)
        {
            foreach (RouteNode n in route.Nodes)
                if (n.Unknown)
                    for (int i = 0; i < paths.Count; i++)
                        if (paths[i].Solid && (route.Edges[i].A == n.Id || route.Edges[i].B == n.Id)) { paths[i].Solid = false; paths[i].Color = UnknownLook.Color; }
        }






        private static void DrawLine(RectTransform root, Route route, RouteMapDef m, int i, Path p)
        {
            ZoneLook a = null, b = null;
            if (Zoned(route))
            {
                int ea = p.Edge != null ? p.Edge.A : m.Links[i].A, eb = p.Edge != null ? p.Edge.B : m.Links[i].B;
                if (ea >= 0 && ea < route.Nodes.Count) a = LookOf(route.Nodes[ea]);
                if (eb >= 0 && eb < route.Nodes.Count) b = LookOf(route.Nodes[eb]);
                if (a == null) a = b;
                if (b == null) b = a;
            }
            if (!p.Solid) { DrawPath(root, p, Thick, p.Color); return; }
            if (a == null) { DrawPath(root, p, Thick, _siteZones.Count > 0 ? Trunk : p.Color); return; }
            if (a != b && !a.Framed) { DrawPath(root, p, Thick, Trunk); return; }
            if (a == b || p.Points.Length < 2) { DrawPath(root, p, Thick, a.Color); return; }
            int cutSeg;
            Vector2 mid;
            if (!ColorSplit(p.Points, out cutSeg, out mid)) { DrawPath(root, p, Thick, a.Color); return; }
            var head = new List<Vector2>();
            var tail = new List<Vector2> { mid };
            for (int k = 0; k < p.Points.Length; k++) (k <= cutSeg ? head : tail).Add(p.Points[k]);
            head.Add(mid);
            DrawPath(root, new Path { Solid = true, Points = head.ToArray() }, Thick, a.Color);
            if (tail.Count >= 2) DrawPath(root, new Path { Solid = true, Points = tail.ToArray() }, Thick, b.Color);
        }





        private static bool ColorSplit(Vector2[] pts, out int seg, out Vector2 at)
        {
            seg = -1;
            at = Vector2.zero;
            int last = pts.Length - 1;
            float total = 0f;
            for (int k = 0; k < last; k++) total += Vector2.Distance(pts[k], pts[k + 1]);
            float run = 0f, best = float.MaxValue;
            for (int k = 0; k < last; k++)
            {
                float len = Vector2.Distance(pts[k], pts[k + 1]);
                if (len >= 1f && !Diag(pts, k))
                {
                    float cut = Mathf.Min(Chamfer, Even(len / 2f));
                    float lo = k > 0 && !Diag(pts, k - 1) ? 2f * cut + 2f : 0f;
                    float hi = len - (k + 1 < last && !Diag(pts, k + 1) ? 2f * cut + 2f : 0f);
                    if (lo <= hi)
                    {
                        float t = Mathf.Clamp(total / 2f - run, lo, hi);
                        float off = Mathf.Abs(run + t - total / 2f);
                        if (off < best)
                        {
                            best = off;
                            seg = k;
                            Vector2 q = Vector2.Lerp(pts[k], pts[k + 1], t / len);
                            bool flat = Mathf.Abs(pts[k].y - pts[k + 1].y) < 0.5f;
                            at = flat ? new Vector2(Even(q.x), pts[k].y) : new Vector2(pts[k].x, Even(q.y));
                        }
                    }
                }
                run += len;
            }
            return seg >= 0;
        }


        internal static int DevGateBars;


        private static void DrawDroppedGates(RectTransform root, Route route, RouteMapDef m, List<Taken> taken)
        {
            DevGateBars = 0;
            if (!GateTrip.On(route)) return;
            for (int j = 0; j < route.Exits.Count; j++)
            {
                RouteExit x = route.Exits[j];
                if (!x.Blocked || x.FromEntry || x.Room < 0 || x.Room >= route.Nodes.Count) continue;
                Vector2 p = Map(ArtOf(m, RouteNet.ArtRef(route, RouteNet.ExitRef(j)))), q = Map(Center(route.Nodes[x.Room]));
                Vector2 c = new Vector2(Even((p.x + q.x) / 2f), Even((p.y + q.y) / 2f));
                bool across = Mathf.Abs(q.x - p.x) >= Mathf.Abs(q.y - p.y);
                Vector2 along = across ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
                ZoneLook z = ZoneOf(route.Nodes[x.Room].Theme);
                Color under = z != null ? Color.Lerp(Ui.MapBg, z.Color, 0.24f) : Ui.MapBg;
                const float half = 34f;
                float wide = Thick / 2f + Edge;
                Rect gap = across ? new Rect(c.x - half, c.y - wide, 2f * half, 2f * wide) : new Rect(c.x - wide, c.y - half, 2f * wide, 2f * half);
                Ui.Box(root, gap.x, gap.y, gap.width, gap.height, under);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 e = c + along * (side * half);
                    float w = across ? 10f : 32f, h = across ? 32f : 10f;
                    Ui.Box(root, e.x - w / 2f, e.y - h / 2f, w, h, Outline);
                    Ui.Box(root, e.x - w / 2f + 2f, e.y - h / 2f + 2f, w - 4f, h - 4f, Ui.Bad);
                }
                PixelLock(root, c.x, c.y - 2f);
                taken.Add(new Taken(Grow(gap, 8f), 3f));
                if (j == GateTrip.CaptainOf(route)) CaptainLock(root, route, j, c, across, gap, taken);
                DevGateBars++;
            }
        }


        private static readonly string[] LockArt =
        {
            "....kkkkk....",
            "...krrrrrk...",
            "..krrkkkrrk..",
            "..krk...krk..",
            "..krk...krk..",
            "kkkkkkkkkkkkk",
            "kRRRRRRRRRRRk",
            "kRRRRkkkRRRRk",
            "kRRRRkkkRRRRk",
            "kRRRRRkRRRRRk",
            "kRRRRRkRRRRRk",
            "kRRRRRRRRRRRk",
            "kkkkkkkkkkkkk",
        };

        private static void PixelLock(RectTransform root, float cx, float cy)
        {
            const float px = 3f;
            float x0 = Mathf.Round(cx - LockArt[0].Length * px / 2f), y0 = Mathf.Round(cy - LockArt.Length * px / 2f);
            for (int y = 0; y < LockArt.Length; y++)
            {
                string row = LockArt[y];
                for (int x = 0; x < row.Length; )
                {
                    char ch = row[x];
                    int run = 1;
                    while (x + run < row.Length && row[x + run] == ch) run++;
                    if (ch != '.') Ui.Box(root, x0 + x * px, y0 + y * px, run * px, px, ch == 'k' ? Outline : ch == 'r' ? Ui.White : Ui.Bad);
                    x += run;
                }
            }
        }





        private static void ZoneFrame(RectTransform root, RouteNode n, Rect card)
        {
            ZoneLook z = KeyCards.DeptOfTheme(n.Theme) > 0 ? ZoneOf(n.Theme) : null;
            if (z != null) Ui.Frame(root, card.x - 3f, card.y - 3f, card.width + 6f, card.height + 6f, 3f, z.Color);
        }


        internal static readonly List<string> DevZones = new List<string>();

        private static readonly Dictionary<int, Vector2> _cardStations = new Dictionary<int, Vector2>();

        private static void DrawZones(RectTransform layer, Route route, Dictionary<int, Rect> cards)
        {
            _cardStations.Clear();
            foreach (RouteNode n in route.Nodes) if (cards.ContainsKey(n.Id)) _cardStations[n.Id] = Map(Center(n));
            DevZones.Clear();
            if (layer == null) return;
            var box = new Dictionary<ZoneLook, Rect>();
            var core = new Dictionary<ZoneLook, Rect>();
            foreach (RouteNode n in route.Nodes)
            {
                ZoneLook z = ZoneOf(n);
                Rect card;
                if (z == null || !z.Framed && z.Name == null || !cards.TryGetValue(n.Id, out card)) continue;
                Vector2 c = Map(Center(n));
                Rect ring = new Rect(c.x - RingR - 4f, c.y - RingR - 4f, 2f * RingR + 8f, 2f * RingR + 8f);
                Rect all = Union(ring, Grow(card, ZonePad));
                box[z] = box.ContainsKey(z) ? Union(box[z], all) : all;
                core[z] = core.ContainsKey(z) ? Union(core[z], ring) : ring;
            }
            var zones = new List<ZoneLook>(box.Keys);
            for (int i = 0; i < zones.Count; i++)
                for (int j = i + 1; j < zones.Count; j++)
                {
                    if (!zones[i].Framed) continue;
                    Rect a = box[zones[i]], b = box[zones[j]];
                    if (OverlapArea(a, b) <= 0f) continue;
                    Separate(ref a, ref b, core[zones[i]], core[zones[j]]);
                    box[zones[i]] = a; box[zones[j]] = b;
                }
            foreach (ZoneLook z in zones)
            {
                if (!z.Framed) { PlainName(layer, route, z, box[z], cards); continue; }
                string name = Loc.T("nightrun.route.zone." + z.Id);
                float tw = Ui.TextW(name, ZoneLabelSize) + 12f;
                Rect r = box[z];
                Rect best = new Rect();
                float bestScore = float.MaxValue;
                for (int grow = 0; grow < 3 && bestScore > 0f; grow++)
                {
                    Rect g = grow == 0 ? r : grow == 1 ? Rect.MinMaxRect(r.xMin, r.yMin - ZoneLabelH, r.xMax, r.yMax) : Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, r.yMax + ZoneLabelH);
                    foreach (float fy in grow == 1 ? new[] { 0f } : grow == 2 ? new[] { 1f } : new[] { 0f, 1f, 0.5f })
                        foreach (float fx in new[] { 0f, 1f, 0.5f, 0.25f, 0.75f })
                        {
                            var l = new Rect(g.x + 4f + fx * (g.width - tw - 8f), g.y + 4f + fy * (g.height - ZoneLabelH - 8f), tw, ZoneLabelH);
                            float score = NameCovers(l, cards);
                            foreach (ZoneLook o in zones) if (o != z) score += OverlapArea(l, box[o]);
                            if (score < bestScore) { bestScore = score; best = l; box[z] = g; }
                        }
                }
                r = box[z];
                r = Rect.MinMaxRect(Even(r.xMin), Even(r.yMin), Even(r.xMax), Even(r.yMax));
                Ui.Box(layer, r.x, r.y, r.width, r.height, Color.Lerp(Ui.MapBg, z.Color, 0.24f));
                Ui.Frame(layer, r.x, r.y, r.width, r.height, 2f, Color.Lerp(Ui.MapBg, z.Color, 0.75f));
                T(layer, best.x, best.y, best.width, best.height, ZoneLabelSize, TextAlignmentOptions.Center, Color.Lerp(z.Color, Color.white, 0.35f), name);
                DevZones.Add(z.Id + " " + name + " " + Mathf.Round(r.x) + "," + Mathf.Round(r.y) + "," + Mathf.Round(r.width) + "," + Mathf.Round(r.height)
                    + (bestScore > 0f ? " 区名压着东西 " + Mathf.Round(bestScore) : ""));
            }
        }


        private static void PlainName(RectTransform layer, Route route, ZoneLook z, Rect box, Dictionary<int, Rect> cards)
        {
            float w = Ui.TextW(z.Name, PlainNameSize) + 12f, h = PlainNameSize + 8f, bestScore = float.MaxValue;
            Rect best = new Rect(box.x, box.y, w, h), area = Grow(box, h);
            for (float y = Mathf.Max(0f, area.yMin); y + h <= Mathf.Min(area.yMax, layer.sizeDelta.y); y += 8f)
                for (float x = Mathf.Max(0f, area.xMin); x + w <= Mathf.Min(area.xMax, layer.sizeDelta.x); x += 8f)
                {
                    var l = new Rect(x, y, w, h);
                    float score = 100f * NameCovers(l, cards, 16f), own = float.MaxValue, other = float.MaxValue;
                    foreach (RouteNode n in route.Nodes)
                    {
                        if (!cards.ContainsKey(n.Id)) continue;
                        float d = Vector2.Distance(l.center, Map(Center(n)));
                        if (ZoneOf(n) == z) own = Mathf.Min(own, d); else other = Mathf.Min(other, d);
                    }
                    score += own + (other < own ? 1000f : 0f);
                    if (score < bestScore) { bestScore = score; best = l; }
                }
            T(layer, Even(best.x), Even(best.y), w, h, PlainNameSize, TextAlignmentOptions.Center, z.Color, z.Name);
            DevZones.Add(z.Id + " " + z.Name + " " + Mathf.Round(best.x) + "," + Mathf.Round(best.y) + "," + Mathf.Round(w) + "," + Mathf.Round(h) + (NameCovers(best, cards) > 0f ? " 区名压着东西" : ""));
        }


        private static float NameCovers(Rect l, Dictionary<int, Rect> cards, float beside = 0f)
        {
            float score = 0f;
            foreach (Rect q in cards.Values) score += OverlapArea(l, Grow(q, 4f));
            foreach (Rect q in _lineRects) score += OverlapArea(l, Grow(q, beside));
            foreach (KeyValuePair<int, Vector2> s in _cardStations) { Rect q = cards[s.Key]; score += OverlapArea(l, Bounds(new Vector2(Mathf.Clamp(s.Value.x, q.xMin, q.xMax), q.center.y), s.Value, 4f)); }
            foreach (Vector2 d in _circles) score += OverlapArea(l, new Rect(d.x - RingR, d.y - RingR, 2f * RingR, 2f * RingR));
            foreach (Mark m in _marks) score += OverlapArea(l, Grow(new Rect(m.At.x, m.At.y, m.W, m.H), 6f));
            return score;
        }

        private static Rect Union(Rect a, Rect b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        }


        private static void Separate(ref Rect a, ref Rect b, Rect ca, Rect cb)
        {
            bool xOk = ca.xMax < cb.xMin || cb.xMax < ca.xMin, yOk = ca.yMax < cb.yMin || cb.yMax < ca.yMin;
            float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            if (!xOk && !yOk) return;
            const float gap = 6f;
            if (xOk && (!yOk || ox <= oy))
            {
                bool aLeft = ca.center.x < cb.center.x;
                Rect l = aLeft ? a : b, r = aLeft ? b : a, cl = aLeft ? ca : cb, cr = aLeft ? cb : ca;
                float mid = Mathf.Clamp((l.xMax + r.xMin) / 2f, cl.xMax + gap / 2f, cr.xMin - gap / 2f);
                l.xMax = mid - gap / 2f; r.xMin = mid + gap / 2f;
                a = aLeft ? l : r; b = aLeft ? r : l;
            }
            else
            {
                bool aTop = ca.center.y < cb.center.y;
                Rect t = aTop ? a : b, u = aTop ? b : a, ct = aTop ? ca : cb, cu = aTop ? cb : ca;
                float mid = Mathf.Clamp((t.yMax + u.yMin) / 2f, ct.yMax + gap / 2f, cu.yMin - gap / 2f);
                t.yMax = mid - gap / 2f; u.yMin = mid + gap / 2f;
                a = aTop ? t : u; b = aTop ? u : t;
            }
        }
    }
}
