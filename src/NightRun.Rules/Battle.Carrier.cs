using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    public static partial class Enemies
    {

        public const string CarrierKind = "thief_carrier";





        public static readonly string[] Crates = { "loot_crate_evidence", "loot_crate_medical", "loot_crate_engineering", "loot_crate_security", "loot_crate_service" };

        public static bool IsCarrier(string kind) { return EnemyDefs.Of(kind).Carrier; }





        public static Unit Carrier(int id, Pos pos, RulesConfig c, string crate)
        {
            Unit u = EnemyDefs.Spawn(EnemyDefs.Carrier, id, pos, c);
            u.CarriedCrate = crate;
            return u;
        }





        public static Unit WaylayThug(int id, Pos pos, RulesConfig c, bool knife)
        {
            Unit u = knife ? KnifeThief(id, pos, c) : Thief(id, pos, c);
            u.Waylays = true;
            u.Mood = Mood.Hostile;
            return u;
        }
    }


    public sealed class CarrierBrain : IEnemyBrain
    {
        public static readonly CarrierBrain Instance = new CarrierBrain();
        public void Plan(Battle b, Unit u, HashSet<int> claimed) { if (u.Panicked) b.PlanPanic(u, claimed); else b.PlanHaul(u); }
        public void Act(Battle b, Unit u) { b.ActHaul(u); }
    }


    public struct DroppedCrate
    {
        public Pos Cell;

        public string Id;

        public int UnitId;
    }







    public sealed partial class Battle
    {

        public Pos BackDoor;
        public bool HasBackDoor;


        private int[] DoorField(Unit u)
        {
            Pos self = u.Pos;
            return Grid.Flood(BackDoor, this.WallsFor(u, q => q != self && IsOccupied(q), BackDoor), 9999, null);
        }





        public List<Pos> CarrierPath(Unit u)
        {
            if (u == null || !HasBackDoor || u.Down || !Enemies.IsCarrier(u.Kind)) return null;
            int[] f = DoorField(u);
            int d = f[Grid.Index(u.Pos)];
            if (d <= 0) return null;
            var path = new List<Pos>();
            Pos cur = u.Pos;
            Pos[] steps = Grid.Steps;
            while (d > 0)
            {
                bool moved = false;
                for (int k = 0; k < steps.Length; k++)
                {
                    Pos n = cur + steps[k];
                    if (!Grid.InBounds(n) || f[Grid.Index(n)] != d - 1) continue;
                    cur = n; moved = true; break;
                }
                if (!moved) return null;
                path.Add(cur);
                d--;
            }
            return path;
        }





        public int CarrierTurnsLeft(Unit u)
        {
            List<Pos> path = CarrierPath(u);
            if (path == null) return -1;
            int now = MoveOf(u), per = Math.Max(1, u.MoveCells);
            if (path.Count <= now) return 1;
            return 1 + (path.Count - Math.Max(0, now) + per - 1) / per;
        }


        public List<DroppedCrate> DroppedCrates
        {
            get
            {
                var list = new List<DroppedCrate>();
                foreach (Unit u in Units)
                    if (!u.IsAlly && (u.Panicked || (u.Down && !u.Escaped)) && !string.IsNullOrEmpty(u.CarriedCrate))
                        list.Add(new DroppedCrate { Cell = u.Panicked ? u.DropAt : u.Pos, Id = u.CarriedCrate, UnitId = u.Id });
                return list;
            }
        }


        internal void PlanHaul(Unit u)
        {
            Pos dest = u.Pos;
            List<Pos> path = CarrierPath(u);
            int n = path == null ? 0 : Math.Min(MoveOf(u), path.Count);
            if (n > 0) dest = path[n - 1];
            u.Intent = new Intent { Kind = IntentKind.Haul, Dest = dest, TargetId = -1 };
        }





        internal void ActHaul(Unit u)
        {
            if (u.Down || WaylayCutNow(u)) return;
            if (PainBreaks(u) && !IsNumb(u)) { Flee(u); return; }
            List<Pos> path = CarrierPath(u);
            int move = MoveOf(u);
            if (path == null || path.Count == 0 || move <= 0) return;
            int n = Math.Min(move, path.Count);
            bool exits = n == path.Count;
            int walk = exits ? n - 1 : n;
            Pos from = u.Pos;
            int remain = walk;
            if (walk > 0 && SnipeMidway(u, ref from, path.GetRange(0, walk), ref remain)) return;
            int steps = 0;
            var haul = new BattleCtx(this, u) { Walk = Walks.Haul };
            for (int k = walk - remain; k < walk; k++)
            {
                if (IsOccupied(path[k]) || !Grid.Walkable(path[k])) { exits = false; break; }
                Pos prev = u.Pos;
                u.Facing = DirUtil.Toward(prev, path[k], u.Facing);
                u.Pos = path[k];
                steps++;
                if (StepOn(haul, prev, path[k], ref from, ref steps)) return;
            }
            if (steps > 0) Emit(EventType.Moved, u.Id, 0, steps, from, u.Pos);
            if (steps > 0) AfterEnemyMove(u);
            if (u.Down || IsOver || WaylayCutNow(u)) return;
            if (exits) LeaveByBackDoor(u);
        }


        private void LeaveByBackDoor(Unit u)
        {
            Pos from = u.Pos;
            u.Facing = DirUtil.Toward(from, BackDoor, u.Facing);
            u.Down = true;
            u.Body = BodyState.Fled;
            u.Escaped = true;
            u.Surrendered = false;
            u.Intent = new Intent();
            Emit(EventType.CarrierLeft, u.Id, 0, 0, from, BackDoor);
            AnnounceClear();
        }
    }
}
