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
            if (idx < 0) { _captainGone = true; return; }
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
        }


        private bool CaptainWatching() { Unit g = Captain; return CaptainMask != 0 && g != null && !g.Down; }





        internal void CaptainDraw()
        {
            Unit g = Captain;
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
            Emit(EventType.CaptainWatch, g.Id, 0, mask, g.Pos, g.Pos);
        }


        private void CaptainRespond(BattleAction a, Unit actor)
        {
            if (IsOver || actor == null || !actor.IsAlly || actor.Down || !CaptainWatching()) return;
            int kind = (int)ActionTraits.Of(a.Type).Captain;
            if (kind < 0 || (CaptainMask & (1 << kind)) == 0) return;
            Unit g = Captain;
            if (!MercCanAct(g) || !CanSee(g.Pos, actor.Pos)) return;
            Emit(EventType.CaptainRespond, g.Id, actor.Id, kind, g.Pos, actor.Pos);
            g.Facing = DirUtil.Toward(g.Pos, actor.Pos, g.Facing);
            Tape?.Retake(this);
            switch ((CaptainCard)kind)
            {
                case CaptainCard.Steps:
                    EnemyShoot(g);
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


        internal void CaptainPlan(Unit u)
        {
            Unit p = TargetFor(u);
            Pos home = CaptainHome;
            if (u.Gun != null && u.Gun.Jammed) { u.Intent = new Intent { Kind = IntentKind.ClearJam, Dest = u.Pos, TargetId = p.Id }; return; }
            if (u.Gun != null && u.Gun.Weapon != null && u.Gun.Loaded <= 0 && u.SpareMags > 0) { u.Intent = new Intent { Kind = IntentKind.Reload, Dest = u.Pos, TargetId = p.Id }; return; }
            if (u.Pos != home) { u.Intent = new Intent { Kind = IntentKind.Reposition, From = u.Pos, Dest = home, TargetId = p.Id }; return; }
            u.Intent = new Intent { Kind = IntentKind.Wait, Dest = u.Pos, TargetId = p.Id };
        }

        internal void CaptainAct(Unit u)
        {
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


    public sealed class CaptainBrain : IEnemyBrain
    {
        public static readonly CaptainBrain Instance = new CaptainBrain();

        public void Plan(Battle b, Unit self, HashSet<int> claimed) { b.CaptainPlan(self); }

        public void Act(Battle b, Unit self) { b.CaptainAct(self); }
    }
}
