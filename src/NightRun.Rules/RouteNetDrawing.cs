using System;
using System.Collections.Generic;

namespace NightRun.Rules
{












    public static class RouteNetDrawing
    {
        public const float NodeW = 60f, NodeH = 22f, ColX = 40f, ColStep = 72f, RowY = 12f, RowStep = 54f, EndW = 28f;

        public const float Gap = 5f;

        public struct Pt { public float X, Y; public Pt(float x, float y) { X = x; Y = y; } public override string ToString() { return "(" + X + "," + Y + ")"; } }


        public sealed class Line
        {
            public int From, To;
            public EdgeKind Kind;
            public Pt[] Points;
            public string Name;
        }





        public static RouteMapDef DefOf(Route r)
        {
            SiteDef site = r.SiteId != null ? Sites.ById(r.SiteId) : null;
            if (site != null && site.Maps != null)
                foreach (RouteMapDef m in site.Maps)
                    if (m.Id == r.MapId && m.Net && m.Stations.Length == r.Nodes.Count && m.Links.Length == r.Edges.Count) return m;
            var st = new StationDef[r.Nodes.Count];
            for (int i = 0; i < st.Length; i++)
            {
                RouteNode n = r.Nodes[i];
                st[i] = new StationDef { Col = n.Layer, Row = n.Row, Core = n.Core, Side = n.Side, Boss = n.Boss, Options = new[] { new StationOption(n.Kind, n.Danger, null) } };
            }
            var links = new LinkDef[r.Edges.Count];
            for (int i = 0; i < links.Length; i++) links[i] = new LinkDef(r.Edges[i].A, r.Edges[i].B, r.Edges[i].Kind);
            var entries = new NetPoint[r.Entries.Count];
            for (int i = 0; i < entries.Length; i++) entries[i] = r.Entries[i];
            var exits = new ExitDef[r.MapExitCount];
            for (int j = 0; j < exits.Length; j++) exits[j] = new ExitDef(r.Exits[j].Col, r.Exits[j].Row, r.Exits[j].Goods);
            return new RouteMapDef { Id = r.MapId ?? "dev", Name = r.MapName ?? "dev", Net = true, Stations = st, Links = links, Entries = entries, Exits = exits };
        }


        public struct Box
        {
            public float X0, Y0, X1, Y1;
            public Box(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
        }


        public static Pt GridCenter(float col, float row)
        {
            return new Pt(ColX + col * ColStep + NodeW / 2f, RowY + (float)Math.Round(row * RowStep, MidpointRounding.AwayFromZero) + NodeH / 2f);
        }


        public static bool GridOf(RouteMapDef m, int r, out float col, out float row)
        {
            col = row = 0;
            if (r >= 0 && r < m.Stations.Length) { col = m.Stations[r].Col; row = m.Stations[r].Row; return true; }
            if (RouteNet.IsEntry(r) && m.Entries != null && RouteNet.EntryIndex(r) < m.Entries.Length) { NetPoint p = m.Entries[RouteNet.EntryIndex(r)]; col = p.Col; row = p.Row; return true; }
            if (RouteNet.IsExit(r) && m.Exits != null && RouteNet.ExitIndex(r) < m.Exits.Length) { ExitDef x = m.Exits[RouteNet.ExitIndex(r)]; col = x.Col; row = x.Row; return true; }
            return false;
        }

        public static Pt Center(RouteMapDef m, int r)
        {
            float col, row;
            GridOf(m, r, out col, out row);
            return GridCenter(col, row);
        }


        public static Box BoxOf(RouteMapDef m, int r)
        {
            Pt c = Center(m, r);
            float w = r >= 0 ? NodeW : EndW;
            return new Box(c.X - w / 2f, c.Y - NodeH / 2f, c.X + w / 2f, c.Y + NodeH / 2f);
        }


        public static List<int> Refs(RouteMapDef m)
        {
            var list = new List<int>();
            for (int i = 0; i < m.Stations.Length; i++) list.Add(i);
            if (m.Entries != null) for (int i = 0; i < m.Entries.Length; i++) list.Add(RouteNet.EntryRef(i));
            if (m.Exits != null) for (int j = 0; j < m.Exits.Length; j++) list.Add(RouteNet.ExitRef(j));
            return list;
        }

        public static string NameOf(RouteMapDef m, int r)
        {
            float col, row;
            string pos = GridOf(m, r, out col, out row) ? "(" + col + "," + row + ")" : "(?)";
            if (r >= 0) return "#" + r + pos;
            if (RouteNet.IsEntry(r)) return "入口" + RouteNet.EntryIndex(r) + pos;
            if (RouteNet.IsExit(r)) return "撤离点" + RouteNet.ExitIndex(r) + pos;
            return "站" + r;
        }


        public static Pt[] PointsOf(RouteMapDef m, LinkDef l)
        {
            Pt a = Center(m, l.A), b = Center(m, l.B);
            if (a.X == b.X || a.Y == b.Y) return new[] { a, b };
            switch (l.Path)
            {
                case LinkPath.VH: return new[] { a, new Pt(a.X, b.Y), b };
                case LinkPath.HVH:
                {
                    float mx = GridCenter(l.Mid, 0).X;
                    return new[] { a, new Pt(mx, a.Y), new Pt(mx, b.Y), b };
                }
                case LinkPath.VHV:
                {
                    float my = GridCenter(0, l.Mid).Y;
                    return new[] { a, new Pt(a.X, my), new Pt(b.X, my), b };
                }
                default: return new[] { a, new Pt(b.X, a.Y), b };
            }
        }


        public static List<Line> Paths(RouteMapDef m)
        {
            var list = new List<Line>();
            foreach (LinkDef l in m.Links)
                list.Add(new Line
                {
                    From = l.A, To = l.B, Kind = l.Kind, Points = PointsOf(m, l),
                    Name = NameOf(m, l.A) + "—" + NameOf(m, l.B) + (l.Kind == EdgeKind.Normal ? "" : " " + l.Kind),
                });
            return list;
        }


        public static float Width(RouteMapDef m) { float w = 0; foreach (int r in Refs(m)) w = Math.Max(w, BoxOf(m, r).X1); return w + ColX; }
        public static float Height(RouteMapDef m) { float h = 0; foreach (int r in Refs(m)) h = Math.Max(h, BoxOf(m, r).Y1); return h + RowY; }





        public static List<string> Problems(RouteMapDef m)
        {
            var bad = new List<string>();
            List<int> refs = Refs(m);
            foreach (LinkDef l in m.Links)
            {
                float c, r;
                if (!GridOf(m, l.A, out c, out r) || !GridOf(m, l.B, out c, out r)) bad.Add("线 " + NameOf(m, l.A) + "—" + NameOf(m, l.B) + " 的一头不在图上");
            }
            if (bad.Count > 0) return bad;
            for (int i = 0; i < refs.Count; i++)
                for (int j = i + 1; j < refs.Count; j++)
                {
                    Box a = BoxOf(m, refs[i]), b = BoxOf(m, refs[j]);
                    if (a.X0 < b.X1 && b.X0 < a.X1 && a.Y0 < b.Y1 && b.Y0 < a.Y1) bad.Add(NameOf(m, refs[i]) + " 和 " + NameOf(m, refs[j]) + " 压在一起");
                }
            List<Line> lines = Paths(m);
            foreach (Line ln in lines)
                foreach (int k in refs)
                {
                    if (k == ln.From || k == ln.To) continue;
                    Box b = BoxOf(m, k);
                    for (int s = 0; s + 1 < ln.Points.Length; s++)
                        if (SegmentHitsBox(ln.Points[s], ln.Points[s + 1], b.X0, b.Y0, b.X1, b.Y1))
                        {
                            bad.Add("线 " + ln.Name + " 从 " + NameOf(m, k) + " 身上穿过");
                            break;
                        }
                }
            for (int i = 0; i < lines.Count; i++)
                for (int j = i + 1; j < lines.Count; j++)
                {
                    bool hit = false;
                    for (int s = 0; s + 1 < lines[i].Points.Length && !hit; s++)
                        for (int t = 0; t + 1 < lines[j].Points.Length && !hit; t++)
                            hit = Overlap(lines[i].Points[s], lines[i].Points[s + 1], lines[j].Points[t], lines[j].Points[t + 1]);
                    if (hit) bad.Add("线 " + lines[i].Name + " 和线 " + lines[j].Name + " 叠在同一段上");
                }
            return bad;
        }


        public static int Crossings(RouteMapDef m)
        {
            List<Line> lines = Paths(m);
            int n = 0;
            for (int i = 0; i < lines.Count; i++)
                for (int j = i + 1; j < lines.Count; j++)
                    for (int s = 0; s + 1 < lines[i].Points.Length; s++)
                        for (int t = 0; t + 1 < lines[j].Points.Length; t++)
                            if (Cross(lines[i].Points[s], lines[i].Points[s + 1], lines[j].Points[t], lines[j].Points[t + 1])) n++;
            return n;
        }

        internal static bool SegmentHitsBox(Pt a, Pt b, float x0, float y0, float x1, float y1)
        {
            if (a.Y == b.Y)
            {
                if (a.Y <= y0 || a.Y >= y1) return false;
                return Math.Min(a.X, b.X) < x1 - 0.5f && Math.Max(a.X, b.X) > x0 + 0.5f;
            }
            if (a.X == b.X)
            {
                if (a.X <= x0 || a.X >= x1) return false;
                return Math.Min(a.Y, b.Y) < y1 - 0.5f && Math.Max(a.Y, b.Y) > y0 + 0.5f;
            }
            return false;
        }


        internal static bool Overlap(Pt a, Pt b, Pt c, Pt d)
        {
            if (a.Y == b.Y && c.Y == d.Y && Math.Abs(a.Y - c.Y) < Gap)
                return Math.Min(Math.Max(a.X, b.X), Math.Max(c.X, d.X)) - Math.Max(Math.Min(a.X, b.X), Math.Min(c.X, d.X)) > Gap;
            if (a.X == b.X && c.X == d.X && Math.Abs(a.X - c.X) < Gap)
                return Math.Min(Math.Max(a.Y, b.Y), Math.Max(c.Y, d.Y)) - Math.Max(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y)) > Gap;
            return false;
        }

        private static bool Cross(Pt a, Pt b, Pt c, Pt d)
        {
            Pt h0, h1, v0, v1;
            if (a.Y == b.Y && c.X == d.X) { h0 = a; h1 = b; v0 = c; v1 = d; }
            else if (a.X == b.X && c.Y == d.Y) { h0 = c; h1 = d; v0 = a; v1 = b; }
            else return false;
            float y = h0.Y, x = v0.X;
            return Math.Min(h0.X, h1.X) < x && x < Math.Max(h0.X, h1.X) && Math.Min(v0.Y, v1.Y) < y && y < Math.Max(v0.Y, v1.Y);
        }
    }
}
