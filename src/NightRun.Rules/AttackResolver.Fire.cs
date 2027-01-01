using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    internal sealed partial class AttackResolver
    {

        private sealed class Firing
        {
            internal readonly Battle B;
            internal readonly AttackSpec Spec;
            internal readonly Pull Pull;

            internal AttackRule Rule;

            internal Shot Cur;

            internal int Accepted;

            internal readonly List<Unit> AimedAt = new List<Unit>();

            internal bool WasUnaware, Landed, Stuck;

            internal List<Unit> Hushed;
            internal bool QuietLanded;

            internal bool Rolled, RolledDud;
            internal int RolledAt;

            internal FireModeDef Def;

            internal Unit By { get { return Spec.By; } }

            internal Firing(Battle b, AttackSpec s, Pull p) { B = b; Spec = s; Pull = p; Rule = p.Rule; _wasCleared = b.Cleared; _kills = b.Stats.Kills; }


            private readonly bool _wasCleared;
            private readonly int _kills;

            internal bool Over { get { return B.IsOver || (B.Cleared && (!_wasCleared || B.Stats.Kills > _kills)); } }
        }

        private void Fire(Firing f)
        {
            Pull p = f.Pull;
            f.By.Facing = DirUtil.Toward(f.By.Pos, p.Aim, f.By.Facing);
            f.B.StatsOf(f.By).ShootActions++;
            var calls = new LiveCalls(this, f);
            f.Def = calls.Def;
            Note(f);
            try
            {
                calls.Run(calls.WithActions(calls.Situation()));
                calls.SameEnd();
            }
            finally
            {
                Close(f);
            }
        }


        private void Note(Firing f)
        {
            Moment<BattleCtx> m = f.B.Moments.Fired;
            HeldItem held = f.Pull.Held;
            if (held.Weapon.No != 0 && m.Steps.Length > 0 && !f.B.Running.Inside(m)) _gun = new FiredNews(f.By, held, f.Def.Id, f.Pull.Rule.Shape == AttackShape.UnderShell);
        }


        private void Close(Firing f)
        {
            ClosePull(f);
            AfterFire(f);
            if (_gun != null && _gun.Went > 0)
            {
                _gun.Jammed = f.Stuck;
                (_fired ?? (_fired = new List<FiredNews>(2))).Add(_gun);
            }
            _gun = null;
        }







        private Shot OpenPull(Firing f, Pull p, int shots, int per, bool jam, Unit[] plan)
        {
            ClosePull(f);
            Battle b = f.B;
            Unit by = f.By;
            var x = new Shot(b, f.Spec, p, shots) { Lead = f.Accepted == 0, Plan = plan, Per = per, Jam = jam, Main = f.Pull.Target };
            if (!x.Lead) x.Aimed = x.Sneak = false;
            if (x.Rule.Shape == AttackShape.Line) LineReports(x);
            bool off = !jam || (f.Rolled ? JamsAsRolled(f, x) : Jams(x));
            AttackRule r = f.Rule = x.Rule;
            if (!off) return null;
            if (IsShell(r)) return x;


            x.WasFull = x.Held.FullMag;
            x.PegRounds();
            TakeRounds(x);
            x.First = x.Dud == 0 ? 1 : 0;
            x.KillsBefore = b.Stats.Kills;

            x.CalmBefore = b.AnyoneCalmNear(by.Pos);

            if (x.Lead) f.WasUnaware = b.Cfg.Stealth && x.Credit != null && x.T != null && !x.T.Pest && x.T.Mood == Mood.Unaware;
            if (x.Lead && f.WasUnaware && b.AlertShown && r.Turn == TurnUse.Own && x.W.PartFx.QuietSniper && !b.Grid.Within(by.Pos, x.T.Pos, b.Cfg.QuietSniperRange)) f.Hushed = new List<Unit> { x.Main };
            x.Hushed = f.Hushed;
            x.Suppresses = r.Suppress != SuppressBy.Never && x.W.CanSingle && b.ModeOf(x.W).Suppresses && x.W.SuppressesOf(b.Cfg) && b.Cfg.SuppressCellsPerLayer > 0;
            x.FixCrits();
            f.Cur = x;
            if (InBlasts(r)) return x;
            Hold(x);
            if (r.Shape == AttackShape.Bullets) ReadyBullets(x);
            if (r.Shape != AttackShape.Runaway) return x;
            Accept(f, x, true);
            FlyRunaway(x);
            return x;
        }


        private static bool JamsAsRolled(Firing f, Shot x)
        {
            if (f.RolledAt < 0 || f.RolledAt >= x.Planned) return true;
            if (f.RolledDud) x.Dud = f.RolledAt;
            else x.JamAt = x.Shots = f.RolledAt;
            return true;
        }

        private static bool InBlasts(AttackRule r) { return r.Shape == AttackShape.Barrels || r.Shape == AttackShape.Pellets; }





        private static void Accept(Firing f, Shot x, bool whole)
        {
            if (x.Accepted) return;
            Battle b = x.B;
            x.Accepted = true;
            f.Rolled = false;
            f.Accepted++;
            if (whole) Spent(x, true, x.Shots - (x.Dud >= 0 ? 1 : 0));
            Cycle(x);
            if (x.Sneak) b.Emit(EventType.SneakAttack, x.By.Id, x.T.Id, 1, x.By.Pos, x.T.Pos);
            if (x.W.Suppressed <= 0) b.LoudShots++;
            NoteAware(x);
            f.AimedAt.Add(x.T);
        }


        private void Shoot(Firing f, Shot x, Unit want)
        {
            Accept(f, x, false);
            if (x.Index != x.Dud) Spent(x, true, 1);
            OneBullet(x, want);
        }


        private Shot FireWhole(Firing f, Pull p, int per)
        {
            Shot x = OpenPull(f, p, p.Shots, per, true, null);
            if (x == null) return null;
            if (IsShell(x.Rule)) { f.Accepted++; FireShell(x, false); return x; }
            Accept(f, x, true);
            if (InBlasts(x.Rule)) FireBlasts(x);
            else Fly(x);
            return x;
        }


        private static void Hold(Shot x)
        {
            x.HoldsClear = HoldsClear(x.Rule, x.Shots);
            x.HoldsShout = HoldsShout(x.Rule, x.Shots);
            if (x.HoldsClear) x.B._burstDepth++;
            if (x.HoldsShout) x.B.HoldShouts();
        }


        private void ClosePull(Firing f)
        {
            Shot x = f.Cur;
            if (x == null) return;
            f.Cur = null;
            Battle b = x.B;
            Unit by = x.By;
            int unfired = x.Can - x.Index;
            if (!x.Accepted && x.Jam && !f.Rolled) { f.Rolled = true; f.RolledDud = x.Dud >= 0; f.RolledAt = Math.Max(x.JamAt, x.Dud); }
            if (x.JamAt > 0 && (unfired > 0 || JamVoid(x))) x.JamAt = -1;
            if (x.HoldsClear) b._burstDepth--;
            if (x.HoldsShout) b.ReleaseShouts();
            if (!x.Accepted)
            {
                x.Held.Loaded += x.Shots * x.Per;
                x.Held.FullMag = x.WasFull;
                b.Tape?.Unpeg(x.Held);
                return;
            }
            foreach (KeyValuePair<Unit, int[]> kv in x.PartLost) foreach (BodyPartDef d in BodyParts.All) BodyParts.Apply(b, by, kv.Key, d, kv.Value[(int)d.Part]);
            foreach (Unit u in x.Angered) b.OnPlayerAttacked(u, x.Spec.Seen, x.Hushed);
            if (x.HoldsClear) b.AnnounceClear();

            x.Held.Loaded += (x.Kept + unfired) * x.Per;
            if (x.SureAt >= x.Index) x.Held.FullMag = true;
            b.Tape?.Unpeg(x.Held);
            int gone = x.Shots - x.Kept - x.Duds - unfired;
            Spent(x, false, gone);
            if (_gun != null) _gun.Went += gone;
            SettleSuppress(x);
            if (x.Lead) SpendAim(x);
            GunParts.AfterKills(b, by, x.Held, b.Stats.Kills - x.KillsBefore, x.Rule.Turn == TurnUse.Own, x.Per);
            if (x.Hushed == null) b.MakeNoise(x.W.Noise, by.Pos, NoiseKind.Gunshot, x.CalmBefore);
            else
            {
                b.QuietGunshot(x.W.Noise, by.Pos, x.CalmBefore);
                foreach (Unit u in x.Struck) if (x.Hushes(u)) { u.Hurt = true; f.QuietLanded = true; }
            }
            if (x.W.Suppressed <= 0) b.Flash(by.Pos);
            f.AimedAt.AddRange(x.AimedAt);
            f.Landed |= x.AimedLanded;
            f.Stuck |= x.JamAt > 0;
        }


        private static void AfterFire(Firing f)
        {
            if (f.AimedAt.Count == 0) return;
            Battle b = f.B;
            Unit t = f.Pull.Target;
            HandUse.NoteShot(b, f.By, f.AimedAt);
            if (t != null)
            {
                if (f.WasUnaware && !f.Landed) ((IAttackHost)b).MissedUnaware(t);
                else b.OnPlayerAttacked(t, f.Spec.Seen, f.Hushed);
                if (f.QuietLanded) b.QuietHit(t);
            }
            if (f.Stuck) YouJam(b, f.By, f.Pull.Held, t, f.Pull.Aim);
        }
    }
}
