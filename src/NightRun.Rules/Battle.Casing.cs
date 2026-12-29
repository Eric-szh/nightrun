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

        public int About;

        public Pos Spot;

        public int Wait;

        public int Stay;

        public int Stood;

        public int Done;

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


        internal static bool StillLooks(Unit u) { return u != null && !u.Down && u.Mood == Mood.Unaware; }


        public bool AnyoneLooking
        {
            get
            {
                if (InvestigatorBusy()) return true;
                foreach (LookWalk w in CasingWalks) if (StillLooks(Find(w.UnitId))) return true;
                return false;
            }
        }

        internal void EndCasingWalk(int id, bool back)
        {
            LookWalk w = CasingWalkOf(id);
            if (w == null) return;
            CasingWalks.Remove(w);
            Unit u = Find(id);
            if (u != null && back && u.Mood == Mood.Unaware) u.Facing = w.Facing;
        }


        public List<Pos> RouteOf(LookWalk w)
        {
            int n = w.Path.Count - 1;
            if (w.About == 0 || w.Stage != 0 || w.Idx >= n) return w.Path;
            Unit a = Units.Find(x => InPlay(x) && x.Pos == w.Path[n]);
            return a != null ? w.Path.GetRange(0, n) : w.Path;
        }


        public List<Pos> WalkSchedule(LookWalk w) { return WalkSchedule(RouteOf(w), w.Idx, w.Stage, w.Stay, w.Stood); }


        private LookWalk NewCasingWalk(Unit u, Pos c)
        {
            List<Pos> path = WallPath(u, c);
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
            schedule = WalkSchedule(w);
            return u;
        }


        public Unit PreviewLureWalk(ItemKind k, Pos c, out List<Pos> path, out List<Pos> schedule)
        {
            path = null; schedule = null;
            ThrowableDef def = Throwables.Of(k);
            if (def != null && def.Effects != null)
                foreach (ThrowEffect e in def.Effects) if (e.Walks) return e.Walker(this, c, out path, out schedule);
            return null;
        }



        private bool CanWalkTo(Unit x, Pos c) { return x.Pos == c || NewCasingWalk(x, c).Path.Count > 1; }


        internal Unit GiftTarget(Pos c) { return NearestLurable(c, u => VisionOf(u).Contains(c) && CanWalkTo(u, c)); }

        private LookWalk NewGiftWalk(Unit u, Pos c)
        {
            LookWalk w = NewCasingWalk(u, c);
            if (w.Path.Count > 1) w.Path = w.Path.GetRange(0, w.Path.Count - 1);
            w.Stage = w.Path.Count <= 1 ? 1 : 0;
            w.Spot = c;
            w.Stay = Cfg.GiftStay;
            w.Done = AlertSource.Gift;
            return w;
        }

        internal Unit PreviewGiftWalk(Pos c, out List<Pos> path, out List<Pos> schedule)
        {
            path = null; schedule = null;
            Unit u = GiftTarget(c);
            if (u == null) return null;
            LookWalk w = NewGiftWalk(u, c);
            path = w.Path;
            schedule = WalkSchedule(w);
            return u;
        }


        internal void GiftLanded(Pos c)
        {
            Unit u = GiftTarget(c);
            if (u == null) return;
            LookWalk w = NewGiftWalk(u, c);
            if (w.Stage == 1) u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            SendLook(u, w, c, 5);
        }


        private int CasingAlertRoll()
        {
            int roll = _alert.Next(100);
            return roll < Cfg.CasingAlert1Pct ? CasingAlertMin : roll < Cfg.CasingAlert1Pct + Cfg.CasingAlert2Pct ? CasingAlertMin + 1 : CasingAlertMax;
        }


        internal void CasingLanded(Pos c)
        {
            Unit u = CasingLureTarget(c);
            if (u != null) SendLook(u, NewCasingWalk(u, c), c, 2);
            else Emit(EventType.Lured, RoomUnit, 2, 0, c, c);
            if (!AlertShown) return;
            RaiseAlert(CasingAlertRoll(), true, AlertSource.Casing, u != null ? u.Id : 0);
        }





        internal void SendToFriend(Unit u, Unit a, Pos c)
        {
            LookedState.Saw(u, c);
            LookWalk w = NewCasingWalk(u, c);
            if (Grid.Adjacent(u.Pos, c)) { w.Path = new List<Pos> { u.Pos }; w.Stage = 1; }
            if (w.Stage == 1) u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            w.About = a.Id;
            w.Spot = c;
            SendLook(u, w, c, 4);
        }





        private void LookAtFallen(Unit fallen, Dictionary<int, Dir> onlookers)
        {
            if (!fallen.Down || fallen.IsAlly || fallen.Pest || !_missingFound.Add(fallen.Id)) return;
            Pos c = fallen.Pos;
            Unit u = NearestLurable(c, x => onlookers.ContainsKey(x.Id) && CanWalkTo(x, c));
            if (u == null) return;
            LookWalk w = NewCasingWalk(u, c);
            w.Facing = onlookers[u.Id];
            SendLook(u, w, c, 6, fallen.Id);
        }


        private void SendLook(Unit u, LookWalk w, Pos c, int kind, int who = 0)
        {
            u.LureRound = 0;
            w.Wait = 1;
            CasingWalks.Add(w);
            PlanCasingWalk(u, w);
            Emit(EventType.Lured, u.Id, kind, who != 0 ? who : w.About, u.Pos, c);
        }





        internal LookWalk AuthorLure(Pos c, Unit who, int range, Unit about = null)
        {

            Func<Unit, bool> fresh = x => about == null || !LookedState.Has(x, c) && CanWalkTo(x, c);
            Unit u = who != null ? (Lurable(who) && fresh(who) ? who : null) : NearestLurable(c, x => Grid.Within(c, x.Pos, range) && fresh(x));
            if (u == null) return null;
            LookWalk w = NewCasingWalk(u, c);
            if (!CanWalkTo(u, c)) return null;
            if (about != null) { SendToFriend(u, about, c); return CasingWalkOf(u.Id); }
            SendLook(u, w, c, 3);
            return w;
        }


        public const int CasingAlertMin = 1, CasingAlertMax = 3;


        public AlertPreview PreviewCasingAlert()
        {
            long one = Math.Max(0, Math.Min(100, Cfg.CasingAlert1Pct));
            long two = Math.Max(0, Math.Min(100 - one, Cfg.CasingAlert2Pct));
            return PreviewWeighted(AlertSource.Casing, new[] { new KeyValuePair<int, long>(1, one), new KeyValuePair<int, long>(2, two), new KeyValuePair<int, long>(3, 100 - one - two) });
        }


        private void PlanCasingWalk(Unit u, LookWalk w)
        {
            u.HasNextFacing = false;
            List<Pos> s = WalkSchedule(w);
            u.Intent = new Intent { Kind = IntentKind.Investigate, Dest = s.Count > 0 ? s[0] : u.Pos, TargetId = w.About != 0 ? w.About : AllyNear(u.Pos).Id };
        }

        private void ActCasingWalk(Unit u, LookWalk w)
        {
            if (w.Wait > 0) return;
            WalkEnd end = StepWalk(u, w);
            if (end != WalkEnd.Going) EndCasingWalk(u.Id, end == WalkEnd.Back);
        }







        public Dictionary<int, int> EjectedByCaliber = new Dictionary<int, int>();





        internal void EjectCasings(Unit by, WeaponSpec w, int shots)
        {
            if (shots <= 0 || w.EatsCells || w.Grenade || !IsYou(by)) return;

            by.Items[(int)ItemKind.Casing] += shots;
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
