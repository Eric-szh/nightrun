using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    internal sealed partial class AttackResolver
    {

        private Rng _crit;

        internal AttackResolver(ulong seed) { _crit = new Rng(seed ^ 0x2545F4914F6CDD1DUL); }


        internal AttackResolver(ulong seed, AttackResolver from) : this(seed) { if (from._modDice != null) _modDice = ModDiceOf(seed); if (from._again != null) _again = AgainDiceOf(seed); }


        internal void VisitState(RecVisitor v) { _crit = Battle.VisitRng(v, "crit", _crit); _modDice = Battle.VisitRng(v, "moddice", _modDice); _again = Battle.VisitRng(v, "again", _again); }


        internal ulong RngState { get { return Mix(Mix(_crit == null ? 0UL : _crit.State, _modDice), _again); } }
        private static ulong Mix(ulong h, Rng r) { return r == null ? h : (h ^ r.State) * 1099511628211UL; }




        private FiredNews _gun;
        private List<FiredNews> _fired;

        private List<DodgedNews> _dodged;


        internal AttackResult Resolve(Battle b, AttackSpec s)
        {
            Unit aim = s.First.Target;
            int hits = b.Stats.EnemyHits;
            AttackResult r = default(AttackResult);
            Telling(b, () => b.CoverBlow(s.By, () =>
            {
#if !NR_RELEASE
            DevTape.Enter(b, s.By, s.First.Rule);
            try { r = Run(b, s); }
            finally { DevTape.Leave(); }
#else
            r = Run(b, s);
#endif
            }));

            if (s.By != null && !s.By.IsAlly && aim != null && aim.IsAlly && !b.IsYou(aim) && s.First.Rule.NoteFoe != NoteFoe.Never && b.Stats.EnemyHits > hits) b.Stats.EnemyAttacks++;
            return r;
        }


        private void Telling(Battle b, Action attack)
        {
            FiredNews gun = _gun;
            List<FiredNews> outer = _fired, fired;
            List<DodgedNews> outerDodged = _dodged, dodged;
            _gun = null; _fired = null; _dodged = null;
            try { attack(); }
            finally { fired = _fired; dodged = _dodged; _gun = gun; _fired = outer; _dodged = outerDodged; }
            if (fired != null) FiredNews.Tell(b, fired);
            if (dodged != null) DodgedNews.Tell(b, dodged);
        }


        private void Dodges(Battle b, Unit by, Unit t, HitFrom way)
        {
            t.DodgesTaken++;
            Moment<BattleCtx> m = b.Moments.Dodged;
            if (m.Steps.Length == 0 || b.Running.Inside(m)) return;
            if (_dodged == null) _dodged = new List<DodgedNews>(2);
            DodgedNews n = _dodged.Find(x => x.Who == t);
            if (n == null) _dodged.Add(n = new DodgedNews(t, by, way));
            n.Times++;
        }

        private AttackResult Run(Battle b, AttackSpec s)
        {
            Pull p = s.First;
            if (p.Target == null || p.Target.IsAlly) NoteFoeAttack(b, s.By, p.Target, p.Rule.NoteFoe);
            if (p.Swing != null)
            {
                bool struck = false;
                bool landed = SwingOnce(b, s, p, ref struck);
                return new AttackResult { MainLanded = landed, Struck = struck };
            }
            if (p.Sure != null) { SureLands(b, s, p); return new AttackResult(); }
            bool calm = !s.By.IsAlly && b.AnyoneCalmNear(s.By.Pos);
            bool same = s.Second != null && s.Second.Target == p.Target;
            AttackRule fired;
            bool hit;
            if (same) b.HoldShouts();
            try
            {
                fired = PullTrigger(b, s, p, calm, out hit);
                Pull next = s.Second != null ? AttackSpecs.NextPull(b, s) : null;
#if !NR_RELEASE
                if (next != null) DevTape.NextPull(next.Rule);
#endif
                bool also;
                if (next != null) PullTrigger(b, s, next, calm, out also);
            }
            finally { if (same) b.ReleaseShouts(); }
            var r = new AttackResult { MainLanded = hit };

            if (fired.Kick != KickUse.Never)
                r.Kicked = SettleKick(b, s.By, s.Second != null ? s.Second.Aim : p.Aim, fired.Turn == TurnUse.Own, p.Held, s.Second != null ? s.Second.Held : null);
            if (s.Second != null && s.By.Aimed) b.DropAim(s.By);
            return r;
        }


        private static void NoteFoeAttack(Battle b, Unit u, Unit at, NoteFoe note)
        {
            if (note == NoteFoe.Never) return;
            b.StatsOf(at).EnemyAttacks++;
            if (at != null && at.IsAlly && at.Id != Battle.HeroId) b.HitAware = true;
            if (!u.Pest) b.Stats.Spotted++;
            b.NoteSawYou(u);
        }







        internal static void Forecast(Battle b, AttackSpec s, int attack, List<HitForecast> hits, Ghosts ghosts)
        {
            Tells(b, s, attack, 1, hits, ghosts).Tell(s.First);
            if (s.Second == null) return;
            AfterFirst(b, s.By, s.First.Hand, s.First.Target, () =>
            {
                Pull next = AttackSpecs.NextPull(b, s);
                if (next != null) Tells(b, s, attack, 2, hits, ghosts).Tell(next);
            });
        }

        private static Teller Tells(Battle b, AttackSpec s, int attack, int pull, List<HitForecast> hits, Ghosts ghosts) { return s.By != null && s.By.IsAlly ? new Teller(b, s, attack, pull, hits, ghosts) : new FoeTeller(b, s, attack, pull, hits, ghosts); }





        internal static AttackResult Rehearse(Battle b, AttackSpec s, Rehearsal book)
        {
            Pull p = s.First;
            var note = new RehearsedAttack { ById = s.By != null ? s.By.Id : -1, Rule = p.Rule.Name, AtId = p.Target != null ? p.Target.Id : -1, At = p.Target != null ? p.Target.Pos : p.Aim };
            Forecast(b, s, book.Attacks.Count + 1, note.Hits, book.Ghosts);
            book.Attacks.Add(note);
            if (p.Held == null) return AttackResult.Nothing;
            bool calm = b.AnyoneCalmNear(s.By.Pos);
            GoOff(b, s, p, calm);
            Pull next = s.Second != null ? AttackSpecs.NextPull(b, s) : null;
            if (next != null) GoOff(b, s, next, calm);
            return AttackResult.Nothing;
        }


        private static void GoOff(Battle b, AttackSpec s, Pull p, bool calm)
        {
            if (s.Credit == null) { GoOff(new Shot(b, s, p, p.Shots), calm); return; }
            foreach (FireAct a in Dry(b, s, p).Acts)
                switch (a.Step)
                {
                    case FireStep.Pull: if (a.Fired > 0) GoOff(new Shot(b, s, p, a.Fired) { Per = a.Per }, calm); break;
                    case FireStep.Whole:
                    case FireStep.Line: GoOff(new Shot(b, s, p, a.N) { Per = a.Per }, calm); break;
                    case FireStep.Sound: b.MakeNoise(a.N, a.A, NoiseKind.Thud, b.AnyoneCalmNear(a.A)); break;
                }
        }


        private static void GoOff(Shot x, bool calm)
        {
            Battle b = x.B;
            if (!Reaches(x)) return;
            bool under = x.Rule.Shape == AttackShape.UnderShell;
            if (under) TakeUnder(x);
            else if (x.Rule.Ammo == AmmoUse.PerBlast) x.Held.Loaded -= Math.Min(x.Shots, x.Held.Loaded);
            else { TakeRounds(x); Cycle(x); }
            KeepWater(x, true, x.Shots);
            KeepWater(x, false, x.Shots);
            if (IsShell(x.Rule)) b.MakeNoise(b.Cfg.GrenadeNoise, x.Pull.Aim, NoiseKind.Bang, calm);
            else b.MakeNoise(x.W.Noise, x.By.Pos, NoiseKind.Gunshot, calm);
            if (under || x.W.Suppressed <= 0) b.Flash(x.By.Pos);
        }


        private class Teller
        {
            protected readonly Battle _b;
            protected readonly AttackSpec _s;
            private readonly int _attack, _pull;
            private readonly List<HitForecast> _hits;
            private readonly Ghosts _ghosts;

            private bool _depends, _chancy;
            private int _base;

            internal Teller(Battle b, AttackSpec s, int attack, int pull, List<HitForecast> hits, Ghosts ghosts) { _b = b; _s = s; _attack = attack; _pull = pull; _hits = hits; _ghosts = ghosts; }

            internal void Tell(Pull p)
            {
                if (p.Swing != null) { TellSwing(p); return; }
                if (p.Sure != null) { TellSure(p); return; }
                if (p.Blast != null) { TellBlast(p.Rule, null, AmmoKind.Standard, p.Blast); return; }
                TellGun(p);
            }

            private HitForecast Add(AttackRule r, Unit u, int shot, double odds)
            {
                var f = new HitForecast { Rule = r.Name, Attack = _attack, Pull = _pull, Shot = shot < 0 ? shot : _base + shot, After = _attack > 1 || _pull > 1, OnId = u.Id, ForId = u.Id, Odds = odds, Depends = _depends, Chancy = _chancy };
                _hits.Add(f);
                return f;
            }


            protected HitForecast Add(AttackRule r, Unit u, int shot, HitOdds o, double odds, int crit, Func<Unit, int, Blow> blow)
            {
                HitForecast f = Add(r, u, shot, odds);
                f.First = o.A;
                f.Dodge = r.HitRoll == HitRoll.Plain ? 0 : o.G;
                if (r.Crit == CritWhen.Never) crit = 0;
                f.CritPermille = crit;
                f.Plain = f.Dodged = Weigh(u, blow(u, 100));
                f.Crit = crit > 0 ? Weigh(u, blow(u, Math.Max(0, _b.Cfg.CritDamagePct))) : f.Plain;
                Strike(f, u, blow);
                return f;
            }


            private void Strike(HitForecast f, Unit u, Func<Unit, int, Blow> blow, bool stray = false)
            {
                if (!stray) { Unit aimed = _ghosts.Of(u, GhostKind.Aimed); StrikeGhost(_b, _s.Credit, aimed, blow(aimed, 100)); }
                Unit plain = _ghosts.Of(u), crit = _ghosts.Of(u, GhostKind.Crit), stays = _ghosts.Of(u, GhostKind.Stays);
                f.InRow = StrikeGhost(_b, _s.Credit, plain, blow(plain, 100));
                Blow whole = blow(stays, 100);
                int lost = StrikeGhost(_b, _s.Credit, stays, whole);
                f.InRowAll = AttackMath.Told(_b, u, whole.Dmg, lost);
                f.InRowCrit = StrikeGhost(_b, _s.Credit, crit, blow(crit, f.CritPermille > 0 ? Math.Max(0, _b.Cfg.CritDamagePct) : 100));
            }


            protected bool Fell(Unit u) { return _ghosts.Of(u, GhostKind.Aimed).Hp <= 0; }


            protected static double Both(AttackRule r, HitOdds o) { return r.HitRoll == HitRoll.Plain ? o.A / 100.0 : o.A * (100 - o.G) / 10000.0; }


            private int BleedTold(Unit t, int pct) { return BleedState.Takes(_b, t) ? pct : 0; }

            private BlowForecast Weigh(Unit u, Blow h)
            {
                BlowPlan p = Plan(_b, u, h, DefenseSheets.Of(_b, _s.Credit, u), false);
                return new BlowForecast
                {
                    Damage = AttackMath.Told(_b, u, h.Dmg, p.ToHp), Absorbed = h.Absorbed, GuardBlocked = p.GuardBlocked, Blocked = p.Blocked, Soak = p.Soak, ToHp = p.ToHp,
                    Pain = p.PainTo - u.Pain - LinerTakes(u, p.LinerShare), StunTurns = p.Stun == StunKind.Shock ? p.StunTurns : 0, Shrugged = p.Stun == StunKind.Shrugged,
                };
            }


            private int LinerTakes(Unit u, int share)
            {
                return share > 0 && _b.IsYou(u) && u.Kit != null && u.Kit.LinerDur > 0 ? u.Kit.Clone().SoakPain(share) : 0;
            }




            protected virtual void TellGun(Pull p)
            {
                DryRun run = Dry(_b, _s, p);
                Ran(run);
                HeldItem g = p.Held;
                int loaded = g.Loaded, water = g.RecoilMilli, round = g.RecoilRound, left = run.Acts.Count;
                bool full = g.FullMag;
                Shot x = null;
                Passers passers = null;
                Unit last = null;
                bool lead = true;
                try
                {
                    foreach (FireAct a in run.Acts)
                    {
                        left--;
                        _depends = a.Depends; _chancy = a.Chancy;
                        if (a.Step == FireStep.Shoot)
                        {
                            Unit t = Who(p, a.UnitId);
                            if (a.DmgPct != x.DmgPct && x.Index > 0) { TellPassers(x, passers); passers = new Passers(); }
                            x.HitAdd = a.HitAdd; x.DmgPct = a.DmgPct;
                            TellBullet(x, passers, t, x.Index, last);
                            x.Index++;
                            last = t;
                            continue;
                        }
                        if (a.Step == FireStep.Status) TellStatus(new HitGives { OnId = a.UnitId, State = a.Own, Bleed = a.Own == null && a.What == FireStatus.Bleed, StunTurns = a.Own == null && a.What == FireStatus.Stun ? a.N : 0, Depends = a.Depends, Chancy = a.Chancy });
                        if (a.Step == FireStep.Status || a.Step == FireStep.Sound) continue;
                        if (x != null) { lead &= x.Index == 0; CloseTold(x, passers, true); }
                        x = null;
                        if (a.Step == FireStep.Pull)
                        {
                            if (a.Fired == 0) continue;
                            x = Ready(p, a.N, a.Per, lead);
                            passers = new Passers();
                            last = null;
                            continue;
                        }
                        Pull q = a.Same ? p : a.Step == FireStep.Line ? AttackSpecs.BandPull(_b, _s, p, MgBand.Plan(_b, _s.By, p.Hand, a.A, a.Z)) : AttackSpecs.Again(_b, _s.By, p, a.UnitId >= 0 ? Who(p, a.UnitId) : null, a.A);
                        Shot whole = Ready(q, q.Shots, a.Per, lead);
                        lead = false;
                        TellWhole(whole);
                        if (left > 0) { whole.Index = whole.Shots; CloseTold(whole, null, true); }
                    }
                    if (x != null) CloseTold(x, passers, false);
                }
                finally
                {
                    if (!lead) { g.Loaded = loaded; g.FullMag = full; g.RecoilMilli = water; g.RecoilRound = round; }
                }
            }

            protected virtual void Ran(DryRun run) { }


            protected virtual void TellStatus(HitGives g)
            {
                HitForecast f = _hits.FindLast(h => h.Attack == _attack && h.Pull == _pull && h.ForId == g.OnId);
                if (f != null) (f.Gives ?? (f.Gives = new List<HitGives>())).Add(g);
            }

            private Unit Who(Pull p, int id) { return p.Target != null && p.Target.Id == id ? p.Target : _b.Find(id); }

            private Shot Ready(Pull p, int shots, int per, bool lead)
            {
                var x = new Shot(_b, _s, p, shots) { Per = per, Lead = lead };
                if (!lead) x.Aimed = x.Sneak = false;
                Fix(x);
                return x;
            }

            protected virtual void Fix(Shot x) { x.FixCrits(); x.SureAt = LastRoundAt(x); }


            private void CloseTold(Shot x, Passers passers, bool more)
            {
                if (passers != null) TellPassers(x, passers);
                _base += x.Index;
                if (!more || x.Index == 0) return;
                HeldItem g = x.Held;
                if (x.Rule.Chamber != ChamberUse.Skips && g.Loaded >= g.Capacity) g.FullMag = true;
                if (x.Rule.Shape != AttackShape.UnderShell) g.Loaded = Math.Max(0, g.Loaded - x.Index * x.Per);
                if (x.SureAt >= 0 && x.Index > x.SureAt && g.Loaded > 0) g.FullMag = false;
                KeepWater(x, true, x.Index);
                KeepWater(x, false, x.Index);
            }

            protected virtual void TellWhole(Shot x)
            {
                switch (x.Rule.Shape)
                {
                    case AttackShape.Shell:
                    case AttackShape.UnderShell: TellShell(x); break;
                    case AttackShape.Line: TellLine(x); break;
                    default: TellPellets(x); break;
                }
            }


            protected virtual void TellBullet(Shot x, Passers passers, Unit ti, int i, Unit last)
            {
                ShotLine line = BulletLine(x, ti, i, i > 0 && ti != last);
                Unit shield = TakerOf(x, ti), hit = shield ?? ti;
                bool aimed = x.Aimed && i == 0;
                int dist = _b.Grid.RangeCells(x.By.Pos, ti.Pos), mul = shield == null && i == 0 ? x.SneakMul : 1;
                double[] parts = line.Geo.Aimed == BodyPart.None || shield != null || ti.Down ? null : new double[BodyParts.All.Length];
                double odds = passers.Fly(_b, line, shield, parts, Carried(x, ti, aimed));
                if (ti.Down) odds = 0;
                AddLanding(x, ti, shield, i, line.Odds, odds, dist, aimed, mul, line.Geo.Aimed, parts);
                if (ShotBleed(x) > 0) _hits[_hits.Count - 1].BleedPct = BleedTold(hit, ShotBleed(x));
            }


            protected virtual Unit TakerOf(Shot x, Unit t) { return AttackResolver.TakerOf(x, t); }





            protected void AddLanding(Shot x, Unit t, Unit shield, int i, HitOdds o, double odds, int dist, bool aimed, int mul, BodyPart part = BodyPart.None, double[] parts = null)
            {
                Unit hit = shield ?? t;
                AttackRule r = shield != null ? AttackRules.TakenRow(x.Rule) : x.Rule;
                BodyPart on = parts == null ? BodyPart.None : part;
                int critP = CritAt(x, r, hit, i);
                HitForecast f = Add(r, hit, i, o, odds, critP, (g, crit) => HitBlow(x, r, g, dist, crit, aimed, mul, on));
                f.ForId = t.Id;
                f.On = on;
                if (parts == null) return;
                f.ByPart = new List<PartForecast>();
                foreach (BodyPartDef d in BodyParts.All)
                {
                    if (parts[(int)d.Part] <= 0) continue;
                    Func<int, BlowForecast> blow = crit => Weigh(hit, HitBlow(x, r, hit, dist, crit, aimed, mul, d.Part));
                    f.ByPart.Add(new PartForecast { Part = d.Part, Odds = parts[(int)d.Part], Plain = blow(100), Crit = f.CritPermille > 0 ? blow(Math.Max(0, _b.Cfg.CritDamagePct)) : blow(100) });
                }
            }




            protected void TellPassers(Shot x, Passers p)
            {
                foreach (Unit u in _b.Units)
                {
                    double miss;
                    if (p.Strays.TryGetValue(u.Id, out miss)) TellStray(x, StrayRule(x.By), u, 1 - miss, 100, p);
                    foreach (KeyValuePair<PierceKind, Dictionary<int, double>> kv in p.Pierced)
                        if (kv.Value.TryGetValue(u.Id, out miss)) TellStray(x, ThroughRule(x.By), u, 1 - miss, kv.Key.Pct, p, !p.Crossed.Contains(u.Id), kv.Key.Carry);
                }
            }

            private void TellStray(Shot x, AttackRule r, Unit u, double odds, int pct, Passers p, bool same = false, Carry carry = default(Carry))
            {
                HitForecast f = Add(r, u, -1, odds);
                f.Any = 1 - p.Any[u.Id];
                f.SameBullet = same;
                f.Plain = f.Crit = f.Dodged = Weigh(u, StrayBlow(x, r, u, 100, pct, carry));
                if (!same) Strike(f, u, (g, crit) => StrayBlow(x, r, g, 100, pct, carry), true);
            }

            protected void TellLine(Shot x)
            {
                BandPlan p = x.Pull.Line;
                int fired = 0;
                for (int i = 0; i < p.Fed.Count; i++)
                    for (int k = 0; k < p.Shots[i]; k++, fired++)
                        foreach (BandVictim v in p.Victims)
                        {
                            Unit u = v.Cell == p.Fed[i] ? _b.Find(v.UnitId) : null;
                            if (u == null || u.Down) continue;
                            int dist = _b.Grid.RangeCells(x.By.Pos, v.Cell);
                            Unit taker = TakerOf(x, u);
                            double odds = Both(x.Rule, v.Odds);
                            AddLanding(x, u, taker, fired, v.Odds, odds, dist, false, 1, v.Line.Geo.Aimed, taker == null ? _b.PartsOf(v.Line, odds) : null);
                        }
            }

            protected int CritAt(Shot x, AttackRule r, Unit u, int i)
            {
                if (r.LastRound == LastRoundUse.Honors && i == x.SureAt) return _b.CritImmune(u) ? 0 : 1000;
                return x.Crit(r, u);
            }






            protected void TellPellets(Shot x)
            {
                Unit by = x.By;
                int blasts = x.Rule.Ammo == AmmoUse.PerBlast ? Math.Min(BlastsOf(x.Rule, x.Shots), x.Held.Loaded) : BlastsOf(x.Rule, x.Shots);
                int n = _b.PelletCount(by, x.W);
                ShotLine line;
                List<Pos> fan = BlastFan(x, x.T, out line);
                Dictionary<int, double> one = _b.PelletOdds(line);

                Func<Unit, double> critOf = g => x.Crit(x.Rule, g) / 1000.0;
                PelletWalk walk = x.Rule.Shield == ShieldUse.Honors ? _b.GuardedWalk(by, x.W, x.Aimed, x.Rounds, line, x.T, x.SneakMul, blasts, critOf)
                    : x.Rule.Shield == ShieldUse.FoeHonors ? _b.FoeWalk(by, x.W, line, blasts, x.Rule.WhenDown == WhenDown.KeepsFiring, critOf) : null;
                var told = new Dictionary<int, PelletWalk.Told>();
                if (walk != null) told = walk.Reached();
                if (walk != null)
                {


                    _ghosts.SameAct = _pull > 1;
                    PelletWalk on = x.Rule.Shield == ShieldUse.Honors && (_ghosts.Struck || _s.Second != null || _b.Rehearsing) ? _b.GuardedWalk(by, x.W, x.Aimed, x.Rounds, line, x.T, x.SneakMul, blasts, critOf, _ghosts) : walk;
                    if (x.Rule.Shield == ShieldUse.Honors) _ghosts.Pellets = on;
                    foreach (KeyValuePair<int, double> kv in on.Lost) { double had; _ghosts.PelletLost.TryGetValue(kv.Key, out had); _ghosts.PelletLost[kv.Key] = had + kv.Value; }
                }
                if (walk != null && x.Rule.Shield == ShieldUse.FoeHonors) { TellTaken(x, line, fan, told, blasts, n); return; }
                for (int i = 0; i < blasts; i++)
                {
                    bool aimed = x.Aimed && i == 0;
                    int sneak = i == 0 ? x.SneakMul : 1;
                    int prior = x.Rule.WhenDown == WhenDown.StopsFiring ? 0 : i;
                    var spread = new Dictionary<int, double[]>();
                    if (walk == null) spread = _b.PelletSpread(line, n, one, u => Need(x, u, n, prior), n * prior);
                    else foreach (KeyValuePair<int, PelletWalk.Told> kv in told) if (kv.Value.Tubes[i].Taker.HasValue) spread[kv.Key] = kv.Value.Tubes[i].Got;
                    foreach (Unit u in _b.BlastPeople(line, fan, spread.ContainsKey))
                    {
                        double[] pk;
                        if (!spread.TryGetValue(u.Id, out pk)) continue;
                        Unit guard = walk != null ? _b.ShieldFor(by, u) : null, hit = walk != null ? _b.Find(told[u.Id].Tubes[i].Taker.Value) : u;
                        double stood = 0;
                        if (guard != null) told[u.Id].Tubes[i].By.TryGetValue(guard.Id, out stood);
                        int mul = hit == u && u == x.T ? sneak : 1;
                        HitForecast f = Add(x.Rule, hit, i, 1 - pk[0]);
                        f.ForId = u.Id;
                        if (guard != null) { f.GuardId = guard.Id; f.GuardGone = 1 - stood; }
                        f.CritPermille = x.Crit(x.Rule, hit);
                        f.PelletOdds = pk;
                        f.ByPellets = new BlowForecast[n + 1];
                        for (int k = 1; k <= n; k++) f.ByPellets[k] = Weigh(hit, PelletBlow(x, hit, k, aimed, mul, 100));
                        Strike(f, hit, (g, crit) => PelletBlow(x, g, n, aimed, mul, crit));
                    }
                }
            }


            private void TellTaken(Shot x, ShotLine line, List<Pos> fan, Dictionary<int, PelletWalk.Told> told, int blasts, int n)
            {
                for (int i = 0; i < blasts; i++)
                    foreach (Unit u in _b.BlastPeople(line, fan, told.ContainsKey))
                    {
                        PelletWalk.Told t;
                        if (!told.TryGetValue(u.Id, out t)) continue;
                        foreach (KeyValuePair<int, PelletWalk.Landing> l in t.Fell[i])
                        {
                            Unit hit = _b.Find(l.Key);
                            double[] pk = l.Value.Got;
                            HitForecast f = Add(x.Rule, hit, i, 1 - pk[0]);
                            f.ForId = u.Id;
                            f.CritPermille = x.Crit(x.Rule, hit);
                            f.PelletOdds = pk;
                            f.Landing = l.Value.All;
                            f.LandingDamage = l.Value.Hurt;
                            f.ByPellets = new BlowForecast[n + 1];
                            for (int k = 1; k <= n; k++) f.ByPellets[k] = Weigh(hit, PelletBlow(x, hit, k, false, 1, 100));
                            int most = f.Most;
                            Strike(f, hit, (g, crit) => PelletBlow(x, g, most, false, 1, crit));
                        }
                    }
            }





            private Battle.PassNeed Need(Shot x, Unit u, int n, int last)
            {
                if (x.Rounds == AmmoKind.NonLethal || !_b.CanGoDown(u)) return Battle.PassNeed.None;
                int all = n * (last + 1);
                Func<int, int> at = pct => Battle.PassNeed.Of(Battle.PelletsToDown(u.Hp, all, k => Lost(x, u, n, last, k, pct)), all);
                return new Battle.PassNeed(at(100), at(Math.Max(0, _b.Cfg.CritDamagePct)), x.Crit(x.Rule, u) / 1000.0);
            }


            private int Lost(Shot x, Unit u, int n, int last, int k, int pct)
            {
                Unit g = u.Clone();
                int lost = 0;
                for (int j = 0; j <= last; j++)
                {
                    int part = Battle.Share(k, last + 1, j);
                    lost = u.Hp - g.Hp;
                    if (part > 0) lost += StrikeGhost(_b, x.Credit, g, PelletBlow(x, g, part, x.Aimed && j == 0, u == x.T && j == 0 ? x.SneakMul : 1, pct));
                }
                return lost;
            }




            protected void TellShell(Shot x)
            {
                if (!Reaches(x)) return;
                List<GrenadeHit> hits = _b.GrenadeTargets(ShellKind(x), x.Pull.Aim, _b.GrenadePctOf(x.By, x.W));
                hits.RemoveAll(h => h.Shielded);
                TellBlast(x.Rule, x.W, ShellKind(x), hits);
            }

            private void TellBlast(AttackRule r, WeaponSpec w, AmmoKind kind, List<GrenadeHit> hits)
            {
                foreach (GrenadeHit h in hits)
                {
                    if (h.U.Down) continue;
                    HitForecast f = Add(r, h.U, -1, 1.0);
                    f.Dodge = Math.Max(0, h.Dodge);
                    f.Plain = f.Crit = Weigh(h.U, BlastBlow(_b, _s, r, w, kind, h, false));
                    f.Dodged = f.Dodge > 0 ? Weigh(h.U, BlastBlow(_b, _s, r, w, kind, h, true)) : f.Plain;
                    Strike(f, h.U, (g, crit) => { GrenadeHit on = h; on.U = g; return BlastBlow(_b, _s, r, w, kind, on, false); });
                }
            }



            private void TellSwing(Pull p)
            {
                Unit t = p.Target;
                Swing g = p.Swing;
                AttackRule r = p.Rule;
                HitForecast f;
                switch (r.Shape)
                {
                    case AttackShape.HandBlade: f = Add(r, t, -1, g.Odds, Both(r, g.Odds), g.CritPermille, (gh, crit) => BladeBlow(_b, r, _s.By, gh, HandBladeRaw(_b, _s.By, p.On(gh), crit), false, null, crit)); break;
                    case AttackShape.Zap: f = Add(r, t, -1, g.Odds, Both(r, g.Odds), g.CritPermille, (gh, crit) => ZapBlow(_b, _s.By, p.On(gh), crit)); break;
                    case AttackShape.Thorn:
                        f = Add(r, t, -1, 1.0);
                        f.Plain = f.Crit = f.Dodged = Weigh(t, BladeBlow(_b, r, _s.By, t, DamageLine.Blade(_b, Ways.Thorn, _s.By, t, g.Dmg), false, null, 100));
                        Strike(f, t, (gh, crit) => BladeBlow(_b, r, _s.By, gh, DamageLine.Blade(_b, Ways.Thorn, _s.By, gh, g.Dmg), false, null, crit));
                        break;
                    default: f = g.Weapon != null ? TellMelee(p) : TellFoeMelee(p); break;
                }
                f.BleedPct = r.Swing.Bleed == BleedRoll.Never ? 0 : BleedTold(t, g.Bleed);
            }

            private HitForecast TellMelee(Pull p)
            {
                Unit by = _s.By, t = p.Target;
                WeaponSpec w = p.Swing.Weapon;
                HitOdds o = MainOdds(_b, _s, p);
                bool zap = p.Swing.Power ? _b.PowerShockBlock(by, w, p.Hand) == null : WillZap(_b, by, w, p.Hand, p.Swing.Light);
                HitForecast main = Add(p.Rule, t, -1, o, Both(p.Rule, o), _b.CritChance(by, Ways.Melee, w, t), (g, crit) => MeleeBlow(_b, _s, p.On(g), crit, zap, false));
                main.Plain = main.Dodged = OnBlade(w, t, main.Plain);
                main.Crit = OnBlade(w, t, main.Crit);
                main.Breaks = Brittle.Breaks(w, p.Swing.Light);
                if (zap && w.Zap == ZapKind.Baton && (w.Mods & MeleeMod.ArcShock) != 0)
                    foreach (Unit u in ArcTargets(_b, t))
                    {
                        HitForecast arc = Add(AttackRules.Arc, u, -1, main.Odds);
                        arc.Plain.Pain = PainAfter(_b, AttackRules.Arc.Sure, u, u.Pain, _b.Cfg.ShockPain) - u.Pain;
                        arc.Crit = arc.Dodged = arc.Plain;
                    }
                if (by.UtilityHand != null && by.UtilityHand.BladeDmg > 0) TellSecond(p.Swing, o);
                Pos dest;
                Unit bumped;
                if (p.Swing.Pushes && w.Has(MeleeFx.Heavy) && _b.PryCrashes(by, t, out dest, out bumped))
                {
                    HitForecast crash = TellSure(AttackSpecs.Shove(_b, by, t, _b.Cfg.MeleeKnockCrashPain, -1).First);
                    crash.Odds = main.Odds;
                    crash.After = true;
                }
                return main;
            }

            private void TellSecond(Swing g, HitOdds o)
            {
                Unit by = _s.By, t = _s.First.Target;
                HitForecast second = Add(AttackRules.BladeSecond, t, -1, o, Both(AttackRules.BladeSecond, o), 0, (gh, crit) => BladeBlow(_b, AttackRules.BladeSecond, _s.By, gh, SecondBladeRaw(_b, by, gh), true, g.Weapon, crit));
                second.BleedPct = BleedTold(t, by.UtilityHand.BladeBleed);
                second.After = true;
            }


            private BlowForecast OnBlade(WeaponSpec w, Unit t, BlowForecast v)
            {
                if (v.ToHp < t.Hp && Hurts(_b, t)) v.Pain = BladePain(_b.Cfg, w, t.Pain, t.Pain + v.Pain, v.ToHp) - t.Pain;
                return v;
            }

            private HitForecast TellFoeMelee(Pull p)
            {
                Unit t = p.Target;
                HitOdds o = _b.EnemyMeleeOdds(_s.By, _s.Hit, t);
                HitForecast f = Add(p.Rule, t, -1, o, Both(p.Rule, o), FoeMeleeCrit(_b, p.Rule, _s.By, t), (g, crit) => FoeMeleeBlow(_b, _s, p.On(g), crit));
                if (p.Rule.Sure == null) return f;
                f.Plain.Pain = PainAfter(_b, p.Rule.Sure, t, t.Pain + f.Plain.Pain, p.Swing.ExtraPain) - t.Pain;
                f.Crit.Pain = PainAfter(_b, p.Rule.Sure, t, t.Pain + f.Crit.Pain, p.Swing.ExtraPain) - t.Pain;
                f.Dodged = f.Plain;
                return f;
            }

            private HitForecast TellSure(Pull p)
            {
                SureRule r = p.Rule.Sure;
                SureHit h = p.Sure;
                Unit t = p.Target;
                HitForecast f = Add(p.Rule, t, -1, 1.0);
                if (h.Strikes)
                {
                    f.Plain = Weigh(t, SureBlow(_b, _s, p));
                    Strike(f, t, (g, crit) => SureBlow(_b, _s, p.On(g)));
                }
                else f.Plain.Pain = PainAfter(_b, r, t, t.Pain, h.Pain) - t.Pain;
                if (r.Stun != StunHow.Never && Stunnable(_b, t))
                {
                    f.Plain.Shrugged = _b.StunFreeNow(t);
                    f.Plain.StunTurns = f.Plain.Shrugged ? 0 : h.StunTurns;
                }
                f.Crit = f.Dodged = f.Plain;
                return f;
            }
        }


        private sealed class FoeTeller : Teller
        {
            internal FoeTeller(Battle b, AttackSpec s, int attack, int pull, List<HitForecast> hits, Ghosts ghosts) : base(b, s, attack, pull, hits, ghosts) { }


            protected override Unit TakerOf(Shot x, Unit t) { return x.Rule.Shield == ShieldUse.Ignores ? null : _b.ShieldFor(x.By, t, u => Fell(u)); }

            protected override void TellGun(Pull p)
            {
                var x = new Shot(_b, _s, p, p.Shots);
                x.FixCrits();
                x.SureAt = LastRoundAt(x);
                switch (x.Rule.Shape)
                {
                    case AttackShape.Shell:
                    case AttackShape.UnderShell: TellShell(x); break;
                    case AttackShape.Barrels:
                    case AttackShape.Pellets: TellPellets(x); break;
                    case AttackShape.Line: TellLine(x); break;
                    case AttackShape.Slug: TellSlug(x); break;
                    case AttackShape.Spray: TellSpray(x); break;
                    default:
                        var passers = new Passers();
                        for (int i = 0; i < x.Shots; i++) TellBullet(x, passers, x.T, i, x.T);
                        TellPassers(x, passers);
                        break;
                }
            }

            private void TellSpray(Shot x)
            {
                var passers = new Passers();
                for (int i = 0; i < x.Shots; i++)
                    foreach (Unit t in x.Pull.Targets)
                    {
                        if (t.Down) continue;
                        ShotLine line = _b.EnemyLine(x.By, x.W, x.By.Pos, x.Pull.Origin, t, t.Pos, i, x.Planned);
                        if (x.Pull.Targets.Count > 1) line.OnlyTarget = false;
                        Unit shield = TakerOf(x, t);
                        double odds = passers.Fly(_b, line, shield);
                        AddLanding(x, t, shield, i, new HitOdds { A = line.P, G = line.Dodge }, odds, _b.Grid.RangeCells(x.By.Pos, t.Pos), false, 1);
                    }
                TellPassers(x, passers);
            }

            private void TellSlug(Shot x)
            {
                Unit by = x.By;
                for (int i = 0; i < x.Pull.Targets.Count; i++)
                {
                    Unit t = x.Pull.Targets[i];
                    if (t.Down) continue;
                    HitOdds o = SlugOdds(_b, by, t);
                    AddLanding(x, t, TakerOf(x, t), i, o, Both(x.Rule, o), _b.ShotgunBand(by, by.Pos, t.Pos), false, 1);
                }
            }
        }


        private struct PierceKind : IComparable<PierceKind>
        {
            internal int Pct;
            internal Carry Carry;
            public int CompareTo(PierceKind o)
            {
                if (Pct != o.Pct) return Pct.CompareTo(o.Pct);
                return Carry.Aimed != o.Carry.Aimed ? Carry.Aimed.CompareTo(o.Carry.Aimed) : Carry.Overflow.CompareTo(o.Carry.Overflow);
            }
        }


        private sealed class Passers
        {
            internal readonly Dictionary<int, double> Strays = new Dictionary<int, double>();

            internal readonly SortedDictionary<PierceKind, Dictionary<int, double>> Pierced = new SortedDictionary<PierceKind, Dictionary<int, double>>();


            internal readonly Dictionary<int, double> Any = new Dictionary<int, double>();

            internal readonly HashSet<int> Crossed = new HashSet<int>();


            internal double Fly(Battle b, ShotLine line, Unit shield, double[] parts = null, Carry carry = default(Carry))
            {
                var whole = new Dictionary<int, double>();
                var others = new Dictionary<int, double>();
                var all = new Dictionary<int, double>();
                var mine = new SortedDictionary<PierceKind, Dictionary<int, double>>();
                double hit = b.LineOdds(line, others, null, (w, e, s) =>
                {
                    Sum(all, s.U.Id, w);
                    if (shield != null && e.Kind == ShotOutcome.Hit) return;
                    Sum(At(mine, new PierceKind { Pct = s.DamagePct, Carry = e.Kind == ShotOutcome.Hit ? carry : default(Carry) }), s.U.Id, w);
                    Sum(whole, s.U.Id, w);
                    if (s.U != line.Target) Crossed.Add(s.U.Id);
                }, parts);
                foreach (KeyValuePair<int, double> kv in others)
                {
                    double p;
                    all.TryGetValue(kv.Key, out p);
                    Note(Strays, kv.Key, kv.Value - p);
                    Sum(whole, kv.Key, kv.Value - p);
                }
                Sum(whole, (shield ?? line.Target).Id, hit);
                foreach (KeyValuePair<int, double> kv in whole) Note(Any, kv.Key, kv.Value);
                foreach (KeyValuePair<PierceKind, Dictionary<int, double>> part in mine)
                    foreach (KeyValuePair<int, double> kv in part.Value) Note(At(Pierced, part.Key), kv.Key, kv.Value);
                return hit;
            }

            private static Dictionary<int, double> At(SortedDictionary<PierceKind, Dictionary<int, double>> by, PierceKind kind)
            {
                Dictionary<int, double> d;
                if (!by.TryGetValue(kind, out d)) by[kind] = d = new Dictionary<int, double>();
                return d;
            }

            private static void Sum(Dictionary<int, double> d, int id, double p) { double v; d.TryGetValue(id, out v); d[id] = v + p; }

            private static void Note(Dictionary<int, double> miss, int id, double p)
            {
                if (p <= 1e-12) return;
                double m;
                miss[id] = (miss.TryGetValue(id, out m) ? m : 1.0) * (1.0 - Math.Min(1.0, p));
            }
        }







        private int GunRoll(Battle b, Unit shooter, int chance)
        {
            var host = (IAttackHost)b;
            int raw = b.Rng.Next(100), cap = b.Cfg.StreakDebtCap, roll;
            if (shooter == null || b.IsYou(shooter))
            {
                Streaks you = host.You;
                roll = Streaks.Roll(raw, chance, 100, b.Cfg.StreakPct, cap, ref you.Hit);
            }
            else if (shooter.IsAlly) roll = raw;
            else
            {
                int d = b.FoeHitDebt(shooter.Id);
                roll = Streaks.Roll(raw, chance, 100, b.Cfg.StreakPct, cap, ref d);
                host.FoeHit[shooter.Id] = d;
            }
            b.Rng.LastPercentRoll = roll;
            return roll;
        }


        private bool RollDodge(Battle b, Unit t, int g, out int roll)
        {
            roll = -1;
            if (g <= 0) return false;
            roll = ((IAttackHost)b).Spread.Next(100);
#if !NR_RELEASE
            DevTape.Roll(b, TapeKind.Dodge, g, 100, roll < g, t);
#endif
            return roll < g;
        }


        private int HitDie(Battle b, AttackRule r, Unit shooter, Unit t, int chance)
        {
            int roll;
            if (r.HitRoll == HitRoll.Ledger) roll = GunRoll(b, shooter, chance);
            else
            {
                Rng die = r.HitRoll == HitRoll.Spread ? ((IAttackHost)b).Spread : b.Rng;
                die.Percent(chance);
                roll = die.LastPercentRoll;
            }
#if !NR_RELEASE
            DevTape.Now(r);
            DevTape.Roll(b, TapeKind.Hit, chance, 100, roll < chance, t);
#endif
            return roll;
        }





        private bool RollBoth(Battle b, AttackRule r, Unit shooter, Unit t, HitOdds o, out int roll, out int dodgeRoll)
        {
            dodgeRoll = -1;
            roll = HitDie(b, r, shooter, t, o.A);
            if (roll >= o.A) return false;
            if (r.HitRoll == HitRoll.Plain || !RollDodge(b, t, o.G, out dodgeRoll)) return true;
            if (t != null) Dodges(b, shooter, t, r.Swing != null ? HitFrom.Melee : HitFrom.Gun);
            return false;
        }





        private int RollCrit(Battle b, int permille, Unit shooter, Unit target, int shotIndex, bool sure)
        {
            if (target == null) return 100;
            if (sure)
            {
                if (b.CritImmune(target)) return 100;
#if !NR_RELEASE
                DevTape.Roll(b, TapeKind.Crit, 1000, 1000, true, target);
#endif
            }
            else if (permille <= 0 || _crit == null) return 100;
            else
            {
                bool won = _crit.Permille(permille);
#if !NR_RELEASE
                DevTape.Roll(b, TapeKind.Crit, permille, 1000, won, target);
#endif
                if (!won) return 100;
            }
            bool you = shooter == null || shooter.IsAlly;
            if (you) b.StatsOf(shooter).Crits++; else if (target.IsAlly) b.StatsOf(target).CritsTaken++;
            b.Emit(EventType.Critical, shooter != null ? shooter.Id : 0, target.Id, shotIndex, shooter != null ? shooter.Pos : target.Pos, target.Pos);
            return Battle.CritPct(b.Cfg);
        }

#if !NR_RELEASE


        internal TargetResult DevImpact(Battle b, Unit credit, Unit t, Blow h) { return Impact(b, credit, t, h); }
        internal bool DevFireBullet(Battle b, ShotLine L, out BulletEnd be, out int roll)
        {
            var p = new Pull(L.Shooter.IsAlly ? AttackRules.Gun : AttackRules.FoeGun, -1, HeldItem.Of(L.Gun), L.Target, L.Target.Pos, L.From, null, null, 1, FireMode.Burst, false, false, 0);
            return FireBullet(b, new Shot(b, new AttackSpec(L.Shooter, L.Shooter.IsAlly ? L.Shooter : null, p, null, 0, 100, false, 0), p, p.Shots), L, 0, out be, out roll);
        }
        internal bool DevRollBoth(Battle b, Unit shooter, Unit t, HitOdds o, out int roll) { int dodgeRoll; return RollBoth(b, AttackRules.Gun, shooter, t, o, out roll, out dodgeRoll); }


        internal static System.Collections.Generic.Dictionary<int, int> DevRollPellets(Battle b, ShotLine L, int n)
        {
            var c = new Blast { Line = L };
            FirePellets(b, c, n);
            return c.Counts;
        }
#endif
    }





    internal interface IAttackHost
    {

        void AfterHpLoss(Unit t);

        void MarkAttack(Unit t);

        void Shout(Unit t, WeaponClass cls, bool silent, Unit by);
        void LoseStance(Unit t, int kind, int cause);

        void KnockBack(Unit by, Unit t);

        void HandThorn(Unit by, Unit t);

        void Counter(Unit by, Unit t);

        void EliteRetort(Unit by, Unit t);

        Rng Spread { get; }
        bool LastLethal { set; }

        Streaks You { get; }
        System.Collections.Generic.Dictionary<int, int> FoeHit { get; }

        System.Collections.Generic.Dictionary<int, int> FoeJam { get; }

        Rng Pierce { get; }


        void MissedUnaware(Unit t);
    }
}
