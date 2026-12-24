using System;
using System.Collections.Generic;

namespace NightRun.Rules
{









    public static class GateCorridors
    {
        public const int Count = 3;
        public const string SlugPrefix = "upper-gate-";

        public const int HomeX = 18, HomeY = 4;
        public const int MapW = 21, MapH = 9, DoorRow = 4;

        public const char PrizeChar = '&';

        private static readonly string[] PrizeRoom = { "    ", "    ", "### ", ".&.#", "...E", "...#", "### ", "    ", "    " };

        private sealed class Def
        {
            public string Name;
            public string[] Map;
            public int CarrierX, CarrierY;
            public int ExtraX, ExtraY;
            public char ExtraChar;
        }

        private static readonly Def[] Defs =
        {
            new Def
            {
                Name = "甲",
                Map = new[]
                {
                    "...................# ",
                    "..h...h...h...h....# ",
                    "...........i.......# ",
                    "..............i....# ",
                    "P..................dE",
                    "...................# ",
                    "..h...h...h...h..j.# ",
                    "..........p........# ",
                    "...................# ",
                },
                CarrierX = 10, CarrierY = 7, ExtraX = 6, ExtraY = 5, ExtraChar = 'i',
            },
            new Def
            {
                Name = "乙",
                Map = new[]
                {
                    "...#.....#.....#...# ",
                    ".#.....#.....#...m.# ",
                    ".....#.....#.....#.# ",
                    "..#.....#.....#....# ",
                    "P...#.....m...m....dE",
                    "..#.....#.....#...## ",
                    ".....#.....#.....#.# ",
                    ".#.....#.....#...v.# ",
                    "...#.....#.....#...# ",
                },
                CarrierX = 17, CarrierY = 7, ExtraX = 6, ExtraY = 0, ExtraChar = 'm',
            },
            new Def
            {
                Name = "丙",
                Map = new[]
                {
                    "...................# ",
                    "..h..h.a.....h..h..# ",
                    "...............a...# ",
                    "...................# ",
                    "P.####.###.###.###.dE",
                    "...................# ",
                    "..h..h.......m..h..# ",
                    "...........p.......# ",
                    "...................# ",
                },
                CarrierX = 11, CarrierY = 7, ExtraX = 11, ExtraY = 2, ExtraChar = 'a',
            },
        };


        public static string NameOf(int gate) { return Defs[Wrap(gate)].Name; }

        private static int Wrap(int g) { return ((g % Count) + Count) % Count; }





        public static CorridorRoom Build(int gate, RunDifficulty difficulty, bool captain = false, string siteId = null)
        {
            Def d = Defs[Wrap(gate)];
            var rows = new char[d.Map.Length][];
            for (int y = 0; y < d.Map.Length; y++) rows[y] = d.Map[y].ToCharArray();
            bool extra = difficulty != RunDifficulty.Normal;
            if (extra) rows[d.ExtraY][d.ExtraX] = d.ExtraChar;
            int people = 0;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (Merc.IsChar(rows[y][x])) people++;
            var map = new string[rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                map[y] = new string(rows[y]);
                if (captain) map[y] = map[y].Substring(0, MapW - 1) + PrizeRoom[y];
            }

            var cell = new[] { d.CarrierX, d.CarrierY };
            var layout = new RoomLayout(0, map) { Corridor = true, GateDoor = true, GateCarrier = captain ? null : cell, GateCaptain = captain ? cell : null };
            var def = new CorridorDef { Slug = SlugPrefix + Wrap(gate), Name = "闸门过道 " + d.Name, Map = d.Map };
            return new CorridorRoom { SiteId = siteId ?? UpperRules.Site, Index = Wrap(gate), Def = def, Kind = AmbushKind.Fight, People = people, FromRight = false, Layout = layout, Ambush = false, Gate = Wrap(gate) };
        }




        public static List<string> Problems(int gate)
        {
            var bad = new List<string>();
            Def d = Defs[Wrap(gate)];
            if (d.Map.Length != MapH) bad.Add("高 " + d.Map.Length + " 不是 " + MapH);
            foreach (string r in d.Map) if (r.Length != MapW) bad.Add("有一行长 " + r.Length + " 不是 " + MapW);
            if (bad.Count > 0) return bad;
            int doors = 0, ps = 0, es = 0;
            foreach (string r in d.Map) foreach (char c in r) { if (c == KeyCards.DoorChar) doors++; if (c == 'P') ps++; if (c == 'E') es++; }
            if (doors != 1 || ps != 1 || es != 1) bad.Add("门 " + doors + " 个、P " + ps + " 个、E " + es + " 个");
            var seen = new bool[MapW, MapH];
            var q = new Queue<int[]>();
            q.Enqueue(new[] { 0, DoorRow });
            seen[0, DoorRow] = true;
            int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            while (q.Count > 0)
            {
                int[] c = q.Dequeue();
                foreach (int[] v in dirs)
                {
                    int x = c[0] + v[0], y = c[1] + v[1];
                    if (x < 0 || y < 0 || x >= MapW || y >= MapH || seen[x, y]) continue;
                    char ch = d.Map[y][x];
                    if (ch == '#' || ch == 'h' || ch == ' ' || ch == KeyCards.DoorChar || ch == 'E') continue;
                    seen[x, y] = true;
                    q.Enqueue(new[] { x, y });
                }
            }
            if (!seen[HomeX, HomeY]) bad.Add("P 走不到门边");
            for (int y = 0; y < MapH; y++)
                for (int x = 0; x < MapW; x++)
                    if (Merc.IsChar(d.Map[y][x]) && !seen[x, y]) bad.Add("(" + x + "," + y + ") 的人走不到");
            if (!Merc.IsChar(d.Map[d.CarrierY][d.CarrierX])) bad.Add("带卡的人那格不是人");
            if (d.Map[d.ExtraY][d.ExtraX] != '.') bad.Add("多出来那个人的格子不是空地");
            if (d.Map[HomeY][HomeX] != '.') bad.Add("队长回的门边那格不是空地");
            return bad;
        }
    }
}
