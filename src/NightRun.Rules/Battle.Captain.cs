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
            GunPick pick = Merc.PickGun(Cfg, GunKind.Pistol, GunSeedFor(id));
            WeaponSpec w = pick != null ? pick.Weapon : Cartel.Sentinel(Cfg);
            c.GunMods = pick != null && pick.Mods.Length > 0 ? pick.Mods : null;
            c.Gun = new HeldItem { Weapon = w, Loaded = Math.Min(Cfg.CaptainRounds, w.Magazine) };
            c.SpareMags = Cfg.CaptainSpareMags;
            c.Facing = DirUtil.Toward(c.Pos, Entry, c.Facing);
            Units[idx] = c;
            _captainId = id;
        }


        private static int CaptainKindOf(ActionType t)
        {
            switch (t)
            {
                case ActionType.Move: case ActionType.Charge: case ActionType.Sprint:
                    return (int)CaptainCard.Steps;
                case ActionType.Shoot: case ActionType.ShootAt: case ActionType.Volley: case ActionType.Cqb: case ActionType.Band:
                case ActionType.Melee: case ActionType.LightMelee: case ActionType.KnockMelee: case ActionType.TwinStrike: case ActionType.Zap: case ActionType.HandShot: case ActionType.PowerShock:
                    return (int)CaptainCard.Fire;
                case ActionType.UseItem: case ActionType.Eat: case ActionType.Drink: case ActionType.Ingest: case ActionType.Pour: case ActionType.FixArmor:
                case ActionType.Reload: case ActionType.CellIn: case ActionType.Throw: case ActionType.Dazzle: case ActionType.SwipeCard:
                    return (int)CaptainCard.Hands;
                default:
                    return -1;
            }
        }


        private bool CaptainWatching() { Unit g = Captain; return CaptainMask != 0 && g != null && !g.Down; }





        private void CaptainDraw()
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
            int kind = CaptainKindOf(a.Type);
            if (kind < 0 || (CaptainMask & (1 << kind)) == 0) return;
            Unit g = Captain;
            if (!MercCanAct(g) || !CanSee(g.Pos, actor.Pos)) return;
            Emit(EventType.CaptainRespond, g.Id, actor.Id, kind, g.Pos, actor.Pos);
            g.Facing = DirUtil.Toward(g.Pos, actor.Pos, g.Facing);
            switch ((CaptainCard)kind)
            {
                case CaptainCard.Steps:
                    EnemyShoot(g);
                    break;
                case CaptainCard.Fire:
                    if (!Grid.Adjacent(g.Pos, actor.Pos)) EnemyMoveToward(g, actor.Pos, Cfg.CaptainRushCells);
                    if (!g.Down && !IsOver && !actor.Down && Grid.Adjacent(g.Pos, actor.Pos) && MercCanAct(g)) CaptainButt(g, actor);
                    break;
                case CaptainCard.Hands:
                    CaptainShouts++;
                    break;
            }
        }


        private void CaptainButt(Unit u, Unit p)
        {
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            Stats.EnemyAttacks++;
            Stats.Spotted++;
            NoteSawYou(u);
            int roll, dodgeRoll;
            if (!RollBothSeen(u, p, EnemyMeleeOdds(u, 0, p), out roll, out dodgeRoll))
            {
                Emit(EventType.EnemyMiss, u.Id, p.Id, 0, u.Pos, p.Pos);
                MarkDodged(dodgeRoll);
                Counter(u, p);
                return;
            }
            Stats.EnemyHits++;
            Emit(EventType.EnemyHit, u.Id, p.Id, 0, u.Pos, p.Pos);
            int absorbed, guarded;
            ArmorStrike ms = MeleeStrikeOf(u);
            int dmg = Incoming(p, DamageCalc.Of(Cfg.CaptainButtDamage).Pct(EnemyDamagePct), ms, out absorbed, out guarded, u);
            int toHp;
            HurtCore(out toHp, p, dmg, u.AttackClass, false, absorbed, guarded, false, false, ms);
            if (!p.Down && p.FeelsPain && !PainLocked(p) && !IsNumb(p))
            {
                int before = p.Pain;
                p.Pain = Math.Min(Cfg.PainMax, p.Pain + Cfg.CaptainButtPain);
                if (p.IsAlly && p.Pain > Stats.PeakPain) Stats.PeakPain = p.Pain;
                Emit(EventType.Crashed, p.Id, -1, p.Pain - before, p.Pos, p.Pos);
            }
            Counter(u, p);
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
