using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class CorridorDef
    {
        public string Slug;
        public string Name;
        public string[] Map;

        public int[][] Sneak;

        public int[][] Fight;

        public int[][] Talk;

        public int[] Pass;
    }


    public sealed class CorridorVisit
    {
        public AmbushKind Kind;
        public CorridorRoom Room;
        public RouteNode Node;
    }


    public sealed class CorridorRoom
    {
        public string SiteId;
        public int Index;
        public CorridorDef Def;
        public AmbushKind Kind;
        public int People;
        public bool FromRight;
        public RoomLayout Layout;

        public bool Ambush;

        public int Gate = -1;
    }









    public static class Corridors
    {
        private static int[] At(int x, int y) { return new[] { x, y }; }
        private static int[] Walk(int x, int y, int px, int py) { return new[] { x, y, px, py }; }

        public static readonly CorridorDef[] Rat =
        {

            new CorridorDef
            {
                Slug = "rat-corridor-1", Name = "过道 1",
                Map = new[]
                {
                    "............",
                    "...h....C...",
                    "P..........E",
                    ".....h......",
                    "............",
                },
                Fight = new[] { At(6, 1), At(8, 3), At(9, 0), At(10, 4) },
            },

            new CorridorDef
            {
                Slug = "rat-corridor-2", Name = "过道 2",
                Map = new[]
                {
                    "  .........  ",
                    " ....#....h. ",
                    "P...........E",
                    " .h....#.... ",
                    "  .........  ",
                },
                Fight = new[] { At(8, 1), At(10, 3), At(11, 2), At(9, 4) },
            },

            new CorridorDef
            {
                Slug = "rat-corridor-3", Name = "过道 3",
                Map = new[]
                {
                    "....#.......",
                    "....#...C...",
                    "P..........E",
                    ".......#....",
                    ".h.....#....",
                },
                Fight = new[] { At(9, 0), At(10, 3), At(6, 0), At(11, 4) },
            },
        };

        public static readonly CorridorDef[] Scav =
        {

            new CorridorDef
            {
                Slug = "scav-corridor-1", Name = "过道 1",
                Map = new[]
                {
                    ".....#........",
                    "..h..#....h...",
                    "P............E",
                    "........#.....",
                    "...C....#.....",
                },
                Sneak = new[] { Walk(11, 0, 11, 4), Walk(6, 0, 9, 0), Walk(12, 3, 9, 3) },
                Fight = new[] { At(11, 1), At(6, 1), At(9, 4) },
                Talk = new[] { At(4, 2), At(5, 3) },
                Pass = At(7, 0),
            },

            new CorridorDef
            {
                Slug = "scav-corridor-2", Name = "过道 2",
                Map = new[]
                {
                    "   ........   ",
                    "  ...h..#.... ",
                    "P............E",
                    " ....#..h...  ",
                    "  ..........  ",
                },
                Sneak = new[] { Walk(10, 0, 10, 4), Walk(9, 1, 12, 1), Walk(7, 4, 11, 4) },
                Fight = new[] { At(9, 3), At(6, 1), At(9, 1) },
                Talk = new[] { At(4, 2), At(3, 3) },
                Pass = At(6, 0),
            },

            new CorridorDef
            {
                Slug = "scav-corridor-3", Name = "过道 3",
                Map = new[]
                {
                    "......#........",
                    "..h...#...C....",
                    "P.............E",
                    "...........h...",
                    "....#..........",
                },
                Sneak = new[] { Walk(8, 0, 8, 4), Walk(12, 4, 12, 0), Walk(13, 1, 13, 3) },
                Fight = new[] { At(12, 3), At(7, 1), At(11, 1) },
                Talk = new[] { At(4, 2), At(5, 1) },
                Pass = At(9, 4),
            },
        };

        public static readonly CorridorDef[] Den =
        {

            new CorridorDef
            {
                Slug = "den-corridor-1", Name = "过道 1",
                Map = new[]
                {
                    "......h.......",
                    "..#.......#...",
                    "P............E",
                    "..#....C..#...",
                    "......h.......",
                },
                Sneak = new[] { Walk(11, 0, 11, 4), Walk(7, 0, 9, 0), Walk(12, 3, 12, 1) },
                Fight = new[] { At(11, 1), At(11, 3), At(7, 0) },
            },

            new CorridorDef
            {
                Slug = "den-corridor-2", Name = "过道 2",
                Map = new[]
                {
                    "  ..........  ",
                    " ...#....h... ",
                    "P............E",
                    " ...h....#... ",
                    "  ..........  ",
                },
                Sneak = new[] { Walk(7, 0, 7, 4), Walk(11, 1, 11, 3), Walk(10, 4, 5, 4) },
                Fight = new[] { At(10, 1), At(5, 3), At(5, 1) },
            },

            new CorridorDef
            {
                Slug = "den-corridor-3", Name = "过道 3",
                Map = new[]
                {
                    ".......#.......",
                    "...h...#...C...",
                    "P.............E",
                    "...........#...",
                    "....h......#...",
                },
                Sneak = new[] { Walk(9, 0, 9, 4), Walk(13, 4, 13, 0), Walk(5, 4, 8, 4) },
                Fight = new[] { At(8, 1), At(12, 3), At(5, 4) },
            },
        };





        public static readonly CorridorDef[] CartelStash =
        {

            new CorridorDef
            {
                Slug = "cartel-corridor-1", Name = "过道 1",
                Map = new[]
                {
                    "..............",
                    "...h.....h..C.",
                    "P............E",
                    "......h.......",
                    "..............",
                },
                Sneak = new[] { Walk(10, 0, 10, 4), Walk(7, 4, 11, 4), Walk(12, 4, 12, 2) },
                Fight = new[] { At(10, 2), At(7, 3), At(10, 0) },
                Talk = new[] { At(4, 2), At(4, 3) },
            },

            new CorridorDef
            {
                Slug = "cartel-corridor-2", Name = "过道 2",
                Map = new[]
                {
                    "  ..........  ",
                    " .....#...... ",
                    "P............E",
                    " ...1.....h.. ",
                    "  ..........  ",
                },
                Sneak = new[] { Walk(9, 0, 9, 4), Walk(11, 1, 11, 3), Walk(6, 4, 3, 4) },
                Fight = new[] { At(11, 3), At(7, 1), At(5, 3) },
                Talk = new[] { At(4, 2), At(5, 1) },
            },

            new CorridorDef
            {
                Slug = "cartel-corridor-3", Name = "过道 3",
                Map = new[]
                {
                    "..C........#...",
                    "...........#...",
                    "P.............E",
                    "....#..........",
                    "....#....h.....",
                },
                Sneak = new[] { Walk(8, 0, 8, 4), Walk(13, 4, 13, 0), Walk(6, 4, 6, 3) },
                Fight = new[] { At(10, 4), At(9, 1), At(13, 3) },
                Talk = new[] { At(3, 2), At(5, 1) },
            },
        };


        public static CorridorDef[] For(string siteId)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return ForBase(siteId);
            CorridorDef[] outcome = ForBase(siteId);
            NRD.HiveRoad.Lookup.After(siteId, ref outcome);
            return outcome;
        }

        private static CorridorDef[] ForBase(string siteId)
#endif
        {
            switch (siteId)
            {
                case Sites.RatId: return Rat;
                case Sites.ScavId: return Scav;
                case Sites.DenId: return Den;
                case Sites.CartelId: return CartelStash;
                default: return null;
            }
        }


        public static int People(string siteId, AmbushKind kind, Rng rng, RulesConfig c)
        {
            int lo, hi;
            switch (kind)
            {
                case AmbushKind.Sneak: lo = c.AmbushSneakMin; hi = c.AmbushSneakMax; break;
                case AmbushKind.Fight:
                    if (siteId == Sites.RatId) { lo = c.AmbushRatsMin; hi = c.AmbushRatsMax; }
                    else { lo = c.AmbushFightMin; hi = c.AmbushFightMax; }
                    break;
                case AmbushKind.Question: lo = c.AmbushTalkMin; hi = c.AmbushTalkMax; break;
                default: return 1;
            }
            lo = Math.Max(1, lo);
            hi = Math.Max(lo, hi);
            return lo + rng.Next(hi - lo + 1);
        }


        public static char PersonChar(string siteId, AmbushKind kind, int i)
        {
            if (siteId == Sites.RatId) return kind == AmbushKind.Fight ? 'r' : '\0';
            if (siteId == Sites.ScavId) return kind == AmbushKind.Pass ? 'w' : 's';
            if (siteId == Sites.DenId)
            {
                if (kind == AmbushKind.Sneak) return i % 2 == 0 ? 't' : 'k';
                if (kind == AmbushKind.Fight) return i == 2 ? 'g' : i == 1 ? 't' : 'k';
                return '\0';
            }
            if (siteId == Sites.CartelId)
            {

                if (kind == AmbushKind.Pass) return '\0';
                return kind == AmbushKind.Fight && i == 2 ? Cartel.GunChar : Cartel.MeleeChar;
            }
            return '\0';
        }


        public static int Slots(CorridorDef d, AmbushKind kind)
        {
            switch (kind)
            {
                case AmbushKind.Sneak: return d.Sneak != null ? d.Sneak.Length : 0;
                case AmbushKind.Fight: return d.Fight != null ? d.Fight.Length : 0;
                case AmbushKind.Question: return d.Talk != null ? d.Talk.Length : 0;
                default: return d.Pass != null ? 1 : 0;
            }
        }





        public static CorridorRoom Build(string siteId, int index, AmbushKind kind, int people, bool fromRight = false)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                CorridorRoom outcome = default;
                if (!NRD.HiveRoad.Layout.Allow(siteId, index, people, ref outcome)) return outcome;
            }
#endif
            CorridorDef[] defs = For(siteId);
            if (defs == null || defs.Length == 0) throw new ArgumentException("地点 " + siteId + " 没有过道房");
            CorridorDef d = defs[((index % defs.Length) + defs.Length) % defs.Length];
            var rows = new char[d.Map.Length][];
            for (int y = 0; y < d.Map.Length; y++) rows[y] = d.Map[y].ToCharArray();
            int n = Math.Min(Math.Max(0, people), Slots(d, kind));
            var patrols = new List<int[]>();
            for (int i = 0; i < n; i++)
            {
                char ch = PersonChar(siteId, kind, i);
                if (ch == '\0') throw new ArgumentException("地点 " + siteId + " 的过道房没有" + kind + "这一类");
                int[] at = kind == AmbushKind.Sneak ? d.Sneak[i] : kind == AmbushKind.Fight ? d.Fight[i] : kind == AmbushKind.Question ? d.Talk[i] : d.Pass;
                rows[at[1]][at[0]] = ch;
                if (kind == AmbushKind.Sneak) patrols.Add(new[] { at[0], at[1], at[2], at[3] });
            }
            if (fromRight)
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        rows[y][x] = rows[y][x] == 'P' ? 'E' : rows[y][x] == 'E' ? 'P' : rows[y][x];
            var map = new string[rows.Length];
            for (int y = 0; y < rows.Length; y++) map[y] = new string(rows[y]);
            var layout = new RoomLayout(0, patrols.Count > 0 ? patrols.ToArray() : null, map) { Corridor = true };
            return new CorridorRoom
            {
                SiteId = siteId, Index = Array.IndexOf(defs, d), Def = d, Kind = kind, People = n, FromRight = fromRight, Layout = layout,
                Ambush = kind == AmbushKind.Fight && siteId != Sites.RatId,
            };
        }




        public static CorridorRoom Roll(string siteId, AmbushKind kind, Rng rng, RulesConfig c)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                CorridorRoom outcome = default;
                if (!NRD.HiveRoad.Draw.Allow(siteId, rng, ref outcome)) return outcome;
            }
#endif
            CorridorDef[] defs = For(siteId);
            if (defs == null || defs.Length == 0) return null;
            int index = rng.Next(defs.Length);
            int people = People(siteId, kind, rng, c);
            return Build(siteId, index, kind, people);
        }


        public static long SegKey(int a, int b)
        {
            int lo = Math.Min(a, b), hi = Math.Max(a, b);
            return ((long)lo << 32) | (uint)hi;
        }


        public static int Danger(AmbushKind kind) { return kind == AmbushKind.Fight ? 2 : 1; }
    }
}
