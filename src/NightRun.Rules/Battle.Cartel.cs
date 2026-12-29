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








        public static Unit Soldier(int id, Pos pos, RulesConfig c, bool gun, Rng rng, ulong gunSeed = 0, int firepower = 0, WeaponSpec fixedGun = null, string[] fixedMods = null, int tier = 0, GunBook guns = null)
        {
            guns = guns ?? GunBook.For(c);
            Unit u = gun ? Enemies.CartelGunman(id, pos, c, rng, guns) : Enemies.CartelMelee(id, pos, c);
            u.Tier = tier;
            if (gun)
            {



                GunPick pick = fixedGun != null && firepower <= 0 ? null
                    : guns.Draw.PickUp(c.CartelGunTier, firepower, gunSeed != 0 ? gunSeed : rng.NextU64(), false, fixedGun != null ? guns.Pool.ScoreOf(fixedGun) : double.MinValue, true, FoeTiers.Of(tier).MachineGun);
                WeaponSpec w = pick != null ? pick.Weapon : fixedGun ?? Sentinel(c, guns);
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






        public static WeaponSpec Sentinel(RulesConfig c, GunBook guns = null)
        {
            return (guns ?? GunBook.For(c)).Fixed(t => Weapons.Gun("glock_receiver", 10, 30, 45, 35, 42, 50, c, 0, 0, 0, new GunTraits { Style = 40 }, t));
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
            bool atEntry = HeroAt(Entry);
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
            return u.Mood == Mood.Hostile || (u.Mood == Mood.Challenging && !HeroAt(Entry));
        }


        private void NoteReporters()
        {
            if (!CartelReport) return;
            foreach (Unit u in Reporters())
                if (_reportNoted.Add(u.Id)) Emit(EventType.CartelWatching, u.Id, 0, 0, u.Pos, u.Pos);
        }




        private Func<char, Pos, bool> Placer(RoomSetup setup)
        {
            var placing = new FoePlacing(this, setup);
            return (ch, p) =>
            {
                MapFoe foe = MapFoes.At(ch);
                if (foe == null) return false;
                if (foe.Skip == null || !foe.Skip(placing)) Units.Add(foe.Make(placing, _nextId++, p));
                return true;
            };
        }


        private bool CartelCell(char ch, Pos p)
        {
            switch (ch)
            {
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
                Func<Unit, int> own = FoeTiers.Of(u).TonightHp;
                int add = own != null ? own(u) : Cfg.TonightHighHp;
                u.MaxHp += add;
                u.Hp += add;
            }
        }


        private void CartelStart(RoomMemory mem)
        {
            if (mem == null) return;
            foreach (Door d in Doors)
            {
                if (!d.Shutter) continue;
                int hurt;
                if (mem.OpenShutters != null && mem.OpenShutters.Contains(d.Id)) d.Open = true;
                if (mem.PriedShutters != null && mem.PriedShutters.Contains(d.Id)) { d.Pried = true; d.Open = true; }
                if (mem.ShutterDamage != null && mem.ShutterDamage.TryGetValue(d.Id, out hurt)) d.Damage = hurt;
            }
        }

        private void CartelRemember(RoomMemory m)
        {
            foreach (Door d in Doors)
            {
                if (!d.Shutter) continue;
                if (d.Open) m.OpenShutters.Add(d.Id);
                if (d.Pried) m.PriedShutters.Add(d.Id);
                if (d.Damage > 0) m.ShutterDamage[d.Id] = d.Damage;
            }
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


        internal void QuietNoises(List<KeyValuePair<Pos, int>> sources, int kind, int alertSource)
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


        public AlertPreview PreviewShutterPryAlert() { return PreviewPryAlert(Cfg.ShutterPryRadius); }


        internal AlertPreview PreviewPryAlert(int radius)
        {
            if (!Cfg.Stealth || !QuietHeard(Player.Pos, radius)) return new AlertPreview();
            return PreviewParts(new List<AlertPart> { new AlertPart { Lo = Cfg.AlertCrowbarLo, Hi = Cfg.AlertCrowbarHi, Source = AlertSource.Crowbar } });
        }


        public AlertPreview SwitchAlertAt(ShutterSwitch s) { return Grid.Adjacent(Player.Pos, s.Pos) ? PreviewSwitchAlert(s) : new AlertPreview(); }
        public AlertPreview ShutterPryAlertAt(Door d) { return HasCrowbar && Grid.Adjacent(Player.Pos, d.Pos) ? PreviewShutterPryAlert() : new AlertPreview(); }







        private bool ShutterSpot(Unit u, int budget, out Pos spot, out int sw)
        {
            spot = u.Pos; sw = -1;
            if (Switches.Count == 0) return false;
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, q => q != u.Pos && _occupied(q)), budget, null);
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
                if (d.Open && !d.Pried && UnitAt(d.Pos) == null && BodyAt(d.Pos) == null) return true;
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
            if (u.Down || IsOver || WaylayCutNow(u) || s == null || !Grid.Adjacent(u.Pos, s.Pos)) return;
            int n = 0;
            foreach (int d in s.Doors)
            {
                Door door = Doors[d];
                if (!door.Open || door.Pried || UnitAt(door.Pos) != null || BodyAt(door.Pos) != null) continue;
                door.Open = false;
                n++;
            }
            if (n > 0) Emit(EventType.ShutterLowered, u.Id, s.Id, n, u.Pos, s.Pos);
        }




        public int ShutterHpLeft(Door d) { return Math.Max(0, Cfg.ShutterHp - d.Damage); }

        public int ShutterHpMax { get { return Cfg.ShutterHp; } }

        public bool ShutterHandsBlocked { get { return BothHandsOnGunOf(Player); } }


        public int ShutterBashHand(int picked)
        {
            int two = TwoHands.Holder(Player.Hands);
            if (two >= 0) return two;
            WeaponSpec w = WeaponInHand(picked);
            string why;
            return w != null && w.IsMelee && !ZapMeleeBlocked(Player, w, picked, out why) ? picked : -1;
        }
        public int ShutterWeldedPct { get { return Cfg.ShutterWeldedPct; } }


        public int ShutterHandDamage(Door d, int hand)
        {
            return HandSmash(hand, (g, shots) => ShutterGunDamage(d, Player, g, shots), () => ShutterBashDamage(d, Player, hand));
        }


        public int CoverHandDamage(Pos c, int hand)
        {
            if (this.Breakable(c) == null) return 0;
            return HandSmash(hand, (g, shots) => CoverGunDamage(Player, g, shots), () => BashPanel(Player, hand));
        }


        private int HandSmash(int hand, Func<HeldItem, int, int> gun, Func<int> bash)
        {
            WeaponSpec w = WeaponInHand(hand);
            if (w == null) return 0;
            if (w.IsGun)
            {
                if (w.FiresGrenade) return 0;
                HeldItem g = Player.Hands[hand];
                if (g.FireBlock(this) != null || ModeOf(w).Ground) return 0;
                return gun(g, ShotsNow(Player, g, ModeOf(w), g.Loaded));
            }
            return w.IsMelee ? bash() : 0;
        }


        public int ShutterBlow(Door d, int raw)
        {
            if (raw <= 0) return 0;
            return d.Welded ? Math.Max(1, raw * Cfg.ShutterWeldedPct / 100) : raw;
        }




        public int ShutterGunDamage(Door d, Unit by, HeldItem g, int shots)
        {
            return ShutterBlow(d, VolleyBlow(by, g.Weapon, shots, Cfg.ShutterGunPct));
        }


        private int CoverGunDamage(Unit by, HeldItem g, int shots)
        {
            return VolleyBlow(by, g.Weapon, shots, CoverPct(g.Rounds));
        }


        private int VolleyBlow(Unit by, WeaponSpec w, int shots, int pct) { return shots <= 0 ? 0 : Math.Max(1, VolleyPanel(by, w, shots) * pct / 100); }


        private int VolleyPanel(Unit by, WeaponSpec w, int shots)
        {
            if (!w.Shotgun) return shots * w.Damage;
            AttackRule r = AttackRules.ForGun(w, GunUse.Plain);
            int blasts = r.Shape == AttackShape.Barrels || r.Ammo == AmmoUse.PerBlast ? shots : 1;
            return blasts * BlastPanel(by, w);
        }


        private int BlastPanel(Unit by, WeaponSpec w) { return PelletCount(by, w) * Weapons.PelletDamageOf(Cfg, w); }


        internal static AmmoKind RoundsOf(Unit by, HeldItem g) { return by.IsAlly ? g.Rounds : AmmoKind.Standard; }


        internal int CoverPct(AmmoKind rounds) { return rounds == AmmoKind.Piercing ? 100 : Cfg.ShutterGunPct; }


        public double CoverWearOdds(Unit by, HeldItem g, ShotLine[] lines, Pos c)
        {
            if (this.Breakable(c) == null) return 0;
            double sum = 0;
            foreach (Pos half in PoolsState.Span(this, c))
            foreach (ShotLine L in lines)
                sum += PinChance(L, half) * (L.Pellet ? BlastPanel(by, g.Weapon) : g.Weapon.Damage);
            return sum * CoverPct(RoundsOf(by, g)) / 100.0;
        }


        private int BashPanel(Unit by, int hand)
        {
            WeaponSpec w = WeaponInHand(by, hand);
            return w == null ? 0 : Math.Max(Cfg.ShutterBashMin, w.Damage);
        }


        public int ShutterBashDamage(Door d, Unit by, int hand)
        {
            return ShutterBlow(d, BashPanel(by, hand));
        }


        internal void HitShutter(Unit by, Door d, int dmg)
        {
            if (d.Open || !d.Shutter || dmg <= 0) return;
            d.Damage = Math.Min(Cfg.ShutterHp, d.Damage + dmg);
            Emit(EventType.ShutterHit, by.Id, d.Id, dmg, by.Pos, d.Pos);
            if (d.Damage < Cfg.ShutterHp) return;
            d.Open = true;
            d.Pried = true;
            d.Welded = false;
            Emit(EventType.Unlocked, by.Id, d.Id, 2, by.Pos, d.Pos);
        }


        internal void ShuttersCaughtByThrow(Unit by, Pos c, int damage, int radius)
        {
            this.CoverBlow(by, () => this.CoversBlasted(c, AmmoKind.Standard, radius, (p, ring) => ThrownRingDamage(damage, ring)));
            foreach (Door d in Doors)
            {
                if (!d.Shutter || d.Open) continue;
                int ring;
                if (!BlastReaches(AmmoKind.Standard, c, d.Pos, radius, out ring)) continue;
                HitShutter(by, d, ShutterBlow(d, ThrownRingDamage(damage, ring)));
            }
        }


        internal void ShuttersCaughtByShell(Unit by, AmmoKind k, Pos c, int pct)
        {
            this.CoversBlasted(c, k, GrenadeRadius(k), (p, ring) => GrenadeRawOf(k, c, p, pct).Ceil());
            if (!by.IsAlly) return;
            foreach (Door d in Doors)
            {
                int ring;
                if (!d.Shutter || d.Open || !BlastReaches(k, c, d.Pos, GrenadeRadius(k), out ring)) continue;
                HitShutter(by, d, ShutterBlow(d, GrenadeRawOf(k, c, d.Pos, pct).Ceil()));
            }
        }

        internal void ShootShutterNow(Unit by, int hand, Door door, Pos at, int nth) { _attack.Resolve(this, AttackSpecs.Shutter(this, by, hand, at, nth), door, at); }


        internal void Smash(Unit by, Door door, Pos c, int hand, HeldItem gun, int shots)
        {
            if (door != null) { HitShutter(by, door, gun != null ? ShutterGunDamage(door, by, gun, shots) : ShutterBashDamage(door, by, hand)); return; }
            this.CoverBlow(by, () => this.CoverPinned(c, gun != null ? CoverGunDamage(by, gun, shots) : BashPanel(by, hand), 100, by.Pos), gun == null);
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
