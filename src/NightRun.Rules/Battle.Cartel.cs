using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum MachineKind { HeatingPlate = 0, Evaporator = 1, Finisher = 2 }





    public sealed class Machine
    {
        public int Id;
        public Pos Pos;
        public MachineKind Kind;
        public int Phase;
        public Machine Clone() { return (Machine)MemberwiseClone(); }
    }





    public sealed class ShutterSwitch
    {
        public int Id;
        public Pos Pos;
        public int[] Doors;
        public ShutterSwitch Clone() { var s = (ShutterSwitch)MemberwiseClone(); s.Doors = Doors == null ? null : (int[])Doors.Clone(); return s; }
    }





    public static class Cartel
    {
        public const char MeleeChar = 'y', GunChar = 'q', ShutterChar = 'Z', SwitchChar = 'S';


        public static bool IsMachineChar(char ch) { return ch == '1' || ch == '2' || ch == '3'; }


        public static int MachineCount(RoomLayout l)
        {
            int n = 0;
            if (l == null || l.Map == null) return 0;
            foreach (string row in l.Map) foreach (char ch in row) if (IsMachineChar(ch)) n++;
            return n;
        }





        public static int[] RollPhases(RoomLayout l, ulong placeSeed, RulesConfig c)
        {
            int n = MachineCount(l);
            if (n == 0) return null;
            if (c == null) c = Placements.Default;
            int cycle = Math.Max(1, c.MachineRoarRounds + c.MachineQuietRounds);
            var rng = new Rng(Placements.Mix(placeSeed, 0x4D414348494EUL));
            var p = new int[n];
            for (int i = 0; i < n; i++) p[i] = rng.Next(cycle);
            return p;
        }


        public static void AssignPhases(Route r, RulesConfig c)
        {
            if (r == null) return;
            foreach (RouteNode n in r.Nodes) n.MachinePhases = n.Layout == null ? null : RollPhases(n.Layout, n.PlaceSeed, c);
        }





        public static void Setup(Route r, RouteNode node, RoomSetup s, RulesConfig c = null)
        {
            if (s == null) return;
            if (c == null) c = Placements.Default;
            if (node != null && node.Layout != null) s.Switches = node.Layout.Switches;
            if (node != null) s.MachinePhases = node.MachinePhases;
            s.CartelGiftsLeft = r != null && r.SiteId == Sites.CartelId ? Math.Max(0, c.CartelGiftsPerTrip - r.CartelGifts) : -1;
            s.TonightHigh = r != null && r.SiteId == Sites.CartelId && r.Tonight == TonightKind.Testing && (node == null || !node.Boss);
            s.CartelReport = r != null && r.SiteId == Sites.CartelId && !r.AlarmRaised && ReportRoom(node);
            if (node != null) { s.ShutterPhases = node.ShutterPhases; s.LedgerSpawns = node.LedgerSpawns; }
            if (node != null && node.PlaceSeed != 0) s.GunSeed = Placements.Mix(node.PlaceSeed, 0x47554E504943UL);
        }





        public static bool ReportRoom(RouteNode n)
        {
            if (n == null || n.Layout == null || n.Layout.Dummies) return false;
            return n.Boss || n.Kind == RoomKind.Clear || n.Kind == RoomKind.Fetch || n.Kind == RoomKind.Sneak;
        }


        public static void AfterRoom(Route r, Battle b)
        {
            if (r == null || b == null) return;
            r.CartelGifts += Math.Max(0, b.CartelGiftsGiven);
        }








        public static Unit Soldier(int id, Pos pos, RulesConfig c, bool gun, Rng rng, ulong gunSeed = 0, int firepower = 0, WeaponSpec fixedGun = null, string[] fixedMods = null, int tier = 0)
        {
            Unit u = gun ? Enemies.CartelGunman(id, pos, c, rng) : Enemies.CartelMelee(id, pos, c);
            u.Tier = tier;
            if (gun)
            {



                GunPick pick = fixedGun != null && firepower <= 0 ? null
                    : GunPool.For(c).PickUp(c.CartelGunTier, firepower, gunSeed != 0 ? gunSeed : rng.NextU64(), false, fixedGun != null ? GunPool.Score(fixedGun, c) : double.MinValue, true, tier >= 1);
                WeaponSpec w = pick != null ? pick.Weapon : fixedGun ?? Sentinel(c);
                string[] mods = pick != null ? pick.Mods : fixedMods;
                u.GunMods = mods != null && mods.Length > 0 ? mods : null;
                int min = Math.Min(c.GunmanLoadedMin, w.Magazine);
                u.Gun = new HeldItem { Weapon = w, Loaded = min + rng.Next(w.Magazine - min + 1) };
            }
            u.Identity = Identity.Faction;
            u.FactionId = Factions.BlackMarket;
            u.Attitude = Attitude.Territorial;
            u.Mood = Mood.Unaware;
            return u;
        }






        public static WeaponSpec Sentinel(RulesConfig c)
        {
            return Weapons.Gun("glock_receiver", 10, 30, 45, 35, 42, 50, c, 0, 0, 0, new GunTraits { Style = 40 });
        }





        public static bool IsChemical(ItemKind k) { return k == ItemKind.DreamDust || k == ItemKind.FantaPill || k == ItemKind.Caffeine; }
    }










    public sealed partial class Battle
    {

        public readonly List<Machine> Machines = new List<Machine>();

        public readonly List<ShutterSwitch> Switches = new List<ShutterSwitch>();

        public int CartelGiftsLeft = -1;

        public int CartelGiftsGiven;
        private bool _cartelRoom;

        public bool CartelReport;
        private readonly HashSet<int> _reportNoted = new HashSet<int>();







        public List<Unit> Reporters()
        {
            var list = new List<Unit>();
            if (!CartelReport) return list;
            bool atEntry = AllyAt(Entry);
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Panicked || u.Pest || !IsCartel(u.Kind)) continue;
                if (u.Mood == Mood.Hostile || (u.Mood == Mood.Challenging && !atEntry)) list.Add(u);
            }
            return list;
        }


        public bool IsReporter(Unit u)
        {
            if (!CartelReport || u == null || u.IsAlly || u.Down || u.Panicked || u.Pest || !IsCartel(u.Kind)) return false;
            return u.Mood == Mood.Hostile || (u.Mood == Mood.Challenging && !AllyAt(Entry));
        }


        private void NoteReporters()
        {
            if (!CartelReport) return;
            foreach (Unit u in Reporters())
                if (_reportNoted.Add(u.Id)) Emit(EventType.CartelWatching, u.Id, 0, 0, u.Pos, u.Pos);
        }




        private bool CartelCell(char ch, Pos p, string[] budgetGuns)
        {
            switch (ch)
            {
                case Cartel.MeleeChar: Units.Add(Cartel.Soldier(_nextId++, p, Cfg, false, _rng)); _cartelRoom = true; return true;
                case Cartel.GunChar:
                    {
                        int id = _nextId++;
                        string[] mods;
                        WeaponSpec budgetGun = RoomBudget.GunAt(budgetGuns, p, Cfg, out mods);
                        Units.Add(Cartel.Soldier(id, p, Cfg, true, _rng, GunSeedFor(id), Firepower, budgetGun, mods));
                        _cartelRoom = true;
                        return true;
                    }
                case Ledger.BossChar: AddLedgerBoss(p); _cartelRoom = true; return true;
                case '1': case '2': case '3':
                    Grid.Set(p, Terrain.HalfCover);
                    Machines.Add(new Machine { Id = Machines.Count, Pos = p, Kind = (MachineKind)(ch - '1') });
                    return true;
                case Cartel.ShutterChar: Doors.Add(new Door { Id = Doors.Count, Pos = p, Shutter = true }); return true;
                case Cartel.SwitchChar:
                    Grid.Set(p, Terrain.HalfCover);

                    Switches.Add(new ShutterSwitch { Id = Switches.Count, Pos = p });
                    return true;
            }
            return false;
        }


        private void CartelAfterMap(RoomSetup setup)
        {
            for (int i = 0; i < Machines.Count; i++)
                Machines[i].Phase = setup.MachinePhases != null && i < setup.MachinePhases.Length ? Math.Max(0, setup.MachinePhases[i]) : 0;
            foreach (ShutterSwitch s in Switches)
            {
                var list = new List<int>();
                int[] row = null;
                if (setup.Switches != null)
                    foreach (int[] r in setup.Switches) if (r != null && r.Length >= 2 && r[0] == s.Pos.X && r[1] == s.Pos.Y) { row = r; break; }
                foreach (Door d in Doors)
                {
                    if (!d.Shutter) continue;
                    bool mine = row == null;
                    if (row != null) for (int k = 2; k + 1 < row.Length; k += 2) if (row[k] == d.Pos.X && row[k + 1] == d.Pos.Y) mine = true;
                    if (!mine) continue;
                    list.Add(d.Id);
                    if (d.Switch < 0) d.Switch = s.Id;
                }
                s.Doors = list.ToArray();
            }
            CartelGiftsLeft = setup.CartelGiftsLeft;
            CartelReport = setup.CartelReport;
        }


        private void ApplyTonightHigh(bool high)
        {
            if (!high) return;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || !IsCartel(u.Kind)) continue;
                u.VisionCells = Math.Max(1, u.VisionCells - Cfg.TonightHighVisionLoss);
                u.FeelsPain = false;
                int add = IsGrunt(u) ? u.MaxHp : Cfg.TonightHighHp;
                u.MaxHp += add;
                u.Hp += add;
            }
        }


        private void CartelStart(RoomMemory mem)
        {
            if (mem == null || mem.OpenShutters == null) return;
            foreach (Door d in Doors) if (d.Shutter && mem.OpenShutters.Contains(d.Id)) d.Open = true;
        }

        private void CartelRemember(RoomMemory m)
        {
            foreach (Door d in Doors) if (d.Shutter && d.Open) m.OpenShutters.Add(d.Id);
        }

        private void CartelCopy(Battle o)
        {
            for (int i = 0; i < o.Machines.Count; i++) Machines.Add(o.Machines[i].Clone());
            for (int i = 0; i < o.Switches.Count; i++) Switches.Add(o.Switches[i].Clone());
            CartelGiftsLeft = o.CartelGiftsLeft;
            CartelGiftsGiven = o.CartelGiftsGiven;
            _cartelRoom = o._cartelRoom;
            CartelReport = o.CartelReport;
            _reportNoted.UnionWith(o._reportNoted);
        }




        public bool Roaring(Machine m, int round)
        {
            int cycle = Math.Max(1, Cfg.MachineRoarRounds + Cfg.MachineQuietRounds);
            int k = ((Math.Max(1, round) - 1 + m.Phase) % cycle + cycle) % cycle;
            return k < Cfg.MachineRoarRounds;
        }


        public bool[] MachineBeat(Machine m, int count = 4)
        {
            var b = new bool[Math.Max(0, count)];
            for (int i = 0; i < b.Length; i++) b[i] = Roaring(m, Round + i);
            return b;
        }


        public bool InHood(Pos p) { return InHood(p, Round); }

        public bool InHood(Pos p, int round)
        {
            for (int i = 0; i < Machines.Count; i++)
                if (Roaring(Machines[i], round) && Grid.Within(Machines[i].Pos, p, Cfg.MachineHoodRadius)) return true;
            return false;
        }


        public List<Pos> HoodCells()
        {
            var list = new List<Pos>();
            if (Machines.Count == 0) return list;
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos p = Grid.At(i);
                Terrain t = Grid.Get(p);
                if (t == Terrain.FullCover || t == Terrain.Void) continue;
                if (InHood(p)) list.Add(p);
            }
            return list;
        }





        public int HoodRadius(Pos source, int radius)
        {
            if (radius <= 0 || radius >= 99 || Machines.Count == 0 || !InHood(source)) return radius;
            return Math.Max(0, radius - Cfg.MachineHoodNoiseCut);
        }




        public bool SwitchOn(ShutterSwitch s)
        {
            if (s == null || s.Doors == null || s.Doors.Length == 0) return false;
            foreach (int id in s.Doors) if (!Doors[id].Open) return false;
            return true;
        }



        private bool DoPressSwitch(Unit actor, int id, bool dry, out string why)
        {
            why = null;
            ShutterSwitch s = id >= 0 && id < Switches.Count ? Switches[id] : null;
            if (s == null) { why = "target"; return false; }
            if (SwitchOn(s)) { why = "open"; return false; }
            if (!Grid.Adjacent(actor.Pos, s.Pos)) { why = "reach"; return false; }
            if (!NeedAp(Cfg.ShutterSwitchCost * Cfg.CostOther, out why)) return false;
            if (dry) return true;
            actor.AP -= Cfg.ShutterSwitchCost * Cfg.CostOther;
            actor.Facing = DirUtil.Toward(actor.Pos, s.Pos, actor.Facing);
            var raised = new List<Pos>();
            foreach (int d in s.Doors) if (!Doors[d].Open) { Doors[d].Open = true; raised.Add(Doors[d].Pos); }
            Emit(EventType.ShutterRaised, actor.Id, s.Id, raised.Count, actor.Pos, s.Pos);
            var sources = new List<KeyValuePair<Pos, int>> { new KeyValuePair<Pos, int>(actor.Pos, Cfg.ShutterSwitchRadius) };
            foreach (Pos p in raised) sources.Add(new KeyValuePair<Pos, int>(p, Cfg.ShutterLiftRadius));
            QuietNoises(sources, NoiseKind.Shutter, AlertSource.Switch);
            return true;
        }


        private bool DoPryShutter(Unit actor, Door d, BattleAction a, bool dry, out string why)
        {
            why = null;
            if (d.Open) { why = "target"; return false; }
            if (a.Hand != 1) { why = "shutter"; return false; }
            if (!HasCrowbar) { why = "tool"; return false; }
            if (!Grid.Adjacent(actor.Pos, d.Pos)) { why = "reach"; return false; }
            if (!NeedAp(Cfg.ShutterPryCost * Cfg.CostOther, out why)) return false;
            if (dry) return true;
            actor.AP -= Cfg.ShutterPryCost * Cfg.CostOther;
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            if (_rng.Percent(Cfg.ShutterPryChance))
            {
                d.Open = true;
                d.Pried = true;
                Emit(EventType.Unlocked, actor.Id, d.Id, 1, actor.Pos, d.Pos);
            }
            else Emit(EventType.UnlockFailed, actor.Id, d.Id, 1, actor.Pos, d.Pos);
            QuietNoise(actor.Pos, Cfg.ShutterPryRadius, NoiseKind.Crowbar, AlertSource.Crowbar);
            CaughtStealing(actor);
            return true;
        }


        public int ShutterPryChance { get { return Cfg.ShutterPryChance; } }





        private void QuietNoise(Pos source, int baseRadius, int kind, int alertSource)
        {
            if (!Cfg.Stealth) { Sound(source, baseRadius, kind, AnyoneCalmNear(source), null); return; }
            int radius = HoodRadius(source, baseRadius);
            if (radius <= 0) return;
            if (AnyoneCalmNear(source)) Emit(EventType.Noise, RoomUnit, kind, radius, source, source);
            if (!QuietHeard(source, baseRadius)) return;
            RaiseAlert(RollAlert(Cfg.AlertCrowbarLo, Cfg.AlertCrowbarHi), true, alertSource, 0);
        }


        private void QuietNoises(List<KeyValuePair<Pos, int>> sources, int kind, int alertSource)
        {
            bool heard = false;
            foreach (KeyValuePair<Pos, int> src in sources)
            {
                if (!Cfg.Stealth) { Sound(src.Key, src.Value, kind, AnyoneCalmNear(src.Key), null); continue; }
                int radius = HoodRadius(src.Key, src.Value);
                if (radius <= 0) continue;
                if (AnyoneCalmNear(src.Key)) Emit(EventType.Noise, RoomUnit, kind, radius, src.Key, src.Key);
                if (QuietHeard(src.Key, src.Value)) heard = true;
            }
            if (heard) RaiseAlert(RollAlert(Cfg.AlertCrowbarLo, Cfg.AlertCrowbarHi), true, alertSource, 0);
        }


        public bool QuietHeard(Pos source, int baseRadius)
        {
            if (!AlertShown) return false;
            int radius = HoodRadius(source, baseRadius);
            if (radius <= 0) return false;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Unaware || Dazed(u)) continue;
                if (Hears(source, radius, u.Pos)) return true;
            }
            return false;
        }


        public AlertPreview PreviewSwitchAlert(ShutterSwitch s)
        {
            if (!Cfg.Stealth) return new AlertPreview();
            bool heard = QuietHeard(Player.Pos, Cfg.ShutterSwitchRadius);
            if (!heard && s != null && s.Doors != null)
                foreach (int d in s.Doors) if (!Doors[d].Open && QuietHeard(Doors[d].Pos, Cfg.ShutterLiftRadius)) { heard = true; break; }
            if (!heard) return new AlertPreview();
            return PreviewParts(new List<AlertPart> { new AlertPart { Lo = Cfg.AlertCrowbarLo, Hi = Cfg.AlertCrowbarHi, Source = AlertSource.Switch } });
        }


        public AlertPreview PreviewShutterPryAlert()
        {
            if (!Cfg.Stealth || !QuietHeard(Player.Pos, Cfg.ShutterPryRadius)) return new AlertPreview();
            return PreviewParts(new List<AlertPart> { new AlertPart { Lo = Cfg.AlertCrowbarLo, Hi = Cfg.AlertCrowbarHi, Source = AlertSource.Crowbar } });
        }







        private bool ShutterSpot(Unit u, int budget, out Pos spot, out int sw)
        {
            spot = u.Pos; sw = -1;
            if (Switches.Count == 0) return false;
            int[] dist = Grid.Flood(u.Pos, q => q != u.Pos && _occupied(q), budget, null);
            int best = int.MaxValue;
            foreach (ShutterSwitch s in Switches)
            {
                if (!ClosableShutters(s)) continue;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] < 0 || dist[i] >= best) continue;
                    Pos c = Grid.At(i);
                    if (!Grid.Adjacent(c, s.Pos)) continue;
                    best = dist[i]; spot = c; sw = s.Id;
                }
            }
            return sw >= 0;
        }


        private bool ClosableShutters(ShutterSwitch s)
        {
            if (s.Doors == null) return false;
            foreach (int id in s.Doors)
            {
                Door d = Doors[id];
                if (d.Open && UnitAt(d.Pos) == null && BodyAt(d.Pos) == null) return true;
            }
            return false;
        }


        private bool CartelShutterUsable(Unit u, int budget)
        {
            Pos spot; int sw;
            return ShutterSpot(u, budget, out spot, out sw);
        }


        private void PlanShutter(Unit u, int budget)
        {
            Pos spot; int sw;
            if (ShutterSpot(u, budget, out spot, out sw)) { u.Intent.Dest = spot; u.Intent.TargetId = sw; }
            else { u.Intent.Dest = u.Pos; u.Intent.TargetId = -1; }
        }


        private void ActShutter(Unit u, int budget)
        {
            if (u.Intent.Dest != u.Pos) EnemyMoveToward(u, u.Intent.Dest, budget);
            int id = u.Intent.TargetId;
            ShutterSwitch s = id >= 0 && id < Switches.Count ? Switches[id] : null;
            if (u.Down || IsOver || s == null || !Grid.Adjacent(u.Pos, s.Pos)) return;
            int n = 0;
            foreach (int d in s.Doors)
            {
                Door door = Doors[d];
                if (!door.Open || UnitAt(door.Pos) != null || BodyAt(door.Pos) != null) continue;
                door.Open = false;
                n++;
            }
            if (n > 0) Emit(EventType.ShutterLowered, u.Id, s.Id, n, u.Pos, s.Pos);
        }




        public bool CartelTakesGifts { get { return CartelGiftsLeft != 0; } }


        public bool CartelAccepts(Unit t, ItemKind item, int purity, out string why)
        {
            why = null;
            if (t == null || !IsCartel(t.Kind)) return true;
            if (!CartelTakesGifts) { why = "full"; return false; }
            if (!Cartel.IsChemical(item)) { why = "notchem"; return false; }
            if (purity < Cfg.CartelGiftPurityMin) { why = "impure"; return false; }
            return true;
        }





        private bool DoGiveCartel(Unit actor, BattleAction a, Unit t, bool dry, out string why)
        {
            if (!NeedAp(Cfg.CostOther, out why)) return false;
            if (!CartelAccepts(t, a.Item, a.Amount, out why)) return false;
            if (actor.Items[(int)a.Item] <= 0) { why = "noitem"; return false; }
            if (t.IsAlly || t.Down || t.Pest) { why = "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, t.Pos)) { why = "reach"; return false; }
            if (!AcceptsGift(t)) { why = "useless"; return false; }
            if (dry) return true;

            actor.AP -= Cfg.CostOther;
            actor.Items[(int)a.Item]--;
            if (t.Mood == Mood.Unaware)
            {
                Stats.Noticed++;
                Stats.Spotted++;
                t.Facing = DirUtil.Toward(t.Pos, actor.Pos, t.Facing);
            }
            NoteSawYou(t);
            Emit(EventType.Gave, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);
            t.Mood = Mood.Pacified;
            t.Intent = new Intent();
            Emit(EventType.Pacified, t.Id, 0, 0, t.Pos, t.Pos);
            CartelGiftsGiven++;
            if (CartelGiftsLeft > 0)
            {
                CartelGiftsLeft--;
                if (CartelGiftsLeft == 0) Emit(EventType.GiftLimit, actor.Id, t.Id, CartelGiftsGiven, actor.Pos, t.Pos);
            }
            CheckObjective();
            return true;
        }



        private void VisitCartelCore(RecVisitor v)
        {
            CartelGiftsLeft = v.I("CartelGiftsLeft1", CartelGiftsLeft + 1) - 1;
            CartelGiftsGiven = v.I("CartelGiftsGiven", CartelGiftsGiven);
            _cartelRoom = v.B("_cartelRoom", _cartelRoom);

            if (v.Reading || CartelReport) CartelReport = v.B("CartelReport", CartelReport);
            if (v.Reading || _reportNoted.Count > 0) v.ISet("_reportNoted", _reportNoted, true, true);
        }

        private void VisitCartelMap(RecVisitor v)
        {

            if (v.Reading || Machines.Count > 0) v.LO("Machines", Machines, VisitMachine);
            if (v.Reading || Switches.Count > 0) v.LO("Switches", Switches, VisitSwitch);
        }

        private static void VisitMachine(RecVisitor v, Machine m)
        {
            m.Id = v.I("Id", m.Id);
            m.Pos = v.P("Pos", m.Pos);
            m.Kind = (MachineKind)v.I("Kind", (int)m.Kind);
            m.Phase = v.I("Phase", m.Phase);
        }

        private static void VisitSwitch(RecVisitor v, ShutterSwitch s)
        {
            s.Id = v.I("Id", s.Id);
            s.Pos = v.P("Pos", s.Pos);
            s.Doors = v.IA("Doors", s.Doors);
        }
    }
}
