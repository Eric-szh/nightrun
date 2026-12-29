using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

















    public enum CaptainCard { Steps = 0, Fire = 1, Hands = 2 }

    public sealed partial class Battle
    {

        public int CaptainMask;
        private int _capLastMask;
        private int _captainId = -1;

        private bool _captainGone;

        public int CaptainShouts;

        public bool HasCaptain { get { return _captainId >= 0 || _captainGone; } }

        public bool IsCaptain(Unit u) { return u != null && u.Brain == CaptainBrain.Instance; }


        public Unit Captain { get { return _captainId < 0 ? null : Find(_captainId); } }


        private bool CaptainDown
        {
            get
            {
                if (_captainGone) return true;
                Unit g = Captain;
                return g != null && g.Down;
            }
        }

        public static Pos CaptainHome { get { return new Pos(GateCorridors.HomeX, GateCorridors.HomeY); } }





        private void CaptainStart(RoomSetup setup)
        {
            _captainId = -1;
            if (setup.GateCaptain == null || setup.GateCaptain.Length < 2) return;
            var src = new Pos(setup.GateCaptain[0], setup.GateCaptain[1]);
            int idx = -1;
            for (int i = 0; i < Units.Count; i++) if (!Units[i].IsAlly && Units[i].Pos == src) { idx = i; break; }
            if (idx < 0 || (setup.Memory != null && setup.Memory.GoneUnits.Contains(Units[idx].Id))) { _captainGone = true; return; }
            int id = Units[idx].Id;
            Unit c = EnemyDefs.Spawn(EnemyDefs.MercGun, id, CaptainHome, Cfg);
            c.Brain = CaptainBrain.Instance;
            c.Mood = Mood.Hostile;
            c.MaxHp = c.Hp = Difficulty == RunDifficulty.Normal ? Cfg.CaptainHpNormal : Cfg.CaptainHp;
            GunPick pick = Merc.PickGun(Cfg, GunKind.Pistol, GunSeedFor(id), guns: Guns);
            WeaponSpec w = pick != null ? pick.Weapon : Cartel.Sentinel(Cfg, Guns);
            c.GunMods = pick != null && pick.Mods.Length > 0 ? pick.Mods : null;
            c.Gun = new HeldItem { Weapon = w, Loaded = Math.Min(Cfg.CaptainRounds, w.Magazine) };
            c.SpareMags = Cfg.CaptainSpareMags;
            c.Facing = DirUtil.Toward(c.Pos, Entry, c.Facing);
            Units[idx] = c;
            _captainId = id;
            _capLastMask = setup.Memory != null ? setup.Memory.CaptainLast : 0;
        }


        private bool CaptainWatching() { Unit g = Captain; return g != null && !g.Down && (CaptainMask != 0 || CaptainReckoning); }


        private bool CaptainShoots(Unit u) { return IsCaptain(u) && (CaptainMask & 1 << (int)CaptainCard.Steps) != 0 && GunHasRounds(u); }

        internal bool CaptainHoldsFire(Unit u)
        {
            if (!CaptainShoots(u)) return false;
            CaptainMask &= ~(1 << (int)CaptainCard.Steps);
            return true;
        }


        public bool CaptainReckoning { get { Unit g = Captain; return g != null && !g.Down && g.Intent.Card == CardKind.CaptainReckon; } }


        public int CaptainCount { get { Unit g = Captain; return g == null ? 0 : ReckonState.Of(g); } }


        public bool CaptainCanHit(Unit g, Pos at) { return CanShoot(g, g.Pos, at); }





        internal void CaptainDraw()
        {
            Unit g = Captain;
            if (g != null) ReckonState.Clear(g);
            if (g == null || g.Down) { CaptainMask = 0; return; }
            int n = Difficulty == RunDifficulty.Master ? Cfg.CaptainCardsMaster : Difficulty == RunDifficulty.Expert ? Cfg.CaptainCardsExpert : Cfg.CaptainCardsNormal;
            n = Math.Max(1, Math.Min(3, n));
            int mask;
            if (n >= 3) mask = 7;
            else
            {
                int[] all = n == 1 ? new[] { 1, 2, 4 } : new[] { 3, 5, 6 };
                var pool = new List<int>();
                foreach (int m in all) if (m != _capLastMask) pool.Add(m);
                if (pool.Count == 0) pool.AddRange(all);
                var rng = new Rng(Placements.Mix(Placements.Mix(GunSeedFor(g.Id), 0x434150434152UL), (ulong)Round));
                mask = pool[rng.Next(pool.Count)];
            }
            CaptainMask = mask;
            _capLastMask = mask;
        }


        private const int CaptainReckonLine = 3;


        internal void CaptainAnnounce()
        {
            Unit g = Captain;
            if (g != null && !g.Down && CaptainMask != 0) Emit(EventType.CaptainWatch, g.Id, 0, CaptainMask, g.Pos, g.Pos);
        }


        private void CaptainRespond(BattleAction a, Unit actor)
        {
            if (IsOver || actor == null || !actor.IsAlly || actor.Down || !CaptainWatching()) return;
            int kind = (int)ActionTraits.Of(a.Type).Captain;
            if (kind < 0) return;
            Unit g = Captain;
            if (CaptainReckoning) { ReckonState.Add(g); return; }
            if ((CaptainMask & (1 << kind)) == 0) return;
            if (!MercCanAct(g) || !CaptainCanHit(g, actor.Pos)) return;
            Emit(EventType.CaptainRespond, g.Id, actor.Id, kind, g.Pos, actor.Pos);
            g.Facing = DirUtil.Toward(g.Pos, actor.Pos, g.Facing);
            Tape?.Retake(this);

            Intent held = g.Intent;
            Pos stood = g.Pos;
            Tape?.Hold(this, g, HeldPart.Intent);
            g.Intent = new Intent();
            try { CaptainCounter(g, actor, (CaptainCard)kind); }
            finally
            {
                if (g.StunTurns > 0) held = g.Intent;
                g.Intent = held; Tape?.Release(g, HeldPart.Intent);
            }

            if (held.Card == CardKind.MercBackShot && g.Pos != stood) { held.From = g.Pos; g.Intent = held; }

            if (!g.Down && !IsOver && g.Gun != null && (g.Gun.Jammed || g.Gun.Loaded <= 0)) Replan(g);
        }


        private void CaptainRecount(int n) { if (n != CaptainCount) ReckonState.Back(Captain, n); }

        private void CaptainCounter(Unit g, Unit actor, CaptainCard kind)
        {
            switch (kind)
            {
                case CaptainCard.Steps:
                    EnemyShoot(g, 0, false, actor);
                    break;
                case CaptainCard.Fire:
                    if (!Grid.Adjacent(g.Pos, actor.Pos)) EnemyMoveToward(g, actor.Pos, Cfg.CaptainRushCells);
                    if (!g.Down && !IsOver && !actor.Down && Grid.Adjacent(g.Pos, actor.Pos) && MercCanAct(g))
                    {
                        g.Facing = DirUtil.Toward(g.Pos, actor.Pos, g.Facing);
                        ResolveAttack(AttackSpecs.FoeButt(this, g, actor));
                    }
                    break;
                case CaptainCard.Hands:
                    CaptainShouts++;
                    break;
            }
        }


        public int CaptainCounterShot(Unit g, out int shots)
        {
            Intent held = g.Intent;
            g.Intent = new Intent();
            try { return EnemyShotShown(g, null, out shots); }
            finally { g.Intent = held; }
        }




        private bool ReckonHitsAt(Unit u, Pos at) => CaptainCanHit(u, at);

        private bool ReckonUsable(Unit u)
        {

            if (_replan != null && _rng == _replan) return false;

            if (EnemyFirst && !u.Rushed) return false;
            return u.Gun != null && u.Gun.Loaded >= Cfg.CaptainReckonMinRounds && CanShoot(u, u.Pos, TargetFor(u).Pos);
        }


        private bool ReckonDrawn(Unit u) { return u.Cards != null && u.Cards.DrawnRound == Round && u.Cards.Drawn == (int)CardKind.CaptainReckon; }

        private void ApplyReckon(Unit u, HashSet<int> claimed)
        {
            Unit p = TargetFor(u);
            u.Intent = new Intent { Kind = IntentKind.Wait, Card = CardKind.CaptainReckon, From = u.Pos, Dest = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id };
            claimed.Add(Grid.Index(u.Pos));
        }


        private bool ActReckon(Unit u, CardDef c)
        {
            if (c.Kind != CardKind.CaptainReckon) return false;
            Unit p = TargetFor(u);
            int n = ReckonState.Of(u);
            if (n <= 0 || !CaptainCanHit(u, p.Pos)) return true;
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            Emit(EventType.CaptainRespond, u.Id, p.Id, CaptainReckonLine, u.Pos, p.Pos);
            CardDef times = c.Clone();
            times.Opens = n;
            EnemyShootCard(u, times, 0);
            return true;
        }


        internal void CaptainPlan(Unit u, HashSet<int> claimed)
        {
            Unit p = TargetFor(u);
            Pos home = CaptainHome;
            if (u.Gun != null && u.Gun.Jammed) { u.Intent = new Intent { Kind = IntentKind.ClearJam, Dest = u.Pos, TargetId = p.Id }; return; }
            if (u.Gun != null && u.Gun.Weapon != null && u.Gun.Loaded <= 0 && u.SpareMags > 0) { u.Intent = new Intent { Kind = IntentKind.Reload, Dest = u.Pos, TargetId = p.Id }; return; }
            if (!ReckonDrawn(u) && !CaptainCanHit(u, p.Pos) && Grid.Distance(p.Pos, home) > Cfg.CaptainLeash)
            {
                u.Intent = u.Pos != home
                    ? new Intent { Kind = IntentKind.Reposition, From = u.Pos, Dest = home, TargetId = p.Id }
                    : new Intent { Kind = IntentKind.Wait, Dest = u.Pos, TargetId = p.Id };
                return;
            }
            PlanCard(u, claimed);
            if (u.Intent.Card == CardKind.CaptainReckon) CaptainMask = 0;
        }

        internal void CaptainAct(Unit u)
        {
            if (u.Intent.Card != CardKind.None) { ActCard(u); return; }
            switch (u.Intent.Kind)
            {
                case IntentKind.Reload: EnemyReload(u); break;
                case IntentKind.ClearJam: EnemyClearJam(u); break;
                case IntentKind.Reposition:
                    EnemyMoveToward(u, u.Intent.Dest, MoveOf(u));
                    break;
            }
        }


        public static List<CaptainCard> CaptainCardsOf(int mask)
        {
            var l = new List<CaptainCard>();
            for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) l.Add((CaptainCard)i);
            return l;
        }


        private void VisitCaptain(RecVisitor v)
        {
            CaptainMask = v.I("CaptainMask", CaptainMask);
            _capLastMask = v.I("CaptainLast", _capLastMask);
            _captainId = v.I("CaptainId1", _captainId + 1) - 1;
            _captainGone = v.B("CaptainGone", _captainGone);
            CaptainShouts = v.I("CaptainShouts", CaptainShouts);
        }
    }

    public sealed partial class RoomMemory
    {

        public int CaptainLast;
    }


    public sealed class CaptainBrain : IEnemyBrain
    {
        public static readonly CaptainBrain Instance = new CaptainBrain();

        public void Plan(Battle b, Unit self, HashSet<int> claimed) { b.CaptainPlan(self, claimed); }

        public void Act(Battle b, Unit self) { b.CaptainAct(self); }
    }
}
