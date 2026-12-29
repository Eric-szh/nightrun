using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class SiteTrial
    {
        private static readonly RunDifficulty[] Difficulties = { RunDifficulty.Normal, RunDifficulty.Expert, RunDifficulty.Master };
        private const int MaxAlert = 3, Seeds = 2;


        public static List<string> Problems(SiteDef site, RulesConfig c) { return Problems(site, c, SiteSteps.None, new Dictionary<string, string>()); }

        internal static List<string> Problems(SiteDef site, RulesConfig c, SiteStep[] steps, Dictionary<string, string> failed)
        {
            var bad = new List<string>();
            foreach (string _ in Run(site, c, bad, steps, failed)) { }
            return bad;
        }





        internal static IEnumerable<string> Run(SiteDef site, RulesConfig cfg, List<string> bad, SiteStep[] steps, Dictionary<string, string> failed)
        {
            foreach (string s in site.Problems()) bad.Add("定义没填齐：" + s);
            if (bad.Count > 0) yield break;

            for (int m = 0; m < site.Maps.Length; m++) MapProblems(site, m, bad);
            foreach (LayoutGroup g in site.Groups) for (int i = 0; i < g.Layouts.Length; i++) LayoutProblems(site, g, i, bad);
            yield return "图和布局";
            if (bad.Count > 0) yield break;


            RulesConfig c = cfg.Copy();
            c.GruntRooms = false;
            foreach (LayoutGroup g in site.Groups)
                for (int i = 0; i < g.Layouts.Length; i++)
                {
                    string at = "rooms." + g.Key + "[" + i + "]";
                    foreach (RunDifficulty d in Difficulties)
                    {
                        RoomSetup setup = SetupOf(site, g, i, d);
                        bool walk = d == RunDifficulty.Normal;
                        Try(site, bad, at + "（难度 " + d + "）", () =>
                        {
                            Battle b = new Battle(setup, c, 1088, GunBook.Trial(c));
                            if (!walk) return;
                            List<string> cut = RoomWalk.Unreachable(b);
                            if (cut.Count > 0) bad.Add(at + "：从入口走不到 " + string.Join("、", cut.GetRange(0, Math.Min(6, cut.Count)).ToArray()) + (cut.Count > 6 ? " 等 " + cut.Count + " 处" : ""));
                        });
                        yield return at;
                    }
                }
            if (bad.Count > 0) yield break;

            int day = 0;
            for (int m = 0; m < site.Maps.Length; m++)
                for (int alert = 0; alert <= MaxAlert; alert++)
                    foreach (RunDifficulty d in Difficulties)
                        for (int seed = 1; seed <= Seeds; seed++)
                        {
                            RouteMapDef map = site.Maps[m];
                            string at = "maps[" + m + "]（戒备 " + alert + "，难度 " + d + "，种子 " + seed + "）";
                            int a = alert, night = ++day;
                            RunDifficulty dd = d;
                            ulong s = (ulong)seed;
                            Try(site, bad, at, () => SiteSteps.Trying(site.Id, steps, failed, () => Trip(site, map, a, dd, s, night, c)));
                            yield return at;
                            if (bad.Count > 0) yield break;
                        }
        }

        private static RoomSetup SetupOf(SiteDef site, LayoutGroup g, int i, RunDifficulty d)
        {
            RoomLayout l = g.Layouts[i];
            return new RoomSetup
            {
                Map = StandingPeople.Walled(l), Reinforcements = l.Reinforcements, Patrols = l.Patrols, Private = l.Private, Ground = l.Ground, GuardAt = l.GuardAt, Loadout = new Loadout(),
                Objective = RoomLayout.ObjectiveOf(g.Kind), Core = g.Core, Boss = g.Boss, SiteId = site.Id, Difficulty = d
            };
        }


        private static void Trip(SiteDef site, RouteMapDef map, int alert, RunDifficulty d, ulong seed, int day, RulesConfig c)
        {
            var picked = new List<string>();
            if (d != RunDifficulty.Normal) picked.Add(Challenge.OfRank(d).Key);
            var rng = new Rng(seed);
            string news;
            TonightKind night = Tonight.Pick(site.Id, day, null, c, out news);
            Route r = TripBuild.Roll(new TripAsk { Site = site, Map = map, Alert = alert, Picked = Challenge.WithBundle(picked, site.Id), Cfg = c, Rng = rng, Night = () => night, Preview = true, Facts = x => new TripFacts { Day = day, Difficulty = d } });
            LootPlan.Depart(new LootJob(r, site.Id, alert, 0, c, () => new LootTrip(), rng.NextU64(), rng.NextU64(), null, () => null, () => null, null, null, null, 0, null, null, (name, step) => step()));
            foreach (RouteNode n in r.Nodes)
            {
                if (n.Layout != null)
                {
                    RoomSetups.Fill(r, n, new RoomSetup { Map = n.Layout.Map, SiteId = site.Id, Difficulty = d }, c, null, true);
                    if (!n.NeverBlocks) TripMoments.RoomDone.Run(new TripCtx(r, c) { Node = n, Preview = true, Completed = true });
                }
                else if (n.Kind == RoomKind.Stop && !n.Absent) TripMoments.Arrive.Run(new TripCtx(r, c) { Node = n, Preview = true });
            }
        }


        private static void Try(SiteDef site, List<string> bad, string at, Action act)
        {
            try { Sites.Trying(site, act); }
            catch (Exception e) { bad.Add(at + "：" + e.GetType().Name + " " + e.Message); }
        }



        private static void MapProblems(SiteDef site, int index, List<string> bad)
        {
            RouteMapDef m = site.Maps[index];
            string at = "maps[" + index + "]";
            int before = bad.Count;
            foreach (NetPoint e in m.Entries)
                if (e.Col > SiteFields.MostGrid || e.Row > SiteFields.MostGrid) bad.Add(at + ".entries：列、行最大 " + SiteFields.MostGrid);
            foreach (string s in RouteNetDrawing.Problems(m)) bad.Add(at + "：" + s.Replace(" Known", " shortcut").Replace(" Rubble", " rubble"));
            foreach (LinkDef l in m.Links)
            {
                float col, row;
                if (!RouteNetDrawing.GridOf(m, l.A, out col, out row) || !RouteNetDrawing.GridOf(m, l.B, out col, out row)) return;
            }

            var lines = new Dictionary<int, int>();
            var pairs = new HashSet<string>();
            bool goal = false, shortcut = false;
            foreach (LinkDef l in m.Links)
            {
                foreach (int end in new[] { l.A, l.B }) { int n; lines.TryGetValue(end, out n); lines[end] = n + 1; }
                shortcut |= l.Kind == EdgeKind.Known;
                if (l.Kind != EdgeKind.Normal && (l.A <= RouteNet.EntryBase || l.B <= RouteNet.EntryBase)) bad.Add(at + ".links：" + RouteNetDrawing.NameOf(m, l.A) + " 和 " + RouteNetDrawing.NameOf(m, l.B) + " 之间：连入口、撤离点的线只能是 normal");
                if (!pairs.Add(Math.Min(l.A, l.B) + "," + Math.Max(l.A, l.B))) bad.Add(at + ".links：" + RouteNetDrawing.NameOf(m, l.A) + " 和 " + RouteNetDrawing.NameOf(m, l.B) + " 之间有两条线");
            }
            foreach (StationDef st in m.Stations) goal |= !st.NeverBlocks && RouteMapDef.IsGoal(m.Goal, st.Core, st.Boss);
            if (shortcut && !goal) bad.Add(at + "：有检修通道就要有一站 " + (m.Goal == MapGoal.Boss ? "boss" : "core") + "，打通过它才开（shortcut_after）；写了 never_blocks 的不算");
            for (int j = 0; j < m.Exits.Length; j++)
            {
                int n;
                lines.TryGetValue(RouteNet.ExitRef(j), out n);
                if (n != 1) bad.Add(at + ".exits[" + j + "]：要正好一条线，现在是 " + n + " 条");
            }
            for (int e = 0; e < m.Entries.Length; e++)
            {
                if (!lines.ContainsKey(RouteNet.EntryRef(e))) { bad.Add(at + ".entries[" + e + "]：一条线都没有"); continue; }
                Dictionary<int, int> far = Walk(m, RouteNet.EntryRef(e));
                var cut = new List<string>();
                for (int i = 0; i < m.Stations.Length; i++) if (!far.ContainsKey(i)) cut.Add(RouteNetDrawing.NameOf(m, i));
                if (cut.Count > 0) bad.Add(at + "：从 E" + e + " 走普通的线，走不到 " + string.Join("、", cut.ToArray()));
                bool exit = false;
                foreach (int k in far.Keys) exit |= RouteNet.IsExit(k);
                if (!exit) bad.Add(at + "：从 E" + e + " 走普通的线，一个撤离点都走不到");
            }
        }


        internal static Dictionary<int, int> Walk(RouteMapDef m, int from)
        {
            var far = new Dictionary<int, int> { { from, 0 } };
            var todo = new Queue<int>();
            todo.Enqueue(from);
            while (todo.Count > 0)
            {
                int at = todo.Dequeue();
                if (at < 0 && at != from) continue;
                foreach (LinkDef l in m.Links)
                {
                    if (l.Kind != EdgeKind.Normal || (l.A != at && l.B != at)) continue;
                    int to = l.A == at ? l.B : l.A;
                    if (far.ContainsKey(to)) continue;
                    far[to] = far[at] + 1;
                    todo.Enqueue(to);
                }
            }
            return far;
        }



        private static void LayoutProblems(SiteDef site, LayoutGroup g, int index, List<string> bad)
        {
            RoomLayout l = g.Layouts[index];
            string at = "rooms." + g.Key + "[" + index + "]";
            string[] map = l.Map;
            int entries = 0, exits = 0, targets = 0;
            if (map.Length > SiteFields.MostCells || (map.Length > 0 && map[0].Length > SiteFields.MostCells)) { bad.Add(at + "：最多 " + SiteFields.MostCells + " 行、一行 " + SiteFields.MostCells + " 个字"); return; }
            var said = new HashSet<char>();
            for (int y = 0; y < map.Length; y++)
            {
                if (map[y].Length != map[0].Length) bad.Add(at + "：第 " + y + " 行 " + map[y].Length + " 个字，第 0 行 " + map[0].Length + " 个，要一样长");
                foreach (char ch in map[y])
                {
                    SiteFields.MapChar mc = SiteFields.CharOf(ch);
                    if ((mc == null || !mc.Open) && said.Add(ch)) bad.Add(at + "：第 " + y + " 行有“" + ch + "”，" + (mc == null ? "不认识这个字" : "这个字没开放（" + mc.Zh + "）"));
                    if (ch == 'P') entries++;
                    if (ch == 'E') exits++;
                    if (ch == 'M') targets++;
                }
            }
            if (entries != 1) bad.Add(at + "：入口 P 要正好一个，现在是 " + entries + " 个");
            if (exits > 1) bad.Add(at + "：出口 E 最多一个，现在是 " + exits + " 个");
            bool sneak = false, fetch = false;
            foreach (RouteMapDef m in site.Maps)
                foreach (StationDef st in m.Stations)
                    if (st.GroupKeys().Contains(g.Key)) { sneak |= st.Options[0].Kind == RoomKind.Sneak; fetch |= st.Options[0].Kind == RoomKind.Fetch || st.Vault == true; }
            if (sneak && exits == 0) bad.Add(at + "：潜行房用它，要有一个出口 E");
            if (fetch && targets == 0) bad.Add(at + "：取货房或 vault 那间用它，要至少一个目标箱 M");
            if (l.Patrols == null) return;
            for (int k = 0; k < l.Patrols.Length; k++)
            {
                int[] p = l.Patrols[k];
                SiteFields.MapChar from = CharAt(map, p[0], p[1]), to = CharAt(map, p[2], p[3]);
                if (from == null || !from.Person) bad.Add(at + ".patrols[" + k + "]：起点 (" + p[0] + "," + p[1] + ") 上没有人");
                if (to == null || to.Ch == '#' || to.Ch == ' ') bad.Add(at + ".patrols[" + k + "]：另一头 (" + p[2] + "," + p[3] + ") 站不了人");
            }
        }

        private static SiteFields.MapChar CharAt(string[] map, int x, int y)
        {
            return y >= 0 && y < map.Length && x >= 0 && x < map[y].Length ? SiteFields.CharOf(map[y][x]) : null;
        }
    }
}
