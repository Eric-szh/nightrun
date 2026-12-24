using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class LedgerSpawn
    {
        public int Room;
        public Pos Cell;
        public Dir Side;
        public bool Warned;
        public LedgerSpawn Clone() { return (LedgerSpawn)MemberwiseClone(); }
    }





    public static class Ledger
    {
        public const char BossChar = 'Q';

        public static bool IsLedger(string[] map)
        {
            if (map == null) return false;
            foreach (string r in map) if (r.IndexOf(BossChar) >= 0) return true;
            return false;
        }

        public static bool IsLedger(RoomLayout l) { return l != null && IsLedger(l.Map); }

        private static int CellW(int w) { return (w - 2) / 3; }
        private static int CellH(int h) { return (h - 2) / 3; }


        public static int RoomOf(int w, int h, Pos p)
        {
            int cw = CellW(w), ch = CellH(h);
            if (cw <= 0 || ch <= 0 || p.X < 0 || p.Y < 0 || p.X >= w || p.Y >= h) return -1;
            if (p.X % (cw + 1) >= cw || p.Y % (ch + 1) >= ch) return -1;
            int col = p.X / (cw + 1), row = p.Y / (ch + 1);
            if (col > 2 || row > 2) return -1;
            return row * 3 + col;
        }


        public static void RoomRect(int w, int h, int room, out int x0, out int y0, out int cw, out int ch)
        {
            cw = CellW(w); ch = CellH(h);
            x0 = (room % 3) * (cw + 1); y0 = (room / 3) * (ch + 1);
        }




        public static bool SpawnCell(int w, int h, int room, out Pos cell, out Dir side)
        {
            cell = new Pos(0, 0); side = Dir.Left;
            if (room < 0 || room > 8 || room == 4) return false;
            int x0, y0, cw, ch;
            RoomRect(w, h, room, out x0, out y0, out cw, out ch);
            int col = room % 3, row = room / 3;
            if (col == 0) { cell = new Pos(x0, y0 + ch / 2); side = Dir.Left; }
            else if (col == 2) { cell = new Pos(x0 + cw - 1, y0 + ch / 2); side = Dir.Right; }
            else if (row == 0) { cell = new Pos(x0 + cw / 2, y0); side = Dir.Up; }
            else { cell = new Pos(x0 + cw / 2, y0 + ch - 1); side = Dir.Down; }
            return true;
        }


        public static bool Find(string[] map, char ch, out Pos p)
        {
            p = new Pos(0, 0);
            for (int y = 0; y < map.Length; y++)
            {
                int x = map[y].IndexOf(ch);
                if (x >= 0) { p = new Pos(x, y); return true; }
            }
            return false;
        }


        public static List<int> SpawnCandidates(string[] map)
        {
            var list = new List<int>();
            if (!IsLedger(map)) return list;
            int w = map[0].Length, h = map.Length;
            Pos entry, boss;
            int er = Find(map, 'P', out entry) ? RoomOf(w, h, entry) : -1;
            int br = Find(map, BossChar, out boss) ? RoomOf(w, h, boss) : -1;
            for (int r = 0; r < 9; r++) if (r != 4 && r != er && r != br) list.Add(r);
            return list;
        }


        public static int ShutterCount(string[] map)
        {
            int n = 0;
            foreach (string r in map) foreach (char ch in r) if (ch == Cartel.ShutterChar) n++;
            return n;
        }




        public static void Roll(string[] map, Rng rng, RulesConfig c, out int[] phases, out int[] spawns)
        {
            if (c == null) c = Placements.Default;
            int cycle = Math.Max(1, c.ShutterOpenRounds + c.ShutterClosedRounds);
            phases = new int[ShutterCount(map)];
            for (int i = 0; i < phases.Length; i++) phases[i] = rng.Next(cycle);
            List<int> cand = SpawnCandidates(map);
            int k = Math.Min(Math.Max(0, c.LedgerSpawnPoints), cand.Count);
            spawns = new int[k];
            for (int i = 0; i < k; i++)
            {
                int j = i + rng.Next(cand.Count - i);
                int t = cand[i]; cand[i] = cand[j]; cand[j] = t;
                spawns[i] = cand[i];
            }
        }


        public static bool PillboxItem(ItemKind k)
        {
            return k == ItemKind.RedBeer || k == ItemKind.Nudka || k == ItemKind.DreamDust || k == ItemKind.Oxymo || k == ItemKind.FantaPill || k == ItemKind.Nomore;
        }
    }













    public sealed partial class Battle
    {

        public bool LedgerRoom;

        public readonly List<LedgerSpawn> LedgerSpawns = new List<LedgerSpawn>();

        public int LedgerSpawned;

        public int LeverFlipRound;
        private bool _ledgerOpen;


        public bool LedgerOpen { get { return _ledgerOpen; } }


        public Unit LedgerBoss
        {
            get { foreach (Unit u in Units) if (!u.IsAlly && u.LedgerBoss) return u; return null; }
        }

        private int LedgerCycleLen { get { return Math.Max(1, Cfg.ShutterOpenRounds + Cfg.ShutterClosedRounds); } }


        public bool Scheduled(Door d, int round, int shift = 0)
        {
            int cycle = LedgerCycleLen;
            int k = ((Math.Max(1, round) - 1 + d.Phase + shift) % cycle + cycle) % cycle;
            return k < Cfg.ShutterOpenRounds;
        }




        public int PendingFlipRound
        {
            get
            {
                if (!LedgerRoom || _ledgerOpen) return 0;
                if (LeverFlipRound >= Round && LeverFlipRound > 0) return LeverFlipRound;
                Unit b = LedgerBoss;
                if (b != null && !b.Down && b.StunTurns == 0 && !PainStuck(b) && b.Intent.Kind == IntentKind.Lever) return Round + 1;
                return 0;
            }
        }







        private int[] PathToYou(Unit u, Pos playerAt)
        {
            int[] toYou = Grid.Flood(playerAt, q => ClosedDoorAt(q) || AlarmBlocks(q), 9999, null);
            if (LedgerRoom && Difficulty != RunDifficulty.Normal && toYou[Grid.Index(u.Pos)] < 0)
                toYou = Grid.Flood(playerAt, q => AlarmBlocks(q), 9999, null);
            return toYou;
        }

        private static bool BossCanCommand(Unit b) { return b != null && !b.Down && b.StunTurns == 0; }

        private bool Soldier(Unit s) { return !s.IsAlly && !s.Down && !s.Panicked && !s.LedgerBoss && IsCartel(s.Kind) && s.Mood == Mood.Hostile; }

        private bool PushUsable(Unit u)
        {
            if (!LedgerRoom || u == null || !u.LedgerBoss) return false;
            foreach (Unit s in Units) if (Soldier(s)) return true;
            return false;
        }


        public int LedgerPushBonus(Unit u)
        {
            if (!LedgerRoom || u == null || u.IsAlly || u.LedgerBoss || !IsCartel(u.Kind)) return 0;
            Unit b = LedgerBoss;
            return BossCanCommand(b) && b.Intent.Kind == IntentKind.Push && !PainStuck(b) ? Cfg.LedgerPushCells : 0;
        }





        private Door CommandDoor(Unit boss)
        {
            if (!LedgerRoom || _ledgerOpen || boss == null || !boss.LedgerBoss || (LeverFlipRound > 0 && LeverFlipRound >= Round)) return null;
            var votes = new Dictionary<int, int>();
            Door best = null;
            int bestVotes = 0, bestDist = int.MaxValue;
            foreach (Unit s in Units)
            {
                if (!Soldier(s)) continue;
                int[] to = Grid.Flood(TargetFor(s).Pos, q => AlarmBlocks(q), 9999, null);
                Pos at = s.Pos;
                while (to[Grid.Index(at)] > 0)
                {
                    Pos next = at;
                    foreach (Pos st in Grid.Steps)
                    {
                        Pos n = at + st;
                        if (Grid.InBounds(n) && to[Grid.Index(n)] >= 0 && to[Grid.Index(n)] < to[Grid.Index(next)]) next = n;
                    }
                    if (next == at) break;
                    at = next;
                    Door d = null;
                    foreach (Door x in Doors) if (x.Pos == at && x.Beat && !x.Open) d = x;
                    if (d == null) continue;
                    if (DoorBusy(d)) break;
                    int v; votes.TryGetValue(d.Id, out v); votes[d.Id] = ++v;
                    int dist = to[Grid.Index(d.Pos)];
                    if (v > bestVotes || (v == bestVotes && dist < bestDist)) { best = d; bestVotes = v; bestDist = dist; }
                    break;
                }
            }
            return best;
        }


        public Door OrderedDoor
        {
            get
            {
                if (!LedgerRoom || _ledgerOpen) return null;
                Unit b = LedgerBoss;
                if (!BossCanCommand(b) || b.Intent.Kind != IntentKind.OpenDoor || PainStuck(b)) return null;
                foreach (Door d in Doors) if (d.Pos == b.Intent.Dest && d.Beat && !d.Pried) return d;
                return null;
            }
        }


        internal void LedgerOrderedOpen()
        {
            Door d = OrderedDoor;
            if (d == null) return;
            int cycle = LedgerCycleLen;
            d.Phase = ((1 - Round) % cycle + cycle) % cycle;
            d.Open = true;
            Emit(EventType.DoorOrdered, LedgerBoss.Id, d.Id, 0, d.Pos, d.Pos);
        }






        public bool[] ShutterBeat(Door d, int count = 4)
        {
            var b = new bool[Math.Max(0, count)];
            if (b.Length == 0 || d == null) return b;
            if (d == OrderedDoor)
            {
                for (int i = 0; i < b.Length; i++) b[i] = i % LedgerCycleLen < Cfg.ShutterOpenRounds;
                return b;
            }
            bool moves = d.Beat && !d.Pried && !_ledgerOpen;
            int flipAt = moves && !DoorBusy(d) ? PendingFlipRound : 0;
            b[0] = flipAt == Round ? !d.Open : d.Open;
            for (int i = 1; i < b.Length; i++)
            {
                if (!moves) { b[i] = d.Open; continue; }
                int r = Round + i;
                b[i] = Scheduled(d, r, flipAt > 0 && r >= flipAt ? Cfg.ShutterOpenRounds : 0);
            }
            return b;
        }


        private bool DoorBusy(Door d) { return UnitAt(d.Pos) != null || BodyAt(d.Pos) != null; }




        private void AddLedgerBoss(Pos p, string siteId)
        {
            int id = _nextId++;
            Unit u = Cartel.Soldier(id, p, Cfg, true, _rng, GunSeedFor(id), Firepower, guns: Guns);
            u.LedgerBoss = true;
            u.Hp = u.MaxHp = BossHp(Cfg.LedgerBossHp, siteId, Ledger.BossChar);
            Units.Add(u);
        }





        private static void LedgerTarget(Unit u)
        {
            u.Identity = Identity.Target;
            u.Attitude = Attitude.Hostile;
        }


        private void LedgerAfterMap(RoomSetup setup, ulong seed)
        {
            LedgerRoom = false;
            foreach (Unit u in Units) if (u.LedgerBoss) LedgerRoom = true;
            if (!LedgerRoom) return;
            int[] phases = setup.ShutterPhases, spawns = setup.LedgerSpawns;
            if (phases == null || spawns == null)
            {
                int[] p2, s2;
                Ledger.Roll(setup.Map, new Rng(Placements.Mix(seed, 0x4C45444745UL)), Cfg, out p2, out s2);
                if (phases == null) phases = p2;
                if (spawns == null) spawns = s2;
            }
            int k = 0;
            foreach (Door d in Doors)
            {
                if (!d.Shutter) continue;
                d.Beat = true;
                d.Phase = k < phases.Length ? Math.Max(0, phases[k]) % LedgerCycleLen : 0;
                d.Open = Scheduled(d, 1);
                k++;
            }
            if (setup.BudgetGuns == null) LedgerTrimNormal();
            foreach (int room in spawns)
            {
                if (Difficulty == RunDifficulty.Normal) break;

                Pos cell; Dir side;
                if (Ledger.SpawnCell(Grid.W, Grid.H, room, out cell, out side)) LedgerSpawns.Add(new LedgerSpawn { Room = room, Cell = cell, Side = side });
            }
            foreach (Unit u in Units)
            {
                if (u.IsAlly || !IsCartel(u.Kind)) continue;
                LedgerTarget(u);
                u.Mood = Mood.Hostile;
                u.Facing = DirUtil.Toward(u.Pos, TargetFor(u).Pos, u.Facing);
            }
        }


        private void LedgerRecreate(RoomMemory mem)
        {
            if (!LedgerRoom || mem == null) return;
            LedgerSpawned = Math.Max(0, mem.LedgerSpawned);
            for (int i = 0; i < LedgerSpawned; i++)
            {
                int id = _nextId;
                int at;
                Pos p = mem.LedgerPos != null && mem.LedgerPos.TryGetValue(id, out at) ? Grid.At(at) : LedgerSpawns.Count > 0 ? LedgerSpawns[i % LedgerSpawns.Count].Cell : Entry;
                MakeSpawn(i, p);
            }
        }


        private void LedgerStart(RoomMemory mem)
        {
            if (!LedgerRoom) return;
            if (mem != null && mem.ShutterPhases != null)
            {
                foreach (Door d in Doors)
                {
                    if (!d.Beat) continue;
                    if (d.Id < mem.ShutterPhases.Length) d.Phase = mem.ShutterPhases[d.Id];
                    d.Pried = mem.PriedShutters != null && mem.PriedShutters.Contains(d.Id);
                    d.Open = d.Pried || (mem.OpenShutters != null && mem.OpenShutters.Contains(d.Id));
                }
                LeverFlipRound = Math.Max(0, mem.LeverFlip);
            }
            if (LedgerBoss == null) LedgerOpenAll(false);
        }

        private void LedgerRemember(RoomMemory m)
        {
            if (!LedgerRoom) return;
            int cycle = LedgerCycleLen, shift = Math.Max(0, Round - 1);
            m.ShutterPhases = new int[Doors.Count];
            foreach (Door d in Doors) m.ShutterPhases[d.Id] = ((d.Phase + shift) % cycle + cycle) % cycle;
            foreach (Door d in Doors) if (d.Pried) m.PriedShutters.Add(d.Id);
            m.LedgerSpawned = LedgerSpawned;
            foreach (Unit u in Units)
                if (!u.IsAlly && !u.Down && u.Id > _mapUnits && IsCartel(u.Kind) && u.Body == BodyState.Up) m.LedgerPos[u.Id] = Grid.Index(u.Pos);
            m.LeverFlip = LeverFlipRound >= Round && LeverFlipRound > 0 ? LeverFlipRound - Round + 1 : 0;
        }

        private void LedgerCopy(Battle o)
        {
            LedgerRoom = o.LedgerRoom;
            for (int i = 0; i < o.LedgerSpawns.Count; i++) LedgerSpawns.Add(o.LedgerSpawns[i].Clone());
            LedgerSpawned = o.LedgerSpawned;
            LeverFlipRound = o.LeverFlipRound;
            _ledgerOpen = o._ledgerOpen;
        }




        internal void LedgerCycle()
        {
            if (!LedgerRoom || _ledgerOpen) return;
            int n = 0, held = 0;
            foreach (Door d in Doors)
            {
                if (!d.Beat || d.Pried) continue;
                bool want = Scheduled(d, Round + 1);
                if (want == d.Open) continue;
                if (!want && DoorBusy(d)) { held++; continue; }
                d.Open = want;
                n++;
            }
            if (n > 0 || held > 0) Emit(EventType.ShuttersCycled, RoomUnit, held, n, RoomEventPos, RoomEventPos);
        }


        private bool LeverUsable(Unit u)
        {
            if (!LedgerRoom || _ledgerOpen || u == null || !u.LedgerBoss) return false;
            if (LeverFlipRound > 0 && LeverFlipRound >= Round) return false;
            foreach (Door d in Doors) if (d.Beat && !d.Pried) return true;
            return false;
        }


        private void ActLever(Unit u)
        {
            u.Facing = DirUtil.Toward(u.Pos, TargetFor(u).Pos, u.Facing);
            if (!LedgerRoom || _ledgerOpen) return;
            LeverFlipRound = Round + 1;
            Emit(EventType.LeverPulled, u.Id, 0, LeverFlipRound, u.Pos, u.Pos);
        }


        internal void LedgerFlip()
        {
            if (!LedgerRoom || _ledgerOpen || LeverFlipRound <= 0 || LeverFlipRound != Round) return;
            LeverFlipRound = 0;
            int n = 0, held = 0, cycle = LedgerCycleLen;
            foreach (Door d in Doors)
            {
                if (!d.Beat || d.Pried) continue;
                if (DoorBusy(d)) { held++; continue; }
                d.Open = !d.Open;
                d.Phase = (d.Phase + Cfg.ShutterOpenRounds) % cycle;
                n++;
            }
            Unit b = LedgerBoss;
            Emit(EventType.ShuttersFlipped, b != null ? b.Id : 0, held, n, RoomEventPos, RoomEventPos);
        }


        private void LedgerBossFall()
        {
            if (!LedgerRoom || _ledgerOpen) return;
            Unit b = LedgerBoss;
            if (b != null && !b.Down) return;
            LedgerOpenAll(true);
        }

        private void LedgerOpenAll(bool emit)
        {
            _ledgerOpen = true;
            LeverFlipRound = 0;
            int n = 0;
            foreach (Door d in Doors) if (d.Shutter && !d.Open) { d.Open = true; n++; }
            foreach (LedgerSpawn s in LedgerSpawns) s.Warned = false;
            if (emit) Emit(EventType.LedgerOpened, RoomUnit, 0, n, RoomEventPos, RoomEventPos);
        }




        public int LedgerSoldiers
        {
            get
            {
                int n = 0;
                foreach (Unit u in Units) if (!u.IsAlly && !u.Down && !u.LedgerBoss && IsCartel(u.Kind)) n++;
                return n;
            }
        }


        public bool SpawnWarned(int index) { return index >= 0 && index < LedgerSpawns.Count && LedgerSpawns[index].Warned; }





        internal void LedgerSpawnTick()
        {
            if (!LedgerRoom || _ledgerOpen || LedgerSpawns.Count == 0) return;
            for (int i = 0; i < LedgerSpawns.Count; i++)
            {
                LedgerSpawn sp = LedgerSpawns[i];
                if (!sp.Warned) continue;
                sp.Warned = false;
                if (LedgerSoldiers >= Cfg.LedgerSpawnCap || LedgerSpawned >= Cfg.LedgerSpawnMax) continue;
                Pos at;
                if (!SpawnSpot(sp, out at)) continue;
                Unit s = MakeSpawn(LedgerSpawned, at);
                LedgerSpawned++;
                Emit(EventType.LedgerSpawned, s.Id, i, LedgerSpawned, at, at);
                if (IsOver) return;
            }
            int next = Round + 1, first = Math.Max(1, Cfg.LedgerSpawnFirst), every = Math.Max(1, Cfg.LedgerSpawnEvery);
            if (next < first || (next - first) % every != 0) return;
            if (LedgerSpawned >= Cfg.LedgerSpawnMax || LedgerSoldiers >= Cfg.LedgerSpawnCap) return;
            int idx = ((next - first) / every) % LedgerSpawns.Count;
            LedgerSpawns[idx].Warned = true;
            Emit(EventType.LedgerSpawnWarn, RoomUnit, idx, next, LedgerSpawns[idx].Cell, LedgerSpawns[idx].Cell);
        }


        private bool SpawnSpot(LedgerSpawn sp, out Pos at)
        {
            at = sp.Cell;
            int x0, y0, cw, ch;
            Ledger.RoomRect(Grid.W, Grid.H, sp.Room, out x0, out y0, out cw, out ch);
            int best = int.MaxValue;
            bool found = false;
            for (int y = y0; y < y0 + ch; y++)
                for (int x = x0; x < x0 + cw; x++)
                {
                    Pos q = new Pos(x, y);
                    if (!Grid.Walkable(q) || IsOccupied(q) || BodyAt(q) != null || TrapAt(q) != null) continue;
                    int dist = Math.Abs(q.X - sp.Cell.X) + Math.Abs(q.Y - sp.Cell.Y);
                    if (dist < best) { best = dist; at = q; found = true; }
                }
            return found;
        }


        private Unit MakeSpawn(int index, Pos at)
        {
            int id = _nextId++;
            bool gun = index % 2 == 1;
            Unit s = Cartel.Soldier(id, at, Cfg, gun, _rng, GunSeedFor(id), Firepower, guns: Guns);
            RollUnderGrenade(s);
            SoilGuns(s);
            LedgerTarget(s);
            s.Mood = Mood.Hostile;
            s.Facing = DirUtil.Toward(at, TargetFor(s).Pos, s.Facing);
            Toughen(s);
            Units.Add(s);
            return s;
        }




        internal bool PillboxFree(Unit by, ItemKind k)
        {
            if (!UtilFx(by).PillboxFree || !Ledger.PillboxItem(k)) return false;
            return by.PillboxRound != Round || by.PillboxUses < Math.Max(0, Cfg.PillboxPerTurn);
        }
        public bool PillboxFree(ItemKind k) { return PillboxFree(Player, k); }


        public int SubstanceCostOf(ItemKind k) { return PillboxFree(k) ? 0 : Priced(Player, Stat.Ap, Ways.PayDrug, Cfg.SubstanceCost); }


        public int DependMul { get { return Dependence.Mul(Player.Passives, Cfg); } }

        private void PillboxKick(Unit p)
        {
            if (p.PillboxRound != Round) { p.PillboxRound = Round; p.PillboxUses = 0; }
            p.PillboxUses++;
            ApLedger.Adjust(this, p, 0, StaminaCapOf(p) - p.Stamina, 0, ApWhy.Pillbox);
            Emit(EventType.PillboxKick, p.Id, 0, p.Stamina, p.Pos, p.Pos);
        }



        private void VisitLedgerCore(RecVisitor v)
        {
            LedgerRoom = v.B("LedgerRoom", LedgerRoom);
            LedgerSpawned = v.I("LedgerSpawned", LedgerSpawned);
            LeverFlipRound = v.I("LeverFlipRound", LeverFlipRound);
            _ledgerOpen = v.B("_ledgerOpen", _ledgerOpen);
        }

        private void VisitLedgerMap(RecVisitor v)
        {
            if (v.Reading || LedgerSpawns.Count > 0) v.LO("LedgerSpawns", LedgerSpawns, VisitSpawn);
        }

        private static void VisitSpawn(RecVisitor v, LedgerSpawn s)
        {
            s.Room = v.I("Room", s.Room);
            s.Cell = v.P("Cell", s.Cell);
            s.Side = (Dir)v.I("Side", (int)s.Side);
            s.Warned = v.B("Warned", s.Warned);
        }
    }
}
