using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class LookWalk
    {
        public int UnitId;

        public List<Pos> Path;

        public int Idx;

        public int Stage;

        public int Blocked;

        public Dir Facing;

        public LookWalk Clone() { return (LookWalk)MemberwiseClone(); }
    }









    public sealed partial class Battle
    {

        public List<LookWalk> CasingWalks = new List<LookWalk>();


        public int EjectedCasings;


        public LookWalk CasingWalkOf(int id)
        {
            for (int i = 0; i < CasingWalks.Count; i++) if (CasingWalks[i].UnitId == id) return CasingWalks[i];
            return null;
        }


        public bool Examining(int id) { return id == InvestigatorId || CasingWalkOf(id) != null; }

        private void EndCasingWalk(int id, bool back)
        {
            LookWalk w = CasingWalkOf(id);
            if (w == null) return;
            CasingWalks.Remove(w);
            Unit u = Find(id);
            if (u != null && back && u.Mood == Mood.Unaware) u.Facing = w.Facing;
        }


        private LookWalk NewCasingWalk(Unit u, Pos c)
        {
            List<Pos> path = WallPath(u.Pos, c);
            return new LookWalk { UnitId = u.Id, Path = path, Stage = path.Count <= 1 ? 1 : 0, Facing = u.Facing };
        }


        public Unit CasingLureTarget(Pos c) { return NearestLurable(c, u => Hears(c, Cfg.CasingHearRadius, u.Pos)); }


        public Unit PreviewCasingWalk(Pos c, out List<Pos> path, out List<Pos> schedule)
        {
            path = null; schedule = null;
            Unit u = CasingLureTarget(c);
            if (u == null) return null;
            LookWalk w = NewCasingWalk(u, c);
            path = w.Path;
            schedule = WalkSchedule(w.Path, w.Idx, w.Stage);
            return u;
        }


        internal void CasingLanded(Pos c)
        {
            Unit u = CasingLureTarget(c);
            if (u != null)
            {
                u.LureRound = 0;
                u.HasNextFacing = false;
                LookWalk w = NewCasingWalk(u, c);
                CasingWalks.Add(w);
                List<Pos> s = WalkSchedule(w.Path, w.Idx, w.Stage);
                u.Intent = new Intent { Kind = IntentKind.Investigate, Dest = s.Count > 0 ? s[0] : u.Pos, TargetId = AllyNear(u.Pos).Id };
                Emit(EventType.Lured, u.Id, 2, 0, u.Pos, c);
            }
            else Emit(EventType.Lured, RoomUnit, 2, 0, c, c);
            if (!AlertShown) return;
            int roll = _alert.Next(100);
            int amount = roll < Cfg.CasingAlert1Pct ? 1 : roll < Cfg.CasingAlert1Pct + Cfg.CasingAlert2Pct ? 2 : 3;
            RaiseAlert(amount, true, AlertSource.Casing, u != null ? u.Id : 0);
        }


        public AlertPreview PreviewCasingAlert()
        {
            long one = Math.Max(0, Math.Min(100, Cfg.CasingAlert1Pct));
            long two = Math.Max(0, Math.Min(100 - one, Cfg.CasingAlert2Pct));
            return PreviewWeighted(AlertSource.Casing, new[] { new KeyValuePair<int, long>(1, one), new KeyValuePair<int, long>(2, two), new KeyValuePair<int, long>(3, 100 - one - two) });
        }


        private void PlanCasingWalk(Unit u, LookWalk w)
        {
            u.HasNextFacing = false;
            List<Pos> s = WalkSchedule(w.Path, w.Idx, w.Stage);
            u.Intent = new Intent { Kind = IntentKind.Investigate, Dest = s.Count > 0 ? s[0] : u.Pos, TargetId = AllyNear(u.Pos).Id };
        }

        private void ActCasingWalk(Unit u, LookWalk w)
        {
            WalkEnd end = StepWalk(u, w);
            if (end != WalkEnd.Going) EndCasingWalk(u.Id, end == WalkEnd.Back);
        }







        public Dictionary<int, int> EjectedByCaliber = new Dictionary<int, int>();





        internal void EjectCasings(WeaponSpec w, int shots)
        {
            if (shots <= 0 || w.EatsCells || w.Grenade) return;

            ActingAlly.Items[(int)ItemKind.Casing] += shots;
            EjectedCasings += shots;
            int had;
            EjectedByCaliber.TryGetValue(w.Caliber, out had);
            EjectedByCaliber[w.Caliber] = had + shots;
        }


        public Dictionary<int, int> TakeEjectedByCaliber()
        {
            var d = EjectedByCaliber;
            EjectedByCaliber = new Dictionary<int, int>();
            EjectedCasings = 0;
            return d;
        }


        public List<int> CasingCarriers()
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return CasingCarriersBase();
            List<int> outcome = CasingCarriersBase();
            NRD.ReturnedCases.After(this, outcome);
            return outcome;
        }

        private List<int> CasingCarriersBase()
#endif
        {
            var list = new List<int>();
            foreach (Unit u in Units)
                if (!u.IsAlly && (u.Panicked || (u.Down && !u.Escaped)) && u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.IsGun) list.Add(u.Id);
            return list;
        }


        public int TakeEjected()
        {
            int n = EjectedCasings;
            EjectedCasings = 0;
            EjectedByCaliber.Clear();
            return n;
        }
    }
}
