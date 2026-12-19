using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum Outcome { Ongoing, PlayerDown, Left, Timeout }






    public sealed partial class Battle
    {
        public readonly RulesConfig Cfg;

        public Grid Grid;
        public readonly List<Unit> Units = new List<Unit>();
        public readonly List<Container> Containers = new List<Container>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();





        public Unit Player;
        public Pos Entry;
        public Pos Exit;
        public bool HasExit;
        public int Round;
        public Outcome Outcome;
        public BattleStats Stats = new BattleStats();




        public bool HitAware;
        public int LoudShots;
        public bool RecordEvents = true;
        public RoomObjective Objective;

        public bool Private;

        public bool Core;

        public bool HasCrowbar, HasWire;

        public bool Dummies;

        public bool Corridor;

        public bool LeftAtExit { get { return Corridor && Outcome == Outcome.Left && HasExit && AllyAt(Exit); } }

        private Rng _rng;
        private WeaponSpec _unarmed;
        private bool _clearedAnnounced;
        private int _actingAllyId = -1;
        private bool AllyActing { get { return _actingAllyId >= 0; } }




        private Unit _previewShooter;




        private Unit ActingAlly
        {
            get
            {
                if (_previewShooter != null) return _previewShooter;
                if (_actingAllyId < 0 || (Player != null && Player.Id == _actingAllyId)) return Player;
                return Find(_actingAllyId) ?? Player;
            }
        }
        private bool _lastLethal;
        private bool _reachedExit;
        private bool _objectiveAnnounced;
        private bool _wasDone;
        private bool _cutRoom;
        public bool WasDone { get { return _wasDone; } }
        private int _nextId = 1;
        private int _mapUnits;


        public readonly List<Hole> Holes = new List<Hole>();
        public readonly List<Door> Doors = new List<Door>();

        public readonly List<SmokeCloud> Smoke = new List<SmokeCloud>();

        public readonly List<Trap> Traps = new List<Trap>();
        public int Reinforcements;
        private readonly HashSet<int> _claimed = new HashSet<int>();
        private readonly Func<Pos, bool> _occupied;

        public Rng Rng { get { return _rng; } }
        public bool IsOver { get { return Outcome != Outcome.Ongoing; } }


        public bool AlliesAllDown
        {
            get
            {
                for (int i = 0; i < Units.Count; i++) if (Units[i].IsAlly && !Units[i].Down) return false;
                return true;
            }
        }





        private const int RoomUnit = 0;


        private Pos RoomEventPos { get { return Player.Pos; } }

        public bool Cleared
        {
            get
            {

                if (Reinforcements > 0) return false;
                for (int i = 0; i < Holes.Count; i++) if (Holes[i].Pending) return false;
                for (int i = 0; i < Units.Count; i++)
                {
                    Unit u = Units[i];
                    if (u.LateReturner) continue;
                    if (u.IsThreat) return false;



                    if (!u.IsAlly && !u.Down && !u.Surrendered && !u.Pest && u.Attitude == Attitude.Hostile) return false;
                }
                return true;
            }
        }







        public RoomMemory Remember(RoomMemory prev)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return RememberBase(prev);
            RoomMemory outcome = RememberBase(prev);
            NRD.RememberCore.After(this, outcome);
            NRD.FrameRemember.After(this, outcome);
            NRD.MachineSave.After(this, outcome);
            NRD.RememberVault.After(this, outcome);
            return outcome;
        }

        private RoomMemory RememberBase(RoomMemory prev)
#endif
        {
            var m = new RoomMemory { Reinforcements = Reinforcements };


            foreach (Unit u in Units)
                if (!u.IsAlly && u.Pest && u.Id > _mapUnits && !u.Down && u.Body == BodyState.Up) m.Reinforcements++;
            if (prev != null) { m.GoneUnits.UnionWith(prev.GoneUnits); m.SearchedContainers.UnionWith(prev.SearchedContainers); m.EmptiedContainers.UnionWith(prev.EmptiedContainers); m.RushedUnits.UnionWith(prev.RushedUnits); }
            foreach (Unit u in Units) if (!u.IsAlly && !u.Pest && u.Rushed) m.RushedUnits.Add(u.Id);

            foreach (Unit u in Units)
                if (!u.IsAlly && (u.Id <= _mapUnits || !u.Pest) && (u.Down || u.Panicked || u.Body != BodyState.Up)) m.GoneUnits.Add(u.Id);
            foreach (Container c in Containers) if (c.Searched) m.SearchedContainers.Add(c.Id);
            foreach (Container c in Containers) if (c.Emptied) m.EmptiedContainers.Add(c.Id);

            foreach (Unit u in Units) if (!u.IsAlly && !u.Down && u.Grown > 0 && u.Id <= _mapUnits) m.Grown[u.Id] = u.Grown;


            if (prev != null) foreach (var kv in prev.Cards) if (!m.GoneUnits.Contains(kv.Key) && Find(kv.Key) == null) m.Cards[kv.Key] = kv.Value.Clone();
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Panicked || u.Body != BodyState.Up) continue;

                if (u.Stolen >= 0 && !u.Pest) m.Stolen[u.Id] = u.Stolen;
                if (u.Grabbed != null && !u.Pest) m.Grabbed[u.Id] = u.Grabbed.Clone();
                if (u.Id > _mapUnits || u.Cards == null) continue;
                CardState s = u.Cards.Clone();
                s.Drawn = 0; s.DrawnRound = 0; s.RallyRound = 0;
                if (s.WindUp != 0) s.WindUpRound = 0;
                s.NumbUntil = s.NumbUntil >= Round ? s.NumbUntil - Round : 0;
                s.EnergyUntil = s.EnergyUntil >= Round ? s.EnergyUntil - Round : 0;
                HardGunForget(s);
                m.Cards[u.Id] = s;
            }
            AlertRemember(m);
            ChainsRemember(m);
            CartelRemember(m);
            HardGunRemember(m);
            LedgerRemember(m);
            ShelvesRemember(m, prev);
            GateRemember(m, prev);
            DoorsRemember(m, prev);
            return m;
        }

        private bool Incapacitated(Unit unit)
        {
#if NIGHTRUN_HOST
            return unit.Down || (NRD.DirectorHost.Native && NRD.MachineSelfDestruct.Armed(this, unit));
#else
            return unit.Down;
#endif
        }

        public Battle(RoomSetup setup, RulesConfig cfg, ulong seed)
        {
#if NIGHTRUN_HOST
            RoomSetup previous = NRD.HiveSpawn.Building;
            try
            {
                if (NRD.DirectorHost.Native) NRD.HiveSpawn.Before(setup, out previous);
#endif
                Cfg = cfg;
                _rng = new Rng(seed);
                _gunSeed = setup.GunSeed != 0 ? setup.GunSeed : Placements.Mix(seed, 0x47554E53454544UL);
                _spread = SpreadRng(seed);
                _drink = DrinkRng(seed);
                _pierce = PierceRng(seed);
                _replan = ReplanRng(seed);
                _crit = CritRng(seed);
                _alert = AlertRng(seed);
                _trait = TraitRng(seed);
                _occupied = IsOccupied;
                _unarmed = Weapons.Melee("unarmed", WeaponClass.Unarmed, cfg);
                Objective = setup.Objective;
                Private = setup.Private;
                Core = setup.Core;
                HasCrowbar = setup.Loadout != null && setup.Loadout.Crowbar;
                HasWire = setup.Loadout != null && setup.Loadout.Wire;
                HasWireCutter = setup.Loadout != null && setup.Loadout.WireCutter;
                Dummies = setup.Dummies;
                Corridor = setup.Corridor;
                Alarm = setup.Alarm == null ? null : setup.Alarm.Clone();
                SiteAlerted = setup.SiteAlerted;
                EnemyHpPct = Math.Max(0, setup.EnemyHpPct);
                EnemyDamagePct = Math.Max(0, setup.EnemyDamagePct);
                EnemyHitBonus = Math.Max(0, setup.EnemyHitBonus);
                EnemyMoveBonus = Math.Max(0, setup.EnemyMoveBonus);
                ArmoredLeft = Math.Max(0, setup.EnemyArmored);
                ArmoredNext = Math.Max(0, setup.EnemyArmoredFrom);
                HealPct = setup.Loadout != null ? setup.Loadout.HealPct : 100;

                int h = setup.Map.Length, w = setup.Map[0].Length;
                Grid = new Grid(w, h, cfg.Diagonal) { WallCore = cfg.SightWallCore };
                Loadout lo = setup.Loadout ?? new Loadout();
                StreakInit(lo);

                Unit you = new Unit
                {
                    Id = 0, Kind = "player", IsAlly = true, Facing = Dir.Right,
                    MaxHp = lo.MaxHp(cfg), Hp = lo.Hp < 0 ? cfg.PlayerMaxHp : lo.Hp,
                    Armor = 0, ArmorWeight = WeightOf(lo, cfg), Pain = lo.Pain, Bleeding = lo.Bleeding, BleedLeft = lo.BleedLeft,
                    Dressing = lo.Dressing == null ? null : lo.Dressing.Clone(),
                    Incision = lo.Incision == null ? null : lo.Incision.Clone(),
                    FeelsPain = true,
                    SaltsUsed = lo.SaltsUsed, LightInjury = lo.LightInjury, HeavyInjury = lo.HeavyInjury,
                    Luck = lo.Luck, LuckSaves = lo.LuckSaves,
                    Hands = new[] { lo.Left == null ? null : lo.Left.Clone(), lo.Right == null ? null : lo.Right.Clone() },
                    Items = (int[])lo.Items.Clone(),
                    UsesLeft = lo.UsesLeft,
                    Ammo = new Dictionary<int, int>(lo.Ammo),
                    Cells = lo.Cells == null ? null : new List<CellCharge>(lo.Cells),
                    Needs = lo.Needs == null ? null : lo.Needs.Clone(),
                    Intake = (lo.Intake ?? new Intake()).EnterRoom(),
                    Toolbox = lo.Toolbox, Traps = Math.Max(0, lo.RatTraps),
                    UtilityLight = lo.UtilityLight, UtilityBlade = lo.UtilityBlade, UtilityCrowbar = lo.UtilityCrowbar,
                    Passives = lo.Passives,
                    UtilityHand = lo.UtilityHand,
                    Stamina = lo.Stamina < 0 ? cfg.StaminaMax : Math.Min(lo.StaminaCap(cfg), lo.Stamina)
                };
                foreach (HeldItem gun in you.Hands) if (gun != null) gun.ClearRecoil();
                if (you.Needs != null) you.Needs.Chewing = UtilityDefs.Fx(lo.Passives).HalfFed;
                _gear = GearRng(seed);
                you.LaserPen = lo.LaserPen;
                you.Keys = KeyCards.Copy(lo.Keys);
                you.Fabrics = Math.Max(0, lo.Fabrics);
                you.FabricPcts = lo.FabricPcts;
                you.Grenades25By = UnderRounds.Copy(lo.Grenades25By);
                you.Kit = ArmorKit.Of(lo.Worn);
                if (you.Kit != null) { you.Kit.FillTemp(); you.Kit.FillMediumTemp(cfg); }
                you.Armor = Math.Max(0, lo.FlatArmor);
                Units.Add(you);
                Player = you;

                Reinforcements = setup.Reinforcements;
                Boss = setup.Boss;
                MercPostSwipe = setup.MercPostSwipe; MercReturnRoom = setup.MercReturnRoom; MercZone = setup.MercZone;
                Difficulty = setup.Difficulty;
                Firepower = Math.Max(0, setup.Firepower);
                int raiders = 0, knifeThugs = 0;
                for (int y = 0; y < h; y++)
                {
                    if (setup.Map[y].Length != w) throw new ArgumentException("地图第 " + y + " 行的宽度不对");
                    for (int x = 0; x < w; x++)
                    {
                        Pos p = new Pos(x, y);
                        switch (setup.Map[y][x])
                        {
                            case '.': break;
                            case 'h': Grid.Set(p, Terrain.HalfCover); break;
                            case '#': Grid.Set(p, Terrain.FullCover); break;
                            case 'C':
                                if (setup.NoBoxes != null && Array.IndexOf(setup.NoBoxes, Containers.Count) >= 0)
                                {
                                    Containers.Add(new Container { Id = Containers.Count, Pos = new Pos(-99, -99), Searched = true, Emptied = true, Absent = true });
                                    break;
                                }
                                Grid.Set(p, Terrain.HalfCover);
                                Containers.Add(new Container { Id = Containers.Count, Pos = p });
                                break;
                            case GateCorridors.PrizeChar:
                                Grid.Set(p, Terrain.HalfCover);
                                Containers.Add(new Container { Id = Containers.Count, Pos = p, CardLocked = true });
                                break;
                            case 'M':
                                Grid.Set(p, Terrain.HalfCover);
                                Containers.Add(new Container { Id = Containers.Count, Pos = p, Marked = true });
                                break;
                            case 'P': Player.Pos = p; Entry = p; break;
                            case 'E': Exit = p; HasExit = true; break;
                            case 'r': Units.Add(Enemies.Rat(_nextId++, p, cfg)); break;
                            case 'R': Units.Add(WithMeatRatHp(Enemies.MeatRat(_nextId++, p, cfg))); break;

                            case 'b':
                                {
                                    if (setup.BudgetGuns == null && Boss && Difficulty == RunDifficulty.Normal && raiders >= cfg.CampNormalRaiders) break;
                                    string[] none;
                                    string weapon = RoomBudget.GunIdAt(setup.BudgetGuns, p, out none) ?? Enemies.RaiderWeapons[raiders % Enemies.RaiderWeapons.Length];
                                    raiders++;
                                    Units.Add(Enemies.ScavRaider(_nextId++, p, cfg, weapon, 0));
                                }
                                break;
                            case 'B': Units.Add(ArmCampBoss(Enemies.CampBoss(_nextId++, p, cfg))); break;
                            case 't': Units.Add(Enemies.Thief(_nextId++, p, cfg)); break;
                            case 'k': Units.Add(Enemies.KnifeThief(_nextId++, p, cfg)); break;

                            case 'g':
                                {
                                    string[] budgetMods;
                                    WeaponSpec budgetGun = RoomBudget.GunAt(setup.BudgetGuns, p, cfg, out budgetMods);
                                    Units.Add(budgetGun != null ? DenGunThief(_nextId++, p, budgetGun, budgetMods) : DenGunThief(_nextId++, p, Enemies.Nestfire(cfg)));
                                }
                                break;
                            case 'G': Units.Add(DenGunThief(_nextId++, p, Enemies.Ironcraft(cfg))); break;

                            case 'T': Units.Add(Enemies.WaylayThug(_nextId++, p, cfg, false)); break;
                            case 'K':
                                if (setup.BudgetGuns == null && Boss && Difficulty == RunDifficulty.Normal && knifeThugs >= cfg.DenNormalKnifeThugs) break;
                                knifeThugs++;
                                Units.Add(Enemies.WaylayThug(_nextId++, p, cfg, true));
                                break;
                            case 'c': Units.Add(Enemies.Carrier(_nextId++, p, cfg, Enemies.Crates[_rng.Next(Enemies.Crates.Length)])); break;
                            case 'X': Grid.Set(p, Terrain.FullCover); BackDoor = p; HasBackDoor = true; break;
                            case 'o': Holes.Add(new Hole { Pos = p }); break;
                            case 's': Units.Add(Enemies.Scavenger(_nextId++, p, cfg, false)); break;
                            case 'w': Units.Add(Enemies.Scavenger(_nextId++, p, cfg, true)); break;
                            case ' ': Grid.Set(p, Terrain.Void); break;
                            case RoomRuleIds.ShelfChar: Grid.Set(p, Terrain.FullCover); Shelves.Add(p); break;
                            case 'D': Doors.Add(new Door { Id = Doors.Count, Pos = p }); break;
                            case 'L': Doors.Add(new Door { Id = Doors.Count, Pos = p, Locked = true }); break;
                            case KeyCards.DoorChar: Doors.Add(new Door { Id = Doors.Count, Pos = p, Locked = true, CardDept = Math.Max(1, setup.CardDept) }); break;
                            default:
                                if (Merc.IsChar(setup.Map[y][x])) { int mid = _nextId++; if (RadioId < 0) RadioId = mid; Units.Add(Merc.Soldier(mid, p, cfg, setup.Map[y][x], _rng, GunSeedFor(mid), Merc.RollTier(cfg, Difficulty, GunSeedFor(mid)))); break; }
                                if (CartelCell(setup.Map[y][x], p, setup.BudgetGuns)) break;
                                throw new ArgumentException("地图里有不认识的字符: " + setup.Map[y][x]);
                        }
                    }
                }

                if (setup.HasRemains)
                {
                    Grid.Set(setup.RemainsAt, Terrain.HalfCover);
                    Containers.Add(new Container { Id = Containers.Count, Pos = setup.RemainsAt, Remains = true });
                }
                if (Holes.Count == 0) Reinforcements = 0;

                if (setup.BudgetGuns == null && Boss && Difficulty == RunDifficulty.Normal && Holes.Count > 0 && Units.Exists(u => u.Def == EnemyDefs.MeatRat))
                    Reinforcements = Math.Max(0, Math.Min(Reinforcements, cfg.RatBossNormalRats));
                CartelAfterMap(setup);
                LedgerAfterMap(setup, seed);
                if (setup.RatsGone) ClearRats();

                foreach (Unit u in Units)
                    if (u.Def == EnemyDefs.ScavRaider || u.Waylays || Enemies.IsCarrier(u.Kind)) u.Facing = DirUtil.Toward(u.Pos, Entry, u.Facing);

                Dark = setup.Dark;
                Barter = setup.Barter;
                ReturnersLeft = Math.Max(0, setup.Returners);
                SwapWeapons(setup.TonightToGun, setup.TonightToPipe);
                ArmScavengers(setup.TonightToGun - TonightGunsAdded);
                if (setup.Patrols != null)
                {
                    foreach (int[] r in setup.Patrols)
                    {
                        Unit walker = UnitAt(new Pos(r[0], r[1]));
                        if (walker == null || walker.IsAlly) throw new ArgumentException("巡逻路线的起点 (" + r[0] + "," + r[1] + ") 上没有人");
                        walker.Patrol = new[] { new Pos(r[0], r[1]), new Pos(r[2], r[3]) };
                        walker.PatrolIndex = 1;
                    }
                }

                foreach (Unit u in Units) if (Enemies.IsThief(u.Kind)) _thiefRoom = true;
                _mercMix = MercMixFor(setup);
                int layoutUnits = _nextId - 1;
                if (setup.GrudgeHere) PlaceGrudge(setup.SiteId);
                GruntsPlaced = PlaceGrunts(setup);
                PlaceAlarmExtras(setup.AlarmExtra + Math.Max(0, setup.TonightExtra));
                SoftenNormalRoom();
                ApplyTonightHigh(setup.TonightHigh);
                _mapUnits = _nextId - 1;

                ApplyPlacement(setup.Placement, layoutUnits);

                RemoveForTonight(setup.TonightFewer + (setup.BudgetGuns != null ? 0 : NormalFewerHere(setup.SiteId)), layoutUnits);
                ApplyGruntLoot();
                int goodsLeft = setup.TonightExtraGoods;
                if (Barter) StartBarter();
                RollGrenades();


                RoomMemory mem = setup.Memory;
                ShelvesStart(setup, mem);
                foreach (Unit u in Units) GivePlate(u);
                LedgerRecreate(mem);
                if (mem != null)
                {
                    foreach (Unit u in Units) if (!u.IsAlly && mem.GoneUnits.Contains(u.Id)) _goneUnits[u.Id] = u;
                    Units.RemoveAll(u => !u.IsAlly && mem.GoneUnits.Contains(u.Id));
                    foreach (Unit u in Units) if (!u.IsAlly && !u.Pest && mem.RushedUnits.Contains(u.Id)) u.Rushed = true;
                    foreach (Container c in Containers) if (mem.SearchedContainers.Contains(c.Id)) { c.Searched = true; c.CardLocked = false; }
                    foreach (Container c in Containers) if (mem.EmptiedContainers.Contains(c.Id)) c.Emptied = true;
                    int grown;
                    if (mem.Grown != null) foreach (Unit u in Units) if (!u.IsAlly && mem.Grown.TryGetValue(u.Id, out grown)) Grow(u, grown);
                    CardState cs;
                    int stolen;
                    foreach (Unit u in Units)
                    {
                        if (u.IsAlly) continue;
                        if (mem.Cards != null && mem.Cards.TryGetValue(u.Id, out cs)) u.Cards = cs.Clone();
                        if (mem.Stolen != null && mem.Stolen.TryGetValue(u.Id, out stolen)) u.Stolen = stolen;
                        HeldItem grabbed;
                        if (mem.Grabbed != null && mem.Grabbed.TryGetValue(u.Id, out grabbed) && grabbed != null) u.Grabbed = grabbed.Clone();
                    }
                    Reinforcements = Holes.Count == 0 ? 0 : Math.Max(0, mem.Reinforcements);
                }
                AlertSetup(mem);
                ChainsStart(mem);
                CartelStart(mem);
                HardGunStart(mem);
                LedgerStart(mem);
                CaptainStart(setup);
                GateStart(setup, mem);
                DoorsRestore(mem);
                ChasersStart(setup);

                if (setup.WasDone) { _wasDone = true; _objectiveAnnounced = true; }
                for (int i = Units.Count - 1; i >= 0 && goodsLeft > 0; i--)
                {
                    Unit u = Units[i];
                    if (u.IsAlly || u.Id <= layoutUnits || u.Id > _mapUnits) continue;
                    u.CarriesGoods = true;
                    goodsLeft--;
                }
                if (Dummies)
                {
                    foreach (Unit a in Allies) { a.FeelsPain = false; a.Pain = 0; }
                    foreach (Unit u in Units)
                    {
                        if (u.IsAlly || u.Gun == null) continue;
                        u.Mood = Mood.Hostile;
                        u.FeelsPain = false;
                        u.Brain = DummyBrain.Instance;
                        u.Gun.Loaded = u.Gun.Weapon.Magazine;
                        u.Facing = DirUtil.Toward(u.Pos, TargetFor(u).Pos, u.Facing);
                    }
                }
                foreach (Unit u in Units) SoilGuns(u);

                foreach (Unit u in Units) if (u.Id <= _mapUnits) Strengthen(u);
                EnemyFirst = setup.EnemyFirst;
                PerkNoPain = setup.PerkNoPain;
                PerkNightBlind = setup.PerkNightBlind;
                PerkGunShy = setup.PerkGunShy;
                PerkShed = setup.PerkShed;


                if (SiteAlerted || setup.Wary || setup.Ambush) ApplySiteAlert(SiteAlerted ? 0 : setup.Lookout ? 2 : setup.Wary ? 1 : 3, setup.Lookout);
                else if (MercPostSwipe) ApplySiteAlert(4, false);
                TurnFromDoor();
                Notice();
                CutStart();
                StartRound();
#if NIGHTRUN_HOST
                if (NRD.DirectorHost.Native) NRD.HiveSpawn.After(this, setup, seed);
            }
            finally
            {
                if (NRD.DirectorHost.Native) NRD.HiveSpawn.Restore(previous);
            }
#endif
        }

        private Battle(Battle o, ulong seed)
        {
            Cfg = o.Cfg; Grid = o.Grid;
            _rng = new Rng(seed);
            _gunSeed = o._gunSeed;
            _spread = SpreadRng(seed);
            _drink = DrinkRng(seed);
            _gear = GearRng(seed);
            _pierce = PierceRng(seed);
            _replan = ReplanRng(seed);
            _crit = CritRng(seed);
            _alert = AlertRng(seed);
            _trait = TraitRng(seed);
            AlertCopy(o);
            ChainsCopy(o);
            CartelCopy(o);
            LedgerCopy(o);
            StreakCopy(o);
            _occupied = IsOccupied;
            _unarmed = o._unarmed;
            for (int i = 0; i < o.Traps.Count; i++) Traps.Add(o.Traps[i].Clone());
            for (int i = 0; i < o.FoeTraps.Count; i++) FoeTraps.Add(o.FoeTraps[i].Clone());
            _clearedAnnounced = o._clearedAnnounced;
            _reachedExit = o._reachedExit;
            _objectiveAnnounced = o._objectiveAnnounced;
            _wasDone = o._wasDone;
            _cutRoom = o._cutRoom;
            Boss = o.Boss; _bossAnnounced = o._bossAnnounced;
            MercPostSwipe = o.MercPostSwipe; MercReturnRoom = o.MercReturnRoom; MercZone = o.MercZone;
            RadioId = o.RadioId; RadioCount = o.RadioCount; ChaseRounds = o.ChaseRounds;
            CaptainMask = o.CaptainMask; _capLastMask = o._capLastMask; _captainId = o._captainId; _captainGone = o._captainGone; CaptainShouts = o.CaptainShouts;
            _ratsRouted = o._ratsRouted;
            BossPrizePct = o.BossPrizePct; BossPrizeRoll = o.BossPrizeRoll; BossPrizeId = o.BossPrizeId; BossVestRoll = o.BossVestRoll;
            BossPrizeJudged = o.BossPrizeJudged; BossPrizeWon = o.BossPrizeWon;
            _nextId = o._nextId;
            _mapUnits = o._mapUnits;
            Reinforcements = o.Reinforcements;
            for (int i = 0; i < o.Holes.Count; i++) Holes.Add(o.Holes[i].Clone());
            for (int i = 0; i < o.Doors.Count; i++) Doors.Add(o.Doors[i].Clone());
            for (int i = 0; i < o.Smoke.Count; i++) Smoke.Add(o.Smoke[i].Clone());
            Objective = o.Objective;
            Private = o.Private;
            Core = o.Core;
            HasCrowbar = o.HasCrowbar;
            HasWire = o.HasWire;
            Dummies = o.Dummies;
            CheatGod = o.CheatGod;
            CheatOneShot = o.CheatOneShot;
            Corridor = o.Corridor;
            HasWireCutter = o.HasWireCutter;
            Alarm = o.Alarm == null ? null : o.Alarm.Clone();
            _alarmMemo = o._alarmMemo;
            SiteAlerted = o.SiteAlerted;
            AlarmRunnerId = o.AlarmRunnerId;
            AlarmRunnerRound = o.AlarmRunnerRound;
            AlarmRungHere = o.AlarmRungHere;
            AlarmArrivals = o.AlarmArrivals;
            AlarmExtraPlaced = o.AlarmExtraPlaced;
            _thiefRoom = o._thiefRoom;
            _mercMix = o._mercMix;
            MaskDur = o.MaskDur; _masked = o._masked;
            Dark = o.Dark;
#if !NR_RELEASE
            DevSpotFix = o.DevSpotFix;
#endif
            EnemyHpPct = o.EnemyHpPct;
            EnemyDamagePct = o.EnemyDamagePct;
            EnemyMoveBonus = o.EnemyMoveBonus;
            ArmoredLeft = o.ArmoredLeft;
            ArmoredNext = o.ArmoredNext;
            HealPct = o.HealPct;
            EnemyFirst = o.EnemyFirst;
            PerkNoPain = o.PerkNoPain;
            PerkNightBlind = o.PerkNightBlind;
            PerkGunShy = o.PerkGunShy;
            PerkShed = o.PerkShed;
            ShedBag = o.ShedBag;
            Difficulty = o.Difficulty;
            Firepower = o.Firepower;
            _hardDecks = o._hardDecks; _hardFrom = o._hardFrom; _hardFor = o._hardFor;
            Barter = o.Barter;
            ReturnersLeft = o.ReturnersLeft;
            ReturnersArrived = o.ReturnersArrived;
            for (int i = 0; i < o.Units.Count; i++) Units.Add(o.Units[i].Clone());
            Player = Find(o.Player.Id);

            foreach (Unit a in Allies)
                for (int i = 0; i < a.Hands.Length; i++)
                    if (a.Hands[i] != null && a.Hands[i].Weapon != null && a.Hands[i].Weapon.IsGun)
                        a.Hands[i].Weapon = a.Hands[i].Weapon.Clone();
            for (int i = 0; i < o.Containers.Count; i++) Containers.Add(o.Containers[i].Clone());
            Entry = o.Entry; Exit = o.Exit; HasExit = o.HasExit;
            BackDoor = o.BackDoor; HasBackDoor = o.HasBackDoor;
            Round = o.Round; Outcome = o.Outcome;
            Stats = o.Stats.Clone();
            RecordEvents = false;
        }


        public bool ObjectiveDone
        {
            get
            {
                if (_wasDone) return true;
                if (Objective == RoomObjective.Clear) return Cleared;
                if (Objective == RoomObjective.Sneak) return _reachedExit;
                if (Objective == RoomObjective.Trade) return TradeDone();
                bool any = false;
                foreach (Container c in Containers)
                {
                    if (!c.Marked) continue;
                    any = true;
                    if (!c.Searched) return false;
                }
                return any;
            }
        }


        public Loadout Carry() { return Carry(Player); }


        public Loadout Carry(Unit p)
        {
            return new Loadout
            {
                Left = p.Hands[0] == null ? null : p.Hands[0].Clone(),
                Right = p.Hands[1] == null ? null : p.Hands[1].Clone(),

                Worn = p.Kit != null ? p.Kit.CopyPieces() : null,
                LaserPen = p.LaserPen,
                Keys = KeyCards.Copy(p.Keys),
                Fabrics = p.Fabrics,
                FabricPcts = p.FabricPcts,
                Grenades25By = UnderRounds.Copy(p.Grenades25By),
                FlatArmor = p.Armor,
                ArmorWeight = p.ArmorWeight,
                Hp = CarriedHp(p), Pain = p.Pain, Bleeding = p.Bleeding, BleedLeft = p.Bleeding ? p.BleedLeft : 0,
                HealPct = HealPct,
                SaltsUsed = p.SaltsUsed, LightInjury = p.LightInjury, HeavyInjury = p.HeavyInjury,
                Luck = p.Luck, LuckSaves = p.LuckSaves,
                Items = (int[])p.Items.Clone(),
                UsesLeft = p.UsesLeft,
                Crowbar = HasCrowbar, Wire = HasWire, WireCutter = HasWireCutter,
                Dressing = Dressing.Leaving(p.Dressing, _wasDone),
                Incision = _cutRoom && ObjectiveDone ? null : p.Incision == null ? null : p.Incision.Clone(),
                Toolbox = p.Toolbox, RatTraps = p.Traps,
                UtilityLight = p.UtilityLight, UtilityBlade = p.UtilityBlade, UtilityCrowbar = p.UtilityCrowbar,
                Stamina = p.Stamina,
                Passives = p.Passives,
                UtilityHand = p.UtilityHand,
                Ammo = new Dictionary<int, int>(p.Ammo),
                Cells = p.Cells == null ? null : new List<CellCharge>(p.Cells),
                Needs = LeaveNeeds(p.Needs),
                Intake = p.Intake == null ? new Intake() : p.Intake.LeaveRoom(),
                Streaks = _you.Clone()
            };
        }


        private int CarriedHp(Unit p)
        {
            Intake st = p.Intake;
            return st != null && st.SteroidRooms == 1 && p.Hp > Cfg.PlayerMaxHp ? Cfg.PlayerMaxHp : p.Hp;
        }


        private static Needs LeaveNeeds(Needs n)
        {
            if (n == null) return null;
            Needs o = n.Clone();
            o.LeaveRoom();
            return o;
        }


        public Battle Clone(ulong seed)
        {
            Battle outcome = new Battle(this, seed);
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                NRD.HivePreview.After(this, outcome);
                NRD.CopySalvage.After(this, outcome);
            }
#endif
            return outcome;
        }




        // A move can reveal the player and draw cards through Replan before
        // the next turn. Preview those same draws without advancing live RNGs.
        internal Battle PreviewMove(BattleAction move)
        {
            Battle sim = Clone(_rng.State);
            sim._replan.SetState(_replan.State);
            sim._alert.SetState(_alert.State);
            sim._trait.SetState(_trait.State);
            sim._spread.SetState(_spread.State);
            sim._pierce.SetState(_pierce.State);
            sim._gear.SetState(_gear.State);
            sim._crit.SetState(_crit.State);
            sim._drink.SetState(_drink.State);
            sim._claimed.UnionWith(_claimed);
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.MovementSelection.CopyHiveMoves(this, sim);
#endif
            // The UI reports the alarm range separately via PreviewMoveAlert.
            sim.AlertSolid = -100000;
            return sim.Apply(move) ? sim : null;
        }

        public ulong RngSig()
        {
            unchecked
            {
                ulong h = 1469598103934665603UL;
                h = (h ^ (_rng == null ? 0UL : _rng.State)) * 1099511628211UL;
                h = (h ^ (_spread == null ? 0UL : _spread.State)) * 1099511628211UL;
                h = (h ^ (_drink == null ? 0UL : _drink.State)) * 1099511628211UL;
                h = (h ^ (_gear == null ? 0UL : _gear.State)) * 1099511628211UL;
                h = (h ^ (_pierce == null ? 0UL : _pierce.State)) * 1099511628211UL;
                h = (h ^ (_replan == null ? 0UL : _replan.State)) * 1099511628211UL;
                h = (h ^ (_crit == null ? 0UL : _crit.State)) * 1099511628211UL;
                h = (h ^ (_alert == null ? 0UL : _alert.State)) * 1099511628211UL;
                h = (h ^ (_trait == null ? 0UL : _trait.State)) * 1099511628211UL;
                return h;
            }
        }



        public Unit Find(int id)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return FindBase(id);
            Unit outcome = FindBase(id);
            NRD.PatientLookup.After(this, id, ref outcome);
            return outcome;
        }

        private Unit FindBase(int id)
#endif
        {
            for (int i = 0; i < Units.Count; i++) if (Units[i].Id == id) return Units[i];
            return null;
        }




        public List<Unit> Allies
        {
            get
            {
                var l = new List<Unit>(1);
                for (int i = 0; i < Units.Count; i++) if (Units[i].IsAlly) l.Add(Units[i]);
                return l;
            }
        }






        public Unit TargetFor(Unit enemy)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                Unit outcome = default;
                if (!NRD.CalibrationTarget.Allow(enemy, ref outcome)) return outcome;
            }
#endif
            Unit best = null;
            int bestD = int.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit a = Units[i];
                if (!a.IsAlly || a.Down) continue;
                int d = enemy != null ? Grid.Distance(enemy.Pos, a.Pos) : 0;
                if (d < bestD) { best = a; bestD = d; }
            }
            return best ?? Player;
        }


        public Unit ActorOf(BattleAction a)
        {
            Unit u = Player != null && a.ActorId == Player.Id ? Player : Find(a.ActorId);
            return u != null && u.IsAlly ? u : null;
        }


        private Dictionary<int, Unit> _goneUnits = new Dictionary<int, Unit>();


        public Unit FindAny(int id)
        {
            Unit u = Find(id);
            if (u != null) return u;
            _goneUnits.TryGetValue(id, out u);
            return u;
        }




        public Unit UnitAt(Pos p)
        {
            Unit captive = null;
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].Pos != p) continue;
                if (!Units[i].Down) return Units[i];
                if (Units[i].Captive && captive == null) captive = Units[i];
            }
            return captive;
        }


        private bool BlockerAt(Pos p) { Unit u = UnitAt(p); return u != null && !u.Captive; }


        public bool IsOccupied(Pos p) { return BlockerAt(p) || ClosedDoorAt(p) || AlarmBlocks(p); }

        public bool ClosedDoorAt(Pos p)
        {
            for (int i = 0; i < Doors.Count; i++)
                if (!Doors[i].Open && Doors[i].Pos == p) return true;
            return false;
        }






        public bool CanSee(Pos a, Pos b)
        {
            if (SmokeHides(a, b)) return false;
            return Grid.LineOfSight(a, b, SightBlocker);
        }


        public bool TraceSightNow(Pos a, Pos b, out Pos blockedAt)
        {
            if (SmokeHides(a, b)) { blockedAt = SmokeAt(a) ? a : b; return false; }
            return Grid.TraceSight(a, b, SightBlocker, out blockedAt);
        }


        private Func<Pos, bool> SightBlocker { get { return Smoke.Count > 0 ? (Func<Pos, bool>)SightBlockAt : ClosedDoorAt; } }

        private bool SightBlockAt(Pos p) { return ClosedDoorAt(p) || SmokeAt(p); }


        public bool SmokeHides(Pos a, Pos b)
        {
            return Smoke.Count > 0 && a != b && !Grid.Adjacent(a, b) && (SmokeAt(a) || SmokeAt(b));
        }


        public bool SmokeAt(Pos p)
        {
            if (!Grid.InBounds(p)) return false;
            Terrain t = Grid.Get(p);
            if (t == Terrain.FullCover || t == Terrain.Void) return false;
            for (int i = 0; i < Smoke.Count; i++)
                if (GrenadeRing(Smoke[i].Center, p) <= Smoke[i].Radius) return true;
            return false;
        }






        public int CoverCut(Pos from, Pos at) { return CoverCutAt(from.X, from.Y, at); }


        private int CoverCutAt(double bx, double by, Pos at)
        {
            double dx = at.X - bx, dy = at.Y - by, d = Math.Max(0.5, Math.Sqrt(dx * dx + dy * dy));
            double p0 = Ballistics.BaseHitRaw(Cfg, Cfg.BallisticRefHitPct, 0, 5, 0, d);
            CoverShot g = CoverGeometry.Solve(Cfg, Grid, ClosedDoorAt, bx, by, at, p0, false);
            if (!g.Any) return 0;
            return Math.Max(0, (int)Math.Round(Math.Min(100.0, p0) - g.Hit));
        }


        public bool CoverAgainst(Pos from, Pos at) { return CoverCut(from, at) > 0; }


        public bool CornerCoverOnly(Pos from, Pos at)
        {
            return CoverGeometry.BoxesBeside(Grid, at).Count == 0;
        }











        public Pos ShotOrigin(Unit shooter, Pos stand, Pos at, Unit ignore = null)
        {
            if (!Cfg.PeekShots) return stand;
            return Grid.ShotOrigin(stand, at, ClosedDoorAt, c =>
            {
                Unit o = UnitAt(c);
                return (o != null && o != shooter && o != ignore) || AlarmBlocks(c);
            });
        }


        public bool CanShoot(Unit shooter, Pos stand, Pos at, Unit ignore = null)
        {
            return CanSee(ShotOrigin(shooter, stand, at, ignore), at);
        }





        public int ShotCover(Unit shooter, Pos stand, Pos at, Unit ignore = null)
        {
            Pos o = ShotOrigin(shooter, stand, at, ignore);
            return CoverCutAt(0.5 * (stand.X + o.X), 0.5 * (stand.Y + o.Y), at);
        }






        public bool StepToward(Pos target, int keep, out Pos step)
        {
            step = Player.Pos;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(Player.Pos, _occupied, 99, parent);
            int goal = -1;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] <= 0 || Grid.Distance(Grid.At(i), target) != keep) continue;
                if (goal < 0 || dist[i] < dist[goal]) goal = i;
            }
            if (goal < 0) return false;
            int max = MoveCellsOf(Player);
            while (dist[goal] > max) goal = parent[goal];
            step = Grid.At(goal);
            return true;
        }

        public int MoveCellsOf(Unit u)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return MoveCellsOfBase(u);
            int trackerSlowState = default;
            try
            {
                NRD.TrackerSlow.Before(this, u, out trackerSlowState);
                int outcome = MoveCellsOfBase(u);
                return outcome;
            }
            finally
            {
                NRD.TrackerSlow.Restore(u, trackerSlowState);
            }
        }

        private int MoveCellsOfBase(Unit u)
#endif
        {
            if (!u.IsAlly) return MoveOf(u);
            int cells;
            switch (u.ArmorWeight)
            {
                case ArmorWeight.None: case ArmorWeight.Medium: cells = Cfg.MoveCellsNoArmor; break;
                case ArmorWeight.Heavy: cells = Cfg.MoveCellsHeavy; break;
                default: cells = Cfg.MoveCells; break;
            }
            if (HoldsShield(u)) cells = Math.Max(1, cells - Cfg.ShieldMoveCut);

            if (u.HobbledRound > 0 && u.HobbledRound == Round) cells = Math.Max(1, cells - Cfg.CardHobbleCells);
            return cells + DreamMoveBonus(u);
        }

        public int ChargeCellsOf(Unit u)
        {
            int cells;
            switch (u.ArmorWeight)
            {
                case ArmorWeight.None: case ArmorWeight.Medium: cells = Cfg.ChargeCellsNoArmor; break;
                case ArmorWeight.Heavy: cells = Cfg.ChargeCellsHeavy; break;
                default: cells = Cfg.ChargeCells; break;
            }
            return cells + DreamMoveBonus(u);
        }


        public List<Pos> ReachableCells(int maxCells)
        {
            int[] dist = Grid.Flood(Player.Pos, _occupied, maxCells, null);
            var list = new List<Pos>();
            for (int i = 0; i < dist.Length; i++) if (dist[i] > 0) list.Add(Grid.At(i));
            return list;
        }





        public List<Pos> ReachableTwoMoves()
        {
            var list = new List<Pos>();
            int first = MoveCost(), m = MoveCellsOf(Player);
            if (Player.AP < first) return list;
            int left = Player.AP - first;
            Pos me = Player.Pos;
            var seen = new HashSet<Pos>();
            foreach (Pos c in ReachableCells(m))
            {
                if (seen.Add(c)) list.Add(c);
                if (left < MoveCostFrom(c)) continue;
                int[] dist = Grid.Flood(c, q => !(q == me) && _occupied(q), m, null);
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] < 0) continue;
                    Pos q = Grid.At(i);
                    if (!(q == me) && seen.Add(q)) list.Add(q);
                }
            }
            return list;
        }






        public bool LightOn { get { return LightOnOf(Player); } }


        public bool LightOnOf(Unit a)
        {
            for (int i = 0; i < a.Hands.Length; i++)
                if (a.Hands[i] != null && a.Hands[i].Lights) return true;
            return a.UtilityLight;
        }

        public WeaponSpec WeaponInHand(int hand) { return WeaponInHand(ActingAlly, hand); }


        public WeaponSpec WeaponInHand(Unit u, int hand)
        {
            if (hand < 0) return _unarmed;
            if (hand >= u.Hands.Length || u.Hands[hand] == null) return null;
            return u.Hands[hand].Weapon;
        }

        public int PainHitPenalty(Unit u)
        {
            if (!u.FeelsPain) return 0;
            if (u.Pain >= Cfg.PainSevereFrom) return Cfg.PainSevereHitPenalty;
            if (u.Pain >= Cfg.PainHurtFrom) return Cfg.PainHurtHitPenalty;
            return 0;
        }

        public int MeleeHitChance() { return PreviewMelee().Chance; }
        public int MeleeHitChance(Unit target) { return PreviewMelee(target).Chance; }

        public int MeleeHitChance(Unit target, int hand) { return PreviewMelee(target, hand).Chance; }


        public MeleeOdds PreviewMelee() { return PreviewMelee(null); }


        public MeleeOdds PreviewMelee(Unit target) { return PreviewMelee(target, -1); }




        public MeleeOdds PreviewMelee(Unit target, int hand) { return PreviewMeleeWith(target, hand, null); }


        internal MeleeOdds PreviewMeleeWith(Unit target, int hand, WeaponSpec weapon) { return PreviewMeleeWith(target, hand, weapon, false); }


        public MeleeOdds PreviewLightMelee(Unit target, int hand) { return PreviewMeleeWith(target, hand, null, true); }

        private MeleeOdds PreviewMeleeWith(Unit target, int hand, WeaponSpec weapon, bool light)
        {
            int keep = _swingCost;
            if (keep == 0 && hand >= 0) _swingCost = MeleeCost(WeaponInHand(hand));
            int jitter = JitterPenalty(ActingAlly);
            _swingCost = keep;
            var o = new MeleeOdds
            {
                Base = Cfg.MeleeHit,
                PainPenalty = PainHitPenalty(ActingAlly),
                JitterPenalty = jitter,
                NeedsPenalty = NeedsHitPenalty(ActingAlly),
                DazePenalty = DazeHitPenalty(ActingAlly),
                DazzleBonus = DazzleBonus(target),
                Luck = LuckHit,
                HandHit = ActingAlly.UtilityHand != null ? ActingAlly.UtilityHand.Hit : 0,
            };
            WeaponSpec hw = hand >= 0 ? WeaponInHand(hand) : null;
            if (MeleeAimed(hw, hand)) { o.AimBonus = AimHitFor(hw); o.AimDamage = AimedDamageFor(hw, 0); }

            WeaponSpec mw = weapon ?? WeaponInHand(hand);
            if (mw == null || mw.IsGun) mw = _unarmed;
            o.WeaponHit = mw.MeleeHitMod + (mw.DrawFirstHit > 0 && ActingAlly.QuickDrawRound == Round ? mw.DrawFirstHit : 0);
            o.DodgePenalty = target != null ? (int)Math.Round(DodgeTotal(target, 0)) : 0;
            o.Open = o.Base - o.PainPenalty - o.JitterPenalty - o.NeedsPenalty - o.DazePenalty + o.DazzleBonus + o.AimBonus + o.Luck + o.HandHit + o.WeaponHit;
            o.Odds = YourOdds(o.Open, o.DodgePenalty, target);
            o.Chance = o.Odds.P;
            if (target != null)
            {

                o.CritStyle = mw.Style;
                o.CritComposure = Composure(target);
                o.CritImmune = CritImmune(target);
                o.CritPermille = CritChance(mw, target);

                int md = mw.Damage + BoozeMelee(mw) + RamBonus(mw, ActingAlly);
                DamageCalc raw = MeleeAimed(mw, hand) ? AimedCalcWith(Cfg, md, 1, 0) : DamageCalc.Of(md);
                if (light && mw.LightPct != 100) raw = raw.Pct(mw.LightPct);
                raw = HandMelee(raw);
                ArmorStrike ms = StrikeOf(mw, AmmoKind.Standard);
                o.Damage = ArmorCut(raw, target, ms);
                o.Sneak = SneakOn(target) && !mw.Has(MeleeFx.Ram);
                if (o.Sneak) o.SneakDamage = ArmorCut(raw.Mul(Cfg.SneakMultiplier * (100 + mw.SneakPlusPct), 100), target, ms);
            }
            return o;
        }


        public int LuckHit { get { return Luck.HitMod(ActingAlly.Luck + (ActingAlly.Needs != null && ActingAlly.Needs.LuckRooms > 0 ? Cfg.LuxuryLuck : 0), Cfg); } }


        public int JitterPenalty(Unit u) { return CaffeineJitter(u) + AshPenalty(u); }





        public int DazeHitPenalty(Unit u) { return (u != null && u.IsAlly && u.Intake != null ? u.Intake.Daze : 0) + PowderDazeHit(u); }


        public int ShotHitChance(int hand, Unit target, int shotIndex) { return ShotHitChance(hand, target, shotIndex, false); }


        public int ShotHitChance(int hand, Unit target, int shotIndex, bool switched)
        {
            WeaponSpec w = WeaponInHand(hand);
            int layers = AimedAt(hand, target) ? AimLayers : 0;
            if (shotIndex > 0) layers = 0;
            return YourShotOdds(w, target, layers, shotIndex, switched && shotIndex > 0 ? Cfg.SweepSwitchPenalty : 0).P;
        }






        private HitOdds YourShotOdds(WeaponSpec w, Unit target, int layers, int shotIndex, int extra = 0, int pull = 0)
        {
            return ShotOddsAt(ActingAlly, ActingAlly.Pos, w, target.Pos, layers, YourM(w, target, shotIndex, extra, pull));
        }


        private int YourM(WeaponSpec w, Unit target, int shotIndex, int extra, int pull = 0)
        {
            return -JitterPenalty(ActingAlly) - NeedsHitPenalty(ActingAlly) - DazeHitPenalty(ActingAlly) - YourRecoil(w, shotIndex, pull) - _shotPenalty + DazzleBonus(target) + LuckHit + SmokeHit + HandUse.GunHit(ActingAlly, target, Round, Cfg) - extra - BodyParts.Aimed(this, ActingAlly, w, target).HitCost(Cfg);
        }






        public int[] HitCurve(WeaponSpec w, int layers)
        {
            return Ballistics.HitCurve(Cfg, w, layers, RangeMaxFor(ActingAlly, w));
        }


        private int ShotParts(WeaponSpec w, int hand, Unit target, out int range, out int cover, out int pain, out int aim)
        {
            aim = AimedAt(hand, target) ? AimHitFor(w) : 0;
            return ShotPartsFrom(ActingAlly, ActingAlly.Pos, w, target.Pos, out range, out cover, out pain);
        }







        private int ShotPartsFrom(Unit shooter, Pos stand, WeaponSpec w, Pos at, out int range, out int cover, out int pain)
        {
            int d = Grid.RangeCells(stand, at);
            range = 0;
            int rmax = RangeMaxFor(shooter, w);
            if (d > rmax) range += (d - rmax) * w.FalloffPerCell;
            if (d < w.RangeMin) range += w.PointBlankPenalty;
            if (w.Shotgun) range -= d <= 1 ? Cfg.ShotgunCloseBonus1 : d == 2 ? Cfg.ShotgunCloseBonus2 : 0;
            cover = 0;
            pain = PainHitPenalty(shooter);
            return w.HitPct - SpareMagPenalty(shooter, w);
        }





        public ShotPreview PreviewShot(int hand, Unit target)
        {
            bool own = _swingCost == 0;
            if (own) _swingCost = ShotCost(HandWeapon(ActingAlly, hand));
            try { return PreviewShotFor(hand, target); }
            finally { if (own) _swingCost = 0; }
        }


        private ShotPreview PreviewShotBy(Unit a, int hand, Unit target)
        {
            Unit keep = _previewShooter;
            _previewShooter = a;
            try { return PreviewShot(hand, target); }
            finally { _previewShooter = keep; }
        }

        private ShotPreview PreviewShotFor(int hand, Unit target)
        {
            Pos origin = ShotOrigin(ActingAlly, ActingAlly.Pos, target.Pos);
            var v = new ShotPreview { From = origin, Stand = ActingAlly.Pos, Peek = origin != ActingAlly.Pos, BlockedAt = target.Pos, Distance = Grid.RangeCells(ActingAlly.Pos, target.Pos) };
            HeldItem held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return v;
            WeaponSpec w = held.Weapon;
            v.HasGun = true;
            v.Loaded = held.Loaded > 0;
            v.Jammed = held.Jammed;
            v.NeedsBolt = held.NeedsBolt;
            v.JamPermille = JamChance(w);
            v.Care = w.Care;
            v.CritPermille = CritChance(w, target);
            v.CritStyle = w.Style; v.CritComposure = Composure(target); v.CritImmune = CritImmune(target);
            v.Aim = target.Pos;
            v.Visible = TraceSightNow(origin, target.Pos, out v.BlockedAt);
            int layers = AimedAt(hand, target) ? AimLayers : 0;
            YourHitRows(ref v, hand, target, w, layers, 0, 0, 0);
            BodyPartDef part = BodyParts.Aimed(this, ActingAlly, w, target);
            v.Mode = w.ModeNow;
            v.Damage = ShotDamage(w, AimedAt(hand, target), target, held.Rounds, v.Distance, 1, part.DamagePct(Cfg));
            v.OverPenCut = OverPenCut(w, target);
            v.AimOverflow = ShotOverflow(w, target, layers);
            v.AimOverflowBonus = v.AimOverflow * Weapons.OverflowPct(Cfg, w);
            v.Rounds = held.Rounds;
            v.Shots = ShotsNow(w, held.Loaded);
            if ((w.Special & GunSpecial.LastRound) != 0 && !w.Shotgun && !v.CritImmune && held.Loaded == 1 && (held.FullMag || held.Capacity == 1))
                v.CritPermille = 1000;

            v.AimStacks = AimedAt(hand, target) ? AimLayers : 0;
            v.BipodBlocked = BipodBlocks(target);
            v.Sneak = RangedSneak(w, target);
            if (v.Sneak) v.SneakDamage = ShotDamage(w, AimedAt(hand, target), target, held.Rounds, w.Shotgun ? ShotgunBand(ActingAlly, ActingAlly.Pos, target.Pos) : v.Distance, Cfg.RangedSneakMultiplier, part.DamagePct(Cfg));
            v.PierceId = -1;
            if (w.FiresGrenade) { GrenadePreview(ref v, hand, held, origin, target.Pos); return v; }
            if (w.Shotgun)
            {


                v.Shotgun = true;
                v.FanCells = ShotgunCells(ActingAlly.Pos, origin, target.Pos, w);
                v.Fan = YourPelletFan(w, AimedAt(hand, target), held.Rounds, origin, target.Pos, target, v.FanCells, v.Shots);
                v.AimOverflow = v.AimOverflowBonus = 0;
                v.Strays = new List<StrayOdds>();
            }
            else if (v.Visible)
            {
                int h = hand;

                Unit[] who = ShotTargets(origin, target, v.Shots, v.Mode);
                if (v.Mode == FireMode.Sweep) { v.SweepIds = new int[v.Shots]; for (int i = 0; i < v.Shots; i++) v.SweepIds[i] = who[i].Id; }


                var lines = new ShotLine[v.Shots];
                v.Recoil = new int[v.Shots];
                for (int i = 0; i < v.Shots; i++)
                {
                    lines[i] = YourLine(h, who[i], i, i > 0 && who[i] != who[i - 1], origin);
                    v.Recoil[i] = YourRecoil(w, i, v.Shots);
                }
                int blocker;
                v.Strays = BulletOdds(lines, out v.ShotChances, out blocker);

                if (lines.Length == 1 && lines[0].OnlyTarget) v.Strays.Clear();

                v.BlockPct = Math.Max(0, lines[0].Chance - v.ShotChances[0]);
                v.BlockerId = v.BlockPct > 0 ? blocker : -1;
                v.Chance = v.ShotChances[0];
                v.LaterDamage = ShotDamage(w, false, target, held.Rounds, v.Distance, 1, part.DamagePct(Cfg));

                if (UtilFx().Pierce && ShieldFor(who[0]) == null) v.PierceId = PierceOdds(lines[0], out v.PiercePct);
            }
            else v.Strays = new List<StrayOdds>();
            ShieldPreview(ref v, w, hand, held, target);
            if (w.Shotgun) ShotgunTargetPreview(ref v, hand, held, target);
            return v;
        }





        internal void YourHitRows(ref ShotPreview v, int hand, Unit target, WeaponSpec w, int layers, int shotIndex, int extra, int pull)
        {
            v.Base = ShotParts(w, hand, target, out v.RangePenalty, out v.CoverPenalty, out v.PainPenalty, out v.AimBonus);
            if (layers <= 0) v.AimBonus = 0;
            v.MagPenalty = SpareMagPenalty(ActingAlly, w);
            v.Base += v.MagPenalty;
            int m = YourM(w, target, shotIndex, extra, pull);
            v.CoverPenalty = CoverRow(ActingAlly, ActingAlly.Pos, w, target.Pos, layers, m);
            v.CornerCover = v.CoverPenalty > 0 && CornerCoverOnly(ActingAlly.Pos, target.Pos);
            v.JitterPenalty = JitterPenalty(ActingAlly);
            v.NeedsPenalty = NeedsHitPenalty(ActingAlly);
            v.DazePenalty = DazeHitPenalty(ActingAlly);
            v.DazzleBonus = DazzleBonus(target);
            v.Luck = LuckHit;
            v.SmokeBonus = SmokeHit;
            v.NightBlind = NightBlindHit(target);
            v.HandBonus = HandUse.GunHit(ActingAlly, target, Round, Cfg);
            v.RecoilNow = Recoil.Applies(w) ? YourRecoil(w, shotIndex, pull) : 0;
            v.AimStacks = layers;


            if (layers > 0 && Ballistics.Uses(w)) v.AimBonus = (int)Math.Round(w.HitPct * Ballistics.AimMul(Cfg, layers)) - w.HitPct;
            HitCalc hc = HitCalcFor(ActingAlly, ActingAlly.Pos, ShotOrigin(ActingAlly, ActingAlly.Pos, target.Pos), w, target.Pos, layers, m);
            HitOdds odds = YourOdds(hc.Open, hc.Dodge, target);
            v.Chance = odds.P; v.FirstPct = odds.A; v.DodgePct = odds.G; v.DodgeSum = (int)Math.Round(hc.Dodge);
            BodyPartDef part = BodyParts.Aimed(this, ActingAlly, w, target);
            v.Part = part.Part;
            v.PartPenalty = part.HitCost(Cfg);

            int own = v.Base - v.PartPenalty - v.PainPenalty - v.JitterPenalty - v.NeedsPenalty - v.DazePenalty - v.MagPenalty + v.AimBonus + v.DazzleBonus + v.Luck + v.SmokeBonus + v.HandBonus - v.NightBlind - _shotPenalty - v.RecoilNow - extra;
            if (Ballistics.Uses(w))
            {

                int body;
                SplitAtBody(ActingAlly, ActingAlly.Pos, w, target.Pos, layers, m, out body, out v.DodgePenalty, out v.RangeCapped, out v.DodgeAccuracy, out v.DodgeAim);

                v.CapPenalty = v.RangeCapped ? Math.Max(0, own - body) : 0;
                v.RangePenalty = own - v.CapPenalty - body;
                v.HitTotal = body;
            }
            else v.RangePenalty = FoldRange(w, own - v.CoverPenalty - Math.Min(0, v.DodgeSum), hc.Open - Math.Min(0, v.DodgeSum), HitFloorVs(target), YourHitCap()) + Math.Min(0, v.DodgeSum);
        }


        internal ShotPreview EnemyHitRows(Unit u, WeaponSpec w, Unit t, int shotIndex, int pull)
        {
            var v = new ShotPreview { Stand = u.Pos, Distance = Grid.RangeCells(u.Pos, t.Pos), HasGun = true };
            v.Base = ShotPartsFrom(u, u.Pos, w, t.Pos, out v.RangePenalty, out v.CoverPenalty, out v.PainPenalty);
            int m = t.IsAlly ? EnemyM(u, w, shotIndex, pull) : AllyM(u, w, shotIndex, pull);
            v.CoverPenalty = CoverRow(u, u.Pos, w, t.Pos, 0, m);
            v.CornerCover = v.CoverPenalty > 0 && CornerCoverOnly(u.Pos, t.Pos);
            v.DazzlePenalty = DazzlePenalty(u);
            v.WoundPenalty = BodyParts.HitLoss(Cfg, u);
            v.Luck = t.IsAlly ? -LuckHit : 0;
            v.RecoilNow = Recoil.Applies(w) ? FoeRecoil(u, w, shotIndex, pull) : 0;
            FoeHitOdds(ref v, u, u.Pos, w, t.Pos, t, m);
            int bonus = t.IsAlly ? EnemyHitBonus + CardHitBonus(u) : 0;
            v.RangePenalty = FoeRangeRow(ref v, u, w, t, v.Base - v.CoverPenalty - v.PainPenalty - v.DazzlePenalty + v.Luck + bonus - v.RecoilNow);
            return v;
        }


        private void FoeHitOdds(ref ShotPreview v, Unit u, Pos stand, WeaponSpec w, Pos at, Unit t, int m)
        {
            HitCalc hc = HitCalcFor(u, stand, ShotOrigin(u, stand, at), w, at, 0, m);
            HitOdds o = FoeOdds(hc.Open, hc.Dodge, u, t);
            v.Chance = o.P; v.FirstPct = o.A; v.DodgePct = o.G; v.DodgeSum = (int)Math.Round(hc.Dodge);
            v.OpenRaw = hc.Open;
        }


        private int FoeRangeRow(ref ShotPreview v, Unit u, WeaponSpec w, Unit t, int others)
        {
            int neg = Math.Min(0, v.DodgeSum);
            return FoldRange(w, others - neg, v.OpenRaw - neg, HitFloorVs(t), Cfg.HitMax + ArmorCapCut(u)) + neg;
        }





        private void ShotgunTargetPreview(ref ShotPreview v, int hand, HeldItem held, Unit target)
        {
            FanHit me = default(FanHit);
            bool found = false;
            foreach (FanHit f in v.Fan) if (f.UnitId == target.Id) { me = f; found = true; break; }
            v.Chance = found ? me.AnyHitPct : 0;
            v.Damage = found ? me.AvgDamage : 0;
            v.LaterDamage = v.Damage;
            if (found) v.CritPermille = me.CritPermille;
            if (v.Sneak)
            {
                Unit recv = ShieldFor(target) ?? target;
                bool aimed = AimedAt(hand, target);
                double avg, any;
                int mn, mx;
                int barrels = v.Shots;
                Func<int, int> sneakDmg = k => BarrelDamage(held.Weapon, aimed, recv, held.Rounds, k, barrels, Cfg.RangedSneakMultiplier);
                if (me.Dist != null) PelletStatsOf(me.Dist, sneakDmg, out avg, out mn, out mx, out any);
                else PelletStats(me.PelletOdds, me.Pellets, sneakDmg, out avg, out mn, out mx, out any);
                v.SneakDamage = (int)Math.Round(avg);
            }
        }





        private void ShieldPreview(ref ShotPreview v,WeaponSpec w, int hand, HeldItem held, Unit target)
        {
            Unit sh = ShieldFor(target);
            if (sh == null) return;
            v.ShieldId = sh.Id;
            bool aimed = AimedAt(hand, target);
            int dist = w.Shotgun ? ShotgunBand(ActingAlly, ActingAlly.Pos, target.Pos) : v.Distance;
            v.Damage = ShotDamage(w, aimed, sh, held.Rounds, dist, 1);
            v.OverPenCut = OverPenCut(w, sh);
            v.LaterDamage = ShotDamage(w, false, sh, held.Rounds, dist, 1);
            v.Sneak = false; v.SneakDamage = 0;
            v.CritPermille = CritChance(w, sh);
            v.CritComposure = Composure(sh); v.CritImmune = CritImmune(sh);
        }






        private static int FoldRange(WeaponSpec w, int others, int raw, int lo, int hi)
        {
            if (!Ballistics.Uses(w)) return others - raw;
            if (raw >= hi) return others >= hi ? 0 : others - hi;
            if (raw <= lo) return others <= lo ? 0 : others - lo;
            return others - raw;
        }





        private int Clamp(int hit, Unit shooter = null, Unit target = null) { if (_mercSureHit && shooter != null && !shooter.IsAlly) return 100; return Math.Max(HitFloorVs(target), Math.Min(Cfg.HitMax + ArmorCapCut(shooter), hit)); }

        private int ClampYou(int hit, Unit target = null) { return Math.Max(HitFloorVs(target), Math.Min(YourHitCap(), hit)); }

        private int YourHitCap() { return Cfg.YourHitMax + ArmorCapCut(ActingAlly); }

        private int HitFloorVs(Unit target) { return Math.Max(Cfg.HitMin, ArmorFloor(target)); }





        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds)
        {
            return ShotDamage(w, aimed, target, rounds, Grid.RangeCells(ActingAlly.Pos, target.Pos));
        }


        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance)
        {
            return ShotDamage(w, aimed, target, rounds, distance, 1);
        }


        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance, int mult)
        {
            return ShotDamage(w, aimed, target, rounds, distance, mult, 100);
        }


        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance, int mult, int critPct)
        {
            DamageCalc raw = ShotRaw(w, aimed, target, rounds, distance).Mul(Math.Max(1, mult), 1).Pct(critPct);
            return ArmorCut(raw, target, StrikeOf(w, rounds));
        }





        private DamageCalc ShotRaw(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance, bool stray = false)
        {
            int layers = aimed ? AimLayers : 0;
            DamageCalc d = AimedCalcWith(Cfg, BaseDamage(w, distance), layers, stray ? 0 : ShotOverflow(w, target, layers), w);
            int sixths = OverPenSixths(w, target);
            if (sixths < 6) d = d.Mul(sixths, 6);
            return d.Pct(AmmoDamagePct(rounds));
        }




        private int OverPenSixths(WeaponSpec w, Unit victim)
        {
            if (w == null || !w.IsGun || victim == null) return 6;
            return Cfg.Class(w.Kind).DamageSixths(Grid.RangeCells(ActingAlly.Pos, victim.Pos));
        }


        private int OverPenCut(WeaponSpec w, Unit victim) { return ((6 - OverPenSixths(w, victim)) * 100 + 3) / 6; }


        internal void StrayHurt(Unit victim, WeaponSpec w, AmmoKind rounds, int distance)
        {
            DamageCalc raw = ShotRaw(w, false, victim, rounds, distance, true);
            ArmorStrike s = StrikeOf(w, rounds);
            Hurt(victim, ArmorCut(raw, victim, s), WeaponClass.Gun, rounds == AmmoKind.NonLethal, Absorbed(raw, victim, s), strike: s);
        }


        public int AmmoDamagePct(AmmoKind rounds)
        {
            if (rounds == AmmoKind.NonLethal) return 100 - Cfg.NonLethalDamagePct;
            return 100;
        }


        public int ArmorCutPoints(int armor) { return Math.Max(0, armor) * Cfg.ArmorCutPerPiece; }


        public int ArmorCutPoints(Unit t) { return ArmorCutPoints(t.Armor) + Math.Max(0, t.HandCut); }


        public ArmorStrike StrikeOf(WeaponSpec w, AmmoKind rounds) { return ArmorDefs.StrikeOf(w, rounds, Cfg); }


        public ArmorStrike EnemyStrike(Unit u, WeaponSpec w) { return StrikeOf(w, AmmoKind.Standard); }


        public ArmorStrike MeleeStrikeOf(Unit u) { return ArmorDefs.MeleeClassStrike(u.AttackClass, Cfg); }




        private DamageCalc OverPenAp(DamageCalc raw, Unit t, ArmorStrike s) { return OverPenAp(raw, t.Kit, s); }

        private DamageCalc OverPenAp(DamageCalc raw, ArmorKit kit, ArmorStrike s)
        {
            return s.Ap && (kit == null || !kit.Guards) ? raw.Pct(Cfg.ArmorOverPenPct) : raw;
        }







        public int ArmorCut(DamageCalc raw, Unit t, ArmorStrike s, Pos? from = null)
        {
            ArmorKit kit = KitAgainst(t, from);
            DamageCalc d = OverPenAp(raw, kit, s).Sub(ArmorCutPoints(t));
            if (kit != null) d = kit.Absorb(d, s.Pierce, Cfg);
            return d.Ceil();
        }


        public int ArmorCut(DamageCalc raw, Unit t) { return ArmorCut(raw, t, default(ArmorStrike)); }
        public int ArmorCut(int raw, Unit t) { return ArmorCut(DamageCalc.Of(raw), t); }


        public int Absorbed(DamageCalc raw, Unit t, ArmorStrike s) { return Math.Max(0, OverPenAp(raw, t, s).Ceil() - ArmorCut(raw, t, s)); }
        public int Absorbed(DamageCalc raw, Unit t) { return Absorbed(raw, t, default(ArmorStrike)); }
        public int Absorbed(int raw, Unit t) { return Absorbed(DamageCalc.Of(raw), t); }





        internal int Incoming(Unit t, DamageCalc raw, out int absorbed, out int guarded) { return Incoming(t, raw, default(ArmorStrike), out absorbed, out guarded); }

        internal int Incoming(Unit t, DamageCalc raw, ArmorStrike s, out int absorbed, out int guarded, Unit from = null)
        {
            ArmorKit kit = KitAgainst(t, from != null ? from.Pos : (Pos?)null);
            DamageCalc over = OverPenAp(raw, kit, s);
            DamageCalc cut = over.Sub(ArmorCutPoints(t));
            if (kit != null) cut = kit.Absorb(cut, s.Pierce, Cfg);
            int noGuard = cut.Ceil();
            absorbed = Math.Max(0, over.Ceil() - noGuard);
            guarded = -1;
            if (!GuardReady(t) || noGuard <= 0) return noGuard;
            int dmg = cut.Pct(100 - Cfg.GuardBlockPct).Ceil();
            guarded = noGuard - dmg;
            return dmg;
        }


        internal bool HurtBy(Unit t, DamageCalc raw, WeaponClass cls, ArmorStrike s = default(ArmorStrike), Unit from = null)
        {
            int absorbed, guarded;
            int dmg = Incoming(t, raw, s, out absorbed, out guarded, from);
            return Hurt(t, dmg, cls, false, absorbed, false, guarded, strike: s);
        }






        public static ArmorWeight WeightOf(Loadout lo, RulesConfig c)
        {
            if (lo == null) return ArmorWeight.None;
            ArmorKit k = ArmorKit.Of(lo.Worn);
            return k != null ? k.Weight(c) : lo.ArmorWeight;
        }


        public static bool IsHeavy(Unit u) { return u != null && u.ArmorWeight == ArmorWeight.Heavy; }


        public static int ArmorCapCut(Unit u) { return u != null && u.Kit != null ? u.Kit.AccSum : 0; }


        public static int ArmorFloor(Unit u) { return u != null && u.Kit != null ? -u.Kit.DodgeSum : 0; }


        public static int ArmorDurOf(Unit u) { return u != null && u.Kit != null ? u.Kit.Dur : 0; }
        public static int ArmorMaxOf(Unit u) { return u != null && u.Kit != null ? u.Kit.Max : 0; }

        public static int ArmorTempOf(Unit u) { return u != null && u.Kit != null ? u.Kit.Temp : 0; }


        public static int TempOf(Unit u) { return ArmorTempOf(u) + (u != null && u.Dressing != null ? u.Dressing.Temp : 0); }


        private int SoakTemp(Unit t, int dmg)
        {
            if (dmg <= 0 || TempOf(t) <= 0) return 0;
            int soak = 0;
            if (ArmorTempOf(t) > 0)
            {
                ArmorKit k = t.Kit.Clone();
                soak = k.SoakTemp(dmg);
                t.Kit = k;
            }

            if (soak < dmg && t.Dressing != null && t.Dressing.Temp > 0)
            {
                Dressing d = t.Dressing.Clone();
                int take = Math.Min(dmg - soak, d.Temp);
                d.Temp -= take;
                t.Dressing = d;
                soak += take;
            }
            Emit(EventType.TempSoak, t.Id, TempOf(t), soak, t.Pos, t.Pos);
            return soak;
        }





        private void TearArmor(Unit t, int tear)
        {
            if (t.Kit == null || tear <= 0) return;
            int guardsBefore = GuardingPieces(t.Kit);
            ArmorKit k = t.Kit.Clone();
            int torn = k.Tear(tear);
            if (torn <= 0) return;
            t.Kit = k;
            Emit(EventType.ArmorHit, t.Id, k.Dur, torn, t.Pos, t.Pos);
            int guardsAfter = GuardingPieces(k);
            if (guardsAfter < guardsBefore) Emit(EventType.ArmorWorn, t.Id, 0, guardsAfter, t.Pos, t.Pos);
        }





        private int LinerSoakPain(Unit t, int share)
        {
            if (share <= 0 || !IsYou(t) || t.Kit == null || t.Kit.LinerDur <= 0) return 0;
            int guardsBefore = GuardingPieces(t.Kit);
            ArmorKit k = t.Kit.Clone();
            int soaked = k.SoakPain(share);
            t.Kit = k;
            Emit(EventType.LinerSoak, t.Id, k.Dur, soaked, t.Pos, t.Pos);
            int guardsAfter = GuardingPieces(k);
            if (guardsAfter < guardsBefore) Emit(EventType.ArmorWorn, t.Id, 0, guardsAfter, t.Pos, t.Pos);
            return soaked;
        }

        private static int GuardingPieces(ArmorKit k) { int n = 0; foreach (var p in k.Pieces) if (p.Guards) n++; return n; }


        public static bool PieceFixable(Unit u, int i) { return u.Kit != null && i >= 0 && i < u.Kit.Pieces.Length && u.Kit.Pieces[i].Fixable; }





        private void WearHeadscarfHit(Unit t)
        {
            if (MaskDur < 0 || Cfg.HeadscarfHitDur <= 0) return;
            int before = MaskDur;
            MaskDur = Math.Max(0, MaskDur - Cfg.HeadscarfHitDur);
            if (before > 0 && MaskDur == 0) Emit(EventType.MaskBroken, t.Id, 0, 0, t.Pos, t.Pos);
        }


        internal int ShotAbsorbed(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance, int mult = 1, int critPct = 100)
        {
            return Absorbed(ShotRaw(w, aimed, target, rounds, distance).Mul(Math.Max(1, mult), 1).Pct(critPct), target, StrikeOf(w, rounds));
        }




        public bool CanApply(BattleAction a, out string why) { return Run(a, true, out why); }


        public bool Apply(BattleAction a)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return ApplyBase(a);
            NRD.ReplayTurnOrders.Scope replayTurnOrdersState = default;
            try
            {
                NRD.RememberBeforeMove.Before(this, a);
                NRD.ReplayTurnOrders.Before(this, a, _claimed, out replayTurnOrdersState);
                bool outcome = ApplyBase(a);
                NRD.BattleMemory.After(this, a, outcome);
                NRD.SeeSalvage.After(this, outcome);
                NRD.AiTurnEnd.After(this, a, outcome);
                return outcome;
            }
            finally
            {
                NRD.ReplayTurnOrders.Restore(this, replayTurnOrdersState);
            }
        }

        private bool ApplyBase(BattleAction a)
#endif
        {
            string why;
            _actSeq++;
            if (a.Type == ActionType.FireMode || a.Type == ActionType.SetPart) return Run(a, false, out why);
            Unit actor = ActorOf(a);
            MoveUndo before = a.Type == ActionType.Move && RecordEvents && actor != null ? Snapshot(actor) : null;
            _actingAllyId = a.Type != ActionType.EndTurn ? (actor ?? Player).Id : -1;
            _missedUnaware.Clear(); _lastWalk = null; _lastWalkSkip = -1;
            AlertGraceSync();
            int apBefore = actor != null ? actor.AP : 0;
            bool ok = Run(a, false, out why);
            _actingAllyId = -1;
            if (ok && actor != null && a.Type != ActionType.EndTurn && !SpendsOnShot(a.Type)) actor.KickClock += Math.Max(0, apBefore - actor.AP);
            _swinging = false;

            if (ok && _lastWalk != null && _lastWalk.Count > 0) _alertMoved = true;
            if (ok && !IsOver && a.Type != ActionType.EndTurn) { Notice(); AlertAfterWalk(actor ?? Player); AlertAfterMiss(); RushNewHostiles(); }
            if (ok) AlertGraceSync();
            if (ok && !IsOver) NoteReporters();
            if (ok && !IsOver && Cleared) HoldSurvives();
            _missedUnaware.Clear(); _lastWalk = null;

            _undo = ok && before != null && !IsOver && UndoSafe(before) ? before : null;
            return ok;
        }






        private sealed class MoveUndo
        {
            public Pos Pos; public Dir Facing; public int AP; public int Events; public bool ReachedExit; public int SprintMoves; public int FreeSteps; public int FreeAimsUsed; public int KickClock;

            public int ActorId;

            public bool AlertMoved;
            public BattleStats Stats; public Mood[] Moods; public HashSet<int> Seen; public int WalkedRound;

            public int StepsRound, StepsRoundNo;
        }

        private MoveUndo _undo;

        public bool CanUndoMove { get { return _undo != null && !IsOver; } }


        private HashSet<int> SeenNow(Unit who)
        {
            var seen = new HashSet<int>();
            foreach (Unit u in Units) if (!u.IsAlly && !u.Down && CanSee(who.Pos, u.Pos)) seen.Add(u.Id);
            return seen;
        }

        private MoveUndo Snapshot(Unit actor)
        {
            var m = new MoveUndo
            {
                Pos = actor.Pos, WalkedRound = actor.WalkedRound, StepsRound = actor.StepsRound, StepsRoundNo = actor.StepsRoundNo, Facing = actor.Facing, AP = actor.AP, Events = Events.Count, ReachedExit = _reachedExit, SprintMoves = actor.SprintMoves, FreeSteps = actor.FreeSteps, FreeAimsUsed = actor.FreeAimsUsed, KickClock = actor.KickClock,
                ActorId = actor.Id, AlertMoved = _alertMoved, Stats = Stats.Clone(), Moods = new Mood[Units.Count], Seen = SeenNow(actor)
            };
            for (int i = 0; i < Units.Count; i++) m.Moods[i] = Units[i].Mood;
            return m;
        }

        private bool UndoSafe(MoveUndo m)
        {
            if (Events.Count != m.Events + 1 || Events[m.Events].Type != EventType.Moved) return false;
            if (_reachedExit != m.ReachedExit || Units.Count != m.Moods.Length) return false;
            for (int i = 0; i < Units.Count; i++) if (Units[i].Mood != m.Moods[i]) return false;
            Unit who = Find(m.ActorId);
            if (who == null) return false;
            foreach (int id in SeenNow(who)) if (!m.Seen.Contains(id)) return false;
            return true;
        }


        public bool UndoMove()
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return UndoMoveBase();
            bool outcome = UndoMoveBase();
            NRD.UndoVaultWalk.After(this, outcome);
            NRD.ForgetUndoneMove.After(this, outcome);
            return outcome;
        }

        private bool UndoMoveBase()
#endif
        {
            if (!CanUndoMove) return false;
            MoveUndo m = _undo;
            Unit who = Find(m.ActorId);
            if (who == null) return false;
            _undo = null;
            who.Pos = m.Pos; who.Facing = m.Facing; who.AP = m.AP; who.SprintMoves = m.SprintMoves; who.FreeSteps = m.FreeSteps;
            who.WalkedRound = m.WalkedRound; who.StepsRound = m.StepsRound; who.StepsRoundNo = m.StepsRoundNo;
            who.KickClock = m.KickClock;
            who.FreeAimsUsed = m.FreeAimsUsed;
            Stats = m.Stats;
            _alertMoved = m.AlertMoved;
            if (Events.Count > m.Events) Events.RemoveRange(m.Events, Events.Count - m.Events);
            return true;
        }





        private bool Run(BattleAction a, bool dry, out string why)
        {
            if (!IsAttack(a.Type)) return RunAction(a, dry, out why);
            List<Unit> held = StandCaptives();
            try { return RunAction(a, dry, out why); }
            finally { SeatCaptives(held); }
        }





        private static bool IsAttack(ActionType t)
        {
            switch (t)
            {
                case ActionType.Shoot: case ActionType.ShootAt: case ActionType.Band: case ActionType.Melee: case ActionType.LightMelee: case ActionType.KnockMelee:
                case ActionType.Charge: case ActionType.Zap: case ActionType.Throw: case ActionType.Volley: case ActionType.TwinStrike: case ActionType.Cqb:
                case ActionType.Pry: case ActionType.HandShot: case ActionType.Dazzle:
                    return true;
                default: return false;
            }
        }


        private List<Unit> StandCaptives()
        {
            List<Unit> held = null;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.Captive) continue;
                if (held == null) held = new List<Unit>();
                held.Add(u);
                u.Down = false;
                u.Body = BodyState.Up;
            }
            return held;
        }

        private void SeatCaptives(List<Unit> held)
        {
            if (held == null) return;
            foreach (Unit u in held)
            {
                if (u.Down) { u.Surrendered = false; continue; }
                u.Down = true;
                u.Body = BodyState.Fled;
                u.Bleeding = false;
                u.StunTurns = 0;
            }
        }

        private bool RunActionCore(BattleAction a, bool dry, out string why)
        {
            why = null;
            if (IsOver) { why = "over"; return false; }
            Unit actor = ActorOf(a);
            if (actor == null) { why = "actor"; return false; }
            if (PerkGunShy && IsGunAction(a.Type) && IsYou(actor)) { why = "gunshy"; return false; }
            switch (a.Type)
            {
                case ActionType.Move: return DoMove(actor, a.Cell, dry, out why);
                case ActionType.Charge: return DoCharge(actor, a, dry, out why);
                case ActionType.Shoot: return DoShoot(actor, a, dry, out why);
                case ActionType.ShootAt: return DoShootAt(actor, a, dry, out why);
                case ActionType.Band: return MgBand.Fire(this, actor, a, dry, out why);
                case ActionType.Melee: return DoMelee(actor, a, dry, false, out why);
                case ActionType.LightMelee: return DoMelee(actor, a, dry, true, out why);
                case ActionType.KnockMelee: return DoMelee(actor, a, dry, false, out why, true);
                case ActionType.Zap: return DoZap(actor, a, dry, out why);
                case ActionType.Aim: return DoAim(actor, a.Hand, dry, out why);
                case ActionType.Reload: return DoReload(actor, a.Hand, a.PickRounds, a.Rounds, dry, out why, a.PickCell, a.CellType);
                case ActionType.CellIn: return DoCellIn(actor, a.Hand, dry, out why);
                case ActionType.ClearJam: return DoClearJam(actor, a.Hand, dry, out why);
                case ActionType.Bolt: return DoBolt(actor, a.Hand, dry, out why);
                case ActionType.FixArmor: return DoFixArmor(actor, dry, out why);
                case ActionType.UseItem: return DoUseItem(actor, a.Item, dry, out why);
                case ActionType.Pour: return DoPour(actor, a, dry, out why);
                case ActionType.Search: return DoSearch(actor, a.TargetId, dry, out why);
                case ActionType.OpenDoor: return DoOpenDoor(actor, a.TargetId, dry, out why);
                case ActionType.Unlock: return DoUnlock(actor, a, dry, out why);
                case ActionType.SwipeCard: return DoSwipe(actor, a, dry, out why);
                case ActionType.TipShelf: return DoTipShelf(actor, a, dry, out why);
                case ActionType.TakeGateCard: return DoTakeGateCard(actor, dry, out why);
                case ActionType.Give: return DoGive(actor, a, dry, out why);
                case ActionType.Rescue: return DoRescue(actor, a, dry, out why);
                case ActionType.Leave: return DoLeave(actor, dry, out why);
                case ActionType.Shed: return DoShed(actor, dry, out why);
                case ActionType.Equip: return DoEquip(actor, a, dry, out why);
                case ActionType.Throw: return DoThrow(actor, a, dry, out why);
                case ActionType.CutAlarm: return DoCutAlarm(actor, dry, out why);
                case ActionType.Eat: return DoEat(actor, a, dry, out why);
                case ActionType.Drink: return DoDrink(actor, a, dry, out why);
                case ActionType.Ingest: return DoIngest(actor, a, dry, out why);
                case ActionType.Watch: return DoWatch(actor, a.Hand, dry, out why);
                case ActionType.Snipe: return DoWatch(actor, a.Hand, dry, out why, true, a.TargetId);
                case ActionType.Laser: return DoLaser(actor, a, dry, out why);
                case ActionType.Retaliate: return DoRetaliate(actor, a.Hand, dry, out why);
                case ActionType.SetTrap: return DoSetTrap(actor, a.Cell, dry, out why);
                case ActionType.TakeTrap: return DoTakeTrap(actor, a.Cell, dry, out why);
                case ActionType.Dazzle: return DoDazzle(actor, a.TargetId, dry, out why);
                case ActionType.Volley: return DoVolley(actor, a, dry, out why);
                case ActionType.TwinStrike: return DoTwinStrike(actor, a, dry, out why);
                case ActionType.Cqb: return DoCqb(actor, a.TargetId, dry, out why);
                case ActionType.Pry: return DoPry(actor, a.TargetId, dry, out why);
                case ActionType.HandShot: return DoHandShot(actor, a.TargetId, dry, out why);
                case ActionType.Breathe: return DoBreathe(actor, dry, out why);
                case ActionType.Guard: return DoGuard(actor, dry, out why);
                case ActionType.Sprint: return DoSprint(actor, dry, out why);
                case ActionType.FireMode: return DoFireMode(actor, a, dry, out why);
                case ActionType.SetPart: return DoSetPart(actor, (BodyPart)a.Amount, dry, out why);
                case ActionType.PressSwitch: return PressSwitchWelded(actor, a.TargetId, dry, out why);
                case ActionType.EndTurn: if (!dry) EndTurn(); return true;
            }
            why = "unknown";
            return false;
        }




        private bool DoEquip(Unit actor, BattleAction a, bool dry, out string why)
        {
            why = null;
            if (a.Hand < 0 || a.Hand >= actor.Hands.Length) { why = "hand"; return false; }

            if (TwoHands.Clash(actor.Hands[1 - a.Hand], a.Held)) { why = "twohand"; return false; }
            int cost = EquipCost(a.Held);
            if (!NeedAp(cost, out why)) return false;
            if (dry) return true;
            bool viaToolbox = ToolboxFree(a.Held);
            actor.AP -= cost;
            actor.Hands[a.Hand] = a.Held;
            DropAim(actor);
            if (a.Held != null && a.Held.Weapon != null && a.Held.Weapon.DrawFirstHit > 0) actor.QuickDrawRound = Round;

            if (actor.Watching && actor.WatchHand == a.Hand) LoseStance(actor, 0, 2);
            if (actor.Retaliating && actor.CounterHand == a.Hand) LoseStance(actor, 1, 2);
            if (actor.Guarding && actor.GuardHand == a.Hand) LoseStance(actor, 2, 2);
            if (viaToolbox)
            {
                actor.ToolboxRound = Round;
                Emit(EventType.ToolboxEquip, actor.Id, 0, a.Hand, actor.Pos, actor.Pos);
            }
            return true;
        }





        public bool ToolboxFree(HeldItem held)
        {
            if (held == null || !ActingAlly.Toolbox || ActingAlly.ToolboxRound == Round) return false;
            return held.Weapon == null || held.Weapon.IsMelee;
        }






        public int EquipCost(HeldItem held)
        {
            if (held == null) return 0;
            if (ToolboxFree(held)) return 0;

            if (held.Weapon != null && held.Weapon.IsMelee) return Math.Max(0, held.Weapon.DrawCost);

            return held.Weapon != null && held.Weapon.Long && !held.Weapon.PartFx.QuickDraw ? Cfg.EquipLongGunCost : Cfg.CostOther;
        }

        internal bool NeedAp(int cost, out string why)
        {
            why = ActingAlly.AP >= cost ? null : "ap";
            return why == null;
        }


        public bool BothHandsOnGun { get { return BothHandsOnGunOf(ActingAlly); } }


        public bool BothHandsOnGunOf(Unit u)
        {

            int h = TwoHands.Holder(u.Hands);
            return h >= 0 && u.Hands[h].Weapon != null && u.Hands[h].Weapon.IsGun;
        }






        public List<Unit> EngagedFoesAt(Pos at)
        {
            var l = new List<Unit>();
            foreach (Unit u in Units)
                if (!u.IsAlly && !u.Down && !u.Panicked && u.Mood == Mood.Hostile && u.Gun == null && u.StunTurns <= 0 && !Enemies.IsCarrier(u.Kind)
                    && !(u.FeelsPain && u.Pain >= Cfg.PainMax) && u.Intent.Kind != IntentKind.Dash && u.Intent.Kind != IntentKind.Devour && Grid.Adjacent(u.Pos, at)) l.Add(u);
            return l;
        }

        public List<Unit> EngagedFoes() { return EngagedFoesAt(ActingAlly.Pos); }





        public int MoveCostFrom(Pos from)
        {


            if (ActingAlly.SprintMoves > 0) return 0;

            if (Cfg.MeleeIgnoresEngage && HoldsMelee(ActingAlly)) return Cfg.CostOther;
            return Cfg.CostOther + (Cfg.DisengageExtraAp > 0 && EngagedFoesAt(from).Count > 0 ? Cfg.DisengageExtraAp : 0);
        }


        public static bool HoldsMelee(Unit u)
        {
            if (u == null || u.Hands == null) return false;
            foreach (HeldItem h in u.Hands)
                if (h != null && h.Weapon != null && h.Weapon.IsMelee && h.Weapon.Class != WeaponClass.Unarmed) return true;
            return false;
        }

        public int MoveCost() { return MoveCostFrom(ActingAlly.Pos); }


        public int MoveReachNow { get { return ActingAlly.AP >= MoveCost() ? MoveCellsOf(ActingAlly) : Math.Min(ActingAlly.FreeSteps, MoveCellsOf(ActingAlly)); } }


        private int FreeStepsTo(Unit actor, Pos dest)
        {
            if (actor.FreeSteps <= 0 || actor.SprintMoves > 0 || !Grid.InBounds(dest)) return 0;
            int d = Grid.Flood(actor.Pos, _occupied, Math.Min(actor.FreeSteps, MoveCellsOf(actor)), null)[Grid.Index(dest)];
            return Math.Max(0, d);
        }


        public BodyPart MyAimPart { get { return ActingAlly.AimPart; } }


        public bool CanAimPart(int hand, Unit t) { return BodyParts.Offers(this, ActingAlly, WeaponInHand(hand), t); }

        private bool DoSetPart(Unit actor, BodyPart part, bool dry, out string why)
        {
            why = UtilFx(actor).AimPart ? null : "weapon";
            if (why != null) return false;
            if (!dry) actor.AimPart = part;
            return true;
        }

        private bool DoMove(Unit actor, Pos dest, bool dry, out string why)
        {
            int free = FreeStepsTo(actor, dest);
            int cost = free > 0 ? 0 : MoveCost();
            if (!NeedAp(cost, out why)) return false;
            if (!WalkTo(actor, dest, MoveCellsOf(actor), dry)) { why = "reach"; return false; }
            if (!dry)
            {
                actor.AP -= cost;
                actor.FreeSteps -= free;
                if (free == 0 && actor.SprintMoves > 0) actor.SprintMoves--;
                if (HasExit && actor.Pos == Exit) { _reachedExit = true; CheckObjective(); }
            }
            return true;
        }

        private bool WalkTo(Unit walker, Pos dest, int maxCells, bool dry, int waylaySkip = -1)
        {
            if (!Grid.InBounds(dest)) return false;
            if (dry)
            {
                int[] d0 = Grid.Flood(walker.Pos, _occupied, maxCells, null);
                return d0[Grid.Index(dest)] > 0;
            }
            int steps;
            List<Pos> path = PathFrom(walker, dest, maxCells, out steps);
            if (path == null) return false;
            Pos start = walker.Pos, from = start;
            int foeTrap = FoeTrapIndex(path);
            if (foeTrap >= 0 && foeTrap < path.Count - 1) { path = path.GetRange(0, foeTrap + 1); dest = path[foeTrap]; steps = foeTrap + 1; }

            int stop = WaylayWalk(walker, ref from, path, ref steps, waylaySkip);
            if (stop < path.Count - 1) { path = path.GetRange(0, stop + 1); dest = path[stop]; }
            walker.Facing = DirUtil.Toward(path.Count >= 2 ? path[path.Count - 2] : start, dest, walker.Facing);
            walker.Pos = dest;
            if (steps > 0 && walker.IsAlly) walker.WalkedRound = Round;
            if (steps > 0) Emit(EventType.Moved, walker.Id, 0, steps, from, dest);
            NoticeAlong(walker, path);
            _lastWalk = path;
            FoeTrapAfterWalk(walker);
            return true;
        }






        public List<Pos> PathTo(Pos dest, int maxCells, out int steps) { return PathFrom(ActingAlly, dest, maxCells, out steps); }


        public List<Pos> PathFrom(Unit u, Pos dest, int maxCells, out int steps)
        {
            steps = 0;
            if (!Grid.InBounds(dest)) return null;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(u.Pos, _occupied, maxCells, parent);
            int di = Grid.Index(dest);
            if (dist[di] <= 0) return null;
            Pos from = u.Pos;
            HashSet<Pos> watched = WatchedCells();
            if (watched.Count > 0)
            {
                int[] parent2 = new int[Grid.Count];
                int[] dist2 = Grid.Flood(from, q => _occupied(q) || (watched.Contains(q) && !(q == dest)), maxCells, parent2);
                if (dist2[di] > 0) { parent = parent2; dist = dist2; }
            }
            steps = dist[di];
            return Trace(parent, from, dest);
        }


        private List<Pos> Trace(int[] parent, Pos from, Pos to)
        {
            var path = new List<Pos>();
            int start = Grid.Index(from);
            for (int i = Grid.Index(to); i != start && path.Count <= Grid.Count; i = parent[i]) path.Add(Grid.At(i));
            path.Reverse();
            return path;
        }


        internal void NoteShotDamage(ShotReport r, WeaponSpec w, bool aimed, Unit u, AmmoKind rounds, int dist, int mul, int crit, int partPct, int critPermille)
        {
            r.Before(u);
            r.Base = BaseDamage(w, dist);
            r.Layers = aimed ? AimLayers : 0;
            r.Overflow = ShotOverflow(w, u, r.Layers);
            r.OverPenCut = OverPenCut(w, u);
            r.AmmoPct = AmmoDamagePct(rounds);
            r.Mul = Math.Max(1, mul);
            r.CritPct = crit;
            r.PartPct = partPct;
            r.CritPermille = critPermille;
            r.Raw = OverPenAp(ShotRaw(w, aimed, u, rounds, dist).Mul(r.Mul, 1).Pct(crit * partPct / 100), u, StrikeOf(w, rounds)).Ceil();
        }


        internal void NoteEnemyShotDamage(ShotReport r, Unit u, WeaponSpec w, Unit t, int dist, int crit, int hard, int critPermille)
        {
            r.Before(t);
            r.Base = EnemyGunRaw(u, w, dist).Ceil();
            r.CritPct = crit; r.HardPct = hard; r.CritPermille = critPermille;
            r.Raw = OverPenAp(EnemyGunRaw(u, w, dist).Pct(crit).Pct(hard), t, EnemyStrike(u, w)).Ceil();
        }


        internal void ShotHurt(Unit u, WeaponSpec w, bool aimed, AmmoKind rounds, int dist, int mul, int crit)
        {
            Hurt(u, ShotDamage(w, aimed, u, rounds, dist, mul, crit), WeaponClass.Gun, rounds == AmmoKind.NonLethal, ShotAbsorbed(w, aimed, u, rounds, dist, mul, crit), strike: StrikeOf(w, rounds));
        }

        private bool DoCharge(Unit actor, BattleAction a, bool dry, out string why)
        {
            if (!NeedAp(Cfg.CostCharge, out why)) return false;
            if (BothHandsOnGun || TwoHands.Blocked(actor.Hands, a.Hand)) { why = "twohand"; return false; }
            WeaponSpec w = WeaponInHand(a.Hand);
            Unit t = Find(a.TargetId);
            if (w == null || !w.IsMelee) { why = "weapon"; return false; }
            if (ZapMeleeBlocked(w, a.Hand, out why)) return false;
            if (t == null || t.Down || t.IsAlly) { why = "target"; return false; }
            if (!Grid.InBounds(a.Cell) || !Grid.Adjacent(a.Cell, t.Pos)) { why = "reach"; return false; }
            if (!WalkTo(actor, a.Cell, ChargeCellsOf(actor), dry, t.Id)) { why = "reach"; return false; }
            if (dry) return true;
            _lastWalkSkip = t.Id;
            actor.AP -= Cfg.CostCharge;
            if (actor.Down || IsOver || t.Down) return true;
            Attacked();
            Strike(w, t, a.Hand);
            return true;
        }







        private bool DoMelee(Unit actor, BattleAction a, bool dry, bool light, out string why, bool knock = false)
        {
            WeaponSpec w = WeaponInHand(a.Hand);
            int cost = MeleeCost(w);
            if (light && w != null && w.Zap == ZapKind.Tazer) { why = "weapon"; return false; }
            if (knock && (w == null || !w.IsMelee || !w.Has(MeleeFx.Heavy))) { why = "weapon"; return false; }
            if (light || knock ? !CanPay(light ? ActionType.LightMelee : ActionType.KnockMelee, a.Hand, out why) : !NeedAp(cost, out why)) return false;

            if (BothHandsOnGun || TwoHands.Blocked(actor.Hands, a.Hand)) { why = "twohand"; return false; }
            Unit t = Find(a.TargetId);
            if (w == null || !w.IsMelee) { why = "weapon"; return false; }
            if (ZapMeleeBlocked(w, a.Hand, out why)) return false;
            if (t == null || t.Down || t.IsAlly) { why = "target"; return false; }
            if (!MeleeReaches(actor, w, t.Pos)) { why = "reach"; return false; }
            if (dry) return true;
            if (light) { Pay(ActionType.LightMelee, a.Hand); SpendFreeLight(actor, w); }
            else if (knock) Pay(ActionType.KnockMelee, a.Hand);
            else actor.AP -= cost;
            Attacked();
            Strike(w, t, a.Hand, knock, light ? w.LightPct : 100);
            return true;
        }





        public bool MeleeReaches(Unit actor, WeaponSpec w, Pos target)
        {
            if (Grid.Adjacent(actor.Pos, target)) return true;
            if (w == null || !w.IsMelee || w.Reach < 2) return false;
            int d = Math.Max(Math.Abs(actor.Pos.X - target.X), Math.Abs(actor.Pos.Y - target.Y));
            return d >= 2 && d <= w.Reach && CanSee(actor.Pos, target);
        }


        public bool MyMeleeReaches(int hand, Unit t) { return t != null && MeleeReaches(Player, WeaponInHand(hand), t.Pos); }





        private void KnockBack(Unit actor, Unit t)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.MachineAnchor.Allow(this, t)) return;
#endif
            Pos from = t.Pos, dest;
            Unit bumped;
            if (!PryCrashes(t, out dest, out bumped))
            {
                t.Pos = dest;
                Emit(EventType.Knocked, actor.Id, t.Id, 0, from, dest);
                return;
            }
            Emit(EventType.Knocked, actor.Id, t.Id, 1, from, dest);
            PryPain(t, Cfg.MeleeKnockCrashPain, -1);
        }





        private bool MeleeAimed(WeaponSpec w, int hand)
        {
            return hand >= 0 && w != null && w.IsMelee && w.Class != WeaponClass.Unarmed && AimedWith(hand);
        }




        private bool Strike(WeaponSpec w, Unit t, int hand = -1, bool heavyBlow = false, int dmgPct = 100)
        {
            HitOdds chance;

            HandFx hf = ActingAlly.UtilityHand;
            bool twoHits = hf != null && hf.BladeDmg > 0;
            int hpBefore = t.Hp;
            bool landed = StrikeMain(w, t, hand, out chance, twoHits, heavyBlow, dmgPct);
            StrikeBlade(t, chance);
            if (twoHits && t.Hp < hpBefore) Shout(t, WeaponClass.Blade);
            EliteRetort(t);
            return landed;
        }






        private void StrikeBlade(Unit t, HitOdds chance)
        {
            HandFx hf = ActingAlly.UtilityHand;
            if (hf == null || hf.BladeDmg <= 0 || t == null || (t.Down && t.Body != BodyState.Unconscious)) return;
            int roll;
            if (!RollBoth(ActingAlly, t, chance, out roll)) return;
            DamageCalc raw = HandMelee(DamageCalc.Of(hf.BladeDmg));
            ArmorStrike bs = ArmorDefs.MeleeClassStrike(WeaponClass.Blade, Cfg);
            int dmg = ArmorCut(raw, t, bs);
            int toHp = 0;
            if (t.Down) CutUnconscious(t, dmg, bs.Tear, hf.BladeBleed);
            else HurtCore(out toHp, t, dmg, WeaponClass.Blade, false, Absorbed(raw, t, bs), -1, false, true, bs);
            OnPlayerAttacked(t);
            if (toHp > 0 && !t.Down && _rng.Percent(hf.BladeBleed)) StartBleed(t);
        }


        private DamageCalc HandMelee(DamageCalc raw)
        {
            HandFx hf = ActingAlly.UtilityHand;
            return hf != null && hf.MeleePct > 0 ? raw.Pct(100 + hf.MeleePct) : raw;
        }




        private WeaponSpec HandBlade { get { return Weapons.Melee("combat_knife", WeaponClass.Blade, Cfg); } }





        public HandShotOdds PreviewHandShot(Unit target)
        {
            var o = new HandShotOdds { Base = Cfg.HandShotHit };
            HandFx hf = ActingAlly.UtilityHand;
            if (hf == null || target == null) return o;
            int keep = _swingCost;
            _swingCost = Cfg.HandShotCost;
            Pos stand = ActingAlly.Pos, origin = ShotOrigin(ActingAlly, stand, target.Pos);
            o.RangeCut = Math.Max(0, Grid.RangeCells(stand, target.Pos) - Cfg.HandShotRange) * Cfg.HandShotFalloff;
            double open = Math.Max(0, Math.Min(100, o.Base - o.RangeCut));
            double bx = origin == stand ? stand.X : 0.5 * (stand.X + origin.X), by = origin == stand ? stand.Y : 0.5 * (stand.Y + origin.Y);
            CoverShot geo = CoverGeometry.Solve(Cfg, Grid, ClosedDoorAt, bx, by, target.Pos, open, false);
            o.CoverCut = geo.Any ? Math.Max(0, (int)Math.Round((open - geo.Hit) / 2)) : 0;
            o.Other = -PainHitPenalty(ActingAlly) - JitterPenalty(ActingAlly) - NeedsHitPenalty(ActingAlly) - DazeHitPenalty(ActingAlly) + DazzleBonus(target) + LuckHit + SmokeHit;
            o.NightBlind = NightBlindHit(target);
            o.Other -= o.NightBlind;
            _swingCost = keep;
            o.Chance = ClampYou(o.Base - o.RangeCut - o.CoverCut + o.Other);
            o.CritPermille = CritChance(HandBlade, target);
            DamageCalc raw = DamageCalc.Of(hf.ShotDmg);
            o.Sneak = SneakOn(target);
            if (o.Sneak) raw = raw.Mul(Cfg.SneakMultiplier, 1);
            o.Damage = ArmorCut(raw, target, ArmorDefs.MeleeClassStrike(WeaponClass.Blade, Cfg));
            return o;
        }

        private bool DoHandShot(Unit actor, int targetId, bool dry, out string why)
        {
            HandFx hf = actor.UtilityHand;
            if (hf == null || hf.ShotDmg <= 0) { why = "notool"; return false; }
            if (actor.HandUse != null && actor.HandUse.Shot) { why = "used"; return false; }
            Unit t = Find(targetId);
            if (!Standing(t)) { why = "target"; return false; }
            if (Grid.RangeCells(actor.Pos, t.Pos) > Cfg.HandShotMaxRange) { why = "far"; return false; }
            if (!CanSee(ShotOrigin(actor, actor.Pos, t.Pos), t.Pos)) { why = "sight"; return false; }
            if (!CanPay(ActionType.HandShot, out why)) return false;
            if (dry) return true;
            HandShotOdds o = PreviewHandShot(t);
            Pay(ActionType.HandShot);
            if (actor.HandUse == null) actor.HandUse = new HandUse();
            actor.HandUse.Shot = true;
            _swingCost = Cfg.HandShotCost;
            Attacked();
            _swingCost = 0;
            actor.Facing = DirUtil.Toward(actor.Pos, t.Pos, actor.Facing);
            if (t.Mood != Mood.Unaware) HitAware = true;
            bool landed = GunRoll(actor, o.Chance) < o.Chance;
            Emit(EventType.HandShot, actor.Id, t.Id, landed ? 1 : 0, actor.Pos, t.Pos);
            if (!landed)
            {

                if (Cfg.Stealth && !t.Pest)
                {
                    if (t.Mood == Mood.Unaware) { if (!_missedUnaware.Contains(t.Id)) _missedUnaware.Add(t.Id); }
                    else if (t.Mood != Mood.Hostile) OnPlayerAttacked(t);
                }
                return true;
            }
            DamageCalc raw = DamageCalc.Of(hf.ShotDmg);
            if (o.Sneak) { Emit(EventType.SneakAttack, actor.Id, t.Id, 0, actor.Pos, t.Pos); raw = raw.Mul(Cfg.SneakMultiplier, 1); }
            raw = raw.Pct(RollCrit(o.CritPermille, actor, t, 0));
            ArmorStrike bs = ArmorDefs.MeleeClassStrike(WeaponClass.Blade, Cfg);
            int dmg = ArmorCut(raw, t, bs), toHp;
            HurtCore(out toHp, t, dmg, WeaponClass.Blade, false, Absorbed(raw, t, bs), -1, false, false, bs);
            OnPlayerAttacked(t);
            if (toHp > 0 && !t.Down && _rng.Percent(hf.ShotBleed)) StartBleed(t);
            return true;
        }





        private void CutUnconscious(Unit t, int dmg, int tear, int bleedPct)
        {
            TearArmor(t, tear);
            Emit(EventType.Damaged, t.Id, 0, dmg, t.Pos, t.Pos);
            if (dmg <= 0 || !_rng.Percent(bleedPct)) return;
            t.Body = BodyState.Bleeding;
            t.BleedOutLeft = Cfg.BleedOutTurns;
            Emit(EventType.DownBleeding, t.Id, 0, t.BleedOutLeft, t.Pos, t.Pos);
        }

        private bool StrikeMain(WeaponSpec w, Unit t, int hand, out HitOdds chance, bool holdShout, bool heavyBlow, int dmgPct)
        {
            ActingAlly.Facing = DirUtil.Toward(ActingAlly.Pos, t.Pos, ActingAlly.Facing);
            Stats.MeleeSwings++;
            if (!t.IsAlly && t.Mood != Mood.Unaware) HitAware = true;

            bool zap = SpendZap(w, hand);
            WeaponClass hitCls = w.Zap == ZapKind.Baton ? WeaponClass.Blunt : w.Class;
            bool aimed = MeleeAimed(w, hand);
            int critP = CritChance(w, t);
            int baseDmg = w.Damage + BoozeMelee(w) + RamBonus(w, ActingAlly);
            bool ramCalm = w.Has(MeleeFx.Ram) && AnyoneCalmNear(ActingAlly.Pos);
            RamNoise(w, ramCalm);
            DamageCalc raw = aimed ? AimedCalcWith(Cfg, baseDmg, 1, 0) : DamageCalc.Of(baseDmg);
            if (dmgPct != 100) raw = raw.Pct(dmgPct);
            chance = YourOdds(PreviewMeleeWith(t, aimed ? hand : -1, w).Open - _meleePenalty, DodgeTotal(t, 0), t);
            int roll;
            bool landed = RollBoth(ActingAlly, t, chance, out roll);
            if (w.DrawFirstHit > 0) ActingAlly.QuickDrawRound = 0;
            if (aimed) { ActingAlly.Aimed = false; ActingAlly.AimStacks = 0; }
            if (!landed)
            {
                Emit(EventType.MeleeMiss, ActingAlly.Id, t.Id, 0, ActingAlly.Pos, t.Pos);


                if (Cfg.Stealth && AllyActing && !t.Pest)
                {
                    if (t.Mood == Mood.Unaware) { if (!_missedUnaware.Contains(t.Id)) _missedUnaware.Add(t.Id); }
                    else if (t.Mood != Mood.Hostile) OnPlayerAttacked(t);
                }
                return false;
            }
            Stats.MeleeHits++;
            Emit(EventType.MeleeHit, ActingAlly.Id, t.Id, 0, ActingAlly.Pos, t.Pos);
            if (w.Has(MeleeFx.Silence)) t.Silenced = true;

            bool sneak = SneakOn(t) && !w.Has(MeleeFx.Ram);
            if (sneak) Emit(EventType.SneakAttack, ActingAlly.Id, t.Id, 0, ActingAlly.Pos, t.Pos);
            if (sneak) raw = raw.Mul(Cfg.SneakMultiplier * (100 + w.SneakPlusPct), 100);
            raw = HandMelee(raw.Pct(RollCrit(critP, ActingAlly, t, 0)));
            ArmorStrike ms = StrikeOf(w, AmmoKind.Standard);
            int dmg = ArmorCut(raw, t, ms);
            int painBefore = t.Pain, toHp;
            HurtCore(out toHp, t, dmg, hitCls, false, Absorbed(raw, t, ms), -1, zap, holdShout, ms);


            int painBase = hitCls == WeaponClass.Blunt ? 100 * Cfg.BluntPainMultiplier : 100;
            if (w.PainPct != painBase && toHp > 0 && t.Pain > painBefore && !t.Down && t.FeelsPain && !PainLocked(t) && !IsNumb(t))
                t.Pain = Math.Max(painBefore, Math.Min(Cfg.PainMax, t.Pain + toHp * (w.PainPct - painBase) / 100));
            OnPlayerAttacked(t);
            if (w.BleedPct > 0 && toHp > 0 && !t.Down && _rng.Percent(w.BleedPct))
                StartBleed(t);
            if (heavyBlow && w.Has(MeleeFx.Heavy) && !t.Down && !IsOver) KnockBack(ActingAlly, t);
            return true;
        }



        private static WeaponSpec HandWeapon(Unit u, int hand)
        {
            return hand >= 0 && hand < u.Hands.Length && u.Hands[hand] != null ? u.Hands[hand].Weapon : null;
        }

        private bool GunIn(int hand, out HeldItem held, out string why)
        {
            held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            why = held != null && held.Weapon != null && held.Weapon.IsGun ? null : "weapon";
            return why == null;
        }

        private bool DoShoot(Unit actor, BattleAction a, bool dry, out string why)
        {
            HeldItem held;
            int cost = ShotCost(HandWeapon(actor, a.Hand));
            if (!NeedAp(cost, out why)) return false;
            if (!GunIn(a.Hand, out held, out why)) return false;
            Unit t = Find(a.TargetId);
            if (t == null || t.Down || t.IsAlly) { why = "target"; return false; }
            if (held.Weapon.FiresGrenade) return DoGrenadeAt(actor, a.Hand, held, t.Pos, dry, out why);
            if (FireModeDef.Of(held.Weapon.ModeNow).Ground) { why = "band"; return false; }
            if ((why = held.FireBlock) != null) return false;
            if (BipodBlocks(t)) { why = "bipod"; return false; }
            bool pour = held.Weapon.ModeNow == FireMode.Pour;
            if (pour && actor.PourRound == Round) { why = "pour_used"; return false; }
            if (pour && actor.WalkedRound != Round) { why = "pour_not_walked"; return false; }
            Pos origin = ShotOrigin(actor, actor.Pos, t.Pos);
            if (!CanSee(origin, t.Pos)) { why = "sight"; return false; }
            if (!NeedShotStamina(a.Hand, out why)) return false;
            if (dry) return true;

            actor.AP -= cost;
            actor.Stamina -= ShotStamina(a.Hand);
            if (pour) actor.PourRound = Round;
            Attacked();
            Pos aim = t.Pos;
            FireCore(a.Hand, held, t, aim, origin, true, pour);
            SettleKick(actor, aim, true, held);
            return true;
        }




        public Unit ShotTargetAt(Pos aim)
        {
            Unit u = UnitAt(aim);
            return u == null || u.IsAlly || u.Down ? null : u;
        }


        public bool CanAimAt(Pos aim, out Pos origin)
        {
            origin = ActingAlly.Pos;
            if (!Grid.InBounds(aim) || aim == ActingAlly.Pos) return false;
            origin = ShotOrigin(ActingAlly, ActingAlly.Pos, aim);
            return CanSee(origin, aim);
        }





        private bool DoShootAt(Unit actor, BattleAction a, bool dry, out string why)
        {
            HeldItem held;
            int cost = ShotCost(HandWeapon(actor, a.Hand));
            if (!NeedAp(cost, out why)) return false;
            if (!GunIn(a.Hand, out held, out why)) return false;
            if (held.Weapon.FiresGrenade) return DoGrenadeAt(actor, a.Hand, held, a.Cell, dry, out why);
            if (!held.Weapon.Shotgun) { why = "weapon"; return false; }
            Unit t = ShotTargetAt(a.Cell);
            if (t != null) return DoShoot(actor, BattleAction.Shoot(a.Hand, t.Id), dry, out why);
            if ((why = held.FireBlock) != null) return false;
            if (Grid.InBounds(a.Cell) && UtilFx().NoPointBlank && Grid.PointBlank(actor.Pos, a.Cell)) { why = "bipod"; return false; }
            Pos origin;
            if (!CanAimAt(a.Cell, out origin)) { why = "sight"; return false; }
            if (!NeedShotStamina(a.Hand, out why)) return false;
            if (dry) return true;
            actor.AP -= cost;
            actor.Stamina -= ShotStamina(a.Hand);
            Attacked();
            FireCore(a.Hand, held, null, a.Cell, origin);
            SettleKick(actor, a.Cell, true, held);
            return true;
        }

        private void FireAt(int hand, HeldItem held, Unit t, Pos origin, bool ownTurn = true) { FireCore(hand, held, t, t.Pos, origin, ownTurn); }




        private void CalibrateHit(WeaponSpec w, Unit hit, bool ownTurn)
        {
            if ((w.Special & GunSpecial.Calibrate) == 0 || !SinglePull(w)) return;
            Unit a = ActingAlly;
            if (ownTurn && w.PartFx.StepOnCalibratedHit && a.CalibratedId == hit.Id && a.CalibratedGun == w.Id)
            {
                a.FreeSteps += Cfg.CalibratedStepCells;
                Emit(EventType.FreeStep, a.Id, 0, a.FreeSteps, a.Pos, a.Pos);
            }
            a.CalibratedId = hit.Id;
            a.CalibratedGun = w.Id;
        }







        private void FireCore(int hand, HeldItem held, Unit t, Pos aim, Pos origin, bool ownTurn = true, bool pour = false)
        {

            if (!pour && held.Weapon.ModeNow == FireMode.Pour)
            {
                held.Weapon.Mode = FireMode.Burst;
                try { FireCore(hand, held, t, aim, origin, ownTurn); }
                finally { held.Weapon.Mode = FireMode.Pour; }
                return;
            }
            if (held.Weapon.UnderNow) { FireUnder(hand, held, aim, origin); return; }
            var a = new BattleAction { Hand = hand };
            WeaponSpec w = held.Weapon;
            ActingAlly.Facing = DirUtil.Toward(ActingAlly.Pos, aim, ActingAlly.Facing);
            Stats.ShootActions++;


            bool runaway = false;
            int jamAt = -1;
            int dud = -1;
            int planned = Math.Min(ShotsNow(w, held.Loaded), held.Loaded);
            if (w.Barrels > 0)
            {
                int dry = BarrelDuds(ActingAlly, held, planned);
                if (!AllBarrelsNow(held)) held.BarrelRound = Round;
                held.Loaded -= dry;
                planned -= dry;
                for (int i = 0; i < dry; i++) YouMisfire(t, aim);
                if (planned <= 0) return;
            }
            else if (GunJam(ActingAlly, held, JamChance(w)))
            {

                if (w.Runaway && !w.Shotgun && t != null && held.Loaded > 0) runaway = true;
                else
                {
                    jamAt = JamShot(w, planned);
                    if (w.RevolverFeed && !w.Shotgun && !w.Grenade && planned > 1) { dud = jamAt; jamAt = -1; }
                    else if (jamAt == 0) { YouJam(held, t, aim); return; }
                }
            }
            if (w.Grenade) { FireGrenade(hand, held, aim, origin); return; }


            int shots = runaway ? held.Loaded : jamAt > 0 ? jamAt : planned;
            if (held.Loaded >= held.Capacity) held.FullMag = true;
            held.Loaded -= shots;
            int sureAt = (w.Special & GunSpecial.LastRound) != 0 && held.FullMag && held.Loaded == 0 ? shots - 1 : -1;
            BoltAction.AfterShot(w);
            int kept = 0;
            int duds = 0;
            int first = dud == 0 ? 1 : 0;
            int killsBefore = Stats.Kills;

            bool calmBefore = AnyoneCalmNear(ActingAlly.Pos);

            bool wasUnaware = Cfg.Stealth && AllyActing && t != null && !t.Pest && t.Mood == Mood.Unaware;
            _trackStruckId = wasUnaware ? t.Id : -1;
            _trackStruck = false;
            bool aimed = AimedAt(a.Hand, t);

            bool sneak = !runaway && t != null && RangedSneak(w, t);
            if (sneak) Emit(EventType.SneakAttack, ActingAlly.Id, t.Id, 1, ActingAlly.Pos, t.Pos);
            int sneakMul = sneak ? Cfg.RangedSneakMultiplier : 1;

            BeginSuppress(w);
            _silentGun = w.Suppressed > 0;
            if (w.Suppressed <= 0) LoudShots++;
            if (t != null && !t.IsAlly && t.Mood != Mood.Unaware) HitAware = true;
            var aimedAt = new List<Unit> { t };
            if (w.Barrels > 0) FireBarrels(a.Hand, held, t, aim, origin, aimed, sneakMul, shots);
            else if (w.Shotgun) FireShotgun(a.Hand, held, t, aim, origin, aimed, sneakMul);
            else if (runaway) Runaway(a.Hand, held, t, origin, shots);
            else
            {




                _burstDepth++;
                bool burst = shots > 1;
                if (burst) HoldShouts();
                Unit[] who = ShotTargets(origin, t, runaway ? shots : planned, w.ModeNow);
                var critBy = new Dictionary<int, int>();
                foreach (Unit u in who) if (!critBy.ContainsKey(u.Id)) critBy[u.Id] = CritChance(w, u);
                var attacked = new List<Unit>();
                List<Unit> foes = GunParts.Foes(this, w, ActingAlly);
                var hpBefore = new Dictionary<Unit, int>();
                ShotVolley vol = RecordEvents ? new ShotVolley { Round = Round, ShooterId = ActingAlly.Id, TargetId = t.Id, Gun = w, Mode = w.ModeNow, Rounds = held.Rounds } : null;
                for (int i = 0; i < shots; i++)
                {
                    GunParts.Retarget(this, w, origin, who, i, planned, foes);
                    Unit ti = who[i];
                    if (GunParts.Holds(w, ti, planned)) { kept++; continue; }
                    if (i == dud) { duds++; YouMisfire(t, aim); continue; }
                    aimedAt.Add(ti);
                    if (!critBy.ContainsKey(ti.Id)) critBy[ti.Id] = CritChance(w, ti);
                    BodyPartDef part = BodyParts.Aimed(this, ActingAlly, w, ti);
                    if (!ti.Down && !hpBefore.ContainsKey(ti)) hpBefore[ti] = ti.Hp;
                    bool switched = i > 0 && ti != who[i - 1];
                    if (ti != t && !attacked.Contains(ti)) attacked.Add(ti);
                    Stats.BulletsFired++;

                    ShotLine line = YourLine(a.Hand, ti, i, switched, origin, planned);
                    int chance = line.P;
                    ShotReport rep = ShotReport.Add(vol, line, i);
                    int ev0 = Events.Count;
                    if (rep != null)
                    {
                        rep.HasCalc = true;
                        rep.Switch = switched ? Cfg.SweepSwitchPenalty : 0;
                        YourHitRows(ref rep.Calc, a.Hand, ti, w, line.Layers, i, rep.Switch, planned);
                        rep.Calc.Distance = Grid.RangeCells(ActingAlly.Pos, ti.Pos);
                    }
                    BulletEnd be; int roll;
                    bool landed = FireBullet(line, i, held.Rounds, out be, out roll);
                    if (rep != null)
                    {
                        rep.Roll = roll; rep.DodgeRoll = be.DodgeRoll; rep.Outcome = be.Kind;
                        rep.BlockerId = be.BlockedBy != null ? be.BlockedBy.Id : -1;
                        if (!landed)
                        {
                            rep.Attach(Events, ev0);
                            if (be.Victim != null)
                            {
                                rep.VictimId = be.Victim.Id; rep.HpMax = be.Victim.MaxHp; rep.HpAfter = be.Victim.Hp; rep.Down = be.Victim.Down;
                            }
                        }
                    }
                    if (!landed) continue;
                    Unit shield = ShieldFor(ti);
                    if (shield != null)
                    {
                        Stats.BulletsHit++;
                        Emit(EventType.ShotHit, ActingAlly.Id, shield.Id, i, origin, shield.Pos);
                        StampRoll(roll, chance);
                        BulletEnd sbe = be; sbe.EndX = shield.Pos.X; sbe.EndY = shield.Pos.Y; sbe.Cell = shield.Pos;
                        StampShot(sbe);
                        Emit(EventType.Shielded, ti.Id, shield.Id, i, origin, shield.Pos);
                        int sdist = Grid.RangeCells(ActingAlly.Pos, ti.Pos);
                        bool saimed = aimed && i == first;
                        int scrit = RollCrit(CritChance(w, shield), ActingAlly, shield, i, i == sureAt);
                        NoteBullet(origin, shield.Pos.X, shield.Pos.Y, shield.Id);
                        NoteSuppressHit(shield);
                        if (rep != null)
                        {
                            rep.Attach(Events, ev0);
                            rep.ShieldId = shield.Id;
                            NoteShotDamage(rep, w, saimed, shield, held.Rounds, sdist, 1, scrit, 100, CritChance(w, shield));
                        }
                        int sev = Events.Count;
                        ShotHurt(shield, w, saimed, held.Rounds, sdist, 1, scrit);
                        if (rep != null) rep.After(shield, Events, sev);
                        CalibrateHit(w, shield, ownTurn);
                        if (!attacked.Contains(shield)) attacked.Add(shield);
                    }
                    else
                    {
                        Stats.BulletsHit++;
                        Emit(EventType.ShotHit, ActingAlly.Id, ti.Id, i, origin, ti.Pos);
                        StampRoll(roll, chance);
                        StampShot(be);
                        int mul = i == first ? sneakMul : 1, dist = Grid.RangeCells(ActingAlly.Pos, ti.Pos);
                        bool aimedShot = aimed && i == first;
                        int crit = RollCrit(critBy[ti.Id], ActingAlly, ti, i, i == sureAt);

                        NoteBullet(origin, ti.Pos.X, ti.Pos.Y, ti.Id);
                        NoteSuppressHit(ti);
                        if (rep != null)
                        {
                            rep.Attach(Events, ev0);
                            NoteShotDamage(rep, w, aimedShot, ti, held.Rounds, dist, mul, crit, part.DamagePct(Cfg), critBy[ti.Id]);
                        }
                        int hev = Events.Count;
                        ShotHurt(ti, w, aimedShot, held.Rounds, dist, mul, crit * part.DamagePct(Cfg) / 100);
                        if (rep != null) rep.After(ti, Events, hev);
                        CalibrateHit(w, ti, ownTurn);
                        PierceDone(line, be, held.Rounds);
                    }
                }
                _burstDepth--;
                if (burst) ReleaseShouts();
                foreach (KeyValuePair<Unit, int> kv in hpBefore) BodyParts.Apply(this, ActingAlly, kv.Key, BodyParts.Aimed(this, ActingAlly, w, kv.Key), kv.Value - Math.Max(0, kv.Key.Hp));
                if (jamAt > 0 && GunParts.Holds(w, who[Math.Min(jamAt, who.Length - 1)], planned)) jamAt = -1;
                foreach (Unit u in attacked) OnPlayerAttacked(u);
                AnnounceClear();
            }
            HandUse.NoteShot(ActingAlly, aimedAt);

            held.Loaded += kept;
            if (Recoil.Applies(w))
            {
                int pull = runaway ? shots : planned;
                KeepRecoil(held, YourAdd(w, pull), shots - kept - duds, pull);
            }
            AddKick(ActingAlly, held, shots - kept - duds);
            w.Care = Math.Max(0, w.Care - (shots - kept - duds) * Weapons.CareLossPerShot(w, Cfg));
            EjectCasings(w, shots - kept - duds);
            FinishSuppress();
            _silentGun = false;
            GunParts.AfterAim(this, ActingAlly, w, t, aimed, _dualKeepAim);
            GunParts.AfterKills(this, ActingAlly, held, Stats.Kills - killsBefore, ownTurn);
            MakeNoise(w.Noise, ActingAlly.Pos, NoiseKind.Gunshot, calmBefore);
            if (w.Suppressed <= 0) Flash(ActingAlly.Pos);
            bool struck = _trackStruck;
            _trackStruckId = -1; _trackStruck = false;
            if (t != null)
            {
                if (wasUnaware && !struck) { if (!_missedUnaware.Contains(t.Id)) _missedUnaware.Add(t.Id); }
                else OnPlayerAttacked(t);
            }
            if (jamAt > 0) YouJam(held, t, aim);
        }




        internal int JamShot(WeaponSpec w, int shots) { return w.Shotgun || w.Grenade || shots <= 1 ? 0 : _rng.Next(shots); }


        internal void YouMisfire(Unit t, Pos aim)
        {
            Stats.Jams++;
            Emit(EventType.Misfire, ActingAlly.Id, t != null ? t.Id : 0, 0, ActingAlly.Pos, aim);
        }

        internal void YouJam(HeldItem held, Unit t, Pos aim)
        {

            if (held.Weapon.RevolverFeed) { held.Loaded = Math.Max(0, held.Loaded - 1); YouMisfire(t, aim); return; }
            int ejected = JamGun(held);
            Stats.Jams++;
            Emit(EventType.Jammed, ActingAlly.Id, t != null ? t.Id : 0, ejected, ActingAlly.Pos, aim);
        }






        public bool AimedWith(int hand) { return ActingAlly.Aimed && ActingAlly.AimedHand == hand; }

        public bool AimedAt(int hand, Unit target) { return AimedWith(hand) && (ActingAlly.AimOnId == 0 || (target != null && target.Id == ActingAlly.AimOnId)); }





        public int JamChance(WeaponSpec w) { return Weapons.JamChance(w, Cfg); }




        public int AimHand(int prefer = -1)
        {
            if (Ready(prefer) || MeleeReady(prefer)) return prefer;
            for (int h = 0; h < ActingAlly.Hands.Length; h++) if (Ready(h)) return h;
            for (int h = 0; h < ActingAlly.Hands.Length; h++) if (MeleeReady(h)) return h;
            return -1;
        }

        private bool Ready(int hand)
        {
            if (hand < 0 || hand >= ActingAlly.Hands.Length) return false;
            HeldItem h = ActingAlly.Hands[hand];
            return h != null && h.Weapon != null && h.Weapon.IsGun && h.Loaded > 0 && !h.Jammed;
        }


        private bool MeleeReady(int hand)
        {
            if (hand < 0 || hand >= ActingAlly.Hands.Length) return false;
            HeldItem h = ActingAlly.Hands[hand];
            return h != null && h.Weapon != null && h.Weapon.IsMelee && h.Weapon.Class != WeaponClass.Unarmed;
        }

        public WeaponSpec AimGun(int prefer = -1)
        {
            int hand = AimHand(prefer);
            return hand < 0 ? null : ActingAlly.Hands[hand].Weapon;
        }





        public int AimCost(int prefer = -1)
        {
            WeaponSpec w = AimGun(prefer);
            return w != null && w.IsGun && ActingAlly.FreeAimsUsed < w.FreeAims ? 0 : Cfg.CostOther;
        }


        public int AimStaminaCost { get { return Math.Max(0, Cfg.AimStamina); } }

        private bool NeedAimStamina(out string why)
        {
            why = ActingAlly.Stamina >= AimStaminaCost ? null : "stamina";
            return why == null;
        }


        private void HurtAim(Unit p)
        {
            if (!p.Aimed) return;
            HeldItem h = p.AimedHand >= 0 && p.AimedHand < p.Hands.Length ? p.Hands[p.AimedHand] : null;
            int lose = h != null && h.Weapon != null && h.Weapon.IsGun ? Cfg.Class(h.Weapon.Kind).AimLostOnHurt : 0;
            if (lose > 0 && p.AimStacks > lose) p.AimStacks -= lose;
            else DropAim(p);
        }


        internal void DropAim(Unit p)
        {
            if (!p.Aimed) return;
            p.Aimed = false;
            p.AimStacks = 0;
            p.AimOnId = 0;
            Emit(EventType.AimLost, p.Id, 0, 0, p.Pos, p.Pos);
        }







        private bool DoAim(Unit actor, int prefer, bool dry, out string why)
        {
            int cost = AimCost(prefer);
            bool otherHand = prefer >= 0 && prefer != actor.AimedHand && AimHand(prefer) == prefer;
            if (actor.Aimed && !otherHand && actor.AimOnId == 0)
            {
                WeaponSpec aimedW = WeaponInHand(actor.AimedHand);
                if (!UtilFx().AimStack || AimHand(prefer) != actor.AimedHand || aimedW == null || !aimedW.IsGun)
                {
                    if (!NeedAp(cost, out why)) return false;
                    why = "already";
                    return false;
                }
                if (AimLayers >= AimMaxLayers) { why = "stackmax"; return false; }
                if (!NeedAp(cost, out why)) return false;
                if (!NeedAimStamina(out why)) return false;
                if (dry) return true;
                actor.AP -= cost;
                if (cost == 0) actor.FreeAimsUsed++;
                actor.Stamina -= Cfg.AimStamina;
                actor.AimStacks = AimLayers + 1;
                Emit(EventType.Aimed, actor.Id, 0, actor.AimStacks, actor.Pos, actor.Pos);
                GunParts.AfterAimAction(this, actor);
                return true;
            }
            if (!NeedAp(cost, out why)) return false;
            if (AimHand(prefer) < 0) { why = "weapon"; return false; }
            if (!NeedAimStamina(out why)) return false;
            if (dry) return true;
            actor.AP -= cost;
            if (cost == 0) actor.FreeAimsUsed++;
            actor.Stamina -= Cfg.AimStamina;
            actor.Aimed = true;
            actor.AimStacks = 1;
            actor.AimOnId = 0;
            actor.AimedHand = AimHand(prefer);
            Emit(EventType.Aimed, actor.Id, 0, 0, actor.Pos, actor.Pos);
            GunParts.AfterAimAction(this, actor);
            return true;
        }





        public AmmoKind ReloadRounds(int hand)
        {
            HeldItem held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return AmmoKind.Standard;
            if (held.Weapon.Cell) return AmmoKind.Standard;
            int cal = held.Weapon.Caliber, have;
            if (ActingAlly.Ammo.TryGetValue(AmmoKeys.Key(cal, held.Rounds), out have) && have > 0) return held.Rounds;
            for (int k = 0; k < AmmoKeys.Count; k++)
                if (ActingAlly.Ammo.TryGetValue(AmmoKeys.Key(cal, (AmmoKind)k), out have) && have > 0) return (AmmoKind)k;
            return held.Rounds;
        }







        public const int ReloadedCell = -1;

        private bool DoReload(Unit actor, int hand, bool pick, AmmoKind rounds, bool dry, out string why, bool pickCell = false, int cellType = -1)
        {
            HeldItem held;

            if (!GunIn(hand, out held, out why) && !ZapIn(hand, out held)) return false;
            why = null;
            if (!pick && !pickCell && UnderReloadDue(hand)) return DoUnderReload(actor, hand, dry, out why);
            int cost = ReloadCostOf(held.Weapon);
            if (!NeedAp(cost, out why)) return false;
            AmmoKind kind = pick ? rounds : ReloadRounds(hand);
            if (held.Weapon.EatsCells)
            {


                if (pick) { why = "noammo"; return false; }
                if (!Reloading.SwapCell(held, actor.Cells, pickCell, cellType, true, out why)) return false;
                if (dry) return true;
                SpendReload(actor, held.Weapon, cost);
                Reloading.SwapCell(held, actor.Cells, pickCell, cellType, false, out why);
                Stats.AmmoUsed++;
                Emit(EventType.Reloaded, actor.Id, ReloadedCell, held.Loaded, actor.Pos, actor.Pos);
                return true;
            }
            int key = AmmoKeys.Key(held.Weapon.Caliber, kind), have;
            actor.Ammo.TryGetValue(key, out have);
            if (have <= 0) { why = "noammo"; return false; }

            if (held.Loaded >= held.Weapon.Magazine && (!pick || held.Rounds == kind)) { why = "full"; return false; }
            if (dry) return true;
            SpendReload(actor, held.Weapon, cost);
            Reloading.LoadFromStock(held, kind, actor.Ammo);
            Stats.AmmoUsed++;
            Emit(EventType.Reloaded, actor.Id, (int)kind, held.Loaded, actor.Pos, actor.Pos);
            return true;
        }






        private bool DoCellIn(Unit actor, int hand, bool dry, out string why)
        {
            HeldItem held;
            if (!GunIn(hand, out held, out why) && !ZapIn(hand, out held)) return false;
            why = null;
            if (held.Weapon == null || !held.Weapon.EatsCells) { why = "weapon"; return false; }
            int cost = ReloadCostOf(held.Weapon);
            if (!NeedAp(cost, out why)) return false;
            if (dry) return true;
            SpendReload(actor, held.Weapon, cost);
            BoltAction.Chamber(held);
            Stats.AmmoUsed++;
            Emit(EventType.Reloaded, actor.Id, ReloadedCell, held.Loaded, actor.Pos, actor.Pos);
            return true;
        }


        public int ReloadCostIn(int hand)
        {
            HeldItem held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            if (held == null || held.Weapon == null || (!held.Weapon.IsGun && held.Weapon.Zap == ZapKind.None)) return -1;
            if (UnderReloadDue(hand)) return UnderReloadCost;
            return ReloadCostOf(held.Weapon);
        }

        private bool DoBolt(Unit actor, int hand, bool dry, out string why)
        {
            HeldItem held;
            if (!GunIn(hand, out held, out why)) return false;
            if (!held.NeedsBolt) { why = "nobolt"; return false; }
            int cost = held.Weapon.BoltCost;
            if (!NeedAp(cost, out why)) return false;
            if (dry) return true;
            actor.AP -= cost;
            BoltAction.Chamber(held);
            Emit(EventType.Bolted, actor.Id, 0, 0, actor.Pos, actor.Pos);
            return true;
        }

        private bool DoClearJam(Unit actor, int hand, bool dry, out string why)
        {
            HeldItem held;
            if (!GunIn(hand, out held, out why)) return false;
            int cost = ClearJamCost(held.Weapon);
            if (!NeedAp(cost, out why)) return false;
            if (!held.Jammed) { why = "notjammed"; return false; }
            if (dry) return true;
            actor.AP -= cost;
            held.Jammed = false;
            Emit(EventType.JamCleared, actor.Id, 0, 0, actor.Pos, actor.Pos);
            return true;
        }




        public int FixArmorPick()
        {
            Unit p = ActingAlly;
            if (p.Kit == null) return -1;
            ArmorPiece[] pieces = p.Kit.Pieces;
            int best = -1;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (!pieces[i].Fixable || pieces[i].Dur >= pieces[i].Max) continue;
                if (best < 0 || pieces[i].Dur < pieces[best].Dur) best = i;
            }
            return best;
        }





        private bool DoFixArmor(Unit actor, bool dry, out string why)
        {
            Unit p = actor;
            if (p.Fabrics <= 0) { why = "nofabric"; return false; }
            int i = FixArmorPick();
            if (i < 0) { why = "nothing"; return false; }
            if (!NeedAp(FixArmorCost, out why)) return false;
            if (dry) return true;
            p.AP -= FixArmorCost;
            p.Fabrics--;
            int pct = 100;
            int[] pcts = p.FabricPcts;
            if (pcts != null && pcts.Length > 0)
            {
                pct = pcts[0];
                var rest = new int[pcts.Length - 1];
                Array.Copy(pcts, 1, rest, 0, rest.Length);
                p.FabricPcts = rest;
            }
            ArmorKit k = p.Kit.Clone();
            k.Pieces[i].Dur = ArmorDefs.FabricRepaired(k.Pieces[i].Dur, k.Pieces[i].Max, pct);
            p.Kit = k;
            Emit(EventType.ArmorFixed, p.Id, k.Dur, i, p.Pos, p.Pos);
            return true;
        }









        private bool DoUseItem(Unit actor, ItemKind item, bool dry, out string why)
        {
            why = null;
            Unit p = actor;
            if (ItemKinds.Thrown(item)) { why = "throw"; return false; }
            if (ItemKinds.BetweenRoomsOnly(item)) { why = "between"; return false; }
            if (item == ItemKind.RubbingAlcohol) { why = "target"; return false; }

            if (item == ItemKind.Caffeine) return DoIngest(actor, BattleAction.Ingest(Substances.ItemDose(ItemKind.Caffeine, -1, null, Cfg)), dry, out why);
            if (item == ItemKind.Naloxone) return DoNaloxone(actor, dry, out why);
            int useCost = ItemKinds.Medical(item) ? FirstAidCost(p, Cfg.CostOther) : Cfg.CostOther;
            if (!NeedAp(useCost, out why)) return false;
            if (p.Items[(int)item] <= 0) { why = "noitem"; return false; }

            if (item == ItemKind.ZeroChew)
            {
                if (p.Needs == null) { why = "off"; return false; }
                if (!p.Needs.CanSuppress(Cfg, out why)) return false;
                if (dry) return true;
                p.AP -= Cfg.CostOther;
                p.Items[(int)item]--;
                p.Needs.SuppressAppetite(Cfg);
                Emit(EventType.ItemUsed, p.Id, 0, (int)item, p.Pos, p.Pos);
                return true;
            }
            bool hurt = p.Hp < p.MaxHp;
            bool useful;
            switch (item)
            {
                case ItemKind.HemoBandage: useful = p.Bleeding || Dressing.Short(p.Dressing, Loadout.TempHpOf(item, Cfg, HealPct)); break;
                default: useful = ItemKinds.Medical(item) && (p.Bleeding || hurt); break;
            }
            if (!useful) { why = "useless"; return false; }
            if (dry) return true;

            if (useCost == 0 && Cfg.CostOther > 0) SpendFirstAid(p);
            p.AP -= useCost;
            ItemKinds.Spend(p.Items, ref p.UsesLeft, item, Cfg);

            if (ItemKinds.Bandage(item)) Stats.BandagesUsed++;

            if (!ItemKinds.Bandage(item) || ItemKinds.Regen(item, Cfg) > 0) Emit(EventType.ItemUsed, p.Id, 0, (int)item, p.Pos, p.Pos);
            if (ItemKinds.StopsBleed(item) && p.Bleeding)
            {
                p.Bleeding = false;
                p.BleedLeft = 0;
                Emit(EventType.BleedStopped, p.Id, 0, 0, p.Pos, p.Pos);
            }
            int heal = Math.Min(Loadout.HealOf(item, Cfg, HealPct), p.MaxHp - p.Hp);
            if (heal > 0)
            {
                p.Hp += heal;
                Emit(EventType.Healed, p.Id, 0, heal, p.Pos, p.Pos);
            }
            int temp = Loadout.TempHpOf(item, Cfg, HealPct), before = TempOf(p);
            p.Dressing = Dressing.Apply(p.Dressing, temp, ItemKinds.RegenTurns(item, Cfg), false);
            if (temp > 0) Emit(EventType.Dressed, p.Id, before, TempOf(p) - before, p.Pos, p.Pos);
            return true;
        }









        private bool DoThrow(Unit actor, BattleAction a, bool dry, out string why)
        {
            ItemKind item = a.Item;
            ThrowableDef def = Throwables.Of(item);
            if (def == null) { why = "throw"; return false; }
            int apCost = def.ApOf(Cfg);
            if (!NeedAp(apCost, out why)) return false;
            if (def.Stamina > 0 && actor.Stamina < def.Stamina) { why = "stamina"; return false; }
            if (actor.Items[(int)item] <= 0) { why = "noitem"; return false; }
            int used = def.Count(Cfg);
            if (actor.Items[(int)item] < used) { why = "few"; return false; }
            Pos c = a.Cell;
            if (!Grid.InBounds(c)) { why = "target"; return false; }
            Terrain t = Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || ClosedDoorAt(c)) { why = "target"; return false; }
            if (!Grid.Within(actor.Pos, c, def.RangeOf(Cfg))) { why = "far"; return false; }
            if (c != actor.Pos && !Grid.LineOfSight(actor.Pos, c, ClosedDoorAt)) { why = "sight"; return false; }
            if (def.NotOnSelf && GrenadeRing(c, actor.Pos) <= def.Radius) { why = "close"; return false; }
            if (dry) return true;

            actor.AP -= apCost;
            actor.Stamina -= def.Stamina;
            actor.Items[(int)item] -= used;
            DropAim(actor);
            if (c != actor.Pos) actor.Facing = DirUtil.Toward(actor.Pos, c, actor.Facing);
            Emit(EventType.Thrown, actor.Id, 0, (int)item, actor.Pos, c);
            RunThrow(def, actor, c);
            return true;
        }





        private void RunThrow(ThrowableDef def, Unit thrower, Pos c)
        {
            var x = new ThrowCtx { B = this, Def = def, Thrower = thrower, Center = c };
            foreach (ThrowEffect e in def.Effects) e.Before(x);
            foreach (ThrowEffect e in def.Effects) e.Apply(x);
            foreach (ThrowEffect e in def.Effects) e.After(x);
        }


        public static bool InBlast(Pos c, Pos at) { return Math.Abs(c.X - at.X) <= 1 && Math.Abs(c.Y - at.Y) <= 1; }


        public List<Pos> Blast3(Pos c)
        {
            var list = new List<Pos>();
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    Pos p = new Pos(c.X + dx, c.Y + dy);
                    if (Grid.InBounds(p)) list.Add(p);
                }
            return list;
        }


        public bool FlashReaches(Pos c, Pos at, int radius = 1) { return GrenadeRing(c, at) <= radius && (at == c || Grid.LineOfSight(c, at, ClosedDoorAt)); }


        public List<Unit> FlashedBy(Pos c) { return FlashedBy(c, Player); }


        public List<Unit> FlashedBy(Pos c, Unit thrower, int radius = 1)
        {
            var list = new List<Unit>();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u == thrower || u.Down || !FlashReaches(c, u.Pos, radius)) continue;
                list.Add(u);
            }
            return list;
        }





        internal void FlashStun(Unit victim, Unit thrower, Pos c, int turns = 0)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.MachineControlLock.Allow(this, victim)) return;
#endif
            if (victim.IsAlly)
            {
                victim.StunTurns = Math.Max(victim.StunTurns, Cfg.EnemyFlashStunPlayer);
                LoseStance(victim, 0, 3);
                LoseStance(victim, 1, 3);
                LoseStance(victim, 2, 3);
                DropAim(victim);
                Emit(EventType.Flashed, victim.Id, thrower.Id, Cfg.EnemyFlashStunPlayer, c, victim.Pos);
                return;
            }
            if (EliteShrugsStun(victim)) return;
            if (turns <= 0) turns = Cfg.FlashStunTurns;
            victim.StunTurns = Math.Max(victim.StunTurns, turns);
            victim.Intent = new Intent { Kind = IntentKind.Stunned };
            victim.Aimed = false;
            Emit(EventType.Flashed, victim.Id, thrower.Id, turns, c, victim.Pos);
        }


        public List<Pos> SmokeCells(Pos c, int radius = 1)
        {
            var list = new List<Pos>();
            foreach (Pos p in SquareCells(c, radius))
            {
                Terrain t = Grid.Get(p);
                if (t != Terrain.FullCover && t != Terrain.Void) list.Add(p);
            }
            return list;
        }


        public void SetEmptied(int containerId, bool emptied)
        {
            if (containerId >= 0 && containerId < Containers.Count) Containers[containerId].Emptied = emptied;
        }

        private bool DoSearch(Unit actor, int containerId, bool dry, out string why)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return DoSearchBase(actor, containerId, dry, out why);
            bool hiveCarefulSearchState = default;
            bool outcome = default;
            why = default;
            bool runBase = NRD.HiveCarefulSearch.Allow(this, actor, containerId, dry, ref why, ref outcome, out hiveCarefulSearchState);
            if (runBase) runBase = NRD.SearchSalvage.Allow(this, actor, containerId, dry, ref why, ref outcome);
            if (runBase) outcome = DoSearchBase(actor, containerId, dry, out why);
            NRD.HiveCarefulSearch.After(actor, outcome, hiveCarefulSearchState);
            return outcome;
        }

        private bool DoSearchBase(Unit actor, int containerId, bool dry, out string why)
#endif
        {
            if (!NeedAp(Cfg.CostOther, out why)) return false;
            Container c = containerId >= 0 && containerId < Containers.Count ? Containers[containerId] : null;

            if (c == null || c.Emptied) { why = c != null && c.Searched ? "empty" : "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, c.Pos)) { why = "reach"; return false; }
            if (c.CardLocked && !(CaptainCardRoom && HasGateCard)) { why = "card"; return false; }
            if (dry) return true;
            actor.AP -= Cfg.CostOther;
            if (c.CardLocked) { c.CardLocked = false; HasGateCard = false; GateCardUsed = true; }
            bool again = c.Searched;
            c.Searched = true;
            if (!again) Stats.ContainersSearched++;
            Emit(EventType.Searched, actor.Id, c.Id, again ? 1 : 0, actor.Pos, c.Pos);
            CaughtStealing(actor);
            CheckObjective();
            return true;
        }





        private bool DoUnlock(Unit actor, BattleAction a, bool dry, out string why)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                bool outcome = default;
                why = default;
                if (!NRD.CoreLock.Allow(this, a, ref why, ref outcome)) return outcome;
                if (!NRD.GuardVault.Allow(this, a, ref why, ref outcome)) return outcome;
            }
#endif
            why = null;
            Door d = a.TargetId >= 0 && a.TargetId < Doors.Count ? Doors[a.TargetId] : null;
            if (d != null && d.Shutter) { bool pried = DoPryShutter(actor, d, a, dry, out why); if (pried && d.Open) d.Welded = false; return pried; }
            if (d == null || d.Open || !d.Locked) { why = "target"; return false; }
            if (d.CardDept > 0) { why = "card"; return false; }
            if (!Grid.Adjacent(actor.Pos, d.Pos)) { why = "reach"; return false; }
            bool crowbar = a.Hand == 1;
            if (crowbar ? !HasCrowbar : !HasWire) { why = "tool"; return false; }
            if (!NeedAp(LockOpenCost(crowbar), out why)) return false;
            if (dry) return true;
            actor.AP -= LockOpenCost(crowbar);
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            if (crowbar || _rng.Percent(Cfg.LockWireChance))
            {
                d.Locked = false;
                d.Open = true;
                Emit(EventType.Unlocked, actor.Id, d.Id, crowbar ? 1 : 0, actor.Pos, d.Pos);
            }
            else Emit(EventType.UnlockFailed, actor.Id, d.Id, 0, actor.Pos, d.Pos);

            if (crowbar) CrowbarSound(actor.Pos);
            CaughtStealing(actor);
            return true;
        }






        private bool DoSwipe(Unit actor, BattleAction a, bool dry, out string why)
        {
            why = null;
            Door d = a.TargetId >= 0 && a.TargetId < Doors.Count ? Doors[a.TargetId] : null;
            if (d == null || d.Open || d.CardDept <= 0) { why = "target"; return false; }
            int card = a.Hand;
            bool gateCard = card == KeyCards.GateCard;
            if (!KeyCards.Accepts(d.CardDept, card) || (gateCard ? !HasGateCard : actor.Keys == null || actor.Keys[card] <= 0)) { why = "card"; return false; }
            if (!Grid.Adjacent(actor.Pos, d.Pos)) { why = "reach"; return false; }
            if (!NeedAp(Cfg.CostOther, out why)) return false;
            if (dry) return true;
            actor.AP -= Cfg.CostOther;
            if (gateCard) { HasGateCard = false; GateCardUsed = true; }
            else actor.Keys[card]--;
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            d.Locked = false;
            d.Open = true;
            MercPostSwipe = true;
            Emit(EventType.CardSwiped, actor.Id, d.Id, card, actor.Pos, d.Pos);
            AlertOnSwipe();
            return true;
        }

        private bool DoOpenDoor(Unit actor, int doorId, bool dry, out string why)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return DoOpenDoorBase(actor, doorId, dry, out why);
            Door swipeVaultState = default;
            bool outcome = default;
            why = default;
            try
            {
                bool runBase = NRD.CoreGate.Allow(this, doorId, ref outcome, ref why);
                if (runBase) runBase = NRD.SwipeVault.Allow(this, actor, ref doorId, ref why, ref outcome, out swipeVaultState);
                if (runBase) outcome = DoOpenDoorBase(actor, doorId, dry, out why);
                return outcome;
            }
            finally
            {
                NRD.SwipeVault.Restore(swipeVaultState);
            }
        }

        private bool DoOpenDoorBase(Unit actor, int doorId, bool dry, out string why)
#endif
        {
            if (!NeedAp(Cfg.CostOther, out why)) return false;
            Door d = doorId >= 0 && doorId < Doors.Count ? Doors[doorId] : null;
            if (d == null || d.Open) { why = "target"; return false; }
            if (d.Shutter) { why = "shutter"; return false; }
            if (d.Locked) { why = "locked"; return false; }
            if (!Grid.Adjacent(actor.Pos, d.Pos)) { why = "reach"; return false; }
            if (dry) return true;
            actor.AP -= Cfg.CostOther;
            d.Open = true;
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            Emit(EventType.DoorOpened, actor.Id, d.Id, 0, actor.Pos, d.Pos);
            return true;
        }

        private bool DoLeave(Unit actor, bool dry, out string why)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                bool outcome = default;
                why = default;
                if (!NRD.CoreLeave.Allow(this, ref outcome, ref why)) return outcome;
            }
#endif
            why = null;




            bool atDoor = actor.Pos == Entry || (HasExit && actor.Pos == Exit && ObjectiveDone);

            if (Corridor) atDoor = actor.Pos == Entry || (HasExit && actor.Pos == Exit);
            if (!atDoor && (Corridor || !(ObjectiveDone && Cleared))) { why = "reach"; return false; }
            if (dry) return true;
            HoldSurvives();
            foreach (Unit d in Units) if (Dazed(d)) WakeDazed(d);
            Outcome = Outcome.Left;
            Emit(EventType.Left, actor.Id, 0, 0, actor.Pos, actor.Pos);
            return true;
        }





        private bool DoShed(Unit actor, bool dry, out string why)
        {
            why = null;
            if (!PerkShed || !IsYou(actor)) { why = "perk"; return false; }
            if (actor.AP < Cfg.ActionPoints) { why = "ap"; return false; }
            if (dry) return true;
            actor.AP = 0;
            HoldSurvives();
            foreach (Unit d in Units) if (Dazed(d)) WakeDazed(d);
            ShedBag = true;
            Outcome = Outcome.Left;
            Emit(EventType.Left, actor.Id, 0, 0, actor.Pos, actor.Pos);
            return true;
        }













        internal bool Hurt(Unit t, int dmg, WeaponClass cls, bool nonLethal = false, int absorbed = 0, bool pierce = false, int guarded = -1, bool zap = false, bool holdShout = false, ArmorStrike strike = default(ArmorStrike))
        {
            int toHp;
            return HurtCore(out toHp, t, dmg, cls, nonLethal, absorbed, guarded, zap, holdShout, strike);
        }


        private bool HurtCore(out int toHp, Unit t, int dmg, WeaponClass cls, bool nonLethal, int absorbed, int guarded, bool zap, bool holdShout, ArmorStrike strike)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return HurtCoreBase(out toHp, t, dmg, cls, nonLethal, absorbed, guarded, zap, holdShout, strike);
            int shortCircuitState = default;
            NRD.ShortCircuit.Before(this, t, cls, zap, out shortCircuitState);
            bool outcome = HurtCoreBase(out toHp, t, dmg, cls, nonLethal, absorbed, guarded, zap, holdShout, strike);
            NRD.ShortCircuit.After(this, toHp, t, shortCircuitState, outcome);
            return outcome;
        }

        private bool HurtCoreBase(out int toHp, Unit t, int dmg, WeaponClass cls, bool nonLethal, int absorbed, int guarded, bool zap, bool holdShout, ArmorStrike strike)
#endif
        {
            toHp = 0;
            bool cheatLanded;
            if ((CheatGod || CheatOneShot) && CheatHurt(t, dmg, cls, nonLethal, out toHp, out cheatLanded)) return cheatLanded;
            if (t.Id == _trackStruckId) _trackStruck = true;
            if (LuckDodge(t, dmg - TempOf(t))) return false;
            int painBefore = t.Pain;

            if (guarded >= 0) GuardSpend(t, guarded);
            else dmg = GuardHit(t, dmg);
            int uncut = dmg;
            if (!t.IsAlly && dmg > 0) dmg = Math.Max(0, dmg - CardCut(t));
            if (!t.IsAlly) dmg = EliteShieldCut(t, dmg);
            if (t.IsAlly && dmg > 0) dmg = Math.Max(0, dmg - PlayerNumbCut(t));

            int blocked = absorbed + (uncut - dmg);
            bool numb = IsNumb(t);

            _lastLethal = !nonLethal && (cls == WeaponClass.Blade || cls == WeaponClass.HeavyBlade || cls == WeaponClass.Gun);
            if (AllyActing && !t.IsAlly) { MarkAttack(t); t.HurtByPlayer = true; }

            int soak = SoakTemp(t, dmg);
            dmg -= soak;
            absorbed += soak;
            toHp = dmg;

            if (dmg > 0)
            {
                t.Hp -= dmg;
                if (!t.IsAlly) t.LastHitByPlayer = AllyActing;
                if (Dummies && t.IsAlly && t.Hp < 1) t.Hp = Cfg.SaltsHp;
                if (Dummies && !t.IsAlly && t.Gun != null && t.Hp < 1) t.Hp = t.MaxHp;
                if (t.IsAlly) { if (!UtilFx(t).AimHoldsHurt) HurtAim(t); }
                else t.Aimed = false;
                if (t.IsAlly && t.Watching) LoseStance(t, 0, 0);
                if (t.FeelsPain && !PainLocked(t) && !numb) t.Pain += cls == WeaponClass.Blunt ? dmg * Cfg.BluntPainMultiplier : dmg;

                if (t.IsAlly) Stats.DamageTaken += dmg;
                if (t.IsAlly) WearHeadscarfHit(t);
            }

            if (nonLethal && cls == WeaponClass.Gun && t.FeelsPain && !PainLocked(t) && !numb) t.Pain += Cfg.NonLethalPainBonus;


            int painDirect = t.Pain - painBefore;
            int painArmor = Cfg.ArmorPainPct > 0 && absorbed > 0 && cls != WeaponClass.Shock && t.FeelsPain && !PainLocked(t) && !numb ? absorbed * Cfg.ArmorPainPct / 100 : 0;
            t.Pain += painArmor;

            if (IsHeavy(t) && t.Pain > painBefore) t.Pain = painBefore + (t.Pain - painBefore) / 2;
            int painPreShock = t.Pain;
            if (cls == WeaponClass.Shock || zap) ApplyShock(t);
            int painShock = t.Pain - painPreShock;

            if (t.UtilityHand != null && t.UtilityHand.PainPct != 0 && t.Pain > painBefore) t.Pain = painBefore + (t.Pain - painBefore) * (100 + t.UtilityHand.PainPct) / 100;
            if (IsVeteran(t) && t.Pain > painBefore) t.Pain = painBefore + (t.Pain - painBefore) * (IsElite(t) ? Cfg.ElitePainPct : Cfg.VeteranPainPct) / 100;
            if (t.Pain > Cfg.PainMax) t.Pain = Cfg.PainMax;

            if (painArmor > 0) t.Pain -= LinerSoakPain(t, t.Pain - PainFrom(t, painBefore, painDirect, painShock));
            if (t.IsAlly && t.Pain > Stats.PeakPain) Stats.PeakPain = t.Pain;

            TearArmor(t, strike.Tear);
            Emit(EventType.Damaged, t.Id, blocked, dmg, t.Pos, t.Pos);
            AfterHpLoss(t);

            if (dmg > 0 && PerkNoPain && !t.Down && IsYou(t)) StartBleed(t);
            if (dmg > 0 && !holdShout) Shout(t, cls);
            return true;
        }


        private int PainFrom(Unit t, int before, int add, int shock)
        {
            int p = before + add;
            if (IsHeavy(t) && p > before) p = before + (p - before) / 2;
            p += shock;
            if (t.UtilityHand != null && t.UtilityHand.PainPct != 0 && p > before) p = before + (p - before) * (100 + t.UtilityHand.PainPct) / 100;
            return Math.Min(Cfg.PainMax, p);
        }






        private bool LuckDodge(Unit t, int dmg)
        {
            if (t == null || !t.IsAlly || Dummies || dmg <= 0) return false;
            if (!Luck.CanSave(t.Luck, t.LuckSaves, Cfg)) return false;
            if (!Luck.RollSave(t.Luck, t.LuckSaves, _rng, Cfg)) return false;
            t.LuckSaves++;
            Stats.LuckSaves++;
            Emit(EventType.LuckSaved, t.Id, 0, dmg, t.Pos, t.Pos);
            return true;
        }

        private void StartBleed(Unit t)
        {
            if (CheatGod && IsYou(t)) return;
            if (t.Dressing != null && t.Dressing.Wrapped) return;

            if (t.IsAlly) t.BleedLeft = Cfg.BleedTurns;
            if (t.Bleeding) return;
            if (Dummies && !t.IsAlly && t.Gun != null) return;
            t.Bleeding = true;
            Emit(EventType.BleedStart, t.Id, 0, 0, t.Pos, t.Pos);
        }

        private void AfterHpLoss(Unit t)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                AfterHpLossBase(t);
                return;
            }
            AfterHpLossBase(t);
            NRD.InterruptRepair.After(this, t);
        }

        private void AfterHpLossBase(Unit t)
#endif
        {
            if (t.IsAlly)
            {
                if (!t.LightInjury && t.Hp < Cfg.LightInjuryBelow)
                {
                    t.LightInjury = true;
                    Emit(EventType.LightInjury, t.Id, 0, 0, t.Pos, t.Pos);
                }
                if (!t.HeavyInjury && t.Hp < Cfg.HeavyInjuryBelow)
                {
                    t.HeavyInjury = true;
                    Emit(EventType.HeavyInjury, t.Id, 0, 0, t.Pos, t.Pos);
                }
            }
            if (CheatGod && IsYou(t) && t.Hp <= 0) { t.Hp = t.MaxHp; return; }
            if (t.Hp > 0) { if (!t.IsAlly) CardsOnHpLoss(t); return; }

            if (HoldsOn(t)) { t.Hp = 0; Emit(EventType.HeldOn, t.Id, 0, 0, t.Pos, t.Pos); return; }

            if (t.IsAlly)
            {

                if (!t.SaltsUsed && t.Items[(int)ItemKind.SmellingSalts] > 0)
                {
                    t.Items[(int)ItemKind.SmellingSalts]--;
                    t.SaltsUsed = true;
                    t.Hp = Cfg.SaltsHp;
                    Stats.SaltsUsed++;
                    Emit(EventType.Revived, t.Id, 0, 0, t.Pos, t.Pos);
                    return;
                }
                t.Hp = 0;
                t.Down = true;
                if (AlliesAllDown) Outcome = Outcome.PlayerDown;
                Emit(EventType.PlayerDown, t.Id, 0, 0, t.Pos, t.Pos);
                return;
            }

            t.Hp = 0;
            t.Down = true;
            EliteNoteFoeDown(t);


            t.DownedByOther = !t.LastHitByPlayer;
            t.Intent = new Intent();
            SetBodyState(t);
            Stats.Kills++;
            Emit(EventType.UnitDown, t.Id, 0, 0, t.Pos, t.Pos);
            AnnounceClear();
        }





        internal int _burstDepth;

        internal void AnnounceClear()
        {
            if (_burstDepth > 0) return;
            LedgerBossFall();
            RatKingFall();
            if (Cleared && !_clearedAnnounced)
            {
                _clearedAnnounced = true;
                Emit(EventType.Cleared, RoomUnit, 0, Round, RoomEventPos, RoomEventPos);
            }
            AnnounceBoss();
            CheckObjective();
        }

        private void CheckObjective()
        {
            if (_burstDepth > 0) return;
            if (_objectiveAnnounced || !ObjectiveDone) return;
            _objectiveAnnounced = true;
            Emit(EventType.ObjectiveDone, RoomUnit, 0, Round, RoomEventPos, RoomEventPos);
        }




        private void AllyRoundStart(Unit p)
        {
            p.AP = Cfg.ActionPoints;
            if (p.KickDebt) { p.AP = Math.Max(0, p.AP - 1); p.KickDebt = false; }
            p.DodgesTaken = 0;

            p.Watching = false; p.WatchHand = -1; p.WatchTarget = 0;
            p.Retaliating = false; p.CounterHand = -1;
            p.Guarding = false; p.GuardHand = -1;
            p.SprintMoves = 0;
            p.FreeSteps = 0;
            p.CalibratedId = 0; p.CalibratedGun = null;
            p.FreeAimsUsed = 0;
            p.FreeReloadsUsed = 0;
            p.VolleyUsed = false; p.CqbUsed = false;
            if (p.Pain >= Cfg.PainSevereFrom) p.AP -= Cfg.PainSevereApLoss;
            NeedsRoundStart(p);
            HardGunRoundStart(p);
            if (p.Pain >= Cfg.PainMax)
            {

                p.AP = 0;
                p.Pain -= Cfg.PainOverflowRelief;
                Stats.TurnsLostToPain++;
                Emit(EventType.PainSkip, p.Id, 0, 0, p.Pos, p.Pos);
            }
            if (p.StunTurns > 0)
            {
                p.StunTurns--; p.AP = 0; p.StunnedRound = Round;
                if (p.StunTurns == 0) { p.StunFreeRound = Round; p.ShockStunned = false; }
            }
        }

        private void StartRound()
        {
            if (Cfg.MaxRounds > 0 && Round >= Cfg.MaxRounds && !Cleared)
            {
                Outcome = Outcome.Timeout;
                Emit(EventType.Timeout, RoomUnit, 0, Round, RoomEventPos, RoomEventPos);
                return;
            }
            if (CheatGod) CheatSweep();
            Round++;
            Stats.Rounds = Round;
            Emit(EventType.RoundStart, RoomUnit, 0, Round, RoomEventPos, RoomEventPos);

            for (int i = Smoke.Count - 1; i >= 0; i--)
            {
                if (--Smoke[i].RoundsLeft > 0) continue;
                Emit(EventType.SmokeGone, RoomUnit, 0, Smoke[i].Radius - 1, Smoke[i].Center, Smoke[i].Center);
                Smoke.RemoveAt(i);
            }
            if (Round > 1) { AlertStartOfTurn(); if (IsOver) return; }
            if (Round > 1) ChaseRoundStart();
            UpdateHoles();
            LedgerSpawnTick();
            UpdateReturners();
            CaptainDraw();

            foreach (Unit p in Allies) AllyRoundStart(p);

            _claimed.Clear();
            PickAlarmRunner();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || Incapacitated(u)) continue;
                u.Intent = new Intent();
                if (u.StunTurns > 0) { u.Intent.Kind = IntentKind.Stunned; u.JustBit = false; BreakWindUp(u); }
                else if (u.Panicked) PlanPanic(u, _claimed);
                else if (u.Id == AlarmRunnerId) PlanAlarm(u, _claimed);
                else if (Investigating(u)) PlanInvestigate(u);
                else if (PlanChain(u)) { }
                else if (u.Brain != null) u.Brain.Plan(this, u, _claimed);
                Emit(EventType.Intent, u.Id, u.Intent.TargetId, (int)u.Intent.Kind, u.Pos, u.Intent.Dest);
            }
            RushNewHostiles();
        }






        private void UpdateHoles()
        {
            for (int i = 0; i < Holes.Count; i++)
            {
                Hole h = Holes[i];
                if (!h.Pending) continue;
                if (IsOccupied(h.Pos))
                {
                    Unit top = UnitAt(h.Pos);
                    Emit(EventType.HoleBlocked, RoomUnit, top == null ? 0 : top.Id, 0, h.Pos, h.Pos);


                    if (top != null)
                    {
                        DamageCalc bite = DamageCalc.Of(Cfg.RatBiteDamage);
                        if (top.IsAlly) bite = bite.Pct(EnemyDamagePct);
                        HurtBy(top, bite, WeaponClass.Blade, ArmorDefs.MeleeClassStrike(WeaponClass.Blade, Cfg));
                    }
                    if (IsOver) return;
                    continue;
                }
                h.Pending = false;
                Unit rat = Enemies.Rat(_nextId++, h.Pos, Cfg);
                Toughen(rat);
                Units.Add(rat);
                Emit(EventType.Emerged, rat.Id, 0, 0, h.Pos, h.Pos);
                Trap onHole = ArmedTrapFor(rat, h.Pos);
                if (onHole != null) Spring(rat, onHole);
                if (IsOver) return;
            }


            bool kings = KingsAlive;
            if (Reinforcements <= 0 && !kings) return;
            int onBoard = 0, pending = 0;
            for (int i = 0; i < Units.Count; i++) if (!Units[i].IsAlly && !Units[i].Down) onBoard++;
            var free = new List<Hole>();
            for (int i = 0; i < Holes.Count; i++)
            {
                if (Holes[i].Pending) pending++;
                else free.Add(Holes[i]);
            }
            if (free.Count == 0 || onBoard + pending >= Cfg.RatMaxOnBoard) return;
            Hole pick = free[_rng.Next(free.Count)];
            pick.Pending = true;
            if (Reinforcements > 0) Reinforcements--;
            Emit(EventType.HoleWarn, RoomUnit, 0, Reinforcements, pick.Pos, pick.Pos);
        }

        private void EndTurn()
        {

            var hostileBefore = new HashSet<int>();
            foreach (Unit hu in Units) if (!hu.IsAlly && hu.Mood == Mood.Hostile) hostileBefore.Add(hu.Id);
            foreach (Unit p in Allies) p.KickClock += Math.Max(0, p.AP);
            IntakeTurnEnded();
            if (IsOver) return;
            AlertEndOfTurn();
            if (IsOver) return;
            _claimed.Clear();
            LedgerFlip();
            LedgerOrderedOpen();

            int count = Units.Count;
            RadioRoundStart();
            ChaseArrive();

            bool anyDevour = false;
            for (int i = 0; i < count; i++) if (!Incapacitated(Units[i]) && Units[i].Intent.Kind == IntentKind.Devour) anyDevour = true;

            HashSet<int> bandLast = null;
            for (int i = 0; i < count; i++) if (EnemyBand.Showing(Units[i])) { if (bandLast == null) bandLast = new HashSet<int>(); bandLast.Add(Units[i].Id); }
            for (int pass = anyDevour ? 0 : 1; pass < (bandLast != null ? 3 : 2) && !IsOver; pass++)
            for (int i = 0; i < count && !IsOver; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || Incapacitated(u)) continue;
                if (bandLast != null && (pass == 2) != bandLast.Contains(u.Id)) continue;
                if (anyDevour && pass < 2 && (pass == 0) != (u.Intent.Kind == IntentKind.Devour)) continue;
                u.DodgesTaken = 0;
                if (u.StunTurns > 0)
                {
                    BreakWindUp(u);
                    u.StunTurns--;
                    if (u.StunTurns == 0) { u.StunFreeRound = Round + 1; u.ShockStunned = false; }
                    if (u.StunTurns == 0 && u.ZapDazed) WakeDazed(u);
                    continue;
                }


                if (PainStuck(u)) { u.Pain -= Cfg.PainOverflowRelief; Emit(EventType.PainSkip, u.Id, 0, 0, u.Pos, u.Pos); BreakWindUp(u); continue; }
                if (u.ShoutOwed) { u.ShoutOwed = false; if (AnyoneCalmNear(u.Pos, u)) CallOut(u); }

                { Unit w = WatcherFor(u); if (w != null) React(w, u); }
                if (!IsOver && !Incapacitated(u)) SnipeAtStart(u);
                if (IsOver) break;
                if (Incapacitated(u)) continue;
                int suppressed = u.SuppressLayers;
                _actingUnitId = u.Id;
                if (u.Panicked) ActPanic(u);
                else if (u.Id == AlarmRunnerId && (u.Intent.Kind == IntentKind.AlarmRun || u.Intent.Kind == IntentKind.AlarmPull)) ActAlarm(u);
                else if (Investigating(u)) ActInvestigate(u);
                else if (ActChain(u)) { }
                else if (u.Brain != null) u.Brain.Act(this, u);
                if (!IsOver && !Incapacitated(u)) EliteRunExtraActs(u);
                SnipeNow(u);
                _actingUnitId = -1;
                EnemyKickRest(u);
                if (suppressed > 0) u.SuppressLayers = Math.Max(0, u.SuppressLayers - suppressed);
                u.PinnedExtraCells = 0;
                if (!IsOver) Notice();
                if (!IsOver) RushNewHostiles();
                if (!IsOver) WatchNewHostiles(hostileBefore);
            }
            if (!IsOver) Settle();
            if (!IsOver) LedgerCycle();
            if (!IsOver) StartRound();
        }


        private void Settle()
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.MachineEndPhase.Allow(this)) return;
#endif

            foreach (Unit u in Units)
                if (u.Dazzled) { u.Dazzled = false; if (!u.Down) Emit(EventType.DazzleWorn, u.Id, 0, 0, u.Pos, u.Pos); }
            foreach (Unit u in Units) if (!u.IsAlly) u.Wounds = null;
            TickBleedOut();
            ColdSettle();
            for (int i = 0; i < Units.Count && !IsOver; i++)
            {
                Unit u = Units[i];
                if (u.Down) continue;
                if (u.Bleeding)
                {
                    _lastLethal = true;
                    u.Hp -= Cfg.BleedPerTurn;
                    if (u.IsAlly) Stats.BledHp += Cfg.BleedPerTurn;
                    Emit(EventType.BleedTick, u.Id, 0, Cfg.BleedPerTurn, u.Pos, u.Pos);
                    AfterHpLoss(u);

                    if (u.IsAlly && Cfg.BleedTurns > 0 && !IsOver && !u.Down && u.Bleeding)
                    {
                        if (u.BleedLeft <= 0) u.BleedLeft = Cfg.BleedTurns;
                        if (--u.BleedLeft <= 0)
                        {
                            u.Bleeding = false;
                            u.BleedLeft = 0;
                            Emit(EventType.BleedStopped, u.Id, 0, 0, u.Pos, u.Pos);
                        }
                    }
                }

                if (!u.Down && !IsOver && u.Dressing != null && u.Dressing.RegenLeft > 0)
                {
                    Dressing d = u.Dressing.Clone();
                    d.RegenLeft--;
                    u.Dressing = d;
                    int heal = Math.Min(Loadout.RegenOf(ItemKind.OintmentBandage, Cfg, HealPct), u.MaxHp - u.Hp);
                    if (heal > 0) { u.Hp += heal; Emit(EventType.Healed, u.Id, 0, heal, u.Pos, u.Pos); }
                }

                int decay = u.IsAlly || Cfg.EnemyPainDecay < 0 ? Cfg.PainDecay : Cfg.EnemyPainDecay;
                if (!u.Down && u.Pain > 0) u.Pain = Math.Max(0, u.Pain - decay);
            }
            IntakeRoundPassed();
        }







        public List<Pos> IntentCells(Unit u)
        {
            var cells = new List<Pos>();
            Pos v = DirUtil.ToVec(u.Intent.Dir);
            if (RoomIntentCells(u, cells)) return cells;
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue:
                case IntentKind.LockOn:
                case IntentKind.Snatch:
                    bool reaches;
                    cells.Add(PursuePreview(u, out reaches));
                    break;
                case IntentKind.Flee:
                    cells.Add(FleeStep(u));
                    break;
                case IntentKind.Zone:
                    cells.AddRange(ZoneCells(u));
                    break;
                case IntentKind.WindUp:
                case IntentKind.Unleash:
                    cells.AddRange(WindUpCells(u));
                    break;
                case IntentKind.Charge:
                    Pos c = u.Pos;
                    for (int i = 0; i < ChargeOf(u); i++)
                    {
                        c = c + v;
                        if (!Grid.Walkable(c) || ClosedDoorAt(c) || AlarmBlocks(c)) break;
                        cells.Add(c);
                    }
                    break;
                case IntentKind.Reposition:
                    cells.Add(RepositionPreview(u));
                    break;
                case IntentKind.Sweep:

                    cells.AddRange(SweepCells(u.Pos, SweepDir(u)));
                    break;
                case IntentKind.Throw:

                    cells.AddRange(SmokeCells(u.Intent.Dest));
                    break;
            }
            return cells;
        }


        internal Unit EnemyRun(Unit u, Dir dir, int cells)
        {
            Pos v = DirUtil.ToVec(dir), from = u.Pos;
            Unit hit = null;
            int steps = 0;
            Trap caught = null;
            if (WaylayCutNow(u)) return null;

            var ahead = new List<Pos>();
            for (Pos c0 = from + v; ahead.Count < cells && Grid.Walkable(c0) && !ClosedDoorAt(c0) && !AlarmBlocks(c0) && !BlockerAt(c0); c0 = c0 + v)
            {
                ahead.Add(c0);
                if (ArmedTrapFor(u, c0) != null) break;
            }
            int left = ahead.Count;
            if (SnipeMidway(u, ref from, ahead, ref left)) return null;
            for (int i = ahead.Count - left; i < cells; i++)
            {
                Pos c = u.Pos + v;
                if (!Grid.Walkable(c) || ClosedDoorAt(c) || AlarmBlocks(c)) break;
                hit = BlockerAt(c) ? UnitAt(c) : null;
                if (hit != null) break;
                Pos prev = u.Pos;
                u.Pos = c;
                steps++;
                caught = ArmedTrapFor(u, c);
                if (caught != null) { hit = null; break; }
                if (KnifeStep(u, prev, ref from, ref steps)) { u.Facing = dir; return null; }
            }
            u.Facing = dir;
            if (steps > 0) Emit(EventType.Moved, u.Id, 0, steps, from, u.Pos);
            if (caught != null) { Spring(u, caught); return null; }
            if (steps > 0) AfterEnemyMove(u);
            return u.Down ? null : hit;
        }


        internal void Gnawed(Unit u)
        {
            if (!u.Down) Emit(EventType.Gnawed, u.Id, 0, 0, u.Pos, u.Pos);
        }


        internal void EnemyMoveToward(Unit u, Pos dest, int budget)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                EnemyMoveTowardBase(u, dest, budget);
                return;
            }
            NRD.LedgerResolution ledgerBareMoveState = default;
            NRD.LedgerBareMovePatch.Before(this, u, ref dest, budget, out ledgerBareMoveState);
            EnemyMoveTowardBase(u, dest, budget);
            NRD.LedgerBareMovePatch.After(ledgerBareMoveState);
        }

        private void EnemyMoveTowardBase(Unit u, Pos dest, int budget)
#endif
        {
            if (u.Down || WaylayCutNow(u)) return;
            int steps;
            Pos to = BestToward(u.Pos, dest, budget, out steps);
            if (to == u.Pos) return;
            Pos from = u.Pos;
            Trap caught = TrapOnPath(u, from, to, budget, ref steps);
            if (caught != null) to = caught.Pos;
            Trap foeTrap = caught == null ? FoeTrapOnPath(from, to, budget, ref steps) : null;
            if (foeTrap != null) to = foeTrap.Pos;
            if (SnipeMidway(u, ref from, FloodPath(from, to, budget), ref steps)) return;
            if (KnifeMidway(u, ref from, to, budget, ref steps)) return;
            u.Pos = to;
            if (from != to) Emit(EventType.Moved, u.Id, 0, steps, from, u.Pos);
            if (caught != null) { Spring(u, caught); return; }
            if (foeTrap != null && u.Pos == foeTrap.Pos) { SpringFoeTrap(u, foeTrap); return; }
            AfterEnemyMove(u);
        }





        private Pos BestToward(Pos from, Pos dest, int budget, out int steps)
        {
            steps = 0;
            if (dest == from) return from;
            int[] dist = Grid.Flood(from, _occupied, budget, null);
            int best = -1, bestD = Grid.Distance(from, dest), bestSteps = 0;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] <= 0) continue;
                int d = Grid.Distance(Grid.At(i), dest);
                if (d < bestD || (d == bestD && best >= 0 && dist[i] < bestSteps))
                {
                    best = i; bestD = d; bestSteps = dist[i];
                }
            }
            if (best < 0) return from;
            steps = bestSteps;
            return Grid.At(best);
        }






#if NIGHTRUN_HOST
        internal Pos PreviewEnemyWalk(Unit u, Pos goal, int budget)
        {
            Pos to = BestToward(u.Pos, goal, budget, out int steps);
            return TrapOnPath(u, u.Pos, to, budget, ref steps)?.Pos
                ?? FoeTrapOnPath(u.Pos, to, budget, ref steps)?.Pos ?? to;
        }
#endif

        public Pos PursuePreview(Unit u, out bool reaches)
        {
            Unit tgt = TargetFor(u);
            if (u.Intent.Card != CardKind.None) return CardLanding(u, tgt.Pos, out reaches);
            int steps;
            Pos at = BestToward(u.Pos, u.Intent.Dest, MoveOf(u), out steps);
            Trap trap = TrapOnPath(u, u.Pos, at, MoveOf(u), ref steps);
            if (trap != null) { reaches = false; return trap.Pos; }
            reaches = Grid.Adjacent(at, tgt.Pos);
            return at;
        }





        public Dir SweepDir(Unit u)
        {
            Dir d = u.Intent.Dir;
            Pos at = TargetFor(u).Pos;
            if (!Cfg.SweepFollows || !Grid.Adjacent(u.Pos, at)) return d;
            if (SweepCells(u.Pos, d).Contains(at)) return d;
            return DirUtil.Toward(u.Pos, at, d);
        }

        private List<Pos> SweepCells(Pos at, Dir d)
        {
            var cells = new List<Pos>();
            Pos v = DirUtil.ToVec(d), front = at + v, side = new Pos(v.Y, v.X);
            if (Grid.InBounds(front)) cells.Add(front);
            if (Grid.InBounds(front + side)) cells.Add(front + side);
            if (Grid.InBounds(front - side)) cells.Add(front - side);
            return cells;
        }





        public Pos RepositionPreview(Unit u)
        {
            if (u.Intent.Card != CardKind.None) { bool fires; return SeekStand(u, TargetFor(u).Pos, out fires); }
            int steps;
            return BestToward(u.Pos, u.Intent.Dest, MoveOf(u), out steps);
        }









        public ShotPreview PreviewEnemyShot(Unit u) { return PreviewEnemyShot(u, TargetFor(u).Pos); }


        public ShotPreview PreviewEnemyShot(Unit u, Pos playerAt)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return PreviewEnemyShotBase(u, playerAt);
            ShotPreview outcome = PreviewEnemyShotBase(u, playerAt);
            NRD.CalPreview.After(this, u, playerAt, ref outcome);
            return outcome;
        }

        private ShotPreview PreviewEnemyShotBase(Unit u, Pos playerAt)
#endif
        {
            if (u.Intent.Card == CardKind.GrenadeShot) return GrenadeCardPreview(u, playerAt);
            bool seekFires;
            Unit tgt = TargetFor(u);
            Pos stand = u.Intent.Kind != IntentKind.Reposition ? u.Pos : u.Intent.Card != CardKind.None ? SeekStand(u, playerAt, out seekFires) : RepositionPreview(u);
            Pos from = ShotOrigin(u, stand, playerAt, MovedAway(tgt, playerAt));
            var v = new ShotPreview { From = from, Stand = stand, Peek = from != stand, BlockedAt = playerAt, Distance = Grid.RangeCells(stand, playerAt) };
            if (u.Gun == null || u.Gun.Weapon == null || !u.Gun.Weapon.IsGun) return v;
            WeaponSpec w = u.Gun.Weapon;
            v.HasGun = true;
            v.Loaded = u.Gun.Loaded > 0;
            v.Jammed = u.Gun.Jammed;
            v.JamPermille = JamChance(w);
            v.Care = w.Care;
            v.CritPermille = Dummies ? 0 : CritChance(w, tgt);
            v.CritStyle = w.Style; v.CritComposure = Composure(tgt);
            v.Visible = TraceSightNow(from, playerAt, out v.BlockedAt);


            if (v.Visible)
            {
                bool underGrenade, grenadeReach;
                if (EnemyGrenadeDue(u, stand, playerAt, out underGrenade, out grenadeReach))
                {
                    if (!grenadeReach)
                    {
                        if (!underGrenade)
                        {

                            v.Grenade = true;
                            v.Chance = 0;
                            v.Damage = 0;
                            v.FanCells = null;
                            return v;
                        }

                    }
                    else
                    {
                        EnemyGrenadePreview(ref v, u, tgt, from, playerAt, underGrenade);
                        v.Shots = 1;
                        v.Guns = 1;
                        v.ShotChances = new[] { 100 };
                        v.Recoil = new[] { 0 };
                        v.CritPermille = 0;
                        v.BlockPct = 0;
                        v.BlockerId = -1;
                        if (underGrenade) { v.JamPermille = 0; v.Loaded = true; v.Jammed = false; }
                        return v;
                    }
                }
            }
            v.Base = ShotPartsFrom(u, stand, w, playerAt, out v.RangePenalty, out v.CoverPenalty, out v.PainPenalty);
            v.CoverPenalty = CoverRow(u, stand, w, playerAt, 0, EnemyM(u, w, 0));
            v.CornerCover = v.CoverPenalty > 0 && CornerCoverOnly(stand, playerAt);
            v.DazzlePenalty = DazzlePenalty(u);
            v.WoundPenalty = BodyParts.HitLoss(Cfg, u);
            v.Luck = -LuckHit;
            int pulled = OpenShots(w, EnemyWantsSingle(u, u.Gun, stand, playerAt), Math.Max(1, u.Gun.Loaded));
            v.RecoilNow = Recoil.Applies(w) ? FoeRecoil(u, w, 0, pulled) : 0;

            FoeHitOdds(ref v, u, stand, w, playerAt, tgt, EnemyM(u, w, 0, pulled));
            v.RangePenalty = FoeRangeRow(ref v, u, w, tgt, v.Base - v.CoverPenalty - v.PainPenalty - v.DazzlePenalty + v.Luck + EnemyHitBonus + CardHitBonus(u) - v.RecoilNow);

            if (v.Visible && !w.Shotgun && !w.Grenade)
            {
                ShotLine line = EnemyLine(u, w, stand, from, tgt, playerAt, 0, pulled);
                int[] ch;
                int blocker;
                BulletOdds(new[] { line }, out ch, out blocker);
                v.BlockPct = Math.Max(0, line.Chance - ch[0]);
                v.BlockerId = v.BlockPct > 0 ? blocker : -1;
                v.Chance = ch[0];
            }


            if (u.Gun2 != null && u.Gun2.Weapon != null)
            {
                v.Loaded = u.Gun.Loaded > 0 || u.Gun2.Loaded > 0;
                v.Jammed = u.Gun.Jammed && u.Gun2.Jammed;
            }
            HeldItem lead = !CanFire(u.Gun) && CanFire(u.Gun2) ? u.Gun2 : u.Gun;
            if (lead != u.Gun) { v.JamPermille = JamChance(lead.Weapon); v.Care = lead.Weapon.Care; }
            bool single = EnemyWantsSingle(u, lead, stand, playerAt);
            v.Mode = single ? FireMode.Single : FireMode.Burst;

            ArmorStrike es = EnemyStrike(u, w);
            v.Damage = ArmorCut(EnemyGunRaw(u, w, w.Shotgun ? ShotgunBand(u, stand, playerAt) : v.Distance).Pct(HardShotPct(u)), tgt, es, stand);
            if (w.Shotgun && u.Intent.Card != CardKind.ShotgunSlug)
            {

                ShotLine pl = PelletLine(u, stand, from, w, tgt, playerAt);
                double q;
                PelletOdds(pl).TryGetValue(tgt.Id, out q);
                FanHit me = PelletHit(tgt, playerAt, q, PelletCount(u, w), k => PelletArmorCut(EnemyPelletRaw(w, k), k, tgt, es, stand), v.CritPermille);
                EnemyPassPreview(ref me, pl, u, w, tgt, k => PelletArmorCut(EnemyPelletRaw(w, k), k, tgt, es, stand));
                v.Chance = me.AnyHitPct;
                v.Damage = me.AvgDamage;
                v.Fan = new List<FanHit> { me };
            }
            v.HpDamage = v.Damage; v.PoolDamage = 0;
            var recoil = new List<int>();
            v.Guns = 0;
            foreach (HeldItem g in new[] { u.Gun, u.Gun2 })
            {
                if (g == null || g.Weapon == null) continue;
                if (u.Gun2 != null && !CanFire(g)) continue;
                v.Guns++;
                bool s1 = g == lead ? single : EnemyWantsSingle(u, g, stand, playerAt);
                CardDef card = CurrentCard(u);
                int left = Math.Max(1, g.Loaded);
                double water = WaterIn(g);
                int add = Recoil.Applies(g.Weapon) ? g.Weapon.RecoilWater : 0, release = g.Weapon.RecoilReleasePermille;
                for (int open = 0; open < (card != null ? card.OpenCount : 1) && left > 0; open++)
                {

                    int n = OpenShots(g.Weapon, s1 || (Cfg.EnemySingleShot && g.Weapon.CanSingle && left <= g.Weapon.ShotsPerAction), left);
                    for (int i = 0; i < n; i++) recoil.Add(Recoil.Penalty(Recoil.At(Cfg, water, add, release, i, n)));
                    water = Recoil.After(Cfg, water, add, release, n, n);
                    left -= n;
                }
            }
            if (recoil.Count == 0) { v.Guns = 1; recoil.Add(0); }
            v.Shots = recoil.Count;
            v.Recoil = recoil.ToArray();
            return v;
        }


        private static int OpenShots(WeaponSpec w, bool single, int left) { return single ? 1 : Math.Min(w.ShotsPerAction, left); }





        private static bool EnemyShootsOnce(Unit u)
        {
            return u != null && u.Intent.Card == CardKind.None && (u.Intent.Kind == IntentKind.Fire || u.Intent.Kind == IntentKind.Reposition);
        }








        private bool EnemyGrenadeDue(Unit u, Pos stand, Pos playerAt, out bool under, out bool reach)
        {
            under = false;
            reach = false;
            if (u == null || u.Gun == null || u.Gun.Weapon == null) return false;

            if (u.UnderLoaded > 0 && EnemyShootsOnce(u) && (CanFire(u.Gun) || CanFire(u.Gun2)))
            {
                under = true;
                string whyUnder;
                reach = GrenadeReach(stand, playerAt, EnemyUnderKind, out whyUnder);
                return true;
            }
            if (u.Gun.Weapon.Grenade)
            {
                if (!CanFire(u.Gun)) return false;
                string why;
                reach = GrenadeReach(stand, playerAt, u.Gun.Rounds, out why);
                return true;
            }
            return false;
        }


        public int EnemyShotChance(Unit u, Pos stand, Pos at, int shotIndex)
        {
            return EnemyShotOdds(u, stand, at, shotIndex).P;
        }

        internal HitOdds EnemyShotOdds(Unit u, Pos stand, Pos at, int shotIndex)
        {
            WeaponSpec w = u.Gun.Weapon;
            return ShotOddsAt(u, stand, w, at, 0, EnemyM(u, w, shotIndex));
        }


        private int EnemyM(Unit u, WeaponSpec w, int shotIndex, int pull = 0)
        {
            int outcome = -FoeRecoil(u, w, shotIndex, pull) - DazzlePenalty(u) - BodyParts.HitLoss(Cfg, u) - LuckHit + EnemyHitBonus + CardHitBonus(u);
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.CalAim.After(this, u, w, ref outcome);
#endif
            return outcome;
        }






        internal void EnemyShoot(Unit u) { EnemyShoot(u, 0); }


        internal void EnemyShoot(Unit u, int shots)
        {
            Unit t = TargetFor(u);

            if (u.Down || WaylayCutNow(u) || (!CanFire(u.Gun) && !CanFire(u.Gun2))) return;
            if (SnipeNow(u)) return;
            u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
            Pos origin = ShotOrigin(u, u.Pos, t.Pos);
            if (!CanSee(origin, t.Pos))
            {
                Emit(EventType.EnemyShotVoid, u.Id, t.Id, 0, u.Pos, t.Pos);
                return;
            }
            Stats.EnemyAttacks++;
            if (!u.Pest) Stats.Spotted++;
            NoteSawYou(u);
            bool calmBefore = AnyoneCalmNear(u.Pos);

            if (shots <= 0 && u.UnderLoaded > 0 && EnemyShootsOnce(u) && EnemyFireUnder(u, origin, t.Pos, calmBefore)) return;
            Pos aim = t.Pos;
            if (CanFire(u.Gun)) EnemyFireGun(u, u.Gun, origin, calmBefore, shots);
            if (CanFire(u.Gun2)) EnemyFireGun(u, u.Gun2, origin, calmBefore, shots);
            SettleKick(u, aim, false, u.Gun, u.Gun2);
        }


        private int JamGun(HeldItem g)
        {
            g.Jammed = true;
            int n = Math.Min(g.Loaded, Weapons.JamEject(g.Weapon, Cfg));
            g.Loaded -= n;
            return n;
        }


        internal static bool CanFire(HeldItem g) { return g != null && g.Weapon != null && !g.Jammed && g.Loaded > 0; }





        private void EnemyFireGun(Unit u, HeldItem g, Pos origin, bool calmBefore, int forceShots = 0, Pos? aimAt = null)
        {
            Unit t = TargetFor(u);
            WeaponSpec w = g.Weapon;
            if (w.Grenade) { EnemyFireGrenade(u, g, origin, aimAt ?? t.Pos, calmBefore); return; }
            u.ShotRound = Round;
            bool jam = w.Barrels == 0 && !Dummies && GunJam(u, g, JamChance(w));
            if (jam && w.Shotgun && !w.RevolverFeed) { EnemyJam(u, g, t); return; }
            if (w.Shotgun)
            {

                int blasts = forceShots > 0 ? forceShots : w.ShotsPerAction;
                if (w.Barrels > 0)
                {
                    blasts = EnemyBlasts(g, forceShots);
                    int dry = Dummies ? 0 : BarrelDuds(u, g, blasts);
                    for (int i = 0; i < dry; i++) EnemyJam(u, g, t);
                    blasts -= dry;
                    if (blasts <= 0) return;
                }
                else if (jam)
                {
                    EnemyJam(u, g, t);
                    blasts = Math.Min(blasts - 1, g.Loaded);
                    if (blasts <= 0) return;
                }
                AddKick(u, g, EnemyFireShotgun(u, g, origin, aimAt ?? t.Pos, blasts));
                MakeNoise(w.Noise, u.Pos, NoiseKind.Gunshot, calmBefore);
                if (w.Suppressed <= 0) Flash(u.Pos);
                if (Dummies) g.Loaded = w.Magazine;
                return;
            }
            bool single = forceShots <= 0 && EnemyWantsSingle(u, g, u.Pos, t.Pos);
            int shots = forceShots > 0 ? Math.Min(forceShots, g.Loaded) : OpenShots(w, single, g.Loaded);
            int pulled = shots;
            int dud = -1;
            if (jam && w.RevolverFeed && shots > 1) { dud = JamShot(w, shots); jam = false; }
            if (jam)
            {
                shots = JamShot(w, shots);
                if (shots == 0) { EnemyJam(u, g, t); return; }
            }
            if (g.Loaded >= g.Capacity) g.FullMag = true;
            g.Loaded -= shots;
            int sureAt = !Dummies && (w.Special & GunSpecial.LastRound) != 0 && g.FullMag && g.Loaded == 0 ? shots - 1 : -1;
            int kept = 0, duds = 0;
            var who = new Unit[shots];
            for (int i = 0; i < shots; i++) who[i] = t;
            List<Unit> foes = GunParts.Foes(this, w, u);
            int critP = Dummies ? 0 : CritChance(w, t);
            Unit critOn = t;
            ShotVolley vol = RecordEvents ? new ShotVolley { Round = Round, ShooterId = u.Id, TargetId = t.Id, Gun = w, Mode = shots > 1 ? FireMode.Burst : FireMode.Single, Rounds = AmmoKind.Standard } : null;
            for (int i = 0; i < shots; i++)
            {

                GunParts.Retarget(this, w, origin, who, i, shots, foes);
                t = who[i];
                if (GunParts.Holds(w, t, shots)) { kept++; continue; }
                if (i == dud) { duds++; Emit(EventType.EnemyMisfire, u.Id, t.Id, 0, u.Pos, t.Pos); continue; }
                if (t != critOn) { critOn = t; critP = Dummies ? 0 : CritChance(w, t); }
                ShotLine line = EnemyLine(u, w, u.Pos, origin, t, t.Pos, i, pulled);
                ShotReport rep = ShotReport.Add(vol, line, i);
                int ev0 = Events.Count;
                if (rep != null) { rep.HasCalc = true; rep.Calc = EnemyHitRows(u, w, t, i, pulled); }
                BulletEnd be; int eroll;
                bool landed = FireBullet(line, i, AmmoKind.Standard, out be, out eroll);
                if (rep != null)
                {
                    rep.Roll = eroll; rep.DodgeRoll = be.DodgeRoll; rep.Outcome = be.Kind;
                    rep.BlockerId = be.BlockedBy != null ? be.BlockedBy.Id : -1;
                    if (!landed)
                    {
                        rep.Attach(Events, ev0);
                        if (be.Victim != null) { rep.VictimId = be.Victim.Id; rep.HpMax = be.Victim.MaxHp; rep.HpAfter = be.Victim.Hp; rep.Down = be.Victim.Down; }
                    }
                }
                if (!landed) continue;
                Stats.EnemyHits++;
                Emit(EventType.EnemyShotHit, u.Id, t.Id, i, origin, t.Pos);
                StampRoll(eroll, line.P);
                StampShot(be);
                int ecrit = RollCrit(critP, u, t, i, i == sureAt);
                int edist = Grid.RangeCells(u.Pos, t.Pos);
                if (rep != null)
                {
                    rep.Attach(Events, ev0);
                    NoteEnemyShotDamage(rep, u, w, t, edist, ecrit, HardShotPct(u), critP);
                }
                int hev = Events.Count;
                HurtBy(t, EnemyGunRaw(u, w, edist).Pct(ecrit).Pct(HardShotPct(u)), WeaponClass.Gun, EnemyStrike(u, w), u);
                if (rep != null) rep.After(t, Events, hev);
            }
            g.Loaded += kept;
            KeepRecoil(g, w.RecoilWater, shots - kept - duds, pulled);
            AddKick(u, g, shots - kept - duds);
            EnemyWear(w, shots - kept - duds);
            if (kept > 0) jam = false;
            MakeNoise(w.Noise, u.Pos, NoiseKind.Gunshot, calmBefore);
            if (w.Suppressed <= 0) Flash(u.Pos);
            if (jam) EnemyJam(u, g, t);
            if (Dummies) g.Loaded = w.Magazine;
        }

        private void EnemyJam(Unit u, HeldItem g, Unit t) { EnemyJamAt(u, g, t.Id, t.Pos); }


        internal void EnemyJamAt(Unit u, HeldItem g, int targetId, Pos to)
        {
            if (g.Weapon.RevolverFeed)
            {
                g.Loaded = Math.Max(0, g.Loaded - 1);
                Emit(EventType.EnemyMisfire, u.Id, targetId, 0, u.Pos, to);
                return;
            }
            int ejected = JamGun(g);
            Emit(EventType.EnemyJammed, u.Id, targetId, ejected, u.Pos, to);
        }


        internal void EnemyReload(Unit u)
        {
            if (u.Gun == null || u.SpareMags <= 0) return;
            u.SpareMags--;
            EnemyFill(u.Gun);
            if (u.Gun2 != null && u.Gun2.Weapon != null) EnemyFill(u.Gun2);
            Emit(EventType.EnemyReloaded, u.Id, 0, u.Gun.Loaded, u.Pos, u.Pos);
        }


        private static void EnemyFill(HeldItem g)
        {
            g.Loaded = g.Weapon.Barrels > 0 ? Math.Min(g.Weapon.Magazine, g.Loaded + RulesConfig.BarrelsPerReload) : g.Weapon.Magazine;
        }


        internal void EnemyClearJam(Unit u)
        {
            bool j1 = u.Gun != null && u.Gun.Jammed, j2 = u.Gun2 != null && u.Gun2.Jammed;
            if (!j1 && !j2) return;
            if (j1) u.Gun.Jammed = false;
            if (j2) u.Gun2.Jammed = false;
            Emit(EventType.EnemyJamCleared, u.Id, 0, 0, u.Pos, u.Pos);
        }






        public List<GunDrop> GunDrops()
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return GunDropsBase();
            List<GunDrop> outcome = GunDropsBase();
            NRD.MachineDrops.After(this, outcome);
            return outcome;
        }

        private List<GunDrop> GunDropsBase()
#endif
        {
            var list = new List<GunDrop>();
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Gun == null || u.Gun.Weapon == null || (!u.Panicked && (!u.Down || u.Escaped))) continue;
                AddGunDrop(list, u, u.Gun, u.LeavesGun);
                if (u.Gun2 != null && u.Gun2.Weapon != null) AddGunDrop(list, u, u.Gun2, u.LeavesGun2);
            }
            return list;
        }





        private static void AddGunDrop(List<GunDrop> list, Unit u, HeldItem g, bool left)
        {
            if (!left && u.SpareMags <= 0) return;
            list.Add(new GunDrop
            {
                UnitId = u.Id, GunLeft = left, GunId = g.Weapon.Id, Caliber = g.Weapon.Caliber,
                Loaded = g.Loaded, Jammed = g.Jammed, SpareMags = u.SpareMags,
                Mods = u.GunMods, Care = g.Weapon.Care
            });
        }




        public int EnemyMeleeChance(Unit u, int hitBonus = 0, Unit target = null) { return EnemyMeleeOdds(u, hitBonus, target).P; }


        internal HitOdds EnemyMeleeOdds(Unit u, int hitBonus, Unit target)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.MachineHit.Before(this, u, ref hitBonus, target);
#endif
            bool you = target == null || target.IsAlly;
            Unit t = target ?? Player;
            int open = u.AttackHit + hitBonus - PainHitPenalty(u) - DazzlePenalty(u) - BodyParts.HitLoss(Cfg, u) - (you ? LuckHit - EnemyHitBonus : 0);
            return FoeOdds(open, DodgeTotal(t, 0), u, t);
        }


        public int EnemyMeleeDamage(Unit u, Unit t, int damageBonus = 0) { return ArmorCut(EnemyMeleeRaw(u, damageBonus), t, MeleeStrikeOf(u), u.Pos); }


        public DamageCalc EnemyMeleeRaw(Unit u, int damageBonus = 0)
        {
            DamageCalc outcome = DamageCalc.Of(MeleeBase(u) + damageBonus).Pct(EnemyDamagePct).Pct(BodyParts.DamageKept(Cfg, u));
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native) NRD.MachinePower.After(this, u, damageBonus, ref outcome);
#endif
            return outcome;
        }




        public int EnemyHpPct = 100;

        public int EnemyDamagePct = 100;


        public int EnemyMoveBonus;

        public int ArmoredLeft;

        public int ArmoredNext;

        public int HealPct = 100;

        public bool EnemyFirst;

        public bool PerkNoPain;
        public bool PerkNightBlind;
        public bool PerkGunShy;
        public bool PerkShed;
        public bool ShedBag;


        private bool IsYou(Unit u) { return u != null && Player != null && u.Id == Player.Id; }


        public int NightBlindHit(Unit target)
        {
            return target == null ? 0 : NightBlindAt(ActingAlly, ActingAlly.Pos, target.Pos);
        }





        private int NightBlindAt(Unit shooter, Pos stand, Pos at)
        {
            if (!PerkNightBlind || !IsYou(shooter) || LightOnOf(shooter)) return 0;
            return Grid.RangeCells(stand, at) > Cfg.NightBlindRange ? Cfg.NightBlindPenalty : 0;
        }


        private static bool IsGunAction(ActionType t)
        {
            switch (t)
            {
                case ActionType.Shoot: case ActionType.ShootAt: case ActionType.Volley: case ActionType.Cqb: case ActionType.Band:
                case ActionType.Watch: case ActionType.Snipe:
                    return true;
                default: return false;
            }
        }

        public RunDifficulty Difficulty;







        internal void Toughen(Unit u)
        {
            Strengthen(u);
            GivePlate(u);
        }

        private void Strengthen(Unit u)
        {
            if (u == null || u.IsAlly) return;
            if (EnemyHpPct != 100)
            {
                u.MaxHp = (u.MaxHp * EnemyHpPct + 50) / 100;
                u.Hp = (u.Hp * EnemyHpPct + 50) / 100;
            }
            if (EnemyMoveBonus > 0) u.MoveCells += EnemyMoveBonus;
        }

        private void GivePlate(Unit u)
        {
            if (u == null || u.IsAlly || ArmoredLeft <= 0) return;
            PutOnPlate(u, ArmoredNext++);
            ArmoredLeft--;
        }





        internal void PutOnPlate(Unit u, int n)
        {
            string id = Cfg.ArmoredPlateNormal;
            string[] hard = Cfg.ArmoredPlatesHard;
            if (Difficulty != RunDifficulty.Normal && hard != null && hard.Length > 0) id = hard[Math.Abs(n) % hard.Length];
            ArmorPiece plate = ArmorDefs.New(id, Cfg);
            if (plate == null) return;
            var list = new List<ArmorPiece>();
            if (u.Kit != null) foreach (var p in u.Kit.Pieces) if (!p.Plate) list.Add(p.Clone());
            list.Insert(0, plate);
            u.Kit = ArmorKit.Of(list.ToArray());
            u.Kit.FillTemp();
            u.ArmorWeight = u.Kit.Weight(Cfg);
        }


        public DamageCalc EnemyGunRaw(WeaponSpec w, int distance) { return DamageCalc.Of(BaseDamage(w, distance)).Pct(EnemyDamagePct); }


        public DamageCalc EnemyGunRaw(Unit shooter, WeaponSpec w, int distance)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return EnemyGunRawBase(shooter, w, distance);
            DamageCalc outcome = EnemyGunRawBase(shooter, w, distance);
            NRD.CalDamage.After(this, shooter, w, distance, ref outcome);
            return outcome;
        }

        private DamageCalc EnemyGunRawBase(Unit shooter, WeaponSpec w, int distance)
#endif
        {
            if (shooter != null && shooter.Gun2 != null && shooter.Shields && Cfg.CampBossShotDamage > 0) return DamageCalc.Of(CampBossShot).Pct(EnemyDamagePct).Pct(BodyParts.DamageKept(Cfg, shooter));
            return EnemyGunRaw(w, distance).Pct(BodyParts.DamageKept(Cfg, shooter));
        }


        public int EnemyMeleeCrit(Unit u, Unit t) { return Dummies || u == null ? 0 : CritChance(u.MeleeStyle, t); }


        internal bool EnemyAttack(Unit u, Unit t, int hitBonus, int damageBonus)
        {
            if (u.Down || t.Down || WaylayCutNow(u)) return false;
            if (SnipeNow(u)) return false;
            if (t.IsAlly) Stats.EnemyAttacks++;
            if (t.IsAlly && !u.Pest) Stats.Spotted++;
            if (t.IsAlly) NoteSawYou(u);
            if (t.IsAlly && u.DashesAfterBite) u.JustBit = true;
            int roll;
            if (!RollBoth(u, t, EnemyMeleeOdds(u, hitBonus, t), out roll))
            {
                Emit(EventType.EnemyMiss, u.Id, t.Id, 0, u.Pos, t.Pos);
                if (t.IsAlly) Counter(u, t);
                return false;
            }
            int critP = EnemyMeleeCrit(u, t);
            if (t.IsAlly) Stats.EnemyHits++;
            Emit(EventType.EnemyHit, u.Id, t.Id, 0, u.Pos, t.Pos);
            int absorbed, guarded;
            ArmorStrike ms = MeleeStrikeOf(u);
            int dmg = Incoming(t, EnemyMeleeRaw(u, damageBonus).Pct(RollCrit(critP, u, t, 0)), ms, out absorbed, out guarded, u);
            int toHp;
            bool took = HurtCore(out toHp, t, dmg, u.AttackClass, false, absorbed, guarded, false, false, ms);
            if (took && toHp > 0 && !t.Down && _rng.Percent(CardBleed(u))) StartBleed(t);
            if (took) HandThorn(u, t);
            if (t.IsAlly) Counter(u, t);
            return true;
        }





        private void HandThorn(Unit attacker, Unit victim)
        {
            HandFx hf = victim.UtilityHand;
            if (hf == null || hf.ThornDmg <= 0 || attacker.Down) return;
            Emit(EventType.HandThorn, victim.Id, attacker.Id, 0, victim.Pos, attacker.Pos);
            int acting = _actingAllyId;
            _actingAllyId = victim.Id;
            try
            {
                ArmorStrike bs = ArmorDefs.MeleeClassStrike(WeaponClass.Blade, Cfg);
                DamageCalc raw = DamageCalc.Of(hf.ThornDmg);
                int dmg = ArmorCut(raw, attacker, bs), toHp;
                HurtCore(out toHp, attacker, dmg, WeaponClass.Blade, false, Absorbed(raw, attacker, bs), -1, false, false, bs);
                if (toHp > 0 && !attacker.Down && _rng.Percent(hf.ThornBleed)) StartBleed(attacker);
            }
            finally { _actingAllyId = acting; }
        }


        internal void StampRoll(int roll, int chance)
        {
            if (!RecordEvents || Events.Count == 0) return;
            BattleEvent e = Events[Events.Count - 1];
            e.Roll = roll; e.Chance = chance;
            Events[Events.Count - 1] = e;
        }

        internal void Emit(EventType type, int unitId, int targetId, int amount, Pos from, Pos to)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native)
            {
                EmitBase(type, unitId, targetId, amount, from, to);
                return;
            }
            EmitBase(type, unitId, targetId, amount, from, to);
            NRD.TrialRestun.After(this, type, unitId);
        }

        private void EmitBase(EventType type, int unitId, int targetId, int amount, Pos from, Pos to)
#endif
        {
            if (type == EventType.Moved) { Unit mover = Find(unitId); if (mover != null) mover.WalkedRound = Round; CountSteps(unitId, amount); }
            NoteFoeBait(type, unitId);
            if (!RecordEvents) return;
            Events.Add(new BattleEvent { Type = type, UnitId = unitId, TargetId = targetId, Amount = amount, From = from, To = to });
        }
    }
}
