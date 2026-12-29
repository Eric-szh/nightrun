using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed partial class AttackResolver
    {

        private Rng _modDice;


        private Rng ModDice(Battle b) { return _modDice ?? (_modDice = ModDiceOf(b.Rng.State)); }
        private static Rng ModDiceOf(ulong seed) { return new Rng(seed ^ 0x6A09E667F3BCC909UL); }


        internal bool ModChance(Battle b, int permille) { return ModDice(b).Permille(permille); }


        private static readonly SureRule ModHurt = new SureRule(ArmorUse.Ignores, HeavyPain.Ignores, PainScale.Discounts, PeakPain.Records, PainEvent.Never, PainMark.Never, StunHow.Never);

        internal static int ModPain(Battle b, Unit t, int n)
        {
            int was = t.Pain;
            if (n > 0) AddPain(b, ModHurt, null, t, n, 0);
            else t.Pain = Math.Max(0, was + n);
            return t.Pain - was;
        }



        private sealed class LiveCalls : FireCalls
        {
            private readonly AttackResolver _r;
            private readonly Firing _f;
            private int[] _hp = new int[0];
            private bool[] _down = new bool[0];


            private DryRun _told;
            private int _at;

            internal LiveCalls(AttackResolver r, Firing f) : base(f.B, f.Spec, f.Pull)
            {
                _r = r; _f = f;
                _told = f.B.Guns.OwnModes ? null : Dry(f.B, f.Spec, f.Pull);
                if (_told != null && _told.Stopped) _told = null;
            }

            protected override bool Live { get { return true; } }


            private void Same(FireStep step, int unit, int hitAdd = 0, int dmgPct = 100, int n = 0, int per = 1)
            {
                if (_told == null) return;
                if (Read || Rolled || _f.Stuck) { _told = null; return; }
                FireAct a = Next();
                if (a != null && a.Step == step && a.UnitId == unit && a.HitAdd == hitAdd && a.DmgPct == dmgPct && (step != FireStep.Pull || a.N == n && a.Per == per)) return;
                Differs();
            }


            internal void SameEnd()
            {
                if (_told != null && !Read && !Rolled && !_f.Stuck && !Threw && !Finished && Next() != null) Differs();
            }

            private FireAct Next()
            {
                while (_at < _told.Acts.Count && (_told.Acts[_at].Step == FireStep.Status || _told.Acts[_at].Step == FireStep.Sound)) _at++;
                return _at < _told.Acts.Count ? _told.Acts[_at++] : null;
            }

            private void Differs()
            {
                _told = null;
                Say("真打调的动作和预告时不一样，牌子写的不作数：同一个局面要做同样的事，掷骰用 ctx 的 roll");
            }

            protected override bool Any { get { return _f.Accepted > 0; } }
            protected override int Loaded { get { return Held.Loaded; } }
            protected override bool Ready(int per) { return FireModes.CanFireOnce(Held, Def, per); }
            protected override bool Finished { get { return _f.Stuck || (_f.Accepted > 0 && (B.IsOver || B.Cleared)); } }
            protected override int Open { get { return _f.Cur != null ? _f.Cur.Can - _f.Cur.Index : 0; } }
            protected override void Close() { _r.ClosePull(_f); }

            protected override int Pull(int n, int per, bool jam, Unit[] plan, out bool runaway)
            {
                Same(FireStep.Pull, -1, 0, 100, n, per);
                Shot x = _r.OpenPull(_f, First, n, per, jam, plan);
                if (x == null || x.Can < n) _told = null;
                runaway = x != null && x.Rule.Shape == AttackShape.Runaway;
                return x != null ? x.Can : 0;
            }

            protected override FireResult Shoot(Unit t, int hitAdd, int dmgPct)
            {
                Same(FireStep.Shoot, t.Id, hitAdd, dmgPct);
                Shot x = _f.Cur;
                x.HitAdd = hitAdd; x.DmgPct = dmgPct;
                int kept = x.Kept, duds = x.Duds;
                Before(x);
                _r.Shoot(_f, x, t);
                FireResult r = After(x, x.Last.Id);
                if (x.Kept > kept) r.How = FireResult.Held; else if (x.Duds > duds) r.How = FireResult.Dud;
                if (r.How != FireResult.Fired) _told = null;
                return r;
            }

            protected override FireResult Whole(Pull q) { Same(FireStep.Whole, (q ?? First).Target != null ? (q ?? First).Target.Id : -1); return Whole(q ?? First, 1); }
            protected override FireResult Line(Pull q) { Same(FireStep.Line, -1); return Whole(q, PerShot); }

            private FireResult Whole(Pull p, int per)
            {
                Before(null);
                Shot x = _r.FireWhole(_f, p, per);
                if (x == null) _told = null;
                return x != null ? After(x, p.Target != null ? p.Target.Id : -1) : new FireResult { How = Held.Jammed ? FireResult.Jammed : FireResult.Dud };
            }

            protected override bool Chance(int permille) { return _r.ModDice(B).Permille(permille); }

            protected override bool Status(Unit t, FireStatus what, int turns)
            {
                if (what == FireStatus.Bleed) return StartBleed(B, t);
                bool free = B.StunFreeNow(t);
                Shock(B, _f.Spec.Credit, t, new BlowPlan { Stun = free ? StunKind.Shrugged : StunKind.Shock, StunTurns = turns });
                return !free;
            }

            protected override bool Hang(Unit t, ModStateDef what, Dictionary<string, object> vars) { return ModState.Hang(B, t, what, vars); }
            protected override void Sound(Pos at, int noise) { B.MakeNoise(noise, at, NoiseKind.Thud, B.AnyoneCalmNear(at)); }


            private void Before(Shot x)
            {
                if (x != null) x.Struck.Clear();
                int n = B.Units.Count;
                if (_hp.Length != n) { _hp = new int[n]; _down = new bool[n]; }
                for (int i = 0; i < n; i++) { _hp[i] = B.Units[i].Hp; _down[i] = B.Units[i].Down; }
            }

            private FireResult After(Shot x, int at)
            {
                var r = new FireResult { At = at };
                for (int i = 0; i < _hp.Length; i++)
                {
                    Unit u = B.Units[i];
                    bool hit = x.Struck.Contains(u);
                    if (!hit && u.Hp == _hp[i] && u.Down == _down[i]) continue;
                    var one = new FireResult { At = u.Id, Hit = hit, Damage = Math.Max(0, _hp[i] - u.Hp), Down = u.Down };
                    r.Who.Add(one);
                    if (u.Id == at) { r.Hit = hit; r.Damage = one.Damage; r.Down = one.Down; }
                }
                return r;
            }
        }



        private enum FireStep { Pull, Shoot, Whole, Line, Status, Sound }


        private sealed class FireAct
        {
            internal FireStep Step;

            internal int N, Per = 1, Fired;

            internal int UnitId = -1;
            internal Pos A, Z;

            internal bool Same;
            internal int HitAdd, DmgPct = 100;

            internal bool Depends, Chancy;
            internal FireStatus What;

            internal ModStateDef Own;
        }

        private sealed class DryRun
        {
            internal readonly List<FireAct> Acts = new List<FireAct>();

            internal bool Stopped;

            internal bool Threw;

            internal bool More;

            internal bool Asked;
        }


        private sealed class DryCalls : FireCalls
        {
            private readonly DryRun _run;
            private int _loaded, _under;
            private bool _bolt, _any;
            private FireAct _cur;

            internal DryCalls(Battle b, AttackSpec s, Pull p, DryRun run) : base(b, s, p)
            {
                _run = run;

                _loaded = Math.Max(Held.Loaded, PerShot);
                _under = Math.Max(1, Held.Weapon.UnderLoaded);
            }

            protected override bool Live { get { return false; } }
            protected override bool Any { get { return _any; } }
            protected override int Loaded { get { return _loaded; } }
            protected override bool Ready(int per) { return UnderBarrel ? _under > 0 : !_bolt && _loaded >= per; }
            protected override bool Finished { get { return false; } }
            protected override int Open { get { return _cur != null ? _cur.N - _cur.Fired : 0; } }

            protected override void Close()
            {
                if (_cur == null) return;
                if (_cur.Fired > 0) Fired();
                _loaded += (_cur.N - _cur.Fired) * _cur.Per;
                _cur = null;
            }

            private void Fired()
            {
                _any = true;
                if (!UnderBarrel && Held.Weapon.BoltCost > 0) _bolt = true;
            }

            private FireAct Add(FireAct a)
            {
                a.Depends = Read; a.Chancy = Rolled;
                _run.Acts.Add(a);
                return a;
            }

            protected override int Pull(int n, int per, bool jam, Unit[] plan, out bool runaway)
            {
                runaway = false;
                _cur = Add(new FireAct { Step = FireStep.Pull, N = n, Per = per });
                _loaded -= n * per;
                return n;
            }

            protected override FireResult Shoot(Unit t, int hitAdd, int dmgPct)
            {
                _cur.Fired++;
                Add(new FireAct { Step = FireStep.Shoot, UnitId = t.Id, HitAdd = hitAdd, DmgPct = dmgPct });
                return new FireResult { At = t.Id };
            }

            protected override FireResult Whole(Pull q)
            {
                Pull p = q ?? First;
                Add(new FireAct { Step = FireStep.Whole, Same = q == null, UnitId = p.Target != null ? p.Target.Id : -1, A = p.Aim, N = p.Shots });
                if (UnderBarrel) _under--; else _loaded = Math.Max(0, _loaded - p.Shots);
                Fired();
                return new FireResult { At = p.Target != null ? p.Target.Id : -1 };
            }

            protected override FireResult Line(Pull q)
            {
                List<Pos> cells = q.Line.Cells;
                Add(new FireAct { Step = FireStep.Line, Same = q == First, A = cells[0], Z = cells[cells.Count - 1], N = q.Shots, Per = PerShot });
                _loaded = Math.Max(0, _loaded - q.Shots * PerShot);
                Fired();
                return new FireResult();
            }


            protected override bool Chance(int permille) { return permille > 500; }

            protected override bool Landed(FireResult r, Unit t) { return r.At == t.Id; }
            protected override bool Status(Unit t, FireStatus what, int turns) { Add(new FireAct { Step = FireStep.Status, UnitId = t.Id, What = what, N = turns }); return false; }
            protected override bool Hang(Unit t, ModStateDef what, Dictionary<string, object> vars) { Add(new FireAct { Step = FireStep.Status, UnitId = t.Id, Own = what }); return false; }
            protected override void Sound(Pos at, int noise) { Add(new FireAct { Step = FireStep.Sound, A = at, N = noise }); }
            protected override void AskedField() { _run.Asked = true; }
            internal bool More { get { return Ready(PerShot) || (Read || Rolled) && !UnderBarrel && !_bolt; } }
        }


        private static class DryCache
        {
            [ThreadStatic] private static Dictionary<ulong, DryRun> _runs;
            [ThreadStatic] private static WeakReference<Battle> _of;
            [ThreadStatic] private static int _round;

            internal static Dictionary<ulong, DryRun> For(Battle b)
            {
                Battle was;
                if (_runs == null) _runs = new Dictionary<ulong, DryRun>();
                if (_of == null || !_of.TryGetTarget(out was) || was != b || _round != b.Round)
                {
                    _runs.Clear();
                    if (_of == null) _of = new WeakReference<Battle>(b); else _of.SetTarget(b);
                    _round = b.Round;
                }
                return _runs;
            }
        }


        private static DryRun Dry(Battle b, AttackSpec s, Pull p)
        {
            var run = new DryRun();
            var calls = new DryCalls(b, s, p, run);
            Dictionary<string, object> now = calls.Situation();
            ulong key = calls.Key(now);
            Dictionary<ulong, DryRun> known = DryCache.For(b);
            DryRun old;
            if (known.TryGetValue(key, out old)) return old;
            calls.Run(calls.WithActions(now));
            calls.Finish();
            run.Stopped = calls.Stopped; run.Threw = calls.Threw; run.More = calls.More;
            if (!run.Asked) known[key] = run;
            return run;
        }




        internal sealed class ShotPlan
        {

            internal int Shots;

            internal int Sure = -1;

            internal readonly List<int> Pulls = new List<int>();

            internal readonly List<Unit> On = new List<Unit>();
            internal readonly List<ShotLine> Lines = new List<ShotLine>();
            internal readonly List<int> Recoil = new List<int>();

            private readonly List<int> _adds = new List<int>(), _pcts = new List<int>();
            internal void Note(int hitAdd, int dmgPct) { _adds.Add(hitAdd); _pcts.Add(dmgPct); }
            internal int AddAt(int i) { return i < _adds.Count ? _adds[i] : 0; }
            internal int PctAt(int i) { return i < _pcts.Count ? _pcts[i] : 100; }

            internal List<HitGives> Gives;

            internal bool Depends, Chancy, Unsure;

            internal bool More;


            internal void Mark(ref ShotPreview v, FireModeDef mode)
            {
                v.Mode = mode.Mode;
                Battle.ModeHitRow(ref v, mode, AddAt(0));
                v.Gives = Gives; v.Depends = Depends; v.Chancy = Chancy; v.Unsure = Unsure;
            }
        }


        internal static ShotPlan PlanOf(Battle b, Hitter h, int hand, Unit t, int cut, bool lines)
        {
            AttackSpec s = AttackSpecs.Card(b, h.By, hand, t);
            var plan = new ShotPlan();
            new PlanTeller(b, s, h, cut, lines, plan).Tell(s.First);
            return plan;
        }


        internal static ShotPlan PlanOf(Battle b, Unit by, int hand, Unit t = null) { return PlanOf(b, new Hitter(by, 0), hand, t ?? by, 0, false); }


        internal static ShotPlan PlanIf(Battle b, Unit by, int hand, int loaded)
        {
            HeldItem g = by.Hands[hand];
            int was = g.Loaded;
            g.Loaded = loaded;
            try { return PlanOf(b, by, hand); }
            finally { g.Loaded = was; }
        }





        internal static void AfterFirst(Battle b, Unit by, int hand, Unit t, Action ask)
        {
            if (by.UtilityHand == null) { ask(); return; }
            List<Unit> on = PlanOf(b, by, hand, t).On;
            HandUse.AsIfShot(b, by, on.Count > 0 ? on : new List<Unit> { t }, ask);
        }


        private sealed class PlanTeller : Teller
        {
            private readonly Hitter _h;
            private readonly int _cut;
            private readonly bool _lines;
            private readonly ShotPlan _plan;

            internal PlanTeller(Battle b, AttackSpec s, Hitter h, int cut, bool lines, ShotPlan plan) : base(b, s, 1, 1, null, null) { _h = h; _cut = cut; _lines = lines; _plan = plan; }

            protected override void Fix(Shot x) { x.SureAt = LastRoundAt(x); }

            protected override void Ran(DryRun run)
            {
                _plan.Unsure = run.Stopped || run.Threw; _plan.More = run.More;
                foreach (FireAct a in run.Acts) if (a.Step != FireStep.Sound) { _plan.Depends |= a.Depends; _plan.Chancy |= a.Chancy; }
            }

            protected override void TellStatus(HitGives g) { (_plan.Gives ?? (_plan.Gives = new List<HitGives>())).Add(g); }

            protected override void TellBullet(Shot x, Passers passers, Unit ti, int i, Unit last)
            {
                if (i == 0) _plan.Pulls.Add(x.Planned);
                if (i == x.SureAt) _plan.Sure = _plan.Shots;
                _plan.Shots++;
                _plan.On.Add(ti);
                _plan.Note(x.HitAdd, x.DmgPct);
                if (!_lines) return;
                _plan.Lines.Add(_b.YourLine(_h, x.Pull.Hand, ti, i, (i > 0 && ti != last ? _b.Cfg.SweepSwitchPenalty : 0) + _cut - x.HitAdd, x.Pull.Origin, x.Planned, x.Lead));
                _plan.Recoil.Add(_b.RecoilHit(x.By, x.W, i, x.Planned));
            }

            protected override void TellWhole(Shot x)
            {
                _plan.Pulls.Add(x.Shots);
                if (x.SureAt >= 0) _plan.Sure = _plan.Shots + x.SureAt;
                _plan.Shots += x.Shots;
            }
        }


        internal static bool WouldFire(Battle b, AttackSpec s)
        {
            DryRun run = Dry(b, s, s.First);
            return !run.Stopped && run.Acts.Exists(a => a.Step == FireStep.Whole || a.Step == FireStep.Line || a.Step == FireStep.Shoot);
        }
    }
}
