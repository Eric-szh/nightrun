using System;
using System.Collections.Generic;

namespace NightRun.Rules
{














    public static class Alarms
    {

        public const string WireCutterId = "wire_cutter";





        public static bool Eligible(RouteNode n)
        {
            return n != null && n.Layout != null && !n.Layout.Dummies && !n.Boss
                && (n.Kind == RoomKind.Clear || n.Kind == RoomKind.Fetch || n.Kind == RoomKind.Sneak);
        }


        public static void Assign(Route route, RulesConfig c, Rng rng)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.HiveRouteAlarm.Allow(route)) return;
#endif
            int chance = c.AlarmChance(route.SiteId);
            foreach (RouteNode n in route.Nodes)
            {
                n.Alarm = null;
                if (chance <= 0 || !Eligible(n)) continue;
                if (!rng.Percent(chance)) continue;
                Pos cell;
                if (PickCell(n.Layout, c, rng, out cell)) n.Alarm = new RoomAlarm { Cell = cell, State = AlarmState.Armed };
            }
        }








        public static bool PickCell(RoomLayout layout, RulesConfig c, Rng rng, out Pos cell)
        {
            cell = default(Pos);
            List<Pos> top = Candidates(layout, c);
            if (top.Count == 0) return false;
            cell = top[rng.Next(top.Count)];
            return true;
        }


        public static List<Pos> Candidates(RoomLayout layout, RulesConfig c)
        {
            var top = new List<Pos>();
            if (layout == null || layout.Map == null || layout.Map.Length == 0) return top;
            string[] map = layout.Map;
            int h = map.Length, w = map[0].Length;
            var g = new Grid(w, h, c.Diagonal);
            Pos entry = new Pos(-1, -1);
            var people = new List<Pos>();
            var doors = new HashSet<Pos>();
            var locked = new HashSet<Pos>();
            var boxes = new List<Pos>();
            var near = new HashSet<Pos>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = map[y][x];
                    Pos p = new Pos(x, y);
                    switch (ch)
                    {
                        case '#': case RoomRuleIds.ShelfChar: g.Set(p, Terrain.FullCover); break;
                        case ' ': g.Set(p, Terrain.Void); break;
                        case 'h': g.Set(p, Terrain.HalfCover); break;
                        case 'C': case 'M': g.Set(p, Terrain.HalfCover); boxes.Add(p); break;
                        case 'P': entry = p; break;
                        case 'D': doors.Add(p); break;
                        case 'L': locked.Add(p); break;
                        case 's': case 'w': case 't': case 'k': case 'g': case 'G': case 'r': case 'R': case 'b': case 'B': people.Add(p); break;
                    }
                    if (ch == 'P' || ch == 'E' || ch == 'D' || ch == 'L')
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++) near.Add(new Pos(x + dx, y + dy));
                }
            if (entry.X < 0) return top;
            var patrolCells = new HashSet<Pos>();
            if (layout.Patrols != null)
                foreach (int[] r in layout.Patrols)
                {
                    Pos a = new Pos(r[0], r[1]), b = new Pos(r[2], r[3]);
                    patrolCells.Add(a); patrolCells.Add(b);
                    if (a.X == b.X) for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++) patrolCells.Add(new Pos(a.X, y));
                    else if (a.Y == b.Y) for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++) patrolCells.Add(new Pos(x, a.Y));
                }

            Func<Pos, bool> lockedOnly = p => locked.Contains(p);
            int[] fromEntry = g.Flood(entry, lockedOnly, 9999, null);

            int[] fromPeople = MultiFlood(g, people, p => doors.Contains(p) || locked.Contains(p));


            var stands = new List<Pos>(people);
            if (layout.People != null)
                foreach (PersonSlots slots in layout.People)
                    foreach (PersonSpot spot in slots.Spots) stands.Add(spot.Pos);

            var cands = new List<Pos>();
            var score = new List<int>();
            int best = int.MaxValue;
            for (int i = 0; i < g.Count; i++)
            {
                Pos p = g.At(i);
                if (map[p.Y][p.X] != '.') continue;
                if (fromEntry[i] < c.AlarmMinFromEntry || fromPeople[i] < 0) continue;
                if (near.Contains(p) || patrolCells.Contains(p)) continue;
                if (!WallBeside(g, p)) continue;
                if (stands.Exists(q => g.Adjacent(q, p))) continue;
                string why;
                if (!KeepsPaths(g, p, q => doors.Contains(q) || locked.Contains(q), boxes, c.AlarmMaxDetour, out why)) continue;
                cands.Add(p);
                score.Add(fromPeople[i]);
                if (fromPeople[i] < best) best = fromPeople[i];
            }
            for (int i = 0; i < cands.Count; i++) if (score[i] <= best + 1) top.Add(cands[i]);
            return top;
        }










        public static bool KeepsPaths(Grid g, Pos cell, Func<Pos, bool> doorAt, List<Pos> boxes, int maxDetour, out string why)
        {
            why = null;
            foreach (bool shut in new[] { false, true })
            {
                string who = shut ? "人不开门时" : "你走时";
                Func<Pos, bool> blockedBefore = q => shut && doorAt(q);
                Func<Pos, bool> blockedAfter = q => q == cell || (shut && doorAt(q));
                int[] before = Components(g, blockedBefore);
                int[] after = Components(g, blockedAfter);

                var split = new Dictionary<int, int>();
                for (int i = 0; i < g.Count; i++)
                {
                    if (before[i] < 0 || after[i] < 0) continue;
                    int seen;
                    if (!split.TryGetValue(before[i], out seen)) split[before[i]] = after[i];
                    else if (seen != after[i]) { why = who + "有地面被隔断（" + g.At(i) + "）"; return false; }
                }

                var sides = new List<Pos>();
                foreach (Pos d in g.Steps)
                {
                    Pos q = cell + d;
                    if (g.Walkable(q) && !blockedBefore(q)) sides.Add(q);
                }
                for (int a = 0; a < sides.Count; a++)
                {
                    int[] d0 = g.Flood(sides[a], blockedBefore, 9999, null);
                    int[] d1 = g.Flood(sides[a], blockedAfter, 9999, null);
                    for (int k = a + 1; k < sides.Count; k++)
                    {
                        int bi = g.Index(sides[k]);
                        if (d0[bi] < 0) continue;
                        if (d1[bi] < 0 || d1[bi] > d0[bi] + maxDetour)
                        {
                            why = who + "从 " + sides[a] + " 到 " + sides[k] + " 要绕 " + (d1[bi] < 0 ? "不过去" : (d1[bi] - d0[bi]) + " 步");
                            return false;
                        }
                    }
                }

                if (shut || boxes == null) continue;
                foreach (Pos bx in boxes)
                {
                    var had = new HashSet<int>();
                    var has = new HashSet<int>();
                    foreach (Pos q in Around(g, bx))
                    {
                        int qi = g.Index(q);
                        if (before[qi] >= 0) had.Add(before[qi]);
                        if (after[qi] >= 0) has.Add(before[qi]);
                    }
                    if (!had.SetEquals(has)) { why = "箱子 " + bx + " 够不着了"; return false; }
                }
            }
            return true;
        }


        private static int[] Components(Grid g, Func<Pos, bool> blocked)
        {
            int n = g.Count;
            int[] label = new int[n];
            for (int i = 0; i < n; i++) label[i] = -1;
            int next = 0;
            for (int i = 0; i < n; i++)
            {
                Pos p = g.At(i);
                if (label[i] >= 0 || !g.Walkable(p) || blocked(p)) continue;
                int[] dist = g.Flood(p, blocked, 9999, null);
                for (int k = 0; k < n; k++) if (dist[k] >= 0) label[k] = next;
                next++;
            }
            return label;
        }


        public static bool WallBeside(Grid g, Pos p)
        {
            foreach (Pos d in new[] { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) })
            {
                Pos q = p + d;
                if (g.InBounds(q) && g.Get(q) == Terrain.FullCover) return true;
            }
            return false;
        }


        private static List<Pos> Around(Grid g, Pos p)
        {
            var list = new List<Pos>();
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    Pos q = new Pos(p.X + dx, p.Y + dy);
                    if ((dx != 0 || dy != 0) && g.Walkable(q) && g.Adjacent(p, q)) list.Add(q);
                }
            return list;
        }


        internal static int[] MultiFlood(Grid g, List<Pos> starts, Func<Pos, bool> blocked)
        {
            int n = g.Count;
            int[] dist = new int[n];
            for (int i = 0; i < n; i++) dist[i] = -1;
            int[] queue = new int[n];
            int head = 0, tail = 0;
            foreach (Pos s in starts)
            {
                if (!g.InBounds(s)) continue;
                int si = g.Index(s);
                if (dist[si] >= 0) continue;
                dist[si] = 0;
                queue[tail++] = si;
            }
            Pos[] steps = g.Steps;
            while (head < tail)
            {
                int cur = queue[head++];
                Pos cp = g.At(cur);
                for (int k = 0; k < steps.Length; k++)
                {
                    Pos np = cp + steps[k];
                    if (!g.Walkable(np)) continue;
                    int ni = g.Index(np);
                    if (dist[ni] >= 0 || (blocked != null && blocked(np))) continue;
                    dist[ni] = dist[cur] + 1;
                    queue[tail++] = ni;
                }
            }
            return dist;
        }






        public static void Setup(Route route, RouteNode n, RoomSetup s, RulesConfig c)
        {
            s.Alarm = n.Alarm == null ? null : n.Alarm.Clone();
            s.Core = n != null && n.Core;
            s.Rules = n != null && n.Theme != null && RoomThemes.Has(n.Theme) && RoomThemes.Get(n.Theme).Rules.Length > 0 ? RoomThemes.Get(n.Theme).Rules : null;
            s.Boss = n != null && n.Boss;
            bool combat = Eligible(n);
            if (route != null && route.AlarmRaised && combat && !n.AlarmExtraGiven)
            {
                n.AlarmExtra += c.AlarmExtraPerRoom;
                n.AlarmExtraGiven = true;
            }
            s.AlarmExtra = combat ? n.AlarmExtra : 0;
            s.SiteAlerted = route != null && route.AlarmRaised && combat;
        }





        public static void AfterRoom(Route route, RouteNode n, Battle b)
        {
            if (n.Alarm != null && b.Alarm != null) n.Alarm.State = b.Alarm.State;


            if (route != null && !route.AlarmRaised && b.Outcome == Outcome.Left && b.Reporters().Count > 0)
            {
                route.AlarmRaised = true;
                n.CartelReported = true;
                n.AlarmExtraGiven = true;
            }
            if (!b.AlarmRungHere) return;
            if (route != null) route.AlarmRaised = true;
            n.AlarmExtra += b.AlarmArrivals;
            n.AlarmExtraGiven = true;
        }
    }















    public sealed partial class Battle
    {

        public RoomAlarm Alarm;

        public bool HasWireCutter;

        public bool SiteAlerted;

        public int AlarmRunnerId = -1;

        public int AlarmRunnerRound;

        public bool AlarmRungHere;

        public int AlarmArrivals;

        public int AlarmExtraPlaced;
        private bool _thiefRoom;
        private string _mercMix;


        private static string MercMixFor(RoomSetup setup)
        {
            if (setup.SiteId != Sites.UpperId) return null;
            var mix = new System.Text.StringBuilder();
            foreach (string row in setup.Map)
                foreach (char ch in row)
                    if (Merc.IsChar(ch)) mix.Append(ch == Merc.SniperChar || ch == Merc.RifleHeavyChar ? Merc.RifleChar : ch);
            return mix.Length > 0 ? mix.ToString() : Merc.PistolChar.ToString();
        }


        public bool AlarmBlocks(Pos p) { return Alarm != null && Alarm.Cell == p; }


        public bool AlarmArmed { get { return Alarm != null && Alarm.State == AlarmState.Armed; } }


        public Unit AlarmRunner { get { return AlarmRunnerId < 0 ? null : Find(AlarmRunnerId); } }


        public int[] AlarmField() { return (int[])AlarmFieldShared().Clone(); }






        private sealed class AlarmFieldMemo { public Grid Grid; public bool HasAlarm; public Pos Cell; public Pos[] DoorPos; public bool[] DoorOpen; public int[] Field; }
        private AlarmFieldMemo _alarmMemo;

        internal int[] AlarmFieldShared()
        {
            AlarmFieldMemo m = _alarmMemo;
            if (m != null && m.Grid == Grid && m.HasAlarm == (Alarm != null) && (Alarm == null || m.Cell == Alarm.Cell) && m.DoorPos.Length == Doors.Count)
            {
                bool same = true;
                for (int i = 0; i < Doors.Count && same; i++) same = m.DoorPos[i] == Doors[i].Pos && m.DoorOpen[i] == Doors[i].Open;
                if (same) return m.Field;
            }
            var nm = new AlarmFieldMemo { Grid = Grid, HasAlarm = Alarm != null, Cell = Alarm != null ? Alarm.Cell : default(Pos), DoorPos = new Pos[Doors.Count], DoorOpen = new bool[Doors.Count], Field = ComputeAlarmField() };
            for (int i = 0; i < Doors.Count; i++) { nm.DoorPos[i] = Doors[i].Pos; nm.DoorOpen[i] = Doors[i].Open; }
            _alarmMemo = nm;
            return nm.Field;
        }

        private int[] ComputeAlarmField()
        {
            var goals = new List<Pos>();
            if (Alarm != null)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Pos q = new Pos(Alarm.Cell.X + dx, Alarm.Cell.Y + dy);
                        if ((dx != 0 || dy != 0) && Grid.Walkable(q) && !ClosedDoorAt(q) && Grid.Adjacent(q, Alarm.Cell)) goals.Add(q);
                    }
            return Alarms.MultiFlood(Grid, goals, p => ClosedDoorAt(p) || AlarmBlocks(p));
        }





        public Pos AlarmStep(Unit u, out int steps)
        {
            int[] field = AlarmFieldShared();
            int[] dist = Grid.Flood(u.Pos, _occupied, MoveOf(u), null);
            int best = Grid.Index(u.Pos), bestF = field[best] < 0 ? int.MaxValue : field[best], bestS = 0;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0 || field[i] < 0) continue;
                if (field[i] < bestF || (field[i] == bestF && dist[i] < bestS)) { best = i; bestF = field[i]; bestS = dist[i]; }
            }
            steps = bestS;
            return Grid.At(best);
        }




        public List<Pos> AlarmRoute(Unit u)
        {
            var path = new List<Pos>();
            if (Alarm == null) return path;
            int[] field = AlarmFieldShared();
            Pos at = u.Pos;




            if (u.Intent.Kind == IntentKind.AlarmRun && !(u.Intent.Dest == u.Pos))
            {
                int[] dist = Grid.Flood(u.Pos, _occupied, MoveOf(u), null);
                int di = Grid.Index(u.Intent.Dest);
                if (dist[di] > 0)
                {
                    var leg = new List<Pos>();
                    Pos c = u.Intent.Dest;
                    int d = dist[di];
                    while (d > 0)
                    {
                        leg.Add(c);
                        Pos back = c;
                        foreach (Pos s in Grid.Steps)
                        {
                            Pos q = c + s;
                            if (Grid.InBounds(q) && dist[Grid.Index(q)] == d - 1) { back = q; break; }
                        }
                        if (back == c) break;
                        c = back;
                        d--;
                    }
                    if (d == 0)
                    {
                        leg.Reverse();
                        path.AddRange(leg);
                        at = u.Intent.Dest;
                    }
                }
            }
            int f = field[Grid.Index(at)];
            if (f < 0) return path;
            while (f > 0 && path.Count < Grid.Count)
            {
                Pos next = at;
                foreach (Pos s in Grid.Steps)
                {
                    Pos q = at + s;
                    if (!Grid.InBounds(q)) continue;
                    int qf = field[Grid.Index(q)];
                    if (qf >= 0 && qf < f) { next = q; f = qf; break; }
                }
                if (next == at) break;
                path.Add(next);
                at = next;
            }
            return path;
        }



        private void PlaceAlarmExtras(int count)
        {
            if (count <= 0) return;
            int[] fromEntry = Grid.Flood(Entry, p => AlarmBlocks(p) || ClosedDoorAt(p), 9999, null);
            var cands = new List<int>();
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos c = Grid.At(i);
                if (fromEntry[i] < 2 || !Grid.Walkable(c) || IsOccupied(c) || c == Entry || (HasExit && c == Exit)) continue;
                cands.Add(i);
            }
            cands.Sort((a, b) => fromEntry[b] != fromEntry[a] ? fromEntry[b].CompareTo(fromEntry[a]) : a.CompareTo(b));
            foreach (int i in cands)
            {
                if (AlarmExtraPlaced >= count) break;
                Pos c = Grid.At(i);
                if (Crowded(c, true)) continue;
                Unit u = Local(_nextId++, c);
                u.Facing = DirUtil.Toward(c, Entry, Dir.Left);
                Units.Add(u);
                AlarmExtraPlaced++;
            }
        }


        private void PlaceGrudge(string siteId)
        {
            int[] fromEntry = Grid.Flood(Entry, p => AlarmBlocks(p) || ClosedDoorAt(p), 9999, null);
            int best = -1;
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos c = Grid.At(i);
                if (fromEntry[i] < 2 || !Grid.Walkable(c) || IsOccupied(c) || c == Entry || (HasExit && c == Exit) || Crowded(c, true)) continue;
                if (best < 0 || fromEntry[i] > fromEntry[best]) best = i;
            }
            if (best < 0) return;
            Pos at = Grid.At(best);
            int id = _nextId++;
            var rng = new Rng(Placements.Mix(GunSeedFor(id), 0x4752554447UL));
            bool cartel = siteId == Sites.CartelId;
            WeaponSpec fallback = cartel ? Cartel.Sentinel(Cfg) : Enemies.CampBossWeapon(Cfg);
            GunPick pick = GunPool.For(Cfg).PickUp(cartel ? Cfg.CartelGunTier : 0, Firepower + Cfg.GrudgeGunLevel, GunSeedFor(id), false, double.MinValue, cartel);
            Unit u = Enemies.GunThief(id, at, Cfg, pick != null ? pick.Weapon : fallback, rng);
            u.GunMods = pick != null && pick.Mods.Length > 0 ? pick.Mods : null;
            u.Grudge = true;
            u.Attitude = Attitude.Hostile;
            u.Mood = Mood.Hostile;
            u.Facing = DirUtil.Toward(at, Entry, Dir.Left);
            Units.Add(u);
        }

        private bool LockedDoorAt(Pos p)
        {
            for (int i = 0; i < Doors.Count; i++) if (Doors[i].Locked && !Doors[i].Open && Doors[i].Pos == p) return true;
            return false;
        }





        private bool Crowded(Pos c, bool doorsToo)
        {
            foreach (Unit u in Units)
                if (!u.Down && Math.Abs(u.Pos.X - c.X) <= 1 && Math.Abs(u.Pos.Y - c.Y) <= 1) return true;
            if (doorsToo && Math.Abs(Entry.X - c.X) <= 1 && Math.Abs(Entry.Y - c.Y) <= 1) return true;
            if (doorsToo && HasExit && Math.Abs(Exit.X - c.X) <= 1 && Math.Abs(Exit.Y - c.Y) <= 1) return true;
            if (Alarm != null && Math.Abs(Alarm.Cell.X - c.X) <= 1 && Math.Abs(Alarm.Cell.Y - c.Y) <= 1) return true;

            if (doorsToo) foreach (ShutterSwitch s in Switches) if (Math.Abs(s.Pos.X - c.X) <= 1 && Math.Abs(s.Pos.Y - c.Y) <= 1) return true;
            return false;
        }


        private Unit Local(int id, Pos p)
        {
            if (_mercMix != null)
            {
                ulong seed = GunSeedFor(id);
                return Merc.Soldier(id, p, Cfg, _mercMix[(int)(seed % (ulong)_mercMix.Length)], _rng, seed, Merc.RollTier(Cfg, Difficulty, seed));
            }
            if (_cartelRoom) return Cartel.Soldier(id, p, Cfg, false, _rng);
            return _thiefRoom ? Enemies.Thief(id, p, Cfg) : Enemies.Scavenger(id, p, Cfg, false);
        }






        private void ApplySiteAlert(int why, bool noTrade)
        {
            int n = 0;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (u.Attitude == Attitude.Parley)
                {
                    if (!noTrade) continue;
                    u.Attitude = Attitude.Territorial;
                    if (u.Mood == Mood.Waiting) u.Mood = Mood.Unaware;
                }
                if (u.Mood != Mood.Unaware && u.Mood != Mood.Challenging) continue;
                u.Mood = Mood.Hostile;
                u.Facing = DirUtil.Toward(u.Pos, TargetFor(u).Pos, u.Facing);
                n++;
            }

            if (n > 0) Emit(EventType.SiteAlerted, RoomUnit, why, n, RoomEventPos, RoomEventPos);
        }







        private void PickAlarmRunner()
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                PickAlarmRunnerBase();
                return;
            }
            PickAlarmRunnerBase();
            NRD.ReportAtStart.After(this);
        }

        private void PickAlarmRunnerBase()
#endif
        {
            if (!AlarmArmed || SiteAlerted || Dummies) { AlarmRunnerId = -1; return; }
            int[] field = AlarmFieldShared();
            Unit cur = AlarmRunner;
            if (cur != null && MayRunForAlarm(cur, field)) return;
            AlarmRunnerId = -1;
            Unit best = null;
            int bestF = int.MaxValue;
            foreach (Unit u in Units)
            {

                if (u.StunTurns > 0 || u.Panicked || !MayRunForAlarm(u, field)) continue;
                int f = field[Grid.Index(u.Pos)];
                if (f < bestF) { best = u; bestF = f; }
            }
            if (best == null) return;
            AlarmRunnerId = best.Id;
            AlarmRunnerRound = Round;
            Emit(EventType.AlarmRun, best.Id, 0, bestF, best.Pos, Alarm.Cell);
        }





        public const int AlarmRunSafeHit = 30;


        public bool DevAlarmIgnoreDanger;


        private bool MayRunForAlarm(Unit u, int[] field)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                bool outcome = default;
                if (!NRD.AlarmDuty.Allow(this, u, ref outcome)) return outcome;
            }
#endif
            if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Hostile) return false;
            if (AllyAdjacent(u.Pos)) return false;
            int f = field[Grid.Index(u.Pos)];
            if (f < 0) return false;
            return RunIsSafe(u, f);
        }









        private bool RunIsSafe(Unit u, int f)
        {
            if (f == 0 || DevAlarmIgnoreDanger) return true;
            int steps;
            Pos land = AlarmStep(u, out steps);
            return !YouCanHitAt(u, land);
        }


        private bool YouCanHitAt(Unit u, Pos cell)
        {
            Pos keep = u.Pos;
            u.Pos = cell;
            try
            {
                int moveAp = Cfg.ActionPoints - Cfg.CostAttack;
                int moves = moveAp <= 0 ? 0 : Cfg.CostOther <= 0 ? 9 : moveAp / Cfg.CostOther;
                for (int k = 0; k < Units.Count; k++)
                {
                    Unit a = Units[k];
                    if (!a.IsAlly) continue;
                    int budget = moves * MoveCellsOf(a);
                    int[] dist = Grid.Flood(a.Pos, _occupied, budget, null);
                    for (int i = 0; i < dist.Length; i++)
                        if (dist[i] >= 0 && Grid.Adjacent(Grid.At(i), cell)) return true;
                }

                for (int k = 0; k < Units.Count; k++)
                {
                    Unit a = Units[k];
                    if (!a.IsAlly) continue;
                    for (int h = 0; h < a.Hands.Length; h++)
                    {
                        HeldItem held = a.Hands[h];
                        if (held == null || held.Weapon == null || !held.Weapon.IsGun) continue;
                        ShotPreview v = PreviewShotBy(a, h, u);
                        if (v.Visible && v.Chance >= AlarmRunSafeHit) return true;
                    }
                }
                return false;
            }
            finally { u.Pos = keep; }
        }


        private void PlanAlarm(Unit u, HashSet<int> claimed)
        {
            int[] field = AlarmFieldShared();
            if (field[Grid.Index(u.Pos)] == 0 && Round > AlarmRunnerRound)
            {
                u.Intent = new Intent { Kind = IntentKind.AlarmPull, Dest = u.Pos, TargetId = TargetFor(u).Id };
                claimed.Add(Grid.Index(u.Pos));
                return;
            }
            int steps;
            Pos to = AlarmStep(u, out steps);
            u.Intent = new Intent { Kind = IntentKind.AlarmRun, Dest = to, TargetId = TargetFor(u).Id };
            claimed.Add(Grid.Index(to));
        }


        private void ActAlarm(Unit u)
        {
            if (!AlarmArmed) return;
            if (PainBreaks(u)) { Flee(u); return; }
            if (u.Intent.Kind == IntentKind.AlarmPull)
            {
                if (Grid.Adjacent(u.Pos, Alarm.Cell)) RingAlarm(u);
                return;
            }
            int steps;
            Pos to = AlarmStep(u, out steps);
            if (to == u.Pos || WaylayCutNow(u)) return;
            Pos from = u.Pos;
            if (SnipeMidway(u, ref from, FloodPath(from, to, steps), ref steps)) return;
            if (KnifeMidway(u, ref from, to, steps, ref steps)) return;
            u.Pos = to;
            u.Facing = DirUtil.Toward(from, to, u.Facing);
            if (from != to) Emit(EventType.Moved, u.Id, 0, steps, from, to);
        }


        private void RingAlarm(Unit u)
        {
            Alarm.State = AlarmState.Rung;
            AlarmRungHere = true;
            AlarmRunnerId = -1;
            u.Facing = DirUtil.Toward(u.Pos, Alarm.Cell, u.Facing);
            Emit(EventType.AlarmRung, u.Id, 0, 0, u.Pos, Alarm.Cell);
            foreach (Unit o in Units)
            {
                if (o.IsAlly || o.Down || o.Pest) continue;
                if (o.Mood != Mood.Hostile) BecomeHostile(o);
                else o.Facing = DirUtil.Toward(o.Pos, TargetFor(o).Pos, o.Facing);
            }
            SpawnReinforcements(ReinforcementsHere);
        }


        public int ReinforcementsHere { get { return Core ? Cfg.AlarmReinforcementsCore : Cfg.AlarmReinforcements; } }






        private void SpawnReinforcements(int count)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.DistrictAlarm.Allow(this, count)) return;
#endif
            SpawnArrivals(count, c => Local(_nextId++, c));
        }




        private int SpawnArrivals(int count, Func<Pos, Unit> make, bool alarm = true, bool emit = true)
        {
            int placed = 0;
            if (count <= 0) return 0;
            Func<Pos, bool> wall = p => ClosedDoorAt(p) || AlarmBlocks(p);
            int[] fromYou = FloodFromAllies(wall);
            int[] fromExit = HasExit ? Grid.Flood(Exit, wall, 9999, null) : null;
            var cands = new List<int>();
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos c = Grid.At(i);
                if (!Grid.Walkable(c) || IsOccupied(c) || BodyAt(c) != null || c == Entry) continue;
                if (fromYou[i] < 2) continue;
                if (HasExit ? fromExit[i] < 0 : !EdgeCell(c)) continue;
                cands.Add(i);
            }
            if (HasExit) cands.Sort((a, b) => fromExit[a] != fromExit[b] ? fromExit[a].CompareTo(fromExit[b]) : a.CompareTo(b));
            else cands.Sort((a, b) =>
            {
                int da = AllyRange(Grid.At(a)), db = AllyRange(Grid.At(b));
                return da != db ? db.CompareTo(da) : a.CompareTo(b);
            });
            var picked = new List<Pos>();
            for (int pass = 0; pass < 2 && picked.Count < count; pass++)
                foreach (int i in cands)
                {
                    if (picked.Count >= count) break;
                    Pos c = Grid.At(i);
                    if (IsOccupied(c)) continue;
                    if (pass == 0 && Crowded(c, false)) continue;
                    Unit u = make(c);
                    u.Mood = Mood.Hostile;
                    u.Facing = DirUtil.Toward(c, TargetFor(u).Pos, u.Facing);
                    Toughen(u);
                    Units.Add(u);
                    picked.Add(c);
                    placed++;
                    if (alarm) AlarmArrivals++;
                    if (emit) Emit(EventType.Reinforced, u.Id, 0, 0, c, c);
                }
            return placed;
        }


        private bool EdgeCell(Pos c)
        {
            foreach (Pos s in new[] { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) })
            {
                Pos q = c + s;
                if (!Grid.InBounds(q)) return true;
                Terrain t = Grid.Get(q);
                if (t == Terrain.FullCover || t == Terrain.Void) return true;
            }
            return false;
        }







        private bool DoCutAlarm(Unit actor, bool dry, out string why)
        {
            why = null;
            if (!AlarmArmed) { why = "target"; return false; }
            if (!HasWireCutter) { why = "tool"; return false; }
            if (!Grid.Adjacent(actor.Pos, Alarm.Cell)) { why = "reach"; return false; }
            if (!NeedAp(Cfg.AlarmCutCost * Cfg.CostOther, out why)) return false;
            if (dry) return true;
            actor.AP -= Cfg.AlarmCutCost * Cfg.CostOther;
            actor.Facing = DirUtil.Toward(actor.Pos, Alarm.Cell, actor.Facing);
            Alarm.State = AlarmState.Cut;
            Unit runner = AlarmRunner;
            if (runner != null && (runner.Intent.Kind == IntentKind.AlarmRun || runner.Intent.Kind == IntentKind.AlarmPull)) runner.Intent = new Intent();
            AlarmRunnerId = -1;
            Emit(EventType.AlarmCut, actor.Id, 0, 0, actor.Pos, Alarm.Cell);
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (u.Mood != Mood.Pacified && u.Mood != Mood.Waiting && u.Mood != Mood.Challenging) continue;
                if (!Sees(u, actor.Pos, u.Mood != Mood.Pacified)) continue;
                Emit(EventType.AlarmCutSeen, u.Id, actor.Id, 0, u.Pos, actor.Pos);
                BecomeHostile(u);
            }
            return true;
        }


        public bool CanCutAlarm(out string why) { return CanApply(BattleAction.CutAlarm(), out why); }
    }
}
