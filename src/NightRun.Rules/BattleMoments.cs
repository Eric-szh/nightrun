using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum Walks
    {
        None,

        Mine,

        Move,

        Run,

        Alarm,

        Haul,

        Burrow,

        Patrol,

        Wander,

        Check,

        Look
    }


    public sealed class BattleCtx : IMomentCtx
    {
        public Battle B;

        public Unit U;

        public Pos From, To;
        public Walks Walk;

        public bool Whole;

        public object Found;

        internal MomentNews News;

        public Loadout Lo;
        public RoomMemory Memory, Prev;

        public bool Struck;

        public bool Cut;

        public bool Acted;

        public int Skip = -1;

        public int Cell;

        public HashSet<int> Asked;

        public int Roster;

        public HashSet<int> Hostile;

        internal string ModStop;

        public bool Idle;

        public PlanWhen When;
        public HashSet<int> Claimed;
        public CardKind Same;

        public BattleCtx(Battle b, Unit u = null) { B = b; U = u; }

        public bool Stop { get; set; }

        public long Key { get { return U == null ? 0 : U.Id + 1L; } }
        public MomentRuns Running { get { return B.Running; } }

        public void Try(string id, Action act) { act(); }
    }


    public sealed class BattleRuns : MomentRuns
    {

        internal readonly System.Collections.Generic.List<int> Stepping = new System.Collections.Generic.List<int>();


        internal ShownTape Tape;

        internal TripNumbers Trip;

        internal BattleTalks Talks;

        internal FoeChoices Choices;

        internal HashSet<string> CommandSaid;

        internal List<FoeReply> Waits;

        internal float AllyWaited;

        private BattleCtx _ask;


        internal BattleCtx Ask(Battle b, Unit u)
        {
            if (_ask == null) _ask = new BattleCtx(b);
            _ask.U = u;
            return _ask;
        }
    }





    public sealed class BattleMoments
    {
        public static readonly BattleMoments Own = new BattleMoments();


        public readonly Moment<BattleCtx> RoundStart = new Moment<BattleCtx>("RoundStart", false,
            Core("core.timeout", c =>
            {
                Battle b = c.B;
                if (b.Cfg.MaxRounds <= 0 || b.Round < b.Cfg.MaxRounds || b.Cleared) return;
                b.Outcome = Outcome.Timeout;
                b.Emit(EventType.Timeout, Battle.RoomUnit, 0, b.Round, b.RoomEventPos, b.RoomEventPos);
                c.Stop = true;
            }),
            Step("dev.god", "dev", c => { if (c.B.CheatGod) c.B.CheatSweep(); }),
            Core("core.round", c =>
            {
                Battle b = c.B;
                b.Round++;
                b.Stats.Rounds = b.Round;
                b.Emit(EventType.RoundStart, Battle.RoomUnit, 0, b.Round, b.RoomEventPos, b.RoomEventPos);
            }),
            Step("santa.round", "santa", c => SantaHatState.NewRound(c.B)),
            Step("smoke", "smoke", c => c.B.SmokeFades()),
            Step("alert", "stealth", c => { if (c.B.Round > 1) { c.B.AlertStartOfTurn(); c.Stop = c.B.IsOver; } }),
            Step("chase", "chase", c => { if (c.B.Round > 1) c.B.ChaseRoundStart(); }),
            Step("holes", "holes", c => c.B.UpdateHoles()),
            Step("ledger.spawn", "ledger", c => c.B.LedgerSpawnTick()),
            Step("returners", "returners", c => c.B.UpdateReturners()),
            Step("captain", "captain", c => c.B.CaptainDraw()),
            Core("core.allies", c =>
            {
                bool over = c.B.IsOver;
                foreach (Unit p in c.B.Allies) if (Battle.InPlay(p)) c.B.Moments.TurnStart.Run(new BattleCtx(c.B, p));
                c.Stop = !over && c.B.IsOver;
            }),
            Core("core.claimed", c => c.B._claimed.Clear()),
            Step("alarm", "alarm", c => c.B.PickAlarmRunner()),
            Step("aim", "foes", c => FoeTargets.ChooseAll(c.B)),
            Step(Commanders.StepId, "command", c => { if (Commanders.Ask(c.B)) c.Stop = true; }),
            Core("core.plan", c => c.B.PlanFoes()),
            Step("santa.planned", "santa", c => SantaHatState.Planned(c.B)),
            Step("captain.watch", "captain", c => c.B.CaptainAnnounce()),
            Step("rush", "rush", c => { c.B.RushNewHostiles(); if (!c.B.IsOver) FoeTargets.RefreshAll(c.B); }),
            Step("ally.plan", "allies", c => AllyTurns.Plans(c.B)));


        public readonly Moment<BattleCtx> TurnStart = new Moment<BattleCtx>("TurnStart", false,
            Core("core.ap", c => ApLedger.Adjust(c.B, c.U, AllyRules.ApAtStart(c.B, c.U) - c.U.AP, 0, -c.U.FreeSteps, ApWhy.RoundStart)),
            Step("kick.debt", "kick", c => { if (c.U.KickDebt) { ApLedger.LoseAp(c.B, c.U, 1, ApWhy.KickDebt); c.U.KickDebt = false; } }),
            Core("core.dodge", c => c.U.DodgesTaken = 0),

            Step("watch", "watch", c => { c.U.Watching = false; c.U.WatchHand = -1; c.U.WatchTarget = 0; }),
            Step("counter", "counter", c => { c.U.Retaliating = false; c.U.CounterHand = -1; }),
            Step("guard", "guard", c => { c.U.Guarding = false; c.U.GuardHand = -1; }),
            Step("sprint", "sprint", c => c.U.SprintMoves = 0),
            Step("calibrate", "calibrate", c => { c.U.CalibratedId = 0; c.U.CalibratedGun = null; }),
            Step("free", "ergo", c => { c.U.FreeAimsUsed = 0; c.U.FreeReloadsUsed = 0; }),
            Step("once", "charge", c => c.U.ChargeUsed = false),
            Core("core.pain.ap", c => { if (PainLevels.Of(c.U.Pain, c.B.Cfg) >= PainTier.Severe) ApLedger.Adjust(c.B, c.U, -c.B.Cfg.PainSevereApLoss, 0, 0, ApWhy.Pain); }),
            Step("needs", "needs", c => c.B.NeedsRoundStart(c.U)),
            Step("cards.gun", "hardcards", c => c.B.HardGunRoundStart(c.U)),
            Core("core.pain.stuck", c =>
            {
                Unit p = c.U;
                if (!c.B.PainStuck(p)) return;

                ApLedger.Adjust(c.B, p, -p.AP, 0, 0, ApWhy.Pain);
                p.Pain -= c.B.Cfg.PainOverflowRelief;
                c.B.StatsOf(p).TurnsLostToPain++;
                c.B.Emit(EventType.PainSkip, p.Id, 0, 0, p.Pos, p.Pos);
            }),
            Core("core.stun", c =>
            {
                Unit p = c.U;
                if (p.StunTurns <= 0) return;
                p.StunTurns--; if (!AllyRules.StunKeeps(c.B, p)) ApLedger.Adjust(c.B, p, -p.AP, 0, 0, ApWhy.Stun); p.StunnedRound = c.B.Round;
                if (p.StunTurns == 0) { p.StunFreeRound = c.B.Round; p.ShockStunned = false; }
            }));


        public readonly Moment<BattleCtx> TurnEnd = new Moment<BattleCtx>("TurnEnd", false,
            Step("ally.self", "allies", AllyTurns.Run),
            Step("kick.rest", "kick", c => { foreach (Unit p in c.B.Allies) p.KickClock += Math.Max(0, p.AP); }),
            Step("meds", "meds", c => { c.B.IntakeTurnEnded(); c.Stop = c.B.IsOver; }),
            Step("alert", "stealth", c => { c.B.AlertEndOfTurn(); c.Stop = c.B.IsOver; }),
            End<LinkedState>("linked.end"),
            Step("guard.end", "together", c => Packs.Look(c.B)),
            Core("core.claimed", c => c.B._claimed.Clear()),
            Step("ledger.flip", "ledger", c => c.B.LedgerFlip()),
            Step("ledger.open", "ledger", c => c.B.LedgerOrderedOpen()),
            Core("core.roster", c => c.Roster = c.B.Units.Count),
            Step("radio", "chase", c => c.B.RadioRoundStart()),
            Step("chase.arrive", "chase", c => c.B.ChaseArrive()),
            Step("santa.foes", "santa", c => SantaHatState.FoesBegin(c.B)),
            Mods(Ends.TurnEnd));





        public readonly Moment<BattleCtx> Planning = new Moment<BattleCtx>("Planning", false,
            Core("core.stunned", c =>
            {
                if (c.When != PlanWhen.Round || c.U.StunTurns <= 0) return;
                c.U.Intent.Kind = IntentKind.Stunned;
                c.U.JustBit = false;
                c.B.BreakWindUp(c.U);
                c.Stop = true;
            }),
            Step("guard", "together", c => c.Stop = Packs.Guarding(c.U)),
            Step("aim", "foes", c => FoeTargets.BeforePlan(c.B, c.U, c.When)),
            Step("pin", "allies", c => c.Stop = c.B.PinPlans(c.U, c.Claimed, c.Same)),
            Step("bolt", "together", c => c.Stop = Packs.PlansBolt(c)));


        public readonly Moment<BattleCtx> FoeStart = new Moment<BattleCtx>("FoeStart", false,
            Step("fear.start", "fear", c => FearState.Turn(c.U)),
            Core("core.dodge", c => c.U.DodgesTaken = 0),
            End<BleedState>("bleed.foe"),
            Core("core.alive", c => c.Stop = c.B.IsOver || c.U.Down));


        public readonly Moment<BattleCtx> Acting = new Moment<BattleCtx>("Acting", false,
            Step("aim", "foes", c => FoeTargets.Refresh(c.B, c.U, true)),
            Step("shout", "shout", c => { if (c.U.ShoutOwed) { c.U.ShoutOwed = false; if (c.B.AnyoneCalmNear(c.U.Pos, c.U)) c.B.CallOut(c.U, null); } }),
            Step("watch", "watch", c => { Unit w = c.B.WatcherFor(c.U); if (w != null) c.B.React(w, c.U); }),
            Step("snipe", "snipe", c => { if (!c.B.IsOver && !c.U.Down) c.B.SnipeAtStart(c.U); }),
            Core("core.alive", c => c.Stop = c.B.IsOver || c.U.Down),
            Step("suppress.due", "suppress", c => SuppressedState.Mark(c.U)),
            Step("fear.acts", "fear", c => FearState.Turn(c.U)));


        public readonly Moment<BattleCtx> Acted = new Moment<BattleCtx>("Acted", false,
            Step("pin.done", "allies", c => PinRules.Forget(c.U)),
            End<OrderState>("order.end"),
            Step("elite.hands", "elite", c => { if (!c.B.IsOver && !c.U.Down && !c.Idle) c.B.EliteRunExtraActs(c.U); }),
            Step("rat.deaths", "allies", c => RatTraitBattle.Count(c.B)),
            Step("snipe", "snipe", c => c.B.SnipeNow(c.U)),
            Core("core.acting", c => c.B._actingUnitId = -1),
            Step("grips", "grips", c => c.B.ReleaseGrips()),
            Step("kick.rest", "kick", c => c.B.EnemyKickRest(c.U)),
            End<SuppressedState>("suppress.end"),
            Core("core.notice", c => { if (!c.B.IsOver) c.B.Notice(); }),
            Step("rush", "rush", c => { if (!c.B.IsOver) c.B.RushNewHostiles(); }),
            Step("watch.new", "watch", c => { if (!c.B.IsOver) c.B.WatchNewHostiles(c.Hostile); }),
            Mods(Ends.Acted));


        public readonly Moment<BattleCtx> RoundEnd = new Moment<BattleCtx>("RoundEnd", false,
            Step("guard.round", "together", c => Packs.Look(c.B)),
            End<DazzledState>("dazzle.end"),
            End<NonShotState>("nonshot.end"),
            End<SkillUsesState>("skilluses.end"),
            End<FearState>("fear.end"),
            End<AttackBreakState>("attackbreak.end"),
            End<HookedState>("cane.end"),
            Step("wounds", "wounds", c => { foreach (Unit u in c.B.Units) if (!u.IsAlly) u.Wounds = null; }),
            Step("bleedout", "bleedout", c => c.B.TickBleedOut()),
            Step("cold", "cold", c => c.B.ColdSettle()),
            Core("core.units", c =>
            {
                for (int i = 0; i < c.B.Units.Count && !c.B.IsOver; i++)
                    if (!c.B.Units[i].Down) c.B.Moments.UnitEnd.Run(new BattleCtx(c.B, c.B.Units[i]));
            }),
            Step("pools", "pools", c => PoolsState.RoundEnd(c.B)),
            Step("oxymo", "meds", c => c.B.IntakeRoundPassed()),
            Step("ledger.cycle", "ledger", c => { if (!c.B.IsOver) c.B.LedgerCycle(); }),
            Mods(Ends.Round));


        public readonly Moment<BattleCtx> UnitEnd = new Moment<BattleCtx>("UnitEnd", false,
            End<BleedState>("bleed.end", u => u.IsAlly),
            Step("ointment", "ointment", c => c.B.DressingTick(c.U)),
            Core("core.pain", c =>
            {

                int decay = c.U.IsAlly || c.B.Cfg.EnemyPainDecay < 0 ? c.B.Cfg.PainDecay : c.B.Cfg.EnemyPainDecay;
                if (!c.U.Down && c.U.Pain > 0) c.U.Pain = Math.Max(0, c.U.Pain - decay);
            }));


        public readonly Moment<BattleCtx> Stepped = new Moment<BattleCtx>("Stepped", false,

            Ask("waylay", "waylay", c => c.Walk != Walks.Mine ? null : c.Whole ? Yes(c, c.B.AnyWaylayer()) : c.B.WaylayersAt(c.From, c.To, c.Skip, c.Asked),
                c => c.Acted |= c.B.WaylaySwings((List<Unit>)c.Found, c.U)),

            Ask("merc", "merc", c => c.Walk != Walks.Mine || !c.U.IsAlly ? null : c.Whole ? Yes(c, c.B.AnyMercTrap()) : c.B.MercTrapsAt(c.U, c.To),
                c => { if (!c.U.Down && !c.B.IsOver) c.Acted |= c.B.MercTrapFire((List<Unit>)c.Found, c.U, c.To); }),
            Ask("pools", "pools", c => !c.U.IsAlly ? null : c.Whole ? Yes(c, PoolsState.Any(c.B, c.U)) : Yes(c, PoolsState.Meets(c.B, c.U, c.To)),
                c => { if (!c.U.Down && !c.B.IsOver) { c.Acted = true; PoolsState.Burn(c.B, c.U, c.To); } }),

            Ask("knife", "knife", KnifeLook, c => { c.Struck = true; c.Cut = c.B.KnifeStrike((Unit)c.Found, c.U); }),
            Ask("guard", "together", c => !c.U.IsAlly ? null : c.Whole ? Yes(c, c.B.States.Get<GuardState>() != null) : Yes(c, Packs.InRing(c.B, c.To)),
                c => { c.Acted = true; Packs.Trespass(c.B, c.U, c.To); }),

            Ask("ground", "pools", c => !c.U.IsAlly && (c.Whole ? PoolsState.Any(c.B, c.U) : PoolsState.Meets(c.B, c.U, c.To)) ? c.U : null,
                c => c.B.GroundStepped(c)));


        public readonly Moment<BattleCtx> BeforeDown = new Moment<BattleCtx>("BeforeDown", false,

            Ask("fanta", "meds", c => Yes(c, c.B.HoldsOn(c.U)),
                c => { c.U.Hp = 0; c.B.Emit(EventType.HeldOn, c.U.Id, 0, 0, c.U.Pos, c.U.Pos); c.Stop = true; }),

            Ask("salts", "salts", c => Yes(c, SaltsState.Ready(c.U)), SaltsState.Stand));


        public readonly Moment<BattleCtx> Downed = new Moment<BattleCtx>("Downed", false,
            Step("elite.rage", "elite", c => c.B.EliteNoteFoeDown(c.U)),
            Core("core.by", c =>
            {

                c.U.DownedByOther = !c.U.LastHitByPlayer;
                c.U.Intent = new Intent();
            }),
            Step("bleed.clear", "bleed", c => BleedState.Stop(c.U)),
            Core("core.body", c => c.B.SetBodyState(c.U)),
            Core("core.count", c => { c.B.Stats.Kills++; c.B.Tape?.Release(c.U, HeldPart.Down); c.B.Emit(EventType.UnitDown, c.U.Id, 0, 0, c.U.Pos, c.U.Pos); }),
            Step("hand.blade", "hand", c => { foreach (Unit p in c.B.Units) if (p.IsAlly && HandUse.BladeCameBack(p, c.U)) c.B.Emit(EventType.HandBladeBack, c.U.Id, 0, 0, c.U.Pos, c.U.Pos); }),
            Step("hide.body", "stealth", c => c.B.HideBody(c.U)),
            Step("together", "together", c => Packs.Fell(c.B, c.U)),
            Core("core.clear", c => c.B.AnnounceClear()));


        public readonly Moment<BattleCtx> Dropped = new Moment<BattleCtx>("Dropped", false);



        public readonly Moment<BattleCtx> CardPlayed = new Moment<BattleCtx>("CardPlayed", false);


        public readonly Moment<BattleCtx> Fired = new Moment<BattleCtx>("Fired", false);


        public readonly Moment<BattleCtx> Reloaded = new Moment<BattleCtx>("Reloaded", false);


        public readonly Moment<BattleCtx> Hurt = new Moment<BattleCtx>("Hurt", false);



        public readonly Moment<BattleCtx> Struck = new Moment<BattleCtx>("Struck", false);


        public readonly Moment<BattleCtx> Dodged = new Moment<BattleCtx>("Dodged", false);


        public readonly Moment<BattleCtx> Cleared = new Moment<BattleCtx>("Cleared", false);


        public readonly Moment<BattleCtx> AllyDowned = new Moment<BattleCtx>("AllyDowned", false,
            Step("ally.fell", "allies", c => AllyRules.Fell(c.B, c.U)));


        public readonly Moment<BattleCtx> Noticed = new Moment<BattleCtx>("Noticed", false,
            Step("santa.hat", "santa", c => SantaHatState.Noticed(c.B, c.U)));


        public readonly Moment<BattleCtx> RoomIn = new Moment<BattleCtx>("RoomIn", false,
            Step("santa.in", "santa", c => SantaHatState.RoomIn(c.B, c.Lo, c.Memory)));


        public readonly Moment<BattleCtx> RoomOut = new Moment<BattleCtx>("RoomOut", false,
            Step("santa.out", "santa", c => SantaHatState.RoomOut(c.B, c.Memory, c.Prev)),
            Step("locked_box.out", "locked_box", c => LockedBoxState.Remember(c.B, c.Memory)));

        public readonly Moment<BattleCtx>[] All;


        internal BattleMoments(List<ModStep> steps = null)
        {
            if (steps != null)
            {
                RoundStart = With(RoundStart, steps); TurnStart = With(TurnStart, steps); TurnEnd = With(TurnEnd, steps); Acting = With(Acting, steps); Acted = With(Acted, steps);
                RoundEnd = With(RoundEnd, steps); UnitEnd = With(UnitEnd, steps); Stepped = With(Stepped, steps); BeforeDown = With(BeforeDown, steps); Downed = With(Downed, steps.FindAll(s => s.Who == null)); CardPlayed = With(CardPlayed, steps);
                Fired = With(Fired, steps); Reloaded = With(Reloaded, steps); Hurt = With(Hurt, steps); Struck = With(Struck, steps); Dodged = With(Dodged, steps); Cleared = With(Cleared, steps); Dropped = With(Dropped, steps);
                List<ModStep> fallen = steps.FindAll(s => s.Moment == ModStep.Downed && s.Who != null);
                if (fallen.Count > 0)
                {
                    var all = new List<MomentStep<BattleCtx>>(AllyDowned.Steps);
                    foreach (ModStep s in fallen) all.Add(s.ToStep());
                    AllyDowned = new Moment<BattleCtx>(AllyDowned.Id, false, all.ToArray());
                }
            }
            All = new[] { RoundStart, Planning, TurnStart, TurnEnd, FoeStart, Acting, Acted, RoundEnd, UnitEnd, Stepped, BeforeDown, Downed, CardPlayed, Fired, Reloaded, Hurt, Struck, Dodged, Cleared, Dropped, AllyDowned, Noticed, RoomIn, RoomOut };
            foreach (Moment<BattleCtx> m in new[] { Stepped, BeforeDown })
                foreach (MomentStep<BattleCtx> s in m.Steps)
                    if (s.Look == null) throw new InvalidOperationException("时机 " + m.Id + " 的 " + s.Id + " 没写 Look");
            IntentDef.Of(IntentKind.None);

            foreach (StateDef d in StateDefs.All)
            {
                if (d.Ends == Ends.Room || d.Ends == Ends.Trip) continue;
                if (!(d.Ends == Ends.TurnEnd ? Has(TurnEnd, d.Id) : d.Ends == Ends.Acted ? Has(Acted, d.Id) : Has(RoundEnd, d.Id) != Has(UnitEnd, d.Id))) throw new InvalidOperationException("状态 " + d.Id + " 到点（" + d.Ends + "）的时机里没有它那一步");
            }
        }


        public bool Held(BattleCtx c)
        {
            if (!c.Running.Enter(BeforeDown, c.Key)) return true;
            try
            {
                foreach (MomentStep<BattleCtx> s in BeforeDown.Steps)
                {
                    c.Found = s.Look(c);
                    if (c.Found == null) continue;
                    s.Do(c);
                    if (c.Stop) return true;
                }
                return false;
            }
            finally { c.Running.Leave(); }
        }


        public bool WouldHold(BattleCtx c)
        {
            foreach (MomentStep<BattleCtx> s in BeforeDown.Steps) if (s.Look(c) != null) return true;
            return false;
        }


        public string Listing()
        {
            var o = new System.Text.StringBuilder();
            foreach (Moment<BattleCtx> m in All)
                for (int i = 0; i < m.Steps.Length; i++)
                    o.Append(m.Id).Append('\t').Append(i + 1).Append('\t').Append(m.Steps[i].Id).Append('\t').Append(m.Steps[i].Core ? "骨架" : "功能").Append('\t')
                        .Append(m.Steps[i].Owner ?? "-").Append('\t').Append(m.Steps[i].Source).Append('\n');
            return o.ToString();
        }

        private static object KnifeLook(BattleCtx c)
        {
            switch (c.Walk)
            {
                case Walks.Move: case Walks.Alarm: if (c.Struck) return null; break;
                case Walks.Run: case Walks.Haul: case Walks.Burrow: break;
                default: return null;
            }
            if (c.Whole) return Yes(c, c.U.Mood == Mood.Hostile && !c.U.IsAlly && c.B.AnyKnifeReady());
            Unit p = c.B.KnifeAllyFor(c.U, c.From, c.To);
            return p != null && c.Asked != null && c.Asked.Contains(p.Id) ? null : p;
        }


        private static object Yes(BattleCtx c, bool yes) { return yes ? c : null; }

        private static MomentStep<BattleCtx> Core(string id, Action<BattleCtx> act) { return new MomentStep<BattleCtx>(id, act, null, true); }
        private static MomentStep<BattleCtx> Step(string id, string owner, Action<BattleCtx> act) { return new MomentStep<BattleCtx>(id, act, owner); }
        private static MomentStep<BattleCtx> Ask(string id, string owner, Func<BattleCtx, object> look, Action<BattleCtx> act) { return new MomentStep<BattleCtx>(id, act, owner, false, look); }

        private static bool Has(Moment<BattleCtx> m, string owner)
        {
            foreach (MomentStep<BattleCtx> s in m.Steps) if (s.Owner == owner) return true;
            return false;
        }

        private const string ModStates = "mod.states";


        private static MomentStep<BattleCtx> Mods(Ends when)
        {
            return Core(ModStates, c =>
            {
                if (when == Ends.Acted) { c.U.States.EndMods(when); return; }
                c.B.States.EndMods(when);
                foreach (Unit u in c.B.Units)
                {
                    u.States.EndMods(when);
                    if (when == Ends.TurnEnd && u.IsAlly) u.States.EndMods(Ends.Acted);
                }
            });
        }

        private static Moment<BattleCtx> With(Moment<BattleCtx> m, List<ModStep> steps)
        {
            string name = ModStats.Snake(m.Id);
            var all = new List<MomentStep<BattleCtx>>(m.Steps);
            int at = all.Count > 0 && all[all.Count - 1].Id == ModStates ? all.Count - 1 : all.Count;
            foreach (ModStep s in steps) if (s.Moment == name) all.Insert(at++, s.ToStep());
            return all.Count == m.Steps.Length ? m : new Moment<BattleCtx>(m.Id, m.GuardOwn, all.ToArray());
        }


        private static MomentStep<BattleCtx> End<T>(string id, Predicate<Unit> who = null) where T : UnitState
        {
            return new MomentStep<BattleCtx>(id, c =>
            {
                if (c.U != null) { if (who == null || who(c.U)) c.U.States.End<T>(c.B, c.U); return; }
                for (int i = 0; i < c.B.Units.Count; i++) if (who == null || who(c.B.Units[i])) c.B.Units[i].States.End<T>(c.B, c.B.Units[i]);
            }, StateDefs.New<T>().Id);
        }
    }
}
