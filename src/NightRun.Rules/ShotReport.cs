using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum VolleyKind { Gun, Runaway, Spray, Slug, Zap, Pellets }


    public sealed class PelletShot
    {
        public double OX, OY;
        public Pos Shooter;
        public int ShooterId;
        public double[] EndX, EndY;

        public int[] Victim;
        public bool[] Stuck;
        public int[] PeopleIds;
        public Pos[] PeopleAt;

        internal static PelletShot Of(Battle b, ShotLine L, List<BulletEnd> ends, List<Unit> who)
        {
            var p = new PelletShot { OX = L.OX, OY = L.OY, Shooter = L.Stand, ShooterId = L.Shooter.Id };
            int n = ends.Count;
            p.EndX = new double[n]; p.EndY = new double[n]; p.Victim = new int[n]; p.Stuck = new bool[n];
            var ids = new List<int>();
            var at = new List<Pos>();
            foreach (Unit u in who) { ids.Add(u.Id); at.Add(u.Pos); }
            for (int i = 0; i < n; i++)
            {
                BulletEnd e = ends[i];
                p.EndX[i] = e.EndX; p.EndY[i] = e.EndY; p.Stuck[i] = e.Victim == null && e.Stuck;
                p.Victim[i] = e.Victim != null ? e.Victim.Id : -1;
                if (e.Victim != null && !ids.Contains(e.Victim.Id)) { ids.Add(e.Victim.Id); at.Add(e.Victim.Pos); }
            }
            p.PeopleIds = ids.ToArray(); p.PeopleAt = at.ToArray();
            return p;
        }
    }


    public sealed class ShotVolley
    {
        public VolleyKind Kind;

        public PelletShot Pellets;
        public int Round, ShooterId, TargetId;
        public WeaponSpec Gun;
        public FireMode Mode;
        public AmmoKind Rounds;
        public List<ShotReport> Shots = new List<ShotReport>();
    }





    public sealed class ShotReport
    {
        public ShotVolley Volley;
        public int Index, TargetId;

        public int VictimId = -1, BlockerId = -1, ShieldId = -1;
        public ShotOutcome Outcome;

        public bool Gone;

        public bool NoOne;

        public int PelletHits;

        public ZapOdds Zap;

        public int Roll, P, Cover;

        public int DodgePct, DodgeRoll = -1;

        public bool HasCalc;
        public ShotPreview Calc;
        public int Switch;


        public bool Hurt;
        public int Base, Layers, Overflow, OverPenCut, AmmoPct = 100, Mul = 1, CritPct = 100, PartPct = 100, HardPct = 100, Raw;

        public List<StatRow> Rows;

        internal List<StatRow> RowsFor(Battle b) { return b.Guns.Mods.HasLines ? Rows = new List<StatRow>() : null; }

        internal int Plain(Battle b, Func<List<StatRow>, DamageCalc> line)
        {
            List<StatRow> rows = b.Guns.Mods.HasLines ? new List<StatRow>() : null;
            int n = line(rows).Ceil();
            if (rows != null) foreach (StatRow x in rows) if (x.Row != null && x.Row[0] == '@') n -= x.Value;
            return n;
        }
        public int CritPermille;

        public BodyPart On;
        public int Blocked, TempSoak, HpBefore, HpAfter, HpMax;
        public bool Down;

        internal static ShotReport Add(ShotVolley v, ShotLine L, int index)
        {
            if (v == null) return null;
            var r = new ShotReport { Volley = v, Index = index, TargetId = L.Target.Id, Gone = L.Target.Down, P = L.P, Cover = L.Cover, DodgePct = L.Dodge };
            v.Shots.Add(r);
            return r;
        }


        internal static ShotReport Add(ShotVolley v, int targetId, HitOdds o, int index)
        {
            if (v == null) return null;
            var r = new ShotReport { Volley = v, Index = index, TargetId = targetId, P = o.A, DodgePct = o.G };
            v.Shots.Add(r);
            return r;
        }


        internal static ShotReport AddPerson(ShotVolley v, int targetId, int k)
        {
            if (v == null) return null;
            var r = new ShotReport { Volley = v, Index = v.Shots.Count, TargetId = targetId, PelletHits = k, Outcome = k > 0 ? ShotOutcome.Hit : ShotOutcome.Pass };
            v.Shots.Add(r);
            return r;
        }


        internal void Rolled(int roll, int dodgeRoll, bool hit)
        {
            Roll = roll;
            DodgeRoll = dodgeRoll;
            Outcome = hit ? ShotOutcome.Hit : dodgeRoll >= 0 ? ShotOutcome.Dodge : ShotOutcome.Pass;
        }


        internal void Attach(List<BattleEvent> events, int from)
        {
            for (int i = from; i < events.Count; i++)
            {
                BattleEvent e = events[i];
                if (e.Type != EventType.ShotHit && e.Type != EventType.ShotMiss && e.Type != EventType.EnemyShotHit && e.Type != EventType.EnemyShotMiss && e.Type != EventType.ZapHit && e.Type != EventType.ZapMiss) continue;
                e.Report = this;
                events[i] = e;
                return;
            }
        }

        internal void Before(Unit victim)
        {
            Hurt = true;
            VictimId = victim.Id;
            HpBefore = victim.Hp;
            HpMax = victim.MaxHp;
        }


        internal void After(Unit victim, List<BattleEvent> events, int from)
        {
            HpAfter = victim.Hp;
            Down = victim.Down;
            for (int i = from; i < events.Count; i++)
            {
                BattleEvent e = events[i];
                if (e.UnitId != victim.Id) continue;

                if (e.Type == EventType.Damaged) { Blocked = e.TargetId; HpAfter = System.Math.Max(0, HpBefore - e.Amount); break; }
            }
            for (int i = from; i < events.Count; i++)
            {
                BattleEvent e = events[i];
                if (e.UnitId == victim.Id && e.Type == EventType.TempSoak) TempSoak += e.Amount;
            }
        }
    }
}
