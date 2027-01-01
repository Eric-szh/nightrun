using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum Outcome { Ongoing, PlayerDown, Left, Timeout }






    public sealed partial class Battle
    {
        public readonly RulesConfig Cfg;

        public Grid Grid;
        public List<Unit> Units = new List<Unit>();
        public readonly List<Container> Containers = new List<Container>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();





        public Unit Player;

        public const int HeroId = 0;




        public Unit Hero { get { return Find(HeroId); } }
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

        public bool LeftAtExit { get { return Corridor && Outcome == Outcome.Left && HasExit && HeroAt(Exit); } }

        private Rng _rng;
        private readonly AttackResolver _attack;
        private readonly Rehearsal _rehearsal;
        private WeaponSpec _unarmed;
        private bool _clearedAnnounced;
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
        internal readonly HashSet<int> _claimed = new HashSet<int>();
        private readonly Func<Pos, bool> _occupied;

        public Rng Rng { get { return _rng; } }
        public bool IsOver { get { return Outcome != Outcome.Ongoing; } }





        internal const int RoomUnit = 0;


        internal Pos RoomEventPos { get { return Player.Pos; } }

        public bool Cleared
        {
            get
            {

                if (RatsInHoles > 0) return false;
                for (int i = 0; i < Units.Count; i++)
                {
                    Unit u = Units[i];
                    if (u.LateReturner) continue;
                    if (Packs.Guarding(u)) return false;
                    if (Packs.Routed(this, u)) continue;
                    if (u.IsThreat) return false;



                    if (!u.IsAlly && !u.Down && !u.Surrendered && !u.Pest && u.Attitude == Attitude.Hostile) return false;
                }
                return true;
            }
        }







        public RoomMemory Remember(RoomMemory prev)
        {
            var m = new RoomMemory { GunSeed = _gunSeed, Reinforcements = RatsInHoles, GruntWant = _gruntWant, GruntAnchor = _gruntAnchor, CaptainLast = _capLastMask };


            foreach (Unit u in Units)
                if (!u.IsAlly && u.Pest && u.Id > _mapUnits && !u.Down && u.Body == BodyState.Up) m.Reinforcements++;
            Moments.RoomOut.Run(new BattleCtx(this) { Memory = m, Prev = prev }); if (prev != null) { m.GoneUnits.UnionWith(prev.GoneUnits); m.SearchedContainers.UnionWith(prev.SearchedContainers); m.RushedUnits.UnionWith(prev.RushedUnits); }
            foreach (Unit u in Units) if (!u.IsAlly && !u.Pest && u.Rushed) m.RushedUnits.Add(u.Id);

            foreach (Unit u in Units)
                if (!u.IsAlly && (u.Id <= _mapUnits || !u.Pest) && (u.Down || u.Panicked || Packs.Bolts(this, u) || u.Body != BodyState.Up)) m.GoneUnits.Add(u.Id);
            m.NeutralsTurned = prev != null && prev.NeutralsTurned || Units.Exists(u => !u.IsAlly && u.Attitude == Attitude.Neutral && u.Mood == Mood.Hostile);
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
            KeepLeft(m, prev);
            AlertRemember(m);
            ChainsRemember(m);
            CartelRemember(m);
            HardGunRemember(m);
            LedgerRemember(m);
            ShelvesRemember(m, prev);
            GateRemember(m, prev);
            DoorsRemember(m, prev);
            StayersRemember(m); this.GroundRemember(m);
            return m;
        }


        private static void Recall(Unit u, RoomMemory mem)
        {
            if (mem == null || u.IsAlly) return;
            if (mem.NeutralsTurned && u.Attitude == Attitude.Neutral) u.Mood = Mood.Hostile;
            if (!u.Pest && mem.RushedUnits.Contains(u.Id)) u.Rushed = true;
            if (mem.Cards != null && mem.Cards.TryGetValue(u.Id, out CardState cs)) u.Cards = cs.Clone();
            if (mem.Stolen != null && mem.Stolen.TryGetValue(u.Id, out int stolen)) u.Stolen = stolen;
            if (mem.Grabbed != null && mem.Grabbed.TryGetValue(u.Id, out HeldItem grabbed) && grabbed != null) u.Grabbed = grabbed.Clone();
        }

        public Battle(RoomSetup setup, RulesConfig cfg, ulong seed, GunBook guns = null)
        {
            Cfg = cfg; Guns = guns ?? GunBook.For(cfg); Guns.Enter();
            _rng = new Rng(seed);
            _gunSeed = setup.Memory != null && setup.Memory.GunSeed != 0 ? setup.Memory.GunSeed : setup.GunSeed != 0 ? setup.GunSeed : Placements.Mix(seed, 0x47554E53454544UL);
            _spread = SpreadRng(seed);
            _drink = DrinkRng(seed);
            _pierce = PierceRng(seed);
            _replan = ReplanRng(seed);
            _attack = new AttackResolver(seed);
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
            States = setup.States.Copy();
            Running.Trip = setup.Trip;

            int h = setup.Map.Length, w = setup.Map[0].Length;
            Grid = new Grid(w, h, cfg.Diagonal) { WallCore = cfg.SightWallCore };
            Loadout lo = setup.Loadout ?? new Loadout();
            StreakInit(lo);

            Unit you = new Unit
            {
                Id = HeroId, Kind = "player", IsAlly = true, Facing = Dir.Right,
                MaxHp = lo.MaxHp(cfg, this), Hp = HpGoingIn(lo),
                Armor = 0, ArmorWeight = WeightOf(lo, cfg), Pain = lo.Pain,
                Dressing = lo.Dressing == null ? null : lo.Dressing.Clone(),
                Incision = lo.Incision == null ? null : lo.Incision.Clone(),
                FeelsPain = true,
                LightInjury = lo.LightInjury, HeavyInjury = lo.HeavyInjury,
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
                States = lo.States.Copy(), UtilityHand = lo.UtilityHand,
                Stamina = lo.Stamina < 0 ? cfg.StaminaMax : Math.Min(lo.StaminaCap(cfg, this), lo.Stamina)
            };
            foreach (HeldItem gun in you.Hands) if (gun != null) gun.ClearRecoil();
            UtilityDefs.Changed(you.Passives, you.Passives, you.Needs, you.States);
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
            Func<char, Pos, bool> place = Placer(setup);
            for (int y = 0; y < h; y++)
            {
                if (setup.Map[y].Length != w) throw new ArgumentException("地图第 " + y + " 行的宽度不对");
                for (int x = 0; x < w; x++)
                {
                    Pos p = new Pos(x, y);
                    if (place(setup.Map[y][x], p)) continue;
                    Grid.Set(p, MapGround.Of(setup.Map[y][x]));
                    switch (setup.Map[y][x])
                    {
                        case '.': case 'h': case '#': case ' ': break;
                        case 'C':
                            if (setup.NoBoxes != null && Array.IndexOf(setup.NoBoxes, Containers.Count) >= 0)
                            {
                                Grid.Set(p, Terrain.Floor);
                                Containers.Add(new Container { Id = Containers.Count, Pos = new Pos(-99, -99), Searched = true, Emptied = true, Absent = true });
                                break;
                            }
                            Containers.Add(new Container { Id = Containers.Count, Pos = p });
                            break;
                        case GateCorridors.PrizeChar:
                            Containers.Add(new Container { Id = Containers.Count, Pos = p, CardLocked = true });
                            break;
                        case 'M':
                            Containers.Add(new Container { Id = Containers.Count, Pos = p, Marked = true });
                            break;
                        case 'P': Player.Pos = p; Entry = p; break;
                        case 'E': Exit = p; HasExit = true; break;
                        case 'X': BackDoor = p; HasBackDoor = true; break;
                        case 'o': Holes.Add(new Hole { Pos = p }); break;
                        case RoomRuleIds.ShelfChar: Shelves.Add(p); break;
                        case 'D': Doors.Add(new Door { Id = Doors.Count, Pos = p }); break;
                        case 'L': Doors.Add(new Door { Id = Doors.Count, Pos = p, Locked = true }); break;
                        case KeyCards.DoorChar: Doors.Add(new Door { Id = Doors.Count, Pos = p, Locked = true, CardDept = Math.Max(1, setup.CardDept) }); break;
                        default:
                            if (CartelCell(setup.Map[y][x], p)) break;
                            throw new ArgumentException("地图里有不认识的字符: " + setup.Map[y][x]);
                    }
                }
            }

            if (setup.HasRemains)
            {
                Grid.Set(setup.RemainsAt, Terrain.HalfCover);
                Containers.Add(new Container { Id = Containers.Count, Pos = setup.RemainsAt, Remains = true });
            }
            LockedBoxState.Start(this, setup.Memory);
            if (Holes.Count == 0) Reinforcements = 0;

            if (setup.BudgetGuns == null && Boss && Difficulty == RunDifficulty.Normal && Holes.Count > 0 && Units.Exists(u => u.Def == EnemyDefs.MeatRat))
                Reinforcements = Math.Max(0, Math.Min(Reinforcements, cfg.RatBossNormalRats));
            CartelAfterMap(setup);
            LedgerAfterMap(setup, seed);
            if (setup.RatsGone) ClearRats();

            foreach (Unit u in Units)
                if (u.Def == EnemyDefs.ScavRaider || u.Waylays || Enemies.IsCarrier(u.Kind)) u.Facing = DirUtil.Toward(u.Pos, Entry, u.Facing);

            Dark = setup.Dark;
            Barter = setup.Barter && !setup.Ambush;
            ReturnersLeft = setup.GrudgeHere ? 0 : Math.Max(0, setup.Returners);
            SwapWeapons(setup.TonightToGun, setup.TonightToPipe);
            ArmScavengers(setup.TonightToGun - TonightGunsAdded);
            if (setup.Patrols != null && !setup.GrudgeHere)
            {
                foreach (int[] r in setup.Patrols)
                {
                    Unit walker = UnitAt(new Pos(r[0], r[1]));
                    if (walker == null || walker.IsAlly) throw new ArgumentException("巡逻路线的起点 (" + r[0] + "," + r[1] + ") 上没有人");
                    walker.Patrol = new[] { new Pos(r[0], r[1]), new Pos(r[2], r[3]) };
                    walker.PatrolIndex = 1;
                }
            }
            this.GroundFromLayout(setup.Ground, true);

            SetLocals(setup);
            int layoutUnits = _nextId - 1;
            if (setup.GrudgeHere) PlaceGrudge(setup.SiteId, setup.GrudgeAllies);
            else
            {
                GruntsPlaced = PlaceGrunts(setup);
                PlaceExtras(setup.MoreFoes.Length, (i, id, c) => LocalsState.Named(this, setup.MoreFoes[i], id, c));
                AlarmExtraPlaced = PlaceExtras(setup.AlarmExtra + Math.Max(0, setup.TonightExtra), (i, id, c) => Local(id, c));
            }
            SoftenNormalRoom();
            ApplyTonightHigh(setup.TonightHigh);
            _mapUnits = _nextId - 1;

            ApplyPlacement(setup.Placement, layoutUnits);

            RemoveForTonight(setup.TonightFewer + NormalFewerFor(setup.SiteId, setup.BudgetGuns), layoutUnits);
            ApplyGruntLoot();
            int goodsLeft = setup.TonightExtraGoods;
            if (Barter) StartBarter();
            RoomRulesState.CalmDown(this);
            RollGrenades();


            RoomMemory mem = setup.Memory;
            ShelvesStart(setup, mem);
            CaptainStart(setup);
            foreach (Unit u in Units) GivePlate(u);
            LedgerRecreate(mem);
            if (mem != null)
            {
                foreach (Unit u in Units) if (!u.IsAlly && mem.GoneUnits.Contains(u.Id)) _goneUnits[u.Id] = u;
                Units.RemoveAll(u => !u.IsAlly && mem.GoneUnits.Contains(u.Id));
                RecallContainers(mem);
                foreach (Unit u in Units) Recall(u, mem);
                Reinforcements = Holes.Count == 0 ? 0 : Math.Max(0, mem.Reinforcements);
            }
            AlertSetup(mem);
            ChainsStart(mem);
            CartelStart(mem);
            HardGunStart(mem);
            LedgerStart(mem);
            GateStart(setup, mem);
            DoorsRestore(mem);
            ReadyGear(mem);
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

            foreach (Unit u in Units) if (u.Id <= _mapUnits) Strengthen(u);
            int grown;
            if (mem != null && mem.Grown != null) foreach (Unit u in Units) if (!u.IsAlly && mem.Grown.TryGetValue(u.Id, out grown)) Grow(u, grown);
            GuardState.Set(this, setup.GuardAt != null ? new Pos(setup.GuardAt[0], setup.GuardAt[1]) : (Pos?)null);
            this.GroundStartUp(mem);
            if (mem == null) this.GroundFromLayout(setup.Ground, false);
            CoverSearchStart(setup.CoverLoot, mem);
            AllyRules.Start(this, setup);
            EnemyFirst = setup.EnemyFirst;
            PerkNoPain = setup.PerkNoPain;
            PerkNightBlind = setup.PerkNightBlind;
            PerkGunShy = setup.PerkGunShy;
            PerkShed = setup.PerkShed;



            if (setup.Ambush) foreach (Unit u in Units) if (!u.IsAlly && u.Identity == Identity.Bystander) u.Identity = Identity.Target;

            if (setup.Ambush) foreach (Unit u in Units) if (Packs.Guarding(u)) u.Mood = Mood.Hostile;
            if (SiteAlerted || setup.Wary || setup.OnGuard || setup.Ambush) ApplySiteAlert(SiteAlerted ? 0 : setup.Lookout ? 2 : setup.Wary ? 1 : setup.OnGuard ? 5 : 3, setup.Lookout);
            else if (MercPostSwipe) ApplySiteAlert(4, false);
            TurnFromDoor();
            Moments.RoomIn.Run(new BattleCtx(this) { Lo = setup.Loadout ?? new Loadout(), Memory = setup.Memory }); Notice();
            CutStart();
            StartRound(); Guns.Leave();
        }

        private Battle(Battle o, ulong seed, bool rehearse)
        {
            if (rehearse) _rehearsal = new Rehearsal();
            Cfg = o.Cfg; Grid = o.Grid; Guns = o.Guns.Copy();
            _rng = new Rng(seed);
            _gunSeed = o._gunSeed;
            _spread = SpreadRng(seed);
            _drink = DrinkRng(seed);
            _gear = GearRng(seed);
            _pierce = PierceRng(seed);
            _replan = ReplanRng(seed);
            _attack = new AttackResolver(seed, o._attack);
            _alert = AlertRng(seed);
            _trait = TraitRng(seed);
            AlertCopy(o);
            ChainsCopy(o);
            CartelCopy(o); GateCopy(o); ChasersCopy(o); ShelvesCopy(o); ActCopy(o);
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
            _gruntWant = o._gruntWant;
            _gruntAnchor = o._gruntAnchor;
            _thiefRoom = o._thiefRoom;
            _mercMix = o._mercMix;
            MaskDur = o.MaskDur; _masked = o._masked;
            Dark = o.Dark;
#if !NR_RELEASE
            DevSpotFix = o.DevSpotFix;
#endif
            EnemyHpPct = o.EnemyHpPct;
            EnemyDamagePct = o.EnemyDamagePct; EnemyHitBonus = o.EnemyHitBonus;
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

            foreach (Unit u in Units) u.OwnWeapons();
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


        public Loadout Carry() { return Carry(Hero); }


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
                Hp = CarriedHp(p), Pain = p.Pain,
                HealPct = HealPct,
                LightInjury = p.LightInjury, HeavyInjury = p.HeavyInjury,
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
                Intake = p.Intake == null ? new Intake() : p.Intake.LeaveRoom(), States = p.States.Carry(),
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


        public Battle Clone(ulong seed) { return new Battle(this, seed, false); }


        internal Battle Clone(ulong seed, bool rehearse) { return new Battle(this, seed, rehearse); }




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
                h = (h ^ _attack.RngState) * 1099511628211UL;
                h = (h ^ (_alert == null ? 0UL : _alert.State)) * 1099511628211UL;
                h = (h ^ (_trait == null ? 0UL : _trait.State)) * 1099511628211UL;
                return h;
            }
        }



        public Unit Find(int id)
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


        internal bool Doorway(Pos c) { return c == Entry || HasExit && c == Exit; }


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
            CoverShot g = CoverGeometry.Solve(Cfg, Grid, ClosedDoorAt, bx, by, at, SizeOf(UnitAt(at)), p0, false);
            if (!g.Any) return 0;
            return Math.Max(0, (int)Math.Round(Math.Min(100.0, p0) - g.Hit));
        }


        public bool CoverAgainst(Pos from, Pos at) { return CoverCut(from, at) > 0; }


        public bool CornerCoverOnly(Pos from, Pos at)
        {
            return !CrouchesAt(at);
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


        public bool ShotSees(Unit shooter, Pos stand, Pos at, Unit ignore = null)
        {
            return CanSee(ShotOrigin(shooter, stand, at, ignore), at);
        }





        public bool CanShoot(Unit shooter, Pos stand, Pos at, Unit ignore = null)
        {
            return CanShoot(shooter, shooter.Gun != null ? shooter.Gun.Weapon : null, stand, at, ignore);
        }


        internal bool CanShoot(Unit shooter, WeaponSpec w, Pos stand, Pos at, Unit ignore = null)
        {
            return CanShootFrom(shooter, w, stand, ShotOrigin(shooter, stand, at, ignore), at);
        }


        internal bool CanShootFrom(Unit shooter, WeaponSpec w, Pos stand, Pos origin, Pos at)
        {
            if (!CanSee(origin, at)) return false;
            if (w != null && w.FiresGrenade) return true;

            if (w != null && w.Shotgun && shooter.Intent.Card != CardKind.ShotgunSlug && Grid.RangeCells(origin, at) > w.RangeMax) return false;
            return !BodyCover(shooter, w, stand, origin, at, UnitAt(at) ?? TargetFor(shooter), 0).Shut;
        }


        public static double MuzzleAt(int stand, int origin) { return stand + (origin - stand) * PeekReach; }


        public const double PeekReach = 0.5;


        private CoverShot BodyCover(Unit shooter, WeaponSpec w, Pos stand, Pos origin, Pos at, Unit target, double p0, BodyPart part = BodyPart.None)
        {
            return CoverFrom(stand, origin, at, target, p0, IgnoresBoxes(shooter, w, stand, at), part);
        }


        private CoverShot CoverFrom(Pos stand, Pos origin, Pos at, Unit target, double p0, bool ignoreBoxes, BodyPart part = BodyPart.None)
        {
            return CoverGeometry.Solve(Cfg, Grid, ClosedDoorAt, MuzzleAt(stand.X, origin.X), MuzzleAt(stand.Y, origin.Y), at, SizeOf(target), p0, ignoreBoxes, part);
        }





        public int ShotCover(Unit shooter, Pos stand, Pos at, Unit ignore = null)
        {
            Pos o = ShotOrigin(shooter, stand, at, ignore);
            return CoverCutAt(MuzzleAt(stand.X, o.X), MuzzleAt(stand.Y, o.Y), at);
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
        {
            if (!u.IsAlly) return MoveOf(u);
            int cells = AllyRules.MoveOf(this, u);
            if (cells == 0) return 0;
            if (cells < 0) switch (u.ArmorWeight)
            {
                case ArmorWeight.None: case ArmorWeight.Medium: cells = Cfg.MoveCellsNoArmor; break;
                case ArmorWeight.Heavy: cells = Cfg.MoveCellsHeavy; break;
                default: cells = Cfg.MoveCells; break;
            }
            return CellsOf(u, Ways.MyWalk, cells);
        }


        internal int CellsOf(Unit u, Ways way, int cells, CardDef card = null)
        {
            return Rooted(u) ? 0 : Math.Max(0, StatLines.From(Stat.Cells, new StatAsk(this, way, u, null) { Card = card }, cells));
        }

        public int ChargeCellsOf(Unit u)
        {
            if (AllyRules.Of(this, u) != null) return 0;
            int cells;
            switch (u.ArmorWeight)
            {
                case ArmorWeight.None: case ArmorWeight.Medium: cells = Cfg.ChargeCellsNoArmor; break;
                case ArmorWeight.Heavy: cells = Cfg.ChargeCellsHeavy; break;
                default: cells = Cfg.ChargeCells; break;
            }
            return CellsOf(u, Ways.MyCharge, cells);
        }


        public List<Pos> ReachableCells(int maxCells)
        {
            int[] dist = Grid.Flood(Player.Pos, _occupied, maxCells, null);
            var list = new List<Pos>();
            for (int i = 0; i < dist.Length; i++) if (dist[i] > 0) list.Add(Grid.At(i));
            return list;
        }






        public bool LightOn { get { return LightOnOf(Player); } }


        public bool LightOnOf(Unit a)
        {
            for (int i = 0; i < a.Hands.Length; i++)
                if (a.Hands[i] != null && a.Hands[i].Lights) return true;
            return a.UtilityLight;
        }

        public WeaponSpec WeaponInHand(int hand) { return WeaponInHand(Player, hand); }


        public WeaponSpec WeaponInHand(Unit u, int hand)
        {
            if (hand < 0) return _unarmed;
            if (hand >= u.Hands.Length || u.Hands[hand] == null) return null;
            return u.Hands[hand].Weapon;
        }

        public int PainHitPenalty(Unit u)
        {
            PainTier t = PainLevels.Of(u, Cfg);
            return t >= PainTier.Severe ? Cfg.PainSevereHitPenalty : t == PainTier.Hurt ? Cfg.PainHurtHitPenalty : 0;
        }

        public int MeleeHitChance() { return PreviewMelee().Chance; }
        public int MeleeHitChance(Unit target) { return PreviewMelee(target).Chance; }

        public int MeleeHitChance(Unit target, int hand) { return PreviewMelee(target, hand).Chance; }


        public MeleeOdds PreviewMelee() { return PreviewMelee(null); }


        public MeleeOdds PreviewMelee(Unit target) { return PreviewMelee(target, -1); }




        public MeleeOdds PreviewMelee(Unit target, int hand) { return PreviewMeleeWith(target, hand, null, false); }


        public MeleeOdds PreviewLightMelee(Unit target, int hand) { return PreviewMeleeWith(target, hand, null, true); }

        internal MeleeOdds PreviewMeleeWith(Hitter h, Unit target, int hand, WeaponSpec weapon, bool light, int dmgPct = 100)
        {
            var o = new MeleeOdds { Base = Cfg.MeleeHit, Rows = new List<StatRow>() };
            StatAsk ask = AskYourSwing(h, target, hand, weapon);
            WeaponSpec mw = ask.W, hw = hand >= 0 ? WeaponInHand(h.By, hand) : null;
            o.Open = SwingHit(o.Base, ask, o.Rows);
            if (MeleeAimed(h.By, hw, hand)) o.AimDamage = AimedDamageFor(h.By, hw, 0);
            o.DodgePenalty = target != null ? (int)Math.Round(DodgeTotal(target, 0)) : 0;
            o.Odds = YourOdds(o.Open, o.DodgePenalty);
            o.Open += ArmorOwed(target, ref o.DodgePenalty, o.Rows);
            o.Chance = o.Odds.P;
            if (target != null)
            {

                o.CritStyle = mw.Style;
                o.CritComposure = Composure(target);
                o.CritImmune = CritImmune(target);
                o.CritPermille = CritChance(h.By, Ways.Melee, mw, target);

                bool aimed = MeleeAimed(h.By, mw, hand);
                int act = Brittle.ActPct(Cfg, mw, light, dmgPct, out o.Breaks);
                ArmorStrike ms = StrikeOf(mw, AmmoKind.Standard);
                o.Damage = AttackMath.Faced(this, h.By, target, AttackMath.ArmorCut(this, DamageLine.Melee(this, h.By, target, mw, aimed, false, act), target, ms, null));
                o.Sneak = SneakOn(h.By, target) && !mw.Has(MeleeFx.Ram);
                if (o.Sneak) o.SneakDamage = AttackMath.Faced(this, h.By, target, AttackMath.ArmorCut(this, DamageLine.Melee(this, h.By, target, mw, aimed, true, act), target, ms, null));
            }
            return o;
        }





        public int DazeHitPenalty(Unit u) { return (u != null && u.IsAlly && u.Intake != null ? u.Intake.Daze : 0) + PowderDazeHit(u); }


        internal int SwitchCut(WeaponSpec w, bool switched) { return switched && !w.PartFx.SteadySwitch ? Cfg.SweepSwitchPenalty : 0; }


        public int ShotHitChance(int hand, Unit target, int shotIndex) { return ShotHitChance(hand, target, shotIndex, false); }


        public int ShotHitChance(int hand, Unit target, int shotIndex, bool switched)
        {
            WeaponSpec w = WeaponInHand(hand);
            int layers = AimedAt(hand, target) ? AimLayers : 0;
            if (shotIndex > 0) layers = 0;
            return YourShotOdds(w, target, layers, shotIndex, SwitchCut(w, switched && shotIndex > 0)).P;
        }


        internal HitOdds YourShotOdds(Hitter h, WeaponSpec w, Unit target, int layers, int shotIndex, int extra = 0, int pull = 0)
        {
            return ShotOddsAt(h.By, h.By.Pos, w, target, target.Pos, layers, StatLines.Add(Stat.Hit, AskYourShot(h, w, target, shotIndex, extra, pull)));
        }
        internal HitOdds YourShotOdds(WeaponSpec w, Unit target, int layers, int shotIndex, int extra = 0, int pull = 0) { return YourShotOdds(NowHitting, w, target, layers, shotIndex, extra, pull); }





        public int[] HitCurve(WeaponSpec w, int layers)
        {
            return Ballistics.HitCurve(Cfg, w, layers, RangeMaxFor(Player, w));
        }


        private int ShotParts(Unit by, WeaponSpec w, int hand, Unit target, out int range, out int aim)
        {
            aim = AimedAt(by, hand, target) ? AimHitFor(by, w) : 0;
            return ShotPartsFrom(by, by.Pos, w, target.Pos, out range);
        }







        private int ShotPartsFrom(Unit shooter, Pos stand, WeaponSpec w, Pos at, out int range)
        {
            int d = Grid.RangeCells(stand, at);
            range = 0;
            int rmax = RangeMaxFor(shooter, w);
            if (d > rmax) range += (d - rmax) * w.FalloffPerCell;
            if (d < w.RangeMin) range += w.PointBlankPenalty;
            if (w.Shotgun) range -= d <= 1 ? Cfg.ShotgunCloseBonus1 : d == 2 ? Cfg.ShotgunCloseBonus2 : 0;
            return w.HitPct;
        }





        public ShotPreview PreviewShot(int hand, Unit target)
        {
            return PreviewShotBy(Player, hand, target);
        }


        internal ShotPreview PreviewShotBy(Unit a, int hand, Unit target)
        {
            return GunCard(NextHit(a, ShotCost(a, HandWeapon(a, hand))), hand, target, 0);
        }


        internal ShotPreview GunCardNow(Hitter h, int hand, Unit target, int hitCut)
        {
            Unit by = h.By;
            Pos origin = ShotOrigin(by, by.Pos, target.Pos);
            var v = new ShotPreview { From = origin, Stand = by.Pos, Peek = origin != by.Pos, BlockedAt = target.Pos, Distance = Grid.RangeCells(by.Pos, target.Pos) };
            HeldItem held = hand >= 0 && hand < by.Hands.Length ? by.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return v;
            WeaponSpec w = held.Weapon;
            v.HasGun = true;
            v.Loaded = held.Loaded > 0;
            v.Jammed = held.Jammed;
            v.NeedsBolt = held.NeedsBolt;
            v.JamPermille = JamChance(w);
            v.Care = w.Care;
            v.CritPermille = CritChance(by, Ways.Gun, w, target);
            v.CritStyle = w.Style; v.CritComposure = Composure(target); v.CritImmune = CritImmune(target);
            v.Aim = target.Pos;
            v.Visible = TraceSightNow(origin, target.Pos, out v.BlockedAt);
            bool aimed = AimedAt(by, hand, target);
            int layers = aimed ? AimLayersOf(by) : 0, fanSneak = 0;
            AttackResolver.ShotPlan plan = AttackResolver.PlanOf(this, h, hand, target, hitCut, v.Visible && !w.Shotgun && !w.FiresGrenade);
            int first = hitCut - plan.AddAt(0);
            YourHitRows(h, ref v, hand, target, w, layers, 0, first, 0); plan.Mark(ref v, ModeOf(w));
            v.Damage = ShotDamage(h, w, aimed, target, held.Rounds, v.Distance, 1, 100, first, plan.PctAt(0));
            v.OverPenCut = OverPenCut(by, w, target);
            v.AimOverflow = ShotOverflow(h, w, target, layers, first);
            v.AimOverflowBonus = OverflowBonusPct(w, v.AimOverflow);
            v.Rounds = held.Rounds;
            v.Shots = plan.Shots;
            if (v.Shots == 0) { v.Visible = false; v.Chance = 0; }
            if (!w.Shotgun && !w.FiresGrenade && !v.CritImmune) LastRound(ref v, plan.Sure);

            v.AimStacks = layers;
            v.BipodBlocked = BipodBlocks(by, target); v.Again = v.Shots > 0 && plan.More ? AgainPct(by, w, target) : 0;
            v.Sneak = RangedSneak(by, w, target);
            if (v.Sneak) v.SneakDamage = ShotDamage(h, w, aimed, target, held.Rounds, w.Shotgun ? ShotgunBand(by, by.Pos, target.Pos) : v.Distance, RangedSneakMulOf(Cfg), 100, first, plan.PctAt(0));
            if (v.Part != BodyPart.None) v.PartDamage = ShotDamage(h, w, aimed, target, held.Rounds, v.Distance, v.Sneak && v.Shots == 1 ? RangedSneakMulOf(Cfg) : 1, BodyParts.Of(v.Part).DamagePct(Cfg), first, plan.PctAt(0));
            v.PierceId = -1;
            if (w.FiresGrenade) { GrenadePreview(ref v, by, hand, held, origin, target.Pos); return v; }
            if (w.Shotgun)
            {


                v.Shotgun = true;
                v.FanCells = ShotgunCells(by.Pos, origin, target.Pos, w);
                v.Fan = YourPelletFan(by, w, aimed, held.Rounds, origin, target.Pos, target, v.FanCells, v.Shots, out fanSneak, out v.FanLost);
                v.AimOverflow = v.AimOverflowBonus = 0;
                v.Strays = new List<StrayOdds>();
            }
            else if (v.Visible)
            {
                if (ModeDef(v.Mode).ListsTargets) v.SweepIds = plan.On.ConvertAll(u => u.Id).ToArray();


                ShotLine[] lines = v.Lines = plan.Lines.ToArray();
                v.Recoil = plan.Recoil.ToArray();
                int blocker;
                v.Strays = BulletOdds(lines, out v.ShotChances, out blocker);

                v.BlockPct = Math.Max(0, lines[0].Chance - v.ShotChances[0]);
                v.BlockerId = v.BlockPct > 0 ? blocker : -1;
                v.Chance = v.ShotChances[0];
                if (lines[0].Geo.Aimed != BodyPart.None)
                {
                    var parts = new double[BodyParts.All.Length];
                    LineOdds(lines[0], null, null, null, parts);
                    v.PartChance = Pct(parts[(int)v.Part]);
                }
                v.LaterDamage = ShotDamage(h, w, false, target, held.Rounds, v.Distance, 1, 100, hitCut - plan.AddAt(1), plan.PctAt(1));

                if (lines[0].Pierce != null && ShieldFor(by, plan.On[0]) == null) v.PierceId = PierceOdds(lines[0], out v.PiercePct);

                if (lines.Length == 1 && lines[0].OnlyTarget && (lines[0].Pierce == null || lines[0].Pierce.People == 1)) v.Strays.Clear();
            }
            else v.Strays = new List<StrayOdds>();
            ShieldPreview(h, ref v, w, aimed, held, target, hitCut, plan);
            if (w.Shotgun) ShotgunTargetPreview(by, ref v, w, target, fanSneak);
            return v;
        }





        internal void YourHitRows(Hitter h, ref ShotPreview v, int hand, Unit target, WeaponSpec w, int layers, int shotIndex, int extra, int pull)
        {
            v.Base = ShotParts(h.By, w, hand, target, out v.RangePenalty, out v.AimBonus);
            if (layers <= 0) v.AimBonus = 0;
            v.Rows = new List<StatRow>();
            StatAsk ask = AskYourShot(h, w, target, shotIndex, extra, pull);
            int m = StatLines.Add(Stat.Hit, ask, v.Rows), late = StatLines.Late(Stat.Hit, ask, v.Rows);
            v.RecoilNow = KickRow(w, v.Rows);
            v.CoverPenalty = CoverRow(h.By, h.By.Pos, w, target, target.Pos, layers, m);
            v.CornerCover = v.CoverPenalty > 0 && CornerCoverOnly(h.By.Pos, target.Pos);
            v.AimStacks = layers;


            if (layers > 0 && Ballistics.Uses(w)) v.AimBonus = (int)Math.Round(w.HitPct * Ballistics.AimMul(Cfg, layers)) - w.HitPct;
            HitCalc hc = HitCalcFor(h.By, h.By.Pos, ShotOrigin(h.By, h.By.Pos, target.Pos), w, target, target.Pos, layers, m);
            HitOdds odds = OddsFor(h.By, hc);
            v.Spill = hc.Spill;
            v.Chance = odds.P; v.FirstPct = odds.A; v.DodgePct = odds.G; v.DodgeSum = (int)Math.Round(hc.Dodge);
            int owed = ArmorOwed(target, ref v.DodgeSum, v.Rows), open = hc.Open + owed, neg = Math.Min(0, v.DodgeSum);
            v.Part = BodyParts.Aimed(this, h.By, w, target).Part;

            int own = v.Base + v.AimBonus + m + late - (v.Rows.Of("kick") + v.RecoilNow);
            if (Ballistics.Uses(w))
            {

                int body;
                SplitAtBody(h.By, h.By.Pos, w, target, target.Pos, layers, m, out body, out v.RangeCapped, out v.DodgeAccuracy, out v.DodgeAim);

                v.CapPenalty = v.RangeCapped ? Math.Max(0, own - body) : 0;
                v.RangePenalty = own - v.CapPenalty - body;
                v.HitTotal = body; v.DodgePenalty = v.DodgeSum; v.Limit = odds.A - (open - neg);
                if (hc.Geo.Shut) { v.CoverPenalty -= v.Limit; v.Limit = 0; }
            }
            else v.RangePenalty = FoldRange(w, own + owed - v.CoverPenalty - neg, open - neg, Cfg.HitMin, Cfg.YourHitMax) + neg;
        }


        internal ShotPreview EnemyHitRows(Unit u, WeaponSpec w, Unit t, int shotIndex, int pull, bool sure = false)
        {
            var v = new ShotPreview { Stand = u.Pos, Distance = Grid.RangeCells(u.Pos, t.Pos), HasGun = true };
            v.Base = ShotPartsFrom(u, u.Pos, w, t.Pos, out v.RangePenalty);
            v.Rows = new List<StatRow>();
            int m = StatLines.Add(Stat.Hit, AskFoeShot(u, t, w, u.Pos, t.Pos, shotIndex, pull), v.Rows);
            v.RecoilNow = KickRow(w, v.Rows);
            v.CoverPenalty = CoverRow(u, u.Pos, w, t, t.Pos, 0, m);
            v.CornerCover = v.CoverPenalty > 0 && CornerCoverOnly(u.Pos, t.Pos);
            FoeHitOdds(ref v, u, u.Pos, w, t.Pos, t, m);
            if (sure) { v.Chance = v.FirstPct = 100; v.DodgePct = 0; v.Sure = true; }
            v.RangePenalty = FoeRangeRow(ref v, w, v.Base - v.CoverPenalty + FoeOwnRows(v));
            return v;
        }


        private void FoeHitOdds(ref ShotPreview v, Unit u, Pos stand, WeaponSpec w, Pos at, Unit t, int m)
        {
            HitCalc hc = HitCalcFor(u, stand, ShotOrigin(u, stand, at), w, t, at, 0, m);
            HitOdds o = OddsFor(u, hc);
            v.Chance = o.P; v.FirstPct = o.A; v.DodgePct = o.G; v.DodgeSum = (int)Math.Round(hc.Dodge);
            v.OpenRaw = hc.Open + ArmorOwed(t, ref v.DodgeSum, v.Rows);
        }


        private int FoeRangeRow(ref ShotPreview v, WeaponSpec w, int others)
        {
            int neg = Math.Min(0, v.DodgeSum);
            return FoldRange(w, others - neg, v.OpenRaw - neg, Math.Min(Cfg.HitMin, v.FirstPct), Cfg.HitMax) + neg;
        }





        private void ShieldPreview(Hitter h, ref ShotPreview v, WeaponSpec w, bool aimed, HeldItem held, Unit target, int hitCut, AttackResolver.ShotPlan plan)
        {
            Unit by = h.By, sh = ShieldFor(by, target);
            if (sh == null) return;
            v.ShieldId = sh.Id;
            int dist = w.Shotgun ? ShotgunBand(by, by.Pos, target.Pos) : v.Distance;
            v.Damage = ShotDamage(h, w, aimed, sh, held.Rounds, dist, 1, 100, hitCut - plan.AddAt(0), plan.PctAt(0));
            v.OverPenCut = OverPenCut(by, w, sh);
            v.LaterDamage = ShotDamage(h, w, false, sh, held.Rounds, dist, 1, 100, hitCut - plan.AddAt(1), plan.PctAt(1));
            v.Sneak = false; v.SneakDamage = 0;
            v.PartChance = 0;
            v.CritPermille = CritChance(by, Ways.Gun, w, sh);
            v.CritComposure = Composure(sh); v.CritImmune = CritImmune(sh);
        }






        private static int FoldRange(WeaponSpec w, int others, int raw, int lo, int hi)
        {
            if (!Ballistics.Uses(w)) return others - raw;
            if (raw >= hi) return others >= hi ? 0 : others - hi;
            if (raw <= lo) return others <= lo ? 0 : others - lo;
            return others - raw;
        }


        private int ClampYou(int hit) { return Math.Max(Cfg.HitMin, Math.Min(Cfg.YourHitMax, hit)); }





        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds)
        {
            return ShotDamage(w, aimed, target, rounds, Grid.RangeCells(Player.Pos, target.Pos));
        }


        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance)
        {
            return ShotDamage(w, aimed, target, rounds, distance, 1);
        }


        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance, int mult)
        {
            return ShotDamage(w, aimed, target, rounds, distance, mult, 100);
        }


        internal int ShotDamage(Hitter h, WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance, int mult, int critPct, int hitCut = 0, int act = 100)
        {
            DamageCalc raw = DamageLine.Shot(this, h, w, aimed, target, rounds, distance, hitCut, mult, critPct, 100, false, act);
            return AttackMath.Faced(this, h.By, target, AttackMath.ArmorCut(this, raw, target, StrikeOf(w, rounds), null));
        }
        public int ShotDamage(WeaponSpec w, bool aimed, Unit target, AmmoKind rounds, int distance, int mult, int critPct, int hitCut = 0) { return ShotDamage(NowHitting, w, aimed, target, rounds, distance, mult, critPct, hitCut); }




        internal int OverPenSixths(Unit by, WeaponSpec w, Unit victim)
        {
            if (w == null || !w.IsGun || victim == null) return 6;
            return Cfg.Class(w.Kind).DamageSixths(Grid.RangeCells(by.Pos, victim.Pos));
        }


        private int OverPenCut(Unit by, WeaponSpec w, Unit victim) { return ((6 - OverPenSixths(by, w, victim)) * 100 + 3) / 6; }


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




        private DamageCalc OverPenAp(DamageCalc raw, Unit t, ArmorStrike s) { return AttackMath.OverPenAp(Cfg, raw, t.Kit, s); }







        public int ArmorCut(DamageCalc raw, Unit t, ArmorStrike s = default(ArmorStrike), Pos? from = null) { return AttackMath.ArmorCut(this, raw, t, s, from); }


        public int ArmorCut(int raw, Unit t) { return ArmorCut(DamageCalc.Of(raw), t); }






        public static ArmorWeight WeightOf(Loadout lo, RulesConfig c)
        {
            if (lo == null) return ArmorWeight.None;
            ArmorKit k = ArmorKit.Of(lo.Worn);
            return k != null ? k.Weight(c) : lo.ArmorWeight;
        }


        public static bool IsHeavy(Unit u) { return u != null && u.ArmorWeight == ArmorWeight.Heavy; }


        internal static int ArmorHit(Unit u) { return u.Kit != null ? u.Kit.AccSum : 0; }


        internal static int ArmorDodge(Unit u) { return u != null && u.Kit != null ? u.Kit.DodgeSum : 0; }


        public static int ArmorDurOf(Unit u) { return u != null && u.Kit != null ? u.Kit.Dur : 0; }
        public static int ArmorMaxOf(Unit u) { return u != null && u.Kit != null ? u.Kit.Max : 0; }

        public static int ArmorTempOf(Unit u) { return u != null && u.Kit != null ? u.Kit.Temp : 0; }


        public static int TempOf(Unit u) { return ArmorTempOf(u) + (u != null && u.Dressing != null ? u.Dressing.Temp : 0); }




        public bool CanApply(BattleAction a, out string why)
        {
            why = Quote(a).Why;
            if (a.Type == ActionType.Snipe && a.TargetId <= 0 && why == "target") why = null;
            return why == null;
        }


        public ActionQuote Quote(BattleAction a) { return ActionDesk.Quote(this, a); }


        public ActionForecast Forecast(BattleAction a) { return Forecaster.Of(this, a); }


        private bool ActAs(BattleAction a)
        {
            if (Frozen("Apply")) return false;
            bool decide = a.Type == ActionType.FoesDecide, door = decide && this.FoesThinkingAtDoor();
            if (!decide) { if (this.FoesThinking()) return DevTape.Did(false, "thinking"); _actSeq++; }
            if (ActionTraits.Of(a.Type).Quiet) return DevTape.Did(ActionDesk.Run(this, a, out string not), not);
            Unit actor = ActorOf(a);
            MoveUndo kept = _undo, before = a.Type == ActionType.Move && RecordEvents && actor != null ? Snapshot(actor) : null;
            _missedUnaware.Clear(); _lastWalk = null; _lastWalkSkip = -1;
            if (!decide) AlertGraceSync();
            int apBefore = actor != null ? actor.AP : 0; _undo = before;
            bool ok = DevTape.Did(ActionDesk.Run(this, a, out string why), why), turn = decide || a.Type == ActionType.EndTurn;
            if (door || this.FoesThinking()) { _undo = null; return ok; }
            ReleaseGrips();
            if (ok && actor != null && !turn && !ActionTraits.Of(a.Type).KickInside) actor.KickClock += Math.Max(0, apBefore - actor.AP);

            if (ok && _lastWalk != null && _lastWalk.Count > 0) _alertMoved = true;
            if (ok && !IsOver && !turn) { Packs.Look(this); Notice(); AlertAfterWalk(actor ?? Player); AlertAfterMiss(); RushNewHostiles(); }
            if (!IsOver) TargetsGone();
            if (ok) AlertGraceSync();
            if (ok && !IsOver) NoteReporters();
            if (ok && !IsOver && Cleared) HoldSurvives();
            _missedUnaware.Clear(); _lastWalk = null;

            if (!ok || _undo == null || IsOver || !UndoSafe(_undo)) _undo = !ok && a.Type == ActionType.Registered && kept != null && !IsOver && UndoSafe(kept) ? kept : null;
            return ok;
        }






        private sealed class MoveUndo
        {
            public Pos Pos; public Dir Facing; public int AP; public int Events; public bool ReachedExit; public int SprintMoves; public int FreeSteps; public int FreeAimsUsed; public int KickClock;

            public int ActorId;

            public bool AlertMoved;
            public BattleStats Stats; public Mood[] Moods; public HashSet<int> Seen; public int WalkedRound;

            public int StepsRound, StepsRoundNo, Reckon;
        }

        private MoveUndo _undo;

        public bool CanUndoMove { get { return _undo != null && !IsOver; } }


        internal void KeepUndo(Battle from) { _undo = from._undo; }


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
                ActorId = actor.Id, AlertMoved = _alertMoved, Reckon = CaptainCount, Stats = Stats.Clone(), Moods = new Mood[Units.Count], Seen = SeenNow(actor)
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
        {
            if (Frozen("UndoMove") || !CanUndoMove) return false;
            MoveUndo m = _undo;
            Unit who = Find(m.ActorId);
            if (who == null) return false;
            _undo = null;
            if (Controls(who)) Player = who;
            who.Pos = m.Pos; who.Facing = m.Facing; who.AP = m.AP; who.SprintMoves = m.SprintMoves; who.FreeSteps = m.FreeSteps;
            who.WalkedRound = m.WalkedRound; who.StepsRound = m.StepsRound; who.StepsRoundNo = m.StepsRoundNo;
            who.KickClock = m.KickClock;
            who.FreeAimsUsed = m.FreeAimsUsed;
            Stats = m.Stats;
            _alertMoved = m.AlertMoved; CaptainRecount(m.Reckon);
            if (Events.Count > m.Events) Events.RemoveRange(m.Events, Events.Count - m.Events);
            Tape?.Clear();
            return true;
        }





        internal bool ToolboxFree(Unit by, HeldItem held)
        {
            if (held == null || !by.Toolbox || by.ToolboxRound == Round) return false;
            return held.Weapon == null || held.Weapon.IsMelee;
        }
        public bool ToolboxFree(HeldItem held) { return ToolboxFree(Player, held); }






        internal int EquipCost(Unit by, HeldItem held)
        {
            if (held == null) return 0;
            if (ToolboxFree(by, held)) return 0;


            int cost = held.Weapon != null && held.Weapon.IsMelee ? Math.Max(0, held.Weapon.DrawCost)
                : held.Weapon != null && held.Weapon.Long && !held.Weapon.PartFx.QuickDraw ? Cfg.EquipLongGunCost : Cfg.CostOther;
            return Priced(by, Stat.Ap, Ways.PayEquip, cost, held.Weapon);
        }
        public int EquipCost(HeldItem held) { return EquipCost(Player, held); }


        public bool BothHandsOnGun { get { return BothHandsOnGunOf(Player); } }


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
                    && !PainStuck(u) && u.Intent.Kind != IntentKind.Dash && u.Intent.Kind != IntentKind.Devour && Grid.Adjacent(u.Pos, at)) l.Add(u);
            return l;
        }

        public List<Unit> EngagedFoes() { return EngagedFoesAt(Player.Pos); }





        internal int MoveCostFrom(Unit by, Pos from)
        {
            return MoveBudget.Of(this, by).Cost(EngagedFoesAt(from).Count > 0);
        }
        public int MoveCostFrom(Pos from) { return MoveCostFrom(Player, from); }


        public static bool HoldsMelee(Unit u)
        {
            if (u == null || u.Hands == null) return false;
            foreach (HeldItem h in u.Hands)
                if (h != null && h.Weapon != null && h.Weapon.IsMelee && h.Weapon.Class != WeaponClass.Unarmed) return true;
            return false;
        }

        internal int MoveCost(Unit by) { return MoveCostFrom(by, by.Pos); }
        public int MoveCost() { return HeldBreakCost(Player) + MoveCost(Player); }



        internal int FreeStepsTo(Unit actor, Pos dest, Pos[] way = null)
        {
            if (actor.FreeSteps <= 0 || actor.SprintMoves > 0 || !Grid.InBounds(dest)) return 0;
            int most = Math.Min(actor.FreeSteps, MoveCellsOf(actor));
            if (way != null) return way.Length <= most ? way.Length : 0;
            int d = Grid.Flood(actor.Pos, _occupied, most, null)[Grid.Index(dest)];
            return Math.Max(0, d);
        }


        public BodyPart MyAimPart { get { return Player.AimPart; } }


        public bool CanAimPart(int hand, Unit t) { return BodyParts.Offers(this, Player, WeaponInHand(hand), t); }


        internal bool CanWalkTo(Unit walker, Pos dest, int maxCells, Pos[] way = null)
        {
            if (way != null) return Along(walker, dest, maxCells, way) != null;
            return Grid.InBounds(dest) && Grid.Flood(walker.Pos, _occupied, maxCells, null)[Grid.Index(dest)] > 0;
        }

        private bool WalkTo(Unit walker, Pos dest, int maxCells, int waylaySkip = -1, Pos[] way = null)
        {
            if (!Grid.InBounds(dest)) return false;
            int steps;
            List<Pos> path = PathFrom(walker, dest, maxCells, out steps, way);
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
            Landed(walker);
            return true;
        }


        internal void Landed(Unit u)
        {
            if (u.Down || !HasExit || u.Pos != Exit || !IsYou(u)) return;
            _reachedExit = true;
            CheckObjective();
        }






        public List<Pos> PathTo(Pos dest, int maxCells, out int steps) { return PathFrom(Player, dest, maxCells, out steps); }


        public List<Pos> PathFrom(Unit u, Pos dest, int maxCells, out int steps, Pos[] way = null)
        {
            steps = 0;
            if (way != null)
            {
                List<Pos> drawn = Along(u, dest, maxCells, way);
                if (drawn != null) steps = drawn.Count;
                return drawn;
            }
            if (!Grid.InBounds(dest)) return null;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(u.Pos, _occupied, maxCells, parent);
            int di = Grid.Index(dest);
            if (dist[di] <= 0) return null;
            Pos from = u.Pos;
            HashSet<Pos> watched = WatchedCells(u), harms = this.HarmsKnownTo(u);
            Func<Pos, bool> wall = _occupied;
            if (watched.Count > 0)
            {
                int[] parent2 = new int[Grid.Count];
                Func<Pos, bool> unseen = q => _occupied(q) || q != dest && watched.Contains(q);
                int[] dist2 = Grid.Flood(from, unseen, maxCells, parent2);
                if (dist2[di] > 0) { parent = parent2; dist = dist2; wall = unseen; }
            }
            if (harms != null)
            {
                List<Pos> clear = Grid.LeastBad(from, c => c == dest, wall, harms, maxCells);
                steps = clear.Count;
                return clear;
            }
            steps = dist[di];
            return Grid.WayBack(parent, from, dest);
        }


        private List<Pos> Along(Unit u, Pos dest, int maxCells, Pos[] way)
        {
            if (way.Length == 0 || way.Length > maxCells || way[way.Length - 1] != dest) return null;
            Pos at = u.Pos;
            foreach (Pos p in way)
            {
                if (!Grid.Walkable(p) || Grid.Distance(at, p) != 1 || _occupied(p)) return null;
                at = p;
            }
            return new List<Pos>(way);
        }


        internal void NoteShotDamage(Hitter h, ShotReport r, WeaponSpec w, bool aimed, Unit u, AmmoKind rounds, int dist, int mul, int crit, int partPct, int critPermille, int hitCut, int act = 100)
        {
            r.Before(u);
            r.Base = BaseDamage(w, dist);
            r.Layers = aimed ? AimLayersOf(h.By) : 0;
            r.Overflow = ShotOverflow(h, w, u, r.Layers, hitCut);
            r.OverPenCut = OverPenCut(h.By, w, u);
            r.AmmoPct = AmmoDamagePct(rounds);
            r.Mul = Math.Max(1, mul);
            r.CritPct = crit;
            r.PartPct = partPct; r.HardPct = act;
            r.CritPermille = critPermille;
            r.Raw = OverPenAp(DamageLine.Shot(this, h, w, aimed, u, rounds, dist, hitCut, r.Mul, crit, partPct, false, act, r.RowsFor(this)), u, StrikeOf(w, rounds)).Ceil();
        }


        internal void NoteEnemyShotDamage(ShotReport r, Unit u, WeaponSpec w, Unit t, int dist, int crit, int hard, int critPermille)
        {
            r.Before(t);
            r.Base = r.Plain(this, rows => DamageLine.FoeShot(this, u, w, t, dist, 100, 100, rows));
            r.CritPct = crit; r.HardPct = hard; r.CritPermille = critPermille;
            r.Raw = OverPenAp(DamageLine.FoeShot(this, u, w, t, dist, crit, hard, r.RowsFor(this)), t, EnemyStrike(u, w)).Ceil();
        }







        public bool MeleeReaches(Unit actor, WeaponSpec w, Pos target) { return MeleeReachesFrom(actor.Pos, w, target); }


        public bool MeleeReachesFrom(Pos from, WeaponSpec w, Pos target)
        {
            if (Grid.Adjacent(from, target)) return true;
            if (w == null || !w.IsMelee || w.Reach < 2) return false;
            int d = Math.Max(Math.Abs(from.X - target.X), Math.Abs(from.Y - target.Y));
            return d >= 2 && d <= w.Reach && CanSee(from, target);
        }


        public bool MyMeleeReaches(int hand, Unit t) { return t != null && MeleeReaches(Player, WeaponInHand(hand), t.Pos); }





        private void KnockBack(Unit actor, Unit t)
        {
            KnockBack(actor, t, new Pos(t.Pos.X - actor.Pos.X, t.Pos.Y - actor.Pos.Y));
        }


        private void KnockBack(Unit actor, Unit t, Pos dir)
        {
            Pos from = t.Pos, dest;
            Unit bumped;
            if (!PushCrashes(t, dir, out dest, out bumped))
            {
                Displace(t, dest, EventType.Knocked, actor.Id, t.Id, 0);
                return;
            }
            Emit(EventType.Knocked, actor.Id, t.Id, 1, from, dest);
            ResolveAttack(AttackSpecs.Shove(this, actor, t, Cfg.MeleeKnockCrashPain, -1));
        }





        internal bool MeleeAimed(Unit by, WeaponSpec w, int hand)
        {
            return hand >= 0 && w != null && w.IsMelee && w.Class != WeaponClass.Unarmed && AimedWith(by, hand);
        }
        internal bool MeleeAimed(WeaponSpec w, int hand) { return MeleeAimed(Player, w, hand); }




        private WeaponSpec HandBlade { get { return Weapons.Melee("combat_knife", WeaponClass.Blade, Cfg); } }





        public HandShotOdds PreviewHandShot(Unit target)
        {
            return PreviewHandShot(NextHit(Player, Cfg.HandShotCost), target);
        }

        internal HandShotOdds PreviewHandShot(Hitter h, Unit target)
        {
            var o = new HandShotOdds { Base = Cfg.HandShotHit };
            Unit actor = h.By;
            HandFx hf = actor.UtilityHand;
            if (hf == null || target == null) return o;
            Pos stand = actor.Pos, origin = ShotOrigin(actor, stand, target.Pos);
            o.RangeCut = Math.Max(0, Grid.RangeCells(stand, target.Pos) - Cfg.HandShotRange) * Cfg.HandShotFalloff;
            double open = Math.Max(0, Math.Min(100, o.Base - o.RangeCut));
            CoverShot geo = CoverFrom(stand, origin, target.Pos, target, open, false);
            o.CoverCut = geo.Any ? Math.Max(0, (int)Math.Round((open - geo.Hit) / 2)) : 0;
            o.Rows = new List<StatRow>();
            o.Other = SwingHit(0, new StatAsk(this, Ways.HandShot, actor, target) { Stand = stand, At = target.Pos, Caffeine = h.Caffeine }, o.Rows);
            if (geo.Shut) o.CoverCut = Math.Max(0, o.Base - o.RangeCut + o.Other);
            o.Chance = geo.Shut ? 0 : ClampYou(o.Base - o.RangeCut - o.CoverCut + o.Other);
            o.CritPermille = CritChance(actor, Ways.HandShot, HandBlade, target);
            o.Sneak = SneakOn(actor, target);
            DamageCalc raw = DamageLine.Blade(this, Ways.HandShot, actor, target, hf.ShotDmg, o.Sneak);
            o.Damage = AttackMath.Faced(this, actor, target, AttackMath.ArmorCut(this, raw, target, ArmorDefs.MeleeClassStrike(WeaponClass.Blade, Cfg), null));
            return o;
        }



        internal static WeaponSpec HandWeapon(Unit u, int hand)
        {
            return hand >= 0 && hand < u.Hands.Length && u.Hands[hand] != null ? u.Hands[hand].Weapon : null;
        }




        public Unit ShotTargetAt(Pos aim)
        {
            Unit u = UnitAt(aim);
            return u == null || u.IsAlly || u.Down ? null : u;
        }


        internal bool CanAimAt(Unit by, Pos aim, out Pos origin)
        {
            origin = by.Pos;
            if (!Grid.InBounds(aim) || aim == by.Pos) return false;
            origin = ShotOrigin(by, by.Pos, aim);
            return CanSee(origin, aim);
        }
        public bool CanAimAt(Pos aim, out Pos origin) { return CanAimAt(Player, aim, out origin); }






        internal bool AimedWith(Unit by, int hand) { return by.Aimed && by.AimedHand == hand; }
        public bool AimedWith(int hand) { return AimedWith(Player, hand); }

        internal bool AimedAt(Unit by, int hand, Unit target) { return AimedWith(by, hand) && (by.AimOnId == 0 || (target != null && target.Id == by.AimOnId)); }
        public bool AimedAt(int hand, Unit target) { return AimedAt(Player, hand, target); }





        public int JamChance(WeaponSpec w) { return Weapons.JamChance(w, Cfg); }




        internal int AimHand(Unit by, int prefer = -1)
        {
            if (Ready(by, prefer) || MeleeReady(by, prefer)) return prefer;
            for (int h = 0; h < by.Hands.Length; h++) if (Ready(by, h)) return h;
            for (int h = 0; h < by.Hands.Length; h++) if (MeleeReady(by, h)) return h;
            return -1;
        }
        public int AimHand(int prefer = -1) { return AimHand(Player, prefer); }

        private bool Ready(Unit by, int hand)
        {
            if (hand < 0 || hand >= by.Hands.Length) return false;
            HeldItem h = by.Hands[hand];
            return h != null && h.Weapon != null && h.Weapon.IsGun && h.Loaded > 0 && !h.Jammed;
        }


        private bool MeleeReady(Unit by, int hand)
        {
            if (hand < 0 || hand >= by.Hands.Length) return false;
            HeldItem h = by.Hands[hand];
            return h != null && h.Weapon != null && h.Weapon.IsMelee && h.Weapon.Class != WeaponClass.Unarmed;
        }

        internal WeaponSpec AimGun(Unit by, int prefer = -1)
        {
            int hand = AimHand(by, prefer);
            return hand < 0 ? null : by.Hands[hand].Weapon;
        }
        public WeaponSpec AimGun(int prefer = -1) { return AimGun(Player, prefer); }





        internal int AimCost(Unit by, int prefer = -1)
        {
            WeaponSpec w = AimGun(by, prefer);
            return w != null && w.IsGun && (FarAimFree(by, w) || by.FreeAimsUsed < w.FreeAims + SharedAimFree(by, w)) ? 0 : Priced(by, Stat.Ap, Ways.PayAim, Cfg.CostOther, w, prefer);
        }
        public int AimCost(int prefer = -1) { return AimCost(Player, prefer); }


        internal bool FarAimFree(Unit by, WeaponSpec w)
        {
            if (w == null || !w.PartFx.FarAim) return false;
            bool any = false;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || !CanSee(by.Pos, u.Pos)) continue;
                if (Grid.Within(by.Pos, u.Pos, Cfg.LongScopeRange)) return false;
                any = true;
            }
            return any;
        }


        public int AimStaminaCost { get { return AimStaminaOf(Player); } }
        internal int AimStaminaOf(Unit by) { return Priced(by, Stat.Stamina, Ways.PayAim, Math.Max(0, Cfg.AimStamina)); }


        internal void DropAim(Unit p)
        {
            if (!p.Aimed) return;
            p.Aimed = false;
            p.AimStacks = 0;
            p.AimOnId = 0;
            Emit(EventType.AimLost, p.Id, 0, 0, p.Pos, p.Pos);
        }





        internal AmmoKind ReloadRounds(Unit by, int hand)
        {
            HeldItem held = hand >= 0 && hand < by.Hands.Length ? by.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return AmmoKind.Standard;
            if (held.Weapon.Cell) return AmmoKind.Standard;
            int cal = held.Weapon.Caliber, have;
            if (by.Ammo.TryGetValue(AmmoKeys.Key(cal, held.Rounds), out have) && have > 0) return held.Rounds;
            for (int k = 0; k < AmmoKeys.Count; k++)
                if (by.Ammo.TryGetValue(AmmoKeys.Key(cal, (AmmoKind)k), out have) && have > 0) return (AmmoKind)k;
            return held.Rounds;
        }
        public AmmoKind ReloadRounds(int hand) { return ReloadRounds(Player, hand); }


        public const int ReloadedCell = -1;


        public int ReloadCostIn(int hand)
        {
            HeldItem held = hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null;
            if (held == null || held.Weapon == null || (!held.Weapon.IsGun && held.Weapon.Zap == ZapKind.None)) return -1;
            return ReloadCostOf(held.Weapon);
        }




        internal int FixArmorPick(Unit by)
        {
            Unit p = by;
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
        public int FixArmorPick() { return FixArmorPick(Player); }







        private void RunThrow(ThrowableDef def, Unit thrower, Pos c)
        {
            var x = new ThrowCtx { B = this, Def = def, Thrower = thrower, Center = c };
            foreach (ThrowEffect e in def.Effects) e.Before(x);
            foreach (ThrowEffect e in def.Effects) e.Apply(x);
            foreach (ThrowEffect e in def.Effects) e.After(x);
        }


        public static bool InBlast(Pos c, Pos at) { return Math.Abs(c.X - at.X) <= 1 && Math.Abs(c.Y - at.Y) <= 1; }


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
            if (!Frozen("SetEmptied") && containerId >= 0 && containerId < Containers.Count) Containers[containerId].Emptied = emptied;
        }



        private void AfterHpLoss(Unit t)
        {
            if (IsYou(t))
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
            if (Moments.Held(new BattleCtx(this, t)) || t.IsAlly && t.Escaped) return;

            if (t.IsAlly)
            {
                t.Hp = 0;
                t.Down = true;
                if (IsYou(t)) Outcome = Outcome.PlayerDown;
                Emit(EventType.PlayerDown, t.Id, 0, 0, t.Pos, t.Pos);
                if (!IsYou(t)) Moments.AllyDowned.Run(new BattleCtx(this, t));
                return;
            }

            Tape?.Hold(this, t, HeldPart.Down);
            t.Hp = 0;
            t.Down = true;
            Moments.Downed.Run(new BattleCtx(this, t));
        }





        internal int _burstDepth;

        internal void AnnounceClear()
        {
            if (_burstDepth > 0) return;
            LedgerBossFall();
            RatKingFall();

            if (ClearSaidState.SomeoneLeft(this) && Cleared && (!_clearedAnnounced || ClearSaidState.Stirred(this)))
            {
                _clearedAnnounced = true;
                ClearSaidState.Said(this);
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



        private void StartRound() { Moments.RoundStart.Run(new BattleCtx(this)); }


        internal void SmokeFades()
        {
            for (int i = Smoke.Count - 1; i >= 0; i--)
            {
                if (--Smoke[i].RoundsLeft > 0) continue;
                Emit(EventType.SmokeGone, RoomUnit, 0, Smoke[i].Radius - 1, Smoke[i].Center, Smoke[i].Center);
                Smoke.RemoveAt(i);
                Tape?.Retake(this);
            }
        }


        internal void PlanFoes()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down) continue;
                IntentPlan.Make(this, u, PlanWhen.Round, _claimed);
                EmitIntent(u, i + 1);
            }
        }






        internal void UpdateHoles()
        {
            for (int i = 0; i < Holes.Count; i++)
            {
                Hole h = Holes[i];
                if (!h.Pending) continue;
                if (IsOccupied(h.Pos))
                {
                    Unit top = UnitAt(h.Pos);
                    Emit(EventType.HoleBlocked, RoomUnit, top == null ? 0 : top.Id, 0, h.Pos, h.Pos);


                    if (top != null) ResolveAttack(AttackSpecs.HoleBite(this, top, h.Pos));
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
            var end = new BattleCtx(this) { Hostile = hostileBefore };
            Moments.TurnEnd.Run(end);
            if (end.Stop || IsOver) return;
            int count = end.Roster;


            HashSet<int> devourFirst = null;
            for (int i = 0; i < count; i++) if (!Units[i].Down && Units[i].Intent.Kind == IntentKind.Devour) { if (devourFirst == null) devourFirst = new HashSet<int>(); devourFirst.Add(Units[i].Id); }

            HashSet<int> bandLast = null;
            for (int i = 0; i < count; i++) if (EnemyBand.Showing(Units[i])) { if (bandLast == null) bandLast = new HashSet<int>(); bandLast.Add(Units[i].Id); }
            for (int pass = devourFirst != null ? 0 : 1; pass < (bandLast != null ? 3 : 2) && !IsOver; pass++)
            for (int i = 0; i < count && !IsOver; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down) continue;
                if (bandLast != null && (pass == 2) != bandLast.Contains(u.Id)) continue;
                if (devourFirst != null && pass < 2 && (pass == 0) != devourFirst.Contains(u.Id)) continue;
                var own = new BattleCtx(this, u); Moments.FoeStart.Run(own); if (own.Stop) continue;
                if (u.StunTurns > 0)
                {
                    BreakWindUp(u);
                    u.StunTurns--;
                    if (u.StunTurns == 0) { u.StunFreeRound = Round + 1; u.ShockStunned = false; }
                    if (u.StunTurns == 0 && u.ZapDazed) WakeDazed(u);
                    continue;
                }


                if (PainStuck(u)) { u.Pain = IsCaptain(u) ? Cfg.CaptainPainAfterSkip : u.Pain - Cfg.PainOverflowRelief; Emit(EventType.PainSkip, u.Id, 0, 0, u.Pos, u.Pos); BreakWindUp(u); continue; }
                var turn = new BattleCtx(this, u) { Hostile = hostileBefore };
                Moments.Acting.Run(turn);
                if (turn.Stop || u.Down || IsOver) continue;
                _actingUnitId = u.Id;
                if (turn.Idle || PinActs(u)) { } else if (u.Panicked) ActPanic(u);
                else if (u.Id == AlarmRunnerId && (u.Intent.Kind == IntentKind.AlarmRun || u.Intent.Kind == IntentKind.AlarmPull)) ActAlarm(u);
                else if (Investigating(u)) ActInvestigate(u);
                else if (ActChain(u)) { }
                else if (u.Brain != null) u.Brain.Act(this, u);
                Moments.Acted.Run(turn);
            }
            if (!IsOver) Moments.RoundEnd.Run(new BattleCtx(this));
            if (!IsOver) StartRound();
        }


        internal void DressingTick(Unit u)
        {
            if (u.Down || IsOver || u.Dressing == null || u.Dressing.RegenLeft <= 0) return;
            Dressing d = u.Dressing.Clone();
            d.RegenLeft--;
            u.Dressing = d;
            int heal = Math.Min(Loadout.RegenOf(ItemKind.OintmentBandage, Cfg, HealPct), u.MaxHp - u.Hp);
            if (heal > 0) { u.Hp += heal; Emit(EventType.Healed, u.Id, 0, heal, u.Pos, u.Pos); }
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
                        if (!BlockerAt(c) && FearState.Shies(this, u, c - v, c)) break;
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
            if (CannotStep(u)) return null;

            List<Pos> ahead = RunAhead(u, dir, cells);
            int left = ahead.Count;
            var walk = new BattleCtx(this, u) { Walk = Walks.Run };
            if (SnipeMidway(u, ref from, ahead, ref left)) return null;
            for (int i = ahead.Count - left; i < cells; i++)
            {
                Pos c = u.Pos + v;
                if (!Grid.Walkable(c) || ClosedDoorAt(c) || AlarmBlocks(c)) break;
                hit = BlockerAt(c) ? UnitAt(c) : null;
                if (hit != null || FearState.Shies(this, u, u.Pos, c)) break;
                Pos prev = u.Pos;
                u.Pos = c;
                steps++;
                caught = ArmedTrapFor(u, c);
                if (caught != null) { hit = null; break; }
                if (StepOn(walk, prev, c, ref from, ref steps)) { u.Facing = dir; return null; }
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
        {
            if (u.Down || CannotStep(u)) return;
            int steps;
            Pos to = BestToward(u, dest, budget, out steps);
            if (to == u.Pos) return;
            Pos from = u.Pos;
            Trap caught = TrapOnPath(u, from, to, budget, ref steps);
            if (caught != null) to = caught.Pos;
            Trap foeTrap = caught == null ? FoeTrapOnPath(u, from, to, budget, ref steps) : null;
            if (foeTrap != null) to = foeTrap.Pos;
            if (SnipeMidway(u, ref from, FloodPath(u, from, to, budget), ref steps)) return;
            if (WalkedInto(u, Walks.Move, ref from, ref to, budget, ref steps)) return;
            u.Pos = to;
            if (from != to) Emit(EventType.Moved, u.Id, 0, steps, from, u.Pos);
            if (caught != null && u.Pos == caught.Pos) { Spring(u, caught); return; }
            if (foeTrap != null && u.Pos == foeTrap.Pos) { SpringFoeTrap(u, foeTrap); return; }
            AfterEnemyMove(u);
        }





        internal Pos BestToward(Unit u, Pos dest, int budget, out int steps)
        {
            Pos from = u.Pos;
            steps = 0;
            if (dest == from) return from;
            int[] dist = Grid.Flood(from, this.WallsFor(u, _occupied), budget, null);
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






        public Pos PursuePreview(Unit u, out bool reaches)
        {
            Unit tgt = TargetFor(u);
            if (u.Intent.Card != CardKind.None) return CardLanding(u, tgt.Pos, out reaches);
            int steps;
            Pos at = BestToward(u, u.Intent.Dest, MoveOf(u), out steps);
            Trap trap = TrapOnPath(u, u.Pos, at, MoveOf(u), ref steps);
            if (trap != null) { reaches = false; return trap.Pos; }
            reaches = Grid.Adjacent(at, tgt.Pos);
            return at;
        }





        public Dir SweepDir(Unit u)
        {
            Dir d = u.Intent.Dir;
            Unit t = TargetFor(u); Pos at = t.Pos;
            if (!Cfg.SweepFollows || t.Id != u.Intent.TargetId || !Grid.Adjacent(u.Pos, at)) return d;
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
            return BestToward(u, u.Intent.Dest, MoveOf(u), out steps);
        }









        public ShotPreview PreviewEnemyShot(Unit u) { return PreviewEnemyShot(u, TargetFor(u).Pos); }


        public ShotPreview PreviewEnemyShot(Unit u, Pos playerAt)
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
            v.CritPermille = Dummies ? 0 : CritChance(u, Ways.Gun, w, tgt, stand, playerAt);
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
            v.Base = ShotPartsFrom(u, stand, w, playerAt, out v.RangePenalty);
            v.CoverPenalty = CoverRow(u, stand, w, tgt, playerAt, 0, StatLines.Add(Stat.Hit, AskFoeShot(u, tgt, w, stand, playerAt, 0)));
            v.CornerCover = v.CoverPenalty > 0 && CornerCoverOnly(stand, playerAt);
            int pulled = FoeOpenShots(u, u.Gun, CurrentCard(u), EnemyWantsSingle(u, u.Gun, stand, playerAt), Math.Max(1, u.Gun.Loaded));
            v.Rows = new List<StatRow>();
            int m = StatLines.Add(Stat.Hit, AskFoeShot(u, tgt, w, stand, playerAt, 0, pulled), v.Rows);
            v.RecoilNow = KickRow(w, v.Rows);

            FoeHitOdds(ref v, u, stand, w, playerAt, tgt, m);
            bool sure = v.Sure = SureShotNow(u, ref v);
            v.RangePenalty = FoeRangeRow(ref v, w, v.Base - v.CoverPenalty + FoeOwnRows(v));

            if (v.Visible && !w.Shotgun && !w.Grenade)
            {
                ShotLine line = EnemyLine(u, w, stand, from, tgt, playerAt, 0, pulled, sure);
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
            int sureAt = -1;
            if (lead != u.Gun) { v.JamPermille = JamChance(lead.Weapon); v.Care = lead.Weapon.Care; }
            bool single = CardOpens(u, CurrentCard(u)) > 0 ? pulled <= 1 : EnemyWantsSingle(u, lead, stand, playerAt);
            v.Mode = single ? FireMode.Single : FireMode.Burst;

            ArmorStrike es = EnemyStrike(u, w);
            v.Damage = AttackMath.Cut(this, GuardWhen.InDamage, tgt, DamageLine.FoeShot(this, u, w, tgt, w.Shotgun ? ShotgunBand(u, stand, playerAt) : v.Distance, 100, HardShotPct(u), stand: stand, at: playerAt), es, stand, AttackMath.NotPellets).Dmg;
            if (w.Shotgun && u.Intent.Card != CardKind.ShotgunSlug)
            {


                Pos aim = CardAim(u, CurrentCard(u), playerAt);
                ShotLine pl = PelletLine(u, stand, aim == playerAt ? from : ShotOrigin(u, stand, aim), w, aim == playerAt ? tgt : null, aim, aim != playerAt && UnitAt(aim) == tgt);
                pl.Target = tgt; pl.At = playerAt;
                double q;
                PelletOdds(pl).TryGetValue(tgt.Id, out q);
                FanHit me = PelletHit(tgt, playerAt, q, PelletCount(u, w), k => EnemyPelletHurt(tgt, w, u, k, 100, stand, playerAt), v.CritPermille);
                EnemyPassPreview(ref me, pl, u, w, tgt, k => EnemyPelletHurt(tgt, w, u, k, 100, stand, playerAt));
                v.Chance = me.AnyHitPct;
                v.Damage = me.AvgDamage;
                v.Fan = new List<FanHit> { me };
            }
            v.HpDamage = v.Fan != null ? v.Damage : Owned(ref v, u, tgt, HitFrom.Gun, false); v.PoolDamage = 0;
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
                int release = g.Weapon.RecoilReleasePermille;
                for (int open = 0; open < (card != null ? card.OpenCount : 1) && left > 0; open++)
                {

                    int n = FoeOpenShots(u, g, card, s1, left);
                    if (g == lead && sureAt < 0) sureAt = FoeSureAt(u, g, left, n, recoil.Count);
                    int add = Recoil.Applies(g.Weapon) ? KickWater(u, g.Weapon, n) : 0;
                    for (int i = 0; i < n; i++) recoil.Add(Recoil.Penalty(Recoil.At(Cfg, water, add, release, i, n)));
                    water = Recoil.After(Cfg, water, add, release, n, n);
                    left -= n;
                }
            }
            if (recoil.Count == 0) { v.Guns = 1; recoil.Add(0); }
            v.Shots = recoil.Count;
            v.Recoil = recoil.ToArray();
            if (v.Fan == null && recoil.Count > 0) LastRound(ref v, sureAt);
            return v;
        }





        internal static bool EnemyShootsOnce(Unit u)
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
            return EnemyShotOdds(u, TargetFor(u), stand, at, shotIndex).P;
        }

        internal HitOdds EnemyShotOdds(Unit u, Unit whose, Pos stand, Pos at, int shotIndex)
        {
            WeaponSpec w = u.Gun.Weapon;
            return ShotOddsAt(u, stand, w, whose, at, 0, StatLines.Add(Stat.Hit, AskFoeShot(u, whose, w, stand, at, shotIndex)));
        }






        internal void EnemyShoot(Unit u) { EnemyShoot(u, 0); }


        internal void EnemyShoot(Unit u, int shots, bool sure = false, Unit at = null)
        {
            Unit t = at ?? TargetFor(u);
            if (at != null && !InPlay(at)) return;

            HeldItem g = CanFire(u.Gun) ? u.Gun : u.Gun2;
            if (g == null || g.Weapon == null || AttackStopped(AttackRules.ForFoeGun(g.Weapon, false), u, t, CanFire(g), t.Pos)) return;
            u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
            Pos origin = ShotOrigin(u, u.Pos, t.Pos);
            if (!(sure ? ShotSees(u, u.Pos, t.Pos) : CanShoot(u, u.Pos, t.Pos)))
            {
                Emit(EventType.EnemyShotVoid, u.Id, t.Id, 0, u.Pos, t.Pos);
                return;
            }
            ResolveAttack(AttackSpecs.FoeShoot(this, u, t, origin, shots, sure));
        }


        internal static bool CanFire(HeldItem g) { return g != null && g.Weapon != null && !g.Jammed && g.Loaded > 0; }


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
            Unit t = target ?? TargetFor(u);
            int open = SwingHit(u.AttackHit, new StatAsk(this, Ways.Melee, u, t) { Extra = hitBonus });
            return FoeOdds(open, DodgeTotal(t, 0));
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


        internal bool IsYou(Unit u) { return u != null && u.Id == HeroId; }


        internal int NightBlindAt(Unit shooter, Pos stand, Pos at)
        {
            if (!PerkNightBlind || !IsYou(shooter) || LightOnOf(shooter)) return 0;
            return Grid.RangeCells(stand, at) > Cfg.NightBlindRange ? Cfg.NightBlindPenalty : 0;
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
            ArmorKit.Wear(u, list.ToArray(), Cfg);
        }


        public DamageCalc EnemyGunRaw(WeaponSpec w, int distance) { return EnemyGunRaw(null, w, distance); }


        public DamageCalc EnemyGunRaw(Unit shooter, WeaponSpec w, int distance) { return DamageLine.FoeShot(this, shooter, w, shooter == null ? null : TargetFor(shooter), distance); }


        public int EnemyMeleeCrit(Unit u, Unit t) { return Dummies || u == null ? 0 : CritChance(u, Ways.Melee, null, u.MeleeStyle, GunTier.Mid, t); }


        internal AttackResult EnemyAttack(Unit u, Unit t, int hitBonus, int damageBonus)
        {
            if (t.Down || AttackStopped(AttackRules.FoeMelee, u, t, true, t.Pos)) return default(AttackResult);
            if (t.IsAlly && u.DashesAfterBite) u.JustBit = true;
            return ResolveAttack(AttackSpecs.FoeStrike(this, u, t, hitBonus, damageBonus));
        }



        internal void StampRoll(int roll, int chance)
        {
            if (!RecordEvents || Events.Count == 0) return;
            BattleEvent e = Events[Events.Count - 1];
            e.Roll = roll; e.Chance = chance;
            Events[Events.Count - 1] = e;
        }

        internal void Emit(EventType type, int unitId, int targetId, int amount, Pos from, Pos to)
        {
            if (Frozen("Emit")) return;
            if (type == EventType.Moved) { Unit mover = Find(unitId); if (mover != null) mover.WalkedRound = Round; CountSteps(unitId, amount); }
            NoteFoeBait(type, unitId);
            if (!RecordEvents) return;
            Events.Add(new BattleEvent { Type = type, UnitId = unitId, TargetId = targetId, Amount = amount, From = from, To = to });
            Tape?.OnEmit(this);
        }
    }
}
