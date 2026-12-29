using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class FloorPlan
    {
        internal readonly Grid Grid;

        internal readonly Pos Entry = new Pos(-1, -1);
        private readonly string[] _map;
        private readonly RulesConfig _c;
        private readonly HashSet<Pos> _doors = new HashSet<Pos>(), _locked = new HashSet<Pos>(), _taken = new HashSet<Pos>(), _people = new HashSet<Pos>();
        private readonly List<Pos> _boxes = new List<Pos>();

        public FloorPlan(RoomLayout layout, RulesConfig c)
        {
            _map = MapOf(layout); _c = c;
            int h = _map.Length, w = _map[0].Length;
            Grid = new Grid(w, h, c.Diagonal);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = _map[y][x];
                    Pos p = new Pos(x, y);
                    switch (ch)
                    {
                        case '#': case 'X': case RoomRuleIds.ShelfChar: Grid.Set(p, Terrain.FullCover); break;
                        case ' ': Grid.Set(p, Terrain.Void); break;
                        case 'h': Grid.Set(p, Terrain.HalfCover); break;
                        case 'C': case 'M': Grid.Set(p, Terrain.HalfCover); _boxes.Add(p); break;
                        case 'P': Entry = p; break;
                        case 'D': _doors.Add(p); break;
                        case 'L': _locked.Add(p); break;
                    }
                    if (ch == 'P' || ch == 'E' || ch == 'D' || ch == 'L' || ch == 'o')
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++) _taken.Add(new Pos(x + dx, y + dy));
                }
            if (layout.Patrols != null)
                foreach (int[] r in layout.Patrols)
                {
                    Pos a = new Pos(r[0], r[1]), b = new Pos(r[2], r[3]);
                    _taken.Add(a); _taken.Add(b);
                    if (a.X == b.X) for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++) _taken.Add(new Pos(a.X, y));
                    else if (a.Y == b.Y) for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++) _taken.Add(new Pos(x, a.Y));
                }
            if (layout.People != null) foreach (PersonSlots s in layout.People) foreach (PersonSpot o in s.Spots) _people.Add(o.Pos);
            if (layout.Slots != null) foreach (BudgetSlot s in layout.Slots) _people.Add(s.Pos);
        }


        public static string[] MapOf(RoomLayout l)
        {
            string[] map = StandingPeople.Walled(l);
            if (l.Ground == null) return map;
            char[][] rows = Array.ConvertAll(map, r => r.ToCharArray());
            foreach (GroundSpot s in l.Ground)
            {
                GroundKind k = GroundKinds.Find(ModRegistry.Now, s.Kind);
                rows[s.Pos.Y][s.Pos.X] = k == null ? '.' : k.Form == GroundForm.Tall ? '#' : k.Form == GroundForm.Cover ? 'h' : ',';
                if (k != null && k.Width > 1) rows[s.Pos.Y][s.Pos.X + 1] = rows[s.Pos.Y][s.Pos.X];
            }
            return Array.ConvertAll(rows, r => new string(r));
        }


        internal int[] FromEntry() { return Grid.Flood(Entry, q => _locked.Contains(q), 9999, null); }


        internal bool MayStand(Pos p) { return _people.Contains(p); }


        public bool Free(Pos p) { return Grid.InBounds(p) && _map[p.Y][p.X] == '.' && !_taken.Contains(p); }


        public bool KeepsPaths(Pos p) { string why; return Alarms.KeepsPaths(Grid, p, q => _doors.Contains(q) || _locked.Contains(q), _boxes, _c.AlarmMaxDetour, out why); }
    }
}
