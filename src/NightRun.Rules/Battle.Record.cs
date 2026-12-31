using System;
using System.Collections.Generic;

namespace NightRun.Rules
{








    public sealed partial class Battle
    {

        public StateBag States = new StateBag();

        public StatLines Lines { get { return Guns.Mods.Lines; } }
        public BattleMoments Moments { get { return Guns.Mods.Moments; } }

        internal readonly BattleRuns Running = new BattleRuns();


        internal bool IsCopy { get { return Kind != CopyKind.Real; } }

        internal CopyKind Kind { get; set; }


        private void ActCopy(Battle o)
        {
            Kind = CopyKind.Copy;
            States = o.States.Copy();
            if (o.Running.Trip != null) Running.Trip = o.Running.Trip.Scratch();
            Running.Talks = o.Running.Talks;
            HitAware = o.HitAware; LoudShots = o.LoudShots;
            StealFilter = o.StealFilter;
            PlacementFallbacks = o.PlacementFallbacks;
            _lastLethal = o._lastLethal; _hardBoss = o._hardBoss; _rushBase = o._rushBase; _actSeq = o._actSeq;
            foreach (int c in o._claimed) _claimed.Add(c);
            foreach (KeyValuePair<int, int> kv in o._freeLight) _freeLight[kv.Key] = kv.Value;
        }


        public bool Apply(BattleAction a)
        {
            Guns.Enter();
            try
            {
                bool done = Act(a);
                if (_clearedAnnounced && !Cleared) ClearSaidState.Stir(this);
                return done;
            }
            finally { Guns.Leave(); }
        }


        internal bool ModRoll(int permille) { return Rehearsing ? permille > 500 : _attack.ModChance(this, permille); }



        internal void EmitSaid(Unit who, HurtNote note)
        {
            Emit(EventType.AllySaid, who.Id, -1, 0, who.Pos, who.Pos);
            if (!RecordEvents) return;
            BattleEvent e = Events[Events.Count - 1];
            e.Note = note;
            Events[Events.Count - 1] = e;
        }

        internal void EmitFeature(int no, Unit who, Unit target, int amount)
        {
            Pos at = who != null ? who.Pos : RoomEventPos;
            Emit(EventType.FeatureFx, who != null ? who.Id : RoomUnit, target != null ? target.Id : -1, amount, at, target != null ? target.Pos : at);
            if (!RecordEvents) return;
            BattleEvent e = Events[Events.Count - 1];
            e.Roll = no;
            Events[Events.Count - 1] = e;
        }


        private int HpGoingIn(Loadout lo)
        {
            int hp = lo.Hp < 0 ? Cfg.PlayerMaxHp : lo.Hp;
            return Guns.Mods.IsBasic ? hp : System.Math.Min(hp, lo.MaxHp(Cfg, this));
        }

#if !NR_RELEASE

        public void DevLoseHp(Unit u, int n) { LoseHp(u, n, HpLoss.Mod); }
#endif

        private void VisitCore(RecVisitor v)
        {
            Entry = v.P("Entry", Entry);
            Exit = v.P("Exit", Exit);
            HasExit = v.B("HasExit", HasExit);
            HasBackDoor = v.B("HasBackDoor", HasBackDoor);
            BackDoor = v.P("BackDoor", BackDoor);
            Round = v.I("Round", Round);
            Outcome = (Outcome)v.I("Outcome", (int)Outcome);
            RecordEvents = v.B("RecordEvents", RecordEvents);
            Objective = (RoomObjective)v.I("Objective", (int)Objective);
            Private = v.B("Private", Private);
            Core = v.B("Core", Core);
            HasCrowbar = v.B("HasCrowbar", HasCrowbar);
            HasWire = v.B("HasWire", HasWire);
            Dummies = v.B("Dummies", Dummies);
            HasGateCard = v.B("HasGateCard", HasGateCard);
            GateCardUsed = v.B("GateCardUsed", GateCardUsed);
            CaptainCardRoom = v.B("CaptainCardRoom", CaptainCardRoom);
            _gateCarrier = v.I("GateCarrier1", _gateCarrier + 1) - 1;
            _gateCardFloor = v.B("GateCardFloor", _gateCardFloor);
            _gateCardPos = v.P("GateCardPos", _gateCardPos);
            _gateCardFrom = v.P("GateCardFrom", _gateCardFrom);
            Corridor = v.B("Corridor", Corridor);
            if (v.Reading || RoomRules != null) RoomRules = v.SA("RoomRules", RoomRules);
            _clearedAnnounced = v.B("_clearedAnnounced", _clearedAnnounced);
            Boss = v.B("Boss", Boss);
            MercPostSwipe = v.B("MercPostSwipe", MercPostSwipe);
            MercReturnRoom = v.B("MercReturnRoom", MercReturnRoom);
            VisitChasers(v);
            VisitCaptain(v);
            MercZone = v.I("MercZone", MercZone);
            _bossAnnounced = v.B("_bossAnnounced", _bossAnnounced);
            _ratsRouted = v.B("_ratsRouted", _ratsRouted);
            BossPrizePct = v.I("BossPrizePct", BossPrizePct);
            BossPrizeRoll = v.I("BossPrizeRoll", BossPrizeRoll);
            BossVestRoll = v.I("BossVestRoll", BossVestRoll);
            BossPrizeId = v.S("BossPrizeId", BossPrizeId);
            BossPrizeJudged = v.B("BossPrizeJudged", BossPrizeJudged);
            BossPrizeWon = v.B("BossPrizeWon", BossPrizeWon);
            _lastLethal = v.B("_lastLethal", _lastLethal);
            _reachedExit = v.B("_reachedExit", _reachedExit);
            _objectiveAnnounced = v.B("_objectiveAnnounced", _objectiveAnnounced);
            _wasDone = v.B("_wasDone", _wasDone);
            _cutRoom = v.B("_cutRoom", _cutRoom);
            _nextId = v.I("_nextId", _nextId);
            _mapUnits = v.I("_mapUnits", _mapUnits);
            Reinforcements = v.I("Reinforcements", Reinforcements);
            Stats = v.O("Stats", Stats, RecCodec.Stats) ?? new BattleStats();
            v.ISet("_claimed", _claimed, true, true);

            Alarm = v.O("Alarm", Alarm, RecCodec.Alarm);
            HasWireCutter = v.B("HasWireCutter", HasWireCutter);
            SiteAlerted = v.B("SiteAlerted", SiteAlerted);
            AlarmRunnerId = v.I("AlarmRunnerId", AlarmRunnerId);
            AlarmRunnerRound = v.I("AlarmRunnerRound", AlarmRunnerRound);
            AlarmRungHere = v.B("AlarmRungHere", AlarmRungHere);
            AlarmArrivals = v.I("AlarmArrivals", AlarmArrivals);
            AlarmExtraPlaced = v.I("AlarmExtraPlaced", AlarmExtraPlaced);
            GruntsPlaced = v.I("GruntsPlaced", GruntsPlaced);
            _gruntWant = v.I("_gruntWant1", _gruntWant + 1) - 1;
            _gruntAnchor = v.I("_gruntAnchor", _gruntAnchor);
            _thiefRoom = v.B("_thiefRoom", _thiefRoom);
            _mercMix = v.S("_mercMix", _mercMix);
            MaskDur = v.I("MaskDur1", MaskDur + 1) - 1;
            _masked = v.B("_masked", _masked);
            DevAlarmIgnoreDanger = v.B("DevAlarmIgnoreDanger", DevAlarmIgnoreDanger);

            EnemyHitBonus = v.I("EnemyHitBonus", EnemyHitBonus);
#if !NR_RELEASE
            DevReturnNext = v.B("DevReturnNext", DevReturnNext);
            DevSpotFix = v.I("DevSpotFix", DevSpotFix);
#endif
            v.B("_dualKeepAim", false);
            v.I("_meleePenalty", 0);
            v.B("_suppressShot", false);
            v.IMap("_supHits", new Dictionary<int, int>(), true);
            v.IMap("_freeLight", _freeLight, true);
            v.IMap("_supHalves", new Dictionary<int, int>(), true);
            v.B("_silentGun", false);
            _actingUnitId = v.I("_actingUnitId", _actingUnitId);
            v.I("_shotPenalty", 0);

            Dark = v.B("Dark", Dark);
            Barter = v.B("Barter", Barter);
            ReturnersLeft = v.I("ReturnersLeft", ReturnersLeft);
            ReturnersArrived = v.I("ReturnersArrived", ReturnersArrived);
            TonightRemoved = v.I("TonightRemoved", TonightRemoved);
            TonightGunsAdded = v.I("TonightGunsAdded", TonightGunsAdded);
            TonightGunsRemoved = v.I("TonightGunsRemoved", TonightGunsRemoved);

            AlertSolid = v.I("AlertSolid", AlertSolid);
            AlertSoft = v.I("AlertSoft", AlertSoft);
            _alertDowned = v.B("_alertDowned", _alertDowned);
            _alertGrace = v.I("_alertGrace1", _alertGrace + 1) - 1;
            _alertIdle = v.I("_alertIdle", _alertIdle);
            _alertMoved = v.B("_alertMoved", _alertMoved);
            v.ILst("_missedUnaware", _missedUnaware, true);
            v.I("_trackStruckId", -1);
            v.B("_trackStruck", false);
            _lastWalk = v.PL("_lastWalk", _lastWalk);
            _lastWalkSkip = v.I("_lastWalkSkip", _lastWalkSkip);
            InvestigatorId = v.I("InvestigatorId", InvestigatorId);
            InvestigateTarget = v.P("InvestigateTarget", InvestigateTarget);
            InvestigateFixed = v.B("InvestigateFixed", InvestigateFixed);
            InvestigatePath = v.PL("InvestigatePath", InvestigatePath);
            InvestigateIdx = v.I("InvestigateIdx", InvestigateIdx);
            InvestigateStage = v.I("InvestigateStage", InvestigateStage);
            _investigateFacing = (Dir)v.I("_investigateFacing", (int)_investigateFacing);
            _investigateBlocked = v.I("_investigateBlocked", _investigateBlocked);
            CasingWalks = v.LO("CasingWalks", CasingWalks, VisitWalk);
            EjectedCasings = v.I("EjectedCasings", EjectedCasings);
            EjectedByCaliber = v.IMap("EjectedByCaliber", EjectedByCaliber) ?? new Dictionary<int, int>();
            _missingFound = v.ISet("_missingFound", _missingFound);
            VisitCartelCore(v);
            VisitLedgerCore(v);

            PlacementFallbacks = v.I("PlacementFallbacks", PlacementFallbacks);
            _burstDepth = v.I("_burstDepth", _burstDepth);
            EnemyHpPct = v.I("EnemyHpPct", EnemyHpPct);
            EnemyDamagePct = v.I("EnemyDamagePct", EnemyDamagePct);
            EnemyMoveBonus = v.I("EnemyMoveBonus", EnemyMoveBonus);
            ArmoredLeft = v.I("ArmoredLeft", ArmoredLeft);
            ArmoredNext = v.I("ArmoredNext", ArmoredNext);
            HealPct = v.I("HealPct", HealPct);
            EnemyFirst = v.B("EnemyFirst", EnemyFirst);
            PerkNoPain = v.B("PerkNoPain", PerkNoPain);
            PerkNightBlind = v.B("PerkNightBlind", PerkNightBlind);
            PerkGunShy = v.B("PerkGunShy", PerkGunShy);
            PerkShed = v.B("PerkShed", PerkShed);
            ShedBag = v.B("ShedBag", ShedBag);
            Difficulty = (RunDifficulty)v.I("Difficulty", (int)Difficulty);
            Firepower = v.I("Firepower", Firepower);
            _actSeq = v.I("_actSeq", _actSeq);

            _undo = v.O("_undo", _undo, VisitUndo);
            v.States("states", States);
        }

        private static void VisitWalk(RecVisitor v, LookWalk w)
        {
            w.UnitId = v.I("UnitId", w.UnitId);
            w.Path = v.PL("Path", w.Path);
            w.Idx = v.I("Idx", w.Idx);
            w.Stage = v.I("Stage", w.Stage);
            w.Blocked = v.I("Blocked", w.Blocked);
            w.Facing = (Dir)v.I("Facing", (int)w.Facing);
            w.About = v.I("About", w.About);
            w.Spot = v.P("Spot", w.Spot);
            w.Wait = v.I("Wait", w.Wait);
            w.Stay = v.I("Stay", w.Stay);
            w.Stood = v.I("Stood", w.Stood);
            w.Done = v.I("Done", w.Done);
        }

        private static void VisitUndo(RecVisitor v, MoveUndo m)
        {
            m.Pos = v.P("Pos", m.Pos);
            m.Facing = (Dir)v.I("Facing", (int)m.Facing);
            m.AP = v.I("AP", m.AP);
            m.Events = v.I("Events", m.Events);
            m.ReachedExit = v.B("ReachedExit", m.ReachedExit);
            m.SprintMoves = v.I("SprintMoves", m.SprintMoves);
            m.FreeAimsUsed = v.I("FreeAimsUsed", m.FreeAimsUsed);
            m.FreeSteps = v.I("FreeSteps", m.FreeSteps);
            m.WalkedRound = v.I("WalkedRound", m.WalkedRound);
            m.StepsRound = v.I("StepsRound", m.StepsRound);
            m.StepsRoundNo = v.I("StepsRoundNo", m.StepsRoundNo);
            m.KickClock = v.I("KickClock", m.KickClock);
            m.AlertMoved = v.B("AlertMoved", m.AlertMoved);
            m.Reckon = v.I("Reckon", m.Reckon);
            m.ActorId = v.I("ActorId", m.ActorId);
            m.Stats = v.O("Stats", m.Stats, RecCodec.Stats);
            int[] moods = null;
            if (!v.Reading && m.Moods != null) { moods = new int[m.Moods.Length]; for (int i = 0; i < moods.Length; i++) moods[i] = (int)m.Moods[i]; }
            moods = v.IA("Moods", moods);
            if (v.Reading)
            {
                m.Moods = moods == null ? null : new Mood[moods.Length];
                if (moods != null) for (int i = 0; i < moods.Length; i++) m.Moods[i] = (Mood)moods[i];
            }
            m.Seen = v.ISet("Seen", m.Seen);
        }

        private void VisitMap(RecVisitor v)
        {
            v.LO("Containers", Containers, RecCodec.Container);
            v.LO("Doors", Doors, RecCodec.Door);
            v.LO("Holes", Holes, RecCodec.Hole);
            v.LO("Smoke", Smoke, RecCodec.Smoke);
            v.LO("Traps", Traps, RecCodec.Trap);
            v.LO("FoeTraps", FoeTraps, RecCodec.Trap);
            VisitCartelMap(v);
            VisitLedgerMap(v);
            VisitShelves(v);
        }

        internal static Rng VisitRng(RecVisitor v, string k, Rng r)
        {
            if (!v.Reading)
            {
                if (r == null) return null;
                v.BeginObj(k, false);
                v.U("s", r.State);
                v.I("p", r.LastPercentRoll);
                v.EndObj();
                return r;
            }
            if (!v.BeginObj(k, false)) return null;
            ulong s = v.U("s", 0);
            int p = v.I("p", 0);
            v.EndObj();
            if (r == null) r = new Rng(s); else r.SetState(s);
            r.LastPercentRoll = p;
            return r;
        }

        private void VisitRngs(RecVisitor v)
        {
            _rng = VisitRng(v, "rng", _rng);
            _gunSeed = v.U("gunSeed", _gunSeed);
            _spread = VisitRng(v, "spread", _spread);
            _drink = VisitRng(v, "drink", _drink);
            _gear = VisitRng(v, "gear", _gear);
            _pierce = VisitRng(v, "pierce", _pierce);
            _replan = VisitRng(v, "replan", _replan);
            _attack.VisitState(v);
            _alert = VisitRng(v, "alert", _alert);
            _trait = VisitRng(v, "trait", _trait);
            VisitStreaks(v);
        }

        private void VisitIds(RecVisitor v)
        {
            var ids = new List<int>(Units.Count);
            if (!v.Reading) foreach (Unit u in Units) ids.Add(u.Id);
            ids = v.ILst("ids", ids);
            int player = v.I("player", Player != null ? Player.Id : -1);
            if (!v.Reading) return;
            var old = new Dictionary<int, Unit>();
            foreach (Unit u in Units) if (!old.ContainsKey(u.Id)) old[u.Id] = u;
            Units.Clear();
            if (ids != null)
                foreach (int id in ids)
                {
                    Unit u;
                    if (!old.TryGetValue(id, out u)) u = new Unit { Id = id };
                    Units.Add(u);
                }
            Player = Find(player);
        }

        private static string Section(Action<RecVisitor> body)
        {
            var w = new RecWriter();
            w.Open();
            body(w);
            w.Close();
            return w.ToString();
        }


        public List<KeyValuePair<string, string>> RecordSections()
        {
            var list = new List<KeyValuePair<string, string>>(Units.Count + 4);
            list.Add(new KeyValuePair<string, string>("b", Section(VisitCore)));
            list.Add(new KeyValuePair<string, string>("map", Section(VisitMap)));
            list.Add(new KeyValuePair<string, string>("rng", Section(VisitRngs)));
            list.Add(new KeyValuePair<string, string>("ids", Section(VisitIds)));
            foreach (Unit u in Units) list.Add(new KeyValuePair<string, string>("u" + u.Id, UnitText(u)));
            return list;
        }

        private string UnitText(Unit u) { return RecCodec.Encode(u, (v, x) => { v.Powder = PowderedState.Keys.Of(this, x.Id); RecCodec.Unit(v, x); }); }


        internal string RecordSection(string name)
        {
            if (name == "b") return Section(VisitCore);
            if (name == "map") return Section(VisitMap);
            if (name == "rng") return Section(VisitRngs);
            if (name == "ids") return Section(VisitIds);
            foreach (Unit u in Units) if (name == "u" + u.Id) return UnitText(u);
            return null;
        }


        public static ulong HashSections(List<KeyValuePair<string, string>> sections)
        {
            ulong h = 1469598103934665603UL;
            foreach (KeyValuePair<string, string> kv in sections) { h = RecJson.Hash(kv.Key, h); h = RecJson.Hash("=", h); h = RecJson.Hash(kv.Value, h); h = RecJson.Hash(";", h); }
            return h;
        }





        public ulong StateFingerprint() { return HashSections(RecordSections()); }


        public string StateText()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append('{');
            bool first = true;
            foreach (KeyValuePair<string, string> kv in RecordSections())
            {
                if (!first) sb.Append(',');
                first = false;
                RecJson.Quote(sb, kv.Key);
                sb.Append(':').Append(kv.Value);
            }
            sb.Append('}');
            return sb.ToString();
        }





        public void RestoreSections(Dictionary<string, object> set)
        {
            object o;
            Dictionary<Pos, Terrain> covered = this.GroundCovers();
            if (set.TryGetValue("ids", out o)) VisitIds(new RecReader(RecJson.Obj(o)));
            var read = new List<KeyValuePair<int, RecVisitor>>();
            foreach (KeyValuePair<string, object> kv in set)
            {
                if (kv.Key.Length < 2 || kv.Key[0] != 'u') continue;
                int id;
                if (!int.TryParse(kv.Key.Substring(1), System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out id)) continue;
                Unit u = Find(id);
                if (u == null) { u = new Unit { Id = id }; Units.Add(u); }
                var v = new RecReader(RecJson.Obj(kv.Value));
                RecCodec.Unit(v, u);
                read.Add(new KeyValuePair<int, RecVisitor>(id, v));
            }
            PowderedState.Keys.Spread(this, read);
            if (set.TryGetValue("b", out o)) VisitCore(new RecReader(RecJson.Obj(o)));
            if (set.TryGetValue("map", out o)) VisitMap(new RecReader(RecJson.Obj(o)));
            if (set.TryGetValue("rng", out o)) VisitRngs(new RecReader(RecJson.Obj(o)));
            if (Player == null || !Units.Contains(Player)) Player = Find(0);
            this.GroundRelay(covered);
        }
    }
}
